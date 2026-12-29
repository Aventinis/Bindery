"""Records the app's memory use and every crash, ANR and app error while you run a book end to end (#17).

Start it before creating the book and stop it with Ctrl+C at the end:

    python3 monitor.py --run testbook

Memory goes to runs/<run>/memory.tsv (one sample every --interval seconds while the app runs), events to
runs/<run>/events.tsv. Starting it again with the same --run appends, so a run may span several sessions.
"""

import argparse
import subprocess
import sys
import threading
import time
from datetime import datetime

import siblings  # noqa: F401  (makes meminfo importable)
from device import PACKAGE, Device, find_adb
from logcat_events import classify, parse_line
from meminfo import COLUMNS
from run_files import EVENTS, MEMORY, append_row, run_directory

MEMORY_HEADER = ["time", "pid", *COLUMNS]
EVENTS_HEADER = ["time", "device_time", "kind", "message"]


def main() -> int:
    arguments = parse_arguments()
    device = Device(find_adb(), arguments.package, arguments.serial)
    directory = run_directory(arguments.run)
    events = EventLog(directory / EVENTS)
    stop = threading.Event()
    reader = threading.Thread(target=follow_log, args=(device, events, stop), daemon=True)
    reader.start()

    print(f"Recording into {directory} - stop with Ctrl+C.")

    try:
        while True:
            sample_memory(device, directory)
            time.sleep(arguments.interval)
    except KeyboardInterrupt:
        stop.set()
        print(f"\nStopped. Events this session: {events.describe()}")

    return 0


def parse_arguments() -> argparse.Namespace:
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("--run", required=True, help="name of the run (folder under runs/)")
    parser.add_argument("--interval", type=float, default=30.0, help="seconds between memory samples (default: 30)")
    parser.add_argument("--package", default=PACKAGE, help="Android package of the app")
    parser.add_argument("--serial", help="adb serial of the device if more than one is connected")
    return parser.parse_args()


def now() -> str:
    return datetime.now().astimezone().isoformat(timespec="seconds")


def sample_memory(device: Device, directory) -> None:
    """Writes one memory sample if the app runs; prints a status line either way."""
    try:
        pid = device.pid()

        if pid is None:
            print(f"{now()}  app not running")
            return

        memory = device.meminfo()
    except (subprocess.CalledProcessError, ValueError, OSError) as error:
        print(f"{now()}  no sample: {error}", file=sys.stderr)
        return

    append_row(directory / MEMORY, MEMORY_HEADER, [now(), pid, *(memory.get(column, "") for column in COLUMNS)])
    print(f"{now()}  PSS {memory.get('total_pss_kib', 0) / 1024:.0f} MiB")


class EventLog:
    """Appends events to the run's events file and counts them per kind for the session."""

    def __init__(self, path):
        self._path = path
        self._lock = threading.Lock()
        self._counts: dict[str, int] = {}

    def add(self, device_time: str, kind: str, message: str) -> None:
        with self._lock:
            append_row(self._path, EVENTS_HEADER, [now(), device_time, kind, message])
            self._counts[kind] = self._counts.get(kind, 0) + 1

        if kind not in ("warning", "start"):
            print(f"{now()}  {kind.upper()}: {message}")

    def describe(self) -> str:
        with self._lock:
            return ", ".join(f"{kind} {count}" for kind, count in sorted(self._counts.items())) or "none"


def follow_log(device: Device, events: EventLog, stop: threading.Event) -> None:
    """Reads the device log until stopped; starts logcat again if the connection drops."""
    while not stop.is_set():
        process = device.start_logcat()

        try:
            for line in process.stdout:
                if stop.is_set():
                    break

                parsed = parse_line(line)
                event = classify(parsed, device.package) if parsed else None

                if event:
                    events.add(event.timestamp, event.kind, event.message)
        finally:
            process.terminate()

        if not stop.is_set():
            events.add("", "monitor", "logcat ended (device disconnected?) - reconnecting")
            stop.wait(5)


if __name__ == "__main__":
    sys.exit(main())
