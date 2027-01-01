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
  2048-keystone5   like 2048 but seen at an angle from the left (perspective): the lines fan out towards the
  2048-keystone10  right, the top edge rising and the bottom edge falling, 5/10/15 degrees apart – measures
  2048-keystone15  how recognition copes with the keystone of handheld shots (#32)
  2048-curl2     like 2048 but the lines bend near the right edge as if the page curled into the gutter: from
  2048-curl4     60 % of the width on, the top and bottom lines move apart by up to 2/4 % of the page height
                 at the edge, the middle line stays straight (#32)
"""

import argparse
import math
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
    keystone_degrees: float = 0
    """Angle between the top and the bottom edge after a perspective distortion that shortens the left edge."""
    curl: float = 0
    """How far the top and bottom lines move at the right edge, as a fraction of the page height."""


VARIANTS = {
    "full": Variant(),
    "2048": Variant(max_side=2048),
    "2048-sideways": Variant(max_side=2048, sideways=True),
    "2048-skew5": Variant(max_side=2048, skew_degrees=5),
    "2048-skew-5": Variant(max_side=2048, skew_degrees=-5),
    "2048-keystone5": Variant(max_side=2048, keystone_degrees=5),
    "2048-keystone10": Variant(max_side=2048, keystone_degrees=10),
    "2048-keystone15": Variant(max_side=2048, keystone_degrees=15),
    "2048-curl2": Variant(max_side=2048, curl=0.02),
    "2048-curl4": Variant(max_side=2048, curl=0.04),
}

CURL_START = 0.6
"""Where the curl starts, as a fraction of the page width; it grows with the square of the distance from here."""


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

    if variant.keystone_degrees:
        command += _keystone(variant.keystone_degrees)

    if variant.curl:
        command += _curl(variant.curl)

    command += ["-quality", "95", str(target)]
    return command


def _skew(sample: Sample, degrees: float) -> list[str]:
    """Turns the upright photo around the centre of the page; the uncovered corners repeat the edge pixels.

    ImageMagick turns clockwise for positive angles, which makes lines fall to the right, hence the minus.
    """
    left, top, right, bottom = sample.crop or (0.0, 0.0, 1.0, 1.0)
    centre = f"%[fx:{(left + right) / 2}*w],%[fx:{(top + bottom) / 2}*h]"
    return ["-virtual-pixel", "edge", "-distort", "SRT", f"{centre} 1 {-degrees:g}"]


def _keystone(degrees: float) -> list[str]:
    """Shortens the left edge of the cropped page so the top edge rises and the bottom edge falls by half the angle.

    The right edge keeps its place; the corners on the left move inwards by the same amount, so the page looks
    photographed at an angle from the left. The uncovered corners repeat the edge pixels.
    """
    tangent = f"{math.tan(math.radians(degrees / 2)):.6f}"
    pairs = [
        ("0,0", f"0,%[fx:w*{tangent}]"),
        ("%[fx:w],0", "%[fx:w],0"),
        ("%[fx:w],%[fx:h]", "%[fx:w],%[fx:h]"),
        ("0,%[fx:h]", f"0,%[fx:h-w*{tangent}]"),
    ]
    corners = "  ".join(f"{source} {target}" for source, target in pairs)
    return ["-virtual-pixel", "edge", "-distort", "Perspective", corners]


def _curl(amount: float) -> list[str]:
    """Bends the lines near the right edge: each row moves away from the middle in proportion to its distance from
    it and to the square of how far the column lies beyond CURL_START, reaching ``amount`` of the height at the
    corners. Pixels from outside the page repeat the edge."""
    expression = (
        f"xx=i/w; bend=(xx>{CURL_START})?pow((xx-{CURL_START})/{1 - CURL_START:.6f},2):0; "
        f"p{{i,j+{amount}*h*bend*(2*j/h-1)}}"
    )
    return ["-virtual-pixel", "edge", "-fx", expression]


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
