; MaxaPC-Off installer (Inno Setup 6). Built by build.mjs. For the current user only, no administrator rights.
#ifndef AppVersion
  #define AppVersion "0.0.0"
#endif
#ifndef DistDir
  #define DistDir "..\dist\MaxaPC-Off"
#endif

[Setup]
AppId={{3E0C6B52-7D1F-4B86-9A35-51F2C8D7A06E}
AppName=MaxaPC-Off
AppVersion={#AppVersion}
AppVerName=MaxaPC-Off {#AppVersion}
AppPublisher=MaxaSoft
AppPublisherURL=https://maxasoft.app
VersionInfoVersion={#AppVersion}
DefaultDirName={autopf}\MaxaPC-Off
DisableProgramGroupPage=yes
DisableDirPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0
OutputBaseFilename=MaxaPC-Off-Setup-{#AppVersion}
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
ShowLanguageDialog=yes
LanguageDetectionMethod=none
CloseApplications=no
SetupIconFile=..\src\MaxaPCOff.App\app.ico
UninstallDisplayIcon={app}\MaxaPC-Off.exe
UninstallDisplayName=MaxaPC-Off

[Languages]
Name: "en"; MessagesFile: "compiler:Default.isl"
Name: "bg"; MessagesFile: "compiler:Languages\Bulgarian.isl"

[CustomMessages]
en.NeedDotNet=MaxaPC-Off needs the Microsoft .NET 10 Desktop Runtime (x64), which is missing on this computer.%n%nOpen the Microsoft download page? Install “.NET Desktop Runtime 10” (x64) and start this setup again.
bg.NeedDotNet=MaxaPC-Off има нужда от Microsoft .NET 10 Desktop Runtime (x64), който липсва на този компютър.%n%nДа отворя ли страницата на Microsoft за изтегляне? Инсталирай „.NET Desktop Runtime 10“ (x64) и пусни тази инсталация отново.
en.Autostart=Start with Windows, hidden by the clock
bg.Autostart=Пускай с Windows, скрита до часовника
en.StartApp=Open MaxaPC-Off
bg.StartApp=Отвори MaxaPC-Off
en.RemoveData=Also delete your settings and history?
bg.RemoveData=Да изтрия ли и настройките и историята?

[Tasks]
Name: "autostart"; Description: "{cm:Autostart}"; Check: IsNew
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"

[Files]
Source: "{#DistDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autoprograms}\MaxaPC-Off"; Filename: "{app}\MaxaPC-Off.exe"
Name: "{autodesktop}\MaxaPC-Off"; Filename: "{app}\MaxaPC-Off.exe"; Tasks: desktopicon

[Registry]
; Only at the first installation: later the choice in the program's settings is respected.
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: string; ValueName: "MaxaPC-Off"; ValueData: """{app}\MaxaPC-Off.exe"" --tray"; Tasks: autostart; Check: IsNew

[Run]
Filename: "{app}\MaxaPC-Off.exe"; Description: "{cm:StartApp}"; Flags: postinstall nowait skipifsilent
Filename: "{app}\MaxaPC-Off.exe"; Parameters: "--tray"; Flags: nowait; Check: WizardSilent

[Code]
var
  NewInstall: Boolean;

function IsNew: Boolean;
begin
  Result := NewInstall;
end;

function DataDir: String;
begin
  Result := ExpandConstant('{localappdata}\MaxaPC-Off');
end;

procedure StopApp;
var
  Code: Integer;
begin
  Exec(ExpandConstant('{sys}\taskkill.exe'), '/F /IM MaxaPC-Off.exe', '', SW_HIDE, ewWaitUntilTerminated, Code);
  Sleep(500);
end;

function InitializeSetup: Boolean;
var
  R: TFindRec;
  Code: Integer;
begin
  NewInstall := not RegKeyExists(HKCU, 'Software\Microsoft\Windows\CurrentVersion\Uninstall\{3E0C6B52-7D1F-4B86-9A35-51F2C8D7A06E}_is1');
  Result := FindFirst(ExpandConstant('{commonpf64}\dotnet\shared\Microsoft.WindowsDesktop.App\10.*'), R);
  if Result then
    FindClose(R)
  else if SuppressibleMsgBox(CustomMessage('NeedDotNet'), mbConfirmation, MB_YESNO, IDNO) = IDYES then
    ShellExec('open', 'https://dotnet.microsoft.com/download/dotnet/10.0', '', '', SW_SHOWNORMAL, ewNoWait, Code);
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
begin
  Result := '';
  StopApp;
end;

// The language chosen here becomes the language of the program.
procedure CurStepChanged(CurStep: TSetupStep);
begin
  if (CurStep = ssInstall) and not FileExists(DataDir + '\settings.json') then
  begin
    ForceDirectories(DataDir);
    SaveStringToFile(DataDir + '\settings.json', '{"Language":"' + ActiveLanguage + '"}', False);
  end;
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
begin
  if CurUninstallStep = usUninstall then
    StopApp;
  if CurUninstallStep = usPostUninstall then
  begin
    RegDeleteValue(HKCU, 'Software\Microsoft\Windows\CurrentVersion\Run', 'MaxaPC-Off');
    if DirExists(DataDir) and (SuppressibleMsgBox(CustomMessage('RemoveData'), mbConfirmation, MB_YESNO or MB_DEFBUTTON2, IDNO) = IDYES) then
      DelTree(DataDir, True, True, True);
  end;
end;
