"""Finds what matters for the acceptance run in the device log: crashes, ANRs, starts and ends of the app's
process, and the app's own errors and warnings. Lines of other apps are ignored.

Process starts and ends come from Android's event log (am_proc_start, am_kill, am_proc_died), which every
vendor writes the same way; a kill carries its reason (a force stop, an update, low memory, ...). The low
memory killer (lmkd) logs its kills as killinfo instead; where that line names the process (MIUI does), it
counts as a kill for low memory."""

import re
from dataclasses import dataclass

# "12-05 07:26:23.648  2563 11724 E AuthPII : message" (logcat -v threadtime)
_LINE = re.compile(
    r"^(?P<date>\d\d-\d\d) (?P<time>\d\d:\d\d:\d\d\.\d+)\s+(?P<pid>\d+)\s+(?P<tid>\d+)\s+"
    r"(?P<level>[VDIWEFA])\s+(?P<tag>.*?)\s*: (?P<message>.*)$"
)

APP_TAG = "Bindery"
MAX_MESSAGE = 200

KIB_PER_MIB = 1024


@dataclass(frozen=True)
class LogLine:
    timestamp: str
    pid: int
    level: str
    tag: str
    message: str


@dataclass(frozen=True)
class Event:
    timestamp: str
    kind: str
    message: str


def parse_line(line: str) -> LogLine | None:
    match = _LINE.match(line.rstrip("\n"))

    if match is None:
        return None

    return LogLine(
        timestamp=f"{match['date']} {match['time']}",
        pid=int(match["pid"]),
        level=match["level"],
        tag=match["tag"],
        message=match["message"],
    )


def classify(line: LogLine, package: str) -> Event | None:
    """The event a log line reports for the app, or None."""
    if line.tag in _PROCESS_EVENTS:
        return _process_event(line, package)

    kind = _kind_of(line, package)

    if kind is None:
        return None

    return Event(line.timestamp, kind, _shorten(line.message))


def _kind_of(line: LogLine, package: str) -> str | None:
    message = line.message

    # The Java runtime names the crashed process right after "FATAL EXCEPTION".
    if line.tag == "AndroidRuntime" and message.startswith(f"Process: {package},"):
        return "crash"

    # A native crash: the crash dumper names the process's command line.
    if line.tag == "DEBUG" and message.strip() == f"Cmdline: {package}":
        return "crash"

    if line.tag == "ActivityManager" and f"ANR in {package}" in message:
        return "anr"

    if line.tag == APP_TAG and line.level in ("E", "F"):
        return "error"

    if line.tag == APP_TAG and line.level == "W":
        return "warning"

    return None


def _process_event(line: LogLine, package: str) -> Event | None:
    """A start or end of the app's own process (not its web view's helpers)."""
    kind, name_index, describe = _PROCESS_EVENTS[line.tag]
    fields = line.message.strip().strip("[]").split(",")

    if len(fields) <= name_index or fields[name_index] != package:
        return None

    return Event(line.timestamp, kind, _shorten(describe(fields)))


def _describe_start(fields: list[str]) -> str:
    # [user, pid, uid, name, type, component]
    return ",".join(fields[4:])


def _describe_kill(fields: list[str]) -> str:
    # [user, pid, name, oom_adj, reason]
    return ",".join(fields[4:])


def _describe_death(fields: list[str]) -> str:
    # [user, pid, name, oom_adj, process state]
    return f"oom_adj {_field(fields, 3)}, process state {_field(fields, 4)}"


def _describe_low_memory_kill(fields: list[str]) -> str:
    # lmkd: [pid, name, uid, oom_adj, min_oom_score, task size in KiB, kill reason, ...]
    size = _field(fields, 5)
    size_text = f"{int(size) // KIB_PER_MIB} MiB" if size.isdigit() else "?"
    return f"low memory killer (lmkd): oom_adj {_field(fields, 3)}, size {size_text}"


def _field(fields: list[str], index: int) -> str:
    return fields[index].strip() if index < len(fields) else "?"


# Event log tag -> (kind, index of the process name, how to describe the event).
_PROCESS_EVENTS = {
    "am_proc_start": ("start", 3, _describe_start),
    "am_kill": ("killed", 2, _describe_kill),
    "am_proc_died": ("died", 2, _describe_death),
    "killinfo": ("killed", 1, _describe_low_memory_kill),
}


def _shorten(message: str) -> str:
    flat = " ".join(message.split())
    return flat if len(flat) <= MAX_MESSAGE else flat[: MAX_MESSAGE - 1] + "…"
