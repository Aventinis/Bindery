"""Where an acceptance run keeps its files: runs/<name>/ next to this script (gitignored, never committed -
the snapshot holds book text)."""

import csv
from pathlib import Path

RUNS = Path(__file__).resolve().parent / "runs"

MEMORY = "memory.tsv"
EVENTS = "events.tsv"
SNAPSHOT = "snapshot.json"
SAMPLE = "sample.json"
SUMMARY = "summary.md"
DATABASE_DIRECTORY = "db"


def run_directory(name: str) -> Path:
    if not name or "/" in name or "\\" in name or name.startswith("."):
        raise SystemExit(f"'{name}' is not a usable run name - use letters, digits and dashes")

    directory = RUNS / name
    directory.mkdir(parents=True, exist_ok=True)
    return directory


def append_row(path: Path, header: list[str], values: list) -> None:
    """Appends a row to a tab-separated file, writing the header first if the file is new."""
    is_new = not path.exists() or path.stat().st_size == 0

    with open(path, "a", encoding="utf-8", newline="") as output:
        writer = csv.writer(output, delimiter="\t", lineterminator="\n")

        if is_new:
            writer.writerow(header)

        writer.writerow(values)


def read_rows(path: Path) -> list[dict[str, str]]:
    if not path.exists():
        return []

    with open(path, encoding="utf-8", newline="") as source:
        return list(csv.DictReader(source, delimiter="\t"))
