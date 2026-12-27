[Setup]
AppId=MiniDesk.DesktopPanels
AppName=MiniDesk
AppVersion=1.0.0
SetupIconFile=..\assets\MiniDesk.ico
DefaultDirName={localappdata}\Programs\MiniDesk
DefaultGroupName=MiniDesk
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
OutputDir=..\artifacts\installer
OutputBaseFilename=MiniDesk-Inno-Setup
Compression=lzma2
SolidCompression=yes
UninstallDisplayIcon={app}\MiniDesk.exe

[Files]
Source: "..\artifacts\current\publish\MiniDesk.exe"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{group}\MiniDesk"; Filename: "{app}\MiniDesk.exe"
Name: "{autodesktop}\MiniDesk"; Filename: "{app}\MiniDesk.exe"

[Run]
Filename: "{app}\MiniDesk.exe"; Description: "启动 MiniDesk"; Flags: nowait postinstall skipifsilent
