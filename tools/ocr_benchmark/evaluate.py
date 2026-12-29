"""Compares OCR lab runs against reference transcriptions and prints Markdown tables.

Expected layout (pull the runs with `adb pull`, see README.md):
  references/{reference}.txt                      reference transcriptions (gitignored)
  runs/{engine}/{variant}/{sample}.txt            recognized text per sample
  runs/{engine}/results.tsv                       timing and memory written by the OCR lab
  samples/manifest.tsv                            maps samples to references
"""

import argparse
import csv
import statistics
import sys
from dataclasses import dataclass
from pathlib import Path

from manifest import read_manifest
from metrics import character_error_rate, special_character_recall, word_error_rate, word_recall

BENCHMARK_DIRECTORY = Path(__file__).resolve().parent


@dataclass(frozen=True)
class SampleScore:
    engine: str
    variant: str
    sample: str
    cer: float | None
    wer: float | None
    recall: float | None
    special_recall: float | None
    milliseconds: int
    peak_mib: float


def score_runs(runs_directory: Path, references_directory: Path, manifest_path: Path) -> list[SampleScore]:
    references = {sample.name: sample.reference for sample in read_manifest(manifest_path)}
    scores = []

    for results_path in sorted(runs_directory.glob("*/results.tsv")):
        with results_path.open(encoding="utf-8", newline="") as results_file:
            for row in csv.DictReader(results_file, delimiter="\t"):
                scores.append(_score_row(row, results_path.parent, references, references_directory))

    return scores


def _score_row(row: dict, engine_directory: Path, references: dict, references_directory: Path) -> SampleScore:
    reference_name = references.get(row["sample"])
    cer = wer = recall = special = None

    if reference_name:
        reference = (references_directory / f"{reference_name}.txt").read_text(encoding="utf-8")
        hypothesis = (engine_directory / row["variant"] / f"{row['sample']}.txt").read_text(encoding="utf-8")
        cer = character_error_rate(reference, hypothesis)
        wer = word_error_rate(reference, hypothesis)
        recall = word_recall(reference, hypothesis)
        special = special_character_recall(reference, hypothesis)

    return SampleScore(row["engine"], row["variant"], row["sample"], cer, wer, recall, special,
                       int(row["milliseconds"]), int(row["vm_hwm_kib"]) / 1024)


def _mean(values: list[float | None]) -> float | None:
    present = [value for value in values if value is not None]
    return statistics.fmean(present) if present else None


def _percent(value: float | None) -> str:
    return "–" if value is None else f"{value * 100:.1f} %"


def summary_table(scores: list[SampleScore]) -> str:
    """One row per engine and variant: mean error rates over samples with a reference, speed and memory."""
    lines = [
        "| Engine | Variant | CER | WER | Word recall | Umlaut/ß recall | Median time | Max. peak RSS |",
        "|---|---|---|---|---|---|---|---|",
    ]
    groups = sorted({(score.engine, score.variant) for score in scores})

    for engine, variant in groups:
        group = [score for score in scores if score.engine == engine and score.variant == variant]
        lines.append(
            f"| {engine} | {variant} | {_percent(_mean([s.cer for s in group]))} "
            f"| {_percent(_mean([s.wer for s in group]))} | {_percent(_mean([s.recall for s in group]))} "
            f"| {_percent(_mean([s.special_recall for s in group]))} "
            f"| {statistics.median(s.milliseconds for s in group):.0f} ms "
            f"| {max(s.peak_mib for s in group):.0f} MiB |")

    return "\n".join(lines)


def detail_table(scores: list[SampleScore]) -> str:
    """One row per sample, for spotting outliers."""
    lines = ["| Engine | Variant | Sample | CER | WER | Word recall | Time |", "|---|---|---|---|---|---|---|"]

    for score in sorted(scores, key=lambda item: (item.engine, item.variant, item.sample)):
        lines.append(f"| {score.engine} | {score.variant} | {score.sample} | {_percent(score.cer)} "
                     f"| {_percent(score.wer)} | {_percent(score.recall)} | {score.milliseconds} ms |")

    return "\n".join(lines)


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("--runs", type=Path, default=BENCHMARK_DIRECTORY / "runs")
    parser.add_argument("--references", type=Path, default=BENCHMARK_DIRECTORY / "references")
    parser.add_argument("--manifest", type=Path, default=BENCHMARK_DIRECTORY / "samples" / "manifest.tsv")
    parser.add_argument("--details", action="store_true", help="also print one row per sample")
    arguments = parser.parse_args()

    scores = score_runs(arguments.runs, arguments.references, arguments.manifest)

    if not scores:
        print(f"No results found in {arguments.runs}", file=sys.stderr)
        return 1

    print(summary_table(scores))

    if arguments.details:
        print()
        print(detail_table(scores))

    return 0


if __name__ == "__main__":
    sys.exit(main())
