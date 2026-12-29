# Acceptance run (#17)

Tools for running one real book end to end – scan → process → correct → export → read – and documenting
the result in issue #17: total time, memory use, crashes and a rough OCR error rate.

- `monitor.py` records the app's memory every 30 s and every crash, ANR, process start or end and app
  error while the run goes on.
- `report.py snapshot` keeps the recognized texts before you correct them, `report.py sample` names the
  pages to correct completely, and `report.py summary` writes the figures as Markdown for the issue.

Everything stays in `runs/<run>/` (gitignored). The snapshot and the copy of the database hold book text and
must never be committed or posted. The summary holds figures only.

## What you need

- A **debug build** of the app on the phone. The report reads the app's database with `run-as`, which
  only works for debug builds:
  `dotnet build src/Bindery.App -f net10.0-android -t:Run`
- Python 3.10 or newer and `adb`, found through `$ADB`, the `PATH` or `~/Android/Sdk/platform-tools`.
- The phone connected through adb for the whole run. A cable gets in the way when scanning, so wireless
  adb is easier:
  - Android 11 and newer: enable *Wireless debugging* in the developer options, then
    `adb pair <ip>:<pairing port>` and `adb connect <ip>:<port>`.
  - Any version: connect by cable, run `adb tcpip 5555`, unplug, then `adb connect <phone ip>:5555`.
  - The phone and the computer must stay in the same network. If the connection drops, the monitor
    reconnects to the log; memory samples resume once adb sees the phone again.

## The run, step by step

Pick a run name without spaces, e.g. `testbook`, and use it for every command. Run the commands in this
folder.

1. **Start the monitor before creating the book**

   ```bash
   python3 monitor.py --run testbook
   ```

   Leave it running. Starting it again with the same `--run` appends to the same files, so a run may span
   several sessions or days.
2. **Scan** the whole book in the app: create a new book, photograph every double page, and use single
   page mode for the cover and the back. Text recognition already runs in the background.
3. **Wait for text recognition.** The library shows "Text recognized" for the book.
4. **Snapshot and sample, before correcting anything**

   ```bash
   python3 report.py snapshot --run testbook --book "Title of the book"
   python3 report.py sample --run testbook
   ```

   The sample names 10 random text pages, e.g. "Photo 37 · right". Running `sample` again shows the same
   pages; `--new` chooses again.
5. **Correct.**
   - Correct each sample page *completely* in the review: every character as printed, page numbers and
     running headers included. The OCR error rate compares exactly these pages.
   - Then go on as in real use: uncertain pages, chapters, cover and page roles.
6. **Export and read.** Create the e-book, read for a while, close the app and open the book again. The
   position must be the same. Optionally, check the e-book with EPUBCheck:

   ```bash
   adb exec-out run-as io.github.aventinis.bindery.debug cat files/books/<id>/export/<id>.epub > runs/testbook/book.epub
   java -jar epubcheck.jar --failonwarnings runs/testbook/book.epub
   ```
7. **Finish.** Stop the monitor with Ctrl+C and write the summary while the app is idle:

   ```bash
   python3 report.py summary --run testbook
   ```

   `runs/testbook/summary.md` is what goes into the issue.

## Done when

The run passes if the previous scanner-app workflow is fully replaced for this book:

- [ ] All pages are scanned in one book, without splitting it into parts.
- [ ] No crash during scanning, processing, correcting, exporting or reading (summary: crashes 0, ANRs 0).
- [ ] Every page is recognized (summary: no failed pages, or each failure is filed as an issue).
- [ ] The exported e-book opens in the reader. The position survives a restart, and the e-book passes
      EPUBCheck.
- [ ] The text reads well enough that the photos are no longer needed.

Problems found along the way go into separate issues, with figures only and never book text.

## Files of a run

| File | Content |
|---|---|
| `memory.tsv` | One row per sample: time, process id, PSS and RSS in KiB per area (`dumpsys meminfo`) |
| `events.tsv` | Crashes, ANRs, process starts and stops (with Android's reason), app errors and warnings |
| `snapshot.json` | The book's pages with their recognized text at the time of the snapshot (**book text**) |
| `sample.json` | The sample pages and the seed they were chosen with |
| `db/` | The latest copy of the app's database (**book text**) |
| `summary.md` | The figures for the issue |

## How the figures are made

- **Scanning time:** first to last photo, and the same without gaps over 5 minutes (pauses).
- **Text recognition done:** the time the last page layout was stored, measured from the last photo. It
  shows whether processing keeps up with scanning.
- **OCR error rate:** CER and WER (`ocr_benchmark/metrics.py`) between the snapshot text of each corrected
  sample page and its corrected text. The comparison ignores the heading markers and blank lines of the
  edited format, and folds quotes, dashes and whitespace. Pages of the sample that were not corrected are
  left out. Edits on all pages together count, so the rate is per character of the sample.
- **Stopped by Android:** kills from Android's event log (`am_kill`: force stop, update, memory) and from the
  low memory killer (`killinfo`, where the line names the process, as on MIUI). Such a kill is followed by a
  "died" row; it is not a crash, but it shows how soon Android gives up the app in the background.
- **Times** come from the phone's clock. If the clock was changed during the run, the summary says so
  instead of showing a duration.

## Tests

```bash
python3 -m unittest
```
