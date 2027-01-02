# Book text, review and chapters

How recognized pages become the book text: page roles, derivation, post-processing (furniture, paragraphs,
hyphenation, dialogue), review, misread words, chapters and the cover. Read it before changing anything in
`Bindery.Text` or the pipeline's `Text/` and `Review/` services.

Part of the project documentation; [CLAUDE.md](../../CLAUDE.md) says when to read it. Keep it current: a change
that alters what is described here updates this file in the same branch.

## Rules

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
- **Pictures within text pages** (#92): processing searches every text page for pictures next to its text
  (`IPictureRegionFinder`, see [capture-and-images.md](capture-and-images.md)) and stores them per page
  (`page_pictures`). In the book text a line whose middle lies within a shown (not dismissed) picture is left out
  unless it reads like running text (at least 4 words, confidence ≥ 0.6) or ends a paragraph of it (right below a
  running line, starting where it starts) – map labels, lettering and letters misread in a drawing go, text that runs
  beside or into a picture stays (`PictureLines`, reported as `RemovedLineReason.Picture`). Measured on the live
  captures: 7 lines left out for 35 pictures – single misread letters and a page number –, one paragraph end kept. Each picture is placed
  before the first line below its top (`PageLinePicture`) and, after furniture and paragraphs, after the last paragraph
  that begins above it (`BookPicture.Position`, `PagePictureAnchors`): a paragraph that runs on past the picture stays
  whole, also across a page. A page whose text the user edited keeps its text as written; its pictures go before the
  text if they sit in the upper half, else after it. The pictures are not part of `BookText.Paragraphs`, so chapters,
  dialogue repair and the word check never see them; `BookContentService` puts them into the flow
  (`PicturePlacement`) before the illustration pages. Chapter starts count only text paragraphs; pictures right before
  a chapter's first paragraph on the same page open the chapter. The review shows the formatted layout without the
  labels, so an edit does not bring them back. Confirming, removing or adding pictures in the review is #100.
- **Pictures across a double page** (#102, #103): two pictures are one across the double page (`PictureSpreadFinder`)
  when:
  - they lie on the left and the right page of the same capture, each a text or an illustration page (contents and
    skipped pages take no part);
  - the left one reaches to ≥ 0.88 of its page's width and the right one starts at ≤ 0.12;
  - they share at least 0.4 of the taller one's height. Only dismissed pictures are left out.

  The height is only a loose cue. Text above one half lets it start up to 0.18 of the page lower. A small picture
  beside a full-page one, where both touch the fold, shares only 0.22 and stays apart. Measured on the live captures:
  the 7 spreads of the picture sample pair up (shared height 0.58–0.92), no other capture does, and the full-page map
  pairs as well. The rule works on what is stored, so no search runs again. The picture is shown once, at the place
  of its left half. `SpreadVisibility` leaves out the right half whenever the left half is shown, whether as a picture
  within a text page or as an illustration page. A right half on an illustration page leaves out that whole page.
  The labels in both halves stay out of the text, and each page keeps its own text.

  Illustration pages pair by the same rule (#103): the full-page map over a double page is suggested as two
  illustration pages, and their pictures pair up. A check on the photo whether the drawing runs on over the fold was
  measured and dropped. Ink profiles in strips beside the fold correlate at 0.01–0.78 for the real spreads, but up to
  0.63 for swapped halves of different captures and 0.70 for two separate pictures. The ink along the fold mixes with
  the fold's shadow. So two separate pictures that are both printed up to the fold, at the same height, are joined
  like a spread.
- **Reading order** (#40, #94): page text comes from the positions of the recognized lines, not from the engine's
  blocks (`ReadingOrder/`). Pieces of a line join where the facing word ends lie level, so a line bent towards the
  gutter stays one line. Where ML Kit splits such a line it sometimes reads the word at the split in both pieces; the
  pieces then overlap and would become two rows in the wrong order. `RepeatedWords` drops the shorter copy first: the
  last word of one piece and the first of a piece further right at the same height (similar word heights, so a drop
  cap is never a copy), covering each other for at least half the narrower width, reading alike (same letters, or a
  part of at least three letters at its beginning or end). Measured on the benchmark's curl variants, this was the
  only ordering error: CER `2048-curl2` 3.4 → 3.0 %, `2048-curl4` 3.9 → 3.4 %; the rest is recognition (merged
  words). No rule based on the local slope of the lines was needed. The flat benchmark, the live pages and 110 pages
  of the picture book come out byte for byte unchanged; in a 401-page book scanned on the phone it joined 48 split
  lines on 45 pages, 15 of which had come out in the wrong order.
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
