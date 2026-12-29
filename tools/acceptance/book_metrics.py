"""Calculations of the acceptance report, free of adb and files so they can be tested."""

import random
import statistics
from collections import Counter

import siblings  # noqa: F401  (makes metrics importable)
from metrics import levenshtein, normalize

HEADING_MARKER = "# "
SIDE_LABELS = {0: "", 1: " · left", 2: " · right"}


def active_seconds(timestamps_ms: list[int], max_gap_ms: int) -> float:
    """Time between the first and last timestamp without the gaps longer than max_gap_ms (pauses)."""
    ordered = sorted(timestamps_ms)
    gaps = (later - earlier for earlier, later in zip(ordered, ordered[1:]))
    return sum(gap for gap in gaps if gap <= max_gap_ms) / 1000


def pause_count(timestamps_ms: list[int], max_gap_ms: int) -> int:
    """Number of gaps longer than max_gap_ms."""
    ordered = sorted(timestamps_ms)
    return sum(1 for earlier, later in zip(ordered, ordered[1:]) if later - earlier > max_gap_ms)


def normalize_page_text(text: str) -> str:
    """A page text for comparison: heading markers and blank lines of the edited format gone, quotes, dashes
    and whitespace folded as in the OCR benchmark."""
    lines = (line[len(HEADING_MARKER):] if line.startswith(HEADING_MARKER) else line for line in text.splitlines())
    return normalize(" ".join(lines))


def error_rates(pairs: list[tuple[str, str]]) -> tuple[float, float, int]:
    """Character and word error rate over all (reference, recognized) pairs together, and the reference
    length in characters. Each edit counts the same, whichever page it is on."""
    character_edits = 0
    characters = 0
    word_edits = 0
    words = 0

    for reference, recognized in pairs:
        expected = normalize_page_text(reference)
        actual = normalize_page_text(recognized)
        character_edits += levenshtein(expected, actual)
        characters += len(expected)
        word_edits += levenshtein(expected.split(), actual.split())
        words += len(expected.split())

    return character_edits / max(characters, 1), word_edits / max(words, 1), characters


def choose_sample(candidates: list[str], count: int, seed: int) -> list[str]:
    """count of the candidates at random (repeatable with the seed), in their original order."""
    if count >= len(candidates):
        return list(candidates)

    chosen = set(random.Random(seed).sample(candidates, count))
    return [candidate for candidate in candidates if candidate in chosen]


def place(position: int, side: int) -> str:
    """Where a page is, as the app shows it: "Photo 13 · left" (positions count from 0)."""
    return f"Photo {position + 1}{SIDE_LABELS.get(side, '')}"


def memory_summary(rows: list[dict[str, str]]) -> dict[str, float]:
    """Peak, median and last total PSS in MiB and the number of app processes over the memory samples."""
    values = [int(row["total_pss_kib"]) / 1024 for row in rows if row.get("total_pss_kib")]

    if not values:
        return {}

    return {
        "samples": len(values),
        "peak_mib": max(values),
        "median_mib": statistics.median(values),
        "last_mib": values[-1],
        "processes": len({row["pid"] for row in rows if row.get("pid")}),
    }


def event_counts(rows: list[dict[str, str]]) -> Counter:
    return Counter(row["kind"] for row in rows)


def format_duration(seconds: float) -> str:
    """"2 h 05 min", "12 min 30 s" or "45 s"."""
    total = round(seconds)
    hours, rest = divmod(total, 3600)
    minutes, secs = divmod(rest, 60)

    if hours:
        return f"{hours} h {minutes:02d} min"

    if minutes:
        return f"{minutes} min {secs:02d} s"

    return f"{secs} s"
