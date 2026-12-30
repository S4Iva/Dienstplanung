# Dienstplan – Gynäkologie & Geburtshilfe

Lokale Windows-Desktop-Anwendung (WPF, .NET 10) zur fairen, nachvollziehbaren und automatisierten Dienstplanung.
Spezifikation: [anforderungen.md](anforderungen.md) · Fortschritt: [roadmap.md](roadmap.md) · Arbeitsstand: [docs/projekt-kontext.md](docs/projekt-kontext.md)

## Funktionen
- Automatische Monatsplanung (je Tag 1 × Gyn, 1 × Geburtshilfe; unbesetzbar = **OFFEN** mit Grund)
- Harte Regeln: Qualifikation, Urlaub/Ausfall, kein Doppeldienst, Ruhetag, Erfahrungs-/Mentoringregel, Folgewochenende frei (auch über Monats-/Jahresgrenzen)
- Weiche Regeln: Frei-/Dienstwünsche, Monatsmaximum mit Überbesetzung, Wochenendkontingent, Wochenend- und Feiertagsfairness
- Fairer Dienstsaldo (§26): anteiliges Soll nach Pensum und verfügbaren Tagen, fortlaufender Saldo ohne Jahresrücksetzung, relativer Vergleich nach Sainte-Laguë, Festschreibung bei Freigabe, Ansicht „Dienstsaldo“, Fairness-Kennzahl im Dashboard
- Freitag-Sonntag-Kopplung (§27): Wer freitags arbeitet, arbeitet möglichst auch sonntags
- Keine drei Dienste im 2-Tage-Takt, z. B. Mo–Mi–Fr (§30, weich)
- Feiertage Baden-Württemberg automatisch; Übersicht aller Feiertage mit Status (offen/zugeteilt/geplant)
- Feiertagsverteilung zu Jahresbeginn unter Berücksichtigung der letzten 3 Jahre (§28), manuell im Kalender oder in der Feiertagsübersicht anpassbar
- Abwesenheiten: Urlaub, FZA, Fortbildung, Ausfall, Elternzeit, Frei-Wunsch, Dienstwunsch
- Kalender umschaltbar Monat / Quartal / Halbjahr / Jahr, Feiertage gelb markiert (§29)
- Reproduzierbarer Zufall (Seed in der Planversion)
- Manuelle Änderungen mit Regelprüfung, Warnungen, Bestätigungen und Änderungsprotokoll
- Ausfall: Ersatz- und Tauschvorschläge (Tausch nur nach Bestätigung)
- Jahresstatistik (Tabelle + Grafik), Excel-Export (ClosedXML)
- SQLite-Datenbank mit Migrationen, automatischer Sicherung beim Start, Sichern/Wiederherstellen

## Projektstruktur
| Projekt | Inhalt |
|---|---|
| `src/Dienstplan.Domain` | Entitäten, Enums, Basisregeln (Erfahrung, Monatsmaximum, Wochenendpunkte) |
| `src/Dienstplan.Planning` | Planungsalgorithmus, harte/weiche Regeln, Fairness, Zufall, Ersatz/Tausch – ohne WPF/EF |
| `src/Dienstplan.Application` | Services/Use-Cases, DTOs, Repository-Schnittstellen |
| `src/Dienstplan.Infrastructure` | EF Core 10 / SQLite, Repositories, Migrationen, Sicherung, Excel-Export |
| `src/Dienstplan.WPF` | WPF-Oberfläche (MVVM, CommunityToolkit.Mvvm, DI) |
| `tests/Dienstplan.Tests` | xUnit: Tests 1–45 der Spezifikation + Integration/Performance |

## Starten aus WSL/Linux
```bash
./start.sh          # installiert bei Bedarf das .NET 10 SDK, baut win-x64 und startet die App unter Windows
./start.sh --bauen  # nur bauen und nach %LOCALAPPDATA%\Programs\Dienstplan kopieren
./build/installer.sh # Tests + Release + Installer (Inno Setup 6) → artifacts/installer und Windows-Downloads
```
`dotnet run` unter Linux funktioniert nicht: WPF läuft nur unter Windows, und das System-SDK (.NET 8) kann .NET 10 nicht bauen (`global.json`).

## Bauen, Testen, Starten (Windows)
```powershell
dotnet test                                   # alle Tests
dotnet run --project src/Dienstplan.WPF       # Anwendung starten
./build/release.ps1                           # Tests + Release-Publish (+ Installer, falls Inno Setup 6 vorhanden)
```
Ergebnis: `artifacts/publish/win-x64/Dienstplan.exe` (self-contained) und `artifacts/installer/Dienstplan-Setup-1.3.1.exe`.

Unter Linux/WSL lässt sich alles bauen und testen (`EnableWindowsTargeting`), die Oberfläche läuft nur unter Windows.

## Daten
- Datenbank: `%LOCALAPPDATA%\Dienstplan\dienstplan.db`, Sicherungen in `…\Sicherungen` (automatisch beim Start, die letzten 20 bleiben erhalten), Fehlerprotokoll `…\fehler.log`.
- Abweichendes Datenverzeichnis (z. B. portabel/Test): Umgebungsvariable `DIENSTPLAN_DATEN`.
- Neue Migration: `dotnet ef migrations add <Name> -p src/Dienstplan.Infrastructure -s src/Dienstplan.Infrastructure -o Migrations`

## Icon
`python3 build/icon.py` erzeugt `src/Dienstplan.WPF/Resources/Dienstplan.ico` (16–256 px) und `Dienstplan.png`. Das Icon wird in EXE, Fenster, Taskleiste und Setup verwendet.
