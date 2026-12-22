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
   justification, written as a comment at the top of the file and in the PR description.
   **Never** stay under the limit by compressing code: no unreadable one-liners or chained lambdas, no
   multiple statements per line, no removed blank lines or braces, no violations of the style rules below.
4. **Modular by design.** See [Modularity](#modularity).

## Tech stack

| Area               | Choice                                                                |
|--------------------|-----------------------------------------------------------------------|
| Language/framework | C# / .NET 10, .NET MAUI, initially only `net10.0-android`             |
| UI pattern         | MVVM with `CommunityToolkit.Mvvm`, DI via `MauiProgram`, Shell navigation |
| Camera             | `CommunityToolkit.Maui.Camera`; native CameraX implementation under `Platforms/Android` if needed |
| OCR                | On-device, behind `IOcrEngine` (candidates: Google ML Kit Text Recognition v2 *bundled*, Tesseract) – decided in the OCR spike issue |
| Image processing   | SkiaSharp (cropping, rotation, grayscale, gutter detection)           |
| Persistence        | SQLite (`sqlite-net-pcl`) for metadata, file system for images         |
| E-book             | Own EPUB 3 generator (ZIP + XHTML + OPF + nav)                         |
| Reader             | `WebView` with local HTML/CSS/TypeScript (candidate: foliate-js) and a C# ↔ JS bridge |
| Tests              | xUnit, one test project per library                                   |
| Tooling            | Python scripts under `tools/` (OCR benchmarks, test data) – not part of the app |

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
  implementations are `internal` (`InternalsVisibleTo` for tests).

## Architecture (planned)

```
Bindery.sln
src/
  Bindery.Core/          domain models (Book, ScanCapture, Page, PageText, Chapter, ProcessingState)
                         and abstractions (IBookRepository, IOcrEngine, IProcessingStep, …) – no MAUI
  Bindery.Storage/       SQLite repositories, per-book file storage
  Bindery.Imaging/       gutter detection, split, deskew, crop (SkiaSharp)
  Bindery.Text/          paragraph building, dehyphenation, header/footer removal, chapter heuristics
  Bindery.Epub/          EPUB 3 generator
  Bindery.Pipeline/      persistent per-page processing queue, resumable
  Bindery.App/           net10.0-android – MAUI
    Features/<Name>/     View + ViewModel per screen, grouped by feature (Library, Scan, Reader, …)
    Services/            MAUI-specific implementations of Core interfaces
    Platforms/Android/   native parts (OCR binding, CameraX if needed, foreground service)
    Resources/Strings/   .resx (no hard-coded UI strings)
    Resources/Raw/reader/  reader web assets (TypeScript build output)
tests/
  Bindery.<Library>.Tests/  xUnit, one per library
tools/                   Python helper scripts (benchmarks, prototypes)
```

Further rules:
- Business logic lives in the libraries and is testable without an emulator. `Bindery.App` contains only
  UI, platform glue and DI composition.
- Platform-specific concerns (camera, OCR engine, file picking/sharing) always go through a Core interface.
- Per-book storage: `AppDataDirectory/books/{bookId}/` with `captures/` (original photos), `pages/`
  (split/processed pages), `thumbs/`, `export/`. Metadata and processing state in SQLite.
- Other languages only behind a Core interface, handing over one page at a time (file path instead of
  large buffers): TypeScript in the reader, possibly Rust later as a native image-processing library.
- The internal model (SQLite + page texts) is the source of truth; the EPUB is generated from it. The
  reader displays the generated EPUB.

## Commands

```bash
# One-time: MAUI workload for Android (Android SDK + JDK 17/21 also required)
dotnet workload install maui-android

dotnet build                                            # whole solution
dotnet test                                             # all unit tests (no Android needed)
dotnet build src/Bindery.App -f net10.0-android         # Android build
dotnet build src/Bindery.App -f net10.0-android -t:Run  # deploy to connected device/emulator
adb logcat | grep -i bindery                            # device logs

# Find code files over the 800-line limit
find src tests tools -type f \( -name '*.cs' -o -name '*.xaml' -o -name '*.ts' -o -name '*.py' -o -name '*.rs' \) \
  -not -path '*/obj/*' -not -path '*/bin/*' -not -name '*.g.cs' -exec wc -l {} + | awk '$2 != "total" && $1 > 800'
```

Development happens on Linux (Fedora). iOS/Mac Catalyst cannot be built here – do not add them as
targets unless explicitly requested.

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
  the license (project is MIT).

## Git workflow

- `dev` is the integration branch, `main` holds releases. Both are only changed through PRs that the
  user merges (see rule 2).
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
