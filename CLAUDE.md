# CLAUDE.md – Bindery

## What this is

Bindery is an **offline Android app** for scanning physical books, converting them to text via OCR,
exporting them as **e-books (EPUB 3)** and reading them in the same app. It replaces a workflow of scanner apps
that crash after ~100 pages, merged PDFs, separate OCR and a PDF reader full of blur and skew.

The **guiding principles** every change is measured against:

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
   own feature branch and opening a PR for it is fine.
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

## Documentation

This file holds what every task needs. Details live in separate files – **read the matching file before working
in its area**, and update it in the same branch when a change alters what it describes:

| File | Read it before … |
|---|---|
| [docs/architecture/structure.md](docs/architecture/structure.md) | adding a type, folder or project; finding where something lives; app conventions (DI of pages, offline manifest, debug app id) |
| [docs/architecture/storage.md](docs/architecture/storage.md) | touching the database, migrations, the file store or the processing queue |
| [docs/architecture/capture-and-images.md](docs/architecture/capture-and-images.md) | changing the scan screen, the sharpness hint, splitting or page preparation |
| [docs/architecture/book-text.md](docs/architecture/book-text.md) | changing page roles, derivation, post-processing, dialogue, review, misread words, chapters or the cover |
| [docs/architecture/export-and-reader.md](docs/architecture/export-and-reader.md) | changing the library, the export, rule versions, typography, the EPUB writer or the reader |
| [docs/architecture/ui-style.md](docs/architecture/ui-style.md) | changing a screen's XAML or look: colour and size tokens, shared styles, icons, light/dark mode |
| [docs/testing.md](docs/testing.md) | changing anything measured on real data: splitting, preparation, OCR, text rules, EPUB output |
| [docs/development.md](docs/development.md) | setting up the toolchain or deploying to a phone |
| [docs/releasing.md](docs/releasing.md) | versions, signing, releases |
| [docs/decisions/](docs/decisions/) | revisiting a past decision (ADRs, `NNNN-title.md`); add one for a new far-reaching decision |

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

## Architecture at a glance

- `Bindery.Core` – domain models and abstractions, no MAUI. Every other library depends only on it.
- `Bindery.Storage` – SQLite repositories (hand-written SQL, numbered migrations), per-book file storage.
- `Bindery.Imaging` – SkiaSharp: thumbnails, gutter detection, sharpness, page preparation.
- `Bindery.Text` – reading order, page roles, book text post-processing, chapters, printed contents, word check,
  typography.
- `Bindery.Epub` – EPUB 3 writer and reader.
- `Bindery.Pipeline` – captures, splitting, the processing worker, book text/outline/content, review, library,
  export, reader services.
- `Bindery.App` – `net10.0-android` MAUI app: `Features/<Name>/` (page + view model + `AddXxxFeature()`),
  controls, platform glue under `Platforms/Android/` (CameraX, ML Kit, logging, sharing, the processing service).
- `Bindery.Reader.Web` – the reader's web part (ES modules with JSDoc types, no .NET project).
- `tests/Bindery.<Library>.Tests` – one per library; `Bindery.Architecture.Tests` enforces dependencies, test
  projects, the 800-line limit and solution/filter sync.

The full layout is in [structure.md](docs/architecture/structure.md). Rules that hold everywhere:

- Business logic lives in the libraries and is testable without an emulator; `Bindery.App` contains only UI,
  platform glue and DI composition. Platform concerns (camera, OCR engine, sharing) go through a Core interface.
- The internal model (SQLite + page texts and layouts) is the source of truth; the book text is derived on demand
  and the EPUB is generated from it. The reader shows the generated EPUB.
- Storage essentials (details in [storage.md](docs/architecture/storage.md)): schema changes are a new migration,
  never an edited one; persisted enums keep their values; files are written before rows and deleted after them;
  images are streamed to disk, never buffered whole; the pages table is the processing queue.
- Rule versions (details in [export-and-reader.md](docs/architecture/export-and-reader.md)): a change that alters
  what an e-book holds or how it looks raises the matching `CurrentVersion` (`BookTextRules`, `EpubWriterRules`,
  `BookContentRules`) in the same change; a change to what is stored from a layout raises
  `PageDerivation.CurrentVersion`.
- Book photos, transcriptions and recognized text are copyrighted: they stay in the gitignored folders under
  `tools/` and on the device, never in the repo, issues, PRs or tests. Test texts are written from scratch.

## Commands

```bash
dotnet build                                            # whole solution (needs the Android toolchain)
dotnet test                                             # all tests (no device needed)
dotnet test eng/Bindery.Libraries.slnf                  # libraries + tests only, no Android toolchain needed
dotnet test --project tests/Bindery.Architecture.Tests  # a single test project
dotnet build src/Bindery.App -f net10.0-android         # Android build
dotnet build src/Bindery.App -f net10.0-android -t:Run  # deploy the debug app ("Bindery Dev", id …bindery.debug)
adb logcat -s Bindery                                   # app logs (Debug and up in debug builds)

dotnet format --verify-no-changes                       # code style check

cd src/Bindery.Reader.Web && npm ci                     # reader web part: TypeScript compiler only
npm run check                                           # type check of the JavaScript (tsc --checkJs)
npm test                                                # node --test
```

Toolchain setup (JDK, Android SDK): [development.md](docs/development.md). Benchmarks, live samples, EPUB
validation and the tools under `tools/`: [testing.md](docs/testing.md). Development happens on Linux (Fedora);
do not add iOS/Mac Catalyst targets unless explicitly requested.

## Continuous integration

`.github/workflows/ci.yml` runs on every pushed branch and pull request: **test** (library and architecture
tests), **tools** (Python unit tests under `tools/`), **epub** (sample books through EPUBCheck with
`--failonwarnings`), **reader** (type check and tests of the web part) and **android** (Debug build and
`dotnet format --verify-no-changes`). `release.yml` publishes signed APKs ([releasing.md](docs/releasing.md)).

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
  scheduler are stripped from the manifest (see [structure.md](docs/architecture/structure.md#conventions)).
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
  branch → plan → approval → implementation → tests → commit → push → pull request → test instructions.
  This project skill takes precedence over generic feature-workflow skills.

## Planning

The MVP issue list is in [docs/MVP-ISSUES.md](docs/MVP-ISSUES.md) (created as GitHub issues #1–#17,
milestone "MVP").

After the MVP, issue #70 holds the roadmap: results first (milestone `Better results`), then usability
(`Usability`), then visual design (`Visual design`). Pick the next issue from it and check items off there
when their issues close.
