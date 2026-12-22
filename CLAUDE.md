# CLAUDE.md – Bindery

## Worum es geht

Bindery ist eine **Offline-Android-App**, mit der man physische Bücher scannt, per OCR in Text umwandelt,
als **E-Book (EPUB 3)** exportiert und in derselben App liest.

Das Problem, das Bindery löst (aktueller Workflow des Nutzers):
1. Adobe Scan: maximal ~100 Seiten pro Dokument, sonst Absturz → Buch muss in Teilen gescannt werden.
2. Teil-PDFs zusammenfügen.
3. OCR separat über die PDFs laufen lassen.
4. PDFs in einer anderen App lesen – mit unscharfen Stellen, schiefem Text und Bildartefakten.

Daraus folgen die **Leitprinzipien**, an denen sich jede Änderung messen lassen muss:

- **Ganze Bücher (500+ Seiten) ohne Absturz.** Jede Aufnahme wird sofort auf die Festplatte geschrieben.
  Nie mehr als ein Vollbild gleichzeitig im Speicher halten. Bitmaps nach Gebrauch sofort freigeben
  (`using`/`Dispose`). Listen und Vorschauen zeigen nur heruntergerechnete Thumbnails.
- **Alles ist fortsetzbar.** Scan-Sitzungen, OCR und Export überstehen App-Kill und Neustart. Jeder
  Verarbeitungsschritt speichert seinen Status pro Seite und ist idempotent.
- **Zwei Seiten pro Aufnahme.** Ein Foto zeigt eine aufgeschlagene Doppelseite; die App teilt es in zwei
  logische Seiten auf. Einzelseitenmodus (Cover, Rückseite) muss trotzdem möglich sein.
- **Text statt Bild als Ergebnis.** Das Endprodukt ist ein fließender EPUB-Text – Bildfehler sollen im
  E-Book nicht mehr sichtbar sein. Bildverarbeitung dient nur der OCR-Qualität.
- **Vollständig offline.** Keine Netzwerkzugriffe, keine Telemetrie, keine Cloud-OCR.

## Tech-Stack

| Bereich           | Wahl                                                                 |
|-------------------|----------------------------------------------------------------------|
| Sprache/Framework | C# / .NET 10, .NET MAUI, Zielplattform zunächst nur `net10.0-android` |
| UI-Muster         | MVVM mit `CommunityToolkit.Mvvm`, DI über `MauiProgram`, Shell-Navigation |
| Kamera            | `CommunityToolkit.Maui.Camera`; bei Bedarf native CameraX-Implementierung unter `Platforms/Android` |
| OCR               | On-Device, hinter `IOcrEngine` (Kandidaten: Google ML Kit Text Recognition v2 *bundled*, Tesseract) – Entscheidung im OCR-Spike-Issue |
| Bildverarbeitung  | SkiaSharp (Zuschnitt, Drehung, Graustufen, Bundsteg-Erkennung)        |
| Persistenz        | SQLite (`sqlite-net-pcl`) für Metadaten, Dateisystem für Bilder       |
| E-Book            | Eigener EPUB-3-Generator in `Bindery.Core` (ZIP + XHTML + OPF + nav)   |
| Reader            | `WebView` mit lokalem HTML/CSS/TypeScript (Kandidat: foliate-js) und C#↔JS-Brücke |
| Tests             | xUnit für `Bindery.Core`                                              |
| Werkzeuge         | Python-Skripte unter `tools/` (OCR-Benchmarks, Testdaten) – nicht Teil der App |

> Abschnitte, die sich auf noch nicht existierenden Code beziehen, sind „geplant“. Wenn ein Issue die
> Struktur anlegt oder ändert, **diese Datei im selben Branch aktualisieren**.

## Architektur (geplant)

```
Bindery.sln
src/
  Bindery.Core/          net10.0 – KEINE MAUI-Abhängigkeiten
    Models/              Book, ScanCapture, Page, PageText, Chapter, ProcessingState
    Imaging/             Bundsteg-Erkennung, Split, Deskew, Zuschnitt (SkiaSharp)
    Ocr/                 IOcrEngine, OcrResult (Blöcke/Zeilen mit Bounding Boxes)
    Text/                Absatzbildung, Silbentrennung zusammenführen, Kopf-/Fußzeilen entfernen
    Epub/                EPUB-3-Generator
    Pipeline/            Verarbeitungs-Queue (Status pro Seite, fortsetzbar)
    Storage/             IBookRepository, Dateiablage
  Bindery.App/           net10.0-android – MAUI
    Views/ ViewModels/   Seiten + ViewModels (eine View ↔ ein ViewModel)
    Services/            MAUI-spezifische Implementierungen der Core-Interfaces
    Platforms/Android/   Native Teile (OCR-Binding, ggf. CameraX, Foreground-Service)
    Resources/Strings/   .resx (keine hartkodierten UI-Texte)
tests/
  Bindery.Core.Tests/    xUnit
tools/                   Python-Hilfsskripte (Benchmarks, Prototypen)
```

Regeln:
- Fachlogik gehört nach `Bindery.Core` und ist dort ohne Emulator testbar. `Bindery.App` enthält nur UI,
  Plattform-Glue und DI-Registrierung.
- Plattformspezifisches (Kamera, OCR-Engine, Dateiauswahl/Teilen) immer über ein Interface aus Core.
- Datenablage pro Buch: `AppDataDirectory/books/{bookId}/` mit `captures/` (Originalfotos),
  `pages/` (geteilte/bearbeitete Seiten), `thumbs/`, `export/`. Metadaten und Status in SQLite.
- Andere Sprachen nur hinter einem Core-Interface und mit Übergabe pro Seite (Dateipfad statt großer
  Puffer): TypeScript im Reader, ggf. später Rust als native Bibliothek für Bildverarbeitung.
- Internes Modell (SQLite + Seitentexte) ist die Quelle der Wahrheit; EPUB wird daraus generiert.
  Der Reader liest das generierte EPUB.

## Befehle

```bash
# Einmalig: MAUI-Workload für Android (zusätzlich Android SDK + JDK 17/21 nötig)
dotnet workload install maui-android

dotnet build                                            # gesamte Solution
dotnet test tests/Bindery.Core.Tests                    # Unit-Tests (laufen ohne Android)
dotnet build src/Bindery.App -f net10.0-android         # Android-Build
dotnet build src/Bindery.App -f net10.0-android -t:Run  # auf verbundenes Gerät/Emulator deployen
adb logcat | grep -i bindery                            # Logs vom Gerät
```

Entwickelt wird unter Linux (Fedora). iOS/Mac Catalyst können hier nicht gebaut werden – nicht als
Target eintragen, solange es niemand explizit verlangt.

## Konventionen

- Code, Bezeichner, Kommentare, Commit-Messages: **Englisch**. Kommunikation mit dem Nutzer: Deutsch.
- Nullable Reference Types aktiv, `async`/`await` durchgängig, kein `.Result`/`.Wait()`.
  Lang laufende Arbeit (OCR, Bildverarbeitung, Export) nie auf dem UI-Thread.
- `CancellationToken` bei allen lang laufenden Operationen durchreichen.
- UI-Texte über `.resx` (Deutsch + Englisch), nicht hartkodiert.
- Neue Fachlogik in Core bekommt Unit-Tests – besonders Text-Nachbearbeitung und EPUB-Generator.
- Keine neuen NuGet-Pakete mit Netzwerk-/Telemetrie-Funktion. Neue Abhängigkeiten im Plan begründen
  (Lizenz prüfen – Projekt ist MIT).

## Git-Workflow

- `dev` ist der Integrationsbranch, `main` enthält Releases (dev → main per PR, nur vom Nutzer genehmigt).
- Feature-Branches: `feature/<issue-nr>-<kurzbeschreibung>`, Bugfixes: `fix/<issue-nr>-<kurzbeschreibung>`.
- Commits im Conventional-Commits-Stil (`feat:`, `fix:`, `refactor:`, `test:`, `docs:`, `chore:`),
  Issue-Referenz im Body (`Refs #12`).
- **Features werden mit dem Projekt-Skill `feature` umgesetzt** (`.claude/skills/feature/SKILL.md`):
  Branch → Plan → Freigabe → Implementierung → Tests → Commit → Push → Testanleitung.
  Dieser Projekt-Skill hat Vorrang vor allgemeinen Feature-Workflow-Skills.

## Planung

Die MVP-Issue-Liste liegt in [docs/MVP-ISSUES.md](docs/MVP-ISSUES.md).
