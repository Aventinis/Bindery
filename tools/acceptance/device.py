"""The adb commands the acceptance tools need: memory, logcat and files of the app (debug builds only)."""

import os
import shlex
import shutil
import subprocess
from pathlib import Path

import siblings  # noqa: F401  (makes meminfo importable)
from meminfo import parse_app_summary

# The debug build: run-as, which copies the database, only works with debuggable apps.
PACKAGE = "io.github.aventinis.bindery.debug"
DATABASE = "files/bindery.db"


def find_adb() -> str:
    """Uses $ADB, then adb on the PATH, then the default Android SDK location."""
    candidates = [os.environ.get("ADB"), shutil.which("adb"), str(Path.home() / "Android/Sdk/platform-tools/adb")]

    for candidate in candidates:
        if candidate and Path(candidate).is_file():
            return candidate

    raise SystemExit("adb not found - set the ADB environment variable")


class Device:
    """One connected phone (the only one, or the one with the given serial) and the app on it."""

    def __init__(self, adb: str, package: str = PACKAGE, serial: str | None = None):
        self._adb = adb
        self.package = package
        self._serial = serial

    def command(self, *arguments: str) -> list[str]:
        """The full adb command line for the device."""
        serial = ["-s", self._serial] if self._serial else []
        return [self._adb, *serial, *arguments]

    def shell(self, *command: str) -> str:
        result = subprocess.run(self.command("shell", *command), capture_output=True, text=True, check=True)
        return result.stdout

    def pid(self) -> int | None:
        """Process id of the app, or None while it is not running."""
        result = subprocess.run(self.command("shell", "pidof", self.package), capture_output=True, text=True)
        output = result.stdout.split()
        return int(output[0]) if result.returncode == 0 and output else None

    def meminfo(self) -> dict[str, int]:
        return parse_app_summary(self.shell("dumpsys", "meminfo", self.package))

    def app_file_exists(self, relative: str) -> bool:
        result = subprocess.run(
            self.command("shell", "run-as", self.package, "test", "-f", relative),
            capture_output=True,
            text=True,
        )
        return result.returncode == 0

    def copy_app_file(self, relative: str, destination: Path) -> bool:
        """Copies a file of the app's data directory; False if it does not exist."""
        if not self.app_file_exists(relative):
            return False

        with open(destination, "wb") as output:
            subprocess.run(self.command("exec-out", "run-as", self.package, "cat", relative), stdout=output, check=True)

        return True

    def stat_app_file(self, relative: str) -> tuple[int, int] | None:
        """Size in bytes and modification time (Unix seconds) of a file of the app, or None."""
        # adb joins the arguments into one command line for the phone's shell, so the format is quoted.
        remote = f"run-as {shlex.quote(self.package)} stat -c '%s %Y' {shlex.quote(relative)}"
        result = subprocess.run(self.command("shell", remote), capture_output=True, text=True)
        parts = result.stdout.split()

        if result.returncode != 0 or len(parts) != 2:
            return None

        return int(parts[0]), int(parts[1])

    def start_logcat(self) -> subprocess.Popen:
        """Follows the device log from now on (main, system, crash and event buffers)."""
        buffers = ["-b", "main", "-b", "system", "-b", "crash", "-b", "events"]
        return subprocess.Popen(
            self.command("logcat", "-v", "threadtime", *buffers, "-T", "1"),
            stdout=subprocess.PIPE,
            stderr=subprocess.DEVNULL,
            text=True,
            encoding="utf-8",
            errors="replace",
        )


def pull_database(device: Device, directory: Path) -> Path:
    """Copies the app's database with its write-ahead log into the directory and returns the database path.

    The copy is taken while the app may be running; a moment without processing gives the most recent state.
    """
    directory.mkdir(parents=True, exist_ok=True)
    database = directory / "bindery.db"

    if not device.copy_app_file(DATABASE, database):
        raise SystemExit("The app has no database yet - is a debug build installed and was the app started?")

    for suffix in ("-wal", "-shm"):
        local = directory / f"bindery.db{suffix}"

        if not device.copy_app_file(DATABASE + suffix, local):
            local.unlink(missing_ok=True)

    return database
