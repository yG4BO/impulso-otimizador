using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Impulso
{
    // Icones vetoriais desenhados por codigo (GDI+), sem arquivos externos
    class Icone : Control
    {
        public string Tipo = "engrenagem";
        public Color Cor = Cores.Accent;
        public Icone(string tipo, Color cor, int tamanho = 34)
        {
            Tipo = tipo; Cor = cor;
            Size = new Size(tamanho, tamanho);
            SetStyle(ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            DoubleBuffered = true;
        }
        protected override void OnPaint(PaintEventArgs e) => DesenharEm(e.Graphics, Width, Height);
        // Desenha o icone em qualquer Graphics (usado pelo menu lateral, sem
        // controle filho transparente por cima do item).
        public void DesenharEm(Graphics g, int largura, int altura)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float s = Math.Min(largura, altura);
            float u = s / 40f; // unidade
            using (var pen = new Pen(Cor, Math.Max(2f, 2.6f * u)) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
            using (var brush = new SolidBrush(Cor))
            using (var brushSuave = new SolidBrush(Color.FromArgb(45, Cor)))
            {
                PointF P(float x, float y) => new PointF(x * u, y * u);
                void Linha(float x1, float y1, float x2, float y2) => g.DrawLine(pen, P(x1, y1), P(x2, y2));
                void Ret(float x, float y, float w, float h, bool preencher = false)
                {
                    var r = new RectangleF(x * u, y * u, w * u, h * u);
                    if (preencher) g.FillRectangle(brushSuave, r);
                    g.DrawRectangle(pen, r.X, r.Y, r.Width, r.Height);
                }
                void Circ(float x, float y, float d, bool preencher = false)
                {
                    var r = new RectangleF(x * u, y * u, d * u, d * u);
                    if (preencher) g.FillEllipse(brush, r);
                    else g.DrawEllipse(pen, r);
                }
                void Poli(bool preencher, params PointF[] pts)
                {
                    var ps = new PointF[pts.Length];
                    for (int i = 0; i < pts.Length; i++) ps[i] = P(pts[i].X, pts[i].Y);
                    if (preencher) g.FillPolygon(brush, ps);
                    else g.DrawPolygon(pen, ps);
                }

                switch (Tipo)
                {
                    case "raio":
                        Poli(true, P(22, 3), P(9, 23), P(17, 23), P(15, 37), P(31, 16), P(22, 16));
                        break;
                    case "ram":
                        Ret(3, 12, 34, 15, true);
                        for (int i = 0; i < 4; i++) Ret(7 + i * 8, 16, 5, 7, true);
                        for (int i = 0; i < 6; i++) Linha(7 + i * 5.4f, 27, 7 + i * 5.4f, 33);
                        break;
                    case "chip":
                        Ret(11, 11, 18, 18, true);
                        Ret(16, 16, 8, 8);
                        for (int i = 0; i < 4; i++)
                        {
                            float t = 14 + i * 4;
                            Linha(t, 5, t, 11); Linha(t, 29, t, 35);
                            Linha(5, t, 11, t); Linha(29, t, 35, t);
                        }
                        break;
                    case "escudo":
                        Poli(false, P(20, 4), P(33, 8), P(33, 19), P(20, 36), P(7, 19), P(7, 8));
                        Linha(14, 20, 18.5f, 24.5f); Linha(18.5f, 24.5f, 27, 14);
                        break;
                    case "rede":
                        Ret(5, 26, 30, 9, true);
                        Circ(11, 29, 3, true); Circ(17, 29, 3, true);
                        Linha(12, 26, 8, 12); Linha(28, 26, 32, 12);
                        g.DrawArc(pen, 13 * u, 4 * u, 14 * u, 14 * u, 200, 140);
                        g.DrawArc(pen, 16.5f * u, 8 * u, 7 * u, 7 * u, 200, 140);
                        break;
                    case "olho":
                        g.DrawBezier(pen, P(3, 20), P(12, 7), P(28, 7), P(37, 20));
                        g.DrawBezier(pen, P(3, 20), P(12, 33), P(28, 33), P(37, 20));
                        Circ(14.5f, 14.5f, 11);
                        Circ(18, 18, 4, true);
                        break;
                    case "robo":
                        Ret(8, 13, 24, 19, true);
                        Linha(20, 13, 20, 7); Circ(17.5f, 3, 5, true);
                        Circ(14, 19, 4, true); Circ(22, 19, 4, true);
                        Linha(15, 27, 25, 27);
                        Linha(8, 21, 4, 21); Linha(32, 21, 36, 21);
                        break;
                    case "gamepad":
                        using (var path = new GraphicsPath())
                        {
                            path.AddArc(4 * u, 12 * u, 14 * u, 16 * u, 90, 180);
                            path.AddLine(P(11, 12), P(29, 12));
                            path.AddArc(22 * u, 12 * u, 14 * u, 16 * u, 270, 180);
                            path.CloseFigure();
                            g.FillPath(brushSuave, path);
                            g.DrawPath(pen, path);
                        }
                        Linha(13, 17, 13, 25); Linha(9, 21, 17, 21);
                        Circ(26, 17, 3.4f, true); Circ(30.5f, 22, 3.4f, true);
                        break;
                    case "vassoura":
                        Linha(26, 4, 17, 20);
                        Poli(false, P(17, 20), P(29, 24), P(25, 36), P(8, 32), P(11, 22));
                        Linha(15, 26, 13, 33); Linha(20, 27, 19, 34);
                        break;
                    case "engrenagem":
                        Circ(13, 13, 14);
                        Circ(17.5f, 17.5f, 5, true);
                        for (int i = 0; i < 8; i++)
                        {
                            double ang = i * Math.PI / 4;
                            Linha(20 + 8.5f * (float)Math.Cos(ang), 20 + 8.5f * (float)Math.Sin(ang),
                                  20 + 13f * (float)Math.Cos(ang), 20 + 13f * (float)Math.Sin(ang));
                        }
                        break;
                    case "monitor":
                        Ret(4, 7, 32, 22, true);
                        Linha(20, 29, 20, 34); Linha(12, 35, 28, 35);
                        Poli(true, P(17, 12), P(17, 24), P(27, 18));
                        break;
                    case "mouse":
                        using (var path = new GraphicsPath())
                        {
                            path.AddArc(11 * u, 4 * u, 18 * u, 18 * u, 180, 180);
                            path.AddLine(P(29, 13), P(29, 27));
                            path.AddArc(11 * u, 18 * u, 18 * u, 18 * u, 0, 180);
                            path.CloseFigure();
                            g.FillPath(brushSuave, path);
                            g.DrawPath(pen, path);
                        }
                        Linha(20, 9, 20, 16);
                        break;
                    case "teclado":
                        Ret(3, 11, 34, 18, true);
                        for (int i = 0; i < 5; i++) Ret(7 + i * 6, 15, 4, 4, true);
                        Ret(12, 23, 16, 3.4f, true);
                        break;
                    case "disco":
                        Ret(6, 9, 28, 22, true);
                        Circ(12, 14, 12);
                        Circ(18.6f, 20.6f, 2.8f, true);
                        Linha(27, 26, 31, 26);
                        break;
                    case "relogio":
                        Circ(6, 6, 28);
                        Linha(20, 20, 20, 12); Linha(20, 20, 26, 23);
                        break;
                    case "sino":
                        g.DrawBezier(pen, P(11, 30), P(11, 15), P(15, 9), P(20, 9));
                        g.DrawBezier(pen, P(29, 30), P(29, 15), P(25, 9), P(20, 9));
                        Linha(8, 30, 32, 30);
                        Circ(17.5f, 32, 5, true);
                        Circ(18, 4, 4, true);
                        break;
                    case "cadeado":
                        Ret(9, 18, 22, 16, true);
                        g.DrawArc(pen, 13 * u, 5 * u, 14 * u, 16 * u, 180, 180);
                        Circ(17.5f, 23, 5, true);
                        Linha(20, 27, 20, 30);
                        break;
                    case "nuvem":
                        g.DrawArc(pen, 5 * u, 16 * u, 16 * u, 14 * u, 90, 180);
                        g.DrawArc(pen, 13 * u, 8 * u, 18 * u, 18 * u, 180, 160);
                        Linha(9, 30, 32, 30);
                        g.DrawArc(pen, 24 * u, 16 * u, 13 * u, 14 * u, 300, 150);
                        break;
                    case "alerta":
                        Poli(false, P(20, 5), P(37, 34), P(3, 34));
                        Linha(20, 16, 20, 25);
                        Circ(18.4f, 28, 3.2f, true);
                        break;
                    case "gpu":
                        Ret(3, 11, 34, 18, true);
                        Circ(10, 14, 12);
                        Linha(16, 14.5f, 16, 25.5f); Linha(10.5f, 20, 21.5f, 20);
                        for (int i = 0; i < 3; i++) Linha(27, 16 + i * 4, 34, 16 + i * 4);
                        for (int i = 0; i < 5; i++) Linha(8 + i * 5, 29, 8 + i * 5, 34);
                        break;
                    case "placamae":
                        Ret(5, 5, 30, 30, true);
                        Ret(10, 10, 11, 11);
                        Linha(27, 10, 27, 26); Linha(31, 10, 31, 26);
                        Circ(11, 27, 4); Circ(18, 27, 4, true);
                        break;
                    case "ferramenta":
                        g.DrawArc(pen, 6 * u, 6 * u, 18 * u, 18 * u, 40, 270);
                        Linha(20, 20, 34, 34);
                        Linha(28, 34, 34, 34); Linha(34, 28, 34, 34);
                        break;
                    case "coracao":
                        g.DrawBezier(pen, P(20, 34), P(4, 22), P(7, 7), P(14, 7));
                        g.DrawBezier(pen, P(14, 7), P(18, 7), P(20, 10), P(20, 13));
                        g.DrawBezier(pen, P(20, 13), P(20, 10), P(22, 7), P(26, 7));
                        g.DrawBezier(pen, P(26, 7), P(33, 7), P(36, 22), P(20, 34));
                        break;
                    case "casa":
                        Poli(false, P(20, 5), P(36, 19), P(31, 19), P(31, 34), P(9, 34), P(9, 19), P(4, 19));
                        Ret(16, 24, 8, 10, true);
                        break;
                    case "download":
                        Linha(20, 5, 20, 24);
                        Linha(12, 17, 20, 25); Linha(28, 17, 20, 25);
                        Linha(6, 30, 6, 35); Linha(6, 35, 34, 35); Linha(34, 35, 34, 30);
                        break;
                    case "velocimetro":
                        g.DrawArc(pen, 5 * u, 8 * u, 30 * u, 30 * u, 180, 180);
                        Linha(20, 23, 28, 14);
                        Circ(17.5f, 20.5f, 5, true);
                        Linha(7, 23, 10, 23); Linha(30, 23, 33, 23); Linha(20, 10, 20, 13);
                        Linha(9, 33, 31, 33);
                        break;
                    case "chave":
                        g.DrawArc(pen, 22 * u, 4 * u, 14 * u, 14 * u, 60, 270);
                        Linha(24, 16, 8, 32);
                        Linha(13, 27, 18, 32); Linha(8, 32, 13, 37);
                        break;
                    case "ligar":
                        g.DrawArc(pen, 9 * u, 11 * u, 22 * u, 22 * u, -55, 290);
                        Linha(20, 5, 20, 19);
                        break;
                    case "lixo":
                        Linha(6, 11, 34, 11);
                        Linha(15, 11, 15, 6); Linha(15, 6, 25, 6); Linha(25, 6, 25, 11);
                        Poli(false, P(9, 11), P(31, 11), P(29, 35), P(11, 35));
                        Linha(16, 17, 16, 29); Linha(24, 17, 24, 29);
                        break;
                    case "lista":
                        for (int i = 0; i < 3; i++)
                        {
                            Circ(7, 10 + i * 9, 3.4f, true);
                            Linha(15, 11.7f + i * 9, 34, 11.7f + i * 9);
                        }
                        break;
                    case "pasta":
                        Poli(true, P(4, 12), P(15, 12), P(19, 17), P(36, 17), P(36, 33), P(4, 33));
                        break;
                    case "grafico":
                        Linha(6, 34, 34, 34);
                        Ret(9, 22, 5, 12, true); Ret(18, 15, 5, 19, true); Ret(27, 8, 5, 26, true);
                        break;
                    default:
                        Circ(8, 8, 24);
                        Circ(17, 17, 6, true);
                        break;
                }
            }
        }
    }
}
