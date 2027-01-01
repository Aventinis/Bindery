---
name: feature
description: Bindery project workflow for implementing a feature or GitHub issue – create a branch (default base dev), write a plan and get it approved, implement, test, commit, push, open a pull request and give the user test instructions. Always use it when the user wants a feature, an issue (e.g. "#12", "do issue 5", "mach Issue 5") or new functionality implemented in this repo, even without saying "skill". Takes precedence over generic feature-workflow skills in this project. Not for plain questions, reviews or one-line fixes unless the user asks for it.
argument-hint: "<issue no. or feature description> [from <base branch>]"
---

# Feature workflow (Bindery)

Input: `$ARGUMENTS`

Work through the nine steps **in order**. Never skip a step silently: if one is impossible (e.g. no
Android SDK for the build), say so clearly and continue with the rest where it makes sense.

Language: talk to the user in the language they write in. Everything that goes into the repo or onto
GitHub (code, comments, docs, commits, branch names, PRs, issue comments) is **English** – see the
mandatory rules in CLAUDE.md.

## 0. Clarify the input

- Issue number given (`#12`, `12`, `issue 12`)? → read `gh issue view <no>`. Title, description and
  acceptance criteria are the requirements.
- Free text only? → the text is the requirement. If a matching issue exists
  (`gh issue list --search "…"`), briefly ask whether it belongs to it.
- Base branch: if the user names one ("from main", "based on feature/7-…", "von main"), use it,
  otherwise `dev`.
- If the requirement is too unclear for a sensible plan, ask **now** – not after implementing.
- Check open Dependabot and CodeQL alerts (commands in CLAUDE.md, rule 5) and mention any in the plan.

## 1. Create the branch

```bash
git status --porcelain          # must be empty
git fetch origin
git switch <base>
git pull --ff-only origin <base>
git switch -c feature/<issue-no>-<short-slug>
```

- Working tree not clean → **stop and ask** (stash? commit? abort?). Never discard anything on your own.
- Slug: English, kebab-case, 2–5 words (`feature/7-double-page-split`). Without an issue:
  `feature/<slug>`. Bugfix issues: prefix `fix/`.
- If the branch already exists, ask whether to continue on it.

## 2. Write the plan

Read the relevant code first (CLAUDE.md, the docs file its Documentation table names for the area, affected
projects/files), then present the plan in the chat (in the user's language):

```
## Plan: <feature>
**Goal:** 1–2 sentences on what the user can do afterwards.
**Branch:** feature/… (base: …)
**Implementation:**
1. … (project/file/class – what changes)
2. …
**New types/projects:** which interfaces, classes and projects are added and where they live
**New dependencies:** none | package X (reason, license)
**Tests:** which unit tests are added/changed, what needs manual checking
**Risks / open questions:** …
**Out of scope:** … (deliberate boundaries)
```

Check the plan against CLAUDE.md – guiding principles (memory: max. one full image in RAM; resumable;
offline), modularity (right project, interfaces, DI, one type per file) and the 800-line limit (plan the
split up front if a file will grow large). If the plan violates one of them, say so in the plan.

## 3. Wait for approval

**Stop here** and ask the user whether to implement the plan as written. Do not continue until they
explicitly agree. Incorporate requested changes and present the revised plan again.

## 4. Implement

- Implement the plan step by step following the conventions in CLAUDE.md.
- If the implementation deviates substantially from the plan (different architecture, new dependency,
  larger scope), check back briefly first.
- If structure, commands, architecture or a documented rule change, update CLAUDE.md or the matching file
  under `docs/` (see the Documentation table in CLAUDE.md) in the same branch.
- For larger features, commit in sensible intermediate steps (see step 6) – every commit must build.

## 5. Test

In this order; fix failures and repeat:

```bash
dotnet build
dotnet test
dotnet build src/Bindery.App -f net10.0-android
dotnet format --verify-no-changes
```

- If packages were added or updated: `dotnet list package --vulnerable --include-transitive` must report
  no vulnerable packages.
- New logic gets unit tests (normal case + edge cases, e.g. empty page, 1000 pages, hyphenation at the
  end of a page).
- The 800-line limit and the modular dependency rules are checked by `Bindery.Architecture.Tests` as
  part of `dotnet test`. A file over the limit is split along responsibilities, never compressed. If it genuinely cannot be split, justify it at the top of the file and tell the user.
- If a device/emulator is connected (`adb devices`), deploy the app (`-t:Run`) and check `adb logcat` for
  crashes/exceptions.
- Record results **honestly**: what passed, what was not checked (e.g. "no device connected – camera
  code compiled but not run"). Never present failing tests as done.

## 6. Commit

- Stage only files belonging to the feature (`git add <paths>`, no blind `git add -A`); check
  `git status` first. No secrets, no `bin/`/`obj/` artifacts.
- Conventional Commits in English, issue referenced in the body:

```
feat(scan): split double-page captures at the gutter

Detects the gutter via a vertical brightness profile and stores left/right
pages separately. The split line can be adjusted manually in the preview.

Refs #7
```

## 7. Push

```bash
git push -u origin <branch>
```

- If the push fails (auth, remote conflict), show the error; do not force. **No** `--force` unless the
  user asks for it.
- Every push triggers CI (`.github/workflows/ci.yml`). Wait for the run of the pushed commit and report
  its result:

  ```bash
  gh run list --branch <branch> --limit 1 --json databaseId,headSha,status
  gh run watch <run-id> --exit-status
  ```

  If CI fails, read the log (`gh run view <run-id> --log-failed`), fix the cause, commit and push again.
  Do not hand over test instructions while CI is red – unless the failure is unrelated to the change, in
  which case say so explicitly.
Follow-up work found along the way that is larger than the current change becomes a GitHub issue
right away (CLAUDE.md, rule 6); list the created issues in the pull request and in step 9.

## 8. Open the pull request

Once CI is green, open a pull request without waiting to be asked:

```bash
gh pr create --base <base> --head <branch> --title "<type>(<scope>): <summary>" --body-file <file>
```

- Target: the base branch from step 0 (usually `dev`). Title in Conventional Commits style, in English.
- Body in English: what changes and why (short), how it was tested (unit tests, device, measurements as
  numbers only), rule version bumps, a `line-limit-justification` if any, follow-up issues, and
  `Closes #<issue-no>` so the issue closes on merge.
- No book text, photos or titles of test books in the body (copyright rule in CLAUDE.md).
- If a pull request for the branch already exists, do not open a second one: later pushes update it;
  edit its description (`gh pr edit <no> --body-file <file>`) when the scope changes.
- **Never merge** – not into the base branch, not via `gh pr merge`, no auto-merge, no approving the
  pull request. Merging is done by the user only (CLAUDE.md, rule 2).

## 9. Test instructions for the user

Finish with instructions (in the user's language) that let the user verify the feature themselves:

```
## How to test <feature>

**Branch:** feature/…   **Commits:** <short-hash> …   **PR:** #…
**Checked automatically:** build ✅ · unit tests ✅ (x new) · Android build ✅ · CI ✅ · device: not tested

### Setup
git fetch && git switch feature/…
dotnet build src/Bindery.App -f net10.0-android -t:Run   # phone via USB, USB debugging enabled

### Steps
1. Open the app → tap …
2. … → **Expected:** …
3. …

### Edge cases worth trying
- …

### Known limitations
- …

### Follow-up issues
- #… – …
```

Make the steps concrete (which button, which book/page, what exactly should be visible), not "try the
feature". Pick edge cases from real use: low light, skewed capture, very thick book, closing the app
during processing.
