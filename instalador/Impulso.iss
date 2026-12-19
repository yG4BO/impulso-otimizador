; Instalador do Impulso v10.0 (Inno Setup 6)
; Compilar no Windows: abrir este arquivo no Inno Setup Compiler e clicar em Compile,
; ou pela linha de comando:  ISCC.exe Impulso.iss
; Espera o executável em ..\Impulso.exe (pasta acima desta).
; Gera: instalador\saida\Impulso-v10-instalador.exe

#define NomeApp "Impulso"
#define VersaoApp "10.0"
#define EditorApp "Gabriel Cerquiaro Camargo"
#define ExeApp "Impulso.exe"

[Setup]
; AppId fixo: não mudar entre versões (é o que identifica o programa instalado)
AppId={{1FC1FFE0-4910-42E8-8490-9D75C12623C0}
AppName={#NomeApp}
AppVersion={#VersaoApp}
AppVerName={#NomeApp} v{#VersaoApp}
AppPublisher={#EditorApp}
DefaultDirName={autopf}\Impulso
DefaultGroupName={#NomeApp}
DisableProgramGroupPage=yes
LicenseFile=LEIA-ME.txt
OutputDir=saida
OutputBaseFilename=Impulso-v10-instalador
SetupIconFile=..\app\app.ico
UninstallDisplayIcon={app}\{#ExeApp}
Compression=lzma2/ultra64
SolidCompression=yes
WizardStyle=modern
; O programa pede administrador (mexe em registro/serviços do Windows)
PrivilegesRequired=admin
; Somente Windows 64 bits (o exe é win-x64 self-contained)
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0

[Languages]
Name: "brazilianportuguese"; MessagesFile: "compiler:Languages\BrazilianPortuguese.isl"

[Tasks]
Name: "desktopicon"; Description: "Criar atalho na Área de Trabalho"; GroupDescription: "Atalhos:"; Flags: unchecked

[Files]
Source: "..\{#ExeApp}"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{group}\{#NomeApp}"; Filename: "{app}\{#ExeApp}"
Name: "{group}\Desinstalar {#NomeApp}"; Filename: "{uninstallexe}"
Name: "{autodesktop}\{#NomeApp}"; Filename: "{app}\{#ExeApp}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#ExeApp}"; Description: "Abrir o {#NomeApp} agora"; Flags: nowait postinstall skipifsilent

; Observação: a desinstalação NÃO apaga %AppData%\Impulso
; (configuração e histórico de ações ficam para uma futura reinstalação).
; Para apagar tudo, exclua essa pasta manualmente depois de desinstalar.
