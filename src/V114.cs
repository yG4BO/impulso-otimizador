using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Management;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Win32;

namespace Impulso
{
    // ---------- v11.4: fundo do pai, para canto arredondado sem caixa ----------
    // Pinta exatamente o que esta atras do controle: o gradiente do card
    // (PainelRedondo) recortado na posicao dele, ou a cor solida do pai.
    // E o que mata o cantinho branco/cinza de botao e checkbox: fora do
    // arredondado aparece o card, nao uma cor qualquer do Windows.
    static class FundoTema
    {
        public static void Pintar(Graphics g, Control controle)
        {
            var pai = controle.Parent;
            if (pai is PainelRedondo)
            {
                var corpo = new RectangleF(-controle.Left, -controle.Top,
                    Math.Max(1, pai.Width - 3), Math.Max(1, pai.Height - 6));
                using (var grad = new LinearGradientBrush(corpo, Cores.Card2, Cores.Card,
                           LinearGradientMode.Vertical))
                    g.FillRectangle(grad, controle.ClientRectangle);
                return;
            }
            Color fundo = Cores.BG;
            for (var c = pai; c != null; c = c.Parent)
            {
                if (c.BackColor != Color.Transparent) { fundo = c.BackColor; break; }
            }
            if (controle.BackColor != Color.Transparent && controle is CaixaMarcacao)
                fundo = controle.BackColor;
            using (var b = new SolidBrush(fundo))
                g.FillRectangle(b, controle.ClientRectangle);
        }
    }

    // ---------- v11.4: checkbox desenhado no tema ----------
    // O CheckBox nativo aparecia como quadradinho cinza no print do Gabriel
    // (o tema/mod do Windows dele pinta a caixa fora do nosso controle).
    // Esta caixa e 100% desenhada: desmarcada = contorno neon suave sobre o
    // fundo do card; marcada = verde-agua preenchido com check escuro.
    // Clicavel, focavel com Tab e alterna com Espaco/Enter.
    class CaixaMarcacao : Control
    {
        bool _checked;
        bool hover;
        public event EventHandler? CheckedChanged;

        public bool Checked
        {
            get => _checked;
            set
            {
                if (_checked == value) return;
                _checked = value;
                Invalidate();
                CheckedChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        public CaixaMarcacao()
        {
            Size = new Size(24, 24);
            Cursor = Cursors.Hand;
            TabStop = true;
            // v11.4.1: Control puro NAO aceita BackColor transparente sem
            // SupportsTransparentBackColor (crash de abertura da v11.4).
            // O estilo vem ANTES da cor; quem pinta o fundo de verdade e o
            // FundoTema (gradiente/cor solida do pai), sem transparencia real.
            SetStyle(ControlStyles.SupportsTransparentBackColor |
                     ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            BackColor = Color.Transparent;
            ForeColor = Cores.Texto;
            Font = new Font("Segoe UI", 10);
            AccessibleRole = AccessibleRole.CheckButton;
        }
        protected override bool ShowFocusCues => false;
        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }
        protected override void OnClick(EventArgs e)
        {
            if (Enabled) { Focus(); Checked = !Checked; }
            base.OnClick(e);
        }
        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (Enabled && (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter))
            {
                Checked = !Checked;
                e.Handled = true;
                e.SuppressKeyPress = true;
            }
            base.OnKeyDown(e);
        }
        protected override void OnPaintBackground(PaintEventArgs e) => FundoTema.Pintar(e.Graphics, this);
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            FundoTema.Pintar(g, this);

            float lado = Math.Min(22f, Height - 2);
            var caixa = new RectangleF(1, (Height - lado) / 2f, lado, lado);
            if (!Enabled)
            {
                Desenho.Preencher(g, caixa, 7, Color.FromArgb(42, 46, 70));
                using (var pen = new Pen(Color.FromArgb(80, 88, 120), 1.4f))
                    Desenho.Contorno(g, caixa, 7, pen);
            }
            else if (_checked)
            {
                using (var grad = new LinearGradientBrush(caixa, Cores.Accent,
                           Color.FromArgb(0, 190, 160), LinearGradientMode.Vertical))
                    Desenho.Preencher(g, caixa, 7, grad);
                using (var pen = new Pen(Color.FromArgb(8, 24, 28), 2.6f)
                       { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
                {
                    float x = caixa.X, y = caixa.Y, s = lado;
                    g.DrawLines(pen, new[]
                    {
                        new PointF(x + s * 0.24f, y + s * 0.52f),
                        new PointF(x + s * 0.43f, y + s * 0.71f),
                        new PointF(x + s * 0.78f, y + s * 0.30f)
                    });
                }
            }
            else
            {
                Desenho.Preencher(g, caixa, 7,
                    hover ? Color.FromArgb(34, 44, 74) : Color.FromArgb(16, 20, 38));
                using (var pen = new Pen(hover || Focused ? Cores.Accent
                                             : Color.FromArgb(96, 150, 160), 1.6f))
                    Desenho.Contorno(g, caixa, 7, pen);
            }
            if (Focused && Enabled)
                using (var pen = new Pen(Color.FromArgb(140, Cores.Accent), 1))
                    Desenho.Contorno(g, new RectangleF(0.5f, (Height - lado) / 2f - 0.5f,
                        lado + 1, lado + 1), 8, pen);

            if (!string.IsNullOrEmpty(Text))
                TextRenderer.DrawText(g, Text, Font,
                    new Rectangle((int)(lado + 10), 0, Math.Max(10, Width - (int)lado - 12), Height),
                    Enabled ? ForeColor : Cores.Muted,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.Left |
                    TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }
    }

    // ---------- v11.4: faixa de categoria arredondada ----------
    // Antes era um painel quadrado com gradiente + etiqueta por cima: a
    // etiqueta pintava o fundo solido do pai (quase-preto) e virava a barra
    // preta quadrada do print. Agora icone, titulo e contador sao desenhados
    // direto na faixa arredondada, sem filho por cima, em qualquer largura.
    class FaixaCategoria : Panel
    {
        public string Titulo = "";
        public string IconeTipo = "lista";
        string _direita = "";
        public string Direita
        {
            get => _direita;
            set { if (_direita != value) { _direita = value; Invalidate(); } }
        }

        public FaixaCategoria()
        {
            DoubleBuffered = true;
            BackColor = Cores.BG;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        }
        protected override void OnPaintBackground(PaintEventArgs e)
        {
            using (var b = new SolidBrush(Cores.BG))
                e.Graphics.FillRectangle(b, ClientRectangle);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var b = new SolidBrush(Cores.BG))
                g.FillRectangle(b, ClientRectangle);
            var faixa = new RectangleF(0.5f, 0.5f, Math.Max(10, Width - 1), Math.Max(10, Height - 1));
            using (var grad = new LinearGradientBrush(faixa,
                       Color.FromArgb(10, 46, 50), Color.FromArgb(26, 18, 54),
                       LinearGradientMode.Horizontal))
                Desenho.Preencher(g, faixa, 16, grad);
            using (var pen = new Pen(Color.FromArgb(90, Cores.Accent), 1))
                Desenho.Contorno(g, faixa, 16, pen);
            // linha neon fina na base, dentro do arredondado
            var estado = g.Save();
            using (var path = Desenho.Arredondado(faixa, 16)) g.SetClip(path);
            using (var grad = new LinearGradientBrush(
                       new RectangleF(0, Height - 3, Math.Max(1, Width), 3),
                       Cores.Accent, Cores.Roxo, LinearGradientMode.Horizontal))
                g.FillRectangle(grad, 0, Height - 3, Width, 3);
            g.Restore(estado);

            int tamIcone = Math.Min(30, Height - 12);
            var est2 = g.Save();
            g.TranslateTransform(14, (Height - tamIcone) / 2f);
            new Icone(IconeTipo, Cores.CorIcone(IconeTipo), tamIcone).DesenharEm(g, tamIcone, tamIcone);
            g.Restore(est2);
            using (var f = new Font("Segoe UI", 12f, FontStyle.Bold))
                TextRenderer.DrawText(g, Titulo, f,
                    new Rectangle(54, 0, Math.Max(50, Width - 220), Height), Cores.Texto,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.Left |
                    TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            if (_direita != "")
                using (var f = new Font("Segoe UI", 10f, FontStyle.Bold))
                    TextRenderer.DrawText(g, _direita, f,
                        new Rectangle(Math.Max(60, Width - 180), 0, 164, Height), Cores.Accent,
                        TextFormatFlags.VerticalCenter | TextFormatFlags.Right |
                        TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }
    }

    // ---------- v11.4: barra de progresso no tema ----------
    // Substitui o ProgressBar nativo (cinza/verde do Windows) do teste de
    // velocidade por uma barra arredondada neon, igual as outras do app.
    class BarraProgressoNeon : Control
    {
        int _valor;
        public int Value
        {
            get => _valor;
            set
            {
                int v = Math.Max(0, Math.Min(100, value));
                if (_valor != v) { _valor = v; Invalidate(); }
            }
        }
        public BarraProgressoNeon()
        {
            DoubleBuffered = true;
            // v11.4.1: mesmo crash do CaixaMarcacao - estilo antes da cor.
            SetStyle(ControlStyles.SupportsTransparentBackColor |
                     ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            BackColor = Color.Transparent;
        }
        protected override void OnPaintBackground(PaintEventArgs e) => FundoTema.Pintar(e.Graphics, this);
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            FundoTema.Pintar(g, this);
            float raio = Height / 2f;
            Desenho.Preencher(g, new RectangleF(0, 0, Width, Height), raio, Cores.Card2);
            float w = Width * _valor / 100f;
            if (w > Height * 0.6f)
                using (var grad = new LinearGradientBrush(new RectangleF(0, 0, w, Height),
                           Cores.Accent, Cores.Roxo, LinearGradientMode.Horizontal))
                    Desenho.Preencher(g, new RectangleF(0, 0, w, Height), raio, grad);
            using (var pen = new Pen(Cores.Borda))
                Desenho.Contorno(g, new RectangleF(0.5f, 0.5f, Width - 1, Height - 1), raio, pen);
        }
    }

    partial class Janela
    {
        // ================= v11.4: atualizacao via GitHub Releases =================
        // Ao abrir (se a opcao estiver ligada), consulta em segundo plano a
        // release mais recente no GitHub, com timeout curto. Offline ou erro:
        // silencio total, nada trava e nenhum aviso aparece. Havendo versao
        // mais nova, mostra aviso discreto no Painel e na tela Sobre, com
        // botao que abre a pagina da release no navegador. O app NUNCA baixa
        // nem executa atualizacao sozinho: quem baixa e confere o SHA-256 e
        // voce, como em qualquer download.
        static readonly HttpClient httpAtualizacao = CriarHttpAtualizacao();
        static HttpClient CriarHttpAtualizacao()
        {
            var http = new HttpClient { Timeout = TimeSpan.FromSeconds(6) };
            http.DefaultRequestHeaders.UserAgent.ParseAdd(
                "Impulso/" + ImpulsoInfo.Versao + " (+https://github.com/yG4BO/impulso-otimizador)");
            http.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
            return http;
        }

        string? versaoNovaDisponivel;
        string? urlReleaseNova;
        bool verificandoAtualizacao = false;
        Panel? cardAvisoAtualizacao;
        Etiqueta? lblAvisoAtualizacao;
        Etiqueta? lblStatusAtualizacao;
        BotaoRedondo? btnBaixarAtualizacaoSobre;
        BotaoRedondo? btnVerificarAtualizacao;

        // Aviso discreto no Painel (escondido ate haver versao mais nova).
        void MontarAvisoAtualizacaoPainel(Panel p)
        {
            var card = CardBase(p, 26, 792, 944, 58);
            card.Visible = false;
            cardAvisoAtualizacao = card;
            card.Controls.Add(new Icone("download", Cores.Accent, 30) { Location = new Point(16, 14) });
            lblAvisoAtualizacao = new Etiqueta {
                Text = "", Font = new Font("Segoe UI", 10.5f, FontStyle.Bold),
                ForeColor = Cores.Texto, Location = new Point(58, 8),
                Size = new Size(620, 26), BackColor = Color.Transparent
            };
            card.Controls.Add(lblAvisoAtualizacao);
            card.Controls.Add(new Etiqueta {
                Text = "Baixe pela página oficial da release e confira o SHA-256 antes de abrir.",
                Font = new Font("Segoe UI", 9f), ForeColor = Cores.Muted,
                Location = new Point(58, 32), Size = new Size(620, 20),
                BackColor = Color.Transparent
            });
            var btn = Novo_Botao(card, "Baixar atualização", 700, 11, 222, 36, Cores.Roxo);
            btn.Click += (s, e) => AbrirPaginaRelease();
            p.Controls.Add(new Etiqueta { Text = "", Location = new Point(26, 862), Size = new Size(10, 10) });
        }

        // Card de atualizacoes na tela Sobre: liga/desliga a checagem
        // automatica (padrao ligado, salvo na config), verificar agora e
        // baixar quando houver versao nova.
        void MontarCardAtualizacaoSobre(Panel p, int y)
        {
            var card = CardBase(p, 26, y, 944, 188);
            Novo_TituloCard(card, "download", "Atualizações",
                "Ao abrir, o Impulso consulta a página oficial no GitHub para saber se saiu uma versão " +
                "mais nova (só essa consulta; nenhum dado seu é enviado). Se houver, ele avisa aqui e no " +
                "Painel — baixar e instalar continua sendo você, conferindo o SHA-256 da release.");
            Novo_Label(card, "Verificar automaticamente ao abrir", 14, 92, 360, 26, Cores.Texto, 10.5f, true);
            var estado = Novo_Label(card, config.VerificarAtualizacoes ? "LIGADO" : "DESLIGADO",
                386, 94, 90, 22, config.VerificarAtualizacoes ? Cores.Verde : Cores.Muted, 8.5f, true);
            var toggle = new Toggle { Location = new Point(482, 90) };
            toggle.Definir(config.VerificarAtualizacoes);
            toggle.Mudou += ligado =>
            {
                config.VerificarAtualizacoes = ligado;
                DadosApp.SalvarConfig(config);
                estado.Text = ligado ? "LIGADO" : "DESLIGADO";
                estado.ForeColor = ligado ? Cores.Verde : Cores.Muted;
                Log("Verificação automática de atualização: " + (ligado ? "ligada" : "desligada") + ".");
            };
            card.Controls.Add(toggle);
            lblStatusAtualizacao = (Etiqueta)Novo_Label(card,
                "Versão atual: " + ImpulsoInfo.VersaoCompleta + ". Nenhuma verificação nesta sessão ainda.",
                14, 128, 560, 44, Cores.Muted, 9.5f);
            btnVerificarAtualizacao = (BotaoRedondo)Novo_Botao(card, "Verificar agora", 596, 122, 160, 42, Cores.Card2);
            btnVerificarAtualizacao.Click += async (s, e) => await VerificarAtualizacaoAsync(manual: true);
            btnBaixarAtualizacaoSobre = (BotaoRedondo)Novo_Botao(card, "Baixar atualização", 768, 122, 162, 42, Cores.Roxo);
            btnBaixarAtualizacaoSobre.Visible = false;
            btnBaixarAtualizacaoSobre.Click += (s, e) => AbrirPaginaRelease();
        }

        void AbrirPaginaRelease()
        {
            string url = urlReleaseNova ?? "https://github.com/yG4BO/impulso-otimizador/releases";
            try
            {
                Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
                Log("Página da release aberta no navegador: " + url);
            }
            catch (Exception ex) { Log("ERRO ao abrir a página da release: " + ex.Message); }
        }

        static bool TentarLerVersao(string? texto, out Version versao)
        {
            versao = new Version(0, 0);
            if (string.IsNullOrWhiteSpace(texto)) return false;
            string t = texto.Trim();
            if (t.StartsWith("v", StringComparison.OrdinalIgnoreCase)) t = t.Substring(1);
            // fica so com numeros e pontos do comeco (ex.: "11.4", "11.4.1-beta")
            var sb = new StringBuilder();
            foreach (char ch in t)
            {
                if (char.IsDigit(ch) || ch == '.') sb.Append(ch);
                else break;
            }
            string limpo = sb.ToString().Trim('.');
            if (limpo == "") return false;
            if (!limpo.Contains(".")) limpo += ".0";
            return Version.TryParse(limpo, out versao);
        }

        async Task VerificarAtualizacaoAsync(bool manual)
        {
            if (verificandoAtualizacao) return;
            verificandoAtualizacao = true;
            try
            {
                if (manual && lblStatusAtualizacao != null && !lblStatusAtualizacao.IsDisposed)
                    lblStatusAtualizacao.Text = "Consultando o GitHub...";
                if (btnVerificarAtualizacao != null) btnVerificarAtualizacao.Enabled = false;

                string json;
                using (var cts = new CancellationTokenSource(TimeSpan.FromSeconds(6)))
                using (var resp = await httpAtualizacao.GetAsync(
                    "https://api.github.com/repos/yG4BO/impulso-otimizador/releases/latest",
                    cts.Token))
                {
                    if (!resp.IsSuccessStatusCode)
                        throw new HttpRequestException("GitHub respondeu " + (int)resp.StatusCode);
                    json = await resp.Content.ReadAsStringAsync(cts.Token);
                }

                string? tag = null, htmlUrl = null;
                using (var doc = JsonDocument.Parse(json))
                {
                    if (doc.RootElement.TryGetProperty("tag_name", out var t) &&
                        t.ValueKind == JsonValueKind.String)
                        tag = t.GetString();
                    if (doc.RootElement.TryGetProperty("html_url", out var u) &&
                        u.ValueKind == JsonValueKind.String)
                        htmlUrl = u.GetString();
                }
                // So aceita link da pagina oficial de releases deste repo.
                bool urlValida = htmlUrl != null &&
                    Uri.TryCreate(htmlUrl, UriKind.Absolute, out var uri) &&
                    uri.Scheme == Uri.UriSchemeHttps &&
                    uri.Host.Equals("github.com", StringComparison.OrdinalIgnoreCase) &&
                    uri.AbsolutePath.StartsWith("/yG4BO/impulso-otimizador/releases/",
                        StringComparison.OrdinalIgnoreCase);
                if (!urlValida) htmlUrl = "https://github.com/yG4BO/impulso-otimizador/releases/latest";

                if (TentarLerVersao(tag, out var versaoRelease) &&
                    TentarLerVersao(ImpulsoInfo.Versao, out var versaoAtual) &&
                    versaoRelease > versaoAtual)
                {
                    versaoNovaDisponivel = "v" + versaoRelease.ToString(
                        versaoRelease.Build > 0 ? 3 : 2);
                    urlReleaseNova = htmlUrl;
                    MostrarAvisoAtualizacao();
                    Log("Nova versão do Impulso disponível: " + versaoNovaDisponivel +
                        " (você está na " + ImpulsoInfo.VersaoCompleta + "). " +
                        "Baixe pela página oficial da release e confira o SHA-256.");
                }
                else
                {
                    versaoNovaDisponivel = null;
                    urlReleaseNova = null;
                    if (manual && lblStatusAtualizacao != null && !lblStatusAtualizacao.IsDisposed)
                    {
                        lblStatusAtualizacao.Text = "Nenhuma versão mais nova publicada: você está na " +
                            ImpulsoInfo.VersaoCompleta +
                            (tag != null ? " e a release mais recente no GitHub é a " + tag + "." : ".");
                        lblStatusAtualizacao.ForeColor = Cores.Verde;
                    }
                }
            }
            catch (Exception ex)
            {
                // Automatica: silencio (offline nao e erro do usuario).
                // Manual: avisa na tela Sobre, sem popup.
                LogArquivo.Registrar("Verificar atualização", ex);
                if (manual && lblStatusAtualizacao != null && !lblStatusAtualizacao.IsDisposed)
                {
                    lblStatusAtualizacao.Text = "Não foi possível consultar o GitHub agora " +
                        "(sem internet ou limite da API). Tente de novo mais tarde.";
                    lblStatusAtualizacao.ForeColor = Cores.Amarelo;
                }
            }
            finally
            {
                verificandoAtualizacao = false;
                if (btnVerificarAtualizacao != null && !btnVerificarAtualizacao.IsDisposed)
                    btnVerificarAtualizacao.Enabled = true;
            }
        }

        void MostrarAvisoAtualizacao()
        {
            if (InvokeRequired) { BeginInvoke(new Action(MostrarAvisoAtualizacao)); return; }
            if (versaoNovaDisponivel == null) return;
            if (cardAvisoAtualizacao != null && lblAvisoAtualizacao != null)
            {
                lblAvisoAtualizacao.Text = "Nova versão disponível: Impulso " +
                    versaoNovaDisponivel + " (você está na " + ImpulsoInfo.VersaoCompleta + ")";
                cardAvisoAtualizacao.Visible = true;
            }
            if (lblStatusAtualizacao != null && !lblStatusAtualizacao.IsDisposed)
            {
                lblStatusAtualizacao.Text = "Nova versão disponível: " + versaoNovaDisponivel +
                    ". Clique em Baixar atualização para abrir a página oficial da release.";
                lblStatusAtualizacao.ForeColor = Cores.Accent;
            }
            if (btnBaixarAtualizacaoSobre != null) btnBaixarAtualizacaoSobre.Visible = true;
        }

        // ================= v11.4: Meu PC detalhado =================
        // Abas com os dados reais da maquina (WMI/SMBIOS/registro), coletados
        // fora da thread da interface. Cada item tem try/catch proprio: o que
        // nao der para ler vira "não detectado", nunca derruba a tela e nunca
        // e inventado (sem temperatura sem sensor confiavel, sem % de saude
        // de disco chutada).
        class SecaoPC
        {
            public string Nome = "";
            public List<(string rotulo, string valor)> Itens = new List<(string, string)>();
        }

        List<SecaoPC>? detalhesPC;
        bool coletandoDetalhesPC = false;
        string abaPCAtual = "Visão geral";
        PainelSolido? containerDetalhesPC;
        Etiqueta? lblStatusDetalhesPC;
        Etiqueta? espacadorDetalhesPC;
        int yDetalhesPC = 0;
        readonly List<BotaoRedondo> botoesAbaPC = new List<BotaoRedondo>();

        void MontarMeuPCDetalhado(Panel p, int yInicio)
        {
            yDetalhesPC = yInicio;
            Novo_Label(p, "Detalhes do hardware", 26, yInicio, 600, 30, Cores.Texto, 15f, true);
            lblStatusDetalhesPC = (Etiqueta)Novo_Label(p, "Lendo os dados da máquina...",
                26, yInicio + 32, 700, 22, Cores.Muted, 9.5f);
            var btnAtualizar = Novo_Botao(p, "Atualizar detalhes", 746, yInicio, 224, 42, Cores.Card2);
            btnAtualizar.Click += async (s, e) => await ColetarDetalhesPCAsync(forcar: true);

            string[] abas = { "Visão geral", "CPU", "RAM", "Discos",
                              "Placa-mãe e BIOS", "Vídeo e monitor", "Windows e segurança" };
            int x = 26, yAba = yInicio + 62;
            foreach (var aba in abas)
            {
                int largura = aba.Length <= 5 ? 92 : aba.Length <= 11 ? 150 : 196;
                if (x + largura > 970) { x = 26; yAba += 50; }
                var b = Novo_Botao(p, aba, x, yAba, largura, 40, Cores.Card2);
                b.Tag = aba;
                string abaLocal = aba;
                b.Click += (s, e) => { abaPCAtual = abaLocal; DesenharDetalhesPC(); };
                botoesAbaPC.Add((BotaoRedondo)b);
                x += largura + 10;
            }
            int yContainer = yAba + 54;
            containerDetalhesPC = new PainelSolido {
                Location = new Point(26, yContainer), Size = new Size(944, 120), BackColor = Cores.BG
            };
            p.Controls.Add(containerDetalhesPC);
            espacadorDetalhesPC = new Etiqueta { Text = "", Size = new Size(10, 10) };
            p.Controls.Add(espacadorDetalhesPC);
            AtualizarBotoesAbaPC();
            // Coleta em segundo plano ja na abertura (nao trava nada) e de novo
            // na primeira vez que a tela aparece, se ainda nao tiver dados.
            _ = ColetarDetalhesPCAsync(forcar: false);
            p.VisibleChanged += async (s, e) =>
            {
                if (p.Visible && detalhesPC == null) await ColetarDetalhesPCAsync(forcar: false);
            };
        }

        void AtualizarBotoesAbaPC()
        {
            foreach (var b in botoesAbaPC)
            {
                bool ativa = (b.Tag as string) == abaPCAtual;
                b.BackColor = ativa ? Cores.Roxo : Cores.Card2;
                b.ForeColor = ativa ? Cores.Texto : Cores.Muted;
                b.FlatAppearance.MouseOverBackColor = ativa ? Cores.Accent : Cores.Card;
                b.Invalidate();
            }
        }

        async Task ColetarDetalhesPCAsync(bool forcar)
        {
            if (coletandoDetalhesPC) return;
            if (detalhesPC != null && !forcar) { DesenharDetalhesPC(); return; }
            coletandoDetalhesPC = true;
            try
            {
                if (lblStatusDetalhesPC != null && !lblStatusDetalhesPC.IsDisposed)
                    lblStatusDetalhesPC.Text = "Lendo os dados da máquina (WMI/SMBIOS)...";
                var dados = await Task.Run(() => ColetarDetalhesPC());
                detalhesPC = dados;
                if (lblStatusDetalhesPC != null && !lblStatusDetalhesPC.IsDisposed)
                    lblStatusDetalhesPC.Text = "Dados lidos direto do Windows (WMI/SMBIOS) em " +
                        DateTime.Now.ToString("HH:mm") + ". O que não deu para ler aparece como \"não detectado\".";
                DesenharDetalhesPC();
            }
            catch (Exception ex)
            {
                LogArquivo.Registrar("Meu PC detalhado", ex);
                if (lblStatusDetalhesPC != null && !lblStatusDetalhesPC.IsDisposed)
                    lblStatusDetalhesPC.Text = "Não foi possível ler os detalhes agora. " +
                        "Clique em Atualizar detalhes para tentar de novo.";
            }
            finally { coletandoDetalhesPC = false; }
        }

        void DesenharDetalhesPC()
        {
            if (InvokeRequired) { BeginInvoke(new Action(DesenharDetalhesPC)); return; }
            if (containerDetalhesPC == null) return;
            AtualizarBotoesAbaPC();
            Novo_LimparContainer(containerDetalhesPC);
            if (detalhesPC == null)
            {
                Novo_Label(containerDetalhesPC, "Carregando detalhes do hardware...",
                    10, 10, 800, 28, Cores.Muted, 11f);
                containerDetalhesPC.Height = 60;
            }
            else
            {
                var secao = detalhesPC.FirstOrDefault(s => s.Nome == abaPCAtual)
                            ?? detalhesPC[0];
                int alturaLinha = 34;
                int altura = 28 + secao.Itens.Count * alturaLinha + 14;
                var card = new PainelRedondo {
                    Location = new Point(0, 0), Size = new Size(944, altura), Raio = 20
                };
                containerDetalhesPC.Controls.Add(card);
                int yy = 16;
                foreach (var (rotulo, valor) in secao.Itens)
                {
                    Novo_Label(card, rotulo, 20, yy + 3, 250, 26, Cores.Accent, 10f, true);
                    Novo_Label(card, valor, 282, yy, 640, 32, Cores.Texto, 10.5f);
                    yy += alturaLinha;
                }
                containerDetalhesPC.Height = altura + 6;
            }
            if (espacadorDetalhesPC != null)
                espacadorDetalhesPC.Location = new Point(26,
                    containerDetalhesPC.Top + containerDetalhesPC.Height + 18);
            EscalarConteudo();
        }

        // Relatorio completo (o card Exportar relatorio do Meu PC usa este).
        async Task ExportarRelatorioDetalhadoAsync()
        {
            try
            {
                if (detalhesPC == null) await ColetarDetalhesPCAsync(forcar: false);
                string caminho = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "meu-pc.txt");
                var sb = new StringBuilder();
                sb.AppendLine("Impulso " + ImpulsoInfo.VersaoCompleta + " — relatório do Meu PC");
                sb.AppendLine("Gerado em " + DateTime.Now.ToString("dd/MM/yyyy HH:mm"));
                sb.AppendLine();
                if (detalhesPC != null)
                    foreach (var secao in detalhesPC)
                    {
                        sb.AppendLine("== " + secao.Nome + " ==");
                        foreach (var (rotulo, valor) in secao.Itens)
                            sb.AppendLine(rotulo + ": " + valor);
                        sb.AppendLine();
                    }
                else
                {
                    sb.AppendLine("CPU: " + hw.CPU);
                    sb.AppendLine("GPU: " + hw.GPU + " (" + hw.VramGB + " GB)");
                    sb.AppendLine("RAM: " + hw.RamGB + " GB em " + hw.Pentes +
                                  " pente(s) a " + hw.TextoMHz());
                    sb.AppendLine("Placa-mãe: " + hw.Mobo);
                    sb.AppendLine("Disco: " + hw.Disco);
                    sb.AppendLine("Monitor: " + hw.Monitor + " " + hw.Resolucao +
                                  " @ " + hw.Hz + " Hz");
                }
                string texto = sb.ToString();
                await Task.Run(() => File.WriteAllText(caminho, texto, Encoding.UTF8));
                Log("Relatório detalhado salvo em Documentos\\meu-pc.txt");
                Etapa("✔ Relatório do Meu PC salvo em Documentos\\meu-pc.txt");
            }
            catch (Exception ex) { Log("ERRO ao exportar relatório: " + ex.Message); }
        }

        // ---------- coleta (thread de fundo; cada item isolado) ----------
        static List<Dictionary<string, object?>> ConsultarWmi(
            string classe, string[] props, string? escopo = null)
        {
            var lista = new List<Dictionary<string, object?>>();
            try
            {
                var consulta = new ObjectQuery(
                    "SELECT " + string.Join(", ", props) + " FROM " + classe);
                using (var busca = escopo == null
                    ? new ManagementObjectSearcher(consulta)
                    : new ManagementObjectSearcher(new ManagementScope(escopo), consulta))
                    foreach (ManagementObject o in busca.Get())
                    {
                        var d = new Dictionary<string, object?>();
                        foreach (var prop in props)
                        {
                            try { d[prop] = o[prop]; } catch { d[prop] = null; }
                        }
                        lista.Add(d);
                    }
            }
            catch { }
            return lista;
        }
        static string Txt(Dictionary<string, object?> d, string prop)
        {
            try
            {
                var v = d.TryGetValue(prop, out var valor) ? valor : null;
                string s = v?.ToString()?.Trim() ?? "";
                return s;
            }
            catch { return ""; }
        }
        static long Num(Dictionary<string, object?> d, string prop)
        {
            try
            {
                var v = d.TryGetValue(prop, out var valor) ? valor : null;
                return v == null ? 0 : Convert.ToInt64(v, CultureInfo.InvariantCulture);
            }
            catch { return 0; }
        }
        static string OuNaoDetectado(string s) => s == "" ? "não detectado" : s;
        static string FormatarGB(long bytes) =>
            bytes <= 0 ? "não detectado"
            : (bytes / 1073741824.0).ToString("0.0", CultureInfo.InvariantCulture) + " GB";
        static string DataWmi(string s)
        {
            if (s.Length >= 8 && DateTime.TryParseExact(s.Substring(0, 8), "yyyyMMdd",
                    CultureInfo.InvariantCulture, DateTimeStyles.None, out var dt))
                return dt.ToString("dd/MM/yyyy");
            return "";
        }
        static string LimparNomePeca(string s) =>
            s.Replace("(R)", "").Replace("(TM)", "").Replace("  ", " ").Trim();

        List<SecaoPC> ColetarDetalhesPC()
        {
            var secoes = new List<SecaoPC>();
            SecaoPC Nova(string nome)
            {
                var s = new SecaoPC { Nome = nome };
                secoes.Add(s);
                return s;
            }
            void Add(SecaoPC s, string rotulo, string valor) =>
                s.Itens.Add((rotulo, OuNaoDetectado((valor ?? "").Trim())));

            // ----- fontes brutas (cada uma pode falhar sozinha) -----
            var cpus = ConsultarWmi("Win32_Processor", new[] {
                "Name", "Manufacturer", "NumberOfCores", "NumberOfLogicalProcessors",
                "MaxClockSpeed", "CurrentClockSpeed", "L2CacheSize", "L3CacheSize",
                "SocketDesignation", "Architecture", "VirtualizationFirmwareEnabled" });
            var cpu = cpus.Count > 0 ? cpus[0] : new Dictionary<string, object?>();
            var pentes = ConsultarWmi("Win32_PhysicalMemory", new[] {
                "Capacity", "Speed", "ConfiguredClockSpeed", "Manufacturer", "PartNumber",
                "DeviceLocator", "BankLabel", "SMBIOSMemoryType", "FormFactor" });
            var arraysRam = ConsultarWmi("Win32_PhysicalMemoryArray",
                new[] { "MemoryDevices", "MaxCapacity" });
            var discosFisicos = ConsultarWmi("MSFT_PhysicalDisk", new[] {
                    "FriendlyName", "MediaType", "BusType", "Size", "HealthStatus" },
                @"\\.\root\Microsoft\Windows\Storage");
            var discosWmi = ConsultarWmi("Win32_DiskDrive", new[] {
                "Model", "Size", "InterfaceType", "MediaType" });
            var smart = ConsultarWmi("MSStorageDriver_FailurePredictStatus",
                new[] { "InstanceName", "PredictFailure" }, @"\\.\root\wmi");
            var placas = ConsultarWmi("Win32_BaseBoard",
                new[] { "Manufacturer", "Product", "Version" });
            var biosLista = ConsultarWmi("Win32_BIOS",
                new[] { "Manufacturer", "SMBIOSBIOSVersion", "ReleaseDate" });
            var sistemas = ConsultarWmi("Win32_ComputerSystem",
                new[] { "Manufacturer", "Model", "TotalPhysicalMemory" });
            var sos = ConsultarWmi("Win32_OperatingSystem",
                new[] { "Caption", "Version", "BuildNumber", "OSArchitecture" });
            var videos = ConsultarWmi("Win32_VideoController", new[] {
                "Name", "DriverVersion", "DriverDate", "CurrentHorizontalResolution",
                "CurrentVerticalResolution", "CurrentRefreshRate" });
            var tpms = ConsultarWmi("Win32_Tpm",
                new[] { "IsEnabled_InitialValue", "IsActivated_InitialValue", "SpecVersion" },
                @"\\.\root\CIMV2\Security\MicrosoftTpm");

            string nomeCpu = LimparNomePeca(Txt(cpu, "Name"));
            if (nomeCpu == "") nomeCpu = hw.CPU;
            long nucleos = Num(cpu, "NumberOfCores");
            long threads = Num(cpu, "NumberOfLogicalProcessors");
            string nomeGpu = videos.Count > 0 ? Txt(videos[0], "Name") : "";
            if (nomeGpu == "") nomeGpu = hw.GPU;
            string placaMae = placas.Count > 0
                ? (Txt(placas[0], "Manufacturer") + " " + Txt(placas[0], "Product")).Trim()
                : "";
            if (placaMae == "") placaMae = hw.Mobo;
            string windowsNome = sos.Count > 0 ? Txt(sos[0], "Caption") : "";
            string windowsBuild = "";
            try
            {
                using (var k = Registry.LocalMachine.OpenSubKey(
                    @"SOFTWARE\Microsoft\Windows NT\CurrentVersion"))
                {
                    if (k != null)
                    {
                        string display = k.GetValue("DisplayVersion")?.ToString() ?? "";
                        string build = k.GetValue("CurrentBuild")?.ToString() ?? "";
                        string ubr = k.GetValue("UBR")?.ToString() ?? "";
                        windowsBuild = (display != "" ? display + " — " : "") +
                            "build " + build + (ubr != "" ? "." + ubr : "");
                        if (build == "") windowsBuild = "";
                    }
                }
            }
            catch { }
            if (windowsBuild == "" && sos.Count > 0)
                windowsBuild = "versão " + Txt(sos[0], "Version") +
                               " (build " + Txt(sos[0], "BuildNumber") + ")";

            string secureBoot = "não detectado";
            try
            {
                using (var k = Registry.LocalMachine.OpenSubKey(
                    @"SYSTEM\CurrentControlSet\Control\SecureBoot\State"))
                {
                    var v = k?.GetValue("UEFISecureBootEnabled");
                    if (v != null)
                        secureBoot = Convert.ToInt32(v) == 1
                            ? "ativado" : "desativado (ou BIOS em modo legado)";
                }
            }
            catch { }
            string tpm = "não detectado";
            try
            {
                if (tpms.Count > 0)
                {
                    bool presente = tpms[0].TryGetValue("IsEnabled_InitialValue", out var hab) &&
                                    hab is bool && (bool)hab;
                    string spec = Txt(tpms[0], "SpecVersion");
                    tpm = presente
                        ? "presente e habilitado" + (spec != "" ? " (especificação " +
                            spec.Split(',')[0].Trim() + ")" : "")
                        : "presente, mas não habilitado/pronto (confira na BIOS)";
                }
            }
            catch { }

            // ----- Visão geral -----
            var geral = Nova("Visão geral");
            Add(geral, "Processador", nomeCpu +
                (nucleos > 0 ? " — " + nucleos + " núcleos / " + threads + " threads" : ""));
            Add(geral, "Placa de vídeo", nomeGpu +
                (hw.VramGB > 0 ? " — " + hw.VramGB + " GB de VRAM" : ""));
            Add(geral, "Memória RAM", hw.RamGB + " GB em " + hw.Pentes +
                " pente(s) a " + hw.TextoMHz());
            Add(geral, "Placa-mãe", placaMae);
            Add(geral, "Armazenamento", hw.Disco + " — " + hw.LivreGB +
                " GB livres de " + hw.TotalGB + " GB no C:");
            Add(geral, "Monitor", hw.Monitor + " — " + hw.Resolucao +
                (hw.Hz > 0 ? " @ " + hw.Hz + " Hz" : ""));
            Add(geral, "Windows", (windowsNome + " " + windowsBuild).Trim());
            Add(geral, "Secure Boot", secureBoot);
            Add(geral, "TPM", tpm);

            // ----- CPU -----
            var secCpu = Nova("CPU");
            Add(secCpu, "Modelo", nomeCpu);
            Add(secCpu, "Fabricante", Txt(cpu, "Manufacturer"));
            Add(secCpu, "Núcleos / threads",
                nucleos > 0 ? nucleos + " núcleos físicos / " + threads + " threads lógicas" : "");
            long clockMax = Num(cpu, "MaxClockSpeed");
            long clockAtual = Num(cpu, "CurrentClockSpeed");
            Add(secCpu, "Clock máximo (WMI)",
                clockMax > 0 ? (clockMax / 1000.0).ToString("0.00",
                    CultureInfo.InvariantCulture) + " GHz" : "");
            Add(secCpu, "Clock lido agora",
                clockAtual > 0 ? (clockAtual / 1000.0).ToString("0.00",
                    CultureInfo.InvariantCulture) + " GHz (varia com o uso)" : "");
            long l2 = Num(cpu, "L2CacheSize"), l3 = Num(cpu, "L3CacheSize");
            Add(secCpu, "Cache L2", l2 > 0 ? (l2 / 1024.0).ToString("0.#",
                CultureInfo.InvariantCulture) + " MB" : "");
            Add(secCpu, "Cache L3", l3 > 0 ? (l3 / 1024.0).ToString("0.#",
                CultureInfo.InvariantCulture) + " MB" : "");
            Add(secCpu, "Soquete", Txt(cpu, "SocketDesignation"));
            long arq = Num(cpu, "Architecture");
            Add(secCpu, "Arquitetura", arq == 9 ? "x64 (64 bits)" : arq == 12 ? "ARM64"
                : arq == 0 ? "x86 (32 bits)" : "");
            try
            {
                var virt = cpu.TryGetValue("VirtualizationFirmwareEnabled", out var vv) ? vv : null;
                Add(secCpu, "Virtualização na BIOS",
                    virt is bool ? ((bool)virt ? "ativada" : "desativada") : "");
            }
            catch { Add(secCpu, "Virtualização na BIOS", ""); }

            // ----- RAM -----
            var secRam = Nova("RAM");
            long totalRam = 0;
            foreach (var pente in pentes) totalRam += Num(pente, "Capacity");
            Add(secRam, "Total instalado",
                totalRam > 0 ? FormatarGB(totalRam) : hw.RamGB + " GB");
            long slotsTotal = arraysRam.Count > 0 ? Num(arraysRam[0], "MemoryDevices") : 0;
            Add(secRam, "Slots usados / total",
                (pentes.Count > 0 ? pentes.Count : hw.Pentes) + " usado(s)" +
                (slotsTotal > 0 ? " de " + slotsTotal + " no total" : " (total não detectado)"));
            Add(secRam, "Canais (inferido)",
                hw.Pentes >= 2
                    ? "provável dual channel (" + hw.Pentes +
                      " pentes; o Windows não confirma o canal — vale o manual da placa-mãe)"
                    : "single channel (1 pente só)");
            var vel = LerVelocidadesRam();
            int nominalGeral = Math.Max(vel.nominal, hw.RamMHzNominal);
            int rodandoGeral = vel.atual > 0 ? vel.atual : hw.RamMHz;
            if (nominalGeral > 0 && rodandoGeral > nominalGeral)
                (nominalGeral, rodandoGeral) = (rodandoGeral, nominalGeral);
            Add(secRam, "Velocidade rodando",
                rodandoGeral > 0 ? rodandoGeral + " MHz" +
                    (nominalGeral > rodandoGeral
                        ? " (pentes de " + nominalGeral +
                          " MHz — XMP/DOCP desligado na BIOS libera o resto)"
                        : "") : "");
            int indicePente = 0;
            foreach (var pente in pentes)
            {
                indicePente++;
                long capacidade = Num(pente, "Capacity");
                long speed = Num(pente, "Speed");
                long configurada = Num(pente, "ConfiguredClockSpeed");
                // Menor = rodando, maior = nominal do pente (algumas BIOS
                // reportam os campos invertidos; ver v11.3).
                long rodando = 0, nominal = 0;
                if (speed > 0 && configurada > 0 && speed != configurada)
                {
                    rodando = Math.Min(speed, configurada);
                    nominal = Math.Max(speed, configurada);
                }
                else
                {
                    rodando = rodandoGeral;
                    nominal = Math.Max(speed, configurada);
                    if (nominal == 0) nominal = nominalGeral;
                }
                long tipo = Num(pente, "SMBIOSMemoryType");
                string tipoTxt = tipo == 26 ? "DDR4" : tipo == 34 ? "DDR5"
                    : tipo == 24 ? "DDR3" : tipo == 30 ? "LPDDR4" : tipo == 35 ? "LPDDR5" : "";
                string slot = Txt(pente, "DeviceLocator");
                if (slot == "") slot = Txt(pente, "BankLabel");
                string fabricante = Txt(pente, "Manufacturer");
                string part = Txt(pente, "PartNumber");
                var partes = new List<string>();
                if (capacidade > 0) partes.Add(FormatarGB(capacidade));
                if (tipoTxt != "") partes.Add(tipoTxt);
                if (rodando > 0)
                    partes.Add("rodando a " + rodando + " MHz" +
                        (nominal > rodando ? " (pente de " + nominal + " MHz)" : ""));
                if (slot != "") partes.Add("slot " + slot);
                if (fabricante != "") partes.Add(fabricante);
                if (part != "") partes.Add(part);
                Add(secRam, "Pente " + indicePente, string.Join(" — ", partes));
            }
            if (pentes.Count == 0)
                Add(secRam, "Pentes", "detalhe por pente não detectado");

            // ----- Discos -----
            var secDiscos = Nova("Discos");
            string SmartTexto()
            {
                try
                {
                    if (smart.Count == 0) return "não detectado (a placa/controladora não expõe)";
                    bool alerta = smart.Any(s =>
                        s.TryGetValue("PredictFailure", out var pf) && pf is bool && (bool)pf);
                    return alerta
                        ? "ALERTA: o SMART prevê falha — faça backup e troque o disco"
                        : "sem alerta de falha previsto pelo SMART (leitura básica)";
                }
                catch { return "não detectado"; }
            }
            if (discosFisicos.Count > 0)
            {
                int i = 0;
                foreach (var disco in discosFisicos)
                {
                    i++;
                    long media = Num(disco, "MediaType");
                    string tipo = media == 4 ? "SSD" : media == 3 ? "HDD"
                        : media == 5 ? "SCM" : "tipo não detectado";
                    long bus = Num(disco, "BusType");
                    string iface = bus == 17 ? "NVMe" : bus == 11 ? "SATA"
                        : bus == 7 ? "USB" : bus == 10 ? "SAS" : bus == 9 ? "iSCSI"
                        : bus == 8 ? "RAID" : "";
                    long saude = Num(disco, "HealthStatus");
                    string saudeTxt = saude == 0 ? "saúde: OK (Get-PhysicalDisk)"
                        : saude == 1 ? "saúde: AVISO (Get-PhysicalDisk)"
                        : saude == 2 ? "saúde: RUIM (Get-PhysicalDisk)"
                        : "saúde: não detectada";
                    Add(secDiscos, "Disco " + i,
                        OuNaoDetectado(Txt(disco, "FriendlyName")) + " — " + tipo +
                        (iface != "" ? " " + iface : "") + " — " +
                        FormatarGB(Num(disco, "Size")) + " — " + saudeTxt);
                }
            }
            else if (discosWmi.Count > 0)
            {
                int i = 0;
                foreach (var disco in discosWmi)
                {
                    i++;
                    string iface = Txt(disco, "InterfaceType");
                    string media = Txt(disco, "MediaType");
                    string tipo = media.IndexOf("SSD", StringComparison.OrdinalIgnoreCase) >= 0
                        ? "SSD" : "tipo não detectado";
                    Add(secDiscos, "Disco " + i,
                        OuNaoDetectado(Txt(disco, "Model")) + " — " + tipo +
                        (iface != "" ? " (" + iface + ")" : "") + " — " +
                        FormatarGB(Num(disco, "Size")));
                }
            }
            else Add(secDiscos, "Discos físicos", "");
            Add(secDiscos, "SMART (básico)", SmartTexto());
            try
            {
                foreach (var drive in DriveInfo.GetDrives())
                {
                    try
                    {
                        if (!drive.IsReady) continue;
                        double total = drive.TotalSize / 1073741824.0;
                        double livre = drive.AvailableFreeSpace / 1073741824.0;
                        string rotulo = "";
                        try { rotulo = drive.VolumeLabel; } catch { }
                        Add(secDiscos, "Volume " + drive.Name.TrimEnd('\\'),
                            (rotulo != "" ? rotulo + " — " : "") +
                            livre.ToString("0.0", CultureInfo.InvariantCulture) +
                            " GB livres de " +
                            total.ToString("0.0", CultureInfo.InvariantCulture) +
                            " GB (" + (total > 0
                                ? Math.Round(livre / total * 100) + "% livre"
                                : "?") + ") — " + drive.DriveFormat);
                    }
                    catch { }
                }
            }
            catch { }

            // ----- Placa-mãe e BIOS -----
            var secPlaca = Nova("Placa-mãe e BIOS");
            Add(secPlaca, "Placa-mãe", placaMae);
            if (placas.Count > 0)
            {
                Add(secPlaca, "Fabricante da placa", Txt(placas[0], "Manufacturer"));
                Add(secPlaca, "Modelo da placa", Txt(placas[0], "Product"));
                Add(secPlaca, "Revisão da placa", Txt(placas[0], "Version"));
            }
            if (sistemas.Count > 0)
            {
                string pc = (Txt(sistemas[0], "Manufacturer") + " " +
                             Txt(sistemas[0], "Model")).Trim();
                Add(secPlaca, "Computador", pc);
            }
            if (biosLista.Count > 0)
            {
                Add(secPlaca, "BIOS (fabricante)", Txt(biosLista[0], "Manufacturer"));
                Add(secPlaca, "BIOS (versão)", Txt(biosLista[0], "SMBIOSBIOSVersion"));
                Add(secPlaca, "BIOS (data)", DataWmi(Txt(biosLista[0], "ReleaseDate")));
            }
            else
            {
                Add(secPlaca, "BIOS (versão)", "");
            }

            // ----- Vídeo e monitor -----
            var secVideo = Nova("Vídeo e monitor");
            if (videos.Count > 0)
            {
                int i = 0;
                foreach (var video in videos)
                {
                    i++;
                    string nome = Txt(video, "Name");
                    Add(secVideo, videos.Count > 1 ? "GPU " + i : "Placa de vídeo", nome);
                    double vram = VramDoRegistro(nome);
                    Add(secVideo, "VRAM", vram > 0 ? vram + " GB" : "");
                    Add(secVideo, "Driver (versão)", Txt(video, "DriverVersion"));
                    Add(secVideo, "Driver (data)", DataWmi(Txt(video, "DriverDate")));
                    long rx = Num(video, "CurrentHorizontalResolution");
                    long ry = Num(video, "CurrentVerticalResolution");
                    long hz = Num(video, "CurrentRefreshRate");
                    Add(secVideo, "Resolução atual",
                        rx > 0 ? rx + "x" + ry + (hz > 0 ? " @ " + hz + " Hz" : "") : "");
                }
            }
            else
            {
                Add(secVideo, "Placa de vídeo", hw.GPU);
                Add(secVideo, "VRAM", hw.VramGB > 0 ? hw.VramGB + " GB" : "");
            }
            Add(secVideo, "Monitor", hw.Monitor);
            Add(secVideo, "Tela", hw.Resolucao +
                (hw.Hz > 0 ? " @ " + hw.Hz + " Hz" : ""));

            // ----- Windows e segurança -----
            var secWin = Nova("Windows e segurança");
            Add(secWin, "Windows", windowsNome);
            Add(secWin, "Versão / build", windowsBuild);
            Add(secWin, "Arquitetura", sos.Count > 0 ? Txt(sos[0], "OSArchitecture") : "");
            Add(secWin, "Secure Boot", secureBoot);
            Add(secWin, "TPM", tpm);
            Add(secWin, "Impulso", ImpulsoInfo.VersaoCompleta +
                " (grátis, código aberto; nunca desativa Defender nem esvazia a Lixeira)");

            return secoes;
        }
    }
}
