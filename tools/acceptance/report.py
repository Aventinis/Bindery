"""Reads the book of an acceptance run from the phone and writes the figures for issue #17.

    python3 report.py snapshot --run testbook --book "Title"   # after text recognition, before correcting
    python3 report.py sample --run testbook                    # the pages to correct completely
    python3 report.py summary --run testbook                   # at the end: runs/<run>/summary.md

The snapshot keeps the recognized texts, because correcting a page replaces its text in the app; the sample
pages compared with their corrected text give the rough OCR error rate. Everything stays in runs/<run>/
(gitignored) - the summary holds figures only, no book text.
"""

import argparse
import json
import sys
import time
from datetime import datetime
from pathlib import Path

from book_database import ROLE_TEXT, SOURCE_OCR, STATE_COMPLETED, connect, find_book, load_pages
from book_metrics import choose_sample, place
from device import PACKAGE, Device, find_adb, pull_database
from run_files import DATABASE_DIRECTORY, SAMPLE, SNAPSHOT, SUMMARY, run_directory
from summary_report import collect, render

MIN_SAMPLE_CHARACTERS = 300


def main() -> int:
    arguments = parse_arguments()
    directory = run_directory(arguments.run)
    return arguments.handler(arguments, directory)


def parse_arguments() -> argparse.Namespace:
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("--package", default=PACKAGE, help="Android package of the app")
    parser.add_argument("--serial", help="adb serial of the device if more than one is connected")
    commands = parser.add_subparsers(required=True)

    snapshot = commands.add_parser("snapshot", help="keep the recognized texts before correcting")
    snapshot.add_argument("--run", required=True)
    snapshot.add_argument("--book", required=True, help="title or id of the book")
    snapshot.set_defaults(handler=take_snapshot)

    sample = commands.add_parser("sample", help="choose the pages to correct completely")
    sample.add_argument("--run", required=True)
    sample.add_argument("--count", type=int, default=10, help="pages in the sample (default: 10)")
    sample.add_argument("--new", action="store_true", help="choose again instead of showing the stored sample")
    sample.set_defaults(handler=choose_pages)

    summary = commands.add_parser("summary", help="write the figures of the run to summary.md")
    summary.add_argument("--run", required=True)
    summary.add_argument("--book", help="title or id; defaults to the book of the snapshot")
    summary.set_defaults(handler=write_summary)

    return parser.parse_args()


def device_of(arguments: argparse.Namespace) -> Device:
    return Device(find_adb(), arguments.package, arguments.serial)


def take_snapshot(arguments: argparse.Namespace, directory: Path) -> int:
    database = pull_database(device_of(arguments), directory / DATABASE_DIRECTORY)

    with connect(database) as connection:
        book = find_book(connection, arguments.book)
        pages = load_pages(connection, book.id)

    unfinished = [page for page in pages if page.state != STATE_COMPLETED]
    snapshot = {
        "book": {"id": book.id, "title": book.title},
        "taken_at": datetime.now().astimezone().isoformat(timespec="seconds"),
        "pages": [
            {
                "id": page.id,
                "position": page.position,
                "side": page.side,
                "role": page.role,
                "state": page.state,
                "source": page.source,
                "confidence": page.confidence,
                "text": page.text,
            }
            for page in pages
        ],
    }
    (directory / SNAPSHOT).write_text(json.dumps(snapshot, ensure_ascii=False, indent=1), encoding="utf-8")

    print(f"Kept the texts of {len(pages)} pages in {directory / SNAPSHOT}.")

    if unfinished:
        print(f"Note: {len(unfinished)} pages are not recognized yet - take the snapshot again once they are.")

    return 0


def choose_pages(arguments: argparse.Namespace, directory: Path) -> int:
    snapshot = read_snapshot(directory)
    pages = {page["id"]: page for page in snapshot["pages"]}
    stored = directory / SAMPLE

    if stored.exists() and not arguments.new:
        sample = json.loads(stored.read_text(encoding="utf-8"))
    else:
        candidates = [page["id"] for page in snapshot["pages"] if is_sample_candidate(page)]
        seed = int(time.time())
        sample = {"seed": seed, "pages": choose_sample(candidates, arguments.count, seed)}
        stored.write_text(json.dumps(sample, indent=1), encoding="utf-8")

    print("Correct these pages completely in the review (every character, as printed):")

    for page_id in sample["pages"]:
        page = pages[page_id]
        print(f"  {place(page['position'], page['side'])}")

    return 0


def is_sample_candidate(page: dict) -> bool:
    """A recognized text page with enough text to count."""
    return (
        page["role"] == ROLE_TEXT
        and page["state"] == STATE_COMPLETED
        and page["source"] == SOURCE_OCR
        and len((page["text"] or "").strip()) >= MIN_SAMPLE_CHARACTERS
    )


def write_summary(arguments: argparse.Namespace, directory: Path) -> int:
    snapshot = read_snapshot(directory, required=False)
    key = arguments.book or (snapshot["book"]["id"] if snapshot else None)

    if key is None:
        raise SystemExit("No snapshot in this run - pass --book.")

    device = device_of(arguments)
    database = pull_database(device, directory / DATABASE_DIRECTORY)
    report = collect(device, database, key, directory, snapshot)
    text = render(arguments.run, report)
    (directory / SUMMARY).write_text(text, encoding="utf-8")

    print(text)
    print(f"Written to {directory / SUMMARY}.")
    return 0


def read_snapshot(directory: Path, required: bool = True) -> dict | None:
    path = directory / SNAPSHOT

    if not path.exists():
        if required:
            raise SystemExit("No snapshot in this run yet - run 'report.py snapshot' first.")

        return None

    return json.loads(path.read_text(encoding="utf-8"))


if __name__ == "__main__":
    sys.exit(main())
