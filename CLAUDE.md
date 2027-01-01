# CLAUDE.md – Bindery

## What this is

Bindery is an **offline Android app** for scanning physical books, converting them to text via OCR,
exporting them as **e-books (EPUB 3)** and reading them in the same app.

Motivation – the workflow Bindery replaces:
1. Generic scanner apps cap out at ~100 pages per document and crash beyond that, so a book has to be
   scanned in parts.
2. The partial PDFs have to be merged.
3. OCR has to be run separately on the PDFs.
4. The PDFs are read in a separate app – with blurry spots, skewed text and image artifacts.

This leads to the **guiding principles** every change is measured against:

- **Whole books (500+ pages) without crashing.** Every capture is written to disk immediately. Never
  hold more than one full-resolution image in memory at a time. Release bitmaps right after use
  (`using`/`Dispose`). Lists and previews only show downscaled thumbnails.
- **Everything is resumable.** Scan sessions, OCR and export survive an app kill and restart. Every
  processing step persists its state per page and is idempotent.
- **Two pages per capture.** A photo shows an open double page; the app splits it into two logical
  pages. A single-page mode (cover, back cover) must still be available.
- **Text, not images, is the result.** The end product is reflowable EPUB text – image defects must not
  show up in the e-book. Image processing only serves OCR quality.
- **Fully offline.** No network access, no telemetry, no cloud OCR.

## Mandatory rules

These rules apply to every task, including those driven by other skills or plugins. If a skill's
instructions conflict with them, these rules win.

1. **English only in the repository.** Everything that ends up in the repo or on GitHub is written in
   English: code, identifiers, comments, docs, CLAUDE.md, skills, commit messages, branch names, issues,
   pull requests and review comments. The project is going to be published. (User-facing app strings are
   English by default with translations in `.resx` files.) Conversation with the user happens in the
   language they write in.
2. **Never merge.** Do not merge anything: no `git merge` into `dev`, `main` or any other shared branch,
   no `gh pr merge`, no enabling auto-merge, no approving your own PRs. Only the user merges. You may
   merge **only** when the user explicitly asks you to in that moment – an earlier approval does not carry
   over. This also overrides skills that would merge on their own (e.g. release workflows). Pushing your
   own feature branch and opening a PR (when asked) is fine.
3. **Max. 800 lines per code file.** Applies to every source file (`.cs`, `.xaml`, `.ts`, `.js`, `.py`,
   `.rs`, …), excluding generated code (`obj/`, `bin/`, `*.g.cs`, migrations, vendored libraries). If a
   file approaches the limit, split it along responsibilities (extract classes, partial classes only
   where they reflect a real separation such as XAML code-behind). Exceeding the limit requires a solid
   justification, written as a comment within the first five lines of the file containing the marker
   `line-limit-justification: <reason>`, and in the PR description. `Bindery.Architecture.Tests` enforces
   this.
   **Never** stay under the limit by compressing code: no unreadable one-liners or chained lambdas, no
   multiple statements per line, no removed blank lines or braces, no violations of the style rules below.
4. **Modular by design.** See [Modularity](#modularity).
5. **Respect security scans.** Dependabot alerts and CodeQL code scanning are enabled for this repository.
   - At the start of every task, check open alerts of both:
     `gh api "repos/Aventinis/Bindery/dependabot/alerts?state=open" --jq '.[] | [.number, .security_advisory.severity, .dependency.package.name, .security_advisory.summary] | @tsv'`
     and
     `gh api "repos/Aventinis/Bindery/code-scanning/alerts?state=open" --jq '.[] | [.number, .rule.severity, .rule.id, .most_recent_instance.location.path] | @tsv'`.
     Report open alerts to the user; fix them in a separate `fix/` branch unless they belong to the
     current change.
   - Never add or keep a package version with a known vulnerability. After adding or updating packages,
     run `dotnet list package --vulnerable --include-transitive`. NuGet audit runs on every restore;
     high/critical findings (`NU1903`, `NU1904`) fail the build, moderate/low ones must be reported.
   - Dependabot pull requests fall under rule 2: review and test them on request, never merge them.
6. **Create follow-up issues on your own.** When a task reveals larger work outside its scope (a
   missing feature, a design gap, technical debt, a bug elsewhere), create a GitHub issue for it right
   away instead of only mentioning it: English, the matching `area:*` label, `mvp` + milestone `MVP`
   if the MVP needs it, otherwise `post-mvp` plus the milestone of its roadmap phase (`Better results`,
   `Usability` or `Visual design`; infrastructure issues get no milestone), and add it to the
   post-MVP roadmap (#70) in the phase where it fits. If an existing issue fits, comment there
   instead of opening a duplicate. Always tell the user which issues you created or commented on
   (number + one line). Small fixes that belong to the current change are not issues.

## Tech stack

| Area               | Choice                                                                |
|--------------------|-----------------------------------------------------------------------|
| Language/framework | C# / .NET 10 (LTS), .NET MAUI 10, initially only `net10.0-android` (min. Android 10 / API 29) |
| UI pattern         | MVVM with `CommunityToolkit.Mvvm`, DI via `MauiProgram`, Shell navigation |
| Camera             | Native CameraX (`Xamarin.AndroidX.Camera.*` 1.6) under `Platforms/Android/Camera` – writes photos straight to disk and supports tap-to-focus, which `CommunityToolkit.Maui.Camera` does not |
| OCR                | Google ML Kit Text Recognition v2 with the *bundled* Latin model, behind `IOcrEngine` – see [ADR 0001](docs/decisions/0001-ocr-engine.md) |
| Image processing   | SkiaSharp (cropping, rotation, grayscale, gutter detection)           |
| Persistence        | SQLite via `Microsoft.Data.Sqlite` (hand-written SQL, WAL, numbered migrations) for metadata, file system for images |
| E-book             | Own EPUB 3 generator (ZIP + XHTML + OPF + nav)                         |
| Reader             | MAUI `HybridWebView` with local HTML/CSS and JavaScript modules (type-checked by TypeScript, no build step, no runtime dependencies), own CSS-column pagination instead of foliate-js, C# ↔ JS bridge via raw messages and intercepted requests |
| Tests              | xUnit v3 on Microsoft Testing Platform (`global.json`), one test project per library |
| Tooling            | Python scripts under `tools/` (OCR benchmark, scan stress test, acceptance run, release) – standard library only, not part of the app |
| Releases           | GitHub Actions (`release.yml`): signed APK per merge into `dev` (pre-release) and per `vX.Y.Z` tag on `main` – see [docs/releasing.md](docs/releasing.md) |

> Sections referring to code that does not exist yet are *planned*. When an issue creates or changes the
> structure, **update this file in the same branch**.

## Modularity

We work in the modular style that is common for C#:

- **Separate projects per responsibility.** Each library has one clear purpose and its own test
  project. Dependencies point inward: feature libraries depend on `Bindery.Core` (domain models and
  abstractions), never on each other's implementations and never on `Bindery.App`.
- **Program against interfaces.** Every service has an interface; consumers receive dependencies via
  constructor injection. No service locators, no `static` state, no `new` of services inside business
  logic. Each library exposes an `IServiceCollection` extension (`AddBinderyImaging()`, …) for registration.
- **Single responsibility.** One public type per file, small focused classes, methods that do one thing.
  If a class needs "and" to describe it, split it.
- **Composable pipeline.** Processing steps (split, preprocess, OCR, text cleanup, export) are independent
  units behind a common step interface, so they can be tested, reordered or replaced individually (e.g.
  a Rust-based image step later).
- **Internal by default.** Only expose what other projects need (`public` interfaces + DI extension);
  implementations are `internal` (`src/Directory.Build.props` grants `InternalsVisibleTo` to
  `<Library>.Tests`).
- **Enforced by tests.** `Bindery.Architecture.Tests` fails if Core references another project, a library
  references anything but Core, a library depends on MAUI, anything references the app, or a library has
  no test project.

## Architecture

The project skeleton exists; library contents marked *(planned)* arrive with the MVP issues.

```
Bindery.slnx
eng/Bindery.Libraries.slnf solution filter: everything except the app (CI tests, no Android toolchain)
.github/workflows/ci.yml CI: tests + Android build + code style
.github/workflows/release.yml signed APK: pre-release per push to dev, release per vX.Y.Z tag, probe build on PRs
global.json              SDK pin (10.0.x) + Microsoft Testing Platform as test runner
Directory.Build.props    shared settings (nullable as errors, code style in build)
Directory.Packages.props central package versions – add new packages here, not in .csproj files
.editorconfig            code style, authoritative for `dotnet format`
src/
  Directory.Build.props  InternalsVisibleTo <Library>.Tests
  Bindery.Core/          domain models and abstractions – no MAUI
    Models/              Book, ScanCapture, Page, PageText, PageTextStatus, Chapter (start page + paragraph, ChapterLevel:
                         chapter or part) + enums;
                         PageRole (+ IsBookText(): the one rule which pages make up the book text), PageRoleSource,
                         ChapterSource; TextConfidence (the one rule which page texts and which words are uncertain);
                         BookVersions (content version + version and rules the e-book was made from)
    Storage/             repository interfaces (incl. IPageProcessingRepository = the OCR queue,
                         IPageDerivationRepository → OutdatedPage, IWordDismissalRepository, IBookVersionRepository),
                         IBookFileStore,
                         IStorageMaintenance, EntityNotFoundException
    Splitting/           IPageSplitService, CaptureSplit (split line of a double page), SplitSource
    Ocr/                 IOcrEngine, OcrOptions, OcrResult → OcrBlock → OcrLine → OcrWord
    Scanning/            IScanCamera (platform camera), ICaptureService, ScanSummary, CaptureThumbnail,
                         ICaptureSharpnessCheck → CaptureSharpness of PageSharpness (the one rule which pages are blurry)
    Imaging/             IThumbnailRenderer (whole image or a HorizontalRange strip), IGutterDetector, GutterDetection, PixelSize,
                         IPagePreparer + PagePreparationRequest/Options, PreparedPage, ISharpnessMeter → PartSharpness
    Preparation/         IPageImageService (page id → prepared image, transient)
    Text/                IReadingOrder (recognized layout → text in reading order), IPageRoleClassifier,
                         IPageDerivation (layout → DerivedPage: text, confidence, suggested role; Version),
                         text post-processing: IPageLineExtractor (layout or edited text → PageLines of TextLines
                         with TextLineMetrics), IBookTextComposer (pages → BookText: TextParagraphs + RemovedLines),
                         IBookTextService (stored book → BookText); chapters: IChapterSuggester (BookText →
                         ChapterSuggestions), IChapterDivider (BookText + chapters → ChapterTexts), printed
                         contents: IContentsReader (layout → ContentsEntry: title, printed page number),
                         IContentsChapterMatcher (suggestions checked against the entries),
                         IBookOutlineService (stored book → BookOutline: text, page order, chapters with fresh
                         suggestions), IBookContentService (export entry point → BookContent: book, cover page,
                         sections), IQuotationTypesetter (sections + language → typographic marks, #88); review: IEditableTextFormatter (PageLines → the text the user edits),
                         IPageReviewService (load / save / revert one page → PageReview); misread words:
                         IPageWordExtractor (layout or text → PageWords of RecognizedWords), IWordSuggester (→
                         PageWordSuggestions of WordSuggestion: IsIn / FindIn / ApplyTo a text), IWordSuggestionService
                         (stored book → suggestions; keep a word); WordText (word without punctuation, whole-word
                         search and replace), ReviewWords (layout words with boxes in PageReview), WordMarks (the one
                         rule which words the review marks → WordMark: Suggestion, then Uncertain)
    Processing/          IPageProcessingStep + PageProcessingContext, PageRecognition, IPageProcessingWorker,
                         IBookProcessingService (progress per book, retry failed, prioritize), BookProcessingProgress
    Library/             ILibraryService (books with photo count, progress, export, reading progress → LibraryBook;
                         rename, delete), IBookCoverThumbnails (cover previews for the list)
    Export/              EpubDocument (what the e-book holds, EpubIllustration pictures) → IEpubWriter; IBookExportService (stored book → e-book
                         file → BookExport; EbookState: none, current, outdated or improvable), IEbookRulesVersion (one
                         per library whose rules shape the e-book), IDocumentSharing (platform: share sheet, Downloads)
    Reading/             IEpubReader (e-book file → EpubOutline: sections with paragraph and character counts, table
                         of contents as TocEntry with its depth; one entry's bytes), TocLabels (one distinct, indented
                         label per entry), ReadingPosition + IReadingPositionRepository,
                         IReaderService (stored book → ReaderBook: file, outline, position; recreate; save position),
                         ReaderSettings (font size, ReaderFont, ReaderLineSpacing, ReaderMargins, ReaderTheme) +
                         IReaderSettingsRepository
  Bindery.Storage/       SQLite repositories, per-book file storage
    Database/            connection factory, SchemaMigrator, Migrations/MigrationNNN*.cs
    Repositories/        one repository per Core interface; PageProcessingRepository claims, completes and
                         fails pages atomically (state transitions on the pages table); PageDerivationRepository
                         (pages derived by older rules, replaces their text and suggested role); PageLayoutRepository;
                         ReadingPositionRepository (one row per book); ReaderSettingsRepository (one row for all books);
                         WordDismissalRepository (words the user kept, per book); BookVersionRepository (content
                         version raised by triggers, version and rules of the exported e-book)
    Layouts/             LayoutSerializer: OcrResult ⇄ compact JSON (source-generated, versioned) for page_layouts
    Files/               BookFileStore
    Maintenance/         StorageMaintenance: removes files a killed app left without rows (orphans, *.tmp)
  Bindery.Imaging/       image processing with SkiaSharp
    Analysis/            LuminanceImage, ProfileMath, InkMask (adaptive ink threshold) – shared measurements
    Decoding/            ImageDecoder: downscaled or reduced (no resampling) decode + EXIF orientation (shared by all steps)
    Thumbnails/          SkiaThumbnailRenderer
    Splitting/           SkiaGutterDetector (≥ 1600 px reduced decode): GutterProfiles (8 stripes) → GapCue (blank strip
                         between the pages' text, relative thresholds) + CreaseCue (narrow dark line through most
                         stripes, tilt ±2°) → GutterAnalysis (position + confidence)
    Sharpness/           SkiaSharpnessMeter (same reduced decode, one strip per page) → EdgeWidths (width of the text's
                         edges against their own contrast, across rows and columns apart, the worse direction counts)
    Preparation/         SkiaPagePreparer, two passes. Analysis on a ≤ 1000 px copy (PageAnalyzer): PaperMask
                         (cells, white balance on the paper, flood fill from the centre) → TextCells (inked paper
                         cells) → SkewEstimator (projection profiles of a band across the text, ±20°, both halves
                         must agree) → PageAreaFinder (turned rectangle: PageEdges + text, never cuts text;
                         FacingPageText drops text of the facing page cut by the image edge) →
                         PageArea. Rendering: PageRegionDecoder.DecodePart (only the area, as sharp as the page's
                         size allows) → PageStraightener (turn, cut, scale and gray in one draw)
  Bindery.Text/          text from recognized layouts: reading order, page roles, post-processing, chapters
    Derivation/          PageDerivation (IPageDerivation): reading order + role classifier + average confidence;
                         CurrentVersion is raised whenever ReadingOrder/ or PageRoles/ change
    Rules/               BookTextRules (IEbookRulesVersion "text"): CurrentVersion is raised whenever ReadingOrder/,
                         PostProcessing/, Chapters/, Contents/ or Typography/ change the book text, the chapters or
                         the e-book's marks
    WordCheck/           PageWordExtractor (whole words with their confidence; parts of a word broken at a line end,
                         also with the hyphen on its own, are left out) → WordSuggester: book vocabulary (case
                         ignored) + OcrConfusions (a/ä, B/ß, rn/m, l/I/1, …, one place at a time) + WordSuggestionRules
    ReadingOrder/        ArrangedPage: LayoutRegions (bands at wide gaps, columns only if both sides hold running
                         text) → RowBuilder (pieces join a row where the facing word ends lie level; drop caps go in
                         front of the first line beside them) → ArrangedRows with geometry, LineHeight;
                         ReadingOrderArranger (IReadingOrder) joins them into text
    PostProcessing/      PageLineExtractor (rows → lines; metrics against ColumnEdges, slanted in photos taken at an
                         angle); BookTextComposer: IPageFurnitureRules in order – PageNumberRule (PageNumberPattern,
                         old-style misreads, small roman numerals), RunningLineRule top/bottom (first/last line
                         recurring on nearby pages, TextSimilarity) – → ParagraphBuilder (blocks, short lines, local
                         indent, HeadingFinder) → PageBoundary (paragraph runs on to the next page) → LineJoiner +
                         Hyphenation (the book's own BookVocabulary decides real hyphens) → DialogueRepair: DialogueClosing
                         (closing mark before a SpeechTag – verb and speaker from SpeechTagWords, German and English),
                         DialogueOpening (a dropped opening mark; QuotationMarks: British, American and German pairs),
                         DialogueWithoutMarks (both marks, in the book's QuotationStyle);
                         paragraphs at the top of a page are marked (StartsPage); EditableTextFormatter (a page's own paragraphs, blank lines,
                         "# " headings – EditableTextFormat), read back by PageLineExtractor.FromText (with the
                         page's layout its lines keep the metrics of the recognized lines they still match –
                         RecognizedLineMatch –, used only at the page's edges and for running lines)
    Chapters/            ChapterSuggester: ChapterHeadingPattern (Kapitel/Chapter/Teil/Part + number, Prolog, …;
                         not "Book One of …"), number-only headings, headings at the top of a page (not if they
                         repeat on other pages or repeat the book title); headings below join the title; numbered
                         parts of the book (Part/Teil/Buch/Book, IsPartHeading) are suggested as parts.
                         ChapterDivider: chapter starts → paragraph positions → sections
    Contents/            the printed table of contents (#53): ContentsEntryFinder (lines ending in a page number set
                         apart from the title – shared with ContentsCue) → ContentsReader (IContentsReader, PrintedNumber:
                         l/I/| as 1, no roman numerals); ContentsChapterMatcher (IContentsChapterMatcher): ContentsNumbers
                         (lost hundreds restored from the rising order) → PrintedPageNumbers (removed page numbers,
                         gaps from agreeing neighbours) → ContentsTitle (letters alike, or the start or end of a
                         longer heading) → confirm / add / drop
    PageRoles/           PageRoleClassifier (IPageRoleClassifier): ContentsCue (entries via ContentsEntryFinder) →
                         Contents, IllustrationCue (short labels scattered over the area, no running
                         text) → Illustration, everything else stays Text
    Typography/          QuotationTypesetter (IQuotationTypesetter): TypographicConventions (book's QuotationStyle, else
                         its language → English, German guillemets, German low marks or neutral) → StraightMarks: each
                         ' and " by its MarkPlace (between letters, before a digit or word, after a word) and Elisions
  Bindery.Epub/          EPUB 3 generator
    Writing/             EpubWriter (IEpubWriter): ZIP with mimetype first and stored, container, PackageDocument
                         (OPF: metadata, manifest, spine), NavigationDocument (toc: chapters nested below their part),
                         Stylesheet, CoverDocument +
                         cover.jpg, one SectionDocument per section (first heading h1, later h2, body p,
                         illustration pages as figure with EpubPicture images/illustration-NNN.jpg, IllustrationAlt);
                         EpubLanguage (tag or "und"), XmlText (drops characters XML cannot hold); EpubWriterRules
                         (IEbookRulesVersion "epub"): CurrentVersion is raised whenever the writer changes what an
                         e-book holds or how it looks
    Reading/             EpubReader (IEpubReader): EpubArchive (entries, safe XML, relative hrefs) → PackageReader
                         (container → OPF: title, language, spine, nav) → NavigationReader (toc → spine index, depth) →
                         SectionCounter (streams each section: p/h1/h2 and their characters)
  Bindery.Pipeline/      processing of captures
    Capturing/           CaptureService: camera → capture row + image → thumbnail → split; append, insert, replace;
                         PageDecisionTransfer carries the user's chapters, cover and roles to the new pages on
                         retake and on a mode change; CaptureSharpnessCheck (capture → pages along the split line →
                         ISharpnessMeter)
    Splitting/           PageSplitService: page rows per capture, detected or manual split line
    Preparation/         PageImageService: page → capture image + split line → IPagePreparer, one page at a time
                         (worker and review never hold two decoded pages)
    Processing/          PageProcessingWorker (background loop: split captures without pages, a few per round →
                         claim next page → steps → complete/fail; with nothing to recognize, OutdatedPageDeriver
                         derives a batch of pages again whose derivation_version is older than the rules), steps
                         PrepareImageStep → RecognizeTextStep → DeriveTextStep,
                         ProcessingSignal (wake-up, preferred book, progress events), BookProcessingService
    Text/                BookTextService: pages of a book (book text only) → edited text (with its layout) or
                         layout → BookText;
                         BookOutlineService (text → suggestions, checked against the entries of the contents pages'
                         layouts → stored → chapters), BookContentService (+ divider,
                         cover defaults to the first page, IllustrationPlacement puts illustration pages into the
                         text, IQuotationTypesetter with the book's language); WordSuggestionService (book text pages: edited text →
                         checked, else layout words → IWordSuggester, minus the kept words)
    Review/              PageReviewService: editable text (edited text, else formatted layout, else OCR text), save
                         as UserEdited (keeps confidence, unchanged text is not saved), revert from the stored layout
    Library/             LibraryService; BookCoverThumbnails: cover page (chosen, else first page, else first photo)
                         cut from its photo's preview at the split line, cached by photo, side and split line
    Export/              BookExportService: BookContent + cover and illustration pictures in colour (IPageImageService,
                         one at a time) → IEpubWriter into a
                         work file → export/{bookId}.epub (atomic), marks the content version read before composing
                         and the rules stamp (EbookRulesStamp: "content:1;epub:1;text:1"); GetStateAsync (the one rule
                         whether the e-book is outdated or improvable); BookContentRules (IEbookRulesVersion "content":
                         raised whenever the pipeline's Text/ or Export/ services change what an e-book holds);
                         ExportFileName (title → file name)
    Reading/             ReaderService: export/{bookId}.epub (exported first if missing) → IEpubReader → outline +
                         stored position (kept within the book); an outdated or improvable e-book is opened as it is
                         and marked
    DependencyInjection/ every library: Bindery<Name>ServiceCollectionExtensions.AddBindery<Name>()
  Bindery.App/           net10.0-android – MAUI
    Features/<Name>/     page + view model + AddXxxFeature() per screen (Library, Scan, Pages, BookDetails, Chapters,
                         Review, Export, Reader, …)
                         Library: books with cover preview, title, author, status line (LibraryStatusText: photos, text
                         recognition, "Read: n %", EPUB created, "E-book outdated" or "E-book can be improved"); tap
                         opens the reader if an e-book exists, else
                         the pages (the camera without photos); ⋮ per book: read, continue scanning, pages, rename,
                         book details, export, delete (confirmed); storage and image work off the UI thread
                         Scan: ScanTarget = append / insert at a position / replace one capture (query parameters);
                         one page, two layouts (visual states Portrait/Landscape: controls in a side column);
                         after each photo (append, insert) the sharpness check runs in the background and a blurry
                         photo shows a banner (BlurryCaptureHint) with retake (replaces that capture) and keep
                         Pages: page overview grid – reorder by drag & drop, retake, insert, single/double, delete,
                         page role per side (badge per capture, count of pages left out of the book text), cover,
                         chapter start (opens Chapters at that photo), book details, uncertain text (badge per
                         capture, count, opens Review), warning before a retake or mode change loses edited text,
                         scan more (back to the camera if it came from there), export
                         BookDetails: title, author, language (LanguageOption), cover preview
                         Chapters: chapter list with suggestions (rename, delete, make it a part or a chapter; parts
                         carry a badge, the chapters after them are indented) and the paragraph choice photo by
                         photo (ParagraphCatalog) to add a chapter
                         Split: split line editor – drag/tap the line, detect again, step through double pages
                         Review: prepared page image (ReviewImageCache, ZoomImage) above the editable text, view
                         toggle, step through the book text pages, next uncertain page (or page with misread words),
                         save (also on stepping and leaving), discard changes, retake the photo; misread words of the
                         page (ReviewWordSuggestions, loaded in the background) with Replace / Keep; uncertain words
                         (ReviewWordMarks) as chips – a tap selects the word in the text and zooms the image to it;
                         frames of all marked words over the image; the keyboard resizes the screen here only
                         Export: whether the stored e-book is current, outdated or improvable, what the e-book lacks (pages
                         without text, uncertain pages → Review), create the EPUB, share it, save it to Downloads
                         Reader: HybridWebView (HybridRoot "reader" = Bindery.Reader.Web/src) that requests
                         book/outline.json and book/entry/{entry} (served by WebResourceRequested from the EPUB)
                         and reports ready, position, menu and error as raw messages (Bridge/: JSON records,
                         ReaderJsonContext, ReaderScripts = the calls into the page); toolbar: contents (jump to a
                         chapter; TocLabels indents the chapters of a part), "Aa" (Settings/: ReaderSettingsPanel at the bottom with ReaderSettingsViewModel,
                         ReaderChoice buttons, ReaderPalette = theme colours of the screen), recreate the e-book; a bar
                         above the book offers to recreate an outdated or improvable e-book (recreate / later); a tap in the middle
                         hides the navigation bar
    Features/OcrLab/     debug-only developer screen that runs the OCR engine over benchmark samples,
                         optionally after page preparation (switches per step) and in reading order;
                         double pages via splits.tsv, suggested role per page in results.tsv; with reading order
                         book.txt + removed.tsv + contents.tsv + chapters.tsv per variant (post-processing and
                         chapter suggestion over its text pages, checked against its contents pages, OcrLabBookWriter)
    Controls/            custom MAUI controls (CameraPreview, ZoomImage: double tap, pinch and pan without a scroll
                         view, double taps found from single taps; ImageMark frames drawn over the fitted image,
                         FocusOn a box)
    Features/Shared/     helpers used by several screens (ProcessingStatusText, PagePlaces: "Photo 12 · left",
                         UncertainPages)
    Services/            app services: StartupMaintenance (storage clean-up once per start, in the background),
                         BackgroundProcessing (starts the processing worker once per process)
    Platforms/Android/   native parts (manifest + ReleaseManifestOverlay.xml, activity)
      Camera/            CameraXScanCamera (IScanCamera), CameraPreviewHandler + UseAndroidScanCamera(),
                         ScanOrientationTracker: phone orientation (photos) vs. screen rotation (preview)
      Ocr/               MlKitOcrEngine (IOcrEngine) + AddAndroidOcr()
      Logging/           logcat logger (tag "Bindery") + AddAndroidLog()
      Export/            AndroidDocumentSharing (IDocumentSharing: share sheet via a copy in the cache, MediaStore
                         Downloads) + AddAndroidExport()
    Resources/Strings/   AppResources.resx (English) + AppResources.de.resx; strongly typed class
                         is generated at build time (Bindery.App.Resources.Strings.AppResources)
    Resources/Raw/       raw assets
  Bindery.Reader.Web/    the reader's web part (no .NET project; its src/ is packed as MauiAsset reader/…):
                         src/ index.html, reader.css, ES modules with JSDoc types – main (input), reader (queue of
                         open/turn/jump, footer, debounced position), paginator (CSS columns, page of a position,
                         first visible paragraph), book (fetch outline and sections), settings (names → data
                         attributes on the root, reader.css holds the values), position, gestures, bridge;
                         test/ node --test; package.json (devDependency typescript only), tsconfig (checkJs, strict)
tests/
  Directory.Build.props  shared test settings (xunit.v3, net10.0)
  Bindery.<Library>.Tests/   xUnit, one per library
  Bindery.Architecture.Tests/ dependency rules, test-project rule, 800-line limit, solution/filter sync
docs/decisions/          architecture decision records (NNNN-title.md)
docs/releasing.md        release process: versions, signing key, making a release
tools/
  ocr_benchmark/         OCR benchmark: sample preparation, CER/WER evaluation (see its README)
  scan_stress/           taps the shutter N times via adb and records memory use (stress_capture.py)
  acceptance/            one real book end to end (#17): monitor.py (memory + crashes/ANRs/process events from
                         logcat), report.py snapshot/sample/summary (figures from a copy of the app's database,
                         rough OCR error rate from corrected sample pages); runs/ is gitignored (book text)
  release/               release workflow helpers: release_version.py (version name/code/tag, refuses
                         mismatches), sign_apk.py (apksigner + offline permission check + .sha256),
                         create_signing_key.py (once: release key, environment "release", secrets)
```

Further rules:
- Business logic lives in the libraries and is testable without an emulator. `Bindery.App` contains only
  UI, platform glue and DI composition.
- Platform-specific concerns (camera, OCR engine, file picking/sharing) always go through a Core interface.
- Pages are resolved through DI (Shell `ContentTemplate` + registration in the feature's `AddXxxFeature()`),
  view models are injected into the page constructor. Trigger view model work on page lifecycle events
  from the page's code-behind (`OnAppearing` → `LoadCommand.ExecuteAsync`); the toolkit's
  `EventToCommandBehavior` did not fire for `Appearing` on Android.
- The Android manifest sets `allowBackup="false"` and keeps the app offline: ML Kit's dependencies
  (Firebase DataTransport) declare `INTERNET`, `ACCESS_NETWORK_STATE` and a log upload scheduler. The
  manifest removes the scheduler and `ACCESS_NETWORK_STATE`; `ReleaseManifestOverlay.xml` removes `INTERNET`
  in release builds only (debug builds need it for the debugger). `OfflineManifestRulesTests` guards this.
  After adding an Android dependency, check the release APK: `aapt2 dump permissions <apk>`. The release
  workflow's signing step (`tools/release/sign_apk.py`) refuses an APK that requests a network permission.
- Debug builds are a separate app: application id `io.github.aventinis.bindery.debug`, title "Bindery Dev".
  Releases are `io.github.aventinis.bindery`, signed with the release key. Android installs nothing over an
  app signed with another key, so the ids must differ. The tools under `tools/` default to the debug id
  because `run-as` only works with debuggable apps.
- Per-book storage: `AppDataDirectory/books/{bookId}/` with `captures/` (original photos), `pages/`
  (split/processed pages), `thumbs/`, `export/`. Metadata and processing state in `AppDataDirectory/bindery.db`.
  See [Storage rules](#storage-rules).
- Other languages only behind a Core interface, handing over one page at a time (file path instead of
  large buffers): JavaScript in the reader (one section at a time), possibly Rust later as a native
  image-processing library.
- The internal model (SQLite + page texts) is the source of truth; the EPUB is generated from it. The
  reader displays the generated EPUB.

## Storage rules

- **Schema changes = new migration.** Add `Database/Migrations/MigrationNNN<Name>.cs` with the next
  version and append it to `MigrationCatalog`. Never edit or remove an applied migration – installed apps
  already ran it.
- **Persisted enums** have explicit values; never renumber them. Ids are `Guid.CreateVersion7()` stored as
  text, timestamps are Unix milliseconds, `TimeProvider` supplies the current time.
- **Reading order is computed**, not stored: capture `position`, then page `side`. Capture positions
  per book are contiguous from 0; reordering happens in one transaction.
- **Files follow the database safely:** write files first (atomically via temp file + move), then insert
  rows; delete rows first, then files. A crash may leave orphaned files, never rows without files.
  Files of an entity are named `{id}{extension}`.
- **Repositories own consistency** of their entity's rows and files; callers never delete files directly.
- **Leftovers are cleaned up at start.** `IStorageMaintenance.CleanUpAsync(appStart)` deletes orphaned
  files, `*.tmp` files and directories of deleted books – only files written before the app started, so
  it never races with a capture in progress. Never rely on it for normal deletes.
- A capture's pages depend on its mode: changing the mode deletes its pages (and their texts); the pipeline
  recreates them.
- **Page roles** (`pages.role`, `pages.role_source`): every page is `Text` unless processing suggests
  `Contents` or `Illustration` from its layout, or the user chooses a role. A suggestion is replaced by the
  next recognition or derivation (#46), a role the user chose never is; re-splitting keeps the role. Only `PageRole.IsBookText()`
  decides which pages text post-processing, review and export use. The suggestion is deliberately strict: in
  doubt a page stays text (title pages, dedications, short chapter ends and blank pages are text).
- **Book text is derived, not stored.** Page texts stay what the page shows, line by line in reading order –
  the review (#12) compares them with the photo. The running text (paragraphs, hyphenation resolved, page
  numbers and running headers/footers removed) is composed on demand by `IBookTextService` from the stored
  layouts, or from the text where the user edited it, so improved rules apply to existing books without OCR.
  It loads one layout at a time and keeps only the compact `PageLines`. In doubt a line stays in the text:
  furniture is removed only when it is clearly furniture, and every removed line is reported (`RemovedLines`).
  Dialogue (#50): ML Kit drops most single opening quotation marks of British typesetting (benchmark: 35 of 44), while
  double marks and German guillemets survive. The composed text restores only the clear case – a paragraph that starts
  with a capital letter and whose first quotation mark closes spoken words right after `,` `?` or `!`, with no mark
  opening them and the previous paragraph not ending inside a quotation – by putting the matching opening mark (`'`
  `"` `‘` `“` `»` `„` `›` `‚`) at its start. Speech tags (#87) find the rest: a short curated list of German and
  English verbs of speech with their speaker (`, sagte er`, `, sagte der Bäcker`, `? asked Anna`, `, she said`). A
  quotation still open when a tag follows is closed right before it – German marks before the comma (`»…«, sagte`),
  British and American after it (`'…,' said`) – unless it is closed later before another one opens (a speaker quoting
  someone). A paragraph without any mark whose first sentence ends in a tag of strict form (the speaker ends the
  clause, no `ob`/`dass`/`whether` after it) gets both marks in the book's own style (its prevailing mark – closing
  marks count for their opening mark, since ML Kit drops single openings –, at least 5 and two thirds of all; else
  nothing). Measured on photos before building: 41 of 41 and 16 of 16 right. Closing marks at the end of a paragraph
  without a tag are never added (right in only 1 of 4 English cases, wrong in 1 of the first 4 German ones: the spoken
  words often end before the paragraph does). Pages the user edited (`PageLines.IsChecked`) and headings are left
  alone.
  Text the user edits uses a blank line to separate paragraphs and starts a heading line with "# "
  (`IEditableTextFormatter` writes a recognized page that way, so an edit keeps its paragraphs and headings).
  An edited page is read together with its stored layout (#77): its lines that still match a recognized line
  (letters at least 80 % alike, nearby in order) keep that line's position, so the page's edges keep their cues
  – an indented first line starts a paragraph, a full last line runs on, a header set apart is removed. Within the
  page the text decides: metrics never split a paragraph the user joined or make a heading of an unmarked line.
- **Page derivation** (#46, `pages.derivation_version`): what is stored from a layout – the page text in reading
  order, its confidence and the suggested role – comes from `IPageDerivation`. When its rules change, raise
  `PageDerivation.CurrentVersion`: the worker then derives every completed page with an older version again from
  its stored layout (no OCR), in batches while nothing waits for recognition, and stores the version. Text the user
  edited and a role the user chose stay; a page that is pending again or already current is skipped. A page
  without a layout or whose layout fails is only marked with the version.
- **Review** (#12): a page text is *uncertain* if it is recognized text with an average word confidence below
  `TextConfidence.MinConfidence` (0.7); edited text counts as checked, a blank page is never uncertain. Saving
  stores the text as `UserEdited` and keeps the confidence; discarding restores the recognized text from the stored
  layout (no new OCR). Retaking a photo or changing its mode creates new pages, so the user's text edits on it are
  lost – the app warns first. The review shows the prepared image (transient, one file in the cache directory).
  Words of a recognized page below `TextConfidence.MinWordConfidence` (0.5) are marked (#56): listed to tap and framed
  in the image, using the word boxes of the stored layout (they refer to the same prepared image). `WordMarks` decides:
  suggestions first, then uncertain words, each once and only while it still stands in the editor text; an edited page
  has none. Single uncertain words do not make a page uncertain.
- **Misread words** (#67, `word_dismissals`): suggestions are derived on demand, never stored. A word of a
  recognized page gets one if it occurs at most twice in the book, was recognized with less than 0.8 confidence and
  one typical misreading (`OcrConfusions`) turns it into a word the book uses at least three times and three times as
  often – the book's own spelling, no dictionary. Pages the user edited count as checked: they get no suggestions but
  their words count. Replacing changes the editor text only (saved like any edit); keeping a word stores it per book
  (case ignored, deleted with the book), so no page of the book suggests it again. In doubt no suggestion; nothing
  is replaced without the user.
- **Chapters** (`chapters`, `chapter_dismissals`): a chapter starts at a paragraph of a page – the index among
  the paragraphs that *begin* on that page in the composed book text (a paragraph carried over from the previous
  page does not count); several chapters may start on one page. Chapters are either `Suggested` (from headings
  in the book text, replaced as a whole whenever `IBookOutlineService` runs – on opening the chapter screen and
  for the export) or the `User`'s (added or renamed; never replaced). Deleting a chapter records its start in
  `chapter_dismissals`, so it is not suggested there again; adding one there again is allowed. The suggestion
  is strict like page roles: in doubt no chapter. Pages with the role `Contents` check the suggestions (#53): an
  entry (title and printed page number, read from the stored layout) finds its page by the page numbers the book
  text removed – a page without one by its neighbours – and there confirms a suggestion whose title matches (the
  suggestion takes the entry's title) or adds one at a paragraph that is the title (alone or after a chapter
  number). Only if at least 3 entries and 80 % of the entries whose page the book holds are confirmed, unconfirmed
  suggestions between the first and the last confirmed chapter are dropped. The chapter title is for the table of
  contents only – the
  printed heading stays the first paragraph of the chapter text. Text before the first chapter is an untitled
  section. A start whose paragraph no longer exists moves to the page's last paragraph, or to the next paragraph
  after the page.
  Levels (#52, `chapters.level`): a chapter is a `Chapter` or a `Part`; the table of contents lists the chapters after
  a part below it, up to the next part (two levels only; chapters before the first part and the untitled section stay
  at the top). Only a numbered part of the book (`Part One`, `Zweiter Teil`, `Buch III`, `Book Two`) is suggested as a
  part – acts, sections, prologues and bare numbers stay chapters; an entry the printed contents add is a part if its
  title or heading is one. Changing the level makes the chapter the user's, like renaming it; a retake carries the
  level over.
- **Cover** (`books.cover_page_id`): a page the user chose; without one the first page of the book is the cover.
  Choosing the cover does not change the page's role. Retaking a photo or changing its mode carries the user's
  chapters, cover and role over to the new pages (same side, else the first page); suggestions are found again.
- **Library** (#14): the status a book shows is derived (photos, processing progress, exported e-book), not
  stored – `books.status` is not used yet (#59). Cover previews live in the cache directory
  (`processing/covers/{bookId}-{captureId}-{side}-{left}-{right}.jpg`), cut from the photo's preview, never from
  the full photo; the name changes with everything the picture depends on, older files of the book are removed,
  and deleting a book through `ILibraryService` removes them too.
- **Export** (#13): `IBookExportService` writes the EPUB from `IBookContentService` (book text pages only) to
  `export/{bookId}.epub`, replaced by every export; the previous file stays if writing fails. The EPUB is EPUB 3
  without NCX: `dc:identifier` is `urn:uuid:{bookId}`, a missing or invalid language becomes `und`, each section
  is one XHTML file and one table-of-contents entry (an untitled section is listed under the book title). The
  cover is the cover page prepared again in colour (≤ 1600 px); if that fails, the e-book has no cover. Pages with
  the role `Illustration` (#48) are shown as pictures in the reading flow: placed before the first paragraph that begins
  on a later page (a paragraph running on across the illustration stays whole), after the chapters were suggested and
  before the text is divided, so the picture lands in its chapter (`TextParagraphKind.Illustration`, never part of the
  composed `BookText`). Each is prepared like the cover, one at a time into the work directory, and written as a
  `figure` with `alt` "Abbildung" (German) or "Illustration"; a picture that fails is left out. Pictures are not
  paragraphs: the reading position never anchors on one. Typographic marks (#88): ML Kit returns straight `'` and
  `"`; the e-book's sections (titles, headings, paragraphs) get typographic ones, only for the e-book – page texts,
  review and the book text chapters are suggested from keep the straight marks. The convention follows the book's
  prevailing marks, else its language (`en` → `‘’ “”`; `de` → guillemets: only apostrophes; `„` style → `„“`). Each
  mark is replaced by one character (reading positions keep their offsets): between letters and before a number `’`;
  before a word `’` for a listed elision (`'em`, `'n'`, `'s`, `'rein`), in English `‘` if a capital letter follows or a
  closing mark follows in the paragraph; after a word `’` (English, guillemets) – anything unclear stays straight.
  Sharing copies the file under its title (`ExportFileName`) into the cache; saving to Downloads goes through MediaStore.
  Every generated EPUB must pass epubcheck without warnings (CI job **epub**).
- **Outdated e-book** (#61, `books.content_version`, `books.exported_version`): triggers (migration 010) raise a
  book's content version whenever something the e-book is made from changes – title, author, language, cover;
  captures added, removed, moved or switched in mode; split lines; pages added, removed or given another role; page
  texts and layouts (recognition, derivation, edits, reverts); the user's chapters (also their level, migration 012)
  and chapter dismissals. Every
  update trigger fires only when a value really changes. Not counted: suggested chapters (replaced on every export),
  processing state, confidence, reading positions, reader settings and kept words. The export reads the version
  *before* composing and stores exactly that one as `exported_version` after the file is written, so a change made
  during the export leaves the e-book outdated. `IBookExportService.GetStateAsync` is the one rule: no file → none;
  `exported_version` equal to the content version → current; otherwise (also NULL, e-books made before #61) →
  outdated. New triggers belong in a new migration whenever a new table feeds the e-book.
- **Improvable e-book** (#83, `books.exported_rules`): changes to the *rules* do not touch a row, so each library
  whose rules shape the e-book registers an `IEbookRulesVersion` – `text` (`BookTextRules`, Bindery.Text), `epub`
  (`EpubWriterRules`, Bindery.Epub), `content` (`BookContentRules`, Bindery.Pipeline). **Raise the matching
  `CurrentVersion` in the same change** whenever a rule change alters what an e-book holds or how it looks (see the
  comments on the constants); a refactoring that changes no output raises nothing. The export stores the stamp of all
  versions (`EbookRulesStamp`, ordered by name); a different stamp makes the e-book *improvable* – a milder hint than
  outdated (library, reader bar, export screen), and a change to the book outweighs it. Migration 011 gave e-books
  exported since #61 the stamp `content:1;epub:1;text:1`; an unknown stamp counts as improvable.
- **Reader** (#15): the reader shows the stored `export/{bookId}.epub`; opening a book without one exports it first,
  and "recreate" exports it again; an outdated (#61) or improvable (#83) e-book opens as it is with a bar that offers
  to recreate it – never
  recreated without the user, since that can take a while. C# reads the EPUB
  (`IEpubReader`): the web part gets the outline and one section at a time, never the whole book. The reading
  position (`reading_positions`, one row per book, deleted with the book) is a paragraph anchor, not a page: the
  index of a p/h1/h2 counted over the whole book in spine order, a character offset into it and the progress
  (0–1) for the library. Pages are computed on the device and change with font, screen and rotation; the anchor
  stays. A stored position past the end of a recreated e-book moves to its last paragraph. The position at the
  very start shows the cover.
- **Reader settings** (#16, `reader_settings`: one row, `id = 1`): font size (14–30 px), typeface, line spacing,
  margins and colours apply to every book. They change at once (the page keeps its first paragraph; colours alone do
  not lay the text out again) and are stored in the background. `outline.json` carries them, so the first layout
  already uses them. Values a newer app stored that this version does not know fall back to the defaults. Only
  system fonts are used; nothing is bundled or downloaded.
- **Sharpness** (#55): right after a photo is stored, `ICaptureSharpnessCheck` measures each of its pages (halves along
  the split line, the middle without one) on the reduced decode the gutter detection uses. A page is blurry if its
  text edges are wider than `CaptureSharpness.MaxEdgeWidth` (4.5 px), calibrated on benchmark and live captures
  blurred step by step: no sharp page above it, while blur that clearly raises the recognition error rate is. A page
  with too few edges is never blurry. The result is a hint on the scan screen only: not stored, never blocking, gone
  with the next photo; captures are never refused.
- **Splitting stores a decision, not images.** A double page gets `Left`/`Right` page rows and a split line
  (`capture_splits`: position as a fraction of the *upright* image width, detected or manual). Page images
  are cut from the capture by `IPagePreparer` (#8), never stored as an intermediate copy.
  The fold runs from top to bottom of the upright photo: double pages are photographed in landscape or in
  portrait with the book upright. Photos follow the phone's orientation (the screen's while the phone lies
  flat since the start), so they are upright even with auto-rotate off; the scan screen's fold guide shows
  the line that runs from top to bottom of the photo.
  A book lying sideways in the photo needs a rotation (#30).
  A manual line is never replaced by detection unless the user asks for it.
- **Prepared page images are transient.** `IPageImageService` creates them (cut, crop, deskew, grayscale,
  ≤ 2048 px for ML Kit) right before OCR and they are thrown away afterwards; the pipeline (#9) decides where
  the temporary file lives. The size limit applies to the prepared page, not to the photo: preparation
  decodes only the page's area at the reduced JPEG scale that page needs and holds at most one such bitmap.
  It never rotates by 90° (orientation, #30), does not correct perspective (#32) and does not dewarp curved
  lines.
- Stream images to disk (`IBookFileStore.WriteFileAsync`); never buffer a whole image in memory.
- **The processing queue is the pages table.** `pages.processing_state` (Pending → Processing →
  Completed/Failed) only changes through `IPageProcessingRepository`: claiming is one atomic `UPDATE …
  RETURNING` in reading order (preferred book first), completing and failing only apply to a page that is
  still `Processing` – a page deleted, re-split or reset meanwhile simply drops the result. At start,
  `Processing` pages from a killed run go back to `Pending`. OCR never overwrites text with source
  `UserEdited`. Completing a page also stores its recognized layout (`page_layouts`: blocks, lines and words
  with positions in the prepared image, as JSON) – the source the page text is derived from in reading order;
  the layout is replaced even when the text was edited by the user. Completing a page also stores the suggested
  role unless the user chose one. The worker processes one page at a time; its work file lives in the cache directory and is
  deleted after every page. Anything that creates or resets pages calls `ProcessingSignal.Wake()`.

## Commands

Prerequisites: .NET SDK 10.0.4xx, `maui-android` workload, Android SDK (default `~/Android/Sdk`), and a
**full JDK 17 or 21** (a JRE is not enough); for the reader's web part Node.js 22. If `JAVA_HOME` does not point to one, the build fails with
`XA5300`; the MAUI tooling can install Microsoft OpenJDK into a folder of your choice:

```bash
dotnet workload install maui-android
dotnet build src/Bindery.App -t:InstallAndroidDependencies -f net10.0-android \
  -p:AndroidSdkDirectory=$HOME/Android/Sdk -p:JavaSdkDirectory=$HOME/.local/share/java/microsoft-jdk \
  -p:AcceptAndroidSDKLicenses=True
export JAVA_HOME=$HOME/.local/share/java/microsoft-jdk   # e.g. in ~/.zshrc
```

```bash
dotnet build                                            # whole solution (needs the Android toolchain)
dotnet test                                             # all tests (no device needed)
dotnet test eng/Bindery.Libraries.slnf                      # libraries + tests only, no Android toolchain needed
dotnet test --project tests/Bindery.Architecture.Tests  # a single test project
dotnet build src/Bindery.App -f net10.0-android         # Android build
dotnet build src/Bindery.App -f net10.0-android -t:Run  # deploy the debug app ("Bindery Dev", id …bindery.debug)
adb logcat -s Bindery                                   # app logs (Debug and up in debug builds)

dotnet format --verify-no-changes                       # code style check

cd src/Bindery.Reader.Web && npm ci                     # reader web part: TypeScript compiler only
npm run check                                           # type check of the JavaScript (tsc --checkJs)
npm test                                                # node --test
```

The 800-line limit is checked by `dotnet test` (`LineLimitRulesTests`).

OCR benchmark (photos and transcriptions stay local, never commit them): see
[tools/ocr_benchmark/README.md](tools/ocr_benchmark/README.md); tests: `cd tools/ocr_benchmark && python3 -m unittest`.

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

EPUB validation: `BINDERY_EPUB_SAMPLES=/tmp/epub dotnet test --project tests/Bindery.Epub.Tests` writes sample
books (`EpubSampleTests`); check them with W3C EPUBCheck 5.4.0 (needs Java):
`java -jar epubcheck.jar --failonwarnings /tmp/epub/<sample>.epub`. Check an e-book exported on the phone the
same way (`adb exec-out run-as io.github.aventinis.bindery.debug cat files/books/<id>/export/<id>.epub > book.epub`).

Acceptance run (a real book end to end, #17): see [tools/acceptance/README.md](tools/acceptance/README.md) – start
`monitor.py --run <name>` before scanning, `report.py snapshot` before correcting, `report.py summary` at the end;
needs a debug build (`run-as`). Tests: `python3 -m unittest` in `tools/acceptance`.

Scan stress test (memory over many captures): open a book's scan screen on the device, then
`cd tools/scan_stress && python3 stress_capture.py --count 300 --output results.tsv`; tests:
`python3 -m unittest` in the same folder.

Deploying to Xiaomi/MIUI phones fails with `INSTALL_FAILED_USER_RESTRICTED` if the phone's screen is
locked or *Install via USB* is disabled in the developer options – unlock the phone and confirm the
install prompt.

Development happens on Linux (Fedora). iOS/Mac Catalyst cannot be built here – do not add them as
targets unless explicitly requested.

## Continuous integration

`.github/workflows/ci.yml` runs on every pushed branch and on every pull request (testing the merge result):

- **test** – `dotnet test eng/Bindery.Libraries.slnf` (unit + architecture tests, without MAUI)
- **tools** – `python -m unittest` in `tools/ocr_benchmark`, `tools/scan_stress`, `tools/acceptance` and
  `tools/release`
- **epub** – downloads EPUBCheck (version and sha256 pinned), writes the sample books and validates each with
  `--failonwarnings`
- **reader** – `npm ci`, `npm run check` and `npm test` in `src/Bindery.Reader.Web` (Node 22)
- **android** – installs the `maui-android` workload, builds the app (Debug) and runs
  `dotnet format --verify-no-changes`

`.github/workflows/release.yml` builds the app in Release configuration and publishes signed APKs: a
pre-release `v<version>-dev.<run>` for every push to `dev`, a release for a `vX.Y.Z` tag on `main` (must match
`ApplicationDisplayVersion`), and a probe build signed with a throwaway key for pull requests that touch release
files. The build job never sees the key; only the publish job in the environment `release` (dev, main, v* tags)
does. The version code is the workflow's run number – never rename the file. Details: docs/releasing.md.

A new project must be added to `Bindery.slnx` and – unless it is the app – to `eng/Bindery.Libraries.slnf`;
`SolutionRulesTests` fails otherwise. After pushing, check the run (`gh run watch`) before reporting a
feature as done.

## Code style

- Follow the standard .NET naming and formatting conventions; an `.editorconfig` in the repo root is
  authoritative and `dotnet format` must leave no changes.
- One statement per line, braces on all blocks, file-scoped namespaces.
- Lambdas only where they stay readable (short LINQ projections, event handlers); anything longer
  becomes a named method.
- Nullable reference types enabled, nullable warnings treated as errors (`<WarningsAsErrors>nullable</WarningsAsErrors>`).
- `async`/`await` throughout, no `.Result`/`.Wait()`. Long-running work (OCR, image processing, export)
  never runs on the UI thread. Pass `CancellationToken` through all long-running operations.
- New logic gets unit tests – especially text post-processing and the EPUB generator.
- No new NuGet packages with network/telemetry features. Justify new dependencies in the plan and check
  the license (project is MIT). Versions go into `Directory.Packages.props`.
  Exception: ML Kit (ADR 0001) – its telemetry dependencies stay, but their permissions and upload
  scheduler are stripped from the manifest (see Architecture).
- Stay on .NET 10 (LTS) packages: e.g. CommunityToolkit.Maui ≥ 17 requires .NET 11 – do not upgrade
  across major .NET versions without an explicit decision.

## Git workflow

- `dev` is the integration branch, `main` holds releases. Both are only changed through PRs that the
  user merges (see rule 2). Every merge into `dev` becomes a pre-release; a release is a `vX.Y.Z` tag on
  `main` that the user pushes after merging the release PR, then the version on `dev` is raised
  (docs/releasing.md). Release workflows of skills or plugins never merge, tag or publish on their own.
- Feature branches: `feature/<issue-no>-<short-slug>`, bugfixes: `fix/<issue-no>-<short-slug>`,
  housekeeping: `chore/<short-slug>`.
- Commits follow Conventional Commits (`feat:`, `fix:`, `refactor:`, `test:`, `docs:`, `chore:`) with the
  issue referenced in the body (`Refs #12`).
- **Features are implemented with the project skill `feature`** (`.claude/skills/feature/SKILL.md`):
  branch → plan → approval → implementation → tests → commit → push → test instructions.
  This project skill takes precedence over generic feature-workflow skills.

## Planning

The MVP issue list is in [docs/MVP-ISSUES.md](docs/MVP-ISSUES.md) (created as GitHub issues #1–#17,
milestone "MVP").

After the MVP, issue #70 holds the roadmap: results first (milestone `Better results`), then usability
(`Usability`), then visual design (`Visual design`). Pick the next issue from it and check items off there
when their issues close.
