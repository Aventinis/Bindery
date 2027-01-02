# Project structure

Where everything lives: solution, projects, folders and their main types, and the conventions that hold across
them. Read it before adding a type, a folder or a project.

Part of the project documentation; [CLAUDE.md](../../CLAUDE.md) says when to read it. Keep it current: a change
that alters what is described here updates this file in the same branch.

## Layout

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
                         BookVersions (content version + version and rules the e-book was made from); PagePicture +
                         PictureSource (a picture within a text page, #92)
    Storage/             repository interfaces (incl. IPageProcessingRepository = the OCR queue,
                         IPageDerivationRepository → OutdatedPage, IPagePictureRepository, IWordDismissalRepository,
                         IBookVersionRepository),
                         IBookFileStore,
                         IStorageMaintenance, EntityNotFoundException
    Splitting/           IPageSplitService, CaptureSplit (split line of a double page), SplitSource
    Ocr/                 IOcrEngine, OcrOptions, OcrResult → OcrBlock → OcrLine → OcrWord
    Scanning/            IScanCamera (platform camera), ICaptureService, ScanSummary, CaptureThumbnail,
                         ICaptureSharpnessCheck → CaptureSharpness of PageSharpness (the one rule which pages are blurry),
                         IScanSessionRecovery (the open scan screen → InterruptedScanSession after an app end, #27) over
                         IScanSessionStore (platform: keeps a ScanSession across app ends)
    Imaging/             IThumbnailRenderer (whole image or a HorizontalRange strip), IGutterDetector, GutterDetection, PixelSize,
                         IPagePreparer + PagePreparationRequest/Options (optional Region), PreparedPage, ISharpnessMeter →
                         PartSharpness, IPictureRegionFinder → PictureRegion (pictures within a text page, #92),
                         ISpreadPictureRenderer + SpreadPictureRequest (a picture across a double page, #102)
    Preparation/         IPageImageService (page id → prepared image, transient; two halves of a picture across a
                         double page → one image, #102)
    Text/                IReadingOrder (recognized layout → text in reading order), IPageRoleClassifier,
                         IPageDerivation (layout → DerivedPage: text, confidence, suggested role; Version),
                         text post-processing: IPageLineExtractor (layout or edited text → PageLines of TextLines
                         with TextLineMetrics, PageLinePicture), IBookTextComposer (pages → BookText: TextParagraphs +
                         RemovedLines + BookPictures),
                         IBookTextService (stored book → BookText); chapters: IChapterSuggester (BookText →
                         ChapterSuggestions), IChapterDivider (BookText + chapters → ChapterTexts), printed
                         contents: IContentsReader (layout → ContentsEntry: title, printed page number),
                         IContentsChapterMatcher (suggestions checked against the entries),
                         IBookOutlineService (stored book → BookOutline: text, page order, chapters with fresh
                         suggestions), IBookContentService (export entry point → BookContent: book, cover page,
                         sections), ITypesetter (sections + language → typographic marks, dashes and ellipses, #88, #97); review: IEditableTextFormatter (PageLines → the text the user edits),
                         IPageReviewService (load / save / revert one page → PageReview); misread words:
                         IPageWordExtractor (layout or text → PageWords of RecognizedWords), IWordSuggester (→
                         PageWordSuggestions of WordSuggestion: IsIn / FindIn / ApplyTo a text), IWordSuggestionService
                         (stored book → suggestions; keep a word); WordText (word without punctuation, whole-word
                         search and replace), ReviewWords (layout words with boxes in PageReview), WordMarks (the one
                         rule which words the review marks → WordMark: Suggestion, then Uncertain)
    Processing/          IPageProcessingStep + PageProcessingContext, PageRecognition, IPageProcessingWorker,
                         IBackgroundProcessing (start / pause the worker), IBookProcessingService (progress per book,
                         retry failed, prioritize, IsWorking while pages wait), BookProcessingProgress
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
                         PagePictureRepository (pictures per page, pages searched by older finder rules);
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
                         size allows) → PageStraightener (turn, cut, scale and gray in one draw; a Region is cut
                         from the page drawn at the size the region's limit allows). SkiaSpreadPictureRenderer (#102):
                         both pages analysed → SpreadHalf each → SpreadLayout (widened to the fold, joined at its
                         middle, SpreadStrip per page) → each page's part decoded and drawn into its strip
    Pictures/            SkiaPictureRegionFinder (#92, ≤ 1000 px copy): InkMask → PicturePage (PictureGrid of half-line
                         cells minus TextColumn lines, SearchArea) → CellGroups (closing, flood fill) → CellBox →
                         PictureRules
  Bindery.Text/          text from recognized layouts: reading order, page roles, post-processing, chapters
    Derivation/          PageDerivation (IPageDerivation): reading order + role classifier + average confidence;
                         CurrentVersion is raised whenever ReadingOrder/ or PageRoles/ change
    Rules/               BookTextRules (IEbookRulesVersion "text"): CurrentVersion is raised whenever ReadingOrder/,
                         PostProcessing/, Chapters/, Contents/ or Typography/ change the book text, the chapters or
                         the e-book's marks
    WordCheck/           PageWordExtractor (whole words with their confidence; parts of a word broken at a line end,
                         also with the hyphen on its own, are left out) → WordSuggester: book vocabulary (case
                         ignored) + OcrConfusions (a/ä, B/ß, rn/m, l/I/1, …, one place at a time) + WordSuggestionRules
    ReadingOrder/        ArrangedPage: RepeatedWords (a word read twice where the engine split a bent line, #94) →
                         LayoutRegions (bands at wide gaps, columns only if both sides hold running
                         text) → RowBuilder (pieces join a row where the facing word ends lie level; drop caps go in
                         front of the first line beside them) → ArrangedRows with geometry, LineHeight;
                         ReadingOrderArranger (IReadingOrder) joins them into text
    PostProcessing/      PageLineExtractor (rows → lines; metrics against ColumnEdges, slanted in photos taken at an
                         angle; PictureLines leaves out the labels within pictures, #92); PagePictureAnchors (pictures
                         placed after the paragraphs that begin above them); BookTextComposer: IPageFurnitureRules in order – PageNumberRule (PageNumberPattern,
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
    Typography/          Typesetter (ITypesetter): TypographicConventions (book's QuotationStyle, else
                         its language → English, German guillemets, German low marks or neutral); Dashes (hyphen
                         between spaces → –) → StraightMarks: each
                         ' and " by its MarkPlace (between letters, before a digit or word, after a word) and Elisions
                         → Ellipses (... → …)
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
    Capturing/           CaptureService: camera → capture row + image → thumbnail (the worker splits new and inserted
                         captures; a retake splits at once, SplitTiming); append, insert, replace;
                         PageDecisionTransfer carries the user's chapters, cover and roles to the new pages on
                         retake and on a mode change; CaptureSharpnessCheck (capture → pages along the split line →
                         ISharpnessMeter); ScanSessionRecovery (offers an interrupted scan session once per start, at
                         most a day old, its book still there, insert position within the captures)
    Splitting/           PageSplitService: page rows per capture, detected or manual split line
    Preparation/         PageImageService: page → capture image + split line → IPagePreparer, or a picture across a
                         double page → ISpreadPictureRenderer, one at a time (worker, export and review never hold
                         two decoded pages)
    Pictures/            PictureSpreadFinder (IPictureSpreadFinder): the pictures across a double page (PictureSpread,
                         #102) among the stored pictures of each capture's two pages, text or illustration pages
                         (#103)
    Processing/          PageProcessingWorker (background loop: split captures without pages, a few per round →
                         claim next page → steps → complete/fail; with nothing to recognize, OutdatedPageDeriver
                         derives a batch of pages again whose derivation_version is older than the rules, then
                         OutdatedPictureFinder searches pages again whose picture_version is older), steps
                         PrepareImageStep → RecognizeTextStep → DeriveTextStep → FindPicturesStep,
                         ProcessingSignal (wake-up, preferred book, progress events, working state),
                         BookProcessingService, BackgroundProcessing (IBackgroundProcessing: one run of the worker at a
                         time, paused from the notification, started again when the app comes back)
    Text/                BookTextService: pages of a book (book text only) → edited text (with its layout) or
                         layout → BookText;
                         BookOutlineService (text → suggestions, checked against the entries of the contents pages'
                         layouts → stored → chapters), BookContentService (+ divider,
                         cover defaults to the first page, PicturePlacement puts the pictures within text pages and
                         IllustrationPlacement the illustration pages into the text – SpreadVisibility leaves out the
                         right half of a picture across a double page (#102, #103) –, ITypesetter with the book's
                         language); WordSuggestionService (book text pages: edited text →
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
                         FocusOn a box); IconExtension ({controls:Icon Glyph=…}: a themed icon for toolbar items)
    Features/Shared/     helpers used by several screens (ProcessingStatusText, PagePlaces: "Photo 12 · left",
                         UncertainPages)
    Services/            app services: StartupMaintenance (storage clean-up once per start, in the background),
                         PreferencesScanSessionStore (IScanSessionStore in the app's preferences)
    Platforms/Android/   native parts (manifest + ReleaseManifestOverlay.xml, activity)
      Camera/            CameraXScanCamera (IScanCamera), CameraPreviewHandler + UseAndroidScanCamera(),
                         ScanOrientationTracker: phone orientation (photos) vs. screen rotation (preview)
      Ocr/               MlKitOcrEngine (IOcrEngine) + AddAndroidOcr()
      Processing/        recognition in the background (#34, docs/decisions/0002-background-processing.md):
                         ProcessingKeepAlive (starts ProcessingForegroundService while the worker is working, stops
                         it 30 s after it ran out of pages, updates the notification), ProcessingForegroundService
                         (dataSync foreground service: notification + partial wake lock, stop action pauses the
                         worker), ProcessingNotification (book, progress, open, stop) + UseAndroidProcessingService()
      Logging/           logcat logger (tag "Bindery") + AddAndroidLog()
      Export/            AndroidDocumentSharing (IDocumentSharing: share sheet via a copy in the cache, MediaStore
                         Downloads) + AddAndroidExport()
    Resources/Strings/   AppResources.resx (English) + AppResources.de.resx; strongly typed class
                         is generated at build time (Bindery.App.Resources.Strings.AppResources)
    Resources/Styles/    the visual language (docs/architecture/ui-style.md): Colors.xaml (colour tokens, light/dark),
                         Dimensions.xaml (type scale, spacing, radii, touch targets), Styles.xaml (implicit and
                         named styles), IconGlyphs (icons of the bundled font), AppColors (tokens for code)
    Resources/Fonts/     Open Sans (text), MaterialSymbolsOutlined.ttf (icons, a subset: docs/development.md)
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
docs/architecture/       structure (this file), storage, capture-and-images, book-text, export-and-reader
docs/decisions/          architecture decision records (NNNN-title.md)
docs/development.md      toolchain setup, deploying to a phone
docs/testing.md          benchmarks, live samples, EPUB validation, tools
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

## Conventions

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
  See [storage.md](storage.md).
- Other languages only behind a Core interface, handing over one page at a time (file path instead of
  large buffers): JavaScript in the reader (one section at a time), possibly Rust later as a native
  image-processing library.
- The internal model (SQLite + page texts) is the source of truth; the EPUB is generated from it. The
  reader displays the generated EPUB.
