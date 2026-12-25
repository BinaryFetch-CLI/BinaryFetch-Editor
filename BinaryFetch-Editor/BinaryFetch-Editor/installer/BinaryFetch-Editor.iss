#ifndef AppVer
  #define AppVer "1.0.0"
#endif

[Setup]
AppId=BinaryFetchEditor.InterCentury
AppName=BinaryFetch Editor
AppVersion={#AppVer}
AppPublisher=InterCentury
DefaultDirName={autopf}\BinaryFetch Editor
; "x64compatible" only exists from Inno Setup 6.3
#if Ver >= 0x06030000
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
#else
ArchitecturesAllowed=x64
ArchitecturesInstallIn64BitMode=x64
#endif
PrivilegesRequired=admin
LicenseFile=..\LICENSE
SetupIconFile=..\BinaryFetch-Editor\icon.ico
UninstallDisplayIcon={app}\BinaryFetch-Editor.exe
OutputDir=..\setup-bin
OutputBaseFilename=BinaryFetch-Editor-{#AppVer}-setup

[Tasks]
Name: desktopicon; Description: "Create a desktop shortcut"

[Files]
Source: "..\dist\*"; DestDir: "{app}"; Flags: recursesubdirs ignoreversion
Source: "..\LICENSE"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{autoprograms}\BinaryFetch Editor"; Filename: "{app}\BinaryFetch-Editor.exe"
Name: "{autodesktop}\BinaryFetch Editor"; Filename: "{app}\BinaryFetch-Editor.exe"; Tasks: desktopicon

[Run]
Filename: "{app}\BinaryFetch-Editor.exe"; Description: "Run BinaryFetch Editor"; Flags: postinstall nowait skipifsilent
