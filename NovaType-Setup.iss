#define MyAppName "NovaType"
#define MyAppVersion "2.0.2"
#define MyAppPublisher "Novagen"
#define MyAppURL "https://novagenvpn.com"
#define MyAppExeName "NovaType.exe"

[Setup]
AppId={{8F3B12A4-5E71-4C9E-9A2B-4E1F8A7C3D55}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppPublisher={#MyAppPublisher}
AppPublisherURL={#MyAppURL}
AppSupportURL={#MyAppURL}
AppUpdatesURL={#MyAppURL}
DefaultDirName={localappdata}\Programs\{#MyAppName}
DefaultGroupName={#MyAppName}
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
OutputDir=c:\Users\HESHAN SATHYANGA\Documents\novatype\dist
OutputBaseFilename=NovaType-Setup
SetupIconFile=c:\Users\HESHAN SATHYANGA\Documents\novatype\novatype.ico
UninstallDisplayIcon={app}\{#MyAppExeName}
WizardStyle=modern
WizardImageFile=c:\Users\HESHAN SATHYANGA\Documents\novatype\wizard_side.bmp
WizardSmallImageFile=c:\Users\HESHAN SATHYANGA\Documents\novatype\wizard_small.bmp
Compression=lzma2/ultra64
SolidCompression=yes
CloseApplications=yes
AppMutex=NovaType_SingleInstance_Mutex
VersionInfoVersion=2.0.2.0
VersionInfoProductName=NovaType Sinhala Singlish Engine
VersionInfoCompany=Novagen

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "Create a &Desktop shortcut"; GroupDescription: "Additional options:"
Name: "startupicon"; Description: "Run NovaType automatically when &Windows starts"; GroupDescription: "Additional options:"

[Files]
Source: "c:\Users\HESHAN SATHYANGA\Documents\novatype\NovaType.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "c:\Users\HESHAN SATHYANGA\Documents\novatype\novatype.ico"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{autoprograms}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; IconFilename: "{app}\novatype.ico"; Comment: "Fast Offline Sinhala Singlish Typing (Ctrl+Shift+S)"
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; IconFilename: "{app}\novatype.ico"; Comment: "Fast Offline Sinhala Singlish Typing (Ctrl+Shift+S)"; Tasks: desktopicon

[Registry]
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: string; ValueName: "NovaType"; ValueData: """{app}\{#MyAppExeName}"""; Flags: uninsdeletevalue; Tasks: startupicon

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "Launch {#MyAppName} now"; Flags: nowait postinstall skipifsilent

[UninstallRun]
Filename: "taskkill.exe"; Parameters: "/IM NovaType.exe /F"; Flags: runhidden; RunOnceId: "KillNovaType"
