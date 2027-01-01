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
