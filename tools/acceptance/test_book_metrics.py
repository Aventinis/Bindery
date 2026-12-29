import unittest

from book_metrics import (
    active_seconds,
    choose_sample,
    error_rates,
    format_duration,
    memory_summary,
    normalize_page_text,
    pause_count,
    place,
)

MINUTE = 60_000


class ActiveTimeTests(unittest.TestCase):
    def test_leaves_out_pauses(self):
        timestamps = [0, MINUTE, 2 * MINUTE, 30 * MINUTE, 31 * MINUTE]

        self.assertEqual(180, active_seconds(timestamps, 5 * MINUTE))
        self.assertEqual(1, pause_count(timestamps, 5 * MINUTE))

    def test_needs_no_order(self):
        self.assertEqual(120, active_seconds([2 * MINUTE, 0, MINUTE], 5 * MINUTE))

    def test_is_zero_for_one_photo(self):
        self.assertEqual(0, active_seconds([MINUTE], 5 * MINUTE))
        self.assertEqual(0, pause_count([], 5 * MINUTE))


class NormalizePageTextTests(unittest.TestCase):
    def test_edited_format_equals_the_recognized_lines(self):
        recognized = "Kapitel 1\nAnna ging\nnach Hause."
        edited = "# Kapitel 1\n\nAnna ging\nnach Hause."

        self.assertEqual(normalize_page_text(recognized), normalize_page_text(edited))

    def test_folds_quotes_and_dashes(self):
        self.assertEqual('"Ja" - sagte sie', normalize_page_text("\u201eJa\u201c \u2013 sagte sie"))


class ErrorRateTests(unittest.TestCase):
    def test_is_zero_for_equal_texts(self):
        character_rate, word_rate, characters = error_rates([("# Titel\n\nAnna ging", "Titel\nAnna ging")])

        self.assertEqual(0, character_rate)
        self.assertEqual(0, word_rate)
        self.assertEqual(15, characters)

    def test_counts_edits_over_all_pages_together(self):
        pairs = [("abcdefghij", "abcdefghiX"), ("abcdefghij", "abcdefghij")]

        character_rate, word_rate, _ = error_rates(pairs)

        self.assertAlmostEqual(1 / 20, character_rate)
        self.assertAlmostEqual(1 / 2, word_rate)


class ChooseSampleTests(unittest.TestCase):
    def test_is_repeatable_and_keeps_the_order(self):
        candidates = [f"page{index:03d}" for index in range(300)]

        first = choose_sample(candidates, 10, seed=17)

        self.assertEqual(first, choose_sample(candidates, 10, seed=17))
        self.assertEqual(sorted(first), first)
        self.assertEqual(10, len(set(first)))

    def test_takes_all_when_there_are_few(self):
        self.assertEqual(["a", "b"], choose_sample(["a", "b"], 10, seed=1))


class FormattingTests(unittest.TestCase):
    def test_place_names_the_photo_and_side(self):
        self.assertEqual("Photo 13 · left", place(12, 1))
        self.assertEqual("Photo 1 · right", place(0, 2))
        self.assertEqual("Photo 5", place(4, 0))

    def test_format_duration(self):
        self.assertEqual("45 s", format_duration(45))
        self.assertEqual("12 min 30 s", format_duration(750))
        self.assertEqual("2 h 05 min", format_duration(7500))


class MemorySummaryTests(unittest.TestCase):
    def test_reports_peak_median_and_processes(self):
        rows = [
            {"pid": "1", "total_pss_kib": str(100 * 1024)},
            {"pid": "1", "total_pss_kib": str(300 * 1024)},
            {"pid": "2", "total_pss_kib": str(200 * 1024)},
        ]

        summary = memory_summary(rows)

        self.assertEqual(300, summary["peak_mib"])
        self.assertEqual(200, summary["median_mib"])
        self.assertEqual(200, summary["last_mib"])
        self.assertEqual(2, summary["processes"])

    def test_is_empty_without_samples(self):
        self.assertEqual({}, memory_summary([]))


if __name__ == "__main__":
    unittest.main()
