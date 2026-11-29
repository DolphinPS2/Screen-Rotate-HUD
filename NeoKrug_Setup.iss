[Setup]
AppId={{8F4C2E19-3A7B-4D1E-9C8A-558682DE1D4C}
AppName=НеоКруг — Поворот экрана
AppVersion=3.4.3
AppPublisher=Dolphin_PS2
AppPublisherURL=https://github.com
DefaultDirName={autopf}\NeoKrug
DefaultGroupName=НеоКруг — Поворот экрана
AllowNoIcons=yes
OutputDir=Release
OutputBaseFilename=NeoKrug_Setup_v3.4.3
SetupIconFile=app.ico
UninstallDisplayIcon={app}\NeoKrug.exe
Compression=lzma2/ultra64
SolidCompression=yes
WizardStyle=modern
PrivilegesRequired=lowest

[Languages]
Name: "russian"; MessagesFile: "compiler:Languages\Russian.isl"
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"
Name: "autostart"; Description: "Запускать НеоКруг автоматически при входе в Windows"; GroupDescription: "Дополнительно:"; Flags: unchecked

[Files]
Source: "Release\NeoKrug.exe"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{group}\НеоКруг — Поворот экрана"; Filename: "{app}\NeoKrug.exe"
Name: "{group}\Удалить НеоКруг"; Filename: "{uninstallexe}"
Name: "{autodesktop}\НеоКруг — Поворот экрана"; Filename: "{app}\NeoKrug.exe"; Tasks: desktopicon

[Registry]
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: string; ValueName: "NeoKrugHUD"; ValueData: """{app}\NeoKrug.exe"""; Flags: uninsdeletevalue; Tasks: autostart

[Run]
Filename: "{app}\NeoKrug.exe"; Description: "{cm:LaunchProgram,НеоКруг — Поворот экрана}"; Flags: nowait postinstall skipifsilent
