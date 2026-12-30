# Roadmap – Dienstplanungs-App

Status: `[ ]` offen · `[~]` in Arbeit · `[x]` erledigt · `[!]` blockiert (Grund in `docs/projekt-kontext.md` → Offene Fragen)

Regel: Eine Phase beginnt erst, wenn die vorherige abgeschlossen ist und **alle Tests grün** sind (§23).
Referenzen `§n` verweisen auf Abschnitte in [anforderungen.md](anforderungen.md).

**Aktuelle Phase:** 5 abgeschlossen – offen: Installer unter Windows kompilieren, fachliche Abnahme (offene Fragen F1–F5 im Kontext)

---

## Phase 1 – Planungslogik und Tests (§2–§13, §16, §22)

### 1.1 Grundgerüst
- [x] Solution `Dienstplan.sln` + Projekte gemäß §2 (Domain, Planning, Application, Infrastructure, WPF, Tests)
- [x] Projektreferenzen nach Clean Architecture (Planning → Domain; keine WPF/EF-Abhängigkeit in Domain/Planning)
- [x] `Directory.Build.props`: net10.0, Nullable, ImplicitUsings, TreatWarningsAsErrors
- [x] xUnit-Testprojekt lauffähig (`dotnet test`)

### 1.2 Domain (§3–§7, §20)
- [x] Enums: `Diensttyp` (Gyn, Geburtshilfe), `DienstStatus` (Besetzt, Offen), `AbwesenheitsTyp`, `PlanStatus`
- [x] Entitäten: Person, Absence, Holiday, PlanVersion, Duty, ChangeLog
- [x] Validierung Person: eindeutiges Kürzel, mind. eine Qualifikation
- [x] Erfahrung je Fachbereich (≥ 2 Jahre = erfahren)

### 1.3 Harte Regeln (§12)
- [x] Qualifikation
- [x] Urlaub / Ausfall sperren
- [x] Keine zwei Dienste am selben Tag
- [x] Ruhetag zwischen zwei Diensten (§9)
- [x] Erfahrungs-/Mentoringregel (§4)
- [x] Folgewochenende frei, auch monatsübergreifend (§10.3)

### 1.4 Weiche Regeln & Fairness (§8, §10, §11)
- [x] Monatsmaximum `floor(4 × Pensum/100)`
- [x] Überbesetzung: wenigste absolute Jahresdienste, dann Zufall
- [x] Wochenendpunkte (Fr 0,5 / Sa 1 / So 0,5)
- [x] Wochenendkontingent 3 Punkte bei 4 Diensten, pensumunabhängig
- [x] Wochenendfairness (Monat/Jahr/Anzahl WE)
- [x] Feiertagsfairness, Wochenendfeiertag doppelt gewertet, Dienst einfach gezählt
- [x] Frei-Wunsch respektieren / Dienstwunsch bevorzugen (§5)

### 1.5 Planer
- [x] `IRandomProvider` mit Seed, reproduzierbar (§13)
- [x] Monatsplaner: je Tag genau 2 Duties, OFFEN + Grund falls unbesetzbar (§14)
- [x] Berücksichtigung bestehender Planungen / Vormonat
- [x] Ersatzbewertung & Tauschvorschlag (§16)
- [x] Validator für manuelle Änderungen: hart blockieren, weich warnen (§15)

### 1.6 Tests (§22 – Tests 1–45)
- [x] Grundregeln (1–8)
- [x] Wünsche (9–11)
- [x] Monatsmaximum (12–16)
- [x] Erfahrung (17–20)
- [x] Wochenende (21–32)
- [x] Feiertage (33–36)
- [x] Manuelle Änderungen & Ersatz (37–41)
- [x] Reproduzierbarkeit (42–44; 45 → Phase 2)
- [x] **Alle Tests grün → Phasenbericht**

---

## Phase 2 – Datenbank (§17, §20)
- [x] SQLite + EF Core 10, DbContext, Konfigurationen
- [x] Fremdschlüssel, Indizes, eindeutiges Kürzel
- [x] Migrationen + Datenbankinitialisierung
- [x] Repositories (async)
- [x] Änderungsprotokoll persistieren
- [x] Transaktionen
- [x] Datensicherung (Backup/Restore)
- [x] Integrationstests inkl. Test 45
- [x] **Phasenbericht**

## Phase 3 – WPF-Oberfläche (§21)
- [x] MVVM-Basis, DI-Container, Navigation
- [x] Dashboard
- [x] Personenverwaltung
- [x] Abwesenheiten
- [x] Feiertage
- [x] Monatsplanung (Ansicht, Generieren, Neu generieren, Schutz freigegebener Pläne)
- [x] Regelwarnungen
- [x] **Phasenbericht**

## Phase 4 – Erweiterte Funktionen (§15–§19)
- [x] Manuelle Dienständerungen (Dialoge mit Regelprüfung)
- [x] Ersatzvorschläge
- [x] Tauschfunktion mit Bestätigung
- [x] Änderungsprotokoll-Ansicht
- [x] Jahresstatistik (Tabelle + Grafik)
- [x] Excel-Export (ClosedXML)
- [x] **Phasenbericht**

## Phase 5 – Qualitätssicherung (§23)
- [x] Integrationstests erweitern
- [x] Fehlerbehandlung / Logging
- [x] Datenbanksicherung prüfen
- [x] Performanceprüfung
- [x] Release-Build
- [x] Installierbare Windows-Anwendung – `Dienstplan-Setup-1.1.0.exe` (Inno Setup 6.7.3), Installation/Start/Deinstallation getestet
- [x] **Abschlussbericht** (siehe Phasenberichte unten)

---

## Phase 6 – Fairer Dienstsaldo (§26)
- [x] Soll/Maximum nach verfügbaren Tagen, anteiliges Saldo-Soll
- [x] Eintritt/Austritt, Sabbatical, Elternzeit
- [x] Saldo-Priorisierung inkl. Überbesetzung
- [x] Festschreiben bei Freigabe, Übertrag ohne Jahresrücksetzung
- [x] Seite „Dienstsaldo“, Excel-Blatt, Tests (103/103)

## Phase 7 – Relative Fairness und Wochenendkopplung (§26.4, §26.6, §27)
- [x] Relativer Saldo, Sainte-Laguë-Priorität
- [x] Fairness-Kennzahl im Dashboard
- [x] Freitag-Sonntag-Kopplung (weich, Typwechsel, Monatswechsel)
- [x] Tests (111/111)

## Phase 8 – Feiertagsverteilung und Kalender (§28, §29)
- [x] Feiertagsverteilung zu Jahresbeginn mit 3-Jahres-Historie
- [x] Übernahme als validierte Vorgaben in die Monatsplanung
- [x] Kalender Monat/Quartal/Halbjahr/Jahr, Feiertage gelb
- [x] Tests (123/123), Windows-Smoke-Test

## Phase 9 – UI-Prüfbefunde und Aufbewahrung (§31)
- [x] Kritische Datenkorrektheit: Eingabefelder validieren, Abwesenheitskonflikte mit Ausfall-Dialog
- [x] Erfahrung als Häkchen, Name/Bemerkung, DeaktiviertAm
- [x] Monatsgenerierung vor Monatsbeginn, Aufbewahrung/Löschfristen, Saldo-Übertrag
- [x] Neue Präsentationsprojektstruktur
- [x] Abwesenheits-, Feiertags-, Dienstsaldo-, Jahresstatistik-, Protokoll- und Einstellungsansicht angepasst
- [x] Migrationstest und Windows-Smoke-Test aller 10 Seiten
- [ ] Manuelle fachliche Abnahme, Code-Signing

## Phase 10 – Anmeldung und Benutzerrollen
- [x] Login-Fenster beim Programmstart
- [x] Standardkonto Emilie / Administrator
- [x] Dienstplan-Bearbeiter-Rolle mit eingeschränkter Navigation
- [x] Benutzer anlegen/bearbeiten/löschen, Rollen vergeben
- [x] Passwortänderung für eigene und fremde Benutzer
- [x] PBKDF2-SHA256 statt Klartext
- [x] Migration `Benutzer`, 161 Tests

## Phasenberichte (Kurzfassung)
| Phase | Ergebnis | Tests |
|---|---|---|
| 1 | Domain, harte/weiche Regeln, Planer, Zufall (SplitMix64), Ersatz/Tausch, Validator | 71/71 |
| 2 | EF Core 10 + SQLite, Migration, Repositories, Transaktionen, Protokoll, Backup/Restore | 86/86 |
| 3 | WPF/MVVM: Dashboard, Monatsplanung, Personen, Abwesenheiten, Feiertage, Warnungen | Build ok, UI-Smoke-Test ok |
| 4 | Dienst-/Ausfall-Dialog, Ersatz, Tausch, Statistik (Tabelle + Grafik), Excel-Export | Integrationstests ok |
| 5 | Performance (Jahr < 1 s), Fehlerprotokoll, Release-Publish win-x64, Installer-Skript | 88/88 |
| 6 | Dienstsaldo §26 (Soll, Saldo, Snapshot, Ansicht, Export) | 103/103 |
| 7 | Sainte-Laguë, Fairness-Kennzahl, Fr/So-Kopplung | 111/111 |
| 8 | Feiertagsverteilung, Kalenderansicht | 123/123 |

Bekannte Einschränkungen: UI nur automatisiert smoke-getestet, manuelle Abnahme unter Windows empfohlen; Installer nicht digital signiert (SmartScreen-Hinweis).
