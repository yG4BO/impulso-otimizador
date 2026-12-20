using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

namespace Impulso
{
    // Pilula clicavel de categoria: icone + nome + contador
    class Pilula : Control
    {
        public string Nome = "";
        public string Contador = "";
        public string IconeTipo = "lista";
        public bool Ativa;
        bool hover;
        public event Action? Clicou;
        public Pilula(string nome, string icone, string contador)
        {
            Nome = nome; Contador = contador;
            Height = 44;
            Cursor = Cursors.Hand;
            DoubleBuffered = true;
            SetStyle(ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            using (var f = new Font("Segoe UI", 10, FontStyle.Bold))
            {
                int wNome = TextRenderer.MeasureText(nome, f).Width;
                int wCont = TextRenderer.MeasureText(contador, new Font("Segoe UI", 8.5f, FontStyle.Bold)).Width;
                Width = 40 + wNome + 12 + wCont + 20;
            }
            IconeTipo = icone;
            Click += (s, e) => Clicou?.Invoke();
        }
        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var r = new RectangleF(0.5f, 0.5f, Width - 1, Height - 1);
            if (Ativa)
            {
                using (var grad = new LinearGradientBrush(r, Cores.Accent, Cores.Roxo, LinearGradientMode.Horizontal))
                    Desenho.Preencher(g, r, 22, grad);
            }
            else
            {
                Desenho.Preencher(g, r, 22, hover ? Cores.Card2 : Cores.Card);
                using (var pen = new Pen(hover ? Cores.Accent : Cores.Borda))
                    Desenho.Contorno(g, r, 22, pen);
            }
            var estado = g.Save();
            g.TranslateTransform(10, (Height - 24) / 2f);
            new Icone(IconeTipo, Ativa ? Color.FromArgb(8, 12, 20)
                                       : Cores.CorIcone(IconeTipo), 24).DesenharEm(g, 24, 24);
            g.Restore(estado);
            Color corNome = Ativa ? Color.FromArgb(8, 12, 20) : Cores.Texto;
            Color corCont = Ativa ? Color.FromArgb(8, 12, 20) : Cores.Accent;
            using (var f = new Font("Segoe UI", 10, FontStyle.Bold))
                TextRenderer.DrawText(g, Nome, f, new Rectangle(40, 0, Width - 40, Height), corNome,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPrefix);
            using (var f = new Font("Segoe UI", 8.5f, FontStyle.Bold))
                TextRenderer.DrawText(g, Contador, f, new Rectangle(0, 0, Width - 14, Height), corCont,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.Right | TextFormatFlags.NoPrefix);
        }
    }

    // Fileira de pilulas (quebra em linhas) com selecao unica
    class BarraCategorias : PainelSolido
    {
        public string Selecionada = "Tudo";
        public event Action<string>? Mudou;
        readonly List<(Pilula pilula, Func<string> contador)> itens = new List<(Pilula, Func<string>)>();
        public BarraCategorias(List<(string nome, string icone, Func<string> contador)> categorias, int largura)
        {
            BackColor = Cores.BG;
            Width = largura;
            int x = 0, y = 0;
            foreach (var (nome, icone, contador) in categorias)
            {
                var p = new Pilula(nome, icone, contador());
                if (x + p.Width > largura && x > 0) { x = 0; y += 56; }
                p.Location = new Point(x, y);
                string n = nome;
                p.Clicou += () => Selecionar(n);
                Controls.Add(p);
                itens.Add((p, contador));
                x += p.Width + 12;
            }
            Height = y + 44;
            Atualizar();
        }
        public void Selecionar(string nome)
        {
            Selecionada = nome;
            Atualizar();
            Mudou?.Invoke(nome);
        }
        public void Atualizar()
        {
            foreach (var (p, contador) in itens)
            {
                p.Ativa = p.Nome == Selecionada;
                p.Contador = contador();
                p.Invalidate();
            }
        }
    }

    // Mini-grafico de linha (historico 0-100)
    class GraficoLinha : Panel
    {
        public List<float> Pontos = new List<float>();
        public GraficoLinha()
        {
            DoubleBuffered = true;
            SetStyle(ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var pen = new Pen(Color.FromArgb(60, Cores.Borda)))
                for (int i = 1; i <= 3; i++)
                    g.DrawLine(pen, 0, Height * i / 4f, Width, Height * i / 4f);
            if (Pontos.Count < 2)
            {
                using (var f = new Font("Segoe UI", 8.5f))
                using (var b = new SolidBrush(Cores.Muted))
                    g.DrawString("coletando histórico...", f, b, 4, Height / 2f - 8);
                return;
            }
            var pts = new PointF[Pontos.Count];
            for (int i = 0; i < Pontos.Count; i++)
                pts[i] = new PointF(Width * i / 59f, Height - 3 - (Height - 8) * Math.Min(100, Pontos[i]) / 100f);
            // area sob a curva
            var area = new List<PointF>(pts) { new PointF(pts[pts.Length - 1].X, Height), new PointF(0, Height) };
            using (var b = new SolidBrush(Color.FromArgb(45, Cores.Accent)))
                g.FillPolygon(b, area.ToArray());
            using (var grad = new LinearGradientBrush(new Rectangle(0, 0, Width, Height), Cores.Accent, Cores.Roxo, LinearGradientMode.Horizontal))
            using (var pen = new Pen(grad, 2.4f) { LineJoin = LineJoin.Round })
                g.DrawLines(pen, pts);
            var ultimo = pts[pts.Length - 1];
            using (var b = new SolidBrush(Cores.Accent))
                g.FillEllipse(b, ultimo.X - 3.5f, ultimo.Y - 3.5f, 7, 7);
        }
    }

    // Mini-grafico de barras (historico 0-100)
    class GraficoBarras : Panel
    {
        public List<float> Pontos = new List<float>();
        public GraficoBarras()
        {
            DoubleBuffered = true;
            SetStyle(ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            if (Pontos.Count == 0) return;
            float larg = Width / 30f;
            for (int i = 0; i < Pontos.Count; i++)
            {
                float v = Math.Min(100, Pontos[i]);
                float h = Math.Max(3, (Height - 4) * v / 100f);
                Color cor = v >= 85 ? Cores.Vermelho : v >= 65 ? Cores.Amarelo : Cores.Roxo;
                Desenho.Preencher(g, new RectangleF(i * larg + 1, Height - h, larg - 2, h), 3, cor);
            }
        }
    }

    // Anel de porcentagem (disco livre)
    class Anel : Panel
    {
        public float Pct;
        public string Rotulo = "";
        public Anel()
        {
            DoubleBuffered = true;
            SetStyle(ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            int d = Math.Min(Width, Height) - 16;
            var ret = new Rectangle((Width - d) / 2, 4, d, d);
            using (var pen = new Pen(Cores.Card2, 13)) g.DrawArc(pen, ret, 135, 270);
            using (var grad = new LinearGradientBrush(ret, Cores.Accent, Cores.Roxo, LinearGradientMode.ForwardDiagonal))
            using (var pen = new Pen(grad, 13) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                if (Pct > 0) g.DrawArc(pen, ret, 135, 270f * Math.Min(100, Pct) / 100f);
            string texto = Math.Round(Pct) + "%";
            using (var f = new Font("Segoe UI", 20, FontStyle.Bold))
            {
                var tam = g.MeasureString(texto, f);
                g.DrawString(texto, f, Brushes.White, (Width - tam.Width) / 2, d / 2f - 12);
            }
            using (var f = new Font("Segoe UI", 8.5f))
            using (var b = new SolidBrush(Cores.Muted))
            {
                var tam = g.MeasureString(Rotulo, f);
                g.DrawString(Rotulo, f, b, (Width - tam.Width) / 2, d / 2f + 22);
            }
        }
    }

    partial class Janela
    {
        // Historico ao vivo para os mini-graficos do Painel
        readonly List<float> historicoRam = new List<float>();
        readonly List<float> historicoCpu = new List<float>();
        GraficoLinha? graficoRam;
        GraficoBarras? graficoCpu;
        Anel? anelDisco;
        Label? cpuPctLabel;
        PerformanceCounter? contadorCpu;
        DateTime ultimaAmostra = DateTime.MinValue;

        void AmostrarHistorico(int ramPctAtual)
        {
            if ((DateTime.Now - ultimaAmostra).TotalMilliseconds < 900) return;
            ultimaAmostra = DateTime.Now;
            historicoRam.Add(ramPctAtual);
            if (historicoRam.Count > 60) historicoRam.RemoveAt(0);
            float cpu = 0;
            try
            {
                if (contadorCpu == null)
                    contadorCpu = new PerformanceCounter("Processor", "% Processor Time", "_Total");
                cpu = contadorCpu.NextValue();
            }
            catch { }
            historicoCpu.Add(Math.Min(100, cpu));
            if (historicoCpu.Count > 30) historicoCpu.RemoveAt(0);
            if (graficoRam != null) { graficoRam.Pontos = historicoRam; graficoRam.Invalidate(); }
            if (graficoCpu != null) { graficoCpu.Pontos = historicoCpu; graficoCpu.Invalidate(); }
            if (cpuPctLabel != null) cpuPctLabel.Text = Math.Round(cpu) + "%";
        }
    }
}
