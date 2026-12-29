"""Works out the version of a release build for the release workflow (.github/workflows/release.yml).

The version of the next release is ApplicationDisplayVersion in the app's project file. A build gets:

- pre-release (a push to dev):  name 0.2.0-dev.14, tag v0.2.0-dev.14
- release (a tag v0.2.0):       name 0.2.0, tag v0.2.0 – the tag must match the project file
- check (a pull request):       name 0.2.0-check.14, nothing is published

The version code is the workflow's run number, which only grows, so every published APK installs over the
one before. See docs/releasing.md.

    python3 release_version.py --mode prerelease --run-number 14 --project src/Bindery.App/Bindery.App.csproj

Writes name=, code=, tag=, prerelease= and notes_start= lines to $GITHUB_OUTPUT (or prints them).
"""

import argparse
import os
import re
import subprocess
import sys
import xml.etree.ElementTree as ElementTree
from dataclasses import dataclass
from pathlib import Path

MODES = ("prerelease", "release", "check")
_VERSION = re.compile(r"^(\d+)\.(\d+)\.(\d+)$")


class ReleaseError(Exception):
    """A build that must not be published, with the reason for the maintainer."""


@dataclass(frozen=True)
class ReleaseVersion:
    name: str
    code: int
    tag: str
    prerelease: bool
    notes_start: str

    def outputs(self) -> list[str]:
        return [
            f"name={self.name}",
            f"code={self.code}",
            f"tag={self.tag}",
            f"prerelease={str(self.prerelease).lower()}",
            f"notes_start={self.notes_start}",
        ]


def parse_version(text: str) -> tuple[int, int, int]:
    match = _VERSION.match(text.strip())

    if match is None:
        raise ReleaseError(f"'{text}' is not a version like 1.2.3")

    return int(match[1]), int(match[2]), int(match[3])


def project_version(project_file: Path) -> str:
    """ApplicationDisplayVersion of the project file (the unconditional one)."""
    root = ElementTree.parse(project_file).getroot()

    for group in root.iter("PropertyGroup"):
        if group.get("Condition"):
            continue

        element = group.find("ApplicationDisplayVersion")

        if element is not None and element.text:
            return element.text.strip()

    raise ReleaseError(f"{project_file} has no ApplicationDisplayVersion")


def release_tags(tags: list[str]) -> list[str]:
    """The tags of stable releases (vX.Y.Z), oldest version first."""
    stable = [tag for tag in tags if tag.startswith("v") and _VERSION.match(tag[1:])]
    return sorted(stable, key=lambda tag: parse_version(tag[1:]))


def previous_release(version: str, tags: list[str]) -> str:
    """The tag of the newest stable release before this version, or '' for the first release."""
    current = parse_version(version)
    earlier = [tag for tag in release_tags(tags) if parse_version(tag[1:]) < current]
    return earlier[-1] if earlier else ""


def compute(mode: str, version: str, run_number: int, tags: list[str], ref_name: str = "") -> ReleaseVersion:
    parse_version(version)

    if run_number < 1:
        raise ReleaseError(f"the run number must be positive, not {run_number}")

    if mode == "release":
        return _release(version, run_number, tags, ref_name)

    if mode == "prerelease":
        return _prerelease(version, run_number, tags)

    if mode == "check":
        name = f"{version}-check.{run_number}"
        return ReleaseVersion(name, run_number, f"v{name}", True, "")

    raise ReleaseError(f"unknown mode '{mode}'")


def _release(version: str, run_number: int, tags: list[str], ref_name: str) -> ReleaseVersion:
    tag = f"v{version}"

    if ref_name != tag:
        raise ReleaseError(
            f"the tag {ref_name or '(none)'} does not match the version {version} in the project file - "
            f"tag the release PR's merge on main with {tag}"
        )

    return ReleaseVersion(version, run_number, tag, False, previous_release(version, tags))


def _prerelease(version: str, run_number: int, tags: list[str]) -> ReleaseVersion:
    newest = release_tags(tags)

    if newest and parse_version(newest[-1][1:]) >= parse_version(version):
        raise ReleaseError(
            f"{newest[-1]} is already released - raise ApplicationDisplayVersion in "
            f"src/Bindery.App/Bindery.App.csproj above {newest[-1][1:]} on dev"
        )

    name = f"{version}-dev.{run_number}"
    return ReleaseVersion(name, run_number, f"v{name}", True, "")


def git_tags() -> list[str]:
    result = subprocess.run(["git", "tag", "--list", "v*"], capture_output=True, text=True, check=True)
    return result.stdout.split()


def write_outputs(lines: list[str]) -> None:
    target = os.environ.get("GITHUB_OUTPUT")

    if not target:
        print("\n".join(lines))
        return

    with open(target, "a", encoding="utf-8") as output:
        output.write("\n".join(lines) + "\n")


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("--mode", required=True, choices=MODES)
    parser.add_argument("--run-number", required=True, type=int)
    parser.add_argument("--project", required=True, type=Path, help="the app's .csproj")
    parser.add_argument("--ref-name", default="", help="the pushed tag (mode release)")
    arguments = parser.parse_args()

    try:
        version = project_version(arguments.project)
        release = compute(arguments.mode, version, arguments.run_number, git_tags(), arguments.ref_name)
    except ReleaseError as error:
        print(f"::error::{error}", file=sys.stderr)
        return 1

    write_outputs(release.outputs())
    print(f"Version {release.name} (code {release.code}, tag {release.tag})")
    return 0


if __name__ == "__main__":
    sys.exit(main())
