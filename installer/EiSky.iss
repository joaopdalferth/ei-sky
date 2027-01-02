[Setup]
AppId={{7379D22C-5F9F-43BA-830C-66C36D90FE01}
AppName=Ei Sky
AppVersion=1.0.1
AppPublisher=joaopdalferth
AppPublisherURL=https://github.com/joaopdalferth/ei-sky
AppSupportURL=https://github.com/joaopdalferth/ei-sky/issues
VersionInfoVersion=1.0.1.0
VersionInfoCompany=joaopdalferth
VersionInfoDescription=Ei Sky for Windows
DefaultDirName={autopf}\Ei Sky
DisableDirPage=yes
UsePreviousAppDir=no
DisableProgramGroupPage=yes
PrivilegesRequired=admin
ArchitecturesAllowed=x64os
ArchitecturesInstallIn64BitMode=x64os
MinVersion=10.0.22000
SetupIconFile=..\src\EiSky\sky.ico
UninstallDisplayIcon={app}\EiSky.exe
OutputDir=..\artifacts
OutputBaseFilename=EiSky-Setup-x64
Compression=lzma2/normal
SolidCompression=yes
WizardStyle=modern
ShowLanguageDialog=auto
AppMutex=Local\EiSky.Desktop.Listener.v1
CloseApplications=no
RestartApplications=no
DisableReadyPage=no
SetupLogging=no

[Languages]
Name: "en"; MessagesFile: "compiler:Default.isl"
Name: "ptbr"; MessagesFile: "compiler:Languages\BrazilianPortuguese.isl"

[CustomMessages]
en.Startup=Start Ei Sky and Skydive when I sign in
ptbr.Startup=Iniciar Ei Sky e Skydive quando eu entrar no Windows
en.Launch=Start Ei Sky now
ptbr.Launch=Iniciar o Ei Sky agora
en.Disclosure=Use your own administrator account. This installs a local wake phrase detector and an elevated sign-in helper for the Skydive microphone button. Choose a microphone from the tray menu. The initial setting is Windows default. Once activated, Skydive can share audio and screen content with OpenAI. Complete Skydive setup in ChatGPT before your first test.
ptbr.Disclosure=Use sua própria conta de administrador. A instalação inclui um detector local de voz e um auxiliar com privilégios elevados para acionar o botão de voz do Skydive no login. Escolha o microfone no menu da bandeja. A opção inicial é o padrão do Windows. Após a ativação, o Skydive pode compartilhar áudio e tela com a OpenAI. Configure o Skydive no ChatGPT antes do primeiro teste.
en.BadFolder=Use the default Program Files location. If an earlier version is installed, uninstall it first.
ptbr.BadFolder=Use a pasta padrão de Arquivos de Programas. Se já houver uma versão instalada, desinstale-a primeiro.
en.TaskError=Windows could not configure the sign-in tasks. Use the same administrator account you signed in with. Code %1.
ptbr.TaskError=O Windows não conseguiu configurar as tarefas de início de sessão. Use a mesma conta de administrador com que entrou no Windows. Código %1.

[Tasks]
Name: "startup"; Description: "{cm:Startup}"; GroupDescription: "Ei Sky"

[Files]
Source: "..\artifacts\app\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs
Source: "..\LICENSE"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\licenses\*"; DestDir: "{app}\licenses"; Flags: ignoreversion recursesubdirs
Source: "..\docs\THIRD_PARTY.md"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{userprograms}\Ei Sky"; Filename: "{app}\EiSky.exe"; WorkingDir: "{app}"

[Run]
Filename: "{app}\EiSky.exe"; WorkingDir: "{app}"; Description: "{cm:Launch}"; Flags: postinstall nowait skipifsilent runasoriginaluser

[Code]
function PrepareToInstall(var NeedsRestart: Boolean): String;
begin
  Result := '';
  if (CompareText(ExpandConstant('{app}'), ExpandConstant('{pf64}\Ei Sky')) <> 0)
      or DirExists(ExpandConstant('{app}')) then
    Result := CustomMessage('BadFolder');
end;

procedure InitializeWizard;
begin
  WizardForm.SelectTasksLabel.Caption := CustomMessage('Disclosure');
  WizardForm.SelectTasksLabel.AutoSize := False;
  WizardForm.SelectTasksLabel.Height := ScaleY(109);
  WizardForm.TasksList.Top := WizardForm.SelectTasksLabel.Top + WizardForm.SelectTasksLabel.Height + ScaleY(6);
  WizardForm.TasksList.Height := WizardForm.SelectTasksPage.ClientHeight - WizardForm.TasksList.Top;
end;

procedure ConfigureHelper(Mode: String);
var
  RC: Integer;
begin
  RC := -1;
  if (not Exec(ExpandConstant('{app}\Helper\Logon.exe'), Mode, ExpandConstant('{app}\Helper'), SW_HIDE, ewWaitUntilTerminated, RC)) or (RC <> 0) then
    RaiseException(FmtMessage(CustomMessage('TaskError'), [IntToStr(RC)]));
end;

procedure CurStepChanged(Step: TSetupStep);
begin
  if Step = ssPostInstall then
  begin
    if WizardIsTaskSelected('startup') then ConfigureHelper('--install-login')
    else ConfigureHelper('--install');
  end;
end;

procedure CurUninstallStepChanged(Step: TUninstallStep);
begin
  if Step = usUninstall then ConfigureHelper('--uninstall');
end;
