using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Management;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Win32;

namespace Impulso
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new Janela());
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
        public static Color BG = Color.Black;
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
        public int Raio = 10;
        bool hover, pressionado;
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
        protected override void OnPaintBackground(PaintEventArgs e)
        {
            using (var b = new SolidBrush(Parent != null ? Parent.BackColor : Cores.BG))
                e.Graphics.FillRectangle(b, ClientRectangle);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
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

    // Card arredondado com sombra suave, gradiente e linha neon no topo
    class PainelRedondo : Panel
    {
        public int Raio = 14;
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
        Panel conteudo = new Panel();
        TextBox log = new TextBox();
        Label ramPainel = new Label();
        Label ramMemoria = new Label();
        Label ramPctGrande = new Label();
        Label ramPctMemoria = new Label();
        Panel barraLog = new Panel();
        PainelRedondo logWrap = new PainelRedondo();
        BotaoRedondo btnLog = new BotaoRedondo();
        bool logAberto = true;
        float scoreExibido = 0, ramPctExibido = 0;
        System.Windows.Forms.Timer timerAnim = new System.Windows.Forms.Timer { Interval = 16 };
        Panel medidor = new Panel();
        Panel listaProc = new Panel();
        CheckBox chkAuto = new CheckBox();
        CheckBox chkJogo = new CheckBox();
        int score = 0;
        int ramPct = 0;
        Panel barraRam = new Panel();
        Dictionary<string, Button> botoesMenu = new Dictionary<string, Button>();
        string ultimoJogo = "";
        System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer();

        public Janela()
        {
            Text = "Impulso v10.0";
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
            MontarTestes();
            MontarCheckup();
            MontarCores();
            MontarHistorico();
            MontarFerramentas();
            MontarExtrasFerramentas();
            Mostrar("Painel");
            AjustarLayoutResponsivo();
            Resize += (s2, e2) => AjustarLayoutResponsivo();
            Shown += (s2, e2) =>
            {
                if (config.Maximizado) WindowState = FormWindowState.Maximized;
                AjustarLayoutResponsivo();
                ReaplicarPerfilCorSalvo();
                MostrarOnboarding(false);
            };
            FormClosing += (s2, e2) => SalvarEstadoJanela();
            AtualizarTelemetria();
            Log("v10.0 pronta. Hardware detectado: " + hw.CPU + " | " + hw.GPU + " | " + hw.RamGB + " GB RAM | " + hw.Disco);
            timer.Interval = 5000;
            timer.Tick += (s, e) => Vigiar();
            timer.Start();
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
            try
            {
                using (var busca = new ManagementObjectSearcher(
                    "SELECT Speed, ConfiguredClockSpeed FROM Win32_PhysicalMemory"))
                {
                    foreach (ManagementObject o in busca.Get())
                    {
                        h.Pentes++;
                        // Speed = nominal do pente; ConfiguredClockSpeed = rodando de fato
                        if (h.RamMHzNominal == 0 && o["Speed"] != null)
                            h.RamMHzNominal = Convert.ToInt32(o["Speed"]);
                        if (h.RamMHz == 0 && o["ConfiguredClockSpeed"] != null)
                            h.RamMHz = Convert.ToInt32(o["ConfiguredClockSpeed"]);
                    }
                }
                if (h.RamMHz == 0) h.RamMHz = h.RamMHzNominal;
            }
            catch { }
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
        string LiberarMemoria()
        {
            var antes = RamUso();
            foreach (var p in Process.GetProcesses())
            {
                try { if (p.WorkingSet64 > 50 * 1024 * 1024) EmptyWorkingSet(p.Handle); } catch { }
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
            var side = new Panel { Location = new Point(0, 0), Size = new Size(220, 800), BackColor = Cores.Lateral,
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left };
            sidePanel = side;
            Controls.Add(side);
            var logo = new Label {
                Text = "IMPULSO", ForeColor = Cores.Accent, AutoSize = true,
                Font = new Font("Segoe UI", 16, FontStyle.Bold), Location = new Point(20, 12)
            };
            side.Controls.Add(logo);
            var logoIcone = new Icone("raio", Cores.Amarelo, 38) { Location = new Point(164, 12) };
            side.Controls.Add(logoIcone);
            var sub = new Label {
                Text = "otimizador de Windows gratuito", ForeColor = Cores.Muted, AutoSize = true,
                Font = new Font("Segoe UI", 7.5f), Location = new Point(20, 66)
            };
            side.Controls.Add(sub);
            string[] menu = { "Painel", "Manutenção", "Memória", "Meu PC", "Limpeza", "Inicialização",
                              "Debloat", "Windows", "Mouse", "Teclado", "Jogos", "Instalar Apps",
                              "Testes", "Check-up", "Cores da tela", "Histórico", "Ferramentas" };
            string[] menuIcones = { "casa", "ferramenta", "ram", "chip", "vassoura", "ligar",
                                    "escudo", "engrenagem", "mouse", "teclado", "gamepad", "download",
                                    "velocimetro", "coracao", "olho", "relogio", "chave" };
            menuContainer = new Panel { Location = new Point(0, 90), Size = new Size(220, 560),
                BackColor = Cores.Lateral, AutoScroll = true,
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left };
            side.Controls.Add(menuContainer);
            int y = 4;
            for (int i = 0; i < menu.Length; i++)
            {
                var b = new BotaoRedondo {
                    Text = "       " + menu[i], TextAlign = ContentAlignment.MiddleLeft, Raio = 10,
                    Location = new Point(10, y), Size = new Size(188, 34),
                    BackColor = Cores.Lateral, ForeColor = Cores.Texto,
                    Font = new Font("Segoe UI", 10, FontStyle.Bold)
                };
                b.FlatAppearance.MouseOverBackColor = Cores.Card2;
                var ic = new Icone(menuIcones[i], Cores.CorIcone(menuIcones[i]), 24) { Location = new Point(11, 5) };
                ic.Click += (s2, e2) => b.PerformClick();
                b.Controls.Add(ic);
                string nome = menu[i];
                b.Click += (s2, e2) => Mostrar(nome);
                botoesMenu[nome] = b;
                menuContainer.Controls.Add(b);
                y += 39;
            }
            // faixa neon na borda da lateral
            var faixa = new Panel { Location = new Point(218, 0), Size = new Size(2, 800), BackColor = Cores.Accent,
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left };
            faixaPanel = faixa;
            Controls.Add(faixa);
            var rodape = new Label {
                Text = "v10.0 - sem mensalidade,\nsem conta, seu para sempre", ForeColor = Cores.Muted,
                Font = new Font("Segoe UI", 8.5f), AutoSize = true, Location = new Point(20, 692),
                Anchor = AnchorStyles.Bottom | AnchorStyles.Left
            };
            rodapeLabel = rodape;
            side.Controls.Add(rodape);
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
            barraLog.Controls.Add(new Label {
                Text = "REGISTRO", ForeColor = Cores.Muted, Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                Location = new Point(4, 8), AutoSize = true
            });
            btnLog.Text = "Recolher log";
            btnLog.Raio = 9;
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
            logWrap.Raio = 12;
            logWrap.NeonTopo = false;
            Controls.Add(logWrap);
            log.Multiline = true; log.ReadOnly = true; log.ScrollBars = ScrollBars.Vertical;
            log.BorderStyle = BorderStyle.None;
            log.Location = new Point(14, 12); log.Size = new Size(916, 112);
            log.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            log.BackColor = Color.FromArgb(19, 22, 40); log.ForeColor = Cores.Accent;
            log.Font = new Font("Consolas", 9);
            logWrap.Controls.Add(log);
        }
        void AlternarLog()
        {
            logAberto = !logAberto;
            logWrap.Visible = logAberto;
            btnLog.Text = logAberto ? "Recolher log" : "Mostrar log";
            AjustarLayoutResponsivo();
        }
        Panel NovoPainel(string nome, string descricao)
        {
            var p = new Panel { Location = new Point(0, 0), Size = new Size(1000, 560), BackColor = Cores.BG, Visible = false, AutoScroll = true,
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right };
            conteudo.Controls.Add(p);
            paineis[nome] = p;
            var cab = new Panel { Location = new Point(0, 0), Size = new Size(1000, 84), BackColor = Cores.BG, Tag = "cabecalho",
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
            cab.Controls.Add(new Label { Text = nome, Font = new Font("Segoe UI", 23, FontStyle.Bold), ForeColor = Cores.Texto, BackColor = Color.Transparent, Location = new Point(26, 8), AutoSize = true });
            cab.Controls.Add(new Label { Text = descricao, ForeColor = Cores.Muted, Font = new Font("Segoe UI", 9.5f), BackColor = Color.Transparent, Location = new Point(26, 50), AutoSize = true });
            return p;
        }
        void Mostrar(string nome)
        {
            foreach (var kv in paineis) kv.Value.Visible = kv.Key == nome;
            foreach (var kv in botoesMenu)
            {
                bool ativo = kv.Key == nome;
                kv.Value.BackColor = ativo ? Cores.Card2 : Cores.Lateral;
                kv.Value.ForeColor = ativo ? Cores.Accent : Cores.Texto;
            }
            if (nome == "Memória") AtualizarProcessos();
            if (nome == "Histórico" && atualizarHistorico != null) atualizarHistorico();
        }
        void Log(string t)
        {
            if (InvokeRequired) { BeginInvoke(new Action(() => Log(t))); return; }
            log.AppendText("[" + DateTime.Now.ToString("HH:mm:ss") + "] " + t + "\r\n");
            log.ScrollToCaret();
        }
        async Task RodarPS(string nome, string comando)
        {
            Log("Iniciando: " + nome + " ...");
            try
            {
                string saida = await Task.Run(() =>
                {
                    var psi = new ProcessStartInfo("powershell",
                        "-NoProfile -ExecutionPolicy Bypass -Command \"" + comando.Replace("\"", "\\\"") + "\"")
                    {
                        CreateNoWindow = true, UseShellExecute = false,
                        RedirectStandardOutput = true, RedirectStandardError = true
                    };
                    using (var proc = Process.Start(psi)!)
                    {
                        string o = proc.StandardOutput.ReadToEnd();
                        string er = proc.StandardError.ReadToEnd();
                        proc.WaitForExit();
                        return (o + er).Trim();
                    }
                });
                Log(nome + " concluído.");
                if (saida != "") Log(saida);
            }
            catch (Exception ex) { Log("ERRO em " + nome + ": " + ex.Message); }
            AtualizarTelemetria();
        }
        Panel CardBase(Panel pai, int x, int y, int w, int h)
        {
            var c = new PainelRedondo { Location = new Point(x, y), Size = new Size(w, h) };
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
            int altura = 128 + (aviso != "" ? 30 : 0) + (motivo != "" ? 26 : 0);
            var c = CardBase(pai, x, y, 304, altura);
            c.Controls.Add(new Icone(icone, Cores.CorIcone(icone), 30) { Location = new Point(10, 8) });
            c.Controls.Add(new Label { Text = titulo, Font = new Font("Segoe UI", 11, FontStyle.Bold), Location = new Point(46, 11), Size = new Size(248, 24) });
            c.Controls.Add(new Label { Text = desc, ForeColor = Cores.Muted, Font = new Font("Segoe UI", 8), Location = new Point(14, 42), Size = new Size(276, 40) });
            int yy = 84;
            if (motivo != "")
            {
                c.Controls.Add(new Label { Text = selo + " - " + motivo, ForeColor = Cores.CorSelo(selo), Font = new Font("Segoe UI", 7.5f, FontStyle.Bold), Location = new Point(14, yy), Size = new Size(276, 24) });
                yy += 26;
            }
            if (aviso != "")
            {
                c.Controls.Add(new Icone("alerta", Cores.Amarelo, 16) { Location = new Point(12, yy) });
                c.Controls.Add(new Label { Text = aviso, ForeColor = Cores.Amarelo, Font = new Font("Segoe UI", 7.5f), Location = new Point(32, yy - 1), Size = new Size(260, 30) });
                yy += 30;
            }
            var b = new BotaoRedondo {
                Text = "Executar", Location = new Point(208, altura - 46), Size = new Size(84, 34), Raio = 9,
                BackColor = Cores.Roxo, ForeColor = Cores.Texto, Font = new Font("Segoe UI", 9.5f, FontStyle.Bold)
            };
            b.FlatAppearance.MouseOverBackColor = Cores.Accent;
            b.Click += async (s, e) => await acao();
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
                    int h = 128 + (info != null && info[1] != "" ? 30 : 0) + (info != null && info[2] != "" ? 26 : 0);
                    alturaLinha = Math.Max(alturaLinha, h);
                }
                for (int j = i; j < Math.Min(i + 3, itens.Count); j++)
                    CardAcao(p, itens[j].Item1, itens[j].Item2, itens[j].Item3, 26 + (j - i) * 320, y, itens[j].Item4);
                y += alturaLinha + 14;
            }
            p.Controls.Add(new Label { Text = "", Location = new Point(26, y + 10), Size = new Size(10, 10) });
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
            c.Controls.Add(new PainelPeca(tipo, hw.Pentes) { Location = new Point(6, 20), Size = new Size(92, 68) });
            c.Controls.Add(new Label { Text = titulo, ForeColor = Cores.Accent, Font = new Font("Segoe UI", 8.5f, FontStyle.Bold), Location = new Point(106, 12), AutoSize = true });
            c.Controls.Add(new Label { Text = detalhe, Font = new Font("Segoe UI", 9.5f), Location = new Point(106, 34), Size = new Size(190, 66) });
        }

        // ---------- Painel (bento grid) ----------
        void MontarPainel()
        {
            var p = NovoPainel("Painel", "Saúde do PC, memória e peças detectadas automaticamente. Só duas ações aqui: Boost e Liberar memória.");

            // Card grande: saude do PC + historico de RAM
            var cardSaude = CardBase(p, 26, 96, 468, 216);
            cardSaude.Controls.Add(new Label { Text = "SAÚDE DO PC", ForeColor = Cores.Accent, Font = new Font("Segoe UI", 9, FontStyle.Bold), Location = new Point(18, 12), AutoSize = true });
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
            cardSaude.Controls.Add(new Label { Text = "RAM nos últimos minutos", ForeColor = Cores.Muted, Font = new Font("Segoe UI", 9, FontStyle.Bold), Location = new Point(188, 44), AutoSize = true });
            graficoRam = new GraficoLinha { Location = new Point(188, 68), Size = new Size(262, 92) };
            cardSaude.Controls.Add(graficoRam);
            cardSaude.Controls.Add(new Label { Text = "CPU agora", ForeColor = Cores.Muted, Font = new Font("Segoe UI", 9, FontStyle.Bold), Location = new Point(188, 168), AutoSize = true });
            cpuPctLabel = new Label { Text = "0%", ForeColor = Cores.Roxo, Font = new Font("Segoe UI", 16, FontStyle.Bold), Location = new Point(262, 160), Size = new Size(80, 30) };
            cardSaude.Controls.Add(cpuPctLabel);
            graficoCpu = new GraficoBarras { Location = new Point(346, 162), Size = new Size(104, 36) };
            cardSaude.Controls.Add(graficoCpu);

            // Card de RAM: numero gigante + desenho + barra
            var cardRam = CardBase(p, 510, 96, 460, 216);
            cardRam.Controls.Add(new Label { Text = "MEMÓRIA RAM", ForeColor = Cores.Accent, Font = new Font("Segoe UI", 9, FontStyle.Bold), Location = new Point(18, 12), AutoSize = true });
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
            var cardDisco = CardBase(p, 26, 328, 304, 158);
            cardDisco.Controls.Add(new Label { Text = "ARMAZENAMENTO", ForeColor = Cores.Accent, Font = new Font("Segoe UI", 8.5f, FontStyle.Bold), Location = new Point(16, 10), AutoSize = true });
            anelDisco = new Anel {
                Location = new Point(8, 30), Size = new Size(120, 120), Rotulo = "livre",
                Pct = hw.TotalGB > 0 ? (float)(hw.LivreGB / hw.TotalGB * 100) : 0
            };
            cardDisco.Controls.Add(anelDisco);
            cardDisco.Controls.Add(new Label {
                Text = hw.Disco + "\n" + hw.LivreGB + " GB livres\nde " + hw.TotalGB + " GB",
                Font = new Font("Segoe UI", 10), Location = new Point(134, 48), Size = new Size(162, 80)
            });
            CardPeca(p, "PLACA DE VÍDEO", hw.GPU + "\n" + hw.VramGB + " GB de VRAM", "gpu", 346, 328);
            // estica os cards de peca desta linha para a altura bento
            p.Controls[p.Controls.Count - 1].Height = 158;
            CardPeca(p, "PROCESSADOR", hw.CPU + "\n" + hw.Nucleos + " núcleos / " + hw.Threads + " threads", "chip", 666, 328);
            p.Controls[p.Controls.Count - 1].Height = 158;

            // Linha bento: placa-mae + monitor + acoes
            CardPeca(p, "PLACA-MÃE", hw.Mobo, "placamae", 26, 502);
            p.Controls[p.Controls.Count - 1].Height = 132;
            CardPeca(p, "MONITOR", hw.Monitor + "\n" + hw.Resolucao + " @ " + hw.Hz + " Hz", "monitor", 346, 502);
            p.Controls[p.Controls.Count - 1].Height = 132;

            var cardAcoes = CardBase(p, 666, 502, 304, 132);
            var btnMem = new BotaoRedondo {
                Text = "Liberar memória", Location = new Point(16, 16), Size = new Size(272, 44), Raio = 12,
                BackColor = Cores.Card2, ForeColor = Cores.Texto, Font = new Font("Segoe UI", 12, FontStyle.Bold)
            };
            btnMem.FlatAppearance.BorderSize = 1;
            btnMem.FlatAppearance.BorderColor = Cores.Accent;
            btnMem.FlatAppearance.MouseOverBackColor = Cores.Card;
            btnMem.Click += async (s, e) =>
            {
                string r = await Task.Run(() => LiberarMemoria());
                Log(r); AtualizarTelemetria();
            };
            cardAcoes.Controls.Add(btnMem);
            var boost = new BotaoRedondo {
                Text = "BOOST TOTAL", Location = new Point(16, 70), Size = new Size(272, 46), Raio = 12,
                BackColor = Cores.Roxo, ForeColor = Cores.Texto, Font = new Font("Segoe UI", 15, FontStyle.Bold)
            };
            boost.FlatAppearance.MouseOverBackColor = Cores.Accent;
            boost.Click += async (s, e) => await BoostGuiado();
            cardAcoes.Controls.Add(boost);
            p.Controls.Add(new Label { Text = "", Location = new Point(26, 648), Size = new Size(10, 10) });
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
        }

        // ---------- Manutencao ----------
        void MontarManutencao()
        {
            var p = NovoPainel("Manutenção", "Revisão semanal recomendada 1x por semana: disco, arquivos do sistema e imagem do Windows. Não apaga seus aplicativos.");
            Grade(p, new List<(string, string, string, Func<Task>)>
            {
                ("FAZER REVISÃO SEMANAL","Ponto de restauração + temporários + TRIM + disco + DISM + SFC. Leva 10 a 30 min.","RECOMENDADO", async () => {
                    await RodarPS("Ponto de restauração","Enable-ComputerRestore -Drive 'C:\\'; Checkpoint-Computer -Description 'Revisão semanal' -RestorePointType MODIFY_SETTINGS; 'OK'");
                    await RodarPS("Temporários","Remove-Item $env:TEMP\\* -Recurse -Force -ErrorAction SilentlyContinue; 'OK'");
                    await RodarPS("TRIM","Optimize-Volume -DriveLetter C -ReTrim; 'OK'");
                    await RodarPS("Verificar disco","chkdsk C: /scan");
                    await RodarPS("Reparar imagem (DISM)","DISM /Online /Cleanup-Image /RestoreHealth");
                    await RodarPS("Arquivos protegidos (SFC)","sfc /scannow");
                    Log("Revisão semanal concluída. Próxima em 7 dias.");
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
                    () => RodarPS("Reset WU","Stop-Service wuauserv,bits,cryptsvc -Force -ErrorAction SilentlyContinue; Rename-Item C:\\Windows\\SoftwareDistribution SoftwareDistribution.old -ErrorAction SilentlyContinue; Start-Service wuauserv,bits,cryptsvc; 'OK'")),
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
                    () => RodarPS("Impressora","Stop-Service spooler -Force; Remove-Item C:\\Windows\\System32\\spool\\PRINTERS\\* -Force -ErrorAction SilentlyContinue; Start-Service spooler; 'OK'")),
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
        void MontarMemoria()
        {
            var p = NovoPainel("Memória", "Uso real da RAM ao vivo, o que está ocupando e um clique para liberar.");
            DesenharRAM(p, 26, 92, hw.Pentes);
            ramPctMemoria.Location = new Point(342, 96);
            ramPctMemoria.Size = new Size(170, 56);
            ramPctMemoria.Font = new Font("Segoe UI", 30, FontStyle.Bold);
            p.Controls.Add(ramPctMemoria);
            ramMemoria.Location = new Point(518, 104);
            ramMemoria.Size = new Size(452, 64);
            ramMemoria.Font = new Font("Segoe UI", 11.5f);
            ramMemoria.ForeColor = Cores.Muted;
            p.Controls.Add(ramMemoria);
            var btnLib = new BotaoRedondo {
                Text = "Liberar memória", Location = new Point(26, 196), Size = new Size(304, 48), Raio = 12,
                BackColor = Cores.Roxo, ForeColor = Cores.Texto, Font = new Font("Segoe UI", 12, FontStyle.Bold)
            };
            btnLib.FlatAppearance.MouseOverBackColor = Cores.Accent;
            btnLib.Click += async (s, e) =>
            {
                string r = await Task.Run(() => LiberarMemoria());
                Log(r); AtualizarTelemetria(); AtualizarProcessos();
            };
            p.Controls.Add(btnLib);
            foreach (var (chk, texto, x) in new[] {
                (chkAuto, "Liberar sozinho acima de 85%", 346),
                (chkJogo, "Liberar antes de abrir um jogo", 666) })
            {
                chk.Text = texto;
                chk.Location = new Point(x, 196);
                chk.Size = new Size(304, 48);
                chk.Appearance = Appearance.Button;
                chk.TextAlign = ContentAlignment.MiddleCenter;
                chk.BackColor = Cores.Card;
                chk.ForeColor = Cores.Texto;
                chk.FlatStyle = FlatStyle.Flat;
                chk.FlatAppearance.BorderColor = Cores.Borda;
                chk.Font = new Font("Segoe UI", 10, FontStyle.Bold);
                ArredondarControle(chk, 12);
                chk.CheckedChanged += (s, e) =>
                {
                    chk.BackColor = chk.Checked ? Cores.Roxo : Cores.Card;
                    Log(texto + ": " + (chk.Checked ? "ligado" : "desligado"));
                };
                p.Controls.Add(chk);
            }
            p.Controls.Add(new Label {
                Text = "O que está usando a RAM (clique em Fechar para encerrar o programa):",
                ForeColor = Cores.Muted, Font = new Font("Segoe UI", 10), Location = new Point(26, 260), AutoSize = true
            });
            listaProc.Location = new Point(26, 288);
            listaProc.Size = new Size(944, 262);
            listaProc.AutoScroll = true;
            listaProc.BackColor = Cores.BG;
            p.Controls.Add(listaProc);
        }
        // Recorta um controle comum (CheckBox-botao) com cantos arredondados
        static void ArredondarControle(Control c, int raio)
        {
            void Aplicar() => c.Region = new Region(Desenho.Arredondado(new Rectangle(0, 0, c.Width, c.Height), raio));
            Aplicar();
            c.Resize += (s, e) => Aplicar();
        }
        void AtualizarProcessos()
        {
            if (InvokeRequired) { BeginInvoke(new Action(AtualizarProcessos)); return; }
            listaProc.Controls.Clear();
            var procs = Process.GetProcesses()
                .GroupBy(pr => pr.ProcessName)
                .Select(g => new {
                    Nome = g.Key,
                    MB = Math.Round(g.Sum(pr => { try { return pr.WorkingSet64; } catch { return 0L; } }) / 1048576.0, 1),
                    Qtd = g.Count()
                })
                .OrderByDescending(x => x.MB)
                .Take(12).ToList();
            int y = 0;
            foreach (var proc in procs)
            {
                listaProc.Controls.Add(new Label {
                    Text = proc.Nome + "  -  " + proc.MB + " MB  (" + proc.Qtd + " processo(s))",
                    Location = new Point(10, y + 6), Size = new Size(740, 24)
                });
                var b = new BotaoRedondo {
                    Text = "Fechar", Location = new Point(800, y), Size = new Size(110, 30), Raio = 8,
                    BackColor = Color.FromArgb(140, 40, 50), ForeColor = Cores.Texto,
                    Font = new Font("Segoe UI", 9.5f, FontStyle.Bold)
                };
                b.FlatAppearance.MouseOverBackColor = Cores.Vermelho;
                string nome = proc.Nome;
                b.Click += (s, e) =>
                {
                    var r = MessageBox.Show("Fechar " + nome + "? Trabalho não salvo pode ser perdido.",
                        "Confirmar", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
                    if (r == DialogResult.Yes)
                    {
                        foreach (var pr in Process.GetProcessesByName(nome))
                        {
                            try { pr.Kill(); } catch { }
                        }
                        Log(nome + " fechado.");
                        System.Threading.Thread.Sleep(500);
                        AtualizarProcessos();
                        AtualizarTelemetria();
                    }
                };
                listaProc.Controls.Add(b);
                y += 36;
            }
        }
        async void Vigiar()
        {
            AtualizarTelemetria();
            var r = RamUso();
            if (chkAuto.Checked && r.pct >= 85)
            {
                Log("RAM em " + r.pct + "% - liberando automaticamente...");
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
            CardAcao(p, "Exportar relatório", "Salva um resumo do hardware em Documentos para compartilhar.", "OPCIONAL", 666, 342, async () =>
            {
                try
                {
                    string caminho = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "meu-pc.txt");
                    string txt = "CPU: " + hw.CPU + "\r\nGPU: " + hw.GPU + " (" + hw.VramGB + " GB)\r\nRAM: " + hw.RamGB +
                        " GB em " + hw.Pentes + " pente(s) a " + hw.TextoMHz() + "\r\nPlaca-mãe: " + hw.Mobo +
                        "\r\nDisco: " + hw.Disco + "\r\nMonitor: " + hw.Monitor + " " + hw.Resolucao + " @ " + hw.Hz + " Hz";
                    await Task.Run(() => File.WriteAllText(caminho, txt));
                    Log("Relatório salvo em Documentos\\meu-pc.txt");
                }
                catch (Exception ex) { Log("ERRO ao exportar: " + ex.Message); }
            });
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
        void AplicarAjuste(Ajuste a, bool ligar)
        {
            try
            {
                if (a.Chave != null && a.ValorNome != null)
                {
                    var raiz = Raiz(a.Chave, out string sub);
                    if (raiz != null)
                    {
                        using (var k = raiz.CreateSubKey(sub))
                        {
                            object? valor = ligar ? a.Ligado : a.Desligado;
                            if (valor == null)
                                k.DeleteValue(a.ValorNome, false);
                            else if (a.Tipo == "String")
                                k.SetValue(a.ValorNome, valor.ToString()!, RegistryValueKind.String);
                            else
                                k.SetValue(a.ValorNome, Convert.ToInt32(valor), RegistryValueKind.DWord);
                        }
                    }
                }
                string? cmd = ligar ? a.ComandoLigar : a.ComandoDesligar;
                if (cmd != null)
                    _ = RodarPS(a.Nome, cmd);
                else
                    Log(a.Nome + ": " + (ligar ? "aplicado" : "desfeito") + ".");
                RegistrarHistorico("Ajuste", a.Nome + (ligar ? " aplicado" : " desfeito"),
                    a.Categoria + (a.Grupo != "" ? " / " + a.Grupo : "") + " - selo " + a.Selo, a.Nome, ligar);
            }
            catch (Exception ex)
            {
                Log("ERRO em " + a.Nome + ": " + ex.Message);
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
                Location = new Point(26, yBusca), Size = new Size(560, 42), Raio = 11, NeonTopo = false
            };
            p.Controls.Add(caixaBusca);
            caixaBusca.Controls.Add(new Icone("olho", Cores.Muted, 22) { Location = new Point(10, 8) });
            var busca = new TextBox {
                Location = new Point(42, 9), Size = new Size(500, 26), BorderStyle = BorderStyle.None,
                BackColor = Color.FromArgb(25, 29, 54), ForeColor = Cores.Texto,
                Font = new Font("Segoe UI", 11), PlaceholderText = "Buscar ajuste pelo nome ou descrição..."
            };
            caixaBusca.Controls.Add(busca);
            var chkRec = new CheckBox {
                Text = "Só recomendados", Location = new Point(606, yBusca + 6), Size = new Size(190, 30),
                ForeColor = Cores.Texto, Font = new Font("Segoe UI", 10.5f, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            p.Controls.Add(chkRec);
            var lblNada = new Label {
                Text = "Nenhum ajuste encontrado para essa busca.", ForeColor = Cores.Muted,
                Font = new Font("Segoe UI", 11), Location = new Point(26, yBusca + 66), AutoSize = true, Visible = false
            };
            p.Controls.Add(lblNada);
            var fim = new Label { Text = "", Location = new Point(26, 200), Size = new Size(10, 10) };
            p.Controls.Add(fim);

            // referencias para o filtro reposicionar/esconder
            var grupos = new List<(Panel cab, List<(Panel card, Ajuste item)> cards)>();
            foreach (var grupo in ordem)
            {
                var doGrupo = itens.Where(a => a.Grupo == grupo).ToList();
                if (doGrupo.Count == 0) continue;
                string iconeGrupo = doGrupo[0].Icone;
                var cab = new Panel { Location = new Point(26, 0), Size = new Size(944, 46), BackColor = Cores.BG };
                cab.Paint += (s2, e2) =>
                {
                    var g = e2.Graphics;
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    using (var grad = new LinearGradientBrush(new Rectangle(0, 0, 944, 46),
                        Color.FromArgb(8, 40, 44), Color.FromArgb(20, 12, 44), LinearGradientMode.Horizontal))
                        Desenho.Preencher(g, new RectangleF(0, 0, 944, 44), 10, grad);
                    using (var pen = new Pen(Cores.Accent, 2))
                        g.DrawLine(pen, 10, 44, 934, 44);
                };
                cab.Controls.Add(new Icone(iconeGrupo, Cores.CorIcone(iconeGrupo), 32) { Location = new Point(10, 6) });
                cab.Controls.Add(new Label {
                    Text = grupo.ToUpper(), Font = new Font("Segoe UI", 13, FontStyle.Bold),
                    ForeColor = Cores.Texto, BackColor = Color.Transparent, Location = new Point(52, 10), AutoSize = true
                });
                var contagem = new Label {
                    Font = new Font("Segoe UI", 10, FontStyle.Bold), ForeColor = Cores.Accent,
                    BackColor = Color.Transparent, Location = new Point(820, 12), Size = new Size(114, 24),
                    TextAlign = ContentAlignment.MiddleRight
                };
                cab.Controls.Add(contagem);
                p.Controls.Add(cab);
                var toggles = new List<(Ajuste, Toggle)>();
                Action atualizarContagem = () =>
                {
                    int ativos = toggles.Count(t => t.Item2.Ligado);
                    contagem.Text = ativos + " / " + doGrupo.Count + " ativos";
                    barraCats.Atualizar();
                };
                contadoresGrupo[grupo] = () =>
                    toggles.Count(t => t.Item2.Ligado) + "/" + doGrupo.Count;
                var cards = new List<(Panel, Ajuste)>();
                foreach (var a in doGrupo)
                {
                    int altura = 84 + (a.Motivo != "" ? 24 : 0) + (a.Aviso != "" ? 28 : 0);
                    var c = CardBase(p, 26, 0, 944, altura);
                    c.Controls.Add(new Icone(a.Icone, Cores.CorIcone(a.Icone), 38) { Location = new Point(14, 14) });
                    c.Controls.Add(new Label { Text = a.Nome, Font = new Font("Segoe UI", 11.5f, FontStyle.Bold), Location = new Point(64, 10), Size = new Size(680, 26) });
                    c.Controls.Add(new Label { Text = a.Desc, ForeColor = Cores.Muted, Font = new Font("Segoe UI", 9), Location = new Point(64, 38), Size = new Size(680, 40) });
                    int yy = 78;
                    if (a.Motivo != "")
                    {
                        c.Controls.Add(new Label {
                            Text = a.Selo + " - " + a.Motivo, ForeColor = Cores.CorSelo(a.Selo),
                            Font = new Font("Segoe UI", 8.5f, FontStyle.Bold), Location = new Point(64, yy), Size = new Size(680, 22)
                        });
                        yy += 24;
                    }
                    if (a.Aviso != "")
                    {
                        c.Controls.Add(new Icone("alerta", Cores.Amarelo, 18) { Location = new Point(64, yy) });
                        c.Controls.Add(new Label {
                            Text = a.Aviso, ForeColor = Cores.Amarelo, Font = new Font("Segoe UI", 8.5f),
                            Location = new Point(88, yy - 1), Size = new Size(656, 28)
                        });
                        yy += 28;
                    }
                    var tgl = new Toggle { Location = new Point(868, 26) };
                    tgl.Definir(AjusteLigado(a));
                    var ajuste = a;
                    tgl.Mudou += v => { AplicarAjuste(ajuste, v); atualizarContagem(); };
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
                    y += 56;
                    foreach (var t in cards)
                    {
                        bool visivel = mostrar.Contains(t);
                        t.card.Visible = visivel;
                        if (visivel)
                        {
                            t.card.Top = y;
                            y += t.card.Height + 12;
                            visiveis++;
                        }
                    }
                    y += 14;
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
