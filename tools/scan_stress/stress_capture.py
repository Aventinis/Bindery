"""Takes many photos in a row on the scan screen and records the app's memory use (issue #5).

Open a book's scan screen on a connected device first, then run e.g.:

    python stress_capture.py --count 300 --output results.tsv

The script taps the shutter via adb, waits until each photo is stored (the counter on screen goes up) and
samples `dumpsys meminfo` at regular intervals. Each sample is one row of the tab-separated output.
"""

import argparse
import os
import shutil
import subprocess
import sys
import time
from pathlib import Path

from meminfo import COLUMNS, parse_app_summary
from ui import find_by_description, find_counter, parse_nodes

# The debug build (application id with .debug, see src/Bindery.App/Bindery.App.csproj).
PACKAGE = "io.github.aventinis.bindery.debug"
SHUTTER_DESCRIPTIONS = ["Capture", "Aufnehmen"]
COUNTER_MARKERS = ["photos", "Fotos"]


def main() -> int:
    arguments = parse_arguments()
    adb = Adb(find_adb(), arguments.package)

    shutter = find_by_description(parse_nodes(adb.dump_ui()), SHUTTER_DESCRIPTIONS)

    if shutter is None:
        print("The shutter button is not on screen - open a book's scan screen first.", file=sys.stderr)
        return 1

    start_count = read_photo_count(adb)

    if start_count is None:
        print("The capture counter is not on screen.", file=sys.stderr)
        return 1

    with open(arguments.output, "w", encoding="utf-8") as output:
        output.write("\t".join(["captures", "seconds", "photo_count", *COLUMNS]) + "\n")
        started = time.monotonic()
        write_sample(output, adb, 0, started, start_count)

        for capture in range(1, arguments.count + 1):
            adb.tap(*shutter.center)
            expected = start_count + capture

            if not wait_for_count(adb, expected, arguments.timeout):
                print(f"Capture {capture}: the counter did not reach {expected}.", file=sys.stderr)
                return 1

            if capture % arguments.sample_every == 0 or capture == arguments.count:
                write_sample(output, adb, capture, started, expected)
                print(f"{capture}/{arguments.count} captures", flush=True)

    return 0


def parse_arguments() -> argparse.Namespace:
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("--count", type=int, default=300, help="photos to take (default: 300)")
    parser.add_argument("--sample-every", type=int, default=25, help="captures between memory samples")
    parser.add_argument("--timeout", type=float, default=20.0, help="seconds to wait for one photo")
    parser.add_argument("--package", default=PACKAGE, help="Android package of the app")
    parser.add_argument("--output", type=Path, default=Path("results.tsv"), help="tab-separated results file")
    return parser.parse_args()


def find_adb() -> str:
    """Uses $ADB, then adb on the PATH, then the default Android SDK location."""
    candidates = [os.environ.get("ADB"), shutil.which("adb"), str(Path.home() / "Android/Sdk/platform-tools/adb")]

    for candidate in candidates:
        if candidate and Path(candidate).is_file():
            return candidate

    raise SystemExit("adb not found - set the ADB environment variable")


class Adb:
    """The few adb commands the stress test needs."""

    def __init__(self, executable: str, package: str):
        self._executable = executable
        self._package = package

    def shell(self, *command: str) -> str:
        result = subprocess.run([self._executable, "shell", *command], capture_output=True, text=True, check=True)
        return result.stdout

    def dump_ui(self) -> str:
        self.shell("uiautomator", "dump", "/sdcard/bindery-ui.xml")
        return self.shell("cat", "/sdcard/bindery-ui.xml")

    def tap(self, x: int, y: int) -> None:
        self.shell("input", "tap", str(x), str(y))

    def meminfo(self) -> dict[str, int]:
        return parse_app_summary(self.shell("dumpsys", "meminfo", self._package))


def read_photo_count(adb: Adb) -> int | None:
    nodes = parse_nodes(adb.dump_ui())

    for marker in COUNTER_MARKERS:
        counter = find_counter(nodes, marker)

        if counter is not None:
            return counter[0]

    return None


def wait_for_count(adb: Adb, expected: int, timeout: float) -> bool:
    deadline = time.monotonic() + timeout

    while time.monotonic() < deadline:
        if read_photo_count(adb) == expected:
            return True

    return False


def write_sample(output, adb: Adb, captures: int, started: float, photo_count: int) -> None:
    memory = adb.meminfo()
    values = [captures, round(time.monotonic() - started, 1), photo_count, *(memory.get(column, "") for column in COLUMNS)]
    output.write("\t".join(map(str, values)) + "\n")
    output.flush()


if __name__ == "__main__":
    sys.exit(main())
