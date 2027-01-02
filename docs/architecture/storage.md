# Storage and processing

How metadata, files and processing state are stored and kept consistent. Read it before touching the database,
the file store, migrations or the processing queue.

Part of the project documentation; [CLAUDE.md](../../CLAUDE.md) says when to read it. Keep it current: a change
that alters what is described here updates this file in the same branch.

## Rules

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
  deleted after every page. Anything that creates or resets pages calls `ProcessingSignal.Wake()`. From the first
  waiting page or capture until none is left the worker counts as working (`IBookProcessingService.IsWorking`); the app
  then keeps a foreground service, so recognition goes on in the background
  ([ADR 0002](../decisions/0002-background-processing.md)). Pausing it from the notification cancels the run; the page
  in progress goes back to `Pending` when it starts again.
- **Pictures within text pages** (#92, migration 13): `page_pictures` holds one row per picture (region in fractions of
  the prepared page, `source` Suggested/User, `dismissed`), deleted with its page. `pages.picture_version` records the
  finder rules a page was searched with; completing a page stores the pictures the step found, and
  `IPagePictureRepository.ReplaceAsync` updates pages searched with older rules (guarded like the derivation: only
  completed pages with an older version). Replacing keeps pictures the user marked and dismissed ones, and adds no
  suggestion whose middle lies in one of them; suggestions found again unchanged keep their rows. Changes to
  `page_pictures` raise the book's content version. `GetOutdatedAsync` returns text and illustration pages (#103),
  so a picture across a double page on illustration pages is searched again too.
