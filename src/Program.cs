using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Management;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Win32;

namespace Impulso
{
    static class Program
    {
        static Mutex? mutexInstancia;

        [STAThread]
        static int Main(string[] args)
        {
            // v12: teste automático do catálogo, sem interface.
            if (SelfTest.Pedido(args)) return SelfTest.Executar(args);

            // Instancia unica: duas aberturas disputariam config/historico.
            bool novaInstancia;
            try
            {
                mutexInstancia = new Mutex(true, @"Local\ImpulsoOtimizador_UnicaInstancia", out novaInstancia);
            }
            catch (UnauthorizedAccessException) { novaInstancia = false; }
            if (!novaInstancia)
            {
                // v12: avisa a instância aberta para trazer a janela pra
                // frente (funciona mesmo escondida na bandeja). Só mostra
                // aviso se o sinal não chegar (ex.: abertura simultânea).
                if (SinalSegundaInstancia.TentarAvisar()) return 0;
                MessageBox.Show("O Impulso já está aberto. Use a janela que já está aberta " +
                                "(ela pode estar minimizada na barra de tarefas ou na bandeja; " +
                                "Ctrl+Alt+I traz ela de volta).",
                                "Impulso " + ImpulsoInfo.VersaoCompleta,
                                MessageBoxButtons.OK, MessageBoxIcon.Information);
                return 0;
            }
            SinalSegundaInstancia.Criar();
            // Tratadores globais: erro vira log em arquivo + aviso amigavel,
            // nunca fechamento silencioso.
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += (s, e) =>
                LogArquivo.AvisarErroAmigavel("Erro na interface", e.Exception);
            AppDomain.CurrentDomain.UnhandledException += (s, e) =>
            {
                var ex = e.ExceptionObject as Exception;
                if (ex != null) LogArquivo.AvisarErroAmigavel("Erro inesperado", ex);
                else LogArquivo.Registrar("Erro inesperado (sem excecao)", null, e.ExceptionObject?.ToString());
            };
            System.Threading.Tasks.TaskScheduler.UnobservedTaskException += (s, e) =>
            {
                LogArquivo.Registrar("Erro em tarefa em segundo plano", e.Exception);
                e.SetObserved();
            };
            try
            {
                Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new Janela());
            }
            catch (Exception ex)
            {
                LogArquivo.AvisarErroAmigavel("Erro ao abrir o Impulso", ex);
            }
            finally
            {
                try { mutexInstancia.ReleaseMutex(); } catch { }
                mutexInstancia.Dispose();
            }
            return 0;
        }
    }

    // Interruptor liga/desliga desenhado, com deslize animado
    class Toggle : Control
    {
        public bool Ligado { get; private set; }
        public event Action<bool>? Mudou;
        float posicao = 0f; // 0 = desligado, 1 = ligado (animado)
        readonly System.Windows.Forms.Timer anim = new System.Windows.Forms.Timer { Interval = 15 };
        public Toggle()
        {
            Size = new Size(52, 28);
            Cursor = Cursors.Hand;
            SetStyle(ControlStyles.SupportsTransparentBackColor | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
            BackColor = Color.Transparent;
            anim.Tick += (s, e) =>
            {
                float alvo = Ligado ? 1f : 0f;
                posicao += (alvo - posicao) * 0.28f;
                if (Math.Abs(alvo - posicao) < 0.02f) { posicao = alvo; anim.Stop(); }
                Invalidate();
            };
            Click += (s, e) => { Definir(!Ligado, true); Mudou?.Invoke(Ligado); };
        }
        public void Definir(bool v, bool animar = false)
        {
            Ligado = v;
            if (animar) anim.Start();
            else { posicao = v ? 1f : 0f; anim.Stop(); }
            Invalidate();
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var fundo = Desenho.Misturar(Color.FromArgb(60, 66, 100), Cores.Accent, posicao);
            float raio = Height / 2f;
            using (var b = new SolidBrush(fundo))
                Desenho.Preencher(g, new RectangleF(0, 0, Width, Height), raio, b);
            float d = Height - 6;
            float x = 3 + posicao * (Width - d - 6);
            using (var sombra = new SolidBrush(Color.FromArgb(70, 0, 0, 0)))
                g.FillEllipse(sombra, x, 4.5f, d, d);
            using (var b = new SolidBrush(Color.White))
                g.FillEllipse(b, x, 3, d, d);
        }
    }

    static class Cores
    {
        // v11.1: NAO usar preto puro (Color.Black). No PC do Gabriel as areas
        // de preto puro ficavam translucidas (dava pra ver a janela de tras),
        // enquanto sidebar/cards em azul bem escuro pintavam solidos: algo no
        // sistema/mod dele trata preto puro como transparente. Quase-preto
        // azulado mantem o visual Neon e pinta solido sempre.
        public static Color BG = Color.FromArgb(7, 9, 17);
        public static Color Lateral = Color.FromArgb(14, 16, 28);
        public static Color Card = Color.FromArgb(22, 25, 44);
        public static Color Borda = Color.FromArgb(48, 54, 88);
        public static Color Accent = Color.FromArgb(0, 224, 184);
        public static Color Roxo = Color.FromArgb(124, 92, 255);
        public static Color Amarelo = Color.FromArgb(255, 190, 60);
        public static Color Texto = Color.White;
        public static Color Muted = Color.FromArgb(175, 183, 215);
        public static Color Card2 = Color.FromArgb(30, 34, 62);
        public static Color Vermelho = Color.FromArgb(255, 82, 110);
        public static Color Verde = Color.FromArgb(46, 230, 140);
        public static Color CorSelo(string selo) =>
            selo == "RECOMENDADO" ? Accent :
            selo == "AVANÇADO" ? Amarelo :
            selo == "NÃO RECOMENDO" ? Vermelho : Muted;
        public static Color CorIcone(string icone)
        {
            switch (icone)
            {
                case "raio": return Amarelo;
                case "ram": return Accent;
                case "chip": return Roxo;
                case "gpu": return Verde;
                case "escudo": return Accent;
                case "rede": return Color.FromArgb(80, 190, 255);
                case "olho": return Color.FromArgb(255, 140, 220);
                case "robo": return Roxo;
                case "gamepad": return Verde;
                case "vassoura": return Amarelo;
                case "alerta": return Amarelo;
                case "sino": return Amarelo;
                case "cadeado": return Vermelho;
                case "nuvem": return Color.FromArgb(80, 190, 255);
                case "disco": return Color.FromArgb(80, 190, 255);
                case "monitor": return Accent;
                case "mouse": return Verde;
                case "teclado": return Roxo;
                case "placamae": return Verde;
                case "ferramenta": return Amarelo;
                case "coracao": return Vermelho;
                case "casa": return Accent;
                case "download": return Color.FromArgb(80, 190, 255);
                case "velocimetro": return Vermelho;
                case "chave": return Amarelo;
                case "ligar": return Verde;
                case "lixo": return Vermelho;
                case "lista": return Accent;
                case "pasta": return Amarelo;
                case "grafico": return Accent;
                case "relogio": return Muted;
                default: return Accent;
            }
        }
    }

    // Botao com cantos arredondados, hover e clique desenhados a mao
    class BotaoRedondo : Button
    {
        public int Raio = 14; // v11.1: cantos mais arredondados
        bool hover, pressionado;
        Size regiaoTamanho;
        int regiaoRaio = -1;
        // v11.4: recorta o botao no formato arredondado de verdade. Sem isso,
        // a pintura nativa do Button vazava nos cantos (o cantinho branco
        // embaixo do "Instalar" no print). Com o recorte, fora do
        // arredondado aparece o card atras, limpo.
        void AtualizarRegiao()
        {
            if (Width <= 0 || Height <= 0) return;
            if (regiaoTamanho == Size && regiaoRaio == Raio) return;
            regiaoTamanho = Size; regiaoRaio = Raio;
            using (var path = Desenho.Arredondado(
                       new RectangleF(0, 0, Width, Height), Raio))
            {
                var antiga = Region;
                Region = new Region(path);
                antiga?.Dispose();
            }
        }
        protected override void OnSizeChanged(EventArgs e)
        {
            base.OnSizeChanged(e);
            AtualizarRegiao();
        }
        public BotaoRedondo()
        {
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            UseVisualStyleBackColor = false;
            Cursor = Cursors.Hand;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint, true);
        }
        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; pressionado = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { pressionado = true; Invalidate(); base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { pressionado = false; Invalidate(); base.OnMouseUp(e); }
        protected override void OnPaintBackground(PaintEventArgs e) =>
            FundoTema.Pintar(e.Graphics, this);
        protected override void OnPaint(PaintEventArgs e)
        {
            AtualizarRegiao();
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Color fundo = BackColor;
            if (!Enabled) fundo = Color.FromArgb(50, 54, 78);
            else if (pressionado) fundo = Desenho.Escurecer(fundo, 26);
            else if (hover)
                fundo = FlatAppearance.MouseOverBackColor != Color.Empty
                    ? FlatAppearance.MouseOverBackColor : Desenho.Clarear(fundo, 20);
            var r = new RectangleF(0, 0, Width - 1, Height - 1);
            using (var b = new SolidBrush(fundo))
                Desenho.Preencher(g, r, Raio, b);
            if (FlatAppearance.BorderSize > 0)
                using (var pen = new Pen(FlatAppearance.BorderColor, FlatAppearance.BorderSize))
                    Desenho.Contorno(g, new RectangleF(0.5f, 0.5f, Width - 2, Height - 2), Raio, pen);
            var flags = TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine |
                        TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix;
            flags |= TextAlign == ContentAlignment.MiddleLeft ? TextFormatFlags.Left
                   : TextAlign == ContentAlignment.MiddleRight ? TextFormatFlags.Right
                   : TextFormatFlags.HorizontalCenter;
            TextRenderer.DrawText(g, Text, Font, new Rectangle(2, 0, Width - 4, Height),
                Enabled ? ForeColor : Cores.Muted, flags);
        }
    }


    // Item do menu lateral desenhado 100% a mao (v11.2). Antes era um Button
    // com um Icone transparente como filho: o Button pintava o fundo/hover/
    // foco de forma quadrada atras do arredondamento e o filho transparente
    // forcava repintura quadrada do pai -- resultado: opcoes quadradas com
    // bug visual. Aqui nao ha filho nem Button: fundo fora dos cantos e
    // exatamente a cor da sidebar e o item e um retangulo arredondado real
    // em todos os estados (normal, hover, pressionado, ativo, foco).
    class ItemMenu : Control
    {
        public string Rotulo = "";
        public string IconeTipo = "casa";
        bool _ativo, hover, pressionado;
        public bool Ativo
        {
            get => _ativo;
            set { if (_ativo != value) { _ativo = value; Invalidate(); } }
        }
        public ItemMenu()
        {
            Cursor = Cursors.Hand;
            TabStop = true;
            Font = new Font("Segoe UI", 10, FontStyle.Bold);
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        }
        protected override bool ShowFocusCues => false; // sem retangulo de foco quadrado
        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; pressionado = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { pressionado = true; Focus(); Invalidate(); base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { pressionado = false; Invalidate(); base.OnMouseUp(e); }
        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }
        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space)
            { OnClick(EventArgs.Empty); e.Handled = true; }
            base.OnKeyDown(e);
        }
        protected override void OnPaintBackground(PaintEventArgs e)
        {
            using (var b = new SolidBrush(Cores.Lateral))
                e.Graphics.FillRectangle(b, ClientRectangle);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var b = new SolidBrush(Cores.Lateral))
                g.FillRectangle(b, ClientRectangle);
            var r = new RectangleF(0.5f, 0.5f, Width - 1, Height - 1);
            Color fundo = _ativo ? Cores.Card2
                        : pressionado ? Color.FromArgb(44, 52, 96)
                        : hover ? Color.FromArgb(38, 44, 82)
                        : Cores.Lateral;
            if (fundo != Cores.Lateral)
                Desenho.Preencher(g, r, 16, fundo);
            if (_ativo)
            {
                // barrinha de destaque arredondada na esquerda
                Desenho.Preencher(g, new RectangleF(4, 9, 4, Height - 18), 2, Cores.Accent);
                using (var pen = new Pen(Color.FromArgb(70, Cores.Accent), 1))
                    Desenho.Contorno(g, r, 16, pen);
            }
            else if (Focused)
            {
                using (var pen = new Pen(Color.FromArgb(120, Cores.Accent), 1))
                    Desenho.Contorno(g, r, 16, pen);
            }
            // icone desenhado direto no item (sem controle filho)
            var estado = g.Save();
            g.TranslateTransform(15, (Height - 24) / 2f);
            new Icone(IconeTipo, Cores.CorIcone(IconeTipo), 24).DesenharEm(g, 24, 24);
            g.Restore(estado);
            TextRenderer.DrawText(g, Rotulo, Font,
                new Rectangle(49, 0, Width - 55, Height),
                _ativo ? Cores.Accent : Cores.Texto,
                TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine |
                TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }
    }

    // Icone real do app (tela Instalar Apps, v11.2): PNG oficial de cada
    // programa embutido no exe (sem internet no PC do usuario), sobre um
    // quadrado arredondado neutro claro para funcionar no tema escuro
    // (icones pretos/escuros e com fundo branco ficam legiveis). Desde a
    // v12 os PNGs vao em base64 no codigo-fonte (IconesAppsDados.cs),
    // para o fonte ser 100% texto e publicar sem binarios.
    // Se o icone faltar, cai para o icone generico desenhado.
    class IconeApp : Control
    {
        internal static readonly Dictionary<string, string> SlugPorId = new Dictionary<string, string>
        {
                { "Discord.Discord", "discord" },
                { "Valve.Steam", "steam" },
                { "EpicGames.EpicGamesLauncher", "epic" },
                { "GOG.Galaxy", "gog" },
                { "OBSProject.OBSStudio", "obs" },
                { "ShareX.ShareX", "sharex" },
                { "Telegram.TelegramDesktop", "telegram" },
                { "WhatsApp.WhatsApp", "whatsapp" },
                { "Zoom.Zoom", "zoom" },
                { "Microsoft.Teams", "teams" },
                { "SlackTechnologies.Slack", "slack" },
                { "Microsoft.VisualStudioCode", "vscode" },
                { "Git.Git", "git" },
                { "OpenJS.NodeJS.LTS", "node" },
                { "Python.Python.3.12", "python" },
                { "JetBrains.IntelliJIDEA.Community", "intellij" },
                { "GitHub.GitHubDesktop", "github-desktop" },
                { "TheDocumentFoundation.LibreOffice", "libreoffice" },
                { "Adobe.Acrobat.Reader.64-bit", "acrobat" },
                { "Notepad++.Notepad++", "notepadpp" },
                { "SumatraPDF.SumatraPDF", "sumatra" },
                { "Microsoft.PowerToys", "powertoys" },
                { "Microsoft.Sysinternals.Suite", "sysinternals" },
                { "Microsoft.WindowsTerminal", "terminal" },
                { "Microsoft.PowerShell", "powershell" },
                { "REALiX.HWiNFO", "hwinfo" },
                { "TechPowerUp.GPU-Z", "gpuz" },
                { "CPUID.CPU-Z", "cpuz" },
                { "CrystalDewWorld.CrystalDiskInfo", "crystaldiskinfo" },
                { "CrystalDewWorld.CrystalDiskMark", "crystaldiskmark" },
                { "WiresharkFoundation.Wireshark", "wireshark" },
                { "Oracle.VirtualBox", "virtualbox" },
                { "Mojang.MinecraftLauncher", "minecraft" },
                { "ElectronicArts.EADesktop", "ea" },
                { "Ubisoft.Connect", "ubisoft" },
                { "Unity.UnityHub", "unity" },
                { "VideoLAN.VLC", "vlc" },
                { "Spotify.Spotify", "spotify" },
                { "clsid2.mpc-hc", "mpchc" },
                { "Audacity.Audacity", "audacity" },
                { "HandBrake.HandBrake", "handbrake" },
                { "GIMP.GIMP", "gimp" },
                { "BlenderFoundation.Blender", "blender" },
                { "7zip.7zip", "7zip" },
                { "qBittorrent.qBittorrent", "qbittorrent" },
                { "KeePassXCTeam.KeePassXC", "keepassxc" },
                { "Bitwarden.Bitwarden", "bitwarden" },
                { "Rufus.Rufus", "rufus" },
                { "voidtools.Everything", "everything" },
                { "PuTTY.PuTTY", "putty" },
                { "WinSCP.WinSCP", "winscp" },
                { "Google.Chrome", "chrome" },
                { "Mozilla.Firefox", "firefox" },
                { "Brave.Brave", "brave" },
                { "Microsoft.Edge", "edge" },
                { "Docker.DockerDesktop", "docker" },
                { "Jellyfin.Jellyfin", "jellyfin" },
                { "Plex.PlexMediaServer", "plex" },
                { "Syncthing.Syncthing", "syncthing" },
                { "Tailscale.Tailscale", "tailscale" }
        };
        static readonly Dictionary<string, Image> Cache = new Dictionary<string, Image>();
        readonly Image imagem;
        readonly string iconeGenerico;
        public IconeApp(string idWinget, string iconeGenerico)
        {
            this.iconeGenerico = iconeGenerico;
            Size = new Size(40, 40);
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint, true);
            string slug;
            if (SlugPorId.TryGetValue(idWinget, out slug))
            {
                if (!Cache.TryGetValue(slug, out imagem))
                {
                    try
                    {
                        string base64;
                        if (IconesAppsDados.Base64PorSlug.TryGetValue(slug, out base64))
                        {
                            byte[] png = Convert.FromBase64String(base64);
                            using (var stream = new MemoryStream(png))
                            using (var tmp = Image.FromStream(stream))
                                imagem = new Bitmap(tmp);
                        }
                    }
                    catch { imagem = null; }
                    Cache[slug] = imagem;
                }
            }
        }
        protected override void OnPaintBackground(PaintEventArgs e) =>
            FundoTema.Pintar(e.Graphics, this);
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            var r = new RectangleF(0.5f, 0.5f, Width - 1, Height - 1);
            Desenho.Preencher(g, r, 11, Color.FromArgb(235, 238, 245));
            if (imagem != null)
            {
                using (var path = Desenho.Arredondado(r, 11))
                {
                    var estado = g.Save();
                    g.SetClip(path);
                    g.DrawImage(imagem, new RectangleF(3, 3, Width - 6, Height - 6));
                    g.Restore(estado);
                }
            }
            else
            {
                var estado = g.Save();
                g.TranslateTransform(6, 6);
                new Icone(iconeGenerico, Cores.CorIcone(iconeGenerico), 28).DesenharEm(g, 28, 28);
                g.Restore(estado);
            }
            using (var pen = new Pen(Color.FromArgb(60, 0, 0, 0), 1))
                Desenho.Contorno(g, r, 11, pen);
        }
    }

    // Painel que SEMPRE pinta o fundo solido (v11.1). Panel comum pode deixar
    // area sem pintar ao redimensionar/rolar (AutoScroll) e ai aparece o que
    // esta atras da janela. Aqui OnPaintBackground + OnPaint preenchem tudo
    // com a BackColor solida, sem depender de transparencia.
    class PainelSolido : Panel
    {
        public PainelSolido()
        {
            DoubleBuffered = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw, true);
            BackColor = Cores.BG;
        }
        Color FundoSolido => BackColor == Color.Transparent ? Cores.BG : BackColor;
        protected override void OnPaintBackground(PaintEventArgs e)
        {
            using (var b = new SolidBrush(FundoSolido))
                e.Graphics.FillRectangle(b, ClientRectangle);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            using (var b = new SolidBrush(FundoSolido))
                e.Graphics.FillRectangle(b, ClientRectangle);
            base.OnPaint(e); // dispara handlers Paint (ex.: gradiente do cabecalho)
        }
    }

    // Card arredondado com sombra suave, gradiente e linha neon no topo
    class PainelRedondo : Panel
    {
        public int Raio = 22; // v11.1: cards bem arredondados
        public bool Sombra = true;
        public bool NeonTopo = true;
        public Color CorFundoPai = Cores.BG;
        public PainelRedondo()
        {
            DoubleBuffered = true;
            BackColor = Cores.Card;
        }
        protected override void OnControlAdded(ControlEventArgs e)
        {
            if (e.Control is Label) e.Control.BackColor = Color.Transparent;
            base.OnControlAdded(e);
        }
        protected override void OnPaintBackground(PaintEventArgs e)
        {
            using (var b = new SolidBrush(CorFundoPai))
                e.Graphics.FillRectangle(b, ClientRectangle);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var corpo = new RectangleF(0, 0, Width - 3, Height - 6);
            if (Sombra)
            {
                Desenho.Preencher(g, new RectangleF(2, 5, Width - 5, Height - 7), Raio, Color.FromArgb(90, 0, 0, 0));
                Desenho.Preencher(g, new RectangleF(1, 3, Width - 4, Height - 6), Raio, Color.FromArgb(60, 0, 0, 0));
            }
            using (var grad = new LinearGradientBrush(corpo, Cores.Card2, Cores.Card, LinearGradientMode.Vertical))
                Desenho.Preencher(g, corpo, Raio, grad);
            if (NeonTopo)
            {
                var estado = g.Save();
                using (var path = Desenho.Arredondado(corpo, Raio)) g.SetClip(path);
                using (var grad = new LinearGradientBrush(new RectangleF(0, 0, corpo.Width, 3), Cores.Accent, Cores.Roxo, LinearGradientMode.Horizontal))
                    g.FillRectangle(grad, 0, 0, corpo.Width, 3);
                g.Restore(estado);
            }
            using (var pen = new Pen(Cores.Borda))
                Desenho.Contorno(g, new RectangleF(0.5f, 0.5f, corpo.Width - 1, corpo.Height - 1), Raio, pen);
        }
    }

    // Painel transparente que desenha uma peca do PC (Pecas.cs)
    class PainelPeca : Panel
    {
        public string Tipo = "chip";
        public int Pentes = 1;
        public PainelPeca(string tipo, int pentes = 1)
        {
            Tipo = tipo; Pentes = pentes;
            DoubleBuffered = true;
            SetStyle(ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            Pecas.Desenhar(e.Graphics, Tipo, new Rectangle(0, 0, Width, Height), Pentes);
        }
    }

    class Hardware
    {
        public string CPU = "Processador", GPU = "Placa de vídeo", Mobo = "Placa-mãe";
        public string Disco = "Disco", Monitor = "Monitor", Resolucao = "";
        public int Nucleos, Threads, Pentes, Hz, RamMHz, RamMHzNominal;
        public double VramGB, RamGB, LivreGB, TotalGB;
        // "2667 MHz (pentes de 3200 MHz)" quando o XMP nao esta ativo
        public string TextoMHz() =>
            RamMHzNominal > 0 && RamMHzNominal != RamMHz
                ? RamMHz + " MHz (pentes de " + RamMHzNominal + " MHz)"
                : RamMHz + " MHz";
    }

    partial class Janela : Form
    {
        [DllImport("psapi.dll")] static extern bool EmptyWorkingSet(IntPtr h);

        Hardware hw = new Hardware();
        Dictionary<string, Panel> paineis = new Dictionary<string, Panel>();
        Panel conteudo = new PainelSolido();
        TextBox log = new TextBox();
        Label ramPainel = new Etiqueta();
        Label ramMemoria = new Etiqueta();
        Label ramPctGrande = new Etiqueta();
        Label ramPctMemoria = new Etiqueta();
        Panel barraLog = new PainelSolido();
        PainelRedondo logWrap = new PainelRedondo();
        BotaoRedondo btnLog = new BotaoRedondo();
        bool logAberto = false; // v11: log recolhido por padrao (gaveta)
        int errosLogNaoVistos = 0;
        Label rotuloLog = new Etiqueta();
        Label? saudeResumoLabel;
        float scoreExibido = 0, ramPctExibido = 0;
        System.Windows.Forms.Timer timerAnim = new System.Windows.Forms.Timer { Interval = 16 };
        Panel medidor = new Panel();
        Panel listaProc = new PainelSolido();
        CaixaMarcacao chkAuto = new CaixaMarcacao();
        CaixaMarcacao chkJogo = new CaixaMarcacao();
        int score = 0;
        int ramPct = 0;
        Panel barraRam = new Panel();
        Dictionary<string, ItemMenu> botoesMenu = new Dictionary<string, ItemMenu>();
        string ultimoJogo = "";
        System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer();

        public Janela()
        {
            Text = "Impulso " + ImpulsoInfo.VersaoCompleta;
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
            AutoScaleMode = AutoScaleMode.Dpi;
            Size = new Size(1220, 800);
            MinimumSize = new Size(980, 640);
            MaximizeBox = true;
            FormBorderStyle = FormBorderStyle.Sizable;
            StartPosition = FormStartPosition.CenterScreen;
            config = DadosApp.CarregarConfig();
            if (config.Largura >= MinimumSize.Width && config.Altura >= MinimumSize.Height)
                Size = new Size(config.Largura, config.Altura);
            BackColor = Cores.BG;
            ForeColor = Cores.Texto;
            Opacity = 1.0; // v11.1: janela sempre opaca, sem transparencia
            DoubleBuffered = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw, true);
            Font = new Font("Segoe UI", 10);
            hw = DetectarHardware();
            Catalogo.Todos.AddRange(CatalogoExtra.Itens());
            Enriquecimento.Preparar();
            CatalogoExtra.AplicarEnriquecimento(Catalogo.Todos);
            MontarLayout();
            MontarPainel();
            MontarManutencao();
            MontarMemoria();
            MontarMeuPC();
            MontarLimpeza();
            MontarInicializacao();
            MontarAjustes("Debloat", "Desliga telemetria e recursos que quase ninguem usa. Cada item pode ser desfeito no mesmo interruptor.");
            MontarAjustes("Windows", "Ajustes gerais de desempenho, privacidade e aparência. Tudo reversível.");
            MontarAjustes("Mouse", "Precisão de verdade para FPS: o cursor anda exatamente o que a mão andou.");
            MontarAjustes("Teclado", "Menos input lag e nenhum atalho abrindo no meio da partida.");
            MontarJogos();
            MontarInstalarApps();
            MontarRemoverApps();
            MontarTestes();
            MontarBenchmark();
            MontarCheckup();
            MontarCores();
            MontarHistorico();
            MontarFerramentas();
            MontarExtrasFerramentas();
            MontarSobre();
            MontarEtapa2V12();          // v12: PDF do cliente, perfis nomeados, bandeja
            InicializarBandejaEAtalhos();
            Mostrar("Painel");
            AjustarLayoutResponsivo();
            Resize += (s2, e2) => AjustarLayoutResponsivo();
            Shown += (s2, e2) =>
            {
                if (config.Maximizado) WindowState = FormWindowState.Maximized;
                AjustarLayoutResponsivo();
                EscurecerRolagens(this);
                ReaplicarPerfilCorSalvo();
                MostrarOnboarding(false);
                // v11.4: checa versao nova em segundo plano (sem travar a
                // abertura e sem erro visivel se estiver offline).
                if (config.VerificarAtualizacoes)
                    _ = VerificarAtualizacaoAsync(manual: false);
            };
            FormClosing += (s2, e2) => SalvarEstadoJanela();
            AtualizarTelemetria();
            Log(ImpulsoInfo.VersaoCompleta + " pronta. Hardware detectado: " + hw.CPU + " | " + hw.GPU + " | " + hw.RamGB + " GB RAM | " + hw.Disco);
            timer.Interval = 5000;
            timer.Tick += (s, e) => Vigiar();
            timer.Start();
        }

        // v11.1: fundo da janela sempre solido, pintado por nos.
        protected override void OnPaintBackground(PaintEventArgs e)
        {
            using (var b = new SolidBrush(Cores.BG))
                e.Graphics.FillRectangle(b, ClientRectangle);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            using (var b = new SolidBrush(Cores.BG))
                e.Graphics.FillRectangle(b, ClientRectangle);
            base.OnPaint(e);
        }
        // Nunca janela em camada translucida (WS_EX_LAYERED/TRANSPARENT).
        protected override CreateParams CreateParams
        {
            get
            {
                var cp = base.CreateParams;
                cp.ExStyle &= ~0x00080000; // WS_EX_LAYERED
                cp.ExStyle &= ~0x00000020; // WS_EX_TRANSPARENT
                return cp;
            }
        }
        [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int valor, int tamanho);
        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            try
            {
                // Sem backdrop Mica/Acrylic do Windows 11 atras do conteudo:
                // DWMWA_SYSTEMBACKDROP_TYPE (38) = DWMSBT_NONE (1).
                int nenhum = 1;
                DwmSetWindowAttribute(Handle, 38, ref nenhum, sizeof(int));
                int escuro = 1; // DWMWA_USE_IMMERSIVE_DARK_MODE (20)
                DwmSetWindowAttribute(Handle, 20, ref escuro, sizeof(int));
            }
            catch { }
        }

        // ---------- Hardware ----------
        static string Wmi(string classe, string prop, string padrao)
        {
            try
            {
                using (var busca = new ManagementObjectSearcher("SELECT " + prop + " FROM " + classe))
                    foreach (ManagementObject o in busca.Get())
                    {
                        var v = o[prop];
                        if (v != null && v.ToString()!.Trim() != "") return v.ToString()!.Trim();
                    }
            }
            catch { }
            return padrao;
        }
        // VRAM real: HardwareInformation.qwMemorySize (QWord) na classe de video
        static double VramDoRegistro(string nomeGpu)
        {
            double maior = 0, doNome = 0;
            try
            {
                using (var classe = Registry.LocalMachine.OpenSubKey(
                    @"SYSTEM\CurrentControlSet\Control\Class\{4d36e968-e325-11ce-bfc1-08002be10318}"))
                {
                    if (classe == null) return 0;
                    for (int i = 0; i <= 9; i++)
                    {
                        using (var k = classe.OpenSubKey(i.ToString("D4")))
                        {
                            if (k == null) continue;
                            object? v = k.GetValue("HardwareInformation.qwMemorySize");
                            if (v == null) continue;
                            double gb = Convert.ToUInt64(v) / 1073741824.0;
                            if (gb <= 0) continue;
                            maior = Math.Max(maior, gb);
                            string desc = (k.GetValue("DriverDesc") as string) ?? "";
                            if (desc != "" && nomeGpu.IndexOf(desc, StringComparison.OrdinalIgnoreCase) >= 0 ||
                                desc != "" && desc.IndexOf(nomeGpu, StringComparison.OrdinalIgnoreCase) >= 0)
                                doNome = Math.Max(doNome, gb);
                        }
                    }
                }
            }
            catch { }
            return Math.Round(doNome > 0 ? doNome : maior, 1);
        }
        // Velocidades da RAM por duas fontes (v11.1):
        // 1) Win32_PhysicalMemory: Speed = nominal do pente,
        //    ConfiguredClockSpeed = rodando de fato (em alguns PCs vem nulo
        //    ou igual ao nominal, e o alerta de XMP nunca aparecia).
        // 2) SMBIOS bruto (MSSMBios_RawSMBiosData, estrutura tipo 17):
        //    Speed (0x15) = maxima do pente, Configured Memory Speed (0x20)
        //    = operando agora. E a mesma fonte que o Gerenciador de Tarefas usa.
        // Nominal = maior valor visto; atual = menor valor positivo visto
        // (todos os pentes rodam na velocidade do mais lento).
        static (int nominal, int atual, int pentes) LerVelocidadesRam()
        {
            int nominal = 0, atual = 0, pentes = 0;
            void Considerar(int nom, int conf)
            {
                if (nom > 0) nominal = Math.Max(nominal, nom);
                if (conf > 0) atual = atual == 0 ? conf : Math.Min(atual, conf);
            }
            try
            {
                using (var busca = new ManagementObjectSearcher(
                    "SELECT Speed, ConfiguredClockSpeed FROM Win32_PhysicalMemory"))
                    foreach (ManagementObject o in busca.Get())
                    {
                        pentes++;
                        int nom = 0, conf = 0;
                        try { if (o["Speed"] != null) nom = Convert.ToInt32(o["Speed"]); } catch { }
                        try { if (o["ConfiguredClockSpeed"] != null) conf = Convert.ToInt32(o["ConfiguredClockSpeed"]); } catch { }
                        Considerar(nom, conf);
                    }
            }
            catch { }
            try
            {
                var escopo = new ManagementScope(@"\\.\root\wmi");
                using (var busca = new ManagementObjectSearcher(escopo,
                    new ObjectQuery("SELECT SMBiosData FROM MSSMBios_RawSMBiosData")))
                    foreach (ManagementObject o in busca.Get())
                    {
                        var dados = o["SMBiosData"] as byte[];
                        if (dados == null) continue;
                        int i = 0, pentesSmbios = 0;
                        while (i + 4 <= dados.Length)
                        {
                            int tipo = dados[i];
                            int tam = dados[i + 1];
                            if (tam < 4) break;
                            if (tipo == 127) break; // fim da tabela
                            if (tipo == 17 && i + tam <= dados.Length && tam >= 0x22)
                            {
                                int tamanho = dados[i + 0x0C] | (dados[i + 0x0D] << 8);
                                if (tamanho != 0) // slot ocupado
                                {
                                    pentesSmbios++;
                                    int nom = dados[i + 0x15] | (dados[i + 0x16] << 8);
                                    int conf = dados[i + 0x20] | (dados[i + 0x21] << 8);
                                    // SMBIOS 3.3+: velocidade estendida (DDR5 rapido)
                                    if (nom == 0xFFFF && tam >= 0x58)
                                        nom = BitConverter.ToInt32(dados, i + 0x54);
                                    if (conf == 0xFFFF && tam >= 0x5C)
                                        conf = BitConverter.ToInt32(dados, i + 0x58);
                                    Considerar(nom, conf);
                                }
                            }
                            // pula a estrutura + strings (terminadas em 00 00)
                            int j = i + tam;
                            while (j + 1 < dados.Length && !(dados[j] == 0 && dados[j + 1] == 0)) j++;
                            i = j + 2;
                        }
                        if (pentes == 0) pentes = pentesSmbios;
                    }
            }
            catch { }
            // v11.3: algumas BIOS reportam os campos invertidos (Speed = JEDEC
            // rodando, Configured = nominal do pente) e o app mostrava
            // "3200 MHz (pentes de 2667 MHz)" no PC do Gabriel, sem alerta.
            // Com dois valores diferentes, o menor e o que esta rodando e o
            // maior e a velocidade do pente (XMP/DOCP desligado).
            if (nominal > 0 && atual > nominal) (nominal, atual) = (atual, nominal);
            return (nominal, atual, pentes);
        }
        static Hardware DetectarHardware()
        {
            var h = new Hardware();
            h.CPU = Wmi("Win32_Processor", "Name", h.CPU);
            int.TryParse(Wmi("Win32_Processor", "NumberOfCores", "0"), out h.Nucleos);
            int.TryParse(Wmi("Win32_Processor", "NumberOfLogicalProcessors", "0"), out h.Threads);
            h.GPU = Wmi("Win32_VideoController", "Name", h.GPU);
            // AdapterRAM e uint32 (trava em 4 GB); o valor real fica no registro
            h.VramGB = VramDoRegistro(h.GPU);
            if (h.VramGB <= 0)
            {
                double vram; double.TryParse(Wmi("Win32_VideoController", "AdapterRAM", "0"), out vram);
                h.VramGB = Math.Round(vram / 1073741824.0, 1);
            }
            string resX = Wmi("Win32_VideoController", "CurrentHorizontalResolution", "");
            string resY = Wmi("Win32_VideoController", "CurrentVerticalResolution", "");
            if (resX != "") h.Resolucao = resX + "x" + resY;
            int.TryParse(Wmi("Win32_VideoController", "CurrentRefreshRate", "0"), out h.Hz);
            h.Mobo = (Wmi("Win32_BaseBoard", "Manufacturer", "") + " " + Wmi("Win32_BaseBoard", "Product", "")).Trim();
            if (h.Mobo == "") h.Mobo = "Placa-mãe";
            h.Disco = Wmi("Win32_DiskDrive", "Model", h.Disco);
            double ramKb; double.TryParse(Wmi("Win32_OperatingSystem", "TotalVisibleMemorySize", "0"), out ramKb);
            h.RamGB = Math.Round(ramKb / 1048576.0, 1);
            var velRam = LerVelocidadesRam();
            h.Pentes = velRam.pentes;
            h.RamMHzNominal = velRam.nominal;
            h.RamMHz = velRam.atual > 0 ? velRam.atual : velRam.nominal;
            if (h.Pentes == 0) h.Pentes = 1;
            try
            {
                var d = new DriveInfo("C");
                h.LivreGB = Math.Round(d.AvailableFreeSpace / 1073741824.0, 1);
                h.TotalGB = Math.Round(d.TotalSize / 1073741824.0, 1);
            }
            catch { }
            try
            {
                var escopo = new ManagementScope(@"\\.\root\wmi");
                using (var busca = new ManagementObjectSearcher(escopo, new ObjectQuery("SELECT UserFriendlyName FROM WmiMonitorID")))
                    foreach (ManagementObject o in busca.Get())
                    {
                        var arr = o["UserFriendlyName"] as ushort[];
                        if (arr != null)
                        {
                            string nome = new string(arr.Where(c => c != 0).Select(c => (char)c).ToArray()).Trim();
                            if (nome != "") { h.Monitor = nome; break; }
                        }
                    }
            }
            catch { }
            return h;
        }
        (double usado, double livre, double total, int pct) RamUso()
        {
            double totalKb, livreKb;
            double.TryParse(Wmi("Win32_OperatingSystem", "TotalVisibleMemorySize", "0"), out totalKb);
            double.TryParse(Wmi("Win32_OperatingSystem", "FreePhysicalMemory", "0"), out livreKb);
            double total = Math.Round(totalKb / 1048576.0, 2);
            double livre = Math.Round(livreKb / 1048576.0, 2);
            double usado = Math.Round(total - livre, 2);
            int pct = total > 0 ? (int)(usado / total * 100) : 0;
            return (usado, livre, total, pct);
        }
        // Processos do sistema que nunca sao fechados nem esvaziados pelo app.
        static readonly HashSet<string> ProcessosProtegidos = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "explorer", "dwm", "csrss", "winlogon", "lsass", "services", "svchost",
            "System", "Registry", "smss", "fontdrvhost", "sihost", "taskhostw",
            "RuntimeBroker", "SearchHost", "StartMenuExperienceHost",
            "ShellExperienceHost", "audiodg", "MsMpEng", "SecurityHealthService"
        };
        string LiberarMemoria()
        {
            var antes = RamUso();
            foreach (var p in Process.GetProcesses())
            {
                try
                {
                    if (ProcessosProtegidos.Contains(p.ProcessName)) continue;
                    if (p.WorkingSet64 > 50 * 1024 * 1024) EmptyWorkingSet(p.Handle);
                }
                catch { }
                finally { try { p.Dispose(); } catch { } }
            }
            GC.Collect();
            GC.WaitForPendingFinalizers();
            System.Threading.Thread.Sleep(600);
            var depois = RamUso();
            return "RAM: " + antes.usado + " GB -> " + depois.usado + " GB usados (" + depois.pct + "% de " + depois.total + " GB).";
        }

        // ---------- Layout ----------
        void MontarLayout()
        {
            var side = new PainelSolido { Location = new Point(0, 0), Size = new Size(220, 800), BackColor = Cores.Lateral,
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left };
            sidePanel = side;
            Controls.Add(side);
            var logo = new Etiqueta {
                Text = "IMPULSO", ForeColor = Cores.Accent, AutoSize = true,
                Font = new Font("Segoe UI", 16, FontStyle.Bold), Location = new Point(20, 12), BackColor = Cores.Lateral
            };
            side.Controls.Add(logo);
            var logoIcone = new Icone("raio", Cores.Amarelo, 38) { Location = new Point(164, 12) };
            side.Controls.Add(logoIcone);
            var sub = new Etiqueta {
                Text = "otimizador de Windows gratuito", ForeColor = Cores.Muted, AutoSize = true,
                Font = new Font("Segoe UI", 7.5f), Location = new Point(20, 66), BackColor = Cores.Lateral
            };
            side.Controls.Add(sub);
            // v11: menu agrupado com subtitulos (nenhuma tela perdida).
            var gruposMenu = new (string grupo, string[] itens, string[] icones)[]
            {
                ("PRINCIPAL", new[] { "Painel", "Meu PC" }, new[] { "casa", "chip" }),
                ("OTIMIZAR", new[] { "Manutenção", "Limpeza", "Memória", "Jogos", "Inicialização", "Remover apps" },
                             new[] { "ferramenta", "vassoura", "ram", "gamepad", "ligar", "lixo" }),
                ("AJUSTES", new[] { "Windows", "Debloat", "Mouse", "Teclado", "Cores da tela" },
                            new[] { "engrenagem", "escudo", "mouse", "teclado", "olho" }),
                ("FERRAMENTAS", new[] { "Instalar Apps", "Testes", "Benchmark", "Check-up", "Histórico", "Ferramentas", "Sobre" },
                                new[] { "download", "velocimetro", "grafico", "coracao", "relogio", "chave", "raio" }),
            };
            menuContainer = new PainelSolido { Location = new Point(0, 90), Size = new Size(220, 560),
                BackColor = Cores.Lateral, AutoScroll = true,
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left };
            side.Controls.Add(menuContainer);
            int y = 2;
            foreach (var (grupo, itens, icones) in gruposMenu)
            {
                menuContainer.Controls.Add(new Etiqueta {
                    Text = grupo, ForeColor = Color.FromArgb(110, 130, 160),
                    Font = new Font("Segoe UI", 7.5f, FontStyle.Bold),
                    Location = new Point(20, y + 6), AutoSize = true, BackColor = Color.Transparent
                });
                y += 30; // v11.1: respiro do titulo do grupo
                for (int i = 0; i < itens.Length; i++)
                {
                    var b = new ItemMenu {
                        Rotulo = itens[i], IconeTipo = icones[i],
                        Location = new Point(10, y), Size = new Size(188, 38)
                    };
                    string nome = itens[i];
                    b.Click += (s2, e2) => Mostrar(nome);
                    botoesMenu[nome] = b;
                    menuContainer.Controls.Add(b);
                    y += 45; // v11.1: item 38 + gap 7
                }
                y += 16; // v11.1: respiro entre grupos (sidebar rola se precisar)
            }
            // faixa neon na borda da lateral
            var faixa = new PainelSolido { Location = new Point(218, 0), Size = new Size(2, 800), BackColor = Cores.Accent,
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left };
            faixaPanel = faixa;
            Controls.Add(faixa);
            var rodape = new Etiqueta {
                Text = ImpulsoInfo.VersaoCompleta + " - sem mensalidade,\nsem conta, seu para sempre", ForeColor = Cores.Muted,
                Font = new Font("Segoe UI", 8.5f), AutoSize = false, Size = new Size(188, 44),
                Location = new Point(20, 692),
                Anchor = AnchorStyles.Bottom | AnchorStyles.Left, BackColor = Cores.Lateral
            };
            rodapeLabel = rodape;
            side.Controls.Add(rodape);
            // Indicador de que o menu continua (Ferramentas/Sobre abaixo).
            indicadorRolagemMenu = new Etiqueta {
                Text = "\u25bc  role o menu para ver mais", ForeColor = Cores.Accent,
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold), AutoSize = false,
                Size = new Size(188, 20), Location = new Point(20, 668), Visible = false,
                Anchor = AnchorStyles.Bottom | AnchorStyles.Left, BackColor = Cores.Lateral
            };
            side.Controls.Add(indicadorRolagemMenu);
            menuContainer.Scroll += (s2, e2) => AtualizarIndicadorMenu();
            conteudo.Location = new Point(220, 0);
            conteudo.Size = new Size(1000, 560);
            conteudo.BackColor = Cores.BG;
            conteudo.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            Controls.Add(conteudo);
            // barra do log com botao de recolher/expandir
            barraLog.Location = new Point(244, 566);
            barraLog.Size = new Size(952, 30);
            barraLog.BackColor = Cores.BG;
            barraLog.Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            Controls.Add(barraLog);
            rotuloLog = new Etiqueta {
                Text = "Registro de atividades", ForeColor = Cores.Muted, Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                Location = new Point(4, 7), AutoSize = true, Cursor = Cursors.Hand, BackColor = Cores.BG
            };
            rotuloLog.Click += (s, e) => AlternarLog();
            barraLog.Controls.Add(rotuloLog);
            btnLog.Text = "Abrir \u25b4";
            btnLog.Raio = 15;
            btnLog.Location = new Point(822, 0);
            btnLog.Size = new Size(130, 30);
            btnLog.BackColor = Cores.Card;
            btnLog.ForeColor = Cores.Accent;
            btnLog.Font = new Font("Segoe UI", 9, FontStyle.Bold);
            btnLog.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnLog.Click += (s, e) => AlternarLog();
            barraLog.Controls.Add(btnLog);
            // log dentro de painel arredondado
            logWrap.Location = new Point(244, 600);
            logWrap.Size = new Size(952, 142);
            logWrap.Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            logWrap.Raio = 20;
            logWrap.NeonTopo = false;
            logWrap.Sombra = false; // v11.4: gaveta solida, sem degradê cinza
            logWrap.CorFundoPai = Cores.BG;
            logWrap.Visible = false; // v11: comeca recolhido
            Controls.Add(logWrap);
            log.Multiline = true; log.ReadOnly = true; log.ScrollBars = ScrollBars.Vertical;
            log.BorderStyle = BorderStyle.None;
            log.Location = new Point(14, 12); log.Size = new Size(916, 112);
            log.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            log.BackColor = Color.FromArgb(15, 18, 34); log.ForeColor = Cores.Accent;
            log.Font = new Font("Consolas", 9);
            logWrap.Controls.Add(log);
            GarantirControlesOperacao();
        }
        void AlternarLog()
        {
            logAberto = !logAberto;
            logWrap.Visible = logAberto;
            if (logAberto) errosLogNaoVistos = 0;
            AtualizarRotuloLog();
            AjustarLayoutResponsivo();
        }
        void AtualizarRotuloLog()
        {
            btnLog.Text = logAberto ? "Recolher \u25be" : "Abrir \u25b4";
            rotuloLog.Text = "Registro de atividades" +
                (!logAberto && errosLogNaoVistos > 0
                    ? "  \u2022  " + errosLogNaoVistos + (errosLogNaoVistos == 1 ? " erro novo" : " erros novos")
                    : "");
            rotuloLog.ForeColor = !logAberto && errosLogNaoVistos > 0 ? Cores.Vermelho : Cores.Muted;
        }
        Panel NovoPainel(string nome, string descricao)
        {
            var p = new PainelSolido { Location = new Point(0, 0), Size = new Size(1000, 560), BackColor = Cores.BG, Visible = false, AutoScroll = true,
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right };
            try { p.HorizontalScroll.Enabled = false; p.HorizontalScroll.Visible = false; } catch { }
            conteudo.Controls.Add(p);
            paineis[nome] = p;
            var cab = new PainelSolido { Location = new Point(0, 0), Size = new Size(1000, 84), BackColor = Cores.BG, Tag = "cabecalho",
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right };
            cab.Paint += (s2, e2) =>
            {
                int w = Math.Max(1, cab.Width);
                using (var grad = new LinearGradientBrush(new Rectangle(0, 0, w, 84),
                    Color.FromArgb(10, 34, 40), Color.FromArgb(26, 14, 48), LinearGradientMode.Horizontal))
                    e2.Graphics.FillRectangle(grad, 0, 0, w, 84);
                using (var pen = new Pen(Cores.Accent, 2))
                    e2.Graphics.DrawLine(pen, 0, 82, w, 82);
            };
            p.Controls.Add(cab);
            cab.Controls.Add(new Etiqueta { Text = nome, Font = new Font("Segoe UI", 25, FontStyle.Bold), ForeColor = Cores.Texto, BackColor = Color.Transparent, Location = new Point(26, 4), AutoSize = true });
            cab.Controls.Add(new Etiqueta { Text = descricao, ForeColor = Cores.Muted, Font = new Font("Segoe UI", 9.5f), BackColor = Color.Transparent, Location = new Point(26, 52), Size = new Size(920, 26), Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right });
            return p;
        }
        void Mostrar(string nome)
        {
            foreach (var kv in paineis) kv.Value.Visible = kv.Key == nome;
            foreach (var kv in botoesMenu)
            {
                kv.Value.Ativo = kv.Key == nome;
            }
            if (nome == "Memória") AtualizarProcessos();
            if (nome == "Histórico" && atualizarHistorico != null) atualizarHistorico();
        }
        void Log(string t)
        {
            if (InvokeRequired) { BeginInvoke(new Action(() => Log(t))); return; }
            log.AppendText("[" + DateTime.Now.ToString("HH:mm:ss") + "] " + t + "\r\n");
            log.ScrollToCaret();
            if (!logAberto && (t.Contains("ERRO") || t.Contains("ATEN\u00c7\u00c3O")))
            {
                errosLogNaoVistos++;
                AtualizarRotuloLog();
            }
        }
        // Roda PowerShell com leitura assincrona de stdout+stderr (sem deadlock),
        // timeout e checagem de exit code. Devolve true so se terminou com codigo 0.
        // timeoutMs = 0 escolhe pelo comando (DISM/SFC/CHKDSK/restauracao: 10 min;
        // winget: 30 min; resto: 2 min).
        async Task<bool> RodarPS(string nome, string comando, int timeoutMs = 0)
        {
            string c = comando.ToLowerInvariant();
            bool critico = c.Contains("dism") || c.Contains("sfc ") || c.Contains("chkdsk") ||
                           c.Contains("checkpoint-computer") || c.Contains("enable-windowsoptionalfeature") ||
                           c.Contains("disable-windowsoptionalfeature") || c.Contains("windowscapability");
            if (timeoutMs <= 0)
            {
                if (c.Contains("winget")) timeoutMs = 30 * 60 * 1000;
                else if (critico) timeoutMs = 10 * 60 * 1000;
                else timeoutMs = 2 * 60 * 1000;
            }
            // v11.3 passo a passo: etapa visivel, saida linha a linha no
            // registro (gaveta abre sozinha) e Cancelar onde e seguro.
            bool cancelavel = !critico;
            IniciarOperacao(nome, cancelavel, abrirJa: timeoutMs >= 10 * 60 * 1000);
            Etapa("▶ " + nome + " — executando, acompanhe cada passo abaixo" +
                  (cancelavel ? " (dá para cancelar no botão Cancelar)." :
                                " (operação crítica: não feche o app no meio)."));
            // Erro do PowerShell vira exit 1; erro de programa externo (DISM, SFC,
            // winget...) tambem, via $LASTEXITCODE.
            string script = "$ErrorActionPreference='Stop'; try { " + comando +
                " } catch { Write-Error $_; exit 1 }; " +
                "if ($null -ne $LASTEXITCODE -and $LASTEXITCODE -ne 0) { exit $LASTEXITCODE }";
            var r = await Novo_RodarProcesso("powershell",
                "-NoProfile -ExecutionPolicy Bypass -Command \"" + script.Replace("\"", "\\\"") + "\"",
                timeoutMs, LinhaSaida, cancelavel);
            if (Novo_FoiCancelado(r.saida))
            {
                Etapa("■ " + nome + " cancelado por você. Nada foi dado como concluído.");
                EncerrarOperacao(nome + " cancelado.");
                AtualizarTelemetria();
                return false;
            }
            if (r.timeout)
            {
                Etapa("ERRO em " + nome + ": passou do tempo limite de " + (timeoutMs / 60000) +
                    " min e foi interrompido. Nada foi dado como concluido.");
                LogArquivo.Registrar("RodarPS timeout", null, nome + " (" + timeoutMs + " ms)");
                EncerrarOperacao(nome + " interrompido (tempo limite).");
                AtualizarTelemetria();
                return false;
            }
            if (r.codigo == 0)
            {
                Etapa("✔ " + nome + " concluído com sucesso.");
                EncerrarOperacao(nome + " concluído com sucesso.");
                AtualizarTelemetria();
                return true;
            }
            Etapa("ERRO em " + nome + ": terminou com código " + r.codigo +
                " (não foi concluído; veja a saída acima).");
            LogArquivo.Registrar("RodarPS falhou", null, nome + " codigo " + r.codigo);
            EncerrarOperacao(nome + " falhou (código " + r.codigo + ").");
            AtualizarTelemetria();
            return false;
        }
        Panel CardBase(Panel pai, int x, int y, int w, int h)
        {
            var c = new PainelRedondo { Location = new Point(x, y), Size = new Size(w, h), Raio = 22 };
            pai.Controls.Add(c);
            return c;
        }
        // Aviso e motivo dos cards de acao (Manutencao / Meu PC)
        static readonly Dictionary<string, string[]> InfoAcao = new Dictionary<string, string[]>()
        {
            { "FAZER REVISÃO SEMANAL", new[] { "ferramenta", "Não feche o app durante o processo; pode levar 30 min.", "A manutenção completa, 1x por semana." } },
            { "Verificar disco (CHKDSK)", new[] { "disco", "", "Detecta erro no sistema de arquivos cedo." } },
            { "Reparar imagem (DISM)", new[] { "engrenagem", "Usa a internet para baixar arquivos de reparo se precisar.", "Conserta a base do Windows sem apagar nada seu." } },
            { "Arquivos protegidos (SFC)", new[] { "escudo", "Rode depois do DISM para melhor resultado.", "Substitui arquivo corrompido por cópia correta." } },
            { "Ponto de restauração", new[] { "relogio", "Ocupa alguns GB no disco.", "Sua rede de segurança antes de mexer." } },
            { "Redefinir Windows Update", new[] { "rede", "A pasta antiga fica como SoftwareDistribution.old; apague depois se tudo voltar ao normal.", "Só quando a atualização trava ou falha." } },
            { "Reparar Microsoft Store", new[] { "vassoura", "A Store abre sozinha ao final do processo.", "Resolve Store que não abre ou não baixa." } },
            { "Limpar cache DNS", new[] { "rede", "", "Primeiro passo quando site não abre." } },
            { "Renovar endereço IP", new[] { "rede", "A conexão cai por alguns segundos.", "Resolve conflito de endereço na rede." } },
            { "Redefinir rede", new[] { "rede", "Reinicie o PC depois; VPNs podem precisar ser reconfiguradas.", "Último recurso para internet quebrada." } },
            { "Reiniciar áudio", new[] { "sino", "O som some por 2 ou 3 segundos.", "Resolve som travado sem reiniciar." } },
            { "Reiniciar Bluetooth", new[] { "rede", "Aparelhos conectados desconectam por instantes.", "Resolve fone/controle que não conecta." } },
            { "Destravar impressora", new[] { "ferramenta", "Documentos na fila de impressão são cancelados.", "Impressora travada nunca mais." } },
            { "Reiniciar Explorer", new[] { "monitor", "A barra de tarefas some por alguns segundos; pastas abertas fecham.", "Resolve Iniciar e barra travados." } },
            { "Reconstruir cache de ícones", new[] { "olho", "", "Ícone em branco ou errado some." } },
            { "Atualizar programas", new[] { "engrenagem", "Programas abertos podem pedir para fechar durante a atualização.", "Tudo atualizado de uma vez, sem caçar site." } },
            { "Diagnóstico SSD + Steam", new[] { "disco", "", "Confere TRIM, saúde do SSD e exclusões do Defender." } },
            { "Teste de ping", new[] { "rede", "", "Mostra se a conexão está estável para jogar." } },
            { "Telemetria ao vivo", new[] { "chip", "", "Uso real de CPU e GPU neste instante." } },
            { "Check-up de segurança", new[] { "escudo", "", "Confere Secure Boot e TPM do PC." } },
            { "Exportar relatório", new[] { "monitor", "", "Para compartilhar sua configuração." } },
        };
        void CardAcao(Panel pai, string titulo, string desc, string selo, int x, int y, Func<Task> acao)
        {
            InfoAcao.TryGetValue(titulo, out var info);
            string icone = info != null ? info[0] : "engrenagem";
            string aviso = info != null ? info[1] : "";
            string motivo = info != null ? info[2] : "";
            int altura = 140 + (aviso != "" ? 30 : 0) + (motivo != "" ? 26 : 0);
            var c = CardBase(pai, x, y, 304, altura);
            c.Controls.Add(new Icone(icone, Cores.CorIcone(icone), 32) { Location = new Point(16, 14) });
            c.Controls.Add(new Etiqueta { Text = titulo, Font = new Font("Segoe UI", 11, FontStyle.Bold), Location = new Point(58, 17), Size = new Size(236, 24) });
            c.Controls.Add(new Etiqueta { Text = desc, ForeColor = Cores.Muted, Font = new Font("Segoe UI", 8), Location = new Point(18, 50), Size = new Size(268, 40) });
            int yy = 94;
            if (motivo != "")
            {
                c.Controls.Add(new Etiqueta { Text = selo + " - " + motivo, ForeColor = Cores.CorSelo(selo), Font = new Font("Segoe UI", 7.5f, FontStyle.Bold), Location = new Point(18, yy), Size = new Size(268, 24) });
                yy += 26;
            }
            if (aviso != "")
            {
                c.Controls.Add(new Icone("alerta", Cores.Amarelo, 16) { Location = new Point(16, yy) });
                c.Controls.Add(new Etiqueta { Text = aviso, ForeColor = Cores.Amarelo, Font = new Font("Segoe UI", 7.5f), Location = new Point(38, yy - 1), Size = new Size(252, 30) });
                yy += 30;
            }
            var b = new BotaoRedondo {
                Text = "Executar", Location = new Point(196, altura - 50), Size = new Size(92, 36), Raio = 14,
                BackColor = Cores.Roxo, ForeColor = Cores.Texto, Font = new Font("Segoe UI", 9.5f, FontStyle.Bold)
            };
            b.FlatAppearance.MouseOverBackColor = Cores.Accent;
            b.Click += async (s, e) =>
            {
                if (!b.Enabled) return;
                b.Enabled = false;
                string textoOriginal = b.Text;
                b.Text = "Executando...";
                try { await acao(); }
                catch (Exception ex)
                {
                    Log("ERRO em " + titulo + ": " + ex.Message);
                    LogArquivo.Registrar("CardAcao " + titulo, ex);
                }
                finally
                {
                    if (!b.IsDisposed) { b.Text = textoOriginal; b.Enabled = true; }
                }
            };
            c.Controls.Add(b);
        }
        static (int x, int y) Pos(int i) { return (26 + (i % 3) * 320, 92 + (i / 3) * 122); }
        void Grade(Panel p, List<(string, string, string, Func<Task>)> itens)
        {
            int y = 92;
            for (int i = 0; i < itens.Count; i += 3)
            {
                int alturaLinha = 0;
                for (int j = i; j < Math.Min(i + 3, itens.Count); j++)
                {
                    InfoAcao.TryGetValue(itens[j].Item1, out var info);
                    int h = 140 + (info != null && info[1] != "" ? 30 : 0) + (info != null && info[2] != "" ? 26 : 0);
                    alturaLinha = Math.Max(alturaLinha, h);
                }
                for (int j = i; j < Math.Min(i + 3, itens.Count); j++)
                    CardAcao(p, itens[j].Item1, itens[j].Item2, itens[j].Item3, 26 + (j - i) * 324, y, itens[j].Item4);
                y += alturaLinha + 20;
            }
            p.Controls.Add(new Etiqueta { Text = "", Location = new Point(26, y + 10), Size = new Size(10, 10) });
        }
        void DesenharRAM(Panel pai, int x, int y, int pentes, int w = 280, int h = 88)
        {
            var c = new PainelPeca("ram", pentes) { Location = new Point(x, y), Size = new Size(w, h) };
            pai.Controls.Add(c);
        }
        // Card de peca do Painel / Meu PC com o desenho detalhado
        void CardPeca(Panel pai, string titulo, string detalhe, string tipo, int x, int y)
        {
            var c = CardBase(pai, x, y, 304, 108);
            c.Controls.Add(new PainelPeca(tipo, hw.Pentes) { Location = new Point(14, 24), Size = new Size(92, 68) });
            c.Controls.Add(new Etiqueta { Text = titulo, ForeColor = Cores.Accent, Font = new Font("Segoe UI", 8.5f, FontStyle.Bold), Location = new Point(118, 16), AutoSize = true });
            c.Controls.Add(new Etiqueta { Text = detalhe, Font = new Font("Segoe UI", 9.5f), Location = new Point(118, 40), Size = new Size(178, 66) });
        }

        // ---------- Painel (bento grid) ----------
        void MontarPainel()
        {
            var p = NovoPainel("Painel", "Saúde do PC, memória e peças detectadas automaticamente. Só duas ações aqui: Boost e Liberar memória.");

            // Card grande: saude do PC + historico de RAM
            var cardSaude = CardBase(p, 26, 100, 468, 216);
            cardSaude.Controls.Add(new Etiqueta { Text = "SAÚDE DO PC", ForeColor = Cores.Accent, Font = new Font("Segoe UI", 9, FontStyle.Bold), Location = new Point(18, 12), AutoSize = true });
            medidor.Location = new Point(8, 36);
            medidor.Size = new Size(164, 164);
            medidor.BackColor = Color.Transparent;
            medidor.Paint += (s, e) =>
            {
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                var ret = new Rectangle(14, 14, 136, 136);
                using (var pen = new Pen(Cores.Card2, 15)) g.DrawArc(pen, ret, 135, 270);
                using (var grad = new LinearGradientBrush(ret, Cores.Accent, Cores.Roxo, LinearGradientMode.ForwardDiagonal))
                using (var pen = new Pen(grad, 15) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                {
                    float angulo = 270f * scoreExibido / 100f;
                    if (angulo > 0) g.DrawArc(pen, ret, 135, angulo);
                }
                string texto = Math.Round(scoreExibido) + "%";
                using (var f = new Font("Segoe UI", 30, FontStyle.Bold))
                {
                    var tam = g.MeasureString(texto, f);
                    g.DrawString(texto, f, Brushes.White, (164 - tam.Width) / 2, 52);
                }
                using (var f = new Font("Segoe UI", 8.5f))
                using (var b = new SolidBrush(Cores.Muted))
                {
                    string sub = "saúde do PC";
                    var tam = g.MeasureString(sub, f);
                    g.DrawString(sub, f, b, (164 - tam.Width) / 2, 100);
                }
            };
            cardSaude.Controls.Add(medidor);
            cardSaude.Controls.Add(new Etiqueta { Text = "RAM nos últimos minutos", ForeColor = Cores.Muted, Font = new Font("Segoe UI", 9, FontStyle.Bold), Location = new Point(188, 44), AutoSize = true });
            graficoRam = new GraficoLinha { Location = new Point(188, 68), Size = new Size(262, 92) };
            cardSaude.Controls.Add(graficoRam);
            cardSaude.Controls.Add(new Etiqueta { Text = "CPU agora", ForeColor = Cores.Muted, Font = new Font("Segoe UI", 9, FontStyle.Bold), Location = new Point(188, 168), AutoSize = true });
            cpuPctLabel = new Etiqueta { Text = "0%", ForeColor = Cores.Roxo, Font = new Font("Segoe UI", 16, FontStyle.Bold), Location = new Point(262, 160), Size = new Size(80, 30) };
            cardSaude.Controls.Add(cpuPctLabel);
            graficoCpu = new GraficoBarras { Location = new Point(346, 162), Size = new Size(104, 36) };
            cardSaude.Controls.Add(graficoCpu);

            // Card de RAM: numero gigante + desenho + barra
            var cardRam = CardBase(p, 514, 100, 460, 216);
            cardRam.Controls.Add(new Etiqueta { Text = "MEMÓRIA RAM", ForeColor = Cores.Accent, Font = new Font("Segoe UI", 9, FontStyle.Bold), Location = new Point(18, 12), AutoSize = true });
            ramPctGrande.Location = new Point(16, 34);
            ramPctGrande.Size = new Size(190, 72);
            ramPctGrande.Font = new Font("Segoe UI", 44, FontStyle.Bold);
            ramPctGrande.ForeColor = Cores.Texto;
            cardRam.Controls.Add(ramPctGrande);
            ramPainel.Location = new Point(210, 48);
            ramPainel.Size = new Size(236, 62);
            ramPainel.Font = new Font("Segoe UI", 10.5f);
            ramPainel.ForeColor = Cores.Muted;
            cardRam.Controls.Add(ramPainel);
            DesenharRAM(cardRam, 18, 110, hw.Pentes, 424, 64);
            barraRam.Location = new Point(18, 182);
            barraRam.Size = new Size(424, 16);
            barraRam.BackColor = Color.Transparent;
            barraRam.Paint += (s2, e2) =>
            {
                var g = e2.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                Desenho.Preencher(g, new RectangleF(0, 0, barraRam.Width, 16), 8, Cores.Card2);
                float w = barraRam.Width * Math.Min(100, ramPctExibido) / 100f;
                if (w > 8)
                {
                    Color cor = ramPctExibido >= 85 ? Cores.Vermelho : ramPctExibido >= 65 ? Cores.Amarelo : Cores.Accent;
                    using (var grad = new LinearGradientBrush(new RectangleF(0, 0, w, 16), cor, Cores.Roxo, LinearGradientMode.Horizontal))
                        Desenho.Preencher(g, new RectangleF(0, 0, w, 16), 8, grad);
                }
                using (var pen = new Pen(Cores.Borda))
                    Desenho.Contorno(g, new RectangleF(0.5f, 0.5f, barraRam.Width - 1, 15), 8, pen);
            };
            cardRam.Controls.Add(barraRam);

            // Linha bento: disco (anel) + GPU + CPU
            var cardDisco = CardBase(p, 26, 336, 304, 158);
            cardDisco.Controls.Add(new Etiqueta { Text = "ARMAZENAMENTO", ForeColor = Cores.Accent, Font = new Font("Segoe UI", 8.5f, FontStyle.Bold), Location = new Point(16, 10), AutoSize = true });
            anelDisco = new Anel {
                Location = new Point(8, 30), Size = new Size(120, 120), Rotulo = "livre",
                Pct = hw.TotalGB > 0 ? (float)(hw.LivreGB / hw.TotalGB * 100) : 0
            };
            cardDisco.Controls.Add(anelDisco);
            cardDisco.Controls.Add(new Etiqueta {
                Text = hw.Disco + "\n" + hw.LivreGB + " GB livres\nde " + hw.TotalGB + " GB",
                Font = new Font("Segoe UI", 10), Location = new Point(134, 48), Size = new Size(162, 80)
            });
            CardPeca(p, "PLACA DE VÍDEO", hw.GPU + "\n" + hw.VramGB + " GB de VRAM","gpu", 350, 336);
            // estica os cards de peca desta linha para a altura bento
            p.Controls[p.Controls.Count - 1].Height = 158;
            CardPeca(p, "PROCESSADOR", hw.CPU + "\n" + hw.Nucleos + " núcleos / " + hw.Threads + " threads","chip", 674, 336);
            p.Controls[p.Controls.Count - 1].Height = 158;

            // Linha bento: placa-mae + monitor + acoes
            CardPeca(p, "PLACA-MÃE", hw.Mobo,"placamae", 26, 514);
            p.Controls[p.Controls.Count - 1].Height = 132;
            CardPeca(p, "MONITOR", hw.Monitor + "\n" + hw.Resolucao + " @ " + hw.Hz + " Hz","monitor", 350, 514);
            p.Controls[p.Controls.Count - 1].Height = 132;

            var cardAcoes = CardBase(p, 674, 514, 304, 132);
            var btnMem = new BotaoRedondo {
                Text = "Liberar memória", Location = new Point(18, 16), Size = new Size(268, 44), Raio = 18,
                BackColor = Cores.Card2, ForeColor = Cores.Texto, Font = new Font("Segoe UI", 12, FontStyle.Bold)
            };
            btnMem.FlatAppearance.BorderSize = 1;
            btnMem.FlatAppearance.BorderColor = Cores.Accent;
            btnMem.FlatAppearance.MouseOverBackColor = Cores.Card;
            btnMem.Click += async (s, e) =>
            {
                if (!btnMem.Enabled) return;
                btnMem.Enabled = false;
                try
                {
                    string r = await Task.Run(() => LiberarMemoria());
                    Log(r); AtualizarTelemetria();
                }
                finally { if (!btnMem.IsDisposed) btnMem.Enabled = true; }
            };
            cardAcoes.Controls.Add(btnMem);
            var boost = new BotaoRedondo {
                Text = "BOOST TOTAL", Location = new Point(18, 70), Size = new Size(268, 46), Raio = 18,
                BackColor = Cores.Roxo, ForeColor = Cores.Texto, Font = new Font("Segoe UI", 15, FontStyle.Bold)
            };
            boost.FlatAppearance.MouseOverBackColor = Cores.Accent;
            boost.Click += async (s, e) =>
            {
                if (!boost.Enabled) return;
                boost.Enabled = false;
                try { await BoostGuiado(); }
                finally { if (!boost.IsDisposed) boost.Enabled = true; }
            };
            cardAcoes.Controls.Add(boost);
            MontarAlertasPainel(p);
            MontarAvisoAtualizacaoPainel(p); // v11.4: escondido ate sair versao nova
        }
        void AtualizarTelemetria()
        {
            if (InvokeRequired) { BeginInvoke(new Action(AtualizarTelemetria)); return; }
            var r = RamUso();
            ramPctGrande.Text = r.pct + "%";
            ramPctGrande.ForeColor = r.pct >= 85 ? Cores.Vermelho : r.pct >= 65 ? Cores.Amarelo : Cores.Accent;
            ramPainel.Text = "da RAM em uso\n" + r.usado + " GB de " + r.total + " GB\n" + r.livre + " GB disponíveis";
            ramPctMemoria.Text = r.pct + "%";
            ramPctMemoria.ForeColor = ramPctGrande.ForeColor;
            ramMemoria.Text = "Em uso: " + r.usado + " GB   |   Disponível: " + r.livre +
                              " GB   |   Total: " + r.total + " GB\nPentes: " + hw.Pentes + " a " + hw.TextoMHz();
            double discoPct = hw.TotalGB > 0 ? hw.LivreGB / hw.TotalGB * 100 : 0;
            score = (int)(Math.Min(50, discoPct) + Math.Min(50, (100 - r.pct) / 2.0));
            if (saudeResumoLabel != null)
                saudeResumoLabel.Text = "Nota " + score + "/100 (disco livre + RAM livre). " +
                    (score >= 75 ? "Seu PC está saudável." : score >= 50 ? "Dá para melhorar — veja os alertas e o Check-up." : "Atenção: rode o Boost e veja o Check-up.");
            ramPct = r.pct;
            AmostrarHistorico(r.pct);
            // anima medidor e barra ate o valor novo
            timerAnim.Tick -= AnimarTelemetria;
            timerAnim.Tick += AnimarTelemetria;
            timerAnim.Start();
        }
        void AnimarTelemetria(object? s, EventArgs e)
        {
            scoreExibido += (score - scoreExibido) * 0.14f;
            ramPctExibido += (ramPct - ramPctExibido) * 0.14f;
            if (Math.Abs(score - scoreExibido) < 0.4f && Math.Abs(ramPct - ramPctExibido) < 0.4f)
            {
                scoreExibido = score; ramPctExibido = ramPct;
                timerAnim.Stop();
            }
            medidor.Invalidate();
            barraRam.Invalidate();
            barraRamMemoria?.Invalidate();
        }

        // ---------- Manutencao ----------
        void MontarManutencao()
        {
            var p = NovoPainel("Manutenção", "Revisão semanal recomendada 1x por semana: disco, arquivos do sistema e imagem do Windows. Não apaga seus aplicativos.");
            Grade(p, new List<(string, string, string, Func<Task>)>
            {
                ("FAZER REVISÃO SEMANAL","Ponto de restauração + temporários + TRIM + disco + DISM + SFC. Leva 10 a 30 min.","RECOMENDADO", async () => {
                    AbrirLogProgresso();
                    Etapa("=== REVISÃO SEMANAL: 6 etapas (restauração, temporários, TRIM, disco, DISM, SFC) ===");
                    var falhas = new List<string>();
                    if (!await RodarPS("Ponto de restauração","Enable-ComputerRestore -Drive 'C:\\'; Checkpoint-Computer -Description 'Revisão semanal' -RestorePointType MODIFY_SETTINGS; 'OK'")) falhas.Add("ponto de restauração");
                    // Temporarios pela limpeza segura (>24h, sem seguir juncoes), nunca Remove-Item recursivo.
                    long liberadoTemp = await Task.Run(() => Novo_LimparCat(new Novo_CatLimpeza {
                        Pastas = new[] { Path.GetTempPath() }, SomenteAntigos24h = true }));
                    Etapa("✔ Temporários antigos (>24h): " + Novo_FormatarBytes(liberadoTemp) + " liberados.");
                    if (!await RodarPS("TRIM","Optimize-Volume -DriveLetter C -ReTrim; 'OK'")) falhas.Add("TRIM");
                    if (!await RodarPS("Verificar disco","chkdsk C: /scan")) falhas.Add("disco (CHKDSK)");
                    if (!await RodarPS("Reparar imagem (DISM)","DISM /Online /Cleanup-Image /RestoreHealth")) falhas.Add("DISM");
                    if (!await RodarPS("Arquivos protegidos (SFC)","sfc /scannow")) falhas.Add("SFC");
                    if (falhas.Count == 0)
                        Etapa("✔ Revisão semanal concluída com sucesso. Próxima em 7 dias.");
                    else
                        Etapa("Revisão semanal terminou COM FALHAS em: " + string.Join(", ", falhas) +
                            ". Veja o passo a passo acima; nada disso foi dado como concluído.");
                    RegistrarHistorico("Manutenção",
                        falhas.Count == 0 ? "Revisão semanal concluída" : "Revisão semanal com falhas",
                        falhas.Count == 0 ? "Todas as etapas terminaram com sucesso."
                                          : "Falhou: " + string.Join(", ", falhas) + ".",
                        sucesso: falhas.Count == 0);
                }),
                ("Verificar disco (CHKDSK)","Verifica o sistema de arquivos do C: sem reiniciar.","OPCIONAL",
                    () => RodarPS("CHKDSK","chkdsk C: /scan")),
                ("Reparar imagem (DISM)","Conserta a cópia de reserva do Windows. Não apaga aplicativos nem arquivos.","RECOMENDADO",
                    () => RodarPS("DISM","DISM /Online /Cleanup-Image /RestoreHealth")),
                ("Arquivos protegidos (SFC)","Procura arquivos do Windows corrompidos e substitui por cópias corretas.","RECOMENDADO",
                    () => RodarPS("SFC","sfc /scannow")),
                ("Ponto de restauração","Cria um ponto para voltar atras se algo der errado.","RECOMENDADO",
                    () => RodarPS("Restauração","Enable-ComputerRestore -Drive 'C:\\'; Checkpoint-Computer -Description 'Impulso' -RestorePointType MODIFY_SETTINGS; 'Ponto criado.'")),
                ("Redefinir Windows Update","Corrige atualização que falha ou trava.","AVANÇADO",
                    () => RodarPS("Reset WU","try { Stop-Service wuauserv,bits,cryptsvc -Force -ErrorAction SilentlyContinue; Rename-Item C:\\Windows\\SoftwareDistribution SoftwareDistribution.old -ErrorAction SilentlyContinue } finally { Start-Service wuauserv,bits,cryptsvc -ErrorAction SilentlyContinue }; 'OK'")),
                ("Reparar Microsoft Store","Limpa o cache da Store quando ela não abre ou não baixa.","OPCIONAL",
                    () => RodarPS("Store","wsreset.exe; 'OK'")),
                ("Limpar cache DNS","Resolve site que não abre ou aponta para o endereço errado.","RECOMENDADO",
                    () => RodarPS("DNS","ipconfig /flushdns")),
                ("Renovar endereço IP","Pede um novo endereço ao roteador. A conexão cai por segundos.","OPCIONAL",
                    () => RodarPS("IP","ipconfig /release; ipconfig /renew")),
                ("Redefinir rede","Winsock e TCP/IP para o padrão. Corrige internet pós-vírus/VPN. Reinicie depois.","AVANÇADO",
                    () => RodarPS("Rede","netsh winsock reset; netsh int ip reset; 'Reinicie para concluir.'")),
                ("Reiniciar áudio","Resolve som sumido, chiado ou travamento de áudio.","OPCIONAL",
                    () => RodarPS("Áudio","Restart-Service Audiosrv -Force; 'OK'")),
                ("Reiniciar Bluetooth","Resolve aparelho Bluetooth que não conecta.","OPCIONAL",
                    () => RodarPS("Bluetooth","Restart-Service bthserv -Force -ErrorAction SilentlyContinue; 'OK'")),
                ("Destravar impressora","Limpa a fila de impressão e reinicia o spooler.","OPCIONAL",
                    () => RodarPS("Impressora","try { Stop-Service spooler -Force; Remove-Item C:\\Windows\\System32\\spool\\PRINTERS\\* -Force -ErrorAction SilentlyContinue } finally { Start-Service spooler -ErrorAction SilentlyContinue }; 'OK'")),
                ("Reiniciar Explorer","Reinicia barra de tarefas e pastas. Resolve menu Iniciar travado.","OPCIONAL",
                    () => RodarPS("Explorer","Stop-Process -Name explorer -Force; Start-Process explorer; 'OK'")),
                ("Reconstruir cache de ícones","Corrige ícones em branco ou errados.","OPCIONAL",
                    () => RodarPS("Ícones","ie4uinit.exe -show; Remove-Item $env:LOCALAPPDATA\\Microsoft\\Windows\\Explorer\\iconcache_*.db -Force -ErrorAction SilentlyContinue; 'OK'")),
                ("Atualizar programas","Atualiza tudo que foi instalado via winget, de uma vez.","RECOMENDADO",
                    () => RodarPS("Winget","winget upgrade --all --accept-source-agreements --accept-package-agreements")),
                ("Diagnóstico SSD + Steam","Mostra TRIM, saúde do disco e exclusões do Defender.","RECOMENDADO",
                    () => RodarPS("Diagnóstico","fsutil behavior query DisableDeleteNotify; Get-PhysicalDisk | Select-Object FriendlyName,MediaType,HealthStatus | Format-Table | Out-String; 'Exclusões Defender: ' + ((Get-MpPreference).ExclusionPath -join '; ')")),
                ("Teste de ping","Mede latência e perda de pacotes até um servidor público.","RECOMENDADO",
                    () => RodarPS("Ping","ping -n 10 1.1.1.1")),
            });
        }

        // ---------- Memoria ----------
        Panel? barraRamMemoria;
        // v11.3: Memoria redesenhada (cards arredondados, toggles com estado
        // claro, lista de processos limpa com barra neon, sem caixa cinza).
        void MontarMemoria()
        {
            var p = NovoPainel("Memória", "Uso real da RAM ao vivo, o que está ocupando e um clique para liberar.");

            // Card principal: pentes desenhados + numero grande + detalhes + barra
            var topo = CardBase(p, 26, 96, 944, 168);
            DesenharRAM(topo, 18, 18, hw.Pentes, 300, 96);
            ramPctMemoria.Location = new Point(342, 22);
            ramPctMemoria.Size = new Size(180, 64);
            ramPctMemoria.Font = new Font("Segoe UI", 36, FontStyle.Bold);
            ramPctMemoria.BackColor = Color.Transparent;
            topo.Controls.Add(ramPctMemoria);
            ramMemoria.Location = new Point(530, 30);
            ramMemoria.Size = new Size(396, 72);
            ramMemoria.Font = new Font("Segoe UI", 11.5f);
            ramMemoria.ForeColor = Cores.Muted;
            ramMemoria.BackColor = Color.Transparent;
            topo.Controls.Add(ramMemoria);
            barraRamMemoria = new Panel { Location = new Point(18, 128), Size = new Size(908, 16), BackColor = Color.Transparent };
            barraRamMemoria.Paint += (s2, e2) =>
            {
                var g = e2.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                int largura = Math.Max(20, barraRamMemoria.Width);
                Desenho.Preencher(g, new RectangleF(0, 0, largura, 16), 8, Cores.Card2);
                float w = largura * Math.Min(100, ramPctExibido) / 100f;
                if (w > 8)
                {
                    Color cor = ramPctExibido >= 85 ? Cores.Vermelho : ramPctExibido >= 65 ? Cores.Amarelo : Cores.Accent;
                    using (var grad = new LinearGradientBrush(new RectangleF(0, 0, w, 16), cor, Cores.Roxo, LinearGradientMode.Horizontal))
                        Desenho.Preencher(g, new RectangleF(0, 0, w, 16), 8, grad);
                }
                using (var pen = new Pen(Cores.Borda))
                    Desenho.Contorno(g, new RectangleF(0.5f, 0.5f, largura - 1, 15), 8, pen);
            };
            topo.Controls.Add(barraRamMemoria);

            // Acoes: liberar agora + dois automaticos com interruptor e estado
            var btnLib = new BotaoRedondo {
                Text = "Liberar memória agora", Location = new Point(26, 282), Size = new Size(304, 64), Raio = 18,
                BackColor = Cores.Roxo, ForeColor = Cores.Texto, Font = new Font("Segoe UI", 12.5f, FontStyle.Bold)
            };
            btnLib.FlatAppearance.MouseOverBackColor = Cores.Accent;
            btnLib.Click += async (s, e) =>
            {
                if (!btnLib.Enabled) return;
                btnLib.Enabled = false;
                btnLib.Text = "Liberando...";
                IniciarOperacao("Liberar memória", cancelavel: false);
                Etapa("▶ Liberando memória (esvaziando a memória de trabalho dos programas pesados)...");
                try
                {
                    string r = await Task.Run(() => LiberarMemoria());
                    Etapa("✔ " + r);
                    EncerrarOperacao("Memória liberada.");
                    AtualizarTelemetria(); AtualizarProcessos();
                }
                finally { if (!btnLib.IsDisposed) { btnLib.Text = "Liberar memória agora"; btnLib.Enabled = true; } }
            };
            p.Controls.Add(btnLib);

            void CardAutomatico(CaixaMarcacao chk, string titulo, string desc, int x)
            {
                var card = CardBase(p, x, 282, 304, 64);
                Novo_Label(card, titulo, 16, 9, 200, 24, Cores.Texto, 10.5f, true);
                Novo_Label(card, desc, 16, 33, 200, 22, Cores.Muted, 8.5f);
                var estado = Novo_Label(card, "DESLIGADO", 216, 8, 76, 18, Cores.Muted, 8f, true);
                estado.TextAlign = ContentAlignment.MiddleRight;
                var toggle = new Toggle { Location = new Point(236, 28) };
                toggle.Definir(chk.Checked);
                toggle.Mudou += ligado =>
                {
                    chk.Checked = ligado; // estado real fica no CheckBox (Vigiar le ele)
                    estado.Text = ligado ? "LIGADO" : "DESLIGADO";
                    estado.ForeColor = ligado ? Cores.Verde : Cores.Muted;
                    Log(titulo + ": " + (ligado ? "ligado" : "desligado"));
                };
                card.Controls.Add(toggle);
                chk.Visible = false;
                p.Controls.Add(chk);
            }
            CardAutomatico(chkAuto, "Liberar sozinho", "quando passar de 85% (a cada 5 min)", 346);
            CardAutomatico(chkJogo, "Antes do jogo", "libera ao detectar jogo conhecido", 666);

            // Lista de processos
            Novo_Label(p, "O que está usando a RAM", 26, 364, 500, 26, Cores.Texto, 13f, true);
            Novo_Label(p, "Maiores consumidores agora. Processos do sistema são protegidos; Fechar encerra o programa (trabalho não salvo pode ser perdido).",
                26, 390, 760, 22, Cores.Muted, 9f);
            var btnAtualizar = new BotaoRedondo {
                Text = "Atualizar lista", Location = new Point(806, 362), Size = new Size(164, 40), Raio = 16,
                BackColor = Cores.Card2, ForeColor = Cores.Accent, Font = new Font("Segoe UI", 10, FontStyle.Bold)
            };
            btnAtualizar.FlatAppearance.MouseOverBackColor = Cores.Card;
            btnAtualizar.Click += (s, e) => { AtualizarProcessos(); AtualizarTelemetria(); };
            p.Controls.Add(btnAtualizar);
            listaProc.Location = new Point(26, 420);
            listaProc.Size = new Size(944, 330);
            listaProc.AutoScroll = true;
            listaProc.BackColor = Cores.BG;
            p.Controls.Add(listaProc);
            p.Controls.Add(new Etiqueta { Text = "", Location = new Point(26, 762), Size = new Size(10, 10), BackColor = Cores.BG });
        }
        void AtualizarProcessos()
        {
            if (InvokeRequired) { BeginInvoke(new Action(AtualizarProcessos)); return; }
            Novo_LimparContainer(listaProc);
            var procs = Process.GetProcesses()
                .GroupBy(pr => pr.ProcessName)
                .Select(g => new {
                    Nome = g.Key,
                    MB = Math.Round(g.Sum(pr => { try { return pr.WorkingSet64; } catch { return 0L; } }) / 1048576.0, 1),
                    Qtd = g.Count()
                })
                .OrderByDescending(x => x.MB)
                .Take(12).ToList();
            double maior = procs.Count > 0 ? Math.Max(1, procs[0].MB) : 1;
            int y = 0;
            foreach (var proc in procs)
            {
                string nome = proc.Nome;
                bool protegido = ProcessosProtegidos.Contains(nome);
                var linha = new PainelRedondo {
                    Location = new Point(0, y), Size = new Size(926, 54), Raio = 18,
                    NeonTopo = false, Sombra = false
                };
                Novo_Label(linha, nome, 18, 7, 520, 24, Cores.Texto, 11f, true);
                Novo_Label(linha, proc.Qtd + (proc.Qtd == 1 ? " processo" : " processos") +
                    (protegido ? "  •  sistema (protegido)" : ""),
                    18, 31, 520, 18, Cores.Muted, 8.5f);
                var lblMb = Novo_Label(linha, proc.MB.ToString("0") + " MB", 560, 7, 150, 24,
                    protegido ? Cores.Muted : Cores.Accent, 12f, true);
                lblMb.TextAlign = ContentAlignment.MiddleRight;
                // barra neon proporcional ao maior consumidor
                float fracao = (float)Math.Min(1, proc.MB / maior);
                var barra = new Panel { Location = new Point(560, 36), Size = new Size(150, 8), BackColor = Color.Transparent };
                barra.Paint += (s2, e2) =>
                {
                    var g = e2.Graphics;
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    Desenho.Preencher(g, new RectangleF(0, 0, barra.Width, 8), 4, Cores.Card2);
                    float w = barra.Width * fracao;
                    if (w > 6)
                        using (var grad = new LinearGradientBrush(new RectangleF(0, 0, w, 8),
                            protegido ? Cores.Muted : Cores.Accent, Cores.Roxo, LinearGradientMode.Horizontal))
                            Desenho.Preencher(g, new RectangleF(0, 0, w, 8), 4, grad);
                };
                linha.Controls.Add(barra);
                var b = new BotaoRedondo {
                    Text = protegido ? "Protegido" : "Fechar",
                    Location = new Point(730, 9), Size = new Size(118, 36), Raio = 16,
                    BackColor = protegido ? Cores.Card2 : Color.FromArgb(140, 40, 50),
                    ForeColor = protegido ? Cores.Muted : Cores.Texto,
                    Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                    Enabled = !protegido
                };
                b.FlatAppearance.MouseOverBackColor = Cores.Vermelho;
                if (!protegido) b.Click += async (s, e) =>
                {
                    var r = MessageBox.Show("Fechar " + nome + "? Trabalho não salvo pode ser perdido.",
                        "Confirmar", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
                    if (r != DialogResult.Yes) return;
                    b.Enabled = false;
                    Etapa("Fechando " + nome + "...");
                    int fechados = 0, falhas = 0;
                    foreach (var pr in Process.GetProcessesByName(nome))
                    {
                        try { pr.Kill(); fechados++; } catch { falhas++; }
                        finally { try { pr.Dispose(); } catch { } }
                    }
                    Etapa(falhas == 0
                        ? "✔ " + nome + " fechado (" + fechados + " processo(s))."
                        : nome + ": " + fechados + " fechado(s), " + falhas + " não foi possível fechar.");
                    await Task.Delay(500);
                    AtualizarProcessos();
                    AtualizarTelemetria();
                };
                linha.Controls.Add(b);
                listaProc.Controls.Add(linha);
                y += 62;
            }
            if (procs.Count == 0)
                Novo_Label(listaProc, "Nenhum processo listado agora.", 10, 10, 700, 26, Cores.Muted, 10.5f);
            EscalarConteudo();
            EscurecerRolagens(listaProc);
        }
        bool vigiarRodando = false;
        DateTime ultimaLiberacaoAutomatica = DateTime.MinValue;
        async void Vigiar()
        {
            if (vigiarRodando) return; // sem reentrancia (timer de 5s)
            vigiarRodando = true;
            try
            {
            AtualizarTelemetria();
            var r = RamUso();
            // Cooldown de 5 min: liberar memoria toda hora causa engasgo.
            if (chkAuto.Checked && r.pct >= 85 &&
                DateTime.Now - ultimaLiberacaoAutomatica >= TimeSpan.FromMinutes(5))
            {
                ultimaLiberacaoAutomatica = DateTime.Now;
                Log("RAM em " + r.pct + "% - liberando automaticamente (próxima automática só daqui a 5 min)...");
                Log(await Task.Run(() => LiberarMemoria()));
            }
            if (chkJogo.Checked)
            {
                string[] jogos = { "bf6", "ARC Raiders", "cs2", "VALORANT-Win64-Shipping",
                    "FortniteClient-Win64-Shipping", "GTA5", "RDR2", "eldenring", "witcher3" };
                var aberto = Process.GetProcesses().FirstOrDefault(pr => jogos.Contains(pr.ProcessName));
                if (aberto != null && ultimoJogo != aberto.ProcessName)
                {
                    ultimoJogo = aberto.ProcessName;
                    Log("Jogo detectado: " + aberto.ProcessName + ". Liberando memória...");
                    Log(await Task.Run(() => LiberarMemoria()));
                }
                if (aberto == null) ultimoJogo = "";
            }
            }
            catch (Exception ex) { LogArquivo.Registrar("Vigiar", ex); }
            finally { vigiarRodando = false; }
        }

        // ---------- Meu PC ----------
        void MontarMeuPC()
        {
            var p = NovoPainel("Meu PC", "Tudo sobre o hardware deste computador, lido direto do Windows.");
            var detalhes = new List<(string, string, string)>
            {
                ("PROCESSADOR", hw.CPU + "\n" + hw.Nucleos + " núcleos / " + hw.Threads + " threads", "chip"),
                ("PLACA DE VÍDEO", hw.GPU + "\n" + hw.VramGB + " GB VRAM", "gpu"),
                ("MEMÓRIA", hw.RamGB + " GB em " + hw.Pentes + " pente(s)\na " + hw.TextoMHz(), "ram"),
                ("PLACA-MÃE", hw.Mobo, "placamae"),
                ("ARMAZENAMENTO", hw.Disco + "\n" + hw.LivreGB + " / " + hw.TotalGB + " GB livres", "disco"),
                ("MONITOR", hw.Monitor + "\n" + hw.Resolucao + " @ " + hw.Hz + " Hz", "monitor"),
            };
            for (int i = 0; i < detalhes.Count; i++)
            {
                var pos = Pos(i);
                CardPeca(p, detalhes[i].Item1, detalhes[i].Item2, detalhes[i].Item3, pos.x, pos.y);
            }
            CardAcao(p, "Telemetria ao vivo", "Uso de CPU, RAM e GPU (se houver nvidia-smi) neste instante.", "RECOMENDADO", 26, 342,
                () => RodarPS("Telemetria", "$cpu=(Get-Counter '\\Processor(_Total)\\% Processor Time').CounterSamples.CookedValue; 'CPU: ' + [math]::Round($cpu) + '%'; if(Get-Command nvidia-smi -ErrorAction SilentlyContinue){ nvidia-smi --query-gpu=utilization.gpu,temperature.gpu,clocks.sm --format=csv,noheader } else { 'GPU: sem nvidia-smi neste PC.' }"));
            CardAcao(p, "Check-up de segurança", "Secure Boot, TPM e driver de vídeo.", "RECOMENDADO", 346, 342,
                () => RodarPS("Check-up", "'Secure Boot: ' + (Confirm-SecureBootUEFI -ErrorAction SilentlyContinue); Get-Tpm | Select-Object TpmPresent,TpmReady | Format-List | Out-String"));
            CardAcao(p, "Exportar relatório", "Salva os detalhes completos do hardware em Documentos para compartilhar.", "OPCIONAL", 666, 342,
                () => ExportarRelatorioDetalhadoAsync());
            // v12: card do relatório PDF do cliente entra em 524 (MontarEtapa2V12)
            // v11.4: abas com CPU/RAM/discos/placa-mãe/BIOS/vídeo/Windows
            MontarMeuPCDetalhado(p, 744);
        }

        // ---------- Ajustes (Debloat / Windows / Mouse / Teclado) ----------
        static RegistryKey? Raiz(string chave, out string sub)
        {
            sub = "";
            if (chave.StartsWith(@"HKCU\")) { sub = chave.Substring(5); return Registry.CurrentUser; }
            if (chave.StartsWith(@"HKLM\")) { sub = chave.Substring(5); return Registry.LocalMachine; }
            if (chave.StartsWith(@"HKU\")) { sub = chave.Substring(4); return Registry.Users; }
            return null;
        }
        bool AjusteLigado(Ajuste a)
        {
            if (a.Chave == null || a.ValorNome == null) return false;
            try
            {
                var raiz = Raiz(a.Chave, out string sub);
                if (raiz == null) return false;
                using (var k = raiz.OpenSubKey(sub))
                {
                    if (k == null) return false;
                    object? v = k.GetValue(a.ValorNome);
                    if (v == null) return false;
                    return v.ToString() == (a.Ligado?.ToString() ?? "");
                }
            }
            catch { return false; }
        }
        // Le o valor atual do registro: (existia, valor serializado, tipo).
        // Serializacao: numero como texto, string como ela e, binario em base64,
        // multi-string separado por quebra de linha.
        static (bool existia, string? valor, string? tipo) LerValorAnterior(Ajuste a)
        {
            if (a.Chave == null || a.ValorNome == null) return (false, null, null);
            var raiz = Raiz(a.Chave, out string sub);
            if (raiz == null) return (false, null, null);
            using (var k = raiz.OpenSubKey(sub))
            {
                if (k == null) return (false, null, null);
                object? v = k.GetValue(a.ValorNome, null, RegistryValueOptions.DoNotExpandEnvironmentNames);
                if (v == null) return (false, null, null);
                var kind = k.GetValueKind(a.ValorNome);
                string serializado;
                if (v is byte[] bytes) serializado = Convert.ToBase64String(bytes);
                else if (v is string[] linhas) serializado = string.Join("\n", linhas);
                else serializado = v.ToString() ?? "";
                return (true, serializado, kind.ToString());
            }
        }
        // Grava um valor serializado (ou apaga, se nao existia / valor nulo).
        static void GravarValorRegistro(Ajuste a, bool existia, string? valorSerializado, string? tipo)
        {
            if (a.Chave == null || a.ValorNome == null) return;
            var raiz = Raiz(a.Chave, out string sub);
            if (raiz == null) throw new InvalidOperationException("Chave de registro desconhecida: " + a.Chave);
            using (var k = raiz.CreateSubKey(sub))
            {
                if (!existia || valorSerializado == null)
                {
                    k.DeleteValue(a.ValorNome, false);
                    return;
                }
                RegistryValueKind kind;
                if (!Enum.TryParse(tipo ?? "", out kind))
                    kind = a.Tipo == "String" ? RegistryValueKind.String : RegistryValueKind.DWord;
                object valor;
                switch (kind)
                {
                    case RegistryValueKind.QWord:
                        valor = long.Parse(valorSerializado); break;
                    case RegistryValueKind.String:
                    case RegistryValueKind.ExpandString:
                        valor = valorSerializado; break;
                    case RegistryValueKind.MultiString:
                        valor = valorSerializado.Split('\n'); break;
                    case RegistryValueKind.Binary:
                        valor = Convert.FromBase64String(valorSerializado); break;
                    default:
                        kind = RegistryValueKind.DWord;
                        valor = unchecked((int)long.Parse(valorSerializado)); break;
                }
                k.SetValue(a.ValorNome, valor, kind);
            }
        }
        // Valor salvo na ultima vez que o ajuste foi ligado com sucesso (p/ desfazer
        // de verdade). Null = historico antigo/sem registro: usa o padrao do catalogo.
        static (bool existia, string? valor, string? tipo)? ValorAnteriorSalvo(Ajuste a)
        {
            foreach (var e in Historico.Listar()) // mais recente primeiro
            {
                if (e.AjusteNome != a.Nome || e.Ligado != true || e.Sucesso == false) continue;
                if (!e.ValorAnteriorExistia.HasValue) return null;
                // Se o "anterior" era o proprio valor ligado, restaurar nao desfaz nada.
                if (e.ValorAnteriorExistia.Value && a.Ligado != null &&
                    e.ValorAnterior == a.Ligado.ToString()) return null;
                return (e.ValorAnteriorExistia.Value, e.ValorAnterior, e.TipoValorAnterior);
            }
            return null;
        }

        // Aplica/desfaz um ajuste e so registra no historico DEPOIS do resultado
        // (sucesso ou falha real). Devolve true se deu certo.
        async Task<bool> AplicarAjuste(Ajuste a, bool ligar)
        {
            var anterior = (existia: false, valor: (string?)null, tipo: (string?)null);
            bool temRegistro = a.Chave != null && a.ValorNome != null;
            try
            {
                if (temRegistro) anterior = LerValorAnterior(a);

                if (temRegistro)
                {
                    if (ligar)
                    {
                        GravarValorRegistro(a, a.Ligado != null, a.Ligado?.ToString(),
                            a.Tipo == "String" ? "String" : "DWord");
                    }
                    else
                    {
                        var salvo = ValorAnteriorSalvo(a);
                        if (salvo.HasValue)
                            GravarValorRegistro(a, salvo.Value.existia, salvo.Value.valor, salvo.Value.tipo);
                        else
                            GravarValorRegistro(a, a.Desligado != null, a.Desligado?.ToString(),
                                a.Tipo == "String" ? "String" : "DWord");
                    }
                    // Confere se gravou mesmo (sem afirmar sucesso no escuro).
                    var conferido = LerValorAnterior(a);
                    var salvoConf = ligar ? null : ValorAnteriorSalvo(a);
                    bool esperadoExiste = ligar ? a.Ligado != null
                        : (salvoConf?.existia ?? a.Desligado != null);
                    string? esperadoValor = ligar ? a.Ligado?.ToString()
                        : (salvoConf.HasValue ? salvoConf.Value.valor : a.Desligado?.ToString());
                    if (conferido.existia != esperadoExiste ||
                        (esperadoExiste && esperadoValor != null && conferido.valor != esperadoValor))
                        throw new InvalidOperationException(
                            "o Windows não confirmou a gravação no registro");
                }

                string? cmd = ligar ? a.ComandoLigar : a.ComandoDesligar;
                if (cmd != null && !await RodarPS(a.Nome, cmd))
                {
                    // Comando falhou: tenta voltar o registro ao que era antes.
                    if (temRegistro)
                    {
                        try { GravarValorRegistro(a, anterior.existia, anterior.valor, anterior.tipo); }
                        catch { }
                    }
                    throw new InvalidOperationException("o comando do ajuste falhou (veja o log)");
                }

                if (cmd == null)
                    Log(a.Nome + ": " + (ligar ? "aplicado" : "desfeito") + " com sucesso.");
                RegistrarHistorico("Ajuste", a.Nome + (ligar ? " aplicado" : " desfeito"),
                    a.Categoria + (a.Grupo != "" ? " / " + a.Grupo : "") + " - selo " + a.Selo +
                    (temRegistro
                        ? (anterior.existia
                            ? ". Valor anterior: " + anterior.valor + " (" + anterior.tipo + ")"
                            : ". Valor anterior: não existia")
                        : ""),
                    a.Nome, ligar, sucesso: true,
                    valorAnteriorExistia: temRegistro ? anterior.existia : (bool?)null,
                    valorAnterior: anterior.valor, tipoValorAnterior: anterior.tipo);
                return true;
            }
            catch (Exception ex)
            {
                Log("ERRO em " + a.Nome + ": " + ex.Message + " (nada foi dado como aplicado)");
                LogArquivo.Registrar("AplicarAjuste " + a.Nome, ex);
                RegistrarHistorico("Ajuste",
                    a.Nome + (ligar ? " FALHOU ao aplicar" : " FALHOU ao desfazer"),
                    a.Categoria + " - " + ex.Message,
                    a.Nome, ligar, sucesso: false,
                    valorAnteriorExistia: temRegistro ? anterior.existia : (bool?)null,
                    valorAnterior: anterior.valor, tipoValorAnterior: anterior.tipo);
                return false;
            }
        }
        void MontarAjustes(string categoria, string descricao)
        {
            var p = NovoPainel(categoria, descricao);
            var itens = Catalogo.Todos.Where(a => a.Categoria == categoria).ToList();
            // ordem dos grupos por tela (grupos novos do catalogo entram no fim)
            var ordem = (categoria == "Debloat"
                ? new[] { "Telemetria", "IA", "Apps e sugestões", "Privacidade", "Sistema" }
                : categoria == "Windows"
                ? new[] { "Desempenho", "Jogos", "Rede", "Privacidade", "Aparência", "IA", "Geral", "Sistema" }
                : new[] { categoria }).ToList();
            foreach (var g in itens.Select(a => a.Grupo).Distinct())
                if (!ordem.Contains(g)) ordem.Add(g);

            // --- pilulas de categoria no topo (Tudo + grupos) ---
            var contadoresGrupo = new Dictionary<string, Func<string>>();
            var catsPilulas = new List<(string, string, Func<string>)>
            {
                ("Tudo", "lista", () => itens.Count.ToString())
            };
            foreach (var grupo in ordem)
            {
                var doGrupoPilula = itens.Where(a => a.Grupo == grupo).ToList();
                if (doGrupoPilula.Count == 0) continue;
                string g = grupo;
                catsPilulas.Add((g, doGrupoPilula[0].Icone,
                    () => contadoresGrupo.TryGetValue(g, out var f) ? f() : doGrupoPilula.Count.ToString()));
            }
            var barraCats = new BarraCategorias(catsPilulas, 944) { Location = new Point(26, 94) };
            p.Controls.Add(barraCats);
            int yBusca = 94 + barraCats.Height + 14;

            // --- barra de busca + filtro ---
            var caixaBusca = new PainelRedondo {
                Location = new Point(26, yBusca), Size = new Size(560, 46), Raio = 18, NeonTopo = false
            };
            p.Controls.Add(caixaBusca);
            caixaBusca.Controls.Add(new Icone("olho", Cores.Muted, 22) { Location = new Point(10, 8) });
            var busca = new TextBox {
                Location = new Point(42, 9), Size = new Size(500, 26), BorderStyle = BorderStyle.None,
                BackColor = Color.FromArgb(25, 29, 54), ForeColor = Cores.Texto,
                Font = new Font("Segoe UI", 11), PlaceholderText = "Buscar ajuste pelo nome ou descrição..."
            };
            caixaBusca.Controls.Add(busca);
            var chkRec = new CaixaMarcacao {
                Text = "Só recomendados", Location = new Point(606, yBusca + 6), Size = new Size(190, 30),
                ForeColor = Cores.Texto, Font = new Font("Segoe UI", 10.5f, FontStyle.Bold),
                BackColor = Cores.BG
            };
            p.Controls.Add(chkRec);
            var lblNada = new Etiqueta {
                Text = "Nenhum ajuste encontrado para essa busca.", ForeColor = Cores.Muted,
                Font = new Font("Segoe UI", 11), Location = new Point(26, yBusca + 66), AutoSize = true, Visible = false
            };
            p.Controls.Add(lblNada);
            var fim = new Etiqueta { Text = "", Location = new Point(26, 200), Size = new Size(10, 10) };
            p.Controls.Add(fim);

            // referencias para o filtro reposicionar/esconder
            var grupos = new List<(Panel cab, List<(Panel card, Ajuste item)> cards)>();
            foreach (var grupo in ordem)
            {
                var doGrupo = itens.Where(a => a.Grupo == grupo).ToList();
                if (doGrupo.Count == 0) continue;
                string iconeGrupo = doGrupo[0].Icone;
                var cab = new FaixaCategoria {
                    Location = new Point(26, 0), Size = new Size(944, 52),
                    Titulo = grupo.ToUpper(), IconeTipo = iconeGrupo
                };
                p.Controls.Add(cab);
                var toggles = new List<(Ajuste, Toggle)>();
                Action atualizarContagem = () =>
                {
                    int ativos = toggles.Count(t => t.Item2.Ligado);
                    cab.Direita = ativos + " / " + doGrupo.Count + " ativos";
                    barraCats.Atualizar();
                };
                contadoresGrupo[grupo] = () =>
                    toggles.Count(t => t.Item2.Ligado) + "/" + doGrupo.Count;
                var cards = new List<(Panel, Ajuste)>();
                foreach (var a in doGrupo)
                {
                    int altura = 98 + (a.Motivo != "" ? 28 : 0) + (a.Aviso != "" ? 32 : 0);
                    var c = CardBase(p, 26, 0, 944, altura);
                    c.Controls.Add(new Icone(a.Icone, Cores.CorIcone(a.Icone), 40) { Location = new Point(20, 20) });
                    c.Controls.Add(new Etiqueta { Text = a.Nome, Font = new Font("Segoe UI", 11.5f, FontStyle.Bold), Location = new Point(76, 16), Size = new Size(668, 26) });
                    c.Controls.Add(new Etiqueta { Text = a.Desc, ForeColor = Cores.Muted, Font = new Font("Segoe UI", 9), Location = new Point(76, 46), Size = new Size(668, 40) });
                    int yy = 90;
                    if (a.Motivo != "")
                    {
                        c.Controls.Add(new Etiqueta {
                            Text = a.Selo + " - " + a.Motivo, ForeColor = Cores.CorSelo(a.Selo),
                            Font = new Font("Segoe UI", 8.5f, FontStyle.Bold), Location = new Point(76, yy), Size = new Size(668, 22)
                        });
                        yy += 32;
                    }
                    if (a.Aviso != "")
                    {
                        c.Controls.Add(new Icone("alerta", Cores.Amarelo, 18) { Location = new Point(76, yy) });
                        c.Controls.Add(new Etiqueta {
                            Text = a.Aviso, ForeColor = Cores.Amarelo, Font = new Font("Segoe UI", 8.5f),
                            Location = new Point(100, yy - 1), Size = new Size(644, 28)
                        });
                        yy += 28;
                    }
                    var tgl = new Toggle { Location = new Point(862, 32) };
                    tgl.Definir(AjusteLigado(a));
                    var ajuste = a;
                    var tglLocal = tgl;
                    tgl.Mudou += async v =>
                    {
                        if (v && (ajuste.Selo == "AVANÇADO" || ajuste.Selo == "NÃO RECOMENDO"))
                        {
                            var resp = MessageBox.Show(
                                "Este ajuste é marcado como " + ajuste.Selo + ".\n\n" +
                                ajuste.Nome + "\n" + ajuste.Desc +
                                (ajuste.Aviso != "" ? "\n\nAviso: " + ajuste.Aviso : "") +
                                "\n\nLigar mesmo assim? Dá para desfazer depois no mesmo interruptor.",
                                "Confirmar ajuste " + ajuste.Selo,
                                MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
                            if (resp != DialogResult.Yes)
                            {
                                tglLocal.Definir(false, true);
                                atualizarContagem();
                                return;
                            }
                        }
                        tglLocal.Enabled = false;
                        bool ok = await AplicarAjuste(ajuste, v);
                        tglLocal.Enabled = true;
                        if (!ok) tglLocal.Definir(!v, true);
                        atualizarContagem();
                    };
                    c.Controls.Add(tgl);
                    toggles.Add((a, tgl));
                    togglesPorAjuste[a] = tgl;
                    cards.Add((c, a));
                }
                atualizarContagem();
                grupos.Add((cab, cards));
            }

            // --- relayout conforme busca/filtro ---
            void Filtrar()
            {
                string termo = NormalizarBusca(busca.Text.Trim());
                string catSel = barraCats.Selecionada;
                int y = yBusca + 56;
                int visiveis = 0;
                foreach (var (cab, cards) in grupos)
                {
                    var mostrar = cards.Where(t =>
                        (catSel == "Tudo" || t.item.Grupo == catSel) &&
                        (!chkRec.Checked || t.item.Selo == "RECOMENDADO") &&
                        (termo == "" || NormalizarBusca(t.item.Nome).Contains(termo) ||
                         NormalizarBusca(t.item.Desc).Contains(termo) ||
                         NormalizarBusca(t.item.Grupo).Contains(termo))).ToList();
                    cab.Visible = mostrar.Count > 0;
                    if (mostrar.Count == 0)
                    {
                        foreach (var t in cards) t.card.Visible = false;
                        continue;
                    }
                    cab.Top = y;
                    y += 66;
                    foreach (var t in cards)
                    {
                        bool visivel = mostrar.Contains(t);
                        t.card.Visible = visivel;
                        if (visivel)
                        {
                            t.card.Top = y;
                            y += t.card.Height + 18;
                            visiveis++;
                        }
                    }
                    y += 24;
                }
                lblNada.Visible = visiveis == 0;
                fim.Top = y + 10;
                p.AutoScrollPosition = new Point(0, 0);
            }
            busca.TextChanged += (s, e) => Filtrar();
            chkRec.CheckedChanged += (s, e) => Filtrar();
            barraCats.Mudou += nome => Filtrar();
            barraCats.Atualizar();
            Filtrar();
        }
    }
}
