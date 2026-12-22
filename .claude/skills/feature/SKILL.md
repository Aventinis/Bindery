---
name: feature
description: Projekt-Workflow für Bindery, um ein Feature oder GitHub-Issue umzusetzen – Branch anlegen (Standard-Basis dev), Plan erstellen und freigeben lassen, implementieren, testen, committen, pushen und dem Nutzer eine Testanleitung geben. Immer verwenden, wenn der Nutzer in diesem Repo ein Feature, ein Issue (z. B. "#12", "mach Issue 5") oder eine neue Funktion umsetzen lassen will, auch ohne das Wort "Skill". Hat in diesem Projekt Vorrang vor allgemeinen Feature-Workflow-Skills. Nicht für reine Fragen, Reviews oder Einzeiler-Korrekturen, außer der Nutzer verlangt es.
argument-hint: "<Issue-Nr. oder Feature-Beschreibung> [von <Basisbranch>]"
---

# Feature-Workflow (Bindery)

Eingabe: `$ARGUMENTS`

Arbeite die acht Schritte **der Reihe nach** ab. Überspringe keinen Schritt stillschweigend: Wenn einer
nicht möglich ist (z. B. kein Android-SDK für den Build), sag das deutlich und mach mit dem Rest weiter,
soweit sinnvoll. Kommunikation mit dem Nutzer auf Deutsch; Code, Commits und Branch-Namen auf Englisch
(siehe CLAUDE.md).

## 0. Eingabe klären

- Issue-Nummer angegeben (`#12`, `12`, `Issue 12`)? → `gh issue view <nr>` lesen. Titel, Beschreibung und
  Akzeptanzkriterien sind die Anforderung.
- Nur Freitext? → Freitext ist die Anforderung. Gibt es ein passendes Issue (`gh issue list --search "…"`),
  frag kurz, ob es dazugehört.
- Basisbranch: Nennt der Nutzer einen („von main“, „basierend auf feature/7-…“), nimm diesen, sonst `dev`.
- Ist die Anforderung so unklar, dass kein sinnvoller Plan möglich ist, frag **jetzt** nach – nicht erst
  nach der Implementierung.

## 1. Branch anlegen

```bash
git status --porcelain          # muss leer sein
git fetch origin
git switch <basis>
git pull --ff-only origin <basis>
git switch -c feature/<issue-nr>-<kurz-slug>
```

- Arbeitsverzeichnis nicht sauber → **stoppen und fragen** (stashen? committen? abbrechen?). Nie eigenmächtig
  verwerfen.
- Slug: englisch, kebab-case, 2–5 Wörter (`feature/7-double-page-split`). Ohne Issue: `feature/<slug>`.
  Bugfix-Issues: Präfix `fix/`.
- Existiert der Branch schon, frag, ob du darauf weiterarbeiten sollst.

## 2. Plan erstellen

Erst den relevanten Code lesen (CLAUDE.md, betroffene Projekte/Dateien), dann den Plan im Chat vorlegen:

```
## Plan: <Feature>
**Ziel:** 1–2 Sätze, was der Nutzer danach kann.
**Branch:** feature/… (Basis: …)
**Umsetzung:**
1. … (Datei/Klasse – was sich ändert)
2. …
**Neue Abhängigkeiten:** keine | Paket X (Grund, Lizenz)
**Tests:** welche Unit-Tests neu/angepasst werden, was manuell geprüft werden muss
**Risiken / offene Fragen:** …
**Nicht Teil dieses Features:** … (bewusste Abgrenzung)
```

Prüfe den Plan gegen die Leitprinzipien in CLAUDE.md (Speicher: max. ein Vollbild im RAM; Fortsetzbarkeit;
offline; Fachlogik in `Bindery.Core`). Wenn er eines verletzt, sag es im Plan.

## 3. Auf Freigabe warten

**Hier anhalten** und den Nutzer fragen, ob der Plan so umgesetzt werden soll. Nicht weiterarbeiten, bevor
er ausdrücklich zustimmt. Änderungswünsche einarbeiten und den geänderten Plan erneut vorlegen.

## 4. Implementieren

- Plan Schritt für Schritt umsetzen; Konventionen aus CLAUDE.md einhalten.
- Weicht die Umsetzung wesentlich vom Plan ab (andere Architektur, neue Abhängigkeit, größerer Umfang),
  vorher kurz Rückmeldung holen.
- Ändert sich Struktur, Befehle oder Architektur, CLAUDE.md im selben Branch aktualisieren.
- Bei größeren Features in sinnvollen Zwischenschritten committen (siehe Schritt 6) – jeder Commit soll bauen.

## 5. Testen

Der Reihe nach, jeweils Fehler beheben und wiederholen:

```bash
dotnet build
dotnet test tests/Bindery.Core.Tests
dotnet build src/Bindery.App -f net10.0-android
```

- Neue Fachlogik in Core bekommt Unit-Tests (Normalfall + Randfälle, z. B. leere Seite, 1000 Seiten,
  Silbentrennung am Seitenende).
- Ist ein Gerät/Emulator verbunden (`adb devices`), App deployen (`-t:Run`) und per `adb logcat` auf
  Abstürze/Exceptions prüfen.
- Ergebnisse **ehrlich** festhalten: Was lief grün, was wurde nicht geprüft (z. B. „kein Gerät verbunden –
  Kamera nur kompiliert, nicht ausgeführt“). Rote Tests nie als erledigt darstellen.

## 6. Committen

- Nur Dateien stagen, die zum Feature gehören (`git add <pfade>`, kein blindes `git add -A`); `git status`
  vorher prüfen. Keine Secrets, keine `bin/`/`obj/`-Artefakte.
- Conventional Commits auf Englisch, Issue im Body:

```
feat(scan): split double-page captures at the gutter

Detects the gutter via vertical brightness profile and stores left/right
pages separately. Split line can be adjusted manually in the preview.

Refs #7
```

## 7. Pushen

```bash
git push -u origin <branch>
```

Push schlägt fehl (Auth, Remote-Konflikt) → Fehlermeldung zeigen, nicht forcen. **Kein** `--force`, außer
der Nutzer verlangt es. Einen Pull Request nur auf Nachfrage erstellen (Ziel: Basisbranch, meist `dev`).

## 8. Testanleitung für den Nutzer

Zum Abschluss eine Anleitung auf Deutsch, mit der der Nutzer das Feature selbst prüfen kann:

```
## So testest du <Feature>

**Branch:** feature/…   **Commits:** <kurz-hash> …
**Automatisch geprüft:** Build ✅ · Unit-Tests ✅ (x neu) · Android-Build ✅ · Gerät: nicht getestet

### Vorbereitung
git fetch && git switch feature/…
dotnet build src/Bindery.App -f net10.0-android -t:Run   # Handy per USB, USB-Debugging an

### Testschritte
1. App öffnen → … tippen
2. … → **Erwartet:** …
3. …

### Randfälle, die du ausprobieren solltest
- …

### Bekannte Einschränkungen
- …
```

Testschritte konkret formulieren (welcher Button, welches Buch/welche Seite, was genau zu sehen sein muss),
nicht „Feature ausprobieren“. Randfälle mit Bezug zum echten Einsatz wählen: dunkles Licht, schiefe
Aufnahme, sehr dickes Buch, App während der Verarbeitung schließen.
