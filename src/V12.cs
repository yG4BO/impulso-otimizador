using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Impulso
{
    // ================= v12 (etapa 1): Remover apps + Benchmark =================
    // Regras mantidas: fundo solido quase-preto azulado (Cores.BG), nenhum
    // BackColor transparente sem SupportsTransparentBackColor declarado antes
    // (CaixaMarcacao/Etiqueta já fazem isso), passo a passo ao vivo via
    // IniciarOperacao/Etapa/streaming, histórico só após resultado real e
    // confirmação com previa antes de qualquer remoção. Nada aqui esvazia a
    // Lixeira nem desativa Defender/proteções: app protegido nem checkbox tem.

    // ---------- Remover apps: catálogo curado ----------
    // Selo: 0 = seguro remover, 1 = cuidado, 2 = não remover (protegido).
    class V12_AppCurado
    {
        public string Padrao = ""; // nome do pacote exato, ou prefixo terminado em *
        public string Nome = "";
        public string Desc = "";
        public int Selo = 1;
    }

    class V12_AppDetectado
    {
        public string NomePacote = "";    // ex.: Microsoft.BingNews
        public string PacoteCompleto = ""; // PackageFullName (o que o Remove-AppxPackage recebe)
        public string Nome = "";           // nome amigavel PT-BR
        public string Desc = "";
        public int Selo = 1;
        public bool Desconhecido = false;
    }

    static class V12_CatalogoApps
    {
        public const int Seguro = 0, Cuidado = 1, Protegido = 2;

        static V12_AppCurado A(string padrão, string nome, string desc, int selo) =>
            new V12_AppCurado { Padrao = padrão, Nome = nome, Desc = desc, Selo = selo };

        // Lista curada a mão. Na dúvida entre seguro e cuidado, fica cuidado:
        // quem decide e você, com a descrição na frente.
        public static readonly List<V12_AppCurado> Itens = new List<V12_AppCurado>
        {
            // ----- protegidos: nunca removiveis (sem checkbox) -----
            A("Microsoft.WindowsStore", "Microsoft Store",
                "A loja oficial do Windows. Sem ela não da para reinstalar os outros apps.", Protegido),
            A("Microsoft.StorePurchaseApp", "Compras da Microsoft Store",
                "Parte interna do sistema de compras da Store.", Protegido),
            A("Microsoft.SecHealthUI", "Segurança do Windows (Defender)",
                "A tela do antivírus Defender e das proteções do Windows. Nunca remover.", Protegido),
            A("Microsoft.Windows.ShellExperienceHost", "Shell do Windows",
                "Menu Iniciar, notificações e central de ações. O Windows quebra sem ele.", Protegido),
            A("Microsoft.Windows.StartMenuExperienceHost", "Menu Iniciar",
                "O próprio menu Iniciar do Windows 11.", Protegido),
            A("Microsoft.DesktopAppInstaller", "Instalador de Aplicativos (winget)",
                "É o winget que a tela Instalar Apps do Impulso usa. Remover quebraria isso.", Protegido),
            A("Microsoft.UI.Xaml.*", "Framework de interface (UI.Xaml)",
                "Biblioteca que varios apps do Windows usam para desenhar a tela.", Protegido),
            A("Microsoft.VCLibs.*", "Framework VCLibs",
                "Biblioteca do Visual C++ que varios apps e jogos usam.", Protegido),
            A("Microsoft.NET.Native.*", "Framework .NET Native",
                "Biblioteca que apps da Store usam para rodar.", Protegido),
            A("Microsoft.WindowsAppRuntime.*", "Windows App Runtime",
                "Base de varios apps novos do Windows.", Protegido),
            A("Microsoft.WinAppRuntime.*", "Windows App Runtime",
                "Base de varios apps novos do Windows.", Protegido),
            A("MicrosoftCorporationII.WinAppRuntime.*", "Windows App Runtime",
                "Base de varios apps novos do Windows.", Protegido),
            A("Microsoft.Services.Store.Engagement", "Serviços da Store",
                "Componente interno de comunicação com a Microsoft Store.", Protegido),
            A("Microsoft.HEVCVideoExtension", "Codec de vídeo HEVC (H.265)",
                "Codec essencial: sem ele, vídeos e gravações em H.265 não abrem.", Protegido),
            A("Microsoft.VP9VideoExtensions", "Codec de vídeo VP9",
                "Codec usado por vídeos da web e alguns apps.", Protegido),
            A("Microsoft.WebMediaExtensions", "Codecs Web Media",
                "Codecs de áudio/vídeo usados por apps e navegador.", Protegido),
            A("Microsoft.WebpImageExtension", "Codec de imagem WebP",
                "Faz o Windows abrir imagens .webp.", Protegido),
            A("Microsoft.HEIFImageExtension", "Codec de imagem HEIF",
                "Faz o Windows abrir fotos HEIC/HEIF (padrão do iPhone).", Protegido),
            A("Microsoft.AV1VideoExtension", "Codec de vídeo AV1",
                "Codec de vídeo moderno usado por streaming e apps.", Protegido),
            A("Microsoft.MPEG2VideoExtension", "Codec de vídeo MPEG-2",
                "Codec de vídeos antigos e alguns arquivos de TV/DVD.", Protegido),
            A("Microsoft.RawImageExtension", "Codec de foto RAW",
                "Faz o Windows abrir fotos RAW de câmera.", Protegido),
            A("Microsoft.AAD.BrokerPlugin", "Login de conta Microsoft",
                "Componente interno de login da conta Microsoft.", Protegido),
            A("Microsoft.AccountsControl", "Controle de contas",
                "Componente interno das telas de conta do Windows.", Protegido),
            A("Microsoft.LockApp", "Tela de bloqueio",
                "A tela de bloqueio do Windows.", Protegido),
            A("Microsoft.CredDialogHost", "Janela de senha do sistema",
                "Componente interno que pede senha/credenciais.", Protegido),
            A("Microsoft.Win32WebViewHost", "WebView do sistema",
                "Componente interno que mostra paginas dentro de telas do Windows.", Protegido),
            A("Microsoft.ECApp", "Componente do sistema (ECApp)",
                "Componente interno do Windows.", Protegido),
            A("Microsoft.AsyncTextService", "Servico de texto do sistema",
                "Componente interno de digitação/teclado.", Protegido),
            A("Microsoft.BioEnrollment", "Windows Hello (biometria)",
                "Cadastro de digital/rosto do Windows Hello.", Protegido),
            A("Microsoft.Windows.CloudExperienceHost", "Telas de configuração do Windows",
                "Componente interno das telas de boas-vindas/configuração.", Protegido),
            A("Microsoft.Windows.ContentDeliveryManager", "Entrega de conteúdo do Windows",
                "Componente interno (sugestões e conteúdo do sistema).", Protegido),
            A("Microsoft.Windows.OOBE*", "Configuracao inicial do Windows",
                "Componente interno da primeira configuração do PC.", Protegido),
            A("Windows.CBSPreview", "Componente do sistema (CBS)",
                "Componente interno do Windows.", Protegido),
            A("Microsoft.XboxGameCallableUI", "Interface de login Xbox",
                "Tela interna de login Xbox que jogos chamam.", Protegido),
            A("MicrosoftWindows.*", "Componente do Windows",
                "Parte interna do Windows 11 (menu, busca, explorador). Não remover.", Protegido),

            // ----- seguro remover -----
            A("Microsoft.BingNews", "Noticias (Bing)",
                "App de noticias da Microsoft. Não afeta o resto do Windows.", Seguro),
            A("Microsoft.BingWeather", "Clima (Bing)",
                "App de previsao do tempo da Microsoft.", Seguro),
            A("Microsoft.BingFinance", "Finanças (Bing)",
                "App de cotações e financas da Microsoft.", Seguro),
            A("Microsoft.BingSports", "Esportes (Bing)",
                "App de esportes da Microsoft.", Seguro),
            A("Microsoft.BingTranslator", "Tradutor (Bing)",
                "App de tradução da Microsoft.", Seguro),
            A("Microsoft.GetHelp", "Obter Ajuda",
                "App de suporte da Microsoft que quase ninguem abre.", Seguro),
            A("Microsoft.Getstarted", "Dicas do Windows",
                "App de dicas e sugestões do Windows.", Seguro),
            A("Microsoft.WindowsFeedbackHub", "Hub de Comentarios",
                "App para enviar comentarios para a Microsoft.", Seguro),
            A("Microsoft.MicrosoftSolitaireCollection", "Paciência (Solitaire)",
                "Jogos de cartas da Microsoft, com anúncios.", Seguro),
            A("Microsoft.MicrosoftOfficeHub", "Microsoft 365 (Office)",
                "Vitrine do Office/Microsoft 365. Não e o Word/Excel de verdade.", Seguro),
            A("Microsoft.People", "Pessoas",
                "App de contatos da Microsoft.", Seguro),
            A("Microsoft.WindowsMaps", "Mapas",
                "App de mapas da Microsoft.", Seguro),
            A("Microsoft.Todos", "Microsoft To Do",
                "App de lista de tarefas da Microsoft.", Seguro),
            A("Microsoft.PowerAutomateDesktop", "Power Automate",
                "Automacao de tarefas da Microsoft, focada em empresa.", Seguro),
            A("Microsoft.SkypeApp", "Skype",
                "App de chamadas Skype pré-instalado.", Seguro),
            A("Clipchamp.Clipchamp", "Clipchamp",
                "Editor de vídeo da Microsoft pré-instalado.", Seguro),
            A("Microsoft.549981C3F5F10", "Cortana",
                "Assistente antiga da Microsoft, já descontinuada.", Seguro),
            A("Microsoft.Copilot", "Copilot",
                "App do assistente Copilot da Microsoft.", Seguro),
            A("Microsoft.Windows.DevHome", "Dev Home",
                "Painel para desenvolvedores da Microsoft.", Seguro),
            A("Microsoft.DevHome", "Dev Home",
                "Painel para desenvolvedores da Microsoft.", Seguro),
            A("Microsoft.Whiteboard", "Quadro de Comunicações (Whiteboard)",
                "Quadro branco digital da Microsoft.", Seguro),
            A("Microsoft.Microsoft3DViewer", "Visualizador 3D",
                "Visualizador de objetos 3D da Microsoft.", Seguro),
            A("Microsoft.Print3D", "Print 3D",
                "App de impressão 3D da Microsoft.", Seguro),
            A("Microsoft.MixedReality.Portal", "Portal de Realidade Mista",
                "Portal de headsets de realidade mista (descontinuado).", Seguro),
            A("Microsoft.Wallet", "Carteira",
                "Carteira digital antiga da Microsoft.", Seguro),
            A("Microsoft.ZuneVideo", "Filmes e TV",
                "App antigo de filmes e séries da Microsoft.", Seguro),
            A("Microsoft.WindowsSoundRecorder", "Gravador de Som",
                "Gravador de áudio simples do Windows.", Seguro),
            A("MicrosoftTeams", "Teams (pessoal, antigo)",
                "Versao pessoal antiga do Teams pre-instalada.", Seguro),

            // ----- cuidado: só remova se você não usa -----
            A("MicrosoftWindows.Client.WebExperience", "Widgets (noticias e clima)",
                "A barra de widgets com noticias/clima. Remover some com os widgets.", Cuidado),
            A("Microsoft.WidgetsPlatformRuntime", "Runtime dos Widgets",
                "Base dos widgets do Windows 11.", Cuidado),
            A("Microsoft.StartExperiencesApp", "Experiências do Iniciar",
                "Sugestoes e recomendações do menu Iniciar.", Cuidado),
            A("Microsoft.BingSearch", "Pesquisa do Bing",
                "Integra a busca do Windows com o Bing.", Cuidado),
            A("Microsoft.XboxGamingOverlay", "Xbox Game Bar",
                "A barra de jogo do Win+G (gravar, FPS, áudio). Alguns jogos pedem ela.", Cuidado),
            A("Microsoft.XboxGameOverlay", "Xbox Game Bar (antiga)",
                "Versao antiga da barra de jogo do Xbox.", Cuidado),
            A("Microsoft.XboxSpeechToTextOverlay", "Xbox: voz para texto",
                "Acessibilidade de chat de voz dos jogos Xbox.", Cuidado),
            A("Microsoft.XboxIdentityProvider", "Login Xbox",
                "Login da conta Xbox. Jogos do Xbox/Game Pass dependem dele.", Cuidado),
            A("Microsoft.Xbox.TCUI", "Interface Xbox",
                "Telas de amigos/conquistas que jogos Xbox chamam.", Cuidado),
            A("Microsoft.GamingApp", "App Xbox",
                "App Xbox (biblioteca e Game Pass). Remova só se não usa Game Pass.", Cuidado),
            A("Microsoft.GamingServices", "Serviços de Jogos (Gaming Services)",
                "Base dos jogos da Store/Game Pass. Sem ele, jogo do Game Pass não abre.", Cuidado),
            A("Microsoft.YourPhone", "Vincular ao Celular (Phone Link)",
                "Espelha notificações/fotos do celular no PC.", Cuidado),
            A("Microsoft.CrossDevice", "Cross Device (celular no PC)",
                "Recursos de conectar o celular ao PC.", Cuidado),
            A("Microsoft.Windows.CrossDevice", "Cross Device (celular no PC)",
                "Recursos de conectar o celular ao PC.", Cuidado),
            A("Microsoft.Windows.Photos", "Fotos",
                "Visualizador de fotos padrão do Windows.", Cuidado),
            A("Microsoft.Paint", "Paint",
                "O Paint clássico redesenhado.", Cuidado),
            A("Microsoft.MSPaint", "Paint (antigo/3D)",
                "Versao antiga do Paint.", Cuidado),
            A("Microsoft.ScreenSketch", "Ferramenta de Captura",
                "Print de tela com recorte (Win+Shift+S).", Cuidado),
            A("Microsoft.WindowsCalculator", "Calculadora",
                "Calculadora padrão do Windows.", Cuidado),
            A("Microsoft.WindowsCamera", "Câmera",
                "App de webcam padrão do Windows.", Cuidado),
            A("Microsoft.WindowsAlarms", "Relógio e Alarmes",
                "Alarmes, cronômetro e temporizador do Windows.", Cuidado),
            A("Microsoft.ZuneMusic", "Media Player (Música)",
                "Player de música/vídeo padrão do Windows.", Cuidado),
            A("Microsoft.WindowsNotepad", "Bloco de Notas",
                "Editor de texto simples padrão do Windows.", Cuidado),
            A("Microsoft.WindowsTerminal", "Terminal do Windows",
                "Terminal moderno (PowerShell/CMD em abas).", Cuidado),
            A("Microsoft.Office.OneNote", "OneNote",
                "Bloco de notas da Microsoft. Remova só se não usa.", Cuidado),
            A("Microsoft.MicrosoftStickyNotes", "Notas Autoadesivas",
                "Post-its do Windows. Suas notas somem da tela (ficam na conta, se sincronizadas).", Cuidado),
            A("Microsoft.OutlookForWindows", "Outlook (novo)",
                "App de e-mail novo da Microsoft. Remova só se não usa para e-mail.", Cuidado),
            A("microsoft.windowscommunicationsapps", "Email e Calendario (antigos)",
                "Apps antigos de e-mail/calendario do Windows 10.", Cuidado),
            A("MSTeams", "Teams (novo)",
                "Teams atual. Remova só se não usa para trabalho/estudo.", Cuidado),
            A("MicrosoftCorporationII.QuickAssist", "Assistência Rápida",
                "Suporte remoto da Microsoft (alguem ve sua tela com sua permissão).", Cuidado),
            A("MicrosoftCorporationII.MicrosoftFamily", "Segurança da Família",
                "Controles de família/crianças da Microsoft.", Cuidado),
            A("SpotifyAB.SpotifyMusic", "Spotify (pré-instalado)",
                "Spotify que veio instalado. Remova só se não usa ou usa o do site.", Cuidado),
        };

        // Trechos de nome que indicam componente interno do sistema, mesmo
        // fora da lista curada: viram protegido, sem checkbox.
        static readonly string[] TrechosProtegidos =
        {
            "BrokerPlugin", "ShellExperienceHost", "StartMenuExperienceHost",
            "LockApp", "CloudExperienceHost", "ContentDeliveryManager",
            "AccountsControl", "CredDialogHost", "Win32WebViewHost",
            "CapturePicker", "SecondaryTile", "PinningConfirmation",
            "PrintQueueActionCenter", "AssignedAccess", "SecureAssessment",
            "ParentalControls", "TextInputHost", "BioEnrollment",
            "CredDialog", "Apprep", "OOBE", "Client.CBS", "Client.Core",
            "FileExp", "SearchHost", "RuntimeBroker"
        };

        public static V12_AppDetectado Classificar(string nomePacote, string pacoteCompleto,
                                                   bool ehFramework, bool naoRemovivel)
        {
            V12_AppCurado? curado = null;
            foreach (var item in Itens)
            {
                if (item.Padrao.EndsWith("*"))
                {
                    string prefixo = item.Padrao.Substring(0, item.Padrao.Length - 1);
                    if (nomePacote.StartsWith(prefixo, StringComparison.OrdinalIgnoreCase))
                    { curado = item; break; }
                }
                else if (string.Equals(nomePacote, item.Padrao, StringComparison.OrdinalIgnoreCase))
                { curado = item; break; }
            }

            var app = new V12_AppDetectado {
                NomePacote = nomePacote,
                PacoteCompleto = pacoteCompleto,
                Nome = curado != null ? curado.Nome : nomePacote,
                Desc = curado != null ? curado.Desc : "",
                Selo = curado != null ? curado.Selo : Cuidado,
                Desconhecido = curado == null
            };

            // Framework ou pacote marcado pelo Windows como não removivel:
            // protegido sempre, mesmo se a lista curada dissesse outra coisa.
            if (ehFramework || naoRemovivel)
            {
                app.Selo = Protegido;
                app.Desconhecido = false;
                if (app.Desc == "")
                    app.Desc = ehFramework
                        ? "Framework/biblioteca que outros apps usam. O Impulso não remove."
                        : "O próprio Windows marca este pacote como não removivel.";
                return app;
            }

            if (curado == null)
            {
                foreach (string trecho in TrechosProtegidos)
                {
                    if (nomePacote.IndexOf(trecho, StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        app.Selo = Protegido;
                        app.Desconhecido = false;
                        app.Desc = "Componente interno do Windows. O Impulso não remove.";
                        return app;
                    }
                }
                app.Desc = "App não catalogado pelo Impulso. So remova se você sabe o que é " +
                           "(pode ser do fabricante do PC ou algo que você instalou).";
            }
            return app;
        }
    }

    partial class Janela
    {
        // ================= Remover apps pré-instalados =================
        // Detecta com Get-AppxPackage (usuário atual), cruza com a lista
        // curada e remove um a um com Remove-AppxPackage, conferindo depois
        // se o pacote sumiu de verdade. Remoção e só para o seu usuário e
        // da para reinstalar pela Microsoft Store (que é protegida aqui).
        void MontarRemoverApps()
        {
            var p = NovoPainel("Remover apps",
                "Apps que já vieram com o Windows, com selo de segurança. Protegido não tem caixa de seleção. Reversão: reinstalar pela Microsoft Store.");
            var detectados = new List<V12_AppDetectado>();
            var selecionados = new HashSet<string>(); // PacoteCompleto
            bool detectando = false, removendo = false, jaTentouAuto = false;
            string erroDeteccao = "";

            var topo = CardBase(p, 26, 96, 944, 176);
            Novo_TituloCard(topo, "lixo", "Remover apps pré-instalados",
                "Detecta os apps do seu usuário, mostra o que cada um e e remove só o que você marcar. " +
                "Antes de remover, o Impulso cria um ponto de restauração. Se mudar de ideia, reinstale pela Microsoft Store.");
            Novo_Label(topo, "Buscar:", 14, 92, 56, 24, Cores.Muted, 9.5f);
            var busca = new TextBox {
                Location = new Point(72, 92), Size = new Size(330, 26),
                BackColor = Color.FromArgb(16, 19, 38), ForeColor = Cores.Texto,
                BorderStyle = BorderStyle.None, Font = new Font("Segoe UI", 10),
                PlaceholderText = "nome, descrição ou pacote..."
            };
            topo.Controls.Add(busca);
            var lblSel = Novo_Label(topo, "0 selecionado(s)", 416, 92, 150, 24, Cores.Accent, 10f, true);
            var btnDetectar = Novo_Botao(topo, "Detectar apps", 576, 84, 170, 38, Cores.Card2);
            var btnRemover = Novo_Botao(topo, "Remover selecionados", 756, 84, 174, 38,
                Color.FromArgb(140, 40, 50));
            btnRemover.FlatAppearance.MouseOverBackColor = Cores.Vermelho;
            var btnSeguros = Novo_Botao(topo, "Selecionar só os seguros", 14, 128, 224, 34, Cores.Card2);
            var btnLimpar = Novo_Botao(topo, "Limpar seleção", 248, 128, 150, 34, Cores.Card2);
            var lblStatus = Novo_Label(topo, "Clique em Detectar apps para listar o que está instalado.",
                412, 132, 518, 26, Cores.Muted, 9.5f);

            var container = new PainelSolido {
                Location = new Point(26, 286), Size = new Size(944, 100), BackColor = Cores.BG
            };
            p.Controls.Add(container);
            var lblRodape = new Etiqueta {
                Text = "Reversão: todo app removido aqui pode ser reinstalado de graça pela Microsoft Store " +
                       "(por isso a Store é protegida). A remoção vale só para o seu usuário do Windows.",
                ForeColor = Cores.Muted, Font = new Font("Segoe UI", 9f),
                Location = new Point(26, 400), Size = new Size(944, 36)
            };
            p.Controls.Add(lblRodape);

            void AtualizarContagem()
            {
                lblSel.Text = selecionados.Count + " selecionado(s)";
            }

            string TextoSelo(V12_AppDetectado app) =>
                app.Selo == V12_CatalogoApps.Seguro ? "SEGURO REMOVER" :
                app.Selo == V12_CatalogoApps.Protegido ? "NÃO REMOVER" :
                app.Desconhecido ? "CUIDADO - DESCONHECIDO" : "CUIDADO";
            Color CorSeloApp(V12_AppDetectado app) =>
                app.Selo == V12_CatalogoApps.Seguro ? Cores.Verde :
                app.Selo == V12_CatalogoApps.Protegido ? Cores.Vermelho : Cores.Amarelo;

            void Desenhar(string filtro)
            {
                Novo_LimparContainer(container);
                int yy = 0;
                if (erroDeteccao != "")
                {
                    Novo_Label(container, erroDeteccao, 10, 10, 920, 52, Cores.Vermelho, 10.5f, true);
                    yy = 70;
                }
                else if (detectados.Count == 0)
                {
                    Novo_Label(container,
                        detectando ? "Detectando apps instalados, acompanhe no registro abaixo..."
                                   : "Nenhum app listado ainda. Clique em Detectar apps.",
                        10, 10, 920, 26, Cores.Muted, 10.5f);
                    yy = 46;
                }
                else
                {
                    var secoes = new (string titulo, string icone, Func<V12_AppDetectado, bool> entra)[]
                    {
                        ("SEGURO REMOVER", "escudo",
                            a => a.Selo == V12_CatalogoApps.Seguro),
                        ("CUIDADO - SO SE VOCE NÃO USA", "alerta",
                            a => a.Selo == V12_CatalogoApps.Cuidado && !a.Desconhecido),
                        ("DESCONHECIDOS - CUIDADO, SEM PRÉ-SELEÇÃO", "alerta",
                            a => a.Selo == V12_CatalogoApps.Cuidado && a.Desconhecido),
                        ("NÃO REMOVER - PROTEGIDOS (SEM CAIXA DE SELECAO)", "cadeado",
                            a => a.Selo == V12_CatalogoApps.Protegido),
                    };
                    string termo = NormalizarBusca(filtro.Trim());
                    foreach (var (titulo, icone, entra) in secoes)
                    {
                        var daSecao = detectados.Where(a => entra(a) &&
                            (termo == "" ||
                             NormalizarBusca(a.Nome).Contains(termo) ||
                             NormalizarBusca(a.Desc).Contains(termo) ||
                             NormalizarBusca(a.NomePacote).Contains(termo))).ToList();
                        if (daSecao.Count == 0) continue;
                        var cab = new FaixaCategoria {
                            Location = new Point(0, yy), Size = new Size(944, 44),
                            Titulo = titulo, IconeTipo = icone,
                            Direita = daSecao.Count + (daSecao.Count == 1 ? " app" : " apps")
                        };
                        container.Controls.Add(cab);
                        yy += 50;
                        foreach (var app in daSecao)
                        {
                            var appLocal = app;
                            var linha = new PainelRedondo {
                                Location = new Point(0, yy), Size = new Size(944, 62),
                                Raio = 18, NeonTopo = false, Sombra = false
                            };
                            if (app.Selo == V12_CatalogoApps.Protegido)
                            {
                                // Protegido: cadeado no lugar da caixa, sem como marcar.
                                linha.Controls.Add(new Icone("cadeado", Cores.Vermelho, 26) {
                                    Location = new Point(13, 18)
                                });
                            }
                            else
                            {
                                var chk = new CaixaMarcacao {
                                    Location = new Point(14, 19), Size = new Size(24, 24),
                                    BackColor = Color.Transparent,
                                    Checked = selecionados.Contains(app.PacoteCompleto)
                                };
                                chk.AccessibleName = "Selecionar " + app.Nome + " para remover";
                                chk.CheckedChanged += (s2, e2) =>
                                {
                                    if (chk.Checked) selecionados.Add(appLocal.PacoteCompleto);
                                    else selecionados.Remove(appLocal.PacoteCompleto);
                                    AtualizarContagem();
                                };
                                linha.Controls.Add(chk);
                            }
                            Novo_Label(linha, app.Nome, 52, 7, 680, 24, Cores.Texto, 11f, true);
                            Novo_Label(linha, app.Desc + "   [" + app.NomePacote + "]",
                                52, 33, 690, 22, Cores.Muted, 8.5f);
                            var selo = Novo_Label(linha, TextoSelo(app), 752, 18, 178, 26,
                                CorSeloApp(app), 9f, true);
                            selo.TextAlign = ContentAlignment.MiddleRight;
                            container.Controls.Add(linha);
                            yy += 68;
                        }
                        yy += 10;
                    }
                    if (yy == 0)
                    {
                        Novo_Label(container, "Nenhum app encontrado para essa busca.",
                            10, 10, 920, 26, Cores.Muted, 10.5f);
                        yy = 46;
                    }
                }
                container.Height = yy + 6;
                lblRodape.Location = new Point(26, 286 + container.Height + 12);
                EscalarConteudo();
            }

            // Escape para texto entre aspas simples do PowerShell.
            static string AspasPS(string texto) => "'" + texto.Replace("'", "''") + "'";

            async Task Detectar(bool automatico)
            {
                if (detectando || removendo) return;
                if (operacaoRodando)
                {
                    Log("Aguarde a operação atual terminar para detectar os apps.");
                    return;
                }
                detectando = true;
                erroDeteccao = "";
                btnDetectar.Enabled = false;
                btnDetectar.Text = "Detectando...";
                lblStatus.Text = "Detectando apps instalados (Get-AppxPackage)...";
                Desenhar(busca.Text);
                IniciarOperacao("Detectar apps pré-instalados", cancelavel: true);
                Etapa("Detectando apps do seu usuário com Get-AppxPackage...");
                var linhas = new List<string>();
                var trava = new object();
                int recebidas = 0;
                string script = "$ErrorActionPreference='Stop'; try { " +
                    "Get-AppxPackage | ForEach-Object { $_.Name + '|' + $_.PackageFullName + '|' + " +
                    "$_.IsFramework + '|' + $_.NonRemovable } " +
                    "} catch { Write-Error $_; exit 1 }";
                var r = await Novo_RodarProcesso("powershell",
                    "-NoProfile -ExecutionPolicy Bypass -Command \"" + script.Replace("\"", "\\\"") + "\"",
                    120000,
                    linha =>
                    {
                        lock (trava) linhas.Add(linha);
                        recebidas++;
                        if (recebidas % 25 == 0)
                        {
                            int n = recebidas;
                            Novo_UI(() => lblStatus.Text = "Detectando... " + n + " pacote(s) lidos.");
                        }
                    },
                    cancelavel: true);
                detectando = false;
                btnDetectar.Enabled = true;
                btnDetectar.Text = "Atualizar lista";

                if (Novo_FoiCancelado(r.saida))
                {
                    Etapa("Detecção de apps cancelada por você. A lista anterior foi mantida.");
                    EncerrarOperacao("Detecção cancelada.");
                    lblStatus.Text = "Detecção cancelada. Clique em Atualizar lista para tentar de novo.";
                    Desenhar(busca.Text);
                    return;
                }

                var novos = new List<V12_AppDetectado>();
                lock (trava)
                {
                    foreach (string linha in linhas)
                    {
                        var partes = linha.Trim().Split('|');
                        if (partes.Length != 4) continue;
                        bool fw, nr;
                        if (!bool.TryParse(partes[2], out fw) || !bool.TryParse(partes[3], out nr))
                            continue;
                        if (partes[0].Trim() == "" || partes[1].Trim() == "") continue;
                        novos.Add(V12_CatalogoApps.Classificar(
                            partes[0].Trim(), partes[1].Trim(), fw, nr));
                    }
                }

                if (r.codigo != 0 || novos.Count == 0)
                {
                    // Erro honesto: nada de lista inventada.
                    erroDeteccao = "ERRO ao detectar os apps: o Get-AppxPackage " +
                        (r.timeout ? "passou do tempo limite (2 min)."
                                   : "terminou com código " + r.codigo + ".") +
                        " Nenhum app foi listado nem removido. Veja o registro abaixo e tente de novo.";
                    Etapa(erroDeteccao);
                    if (r.saida != "") Log("Saida do PowerShell: " + Novo_Truncar(r.saida, 500));
                    LogArquivo.Registrar("Remover apps: Get-AppxPackage falhou", null,
                        "código " + r.codigo + (r.timeout ? " (timeout)" : ""));
                    EncerrarOperacao("Falha ao detectar apps.");
                    lblStatus.Text = "Falha na detecção. Veja o registro e tente de novo.";
                    Desenhar(busca.Text);
                    return;
                }

                detectados.Clear();
                detectados.AddRange(novos
                    .OrderBy(a => a.Selo == V12_CatalogoApps.Protegido ? 3
                                : a.Desconhecido ? 2 : a.Selo)
                    .ThenBy(a => a.Nome, StringComparer.CurrentCultureIgnoreCase));
                // Seleção só continua valendo para app que ainda existe e não é protegido.
                selecionados.RemoveWhere(sel => !detectados.Any(a =>
                    a.PacoteCompleto == sel && a.Selo != V12_CatalogoApps.Protegido));
                AtualizarContagem();
                int seguros = detectados.Count(a => a.Selo == V12_CatalogoApps.Seguro);
                int cuidado = detectados.Count(a => a.Selo == V12_CatalogoApps.Cuidado && !a.Desconhecido);
                int desconhecidos = detectados.Count(a => a.Desconhecido);
                int protegidos = detectados.Count(a => a.Selo == V12_CatalogoApps.Protegido);
                Etapa("Detecção concluída: " + detectados.Count + " pacote(s) - " + seguros +
                      " seguro(s) remover, " + cuidado + " com cuidado, " + desconhecidos +
                      " desconhecido(s) e " + protegidos + " protegido(s) (sem caixa de seleção).");
                EncerrarOperacao("Apps detectados: " + detectados.Count + ".");
                lblStatus.Text = detectados.Count + " pacote(s): " + seguros + " seguro(s), " +
                    cuidado + " cuidado, " + desconhecidos + " desconhecido(s), " +
                    protegidos + " protegido(s).";
                Desenhar(busca.Text);
            }

            async Task RemoverSelecionados()
            {
                if (removendo || detectando) return;
                if (operacaoRodando)
                {
                    Log("Aguarde a operação atual terminar para remover apps.");
                    return;
                }
                var fila = detectados
                    .Where(a => selecionados.Contains(a.PacoteCompleto))
                    .ToList();
                // Defesa extra: protegido nunca entra na fila, mesmo se algo
                // estranho tiver marcado ele.
                var protegidosNaFila = fila.Where(a => a.Selo == V12_CatalogoApps.Protegido).ToList();
                if (protegidosNaFila.Count > 0)
                {
                    foreach (var a in protegidosNaFila) selecionados.Remove(a.PacoteCompleto);
                    fila.RemoveAll(a => a.Selo == V12_CatalogoApps.Protegido);
                    AtualizarContagem();
                    Log("ATENÇÃO: " + protegidosNaFila.Count +
                        " app(s) protegido(s) foram tirados da seleção e NÃO serao removidos.");
                    Desenhar(busca.Text);
                }
                if (fila.Count == 0)
                {
                    Log("Marque pelo menos um app para remover (ou use Selecionar só os seguros).");
                    return;
                }

                int qtdCuidado = fila.Count(a => a.Selo == V12_CatalogoApps.Cuidado);
                var previa = new StringBuilder();
                previa.AppendLine("Remover " + fila.Count + " app(s) do seu usuário?");
                previa.AppendLine();
                foreach (var app in fila.Take(25))
                    previa.AppendLine("  - " + app.Nome + "  (" + TextoSelo(app).ToLower() + ")");
                if (fila.Count > 25)
                    previa.AppendLine("  ... e mais " + (fila.Count - 25) + " app(s).");
                previa.AppendLine();
                if (qtdCuidado > 0)
                    previa.AppendLine("ATENÇÃO: " + qtdCuidado + " app(s) com selo CUIDADO na lista. " +
                                      "Confira se você não usa nenhum deles.");
                previa.AppendLine("Antes de remover, o Impulso cria um ponto de restauração.");
                previa.AppendLine("Reversão: da para reinstalar cada app de graça pela Microsoft Store.");
                var resp = MessageBox.Show(previa.ToString(), "Confirmar remoção de apps",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
                if (resp != DialogResult.Yes)
                {
                    Log("Remoção de apps cancelada na confirmação. Nada foi removido.");
                    return;
                }

                removendo = true;
                bool tentouRemover = false;
                btnRemover.Enabled = false;
                btnDetectar.Enabled = false;
                btnSeguros.Enabled = false;
                btnLimpar.Enabled = false;
                try
                {
                    bool pontoOk = await RodarPS("Ponto de restauração",
                        "Enable-ComputerRestore -Drive 'C:\\'; " +
                        "Checkpoint-Computer -Description 'Impulso - antes de remover apps' " +
                        "-RestorePointType MODIFY_SETTINGS; 'Ponto criado.'");
                    if (!pontoOk)
                    {
                        var resp2 = MessageBox.Show(
                            "Não foi possível criar o ponto de restauração agora.\n\n" +
                            "Isso acontece, por exemplo, quando já existe um ponto criado nas " +
                            "últimas 24 horas (limite do Windows) ou a restauração está desligada.\n\n" +
                            "Continuar a remoção mesmo assim? A reversão pela Microsoft Store continua valendo.",
                            "Ponto de restauração não criado",
                            MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
                        if (resp2 != DialogResult.Yes)
                        {
                            Etapa("Remoção cancelada: sem ponto de restauração, nada foi removido.");
                            return;
                        }
                        Etapa("Você optou por continuar sem ponto de restauração novo.");
                    }

                    tentouRemover = true;
                    IniciarOperacao("Remover apps", cancelavel: true, abrirJa: true);
                    Etapa("=== Removendo " + fila.Count + " app(s), um de cada vez. " +
                          "Da para cancelar entre um app e outro. ===");
                    int ok = 0, falhas = 0;
                    bool cancelado = false;
                    for (int i = 0; i < fila.Count; i++)
                    {
                        var app = fila[i];
                        Etapa("Removendo " + (i + 1) + " de " + fila.Count + ": " + app.Nome +
                              " (" + app.NomePacote + ")...");
                        string scriptRemover = "$ErrorActionPreference='Stop'; try { " +
                            "Remove-AppxPackage -Package " + AspasPS(app.PacoteCompleto) +
                            " } catch { Write-Error $_; exit 1 }";
                        var r = await Novo_RodarProcesso("powershell",
                            "-NoProfile -ExecutionPolicy Bypass -Command \"" +
                            scriptRemover.Replace("\"", "\\\"") + "\"",
                            180000, LinhaSaida, cancelavel: true);
                        cancelado = Novo_FoiCancelado(r.saida);

                        // Conferência real: o pacote sumiu mesmo?
                        string scriptConferir = "$ErrorActionPreference='Stop'; try { " +
                            "if (Get-AppxPackage -Name " + AspasPS(app.NomePacote) +
                            ") { 'AINDA_EXISTE' } else { 'SUMIU' } " +
                            "} catch { Write-Error $_; exit 1 }";
                        var conf = await Novo_RodarProcesso("powershell",
                            "-NoProfile -ExecutionPolicy Bypass -Command \"" +
                            scriptConferir.Replace("\"", "\\\"") + "\"", 60000);
                        bool sumiu = conf.codigo == 0 && conf.saida.Contains("SUMIU");
                        bool aindaExiste = conf.saida.Contains("AINDA_EXISTE");

                        if (sumiu)
                        {
                            ok++;
                            selecionados.Remove(app.PacoteCompleto);
                            Etapa("✔ " + app.Nome + " removido e conferido (pacote não está mais instalado).");
                            RegistrarHistorico("Remover apps", app.Nome + " removido",
                                "Pacote " + app.NomePacote + " (" + TextoSelo(app).ToLower() +
                                "). Reversão: reinstalar pela Microsoft Store.",
                                sucesso: true);
                        }
                        else
                        {
                            falhas++;
                            string motivo = cancelado ? "cancelado por você"
                                : r.timeout ? "passou do tempo limite (3 min)"
                                : aindaExiste ? "o pacote continua instalado após a tentativa"
                                : "Remove-AppxPackage terminou com código " + r.codigo;
                            Etapa("ERRO ao remover " + app.Nome + ": " + motivo +
                                  ". Nada foi dado como removido.");
                            RegistrarHistorico("Remover apps", app.Nome + " FALHOU ao remover",
                                "Pacote " + app.NomePacote + ": " + motivo + ".",
                                sucesso: false);
                        }
                        AtualizarContagem();
                        if (cancelado)
                        {
                            int restantes = fila.Count - i - 1;
                            Etapa("■ Remoção cancelada por você." +
                                  (restantes > 0
                                      ? " " + restantes + " app(s) da fila não foram tentados."
                                      : ""));
                            break;
                        }
                    }
                    Etapa("=== Remoção concluída: " + ok + " removido(s), " + falhas +
                          " falha(s) de " + fila.Count + " selecionado(s) ===");
                    EncerrarOperacao(cancelado ? "Remoção cancelada."
                        : "Remoção concluída: " + ok + " de " + fila.Count + ".");
                }
                catch (Exception ex)
                {
                    Log("ERRO na remoção de apps: " + ex.Message);
                    LogArquivo.Registrar("Remover apps", ex);
                    EncerrarOperacao("Erro na remoção de apps.");
                }
                finally
                {
                    removendo = false;
                    btnRemover.Enabled = true;
                    btnDetectar.Enabled = true;
                    btnSeguros.Enabled = true;
                    btnLimpar.Enabled = true;
                }
                // Lista nova e honesta depois da remoção (só se tentou remover;
                // abortar na confirmação/restauração não re-detecta à toa).
                if (tentouRemover) await Detectar(false);
            }

            busca.TextChanged += (s2, e2) => Desenhar(busca.Text);
            btnDetectar.Click += async (s2, e2) => await Detectar(false);
            btnRemover.Click += async (s2, e2) => await RemoverSelecionados();
            btnSeguros.Click += (s2, e2) =>
            {
                if (detectados.Count == 0)
                {
                    Log("Detecte os apps primeiro para selecionar os seguros.");
                    return;
                }
                selecionados.Clear();
                foreach (var app in detectados.Where(a => a.Selo == V12_CatalogoApps.Seguro))
                    selecionados.Add(app.PacoteCompleto);
                AtualizarContagem();
                Desenhar(busca.Text);
                Log("Selecionados " + selecionados.Count +
                    " app(s) com selo SEGURO REMOVER. Nada foi removido ainda: confira e clique em Remover selecionados.");
            };
            btnLimpar.Click += (s2, e2) =>
            {
                selecionados.Clear();
                AtualizarContagem();
                Desenhar(busca.Text);
            };
            // Detecta sozinho na primeira vez que a tela abre (não na abertura do app).
            p.VisibleChanged += async (s2, e2) =>
            {
                if (p.Visible && !jaTentouAuto)
                {
                    jaTentouAuto = true;
                    await Detectar(true);
                }
            };
            Desenhar("");
        }

        // ================= Benchmark antes/depois =================
        // Estimativa rápida para comparar o MESMO PC antes e depois de uma
        // otimização. Não é benchmark profissional: os números variam com
        // programas abertos, temperatura e cache do Windows (disco).
        // Histórico em %AppData%\Impulso\benchmark.json.
        void MontarBenchmark()
        {
            var p = NovoPainel("Benchmark",
                "Medição rápida de CPU, RAM e disco para comparar o mesmo PC antes e depois. Estimativa, não benchmark profissional.");
            var cultura = CultureInfo.GetCultureInfo("pt-BR");
            string Num(double v, string formato = "0") => v.ToString(formato, cultura);
            bool medindo = false;
            CancellationTokenSource? ctsBench = null;

            var topo = CardBase(p, 26, 96, 944, 196);
            Novo_TituloCard(topo, "grafico", "Benchmark rápido (antes/depois)",
                "Testa CPU (1 núcleo e todos), memória RAM e disco em cerca de 10 segundos. " +
                "Marque uma medição como \"antes\", otimize, meça de novo e marque como \"depois\" para ver a diferença. " +
                "Feche jogos e programas pesados antes de medir, senão o número sai menor.");
            var btnMedir = Novo_Botao(topo, "Medir agora", 14, 92, 200, 44, Cores.Roxo);
            var btnCancelar = Novo_Botao(topo, "Cancelar", 224, 92, 140, 44,
                Color.FromArgb(140, 40, 50));
            btnCancelar.FlatAppearance.MouseOverBackColor = Cores.Vermelho;
            btnCancelar.Enabled = false;
            var lblNota = Novo_Label(topo, "Nota: -", 560, 88, 370, 44, Cores.Accent, 22f, true);
            lblNota.TextAlign = ContentAlignment.MiddleRight;
            var barra = new BarraProgressoNeon {
                Location = new Point(14, 148), Size = new Size(916, 16), Value = 0
            };
            topo.Controls.Add(barra);
            var lblStatus = Novo_Label(topo,
                "Nenhuma medição ainda nesta sessão. Clique em Medir agora.",
                14, 168, 916, 22, Cores.Muted, 9.5f);

            // ----- resultados -----
            var cardRes = CardBase(p, 26, 306, 944, 132);
            Novo_Label(cardRes, "ÚLTIMA MEDIÇÃO", 18, 12, 400, 22, Cores.Accent, 9f, true);
            var lblData = Novo_Label(cardRes, "", 544, 12, 382, 22, Cores.Muted, 9f);
            lblData.TextAlign = ContentAlignment.MiddleRight;
            string[] titulosRes = { "CPU 1 núcleo", "CPU todos os núcleos", "Memória RAM",
                                    "Disco: leitura", "Disco: escrita" };
            var valoresRes = new Label[5];
            for (int i = 0; i < 5; i++)
            {
                int x = 18 + i * 186;
                Novo_Label(cardRes, titulosRes[i], x, 48, 176, 20, Cores.Muted, 9f, true);
                valoresRes[i] = Novo_Label(cardRes, "-", x, 72, 176, 34, Cores.Texto, 15f, true);
            }
            Novo_Label(cardRes,
                "CPU em milhões de operações/s (quanto maior, melhor). RAM em GB/s. Disco em MB/s (arquivo temporário de 256 MB, apagado ao final; a leitura pode usar o cache do Windows).",
                18, 108, 908, 20, Cores.Muted, 8.5f);

            // ----- comparação antes/depois -----
            var cardComp = CardBase(p, 26, 452, 944, 168);
            Novo_Label(cardComp, "COMPARAÇÃO ANTES × DEPOIS", 18, 12, 500, 22, Cores.Accent, 9f, true);
            var lblComp = Novo_Label(cardComp,
                "Marque uma medição do histórico como \"antes\" e outra como \"depois\" para comparar aqui.",
                18, 44, 908, 110, Cores.Muted, 10.5f);

            // ----- histórico -----
            var faixaHist = new FaixaCategoria {
                Location = new Point(26, 634), Size = new Size(944, 44),
                Titulo = "HISTÓRICO DE MEDIÇÕES", IconeTipo = "relógio"
            };
            p.Controls.Add(faixaHist);
            var btnApagarHist = Novo_Botao(p, "Apagar histórico", 790, 688, 180, 34, Cores.Card2);
            var container = new PainelSolido {
                Location = new Point(26, 732), Size = new Size(944, 100), BackColor = Cores.BG
            };
            p.Controls.Add(container);
            var lblRodape = new Etiqueta {
                Text = "Honestidade: isto é uma estimativa rápida para comparar o mesmo PC, não um benchmark profissional. " +
                       "Diferença de poucos % pode ser só variação normal (temperatura, programas abertos, cache).",
                ForeColor = Cores.Muted, Font = new Font("Segoe UI", 9f),
                Location = new Point(26, 850), Size = new Size(944, 36)
            };
            p.Controls.Add(lblRodape);

            void MostrarMedicao(V12_MedicaoBenchmark? m)
            {
                if (m == null)
                {
                    lblNota.Text = "Nota: -";
                    lblData.Text = "";
                    foreach (var v in valoresRes) v.Text = "-";
                    return;
                }
                lblNota.Text = "Nota: " + Num(m.Nota);
                lblData.Text = m.DataHora + (m.Rotulo != "" ? "  (" + m.Rotulo + ")" : "");
                valoresRes[0].Text = Num(m.CpuSingle) + " Mops";
                valoresRes[1].Text = Num(m.CpuMulti) + " Mops";
                valoresRes[2].Text = m.RamGBs > 0 ? Num(m.RamGBs, "0.0") + " GB/s" : "não medido";
                valoresRes[3].Text = m.DiscoLeitura > 0 ? Num(m.DiscoLeitura) + " MB/s" : "não medido";
                valoresRes[4].Text = m.DiscoEscrita > 0 ? Num(m.DiscoEscrita) + " MB/s" : "não medido";
            }

            string LinhaComparacao(string nome, double antes, double depois, string unidade)
            {
                if (antes <= 0 || depois <= 0)
                    return nome + ": não medido em uma das medições.";
                double diff = (depois - antes) / antes * 100.0;
                string sinal = diff > 0 ? "+" : "";
                return nome + ": " + Num(antes, antes < 100 ? "0.0" : "0") + " → " +
                       Num(depois, depois < 100 ? "0.0" : "0") + " " + unidade +
                       "  (" + sinal + Num(diff, "0.0") + "%)";
            }

            void AtualizarComparacao(List<V12_MedicaoBenchmark> lista)
            {
                var antes = lista.FirstOrDefault(m => m.Rotulo == "antes");
                var depois = lista.FirstOrDefault(m => m.Rotulo == "depois");
                if (antes == null || depois == null)
                {
                    lblComp.ForeColor = Cores.Muted;
                    lblComp.Text = antes == null && depois == null
                        ? "Marque uma medição do histórico como \"antes\" e outra como \"depois\" para comparar aqui."
                        : "Falta marcar a medição \"" + (antes == null ? "antes" : "depois") +
                          "\" no histórico abaixo para fechar a comparação.";
                    return;
                }
                double diffNota = antes.Nota > 0
                    ? (depois.Nota - antes.Nota) / antes.Nota * 100.0 : 0;
                lblComp.ForeColor = Cores.Texto;
                lblComp.Text =
                    "Antes: " + antes.DataHora + " (nota " + Num(antes.Nota) + ")   ×   " +
                    "Depois: " + depois.DataHora + " (nota " + Num(depois.Nota) + ", " +
                    (diffNota > 0 ? "+" : "") + Num(diffNota, "0.0") + "%)\n" +
                    LinhaComparacao("CPU 1 núcleo", antes.CpuSingle, depois.CpuSingle, "Mops") + "    " +
                    LinhaComparacao("CPU todos", antes.CpuMulti, depois.CpuMulti, "Mops") + "\n" +
                    LinhaComparacao("RAM", antes.RamGBs, depois.RamGBs, "GB/s") + "    " +
                    LinhaComparacao("Disco leitura", antes.DiscoLeitura, depois.DiscoLeitura, "MB/s") + "    " +
                    LinhaComparacao("Disco escrita", antes.DiscoEscrita, depois.DiscoEscrita, "MB/s") + "\n" +
                    "Diferença de poucos % pode ser só variação normal. Compare medições feitas nas mesmas condições.";
            }

            void DesenharHistorico()
            {
                var lista = V12_BenchmarkDados.Carregar(); // mais recente primeiro
                faixaHist.Direita = lista.Count + (lista.Count == 1 ? " medição" : " medições");
                MostrarMedicao(lista.FirstOrDefault());
                AtualizarComparacao(lista);
                Novo_LimparContainer(container);
                int yy = 0;
                if (lista.Count == 0)
                {
                    Novo_Label(container,
                        "Nenhuma medição salva ainda. A primeira aparece aqui depois de clicar em Medir agora.",
                        10, 10, 920, 26, Cores.Muted, 10.5f);
                    yy = 46;
                }
                foreach (var m in lista)
                {
                    var medicao = m;
                    var linha = new PainelRedondo {
                        Location = new Point(0, yy), Size = new Size(944, 58),
                        Raio = 18, NeonTopo = false, Sombra = false
                    };
                    Novo_Label(linha,
                        m.DataHora + "   Nota " + Num(m.Nota) +
                        (m.Rotulo != "" ? "   [" + m.Rotulo.ToUpper() + "]" : ""),
                        16, 6, 560, 24, m.Rotulo != "" ? Cores.Accent : Cores.Texto, 11f, true);
                    Novo_Label(linha,
                        "CPU " + Num(m.CpuSingle) + "/" + Num(m.CpuMulti) + " Mops   RAM " +
                        (m.RamGBs > 0 ? Num(m.RamGBs, "0.0") + " GB/s" : "-") + "   Disco " +
                        (m.DiscoLeitura > 0 ? Num(m.DiscoLeitura) : "-") + "/" +
                        (m.DiscoEscrita > 0 ? Num(m.DiscoEscrita) : "-") + " MB/s (leitura/escrita)",
                        16, 32, 620, 20, Cores.Muted, 9f);
                    var btnAntes = Novo_Botao(linha, m.Rotulo == "antes" ? "✓ Antes" : "Marcar antes",
                        648, 12, 138, 34, m.Rotulo == "antes" ? Cores.Roxo : Cores.Card2);
                    var btnDepois = Novo_Botao(linha, m.Rotulo == "depois" ? "✓ Depois" : "Marcar depois",
                        794, 12, 138, 34, m.Rotulo == "depois" ? Cores.Roxo : Cores.Card2);
                    btnAntes.Click += (s2, e2) =>
                    {
                        V12_BenchmarkDados.Marcar(medicao, "antes");
                        Log("Benchmark: medição de " + medicao.DataHora + " marcada como \"antes\".");
                        DesenharHistorico();
                    };
                    btnDepois.Click += (s2, e2) =>
                    {
                        V12_BenchmarkDados.Marcar(medicao, "depois");
                        Log("Benchmark: medição de " + medicao.DataHora + " marcada como \"depois\".");
                        DesenharHistorico();
                    };
                    container.Controls.Add(linha);
                    yy += 64;
                }
                container.Height = yy + 6;
                lblRodape.Location = new Point(26, 732 + container.Height + 12);
                EscalarConteudo();
            }

            async Task Medir()
            {
                if (medindo) return;
                if (operacaoRodando)
                {
                    Log("Aguarde a operação atual terminar para medir o benchmark.");
                    return;
                }
                medindo = true;
                btnMedir.Enabled = false;
                btnMedir.Text = "Medindo...";
                btnCancelar.Enabled = true;
                barra.Value = 0;
                ctsBench = new CancellationTokenSource();
                var token = ctsBench.Token;
                IniciarOperacao("Benchmark", cancelavel: true, abrirJa: true);
                // O botão Cancelar global cancela o mesmo token.
                ctsOperacao = ctsBench;
                Etapa("▶ Benchmark rápido iniciado (CPU, RAM e disco, cerca de 10 s). " +
                      "Não feche o app; dá para cancelar.");
                lblStatus.Text = "Medindo... acompanhe cada etapa no registro abaixo.";
                try
                {
                    var medicao = await Task.Run(() => V12_Benchmark.Executar(token,
                        (pct, texto) => Novo_UI(() =>
                        {
                            barra.Value = pct;
                            lblStatus.Text = texto;
                        }),
                        texto => Etapa(texto)));
                    medicao.DataHora = DateTime.Now.ToString("dd/MM/yyyy HH:mm");
                    V12_BenchmarkDados.Adicionar(medicao);
                    barra.Value = 100;
                    lblStatus.Text = "Medição concluída e salva no histórico. Nota " +
                        Num(medicao.Nota) + " (estimativa para comparar este PC).";
                    Etapa("✔ Benchmark concluído: nota " + Num(medicao.Nota) +
                          " | CPU " + Num(medicao.CpuSingle) + "/" + Num(medicao.CpuMulti) +
                          " Mops | RAM " + Num(medicao.RamGBs, "0.0") + " GB/s | Disco " +
                          Num(medicao.DiscoLeitura) + "/" + Num(medicao.DiscoEscrita) +
                          " MB/s (leitura/escrita).");
                    RegistrarHistorico("Benchmark",
                        "Benchmark medido: nota " + Num(medicao.Nota),
                        "CPU " + Num(medicao.CpuSingle) + "/" + Num(medicao.CpuMulti) +
                        " Mops, RAM " + Num(medicao.RamGBs, "0.0") + " GB/s, disco " +
                        Num(medicao.DiscoLeitura) + "/" + Num(medicao.DiscoEscrita) +
                        " MB/s. Estimativa rápida do mesmo PC.",
                        sucesso: true);
                    EncerrarOperacao("Benchmark concluído: nota " + Num(medicao.Nota) + ".");
                    DesenharHistorico();
                }
                catch (OperationCanceledException)
                {
                    barra.Value = 0;
                    lblStatus.Text = "Benchmark cancelado. Nenhuma medição foi salva.";
                    Etapa("■ Benchmark cancelado por você. Nenhuma medição foi salva no histórico.");
                    EncerrarOperacao("Benchmark cancelado.");
                }
                catch (Exception ex)
                {
                    barra.Value = 0;
                    lblStatus.Text = "Erro no benchmark: " + ex.Message;
                    Etapa("ERRO no benchmark: " + ex.Message + " Nenhuma medição foi salva.");
                    LogArquivo.Registrar("Benchmark", ex);
                    EncerrarOperacao("Erro no benchmark.");
                }
                finally
                {
                    medindo = false;
                    btnMedir.Enabled = true;
                    btnMedir.Text = "Medir agora";
                    btnCancelar.Enabled = false;
                    ctsBench = null; // EncerrarOperacao já descartou o CTS
                }
            }

            btnMedir.Click += async (s2, e2) => await Medir();
            btnCancelar.Click += (s2, e2) =>
            {
                if (!medindo || ctsBench == null) return;
                btnCancelar.Enabled = false;
                Etapa("Cancelando o benchmark a seu pedido...");
                try { ctsBench.Cancel(); } catch { }
            };
            btnApagarHist.Click += (s2, e2) =>
            {
                var lista = V12_BenchmarkDados.Carregar();
                if (lista.Count == 0) { Log("O histórico do benchmark já está vazio."); return; }
                var resp = MessageBox.Show(
                    "Apagar as " + lista.Count + " medição(ões) salvas do benchmark?\n\n" +
                    "Isso apaga só o arquivo de medições do Impulso, nada do Windows.",
                    "Apagar histórico do benchmark",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
                if (resp != DialogResult.Yes) return;
                V12_BenchmarkDados.Limpar();
                Log("Histórico do benchmark apagado (" + lista.Count + " medição(ões)).");
                DesenharHistorico();
            };
            p.VisibleChanged += (s2, e2) => { if (p.Visible) DesenharHistorico(); };
            DesenharHistorico();
        }
    }

    // ---------- Benchmark: dados e medição ----------
    public class V12_MedicaoBenchmark
    {
        public string DataHora { get; set; } = "";
        public double CpuSingle { get; set; }   // milhões de operações/s, 1 núcleo
        public double CpuMulti { get; set; }    // milhões de operações/s, todos
        public double RamGBs { get; set; }      // GB/s de cópia em memória
        public double DiscoLeitura { get; set; }  // MB/s
        public double DiscoEscrita { get; set; }  // MB/s
        public double Nota { get; set; }
        public string Rotulo { get; set; } = "";  // "", "antes" ou "depois"
    }

    static class V12_BenchmarkDados
    {
        static readonly object trava = new object();
        public static string Arquivo => Path.Combine(DadosApp.Pasta, "benchmark.json");

        // Mais recente primeiro.
        public static List<V12_MedicaoBenchmark> Carregar()
        {
            lock (trava)
            {
                try
                {
                    if (File.Exists(Arquivo))
                    {
                        var lista = JsonSerializer.Deserialize<List<V12_MedicaoBenchmark>>(
                            File.ReadAllText(Arquivo));
                        if (lista != null) return lista;
                    }
                }
                catch { }
                return new List<V12_MedicaoBenchmark>();
            }
        }
        static void Salvar(List<V12_MedicaoBenchmark> lista)
        {
            try
            {
                Directory.CreateDirectory(DadosApp.Pasta);
                string tmp = Arquivo + ".tmp";
                File.WriteAllText(tmp, JsonSerializer.Serialize(lista,
                    new JsonSerializerOptions { WriteIndented = true }));
                File.Move(tmp, Arquivo, true);
            }
            catch { }
        }
        public static void Adicionar(V12_MedicaoBenchmark medicao)
        {
            lock (trava)
            {
                var lista = CarregarSemTrava();
                lista.Insert(0, medicao);
                if (lista.Count > 50) lista.RemoveRange(50, lista.Count - 50);
                Salvar(lista);
            }
        }
        // So um "antes" e um "depois" por vez; marcar de novo desmarca.
        public static void Marcar(V12_MedicaoBenchmark alvo, string rotulo)
        {
            lock (trava)
            {
                var lista = CarregarSemTrava();
                foreach (var m in lista)
                {
                    bool ehAlvo = m.DataHora == alvo.DataHora && m.Nota == alvo.Nota &&
                                  m.CpuSingle == alvo.CpuSingle && m.CpuMulti == alvo.CpuMulti;
                    if (ehAlvo) m.Rotulo = m.Rotulo == rotulo ? "" : rotulo;
                    else if (m.Rotulo == rotulo) m.Rotulo = "";
                }
                Salvar(lista);
            }
        }
        public static void Limpar()
        {
            lock (trava) Salvar(new List<V12_MedicaoBenchmark>());
        }
        static List<V12_MedicaoBenchmark> CarregarSemTrava()
        {
            try
            {
                if (File.Exists(Arquivo))
                {
                    var lista = JsonSerializer.Deserialize<List<V12_MedicaoBenchmark>>(
                        File.ReadAllText(Arquivo));
                    if (lista != null) return lista;
                }
            }
            catch { }
            return new List<V12_MedicaoBenchmark>();
        }
    }

    static class V12_Benchmark
    {
        // progresso: (porcentagem 0-100, texto da etapa) para a tela;
        // etapa: linha no registro de atividades.
        public static V12_MedicaoBenchmark Executar(CancellationToken token,
            Action<int, string> progresso, Action<string> etapa)
        {
            var m = new V12_MedicaoBenchmark();

            etapa("Etapa 1 de 4: CPU com 1 núcleo (2 s)...");
            progresso(2, "Medindo CPU com 1 núcleo...");
            m.CpuSingle = CpuMops(paralelo: false, token);
            progresso(25, "CPU 1 núcleo: " + m.CpuSingle.ToString("0") + " Mops. Medindo todos os núcleos...");

            etapa("Etapa 2 de 4: CPU com todos os núcleos (" +
                  Environment.ProcessorCount + " threads, 2 s)...");
            m.CpuMulti = CpuMops(paralelo: true, token);
            progresso(50, "CPU todos os núcleos: " + m.CpuMulti.ToString("0") + " Mops. Medindo a RAM...");

            etapa("Etapa 3 de 4: memória RAM (cópia de bloco grande)...");
            m.RamGBs = RamGBs(token);
            progresso(68, "RAM: " + m.RamGBs.ToString("0.0") + " GB/s. Medindo o disco...");

            etapa("Etapa 4 de 4: disco (arquivo temporário de 256 MB no TEMP, apagado ao final)...");
            var disco = DiscoMBs(token, progresso, etapa);
            m.DiscoEscrita = disco.escrita;
            m.DiscoLeitura = disco.leitura;
            progresso(100, "Medição concluída.");

            // Nota simples e consistente para o mesmo PC (pesos fixos).
            // PC moderno típico fica perto de 1000.
            m.Nota = Math.Round(
                m.CpuSingle * 0.35 +
                m.CpuMulti * 0.05 +
                m.RamGBs * 18.0 +
                (m.DiscoLeitura + m.DiscoEscrita) / 2.0 * 0.12);
            return m;
        }

        // Bloco de trabalho de CPU: mistura de inteiros (xorshift + multiplicação),
        // sem alocação. 5 milhões de iterações por bloco.
        const long IteracoesPorBloco = 5000000;
        static long BlocoCpu()
        {
            ulong x = 0x9E3779B97F4A7C15UL;
            for (long i = 0; i < IteracoesPorBloco; i++)
            {
                x ^= x << 13;
                x ^= x >> 7;
                x ^= x << 17;
                x *= 0x2545F4914F6CDD1DUL;
            }
            return (long)(x >> 32);
        }

        static double CpuMops(bool paralelo, CancellationToken token)
        {
            // Aquecimento curto (JIT) fora da medição.
            long sink = BlocoCpu();
            const double duracaoMs = 2000;
            long blocos = 0;
            var relógio = Stopwatch.StartNew();
            if (!paralelo)
            {
                while (relógio.ElapsedMilliseconds < duracaoMs)
                {
                    token.ThrowIfCancellationRequested();
                    sink += BlocoCpu();
                    blocos++;
                }
            }
            else
            {
                int threads = Math.Max(1, Environment.ProcessorCount);
                var tarefas = new Task[threads];
                for (int t = 0; t < threads; t++)
                {
                    tarefas[t] = Task.Run(() =>
                    {
                        long locais = 0, sinkLocal = 0;
                        while (relógio.ElapsedMilliseconds < duracaoMs)
                        {
                            token.ThrowIfCancellationRequested();
                            sinkLocal += BlocoCpu();
                            locais++;
                        }
                        Interlocked.Add(ref blocos, locais);
                        Interlocked.Add(ref sink, sinkLocal);
                    }, token);
                }
                try { Task.WaitAll(tarefas, token); }
                catch (AggregateException) when (token.IsCancellationRequested)
                {
                    throw new OperationCanceledException(token);
                }
            }
            relógio.Stop();
            if (sink == long.MinValue) throw new InvalidOperationException("sink");
            double segundos = Math.Max(0.001, relógio.Elapsed.TotalSeconds);
            return blocos * (double)IteracoesPorBloco / segundos / 1000000.0;
        }

        static double RamGBs(CancellationToken token)
        {
            foreach (int tamanhoMB in new[] { 256, 128, 64 })
            {
                byte[] origem, destino;
                try
                {
                    origem = new byte[tamanhoMB * 1024 * 1024];
                    destino = new byte[tamanhoMB * 1024 * 1024];
                }
                catch (OutOfMemoryException) { continue; }
                // Toca as páginas antes de medir (senão mede falta de página).
                for (int i = 0; i < origem.Length; i += 4096)
                {
                    origem[i] = 1;
                    destino[i] = 2;
                }
                long copiado = 0;
                var relógio = Stopwatch.StartNew();
                do
                {
                    token.ThrowIfCancellationRequested();
                    Buffer.BlockCopy(origem, 0, destino, 0, origem.Length);
                    copiado += origem.Length;
                } while (relógio.ElapsedMilliseconds < 1500);
                relógio.Stop();
                if (destino[12345] == 255) throw new InvalidOperationException("sink");
                return copiado / Math.Max(0.001, relógio.Elapsed.TotalSeconds) / 1000000000.0;
            }
            return 0; // sem memória nem para o bloco menor: honesto, 0 = não medido
        }

        static (double escrita, double leitura) DiscoMBs(CancellationToken token,
            Action<int, string> progresso, Action<string> etapa)
        {
            const int tamanhoMB = 256;
            string arquivo = Path.Combine(Path.GetTempPath(),
                "impulso-benchmark-" + Guid.NewGuid().ToString("N") + ".tmp");
            try
            {
                try
                {
                    var drive = new DriveInfo(Path.GetPathRoot(arquivo) ?? "C:\\");
                    if (drive.AvailableFreeSpace < 512L * 1024 * 1024)
                    {
                        etapa("Disco não medido: menos de 512 MB livres na unidade do TEMP.");
                        return (0, 0);
                    }
                }
                catch { }

                var bloco = new byte[4 * 1024 * 1024];
                new Random(42).NextBytes(bloco); // dados não-comprimíveis, sempre os mesmos
                int blocos = tamanhoMB / 4;

                double escrita;
                var relógio = Stopwatch.StartNew();
                using (var fs = new FileStream(arquivo, FileMode.Create, FileAccess.Write,
                           FileShare.None, bloco.Length,
                           FileOptions.WriteThrough | FileOptions.SequentialScan))
                {
                    for (int i = 0; i < blocos; i++)
                    {
                        token.ThrowIfCancellationRequested();
                        fs.Write(bloco, 0, bloco.Length);
                        if (i % 16 == 15)
                            progresso(68 + (i + 1) * 16 / blocos,
                                "Disco: escrevendo " + (i + 1) * 4 + " de " + tamanhoMB + " MB...");
                    }
                    fs.Flush(true); // dentro do tempo: escrita de verdade, não só cache
                }
                relógio.Stop();
                escrita = tamanhoMB / Math.Max(0.001, relógio.Elapsed.TotalSeconds);

                double leitura;
                long lidos = 0;
                relógio.Restart();
                using (var fs = new FileStream(arquivo, FileMode.Open, FileAccess.Read,
                           FileShare.None, bloco.Length, FileOptions.SequentialScan))
                {
                    int n;
                    while ((n = fs.Read(bloco, 0, bloco.Length)) > 0)
                    {
                        token.ThrowIfCancellationRequested();
                        lidos += n;
                        if (lidos % (64L * 1024 * 1024) == 0)
                            progresso(84 + (int)(lidos / (1024 * 1024)) * 16 / tamanhoMB,
                                "Disco: lendo " + (lidos / (1024 * 1024)) + " de " + tamanhoMB + " MB...");
                    }
                }
                relógio.Stop();
                leitura = lidos / 1048576.0 / Math.Max(0.001, relógio.Elapsed.TotalSeconds);
                return (escrita, leitura);
            }
            finally
            {
                // Apaga só o arquivo temporário que o próprio benchmark criou.
                // Nunca toca a Lixeira.
                for (int tentativa = 0; tentativa < 5; tentativa++)
                {
                    try
                    {
                        if (File.Exists(arquivo)) File.Delete(arquivo);
                        break;
                    }
                    catch
                    {
                        if (tentativa == 4)
                            etapa("ATENÇÃO: não consegui apagar o arquivo temporário do benchmark: " + arquivo);
                        Thread.Sleep(200);
                    }
                }
            }
        }
    }
}
