# Prüfbericht UI & Bedienbarkeit – 30.12.2026

## Umsetzungsstand 30.12.2026
- **Nachbesserung 30.12.2026 – Anmeldung:** Login beim Start, Rollenfilter, Benutzerverwaltung in Einstellungen, eigene/fremde Passwortänderung, Emilie/12345678 als Default-Admin. 161/161 Tests grün.
- **Nachbesserung 30.12.2026 – Abmeldung:** Der Hauptbildschirm zeigt „Angemeldet: <Name>“ und einen Abmelden-Button. Der technische Fehlerlog enthält den Benutzernamen, das Änderungsprotokoll ebenfalls.
- **Nachbesserung 30.12.2026 – Loginfix:** Das Programm bleibt nach erfolgreichem Emilie/12345678-Login geöffnet, da die Anwendung explizit statt beim Schließen des Login-Fensters beendet wird. Windows-Smoke-Test: Hauptfenster mit 10 Admin-Seiten, kein Fehlerlog.
- **Abschlussstand:** Die bisher offene Oberflächenanpassung der sechs Kernseiten ist umgesetzt. Migrationstest und Windows-Smoke-Test aller 10 Seiten abgeschlossen. Build und 157/157 Tests grün.
- **Offen:** Fachliche manuelle Abnahme, Code-Signing, gegebenenfalls UI-035 (Fehlende Regeltexte) gemäß Rest der Befundliste.
- **Nachbesserung 30.12.2026:** UI-035 behoben – Einstellungen nennen jetzt harte/weiche Regeln, Erfahrung, Ruhezeit, 2-Tage-Takt, Feiertage und Abwesenheiten. UI-036 ist als Erststart-Sicherung rückwirkend nicht angelegt worden.
- **Nachbesserung 30.12.2026:** Jahresauswahl für Monatsplanung, Kalender, Feiertage, Jahresstatistik und Abwesenheitsfilter auf 2024–2035 erweitert.
- **Behoben (Service + UI, Build fehlerfrei, 156/156 Tests grün):** UI-001, UI-002, UI-003, UI-007 (gemäß F-UI-1), UI-009, UI-014, UI-016, UI-022, UI-023, UI-024, UI-025 (Monatsplanung, Personen-/Abwesenheits-/Feiertags-Löschen), UI-026, UI-027, UI-029 (Häkchen statt Dienstjahre), UI-031, UI-034, UI-036.
- **Weitgehend umgesetzt, UI-Abnahme unter Windows offen:** UI-004/UI-015 (Texte, Bewertung, Mehrbedarf – Dienstsaldo-View noch alte Spalten), UI-005, UI-006, UI-008, UI-011, UI-012 (Teile), UI-013, UI-017/UI-019/UI-028/UI-037/UI-040 (nur ViewModel; zugehörige Views noch nicht angepasst), UI-018 (Service + Dialog), UI-020, UI-021, UI-032 (Teile), UI-033 (Teile), UI-038, UI-010/UI-030 (ViewModel, View-Filter offen).
- **§31:** 31.1 Nr. 1–4, 31.2 Nr. 1–2, 31.3 Nr. 1–4 im Service umgesetzt und getestet (Migration `ErfahrungAufbewahrung`, `AufbewahrungService`, `ProgrammStart`, Saldo-Übertrag, Feiertags-Rückblick 2 J.). „Ehemalige anzeigen“ nur in Personenverwaltung sichtbar; weitere Listen nur im ViewModel.
- **Alle übrigen: offen** (insb. Anpassung der Views Abwesenheiten, Feiertage, Dienstsaldo, Jahresstatistik, Protokoll, Einstellungen an die neuen ViewModels; UI-035; Windows-Smoke-Test; Migrationstest gegen Alt-DB; Installer 1.2.0).

## Zusammenfassung

**Gesamteindruck:** Die App ist fachlich stark: Die Regelprüfung im Dienstdialog ist vollständig und erklärt Verstöße im Klartext, Ersatz- und Tauschvorschläge sind gut, Freigabe und Überschreiben sind abgesichert, Backup/Restore und Excel-Export funktionieren, und während der gesamten Prüfung entstand kein Eintrag in `fehler.log`. Für eine Planerin ohne Vorkenntnisse ist die Oberfläche aber noch ein **Expertenwerkzeug**. Es gibt keine Einstiegsführung, Zulässigkeit wird erst durch Ausprobieren sichtbar, Fachbegriffe (Seed, Saldo, Sainte-Laguë, Überbesetzung, Vorgabe) werden nicht erklärt, und Rückmeldungen stehen meist nur in der kleinen Statuszeile. Ein echter Datenfehler ist kritisch: Eine Abwesenheit, die nachträglich in einem schon geplanten Monat erfasst wird, lässt die Person ohne jeden Hinweis im Plan stehen (UI-001). Dazu kommen stille Eingabefehler in der Personenverwaltung (UI-009) und Layoutprobleme bei Mindestgröße und im Kalender.

**Top-5 der wichtigsten Verbesserungen**
1. **UI-001**: Konflikte zwischen neuen Abwesenheiten oder Personenänderungen und bestehenden Plänen sofort melden und in der Monatsplanung markieren.
2. **UI-009**: Zahlenfelder in der Personenverwaltung validieren. Heute wird bei „abc“ still der alte Wert gespeichert.
3. **UI-007**: Neugenerierung freigegebener Monate mit bereits vergangenen Tagen verhindern oder auf zukünftige Tage beschränken.
4. **UI-003**: Im Dienstdialog die Zulässigkeit jeder Person direkt in der Auswahlliste zeigen (wie im Feiertagsdialog), statt Versuch und Irrtum.
5. **UI-002**: Einstiegsführung („Erste Schritte“) und Leerzustände. Kein Plan sollte ohne Personen generiert werden.

**Statistik (40 Befunde)**

| Schwere | Anzahl |
|---|---|
| Kritisch | 1 |
| Hoch | 8 |
| Mittel | 20 |
| Niedrig | 11 |

| Typ | Anzahl |
|---|---|
| Bug | 7 |
| Bedienbarkeit | 7 |
| Verständlichkeit | 7 |
| Übersicht | 7 |
| Feedback | 5 |
| Konsistenz | 4 |
| Barrierefreiheit | 3 |
| Performance | 0 |

**Build/Test:** `dotnet build Dienstplan.sln` ist fehlerfrei (0 Warnungen, 0 Fehler, TreatWarningsAsErrors). `dotnet test tests/Dienstplan.Tests` ergibt **143/143 grün** (18 s).

**Geprüfte Version:** 1.1.0, Release-Publish `artifacts/publish/win-x64` vom 29.12.2026 22:05. Er ist inhaltlich aktuell: Keine Quelldatei ist neuer als der Publish.

**Prüfumfang**
- **Per UI-Automation unter Windows** (PowerShell + `UIAutomationClient`, echte Mausklicks für Dialoge; App-Kopie und `DIENSTPLAN_DATEN` jeweils in eigenen Verzeichnissen unter `%TEMP%`; Bildschirm 1920×1080 bei 125 % Skalierung):
  - Erststart mit leerer DB: alle 10 Seiten, Aktionen ohne Plan, Generieren ohne Personen.
  - Personenformular mit Fehleingaben.
  - Demo-Datenbestand: 15 Personen inkl. Teilzeit, Eintritt/Austritt, Elternzeit, Urlaub, FZA, Fortbildung, Frei-/Dienstwunsch; Feiertagsverteilung 2027; Pläne 11/2026–02/2027, 11+12/2026 freigegeben.
  - Monatsnavigation und Generieren, Überschreiben eines freigegebenen Plans.
  - Dienst-ändern-Dialog mit 5 Personen, Ausfall-Dialog mit Ersatz- und Tauschliste.
  - Kalender in allen 4 Ansichten, Klick auf Normaltag und Feiertag, Feiertagsdialog (geplant/ungeplant), Feiertagsübersicht.
  - Abwesenheit im geplanten Monat, Bis vor Von, ungültiges Datum.
  - Dienstsaldo, Jahresstatistik, Protokoll.
  - Sichern, Wiederherstellen, Excel-Export.
  - Fenstergröße 1000×650 auf allen Seiten.
  - `fehler.log` nach jedem Szenario geprüft: stets leer.
- **Per Code-Review** (alle Views, ViewModels, Konverter, Styles, DialogService, App-Start sowie die aufgerufenen Services):
  - Tastaturbedienung, Bindings, Race Conditions, CanExecute.
  - Ursachen der beobachteten Effekte.
  - Nicht automatisierbare Punkte: Tooltips beim Hover, Kontraste.

## Persona-Durchläufe

Persona: „Neue Planerin, erster Arbeitstag, keine Einweisung“. Schritte = Klicks/Eingaben im günstigsten Fall, wenn man den Weg kennt.

| # | Aufgabe | Ergebnis (gelöst/mit Mühe/nicht gelöst) | Schritte | Hauptprobleme (Befund-IDs) |
|---|---|---|---|---|
| 1 | Erster Start mit leerer Datenbank | mit Mühe | – (keine Führung) | Das Dashboard zeigt eine leere Dezembertabelle und „Noch keine Daten“, aber keinen Hinweis „zuerst Personen anlegen“. „Plan generieren“ erzeugt ohne Personen 62× OFFEN (UI-002, UI-022, UI-036) |
| 2 | Personen anlegen (Teilzeit, Qualifikation, Dienstjahre, Eintritt) | mit Mühe | ca. 9 pro Person | Fehleingaben werden still verworfen (UI-009). Dienstjahre veralten (UI-029). Unklare Beschriftungen „Max./Monat (ohne Abw.)“ und „Startsaldo 0“ (UI-039). Kein Schutz für ungespeicherte Änderungen (UI-028) |
| 3 | Urlaub, FZA, Fortbildung, Frei-/Dienstwunsch erfassen | gelöst, aber gefährlich | ca. 6 pro Eintrag | Kein Konflikthinweis bei bereits geplantem Monat (UI-001). Person wird nach jedem Speichern zurückgesetzt, keine Filter (UI-010). Ungültiges Datum wird still verworfen (UI-030) |
| 4 | Feiertage prüfen, automatisch verteilen, manuell besetzen | mit Mühe | Verteilen 1–2, manuell 3–4 | „OFFEN“ meint hier „nicht zugeteilt“, zwei Tabellen, Standardjahr = Folgejahr (UI-019). Kandidatenlisten widersprüchlich (UI-018) |
| 5 | Nächsten Monat planen, OFFEN finden/beheben, freigeben | mit Mühe | Generieren 1; je OFFEN-Dienst 6–10 | Personenauswahl nach Versuch und Irrtum (UI-003). Kein Doppelklick (UI-021). Hinweisflut (UI-027). Freigabe ohne Prüfung (UI-024). Seed in der Hauptleiste (UI-026). Mindestgröße unbrauchbar (UI-008) |
| 6 | Kurzfristigen Ausfall eintragen, Ersatz/Tausch wählen | gelöst | 6 (Monat, Zeile, „Ausfall melden“, Vorschlag, Warnung bestätigen, Speichern) | Vorauswahl „OFFEN“ statt bestem Vorschlag (UI-016). Zeitraum-Rückmeldung nur in der Statuszeile (UI-011) |
| 7 | Fairness prüfen (Dienstsaldo, Dashboard, Jahresstatistik) | nicht gelöst (ohne Vorwissen) | – | Soll > Maximum, 4 Nachkommastellen, „Sainte-Laguë“ (UI-004). Fairness-Alarm bei Teilzeit (UI-015). „Je 100 % Pensum“ unerklärt (UI-037) |
| 8 | Excel-Export, Sicherung, Wiederherstellung | gelöst | Export 3, Sichern 1, Wiederherstellen 5–7 | Wiederherstellen nur über den Dateidialog mit vollständigen Pfaden (UI-017). Export eines leeren Monats ohne Plan möglich (UI-038) |
| 9 | Kalender: Ansichten, Feiertage erkennen, Feiertag anklicken | mit Mühe | Ansicht 1, Feiertag 1 | Quartal/Halbjahr zeigen nur einen Monat pro Zeile (UI-006). Normale Tage nicht bearbeitbar (UI-005). Jahresansicht unlesbar (UI-020). Vorgabe nur kursiv (UI-013) |

## Befunde

### UI-001 – Abwesenheit im bereits geplanten Monat führt zu stillem Verstoß gegen eine harte Regel
- **Schwere:** Kritisch · **Typ:** Bug · **Bereich:** Abwesenheiten / Monatsplanung
- **Fundstelle:**
  - `src/Dienstplan.Application/Services/AbwesenheitService.cs` (Zeile ~28–43, `SpeichernAsync` ohne Planprüfung)
  - `src/Dienstplan.Application/Services/PersonService.cs` (Zeile ~12, ~28: Speichern/Deaktivieren ohne Planprüfung)
  - `src/Dienstplan.Application/Services/AuswertungService.cs` (Zeile ~68: Planungswarnungen nur für den laufenden Monat)
  - `src/Dienstplan.WPF/Views/MonatsplanungView.xaml` (keine Konfliktanzeige)
- **Beobachtung:**
  - Per UI-Automation: Urlaub für WAG am 20.01.2027 gespeichert. WAG hat an diesem Tag laut Januarplan Gyn-Dienst.
  - Es erscheint nur „Abwesenheit gespeichert.“ in der Statuszeile.
  - Die Monatsplanung zeigt am 20.01.2027 weiter „WAG“ ohne Markierung.
  - Das Dashboard zeigt „Planungswarnungen (3)“, aber nur für Dezember. Der Konflikt im Januar ist nirgends sichtbar.
  - Dasselbe gilt laut Code für Deaktivieren, Austrittsdatum und Qualifikationsentzug: Bestehende Dienste bleiben unbemerkt bestehen.
- **Reproduktion:**
  1. Monat X planen und Person P an Tag T sehen.
  2. Abwesenheiten → Person P, Urlaub, Von/Bis = T → Speichern.
  3. Monatsplanung Monat X öffnen: P steht weiter an Tag T, ohne Warnung.
- **Erwartung:** Sofortiger Hinweis „P ist am T bereits eingeteilt – jetzt Ersatz suchen?“ und eine sichtbare Markierung im Plan.
- **Vorschlag:**
  - Nach `SpeichernAsync` (Abwesenheit) und nach Personenänderungen alle aktiven, nicht archivierten Dienste der Person im Zeitraum prüfen (`AenderungsValidator`).
  - Rückgabe als `ServiceErgebnis` mit Konfliktliste. Die UI zeigt einen Dialog mit „Ersatz suchen …“, der direkt den Ausfall-Dialog für den Dienst öffnet.
  - In der Monatsplanung jeden Dienst mit hartem Verstoß rot schraffieren und den Grund als Tooltip zeigen. Dafür `PlanungswarnungenAsync(jahr, monat)` für den angezeigten Monat nutzen und die Warnungen als eigene Karte anzeigen.
  - Das Dashboard prüft laufenden **und** nächsten Monat.
- **Akzeptanzkriterien:**
  - Beim Speichern einer sperrenden Abwesenheit mit Überschneidung zu einem geplanten Dienst erscheint ein Dialog mit Datum, Dienst und Person.
  - Die Monatsplanung markiert den Dienst sichtbar und mit Text („Konflikt: Urlaub“), nicht nur farblich.
  - Das Dashboard listet Konflikte des laufenden und des Folgemonats.
  - Ein neuer Integrationstest „Abwesenheit nach Planung → Konflikt gemeldet“ ist grün.
- **Aufwand:** M

### UI-002 – Kein Einstieg für neue Nutzerinnen; Generieren ohne Personen erzeugt einen Plan aus lauter OFFEN-Diensten
- **Schwere:** Hoch · **Typ:** Verständlichkeit · **Bereich:** Dashboard
- **Fundstelle:**
  - `src/Dienstplan.WPF/Views/DashboardView.xaml` (Zeile ~25, nur „Für den aktuellen Monat existiert noch kein Plan.“)
  - `src/Dienstplan.WPF/ViewModels/MonatsplanungViewModel.cs` (Zeile ~71–100)
  - `src/Dienstplan.Planning/Planner/KandidatenSuche.cs` (Zeile ~14)
- **Beobachtung:**
  - Erststart (UI-Automation, leere DB): Das Dashboard zeigt eine leere Dezember-Tabelle mit 31 Zeilen, „Noch keine Daten.“ und „Offene Dienste (0)“.
  - Nirgends steht, dass zuerst Personen anzulegen sind.
  - Ein Klick auf „Plan generieren“ in der Monatsplanung erzeugt kommentarlos einen Plan mit „offene Dienste: 62“ und 62 gleichlautenden Hinweisen „Keine zulässige Person verfügbar (Keine aktive Person vorhanden.).“.
- **Reproduktion:**
  1. Leeres `DIENSTPLAN_DATEN`-Verzeichnis, App starten.
  2. Monatsplanung → „Plan generieren“.
- **Erwartung:** Eine „Erste Schritte“-Checkliste. Das Generieren ohne aktive Personen wird blockiert und begründet.
- **Vorschlag:**
  - Auf dem Dashboard eine Karte „Erste Schritte“, solange eine der Bedingungen gilt: keine Personen, keine Feiertage im Planungsjahr, kein Plan für den nächsten Monat.
  - Checkliste mit Links: „1. Personen anlegen → 2. Abwesenheiten/Wünsche erfassen → 3. Feiertage verteilen → 4. Nächsten Monat planen → 5. Freigeben“.
  - `Generieren` prüft vorab „mindestens je eine aktive Person mit Gyn- und Geburtshilfe-Qualifikation“. Sonst erscheint der Dialog „Bitte zuerst Personen anlegen“ mit der Schaltfläche „Zur Personenverwaltung“.
  - Leere Tabellen erhalten einen Leerzustandstext statt 31 leerer Zeilen.
- **Akzeptanzkriterien:**
  - Bei leerer DB zeigt das Dashboard die Checkliste mit klickbaren Schritten.
  - Generieren ohne aktive Personen legt keine `PlanVersion` an und zeigt eine verständliche Meldung.
  - Die Checkliste verschwindet, sobald alle Schritte erfüllt sind.
- **Aufwand:** M

### UI-003 – Dienst-ändern-Dialog: Zulässigkeit der Personen erst nach Auswahl sichtbar (Versuch und Irrtum)
- **Schwere:** Hoch · **Typ:** Bedienbarkeit · **Bereich:** Dienstdialog
- **Fundstelle:**
  - `src/Dienstplan.WPF/Views/DienstDialog.xaml` (Zeile ~42–43)
  - `src/Dienstplan.WPF/ViewModels/DienstDialogViewModel.cs` (Zeile ~75–78, ~107–135)
- **Beobachtung:**
  - Die Liste „Neue Besetzung“ enthält alle aktiven, qualifizierten Personen gleichrangig und alphabetisch, im Test 15 Einträge.
  - Darunter sind Personen im Urlaub (MUE), in Elternzeit (KOC) und noch nicht eingetretene Personen (NEU). Erst nach Auswahl erscheint „Blockiert – harte Regel verletzt“.
  - Für den 09.01.2027 waren 4 von 5 getesteten Personen blockiert. Die Planerin muss die Personen nacheinander durchprobieren.
  - Der Feiertagsdialog löst dasselbe Problem bereits gut: „gesperrt: Grund“, ausgegraut, sortiert.
- **Reproduktion:**
  1. Monatsplanung Januar 2027, Zeile 09.01. wählen.
  2. Gyn „Ändern“.
  3. Liste öffnen: keine Kennzeichnung.
  4. MUE wählen → „MUE hat am 09.01.2027 Urlaub“.
- **Erwartung:** Zulässige Personen stehen oben, gesperrte sind ausgegraut und zeigen den Grund direkt in der Liste.
- **Vorschlag:**
  - Beim Laden je Person `PruefeAenderungAsync` (oder einen Batch-Service) ausführen.
  - Einträge als „KÜRZEL · zulässig“, „· 2 Warnungen“ oder „· gesperrt: Urlaub“ darstellen.
  - Sortierung: zulässig ohne Warnung → mit Warnungen → gesperrt (deaktiviert, wie `FeiertagDialog`).
  - Optional eine Suche im Kombifeld (`IsEditable` + `IsTextSearchEnabled`).
- **Akzeptanzkriterien:**
  - Beim Öffnen sind alle gesperrten Personen ausgegraut und zeigen ihren Grund.
  - Die erste auswählbare Person ist die am besten geeignete.
  - Mit der Tastatur ist eine zulässige Person in ≤ 2 Tastendrücken wählbar.
- **Aufwand:** M

### UI-004 – Dienstsaldo-Seite ohne Vorwissen nicht verständlich (Soll > Maximum, 4 Nachkommastellen, Fachjargon)
- **Schwere:** Hoch · **Typ:** Verständlichkeit · **Bereich:** Dienstsaldo
- **Fundstelle:**
  - `src/Dienstplan.WPF/Views/DienstsaldoView.xaml` (Zeile ~13–20 Erklärtext, ~30–47 mit 15 Spalten)
  - `src/Dienstplan.Application/DTOs/Dtos.cs` (Zeile ~107–110, `Berechnung`)
- **Beobachtung (UI-Automation, Dezember 2026):**
  - Jede Vollzeitperson hat „Soll 5,2009“ und „Maximum 4“. Bei RIC steht „Soll 4,5298 / Maximum 3 / Dienste 3 / Monatssaldo -1,5298“.
  - Ohne Vorwissen wirkt das widersprüchlich: Wie kann das Soll über dem Maximum liegen, und warum ist eine Person mit voll ausgeschöpftem Maximum „im Minus“?
  - Der Erklärtext besteht aus Formeln mit „Summe aller Gewichte“ und „Sainte-Laguë“.
  - 15 Spalten, Werte mit 4 Nachkommastellen, „Relativ (je 100 %)“ ohne Erklärung.
  - Die Seite startet auf dem laufenden Monat (Dezember), die Monatsplanung auf dem Folgemonat.
- **Reproduktion:** Dienstsaldo öffnen, beliebige Zeile wählen, Detailkarte „Berechnung …“ lesen.
- **Erwartung:** Eine klare Aussage je Person, z. B. „liegt 1,5 Dienste hinter dem fairen Anteil – wird bevorzugt eingeplant“.
- **Vorschlag:**
  - Standardansicht mit 6 Spalten: Kürzel, Pensum, Dienste, fairer Anteil (1 Nachkommastelle), Saldo gesamt (1 Nachkommastelle, farbig + Pfeil ▲▼), Bewertung in Worten („im Rückstand“, „ausgeglichen“, „im Vorsprung“).
  - Alle übrigen Spalten hinter „Details anzeigen“.
  - Spaltenköpfe mit Tooltips. Den Erklärtext in Alltagssprache umschreiben („Soll = fairer Anteil an allen Diensten dieses Monats … Das Maximum ist eine Belastungsgrenze …“).
  - „Sainte-Laguë“ nur im Tooltip erwähnen.
  - Den Hinweis auf Soll > Maximum ausdrücklich erklären („Es gibt mehr Dienste als Kapazität; Überbesetzung wird fair verteilt“).
- **Akzeptanzkriterien:**
  - Standardansicht ≤ 7 Spalten, Zahlen mit maximal 2 Nachkommastellen.
  - Jede Spalte hat einen Tooltip.
  - Der Text enthält kein „Sainte-Laguë“ außerhalb von Tooltips.
  - Eine Testperson kann ohne Erklärung sagen, wer als Nächstes bevorzugt wird.
- **Aufwand:** M

### UI-005 – Kalender: Klick auf einen normalen Tag ohne Funktion
- **Schwere:** Hoch · **Typ:** Bedienbarkeit · **Bereich:** Kalender
- **Fundstelle:**
  - `src/Dienstplan.WPF/ViewModels/KalenderViewModel.cs` (Zeile ~81–97)
  - `src/Dienstplan.WPF/Views/KalenderView.xaml` (Zeile ~80–83)
- **Beobachtung:** Ein Klick auf den 12.01.2027 (UI-Automation) zeigt nur unten in der Statuszeile: „12.01.2027 ist kein Feiertag. Dienste anderer Tage werden in der Monatsplanung geändert.“ Der Mauszeiger ist auf allen Zellen eine Hand (`Cursor="Hand"`), deshalb erwartet man eine Aktion.
- **Reproduktion:** Kalender → beliebigen Nicht-Feiertag anklicken.
- **Erwartung:** Klick auf einen geplanten Tag zeigt Gyn/GH mit „Ändern …“ und „Ausfall melden …“ (wie im Feiertagsdialog für geplante Tage). Klick auf einen ungeplanten Tag bietet „Monat planen“ an.
- **Vorschlag:**
  - `TagBearbeiten` für alle Tage öffnen. Für geplante Tage den bestehenden Geplant-Zweig des `FeiertagDialog` verallgemeinern (Titel = Datum, beide „Dienst ändern …“ + „Ausfall melden …“).
  - Für ungeplante Nicht-Feiertage den Sprung „Zur Monatsplanung (Monat X)“ anbieten.
  - Cursor `Hand` nur dort setzen, wo ein Klick eine Wirkung hat.
- **Akzeptanzkriterien:**
  - Klick auf einen geplanten Tag öffnet einen Dialog mit beiden Diensten und Änderungs-/Ausfall-Schaltflächen.
  - Nach dem Speichern aktualisiert sich der Kalender.
  - Kein Klick bleibt ohne sichtbare Reaktion im Inhaltsbereich.
- **Aufwand:** M

### UI-006 – Kalender: Quartals- und Halbjahresansicht zeigen bei Standardfenstergröße nur einen Monat pro Zeile
- **Schwere:** Hoch · **Typ:** Übersicht · **Bereich:** Kalender
- **Fundstelle:**
  - `src/Dienstplan.WPF/ViewModels/KalenderViewModel.cs` (Zeile ~43–45, Zellbreite 100/74 px)
  - `src/Dienstplan.WPF/Views/KalenderView.xaml` (Zeile ~45–49, `WrapPanel`)
- **Beobachtung (Standardfenster 1350×860):**
  - Quartal: Januar, Februar und März liegen untereinander (y = 175 / 673 / 1089), März ist ohne Scrollen nicht sichtbar.
  - Halbjahr: 6 Monate untereinander über ca. 2.300 px.
  - Jahr: nur 2 Monate pro Zeile.
  - Der Zweck „Überblick über einen Zeitraum“ wird verfehlt. Auch Klicks auf Feiertage im 3. Monat erfordern Scrollen.
- **Reproduktion:** Kalender → „Quartal“ bzw. „Halbjahr“, ohne die Fenstergröße zu ändern.
- **Erwartung:** Quartal = 3 Monate nebeneinander, Halbjahr = 2×3 oder 3×2, Jahr = 3×4 oder 4×3, ohne Scrollen bei 1350×860.
- **Vorschlag:**
  - Monatskarten in einem `UniformGrid` mit fester Spaltenzahl je Ansicht (Quartal 3, Halbjahr 3, Jahr 4) und `Viewbox` bzw. an `ActualWidth` gebundener Zellbreite.
  - Alternativ die Zellbreite aus der verfügbaren Breite berechnen: (Breite − Ränder) / (Spalten × 7).
- **Akzeptanzkriterien:**
  - Bei 1350×860 sind in Quartal 3 und in Halbjahr 6 Monate vollständig ohne Scrollen sichtbar.
  - Bei 1000×650 bleibt das Raster erhalten (ggf. kleinere Schrift).
- **Aufwand:** M

### UI-007 – Freigegebener Monat mit bereits vergangenen Tagen kann komplett neu generiert werden
- **Schwere:** Hoch · **Typ:** Feedback · **Bereich:** Monatsplanung
- **Fundstelle:**
  - `src/Dienstplan.WPF/ViewModels/MonatsplanungViewModel.cs` (Zeile ~84–95)
  - `src/Dienstplan.Application/Services/DienstplanService.cs` (Zeile ~86–149)
- **Beobachtung:**
  - Am 30.12.2026 wurde der freigegebene Dezember 2026 per UI neu generiert. Der Dialog sagt nur: „Der Plan für Dezember 2026 ist bereits freigegeben … Möchten Sie den freigegebenen Plan wirklich überschreiben?“
  - Nach „Ja“ wurden auch die vergangenen Tage 01.–29.12. neu verteilt (z. B. 01.12.: vorher ZIM/SCHMIDT-LANGNAME, danach ZIM/KOC).
  - Der Plan ist danach wieder „Entwurf“, der festgeschriebene Saldo ist aufgehoben („Festgeschrieben = False“).
  - Bereits geleistete Dienste werden damit im Ist-Bestand verändert. Die alte Version liegt nur archiviert vor und ist in der UI nicht einsehbar.
  - Die Schaltfläche „Plan generieren“ sieht bei freigegebenen Monaten gleich aus wie bei Entwürfen.
- **Reproduktion:**
  1. Laufenden, freigegebenen Monat in der Monatsplanung wählen.
  2. „Plan generieren“ → „Ja“.
  3. Vergangene Tage vergleichen.
- **Erwartung:** Vergangene Tage dürfen sich nicht ändern. Zumindest muss der Dialog deutlich warnen („Achtung: 29 bereits vergangene Tage werden neu verteilt“).
- **Vorschlag:**
  - Beim Neugenerieren alle Dienste vor `Heute` automatisch fixieren (wie `fixiert` für manuelle Änderungen) und nur ab heute neu planen. Der Bestätigungsdialog nennt die Anzahl der betroffenen zukünftigen Dienste.
  - Für freigegebene Monate die Schaltfläche in „Neu planen (ab heute) …“ umbenennen.
  - Fachliche Entscheidung siehe „Offene Fragen“ F-UI-1.
- **Akzeptanzkriterien:**
  - Neugenerieren eines Monats verändert keinen Dienst mit Datum < heute (neuer Test).
  - Der Dialog nennt Zeitraum und Anzahl der neu verteilten Dienste.
  - Protokolleintrag mit „ab TT.MM.“.
- **Aufwand:** M

### UI-008 – Monatsplanung bei Mindestfenstergröße (1000×650) unbrauchbar
- **Schwere:** Hoch · **Typ:** Übersicht · **Bereich:** Monatsplanung
- **Fundstelle:**
  - `src/Dienstplan.WPF/Views/MonatsplanungView.xaml` (Zeile ~31–35: rechte Spalte fix 330 px; Zeile ~44–65: Gyn/GH `Width="*"`, andere Spalten Auto; Zeile ~98: `ListBox Height="300"` in nicht scrollbarem `StackPanel`)
  - `src/Dienstplan.WPF/Views/MainWindow.xaml` (Zeile ~5, `MinWidth="1000" MinHeight="650"`)
- **Beobachtung (UI-Automation bei 1000×650):**
  - Die Spaltenköpfe „Gyn“ und „Geburtshilfe“ sind je **32 px** breit (Datum 79, Wochentag 98, WE-Punkte 95, Feiertag 135). Die wichtigsten Inhalte, die Kürzel, sind damit nicht lesbar.
  - Die Hinweisliste (y = 600, Höhe 375) ragt ca. 140 px über den Fensterrand. Ihr unterer Teil ist nicht erreichbar.
  - Die Werkzeugleiste bricht in zwei Zeilen um.
- **Reproduktion:** Fenster auf Mindestgröße verkleinern → Monatsplanung.
- **Erwartung:** Gyn/GH haben immer Vorrang. Nebeninformationen schrumpfen oder werden umgebrochen.
- **Vorschlag:**
  - Gyn/GH mit `MinWidth="110"`. Datum als „Fr 01.01.“ zusammenfassen (Wochentag-Spalte entfällt). WE-Punkte nur als schmale Spalte (`Width="50"`). Feiertag mit `TextTrimming`.
  - Rechte Spalte als `ScrollViewer` mit `MinWidth=260`, oder unter 1200 px Fensterbreite einklappbar.
  - Hinweisliste mit `MaxHeight` statt fester `Height` in einem `DockPanel`, damit sie die Resthöhe füllt.
- **Akzeptanzkriterien:**
  - Bei 1000×650 sind Gyn/GH ≥ 100 px breit und Kürzel bis 8 Zeichen vollständig lesbar.
  - Alle Schaltflächen und Hinweise sind ohne Abschneiden erreichbar.
  - Bei 1350×860 ändert sich das Layout nicht sichtbar zum Schlechteren.
- **Aufwand:** S

### UI-009 – Personenverwaltung: Nicht-numerische Eingaben werden still verworfen, der alte Wert wird gespeichert
- **Schwere:** Hoch · **Typ:** Bug · **Bereich:** Personenverwaltung
- **Fundstelle:**
  - `src/Dienstplan.WPF/Views/PersonenView.xaml` (Zeile ~44, ~52, ~54: `TextBox` an `int` gebunden ohne Fehleranzeige)
  - `src/Dienstplan.WPF/ViewModels/PersonenViewModel.cs` (Zeile ~76–90)
- **Beobachtung (UI-Automation):**
  - Kürzel „TST“, Pensum „abc“ → Speichern → „Person gespeichert.“. In der Tabelle steht **TST | 100 %**.
  - Dienstjahre Gyn „x“ wird ebenfalls ignoriert (bleibt 0). Ein leeres Pensumfeld behält den vorherigen Wert.
  - Die WPF-Konvertierung schlägt fehl, das ViewModel behält den alten Wert. Es gibt keine sichtbare Fehlermeldung, kein `Validation.ErrorTemplate`-Text und keinen Tooltip.
  - Die Planerin glaubt, 50 % eingegeben zu haben (z. B. Tippfehler „5o“), gespeichert wird 100 %. Das führt direkt zu einem falschen Soll, Maximum und Plan.
- **Reproduktion:**
  1. Personenverwaltung → Neu.
  2. Kürzel „TST“, Pensum „abc“.
  3. Speichern → Tabelle zeigt 100 %.
- **Erwartung:** Speichern wird verhindert und das Feld zeigt „Bitte eine ganze Zahl zwischen 1 und 100 eingeben“.
- **Vorschlag:**
  - Zahlenfelder als `string`-Eigenschaften im ViewModel mit `INotifyDataErrorInfo` (CommunityToolkit `ObservableValidator`, `[Range]`) oder `NumericUpDown`-ähnliches Control mit Eingabefilter.
  - `SpeichernCommand.CanExecute` = keine Validierungsfehler. Fehlertext unter dem Feld.
- **Akzeptanzkriterien:**
  - „abc“, „5o“, „“ oder „150“ in Pensum zeigen eine Fehlermeldung am Feld und deaktivieren Speichern.
  - Dienstjahre akzeptieren nur 0–60.
  - Es gibt keinen Weg mehr, einen anderen als den angezeigten Wert zu speichern.
- **Aufwand:** S

### UI-010 – Abwesenheiten: keine Filter, Person wird nach jedem Speichern zurückgesetzt
- **Schwere:** Mittel · **Typ:** Übersicht · **Bereich:** Abwesenheiten
- **Fundstelle:**
  - `src/Dienstplan.WPF/Views/AbwesenheitenView.xaml` (Zeile ~12–20)
  - `src/Dienstplan.WPF/ViewModels/AbwesenheitenViewModel.cs` (Zeile ~49–64, ~67–82)
  - `src/Dienstplan.Application/Services/AbwesenheitService.cs` (Zeile ~10–17)
- **Beobachtung:**
  - Alle Abwesenheiten aller Jahre stehen in einer Liste (absteigend nach „Von“), ohne Filter nach Person, Art, Jahr oder Monat und ohne Suche.
  - Nach „Speichern“ ruft das ViewModel `Neu()` auf: Person, Art und Datum werden zurückgesetzt. Drei Wünsche derselben Person erfordern dreimal die Personenauswahl.
  - Die Personenliste enthält auch deaktivierte und ausgetretene Personen.
- **Reproduktion:** Abwesenheiten → Person wählen → Speichern → Person ist wieder leer.
- **Erwartung:** Filterleiste (Person, Jahr/Monat, Art). Nach dem Speichern bleiben Person und Art erhalten, Von/Bis springen auf den Folgetag.
- **Vorschlag:**
  - Filterleiste über der Tabelle (`ComboBox` Person inkl. „alle“, Jahr, Art).
  - Nach dem Speichern nur `Id = 0` setzen und Person/Typ behalten.
  - Optional: Wünsche per Klick in einer Monatsansicht erfassen.
  - Inaktive Personen in der Auswahl ausblenden oder markieren.
- **Akzeptanzkriterien:**
  - Filter nach Person/Jahr reduziert die Liste sofort.
  - Nach dem Speichern bleibt die Person ausgewählt.
  - Inaktive Personen sind gekennzeichnet („(inaktiv)“).
- **Aufwand:** M

### UI-011 – Erfolgs- und Fehlermeldungen meist nur in der Statuszeile
- **Schwere:** Mittel · **Typ:** Feedback · **Bereich:** Allgemein
- **Fundstelle:**
  - `src/Dienstplan.WPF/Views/MainWindow.xaml` (Zeile ~58–64)
  - Alle ViewModels mit `StatusMeldung = r.Text`, z. B. `PersonenViewModel.cs` ~87, `AbwesenheitenViewModel.cs` ~79, `MonatsplanungViewModel.cs` ~98/108/118, `EinstellungenViewModel.cs` ~31/40
- **Beobachtung:**
  - Rückmeldungen wie „Person gespeichert.“, „Abwesenheit gespeichert.“, „Plan erstellt … Offene Dienste: 0“, „Plan freigegeben …“, „Exportiert: <Pfad>“ und „Sicherung erstellt“ erscheinen nur als grauer 13-px-Text am unteren Rand. Beim Seitenwechsel verschwinden sie, weil jede Seite ihre eigene `StatusMeldung` hat.
  - Fehler aus Services (z. B. Freigeben ohne Plan) landen ebenfalls nur dort (siehe UI-024).
  - Die Ladeanzeige ist ein kleiner Balken rechts unten (120 px). Während einer Generierung (gemessen ca. 3 s) wird die Seite nicht gesperrt.
- **Reproduktion:** Personenverwaltung → Person speichern → Meldung nur unten links.
- **Erwartung:** Gut sichtbare, kurzlebige Rückmeldung am Ort der Aktion, Fehler deutlich rot.
- **Vorschlag:**
  - Eine einheitliche „Toast“/InfoBar oberhalb des Seiteninhalts (grün = Erfolg, gelb = Warnung, rot = Fehler, 5 s oder bis zum Schließen).
  - Wichtige Ergebnisse (Plan erstellt mit OFFEN > 0, Export) mit Folgeaktion („Datei öffnen“, „Offene Dienste anzeigen“).
  - Während `IstBeschaeftigt` ein halbtransparentes Overlay mit Text („Plan wird erstellt …“).
- **Akzeptanzkriterien:**
  - Jede Speichern-, Generieren-, Freigeben-, Export- und Sichern-Aktion zeigt eine Rückmeldung im oberen Inhaltsbereich.
  - Service-Fehler sind rot.
  - Während laufender Aktionen sind die Schaltflächen der Seite deaktiviert.
- **Aufwand:** M

### UI-012 – Screenreader: Automation-Namen bestehen aus Record-Dumps, Eingabefelder sind unbenannt
- **Schwere:** Mittel · **Typ:** Barrierefreiheit · **Bereich:** Allgemein
- **Fundstelle:**
  - `MonatsplanungView.xaml` (Zeile ~10–12), `DienstsaldoView.xaml` (Zeile ~8–10), `KalenderView.xaml` (Zeile ~10), `AbwesenheitenView.xaml` (Zeile ~25–27), `FeiertagDialog.xaml` (Zeile ~19–29): `DisplayMemberPath` ohne `AutomationProperties.Name`
  - Template-Spalten in `MonatsplanungView.xaml`/`DashboardView.xaml`
  - `MainWindow.xaml` (Zeile ~49, Symbol-Glyphe als Text)
- **Beobachtung (UI-Automation-Baum):**
  - Monatsauswahl: „MonatsAuswahl { Nummer = 12, Name = Dezember }“.
  - Kalenderansicht: „AnsichtAuswahl { Ansicht = Monat, Name = Monat }“.
  - Feiertagskandidaten: „FeiertagsKandidatDto { PersonId = 14, … }“.
  - Dienstzellen: „Element: TagesZeile { Datum = 01.01.2027, IstWochenende = True, … }“.
  - Alle ComboBoxen und TextBoxen (Seed, Kürzel, Pensum, Datumsfelder) haben einen leeren Namen.
  - Die Navigation liefert pro Eintrag zusätzlich einen Text „?“ (Glyphe aus Segoe MDL2).
- **Reproduktion:** Narrator oder Inspect.exe → Monatsauswahl / Dienstzelle fokussieren.
- **Erwartung:** Sprechende Namen („Monat: Dezember“, „Gyn 01.01.2027: OFFEN“).
- **Vorschlag:**
  - `ToString()` in den Auswahl-Records überschreiben (`=> Name`/`Text`), wie bei `PersonAuswahl` schon umgesetzt.
  - `AutomationProperties.Name` bzw. `LabeledBy` für alle Eingaben.
  - Template-Zellen mit `AutomationProperties.Name="{Binding Gyn.Anzeige}"`.
  - Symbol-`TextBlock` mit `AutomationProperties.AccessibilityView="Raw"`.
- **Akzeptanzkriterien:**
  - Im UIA-Baum enthält kein Element-Name die Zeichenfolge „{ “ oder „Dto“.
  - Jede Eingabe hat einen nicht leeren Namen.
  - Navigationseinträge liefern nur den Seitentitel.
- **Aufwand:** S

### UI-013 – Farbe bzw. Kursivschrift als einziges Unterscheidungsmerkmal
- **Schwere:** Mittel · **Typ:** Barrierefreiheit · **Bereich:** Allgemein
- **Fundstelle:**
  - `src/Dienstplan.WPF/Converters/Konverter.cs` (Zeile ~52–62, `DienstZuHintergrund`)
  - `src/Dienstplan.WPF/Views/MonatsplanungView.xaml` (Zeile ~23–29, Legende)
  - `src/Dienstplan.WPF/Views/KalenderView.xaml` (Zeile ~94/105: Vorgabe nur kursiv)
- **Beobachtung:**
  - „Manuell geändert“ ist nur als hell-lila Hintergrund (#E2D5F3) erkennbar. Im Excel-Export gibt es dafür ein „*“, in der App nicht.
  - Wochenende (#DDEBF7) und Feiertag (#FFF2CC) sind sehr helle Pastelltöne und bei schlechten Monitoren oder Rot-Grün-Schwäche kaum unterscheidbar.
  - Im Kalender ist „Feiertagszuteilung (noch nicht geplant)“ nur an Kursivschrift erkennbar, in der Jahresansicht bei 9 pt praktisch nicht.
- **Reproduktion:** Dienst manuell ändern → Monatsplanung: nur ein leichter Farbton.
- **Erwartung:** Zusätzliche Text- oder Symbolkennzeichnung.
- **Vorschlag:**
  - Manuell geänderte Dienste mit Suffix „✎“ bzw. „*“ (wie im Excel-Export) plus Tooltip „manuell geändert am … (Grund)“.
  - Vorgaben im Kalender mit „(V)“ oder einem Symbol 📌.
  - Feiertagszeilen zusätzlich mit Namen in fetter Schrift (ist vorhanden) und einem Symbol in der Datumsspalte.
- **Akzeptanzkriterien:**
  - In Graustufen-Darstellung sind manuelle Änderungen und Vorgaben eindeutig erkennbar.
  - Die Legende enthält die Symbole.
- **Aufwand:** S

### UI-014 – Dashboard zeigt am Monatsende nur den ablaufenden Monat
- **Schwere:** Mittel · **Typ:** Übersicht · **Bereich:** Dashboard
- **Fundstelle:**
  - `src/Dienstplan.Application/Services/AuswertungService.cs` (Zeile ~40–68)
  - `src/Dienstplan.WPF/Views/DashboardView.xaml` (Zeile ~20–58)
- **Beobachtung:**
  - Am 30.12.2026 zeigt das Dashboard „Aktueller Monatsplan: Dezember 2026“ mit 29 vergangenen Tagen.
  - Der bereits geplante Januar ist nicht zu sehen. „Planungswarnungen“ beziehen sich nur auf Dezember.
  - Offene Dienste werden für zwei Monate ausgewertet, Warnungen nur für einen. Das ist inkonsistent.
- **Reproduktion:** Am Monatsende Dashboard öffnen.
- **Erwartung:** „Nächste 14 Tage“ bzw. „laufender + nächster Monat“. Warnungen für beide Monate.
- **Vorschlag:**
  - Die Tabelle „Aktueller Monatsplan“ durch „Die nächsten 14 Tage“ (ab heute, monatsübergreifend) ersetzen.
  - Warnungen für laufenden und nächsten Monat. Kopfzeile „Nächster Monat: geplant/Entwurf/freigegeben“ mit Link.
- **Akzeptanzkriterien:**
  - Am 30.12. zeigt das Dashboard 30.12.–12.01.
  - Warnungen des Januars sind sichtbar.
  - Der Status des Folgemonats ist auf einen Blick erkennbar.
- **Aufwand:** S

### UI-015 – Fairness-Kennzahl schlägt bei Teilzeit fast immer an und ist unerklärt
- **Schwere:** Mittel · **Typ:** Verständlichkeit · **Bereich:** Dashboard
- **Fundstelle:**
  - `src/Dienstplan.Application/DTOs/Dtos.cs` (Zeile ~87–96, `FairnessDto`, Schwelle 1,5)
  - `src/Dienstplan.Application/Services/AuswertungService.cs` (Zeile ~62–75)
- **Beobachtung:**
  - Nach nur 2 geplanten Monaten zeigt das Dashboard: „Relative Salden von -1,51 (RIC) bis +1,82 (KOC), Spannweite 3,33 Vollzeit-Dienste – über der Schwelle von 1,5.“ (orange).
  - Ursache: Der relative Saldo wird durch den Pensumfaktor geteilt. Ein einziger Mehrdienst bei 50 % ergibt +2,0. Ein Urlaub am Monatsende (RIC) ergibt −1,5, weil das Maximum (3) unter dem Soll (4,53) liegt.
  - Die Planerin sieht einen Fairness-Alarm, den sie weder versteht noch beheben kann. Es gibt keinen Link und keine Erklärung, was „Vollzeit-Dienste“ bedeutet.
- **Reproduktion:** Demo-Daten (2 Teilzeitkräfte à 50 %) → Dashboard.
- **Erwartung:** Ein Alarm nur bei echtem Handlungsbedarf, mit Erklärung und Link zum Dienstsaldo.
- **Vorschlag:**
  - Text in Alltagssprache („Größter Unterschied: KOC hat 1,8 Dienste mehr, RIC 1,5 weniger als ihr fairer Anteil“).
  - Link „Details“ → Dienstsaldo.
  - Fachliche Schwelle bzw. Normierung klären (siehe F-UI-2). Bis dahin den Hinweis „bei Teilzeit sind Schwankungen größer“ ergänzen.
- **Akzeptanzkriterien:**
  - Der Text enthält Personen, Richtung und einen Link.
  - Das Verhalten der Schwelle bei Teilzeit ist dokumentiert bzw. per PO-Entscheid angepasst.
- **Aufwand:** S

### UI-016 – Ausfall-Dialog: „OFFEN“ vorausgewählt, bester Vorschlag nicht übernommen
- **Schwere:** Mittel · **Typ:** Bedienbarkeit · **Bereich:** Dienstdialog (Ausfall)
- **Fundstelle:**
  - `src/Dienstplan.WPF/ViewModels/DienstDialogViewModel.cs` (Zeile ~80–88, ~179–186)
  - `src/Dienstplan.WPF/Views/DienstDialog.xaml` (Zeile ~11, ~22–38)
- **Beobachtung (UI-Automation, Ausfall KLE am 19.01.2027):**
  - Es gibt 6 Ersatzvorschläge (Rang 1: FIS) und 8 Tauschvorschläge. Die Auswahl „Neue Besetzung“ steht trotzdem auf „– OFFEN (keine Person) –“, und **Speichern ist sofort aktiv**.
  - Ein Klick auf die hervorgehobene Primärschaltfläche setzt den Dienst OFFEN.
  - Die ausgefallene Person (KLE) steht weiter in der Personenliste.
  - Die Spalte „Überbesetzung“ ist eine Checkbox ohne Erklärung, in allen 6 Zeilen angehakt.
  - „Ausgewählten Tausch durchführen …“ ist aktiv, ohne dass ein Tausch gewählt ist.
- **Reproduktion:** Monatsplanung → Zeile → „Ausfall melden“ → Speichern.
- **Erwartung:** Rang 1 ist vorausgewählt. „Dienst OFFEN lassen“ ist eine bewusste, getrennte Aktion.
- **Vorschlag:**
  - Wenn Vorschläge vorhanden sind, Rang 1 vorauswählen.
  - Primärschaltfläche „Ersatz FIS eintragen“ (dynamischer Text), separate Schaltfläche „Ohne Ersatz (OFFEN) speichern“.
  - Die ausgefallene Person aus der Liste entfernen.
  - „Überbesetzung“ als Text „über Monatsmaximum“ in der Warnspalte statt Checkbox.
  - Tausch-Schaltfläche erst bei Auswahl aktiv.
- **Akzeptanzkriterien:**
  - Beim Öffnen mit Vorschlägen ist Rang 1 gewählt.
  - OFFEN erfordert eine eigene Schaltfläche.
  - Die ausgefallene Person ist nicht wählbar.
  - Die Tausch-Schaltfläche ist ohne Auswahl deaktiviert.
- **Aufwand:** S

### UI-017 – Wiederherstellen nur über den Dateidialog; Sicherungen als lange Pfade
- **Schwere:** Mittel · **Typ:** Bedienbarkeit · **Bereich:** Einstellungen
- **Fundstelle:**
  - `src/Dienstplan.WPF/Views/EinstellungenView.xaml` (Zeile ~23–28)
  - `src/Dienstplan.WPF/ViewModels/EinstellungenViewModel.cs` (Zeile ~43–54)
- **Beobachtung:**
  - Die Liste „Vorhandene Sicherungen“ zeigt vollständige Pfade (z. B. `C:\Users\…\Sicherungen\dienstplan_20261230_111157_808.db`), ist aber nicht für die Wiederherstellung nutzbar.
  - „Wiederherstellen …“ öffnet einen Windows-Dateidialog, in dem dieselbe Datei erneut gesucht werden muss (UI-Automation: 5–7 Schritte).
  - Danach erscheint „Bitte die Ansichten neu laden.“ Wie das geht, sagt die App nicht. Die Monatsplanung zeigte nach der Wiederherstellung noch „Hinweise der letzten Planung (16)“ aus dem überschriebenen Stand.
- **Reproduktion:** Einstellungen → Wiederherstellen … → Datei suchen → Ja → OK.
- **Erwartung:** Sicherung in der Liste wählen → „Diese Sicherung wiederherstellen“. Danach aktualisiert sich alles automatisch.
- **Vorschlag:**
  - Liste als Tabelle (Datum/Uhrzeit, Art „automatisch / vor Wiederherstellung / manuell“, Größe).
  - Schaltfläche „Ausgewählte wiederherstellen“. „Andere Datei …“ bleibt als Zusatz.
  - Nach der Wiederherstellung alle Seiten-VMs zurücksetzen (z. B. Event `DatenGeaendert`, das `Hinweise` leert) und das Dashboard laden.
- **Akzeptanzkriterien:**
  - Wiederherstellen in ≤ 3 Klicks aus der Liste.
  - Danach zeigt keine Seite Daten oder Hinweise des alten Stands.
  - Der Text „Ansichten neu laden“ entfällt.
- **Aufwand:** M

### UI-018 – Feiertagsdialog: Kandidatenlisten reagieren nicht aufeinander, Feiertagszahlen widersprüchlich
- **Schwere:** Mittel · **Typ:** Bug · **Bereich:** Feiertagsdialog
- **Fundstelle:**
  - `src/Dienstplan.WPF/ViewModels/FeiertagDialogViewModel.cs` (Zeile ~33–50, ~52–60)
  - `src/Dienstplan.Application/Services/FeiertagsVerteilungService.cs` (Zeile ~61–80)
- **Beobachtung (Karfreitag 26.03.2027, UI-Automation):**
  - Im Geburtshilfe-Feld ist NEU „gesperrt: NEU hat am 26.03.2027 bereits den Gyn-Dienst“. Das hängt von der aktuellen Gyn-Zuteilung ab und wird nicht neu bewertet, wenn im Gyn-Feld eine andere Person gewählt wird.
  - Umgekehrt bleiben Personen wählbar, die nach der neuen Gyn-Wahl gesperrt wären. Das fällt erst beim Speichern auf.
  - Dieselbe Person hat in beiden Listen verschiedene Zahlen: NEU „1 FT dieses Jahr“ (Gyn-Liste) und „2 FT dieses Jahr“ (GH-Liste), BAU „1 FT“ und „0 FT“. Die eigene Zuteilung wird je Liste unterschiedlich gezählt.
- **Reproduktion:** Kalender → März 2027 → Karfreitag → beide Listen öffnen und vergleichen. Gyn ändern → GH-Liste unverändert.
- **Erwartung:** Konsistente Zahlen und Sperren, die sich nach der Auswahl im anderen Feld richten.
- **Vorschlag:**
  - Bei `OnGynAuswahlChanged`/`OnGeburtshilfeAuswahlChanged` die andere Liste neu laden (Service-Variante, die die Auswahl im anderen Dienst als hypothetische Belegung berücksichtigt).
  - Feiertagszahl immer „ohne diesen Feiertag“ zählen und die Spalte so benennen.
- **Akzeptanzkriterien:**
  - Eine Person hat in beiden Listen dieselbe FT-Zahl.
  - Eine Änderung im Gyn-Feld aktualisiert die Sperren im GH-Feld innerhalb von 1 s.
- **Aufwand:** M

### UI-019 – Feiertage-Seite: „OFFEN“ in anderer Bedeutung, doppelte Tabellen, abweichendes Standardjahr
- **Schwere:** Mittel · **Typ:** Konsistenz · **Bereich:** Feiertage
- **Fundstelle:**
  - `src/Dienstplan.WPF/Views/FeiertageView.xaml` (Zeile ~29–35, ~36–67, ~72–99)
  - `src/Dienstplan.Application/DTOs/Dtos.cs` (Zeile ~168–189)
  - `src/Dienstplan.WPF/ViewModels/FeiertageViewModel.cs` (Zeile ~66)
- **Beobachtung:**
  - Bei leerer DB zeigt die Übersicht für jeden Feiertag „OFFEN | OFFEN“ und „24 offen“. Gemeint ist „noch nicht zugeteilt“, nicht „unbesetzbar“ wie in der Monatsplanung.
  - Die Seite hat zwei Tabellen mit denselben Feiertagen: Übersicht oben, Stammdaten unten (mit anderem Datumsformat „Fr 01.01.2027“).
  - Das Jahr steht ab Oktober automatisch auf dem Folgejahr (2027), Kalender und Jahresstatistik stehen auf 2026.
  - Die Statusfarben „zugeteilt“ (gelb) und „Feiertag“ im Kalender sind identisch.
- **Reproduktion:** Leere DB → Feiertage.
- **Erwartung:** Eindeutige Begriffe, eine Tabelle, nachvollziehbares Jahr.
- **Vorschlag:**
  - Anzeige „– (nicht zugeteilt)“ statt „OFFEN“, solange der Monat nicht geplant ist.
  - Eine Tabelle mit Inline-Aktionen „Besetzen …“, „Bearbeiten“, „Löschen“ und einem Bereich „Feiertag hinzufügen“.
  - Jahresauswahl mit Hinweis „Planungsjahr“ oder seitenübergreifend gemerkt.
- **Akzeptanzkriterien:**
  - Das Wort „OFFEN“ kommt nur für geplante, unbesetzte Dienste vor.
  - Die Feiertage-Seite hat genau eine Tabelle.
  - Das Datumsformat ist einheitlich.
- **Aufwand:** M

### UI-020 – Kalender-Jahresansicht praktisch unlesbar
- **Schwere:** Mittel · **Typ:** Übersicht · **Bereich:** Kalender
- **Fundstelle:**
  - `src/Dienstplan.WPF/ViewModels/KalenderViewModel.cs` (Zeile ~43–46)
  - `src/Dienstplan.WPF/Views/KalenderView.xaml` (Zeile ~84–111)
- **Beobachtung:** Jahresansicht: Zellen 46×40 px, Schrift 9 pt, Feiertagsnamen ausgeblendet, Text „G:“/„GH:“ + Kürzel bei ca. 38 px Breite (UI-Automation: „G:“-Text 47 px physisch). Längere Kürzel (z. B. „SCHMIDT-LANGNAME“) werden zu „G:SC…“. Damit ist weder erkennbar, wer Dienst hat, noch welcher Feiertag es ist.
- **Reproduktion:** Kalender → „Jahr“.
- **Erwartung:** Die Jahresansicht als Heatmap bzw. Statusübersicht (geplant/offen/Feiertag), Details im Tooltip.
- **Vorschlag:**
  - In der Jahresansicht keine Kürzel, sondern nur Statusindikatoren (Punkt grün = besetzt, rot = offen, gelb = Feiertag) und Tooltips.
  - Klick auf einen Monatstitel wechselt in die Monatsansicht.
- **Akzeptanzkriterien:**
  - Die Jahresansicht zeigt keinen abgeschnittenen Text.
  - Offene Tage sind auf einen Blick zählbar.
  - Ein Klick auf den Monatstitel öffnet die Monatsansicht.
- **Aufwand:** S

### UI-021 – Monatsplanung: Bearbeiten nur über Zeilenauswahl und vier Schaltflächen, kein Doppelklick
- **Schwere:** Mittel · **Typ:** Bedienbarkeit · **Bereich:** Monatsplanung
- **Fundstelle:**
  - `src/Dienstplan.WPF/Views/MonatsplanungView.xaml` (Zeile ~37–67 ohne InputBindings, ~69–92)
  - `src/Dienstplan.WPF/ViewModels/MonatsplanungViewModel.cs` (Zeile ~121–152)
- **Beobachtung:**
  - Um einen Dienst zu ändern, wählt man die Zeile und klickt dann rechts unter der Überschrift „Gyn“ bzw. „Geburtshilfe“ auf „Ändern“ oder „Ausfall melden“. Es gibt 4 Schaltflächen mit doppelten Namen („Ändern“ 2×, „Ausfall melden“ 2×).
  - Doppelklick, Enter, Kontextmenü oder ein Klick auf die Zelle selbst tun nichts.
  - Ohne Auswahl erscheint ein Info-Dialog „Bitte zuerst einen Plan generieren und einen Tag auswählen“.
  - Die Feiertagsübersicht hat bereits einen Doppelklick (`FeiertageView.xaml` ~37–39), hier fehlt er. Das ist inkonsistent.
- **Reproduktion:** Monatsplanung → Doppelklick auf Zelle „Gyn“ → keine Reaktion.
- **Erwartung:** Doppelklick bzw. Enter auf eine Dienstzelle öffnet „Dienst ändern“. Ein Kontextmenü bietet „Ändern / Ausfall melden“.
- **Vorschlag:**
  - Die Zellen als Schaltfläche/Hyperlink gestalten oder `MouseBinding LeftDoubleClick` + `KeyBinding Enter` mit Spaltenerkennung.
  - Kontextmenü je Zelle.
  - Die Detailkarte rechts nennt die aktuelle Besetzung („Gyn: WAG“).
  - `AutomationProperties.Name` „Gyn ändern“ bzw. „Geburtshilfe ändern“ für die Schaltflächen.
- **Akzeptanzkriterien:**
  - Doppelklick auf die Gyn-Zelle öffnet den Gyn-Dialog.
  - Rechtsklick bietet beide Aktionen.
  - Mit der Tastatur: Zeile wählen + Enter öffnet den Dialog.
- **Aufwand:** S

### UI-022 – Monatsplanung: „Hinweise der letzten Planung“ zeigen Hinweise eines anderen Monats bzw. gehen verloren
- **Schwere:** Mittel · **Typ:** Bug · **Bereich:** Monatsplanung
- **Fundstelle:** `src/Dienstplan.WPF/ViewModels/MonatsplanungViewModel.cs` (Zeile ~41, ~51–55, ~97)
- **Beobachtung (UI-Automation):**
  - Nach dem Generieren von Dezember (16 Hinweise) und Wechsel auf Januar steht dort weiter „Hinweise der letzten Planung (16)“ mit Dezember-Einträgen. Das gilt auch nach Wiederherstellung einer Sicherung.
  - Nach einem Neustart zeigt ein generierter Monat „(0)“, obwohl beim Generieren 23 Hinweise entstanden. Sie stehen nur gekürzt im Protokoll (`Regelwarnungen`).
  - `Hinweise` wird nur in `Generieren` gefüllt, nie geleert.
- **Reproduktion:** Dezember generieren → ▶ auf Januar → Hinweisliste beachten.
- **Erwartung:** Die Hinweise gehören immer zum angezeigten Monat.
- **Vorschlag:**
  - In `LadenInternAsync` `Hinweise` für den angezeigten Monat aus `PlanungswarnungenAsync(Jahr, Monat)` füllen (aktueller Stand statt Generierungs-Snapshot).
  - Den Titel in „Hinweise zu <Monat>“ umbenennen.
- **Akzeptanzkriterien:**
  - Nach einem Monatswechsel enthält die Liste nur Datumsangaben des angezeigten Monats.
  - Nach einem Neustart sind die Hinweise wieder sichtbar.
- **Aufwand:** S

### UI-023 – Monatswechsel über die Jahresgrenze lädt doppelt (Wettlaufsituation)
- **Schwere:** Mittel · **Typ:** Bug · **Bereich:** Monatsplanung
- **Fundstelle:**
  - `src/Dienstplan.WPF/ViewModels/MonatsplanungViewModel.cs` (Zeile ~47–48, ~63–68)
  - analog `DienstsaldoViewModel.cs` (Zeile ~27–28)
- **Beobachtung:**
  - `Wechsle(±1)` setzt bei Jahreswechsel erst `Jahr` und dann `Monat`. Beide lösen `_ = LadenAsync()` aus.
  - Von Dezember 2026 mit ▶ wird zuerst **Dezember 2027** und dann Januar 2027 geladen, parallel und ohne Abbruch.
  - Schreibt die langsamere erste Anfrage zuletzt `Plan`/`Tage`, steht „Januar“ in der Auswahl, aber die Dezember-2027-Daten sind sichtbar.
  - Bei 5 Hin-und-her-Wechseln trat das nicht auf (lokale DB, schnelle Antworten). Ein Durchlauf lieferte beim Auslesen ein kurzzeitig leeres Grid. Der Effekt ist zeitabhängig.
  - Dasselbe passiert, wenn in Monatsplanung oder Dienstsaldo die Jahres-ComboBox geändert wird, während noch geladen wird.
- **Reproduktion:** Code-Review. Zum Nachweis eine künstliche Verzögerung in `LadeMonatAsync` für Dezember einbauen → ▶ von Dezember → Januar-Auswahl mit Dezember-Daten.
- **Erwartung:** Es wird genau einmal geladen, und angezeigt wird immer der gewählte Monat.
- **Vorschlag:**
  - Jahr und Monat atomar setzen (private Felder + einmal `LadenAsync`).
  - `LadenInternAsync` mit Versionszähler/`CancellationTokenSource`: Ergebnis nur übernehmen, wenn `(Jahr, Monat)` noch dem Anfragezustand entspricht.
- **Akzeptanzkriterien:**
  - Ein Wechsel Dezember → Januar erzeugt genau einen Service-Aufruf (Test mit Fake-Service).
  - Bei verzögerten Antworten wird nie ein anderer als der ausgewählte Monat angezeigt.
- **Aufwand:** S

### UI-024 – Freigeben ohne Plausibilitätsprüfung und mit irreführender Bestätigung
- **Schwere:** Mittel · **Typ:** Feedback · **Bereich:** Monatsplanung
- **Fundstelle:**
  - `src/Dienstplan.WPF/ViewModels/MonatsplanungViewModel.cs` (Zeile ~102–110)
  - `src/Dienstplan.Application/Services/DienstplanService.cs` (Zeile ~151–163)
- **Beobachtung:**
  - Leere DB, Januar ohne Plan → „Freigeben“ fragt „Plan Januar 2027 freigeben? …“. Nach „Ja“ erscheint nur in der Statuszeile „Für diesen Monat existiert noch kein Plan.“, ohne Fehlerdialog (`r.Erfolg` wird nicht ausgewertet).
  - Ein Plan mit offenen Diensten oder harten Regelverstößen (vgl. UI-001) wird ohne Hinweis freigegeben.
  - Nach der Freigabe sieht die Seite unverändert aus. Nur der Text „Status: Freigegeben“ in der Infozeile ändert sich, es gibt kein Badge und keine Sperre der Bearbeitung.
- **Reproduktion:** Monatsplanung ohne Plan → Freigeben → Ja.
- **Erwartung:** Ohne Plan ist „Freigeben“ deaktiviert. Mit OFFEN-Diensten oder Konflikten folgt ein Zusammenfassungsdialog („3 Dienste OFFEN, 1 Konflikt – trotzdem freigeben?“).
- **Vorschlag:**
  - `CanExecute = Plan?.Vorhanden == true && Plan.Status != Freigegeben`.
  - Vor der Freigabe `OffeneDienste` und `PlanungswarnungenAsync` auswerten und im Dialog auflisten.
  - Fehler aus `ServiceErgebnis` per `Dialog.Fehler` anzeigen.
  - Freigegebene Monate mit deutlichem Status-Badge (grün, „Freigegeben am …“).
- **Akzeptanzkriterien:**
  - Ohne Plan ist die Schaltfläche deaktiviert.
  - Bei OFFEN > 0 nennt der Dialog die Anzahl.
  - Ein gescheiterter Service-Aufruf erzeugt einen sichtbaren Fehlerdialog.
- **Aufwand:** S

### UI-025 – Aktionen ohne CanExecute: Schaltflächen aktiv, obwohl sinnlos
- **Schwere:** Mittel · **Typ:** Bedienbarkeit · **Bereich:** Monatsplanung
- **Fundstelle:**
  - `src/Dienstplan.WPF/ViewModels/MonatsplanungViewModel.cs` (Zeile ~112–152)
  - `PersonenViewModel.cs` (Zeile ~92–112)
  - `AbwesenheitenViewModel.cs` (Zeile ~84–91)
  - `FeiertageViewModel.cs` (Zeile ~132–139)
- **Beobachtung (UI-Automation, alle `IsEnabled=True`):**
  - „Ändern“/„Ausfall melden“ ohne Plan und ohne Auswahl erzeugen jeweils einen Info-Dialog.
  - „Excel-Export“ ohne Plan öffnet den Speichern-Dialog und exportiert einen leeren Monat.
  - „Deaktivieren“/„Löschen“ (Personen), „Löschen“ (Abwesenheiten/Feiertage) ohne Auswahl tun still nichts (`if (Id == 0) return;`).
- **Reproduktion:** Leere DB → Monatsplanung → „Ausfall melden“ → Info-Dialog.
- **Erwartung:** Nicht ausführbare Aktionen sind deaktiviert und erklären per Tooltip, warum.
- **Vorschlag:** `[RelayCommand(CanExecute=…)]` + `NotifyCanExecuteChangedFor` an `Plan`, `AusgewaehlterTag`, `Id`. Tooltip `ToolTipService.ShowOnDisabled="True"` mit Grund.
- **Akzeptanzkriterien:**
  - Ohne Plan sind Ändern, Ausfall, Freigeben und Export deaktiviert.
  - Ohne Auswahl sind Löschen und Deaktivieren deaktiviert.
  - Deaktivierte Schaltflächen haben einen Tooltip.
- **Aufwand:** S

### UI-026 – „Seed (optional)“ und „Manuelle Änderungen beibehalten“ prominent in der Hauptleiste
- **Schwere:** Mittel · **Typ:** Verständlichkeit · **Bereich:** Monatsplanung
- **Fundstelle:**
  - `src/Dienstplan.WPF/Views/MonatsplanungView.xaml` (Zeile ~14–17)
  - `FeiertageView.xaml` (Zeile ~21–23)
  - `MonatsplanungViewModel.cs` (Zeile ~45, `PlanInfo` mit „Seed: …“)
- **Beobachtung:**
  - Ein technisches Freitextfeld „Seed (optional):“ steht zwischen Monatsauswahl und „Plan generieren“. Den Begriff erklärt nur ein Tooltip.
  - Die Infozeile zeigt „Seed: 1715718532“. Auch der Excel-Ausdruck enthält „Seed: 1001“.
  - Eine Planerin wird sich fragen, ob sie dort etwas eintragen muss.
- **Reproduktion:** Monatsplanung öffnen.
- **Erwartung:** Technische Optionen sind versteckt.
- **Vorschlag:**
  - Seed und „Manuelle Änderungen beibehalten“ in einen Aufklapper „Erweiterte Optionen ▸“.
  - Die Infozeile zeigt „Version vom 30.12.2026 11:13“. Den Seed nur im Tooltip bzw. Protokoll nennen.
- **Akzeptanzkriterien:**
  - Die Standardansicht zeigt kein Wort „Seed“.
  - Die Reproduzierbarkeit bleibt über „Erweitert“ erreichbar.
- **Aufwand:** S

### UI-027 – Planungshinweise: Flut gleichartiger Meldungen und missverständliches „Überbesetzung“
- **Schwere:** Mittel · **Typ:** Verständlichkeit · **Bereich:** Monatsplanung
- **Fundstelle:**
  - `src/Dienstplan.Planning/Planner/MonatsPlaner.cs` (Zeile ~148, ~170)
  - `src/Dienstplan.WPF/Views/MonatsplanungView.xaml` (Zeile ~93–104)
- **Beobachtung:**
  - Generieren lieferte 13–23 Hinweise je Monat, fast alle „TT.MM.JJJJ Geburtshilfe: Überbesetzung – SCHMIDT-LANGNAME über Monatsmaximum.“.
  - Ohne Personen sind es 62 identische Zeilen.
  - „Überbesetzung“ klingt nach „zu viele Personen im Dienst“, gemeint ist „Person über ihrem Monatsmaximum“.
  - Die Liste ist nicht gruppiert, nicht anklickbar (kein Sprung zum Tag) und hat eine feste Höhe von 300 px.
- **Reproduktion:** Januar 2027 neu generieren → Hinweisliste.
- **Erwartung:** Eine Zusammenfassung je Person („SCHMIDT-LANGNAME: 2 Dienste über Maximum (23.12., 26.12.)“) und Klick → Tag markieren.
- **Vorschlag:**
  - Hinweise nach Art/Person gruppieren (Expander), Zähler je Gruppe.
  - Begriff „über Monatsmaximum eingeplant“ statt „Überbesetzung“ in UI-Texten.
  - Klick auf einen Hinweis wählt den Tag im Grid aus.
- **Akzeptanzkriterien:**
  - Höchstens eine Zeile je Person und Hinweisart.
  - Das Wort „Überbesetzung“ kommt in UI-Texten nicht mehr ohne Erklärung vor.
  - Klick auf einen Hinweis markiert den Tag.
- **Aufwand:** M

### UI-028 – Personenverwaltung: Änderungen gehen still verloren, Deaktivieren ohne Bestätigung
- **Schwere:** Mittel · **Typ:** Bedienbarkeit · **Bereich:** Personenverwaltung
- **Fundstelle:**
  - `src/Dienstplan.WPF/ViewModels/PersonenViewModel.cs` (Zeile ~42–56, ~92–100)
  - `src/Dienstplan.WPF/Views/PersonenView.xaml` (Zeile ~59–65)
- **Beobachtung:**
  - Wählt man nach dem Bearbeiten (ohne Speichern) eine andere Zeile, werden die Eingaben kommentarlos überschrieben.
  - „Deaktivieren“ wirkt sofort ohne Rückfrage. „Löschen“ fragt nach.
  - Checkbox „Aktiv“ und Schaltfläche „Deaktivieren“ tun dasselbe auf zwei Wegen.
  - Enter speichert nicht (kein `IsDefault`).
  - Nach dem Speichern wird das Formular geleert und die gerade bearbeitete Person ist nicht mehr markiert.
- **Reproduktion:** Person wählen → Pensum ändern → andere Person wählen → Änderung weg.
- **Erwartung:** Rückfrage „Änderungen an X verwerfen?“, Bestätigung vor dem Deaktivieren, Enter = Speichern.
- **Vorschlag:**
  - Dirty-Tracking im ViewModel. Beim Auswahlwechsel mit ungespeicherten Änderungen den Dialog „Speichern / Verwerfen / Abbrechen“ zeigen.
  - Deaktivieren mit Bestätigung und Hinweis auf betroffene künftige Dienste (vgl. UI-001).
  - „Deaktivieren“-Schaltfläche entfernen (die Checkbox genügt) oder die Checkbox schreibgeschützt machen.
  - Nach dem Speichern die gespeicherte Person ausgewählt lassen.
- **Akzeptanzkriterien:**
  - Kein Datenverlust beim Auswahlwechsel ohne Rückfrage.
  - Deaktivieren verlangt eine Bestätigung.
  - Enter im Formular speichert.
- **Aufwand:** S

### UI-029 – Dienstjahre sind statische Zahlen und veralten
- **Schwere:** Mittel · **Typ:** Verständlichkeit · **Bereich:** Personenverwaltung
- **Fundstelle:**
  - `src/Dienstplan.Domain/Entities/Person.cs` (Zeile ~12–13, ~33–35)
  - `src/Dienstplan.WPF/Views/PersonenView.xaml` (Zeile ~51–54)
- **Beobachtung:**
  - „Dienstjahre Gyn (ab 2 = erfahren)“ ist eine einmal eingegebene Zahl. Sie erhöht sich nie automatisch.
  - Eine heute mit „1“ erfasste Person bleibt in 3 Jahren „unerfahren“, sofern niemand nachpflegt. Das wirkt direkt auf eine harte Regel (§4) und damit auf OFFEN-Dienste.
  - Es fehlt außerdem der Bezugszeitpunkt (Stand wann?).
- **Reproduktion:** Code-Review. Person mit Dienstjahren 1 anlegen → ein Jahr später weiter unerfahren.
- **Erwartung:** Erfahrung wird aus einem Datum berechnet oder ist mit Stand-Datum versehen.
- **Vorschlag:**
  - PO-Entscheid (F-UI-3): Statt Jahren „Dienstbeginn Gyn/GH (Datum)“ speichern und die Erfahrung zum Diensttag berechnen.
  - Alternativ „Stand: <Datum>“ anzeigen und jährlich daran erinnern.
- **Akzeptanzkriterien:** Nach dem PO-Entscheid ist die Erfahrung zum jeweiligen Diensttag korrekt oder sichtbar als veraltet markiert.
- **Aufwand:** M

### UI-030 – Abwesenheiten: Ungültige Datumseingabe still verworfen, Formulartitel immer „Eintrag bearbeiten“
- **Schwere:** Niedrig · **Typ:** Feedback · **Bereich:** Abwesenheiten
- **Fundstelle:** `src/Dienstplan.WPF/Views/AbwesenheitenView.xaml` (Zeile ~23, ~28–31)
- **Beobachtung (UI-Automation):**
  - „31.02.2027“ im Von-Feld wird ohne Meldung auf den vorherigen Wert (10.02.2027) zurückgesetzt.
  - Das Formular heißt auch bei neuen Einträgen „Eintrag bearbeiten“.
  - Positiv: Bis vor Von wird mit „Das Enddatum darf nicht vor dem Startdatum liegen.“ abgefangen, und Von verschiebt Bis automatisch mit.
- **Reproduktion:** Abwesenheiten → Von „31.02.2027“ eintippen → Tab.
- **Erwartung:** Hinweis „Ungültiges Datum“. Titel „Neue Abwesenheit“ bzw. „Abwesenheit bearbeiten“.
- **Vorschlag:** `DatePicker.DateValidationError`-Handler (Behavior) mit Meldung am Feld. Dynamischer Titel wie in `PersonenViewModel.FormularTitel`.
- **Akzeptanzkriterien:**
  - Ein ungültiges Datum zeigt eine sichtbare Meldung.
  - Der Titel unterscheidet zwischen neu und bearbeiten.
- **Aufwand:** S

### UI-031 – Texte: Grammatik, doppelte Satzzeichen und uneinheitliche Zeiträume
- **Schwere:** Niedrig · **Typ:** Konsistenz · **Bereich:** Allgemein
- **Fundstelle:**
  - `src/Dienstplan.Planning/Rules/WeicheRegeln.cs` (Zeile ~25)
  - `src/Dienstplan.Planning/Planner/MonatsPlaner.cs` (Zeile ~148)
  - `src/Dienstplan.WPF/Views/DashboardView.xaml` (Zeile ~99–106)
- **Beobachtung:**
  - „NEU: Monatsmaximum (0) wird mit 1 Diensten überschritten.“
  - „Keine zulässige Person verfügbar (Keine aktive Person vorhanden.).“
  - Eintägige Einträge erscheinen als „BAU Dienstwunsch 16.01.–16.01.2027“.
  - Die Karte „Nächste Abwesenheiten“ listet auch Frei- und Dienstwünsche.
- **Reproduktion:** Dienstdialog mit NEU. Dashboard mit Demo-Daten.
- **Erwartung:** Korrekte Einzahl und Satzzeichen, „16.01.2027“ für einen Tag, „Abwesenheiten und Wünsche“.
- **Vorschlag:**
  - Pluralhilfe (`Dienst`/`Diensten`). Schlusspunkt im Ausschlusstext entfernen.
  - Bei Von == Bis nur ein Datum anzeigen. Kartentitel anpassen oder Wünsche separat zeigen.
- **Akzeptanzkriterien:** Die genannten Texte erscheinen in der korrigierten Form. Ein Unit-Test deckt die Einzahl „1 Dienst“ ab.
- **Aufwand:** S

### UI-032 – Gleiche Symbole und uneinheitliche Datumsformate
- **Schwere:** Niedrig · **Typ:** Konsistenz · **Bereich:** Allgemein
- **Fundstelle:**
  - `MonatsplanungViewModel.cs` (Zeile ~17) und `FeiertageViewModel.cs` (Zeile ~16): beide `"\uE787"`
  - `DashboardView.xaml` (Zeile ~34 „dd.MM.“, ~87 „ddd dd.MM.yyyy“)
  - `MonatsplanungView.xaml` (Zeile ~44 „dd.MM.yyyy“ + eigene Spalte „Wochentag“)
  - `FeiertageView.xaml` (Zeile ~51 vs. ~79)
- **Beobachtung:**
  - Monatsplanung und Feiertage haben in der Navigation dasselbe Kalendersymbol.
  - Das Datum erscheint in vier Formaten („01.12.“, „Di 01.12.2026“, „01.12.2026“ + „Dienstag“, „Fr 01.01.2027“).
  - Spaltenköpfe wechseln zwischen „Tag“ und „Wochentag“ sowie zwischen „GH“ und „Geburtshilfe“.
- **Reproduktion:** Navigation ansehen. Dashboard, Monatsplanung und Feiertage vergleichen.
- **Erwartung:** Eindeutige Symbole, ein Datumsformat für Tabellen.
- **Vorschlag:**
  - Feiertage mit eigenem Symbol (z. B. `\uE7C1`).
  - In Tabellen einheitlich „ddd dd.MM.yyyy“ in einer Spalte „Datum“.
  - „Geburtshilfe“ überall ausschreiben, außer in Kalenderzellen mit Legende.
- **Akzeptanzkriterien:**
  - Jedes Navigationssymbol ist eindeutig.
  - Alle Tabellen verwenden dasselbe Datumsformat.
- **Aufwand:** S

### UI-033 – Kontraste unter WCAG-AA
- **Schwere:** Niedrig · **Typ:** Barrierefreiheit · **Bereich:** Allgemein
- **Fundstelle:**
  - `src/Dienstplan.WPF/Views/PersonenView.xaml` (Zeile ~18, `#999` für inaktive Personen)
  - `MonatsplanungView.xaml` (Zeile ~73, ~89–90, `#777`)
  - `KalenderView.xaml` (Zeile ~55, `#999`; ~99/110, `#888`)
- **Beobachtung:**
  - #999 auf Weiß hat 2,8:1, #888 hat 3,5:1, #777 hat 4,5:1 (Grenzwert).
  - Weiße Schrift auf #2E75B6 (ausgewählte Navigation, Primärbuttons) hat ca. 4,9:1 (ok). Auf der hellen Wochenendfarbe #DDEBF7 hat #777 nur ca. 3,7:1.
- **Reproduktion:** Code-Review der Farbwerte, rechnerisch geprüft.
- **Erwartung:** Mindestens 4,5:1 für Text.
- **Vorschlag:** #999/#888 → #595959. Hinweistexte #666 oder dunkler. Inaktive Personen zusätzlich mit „(inaktiv)“ statt nur grau.
- **Akzeptanzkriterien:** Alle Textfarben haben auf ihrem Hintergrund ≥ 4,5:1.
- **Aufwand:** S

### UI-034 – Dienstdialog: Regelprüfung ohne Abbruch, veraltete Ergebnisse möglich
- **Schwere:** Niedrig · **Typ:** Bug · **Bereich:** Dienstdialog
- **Fundstelle:** `src/Dienstplan.WPF/ViewModels/DienstDialogViewModel.cs` (Zeile ~107–135)
- **Beobachtung:**
  - `OnAusgewaehltePersonChanged` startet `_ = PruefenAsync()` ohne Abbruch oder Versionsprüfung.
  - Beim schnellen Durchblättern der Personen (Pfeiltasten in der ComboBox) kann das Ergebnis einer früheren Person zuletzt eintreffen. Dann stehen Blockade und Warnungen der falschen Person im Dialog, und `Speichern` ist falsch freigegeben oder gesperrt.
  - Der Service prüft beim Speichern erneut, deshalb entsteht kein falscher Datenbestand. Irreführend ist es trotzdem.
  - Fehler in `PruefenAsync` werden nicht protokolliert (anders als in `LadenAsync`).
- **Reproduktion:** Code-Review. Mit künstlicher Verzögerung im Service reproduzierbar.
- **Erwartung:** Die angezeigte Prüfung gehört immer zur angezeigten Person.
- **Vorschlag:** `CancellationTokenSource` je Prüfung. Ergebnis nur übernehmen, wenn `AusgewaehltePerson` unverändert ist. `FehlerProtokoll.Schreibe` im catch.
- **Akzeptanzkriterien:** Unit-Test mit verzögertem Fake: Nach zwei schnellen Auswahlwechseln zeigt der Dialog die Prüfung der zweiten Person.
- **Aufwand:** S

### UI-035 – Einstellungen: Regeltext unvollständig bzw. veraltet
- **Schwere:** Niedrig · **Typ:** Konsistenz · **Bereich:** Einstellungen
- **Fundstelle:** `src/Dienstplan.WPF/Views/EinstellungenView.xaml` (Zeile ~29–43)
- **Beobachtung:**
  - „Planungsregeln (fest)“ nennt weder Freitag-Sonntag-Kopplung (§27), noch „keine 3 Dienste im 2-Tage-Takt“ (§30), Feiertagsverteilung (§28), Sperren durch FZA/Fortbildung/Elternzeit oder Eintritt/Austritt.
  - Den Hinweis „Kontingent 3 Punkte bei vier Diensten“ versteht man ohne Vorwissen nicht.
  - Harte und weiche Regeln werden nicht unterschieden.
- **Reproduktion:** Einstellungen öffnen.
- **Erwartung:** Vollständige, verständliche Regelübersicht, getrennt in „immer eingehalten“ und „wird möglichst eingehalten“.
- **Vorschlag:** Text aus `docs/projekt-kontext.md` „Regeln-Kurzfassung“ in Alltagssprache übernehmen. Die Seite „Hilfe & Regeln“ von der Navigation aus erreichbar machen.
- **Akzeptanzkriterien:** Alle harten Regeln 1–7 und die weichen Regeln aus der Kurzfassung sind gelistet und nach hart/weich getrennt.
- **Aufwand:** S

### UI-036 – Erststart legt eine Sicherung der leeren Datenbank an
- **Schwere:** Niedrig · **Typ:** Bug · **Bereich:** Einstellungen
- **Fundstelle:** `src/Dienstplan.WPF/App.xaml.cs` (Zeile ~46–47, ~62–76)
- **Beobachtung:** Nach dem ersten Start mit leerem Datenverzeichnis enthält „Vorhandene Sicherungen“ bereits `dienstplan_20261230_110637_345.db`. `InitialisiereAsync` legt die DB an, danach greift `File.Exists`. Das verwirrt („Was wurde gesichert?“) und belegt einen der 20 Plätze.
- **Reproduktion:** Leeres `DIENSTPLAN_DATEN` → Start → Einstellungen.
- **Erwartung:** Keine Sicherung bei neu angelegter DB.
- **Vorschlag:** `File.Exists` **vor** `InitialisiereAsync` auswerten und die Sicherung nur ausführen, wenn die DB vorher existierte.
- **Akzeptanzkriterien:** Der Erststart erzeugt keine Sicherung, der zweite Start genau eine.
- **Aufwand:** S

### UI-037 – Jahresstatistik: 24 Spalten, Kennzahlen ohne Erklärung
- **Schwere:** Niedrig · **Typ:** Übersicht · **Bereich:** Jahresstatistik
- **Fundstelle:** `src/Dienstplan.WPF/Views/JahresstatistikView.xaml` (Zeile ~14–40, ~43–54)
- **Beobachtung:**
  - Die Tabelle hat 24 Spalten (12 Monatsspalten), bei 1000 px Breite nur mit horizontalem Scrollen lesbar.
  - „Je 100 % Pensum“ (z. B. KLE 12,00 / RIC 8,00) und „WE-Punkte“ sind unerklärt.
  - Es gibt keine Hervorhebung von Ausreißern. Die Grafik-Balken haben keine Achsen- bzw. Durchschnittslinie.
- **Reproduktion:** Jahresstatistik 2026 mit Demo-Daten.
- **Erwartung:** Kompakte Standardansicht und Erklärungen.
- **Vorschlag:**
  - Monatsspalten in einen Aufklapper „Monate anzeigen“.
  - Tooltips für die Spaltenköpfe.
  - Ausreißer (> ±15 % vom Durchschnitt je 100 %) farbig + Symbol.
  - In der Grafik eine Durchschnittslinie.
- **Akzeptanzkriterien:**
  - Die Standardansicht hat ≤ 10 Spalten.
  - Jede Kennzahl hat einen Tooltip.
  - Ausreißer sind ohne Farbe erkennbar (Symbol).
- **Aufwand:** S

### UI-038 – Excel-Export ohne Plan bzw. von Entwürfen ohne Hinweis
- **Schwere:** Niedrig · **Typ:** Feedback · **Bereich:** Monatsplanung
- **Fundstelle:**
  - `src/Dienstplan.WPF/ViewModels/MonatsplanungViewModel.cs` (Zeile ~112–119)
  - `src/Dienstplan.Infrastructure/Export/ClosedXmlExportService.cs`
- **Beobachtung:**
  - Bei leerer DB öffnet „Excel-Export“ den Speichern-Dialog für einen Monat ohne Plan.
  - Mit Demo-Daten wurde der **Entwurf** Januar 2027 kommentarlos exportiert. Die Datei enthält „Status: Entwurf · Seed: 1001“. Ein Aushang eines nicht freigegebenen Plans ist leicht möglich.
  - Nach dem Export gibt es nur den Status „Exportiert: <Pfad>“, keine Möglichkeit zum Öffnen.
- **Reproduktion:** Monatsplanung (Entwurf) → Excel-Export.
- **Erwartung:** Ohne Plan deaktiviert. Bei einem Entwurf die Rückfrage „Plan ist nicht freigegeben – trotzdem exportieren?“. Danach „Datei öffnen“.
- **Vorschlag:** CanExecute (vgl. UI-025). Rückfrage bei `Status != Freigegeben`. Nach dem Export eine Info mit „Öffnen“/„Ordner anzeigen“. Seed nicht in den Ausdruck.
- **Akzeptanzkriterien:**
  - Ohne Plan kein Export.
  - Der Export eines Entwurfs verlangt eine Bestätigung.
  - Die exportierte Datei lässt sich aus der App öffnen.
- **Aufwand:** S

### UI-039 – Personenverwaltung: unklare Beschriftungen, Titel aktualisiert sich nicht
- **Schwere:** Niedrig · **Typ:** Verständlichkeit · **Bereich:** Personenverwaltung
- **Fundstelle:**
  - `src/Dienstplan.WPF/Views/PersonenView.xaml` (Zeile ~26, ~55)
  - `src/Dienstplan.WPF/ViewModels/PersonenViewModel.cs` (Zeile ~35–39)
- **Beobachtung:**
  - Spaltenkopf „Max./Monat (ohne Abw.)“ ist kryptisch.
  - „Eintrittsdatum (Soll ab diesem Tag, Startsaldo 0)“ setzt Saldo-Wissen voraus.
  - Der Formulartitel „Person bearbeiten: ABC“ ändert sich beim Tippen des Kürzels nicht (`OnKuerzelChanged` fehlt).
  - Es gibt kein Feld für einen Namen oder eine Bemerkung (nur Kürzel). Bei vielen Personen erschwert das die Zuordnung (Spezifikation §3 sieht keinen Namen vor, siehe F-UI-4).
  - Es gibt keine Suche in der Personentabelle.
- **Reproduktion:** Personenverwaltung öffnen.
- **Erwartung:** Klartext-Beschriftungen und Tooltips.
- **Vorschlag:**
  - „Max. Dienste/Monat“ mit Tooltip „bei voller Verfügbarkeit, Abwesenheiten senken den Wert“.
  - „Eintrittsdatum (leer = schon länger beschäftigt)“ mit Tooltip zum Saldo.
  - `OnKuerzelChanged` → `OnPropertyChanged(nameof(FormularTitel))`.
  - Suchfeld über der Tabelle.
- **Akzeptanzkriterien:**
  - Kein Spaltenkopf mit Abkürzungen ohne Tooltip.
  - Der Titel folgt der Kürzeleingabe.
  - Die Suche filtert die Tabelle.
- **Aufwand:** S

### UI-040 – Änderungsprotokoll: Suche unvollständig, keine Filter
- **Schwere:** Niedrig · **Typ:** Übersicht · **Bereich:** Änderungsprotokoll
- **Fundstelle:**
  - `src/Dienstplan.WPF/ViewModels/ProtokollViewModel.cs` (Zeile ~33–38)
  - `src/Dienstplan.WPF/Views/ProtokollView.xaml` (Zeile ~6–30)
- **Beobachtung:**
  - Die Suche durchsucht nicht „Bestätigte Ausnahmen“, obwohl die Spalte angezeigt wird.
  - Es gibt keine Filter nach Zeitraum, Aktion oder Monat des Dienstes.
  - Die Begründung steht in Tabelle und Detailkarte doppelt.
  - Bei „Plan generiert“ ist die Spalte „Dienst“ immer „–“. Der betroffene Monat steht nur im Freitext.
- **Reproduktion:** Protokoll → Suche nach „Folgewochenende“ findet bestätigte Ausnahmen nicht, wenn der Begriff nur dort steht.
- **Erwartung:** Vollständige Suche und Filter (Monat, Aktion).
- **Vorschlag:** Suchtext um `BestaetigteAusnahmen` erweitern. Filter-ComboBoxen „Aktion“ und „Monat“. Spalte „Monat“ für Planaktionen.
- **Akzeptanzkriterien:**
  - Die Suche findet Texte aus allen angezeigten Spalten.
  - Der Filter „Aktion = Tausch“ zeigt nur Tauschvorgänge.
- **Aufwand:** S

## Schnelle Gewinne (≤ 30 Min je Punkt)
UI-008 (Spaltenbreiten/MinWidth), UI-012 (`ToString()`-Overrides + AutomationNames), UI-014 (Warnungen auch für den Folgemonat), UI-021 (Doppelklick/Enter), UI-022 (Hinweise beim Laden neu befüllen), UI-024 (CanExecute + Fehlerdialog), UI-025, UI-026 (Expander), UI-030, UI-031, UI-032, UI-033, UI-036, UI-039, UI-040 (Suche erweitern).

## Entscheidungen des Product Owners (30.12.2026) – verbindlich
Die offenen Fragen sind beantwortet. Fachliche Festlegung in `anforderungen.md` §31.

- **F-UI-1 → UI-007:** Ein Monat (freigegeben oder nicht) darf **nur neu generiert werden, solange er noch nicht begonnen hat** (1. des Monats liegt in der Zukunft). Ab dem 1. sind nur noch manuelle Änderungen möglich (Dienständerung, Ausfall, Tausch). „Plan generieren“ ist dann deaktiviert und erklärt per Hinweis, warum. Freigegebene, noch nicht begonnene Monate brauchen weiterhin die ausdrückliche Bestätigung.
- **F-UI-2 → UI-015:** Die Schwelle 1,5 bleibt **unverändert**. Nur die Erklärung in der UI wird verbessert (Hinweis, dass Teilzeit stärker schwankt).
- **F-UI-3 → UI-029:** Statt Dienstjahren gibt es **je Fachbereich ein Häkchen „erfahren“** (`ErfahrenGyn`, `ErfahrenGeburtshilfe`, bool). Die Migration setzt aus vorhandenen Dienstjahren ≥ 2 → erfahren. Die Felder für Dienstjahre entfallen in UI, Export und Statistik. Die Erfahrungsregel (§4) prüft die Häkchen.
- **F-UI-4 → UI-039:** **Ja**: optionale Felder **Name** und **Bemerkung** an der Person, zweckgebunden für die Dienstplanung. Die UI weist darauf hin, keine Gesundheits- oder Privatdaten einzutragen.
- **F-UI-5 → UI-001:** Wird eine sperrende Abwesenheit (Urlaub, FZA, Fortbildung, Ausfall, Elternzeit) in einem Zeitraum gespeichert, in dem die Person bereits eingeplant ist, **öffnet sich automatisch der Ausfall-Dialog** für jeden betroffenen Dienst, nacheinander, mit Ersatz- und Tauschvorschlägen. Wird ein Dialog abgebrochen, bleibt der Dienst als Planungswarnung im Dashboard sichtbar.
- **F-UI-6 → UI-004:** **Gewollt (E13):** Fallen mehr Dienste an, als die Maxima abdecken, wird der Mehrbedarf **gleichmäßig und fair** verteilt, auch über das Soll hinaus. An der Logik ändert sich nichts. Die UI erklärt das verständlich, z. B. „Mehrbedarf: x Dienste über den Maxima, fair verteilt“, ohne Jargon.
- **F-UI-7 + Datenhaltung (neu):**
  - Deaktivierte oder ausgetretene Personen werden **in Listen und Auswahlfeldern ausgeblendet** (Schalter „Ehemalige anzeigen“).
  - **Ein Jahr** nach Deaktivierung bzw. Austritt wird die Person **automatisch gelöscht**.
  - Alle Plandaten (Dienste, Abwesenheiten, Protokoll, Feiertagszuteilungen, Monatssalden) werden **rückwirkend 2 Jahre** aufbewahrt und danach automatisch gelöscht.
  - Siehe §31.3 mit den Auflösungen der Konflikte (Saldo-Übertrag, Fremdschlüssel, Feiertagshistorie).

## Hinweise für den Folge-Agenten
- **Reihenfolge:**
  1. UI-001 und UI-009 (Datenkorrektheit).
  2. UI-007 gemäß PO-Entscheid F-UI-1 (siehe Entscheidungen).
  3. UI-022/UI-023/UI-024/UI-025 (kleine VM-Fixes, gemeinsam in `MonatsplanungViewModel`).
  4. UI-003 und UI-016 (Dienstdialog; UI-003 braucht einen Batch-Prüfservice, den UI-016 mitnutzen kann).
  5. UI-008, UI-006, UI-020, UI-005 (Layout Monatsplanung/Kalender).
  6. UI-002 und UI-011 (Onboarding und InfoBar, ein gemeinsames Muster für alle Seiten).
  7. Verständlichkeit (UI-004, UI-015, UI-026, UI-027, UI-035, UI-037, UI-039).
  8. Barrierefreiheit (UI-012, UI-013, UI-033).
  9. Rest.
- **Abhängigkeiten:**
  - UI-001 → UI-014 (Warnungen für zwei Monate) und UI-022 (Hinweise aus `PlanungswarnungenAsync`) teilen dieselbe Service-Methode.
  - UI-005 kann den in UI-018 überarbeiteten `FeiertagDialog` verallgemeinern.
  - UI-017 und UI-022 brauchen ein gemeinsames „Daten geändert“-Signal an alle Seiten-VMs.
- **Betroffene Tests:**
  - Neue Integrationstests für UI-001 (Konfliktmeldung), UI-007 (vergangene Tage unverändert), UI-036 (keine Erststart-Sicherung).
  - Für UI-031 sind keine bestehenden Tests betroffen (die Meldungstexte werden in `tests/` nicht verglichen), ein kurzer Texttest ist sinnvoll.
  - VM-Tests (UI-023, UI-034) benötigen Fakes für `DienstplanService` (ggf. Interface extrahieren).
- **Regeln aus `agent.md`:**
  - Planungslogik bleibt frei von WPF/EF.
  - Fachregeln nur mit Eintrag unter *Entscheidungen* ändern (UI-007, UI-015, UI-029 betreffen fachliche Entscheidungen).
  - Entscheidungen F-UI-1…7 sind in `anforderungen.md` §31 festgelegt – danach umsetzen; neue Befunde für §31.3 (Aufbewahrung/Löschung) mit Tests absichern.
  - Nach jeder Aufgabe `dotnet build` + `dotnet test`, Kontextdatei und Journal pflegen.
  - UI-Texte ausschließlich auf Deutsch.
- **Testumgebung:**
  - UI-Tests nur mit eigener App-Kopie und `DIENSTPLAN_DATEN` unter `%TEMP%`.
  - MessageBox-Inhalte sind per UIA nur über `AutomationElement.FromHandle(NativeWindowHandle)` lesbar. Dialoge erscheinen als Kinder des Hauptfensters.
  - Win32-Dateidialoge lassen sich per `SendKeys` (Alt+N, Pfad, Enter) bedienen.
