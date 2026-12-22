; Inno Setup 6 script for the 40 Years After Windows installer (M10-22).
; Build: iscc /DAppVersion=0.1.5 /DSourceDir=..\publish\Game installer\rts_2027.iss
; Input: the self-contained win-x64 publish folder (dotnet publish src/Game -c Release -r win-x64 --self-contained -o publish/Game).

#ifndef AppVersion
  #define AppVersion "0.0.0"
#endif
#ifndef SourceDir
  #define SourceDir "..\publish\Game"
#endif

#define AppName "40 Years After"
#define AppExe "Game.exe"

[Setup]
AppId={{6F0C2B7A-4D1E-4A56-9C3B-5B7E2A8D9F10}
AppName={#AppName}
AppVersion={#AppVersion}
AppPublisher=40 Years After contributors
AppPublisherURL=https://github.com/pwnzor11/RTS_2027
DefaultDirName={autopf}\{#AppName}
DefaultGroupName={#AppName}
DisableProgramGroupPage=yes
LicenseFile=..\LICENSE
OutputDir=..\publish\installer
OutputBaseFilename=RTS_2027-{#AppVersion}-win-x64-setup
Compression=lzma2
SolidCompression=yes
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
PrivilegesRequired=admin
UninstallDisplayIcon={app}\{#AppExe}
WizardStyle=modern

[Tasks]
Name: "desktopicon"; Description: "Create a desktop shortcut"; Flags: unchecked
Name: "firewall"; Description: "Allow LAN games through Windows Firewall (private networks)"; Flags: unchecked

; S68: an update removes the old game data first. A data file dropped in a newer version would otherwise stay behind, and LAN games compare all
; data files (ContentHash), so an updated PC and a freshly installed one would refuse each other. Settings, saves and maps are in %APPDATA%.
[InstallDelete]
Type: filesandordirs; Name: "{app}\data"

[Files]
Source: "{#SourceDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\{#AppName}"; Filename: "{app}\{#AppExe}"; WorkingDir: "{app}"
Name: "{group}\Uninstall {#AppName}"; Filename: "{uninstallexe}"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\{#AppExe}"; WorkingDir: "{app}"; Tasks: desktopicon

[Run]
; Inbound UDP 47270-47271 for the game exe, private profile only.
Filename: "{sys}\netsh.exe"; Parameters: "advfirewall firewall add rule name=""40 Years After LAN (UDP)"" dir=in action=allow protocol=UDP localport=47270-47271 program=""{app}\{#AppExe}"" profile=private"; Flags: runhidden; Tasks: firewall; StatusMsg: "Adding firewall rule..."
Filename: "{app}\{#AppExe}"; Description: "Start {#AppName}"; WorkingDir: "{app}"; Flags: nowait postinstall skipifsilent

[UninstallRun]
; Runs always: deleting a rule that is not there only prints "No rules match", which is harmless.
Filename: "{sys}\netsh.exe"; Parameters: "advfirewall firewall delete rule name=""40 Years After LAN (UDP)"""; Flags: runhidden; RunOnceId: "RemoveFirewallRule"
Filename: "{sys}\netsh.exe"; Parameters: "advfirewall firewall delete rule name=""RTS_2027 LAN (UDP)"""; Flags: runhidden; RunOnceId: "RemoveFirewallRuleLegacy"
