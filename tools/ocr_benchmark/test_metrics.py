import unittest

from metrics import (character_error_rate, levenshtein, normalize, special_character_recall, word_error_rate,
                     word_recall)


class NormalizeTests(unittest.TestCase):
    def test_folds_typographic_quotes_dashes_and_ellipsis(self):
        self.assertEqual(normalize("\u2018Yes,\u2019 she said \u2013 \u201cfine\u201d\u2026"), "'Yes,' she said - \"fine\"...")

    def test_collapses_whitespace_and_line_breaks(self):
        self.assertEqual(normalize("  first line\n\nsecond\tline  "), "first line second line")

    def test_unifies_spaced_ellipsis(self):
        self.assertEqual(normalize("wait . . . now"), "wait ... now")

    def test_composes_unicode(self):
        self.assertEqual(normalize("Mu\u0308ller"), "M\u00fcller")


class LevenshteinTests(unittest.TestCase):
    def test_counts_insertions_deletions_and_substitutions(self):
        self.assertEqual(levenshtein("kitten", "sitting"), 3)

    def test_empty_sequences(self):
        self.assertEqual(levenshtein("", "abc"), 3)
        self.assertEqual(levenshtein("abc", ""), 3)
        self.assertEqual(levenshtein("", ""), 0)

    def test_works_on_word_lists(self):
        self.assertEqual(levenshtein(["a", "b", "c"], ["a", "c"]), 1)


class ErrorRateTests(unittest.TestCase):
    def test_identical_text_has_no_errors(self):
        self.assertEqual(character_error_rate("Ein Buch.", "Ein  Buch."), 0)
        self.assertEqual(word_error_rate("Ein Buch.", "Ein\nBuch."), 0)

    def test_character_error_rate_relative_to_reference(self):
        self.assertAlmostEqual(character_error_rate("abcd", "abed"), 0.25)

    def test_word_error_rate_relative_to_reference(self):
        self.assertAlmostEqual(word_error_rate("one two three four", "one too three four"), 0.25)

    def test_empty_reference_does_not_divide_by_zero(self):
        self.assertEqual(character_error_rate("", "noise"), 5)


class RecallTests(unittest.TestCase):
    def test_word_recall_ignores_order_case_and_punctuation(self):
        self.assertEqual(word_recall("The end. Page 12", "12 the END page"), 1)

    def test_word_recall_counts_repeated_words(self):
        self.assertAlmostEqual(word_recall("go go go now", "go now"), 0.5)

    def test_special_character_recall(self):
        self.assertAlmostEqual(special_character_recall("Grüße aus Köln", "Grusse aus Köln"), 1 / 3)

    def test_special_character_recall_is_none_without_umlauts(self):
        self.assertIsNone(special_character_recall("plain text", "plain text"))


if __name__ == "__main__":
    unittest.main()
