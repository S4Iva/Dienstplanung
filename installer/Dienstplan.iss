; Inno Setup 6 – Installer für die Dienstplanungs-App
; Erstellen: build\release.ps1 ausführen (publiziert und kompiliert dieses Skript).

#define AppName "Dienstplan"
#define AppVersion "1.3.0"
#define AppPublisher "Dienstplanung Gyn / Geburtshilfe"
#define AppExe "Dienstplan.exe"
#define PublishDir "..\artifacts\publish\win-x64"

[Setup]
AppId={{6B1D7E2A-4C3F-4E8B-9A57-2D1C0F7B9E41}
AppName={#AppName}
AppVersion={#AppVersion}
AppPublisher={#AppPublisher}
DefaultDirName={autopf}\{#AppName}
DefaultGroupName={#AppName}
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
PrivilegesRequiredOverridesAllowed=dialog
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
OutputDir=..\artifacts\installer
OutputBaseFilename=Dienstplan-Setup-{#AppVersion}
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
UninstallDisplayIcon={app}\{#AppExe}
SetupIconFile=..\src\Dienstplan.WPF\Resources\Dienstplan.ico

[Languages]
Name: "german"; MessagesFile: "compiler:Languages\German.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"

[Files]
Source: "{#PublishDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs; Excludes: "*.pdb"

[Icons]
Name: "{group}\{#AppName}"; Filename: "{app}\{#AppExe}"
Name: "{group}\{cm:UninstallProgram,{#AppName}}"; Filename: "{uninstallexe}"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\{#AppExe}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#AppExe}"; Description: "{cm:LaunchProgram,{#AppName}}"; Flags: nowait postinstall skipifsilent

; Die Datenbank liegt in %LOCALAPPDATA%\Dienstplan und bleibt bei der Deinstallation bewusst erhalten.
