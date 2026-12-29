# ADR 0001: On-device OCR engine

- **Status:** accepted
- **Date:** 2026-12-22
- **Issue:** #4 (spike)

## Context

Bindery turns photographed book pages into reflowable EPUB text, fully offline. The OCR engine decides how much
manual correction a book needs, how long a 500-page book takes and how large the app is. Two on-device engines
were candidates:

- **Google ML Kit Text Recognition v2**, bundled Latin model (`Xamarin.Google.MLKit.TextRecognition` 116.0.1.10
  plus `Xamarin.GooglePlayServices.MLKit.Text.Recognition.Common` 119.1.1.1 for the API classes).
- **Tesseract 5** (LSTM, `tessdata_best`) through `TesseractOcrMaui` 1.5.2.

## Measurement

Both engines ran in the debug-only OCR lab (`Features/OcrLab`) on a mid-range phone
(MediaTek Helio G85, Android 12, arm64), one engine per app start. Ten hand-held photos of two English paperbacks in different
lighting; seven text pages have a reference transcription (one page photographed twice). Photos were made upright
and cropped to the main page on the PC (`tools/ocr_benchmark/prepare_samples.py`), standing in for the later
split/crop step. Photos and transcriptions are not in the repository (copyright).

Mean over the seven text pages; CER/WER after normalizing whitespace, quotes, dashes and ellipses:

| Engine    | Variant           | CER    | WER    | Word recall | Median time / page | Peak RSS |
|-----------|-------------------|--------|--------|-------------|--------------------|----------|
| ML Kit    | 2048 px           | 3.1 %  | 11.0 % | 97.6 %      | 0.85 s             | 468 MiB  |
| ML Kit    | full (≈1.8×3 k)   | 4.4 %  | 12.9 % | 96.8 %      | 1.06 s             | 555 MiB  |
| ML Kit    | 2048 px, sideways | 47.1 % | 64.1 % | 97.0 %      | 0.87 s             | 478 MiB  |
| Tesseract | 2048 px           | 29.9 % | 39.7 % | 74.4 %      | 5.60 s             | 423 MiB  |
| Tesseract | full              | 36.7 % | 45.1 % | 66.0 %      | 6.47 s             | 562 MiB  |
| Tesseract | 2048 px, sideways | 50.8 % | 60.4 % | 46.7 %      | 6.43 s             | 423 MiB  |

The debug app alone uses ≈ 307 MiB before the first page (baseline); peak RSS includes it.

Size in the release APK per ABI (arm64-v8a, installed / compressed):

| Engine    | Native libraries          | Models                              | Total            |
|-----------|---------------------------|-------------------------------------|------------------|
| ML Kit    | 10.6 MiB / 4.2 MiB        | 1.4 MiB (bundled Latin model)       | ≈ 12 MiB         |
| Tesseract | 59.4 MiB (tesseract, leptonica, image codecs) | 14.7 MiB `eng` (+ 8.2 MiB `deu`) | ≈ 74–82 MiB |

Observations:

- **ML Kit** recognizes almost every word on every page, including a dim, unevenly lit one. The largest error
  source is punctuation: it often drops single quotation marks that open or close dialogue (British typesetting)
  and reads `;` or `.` as `,`.
- **Tesseract** works well on evenly lit pages (CER 3–4 %) but collapses on shadows and gradients: it found no
  text at all on the dim page and lost whole paragraphs on others. It would need binarization and illumination
  correction first, and it is 6–7× slower (≈ 45 minutes of OCR for a 500-page book versus ≈ 7 minutes).
- **Resolution:** 2048 px on the long side is as good as or better than full resolution for both engines and
  needs less memory.
- **Orientation:** both engines need upright pages. Sideways pages keep ML Kit's word recall but scramble the
  reading order.
- The ML Kit bindings pull older AndroidX `*.Ktx` packages than MAUI; four of them are pinned in
  `Directory.Packages.props` to avoid duplicate classes, and must follow MAUI's AndroidX versions on upgrades.

## Decision

Use **ML Kit Text Recognition v2 with the bundled Latin model** behind `IOcrEngine` (`MlKitOcrEngine`). Pages
are downscaled to at most 2048 px on the long side and must be upright before OCR. Tesseract and its package are
removed.

## Consequences

- **Offline guarantee needs active protection.** ML Kit depends on Firebase DataTransport, which declares
  `INTERNET`, `ACCESS_NETWORK_STATE` and a job that uploads usage logs. The app manifest removes the job and
  `ACCESS_NETWORK_STATE`; `Platforms/Android/ReleaseManifestOverlay.xml` removes `INTERNET` from release builds
  (debug builds need it for the debugger). `OfflineManifestRulesTests` fails if these rules disappear. Without
  network permission nothing can leave the device; recognition keeps working (verified on the device).
- **Proprietary component.** ML Kit is closed source under Google's ML Kit terms; the bindings are MIT. Bindery
  as a whole stays MIT, but it cannot be distributed through F-Droid. Revisit this decision (Tesseract or another
  open engine behind the same `IOcrEngine`) if F-Droid distribution becomes a goal.
- **Latin script only.** German, English and other Latin-script languages work without language hints;
  `OcrOptions.Languages` is ignored by ML Kit.
- **Punctuation needs attention** in text post-processing and review (dropped dialogue quotes).
- **Page orientation** (0/90/180/270°) must be known or detected before OCR, not only small-angle deskew.
- The OCR lab and `tools/ocr_benchmark` stay as development tools for future engine or preprocessing changes.
