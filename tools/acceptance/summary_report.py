"""Builds the acceptance summary from the book's rows and the monitor's records and renders it as Markdown
for the issue: figures only, never book text."""

import json
from collections import Counter
from dataclasses import dataclass, field
from datetime import datetime
from pathlib import Path

from book_database import (
    CHAPTER_SOURCE_NAMES,
    DOUBLE_PAGE,
    ROLE_NAMES,
    SOURCE_OCR,
    SOURCE_USER_EDITED,
    STATE_NAMES,
    Book,
    Capture,
    Page,
    connect,
    find_book,
    load_captures,
    load_chapter_sources,
    load_pages,
)
from book_metrics import (
    active_seconds,
    error_rates,
    event_counts,
    format_duration,
    memory_summary,
    pause_count,
)
from device import Device
from run_files import EVENTS, MEMORY, SAMPLE, read_rows

PAUSE_MS = 5 * 60 * 1000
UNCERTAIN_BELOW = 0.7  # TextConfidence.MinConfidence
EVENT_KINDS = ["crash", "anr", "start", "killed", "died", "error", "warning", "monitor"]


@dataclass
class Report:
    book: Book
    captures: list[Capture]
    pages: list[Page]
    chapter_sources: list[int]
    export: tuple[int, int] | None
    memory: dict[str, float]
    events: Counter
    sample_size: int = 0
    sample_corrected: int = 0
    sample_rates: tuple[float, float, int] | None = None
    failures: Counter = field(default_factory=Counter)


def collect(device: Device, database: Path, key: str, directory: Path, snapshot: dict | None) -> Report:
    """Reads everything the summary needs from the database copy, the phone and the run's files."""
    with connect(database) as connection:
        book = find_book(connection, key)
        captures = load_captures(connection, book.id)
        pages = load_pages(connection, book.id)
        chapters = load_chapter_sources(connection, book.id)

    export = device.stat_app_file(f"files/books/{book.id}/export/{book.id}.epub")
    sample_path = directory / SAMPLE
    sample = json.loads(sample_path.read_text(encoding="utf-8")) if sample_path.exists() else None

    return build(
        book,
        captures,
        pages,
        chapters,
        export,
        read_rows(directory / MEMORY),
        read_rows(directory / EVENTS),
        snapshot,
        sample,
    )


def build(
    book: Book,
    captures: list[Capture],
    pages: list[Page],
    chapter_sources: list[int],
    export: tuple[int, int] | None,
    memory_rows: list[dict[str, str]],
    event_rows: list[dict[str, str]],
    snapshot: dict | None,
    sample: dict | None,
) -> Report:
    report = Report(
        book=book,
        captures=captures,
        pages=pages,
        chapter_sources=chapter_sources,
        export=export,
        memory=memory_summary(memory_rows),
        events=event_counts(event_rows),
        failures=Counter(first_line(page.error) for page in pages if page.error),
    )

    if snapshot and sample:
        add_sample_rates(report, snapshot, sample)

    return report


def add_sample_rates(report: Report, snapshot: dict, sample: dict) -> None:
    """Compares the recognized text of each sample page (snapshot) with the text the user corrected."""
    recognized = {page["id"]: page["text"] or "" for page in snapshot["pages"] if page["source"] == SOURCE_OCR}
    current = {page.id: page for page in report.pages}
    pairs = []

    for page_id in sample["pages"]:
        page = current.get(page_id)

        if page is not None and page.source == SOURCE_USER_EDITED and page_id in recognized:
            pairs.append((page.text or "", recognized[page_id]))

    report.sample_size = len(sample["pages"])
    report.sample_corrected = len(pairs)
    report.sample_rates = error_rates(pairs) if pairs else None


def first_line(error: str) -> str:
    line = error.strip().splitlines()[0] if error.strip() else "?"
    return line if len(line) <= 100 else line[:99] + "…"


def render(run: str, report: Report) -> str:
    """The summary as Markdown tables."""
    lines = [
        f"## Acceptance run `{run}`",
        "",
        f"Generated {datetime.now().astimezone():%Y-%m-%d %H:%M} from the app's database and the monitor's records."
        " Figures only, no book text. Times come from the phone's clock.",
        "",
        "### Book",
        "",
        "| | |",
        "|---|---|",
        *book_rows(report),
        "",
        "### Time",
        "",
        "| | |",
        "|---|---|",
        *time_rows(report),
        "",
        "### Text",
        "",
        "| | |",
        "|---|---|",
        *text_rows(report),
        "",
        "### Memory and stability",
        "",
        "| | |",
        "|---|---|",
        *stability_rows(report),
    ]

    if report.failures:
        lines += ["", "### Failed pages", "", "| Count | Error |", "|---|---|"]
        lines += [f"| {count} | {error} |" for error, count in report.failures.most_common()]

    return "\n".join(lines) + "\n"


def book_rows(report: Report) -> list[str]:
    doubles = sum(1 for capture in report.captures if capture.mode == DOUBLE_PAGE)
    roles = Counter(ROLE_NAMES.get(page.role, "?") for page in report.pages)
    states = Counter(STATE_NAMES.get(page.state, "?") for page in report.pages)
    chapters = Counter(CHAPTER_SOURCE_NAMES.get(source, "?") for source in report.chapter_sources)

    singles = len(report.captures) - doubles

    return [
        f"| Photos | {len(report.captures)} ({plural(doubles, 'double page')}, {plural(singles, 'single page')}) |",
        f"| Pages | {len(report.pages)} – {counts(roles, list(ROLE_NAMES.values()))} |",
        f"| Text recognition | {counts(states, list(STATE_NAMES.values()))} |",
        f"| Chapters | {len(report.chapter_sources)} ({counts(chapters, list(CHAPTER_SOURCE_NAMES.values()))}) |",
    ]


def time_rows(report: Report) -> list[str]:
    captured = [capture.captured_at for capture in report.captures]

    if not captured:
        return ["| Scanning | no photos |"]

    first, last = min(captured), max(captured)
    active = active_seconds(captured, PAUSE_MS)
    per_minute = len(captured) / (active / 60) if active > 0 else 0
    rows = [
        f"| Scanning | {format_duration((last - first) / 1000)} from the first to the last photo; "
        f"{format_duration(active)} without pauses over 5 min ({pause_count(captured, PAUSE_MS)} pauses); "
        f"{per_minute:.1f} photos per minute |",
    ]
    recognized = [page.layout_updated_at for page in report.pages if page.layout_updated_at]

    if recognized and max(recognized) < first:
        rows.append("| Text recognition done | before the first photo – the phone's clock was changed |")
    elif recognized:
        done = max(recognized)
        rows.append(
            f"| Text recognition done | {format_duration(max(done - last, 0) / 1000)} after the last photo "
            f"({format_duration((done - first) / 1000)} after the first) |"
        )

    if report.export:
        size, modified = report.export
        exported = modified * 1000
        when = (
            f"{format_duration((exported - first) / 1000)} after the first photo"
            if exported >= first
            else "before the first photo – the phone's clock was changed"
        )
        rows.append(f"| E-book | {size / 1024 / 1024:.1f} MiB, last exported {when} |")
    else:
        rows.append("| E-book | not exported |")

    return rows


def text_rows(report: Report) -> list[str]:
    recognized = [page for page in report.pages if page.source == SOURCE_OCR and page.confidence is not None]
    confidences = [page.confidence for page in report.pages if page.confidence is not None]
    uncertain = sum(1 for page in recognized if page.confidence < UNCERTAIN_BELOW and (page.text or "").strip())
    edited = sum(1 for page in report.pages if page.source == SOURCE_USER_EDITED)
    mean = f"{sum(confidences) / len(confidences):.3f}" if confidences else "–"
    rows = [
        f"| Mean word confidence | {mean} |",
        f"| Uncertain pages | {uncertain} (recognized, confidence < {UNCERTAIN_BELOW}) |",
        f"| Edited pages | {edited} |",
    ]

    if report.sample_rates:
        character_rate, word_rate, characters = report.sample_rates
        rows.append(
            f"| OCR error rate (sample) | CER {character_rate:.1%}, WER {word_rate:.1%} over "
            f"{report.sample_corrected} of {report.sample_size} sample pages ({characters} characters) |"
        )
    elif report.sample_size:
        rows.append(f"| OCR error rate (sample) | none of the {report.sample_size} sample pages was corrected |")
    else:
        rows.append("| OCR error rate (sample) | no snapshot or sample in this run |")

    return rows


def stability_rows(report: Report) -> list[str]:
    memory = report.memory

    if memory:
        rows = [
            f"| Memory (total PSS) | peak {memory['peak_mib']:.0f} MiB, median {memory['median_mib']:.0f} MiB, "
            f"last {memory['last_mib']:.0f} MiB over {memory['samples']} samples |",
            f"| App processes | {memory['processes']} (each start of the app is a new process) |",
        ]
    else:
        rows = ["| Memory | not recorded (monitor.py did not run) |"]

    labels = {
        "crash": "Crashes",
        "anr": "ANRs (app not responding)",
        "start": "App process starts",
        "killed": "App process stopped by Android (force stop, update, low memory – reasons in events.tsv)",
        "died": "App process died",
        "error": "App errors (log)",
        "warning": "App warnings (log)",
        "monitor": "Monitor reconnects",
    }
    rows += [f"| {labels[kind]} | {report.events.get(kind, 0)} |" for kind in EVENT_KINDS]
    return rows


def plural(count: int, noun: str) -> str:
    return f"{count} {noun}" if count == 1 else f"{count} {noun}s"


def counts(counter: Counter, order: list[str]) -> str:
    present = [f"{name} {counter[name]}" for name in order if counter.get(name)]
    return ", ".join(present) or "none"
