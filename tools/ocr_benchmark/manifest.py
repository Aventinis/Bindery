"""Reads the sample manifest (samples/manifest.tsv) shared by the preparation and evaluation scripts."""

from dataclasses import dataclass
from pathlib import Path


@dataclass(frozen=True)
class Sample:
    """One benchmark photo and how to turn it into an upright, cropped page."""

    name: str
    rotation: int
    crop: tuple[float, float, float, float] | None
    reference: str | None


def parse_manifest(text: str) -> list[Sample]:
    """Parses tab-separated lines: sample, rotation (clockwise degrees), crop or '-', reference or '-'."""
    samples = []

    for line_number, line in enumerate(text.splitlines(), start=1):
        if not line.strip() or line.lstrip().startswith("#"):
            continue

        fields = line.split("\t")

        if len(fields) != 4:
            raise ValueError(f"manifest line {line_number}: expected 4 tab-separated fields, got {len(fields)}")

        name, rotation, crop, reference = (field.strip() for field in fields)
        samples.append(Sample(name, _parse_rotation(rotation, line_number), _parse_crop(crop, line_number),
                              None if reference == "-" else reference))

    return samples


def read_manifest(path: Path) -> list[Sample]:
    return parse_manifest(path.read_text(encoding="utf-8"))


def _parse_rotation(value: str, line_number: int) -> int:
    rotation = int(value)

    if rotation not in (0, 90, 180, 270):
        raise ValueError(f"manifest line {line_number}: rotation must be 0, 90, 180 or 270")

    return rotation


def _parse_crop(value: str, line_number: int) -> tuple[float, float, float, float] | None:
    if value == "-":
        return None

    parts = [float(part) for part in value.split(",")]

    if len(parts) != 4:
        raise ValueError(f"manifest line {line_number}: crop needs left,top,right,bottom")

    left, top, right, bottom = parts

    if not (0 <= left < right <= 1 and 0 <= top < bottom <= 1):
        raise ValueError(f"manifest line {line_number}: crop fractions must satisfy 0 <= left < right <= 1")

    return left, top, right, bottom
