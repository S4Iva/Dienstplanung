# Projekt-Kontext (lebendes Dokument)

> Kompakter Arbeitsstand für Agents. **Immer zuerst lesen, nach jedem Schritt aktualisieren** (siehe `agent.md` §2).
> Details nur bei Bedarf in `anforderungen.md` (§n) nachschlagen.

## Stand
- Phasen 1–9 umgesetzt, Version 1.2.0. Installer: `./build/installer.sh` → `artifacts/installer/Dienstplan-Setup-1.2.0.exe` (Inno Setup 6.7.3 per winget im Benutzerprofil). Offene UI-Abnahme: manuelle Fachabnahme, Code-Signing.
- §26 Dienstsaldo umgesetzt (Domain, Planning, Application, DB-Migration `Dienstsaldo`, WPF-Seite, Excel-Blatt), relativ nach Sainte-Laguë.
- §27 Freitag-Sonntag-Kopplung (weich) umgesetzt; Jahrestest 40 Pers.: 96/96 Freitage gekoppelt.
- §28 Feiertagsverteilung zu Jahresbeginn (Tabelle `FeiertagsZuteilung`, Migration `Feiertagsverteilung`), §29 Kalender Monat/Quartal/Halbjahr/Jahr.
- Abwesenheitsarten: Urlaub, FZA, Fortbildung, Ausfall, Elternzeit (sperrend, sollmindernd), Frei-/Dienstwunsch. Sabbatical entfernt (Migration → Urlaub).
- Feiertage manuell über Kalender zuteilbar (`FeiertagDialog`). App-Icon (`build/icon.py` → `Resources/Dienstplan.ico`).
- Feiertage-Seite: Übersicht aller Feiertage mit Status + „Besetzen …“; BW-Feiertage automatisch (`FeiertagsKalender`, Osterformel).
- §30 weiche Regel „keine 3 Dienste im 2-Tage-Takt“ (`Rules/DreiInFolge.cs`); Jahrestest: 0 Dreierfolgen, Kopplung 96/96.
- Build: Solution fehlerfrei (TreatWarningsAsErrors) · Tests: **157/157 grün** (`dotnet test`)
- UI-Smoke-Test unter Windows (WSL-Interop, UI-Automation): alle 10 Seiten laden Daten, kein Fehlerlog
- Migrationstest: Dienstjahre werden in Erfahrungs-Häkchen migriert und alte Spalten entfernt.

## Regeln-Kurzfassung
**Hart (nie automatisch verletzen):**
1. Qualifikation, Person aktiv – §3
2. Urlaub, Ausfall sperren – §5
3. Max. 1 Dienst pro Person und Tag – §7
4. Mind. 1 freier Kalendertag zwischen zwei Diensten (auch über Monatsgrenzen) – §9
5. Jede unerfahrene Person (< 2 Jahre im *jeweiligen* Fachbereich) braucht am selben Tag eine im anderen Dienst erfahrene Person; sonst OFFEN – §4
6. WE-Dienst (Fr/Sa/So) ⇒ folgendes WE komplett frei, symmetrisch geprüft, monats-/jahresübergreifend; manuell nur mit gesonderter Bestätigung + Protokoll – §10.3

7. Beschäftigungszeitraum (Eintritt/Austritt), Sabbatical/Elternzeit sperren – §26

**Weich – Kandidatenreihenfolge (`KandidatenVergleicher`):** Frei-Wunsch vermeiden > keine Dreierfolge im 2-Tage-Takt (§30) > unter Monatsmaximum > Sonntag-Kopplung > Solldienste je zur Hälfte Gyn/Geburtshilfe (nur bei beiden Qualifikationen, bis zum Maximum; danach typunabhängig) > Dienstwunsch > Freitag mit möglichem Block > WE-Kontingent > Stufe relativer Saldo (0,5 VZ-Dienste) > WE-Punkte Monat > WE-Punkte Jahr/Pensum > Anzahl WE > Feiertage Jahr > Sainte-Laguë `(D+0,5)/S` > Zufall.
Überbesetzung (alle am Max.): Kopplung > Sainte-Laguë > Zufall – §26.4 (ersetzt §8.2 Nr. 5). Paarbildung am Sonntag maximiert erhaltene Kopplungen (`WaehlePaar`).

**Saldo (§26):** Grundsoll `4×Pensum/100×verf/Tage` → Max. = floor. Saldo-Soll = `2×Tage × Pensum×verf / Σ(Pensum×verf)`. Saldo = Dienste − Soll, kumuliert ohne Jahresrücksetzung; Freigabe schreibt `MonatsSaldo` fest. Vortrag = `SaldoStand(Soll, Dienste)` (kumuliert, für Sainte-Laguë nötig). Relativer Saldo = Saldo ÷ Pensumfaktor.

**Kennzahlen:** · WE-Punkte Fr 0,5/Sa 1/So 0,5 · Kontingent fix 3 Punkte · Feiertag auf WE zählt in beiden Kategorien, Gesamt einfach.

## Architektur
```
Domain ← Planning ← Application ← Infrastructure ← WPF
Tests → Domain, Planning, Application, Infrastructure
```
- Planning arbeitet nur auf `PlanungsKontext` (In-Memory: Personen, Abwesenheiten, Feiertage, Belegung aller Monate).
- Application lädt Kontext über `KontextLader` (Jahr ± 14 Tage), Repositories nutzen `IDbContextFactory` (kurzlebige Contexts).
- Regenerieren: neue `PlanVersion`, alte → `Archiviert` (Historie bleibt, Abfragen filtern Archiviertes).
- WPF: Seiten-VMs erben `SeitenViewModel` (Laden/Busy/Fehler), Views via DataTemplates (`Resources/Vorlagen.xaml`), Dialoge über `IDialogService`.

## Dateiindex
| Datei | Zweck |
|---|---|
| `Planning/Planner/MonatsPlaner.cs` | Tagesweise Paarbildung Gyn/GH, OFFEN-Gründe, Hinweise |
| `Planning/Planner/PlanungsKontext.cs` | Belegung + Abfragen, `Klonen()` für Probeänderungen |
| `Planning/Planner/KandidatenSuche.cs` | Harte Filter + sortierte Kandidaten + Ausschlussstatistik |
| `Planning/Rules/HarteRegeln.cs`, `WeicheRegeln.cs` | Regelprüfungen → `RegelVerstoss(Code, Schwere, Meldung)` |
| `Planning/Fairness/KandidatenBewertung.cs` | Bewertung + Vergleicher (Priorisierung) |
| `Planning/Fairness/StatistikRechner.cs` | Jahresstatistik §18 |
| `Planning/Fairness/SaldoRechner.cs` | Verfügbare Tage, Grundsoll/Max., anteiliges Soll, Saldo, Sainte-Laguë, relativer Saldo, Vortrag aus Historie |
| `Planning/Fairness/KandidatenBewertung.cs` | Bewertung, `FreitagSonntag` (§27), `KandidatenVergleicher` |
| `Domain/Rules/SollRegel.cs` | Soll-Formeln (ohne Rundung) |
| `Application/Services/SaldoService.cs` | Vortrag, Übersicht §26.5, Festschreiben bei Freigabe |
| `Planning/Planner/FeiertagsVerteiler.cs` | §28 Jahresverteilung + `PruefeVorgaben` (Vorgaben gegen harte Regeln) |
| `Application/Services/FeiertagsVerteilungService.cs` | §28 Verteilen/Laden; Übernahme in `DienstplanService.GeneriereAsync` |
| `DienstplanService.KalenderAsync` + `WPF/Views/KalenderView.xaml` | §29 Kalender (Zellen inkl. führender Leerzellen) |
| `WPF/ViewModels/DienstsaldoViewModel.cs` | Seite „Dienstsaldo“ |
| `Planning/Replacement/AenderungsValidator.cs` | Manuelle Änderung: Hart/Folgewochenende/Weich |
| `Planning/Replacement/ErsatzFinder.cs` | Ersatz-, Tauschvorschläge, `PruefeTausch` |
| `Planning/Randomization/SeededRandomProvider.cs` | SplitMix64, versionsstabil |
| `Application/Services/DienstplanService.cs` | Generieren, Freigeben, Ändern, Ausfall, Tausch, Warnungen |
| `Application/Services/AuswertungService.cs` | Dashboard, Statistik, Protokoll, Export |
| `Infrastructure/Persistence/DienstplanDbContext.cs` | Tabellen, FKs, Indizes, Check-Constraint |
| `Infrastructure/Persistence/SqliteBackupService.cs` | Sichern/Wiederherstellen (Online-Backup-API) |
| `Infrastructure/Export/ClosedXmlExportService.cs` | Excel: Monat, Jahr, Personen-/WE-/Feiertagsstatistik |
| `WPF/ViewModels/DienstDialogViewModel.cs` | Änderungs-/Ausfall-Dialog mit Bestätigungen |
| `tests/.../Hilfen/PlanPruefer.cs` | Unabhängige Prüfung aller harten Regeln auf Plänen |
| `installer/Dienstplan.iss`, `build/release.ps1` | Installer (Inno Setup 6) und Release-Skript |

## Entscheidungen
| # | Entscheidung | Begründung |
|---|---|---|
| E1 | Kontext-Datei als primäre Agent-Quelle | Token sparen |
| E2 | ASCII-Bezeichner (`Kuerzel`, `ManuellGeaendert`) | Robustheit in Code/DB; UI-Texte mit Umlauten |
| E3 | EF Core/Extensions **10.0.16** gepinnt | Spezifikation .NET 10; NuGet bietet bereits 11.x |
| E4 | Monatsmaximum vor Dienstwunsch | §8.2 „bevorzuge Personen unter Maximum“ |
| E5 | Frei-Wunsch vor Monatsmaximum | §5 „nur übergehen, wenn keine andere Person“ – Überbesetzung ist Alternative |
| E6 | Folgewochenende symmetrisch (vorheriges **und** nächstes WE) | Bereits geplante Folgemonate dürfen nicht verletzt werden |
| E7 | Dienst manuell OFFEN setzen → nur Warnung, falls Partner unerfahren | Realer Ausfall darf nicht blockiert werden; Warnung wird protokolliert |
| E8 | Ausfall legt `Absence(Ausfall)` für den Tag an | Neuplanung setzt die Person nicht erneut ein |
| E9 | Tausch im selben Monat ohne Monatsmaximum-Warnung | Dienstanzahl ändert sich nicht |
| E10 | `OffenGrund` zusätzlich in `Duty` gespeichert | §14 „Grund nachvollziehbar bereitstellen“ |
| E11 | Neugenerierung behält manuell geänderte Dienste (abschaltbar) | Manuelle Arbeit nicht verlieren |
| E12 | Datenverzeichnis per `DIENSTPLAN_DATEN` überschreibbar | Portabler Betrieb, Tests ohne Echtdaten |
| E13 | Saldo-Soll anteilig an tatsächlichen Diensten, Maximum aus 4er-Grundsoll (abgerundet) | Nutzerentscheid: „alle ausgeglichen“; 4er-Soll allein driftet (Test mit 40 Pers.: Spannweite 2–26) |
| E14 | Saldo-Toleranz 0,5; Wünsche/Maximum/WE-Kontingent vor Saldo | Nutzerentscheid („erst alle ihre 4 Dienste, dann nach Saldo“) |
| E15 | Krankheit neutral als „Ausfall“; Sabbatical/Elternzeit neue Typen | DSGVO Art. 9 |
| E16 | Monatssaldo bei Freigabe festschreiben (`MonatsSaldo`) | Nachvollziehbarkeit bei Pensumwechsel |
| E17 | T32 gelockert: WE-Streuung im Monat ≤ 2,0 Punkte | Saldo führt vor WE-Belastung (§26.4) |
| E18 | Inaktive Personen haben Gewicht 0 | Werden nicht eingeplant, sollen kein Defizit aufbauen |
| E19 | Saldo relativ zum Pensum vergleichen, Sainte-Laguë `(D+0,5)/S` als Feinreihung und bei Überbesetzung | Nutzerentscheid Variante B; +0,5 dämpft Pendeln bei kleinem Pensum |
| E20 | Fairness-Kennzahl: Spannweite relativer Salden, Schwelle 1,5 | Transparenz für Leitung |
| E21 | Fr/So-Kopplung weich, Typwechsel erlaubt, Monatswechsel über Planung in Reihenfolge | Nutzerentscheid §27 |
| E22 | Fr/So-Kopplung ohne Warnung bei manuellen Änderungen/Ausfall | Nutzerentscheid: Ausfalltag einfach ersetzen |
| E23 | Feiertage vorab als Vorgaben (eigene Tabelle), bei Generierung erneut validiert | Verteilung über Jahre fair, spätere Abwesenheiten bleiben wirksam |
| E24 | Feiertagshistorie 3 Jahre, Gewichte 1,0/1,0/0,75/0,5, relativ zum Pensum, gleicher Feiertag wie Vorjahr nachrangig | „mit Betracht der letzten Jahre“ |
| E25 | Feiertagsvorgaben nicht als „manuell geändert“ markiert | Lila Markierung nur für echte manuelle Änderungen |
| E26 | FZA und Fortbildung sperrend + sollmindernd (wie Urlaub) | Person nicht verfügbar; keine Nachholpflicht (§26.5) |
| E27 | Sabbatical → Urlaub migriert statt gelöscht | Keine Datenverluste, Soll-Minderung bleibt gleich |
| E28 | Manuelle Feiertagszuteilung blockiert alle harten Regeln (inkl. Folgewochenende) | Ausnahmen nur über reguläre Dienständerung mit Bestätigung |
| E29 | Icon ohne rotes Kreuz (Petrol) | Rotkreuz-Emblem rechtlich geschützt |
| E30 | BW-Feiertage nur automatisch für Jahre ohne Einträge | Manuelle Löschungen/Anpassungen nicht überschreiben |
| E32 | PO-Entscheide zum UI-Prüfbericht → §31 (Generieren nur vor Monatsbeginn, Ausfall-Dialog bei Abwesenheit, Erfahrung als Häkchen, Name/Bemerkung, Ausblenden + Löschfristen 1 J. Person / 2 J. Plandaten) | 30.12.2026 |
| E33 | Löschfristen-Konflikte: Saldo-Übertrag vor Löschung, Personen mit Restdiensten anonymisieren, Feiertags-Rückblick 2 J. | Saldo ohne Rücksetzung + FK-Konsistenz + Datenminimierung |
| E34 | Solldienste (bis Monatsmaximum) je zur Hälfte Gyn/Geburtshilfe, weich, vor Dienstwunsch und Saldo; Dienste darüber typunabhängig | Nutzerentscheid 02.01.2027; Saldo-Spannweite kann um 1 Dienst einer Teilzeitkraft steigen |
| E35 | Pro Person und Quartal 1 Dienst über dem Monatsmaximum ohne Warnung/Überbesetzt-Markierung (Summe der Überschreitungen je Monat im Kalenderquartal); Kandidatenreihenfolge unverändert | Nutzerentscheid 02.01.2027; Bevorzugung freier Zusatzdienste verschlechterte Saldo-Fairness (Spannweite 4,0) |
| E31 | „Keine 3 Dienste in Folge“ = 2-Tage-Takt, weich, vor Monatsmaximum; Fr/So-Block prüft Dreierfolge mit | Nutzerentscheid 29.12.2026 |

## Offene Fragen (Annahmen umgesetzt, fachlich bestätigen)
- F1: Folgewochenende über Jahresgrenze – **umgesetzt: ja** (Test T30).
- F2: Ruhetag über Monatsgrenze – **umgesetzt: ja** (Integrationstest).
- F3: WE-Kontingent bei > 4 Diensten – **umgesetzt: bleibt 3 Punkte** (pensumunabhängig). Hinweis: Mit Ruhetag + Folgewochenende sind max. 3 Punkte/Monat ohnehin kaum überschreitbar.
- F4: Ausfall gilt nur für den Diensttag – mehrtägige Ausfälle bitte als Abwesenheit „Ausfall“ erfassen.
- F5: erledigt durch §26 (Saldo statt absoluter Jahresdienste).
- F6: Nicht freigegebene Monate werden live berechnet (aktuelles Pensum). Erst die Freigabe friert Werte ein – Monate sollten zeitnah freigegeben werden.
- F7: Wird der Folgemonat vor dem Vormonat geplant, kann die Fr/So-Kopplung am Monatswechsel nicht greifen (weich, nur Hinweis).
- F8: Optional später: Samstag/Sonntag/Feiertag im Saldo höher gewichten (Variante 4 aus der Diskussion).
- F9: Neue Mitarbeitende haben keine Feiertagshistorie und bekommen anfangs eher Feiertage – ggf. Historie auf Beschäftigungsjahre normieren.
- F10: Besonders begehrte Feiertage (z. B. Weihnachten/Silvester) aktuell gleich gewichtet – ggf. eigene Gewichte.

## Umgebung (Linux/WSL)
- .NET 10 SDK in `~/.dotnet`; vor `dotnet`: `export PATH=~/.dotnet:$PATH DOTNET_ROOT=~/.dotnet XDG_RUNTIME_DIR=/tmp/xdg-$USER` (Verzeichnis anlegen, sonst NuGet-Mutex-Fehler).
- WPF baut unter Linux via `EnableWindowsTargeting`; Start/Smoke-Test nur unter Windows (WSL-Interop möglich).
- `dotnet-ef` als lokales Tool (`dotnet-tools.json`).
- `global.json` verlangt SDK 10; `./start.sh` installiert es bei Bedarf, baut win-x64, kopiert nach `%LOCALAPPDATA%\Programs\Dienstplan` und startet die App unter Windows.

## Änderungsjournal
- 2026-12-29 – Projektdokumente angelegt
- 2026-12-29 – Phase 1: Domain + Planning + Tests 1–44 (Planungsebene), 71 Tests grün
- 2026-12-29 – Phase 2: Application-Services, EF Core/SQLite, Migration `InitialCreate`, Repositories, Transaktionen, Backup; Tests 39/41/43–45 integriert
- 2026-12-29 – Phase 3/4: WPF (8 Seiten, Dienst-/Ausfall-Dialog), Statistik, Excel-Export
- 2026-12-29 – Phase 5: Performance-Test (Jahr/40 Personen < 1 s), Fehlerlog, Release-Publish win-x64, Installer-Skript, UI-Smoke-Test; Fix Tausch-Warnung (E9). 88 Tests grün
- 2026-12-29 – §26 Dienstsaldo: anteiliges Soll, Saldo-Priorisierung, Eintritt/Austritt, Sabbatical/Elternzeit, Snapshot bei Freigabe, Seite + Excel; Migration `Dienstsaldo`; start.sh/global.json. 103 Tests grün
- 2026-12-29 – Relativer Saldo + Sainte-Laguë, Fairness-Kennzahl im Dashboard, §27 Freitag-Sonntag-Kopplung. 111 Tests grün
- 2026-12-29 – §28 Feiertagsverteilung zu Jahresbeginn, §29 Kalender (Monat/Quartal/Halbjahr/Jahr, Feiertage gelb). 123 Tests grün
- 2026-12-29 – Installer 1.1.0 gebaut und getestet (still installieren/starten/deinstallieren), `build/installer.sh`
- 2026-12-29 – FZA/Fortbildung, Sabbatical entfernt, manuelle Feiertagszuteilung im Kalender, App-Icon (EXE, Fenster, Setup). 125 Tests grün, Installer 1.1.0 neu gebaut
- 2026-12-29 – Feiertagsübersicht mit Status/Besetzen, Feiertage Baden-Württemberg. 134 Tests grün, Installer + Programmordner aktualisiert
- 2026-12-29 – §30 keine drei Dienste im 2-Tage-Takt (weich). 143 Tests grün, Installer + Programmordner aktualisiert
- 2026-12-30 – UI-Prüfbericht erstellt (docs/pruefbericht-ui.md, 40 Befunde)
- 2026-12-30 – PO-Entscheidungen zu F-UI-1…7 in Prüfbericht und `anforderungen.md` §31 übernommen; Umsetzung durch Folge-Agenten offen
- 2026-12-30 – UI-Fixes Teil 1 + §31 (Service): Erfahrung als Häkchen, Name/Bemerkung, DeaktiviertAm, Aufbewahrung/Löschung mit Saldo-Übertrag, Generieren nur vor Monatsbeginn, Konfliktmeldung bei Abwesenheit; neues Projekt `Dienstplan.Presentation` (ViewModels, net10.0); Migration `ErfahrungAufbewahrung`. 156 Tests grün. Offen: mehrere Views, Smoke-Test, Installer 1.2.0 (siehe Prüfbericht „Umsetzungsstand“)
- 2026-12-30 – UI-Fixes abgeschlossen: Abwesenheitenfilter, Feiertagsübersicht, Dienstsaldo-Hinweise, Jahresstatistik, Protokollfilter und Einstellungen; Migrationstest für `ErfahrungAufbewahrung`; Windows-Smoke-Test aller 10 Seiten; 157 Tests grün; Installer 1.2.0 erstellt
- 2026-12-30 – UI-035 abgeschlossen (vollständige verständliche Regelübersicht); Build 157/157 grün, Setup 1.2.0 in Projekt und Downloads, Programmordner aktualisiert
- 2026-12-30 – Anmeldung: Emilie/Admin (Initialpasswort 12345678), Planer-Rolle, Benutzerverwaltung in Einstellungen, PBKDF2-SHA256, Migration `Benutzer`. Build 161/161 Tests grün
- 2026-12-30 – Sichtbarer angemeldeter Benutzer und Abmelden-Button in der Sidebar; aktive Benutzername auch in Fehlerlog und Änderungsprotokoll
- 2026-12-30 – Loginfix: `ShutdownMode=OnExplicitShutdown`, Login-Fenster läuft vor dem Hauptfenster; Windows-Smoke-Test Emilie/12345678: Hauptfenster mit 10 Admin-Seiten, kein Fehlerlog
- 2026-12-30 – Gemeinsame Jahresauswahl auf 2024–2035 erweitert (Monatsplanung, Kalender, Feiertage, Statistik, Abwesenheitsfilter); Programmordner aktualisiert
