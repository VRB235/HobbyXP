; Instalador clásico (Inno Setup 6).
; Preferible: .\scripts\package-installer.ps1
; Manual: package-portable.ps1 y luego ISCC sobre este script.
; La versión la inyecta el script (/DMyAppVersion). El #define de abajo es el respaldo.

#define MyAppName "HobbyXP"
#ifndef MyAppVersion
  #define MyAppVersion "1.9.1"
#endif
#define MyAppPublisher "HobbyXP"
#define MyAppExeName "HobbyXP.exe"
#define PublishDir "..\artifacts\publish\win-x64"

[Setup]
AppId={{B4E8F2A1-6C3D-4F9A-9B2E-1D7C5A8E4F30}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppVerName={#MyAppName} {#MyAppVersion}
AppPublisher={#MyAppPublisher}
AppComments=Registro de hobbies y XP
DefaultDirName={autopf}\{#MyAppName}
DefaultGroupName={#MyAppName}
SetupIconFile=..\src\HobbyXP\Assets\HobbyXP.ico
UninstallDisplayIcon={app}\{#MyAppExeName}
UninstallDisplayName={#MyAppName}
OutputDir=..\artifacts\installer
OutputBaseFilename=HobbyXP-Setup-{#MyAppVersion}
Compression=lzma2
SolidCompression=yes
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
PrivilegesRequired=lowest
WizardStyle=modern
CloseApplications=yes
RestartApplications=no
VersionInfoVersion={#MyAppVersion}
VersionInfoProductVersion={#MyAppVersion}
VersionInfoProductName={#MyAppName}

[Languages]
Name: "spanish"; MessagesFile: "compiler:Languages\Spanish.isl"

[Tasks]
Name: "desktopicon"; Description: "Crear acceso directo en el escritorio"; GroupDescription: "Accesos directos:"

[Files]
Source: "{#PublishDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "Ejecutar {#MyAppName}"; Flags: nowait postinstall skipifsilent
