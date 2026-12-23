; Windows setup of Ares (Inno Setup 7). Built by Setup/Release.proj:
;   dotnet msbuild Setup/Release.proj -t:Windows
; which passes AppVersion, SourceDir (the self-contained publish folder, win-x64),
; RepoDir and, when signing, Sign and the sign tool "signscript".

#ifndef AppVersion
  #error AppVersion must be defined (/DAppVersion=x.y.z)
#endif
#ifndef SourceDir
  #error SourceDir must be defined (/DSourceDir=<publish folder>)
#endif
#ifndef RepoDir
  #define RepoDir ".."
#endif

#define AppName "Ares"
#define AppPublisher "Jörg Rüdenauer"
#define AppURL "https://github.com/JoergRue/Ares"

; files that only the Editor needs (the Player and command line player don't load them)
#define EditorOnly "Ares.Editor*,Ares.TagsImport*,Dock.*,Avalonia.Controls.DataGrid.dll,Semi.Avalonia.DataGrid.dll,Semi.Avalonia.Dock.dll,chromaprint.dll,ChromaprintLicence.txt,FfmpegLicence.txt,TipsOfTheDay*.xml,\plugins"

[Setup]
; same AppId as the setups of Ares 3.x and earlier: the new version replaces the old one
AppId={{1BF62B6B-F82D-4337-87CB-E8B246F8024D}
AppName={#AppName}
AppVersion={#AppVersion}
AppVerName={#AppName} {#AppVersion}
AppPublisher={#AppPublisher}
AppPublisherURL={#AppURL}
AppSupportURL={#AppURL}/issues
AppUpdatesURL={#AppURL}/releases
DefaultDirName={autopf}\{#AppName}
DefaultGroupName={#AppName}
; install for all users (administrator) or only for the current user
PrivilegesRequired=admin
PrivilegesRequiredOverridesAllowed=dialog
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0
OutputBaseFilename=Ares-{#AppVersion}-Setup
SetupIconFile={#RepoDir}\Ares.ico
UninstallDisplayIcon={app}\Ares.Player.exe
UninstallDisplayName={#AppName} {#AppVersion}
WizardStyle=modern
Compression=lzma2/max
SolidCompression=yes
ChangesAssociations=yes
CloseApplications=yes
#ifdef Sign
SignTool=signscript
SignedUninstaller=yes
#endif

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"
Name: "german"; MessagesFile: "compiler:Languages\German.isl"

[Types]
Name: "Player_and_Editor"; Description: "{cm:TypePlayerAndEditor}"
Name: "Player_only"; Description: "{cm:TypePlayerOnly}"

[Components]
Name: "Player"; Description: "{cm:ComponentPlayer}"; Types: Player_and_Editor Player_only; Flags: fixed
Name: "Editor"; Description: "{cm:ComponentEditor}"; Types: Player_and_Editor

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked
Name: "firewall"; Description: "{cm:OpenFirewall}"; GroupDescription: "{cm:Network}"

[InstallDelete]
; files of Ares 3.x and earlier (.NET Framework, ServiceStack web pages, external encoders)
Type: filesandordirs; Name: "{app}\Player_Editor"

[Files]
Source: "{#SourceDir}\*"; DestDir: "{app}"; Excludes: "{#EditorOnly}"; Flags: ignoreversion recursesubdirs createallsubdirs; Components: Player
Source: "{#SourceDir}\Ares.Editor*"; DestDir: "{app}"; Flags: ignoreversion; Components: Editor
Source: "{#SourceDir}\Ares.TagsImport*"; DestDir: "{app}"; Flags: ignoreversion; Components: Editor
Source: "{#SourceDir}\de\Ares.Editor*"; DestDir: "{app}\de"; Flags: ignoreversion; Components: Editor
Source: "{#SourceDir}\de\Ares.TagsImport*"; DestDir: "{app}\de"; Flags: ignoreversion; Components: Editor
Source: "{#SourceDir}\Dock.*"; DestDir: "{app}"; Flags: ignoreversion; Components: Editor
Source: "{#SourceDir}\Avalonia.Controls.DataGrid.dll"; DestDir: "{app}"; Flags: ignoreversion; Components: Editor
Source: "{#SourceDir}\Semi.Avalonia.DataGrid.dll"; DestDir: "{app}"; Flags: ignoreversion; Components: Editor
Source: "{#SourceDir}\Semi.Avalonia.Dock.dll"; DestDir: "{app}"; Flags: ignoreversion; Components: Editor
Source: "{#SourceDir}\chromaprint.dll"; DestDir: "{app}"; Flags: ignoreversion; Components: Editor
Source: "{#SourceDir}\ChromaprintLicence.txt"; DestDir: "{app}"; Flags: ignoreversion; Components: Editor
Source: "{#SourceDir}\FfmpegLicence.txt"; DestDir: "{app}"; Flags: ignoreversion; Components: Editor
Source: "{#SourceDir}\TipsOfTheDay*.xml"; DestDir: "{app}"; Flags: ignoreversion; Components: Editor
Source: "{#SourceDir}\plugins\*"; DestDir: "{app}\plugins"; Flags: ignoreversion recursesubdirs createallsubdirs; Components: Editor

[Icons]
Name: "{group}\{#AppName} Editor"; Filename: "{app}\Ares.Editor.exe"; Components: Editor
Name: "{group}\{#AppName} Player"; Filename: "{app}\Ares.Player.exe"; Components: Player
Name: "{autodesktop}\{#AppName} Editor"; Filename: "{app}\Ares.Editor.exe"; Components: Editor; Tasks: desktopicon
Name: "{autodesktop}\{#AppName} Player"; Filename: "{app}\Ares.Player.exe"; Components: Player; Tasks: desktopicon

[Registry]
; project files (.ares) and packed projects (.apkg) open in the Editor, or in the Player without Editor
Root: HKA; Subkey: "Software\Classes\.ares"; ValueType: string; ValueName: ""; ValueData: "AresProject"; Flags: uninsdeletevalue uninsdeletekeyifempty
Root: HKA; Subkey: "Software\Classes\AresProject"; ValueType: string; ValueName: ""; ValueData: "{cm:ProjectFile}"; Flags: uninsdeletekey
Root: HKA; Subkey: "Software\Classes\AresProject\DefaultIcon"; ValueType: string; ValueName: ""; ValueData: "{app}\Ares.Player.exe,0"
Root: HKA; Subkey: "Software\Classes\AresProject\shell\open\command"; ValueType: string; ValueName: ""; ValueData: """{app}\Ares.Editor.exe"" ""%1"""; Components: Editor
Root: HKA; Subkey: "Software\Classes\AresProject\shell\open\command"; ValueType: string; ValueName: ""; ValueData: """{app}\Ares.Player.exe"" ""%1"""; Components: not Editor
Root: HKA; Subkey: "Software\Classes\.apkg"; ValueType: string; ValueName: ""; ValueData: "AresPackedProject"; Flags: uninsdeletevalue uninsdeletekeyifempty
Root: HKA; Subkey: "Software\Classes\AresPackedProject"; ValueType: string; ValueName: ""; ValueData: "{cm:PackedProjectFile}"; Flags: uninsdeletekey
Root: HKA; Subkey: "Software\Classes\AresPackedProject\DefaultIcon"; ValueType: string; ValueName: ""; ValueData: "{app}\Ares.Player.exe,0"
Root: HKA; Subkey: "Software\Classes\AresPackedProject\shell\open\command"; ValueType: string; ValueName: ""; ValueData: """{app}\Ares.Editor.exe"" ""%1"""; Components: Editor
Root: HKA; Subkey: "Software\Classes\AresPackedProject\shell\open\command"; ValueType: string; ValueName: ""; ValueData: """{app}\Ares.Player.exe"" ""%1"""; Components: not Editor

[Run]
; firewall rule for the web controller port; Ares.WinSecurity asks for administrator rights itself
Filename: "{app}\Ares.WinSecurity.exe"; Parameters: "AddPort"; WorkingDir: "{app}"; StatusMsg: "{cm:OpenFirewall}"; Flags: shellexec waituntilterminated runhidden; Tasks: firewall
Filename: "{app}\Ares.Editor.exe"; Description: "{cm:LaunchProgram,Ares Editor}"; Flags: nowait postinstall skipifsilent; Components: Editor
Filename: "{app}\Ares.Player.exe"; Description: "{cm:LaunchProgram,Ares Player}"; Flags: nowait postinstall skipifsilent; Components: not Editor

[UninstallRun]
Filename: "{app}\Ares.WinSecurity.exe"; Parameters: "RemovePort"; WorkingDir: "{app}"; Flags: shellexec waituntilterminated runhidden; RunOnceId: "RemoveFirewallRule"; Tasks: firewall

[CustomMessages]
english.TypePlayerAndEditor=Editor and Player
german.TypePlayerAndEditor=Editor und Player
english.TypePlayerOnly=Player only
german.TypePlayerOnly=Nur Player
english.ComponentPlayer=Player (with command line player and web controller)
german.ComponentPlayer=Player (mit Kommandozeilen-Player und Web-Controller)
english.ComponentEditor=Editor
german.ComponentEditor=Editor
english.Network=Network:
german.Network=Netzwerk:
english.OpenFirewall=Allow the web controller through the Windows firewall
german.OpenFirewall=Web-Controller in der Windows-Firewall freigeben
english.ProjectFile=Ares Project
german.ProjectFile=Ares-Projekt
english.PackedProjectFile=Ares Packed Project
german.PackedProjectFile=Gepacktes Ares-Projekt
