"""Prepares benchmark photos for the OCR lab: upright, cropped to the main page, in several variants.

Preparation happens here instead of in the app so that the memory peak measured on the device belongs to the
OCR engine alone. Requires ImageMagick 7 (`magick`) on the PATH.

Variants (one folder each below the output directory):
  full           upright and cropped, original resolution
  2048           upright and cropped, longest side at most 2048 px
  2048-sideways  like 2048 but turned back to the orientation of the photo (only rotated samples) –
                 shows whether an engine copes with pages that are not upright
"""

import argparse
import shutil
import subprocess
import sys
from pathlib import Path

from manifest import Sample, read_manifest

BENCHMARK_DIRECTORY = Path(__file__).resolve().parent


def build_command(source: Path, target: Path, sample: Sample, max_side: int | None, sideways: bool) -> list[str]:
    """Builds the ImageMagick command for one sample and variant."""
    command = ["magick", str(source), "-auto-orient"]

    if sample.rotation:
        command += ["-rotate", str(sample.rotation)]

    if sample.crop:
        left, top, right, bottom = sample.crop
        width = (right - left) * 100
        height = (bottom - top) * 100
        command += ["-crop", f"{width:.2f}%x{height:.2f}%+%[fx:{left}*w]+%[fx:{top}*h]", "+repage"]

    if sideways and sample.rotation:
        command += ["-rotate", str(360 - sample.rotation)]

    if max_side:
        command += ["-resize", f"{max_side}x{max_side}>"]

    command += ["-quality", "95", str(target)]
    return command


def prepare(samples_directory: Path, output_directory: Path) -> int:
    samples = read_manifest(samples_directory / "manifest.tsv")
    variants = {"full": (None, False), "2048": (2048, False), "2048-sideways": (2048, True)}
    count = 0

    for variant, (max_side, sideways) in variants.items():
        variant_directory = output_directory / variant
        variant_directory.mkdir(parents=True, exist_ok=True)

        for sample in samples:
            if sideways and not sample.rotation:
                continue

            source = samples_directory / f"{sample.name}.jpg"
            target = variant_directory / f"{sample.name}.jpg"
            subprocess.run(build_command(source, target, sample, max_side, sideways), check=True)
            count += 1

    return count


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("--samples", type=Path, default=BENCHMARK_DIRECTORY / "samples")
    parser.add_argument("--output", type=Path, default=BENCHMARK_DIRECTORY / "prepared")
    arguments = parser.parse_args()

    if shutil.which("magick") is None:
        print("ImageMagick 7 ('magick') is required.", file=sys.stderr)
        return 1

    count = prepare(arguments.samples, arguments.output)
    print(f"Prepared {count} images in {arguments.output}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
