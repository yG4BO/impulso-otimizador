using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Impulso
{
    // ---------- v11.3: etiqueta sem caixa cinza ----------
    // Nos prints do Gabriel, textos fora dos cards apareciam com uma caixa
    // cinza/quadrada atras (logo, rodape, "Registro de atividades", linhas
    // da Memoria), mesmo com BackColor certo. A Etiqueta pinta o proprio
    // fundo (solido do pai, ou o mesmo gradiente do card/cabecalho) e desenha
    // o texto a mao: nenhuma caixa aparece, em nenhum tema/mod do Windows.
    class Etiqueta : Label
    {
        public Etiqueta()
        {
            SetStyle(ControlStyles.SupportsTransparentBackColor |
                     ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            BackColor = Color.Transparent;
        }
        void PintarFundo(Graphics g)
        {
            var pai = Parent;
            if (pai is PainelRedondo)
            {
                // mesmo gradiente vertical do card, recortado na posicao da etiqueta
                var corpo = new RectangleF(-Left, -Top, Math.Max(1, pai.Width - 3), Math.Max(1, pai.Height - 6));
                using (var grad = new LinearGradientBrush(corpo, Cores.Card2, Cores.Card, LinearGradientMode.Vertical))
                    g.FillRectangle(grad, ClientRectangle);
                return;
            }
            if (pai != null && (pai.Tag as string) == "cabecalho")
            {
                var faixa = new Rectangle(-Left, -Top, Math.Max(1, pai.Width), 84);
                using (var grad = new LinearGradientBrush(faixa,
                    Color.FromArgb(10, 34, 40), Color.FromArgb(26, 14, 48), LinearGradientMode.Horizontal))
                    g.FillRectangle(grad, ClientRectangle);
                return;
            }
            Color fundo = Cores.BG;
            for (var c = pai; c != null; c = c.Parent)
            {
                if (c.BackColor != Color.Transparent) { fundo = c.BackColor; break; }
            }
            if (BackColor != Color.Transparent) fundo = BackColor;
            using (var b = new SolidBrush(fundo))
                g.FillRectangle(b, ClientRectangle);
        }
        protected override void OnPaintBackground(PaintEventArgs e) => PintarFundo(e.Graphics);
        protected override void OnPaint(PaintEventArgs e)
        {
            PintarFundo(e.Graphics);
            if (string.IsNullOrEmpty(Text)) return;
            var flags = TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix |
                        TextFormatFlags.EndEllipsis;
            switch (TextAlign)
            {
                case ContentAlignment.MiddleCenter:
                    flags |= TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter; break;
                case ContentAlignment.MiddleRight:
                    flags |= TextFormatFlags.Right | TextFormatFlags.VerticalCenter; break;
                case ContentAlignment.MiddleLeft:
                    flags |= TextFormatFlags.Left | TextFormatFlags.VerticalCenter; break;
                case ContentAlignment.TopCenter:
                    flags |= TextFormatFlags.HorizontalCenter | TextFormatFlags.Top; break;
                case ContentAlignment.TopRight:
                    flags |= TextFormatFlags.Right | TextFormatFlags.Top; break;
                case ContentAlignment.BottomLeft:
                    flags |= TextFormatFlags.Left | TextFormatFlags.Bottom; break;
                case ContentAlignment.BottomCenter:
                    flags |= TextFormatFlags.HorizontalCenter | TextFormatFlags.Bottom; break;
                case ContentAlignment.BottomRight:
                    flags |= TextFormatFlags.Right | TextFormatFlags.Bottom; break;
                default:
                    flags |= TextFormatFlags.Left | TextFormatFlags.Top; break;
            }
            TextRenderer.DrawText(e.Graphics, Text, Font, ClientRectangle,
                Enabled ? ForeColor : Cores.Muted, flags);
        }
    }

    partial class Janela
    {
        // ---------- v11.3: passo a passo ao vivo ----------
        // Toda operacao longa mostra o que esta fazendo, na hora: a gaveta do
        // registro abre sozinha, cada etapa vira uma linha, a saida do comando
        // chega linha a linha (streaming) e a barra inferior mostra a etapa
        // atual. Botao Cancelar aparece onde e seguro cancelar (winget e
        // comandos comuns); operacao critica (DISM/SFC/CHKDSK/restauracao)
        // nao oferece cancelamento para nao parar no meio de forma perigosa.
        CancellationTokenSource? ctsOperacao;
        System.Diagnostics.Process? processoOperacao;
        bool operacaoRodando = false;
        bool operacaoCancelavel = false;
        int operacaoId = 0;
        BotaoRedondo? btnCancelarOp;
        Label? statusOp;
        Label? indicadorRolagemMenu;

        void GarantirControlesOperacao()
        {
            if (btnCancelarOp != null) return;
            btnCancelarOp = new BotaoRedondo {
                Text = "Cancelar", Size = new Size(110, 30), Raio = 15, Visible = false,
                BackColor = Color.FromArgb(140, 40, 50), ForeColor = Cores.Texto,
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };
            btnCancelarOp.FlatAppearance.MouseOverBackColor = Cores.Vermelho;
            btnCancelarOp.Click += (s, e) => CancelarOperacao();
            barraLog.Controls.Add(btnCancelarOp);
            statusOp = new Etiqueta {
                Text = "", ForeColor = Cores.Accent, Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                Location = new Point(230, 7), Size = new Size(560, 18), BackColor = Cores.BG,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            barraLog.Controls.Add(statusOp);
        }

        // Abre a gaveta do registro (sem o usuario precisar clicar).
        void AbrirLogProgresso()
        {
            if (InvokeRequired) { BeginInvoke(new Action(AbrirLogProgresso)); return; }
            if (!logAberto)
            {
                logAberto = true;
                logWrap.Visible = true;
                errosLogNaoVistos = 0;
                AtualizarRotuloLog();
                AjustarLayoutResponsivo();
            }
            try { log.ScrollToCaret(); } catch { }
        }

        // Etapa atual: linha no registro + texto na barra inferior.
        void Etapa(string texto)
        {
            if (InvokeRequired) { BeginInvoke(new Action(() => Etapa(texto))); return; }
            GarantirControlesOperacao();
            if (statusOp != null) statusOp.Text = texto;
            Log(texto);
        }

        // Comeca uma operacao visivel. Se ela passar de ~1,2 s, a gaveta abre
        // sozinha (operacao instantanea nao fica piscando a tela).
        void IniciarOperacao(string nome, bool cancelavel, bool abrirJa = false)
        {
            if (InvokeRequired) { BeginInvoke(new Action(() => IniciarOperacao(nome, cancelavel, abrirJa))); return; }
            GarantirControlesOperacao();
            operacaoRodando = true;
            operacaoCancelavel = cancelavel;
            int id = ++operacaoId;
            if (btnCancelarOp != null)
            {
                btnCancelarOp.Visible = cancelavel;
                btnCancelarOp.Enabled = cancelavel;
                btnCancelarOp.Text = "Cancelar";
            }
            if (statusOp != null) statusOp.Text = "Executando: " + nome + "...";
            PosicionarControlesOperacao();
            if (abrirJa) AbrirLogProgresso();
            else
            {
                _ = Task.Run(async () =>
                {
                    await Task.Delay(1200);
                    if (operacaoRodando && operacaoId == id) AbrirLogProgresso();
                });
            }
        }

        void EncerrarOperacao(string resultado)
        {
            if (InvokeRequired) { BeginInvoke(new Action(() => EncerrarOperacao(resultado))); return; }
            operacaoRodando = false;
            operacaoCancelavel = false;
            processoOperacao = null;
            try { ctsOperacao?.Dispose(); } catch { }
            ctsOperacao = null;
            GarantirControlesOperacao();
            if (btnCancelarOp != null) btnCancelarOp.Visible = false;
            if (statusOp != null) statusOp.Text = resultado;
        }

        void PosicionarControlesOperacao()
        {
            if (btnCancelarOp == null || statusOp == null) return;
            int direita = barraLog.Width;
            btnLog.Left = direita - btnLog.Width;
            btnCancelarOp.Left = btnLog.Left - btnCancelarOp.Width - 10;
            statusOp.Width = Math.Max(80, btnCancelarOp.Left - statusOp.Left - 12);
        }

        void CancelarOperacao()
        {
            if (!operacaoRodando || !operacaoCancelavel) return;
            if (btnCancelarOp != null) { btnCancelarOp.Enabled = false; btnCancelarOp.Text = "Cancelando..."; }
            Etapa("Cancelando a operação a seu pedido...");
            try { ctsOperacao?.Cancel(); } catch { }
            try
            {
                if (processoOperacao != null && !processoOperacao.HasExited)
                    processoOperacao.Kill(true);
            }
            catch { }
        }

        // Linha de saida do comando, limpa para leitura (sem spinner, sem ANSI,
        // sem barra de progresso repetida do winget).
        string? ultimaLinhaProgresso;
        void LinhaSaida(string linha)
        {
            if (linha == null) return;
            string t = linha.Replace("\r", "").TrimEnd();
            // remove sequencias ANSI
            t = System.Text.RegularExpressions.Regex.Replace(t, "\u001b\\[[0-9;]*[A-Za-z]", "");
            string limpa = t.Trim();
            if (limpa == "") return;
            if (limpa.Trim('-', '\\', '|', '/', ' ', '.', '_') == "") return; // spinner
            bool ehProgresso = limpa.Contains("█") || limpa.Contains("▒") ||
                System.Text.RegularExpressions.Regex.IsMatch(limpa, @"^\d+([.,]\d+)?\s*%");
            if (ehProgresso)
            {
                // progresso: atualiza a barra de status, sem inundar o registro
                string pct = System.Text.RegularExpressions.Regex.Match(limpa, @"\d+([.,]\d+)?\s*%").Value;
                if (pct != "" && pct != ultimaLinhaProgresso)
                {
                    ultimaLinhaProgresso = pct;
                    if (InvokeRequired) BeginInvoke(new Action(() => { if (statusOp != null) statusOp.Text = "Progresso: " + pct; }));
                    else if (statusOp != null) statusOp.Text = "Progresso: " + pct;
                }
                return;
            }
            if (limpa.Length > 240) limpa = limpa.Substring(0, 240) + "...";
            Log("    " + limpa);
        }

        // ---------- barras de rolagem escuras (tema do app) ----------
        [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
        static extern int SetWindowTheme(IntPtr hwnd, string? subAppName, string? subIdList);

        void EscurecerRolagens(Control raiz)
        {
            try
            {
                // v11.4: so paineis (barras de rolagem). Aplicar o tema do
                // Explorer em TextBox fazia a gaveta do registro pintar um
                // degradê cinza por cima da cor solida do tema.
                if (raiz.IsHandleCreated && (raiz is Panel || raiz is ListBox))
                    SetWindowTheme(raiz.Handle, "DarkMode_Explorer", null);
            }
            catch { }
            foreach (Control filho in raiz.Controls) EscurecerRolagens(filho);
        }
    }
}
