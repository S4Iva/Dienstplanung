# Gesamtanforderung: Automatische Dienstplanungs-App

> Vollständige Spezifikation (Single Source of Truth). Agents lesen zuerst `docs/projekt-kontext.md` und hier nur die jeweils benötigten Abschnitte (§-Nummern).


## 1. Projektziel

Entwickle eine professionelle Windows-Desktop-Anwendung zur automatisierten Dienstplanung für die Bereiche:

- Gynäkologie (Gyn)
- Geburtshilfe

Die Anwendung soll eine faire, nachvollziehbare und möglichst automatisierte Dienstverteilung ermöglichen.

### Technische Vorgaben

- Programmiersprache: C#
- Framework: .NET 10
- Oberfläche: WPF
- Architektur: MVVM
- Datenbank: SQLite
- ORM: Entity Framework Core 10
- Unit-Tests: xUnit
- Excel-Export: ClosedXML
- MVVM-Toolkit: CommunityToolkit.Mvvm
- Dependency Injection: Microsoft.Extensions.DependencyInjection

Die Anwendung muss vollständig lokal auf Windows funktionieren. Es ist keine Cloud-Anbindung erforderlich.

Die komplette Benutzeroberfläche muss in deutscher Sprache sein.

---

# 2. Softwarearchitektur

Erstelle folgende Solution-Struktur:

```text
Dienstplan.sln

src/
├── Dienstplan.WPF/
│   ├── Views/
│   ├── ViewModels/
│   ├── Commands/
│   ├── Converters/
│   ├── Resources/
│   └── App.xaml
│
├── Dienstplan.Domain/
│   ├── Entities/
│   ├── Enums/
│   └── Rules/
│
├── Dienstplan.Planning/
│   ├── Planner/
│   ├── Rules/
│   ├── Fairness/
│   ├── Randomization/
│   └── Replacement/
│
├── Dienstplan.Application/
│   ├── Services/
│   ├── DTOs/
│   ├── Interfaces/
│   └── UseCases/
│
└── Dienstplan.Infrastructure/
    ├── Persistence/
    ├── Repositories/
    ├── Migrations/
    └── Export/

tests/
└── Dienstplan.Tests/
    ├── Planning/
    ├── Rules/
    ├── Fairness/
    ├── Replacement/
    └── Integration/
```

### Architekturprinzipien

- Clean Architecture
- SOLID
- MVVM
- Dependency Injection
- Nullable Reference Types
- Asynchrone Datenbankzugriffe
- Keine Geschäftslogik in Views oder Code-Behind
- Planungslogik unabhängig von WPF und EF Core

Die Projekte müssen klare Verantwortlichkeiten besitzen.

---

# 3. Personenverwaltung

Jede Person erhält folgende Stammdaten:

| Feld | Datentyp | Beschreibung |
|---|---|---|
| Id | int | Primärschlüssel |
| Kürzel | string | Eindeutig |
| PensumProzent | int | Beschäftigungspensum |
| KannGyn | bool | Gyn-Qualifikation |
| KannGeburtshilfe | bool | Geburtshilfe-Qualifikation |
| DienstjahreGyn | int | Erfahrung Gyn |
| DienstjahreGeburtshilfe | int | Erfahrung Geburtshilfe |
| Aktiv | bool | Aktiv oder deaktiviert |

### Funktionen

- Person hinzufügen
- Person bearbeiten
- Person deaktivieren
- Person löschen, sofern keine Dienste vorhanden sind

Personen mit vorhandenen Diensten dürfen nicht physisch gelöscht werden.

Stattdessen werden sie deaktiviert.

Deaktivierte Personen dürfen bei zukünftigen Planungen nicht berücksichtigt werden.

Mindestens eine Qualifikation muss vorhanden sein.

Kürzel müssen eindeutig sein.

---

# 4. Erfahrungs- und Mentoringregel

Die Erfahrung wird getrennt nach Fachbereich bewertet.

### Erfahrungsstufen

- 0–1 Dienstjahre: unerfahren
- Ab 2 Dienstjahren: erfahren

Beispiel:

Eine Person kann:
- 5 Jahre Gyn-Erfahrung besitzen.
- 1 Jahr Geburtshilfe-Erfahrung besitzen.

Damit ist sie für Gyn erfahren und für Geburtshilfe unerfahren.

### Verbindliche Planungsregeln

1. Unerfahrene Personen dürfen nur mit einer erfahrenen Person am selben Tag eingeteilt werden.
2. Die erfahrene Person muss den jeweils anderen Dienst übernehmen.
3. Zwei unerfahrene Personen dürfen niemals gemeinsam für Gyn und Geburtshilfe eingeteilt werden.
4. Die Erfahrungsprüfung erfolgt für beide Fachbereiche getrennt.
5. Die Regel darf nicht durch Überbesetzung oder Zufallsentscheidungen umgangen werden.
6. Ist keine erfahrene Person verfügbar, bleibt die betroffene Besetzung OFFEN.
7. Manuelle Änderungen müssen dieselbe Prüfung durchlaufen.

### Beispiel

| Gyn | Geburtshilfe | Ergebnis |
|---|---|---|
| Erfahren | Unerfahren | Erlaubt |
| Unerfahren | Erfahren | Erlaubt |
| Unerfahren | Unerfahren | Verboten |
| Erfahren | Erfahren | Erlaubt |

---

# 5. Abwesenheitsverwaltung

Unterstützte Abwesenheitsarten:

- Urlaub
- Ausfall
- Frei-Wunsch
- Dienstwunsch

Datenfelder:

- Id
- PersonId
- Von
- Bis
- Typ
- Optionale neutrale Bemerkung

### Regeln

**Urlaub**
- Person vollständig gesperrt.

**Ausfall**
- Person vollständig gesperrt.

**Frei-Wunsch**
- Möglichst respektieren.
- Nur übergehen, wenn keine andere geeignete Person verfügbar ist.

**Dienstwunsch**
- Bei der Dienstverteilung bevorzugen.

Es dürfen keine Krankheitsgründe, Diagnosen oder medizinischen Informationen gespeichert werden.

---

# 6. Feiertagsverwaltung

Feiertage müssen manuell verwaltet werden können.

Felder:

- Id
- Datum
- Bezeichnung
- Aktiv

Funktionen:

- Feiertag hinzufügen
- Feiertag bearbeiten
- Feiertag löschen
- Feiertage in der Planung berücksichtigen

Feiertage werden bei der Fairnessberechnung separat ausgewertet.

---

# 7. Grundlegende Dienstplanungsregeln

Jeder Kalendertag benötigt genau zwei Dienst-Datensätze:

- 1 × Gyn
- 1 × Geburtshilfe

Eine Person darf niemals beide Dienste am selben Tag übernehmen.

Eine Person darf ausschließlich Dienste übernehmen, für die sie qualifiziert ist.

Jeder Dienst muss einen Status besitzen:

- Besetzt
- Offen

Ist keine zulässige Besetzung möglich, wird der Dienst als OFFEN gespeichert.

Auch offene Dienste müssen vollständig im Monatsplan sichtbar sein.

---

# 8. Monatsmaximum und Überbesetzung

## 8.1 Monatsmaximum

Berechnung:

```csharp
var maximum = (int)Math.Floor(4 * (pensumProzent / 100.0));
```

Beispiele:

| Pensum | Monatsmaximum |
|---|---:|
| 100 % | 4 |
| 80 % | 3 |
| 75 % | 3 |
| 60 % | 2 |
| 50 % | 2 |
| 25 % | 1 |

Das Monatsmaximum ist eine bevorzugte Obergrenze und keine absolute Sperre.

## 8.2 Übernahme zusätzlicher Dienste

Diese Regel muss exakt umgesetzt werden.

Wenn ein Dienst noch nicht besetzt ist:

1. Ermittle alle geeigneten und verfügbaren Personen.
2. Prüfe, welche Personen ihr persönliches Monatsmaximum noch nicht erreicht haben.
3. Bevorzuge diese Personen.
4. Haben alle geeigneten Personen ihr Monatsmaximum erreicht, muss trotzdem eine weitere Besetzung versucht werden.
5. In diesem Fall übernimmt die geeignete Person mit den bisher wenigsten Diensten im laufenden Kalenderjahr.
6. Haben mehrere Personen gleich viele Jahresdienste, entscheidet der Zufallsgenerator.
7. Der Zufalls-Seed muss gespeichert werden.
8. Nur wenn tatsächlich keine Person regelkonform eingesetzt werden kann, bleibt der Dienst OFFEN.

**Wichtig:**

Bei der Überbesetzung zählt die absolute Anzahl der bisherigen Jahresdienste, nicht das Verhältnis zum Pensum.

Ein erreichtes Monatsmaximum darf niemals allein dazu führen, dass ein Dienst OFFEN bleibt.

Harte Regeln dürfen auch bei Überbesetzung nicht verletzt werden.

---

# 9. Ruhezeiten

Zwischen zwei Diensten derselben Person muss mindestens ein vollständiger Kalendertag ohne Dienst liegen.

Zulässig:

- Montag: Dienst
- Dienstag: frei
- Mittwoch: Dienst

Nicht zulässig:

- Montag: Dienst
- Dienstag: Dienst

Diese Regel gilt auch bei Überbesetzung.

---

# 10. Wochenendplanung – verbindliche Regeln

Die Wochenendverteilung besitzt ein eigenes Punktesystem.

## 10.1 Wochenenddefinition

Ein Wochenende besteht aus:

- Freitag
- Samstag
- Sonntag

Die Bewertung erfolgt folgendermaßen:

| Tag | Punkte |
|---|---:|
| Freitag | 0,5 |
| Samstag | 1,0 |
| Sonntag | 0,5 |

Ein vollständiges Wochenende entspricht 2 Punkten.

Beispiele:

| Kombination | Punkte |
|---|---:|
| Freitag | 0,5 |
| Samstag | 1,0 |
| Sonntag | 0,5 |
| Freitag + Sonntag | 1,0 |
| Freitag + Samstag | 1,5 |
| Samstag + Sonntag | 1,5 |
| Freitag + Samstag + Sonntag | 2,0 |

## 10.2 Wochenendkontingent

Bei vier regulären Diensten pro Monat soll eine Person maximal 1,5 Wochenend-Einheiten übernehmen.

Das entspricht 3 Wochenendpunkten.

**Das Kontingent ist unabhängig vom Pensum.**

Beispiele:

- 100 %: 3 Wochenendpunkte bei vier Diensten.
- 80 %: ebenfalls 3 Wochenendpunkte bei vier Diensten.
- 50 %: ebenfalls 3 Wochenendpunkte bei vier Diensten.

Das Wochenendkontingent wird nicht proportional zum Beschäftigungspensum reduziert.

Die Anwendung muss das Kontingent als zusätzliche Planungsregel berücksichtigen.

Bei weniger als vier Diensten soll die Wochenendbelastung möglichst gering bleiben. Das Kontingent darf nicht als Aufforderung verstanden werden, Wochenenddienste aufzufüllen.

## 10.3 Folgendes Wochenende vollständig frei

Diese Regel ist verbindlich.

Sobald eine Person an einem Wochenende mindestens einen Dienst übernimmt, muss das unmittelbar darauffolgende Wochenende vollständig dienstfrei bleiben.

Das bedeutet:

- Freitag frei
- Samstag frei
- Sonntag frei

Die Regel gilt unabhängig davon, ob die Person am Freitag, Samstag oder Sonntag gearbeitet hat.

### Beispiel

| Wochenende | Freitag | Samstag | Sonntag |
|---|---|---|---|
| Wochenende 1 | Dienst | Frei | Frei |
| Wochenende 2 | Frei | Frei | Frei |
| Wochenende 3 | Dienst möglich | Dienst möglich | Dienst möglich |

Bereits ein einziger Dienst am ersten Wochenende sperrt das gesamte folgende Wochenende.

Die Regel gilt:
- Für Gyn.
- Für Geburtshilfe.
- Bei Überbesetzung.
- Bei Ersatzvorschlägen.
- Bei automatischer Planung.

Eine automatische Übergehung ist nicht erlaubt.

Bei manuellen Änderungen darf eine Ausnahme ausschließlich nach ausdrücklicher Bestätigung erfolgen und muss protokolliert werden.

## 10.4 Wochenendfairness

Die Wochenendbelastung muss möglichst fair verteilt werden.

Berücksichtige:

- Bisherige Wochenendpunkte im Monat
- Bisherige Wochenendpunkte im Kalenderjahr
- Anzahl der tatsächlich geleisteten Wochenenden
- Pensum
- Bereits gesperrte Folgewochenenden

Personen mit höherer bisheriger Wochenendbelastung sollen bei gleicher Eignung nachrangig berücksichtigt werden.

Das feste Kontingent von 3 Punkten bei vier Diensten bleibt für alle Pensumgruppen gleich.

---

# 11. Feiertagsfairness

Feiertage werden zusätzlich zur Wochenendbelastung bewertet.

Erfasse getrennt:

- Freitagsdienste
- Samstagsdienste
- Sonntagsdienste
- Feiertagsdienste

Fällt ein Feiertag auf ein Wochenende, erhält der Dienst beide Fairnessmerkmale.

Ein Dienst darf in der Gesamtzahl nur einmal gezählt werden.

---

# 12. Priorisierung des Planungsalgorithmus

Der Planungsalgorithmus muss alle Regeln zentral auswerten.

### Harte Regeln

Diese dürfen niemals automatisch verletzt werden:

1. Qualifikation
2. Urlaub
3. Ausfall
4. Keine zwei Dienste am selben Tag
5. Mindestens ein dienstfreier Kalendertag zwischen zwei Diensten
6. Erfahrungs- und Mentoringregel
7. Folgewochenende vollständig frei

### Weiche Regeln

Diese sollen möglichst eingehalten werden:

1. Dienstwunsch bevorzugen.
2. Frei-Wunsch respektieren.
3. Monatsmaximum einhalten.
4. Wochenendkontingent einhalten.
5. Wochenendbelastung fair verteilen.
6. Feiertagsbelastung fair verteilen.
7. Jahresdienste ausgleichen.

### Überbesetzung

Wenn alle geeigneten Personen ihr Monatsmaximum erreicht haben:

- Person mit den wenigsten bisherigen Jahresdiensten bevorzugen.
- Bei Gleichstand Zufall mit gespeichertem Seed.

Die Überbesetzung darf nur weiche Regeln übergehen, niemals harte Regeln.

---

# 13. Zufallsgenerator

Bei vollständigem Gleichstand entscheidet der Zufall.

Anforderungen:

- Seed wird in der PlanVersion gespeichert.
- Gleiche Eingangsdaten und gleicher Seed ergeben dasselbe Ergebnis.
- Zufallsentscheidungen müssen reproduzierbar sein.
- Zufall darf niemals harte Regeln umgehen.

Verwende einen eigenen abstrahierten Zufallsdienst, damit dieser in Tests kontrolliert werden kann.

---

# 14. Monatsplanung

Funktionen:

- Jahr auswählen
- Monat auswählen
- Automatische Planung generieren
- Bestehende Planungen berücksichtigen
- Planung anzeigen
- Planung neu generieren
- Manuelle Änderungen
- OFFENE Dienste anzeigen

Für jeden Kalendertag müssen genau zwei Dienst-Datensätze angelegt werden.

Wenn keine zulässige Person gefunden wird:

- Status OFFEN setzen.
- Keine Person zuweisen.
- Grund für die fehlende Besetzung speichern oder nachvollziehbar bereitstellen.

Eine bereits freigegebene Planung darf nicht unbemerkt überschrieben werden.

---

# 15. Manuelle Dienständerungen

Vor jeder Änderung erfolgt eine vollständige Validierung.

### Harte Regeln

Folgende Verstöße müssen blockiert werden:

- Fehlende Qualifikation
- Urlaub
- Ausfall
- Dienste an aufeinanderfolgenden Tagen
- Zwei Dienste am selben Tag
- Zwei unerfahrene Personen gemeinsam
- Fehlende erfahrene Unterstützung

### Weiche Regeln

Folgende Verstöße dürfen nach Warnung und ausdrücklicher Bestätigung zugelassen werden:

- Monatsmaximum überschritten
- Frei-Wunsch übergangen
- Wochenendkontingent überschritten
- Ungleichmäßige Wochenendverteilung
- Ungleichmäßige Feiertagsverteilung

Die Folgewochenendregel ist verbindlich. Eine manuelle Ausnahme benötigt eine gesonderte ausdrückliche Bestätigung und Protokollierung.

---

# 16. Ausfall und Ersatzvorschläge

Bei einem kurzfristigen Ausfall:

1. Betroffenen Dienst ermitteln.
2. Ursprüngliche Besetzung als nicht verfügbar behandeln.
3. Ersatzpersonen suchen.
4. Qualifikation prüfen.
5. Erfahrungsregel prüfen.
6. Ruhezeiten prüfen.
7. Folgewochenendregel prüfen.
8. Monatsmaximum berücksichtigen.
9. Jahresdienste berücksichtigen.
10. Wochenendfairness berücksichtigen.
11. Ersatzvorschläge anzeigen.
12. Bei Bedarf einen Tausch vorschlagen.

Ein Tausch darf ausschließlich nach ausdrücklicher Bestätigung durchgeführt werden.

Alle Änderungen müssen protokolliert werden.

---

# 17. Änderungsprotokoll

Speichere folgende Informationen:

- Id
- Zeitpunkt
- Betroffener Dienst
- Alte Person
- Neue Person
- Aktion
- Begründung
- Regelwarnungen
- Bestätigte Ausnahmen

Das Protokoll muss in der Anwendung einsehbar sein.

---

# 18. Jahresstatistik

Für jede Person berechnen:

- Gesamtzahl der Dienste
- Gyn-Dienste
- Geburtshilfe-Dienste
- Dienste pro Monat
- Freitagsdienste
- Samstagsdienste
- Sonntagsdienste
- Wochenendpunkte
- Anzahl gearbeiteter Wochenenden
- Feiertagsdienste
- Pensum
- Verhältnis der Jahresdienste zum Pensum

Die Statistik soll grafisch und tabellarisch dargestellt werden.

---

# 19. Excel-Export

Verwende ClosedXML.

Exportiere:

- Monatsplan
- Jahresübersicht
- Personenstatistik
- Wochenendstatistik
- Feiertagsstatistik

Anforderungen:

- Übersichtliche Formatierung
- Automatische Spaltenbreiten
- Hervorhebung von Wochenenden
- Hervorhebung von Feiertagen
- OFFENE Dienste deutlich markieren
- Wochenendpunkte nachvollziehbar darstellen

---

# 20. Datenbank

Verwende SQLite mit Entity Framework Core 10.

Erstelle folgende Tabellen:

- Person
- Absence
- Holiday
- PlanVersion
- Duty
- ChangeLog

### Person

- Id
- Kürzel
- PensumProzent
- KannGyn
- KannGeburtshilfe
- DienstjahreGyn
- DienstjahreGeburtshilfe
- Aktiv

### Absence

- Id
- PersonId
- Von
- Bis
- Typ
- Bemerkung

### Holiday

- Id
- Datum
- Bezeichnung
- Aktiv

### PlanVersion

- Id
- Jahr
- Monat
- Seed
- ErstelltAm
- Status

### Duty

- Id
- Datum
- Diensttyp
- PersonId (nullable)
- Status
- PlanVersionId
- ManuellGeändert

### ChangeLog

- Id
- Datum
- DutyId
- AltePersonId
- NeuePersonId
- Aktion
- Begründung
- Regelwarnungen

Implementiere:

- Fremdschlüssel
- Indizes
- Eindeutige Kürzel
- Migrationen
- Transaktionen
- Datenbankinitialisierung
- Datensicherung

---

# 21. Benutzeroberfläche

Die gesamte Anwendung muss deutschsprachig sein.

Hauptnavigation:

1. Dashboard
2. Monatsplanung
3. Personenverwaltung
4. Abwesenheiten
5. Feiertage
6. Jahresstatistik
7. Änderungsprotokoll
8. Einstellungen

### Monatsplan

Zeige eine übersichtliche Monatsansicht mit:

- Datum
- Wochentag
- Gyn
- Geburtshilfe

Optische Unterscheidung:

- Wochenenden
- Feiertage
- OFFENE Dienste
- Manuell geänderte Dienste

Manuelle Änderungen erfolgen über Dialoge mit Regelprüfung und Warnungen.

### Personenverwaltung

Zeige:

- Kürzel
- Pensum
- Gyn-Qualifikation
- Geburtshilfe-Qualifikation
- Dienstjahre Gyn
- Dienstjahre Geburtshilfe
- Aktivstatus

### Dashboard

Zeige unter anderem:

- Aktuellen Monatsplan
- Offene Dienste
- Nächste Abwesenheiten
- Wochenendverteilung
- Aktuelle Planungswarnungen

---

# 22. Verbindliche xUnit-Testanforderungen

Erstelle umfangreiche Tests für alle fachlichen Regeln.

Mindestens folgende Tests müssen existieren:

### Grundregeln

1. Genau zwei Dienste pro Kalendertag.
2. Genau ein Gyn-Dienst.
3. Genau ein Geburtshilfe-Dienst.
4. Keine doppelte Person am selben Tag.
5. Qualifikationsprüfung.
6. Urlaub sperrt Person.
7. Ausfall sperrt Person.
8. Mindestens ein dienstfreier Tag zwischen zwei Diensten.

### Wünsche

9. Frei-Wunsch wird respektiert, solange Alternativen existieren.
10. Frei-Wunsch wird nur bei fehlenden Alternativen übergangen.
11. Dienstwunsch wird bevorzugt.

### Monatsmaximum

12. Monatsmaximum wird korrekt berechnet.
13. Monatsmaximum wird eingehalten, solange Alternativen existieren.
14. Überbesetzung erfolgt, wenn alle geeigneten Personen ihr Maximum erreicht haben.
15. Person mit den wenigsten Jahresdiensten wird bevorzugt.
16. Gleichstand führt zur reproduzierbaren Zufallsauswahl.

### Erfahrung

17. Erfahrene Gyn-Person kann mit unerfahrener Geburtshilfe-Person eingeteilt werden.
18. Erfahrene Geburtshilfe-Person kann mit unerfahrener Gyn-Person eingeteilt werden.
19. Zwei unerfahrene Personen dürfen nicht gemeinsam eingeteilt werden.
20. Fachbereichsbezogene Dienstjahre werden korrekt bewertet.

### Wochenende

21. Freitag zählt 0,5 Punkte.
22. Samstag zählt 1 Punkt.
23. Sonntag zählt 0,5 Punkte.
24. Freitag und Sonntag ergeben 1 Punkt.
25. Komplettes Wochenende ergibt 2 Punkte.
26. Wochenendkontingent bei vier Diensten beträgt maximal 3 Punkte.
27. Wochenendkontingent ist unabhängig vom Pensum.
28. Ein einziger Wochenenddienst sperrt das folgende Wochenende vollständig.
29. Freitag, Samstag und Sonntag des Folgewochenendes sind gesperrt.
30. Die Folgewochenendregel funktioniert über Monatsgrenzen hinweg.
31. Überbesetzung umgeht keine harten Wochenendregeln.
32. Wochenendfairness berücksichtigt die bisherige Belastung.

### Feiertage

33. Feiertage werden erkannt.
34. Feiertagsbelastung wird separat gezählt.
35. Ein Wochenendfeiertag wird in beiden Fairnesskategorien berücksichtigt.
36. Ein Dienst wird in der Gesamtzahl trotzdem nur einmal gezählt.

### Manuelle Änderungen und Ersatz

37. Harte Regelverstöße werden blockiert.
38. Weiche Regelverstöße erzeugen Warnungen.
39. Manuelle Ausnahmen werden protokolliert.
40. Ersatzvorschläge berücksichtigen alle harten Regeln.
41. Tausch erfolgt erst nach Bestätigung.

### Daten und Reproduzierbarkeit

42. Gleicher Seed erzeugt identische Ergebnisse.
43. OFFENE Dienste werden korrekt gespeichert.
44. Monatsplanung erzeugt keine doppelten Dienst-Datensätze.
45. Datenbankbeziehungen bleiben konsistent.

Alle Tests müssen automatisiert ausführbar sein.

---

# 23. Entwicklungsreihenfolge

Arbeite zwingend schrittweise.

## Phase 1 – Planungslogik und Tests

- Solution erstellen.
- Domain-Projekte erstellen.
- Entitäten und Enums implementieren.
- Planungsalgorithmus entwickeln.
- Qualifikationsprüfung.
- Erfahrungsprüfung.
- Ruhezeiten.
- Monatsmaximum.
- Überbesetzung.
- Jahresdienstvergleich.
- Wochenendpunkte.
- Wochenendkontingent.
- Folgewochenendregel.
- Feiertagsfairness.
- Frei- und Dienstwünsche.
- Zufallsgenerator.
- Ersatzbewertung.
- Alle xUnit-Tests erstellen und ausführen.

Erst wenn alle Tests erfolgreich sind, darf Phase 2 beginnen.

## Phase 2 – Datenbank

- SQLite einrichten.
- EF Core konfigurieren.
- Migrationen erstellen.
- Repositories implementieren.
- Änderungsprotokoll integrieren.
- Datenbanktransaktionen.
- Datensicherung.

## Phase 3 – WPF-Oberfläche

- MVVM implementieren.
- Navigation erstellen.
- Dashboard.
- Personenverwaltung.
- Abwesenheiten.
- Feiertage.
- Monatsplanung.
- Regelwarnungen.

## Phase 4 – Erweiterte Funktionen

- Manuelle Dienständerungen.
- Ersatzvorschläge.
- Tauschfunktion.
- Jahresstatistik.
- Excel-Export.

## Phase 5 – Qualitätssicherung

- Integrationstests.
- Fehlerbehandlung.
- Datenbanksicherung.
- Performanceprüfung.
- Release-Build.
- Installierbare Windows-Anwendung.

---

# 24. Verbindliche Anweisungen für GitHub Copilot Agent

Beginne ausschließlich mit Phase 1.

Arbeite nicht sofort an der Benutzeroberfläche.

Erstelle zunächst die Solution-Struktur und die Domain-Modelle.

Implementiere danach die vollständige Planungslogik.

Erstelle parallel dazu die xUnit-Tests.

Führe die Tests aus und behebe alle Fehler.

Erstelle keine Platzhalter für zentrale Fachfunktionen.

Bei Unklarheiten dokumentiere die fachliche Frage, statt eigenmächtig eine wichtige Planungsregel zu verändern.

Nach jeder Phase liefere:

- Übersicht der implementierten Funktionen.
- Liste der erstellten und geänderten Dateien.
- Testergebnisse.
- Bekannte Einschränkungen.
- Noch offene Aufgaben.

Verändere keine bereits getesteten Fachregeln ohne nachvollziehbare Begründung.

**Endziel:** Eine vollständig funktionsfähige, lokal betreibbare Windows-Desktop-Anwendung für eine faire und nachvollziehbare Dienstplanung in Gynäkologie und Geburtshilfe.

---

# 25. Wichtige fachliche Festlegungen (Kurzfassung)

| Regel | Festlegung |
|---|---|
| Monatsmaximum | 4 × Pensum, abgerundet |
| Überbesetzung | Wenigste absolute Jahresdienste |
| Gleichstand | Zufall mit gespeichertem Seed |
| Erfahrung | Mindestens eine erfahrene Person pro Tag |
| Erfahrungsjahre | Getrennt nach Gyn und Geburtshilfe |
| Wochenende Freitag | 0,5 Punkte |
| Wochenende Samstag | 1 Punkt |
| Wochenende Sonntag | 0,5 Punkte |
| Wochenendkontingent | 3 Punkte bei vier Diensten |
| Teilzeit | Keine proportionale Reduzierung |
| Folgewochenende | Vollständig frei |
| Keine Besetzung möglich | OFFEN |

**Hinweis für die Implementierung:** Die Wochenendregel muss auch bei Monatswechseln funktionieren. Ein Dienst am letzten Sonntag eines Monats sperrt das erste Wochenende des Folgemonats.

---

# 32. Anmeldung und Benutzerrollen (30.12.2026)

Die Anwendung verlangt vor dem Öffnen des Hauptfensters eine Anmeldung.

## 32.1 Rollen

- **Administrator:** darf alle Bereiche öffnen und alle Stammdaten, Dienstpläne, Abwesenheiten, Feiertage, Einstellungen, Sicherungen und Benutzer verwalten.
- **Dienstplan-Bearbeiter:** darf nur Dashboard, Monatsplanung, Kalender, Dienstsaldo, Jahresstatistik und Änderungsprotokoll verwenden. Kein Zugriff auf Personen-, Abwesenheits-, Feiertagsverwaltung und Benutzerverwaltung.

## 32.2 Benutzerverwaltung

- Administratoren können Benutzer anlegen, bearbeiten, aktivieren/deaktivieren und löschen.
- Der aktuell angemeldete Administrator kann nicht sich selbst löschen.
- Benutzer können ihr Passwort ändern.
- Passwörter werden nicht im Klartext gespeichert, sondern mit Zufalls-Salt und PBKDF2-SHA256 gespeichert.

## 32.3 Standardkonto

Beim ersten Start wird automatisch angelegt:

| Benutzername | Rolle | Initialpasswort |
|---|---|---|
| Emilie | Administrator | 12345678 |

Das Initialpasswort soll beim ersten Login oder direkt nach dem Login geändert werden.

---

# 26. Fairer Dienstsaldo und gerechte Dienstverteilung (Ergänzung, umgesetzt)

**Ziel:** Gerechte Verteilung über einen fortlaufenden persönlichen Dienstsaldo. Personen mit weniger Diensten als ihr anteiliges Soll werden bevorzugt. Alle harten Regeln bleiben bestehen.

## 26.1 Verfügbare Tage
Beschäftigte Tage im Monat (ab Eintritts-, bis Austrittsdatum) abzüglich Urlaub, FZA (Freizeitausgleich), Fortbildung, Ausfall und Elternzeit. Frei-Wünsche mindern die verfügbaren Tage **nicht**. Krankheit wird aus Datenschutzgründen neutral als „Ausfall (nicht verfügbar)“ erfasst. Alle genannten Abwesenheiten sperren die Person (harte Regel).

*Änderung 29.12.2026:* „Sabbatical“ entfällt; vorhandene Einträge werden per Migration in „Urlaub“ (Bemerkung „ehemals Sabbatical“) umgewandelt. Neu: FZA und Fortbildung.

## 26.2 Soll und Monatsmaximum (festgelegt 29.12.2026)
- **Grundsoll** = 4 × (Pensum / 100) × (verfügbare Tage / Tage im Monat), ohne Rundung.
- **Monatsmaximum** = Grundsoll abgerundet. Zuerst erhalten alle Dienste bis zu ihrem Maximum, danach wird nach Saldo verteilt.
- **Saldo-Soll** = zu verteilende Dienste (2 × Tage im Monat) × Gewicht / Summe aller Gewichte, Gewicht = Pensum × verfügbare Tage (nur aktive Personen). Damit wird genau die tatsächlich anfallende Dienstmenge verteilt; „alle ausgeglichen“ ist auch erreichbar, wenn das 4er-Grundsoll wegen Teamgröße nicht passt.

## 26.3 Saldo
Monatssaldo = geleistete Dienste − Saldo-Soll; Jahressaldo = Summe aller Monatssalden. Keine Rundung. Der Saldo wird **ohne Rücksetzung** über den Jahreswechsel übertragen. Neue Mitarbeitende starten mit 0; Soll entsteht erst ab Eintritt. Abwesenheiten mindern nur Soll und Maximum, keine Nachholpflicht.

Berücksichtigt werden alle Monate mit Plan. Bei **Freigabe** eines Monats werden Pensum, verfügbare Tage, Gewichte, Soll und Dienste je Person festgeschrieben (Tabelle `MonatsSaldo`); spätere Pensumänderungen wirken nicht zurück. Änderungen in freigegebenen Monaten aktualisieren den Snapshot.

## 26.4 Priorisierung (nach allen harten Regeln)
1. Frei-Wunsch nur ohne Alternative
2. Personen unter Monatsmaximum
3. Dienstwunsch
4. Wochenendkontingent
5. **Relativ niedrigster Saldo** – relativer Saldo = (Dienste + 0,5 − Soll) ÷ (Pensum/100), in Vollzeit-Diensten; vergleichbar = gleiche Stufe von 0,5
6. Wochenendbelastung, 7. Feiertagsbelastung
8. **Sainte-Laguë-Priorität** (Dienste + 0,5) ÷ Soll, kumuliert inkl. Übertrag – kleinere Werte zuerst, 9. Zufall (Seed)

Überbesetzung (alle am Maximum): **Sainte-Laguë-Priorität**, dann Zufall. Dies ersetzt §8.2 Nr. 5 („wenigste absolute Jahresdienste“).

Begründung (festgelegt 29.12.2026): Der Saldo wird relativ zum Pensum verglichen. Ein Defizit von 1 Dienst wiegt bei 50 % doppelt so schwer wie bei 100 %. Das Sainte-Laguë-Verfahren (+0,5) dämpft die Sprünge, die einzelne Dienste bei kleinem Pensum sonst verursachen, und verteilt nachweislich proportional.

## 26.5 Transparenz
Ansicht „Dienstsaldo“ und Excel-Blatt „Dienstsaldo“: Pensum, verfügbare Tage, Abwesenheiten, Gewicht, Soll, Maximum, Dienste, Monatssaldo, Übertrag Vorjahr, aktueller Jahressaldo, relativer Saldo je 100 %, Wochenend- und Feiertagsdienste, Festschreibungsstatus sowie die Berechnung im Klartext.

## 26.6 Fairness-Kennzahl
Das Dashboard zeigt die Spannweite der relativen Salden aller aktiven Personen (niedrigster bis höchster Wert in Vollzeit-Diensten). Ab einer Spannweite über 1,5 wird sie als auffällig markiert.

---

# 27. Freitag-Sonntag-Kopplung (weiche Regel, festgelegt 29.12.2026)

Wer freitags Dienst hat, übernimmt möglichst auch den Sonntag desselben Wochenendes. Den Samstag übernimmt wegen der Ruhetagsregel immer eine andere Person. Freitag + Sonntag ergibt 1 Wochenendpunkt.

1. **Weich:** Ist kein Block möglich, werden Freitag und Sonntag einzeln vergeben; der Plan enthält dann einen Hinweis.
2. **Diensttyp darf wechseln** (z. B. Freitag Gyn, Sonntag Geburtshilfe).
3. **Monatswechsel:** Liegt der Sonntag im Folgemonat, übernimmt die Planung des Folgemonats die Kopplung aus dem bereits geplanten Freitag. Monate daher in zeitlicher Reihenfolge planen.
4. **Ausfall:** Ersetzt wird nur der ausgefallene Tag. Fallen beide Tage aus, dürfen zwei verschiedene Personen einspringen.
5. **Frei-Wunsch** gilt nur für seinen Tag. Mit Frei-Wunsch am Sonntag bleibt die Person am Freitag einsetzbar, wird dort aber nachrangig behandelt, weil kein Block möglich ist.
6. **Feiertage** ändern die Kopplung nicht.

Bei der Vergabe gilt: Am Sonntag haben die Freitagspersonen Vorrang (nach Frei-Wunsch und Monatsmaximum). Am Freitag werden Personen bevorzugt, die auch den Sonntag übernehmen können, inklusive Prüfung, dass 2 Dienste unter das Monatsmaximum passen.

---

# 28. Feiertagsverteilung zu Jahresbeginn (umgesetzt 29.12.2026)

Feiertagsdienste (Gyn und Geburtshilfe) werden zu Jahresbeginn für das ganze Jahr vorab verteilt (Seite „Feiertage“ → „Feiertage verteilen“).

**Reihenfolge je Feiertag:**
1. Alle harten Regeln (Qualifikation, Abwesenheiten, Ruhetag – z. B. nie 25. und 26.12. dieselbe Person –, Folgewochenende, Erfahrungsregel, Beschäftigungszeitraum).
2. Kein Frei-Wunsch an diesem Tag.
3. Nicht derselbe Feiertag (gleiche Bezeichnung) wie im Vorjahr.
4. Geringste gewichtete Feiertagsbelastung relativ zum Pensum: laufendes Jahr und Vorjahr × 1,0, vor 2 Jahren × 0,75, vor 3 Jahren × 0,5; geteilt durch Pensum/100.
5. Zufall (Seed, reproduzierbar).

**Übernahme in die Monatsplanung:** Die Zuteilungen sind Vorgaben. Sie werden bei jeder Generierung erneut gegen alle harten Regeln geprüft. Wird eine ungültig (z. B. später eingetragener Urlaub), entfällt sie mit Hinweis, und der Dienst wird regulär geplant. Manuelle Änderungen haben Vorrang. Bereits geplante Feiertage bleiben bei einer Neuverteilung unverändert. Feiertagsdienste zählen normal für Saldo, Monatsmaximum und Statistik.

**Manuelle Zuteilung über den Kalender:** Klick auf einen Feiertag öffnet einen Dialog.
- Monat noch nicht geplant: Gyn- und Geburtshilfe-Zuteilung frei wählbar. Jede Person wird gegen die harten Regeln geprüft (gesperrte ausgegraut, mit Grund) und mit ihrer Feiertagsbilanz (laufendes Jahr, 3 Vorjahre) angezeigt; sortiert nach Zulässigkeit und geringster Belastung.
- Monat bereits geplant: Änderung über die reguläre Dienständerung (vollständige Regelprüfung, Warnungen, Protokoll).

**Feiertagsübersicht (Seite „Feiertage“):** Alle Feiertage des gewählten Jahres, je eine Zeile mit Gyn- und Geburtshilfe-Besetzung und Status (offen = rot, teilweise offen = orange, zugeteilt = gelb, geplant = grün), Filter „nur offene“ und Zusammenfassung „x von y Diensten besetzt“. „Besetzen …“ bzw. Doppelklick öffnet denselben Zuteilungsdialog wie im Kalender.

**Feiertage Baden-Württemberg:** Die 12 gesetzlichen Feiertage (Neujahr, Heilige Drei Könige, Karfreitag, Ostermontag, Tag der Arbeit, Christi Himmelfahrt, Pfingstmontag, Fronleichnam, Tag der Deutschen Einheit, Allerheiligen, 1. und 2. Weihnachtstag; bewegliche über die Osterformel) werden beim Programmstart für das laufende und das nächste Jahr angelegt, sofern dort noch keine Feiertage erfasst sind. Für andere Jahre per Button; dabei werden nur fehlende Tage ergänzt. Heiligabend und Silvester sind keine gesetzlichen Feiertage und können bei Bedarf manuell ergänzt werden.

# 29. Kalenderansicht (umgesetzt 29.12.2026)

Seite „Kalender“ mit umschaltbarem Zeitraum: **Monat, Quartal, Halbjahr, Jahr**. Vor/Zurück verschiebt um die Länge des Zeitraums, „Heute“ springt zum aktuellen Zeitraum.

- Wochenraster Montag–Sonntag mit Gyn- und Geburtshilfe-Besetzung je Tag (in der Jahresansicht kompakt, Details im Tooltip).
- **Alle Feiertage leicht gelb markiert**, auch in Monaten ohne Plan, mit Namen (außer in der Jahresansicht, dort im Tooltip).
- Wochenenden hellblau, Tage mit offenen Diensten rot umrandet.
- Noch nicht geplante Feiertage zeigen ihre Vorab-Zuteilung (kursiv).

---

# 30. Keine drei Dienste in Folge (weiche Regel, festgelegt 29.12.2026)

Zusätzlich zur harten Ruhetag-Regel (§9) soll niemand drei Dienste im 2-Tage-Takt erhalten (Dienst – frei – Dienst – frei – Dienst, z. B. Mo–Mi–Fr).

- **Weich:** Wird vermieden, solange eine Alternative existiert. Ohne Alternative wird eingeteilt; der Plan enthält dann einen Hinweis, manuelle Änderungen eine Warnung, das Dashboard eine Planungswarnung.
- **Rangfolge:** direkt nach dem Frei-Wunsch und vor Monatsmaximum und Freitag-Sonntag-Kopplung (Ruhe geht vor).
- **Freitag-Sonntag-Kopplung bleibt bestehen.** Fr + So zählen als zwei Dienste: Wer am Mittwoch zuvor Dienst hatte, wird für den Fr/So-Block nicht bevorzugt; nach einem Fr/So-Block wird der Dienstag vermieden.

---

# 31. Entscheidungen zum UI-Prüfbericht (festgelegt 30.12.2026)

Bezug: `docs/pruefbericht-ui.md`.

## 31.1 Planung und Bedienung
1. **Neu generieren:** Ein Monat, ob freigegeben oder nicht, darf nur neu generiert werden, **solange er noch nicht begonnen hat**. Ab dem 1. des Monats sind nur noch manuelle Änderungen möglich (Dienständerung, Ausfall, Tausch). Ein freigegebener, noch nicht begonnener Monat braucht weiter eine ausdrückliche Bestätigung. *(Ergänzt §14)*
2. **Abwesenheit im geplanten Zeitraum:** Beim Speichern einer sperrenden Abwesenheit öffnet sich für jeden betroffenen Dienst **automatisch der Ausfall-Dialog**, mit Ersatz- und Tauschvorschlägen. Abgebrochene Fälle bleiben als Planungswarnung sichtbar.
3. **Fairness-Schwelle** 1,5 Vollzeit-Dienste bleibt unverändert (§26.6). Die UI erklärt, dass Teilzeit stärker schwankt.
4. **Mehrbedarf:** Fallen mehr Dienste an, als die Monatsmaxima abdecken, wird der Mehrbedarf gleichmäßig und fair verteilt, auch über das Soll hinaus (bestätigt E13). Die UI erklärt das ohne Fachjargon.

## 31.2 Personenstammdaten
1. **Erfahrung als Häkchen:** „Erfahren in Gyn“ und „Erfahren in Geburtshilfe“ (bool) ersetzen die Dienstjahre. Migration: Dienstjahre ≥ 2 → erfahren. Die Erfahrungsregel (§4) prüft die Häkchen; die übrigen Regeln aus §4 gelten unverändert. *(Ersetzt die Erfahrungsstufen in §4 und die Dienstjahre-Felder in §3/§20)*
2. **Name und Bemerkung** (optional) an der Person, zweckgebunden für die Dienstplanung. Keine Gesundheits- oder Privatdaten; die UI weist darauf hin.

## 31.3 Aufbewahrung und Löschung (Datenminimierung)
1. **Ausblenden:** Deaktivierte oder ausgetretene Personen sind in Listen und Auswahlfeldern ausgeblendet (Schalter „Ehemalige anzeigen“).
2. **Personen löschen:** **1 Jahr** nach Deaktivierung bzw. Austrittsdatum wird die Person automatisch gelöscht.
   - Dafür ist ein Deaktivierungsdatum nötig (neues Feld `DeaktiviertAm`).
   - Noch aufbewahrte Dienste der Person werden **anonymisiert**: Kürzel „Ehemalig-<Nr.>“, Name und Bemerkung leer. Die Dienste bleiben erhalten, damit die Pläne innerhalb der Aufbewahrungsfrist vollständig bleiben.
   - Ihre eigenen Abwesenheiten, Feiertagszuteilungen und Monatssalden werden gelöscht.
3. **Plandaten:** Dienste, Planversionen, Abwesenheiten, Änderungsprotokoll, Feiertagszuteilungen und Monatssalden werden **rückwirkend 2 Kalenderjahre** aufbewahrt und danach automatisch gelöscht. Geprüft wird beim Programmstart; vor jeder Löschung wird eine Sicherung angelegt.
4. **Konflikt-Auflösung:**
   - **Saldo ohne Rücksetzung (§26.3):** Vor dem Löschen alter Monate wird der kumulierte Stand (Soll, Dienste) je Person als **Saldo-Übertrag** festgeschrieben. Die Salden ändern sich durch die Löschung nicht.
   - **Feiertagshistorie (§28):** Der Rückblick wird von 3 auf **2 Jahre** reduziert (Gewichte: laufendes Jahr und Vorjahr 1,0, vor 2 Jahren 0,75).
   - **Freigabe-Snapshots:** Sie werden mit den übrigen Plandaten nach 2 Jahren gelöscht; ihr Saldo bleibt über den Übertrag erhalten.
