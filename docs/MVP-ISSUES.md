# MVP-Issues

Ziel des MVP: **Ein komplettes Buch (300–500 Seiten) in einer Sitzung scannen, per OCR erkennen, als EPUB
exportieren und in der App lesen** – ohne Absturz und ohne externe Tools.

Vorgeschlagene Labels: `mvp`, `area:infra`, `area:scan`, `area:imaging`, `area:ocr`, `area:text`,
`area:export`, `area:reader`, `area:library`, `spike`. Milestone: `MVP`.

Reihenfolge = empfohlene Umsetzungsreihenfolge. „Abhängig von“ bezieht sich auf die Nummern hier.

---

## Phase 1 – Fundament

### 1. Solution- und Projektstruktur anlegen
`area:infra`
- Solution mit `src/Bindery.Core` (net10.0), `src/Bindery.App` (MAUI, nur `net10.0-android`),
  `tests/Bindery.Core.Tests` (xUnit).
- `CommunityToolkit.Mvvm`, `CommunityToolkit.Maui`, DI in `MauiProgram`, Shell mit leerer Bibliotheksseite.
- Nullable aktiv, `Directory.Build.props` für gemeinsame Einstellungen, `.resx` für Deutsch/Englisch.
- **Fertig, wenn:** `dotnet test` grün, App startet auf dem Gerät und zeigt die leere Bibliothek,
  CLAUDE.md-Befehle stimmen.

### 2. CI mit GitHub Actions
`area:infra` · abhängig von 1
- Workflow für Push/PR auf `dev` und `main`: Core bauen + testen, Android-Build (Debug).
- **Fertig, wenn:** Workflow läuft grün, Badge in README.

### 3. Datenmodell, SQLite und Dateiablage
`area:infra` · abhängig von 1
- Modelle: `Book` (Titel, Autor, Sprache, Status, Cover), `ScanCapture` (Originalfoto, Reihenfolge,
  Modus Doppel-/Einzelseite), `Page` (Herkunft, Seitenindex, Verarbeitungsstatus), `PageText`, `Chapter`.
- `IBookRepository` mit SQLite-Implementierung; Ablage `books/{id}/captures|pages|thumbs|export`.
- **Fertig, wenn:** CRUD inkl. Reihenfolge-Änderungen per Unit-Tests abgedeckt; Löschen eines Buchs
  entfernt auch alle Dateien.

### 4. Spike: OCR-Engine auswählen
`spike` `area:ocr` · abhängig von 1
- `IOcrEngine` in Core definieren (Ergebnis: Blöcke → Zeilen → Wörter mit Bounding Box und Konfidenz).
- Prototypen auf dem Gerät: **Google ML Kit Text Recognition v2 (bundled, offline)** über die
  .NET-Android-Bindings vs. **Tesseract** (`deu`/`eng`). .NET-10-Kompatibilität der Bindings prüfen.
- Vergleich mit 10 echten Buchseiten: Fehlerquote (Umlaute, ß, Kursiv), Zeit pro Seite, RAM, APK-Größe.
- Auswertung (Zeichenfehlerrate gegen abgetippten Referenztext) als Python-Skript unter `tools/`,
  damit spätere Änderungen an Vorverarbeitung/OCR mit denselben Seiten nachgemessen werden können.
- **Fertig, wenn:** Entscheidung mit Messwerten im Issue dokumentiert und Implementierung für die
  gewählte Engine gemergt.

## Phase 2 – Scannen

### 5. Kamera-Scan-Bildschirm
`area:scan` · abhängig von 3
- Live-Vorschau, Auslöser, Tap-to-Focus, Blitz/Taschenlampe an/aus, Kamera-Berechtigung.
- Jede Aufnahme in voller Auflösung **sofort** als Datei speichern und als `ScanCapture` anlegen; danach
  nichts im Speicher behalten.
- Seitenzähler und Thumbnail-Leiste der letzten Aufnahmen; letzte Aufnahme wiederholen/löschen.
- **Fertig, wenn:** 300 Aufnahmen hintereinander ohne Absturz oder wachsenden Speicherverbrauch möglich
  sind (Profiling-Ergebnis im PR).

### 6. Scan-Sitzung fortsetzen und Seiten verwalten
`area:scan` · abhängig von 5
- Buch später weiter scannen (Aufnahmen werden angehängt); übersteht App-Kill/Neustart.
- Seitenübersicht als Raster: Aufnahmen löschen, neu aufnehmen, per Drag & Drop umsortieren, an
  bestimmter Stelle einfügen (vergessene Seite).
- Pro Aufnahme Modus umschalten: Doppelseite / Einzelseite (Cover, Rückseite).
- **Fertig, wenn:** App während einer Sitzung killen → nach Neustart ist kein Bild verloren und man kann
  nahtlos weiterscannen.

## Phase 3 – Bildverarbeitung

### 7. Doppelseiten erkennen und aufteilen
`area:imaging` · abhängig von 3
- Bundsteg (Falz) automatisch finden (z. B. vertikales Helligkeitsprofil im mittleren Bilddrittel).
- Aufnahme in linke und rechte `Page` zerlegen; Einzelseiten-Aufnahmen werden nicht geteilt.
- Vorschau mit verschiebbarer Trennlinie zur manuellen Korrektur.
- **Fertig, wenn:** Erkennung per Unit-Tests mit Beispielbildern abgesichert ist und manuelle Korrektur
  gespeichert wird.

### 8. Seiten zuschneiden, begradigen und für OCR aufbereiten
`area:imaging` · abhängig von 7
- Seitenrand/Hintergrund abschneiden, Schräglage korrigieren (Deskew), Graustufen/Kontrast für OCR.
- Arbeitet auf heruntergerechneter Kopie, falls die OCR-Engine keine volle Auflösung braucht.
- **Fertig, wenn:** Bei 5° Schräglage erkennt die OCR messbar besser als ohne Vorverarbeitung
  (Vergleich im PR).

## Phase 4 – OCR und Text

### 9. OCR-Verarbeitungs-Pipeline im Hintergrund
`area:ocr` · abhängig von 4, 7, 8
- Persistente Queue: Split → Vorverarbeitung → OCR pro Seite, Status `pending/running/done/failed`.
- Läuft während des Scannens mit, ein Bild nach dem anderen; Fortschrittsanzeige im Buch.
- Nach App-Neustart Fortsetzung bei der ersten unfertigen Seite; fehlgeschlagene Seiten erneut anstoßbar.
- Neu aufgenommene/umsortierte Seiten werden korrekt nachverarbeitet.
- **Fertig, wenn:** 300-Seiten-Buch durchläuft komplett; App mittendrin killen → Fortsetzung ohne
  doppelte oder fehlende Seiten.

### 10. Text-Nachbearbeitung
`area:text` · abhängig von 4
- Zeilen zu Absätzen zusammenfügen (Einzug, Zeilenlänge, Abstand), auch über Seitengrenzen hinweg.
- Silbentrennung am Zeilenende auflösen („Silben-\ntrennung“ → „Silbentrennung“; echte Bindestriche
  wie „Nord-Süd“ erhalten).
- Seitenzahlen sowie wiederkehrende Kopf-/Fußzeilen (Buch-/Kapiteltitel) erkennen und entfernen.
- **Fertig, wenn:** Umfangreiche Unit-Tests für alle Regeln existieren (reine Core-Logik).

### 11. Buch-Metadaten und Kapitelstruktur
`area:text` · abhängig von 3, 10
- Titel, Autor, Sprache bearbeiten; Cover aus erster Aufnahme (oder beliebiger Seite) wählen.
- Kapitelanfänge markieren: manuell auf einer Seite/einem Absatz, plus heuristischer Vorschlag
  (große/kurze, alleinstehende Zeile am Seitenanfang, „Kapitel X“).
- **Fertig, wenn:** Kapitelliste editierbar ist und vom Export verwendet wird.

### 12. OCR-Text prüfen und korrigieren
`area:text` · abhängig von 9
- Seitenansicht: Seitenbild und erkannter Text (umschaltbar oder geteilt); Text bearbeiten und speichern.
- Seiten mit niedriger OCR-Konfidenz in der Übersicht markieren.
- **Fertig, wenn:** Korrekturen landen im nächsten Export und überschreiben bei erneuter OCR nicht
  ungefragt.

## Phase 5 – Export und Bibliothek

### 13. EPUB-3-Export
`area:export` · abhängig von 10, 11
- Eigener Generator in Core: `mimetype` (erste Datei, unkomprimiert), `META-INF/container.xml`, OPF mit
  Metadaten, `nav.xhtml`, XHTML pro Kapitel, Stylesheet, Cover.
- Datei teilen (Android-Share-Sheet) und unter „Downloads“ speichern.
- **Fertig, wenn:** Generiertes EPUB besteht `epubcheck` ohne Fehler (in CI) und öffnet sich in
  mindestens zwei externen Readern (z. B. Google Play Books, Kindle via „Send to Kindle“).

### 14. Bibliothek
`area:library` · abhängig von 3
- Startseite: Bücher mit Cover, Titel, Autor, Status (Scannen / Verarbeitung x % / Fertig) und
  Lesefortschritt.
- Neues Buch anlegen → Scan; Buch öffnen → Reader bzw. Bearbeitung; umbenennen, löschen (mit Bestätigung).
- **Fertig, wenn:** Bibliothek mit 20 Büchern flüssig scrollt (nur Thumbnails geladen).

## Phase 6 – Lesen

### 15. Reader: Grundfunktion
`area:reader` · abhängig von 13
- Generiertes EPUB in einer `WebView` darstellen; Blättern per Wischen/Tippen (CSS-Columns-Paginierung).
- Zuerst prüfen: **foliate-js** (MIT, EPUB-Renderer in JS/TS) lokal in der WebView einbinden statt
  Paginierung selbst zu bauen; C# ↔ JS-Brücke für Position, Inhaltsverzeichnis und Einstellungen.
- Inhaltsverzeichnis mit Sprung zum Kapitel, Fortschrittsanzeige.
- Leseposition automatisch speichern und beim Öffnen wiederherstellen.
- **Fertig, wenn:** Ein 500-Seiten-Buch öffnet in < 2 s und die Position stimmt nach App-Neustart.

### 16. Reader: Darstellungseinstellungen
`area:reader` · abhängig von 15
- Schriftgröße, Schriftart (Serif/Sans), Zeilenabstand, Ränder, Tag/Nacht/Sepia.
- Einstellungen global speichern; Leseposition bleibt beim Umstellen erhalten.
- **Fertig, wenn:** Alle Einstellungen wirken sofort und überleben einen Neustart.

## Phase 7 – Abnahme

### 17. MVP-Abnahme mit echtem Buch
`mvp` · abhängig von allen
- Ein echtes Buch mit 300+ Seiten komplett durchspielen: scannen → verarbeiten → korrigieren →
  exportieren → lesen.
- Messen und im Issue dokumentieren: Gesamtdauer, Speicherverbrauch, Absturzfreiheit, grobe OCR-Fehlerquote.
- Gefundene Probleme als eigene Issues anlegen.
- **Fertig, wenn:** Der bisherige Adobe-Workflow für dieses Buch vollständig ersetzt ist.

---

## Nach dem MVP (Ideen, nicht im MVP)

- **Import bestehender PDF-Scans** (die bereits mit Adobe gescannten Bücher ohne Neuscan umwandeln)
- Seitenkrümmung am Bundsteg entzerren (Dewarping)
- Auslösen per Lautstärketaste / automatisches Auslösen beim Umblättern
- Bilder und Illustrationen aus dem Buch ins EPUB übernehmen; Fußnoten, Tabellen, Kursiv/Fett
- Weitere Exportformate: durchsuchbares PDF, TXT/Markdown, KEPUB (Kobo)
- Fremde EPUBs in den Reader importieren
- Lesezeichen, Markierungen, Notizen, Volltextsuche, Wörterbuch, Vorlesen (TTS)
- Foreground-Service für sehr lange Verarbeitung bei geschlossener App
- Backup/Export der Bibliothek, iOS-Version (benötigt Mac zum Bauen)
