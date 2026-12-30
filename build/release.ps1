# Erstellt Release-Build, führt alle Tests aus und baut den Windows-Installer.
# Voraussetzungen: .NET 10 SDK, optional Inno Setup 6 (iscc.exe) für den Installer.
param([switch]$OhneTests, [switch]$OhneInstaller)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
Push-Location $root
try {
    if (-not $OhneTests) {
        dotnet test tests/Dienstplan.Tests -c Release
        if ($LASTEXITCODE -ne 0) { throw 'Tests fehlgeschlagen.' }
    }
    dotnet publish src/Dienstplan.WPF -p:PublishProfile=win-x64
    if ($LASTEXITCODE -ne 0) { throw 'Publish fehlgeschlagen.' }
    Write-Host "Anwendung: $root\artifacts\publish\win-x64\Dienstplan.exe"

    if (-not $OhneInstaller) {
        $iscc = @("${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe", "$env:ProgramFiles\Inno Setup 6\ISCC.exe", "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe") |
            Where-Object { Test-Path $_ } | Select-Object -First 1
        if (-not $iscc) { Write-Warning 'Inno Setup 6 nicht gefunden – Installer wird übersprungen (winget install JRSoftware.InnoSetup).'; return }
        & $iscc installer\Dienstplan.iss
        if ($LASTEXITCODE -ne 0) { throw 'Installer-Erstellung fehlgeschlagen.' }
        Write-Host "Installer: $root\artifacts\installer"
    }
}
finally { Pop-Location }
