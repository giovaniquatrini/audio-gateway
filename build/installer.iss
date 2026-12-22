; Built by package.ps1.
#ifndef AppVersion
  #error Pass /DAppVersion=x.y.z
#endif

[Setup]
AppId={{7E0C2E0B-5C0B-4C0E-9C57-3B1B0E6A9D42}
AppName=Audio Gateway
AppVersion={#AppVersion}
AppPublisher=Giovani Quatrini
AppPublisherURL=https://github.com/giovaniquatrini/audio-gateway
DefaultDirName={localappdata}\Programs\AudioGateway
DisableProgramGroupPage=yes
DisableDirPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0
LicenseFile=..\LICENSE
SetupIconFile=..\src\AudioGateway\Assets\icon.ico
UninstallDisplayIcon={app}\AudioGateway.exe
OutputDir=..\dist
OutputBaseFilename=AudioGateway-{#AppVersion}-setup
Compression=lzma2
SolidCompression=yes
WizardStyle=modern

[Languages]
Name: "en"; MessagesFile: "compiler:Default.isl"
Name: "pt"; MessagesFile: "compiler:Languages\BrazilianPortuguese.isl"

[CustomMessages]
en.StartWithWindows=Start with Windows
pt.StartWithWindows=Abrir com o Windows

[Tasks]
Name: "startup"; Description: "{cm:StartWithWindows}"

[Files]
Source: "..\dist\app\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs

[Icons]
Name: "{autoprograms}\Audio Gateway"; Filename: "{app}\AudioGateway.exe"

[Registry]
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: string; ValueName: "AudioGateway"; ValueData: """{app}\AudioGateway.exe"" --background"; Tasks: startup
; The app can also create this entry, so it is always removed on uninstall.
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: none; ValueName: "AudioGateway"; Flags: uninsdeletevalue dontcreatekey

[Run]
Filename: "{app}\AudioGateway.exe"; Description: "{cm:LaunchProgram,Audio Gateway}"; Flags: nowait postinstall skipifsilent

[Code]
procedure StopApp;
var
  Code: Integer;
begin
  Exec(ExpandConstant('{sys}\taskkill.exe'), '/F /IM AudioGateway.exe', '', SW_HIDE, ewWaitUntilTerminated, Code);
  Sleep(500);
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
begin
  StopApp;
  Result := '';
end;

procedure CurUninstallStepChanged(Step: TUninstallStep);
begin
  if Step = usUninstall then StopApp;
end;
