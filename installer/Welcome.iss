; Welcome setup (Inno Setup 7). Built by scripts\package.ps1, which publishes a self-contained build and passes:
;   ISCC.exe /DAppVersion=0.1.0 /DPublishDir=<publish folder> /O<output folder> Welcome.iss
; Per-user install, no administrator prompt: the greeting tasks run as the signed-in user with least privilege, so
; the app needs no protected folder. It lands in %LOCALAPPDATA%\Programs\Welcome. The setup is not code-signed yet,
; so SmartScreen shows "Unknown publisher".

#ifndef AppVersion
  #error Define AppVersion, for example ISCC.exe /DAppVersion=0.1.0
#endif
#ifndef PublishDir
  #error Define PublishDir, the self-contained dotnet publish folder
#endif

[Setup]
AppId={{8C1F4E62-3B7A-4D19-9E25-6A0F3C7B1D84}
AppName=Welcome
AppVersion={#AppVersion}
AppVerName=Welcome {#AppVersion}
AppPublisher=strange-exe
AppPublisherURL=https://github.com/strange-exe/Welcome
AppSupportURL=https://github.com/strange-exe/Welcome/issues
AppUpdatesURL=https://github.com/strange-exe/Welcome/releases/latest
VersionInfoVersion={#AppVersion}
UninstallDisplayName=Welcome
UninstallDisplayIcon={app}\Welcome.exe
PrivilegesRequired=lowest
DefaultDirName={autopf}\Welcome
DisableDirPage=yes
DisableProgramGroupPage=yes
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.17763
; Light or dark follows Windows (checked once at start). The side image is the greeting itself, written in white on
; the black stage, so both modes use the same files (rendered from web\greet.html by the design notes' script).
; Short flow: Welcome, Installing, Finished. There is nothing to choose, so the Ready page is skipped and the
; Welcome page's Next button reads Install (see CurPageChanged below).
WizardStyle=modern dynamic
WizardImageFile=images\wizard-*.png
WizardImageFileDynamicDark=images\wizard-*.png
WizardImageBackColor=$000000
WizardImageBackColorDynamicDark=$000000
WizardSmallImageFile=images\small-*.png
WizardSmallImageFileDynamicDark=images\small-*.png
DisableWelcomePage=no
DisableReadyPage=yes
OutputBaseFilename=Welcome-{#AppVersion}-setup
Compression=lzma2/max
SolidCompression=yes
; Setup and uninstall both wait while a greeting or the Settings window is open (names in Core\AppNames.cs).
AppMutex=Local\Welcome.Greeting,Local\Welcome.Settings
CloseApplications=yes
RestartApplications=no

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Messages]
WelcomeLabel1=Say hello to Welcome
WelcomeLabel2=A greeting written by hand each time you sign in to Windows.%n%nWelcome installs for you only and needs no administrator. Nothing runs in the background: Windows starts it at sign-in, it greets you, and it closes.
; Shown only on the Welcome page here (the one page before installing), whose button reads Install.
ClickNext=Click Install to continue, or Cancel to exit Setup.
FinishedHeadingLabel=Welcome is ready
FinishedLabelNoIcons=Open Welcome to pick your words, a drawing and colours, then turn the greeting on. You'll see it the next time you sign in or unlock.
FinishedLabel=Open Welcome to pick your words, a drawing and colours, then turn the greeting on. You'll see it the next time you sign in or unlock.

[Files]
; The whole publish folder: the exe, the .NET runtime it carries, WebView2's loader and the web\ greeting pages.
Source: "{#PublishDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[InstallDelete]
; An update replaces the greeting pages wholesale, so a page removed in a newer version doesn't linger.
Type: filesandordirs; Name: "{app}\web"

[Icons]
Name: "{autoprograms}\Welcome"; Filename: "{app}\Welcome.exe"; Comment: "Choose your greeting"

[Run]
Filename: "{app}\Welcome.exe"; Description: "Open Welcome now"; Flags: postinstall nowait skipifsilent

[Code]
// Removes the greeting tasks that start this copy: the two task names Welcome registers, in the Task Scheduler
// root folder, whose single action runs exactly {app}\Welcome.exe. A task for another copy is left alone. Runs in
// the uninstaller's own process through the Task Scheduler COM object (the tasks belong to this user, so no
// elevation is needed). Path is cleared on every pass and on any error, so a task whose definition can't be read
// is never judged by the previous one's action. Tasks are deleted after the walk.
procedure RemoveGreetingTasks;
var
  Service, Folder, Task, Actions: Variant;
  App, Path: String;
  Names, Doomed: TArrayOfString;
  I: Integer;
begin
  App := ExpandConstant('{app}\Welcome.exe');
  SetArrayLength(Names, 2);
  Names[0] := 'Welcome greeting (sign-in)';
  Names[1] := 'Welcome greeting (unlock)';
  try
    Service := CreateOleObject('Schedule.Service');
    Service.Connect();
    Folder := Service.GetFolder('\');
  except
    Exit;
  end;
  SetArrayLength(Doomed, 0);
  for I := 0 to GetArrayLength(Names) - 1 do
  begin
    Path := '';
    try
      Task := Folder.GetTask(Names[I]);
      Actions := Task.Definition.Actions;
      if Actions.Count = 1 then
        Path := Actions.Item(1).Path;
    except
      Path := '';
    end;
    if (Path <> '') and (CompareText(RemoveQuotes(Path), App) = 0) then
    begin
      SetArrayLength(Doomed, GetArrayLength(Doomed) + 1);
      Doomed[GetArrayLength(Doomed) - 1] := Names[I];
    end;
  end;
  for I := 0 to GetArrayLength(Doomed) - 1 do
    try
      Folder.DeleteTask(Doomed[I], 0);
    except
    end;
end;

// The Ready page is skipped, so the Welcome page is the last one before installing: its button says Install
// (DisableReadyPage leaves the caption to [Code]; jrsoftware.org/ishelp/topic_setup_disablereadypage.htm).
procedure CurPageChanged(CurPageID: Integer);
begin
  if CurPageID = wpWelcome then
    WizardForm.NextButton.Caption := SetupMessage(msgButtonInstall)
  else if CurPageID = wpFinished then
    WizardForm.NextButton.Caption := SetupMessage(msgButtonFinish)
  else
    WizardForm.NextButton.Caption := SetupMessage(msgButtonNext);
end;

// Before any file goes, so Windows never starts a missing exe at the next sign-in. Settings in
// %LOCALAPPDATA%\Welcome are kept, so a reinstall picks up the same greeting.
procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
begin
  if CurUninstallStep = usUninstall then
    RemoveGreetingTasks;
end;
