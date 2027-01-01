# Library, export and reader

What the library shows, how the e-book is written and kept up to date (outdated and improvable e-books, rule
versions), typographic marks, and how the reader shows it. Read it before changing the library, the export,
the EPUB writer or the reader.

Part of the project documentation; [CLAUDE.md](../../CLAUDE.md) says when to read it. Keep it current: a change
that alters what is described here updates this file in the same branch.

## Rules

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
  `figure` with `alt` "Abbildung" (German) or "Illustration"; a picture that fails is left out. Pictures within text
  pages (#92) are placed by the book text ([book-text.md](book-text.md)) and cut from their page prepared the same way
  (`PagePreparationOptions.Region`, the size limit applies to the picture); their paragraph and `EpubIllustration`
  carry the picture id, which tells them apart from an illustration page. A picture across a double page (#102) is
  cut once from the capture's photo (`IPageImageService.PrepareSpreadAsync`, see
  [capture-and-images.md](capture-and-images.md)) under the id of its left half. If joining fails, the left half is
  shown alone. An illustration page that holds the left half of such a picture (#103) shows the joined picture under
  its page, and the whole page if joining fails. Pictures are not
  paragraphs: the reading position never anchors on one. Typographic marks (#88): ML Kit returns straight `'` and
  `"`; the e-book's sections (titles, headings, paragraphs) get typographic ones, only for the e-book – page texts,
  review and the book text chapters are suggested from keep the straight marks. The convention follows the book's
  prevailing marks, else its language (`en` → `‘’ “”`; `de` → guillemets: only apostrophes; `„` style → `„“`). Each
  mark is replaced by one character (reading positions keep their offsets): between letters and before a number `’`;
  before a word `’` for a listed elision (`'em`, `'n'`, `'s`, `'rein`), in English `‘` if a capital letter follows or a
  closing mark follows in the paragraph; after a word or a dash `’` (English, guillemets) – anything unclear stays
  straight. Dashes and ellipses (#97), in the same place and before the marks: ML Kit returns a hyphen between spaces
  for a printed dash and three dots for an ellipsis. A hyphen after a space and before a space, the end, punctuation or
  a closing mark becomes `–` with the spaces kept (German and British setting; American `—` is not detected), except
  between numbers; hyphens at or inside a word and `--` stay. Three dots become `…`, four `….`; two and longer runs
  stay. An ellipsis shortens the paragraph by two characters, so a stored offset may point up to two characters
  further per ellipsis after the e-book is recreated – still on the same page.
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
