using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;

namespace Impulso
{
    // ---------- v11: visual novo (menu agrupado, alertas, Sobre, fluido) ----------
    partial class Janela
    {
        // Card de alertas proativos + ultimo Boost no Painel.
        // So mostra alerta do que foi detectado de verdade; nada inventado.
        void MontarAlertasPainel(Panel p)
        {
            var alertas = ColetarAlertas(); // mesma fonte do relatório PDF (v12)

            var card = CardBase(p, 26, 666, 944, 112);
            card.Controls.Add(new Icone(alertas.Count > 0 ? "alerta" : "coracao",
                alertas.Count > 0 ? Cores.Amarelo : Cores.Verde, 30) { Location = new Point(14, 12) });
            card.Controls.Add(new Etiqueta {
                Text = alertas.Count > 0 ? "Vale a pena olhar" : "Nenhum alerta por aqui",
                Font = new Font("Segoe UI", 12, FontStyle.Bold), ForeColor = Cores.Texto,
                Location = new Point(54, 12), AutoSize = true, BackColor = Color.Transparent
            });
            saudeResumoLabel = new Etiqueta {
                Text = "Calculando a nota de saúde...",
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold), ForeColor = Cores.Accent,
                Location = new Point(54, 38), Size = new Size(560, 22), BackColor = Color.Transparent
            };
            card.Controls.Add(saudeResumoLabel);
            card.Controls.Add(new Etiqueta {
                Text = alertas.Count > 0 ? string.Join("\n", alertas.Select(a => "•  " + a))
                                         : "RAM, disco e canais de memória sem nada chamando atenção. O Check-up confere o resto.",
                Font = new Font("Segoe UI", 9.5f),
                ForeColor = alertas.Count > 0 ? Cores.Amarelo : Cores.Muted,
                Location = new Point(54, 62), Size = new Size(560, 46), BackColor = Color.Transparent
            });

            // Ultimo Boost (do Historico real; sem registro = estado vazio amigavel)
            var ultimoBoost = Historico.Listar().FirstOrDefault(e => e.Tipo == "Boost");
            card.Controls.Add(new Etiqueta {
                Text = "ÚLTIMO BOOST", Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                ForeColor = Cores.Accent, Location = new Point(640, 12), AutoSize = true,
                BackColor = Color.Transparent
            });
            string textoBoost = "Ainda não rodou o Boost.\nEle limpa temporários e caches\nsem tocar na Lixeira.";
            if (ultimoBoost != null)
            {
                string quando = ultimoBoost.DataHora;
                if (DateTime.TryParseExact(ultimoBoost.DataHora, "yyyy-MM-dd HH:mm:ss",
                        CultureInfo.InvariantCulture, DateTimeStyles.None, out var dt))
                    quando = dt.ToString("dd/MM/yyyy 'às' HH:mm");
                textoBoost = quando + "\n" + Novo_Truncar(ultimoBoost.Detalhe, 110);
            }
            card.Controls.Add(new Etiqueta {
                Text = textoBoost, Font = new Font("Segoe UI", 9.5f), ForeColor = Cores.Muted,
                Location = new Point(640, 36), Size = new Size(290, 68), BackColor = Color.Transparent
            });
        }

        // Tela Sobre simples
        void MontarSobre()
        {
            var p = NovoPainel("Sobre",
                "O que é o Impulso, quem fez e onde conferir o código.");
            var card = CardBase(p, 26, 96, 944, 300);
            card.Controls.Add(new Icone("raio", Cores.Amarelo, 54) { Location = new Point(22, 20) });
            Novo_Label(card, "Impulso " + ImpulsoInfo.VersaoCompleta, 92, 20, 700, 40, Cores.Texto, 24f, true);
            Novo_Label(card, "Otimizador de Windows gratuito e de código aberto, feito pelo Gabriel.",
                92, 66, 820, 26, Cores.Muted, 11f);
            Novo_Label(card,
                "Nasceu porque otimizador bom costuma ser pago, fechar função atrás de mensalidade ou desativar " +
                "proteção do Windows. O Impulso faz o contrário: " + Catalogo.Todos.Count + " ajustes explicados um a um, " +
                "com aviso quando pode dar problema e recomendação honesta — sem conta, sem mensalidade, " +
                "sem desativar antivírus e sem esvaziar a Lixeira. Tudo reversível e registrado no Histórico.",
                22, 116, 900, 84, Cores.Texto, 10.5f);
            Novo_Label(card, "Código-fonte e downloads (confira você mesmo que é seguro):",
                22, 208, 900, 24, Cores.Muted, 10f);
            var btnGit = Novo_Botao(card, "Abrir no GitHub", 22, 238, 240, 44, Cores.Roxo);
            btnGit.Click += (s, e) =>
            {
                try
                {
                    Process.Start(new ProcessStartInfo("https://github.com/yG4BO/impulso-otimizador")
                        { UseShellExecute = true });
                }
                catch (Exception ex) { Log("ERRO ao abrir o GitHub: " + ex.Message); }
            };
            Novo_Label(card, "github.com/yG4BO/impulso-otimizador", 278, 248, 500, 26, Cores.Accent, 10.5f, true);

            var card2 = CardBase(p, 26, 412, 944, 150);
            Novo_TituloCard(card2, "escudo", "Compromissos do app",
                "Nunca desativa Defender, UAC ou proteções do sistema. Nunca esvazia a Lixeira. " +
                "Sucesso só é registrado depois de verificar o resultado, e desfazer restaura o valor que você tinha antes.");
            Novo_Label(card2, "Dados locais (configuração, histórico e logs) em %AppData%\\Impulso. A única consulta automática é a de versão nova no GitHub (abaixo), que dá para desligar.",
                14, 104, 916, 26, Cores.Muted, 9.5f);
            MontarCardAtualizacaoSobre(p, 578);
            Novo_Espacador(p, 782);
        }

        // ---------- Layout fluido (v11 + tela cheia v11.3) ----------
        // O conteudo foi desenhado para 1000px de largura.
        // - Janela menor (minimo 980 ou escala 125%): encolhe posicoes/
        //   larguras/fontes em vez de cortar na direita; alturas ficam e a
        //   rolagem vertical cuida do resto.
        // - Tela cheia/maximizado: escala para cima ate 1,48x (largura) e
        //   1,35x (altura), com fonte no maximo 1,12x para nao distorcer.
        //   A coluna fica centralizada (AjustarLayoutResponsivo).
        readonly Dictionary<Control, (Rectangle bounds, float fonte)> originaisV11 =
            new Dictionary<Control, (Rectangle, float)>();
        readonly Dictionary<Control, Rectangle> aplicadosV11 =
            new Dictionary<Control, Rectangle>();
        float fatorV11Atual = -1f;

        void EscalarConteudo()
        {
            float fator = Math.Max(0.55f, Math.Min(1.48f, conteudo.Width / 1000f));
            bool mudou = Math.Abs(fator - fatorV11Atual) > 0.005f;
            foreach (var painel in paineis.Values)
                EscalarFilhos(painel, fator, mudou);
            if (mudou) fatorV11Atual = fator;
        }

        void EscalarFilhos(Control pai, float fator, bool mudou)
        {
            float fatorAltura = fator > 1f ? Math.Min(1.35f, fator) : 1f;
            foreach (Control c in pai.Controls)
            {
                if ((c.Tag as string) == "cabecalho") continue; // cabecalho ja e fluido
                if (!originaisV11.TryGetValue(c, out var orig))
                {
                    orig = (c.Bounds, c.Font.Size);
                    originaisV11[c] = orig;
                    mudou = true; // controle novo (lista redesenhada): aplica ja
                }
                else if (aplicadosV11.TryGetValue(c, out var aplicado) && c.Bounds != aplicado)
                {
                    // O codigo mexeu no tamanho/posicao depois (ex.: container
                    // de lista redesenhada): o valor atual e o novo desenho.
                    var b = orig.bounds;
                    if (c.Left != aplicado.X || c.Width != aplicado.Width)
                    {
                        b.X = (int)Math.Round(c.Left / fator);
                        b.Width = (int)Math.Round(c.Width / fator);
                    }
                    if (c.Top != aplicado.Y || c.Height != aplicado.Height)
                    {
                        b.Y = (int)Math.Round(c.Top / fatorAltura);
                        b.Height = (int)Math.Round(c.Height / fatorAltura);
                    }
                    orig = (b, orig.fonte);
                    originaisV11[c] = orig;
                    mudou = true;
                }
                if (mudou)
                {
                    int x = (int)Math.Round(orig.bounds.X * fator);
                    int w = Math.Max(8, (int)Math.Round(orig.bounds.Width * fator));
                    int y = (int)Math.Round(orig.bounds.Y * fatorAltura);
                    int h = Math.Max(6, (int)Math.Round(orig.bounds.Height * fatorAltura));
                    if (c.Left != x) c.Left = x;
                    if (c.Width != w) c.Width = w;
                    if (fatorAltura > 1f || c.Top != y)
                    {
                        if (c.Top != y) c.Top = y;
                        if (c.Height != h) c.Height = h;
                    }
                    aplicadosV11[c] = c.Bounds;
                    float fatorFonte = fator < 1f ? Math.Max(fator, 0.82f)
                                                  : Math.Min(fator, 1.12f);
                    float novaFonte = Math.Max(6.5f, orig.fonte * fatorFonte);
                    if (Math.Abs(c.Font.Size - novaFonte) > 0.1f)
                    {
                        var antiga = c.Font;
                        c.Font = new Font(antiga.FontFamily, novaFonte, antiga.Style);
                    }
                }
                if (c.HasChildren) EscalarFilhos(c, fator, mudou);
            }
        }
    }
}
