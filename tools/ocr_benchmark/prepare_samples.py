"""Prepares benchmark photos for the OCR lab: upright, cropped to the main page, in several variants.

Preparation happens here instead of in the app so that the memory peak measured on the device belongs to the
OCR engine alone. Requires ImageMagick 7 (`magick`) on the PATH.

Variants (one folder each below the output directory):
  full           upright and cropped, original resolution
  2048           upright and cropped, longest side at most 2048 px
  2048-sideways  like 2048 but turned back to the orientation of the photo (only rotated samples) –
                 shows whether an engine copes with pages that are not upright
  2048-skew5     like 2048 but the photo is turned around the page centre before cropping, so that the
  2048-skew-5    lines rise (5) or fall (-5) by 5 degrees to the right – measures page preparation (#8)
"""

import argparse
import shutil
import subprocess
import sys
from dataclasses import dataclass
from pathlib import Path

from manifest import Sample, read_manifest

BENCHMARK_DIRECTORY = Path(__file__).resolve().parent


@dataclass(frozen=True)
class Variant:
    """How the images of one variant folder are made."""

    max_side: int | None = None
    sideways: bool = False
    skew_degrees: float = 0
    """Slant of the lines after preparation; positive when they rise to the right."""


VARIANTS = {
    "full": Variant(),
    "2048": Variant(max_side=2048),
    "2048-sideways": Variant(max_side=2048, sideways=True),
    "2048-skew5": Variant(max_side=2048, skew_degrees=5),
    "2048-skew-5": Variant(max_side=2048, skew_degrees=-5),
}


def build_command(source: Path, target: Path, sample: Sample, variant: Variant) -> list[str]:
    """Builds the ImageMagick command for one sample and variant."""
    command = ["magick", str(source), "-auto-orient"]

    if sample.rotation:
        command += ["-rotate", str(sample.rotation)]

    if variant.skew_degrees:
        command += _skew(sample, variant.skew_degrees)

    if sample.crop:
        left, top, right, bottom = sample.crop
        width = (right - left) * 100
        height = (bottom - top) * 100
        command += ["-crop", f"{width:.2f}%x{height:.2f}%+%[fx:{left}*w]+%[fx:{top}*h]", "+repage"]

    if variant.sideways and sample.rotation:
        command += ["-rotate", str(360 - sample.rotation)]

    if variant.max_side:
        command += ["-resize", f"{variant.max_side}x{variant.max_side}>"]

    command += ["-quality", "95", str(target)]
    return command


def _skew(sample: Sample, degrees: float) -> list[str]:
    """Turns the upright photo around the centre of the page; the uncovered corners repeat the edge pixels.

    ImageMagick turns clockwise for positive angles, which makes lines fall to the right, hence the minus.
    """
    left, top, right, bottom = sample.crop or (0.0, 0.0, 1.0, 1.0)
    centre = f"%[fx:{(left + right) / 2}*w],%[fx:{(top + bottom) / 2}*h]"
    return ["-virtual-pixel", "edge", "-distort", "SRT", f"{centre} 1 {-degrees:g}"]


def prepare(samples_directory: Path, output_directory: Path) -> int:
    samples = read_manifest(samples_directory / "manifest.tsv")
    count = 0

    for name, variant in VARIANTS.items():
        variant_directory = output_directory / name
        variant_directory.mkdir(parents=True, exist_ok=True)

        for sample in samples:
            if variant.sideways and not sample.rotation:
                continue

            source = samples_directory / f"{sample.name}.jpg"
            target = variant_directory / f"{sample.name}.jpg"
            subprocess.run(build_command(source, target, sample, variant), check=True)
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
