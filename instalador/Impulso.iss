; Instalador do Impulso v12.0 (Inno Setup 6)
; Compilar no Windows: abrir este arquivo no Inno Setup Compiler e clicar em Compile,
; ou pela linha de comando:  ISCC.exe Impulso.iss
; Espera o executável em ..\Impulso.exe (raiz do repositório) e o ícone em ..\src\app.ico.
; Gera: instalador\saida\Impulso-v12.0-instalador.exe
; No GitHub Actions (.github\workflows\release.yml) os caminhos são passados
; por /DOrigemExe=... /DIconeOrigem=... sem precisar editar este arquivo.

#define NomeApp "Impulso"
#define VersaoApp "12.0"
#define EditorApp "Gabriel Cerquiaro Camargo"
#define ExeApp "Impulso.exe"
#ifndef OrigemExe
  #define OrigemExe "..\Impulso.exe"
#endif
#ifndef IconeOrigem
  #define IconeOrigem "..\src\app.ico"
#endif

[Setup]
; AppId fixo: não mudar entre versões (é o que identifica o programa instalado)
AppId={{1FC1FFE0-4910-42E8-8490-9D75C12623C0}
AppName={#NomeApp}
AppVersion={#VersaoApp}
AppVerName={#NomeApp} v{#VersaoApp}
AppPublisher={#EditorApp}
AppPublisherURL=https://github.com/yG4BO/impulso-otimizador
AppSupportURL=https://github.com/yG4BO/impulso-otimizador/issues
AppUpdatesURL=https://github.com/yG4BO/impulso-otimizador/releases
VersionInfoVersion=12.0.0.0
DefaultDirName={autopf}\Impulso
DefaultGroupName={#NomeApp}
DisableProgramGroupPage=yes
LicenseFile=LEIA-ME.txt
OutputDir=saida
OutputBaseFilename=Impulso-v12.0-instalador
SetupIconFile={#IconeOrigem}
UninstallDisplayIcon={app}\{#ExeApp}
UninstallDisplayName={#NomeApp} v{#VersaoApp}
Compression=lzma2/ultra64
SolidCompression=yes
WizardStyle=modern
ShowLanguageDialog=no
CloseApplications=yes
RestartApplications=no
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
Source: "{#OrigemExe}"; DestDir: "{app}"; DestName: "{#ExeApp}"; Flags: ignoreversion

[Icons]
Name: "{group}\{#NomeApp}"; Filename: "{app}\{#ExeApp}"
Name: "{group}\Desinstalar {#NomeApp}"; Filename: "{uninstallexe}"
Name: "{autodesktop}\{#NomeApp}"; Filename: "{app}\{#ExeApp}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#ExeApp}"; Description: "Abrir o {#NomeApp} agora"; Flags: nowait postinstall skipifsilent

; Observação: a desinstalação NÃO apaga %AppData%\Impulso
; (configuração e histórico de ações ficam para uma futura reinstalação).
; Para apagar tudo, exclua essa pasta manualmente depois de desinstalar.
