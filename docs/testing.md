# Testing with real data

Benchmarks, live samples, EPUB validation and the tools under `tools/`. Read it before changing splitting,
page preparation, OCR, text rules or the EPUB writer – those are checked against real data, not only unit tests.
Photos, transcriptions and recognized text stay local; findings go into issues as metrics only.

Part of the project documentation; [CLAUDE.md](../CLAUDE.md) says when to read it. Keep it current: a change
that alters what is described here updates this file in the same branch.

## OCR benchmark

OCR benchmark (photos and transcriptions stay local, never commit them): see
[tools/ocr_benchmark/README.md](../tools/ocr_benchmark/README.md); tests: `cd tools/ocr_benchmark && python3 -m unittest`.

## Live tests

Live tests: captures of real handheld scans (patterned background, portrait double pages, covers,
illustrations) are kept locally under `tools/ocr_benchmark/samples/live/<date>-<name>/` with a
`captures.tsv` (split line, confidence, observations; no book text). Changes to splitting, page preparation
or OCR are re-checked against them, not only against the benchmark – the benchmark photos are flatter and
cleaner than real use. Findings go into issues as metrics only, never as book text.
`samples/live/gutters.tsv` lists double pages with their fold measured by hand (`file`, `fold_x`, `gap_left`,
`gap_right`, note; fractions of the upright width at mid height); the gutter detection is checked against it
with `BINDERY_LIVE_SAMPLES=$PWD/tools/ocr_benchmark/samples/live dotnet test --project tests/Bindery.Imaging.Tests`
(`LiveGutterSampleTests`, skipped without the variable, e.g. in CI).
`samples/live/pages.tsv` lists pages of those double pages with hand measurements for page preparation
(`file`, `side`, `slope_deg` at the text block's mid height, paper corners, points on the outer edge of the
text, note; fractions of the upright half page). `LivePageSampleTests` checks the same way that the corrected
angle is within 2.5° of the slope, no text is cut and at most 25 % of the area shows background.
`LiveSharpnessSampleTests` (same variable, uses `gutters.tsv`) checks that no live page counts as blurry and that at
least 90 % of the pages blurred with σ 3 px do.

## EPUB validation

EPUB validation: `BINDERY_EPUB_SAMPLES=/tmp/epub dotnet test --project tests/Bindery.Epub.Tests` writes sample
books (`EpubSampleTests`); check them with W3C EPUBCheck 5.4.0 (needs Java):
`java -jar epubcheck.jar --failonwarnings /tmp/epub/<sample>.epub`. Check an e-book exported on the phone the
same way (`adb exec-out run-as io.github.aventinis.bindery.debug cat files/books/<id>/export/<id>.epub > book.epub`).

## Acceptance run

Acceptance run (a real book end to end, #17): see [tools/acceptance/README.md](../tools/acceptance/README.md) – start
`monitor.py --run <name>` before scanning, `report.py snapshot` before correcting, `report.py summary` at the end;
needs a debug build (`run-as`). Tests: `python3 -m unittest` in `tools/acceptance`.

## Scan stress test

Scan stress test (memory over many captures): open a book's scan screen on the device, then
`cd tools/scan_stress && python3 stress_capture.py --count 300 --output results.tsv`; tests:
`python3 -m unittest` in the same folder.
