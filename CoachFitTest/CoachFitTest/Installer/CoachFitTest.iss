; Inno Setup script: turns the Windows app folder into one CoachFitTest-Setup.exe.
; The GitHub build runs it like this:
;   ISCC.exe /DMyAppVersion=1.12 /DSourceDir=<published app folder> /O<output folder> CoachFitTest.iss

#ifndef MyAppVersion
  #define MyAppVersion "1.0"
#endif
#ifndef SourceDir
  #define SourceDir "..\bin\Release\net10.0-windows10.0.19041.0\win-x64\publish"
#endif

#define MyAppName "Coach Fit Test"
#define MyAppExe "CoachFitTest.exe"

[Setup]
; Keep this AppId the same forever, so new versions update the installed app.
AppId={{DACF938B-F893-4D12-88D3-CF53B6A74121}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppVerName={#MyAppName} {#MyAppVersion}
AppPublisher=Coach Fit Test
DefaultDirName={autopf}\{#MyAppName}
DefaultGroupName={#MyAppName}
DisableProgramGroupPage=yes
; Installs for the current user: no administrator password needed.
PrivilegesRequired=lowest
PrivilegesRequiredOverridesAllowed=dialog
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
OutputBaseFilename=CoachFitTest-Setup
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
UninstallDisplayIcon={app}\{#MyAppExe}
UninstallDisplayName={#MyAppName}
CloseApplications=yes

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"

[Files]
Source: "{#SourceDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autoprograms}\{#MyAppName}"; Filename: "{app}\{#MyAppExe}"
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExe}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#MyAppExe}"; Description: "{cm:LaunchProgram,{#MyAppName}}"; Flags: nowait postinstall skipifsilent
