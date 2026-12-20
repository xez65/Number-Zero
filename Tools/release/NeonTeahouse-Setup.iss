#ifndef AppVersion
  #define AppVersion "1.2"
#endif
#ifndef SourceDir
  #define SourceDir "..\..\deliverables\NeonTeahouse-Windows-x64-v1.2"
#endif
#ifndef OutputDir
  #define OutputDir "..\..\deliverables\v1.2-release"
#endif

[Setup]
AppId={{7D9E4C1A-43F2-4B7E-9A84-26E5B0E9A112}
AppName=代号零 长安茶忆录
AppVersion={#AppVersion}
AppVerName=代号零 长安茶忆录 v{#AppVersion}
AppPublisher=NeonTeahouse
AppPublisherURL=https://github.com/xez65/Number-Zero
AppSupportURL=https://github.com/xez65/Number-Zero/releases
DefaultDirName={autopf}\NeonTeahouse
DefaultGroupName=代号零 长安茶忆录
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
PrivilegesRequiredOverridesAllowed=dialog
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
SetupIconFile=NeonTeahouse.ico
UninstallDisplayIcon={app}\NeonTeahouse.exe
UninstallDisplayName=代号零 长安茶忆录 v{#AppVersion}
OutputDir={#OutputDir}
OutputBaseFilename=NeonTeahouse-Windows-x64-v{#AppVersion}-Setup
Compression=lzma2/fast
SolidCompression=no
WizardStyle=modern
CloseApplications=yes

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "创建桌面快捷方式 / Create Desktop Shortcut"; GroupDescription: "附加任务 / Additional Shortcuts:"

[Files]
Source: "{#SourceDir}\*"; DestDir: "{app}"; Excludes: "build-summary.json,*DoNotShip*"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\代号零 长安茶忆录"; Filename: "{app}\NeonTeahouse.exe"; WorkingDir: "{app}"; IconFilename: "{app}\NeonTeahouse.exe"; Comment: "《代号零 长安茶忆录》"
Name: "{group}\卸载 代号零 长安茶忆录"; Filename: "{uninstallexe}"
Name: "{autodesktop}\代号零 长安茶忆录"; Filename: "{app}\NeonTeahouse.exe"; WorkingDir: "{app}"; IconFilename: "{app}\NeonTeahouse.exe"; Comment: "《代号零 长安茶忆录》"; Tasks: desktopicon

[Run]
Filename: "{app}\NeonTeahouse.exe"; Description: "启动《代号零 长安茶忆录》 / Launch Game"; Flags: nowait postinstall skipifsilent
