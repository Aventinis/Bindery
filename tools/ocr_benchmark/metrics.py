"""Text comparison metrics for OCR output against a reference transcription."""

import re
import unicodedata
from collections import Counter

# Typographic variants that depend on fonts and post-processing rather than recognition quality.
_FOLDS = str.maketrans({
    "\u2018": "'", "\u2019": "'", "\u201a": "'", "\u2032": "'",
    "\u201c": '"', "\u201d": '"', "\u201e": '"', "\u2033": '"',
    "\u2013": "-", "\u2014": "-", "\u2212": "-",
    "\u00a0": " ",
})

_GERMAN_SPECIAL_CHARACTERS = "äöüÄÖÜß"


def normalize(text: str) -> str:
    """NFC, folded quotes and dashes, '...' for the ellipsis, whitespace collapsed to single spaces."""
    text = unicodedata.normalize("NFC", text).translate(_FOLDS).replace("\u2026", "...")
    text = re.sub(r"\.\s*\.\s*\.", "...", text)
    return " ".join(text.split())


def tokenize(text: str) -> list[str]:
    """Words of the normalized text, split at whitespace."""
    return normalize(text).split(" ") if normalize(text) else []


def levenshtein(source: list | str, target: list | str) -> int:
    """Edit distance (insertions, deletions, substitutions) between two sequences."""
    if len(source) < len(target):
        source, target = target, source

    previous = list(range(len(target) + 1))

    for i, source_item in enumerate(source, start=1):
        current = [i]

        for j, target_item in enumerate(target, start=1):
            substitution = previous[j - 1] + (source_item != target_item)
            current.append(min(previous[j] + 1, current[j - 1] + 1, substitution))

        previous = current

    return previous[-1]


def character_error_rate(reference: str, hypothesis: str) -> float:
    """Edit distance between the normalized texts divided by the reference length."""
    expected = normalize(reference)
    return levenshtein(expected, normalize(hypothesis)) / max(len(expected), 1)


def word_error_rate(reference: str, hypothesis: str) -> float:
    """Word-level edit distance divided by the number of reference words."""
    expected = tokenize(reference)
    return levenshtein(expected, tokenize(hypothesis)) / max(len(expected), 1)


def _bag_of_words(text: str) -> Counter:
    words = (re.sub(r"[^\w]", "", word).lower() for word in tokenize(text))
    return Counter(word for word in words if word)


def word_recall(reference: str, hypothesis: str) -> float:
    """Share of reference words found in the output, ignoring order, case and punctuation.

    Unlike the error rates it does not punish a different block order, e.g. a page number read first.
    """
    expected = _bag_of_words(reference)
    found = expected & _bag_of_words(hypothesis)
    return sum(found.values()) / max(sum(expected.values()), 1)


def special_character_recall(reference: str, hypothesis: str) -> float | None:
    """Share of German umlauts and ß of the reference that also occur in the output; None if there are none."""
    expected = Counter(char for char in normalize(reference) if char in _GERMAN_SPECIAL_CHARACTERS)

    if not expected:
        return None

    found = expected & Counter(char for char in normalize(hypothesis) if char in _GERMAN_SPECIAL_CHARACTERS)
    return sum(found.values()) / sum(expected.values())
