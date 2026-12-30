#!/usr/bin/env bash
# Erstellt den Windows-Installer aus WSL: Tests → Release-Publish (win-x64) → Inno Setup.
# Ergebnis: artifacts/installer/Dienstplan-Setup-<Version>.exe (zusätzlich in den Windows-Downloads).
set -euo pipefail
cd "$(dirname "$0")/.."

export DOTNET_ROOT="${DOTNET_ROOT:-$HOME/.dotnet}"
export PATH="$DOTNET_ROOT:$PATH" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
if [[ -z "${XDG_RUNTIME_DIR:-}" || ! -w "${XDG_RUNTIME_DIR:-/nonexistent}" ]]; then
  export XDG_RUNTIME_DIR="/tmp/xdg-$USER"; mkdir -p "$XDG_RUNTIME_DIR"; chmod 700 "$XDG_RUNTIME_DIR"
fi

WIN_LOCAL=$(wslpath "$(cmd.exe /c 'echo %LOCALAPPDATA%' 2>/dev/null | tr -d '\r')")
ISCC=""
for k in "$WIN_LOCAL/Programs/Inno Setup 6/ISCC.exe" "/mnt/c/Program Files (x86)/Inno Setup 6/ISCC.exe" "/mnt/c/Program Files/Inno Setup 6/ISCC.exe"; do
  [[ -f "$k" ]] && ISCC="$k" && break
done
if [[ -z "$ISCC" ]]; then
  echo "Inno Setup 6 nicht gefunden. Installation: winget install JRSoftware.InnoSetup --scope user" >&2
  exit 1
fi

[[ "${1:-}" == "--ohne-tests" ]] || dotnet test tests/Dienstplan.Tests -nologo -v quiet
rm -rf artifacts/publish/win-x64
dotnet publish src/Dienstplan.WPF -p:PublishProfile=win-x64 -nologo -v quiet

# ISCC arbeitet zuverlässig nur auf Windows-Laufwerken → Build im Windows-Temp.
BAU="$WIN_LOCAL/Temp/dienstplan-installer"
rm -rf "$BAU"; mkdir -p "$BAU/installer" "$BAU/artifacts/publish"
cp installer/Dienstplan.iss "$BAU/installer/"
mkdir -p "$BAU/src/Dienstplan.WPF/Resources" && cp src/Dienstplan.WPF/Resources/Dienstplan.ico "$BAU/src/Dienstplan.WPF/Resources/"
cp -r artifacts/publish/win-x64 "$BAU/artifacts/publish/"
(cd "$BAU/installer" && "$ISCC" /Q Dienstplan.iss)

mkdir -p artifacts/installer
cp "$BAU"/artifacts/installer/*.exe artifacts/installer/
DOWNLOADS="$(dirname "$WIN_LOCAL")/../Downloads"
[[ -d "$DOWNLOADS" ]] && cp "$BAU"/artifacts/installer/*.exe "$DOWNLOADS/"
rm -rf "$BAU"
ls -1 artifacts/installer/
