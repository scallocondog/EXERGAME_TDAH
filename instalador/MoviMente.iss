; Instalador de MoviMente para Windows (docs/build-windows.md).
; Empaqueta unity/Builds/Windows, que arma el menú "MoviMente > Construir para Windows"
; de Unity: el juego y, en servidor/, el servidor de salas con su propio Node.
; Se compila con instalador/construir.ps1 o con: ISCC.exe /DAppVersion=0.1.0 MoviMente.iss

#ifndef AppVersion
  #define AppVersion "0.1.0"
#endif
#define AppName "MoviMente"
#define AppExe "MoviMente.exe"
#define Publisher "Kinesis"
#define BuildDir "..\unity\Builds\Windows"
#define FirewallRule "MoviMente (mando)"

[Setup]
AppId={{33D7285D-632E-49CB-AE9A-9B8353C56C50}
AppName={#AppName}
AppVersion={#AppVersion}
AppPublisher={#Publisher}
DefaultDirName={autopf}\{#AppName}
DefaultGroupName={#AppName}
DisableProgramGroupPage=yes
; Hace falta administrador para la regla del firewall: sin ella el celular no llega a la PC.
PrivilegesRequired=admin
; Lo único por usuario es borrar el certificado y el log al desinstalar. Si quien
; desinstala eleva con otra cuenta, quedan esos dos archivos: no es grave.
UsedUserAreasWarning=no
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
OutputDir=salida
OutputBaseFilename=MoviMente-Setup-{#AppVersion}
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
UninstallDisplayIcon={app}\{#AppExe}
UninstallDisplayName={#AppName}

[Languages]
Name: "spanish"; MessagesFile: "compiler:Languages\Spanish.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"

[Files]
; Las carpetas *_DoNotShip / *_ButDontShipItWithYourGame las deja Unity para depurar: no van.
Source: "{#BuildDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs; \
  Excludes: "*_BurstDebugInformation_DoNotShip,*_BackUpThisFolder_ButDontShipItWithYourGame"
Source: "licencias\*"; DestDir: "{app}\licencias"; Flags: ignoreversion

[Icons]
Name: "{autoprograms}\{#AppName}"; Filename: "{app}\{#AppExe}"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\{#AppExe}"; Tasks: desktopicon

[Run]
; El celular entra a la página del mando por el puerto 3443 de esta PC. Windows suele
; marcar el Wi-Fi como red pública: con una regla solo para redes privadas, el celular
; no conecta y nadie se entera. Primero se borra la de una instalación anterior.
Filename: "{sys}\netsh.exe"; Parameters: "advfirewall firewall delete rule name=""{#FirewallRule}"""; \
  Flags: runhidden; StatusMsg: "Preparando el firewall para el mando..."
Filename: "{sys}\netsh.exe"; \
  Parameters: "advfirewall firewall add rule name=""{#FirewallRule}"" dir=in action=allow program=""{app}\servidor\node\node.exe"" protocol=TCP localport=3443 profile=private,public enable=yes"; \
  Flags: runhidden; StatusMsg: "Abriendo el puerto del mando en el firewall..."
Filename: "{app}\{#AppExe}"; Description: "{cm:LaunchProgram,{#AppName}}"; Flags: nowait postinstall skipifsilent

[UninstallRun]
Filename: "{sys}\netsh.exe"; Parameters: "advfirewall firewall delete rule name=""{#FirewallRule}"""; \
  Flags: runhidden; RunOnceId: "QuitarReglaFirewall"

[UninstallDelete]
; Certificado y log del servidor; los puntajes (registro de Windows) se quedan.
Type: filesandordirs; Name: "{localappdata}\MoviMente\certs"
Type: files; Name: "{localappdata}\MoviMente\servidor.log"
