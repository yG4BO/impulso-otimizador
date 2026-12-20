using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Win32;

namespace Impulso
{
    // ---------- Dados locais (%AppData%\Impulso) ----------
    public class ConfigApp
    {
        public bool OnboardingVisto { get; set; }
        public int Largura { get; set; }
        public int Altura { get; set; }
        public bool Maximizado { get; set; }
        public string PerfilCor { get; set; } = "";
        // DNS que estava antes do Impulso trocar (p/ restaurar no "Automatico").
        // DnsAnterior vazio com DnsAnteriorSalvo = era automatico (DHCP).
        public bool DnsAnteriorSalvo { get; set; }
        public string DnsAnterior { get; set; } = "";
        public string DnsAnteriorAdaptador { get; set; } = "";
        // v11.4: checar versao nova no GitHub ao abrir (padrao ligado;
        // config antiga sem o campo tambem nasce ligada).
        public bool VerificarAtualizacoes { get; set; } = true;
        // v12: fechar a janela minimiza para a bandeja (padrao DESLIGADO;
        // config antiga sem o campo tambem nasce desligada).
        public bool FecharParaBandeja { get; set; }
    }

    public class EntradaHistorico
    {
        public string Id { get; set; } = Guid.NewGuid().ToString("N");
        public string DataHora { get; set; } = "";
        public string Tipo { get; set; } = "";
        public string Titulo { get; set; } = "";
        public string Detalhe { get; set; } = "";
        public string? AjusteNome { get; set; }
        public bool? Ligado { get; set; }
        // v10.1: resultado real e valor anterior do registro (null em entradas
        // antigas = comportamento antigo, desfazer volta ao padrao do catalogo).
        public bool? Sucesso { get; set; }
        public bool? ValorAnteriorExistia { get; set; }
        public string? ValorAnterior { get; set; }
        public string? TipoValorAnterior { get; set; }
    }

    static class DadosApp
    {
        public static string Pasta =>
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Impulso");
        public static string ArquivoConfig => Path.Combine(Pasta, "config.json");
        public static string ArquivoHistorico => Path.Combine(Pasta, "histórico.json");

        public static ConfigApp CarregarConfig()
        {
            try
            {
                if (File.Exists(ArquivoConfig))
                {
                    var c = JsonSerializer.Deserialize<ConfigApp>(File.ReadAllText(ArquivoConfig));
                    if (c != null) return c;
                }
            }
            catch { }
            return new ConfigApp();
        }
        public static void SalvarConfig(ConfigApp c)
        {
            try
            {
                Directory.CreateDirectory(Pasta);
                string tmp = ArquivoConfig + ".tmp";
                File.WriteAllText(tmp, JsonSerializer.Serialize(c, new JsonSerializerOptions { WriteIndented = true }));
                File.Move(tmp, ArquivoConfig, true);
            }
            catch { }
        }
    }

    static class Historico
    {
        static readonly object trava = new object();
        static List<EntradaHistorico>? cache;

        static List<EntradaHistorico> Carregar()
        {
            if (cache != null) return cache;
            cache = new List<EntradaHistorico>();
            try
            {
                if (File.Exists(DadosApp.ArquivoHistorico))
                {
                    var lista = JsonSerializer.Deserialize<List<EntradaHistorico>>(
                        File.ReadAllText(DadosApp.ArquivoHistorico));
                    if (lista != null) cache = lista;
                }
            }
            catch { }
            return cache;
        }
        static void Salvar()
        {
            try
            {
                Directory.CreateDirectory(DadosApp.Pasta);
                string tmp = DadosApp.ArquivoHistorico + ".tmp";
                File.WriteAllText(tmp, JsonSerializer.Serialize(cache));
                File.Move(tmp, DadosApp.ArquivoHistorico, true);
            }
            catch { }
        }
        public static void Registrar(string tipo, string titulo, string detalhe,
                                     string? ajusteNome = null, bool? ligado = null,
                                     bool? sucesso = null, bool? valorAnteriorExistia = null,
                                     string? valorAnterior = null, string? tipoValorAnterior = null)
        {
            lock (trava)
            {
                var lista = Carregar();
                lista.Add(new EntradaHistorico {
                    DataHora = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                    Tipo = tipo, Titulo = titulo, Detalhe = detalhe,
                    AjusteNome = ajusteNome, Ligado = ligado, Sucesso = sucesso,
                    ValorAnteriorExistia = valorAnteriorExistia,
                    ValorAnterior = valorAnterior, TipoValorAnterior = tipoValorAnterior
                });
                if (lista.Count > 1000) lista.RemoveRange(0, lista.Count - 1000);
                Salvar();
            }
        }
        public static List<EntradaHistorico> Listar()
        {
            lock (trava) return Carregar().AsEnumerable().Reverse().ToList();
        }
        public static void Limpar()
        {
            lock (trava) { cache = new List<EntradaHistorico>(); Salvar(); }
        }
    }

    partial class Janela
    {
        ConfigApp config = new ConfigApp();
        Panel? sidePanel, faixaPanel, menuContainer;
        Label? rodapeLabel;
        readonly Dictionary<Ajuste, Toggle> togglesPorAjuste = new Dictionary<Ajuste, Toggle>();
        Action? atualizarHistorico;
        bool boostRodando = false;

        // ---------- Layout responsivo ----------
        // v11.3: tela cheia/maximizado acompanha. O conteudo (desenhado para
        // 1000px) escala para cima ate 1,48x e fica centralizado numa coluna
        // de no maximo 1480px, em vez de preso no canto esquerdo com metade
        // da tela vazia (print do Gabriel em 2560x1440). Sidebar alarga em
        // tela grande e o rodape fica sempre visivel abaixo do menu.
        void AjustarLayoutResponsivo()
        {
            try
            {
                int w = ClientSize.Width, h = ClientSize.Height;
                if (w < 400 || h < 300) return;
                int larguraSide = w >= 1900 ? 264 : w >= 1500 ? 240 : 220;
                if (sidePanel != null)
                {
                    sidePanel.Height = h;
                    sidePanel.Width = larguraSide;
                    foreach (Control c in sidePanel.Controls)
                        if (c is Icone) c.Left = larguraSide - 58;
                }
                if (faixaPanel != null) { faixaPanel.Height = h; faixaPanel.Left = larguraSide; }
                if (menuContainer != null)
                {
                    menuContainer.Width = larguraSide;
                    menuContainer.Height = Math.Max(80, h - 90 - 76);
                }
                foreach (var item in botoesMenu.Values)
                    item.Width = larguraSide - 32;
                if (rodapeLabel != null)
                {
                    rodapeLabel.Top = h - 56;
                    rodapeLabel.Width = larguraSide - 32;
                    rodapeLabel.Height = 44;
                }
                if (indicadorRolagemMenu != null)
                {
                    indicadorRolagemMenu.Top = h - 80;
                    indicadorRolagemMenu.Width = larguraSide - 32;
                    AtualizarIndicadorMenu();
                }
                int logH = logAberto ? 170 : 0;
                int barraTop = h - logH - (logAberto ? 12 : 0) - 30 - 8;
                int disponivel = Math.Max(300, w - larguraSide - 2);
                int larguraConteudo = Math.Min(disponivel, 1480);
                int esquerdaConteudo = larguraSide + 2 + (disponivel - larguraConteudo) / 2;
                conteudo.Location = new Point(esquerdaConteudo, 0);
                conteudo.Size = new Size(larguraConteudo, Math.Max(200, barraTop - 6));
                foreach (var p in paineis.Values)
                {
                    p.Size = conteudo.Size;
                    try { p.HorizontalScroll.Enabled = false; p.HorizontalScroll.Visible = false; } catch { }
                    foreach (Control c in p.Controls)
                        if ((c.Tag as string) == "cabecalho") c.Width = Math.Max(300, conteudo.Width);
                }
                int larguraLog = Math.Max(300, larguraConteudo - 48);
                barraLog.Location = new Point(esquerdaConteudo + 24, barraTop);
                barraLog.Width = larguraLog;
                btnLog.Left = larguraLog - btnLog.Width;
                logWrap.Location = new Point(esquerdaConteudo + 24, barraTop + 36);
                logWrap.Size = new Size(larguraLog, 170);
                log.Size = new Size(larguraLog - 36, 140);
                PosicionarControlesOperacao();
                EscalarConteudo(); // fluido para baixo (sem corte) e para cima (tela cheia)
                EscurecerRolagens(this);
            }
            catch { }
        }
        void AtualizarIndicadorMenu()
        {
            if (indicadorRolagemMenu == null || menuContainer == null) return;
            try
            {
                int conteudoMenu = menuContainer.DisplayRectangle.Height;
                int visivel = menuContainer.ClientSize.Height;
                int rolado = -menuContainer.AutoScrollPosition.Y;
                bool temMais = conteudoMenu > visivel + 4 && rolado < conteudoMenu - visivel - 4;
                indicadorRolagemMenu.Visible = temMais;
            }
            catch { }
        }
        void SalvarEstadoJanela()
        {
            try
            {
                config.Maximizado = WindowState == FormWindowState.Maximized;
                if (WindowState == FormWindowState.Normal)
                {
                    config.Largura = Width;
                    config.Altura = Height;
                }
                DadosApp.SalvarConfig(config);
            }
            catch { }
        }
        // Busca sem acento: "memória" encontra "Memória"
        static string NormalizarBusca(string texto)
        {
            string decomposto = (texto ?? "").Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder();
            foreach (char ch in decomposto)
                if (CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark)
                    sb.Append(char.ToLowerInvariant(ch));
            return sb.ToString();
        }
        void RegistrarHistorico(string tipo, string titulo, string detalhe,
                                string? ajusteNome = null, bool? ligado = null,
                                bool? sucesso = null, bool? valorAnteriorExistia = null,
                                string? valorAnterior = null, string? tipoValorAnterior = null)
        {
            Historico.Registrar(tipo, titulo, detalhe, ajusteNome, ligado, sucesso,
                                valorAnteriorExistia, valorAnterior, tipoValorAnterior);
            try { if (paineis.TryGetValue("Histórico", out var p) && p.Visible) atualizarHistorico?.Invoke(); }
            catch { }
        }
        void AtualizarTogglesAjustes()
        {
            foreach (var kv in togglesPorAjuste)
                try { kv.Value.Definir(AjusteLigado(kv.Key)); } catch { }
        }

        // ---------- Diálogos no padrão visual do app ----------
        Form NovoDialogo(string titulo, int w, int h)
        {
            var f = new Form {
                Text = titulo, Size = new Size(w, h), BackColor = Cores.BG, ForeColor = Cores.Texto,
                Font = new Font("Segoe UI", 10), FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false, MinimizeBox = false, ShowInTaskbar = false,
                StartPosition = FormStartPosition.CenterParent, AutoScaleMode = AutoScaleMode.Dpi
            };
            try { f.Icon = Icon; } catch { }
            f.Controls.Add(new Etiqueta {
                Text = titulo, Font = new Font("Segoe UI", 17, FontStyle.Bold), ForeColor = Cores.Accent,
                Location = new Point(24, 16), AutoSize = true
            });
            return f;
        }
        BotaoRedondo BotaoDialogo(Control pai, string texto, int x, int y, int w, int h, Color fundo)
        {
            var b = new BotaoRedondo {
                Text = texto, Location = new Point(x, y), Size = new Size(w, h), Raio = 16,
                BackColor = fundo, ForeColor = Cores.Texto, Font = new Font("Segoe UI", 10.5f, FontStyle.Bold)
            };
            b.FlatAppearance.MouseOverBackColor = Cores.Accent;
            pai.Controls.Add(b);
            return b;
        }
        Label TextoDialogo(Control pai, string texto, int x, int y, int w, int h, float tamanho = 10.5f, Color? cor = null)
        {
            var l = new Etiqueta {
                Text = texto, Location = new Point(x, y), Size = new Size(w, h),
                ForeColor = cor ?? Cores.Texto, Font = new Font("Segoe UI", tamanho)
            };
            pai.Controls.Add(l);
            return l;
        }

        // ---------- Onboarding (primeira abertura) ----------
        void MostrarOnboarding(bool forcado)
        {
            if (!forcado && config.OnboardingVisto) return;
            bool querRecomendados = false;
            using (var f = NovoDialogo("Bem-vindo ao Impulso", 660, 600))
            {
                TextoDialogo(f,
                    "Este programa deixa o Windows mais leve e rápido para jogar e trabalhar — " +
                    "sem conta, sem mensalidade e sem desativar antivírus, UAC ou proteções do sistema.\n\n" +
                    "O que ele faz:\n" +
                    "•  " + Catalogo.Todos.Count + " ajustes explicados um a um (Debloat, Windows, Mouse e Teclado), todos reversíveis no mesmo interruptor;\n" +
                    "•  Boost e limpeza de temporários (a Lixeira nunca é tocada);\n" +
                    "•  Manutenção, memória, inicialização, jogos, instalação de apps e testes;\n" +
                    "•  Histórico de tudo que foi aplicado, com desfazer por item.\n\n" +
                    "Antes de mexer, o recomendado é criar um ponto de restauração do Windows. " +
                    "Depois, se quiser, aplique só os ajustes marcados como RECOMENDADO — você confere a lista antes.",
                    24, 62, 612, 330);
                var btnRestauracao = BotaoDialogo(f, "Criar ponto de restauração", 24, 408, 300, 48, Cores.Card2);
                btnRestauracao.Click += async (s, e) =>
                {
                    btnRestauracao.Enabled = false;
                    btnRestauracao.Text = "Criando ponto...";
                    bool okPonto = await RodarPS("Ponto de restauração",
                        "Enable-ComputerRestore -Drive 'C:\\'; Checkpoint-Computer -Description 'Impulso " + ImpulsoInfo.VersaoCompleta + "' -RestorePointType MODIFY_SETTINGS; 'Ponto criado.'");
                    RegistrarHistorico("Sistema",
                        okPonto ? "Ponto de restauração criado" : "Ponto de restauração FALHOU",
                        okPonto ? "Criado a partir da tela de boas-vindas."
                                : "Não foi criado (veja o log; o Windows limita a 1 ponto a cada 24h).",
                        sucesso: okPonto);
                    btnRestauracao.Text = okPonto ? "Ponto criado (ver log)" : "Falhou - tentar de novo";
                    btnRestauracao.Enabled = !okPonto;
                };
                var btnRecomendados = BotaoDialogo(f, "Aplicar recomendados", 336, 408, 300, 48, Cores.Roxo);
                btnRecomendados.Click += (s, e) => { querRecomendados = true; f.Close(); };
                var btnComecar = BotaoDialogo(f, "Começar agora", 336, 470, 300, 48, Cores.Card2);
                btnComecar.Click += (s, e) => f.Close();
                TextoDialogo(f, "Você pode rever esta tela depois em Ferramentas. Versão " + ImpulsoInfo.VersaoCompleta + ".",
                    24, 486, 300, 40, 9f, Cores.Muted);
                f.ShowDialog(this);
            }
            config.OnboardingVisto = true;
            DadosApp.SalvarConfig(config);
            if (querRecomendados) AplicarRecomendadosGuiado();
        }

        // ---------- Aplicar recomendados (guiado) ----------
        void AplicarRecomendadosGuiado()
        {
            var pendentes = Catalogo.Todos
                .Where(a => a.Selo == "RECOMENDADO" && !AjusteLigado(a)).ToList();
            int jaAtivos = Catalogo.Todos.Count(a => a.Selo == "RECOMENDADO" && AjusteLigado(a));
            using (var f = NovoDialogo("Aplicar recomendados", 700, 640))
            {
                TextoDialogo(f,
                    pendentes.Count == 0
                        ? "Todos os ajustes RECOMENDADO já estão ativos neste PC (" + jaAtivos + "). Nada para fazer."
                        : pendentes.Count + " ajuste(s) RECOMENDADO ainda não estão ativos (" + jaAtivos +
                          " já estão). Confira a lista e confirme — cada um pode ser desfeito depois no interruptor ou no Histórico.",
                    24, 60, 652, 64);
                var lista = new TextBox {
                    Location = new Point(24, 132), Size = new Size(652, 330), Multiline = true, ReadOnly = true,
                    ScrollBars = ScrollBars.Vertical, BorderStyle = BorderStyle.None,
                    BackColor = Color.FromArgb(19, 22, 40), ForeColor = Cores.Texto,
                    Font = new Font("Segoe UI", 10),
                    Text = string.Join("\r\n", pendentes.Select(a =>
                        "• [" + a.Categoria + "] " + a.Nome + (a.Chave == null ? "  (por comando)" : "")))
                };
                f.Controls.Add(lista);
                var chkRestauracao = new CaixaMarcacao {
                    Text = "Criar ponto de restauração antes (recomendado)",
                    Location = new Point(24, 474), Size = new Size(520, 28), Checked = true,
                    ForeColor = Cores.Texto, Font = new Font("Segoe UI", 10.5f),
                    BackColor = Cores.BG
                };
                f.Controls.Add(chkRestauracao);
                var lblStatus = TextoDialogo(f, "", 24, 506, 652, 30, 10f, Cores.Accent);
                var btnAplicar = BotaoDialogo(f, "Aplicar " + pendentes.Count + " ajuste(s)", 356, 542, 320, 48, Cores.Roxo);
                var btnCancelar = BotaoDialogo(f, "Cancelar", 24, 542, 180, 48, Cores.Card2);
                btnCancelar.Click += (s, e) => f.Close();
                bool recomendadosConcluido = false;
                if (pendentes.Count == 0) { btnAplicar.Text = "Fechar"; btnAplicar.Click += (s, e) => f.Close(); }
                else btnAplicar.Click += async (s, e) =>
                {
                    if (recomendadosConcluido) { f.Close(); return; }
                    btnAplicar.Enabled = false;
                    btnCancelar.Enabled = false;
                    chkRestauracao.Enabled = false;
                    bool pontoOk = true;
                    if (chkRestauracao.Checked)
                    {
                        lblStatus.Text = "Criando ponto de restauração...";
                        pontoOk = await RodarPS("Ponto de restauração",
                            "Enable-ComputerRestore -Drive 'C:\\'; Checkpoint-Computer -Description 'Antes dos recomendados " + ImpulsoInfo.VersaoCompleta + "' -RestorePointType MODIFY_SETTINGS; 'Ponto criado.'");
                    }
                    int aplicados = 0, falhas = 0;
                    IniciarOperacao("Aplicar recomendados", cancelavel: false, abrirJa: true);
                    for (int i = 0; i < pendentes.Count; i++)
                    {
                        lblStatus.Text = "Aplicando " + (i + 1) + " de " + pendentes.Count + ": " + pendentes[i].Nome;
                        Etapa("Recomendados " + (i + 1) + " de " + pendentes.Count + ": " + pendentes[i].Nome + "...");
                        if (await AplicarAjuste(pendentes[i], true)) aplicados++;
                        else falhas++;
                    }
                    AtualizarTogglesAjustes();
                    string resumo = "Resumo: " + aplicados + " de " + pendentes.Count +
                        " ajuste(s) aplicado(s) com sucesso" +
                        (falhas > 0 ? ", " + falhas + " FALHOU/FALHARAM (veja o log e o Histórico)" : "") +
                        ". " + jaAtivos + " já estavam ativos. " +
                        (chkRestauracao.Checked
                            ? (pontoOk ? "Ponto de restauração criado antes. "
                                       : "ATENÇÃO: o ponto de restauração NÃO foi criado (veja o log). ")
                            : "") +
                        "Para desfazer qualquer um, use o interruptor dele ou a tela Histórico.";
                    lista.Text = resumo + "\r\n\r\n" + lista.Text;
                    lblStatus.Text = falhas == 0 ? "Concluído." : "Concluído com falhas (veja o resumo).";
                    EncerrarOperacao("Recomendados: " + aplicados + " aplicado(s), " + falhas + " falha(s).");
                    Etapa("✔ Recomendados: " + resumo);
                    RegistrarHistorico("Recomendados",
                        falhas == 0 ? "Aplicar recomendados concluído" : "Aplicar recomendados com falhas",
                        resumo, sucesso: falhas == 0);
                    recomendadosConcluido = true;
                    btnAplicar.Text = "Fechar";
                    btnAplicar.Enabled = true;
                };
                f.ShowDialog(this);
            }
        }

        // ---------- Boost guiado (confirmação, etapas, relatório) ----------
        async Task BoostGuiado()
        {
            if (boostRodando) { Log("O Boost já está rodando."); return; }
            string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            string windows = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
            string programData = Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData);
            long totalLiberado = 0;
            string detalheRam = "";

            (string nome, string desc, Func<Task<string>> executar) EtapaLimpeza(
                string nome, string desc, Novo_CatLimpeza cat, bool pararUpdate = false)
            {
                return (nome, desc, async () =>
                {
                    long antes = await Task.Run(() => Novo_TamanhoCat(cat));
                    bool parouUpdate = false;
                    try
                    {
                        if (pararUpdate)
                        {
                            var rStop = await Novo_RodarProcesso("net", "stop wuauserv", 60000);
                            parouUpdate = rStop.codigo == 0 || rStop.timeout;
                            if (rStop.codigo != 0)
                                Log("Boost: não foi possível parar o wuauserv (código " + rStop.codigo +
                                    "); limpando o que der e religando no final se ele parou.");
                        }
                        long liberado = await Task.Run(() => Novo_LimparCat(cat));
                        totalLiberado += liberado;
                        return Novo_FormatarBytes(liberado) + " liberados (havia " + Novo_FormatarBytes(antes) + ")";
                    }
                    finally
                    {
                        // Religa o Windows Update mesmo se a limpeza falhar no meio.
                        if (pararUpdate && parouUpdate)
                        {
                            var rStart = await Novo_RodarProcesso("net", "start wuauserv", 60000);
                            if (rStart.codigo != 0)
                                Log("ATENÇÃO: não foi possível religar o wuauserv (código " + rStart.codigo +
                                    "). Ele volta sozinho ao reiniciar, ou rode 'net start wuauserv' como administrador.");
                        }
                    }
                });
            }

            var etapas = new List<(string nome, string desc, Func<Task<string>> executar)>
            {
                EtapaLimpeza("Temporários do usuário", "Arquivos temporários dos programas (%TEMP%).",
                    new Novo_CatLimpeza { Pastas = new[] { Path.GetTempPath() }, SomenteAntigos24h = true }),
                EtapaLimpeza("Temporários do Windows", "Pasta Temp do sistema.",
                    new Novo_CatLimpeza { Pastas = new[] { Path.Combine(windows, "Temp") }, SomenteAntigos24h = true }),
                EtapaLimpeza("Cache do Windows Update", "Instaladores de atualizações já baixados (serviço parado e religado).",
                    new Novo_CatLimpeza { Pastas = new[] { Path.Combine(windows, "SoftwareDistribution", "Download") } }, true),
                EtapaLimpeza("Relatórios de erro", "Relatórios de travamento (WER) guardados pelo Windows.",
                    new Novo_CatLimpeza { Pastas = new[] {
                        Path.Combine(programData, "Microsoft", "Windows", "WER", "ReportArchive"),
                        Path.Combine(programData, "Microsoft", "Windows", "WER", "ReportQueue") } }),
                EtapaLimpeza("Miniaturas do Explorer", "Cache de miniaturas; recriado sozinho quando precisar.",
                    new Novo_CatLimpeza { Padroes = new[] {
                        Path.Combine(local, "Microsoft", "Windows", "Explorer") + "|thumbcache_*.db" } }),
                ("Limpar cache DNS", "Resolve site que não abre ou aponta para o endereço errado.", async () =>
                {
                    var r = await Novo_RodarProcesso("ipconfig", "/flushdns", 30000);
                    return r.codigo == 0 ? "cache DNS limpo" : "não foi possível (código " + r.codigo + ")";
                }),
                ("TRIM do SSD", "Avisa o SSD quais blocos estão livres (unidade C:).", async () =>
                {
                    string saida = await Novo_PS_Saida("Optimize-Volume -DriveLetter C -ReTrim; 'OK'");
                    return saida.Contains("OK") ? "TRIM executado" : "verifique o log";
                }),
                ("Modo de Jogo", "Ativa o Modo de Jogo do Windows.", () =>
                {
                    using (var k = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\GameBar"))
                        k.SetValue("AutoGameModeEnabled", 1, RegistryValueKind.DWord);
                    return Task.FromResult("ativado");
                }),
                ("Liberar memória RAM", "Esvazia a memória de trabalho dos programas pesados.", async () =>
                {
                    detalheRam = await Task.Run(() => LiberarMemoria());
                    return detalheRam;
                }),
            };

            using (var f = NovoDialogo("Boost total", 700, 700))
            {
                TextoDialogo(f,
                    "O Boost executa as etapas abaixo, uma de cada vez. A Lixeira NÃO é tocada, " +
                    "nenhum programa é fechado e nada é desinstalado. Arquivos em uso são pulados.",
                    24, 60, 652, 52);
                var rotulos = new List<Label>();
                int y = 122;
                foreach (var etapa in etapas)
                {
                    var l = TextoDialogo(f, "○  " + etapa.nome + " — " + etapa.desc, 24, y, 652, 40, 10f, Cores.Muted);
                    rotulos.Add(l);
                    y += 42;
                }
                // barra de progresso desenhada
                var barraFundo = new PainelSolido { Location = new Point(24, y + 8), Size = new Size(652, 16), BackColor = Cores.Card2 };
                var barraCheia = new PainelSolido { Location = new Point(0, 0), Size = new Size(0, 16), BackColor = Cores.Accent };
                barraFundo.Controls.Add(barraCheia);
                f.Controls.Add(barraFundo);
                var lblRelatorio = TextoDialogo(f, "", 24, y + 36, 652, 66, 10.5f, Cores.Accent);
                var btnIniciar = BotaoDialogo(f, "Iniciar Boost", 356, 612, 320, 48, Cores.Roxo);
                var btnCancelar = BotaoDialogo(f, "Cancelar", 24, 612, 180, 48, Cores.Card2);
                btnCancelar.Click += (s, e) => { if (!boostRodando) f.Close(); };
                var conclusao = new TaskCompletionSource<bool>();
                bool boostConcluido = false;
                btnIniciar.Click += async (s, e) =>
                {
                    if (boostConcluido) { f.Close(); return; }
                    if (boostRodando) return;
                    boostRodando = true;
                    btnIniciar.Enabled = false;
                    btnCancelar.Enabled = false;
                    var cronometro = Stopwatch.StartNew();
                    var resultados = new List<string>();
                    Log("=== BOOST TOTAL (" + ImpulsoInfo.VersaoCompleta + ") ===");
                    for (int i = 0; i < etapas.Count; i++)
                    {
                        rotulos[i].ForeColor = Cores.Amarelo;
                        rotulos[i].Text = "◐  " + etapas[i].nome + " — executando...";
                        string resultado;
                        try { resultado = await etapas[i].executar(); }
                        catch (Exception ex) { resultado = "erro: " + ex.Message; }
                        resultados.Add(etapas[i].nome + ": " + resultado);
                        rotulos[i].ForeColor = resultado.StartsWith("erro:") ? Cores.Vermelho : Cores.Verde;
                        rotulos[i].Text = "●  " + etapas[i].nome + " — " + resultado;
                        barraCheia.Width = (int)(652.0 * (i + 1) / etapas.Count);
                        Etapa("Boost " + (i + 1) + " de " + etapas.Count + " — " + etapas[i].nome + ": " + resultado);
                    }
                    cronometro.Stop();
                    string relatorio = "Relatório: " + Novo_FormatarBytes(totalLiberado) +
                        " de espaço liberado no disco em " + cronometro.Elapsed.TotalSeconds.ToString("0") +
                        " s. " + detalheRam + " A Lixeira não foi tocada.";
                    lblRelatorio.Text = relatorio;
                    Log("=== BOOST CONCLUÍDO === " + relatorio);
                    bool boostOk = !resultados.Any(r => r.Contains(": erro:"));
                    RegistrarHistorico("Boost",
                        boostOk ? "Boost total concluído" : "Boost total com falhas",
                        relatorio + " Etapas: " + string.Join("; ", resultados),
                        sucesso: boostOk);
                    AtualizarTelemetria();
                    boostRodando = false;
                    boostConcluido = true;
                    btnIniciar.Text = "Fechar";
                    btnIniciar.Enabled = true;
                    conclusao.TrySetResult(true);
                };
                f.ShowDialog(this);
            }
        }

        // ---------- Histórico ----------
        void MontarHistorico()
        {
            var p = NovoPainel("Histórico",
                "Tudo que o app aplicou neste PC, com data e hora. Ajustes têm botão Desfazer. Fica salvo em %AppData%\\Impulso\\histórico.json.");
            var topo = CardBase(p, 26, 96, 944, 108);
            Novo_TituloCard(topo, "relogio", "Registro de ações",
                "Ajustes aplicados/desfeitos, Boost, limpezas e instalações. O histórico é só deste PC e não sai daqui.");
            var btnAtualizar = Novo_Botao(topo, "Atualizar", 14, 62, 160, 38, Cores.Card2);
            var btnPasta = Novo_Botao(topo, "Abrir pasta de dados", 188, 62, 230, 38, Cores.Card2);
            btnPasta.Click += (s, e) =>
            {
                try
                {
                    Directory.CreateDirectory(DadosApp.Pasta);
                    Process.Start(new ProcessStartInfo("explorer.exe", "\"" + DadosApp.Pasta + "\"") { UseShellExecute = true });
                }
                catch (Exception ex) { Log("ERRO ao abrir a pasta de dados: " + ex.Message); }
            };
            var btnLimpar = Novo_Botao(topo, "Limpar histórico", 736, 62, 194, 38, Color.FromArgb(140, 40, 50));
            btnLimpar.Click += (s, e) =>
            {
                var resp = MessageBox.Show("Apagar todo o histórico de ações? Os ajustes aplicados continuam como estão; só o registro some.",
                    "Limpar histórico", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
                if (resp != DialogResult.Yes) return;
                Historico.Limpar();
                atualizarHistorico?.Invoke();
                Log("Histórico limpo.");
            };
            var container = new PainelSolido { Location = new Point(26, 218), Size = new Size(944, 100), BackColor = Cores.BG };
            p.Controls.Add(container);
            var espacador = new Etiqueta { Text = "", Size = new Size(10, 10) };
            p.Controls.Add(espacador);

            atualizarHistorico = () =>
            {
                Novo_LimparContainer(container);
                var entradas = Historico.Listar();
                int yy = 0;
                if (entradas.Count == 0)
                {
                    Novo_Label(container, "Nenhuma ação registrada ainda. Aplique um ajuste ou rode o Boost e ele aparece aqui.",
                        10, 10, 860, 28, Cores.Muted, 10.5f);
                    yy = 48;
                }
                foreach (var entrada in entradas.Take(200))
                {
                    var card = CardBase(container, 0, yy, 944, 76);
                    string quando = entrada.DataHora;
                    if (DateTime.TryParseExact(entrada.DataHora, "yyyy-MM-dd HH:mm:ss",
                            CultureInfo.InvariantCulture, DateTimeStyles.None, out var dt))
                        quando = dt.ToString("dd/MM/yyyy HH:mm");
                    Novo_Label(card, quando + "  •  " + entrada.Tipo.ToUpper(), 16, 8, 700, 20, Cores.Accent, 8.5f, true);
                    Novo_Label(card, entrada.Titulo, 16, 28, 700, 22, Cores.Texto, 11f, true);
                    Novo_Label(card, Novo_Truncar(entrada.Detalhe, 130), 16, 50, 700, 20, Cores.Muted, 8.5f);
                    if (entrada.AjusteNome != null && entrada.Ligado.HasValue && entrada.Sucesso != false)
                    {
                        var ajuste = Catalogo.Todos.FirstOrDefault(a => a.Nome == entrada.AjusteNome);
                        if (ajuste != null)
                        {
                            bool alvo = !entrada.Ligado.Value;
                            var btn = Novo_Botao(card, alvo ? "Reaplicar" : "Desfazer", 796, 20, 132, 38, Cores.Card2);
                            var ajusteLocal = ajuste;
                            btn.Click += async (s2, e2) =>
                            {
                                btn.Enabled = false;
                                await AplicarAjuste(ajusteLocal, alvo);
                                AtualizarTogglesAjustes();
                                atualizarHistorico?.Invoke();
                            };
                        }
                    }
                    yy += 76 + 10;
                }
                container.Height = yy + 6;
                espacador.Location = new Point(26, 218 + container.Height + 16);
                EscalarConteudo();
            };
            btnAtualizar.Click += (s, e) => atualizarHistorico?.Invoke();
            atualizarHistorico();
        }

        // ---------- Cores da tela ----------
        [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr hWnd);
        [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);
        [DllImport("gdi32.dll")] static extern bool SetDeviceGammaRamp(IntPtr hDC, ushort[] ramp);

        static bool AplicarGama(double gama, double contraste)
        {
            try
            {
                var ramp = new ushort[768];
                for (int i = 0; i < 256; i++)
                {
                    double v = Math.Pow(i / 255.0, 1.0 / gama);
                    v = (v - 0.5) * contraste + 0.5;
                    v = Math.Max(0, Math.Min(1, v));
                    ushort valor = (ushort)Math.Round(v * 65535);
                    ramp[i] = valor; ramp[256 + i] = valor; ramp[512 + i] = valor;
                }
                IntPtr dc = GetDC(IntPtr.Zero);
                if (dc == IntPtr.Zero) return false;
                try { return SetDeviceGammaRamp(dc, ramp); }
                finally { ReleaseDC(IntPtr.Zero, dc); }
            }
            catch { return false; }
        }
        // Vibração digital NVIDIA: valor SaturationRegistryKey (percentual; 50 = neutro)
        // em HKLM\...\Services\nvlddmkm\State\DisplayDatabase\<monitor>. Só grava onde o
        // valor já existe (criado pelo painel NVIDIA); o driver pode reler só ao reiniciar.
        static (int gravados, string detalhe) AplicarVibracaoNvidia(int percentual)
        {
            int gravados = 0;
            try
            {
                using (var banco = Registry.LocalMachine.OpenSubKey(
                    @"SYSTEM\CurrentControlSet\Services\nvlddmkm\State\DisplayDatabase", true))
                {
                    if (banco == null) return (0, "chave DisplayDatabase não encontrada");
                    foreach (string nome in banco.GetSubKeyNames())
                    {
                        using (var monitor = banco.OpenSubKey(nome, true))
                        {
                            if (monitor == null) continue;
                            if (monitor.GetValue("SaturationRegistryKey") == null) continue;
                            monitor.SetValue("SaturationRegistryKey", percentual, RegistryValueKind.DWord);
                            gravados++;
                        }
                    }
                }
            }
            catch (Exception ex) { return (gravados, ex.Message); }
            return (gravados, gravados > 0 ? "gravado em " + gravados + " monitor(es)"
                                           : "nenhum monitor com SaturationRegistryKey (abra o painel NVIDIA uma vez)");
        }
        static string FabricanteGpu(string gpu)
        {
            string g = (gpu ?? "").ToUpperInvariant();
            if (g.Contains("NVIDIA") || g.Contains("GEFORCE") || g.Contains("RTX") || g.Contains("GTX")) return "NVIDIA";
            if (g.Contains("AMD") || g.Contains("RADEON")) return "AMD";
            if (g.Contains("INTEL")) return "Intel";
            return "outra";
        }
        // chave, nome, descrição, gama, contraste, vibração NVIDIA (%)
        static readonly (string chave, string nome, string desc, double gama, double contraste, int vibracao)[] PerfisCor =
        {
            ("default", "Padrão", "Neutro, como o monitor veio. Gama 1,00 e vibração 50%.", 1.00, 1.00, 50),
            ("fps", "FPS", "Sombras mais claras para enxergar inimigo e cores fortes. Gama 1,18, vibração 72%.", 1.18, 1.08, 72),
            ("filme", "Filme", "Preto mais fundo e cor suave para assistir. Gama 0,92, vibração 58%.", 0.92, 1.05, 58),
            ("vivo", "Vivo", "Cor bem saturada para o dia a dia. Gama 1,08, vibração 80%.", 1.08, 1.14, 80),
        };
        string AplicarPerfilCor(string chave, bool registrar)
        {
            var perfil = PerfisCor.FirstOrDefault(pf => pf.chave == chave);
            if (perfil.chave == null) perfil = PerfisCor[0];
            bool gamaOk = AplicarGama(perfil.gama, perfil.contraste);
            string fabricante = FabricanteGpu(hw.GPU);
            string parteVibracao;
            if (fabricante == "NVIDIA")
            {
                var (gravados, detalhe) = AplicarVibracaoNvidia(perfil.vibracao);
                parteVibracao = gravados > 0
                    ? "Vibração digital " + perfil.vibracao + "% " + detalhe +
                      " no registro do driver (pode valer só depois de reiniciar ou reabrir o painel NVIDIA)."
                    : "Vibração digital NÃO aplicada: " + detalhe + ". Ajuste manualmente no painel NVIDIA.";
            }
            else
            {
                parteVibracao = "Saturação de verdade nesta GPU (" + fabricante +
                    ") só pelo painel do fabricante — veja as instruções abaixo. Aqui foi aplicado só gama/contraste.";
            }
            string resultado = "Perfil " + perfil.nome + ": gama/contraste do Windows " +
                (gamaOk ? "aplicados" : "NÃO aplicados (o driver bloqueou a rampa de gama)") + ". " + parteVibracao;
            config.PerfilCor = perfil.chave;
            DadosApp.SalvarConfig(config);
            Log("Cores da tela - " + resultado);
            if (registrar) RegistrarHistorico("Cores", "Perfil de cor " + perfil.nome + " aplicado", resultado);
            return resultado;
        }
        void ReaplicarPerfilCorSalvo()
        {
            // A rampa de gama do Windows zera ao reiniciar/deslogar; reaplica a escolha salva.
            if (!string.IsNullOrEmpty(config.PerfilCor) && config.PerfilCor != "default")
                AplicarPerfilCor(config.PerfilCor, false);
        }
        void MontarCores()
        {
            var p = NovoPainel("Cores da tela",
                "Perfis de cor com um clique: gama/contraste do Windows em qualquer GPU e vibração digital via registro nas NVIDIA.");
            string fabricante = FabricanteGpu(hw.GPU);
            var topo = CardBase(p, 26, 96, 944, 168);
            topo.Controls.Add(new Icone("olho", Cores.CorIcone("olho"), 34) { Location = new Point(14, 12) });
            Novo_Label(topo, "Sua placa: " + hw.GPU, 58, 12, 866, 26, Cores.Texto, 12f, true);
            Novo_Label(topo,
                "O que é aplicado de verdade: (1) gama e contraste pela rampa de cor do Windows — vale na hora, " +
                "mas zera ao reiniciar ou deslogar (o app reaplica ao abrir); (2) nas NVIDIA, a vibração digital é gravada " +
                "no registro do driver (SaturationRegistryKey), e o driver pode reler só ao reiniciar. " +
                "Saturação em AMD/Intel não tem registro confiável: use o painel do fabricante (instruções abaixo).",
                58, 42, 866, 78, Cores.Muted, 9.5f);
            var lblStatus = Novo_Label(topo, "Perfil salvo: " +
                (PerfisCor.FirstOrDefault(pf => pf.chave == config.PerfilCor).nome ?? "nenhum"),
                14, 130, 916, 30, Cores.Accent, 10f, true);

            int x = 26;
            foreach (var perfil in PerfisCor)
            {
                var card = CardBase(p, x, 278, 224, 196);
                Novo_Label(card, perfil.nome, 14, 12, 196, 28, Cores.Texto, 14f, true);
                Novo_Label(card, perfil.desc, 14, 46, 196, 84, Cores.Muted, 9f);
                var perfilLocal = perfil;
                var btn = Novo_Botao(card, "Aplicar", 14, 138, 196, 42,
                    perfil.chave == "default" ? Cores.Card2 : Cores.Roxo);
                btn.Click += (s, e) => { lblStatus.Text = AplicarPerfilCor(perfilLocal.chave, true); };
                x += 224 + 16;
            }

            // faixa de teste: degradê de cores + escala de cinza
            var teste = CardBase(p, 26, 490, 944, 120);
            Novo_Label(teste, "Confira aqui: as cores devem ficar separadas, sem virar um bloco só; o cinza escuro deve dar para distinguir do preto.",
                14, 10, 916, 24, Cores.Muted, 9.5f);
            var faixaTeste = new PainelSolido { Location = new Point(14, 42), Size = new Size(916, 62), BackColor = Cores.Card };
            faixaTeste.Paint += (s, e) =>
            {
                var g = e.Graphics;
                using (var grad = new LinearGradientBrush(new Rectangle(0, 0, 916, 30),
                    Color.Red, Color.Violet, LinearGradientMode.Horizontal))
                {
                    var cores = new ColorBlend(7) {
                        Colors = new[] { Color.Red, Color.Orange, Color.Yellow, Color.Lime,
                                         Color.Cyan, Color.Blue, Color.Violet },
                        Positions = new[] { 0f, 0.17f, 0.34f, 0.5f, 0.67f, 0.84f, 1f }
                    };
                    grad.InterpolationColors = cores;
                    g.FillRectangle(grad, 0, 0, 916, 30);
                }
                for (int i = 0; i < 16; i++)
                {
                    int v = i * 255 / 15;
                    using (var b = new SolidBrush(Color.FromArgb(v, v, v)))
                        g.FillRectangle(b, i * 916 / 16, 34, 916 / 16, 28);
                }
            };
            teste.Controls.Add(faixaTeste);

            var instrucoes = CardBase(p, 26, 626, 944, 236);
            string textoInstrucoes =
                fabricante == "NVIDIA"
                    ? "Painel NVIDIA (saturação garantida): botão direito na área de trabalho → Painel de Controle NVIDIA → " +
                      "Vídeo → Ajustar as configurações de cor da área de trabalho → marque \"Usar configurações da NVIDIA\" → " +
                      "Vibração digital: Padrão 50%, FPS 72%, Filme 58%, Vivo 80% → Aplicar. " +
                      "Se o perfil daqui não mudar a saturação na hora, é o driver que ainda não releu o registro: reinicie ou use o painel."
                    : fabricante == "AMD"
                    ? "AMD Software: Adrenalin (saturação garantida): engrenagem → Tela (Display) → Cor personalizada (Custom Color) ligada → " +
                      "Saturação (neutro = 100): Padrão 100, FPS 145, Filme 115, Vivo 160. " +
                      "Os perfis daqui ajustam só gama/contraste do Windows."
                    : fabricante == "Intel"
                    ? "Intel Graphics Command Center (saturação garantida): Tela → Cor → Saturação: Padrão neutro, FPS alto, Filme leve, Vivo bem alto. " +
                      "Os perfis daqui ajustam só gama/contraste do Windows."
                    : "GPU não reconhecida (" + hw.GPU + "): os perfis daqui ajustam só gama/contraste do Windows. " +
                      "Para saturação, procure o controle de cor no painel do fabricante da placa ou no menu do monitor.";
            instrucoes.Controls.Add(new Icone("monitor", Cores.CorIcone("monitor"), 34) { Location = new Point(14, 12) });
            Novo_Label(instrucoes, "Instruções do painel da GPU", 58, 12, 866, 26, Cores.Texto, 12f, true);
            Novo_Label(instrucoes, textoInstrucoes, 58, 42, 866, 112, Cores.Muted, 9.5f);
            Novo_Label(instrucoes,
                "Aviso honesto: gama/contraste não é saturação. Em HDR, alguns drivers ignoram a rampa de gama. " +
                "Nada aqui promete FPS a mais — é só cor.",
                14, 170, 916, 52, Cores.Amarelo, 9.5f);
            Novo_Espacador(p, 878);
        }

        // ---------- Extras na tela Ferramentas ----------
        void MontarExtrasFerramentas()
        {
            if (!paineis.TryGetValue("Ferramentas", out var p)) return;
            var card = CardBase(p, 26, 898, 944, 196);
            Novo_TituloCard(card, "raio", "Começo rápido e registro",
                "Aplicar só os ajustes RECOMENDADO com revisão, rever a tela de boas-vindas, abrir o Histórico de ações ou ajustar as Cores da tela.");
            Novo_Botao(card, "Aplicar recomendados", 14, 92, 260, 48, Cores.Roxo)
                .Click += (s, e) => AplicarRecomendadosGuiado();
            Novo_Botao(card, "Ver boas-vindas", 288, 92, 220, 48, Cores.Card2)
                .Click += (s, e) => MostrarOnboarding(true);
            Novo_Botao(card, "Histórico", 522, 92, 180, 48, Cores.Card2)
                .Click += (s, e) => Mostrar("Histórico");
            Novo_Botao(card, "Cores da tela", 716, 92, 214, 48, Cores.Card2)
                .Click += (s, e) => Mostrar("Cores da tela");
            Novo_Label(card, "Dados locais (configuração e histórico) em %AppData%\\Impulso. Versão " + ImpulsoInfo.VersaoCompleta + ".",
                14, 154, 916, 24, Cores.Muted, 9f);
            Novo_Espacador(p, 1110);
        }
    }
}
