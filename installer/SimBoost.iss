; Installer di SimBoost: solo per l'utente corrente, senza amministratore.
#ifndef AppVersion
  #define AppVersion "1.2.0"
#endif

[Setup]
AppId={{6C0B6E2B-5E0C-4A55-9F0E-7D0D4E3A8B41}
AppName=SimBoost
AppVersion={#AppVersion}
AppPublisher=SimBoost
DefaultDirName={localappdata}\Programs\SimBoost
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.19045
OutputDir=..\setup
OutputBaseFilename=SimBoost-Setup
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
SetupIconFile=..\src\SimBoost.App\Assets\simboost.ico
UninstallDisplayIcon={app}\SimBoost.exe
CloseApplications=no

[Languages]
Name: "it"; MessagesFile: "compiler:Languages\Italian.isl"

[Files]
Source: "..\out\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs

[Icons]
Name: "{autoprograms}\SimBoost"; Filename: "{app}\SimBoost.exe"

[Registry]
; L'avvio con Windows si accende dall'app: qui si toglie solo, alla disinstallazione.
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: none; ValueName: "SimBoost"; Flags: uninsdeletevalue dontcreatekey

[Run]
Filename: "{app}\SimBoost.exe"; Description: "Apri SimBoost"; Flags: postinstall nowait skipifsilent
; Aggiornamento avviato dall'app: la riapre come stava.
Filename: "{app}\SimBoost.exe"; Parameters: "--tray"; Flags: nowait; Check: Reopen('tray')
Filename: "{app}\SimBoost.exe"; Flags: nowait; Check: Reopen('finestra')

[Code]
function Reopen(const How: String): Boolean;
begin
  Result := ExpandConstant('{param:RIAPRI}') = How;
end;

function RunApp(const Argument: String): Boolean;
var
  Code: Integer;
begin
  Result := Exec(ExpandConstant('{app}\SimBoost.exe'), Argument, '', SW_HIDE, ewWaitUntilTerminated, Code) and (Code = 0);
end;

// Aggiornamento: l'app aperta deve ripristinare e uscire prima di essere sostituita.
function PrepareToInstall(var NeedsRestart: Boolean): String;
begin
  Result := '';
  if FileExists(ExpandConstant('{app}\SimBoost.exe')) and not RunApp('--quit') then
    Result := 'SimBoost è ancora aperto. Chiudilo dall''icona vicino all''orologio e riprova.';
end;

// Disinstallazione: prima si rimette tutto com'era.
function InitializeUninstall: Boolean;
var
  Restored: Boolean;
begin
  Restored := RunApp('--quit') and RunApp('--restore');
  Result := Restored or (SuppressibleMsgBox(
    'SimBoost non è riuscito a rimettere tutte le impostazioni com''erano.' + #13#10 +
    'Se continui, il ripristino automatico non sarà più possibile. Disinstallare comunque?',
    mbError, MB_YESNO or MB_DEFBUTTON2, IDNO) = IDYES);
end;
