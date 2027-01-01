# OCR benchmark

Compares on-device OCR engines on real book photos (spike for issue #4). The engines run inside the app's
debug-only **OCR lab** screen; everything else happens on the development machine with Python 3.11+ (standard
library only) and ImageMagick 7.

Photos, reference transcriptions, prepared images and run results are **never committed**: they contain pages
of copyrighted books. The folders below are listed in `.gitignore`.

| Folder                  | Content                                                                    |
|-------------------------|----------------------------------------------------------------------------|
| `samples/`              | original photos (`*.jpg`) and `manifest.tsv`                               |
| `references/`           | hand-made transcriptions, one `{reference}.txt` per page                   |
| `prepared/{variant}/`   | upright, cropped images created by `prepare_samples.py`                    |
| `runs/{engine}/`        | results pulled from the device                                             |

## Manifest

`samples/manifest.tsv` has one tab-separated line per photo:

```
# sample              rotation  crop                     reference
IMG_0001              90        0.20,0.10,0.80,0.95      IMG_0001
IMG_0002              0         -                        -
```

- **rotation** – clockwise degrees (0/90/180/270) that make the page upright after applying EXIF orientation
- **crop** – the main page as fractions `left,top,right,bottom` of the upright image, `-` for none; this
  stands in for the later split/crop step so that text of the facing page does not distort the scores
- **reference** – transcription file without `.txt`; several photos of the same page share one; `-` for none

Transcribe references line by line as printed, keeping hyphens at line ends; whitespace, typographic quotes,
dashes and ellipses are normalized before comparing.

## Workflow

```bash
python3 tools/ocr_benchmark/prepare_samples.py           # samples/ → prepared/{full,2048,…}/ (see below)
dotnet build src/Bindery.App -f net10.0-android -t:Run   # debug build on the phone

APP_FILES=/sdcard/Android/data/io.github.aventinis.bindery.debug/files/ocr-lab
adb shell mkdir -p $APP_FILES/samples
adb push tools/ocr_benchmark/prepared/. $APP_FILES/samples/
```

In the app: Library → **OCR lab** → choose an engine → **Run**. Force-stop and restart the app before each
engine so that the peak memory (`VmHWM`) belongs to that engine alone. Then:

```bash
adb pull $APP_FILES/runs/. tools/ocr_benchmark/runs/
python3 tools/ocr_benchmark/evaluate.py --details
```

### Variants

| Variant         | Content                                                                              |
|-----------------|--------------------------------------------------------------------------------------|
| `full`          | upright and cropped, original resolution                                             |
| `2048`          | like `full`, longest side at most 2048 px                                            |
| `2048-sideways` | like `2048`, turned back to the photo's orientation (rotated samples only)           |
| `2048-skew5`    | like `2048`, turned around the page centre first so the lines rise 5° to the right    |
| `2048-skew-5`   | the same, falling 5° to the right                                                    |
| `2048-keystone5`, `…10`, `…15` | like `2048`, seen at an angle from the left: the lines fan out, top and bottom edge 5/10/15° apart (#32) |
| `2048-curl2`, `2048-curl4` | like `2048`, the lines bend near the right edge as if curling into the gutter, by up to 2/4 % of the page height (#32) |

The skew variants add to whatever slant the photo already has; so do the keystone and curl variants, which are
applied after cropping. Compare CER with the word recall: a curl that breaks the reading order raises CER while
the recall stays.

### Page preparation (#8)

With **Prepare pages** switched on, the OCR lab prepares every sample like a single page (`IPagePreparer`:
crop, deskew, grayscale – each with its own switch) before recognition. The run is stored under the engine's
name plus the steps, e.g. `runs/mlkit+crop+deskew+gray/`; `milliseconds` then covers preparation and
recognition, `prepare_milliseconds` and `skew_degrees` describe the preparation. Compare such a run with the
plain engine run on the skew variants.

Debug builds run managed code in the interpreter (for Hot Reload), which makes preparation about twice as
slow; build with `-p:UseInterpreter=false` for representative timings.

### Reading order (#40)

With **Reading order** switched on, the text is rebuilt from the positions of the recognized lines
(`IReadingOrder`, as the processing pipeline stores it) instead of joining the engine's blocks in the order
the engine reports them. The run name gets `+order`, e.g. `runs/mlkit+crop+deskew+gray+order/`. Every run
also writes `{sample}.lines.tsv` next to the text: block, line rectangle, word rectangles and line text, to
study the layout off the device.

### Page roles (#39) and double pages

Every result row ends with `role`: the role processing would suggest for the page (`Text`, `Contents` or
`Illustration`, see `IPageRoleClassifier`). To check it on real captures, put photos of double pages into a
variant directory together with a `splits.tsv` (header line, then `file` and `split_x` – the fold as a fraction
of the upright photo width, e.g. `fold_x` from `samples/live/gutters.tsv`). With **Prepare pages** switched on,
each listed photo is recognized as its left and right page (`{sample}-left`, `{sample}-right`), as the pipeline
does; photos not listed stay single pages. The suggestion should only ever leave out the printed contents and
pictures such as maps – a title page, a dedication, a short chapter end or a blank page must stay `Text`.

### Text post-processing (#10)

With **Reading order** switched on, every variant directory of a run also gets `book.txt`: its text pages in
file order, composed as if they were one book (`IBookTextComposer`) – paragraphs separated by a blank line,
headings marked with `#`, each page's first paragraph preceded by `[{sample}]`. `removed.tsv` lists the lines
that were left out (`page`, `reason` – `PageNumber`, `RunningHeader` or `RunningFooter` – and `text`). Name the
live captures so that file order is reading order (as the app's ids already are) to check paragraphs across
page boundaries, running headers and page numbers. Like all run output, both files stay local.

### Chapter suggestions (#11)

The same run writes `chapters.tsv`: the chapters suggested from that composed text (`IChapterSuggester`) with
`page`, `paragraph` (index among the paragraphs that begin on the page), `from_contents`, `level` (`part` or
`chapter`, #52) and `title`. The samples carry no book
title, so a title page's heading shows up here although the app leaves it out once the book is named.

Pages suggested as `Contents` check those chapters (#53) as in the app: `contents.tsv` lists the entries read from
them (`page_number`, `title`), and `chapters.tsv` marks with `from_contents` whether a chapter's title comes from an
entry (confirmed or added). Put the contents photo and the chapter openings into one variant directory, in reading
order. Report findings as counts and positions only; the titles are book text.

## Metrics

- **CER / WER** – character / word edit distance divided by the reference length (order-sensitive)
- **Word recall** – share of reference words found anywhere in the output (order-insensitive), separates
  recognition errors from reading-order errors
- **Umlaut/ß recall** – share of `äöüÄÖÜß` found; `–` when the references contain none
- **Time / peak RSS** – measured in the app per page; `runs/{engine}/baseline.tsv` holds the app's memory before
  the first page

## Tests

```bash
cd tools/ocr_benchmark && python3 -m unittest
```
