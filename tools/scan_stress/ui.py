"""Finds controls of the scan screen in a `uiautomator dump` of the device screen."""

import re
from dataclasses import dataclass

_NODE = re.compile(r"<node\b[^>]*>")
_BOUNDS = re.compile(r'bounds="\[(\d+),(\d+)\]\[(\d+),(\d+)\]"')
_COUNTER = re.compile(r"^(\d+)\D+?(\d+)\D*$")


@dataclass(frozen=True)
class Node:
    """A control on screen with its text, accessibility description and centre point."""

    text: str
    description: str
    center: tuple[int, int]


def parse_nodes(xml: str) -> list[Node]:
    """Returns all controls of a uiautomator dump that have bounds."""
    nodes = []

    for match in _NODE.finditer(xml):
        element = match.group(0)
        bounds = _BOUNDS.search(element)

        if not bounds:
            continue

        left, top, right, bottom = map(int, bounds.groups())
        nodes.append(
            Node(
                text=_attribute(element, "text"),
                description=_attribute(element, "content-desc"),
                center=((left + right) // 2, (top + bottom) // 2),
            )
        )

    return nodes


def find_by_description(nodes: list[Node], descriptions: list[str]) -> Node | None:
    """Returns the first control whose accessibility description is one of `descriptions`."""
    return next((node for node in nodes if node.description in descriptions), None)


def find_counter(nodes: list[Node], marker: str) -> tuple[int, int] | None:
    """Returns (photos, pages) of the scan counter, e.g. "12 photos · 23 pages".

    `marker` is a word that only the counter contains (e.g. "photos", or "Fotos" on a German device).
    """
    for node in nodes:
        if marker in node.text:
            match = _COUNTER.match(node.text.strip())

            if match:
                return int(match.group(1)), int(match.group(2))

    return None


def _attribute(element: str, name: str) -> str:
    match = re.search(rf'\s{re.escape(name)}="([^"]*)"', element)
    return match.group(1) if match else ""
