; Instalador de MediaGrab. Lo compila build.ps1, que define Version, Architecture, Source, Output y OutputName.
; Se instala para el usuario actual, sin permisos de administrador.

#define Name "MediaGrab"
#define Publisher "FranciscoFdez05"
#define Repository "https://github.com/FranciscoFdez05/MediaGrab"

; Identifica el programa para poder actualizarlo: no debe cambiar entre versiones.
; Se puede sustituir solo para probar el instalador sin tocar una instalación real.
#ifndef Id
  #define Id "{{6F0B3C52-8D1E-4B7A-9C64-2E5A71D3F8B9}"
#endif

[Setup]
AppId={#Id}
AppName={#Name}
AppVersion={#Version}
AppVerName={#Name} {#Version}
AppPublisher={#Publisher}
AppPublisherURL=https://github.com/FranciscoFdez05
AppSupportURL={#Repository}/issues
AppUpdatesURL={#Repository}/releases/latest
AppCopyright=© {#GetDateTimeString('yyyy', '', '')} {#Publisher}
VersionInfoVersion={#Version}
VersionInfoDescription=Instalador de {#Name}
DefaultDirName={autopf}\{#Name}
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
MinVersion=10.0.17763
ArchitecturesAllowed={#Architecture}
#if Architecture != "x86compatible"
ArchitecturesInstallIn64BitMode={#Architecture}
#endif
LicenseFile=..\LICENSE
SetupIconFile=..\src\MediaGrab\Assets\app.ico
UninstallDisplayIcon={app}\MediaGrab.exe
UninstallDisplayName={#Name}
WizardStyle=modern
Compression=lzma2
SolidCompression=yes
OutputDir={#Output}
OutputBaseFilename={#OutputName}

[Languages]
Name: "spanish"; MessagesFile: "compiler:Languages\Spanish.isl"
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[Files]
Source: "{#Source}"; DestDir: "{app}"; DestName: "MediaGrab.exe"; Flags: ignoreversion
Source: "..\LICENSE"; DestDir: "{app}"; DestName: "LICENSE.txt"; Flags: ignoreversion
Source: "..\THIRD-PARTY-NOTICES.txt"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{autoprograms}\{#Name}"; Filename: "{app}\MediaGrab.exe"
Name: "{autodesktop}\{#Name}"; Filename: "{app}\MediaGrab.exe"; Tasks: desktopicon

[Run]
Filename: "{app}\MediaGrab.exe"; Description: "{cm:LaunchProgram,{#Name}}"; Flags: nowait postinstall skipifsilent
; Al actualizar desde la propia app, que ejecuta el instalador con /SILENT /RELAUNCH=1.
Filename: "{app}\MediaGrab.exe"; Flags: nowait skipifnotsilent; Check: RelaunchRequested

[Code]
function RelaunchRequested: Boolean;
begin
  Result := ExpandConstant('{param:RELAUNCH|0}') = '1';
end;
