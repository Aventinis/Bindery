"""Reads one book from a copy of the app's database (schema of Bindery.Storage, persisted enum values)."""

import sqlite3
from dataclasses import dataclass
from pathlib import Path

# Persisted enum values (Bindery.Core.Models) - never renumbered there.
DOUBLE_PAGE = 0
SIDE_NAMES = {0: "single", 1: "left", 2: "right"}
ROLE_NAMES = {0: "text", 1: "illustration", 2: "contents", 3: "skip"}
ROLE_TEXT = 0
STATE_NAMES = {0: "pending", 1: "processing", 2: "completed", 3: "failed"}
STATE_COMPLETED = 2
SOURCE_OCR = 0
SOURCE_USER_EDITED = 1
CHAPTER_SOURCE_NAMES = {0: "suggested", 1: "user"}


@dataclass(frozen=True)
class Book:
    id: str
    title: str
    created_at: int


@dataclass(frozen=True)
class Capture:
    position: int
    mode: int
    captured_at: int


@dataclass(frozen=True)
class Page:
    id: str
    position: int
    side: int
    role: int
    role_source: int
    state: int
    error: str | None
    source: int | None
    confidence: float | None
    text: str | None
    text_updated_at: int | None
    layout_updated_at: int | None


def connect(database: Path) -> sqlite3.Connection:
    connection = sqlite3.connect(database)
    connection.row_factory = sqlite3.Row
    return connection


def find_book(connection: sqlite3.Connection, key: str) -> Book:
    """The book with this id or exactly this title."""
    rows = connection.execute(
        "SELECT id, title, created_at FROM books WHERE id = ? OR title = ? ORDER BY created_at",
        (key, key),
    ).fetchall()

    if not rows:
        titles = [row["title"] for row in connection.execute("SELECT title FROM books ORDER BY created_at")]
        raise SystemExit(f"No book '{key}'. Books: {', '.join(titles) or 'none'}")

    if len(rows) > 1:
        ids = ", ".join(row["id"] for row in rows)
        raise SystemExit(f"Several books are called '{key}' - pass the id instead: {ids}")

    row = rows[0]
    return Book(row["id"], row["title"], row["created_at"])


def load_captures(connection: sqlite3.Connection, book_id: str) -> list[Capture]:
    rows = connection.execute(
        "SELECT position, mode, captured_at FROM captures WHERE book_id = ? ORDER BY position",
        (book_id,),
    )
    return [Capture(row["position"], row["mode"], row["captured_at"]) for row in rows]


def load_pages(connection: sqlite3.Connection, book_id: str) -> list[Page]:
    """The book's pages in reading order with their text and when their text and layout were stored."""
    rows = connection.execute(
        """
        SELECT p.id, c.position, p.side, p.role, p.role_source, p.processing_state, p.processing_error,
               t.source, t.confidence, t.text, t.updated_at AS text_updated_at, l.updated_at AS layout_updated_at
        FROM pages p
        JOIN captures c ON c.id = p.capture_id
        LEFT JOIN page_texts t ON t.page_id = p.id
        LEFT JOIN page_layouts l ON l.page_id = p.id
        WHERE p.book_id = ?
        ORDER BY c.position, p.side
        """,
        (book_id,),
    )
    return [
        Page(
            id=row["id"],
            position=row["position"],
            side=row["side"],
            role=row["role"],
            role_source=row["role_source"],
            state=row["processing_state"],
            error=row["processing_error"],
            source=row["source"],
            confidence=row["confidence"],
            text=row["text"],
            text_updated_at=row["text_updated_at"],
            layout_updated_at=row["layout_updated_at"],
        )
        for row in rows
    ]


def load_chapter_sources(connection: sqlite3.Connection, book_id: str) -> list[int]:
    rows = connection.execute("SELECT source FROM chapters WHERE book_id = ?", (book_id,))
    return [row["source"] for row in rows]
