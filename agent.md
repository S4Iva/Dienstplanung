# Agent-Anweisungen – Dienstplanungs-App

Du arbeitest als Coding-Agent (GitHub Copilot Agent Mode) an einer WPF-Desktop-App zur Dienstplanung (Gyn / Geburtshilfe).
Stack: C# · .NET 10 · WPF/MVVM (CommunityToolkit.Mvvm) · SQLite/EF Core 10 · xUnit · ClosedXML · MS.Extensions.DI.

## 1. Token-sparender Kontext-Workflow (verbindlich)

Lies **nicht** bei jeder Aufgabe alle Dokumente. Reihenfolge:

1. **`docs/projekt-kontext.md`** – immer zuerst. Kompakter, aktueller Projektzustand (Regeln-Kurzfassung, Architektur, Entscheidungen, Dateiindex, offene Fragen).
2. **`roadmap.md`** – nur den Abschnitt der *aktuellen Phase*.
3. **`anforderungen.md`** – nur gezielt die benötigten Abschnitte (§-Nummer, per Suche nach `# n.`). Niemals komplett lesen, wenn der Kontext reicht.
4. Quellcode – nur Dateien, die im Dateiindex des Kontexts für die Aufgabe relevant sind. Suche (grep/glob) statt ganzer Verzeichnisse.

## 2. Kontext mitwachsen lassen (Pflicht nach jedem Arbeitsschritt)

Nach jeder abgeschlossenen Aufgabe aktualisierst du `docs/projekt-kontext.md`:

- **Stand**: aktuelle Phase/Teilschritt, Testergebnis (Anzahl grün/rot).
- **Dateiindex**: neue/umbenannte zentrale Dateien mit *einer Zeile* Zweck.
- **Entscheidungen**: technische/fachliche Entscheidungen mit Kurzbegründung (ADR-Stil, 1–2 Zeilen).
- **Offene Fragen**: fachliche Unklarheiten (nicht eigenmächtig entscheiden!).
- **Änderungsjournal**: 1 Zeile pro Arbeitsschritt (Datum – was).

Und in `roadmap.md` die Checkboxen setzen.

Regeln für den Kontext:
- Kurz halten (Ziel: < 250 Zeilen). Stichpunkte, keine Prosa, keine Codeblöcke > 10 Zeilen.
- Erledigtes verdichten: Journal-Einträge abgeschlossener Phasen zu *einer* Zeile zusammenfassen.
- Keine Duplikate der Spezifikation – auf `§n` verweisen.

## 3. Arbeitsregeln

- Strikt phasenweise (§23). Aktuell: siehe Kontext. Keine UI vor Abschluss von Phase 1.
- Planungslogik (`Dienstplan.Planning`, `Dienstplan.Domain`) bleibt frei von WPF- und EF-Core-Abhängigkeiten.
- Keine Geschäftslogik in Views/Code-Behind. Nullable aktiv, DB-Zugriffe async.
- **Harte Regeln** dürfen nie automatisch verletzt werden – auch nicht durch Überbesetzung oder Zufall.
- Kein Platzhalter-Code (`NotImplementedException`, TODO) für zentrale Fachfunktionen.
- Zufall nur über `IRandomProvider` mit gespeichertem Seed.
- Keine medizinischen Daten/Diagnosen speichern.
- Bereits getestete Fachregeln nur mit dokumentierter Begründung ändern (Eintrag unter *Entscheidungen*).
- Bei fachlicher Unklarheit: Frage unter *Offene Fragen* eintragen, Regel nicht verändern.
- UI-Texte ausschließlich Deutsch; Code-Bezeichner dürfen der Spezifikation folgen (deutsch).

## 4. Qualitätskriterien

- Tests parallel zur Logik schreiben (§22, Tests 1–45, Testname enthält Nummer, z. B. `T28_EinWochenenddienst_SperrtFolgewochenende`).
- Vor Abschluss jeder Aufgabe: `dotnet build` und `dotnet test` ausführen, Fehler beheben.
- Kleine, fokussierte Änderungen; keine unbeteiligten Refactorings.

## 5. Phasenbericht (nach jeder Phase)

1. Übersicht implementierter Funktionen
2. Liste erstellter/geänderter Dateien
3. Testergebnisse
4. Bekannte Einschränkungen
5. Offene Aufgaben

Kurzfassung des Berichts zusätzlich als eine Zeile ins Änderungsjournal des Kontexts.
