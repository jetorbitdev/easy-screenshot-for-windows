; Builds release\SsWin-Setup.exe from release\SsWin.exe:
;   ISCC.exe /DAppVersion=1.1.0 installer.iss

#ifndef AppVersion
  #error Pass the version with /DAppVersion=x.y.z
#endif

#define AppGuid "7C1E2B0A-5D0B-4B7E-9C57-0E6B3B1F6A42"
#define RunKey "Software\Microsoft\Windows\CurrentVersion\Run"

[Setup]
AppId={{{#AppGuid}}
AppName=ss-win
AppVersion={#AppVersion}
UninstallDisplayName=ss-win
AppPublisher=jetorbitdev
AppPublisherURL=https://github.com/jetorbitdev/easy-screenshot-for-windows
VersionInfoVersion={#AppVersion}
PrivilegesRequired=lowest
DefaultDirName={localappdata}\Programs\ss-win
DisableDirPage=yes
DisableProgramGroupPage=yes
DisableReadyPage=yes
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0
; The app has no window for Setup to close, so it is stopped in [Code] instead.
CloseApplications=no
WizardStyle=modern
SetupIconFile=icon.ico
UninstallDisplayIcon={app}\SsWin.exe
OutputDir=release
OutputBaseFilename=SsWin-Setup

[Tasks]
; Only offered the first time. After that the tray menu controls it, and updates leave it alone.
Name: autostart; Description: "Start ss-win when I sign in to Windows"; Check: not IsUpdate

[Files]
Source: "release\SsWin.exe"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{userprograms}\ss-win"; Filename: "{app}\SsWin.exe"

[Registry]
Root: HKCU; Subkey: "{#RunKey}"; ValueType: string; ValueName: "SsWin"; ValueData: """{app}\SsWin.exe"""; Tasks: autostart

[Run]
Filename: "{app}\SsWin.exe"; Description: "Start ss-win now"; Flags: nowait postinstall skipifsilent

[Code]
function IsUpdate: Boolean;
begin
  Result := RegKeyExists(HKCU, 'Software\Microsoft\Windows\CurrentVersion\Uninstall\{{#AppGuid}}_is1');
end;

procedure StopApp;
var
  ResultCode: Integer;
begin
  if Exec(ExpandConstant('{sys}\taskkill.exe'), '/F /IM SsWin.exe', '', SW_HIDE, ewWaitUntilTerminated, ResultCode)
    and (ResultCode = 0) then
    Sleep(1000); { Windows keeps the file locked for a moment after the process ends. }
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
begin
  StopApp;
  Result := '';
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
begin
  if CurUninstallStep <> usUninstall then Exit;
  StopApp;
  { Also covers autostart that was turned on from the tray menu. }
  RegDeleteValue(HKCU, '{#RunKey}', 'SsWin');
end;
