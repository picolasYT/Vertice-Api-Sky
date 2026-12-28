[Setup]
AppId=VerticeSky2
AppName=Vertice Sky
AppVersion=2.1.0
AppPublisher=Vertice
AppPublisherURL=https://github.com/picolasYT/Vertice-Api-Sky
DefaultDirName={localappdata}\Programs\Vertice Sky
DefaultGroupName=Vertice Sky
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
OutputDir=.
OutputBaseFilename=VerticeSky-Setup
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
UninstallDisplayIcon={app}\VerticeSky.exe
CloseApplications=yes
RestartApplications=no

[Languages]
Name: "spanish"; MessagesFile: "compiler:Languages\Spanish.isl"
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "Crear acceso directo en el escritorio"; GroupDescription: "Accesos directos:"

[Files]
Source: "publish\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autoprograms}\Vertice Sky"; Filename: "{app}\VerticeSky.exe"; WorkingDir: "{app}"
Name: "{autodesktop}\Vertice Sky"; Filename: "{app}\VerticeSky.exe"; WorkingDir: "{app}"; Tasks: desktopicon

[Run]
Filename: "{app}\VerticeSky.exe"; Description: "Abrir Vertice Sky"; Flags: nowait postinstall skipifsilent
