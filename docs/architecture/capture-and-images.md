# Capture, splitting and page images

What happens to a photo: the sharpness hint, the split of a double page, and the transient page images OCR
reads. Read it before changing the scan screen, gutter detection or page preparation.

Part of the project documentation; [CLAUDE.md](../../CLAUDE.md) says when to read it. Keep it current: a change
that alters what is described here updates this file in the same branch.

## Rules

- **Sharpness** (#55): right after a photo is stored, `ICaptureSharpnessCheck` measures each of its pages (halves along
  the split line, the middle without one) on the reduced decode the gutter detection uses. A page is blurry if its
  text edges are wider than `CaptureSharpness.MaxEdgeWidth` (4.5 px), calibrated on benchmark and live captures
  blurred step by step: no sharp page above it, while blur that clearly raises the recognition error rate is. A page
  with too few edges is never blurry. The result is a hint on the scan screen only: not stored, never blocking, gone
  with the next photo; captures are never refused.
- **An interrupted scan is offered again** (#27). While the scan screen is open it remembers its book and, when
  inserting, the position of the next photo (`IScanSessionRecovery`, kept in the app's preferences); leaving the screen
  forgets it, going to the background does not. A session still remembered at the next start was ended by Android, a
  crash or the user swiping the app away: the library asks once whether to go on scanning that book. Sessions older
  than a day, of a deleted book or of a retake are not offered. The library stays the start screen (#6); the camera
  opens only when the user agrees.
- **Splitting stores a decision, not images.** A double page gets `Left`/`Right` page rows and a split line
  (`capture_splits`: position as a fraction of the *upright* image width, detected or manual). Page images
  are cut from the capture by `IPagePreparer` (#8), never stored as an intermediate copy.
  The fold runs from top to bottom of the upright photo: double pages are photographed in landscape or in
  portrait with the book upright. Photos follow the phone's orientation (the screen's while the phone lies
  flat since the start), so they are upright even with auto-rotate off; the scan screen's fold guide shows
  the line that runs from top to bottom of the photo.
  A book lying sideways in the photo needs a rotation (#30).
  A manual line is never replaced by detection unless the user asks for it.
- **The shutter does not wait for the split** (#43). A new or inserted photo is free for the next one as soon as it
  and its preview are stored; the processing worker splits captures without pages (a few per round, before the next
  page, also after an app kill). Only a retake and a mode change split at once, because the user's chapters, cover
  and roles move onto the new pages. Measured on the Redmi Note 9 (median of 20 photos): the shutter was locked
  for 1942 ms before and 1486 ms after in a debug build, and for 1520 ms in a release build; the camera itself
  takes about 1340 ms of it, the gutter detection about 460–520 ms. Each stored photo logs its phases (`Capture … stored: camera …`, Debug level).
- **Prepared page images are transient.** `IPageImageService` creates them (cut, crop, deskew, grayscale,
  ≤ 2048 px for ML Kit) right before OCR and they are thrown away afterwards; the pipeline (#9) decides where
  the temporary file lives. The size limit applies to the prepared page, not to the photo: preparation
  decodes only the page's area at the reduced JPEG scale that page needs and holds at most one such bitmap.
  It never rotates by 90° (orientation, #30), does not correct perspective (#32) and does not dewarp curved
  lines.
- **Pictures within text pages** (#92): after recognition, `FindPicturesStep` searches the prepared page (no second
  preparation) with its layout; text and illustration pages recognized earlier are searched again in the background,
  one page at a time prepared anew, whenever nothing waits for recognition (`OutdatedPictureFinder`, after the
  outdated derivations). A
  failed search never fails the page. `SkiaPictureRegionFinder` works on a ≤ 1000 px copy: `InkMask` marks the print,
  `PicturePage` divides the page into cells of half a line, leaves out the cells under recognized lines (widened by a
  quarter line) and everything outside the text column widened by 10 % or in a band along the paper's edge, and joins
  the remaining ink cells across gaps of up to four cells (`CellGroups`). `PictureRules` keeps a group as a picture if
  it covers at least 10 % of the page, half the column's width and 5 line heights, a density of 0.28 and half of it
  lies in the column, with at most one running line per five line heights inside. A page without bright paper (its
  90th brightness percentile below 64 of 255: a photo taken with the lens covered, whose noise would fill the page)
  has no pictures; every live page measured at least 136. A region ends below and above the recognized lines that reach
  into it across its top or bottom edge (the cells hold half a line), so the end of a paragraph beside the top of a
  picture stays out of its image and in the text. Measured on live captures before
  building: 35 of 35 pictures found, 0 of 138 text pages, chapter ends and blank pages, 0 of 11 vignettes and 0 of 2
  framed pages taken for a picture; a full-page map is found too. Pictures that bleed past the column are cut at its
  widened edge. Raise `SkiaPictureRegionFinder.CurrentVersion` whenever a change finds other pictures: pages searched
  with older rules are searched again. For the e-book a picture is cut from its page prepared in colour
  (`PagePreparationOptions.Region`).
- **Pictures across a double page** (#102): each half is found on its own page (see above). For the e-book
  `SkiaSpreadPictureRenderer` cuts the picture once from the capture's photo. Each page is analysed like for its
  prepared page, so both halves keep their own straightening. `SpreadLayout` then joins them:
  - each half is widened to the split line, which brings in the strip at the fold that the prepared pages and the
    finder's edge band leave out;
  - both halves are placed at the same scale so that the fold's middle point meets;
  - the size limit applies to the whole picture;
  - each half is drawn only within its own height, the rest in the paper's colour, so text beside the shorter half
    stays out.

  The pages are decoded one after the other, each only under its half. Shadow and curvature at the fold stay. Which
  pictures pair up is decided in the pipeline ([book-text.md](book-text.md)). Measured on the live captures: all 8
  spreads joined (7 in the picture sample and the full-page map), 1600 px wide, 0.5–0.7 s each on the desktop. The
  map keeps the background that its text-less pages' crop leaves in.
