#!/usr/bin/env bash
# Baut die Anwendung mit dem .NET 10 SDK und startet sie unter Windows (WSL-Interop).
# WPF läuft nicht unter Linux – daher wird die Windows-EXE gebaut, nach Windows kopiert und dort gestartet.
#   ./start.sh            bauen + starten
#   ./start.sh --bauen    nur bauen/kopieren
set -euo pipefail
cd "$(dirname "$0")"

export DOTNET_ROOT="${DOTNET_ROOT:-$HOME/.dotnet}"
export PATH="$DOTNET_ROOT:$PATH" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
if [[ -z "${XDG_RUNTIME_DIR:-}" || ! -w "${XDG_RUNTIME_DIR:-/nonexistent}" ]]; then
  export XDG_RUNTIME_DIR="/tmp/xdg-$USER"
  mkdir -p "$XDG_RUNTIME_DIR" && chmod 700 "$XDG_RUNTIME_DIR"
fi

if ! dotnet --list-sdks 2>/dev/null | grep -q '^10\.'; then
  echo ".NET 10 SDK nicht gefunden – Installation nach $DOTNET_ROOT ..."
  curl -sSL https://dot.net/v1/dotnet-install.sh | bash -s -- --channel 10.0 --install-dir "$DOTNET_ROOT"
fi

if ! command -v cmd.exe >/dev/null; then
  echo "Fehler: Windows-Interop (cmd.exe) nicht verfügbar. Die WPF-Anwendung kann nur unter Windows laufen." >&2
  exit 1
fi

echo "Baue Release (win-x64) ..."
dotnet publish src/Dienstplan.WPF -p:PublishProfile=win-x64 -v quiet -nologo

WIN_LOCAL=$(cmd.exe /c "echo %LOCALAPPDATA%" 2>/dev/null | tr -d '\r')
ZIEL_WIN="$WIN_LOCAL\\Programs\\Dienstplan"
ZIEL=$(wslpath "$ZIEL_WIN")
mkdir -p "$ZIEL"

# Dateien, die bereits von einer laufenden Dienstplan-Instanz verwendet werden,
# koennen unter WSL nicht ersetzt werden. PowerShell beendet alle Instanzen
# gezielt und wartet, bis Windows die Dateien freigegeben hat.
echo "Beende laufende Dienstplan-Instanz ..."
powershell.exe -NoProfile -Command '$p=Get-Process -Name Dienstplan -ErrorAction SilentlyContinue; if($p){$p|Stop-Process -Force}; Start-Sleep -Seconds 5' >/dev/null 2>&1

QUELLE_WIN=$(wslpath -w "$PWD/artifacts/publish/win-x64")
set +e
cmd.exe /d /c robocopy "$QUELLE_WIN" "$ZIEL_WIN" /E /R:2 /W:1 /NP /NFL /NDL >/dev/null 2>&1
status=$?
set -e
# robocopy verwendet 0-7 als erfolgreiche Statuscodes.
if [[ $status -gt 7 ]]; then
    echo "Fehler beim Kopieren nach $ZIEL_WIN (robocopy-Status $status)" >&2
    exit $status
fi
echo "Installiert nach: $ZIEL_WIN"

[[ "${1:-}" == "--bauen" ]] && exit 0
echo "Starte Dienstplan ..."
# Über Windows "start" entkoppelt, damit die App weiterläuft, wenn die WSL-Shell endet.
(cd "$ZIEL" && cmd.exe /c start "" "$ZIEL_WIN\\Dienstplan.exe" >/dev/null 2>&1)
