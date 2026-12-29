"""Parses the "App Summary" section of `adb shell dumpsys meminfo <package>`."""

import re

# Row label in the summary -> column name in the results.
_SUMMARY_ROWS = {
    "Java Heap": "java_heap_kib",
    "Native Heap": "native_heap_kib",
    "Code": "code_kib",
    "Stack": "stack_kib",
    "Graphics": "graphics_kib",
    "Private Other": "private_other_kib",
    "System": "system_kib",
}

COLUMNS = ["total_pss_kib", "total_rss_kib", *_SUMMARY_ROWS.values()]


def parse_app_summary(text: str) -> dict[str, int]:
    """Returns PSS values in KiB of the summary rows plus total PSS and RSS.

    The .NET (managed) heap has no row of its own; it is part of "Private Other" and the totals.
    """
    start = text.find("App Summary")

    if start < 0:
        raise ValueError("no 'App Summary' section in the meminfo output")

    summary = text[start:]
    values = {}

    for label, column in _SUMMARY_ROWS.items():
        match = re.search(rf"^\s*{re.escape(label)}:\s+(\d+)", summary, re.MULTILINE)

        if match:
            values[column] = int(match.group(1))

    for label, column in (("TOTAL PSS", "total_pss_kib"), ("TOTAL RSS", "total_rss_kib")):
        match = re.search(rf"{label}:\s+(\d+)", summary)

        if not match:
            raise ValueError(f"no '{label}' value in the meminfo output")

        values[column] = int(match.group(1))

    return values
