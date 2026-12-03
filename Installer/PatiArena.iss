; Pati Arena — Windows kurulum dosyası (Inno Setup 6).
; Önce Unity'den Windows derlemesi alınır (Builds/Windows), sonra:
;   ISCC.exe Installer\PatiArena.iss   →   Builds\Installer\PatiArena_Setup.exe

#define AppName "Pati Arena"
#define AppVersion "1.0"
#define AppExe "PatiPatlatma.exe"
#define BuildDir "..\Builds\Windows"

[Setup]
AppId={{EDF1A6EC-731F-4FDE-AFF0-88C01F450253}
AppName={#AppName}
AppVersion={#AppVersion}
AppPublisher=Pati Patlatma ekibi
DefaultDirName={autopf}\{#AppName}
DefaultGroupName={#AppName}
DisableProgramGroupPage=yes
OutputDir=..\Builds\Installer
OutputBaseFilename=PatiArena_Setup
SetupIconFile=PatiArena.ico
UninstallDisplayIcon={app}\{#AppExe}
UninstallDisplayName={#AppName}
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
; Güvenlik duvarı kuralı için yönetici izni gerekir.
PrivilegesRequired=admin
; Komut satırından /CURRENTUSER ile yönetici izni olmadan da kurulabilir (güvenlik duvarı kuralı o zaman eklenmez).
PrivilegesRequiredOverridesAllowed=commandline

[Languages]
Name: "turkish"; MessagesFile: "compiler:Languages\Turkish.isl"

[Tasks]
Name: "desktopicon"; Description: "Masaüstüne kısayol koy"; GroupDescription: "Kısayollar:"

[Files]
Source: "{#BuildDir}\*"; DestDir: "{app}"; Excludes: "*DontShip*"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
; Kısayollar oyunu explorer üzerinden açar: Unity oynatıcısı doğrudan .lnk ile (STARTF_TITLEISLINKNAME) açılınca
; Windows.Gaming.Input başlatılırken gizli pencerede takılıyor. Explorer ile açmak exe'ye çift tıklamakla aynıdır.
Name: "{group}\{#AppName}"; Filename: "{win}\explorer.exe"; Parameters: """{app}\{#AppExe}"""; WorkingDir: "{app}"; IconFilename: "{app}\{#AppExe}"
Name: "{group}\{#AppName} kaldır"; Filename: "{uninstallexe}"
Name: "{autodesktop}\{#AppName}"; Filename: "{win}\explorer.exe"; Parameters: """{app}\{#AppExe}"""; WorkingDir: "{app}"; IconFilename: "{app}\{#AppExe}"; Tasks: desktopicon

[Run]
; LAN (TCP 7777 oda, UDP 7778 "Aynı ağ" keşfi) için güvenlik duvarı izni; oyun açılınca ayrıca sorulmaz.
Filename: "{sys}\netsh.exe"; Parameters: "advfirewall firewall add rule name=""{#AppName}"" dir=in action=allow program=""{app}\{#AppExe}"" enable=yes profile=private,domain"; Flags: runhidden; StatusMsg: "Ağ izni ekleniyor..."
Filename: "{app}\{#AppExe}"; Description: "{#AppName} oyununu başlat"; Flags: nowait postinstall skipifsilent

[UninstallRun]
Filename: "{sys}\netsh.exe"; Parameters: "advfirewall firewall delete rule name=""{#AppName}"""; Flags: runhidden; RunOnceId: "RemoveFirewallRule"
