# ADR 0002: Recognition in the background through a foreground service

- **Status:** accepted
- **Date:** 2027-01-02
- **Issue:** #34 (also the answer to #66 for now)

## Context

The processing worker (`PageProcessingWorker`, #9) runs on a thread-pool task inside the app process. Android ends
or freezes that process soon after the app leaves the screen, so recognizing a large book only went on while the app
was open. Nothing was lost (the queue resumes at the next start), but the user had to keep the app in front.

On a low-memory phone it was worse. On the acceptance phone (Redmi Note 9, 2.7 GB usable RAM, MIUI), lmkd ended the
app about a second after the user pressed Home on the scan screen, even without a single photo. In the same minute
it also ended MIUI's own services at oom_adj 400 and 500. Saving memory can make this less likely but cannot prevent
it there (#66): lmkd killed everything down to oom_adj 201.

## Options

- **WorkManager** (expedited or long-running work): the worker keeps its state in the process (signal, preferred
  book, progress events for open screens), and work longer than about ten minutes needs a foreground service anyway.
  It would also move the worker out of the app's lifetime, which nothing needs.
- **A foreground service that only keeps the process alive**, while the worker goes on exactly as before.

## Decision

A **foreground service of type `dataSync`** (Android lists "local file processing" for it) runs while the worker is
working through waiting pages or captures:

- The worker reports whether it is working (`IBookProcessingService.IsWorking`). It stays set from one book to the
  next. Updating pages processed with older rules does not count, so a rule change never shows a long notification.
- `ProcessingKeepAlive` starts the service when the worker starts working and stops it **30 s after** the worker ran
  out of pages. While scanning, the worker often catches up with the photos; without the delay the notification would
  come and go with every photo, and the app would lose its protection in between.
- The worker only starts working after something the user did in the app (a photo, a retry, the app's start), so
  the service is always started from the foreground, as Android 12 and newer require. A refused start is logged and
  the worker goes on unprotected.
- The service shows the book in progress and its recognized pages, holds a **partial wake lock** (renewed with every
  processed page, ending by itself after ten minutes without one) and offers **Stop**: it pauses the worker until the
  app comes back to the foreground (`IBackgroundProcessing`). The page in progress returns to pending.
- `START_NOT_STICKY`: a process restarted for the service alone would not run the worker.

## Measurements

On the acceptance phone (debug build, charging, photos of a desk so each page takes about 1.5 s):

- Home while pages waited: the app stayed at oom_adj 50 instead of 501 and went on recognizing. The service stopped
  30 s after the last page, and only then did the app fall back to 501.
- Screen off (`mWakefulness=Asleep`): 15 pages in the first minute, the wake lock held.
- 300 captures (600 pages) taken with the worker paused, then recognized entirely in the background: all 600 pages in
  15 minutes, the first 2.5 of them with the screen off, the process alive throughout at oom_adj 50–200. It was ended
  18 s after the service stopped, as a cached app with nothing left to do.
- Stop in the notification stopped the worker and removed the notification; opening the app resumed it in the same
  process and started the service again.

## Consequences

- New permissions, none of them for the network: `FOREGROUND_SERVICE`, `FOREGROUND_SERVICE_DATA_SYNC`, `WAKE_LOCK`
  and `POST_NOTIFICATIONS`. The last one is asked for on Android 13 and newer when the scan screen opens. Without it
  the service still runs, but its notification is hidden.
- Android 15 and newer allow a `dataSync` service six hours a day (`OnTimeout`); after that the service stops and the
  worker goes on unprotected. A 600-page book takes well under an hour.
- Phone makers' battery savers can still end the app. On MIUI, set the app's battery saver to "No restrictions" if
  recognition stops in the background.
- While the worker is idle, nothing protects the app: pressing Home on the scan screen with every page recognized can
  still end it on a low-memory phone. Reopening the last scan session after that is #27.
