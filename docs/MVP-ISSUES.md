# MVP issues

MVP goal: **Scan a complete book (300–500 pages) in one session, recognize it via OCR, export it as EPUB
and read it in the app** – without crashes and without external tools.

Labels: `mvp`, `area:infra`, `area:scan`, `area:imaging`, `area:ocr`, `area:text`, `area:export`,
`area:reader`, `area:library`, `spike`. Milestone: `MVP`.

Order = recommended implementation order. "depends on" refers to the numbers here (identical to the
GitHub issue numbers #1–#17).

---

## Phase 1 – Foundation

### 1. Set up solution and project structure
`area:infra`
- Solution with the modular layout from CLAUDE.md: `Bindery.Core` (models + abstractions),
  `Bindery.Storage`, `Bindery.Imaging`, `Bindery.Text`, `Bindery.Epub`, `Bindery.Pipeline` (all net10.0),
  `Bindery.App` (MAUI, `net10.0-android` only) and one xUnit test project per library. Libraries may start
  empty except for their DI extension (`AddBindery<Name>()`).
- `CommunityToolkit.Mvvm`, `CommunityToolkit.Maui`, DI composition in `MauiProgram`, Shell with an empty
  library page.
- `Directory.Build.props` (nullable, nullable warnings as errors), `.editorconfig` with the .NET style
  rules, `.resx` with English default and German translation.
- **Done when:** `dotnet test` and `dotnet format --verify-no-changes` pass, the app starts on a device
  showing the empty library, the commands in CLAUDE.md are correct.

### 2. CI with GitHub Actions
`area:infra` · depends on 1
- Workflow for pushes/PRs to `dev` and `main`: build + test all libraries, `dotnet format` check,
  Android build (Debug).
- Check that fails when a code file exceeds 800 lines (excluding generated code), unless the file starts
  with a justification comment.
- **Done when:** the workflow runs green, badge in README.

### 3. Data model, SQLite and file storage
`area:infra` · depends on 1
- Models in Core: `Book` (title, author, language, status, cover), `ScanCapture` (original photo, order,
  double/single page mode), `Page` (origin, page index, processing state), `PageText`, `Chapter`.
- `IBookRepository` in Core, SQLite implementation in `Bindery.Storage`; storage layout
  `books/{id}/captures|pages|thumbs|export`.
- **Done when:** CRUD including reordering is covered by unit tests; deleting a book also removes all its
  files.

### 4. Spike: choose the OCR engine
`spike` `area:ocr` · depends on 1
- Define `IOcrEngine` in Core (result: blocks → lines → words with bounding box and confidence).
- Prototype on a device: **Google ML Kit Text Recognition v2 (bundled, offline)** via the .NET Android
  bindings vs. **Tesseract** (`deu`/`eng`). Verify .NET 10 compatibility of the bindings.
- Compare on 10 real book pages: error rate (umlauts, ß, italics), time per page, RAM, APK size.
- Evaluation (character error rate against a typed reference text) as a Python script under `tools/`,
  so later changes to preprocessing/OCR can be re-measured with the same pages.
- **Done when:** the decision is documented with measurements in the issue and the implementation for
  the chosen engine is merged.

## Phase 2 – Scanning

### 5. Camera scan screen
`area:scan` · depends on 3
- Live preview, shutter, tap-to-focus, flash/torch toggle, camera permission.
- Save every capture at full resolution **immediately** to a file and create a `ScanCapture`; keep
  nothing in memory afterwards.
- Page counter and thumbnail strip of the latest captures; retake/delete the last capture.
- **Done when:** 300 captures in a row are possible without a crash or growing memory usage (profiling
  result in the PR).

### 6. Resume scan sessions and manage pages
`area:scan` · depends on 5
- Continue scanning a book later (captures are appended); survives app kill/restart.
- Page overview as a grid: delete captures, retake, reorder via drag & drop, insert at a specific
  position (forgotten page).
- Toggle mode per capture: double page / single page (cover, back cover).
- **Done when:** killing the app during a session → after restart no image is lost and scanning can
  continue seamlessly.

## Phase 3 – Image processing

### 7. Detect and split double pages
`area:imaging` · depends on 3
- Detect the gutter automatically (e.g. vertical brightness profile in the middle third of the image).
- Split a capture into a left and right `Page`; single-page captures are not split.
- Preview with a draggable split line for manual correction.
- **Done when:** detection is covered by unit tests with sample images and manual corrections are saved.

### 8. Crop, deskew and prepare pages for OCR
`area:imaging` · depends on 7
- Crop page margins/background, correct skew (deskew), grayscale/contrast for OCR.
- Works on a downscaled copy if the OCR engine does not need full resolution.
- **Done when:** at 5° skew, OCR is measurably better than without preprocessing (comparison in the PR).

## Phase 4 – OCR and text

### 9. Background OCR processing pipeline
`area:ocr` · depends on 4, 7, 8
- Persistent queue in `Bindery.Pipeline`: split → preprocess → OCR per page, state
  `pending/running/done/failed`; each stage is a separate `IProcessingStep`.
- Runs alongside scanning, one image at a time; progress display per book.
- After an app restart, resumes at the first unfinished page; failed pages can be retried.
- Newly captured/reordered pages are reprocessed correctly.
- **Done when:** a 300-page book is processed completely; killing the app midway → resumes without
  duplicate or missing pages.

### 10. Text post-processing
`area:text` · depends on 4
- Merge lines into paragraphs (indentation, line length, spacing), also across page boundaries.
- Resolve end-of-line hyphenation ("hyphen-\nation" → "hyphenation"; keep real hyphens such as
  "north-south").
- Detect and remove page numbers and recurring headers/footers (book/chapter titles).
- **Done when:** extensive unit tests exist for all rules (pure library logic in `Bindery.Text`).

### 11. Book metadata and chapter structure
`area:text` · depends on 3, 10
- Edit title, author, language; choose the cover from the first capture (or any page).
- Mark chapter starts: manually on a page/paragraph, plus a heuristic suggestion (large/short standalone
  line at the top of a page, "Chapter X"/"Kapitel X").
- **Done when:** the chapter list is editable and used by the export.

### 12. Review and correct OCR text
`area:text` · depends on 9
- Page view: page image and recognized text (toggle or split view); edit and save the text.
- Highlight pages with low OCR confidence in the overview.
- **Done when:** corrections end up in the next export and are not silently overwritten by a re-run of OCR.

## Phase 5 – Export and library

### 13. EPUB 3 export
`area:export` · depends on 10, 11
- Own generator in `Bindery.Epub`: `mimetype` (first entry, uncompressed), `META-INF/container.xml`, OPF
  with metadata, `nav.xhtml`, one XHTML file per chapter, stylesheet, cover.
- Share the file (Android share sheet) and save it to "Downloads".
- **Done when:** the generated EPUB passes `epubcheck` without errors (in CI) and opens in at least two
  external readers (e.g. Google Play Books, Kindle via "Send to Kindle").

### 14. Library
`area:library` · depends on 3
- Start screen: books with cover, title, author, status (scanning / processing x % / done) and reading
  progress.
- Create a new book → scan; open a book → reader or editing; rename, delete (with confirmation).
- **Done when:** a library with 20 books scrolls smoothly (only thumbnails loaded).

## Phase 6 – Reading

### 15. Reader: core functionality
`area:reader` · depends on 13
- Display the generated EPUB in a `WebView`; turn pages by swiping/tapping (CSS columns pagination).
- Evaluate first: embed **foliate-js** (MIT, EPUB renderer in JS/TS) locally in the WebView instead of
  building pagination ourselves; C# ↔ JS bridge for position, table of contents and settings.
- Table of contents with jump to chapter, progress indicator.
- Save the reading position automatically and restore it when opening the book.
- **Done when:** a 500-page book opens in < 2 s and the position is correct after an app restart.

### 16. Reader: display settings
`area:reader` · depends on 15
- Font size, font family (serif/sans), line spacing, margins, day/night/sepia.
- Settings are stored globally; the reading position is kept when changing them.
- **Done when:** all settings apply immediately and survive a restart.

## Phase 7 – Acceptance

### 17. MVP acceptance with a real book
`mvp` · depends on all
- Run a real book with 300+ pages end to end: scan → process → correct → export → read.
- Measure and document in the issue: total time, memory usage, crash-freeness, rough OCR error rate.
- File any problems found as separate issues.
- **Done when:** the previous scanner-app workflow is fully replaced for this book.

---

## After the MVP (ideas, not part of the MVP)

- **Import existing PDF scans** (convert books already scanned with other apps without rescanning)
- Dewarp page curvature near the gutter
- Trigger via volume key / automatic capture when turning the page
- Carry images and illustrations into the EPUB; footnotes, tables, italic/bold
- More export formats: searchable PDF, TXT/Markdown, KEPUB (Kobo)
- Import third-party EPUBs into the reader
- Bookmarks, highlights, notes, full-text search, dictionary, text-to-speech
- Foreground service for very long processing with the app closed
- Library backup/export, iOS version (requires a Mac to build)
- Automated releases: signed APK/AAB and GitHub Release from a version tag (#20)
