#ifndef AppSource
#error AppSource requerido
#endif
#ifndef InstallerOutput
#error InstallerOutput requerido
#endif
[Setup]
AppId={{98DA1901-F1D1-4F09-B18F-0FB8B44AE882}
AppName=RI POS SaaS
AppVersion=0.2.0
AppPublisher=RI POS
DefaultDirName={localappdata}\Programs\CarniceriasPOSSaaS
DefaultGroupName=RI POS SaaS
PrivilegesRequired=lowest
MinVersion=10.0
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
OutputDir={#InstallerOutput}
OutputBaseFilename=Carnicerias-POS-SaaS-0.2.0-Setup
Compression=lzma2/fast
SolidCompression=yes
WizardStyle=modern
DisableProgramGroupPage=yes
UninstallDisplayIcon={app}\CarniceriasPOS.exe
CloseApplications=no
RestartApplications=no
SetupLogging=yes
[Languages]
Name: "spanish"; MessagesFile: "compiler:Languages\Spanish.isl"
[Tasks]
Name: "desktopicon"; Description: "Crear acceso directo en el escritorio"; Flags: checkedonce
[Files]
Source: "{#AppSource}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs
[Icons]
Name: "{group}\RI POS SaaS"; Filename: "{app}\CarniceriasPOS.exe"
Name: "{autodesktop}\RI POS SaaS"; Filename: "{app}\CarniceriasPOS.exe"; Tasks: desktopicon
[Run]
Filename: "{app}\CarniceriasPOS.exe"; Description: "Configurar y abrir RI POS"; Flags: nowait postinstall skipifsilent
