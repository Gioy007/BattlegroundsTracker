; The installer; scripts/package.sh builds it from artifacts/app.

[Setup]
AppId=BattlegroundsTracker
AppName=Battlegrounds Tracker
AppVersion={#GetEnv("VERSION")}
AppPublisher=Gioy007
AppPublisherURL=https://github.com/Gioy007/BattlegroundsTracker
; For the current user only, so it needs no administrator rights.
PrivilegesRequired=lowest
DefaultDirName={autopf}\Battlegrounds Tracker
DisableProgramGroupPage=yes
MinVersion=10.0
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
; The name a running tracker holds (Program.cs): Setup asks the player to close it first. For an update it has closed by itself.
AppMutex=BattlegroundsTracker
SetupIconFile=..\src\BgTracker.App\icon.ico
UninstallDisplayIcon={app}\BgTracker.App.exe
OutputDir=..\artifacts
OutputBaseFilename=BattlegroundsTracker-Setup
SolidCompression=yes
WizardStyle=modern

[Tasks]
Name: gamelog; Description: "Have Hearthstone write the full game log that the tracker reads (two settings files, the same as other deck trackers use)"

[Files]
Source: "..\artifacts\app\*"; DestDir: "{app}"; Flags: recursesubdirs ignoreversion

[Icons]
Name: "{autoprograms}\Battlegrounds Tracker"; Filename: "{app}\BgTracker.App.exe"

; The tracker makes this entry, when it is to start with Windows (WindowsStart.cs). Setup only sees that it goes with the tracker.
[Registry]
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: none; ValueName: "Battlegrounds Tracker"; Flags: uninsdeletevalue

[Run]
Filename: "{app}\BgTracker.App.exe"; Description: "Start Battlegrounds Tracker"; Flags: nowait postinstall skipifsilent

[Code]
{ An update, which the tracker runs with /UPDATE=<its own path> as it closes, puts the tracker back up, whether it went well or not. }
procedure DeinitializeSetup();
var
  Tracker: String;
  Code: Integer;
begin
  Tracker := ExpandConstant('{param:UPDATE}');
  if Tracker <> '' then Exec(Tracker, '', '', SW_SHOWNORMAL, ewNoWait, Code);
end;

procedure CurStepChanged(CurStep: TSetupStep);
var
  Settings, Game: String;
begin
  if (CurStep <> ssPostInstall) or not WizardIsTaskSelected('gamelog') then exit;

  Settings := ExpandConstant('{localappdata}\Blizzard\Hearthstone');
  if not ForceDirectories(Settings)
    or not SetIniString('Power', 'LogLevel', '1', Settings + '\log.config')
    or not SetIniString('Power', 'FilePrinting', 'True', Settings + '\log.config')
    or not SetIniString('Power', 'Verbose', 'True', Settings + '\log.config') then
    SuppressibleMsgBox('Could not change ' + Settings + '\log.config, so Hearthstone may not write the game log.', mbError, MB_OK, IDOK);

  // Without this the game stops writing a log once it is a few megabytes long, in the middle of a Game.
  if not RegQueryStringValue(HKLM32, 'SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\Hearthstone', 'InstallLocation', Game) then
    SuppressibleMsgBox('Hearthstone was not found. Install it, then run this setup again.', mbError, MB_OK, IDOK)
  else if not SetIniString('Log', 'FileSizeLimit.Int', '-1', Game + '\client.config') then
    SuppressibleMsgBox('Could not change ' + Game + '\client.config, so long Games may stop being tracked halfway.', mbError, MB_OK, IDOK);
end;
