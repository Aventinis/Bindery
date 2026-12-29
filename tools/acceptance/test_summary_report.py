import unittest

from book_database import Book, Capture, Page
from summary_report import build, render

MINUTE = 60_000


def page(page_id: str, position: int, side: int, text: str, source: int = 0, confidence: float = 0.95,
         role: int = 0, state: int = 2, error: str | None = None) -> Page:
    return Page(
        id=page_id,
        position=position,
        side=side,
        role=role,
        role_source=0,
        state=state,
        error=error,
        source=source,
        confidence=confidence,
        text=text,
        text_updated_at=MINUTE,
        layout_updated_at=10 * MINUTE,
    )


class SummaryTests(unittest.TestCase):
    def setUp(self):
        self.book = Book("book-1", "Secret Title", 0)
        self.captures = [Capture(0, 0, 0), Capture(1, 0, MINUTE), Capture(2, 1, 2 * MINUTE)]
        self.pages = [
            page("p1", 0, 1, "# Kapitel\n\nAnna ging", source=1),
            page("p2", 0, 2, "zweite Seite", confidence=0.5),
            page("p3", 1, 1, "", role=1),
            page("p4", 1, 2, "", state=3, error="Recognition failed: timeout\nat Stack"),
            page("p5", 2, 0, "dritte Seite"),
        ]
        self.snapshot = {
            "pages": [
                {"id": "p1", "source": 0, "text": "Kapitel\nAnna gung"},
                {"id": "p2", "source": 0, "text": "zweite Seite"},
            ]
        }

    def render(self, **changes):
        arguments = {
            "book": self.book,
            "captures": self.captures,
            "pages": self.pages,
            "chapter_sources": [0, 0, 1],
            "export": (2 * 1024 * 1024, 15 * 60),
            "memory_rows": [{"pid": "7", "total_pss_kib": str(300 * 1024)}],
            "event_rows": [{"kind": "error"}, {"kind": "warning"}, {"kind": "warning"}],
            "snapshot": self.snapshot,
            "sample": {"seed": 1, "pages": ["p1", "p2"]},
        }
        arguments.update(changes)
        return render("run-1", build(**arguments))

    def test_counts_photos_pages_and_chapters(self):
        text = self.render()

        self.assertIn("| Photos | 3 (2 double pages, 1 single page) |", text)
        self.assertIn("| Pages | 5 – text 4, illustration 1 |", text)
        self.assertIn("| Text recognition | completed 4, failed 1 |", text)
        self.assertIn("| Chapters | 3 (suggested 2, user 1) |", text)

    def test_reports_times(self):
        text = self.render()

        self.assertIn("2 min 00 s from the first to the last photo", text)
        self.assertIn("8 min 00 s after the last photo", text)
        self.assertIn("| E-book | 2.0 MiB, last exported 15 min 00 s after the first photo |", text)

    def test_reports_the_error_rate_of_the_corrected_sample_pages_only(self):
        text = self.render()

        self.assertIn("over 1 of 2 sample pages", text)
        self.assertIn("CER 5.9%", text)

    def test_reports_uncertain_and_edited_pages(self):
        text = self.render()

        self.assertIn("| Uncertain pages | 1 ", text)
        self.assertIn("| Edited pages | 1 |", text)

    def test_reports_events_and_failed_pages(self):
        text = self.render()

        self.assertIn("| App errors (log) | 1 |", text)
        self.assertIn("| App warnings (log) | 2 |", text)
        self.assertIn("| Crashes | 0 |", text)
        self.assertIn("| 1 | Recognition failed: timeout |", text)

    def test_notices_a_clock_that_was_set_back(self):
        captures = [Capture(0, 0, 100 * MINUTE)]

        text = self.render(captures=captures)

        self.assertIn("the phone's clock was changed", text)

    def test_says_what_is_missing(self):
        text = self.render(export=None, memory_rows=[], snapshot=None, sample=None)

        self.assertIn("| E-book | not exported |", text)
        self.assertIn("not recorded (monitor.py did not run)", text)
        self.assertIn("no snapshot or sample in this run", text)

    def test_holds_no_book_text(self):
        text = self.render()

        for secret in ("Secret Title", "Anna", "Kapitel", "zweite"):
            self.assertNotIn(secret, text)


if __name__ == "__main__":
    unittest.main()
