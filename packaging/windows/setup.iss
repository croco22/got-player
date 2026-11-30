#ifndef AppVersion
  #error AppVersion must be supplied by the release build
#endif
#ifndef PayloadHash
  #error PayloadHash must be supplied by the release build
#endif
#ifndef PayloadSize
  #error PayloadSize must be supplied by the release build
#endif

[Setup]
AppId={{D4A5744B-A6B8-4C8D-8F9D-A1D12AC999B1}
AppName=GoT-Player
AppVersion={#AppVersion}
DefaultDirName={localappdata}\Programs\GoT-Player
DefaultGroupName=GoT-Player
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
OutputDir=..\..\artifacts
OutputBaseFilename=GoT-Player-Windows-x64-Setup
ArchiveExtraction=full
WizardStyle=modern

[Files]
Source: "{src}\GoT-Player-Windows-x64-payload.zip"; DestDir: "{app}"; ExternalSize: {#PayloadSize}; Hash: "{#PayloadHash}"; Flags: external extractarchive recursesubdirs createallsubdirs ignoreversion

[Icons]
Name: "{group}\GoT-Player"; Filename: "{app}\SimpleDvdPlayer.exe"; WorkingDir: "{app}"

[Run]
Filename: "{app}\SimpleDvdPlayer.exe"; Description: "Start GoT-Player"; Flags: nowait postinstall skipifsilent