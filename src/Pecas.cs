using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace Impulso
{
    // Helper de cantos arredondados usado por cards, botoes, menu e log
    static class Desenho
    {
        public static GraphicsPath Arredondado(RectangleF r, float raio)
        {
            float d = Math.Max(0, Math.Min(raio * 2, Math.Min(r.Width, r.Height)));
            var path = new GraphicsPath();
            if (d <= 0) { path.AddRectangle(r); return path; }
            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }
        public static GraphicsPath Arredondado(Rectangle r, int raio) =>
            Arredondado(new RectangleF(r.X, r.Y, r.Width, r.Height), raio);
        public static void Preencher(Graphics g, RectangleF r, float raio, Brush b)
        {
            using (var path = Arredondado(r, raio)) g.FillPath(b, path);
        }
        public static void Preencher(Graphics g, RectangleF r, float raio, Color cor)
        {
            using (var b = new SolidBrush(cor)) Preencher(g, r, raio, b);
        }
        public static void Preencher(Graphics g, Rectangle r, int raio, Color cor)
        {
            using (var b = new SolidBrush(cor)) Preencher(g, new RectangleF(r.X, r.Y, r.Width, r.Height), raio, b);
        }
        public static void Contorno(Graphics g, RectangleF r, float raio, Pen pen)
        {
            using (var path = Arredondado(r, raio)) g.DrawPath(pen, path);
        }
        public static Color Clarear(Color c, int q) => Color.FromArgb(c.A,
            Math.Min(255, c.R + q), Math.Min(255, c.G + q), Math.Min(255, c.B + q));
        public static Color Escurecer(Color c, int q) => Color.FromArgb(c.A,
            Math.Max(0, c.R - q), Math.Max(0, c.G - q), Math.Max(0, c.B - q));
        public static Color Misturar(Color a, Color b, float t) => Color.FromArgb(
            (int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t));
    }

    // Desenhos caprichados das pecas do PC em GDI+ (sem imagens externas)
    static class Pecas
    {
        static readonly Color Pcb = Color.FromArgb(16, 42, 38);
        static readonly Color PcbEscura = Color.FromArgb(12, 14, 26);
        static readonly Color Metal = Color.FromArgb(150, 158, 178);
        static readonly Color MetalEscuro = Color.FromArgb(52, 56, 78);
        static readonly Color Ouro = Color.FromArgb(232, 184, 64);
        static readonly Color OuroEscuro = Color.FromArgb(176, 132, 32);

        static void Preparar(Graphics g) => g.SmoothingMode = SmoothingMode.AntiAlias;

        static void ContatosOuro(Graphics g, RectangleF r, int qtd, float altura)
        {
            // faixa de contatos dourados na base, com separacoes e um entalhe
            float largura = r.Width / qtd;
            for (int i = 0; i < qtd; i++)
            {
                if (i == qtd / 3) continue; // entalhe (chave do slot)
                var c = new RectangleF(r.X + i * largura + 0.7f, r.Bottom - altura, largura - 1.4f, altura);
                using (var grad = new LinearGradientBrush(c, Ouro, OuroEscuro, LinearGradientMode.Vertical))
                    g.FillRectangle(grad, c);
            }
        }

        // ---------------- RAM ----------------
        public static void DesenharRAM(Graphics g, Rectangle area, int pentes = 1)
        {
            Preparar(g);
            int n = Math.Max(1, Math.Min(pentes, 2));
            float altPente = area.Height / (float)n;
            for (int i = 0; i < n; i++)
            {
                var r = new RectangleF(area.X + 2, area.Y + i * altPente + 2, area.Width - 4, altPente - 6);
                DesenharPente(g, r);
            }
        }
        static void DesenharPente(Graphics g, RectangleF r)
        {
            float contatos = Math.Max(5, r.Height * 0.16f);
            var pcb = new RectangleF(r.X, r.Y, r.Width, r.Height - contatos + 2);
            // PCB escura arredondada
            using (var grad = new LinearGradientBrush(pcb, Color.FromArgb(24, 28, 52), PcbEscura, LinearGradientMode.Vertical))
                Desenho.Preencher(g, pcb, 4, grad);
            using (var pen = new Pen(Color.FromArgb(70, 80, 120), 1))
                Desenho.Contorno(g, pcb, 4, pen);
            // dissipador (heatspreader) com aletas diagonais
            var diss = new RectangleF(pcb.X + 3, pcb.Y + 3, pcb.Width - 6, pcb.Height - 8);
            using (var grad = new LinearGradientBrush(diss, Color.FromArgb(64, 52, 118), Color.FromArgb(28, 26, 58), LinearGradientMode.ForwardDiagonal))
                Desenho.Preencher(g, diss, 3, grad);
            var estado = g.Save();
            using (var path = Desenho.Arredondado(diss, 3)) g.SetClip(path);
            using (var pen = new Pen(Color.FromArgb(90, 255, 255, 255), 2))
                for (float x = diss.X - diss.Height; x < diss.Right; x += 9)
                    g.DrawLine(pen, x, diss.Bottom, x + diss.Height, diss.Y);
            using (var pen = new Pen(Color.FromArgb(70, 0, 0, 0), 2))
                for (float x = diss.X - diss.Height + 4; x < diss.Right; x += 9)
                    g.DrawLine(pen, x, diss.Bottom, x + diss.Height, diss.Y);
            // faixa neon no topo do dissipador
            using (var grad = new LinearGradientBrush(new RectangleF(diss.X, diss.Y, diss.Width, 4), Cores.Accent, Cores.Roxo, LinearGradientMode.Horizontal))
                g.FillRectangle(grad, diss.X, diss.Y, diss.Width, Math.Max(2.5f, diss.Height * 0.10f));
            g.Restore(estado);
            using (var pen = new Pen(Color.FromArgb(110, 120, 170), 1))
                Desenho.Contorno(g, diss, 3, pen);
            // etiqueta branca com linhas de texto
            float etW = Math.Min(diss.Width * 0.42f, 92);
            var et = new RectangleF(diss.X + diss.Width * 0.30f, diss.Y + diss.Height * 0.34f, etW, diss.Height * 0.46f);
            if (et.Height > 9)
            {
                Desenho.Preencher(g, et, 2, Color.FromArgb(225, 230, 242));
                using (var pen = new Pen(Color.FromArgb(120, 128, 155), 1.4f))
                    for (int i = 0; i < 3; i++)
                    {
                        float y = et.Y + et.Height * (0.28f + i * 0.26f);
                        g.DrawLine(pen, et.X + 4, y, et.Right - 4 - (i == 2 ? et.Width * 0.35f : 0), y);
                    }
            }
            // parafusos do dissipador
            using (var b = new SolidBrush(Metal))
            {
                float d = Math.Max(3, diss.Height * 0.14f);
                g.FillEllipse(b, diss.X + 3, diss.Bottom - d - 3, d, d);
                g.FillEllipse(b, diss.Right - d - 3, diss.Bottom - d - 3, d, d);
            }
            ContatosOuro(g, r, Math.Max(14, (int)(r.Width / 7)), contatos);
        }

        // ---------------- GPU ----------------
        public static void DesenharGPU(Graphics g, Rectangle area)
        {
            Preparar(g);
            var r = new RectangleF(area.X + 2, area.Y + 2, area.Width - 4, area.Height - 4);
            float bracketW = Math.Max(7, r.Width * 0.09f);
            float conectorH = Math.Max(5, r.Height * 0.11f);
            var placa = new RectangleF(r.X + bracketW, r.Y, r.Width - bracketW, r.Height - conectorH);
            // bracket metalico com saidas de video
            var bracket = new RectangleF(r.X, r.Y - 1, bracketW, placa.Height + 2);
            using (var grad = new LinearGradientBrush(bracket, Metal, MetalEscuro, LinearGradientMode.Horizontal))
                Desenho.Preencher(g, bracket, 2, grad);
            using (var b = new SolidBrush(Color.FromArgb(18, 18, 26)))
                for (int i = 0; i < 3; i++)
                    g.FillRectangle(b, bracket.X + 1.5f, bracket.Y + 4 + i * (bracket.Height - 8) / 3f, bracket.Width - 3, Math.Max(3, bracket.Height * 0.13f));
            // carenagem (shroud)
            using (var grad = new LinearGradientBrush(placa, Color.FromArgb(46, 50, 84), Color.FromArgb(18, 20, 38), LinearGradientMode.ForwardDiagonal))
                Desenho.Preencher(g, placa, 7, grad);
            using (var pen = new Pen(Color.FromArgb(96, 106, 156), 1.2f))
                Desenho.Contorno(g, placa, 7, pen);
            // faixa neon superior
            var estado = g.Save();
            using (var path = Desenho.Arredondado(placa, 7)) g.SetClip(path);
            using (var grad = new LinearGradientBrush(new RectangleF(placa.X, placa.Y, placa.Width, 4), Cores.Verde, Cores.Accent, LinearGradientMode.Horizontal))
                g.FillRectangle(grad, placa.X, placa.Y, placa.Width, Math.Max(2.5f, placa.Height * 0.07f));
            // recortes angulares decorativos
            using (var pen = new Pen(Color.FromArgb(60, 255, 255, 255), 1.5f))
            {
                g.DrawLine(pen, placa.X + placa.Width * 0.46f, placa.Bottom, placa.X + placa.Width * 0.60f, placa.Y);
                g.DrawLine(pen, placa.X + placa.Width * 0.88f, placa.Bottom, placa.Right, placa.Y + placa.Height * 0.3f);
            }
            g.Restore(estado);
            // duas ventoinhas
            float fanD = Math.Min(placa.Height * 0.80f, placa.Width * 0.36f);
            float fanY = placa.Y + (placa.Height - fanD) / 2 + 1;
            DesenharVentoinha(g, new RectangleF(placa.X + placa.Width * 0.07f, fanY, fanD, fanD));
            DesenharVentoinha(g, new RectangleF(placa.X + placa.Width * 0.55f, fanY, fanD, fanD));
            // conector PCIe dourado embaixo
            var pcie = new RectangleF(placa.X + placa.Width * 0.16f, placa.Bottom - 1, placa.Width * 0.52f, conectorH + 1);
            ContatosOuro(g, pcie, 16, conectorH);
            // conector de energia no topo
            var energia = new RectangleF(placa.Right - placa.Width * 0.20f, placa.Y - 2, placa.Width * 0.15f, Math.Max(4, placa.Height * 0.12f));
            Desenho.Preencher(g, energia, 1.5f, Color.FromArgb(232, 234, 240));
            using (var pen = new Pen(MetalEscuro, 1))
                for (int i = 1; i < 4; i++)
                    g.DrawLine(pen, energia.X + i * energia.Width / 4f, energia.Y, energia.X + i * energia.Width / 4f, energia.Bottom);
        }
        static void DesenharVentoinha(Graphics g, RectangleF r)
        {
            using (var b = new SolidBrush(Color.FromArgb(10, 11, 20)))
                g.FillEllipse(b, r);
            using (var pen = new Pen(Color.FromArgb(120, 132, 180), Math.Max(1.5f, r.Width * 0.035f)))
                g.DrawEllipse(pen, r.X + 1, r.Y + 1, r.Width - 2, r.Height - 2);
            float cx = r.X + r.Width / 2, cy = r.Y + r.Height / 2;
            float raioPa = r.Width * 0.40f, raioHub = r.Width * 0.17f;
            // pas curvas
            for (int i = 0; i < 7; i++)
            {
                double a = i * Math.PI * 2 / 7;
                double a2 = a + 0.85;
                var p1 = new PointF(cx + raioHub * (float)Math.Cos(a), cy + raioHub * (float)Math.Sin(a));
                var p2 = new PointF(cx + raioPa * (float)Math.Cos(a + 0.35), cy + raioPa * (float)Math.Sin(a + 0.35));
                var p3 = new PointF(cx + raioPa * (float)Math.Cos(a2), cy + raioPa * (float)Math.Sin(a2));
                var p4 = new PointF(cx + raioHub * 1.25f * (float)Math.Cos(a + 0.55), cy + raioHub * 1.25f * (float)Math.Sin(a + 0.55));
                using (var path = new GraphicsPath())
                {
                    path.AddBezier(p1, p2, p3, p3);
                    path.AddBezier(p3, p4, p1, p1);
                    path.CloseFigure();
                    using (var grad = new LinearGradientBrush(r, Color.FromArgb(96, 104, 142), Color.FromArgb(38, 42, 68), LinearGradientMode.ForwardDiagonal))
                        g.FillPath(grad, path);
                }
            }
            // cubo central com anel neon
            var hub = new RectangleF(cx - raioHub, cy - raioHub, raioHub * 2, raioHub * 2);
            using (var grad = new LinearGradientBrush(hub, Color.FromArgb(84, 90, 124), Color.FromArgb(30, 33, 56), LinearGradientMode.ForwardDiagonal))
                g.FillEllipse(grad, hub);
            using (var pen = new Pen(Cores.Accent, Math.Max(1.2f, r.Width * 0.025f)))
                g.DrawEllipse(pen, hub.X + 1.5f, hub.Y + 1.5f, hub.Width - 3, hub.Height - 3);
            using (var b = new SolidBrush(Metal))
                g.FillEllipse(b, cx - 2, cy - 2, 4, 4);
        }

        // ---------------- CPU ----------------
        public static void DesenharCPU(Graphics g, Rectangle area)
        {
            Preparar(g);
            float lado = Math.Min(area.Width, area.Height) - 4;
            var r = new RectangleF(area.X + (area.Width - lado) / 2, area.Y + (area.Height - lado) / 2, lado, lado);
            // substrato
            using (var grad = new LinearGradientBrush(r, Color.FromArgb(20, 74, 58), Color.FromArgb(10, 44, 36), LinearGradientMode.ForwardDiagonal))
                Desenho.Preencher(g, r, 5, grad);
            using (var pen = new Pen(Color.FromArgb(52, 140, 108), 1.2f))
                Desenho.Contorno(g, r, 5, pen);
            // contatos/pinos dourados ao redor
            float margem = lado * 0.10f;
            using (var b = new SolidBrush(Ouro))
            {
                int n = 9;
                float d = Math.Max(2, lado * 0.035f);
                for (int i = 0; i < n; i++)
                {
                    float t = r.X + margem + i * (lado - 2 * margem) / (n - 1);
                    float tY = r.Y + margem + i * (lado - 2 * margem) / (n - 1);
                    g.FillEllipse(b, t - d / 2, r.Y + margem * 0.45f, d, d);
                    g.FillEllipse(b, t - d / 2, r.Bottom - margem * 0.45f - d, d, d);
                    g.FillEllipse(b, r.X + margem * 0.45f, tY - d / 2, d, d);
                    g.FillEllipse(b, r.Right - margem * 0.45f - d, tY - d / 2, d, d);
                }
            }
            // IHS metalico central
            float ihsLado = lado * 0.62f;
            var ihs = new RectangleF(r.X + (lado - ihsLado) / 2, r.Y + (lado - ihsLado) / 2, ihsLado, ihsLado);
            using (var grad = new LinearGradientBrush(ihs, Color.FromArgb(196, 202, 218), Color.FromArgb(108, 114, 138), LinearGradientMode.ForwardDiagonal))
                Desenho.Preencher(g, ihs, 4, grad);
            using (var pen = new Pen(Color.FromArgb(70, 76, 98), 1.2f))
                Desenho.Contorno(g, ihs, 4, pen);
            // brilho diagonal
            var estado = g.Save();
            using (var path = Desenho.Arredondado(ihs, 4)) g.SetClip(path);
            using (var b = new SolidBrush(Color.FromArgb(70, 255, 255, 255)))
                g.FillPolygon(b, new[] {
                    new PointF(ihs.X, ihs.Bottom), new PointF(ihs.X + ihs.Width * 0.55f, ihs.Y),
                    new PointF(ihs.X + ihs.Width * 0.85f, ihs.Y), new PointF(ihs.X + ihs.Width * 0.3f, ihs.Bottom) });
            g.Restore(estado);
            // gravacao no IHS (linhas) + die
            using (var pen = new Pen(Color.FromArgb(90, 96, 120), Math.Max(1.2f, lado * 0.02f)))
                for (int i = 0; i < 3; i++)
                {
                    float y = ihs.Y + ihs.Height * (0.34f + i * 0.17f);
                    float recuo = i == 1 ? ihs.Width * 0.16f : ihs.Width * 0.30f;
                    g.DrawLine(pen, ihs.X + recuo, y, ihs.Right - recuo, y);
                }
            // triangulo marcador do pino 1
            float tri = lado * 0.11f;
            using (var b = new SolidBrush(Ouro))
                g.FillPolygon(b, new[] {
                    new PointF(r.X + 3, r.Bottom - 3), new PointF(r.X + 3 + tri, r.Bottom - 3),
                    new PointF(r.X + 3, r.Bottom - 3 - tri) });
        }

        // ---------------- SSD (NVMe) ----------------
        public static void DesenharSSD(Graphics g, Rectangle area)
        {
            Preparar(g);
            var r = new RectangleF(area.X + 2, area.Y + area.Height * 0.16f, area.Width - 4, area.Height * 0.68f);
            float conectorW = Math.Max(10, r.Width * 0.13f);
            var pcb = new RectangleF(r.X, r.Y, r.Width - conectorW, r.Height);
            using (var grad = new LinearGradientBrush(pcb, Color.FromArgb(26, 30, 56), PcbEscura, LinearGradientMode.Vertical))
                Desenho.Preencher(g, pcb, 4, grad);
            using (var pen = new Pen(Color.FromArgb(70, 80, 120), 1))
                Desenho.Contorno(g, pcb, 4, pen);
            // chips NAND + controlador
            for (int i = 0; i < 3; i++)
            {
                var chip = new RectangleF(pcb.X + 5 + i * (pcb.Width * 0.30f), pcb.Y + pcb.Height * 0.14f,
                    pcb.Width * 0.26f, pcb.Height * 0.72f);
                using (var grad = new LinearGradientBrush(chip, Color.FromArgb(44, 48, 72), Color.FromArgb(20, 22, 38), LinearGradientMode.ForwardDiagonal))
                    Desenho.Preencher(g, chip, 2, grad);
                using (var pen = new Pen(Color.FromArgb(96, 106, 156), 0.8f))
                    Desenho.Contorno(g, chip, 2, pen);
                using (var b = new SolidBrush(Color.FromArgb(150, 160, 190)))
                    g.FillEllipse(b, chip.X + 3, chip.Y + 3, 3, 3);
            }
            // etiqueta sobre os chips
            var et = new RectangleF(pcb.X + pcb.Width * 0.06f, pcb.Y + pcb.Height * 0.30f, pcb.Width * 0.78f, pcb.Height * 0.42f);
            using (var grad = new LinearGradientBrush(et, Cores.Roxo, Color.FromArgb(30, 90, 160), LinearGradientMode.Horizontal))
                Desenho.Preencher(g, et, 3, grad);
            using (var pen = new Pen(Color.FromArgb(200, 255, 255, 255), 1.6f))
            {
                float y = et.Y + et.Height * 0.38f;
                g.DrawLine(pen, et.X + 6, y, et.X + et.Width * 0.55f, y);
                using (var pen2 = new Pen(Color.FromArgb(140, 255, 255, 255), 1.2f))
                    g.DrawLine(pen2, et.X + 6, y + et.Height * 0.30f, et.X + et.Width * 0.40f, y + et.Height * 0.30f);
            }
            // raio na etiqueta
            float rx = et.Right - et.Height * 0.55f, ry = et.Y + et.Height * 0.16f, rs = et.Height * 0.68f;
            using (var b = new SolidBrush(Cores.Amarelo))
                g.FillPolygon(b, new[] {
                    new PointF(rx + rs * 0.55f, ry), new PointF(rx + rs * 0.10f, ry + rs * 0.58f),
                    new PointF(rx + rs * 0.42f, ry + rs * 0.58f), new PointF(rx + rs * 0.30f, ry + rs),
                    new PointF(rx + rs * 0.85f, ry + rs * 0.40f), new PointF(rx + rs * 0.52f, ry + rs * 0.40f) });
            // conector dourado lateral (M.2) com entalhe
            var con = new RectangleF(pcb.Right - 1, r.Y + r.Height * 0.08f, conectorW, r.Height * 0.84f);
            int dedos = 7;
            float altDedo = con.Height / dedos;
            for (int i = 0; i < dedos; i++)
            {
                if (i == 2) continue; // chave M
                var d = new RectangleF(con.X, con.Y + i * altDedo + 0.7f, con.Width, altDedo - 1.4f);
                using (var grad = new LinearGradientBrush(d, Ouro, OuroEscuro, LinearGradientMode.Horizontal))
                    g.FillRectangle(grad, d);
            }
            // furo do parafuso
            using (var b = new SolidBrush(Cores.BG))
            using (var pen = new Pen(Metal, 1.2f))
            {
                float d = Math.Max(5, r.Height * 0.16f);
                var furo = new RectangleF(pcb.X + 3, pcb.Y + (pcb.Height - d) / 2, d, d);
                g.FillEllipse(b, furo);
                g.DrawEllipse(pen, furo);
            }
        }

        // ---------------- Placa-mae ----------------
        public static void DesenharPlacaMae(Graphics g, Rectangle area)
        {
            Preparar(g);
            float lado = Math.Min(area.Width, area.Height) - 4;
            var r = new RectangleF(area.X + (area.Width - lado) / 2, area.Y + (area.Height - lado) / 2, lado, lado);
            using (var grad = new LinearGradientBrush(r, Color.FromArgb(18, 58, 52), Color.FromArgb(10, 34, 34), LinearGradientMode.ForwardDiagonal))
                Desenho.Preencher(g, r, 5, grad);
            using (var pen = new Pen(Color.FromArgb(44, 122, 104), 1.2f))
                Desenho.Contorno(g, r, 5, pen);
            // trilhas
            using (var pen = new Pen(Color.FromArgb(50, 60, 170, 140), 1))
                for (int i = 0; i < 5; i++)
                {
                    float t = r.Y + lado * (0.16f + i * 0.17f);
                    g.DrawLine(pen, r.X + 4, t, r.X + lado * 0.4f, t);
                    g.DrawLine(pen, r.X + lado * 0.4f, t, r.X + lado * 0.55f, t + lado * 0.08f);
                }
            // bloco de IO (canto superior esquerdo)
            var io = new RectangleF(r.X + 4, r.Y + 4, lado * 0.30f, lado * 0.24f);
            using (var grad = new LinearGradientBrush(io, Metal, MetalEscuro, LinearGradientMode.ForwardDiagonal))
                Desenho.Preencher(g, io, 2, grad);
            using (var b = new SolidBrush(Color.FromArgb(20, 22, 34)))
                for (int i = 0; i < 2; i++)
                    g.FillRectangle(b, io.X + 3 + i * io.Width * 0.48f, io.Y + io.Height * 0.30f, io.Width * 0.36f, io.Height * 0.40f);
            // soquete do processador
            var soq = new RectangleF(r.X + lado * 0.10f, r.Y + lado * 0.38f, lado * 0.34f, lado * 0.34f);
            Desenho.Preencher(g, soq, 3, Color.FromArgb(210, 214, 226));
            var soqIn = new RectangleF(soq.X + lado * 0.05f, soq.Y + lado * 0.05f, soq.Width - lado * 0.10f, soq.Height - lado * 0.10f);
            using (var grad = new LinearGradientBrush(soqIn, Color.FromArgb(150, 156, 176), Color.FromArgb(96, 102, 128), LinearGradientMode.ForwardDiagonal))
                Desenho.Preencher(g, soqIn, 2, grad);
            // slots de RAM (verticais, direita)
            for (int i = 0; i < 4; i++)
            {
                var slot = new RectangleF(r.X + lado * (0.56f + i * 0.105f), r.Y + lado * 0.08f, lado * 0.055f, lado * 0.52f);
                Desenho.Preencher(g, slot, 2, i % 2 == 0 ? Color.FromArgb(28, 32, 54) : Color.FromArgb(58, 64, 96));
                using (var pen = new Pen(Color.FromArgb(120, 200, 180), 0.8f))
                    g.DrawLine(pen, slot.X + slot.Width / 2, slot.Y + 3, slot.X + slot.Width / 2, slot.Bottom - 3);
            }
            // slots PCIe (horizontais, embaixo)
            for (int i = 0; i < 2; i++)
            {
                var slot = new RectangleF(r.X + lado * 0.08f, r.Y + lado * (0.80f + i * 0.10f), lado * (i == 0 ? 0.72f : 0.48f), lado * 0.05f);
                Desenho.Preencher(g, slot, 2, Color.FromArgb(28, 32, 54));
                using (var pen = new Pen(Cores.Accent, 1))
                    g.DrawLine(pen, slot.X + 3, slot.Y + slot.Height / 2, slot.Right - 3, slot.Y + slot.Height / 2);
            }
            // dissipador do chipset
            var chip = new RectangleF(r.X + lado * 0.62f, r.Y + lado * 0.68f, lado * 0.28f, lado * 0.20f);
            using (var grad = new LinearGradientBrush(chip, Color.FromArgb(70, 76, 108), Color.FromArgb(34, 38, 62), LinearGradientMode.ForwardDiagonal))
                Desenho.Preencher(g, chip, 3, grad);
            using (var pen = new Pen(Color.FromArgb(110, 120, 160), 1))
                for (int i = 1; i < 4; i++)
                    g.DrawLine(pen, chip.X + i * chip.Width / 4f, chip.Y + 2, chip.X + i * chip.Width / 4f, chip.Bottom - 2);
            // capacitores
            using (var b = new SolidBrush(Color.FromArgb(52, 110, 200)))
            using (var pen = new Pen(Metal, 1))
                for (int i = 0; i < 4; i++)
                {
                    float d = lado * 0.075f;
                    var cap = new RectangleF(r.X + lado * 0.50f, r.Y + lado * (0.36f + i * 0.11f), d, d);
                    g.FillEllipse(b, cap);
                    g.DrawEllipse(pen, cap);
                }
        }

        // ---------------- Monitor ----------------
        public static void DesenharMonitor(Graphics g, Rectangle area)
        {
            Preparar(g);
            var r = new RectangleF(area.X + 2, area.Y + 2, area.Width - 4, area.Height - 4);
            float baseH = Math.Max(6, r.Height * 0.10f);
            float pescocoH = Math.Max(8, r.Height * 0.18f);
            var tela = new RectangleF(r.X, r.Y, r.Width, r.Height - baseH - pescocoH);
            // moldura
            using (var grad = new LinearGradientBrush(tela, Color.FromArgb(40, 44, 66), Color.FromArgb(14, 15, 26), LinearGradientMode.Vertical))
                Desenho.Preencher(g, tela, 6, grad);
            using (var pen = new Pen(Color.FromArgb(90, 100, 145), 1.2f))
                Desenho.Contorno(g, tela, 6, pen);
            // tela com gradiente + brilho
            float moldura = Math.Max(3, tela.Width * 0.035f);
            var img = new RectangleF(tela.X + moldura, tela.Y + moldura, tela.Width - 2 * moldura, tela.Height - 2 * moldura - 2);
            using (var grad = new LinearGradientBrush(img, Color.FromArgb(0, 150, 170), Color.FromArgb(96, 52, 190), LinearGradientMode.ForwardDiagonal))
                Desenho.Preencher(g, img, 3, grad);
            var estado = g.Save();
            using (var path = Desenho.Arredondado(img, 3)) g.SetClip(path);
            using (var b = new SolidBrush(Color.FromArgb(56, 255, 255, 255)))
                g.FillPolygon(b, new[] {
                    new PointF(img.X, img.Bottom), new PointF(img.X + img.Width * 0.45f, img.Y),
                    new PointF(img.X + img.Width * 0.68f, img.Y), new PointF(img.X + img.Width * 0.22f, img.Bottom) });
            // montanhas / horizonte na tela
            using (var b = new SolidBrush(Color.FromArgb(90, 8, 20, 40)))
                g.FillPolygon(b, new[] {
                    new PointF(img.X, img.Bottom), new PointF(img.X + img.Width * 0.30f, img.Y + img.Height * 0.55f),
                    new PointF(img.X + img.Width * 0.52f, img.Bottom), new PointF(img.X + img.Width * 0.72f, img.Y + img.Height * 0.62f),
                    new PointF(img.Right, img.Bottom) });
            using (var b = new SolidBrush(Cores.Amarelo))
            {
                float d = Math.Max(5, img.Height * 0.20f);
                g.FillEllipse(b, img.Right - d - img.Width * 0.10f, img.Y + img.Height * 0.14f, d, d);
            }
            g.Restore(estado);
            // LED de energia
            using (var b = new SolidBrush(Cores.Verde))
                g.FillEllipse(b, tela.Right - moldura - 4, tela.Bottom - moldura - 1, 3.5f, 3.5f);
            // pescoco e base
            float pescocoW = Math.Max(8, r.Width * 0.13f);
            var pescoco = new RectangleF(r.X + (r.Width - pescocoW) / 2, tela.Bottom - 2, pescocoW, pescocoH + 2);
            using (var grad = new LinearGradientBrush(pescoco, MetalEscuro, Color.FromArgb(24, 26, 42), LinearGradientMode.Horizontal))
                g.FillRectangle(grad, pescoco);
            var baseR = new RectangleF(r.X + r.Width * 0.24f, r.Bottom - baseH, r.Width * 0.52f, baseH);
            using (var grad = new LinearGradientBrush(baseR, Color.FromArgb(64, 70, 100), Color.FromArgb(24, 26, 42), LinearGradientMode.Vertical))
                Desenho.Preencher(g, baseR, baseH / 2, grad);
            using (var pen = new Pen(Cores.Accent, 1.4f))
                g.DrawLine(pen, baseR.X + baseR.Width * 0.18f, baseR.Bottom - 1.5f, baseR.Right - baseR.Width * 0.18f, baseR.Bottom - 1.5f);
        }

        // Despacha pelo nome da peca ("gpu", "chip", "ram", "disco", "placamae", "monitor")
        public static void Desenhar(Graphics g, string tipo, Rectangle area, int pentes = 1)
        {
            switch (tipo)
            {
                case "gpu": DesenharGPU(g, area); break;
                case "chip": DesenharCPU(g, area); break;
                case "ram": DesenharRAM(g, area, pentes); break;
                case "disco": DesenharSSD(g, area); break;
                case "placamae": DesenharPlacaMae(g, area); break;
                case "monitor": DesenharMonitor(g, area); break;
                default: DesenharCPU(g, area); break;
            }
        }
    }
}
