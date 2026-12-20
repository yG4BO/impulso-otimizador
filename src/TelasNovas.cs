using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Management;
using System.Net;
using System.Net.Http;
using System.Net.NetworkInformation;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Win32;

namespace Impulso
{
    // Telas novas: Testes, Instalar apps, Limpeza, Inicializacao, Jogos, Checkup, Ferramentas.
    // Reaproveita os helpers da Janela (NovoPainel, CardBase, Log, RodarPS, Toggle, Icone,
    // Cores, hw, LiberarMemoria, AjusteLigado, AplicarAjuste). Helpers proprios levam prefixo Novo_.
    partial class Janela
    {
        // ---------- tipos auxiliares ----------
        class Novo_PainelDesenho : Panel
        {
            public Novo_PainelDesenho()
            {
                DoubleBuffered = true;
                SetStyle(ControlStyles.ResizeRedraw, true);
            }
        }
        class Novo_AppInfo
        {
            public string Categoria = "", Nome = "", Desc = "", Id = "", Icone = "engrenagem";
        }
        class Novo_CatLimpeza
        {
            public string Nome = "", Desc = "", Icone = "vassoura";
            public string[] Pastas = new string[0];
            public string[] Padroes = new string[0]; // "pasta|*.db"
            public bool PararUpdate = false;
            public bool SomenteAntigos24h = false; // temporarios: poupa arquivo recente
            public CaixaMarcacao Chk = new CaixaMarcacao();
            public Label Lbl = new Etiqueta();
            public long Bytes = -1;
        }
        class Novo_EntradaInicio
        {
            public string Nome = "", Comando = "", Origem = "";
            public string RaizNome = "";      // HKCU ou HKLM (entradas de registro)
            public string ChaveAprovado = ""; // subchave StartupApproved correspondente
            public bool EhAtalho = false;
            public string Caminho = "";       // caminho do .lnk (entradas de atalho)
            public bool Ativo = true;
            public bool Protegido = false;
        }
        class Novo_JogoSteam
        {
            public string Nome = "", AppId = "";
        }
        class Novo_ItemCheckup
        {
            public string Titulo = "", Resultado = "", Dica = "";
            public bool? Ok = null; // true = ok, false = melhorar, null = so informativo
        }

        // ---------- helpers genericos ----------
        Button Novo_Botao(Control pai, string texto, int x, int y, int w, int h, Color fundo)
        {
            var b = new BotaoRedondo { Raio = 15,
                Text = texto, Location = new Point(x, y), Size = new Size(w, h),
                BackColor = fundo, ForeColor = Cores.Texto, FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand, Font = new Font("Segoe UI", 9.5f, FontStyle.Bold)
            };
            b.FlatAppearance.BorderSize = 0;
            b.FlatAppearance.MouseOverBackColor = Cores.Accent;
            pai.Controls.Add(b);
            return b;
        }
        Label Novo_Label(Control pai, string texto, int x, int y, int w, int h, Color cor,
                         float tamanho = 10f, bool negrito = false)
        {
            var l = new Etiqueta {
                Text = texto, Location = new Point(x, y), Size = new Size(w, h),
                ForeColor = cor, BackColor = Color.Transparent,
                Font = new Font("Segoe UI", tamanho, negrito ? FontStyle.Bold : FontStyle.Regular)
            };
            pai.Controls.Add(l);
            return l;
        }
        CaixaMarcacao Novo_Check(Control pai, string texto, int x, int y, int w, bool marcado)
        {
            var c = new CaixaMarcacao {
                Text = texto, Location = new Point(x, y), Size = new Size(w, 26),
                ForeColor = Cores.Texto, BackColor = Color.Transparent, Checked = marcado,
                Font = new Font("Segoe UI", 9.5f)
            };
            pai.Controls.Add(c);
            return c;
        }
        // Cabecalho padrao dentro de um card largo (icone + titulo + descricao). Conteudo a partir de y=80.
        void Novo_TituloCard(Panel card, string icone, string titulo, string desc)
        {
            card.Controls.Add(new Icone(icone, Cores.CorIcone(icone), 36) { Location = new Point(20, 16) });
            Novo_Label(card, titulo, 68, 16, card.Width - 90, 26, Cores.Texto, 12f, true);
            Novo_Label(card, desc, 68, 44, card.Width - 90, 34, Cores.Muted, 9f);
        }
        void Novo_LimparContainer(Panel container)
        {
            while (container.Controls.Count > 0)
            {
                var c = container.Controls[0];
                container.Controls.Remove(c);
                c.Dispose();
            }
        }
        void Novo_Espacador(Panel p, int y)
        {
            p.Controls.Add(new Etiqueta { Text = "", Location = new Point(26, y), Size = new Size(10, 10) });
        }
        string Novo_Truncar(string s, int max)
        {
            if (s == null) return "";
            s = s.Replace("\r", " ").Replace("\n", " ");
            return s.Length <= max ? s : s.Substring(0, max - 3) + "...";
        }
        string Novo_FormatarBytes(long bytes)
        {
            if (bytes < 0) return "-";
            if (bytes >= 1073741824L) return (bytes / 1073741824.0).ToString("0.00") + " GB";
            if (bytes >= 1048576L) return (bytes / 1048576.0).ToString("0.0") + " MB";
            if (bytes >= 1024L) return (bytes / 1024.0).ToString("0") + " KB";
            return bytes + " B";
        }
        // Executa um processo capturando a saida, sem travar a interface.
        // v11.3: stdout/stderr chegam LINHA A LINHA (streaming) e cada linha
        // pode ser mostrada na hora via aoLinha (passo a passo). Sem deadlock
        // de pipe cheio, com timeout honesto e cancelamento opcional (botao
        // Cancelar mata a arvore do processo filho).
        async Task<(int codigo, string saida, bool timeout)> Novo_RodarProcesso(
            string arquivo, string argumentos, int timeoutMs = 0,
            Action<string>? aoLinha = null, bool cancelavel = false)
        {
            try
            {
                var psi = new ProcessStartInfo(arquivo, argumentos) {
                    CreateNoWindow = true, UseShellExecute = false,
                    RedirectStandardOutput = true, RedirectStandardError = true
                };
                try { psi.StandardOutputEncoding = Encoding.UTF8; psi.StandardErrorEncoding = Encoding.UTF8; } catch { }
                using (var proc = Process.Start(psi))
                {
                    if (proc == null) return (-1, "", false);
                    var acumulado = new StringBuilder();
                    var trava = new object();
                    void Receber(string? linha)
                    {
                        if (linha == null) return;
                        lock (trava) acumulado.AppendLine(linha);
                        try { aoLinha?.Invoke(linha); } catch { }
                    }
                    proc.OutputDataReceived += (s, e) => Receber(e.Data);
                    proc.ErrorDataReceived += (s, e) => Receber(e.Data);
                    proc.BeginOutputReadLine();
                    proc.BeginErrorReadLine();
                    if (cancelavel)
                    {
                        processoOperacao = proc;
                        ctsOperacao = new CancellationTokenSource();
                    }
                    bool estourou = false, cancelado = false;
                    using (var ctsTimeout = timeoutMs > 0
                        ? new CancellationTokenSource(timeoutMs)
                        : new CancellationTokenSource())
                    using (var ctsLigado = CancellationTokenSource.CreateLinkedTokenSource(
                        ctsTimeout.Token,
                        cancelavel && ctsOperacao != null ? ctsOperacao.Token : CancellationToken.None))
                    {
                        try { await proc.WaitForExitAsync(ctsLigado.Token); }
                        catch (OperationCanceledException)
                        {
                            cancelado = cancelavel && ctsOperacao != null && ctsOperacao.IsCancellationRequested;
                            estourou = !cancelado;
                            try { proc.Kill(true); } catch { }
                            try { await proc.WaitForExitAsync(); } catch { }
                        }
                    }
                    // Espera curta pelas ultimas linhas das streams.
                    try { await Task.WhenAny(Task.Run(() => proc.WaitForExit()), Task.Delay(3000)); } catch { }
                    string saida;
                    lock (trava) saida = acumulado.ToString().Trim();
                    if (cancelado) saida = (saida + "\n[cancelado pelo usuário]").Trim();
                    int cod;
                    try { cod = (estourou || cancelado) ? -1 : proc.ExitCode; } catch { cod = -1; }
                    if (cancelavel && processoOperacao == proc) processoOperacao = null;
                    return (cod, saida, estourou);
                }
            }
            catch (Exception ex) { return (-1, "ERRO: " + ex.Message, false); }
        }
        bool Novo_FoiCancelado(string saida) => saida != null && saida.Contains("[cancelado pelo usuário]");
        // PowerShell silencioso que devolve a saida (para consultas). Acoes visiveis usam RodarPS.
        async Task<string> Novo_PS_Saida(string comando, int timeoutMs = 60000)
        {
            var r = await Novo_RodarProcesso("powershell",
                "-NoProfile -ExecutionPolicy Bypass -Command \"" + comando.Replace("\"", "\\\"") + "\"", timeoutMs);
            return r.saida;
        }
        // Agenda uma acao na thread da interface, com novas tentativas se a janela ainda nao abriu.
        void Novo_UI(Action acao, int tentativas = 0)
        {
            try
            {
                if (IsDisposed) return;
                if (IsHandleCreated)
                {
                    if (InvokeRequired) BeginInvoke(acao);
                    else acao();
                }
                else if (tentativas < 40)
                {
                    _ = Task.Run(async () => { await Task.Delay(250); Novo_UI(acao, tentativas + 1); });
                }
            }
            catch { }
        }

        // ---------- 1. Testes ----------
        bool novo_pingRodando = false;
        CancellationTokenSource novo_pingCts = new CancellationTokenSource();
        readonly object novo_pingLock = new object();
        List<long> novo_pingHist = new List<long>(); // ultimos pings; -1 = perda
        int novo_pingEnviados = 0, novo_pingRecebidos = 0, novo_pingJitterQtd = 0;
        double novo_pingSoma = 0, novo_pingMin = 0, novo_pingMax = 0, novo_pingJitterSoma = 0;
        long novo_pingUltima = -1;

        void Novo_PingZerar()
        {
            lock (novo_pingLock)
            {
                novo_pingHist.Clear();
                novo_pingEnviados = 0; novo_pingRecebidos = 0; novo_pingJitterQtd = 0;
                novo_pingSoma = 0; novo_pingMin = 0; novo_pingMax = 0; novo_pingJitterSoma = 0;
                novo_pingUltima = -1;
            }
        }
        string Novo_PingStats()
        {
            lock (novo_pingLock)
            {
                double perda = novo_pingEnviados > 0
                    ? (novo_pingEnviados - novo_pingRecebidos) * 100.0 / novo_pingEnviados : 0;
                double media = novo_pingRecebidos > 0 ? novo_pingSoma / novo_pingRecebidos : 0;
                double jitter = novo_pingJitterQtd > 0 ? novo_pingJitterSoma / novo_pingJitterQtd : 0;
                return "Enviados: " + novo_pingEnviados + "    Recebidos: " + novo_pingRecebidos +
                       "    Perda: " + perda.ToString("0.0") + "%\n" +
                       "Latência: min " + novo_pingMin.ToString("0") + " ms   média " + media.ToString("0.0") +
                       " ms   max " + novo_pingMax.ToString("0") + " ms    Jitter: " + jitter.ToString("0.0") + " ms";
            }
        }

        void MontarTestes()
        {
            var p = NovoPainel("Testes", "Ping contínuo com gráfico, CPS e polling do mouse, velocidade da internet e testes do monitor.");
            int y = 96;

            // ----- (a) Perda de pacotes -----
            var cardPing = CardBase(p, 26, y, 944, 322);
            Novo_TituloCard(cardPing, "rede", "Perda de pacotes (ping contínuo)",
                "Envia 1 ping por segundo para 1.1.1.1. Deixe rodando durante a partida: barra vermelha no gráfico = pacote perdido.");
            var lblPing = Novo_Label(cardPing, Novo_PingStats(), 58, 80, 640, 44, Cores.Texto, 10.5f);
            var btnPing = Novo_Botao(cardPing, "Iniciar", 712, 80, 100, 40, Cores.Roxo);
            var btnPingZerar = Novo_Botao(cardPing, "Zerar", 822, 80, 100, 40, Cores.Card2);
            var grafico = new Novo_PainelDesenho {
                Location = new Point(14, 134), Size = new Size(916, 172), BackColor = Color.FromArgb(8, 9, 18)
            };
            grafico.Paint += (s2, e2) =>
            {
                var g = e2.Graphics;
                long[] hist;
                lock (novo_pingLock) hist = novo_pingHist.ToArray();
                int w = grafico.Width, h = grafico.Height;
                long maior = 50;
                foreach (var v in hist) if (v > maior) maior = v;
                double escala = maior * 1.2;
                using (var penGrade = new Pen(Color.FromArgb(38, 42, 70)))
                {
                    for (int i = 1; i <= 3; i++)
                    {
                        int yy = h - (int)(h * i / 4.0);
                        g.DrawLine(penGrade, 0, yy, w, yy);
                    }
                }
                using (var f = new Font("Segoe UI", 7.5f))
                using (var b = new SolidBrush(Cores.Muted))
                {
                    g.DrawString(escala.ToString("0") + " ms", f, b, 4, 2);
                    g.DrawString("0", f, b, 4, h - 16);
                    if (hist.Length == 0)
                        g.DrawString("Clique em Iniciar para começar a medir.", f, b, w / 2 - 110, h / 2 - 8);
                }
                float larguraBarra = w / 60f;
                for (int i = 0; i < hist.Length; i++)
                {
                    float x = i * larguraBarra;
                    if (hist[i] < 0)
                    {
                        using (var b = new SolidBrush(Cores.Vermelho))
                            g.FillRectangle(b, x + 1, 4, Math.Max(2f, larguraBarra - 2), h - 8);
                    }
                    else
                    {
                        int altura = Math.Max(3, (int)(hist[i] / escala * (h - 24)));
                        Color cor = hist[i] >= 200 ? Cores.Vermelho : hist[i] >= 100 ? Cores.Amarelo : Cores.Accent;
                        using (var b = new SolidBrush(cor))
                            g.FillRectangle(b, x + 1, h - altura, Math.Max(2f, larguraBarra - 2), altura);
                    }
                }
                using (var pen = new Pen(Cores.Borda))
                    g.DrawRectangle(pen, 0, 0, w - 1, h - 1);
            };
            cardPing.Controls.Add(grafico);
            btnPingZerar.Click += (s2, e2) =>
            {
                Novo_PingZerar();
                lblPing.Text = Novo_PingStats();
                grafico.Invalidate();
            };
            btnPing.Click += async (s2, e2) =>
            {
                if (novo_pingRodando)
                {
                    novo_pingCts.Cancel();
                    return;
                }
                novo_pingRodando = true;
                novo_pingCts = new CancellationTokenSource();
                var ct = novo_pingCts.Token;
                btnPing.Text = "Parar";
                btnPing.BackColor = Color.FromArgb(140, 40, 50);
                Log("Ping contínuo iniciado (1.1.1.1, 1 por segundo).");
                try
                {
                    while (!ct.IsCancellationRequested)
                    {
                        long resultado = -1;
                        try
                        {
                            using (var ping = new Ping())
                            {
                                var resp = await ping.SendPingAsync(IPAddress.Parse("1.1.1.1"), 1000);
                                if (resp.Status == IPStatus.Success) resultado = resp.RoundtripTime;
                            }
                        }
                        catch { resultado = -1; }
                        lock (novo_pingLock)
                        {
                            novo_pingEnviados++;
                            if (resultado >= 0)
                            {
                                novo_pingRecebidos++;
                                novo_pingSoma += resultado;
                                if (novo_pingRecebidos == 1 || resultado < novo_pingMin) novo_pingMin = resultado;
                                if (resultado > novo_pingMax) novo_pingMax = resultado;
                                if (novo_pingUltima >= 0)
                                {
                                    novo_pingJitterSoma += Math.Abs(resultado - novo_pingUltima);
                                    novo_pingJitterQtd++;
                                }
                                novo_pingUltima = resultado;
                            }
                            else novo_pingUltima = -1;
                            novo_pingHist.Add(resultado);
                            if (novo_pingHist.Count > 60) novo_pingHist.RemoveAt(0);
                        }
                        if (!lblPing.IsDisposed) lblPing.Text = Novo_PingStats();
                        if (!grafico.IsDisposed) grafico.Invalidate();
                        try { await Task.Delay(700, ct); } catch (TaskCanceledException) { break; }
                    }
                }
                catch (Exception ex) { Log("ERRO no ping: " + ex.Message); }
                novo_pingRodando = false;
                if (!btnPing.IsDisposed)
                {
                    btnPing.Text = "Iniciar";
                    btnPing.BackColor = Cores.Roxo;
                }
                Log("Ping parado. " + Novo_PingStats().Replace("\n", " | "));
            };
            // para o ping ao sair da tela, para nao medir escondido
            p.VisibleChanged += (s2, e2) => { if (!p.Visible && novo_pingRodando) novo_pingCts.Cancel(); };
            y += 322 + 14;

            // ----- (b) Mouse: CPS + polling -----
            var cardMouse = CardBase(p, 26, y, 944, 356);
            Novo_TituloCard(cardMouse, "mouse", "Mouse: CPS e polling rate",
                "Esquerda: quantos cliques por segundo você faz. Direita: estimativa de quantas posições por segundo o mouse reporta.");
            int cpsDuracao = 5, cpsCliques = 0;
            bool cpsRodando = false, cpsTerminado = false;
            double cpsMax = 0;
            var cpsSw = new Stopwatch();
            var lblCps = Novo_Label(cardMouse, "Teste de 5s armado: clique na área para começar.", 14, 306, 440, 40, Cores.Muted, 9.5f);
            var areaCps = new Novo_PainelDesenho {
                Location = new Point(14, 96), Size = new Size(440, 158), BackColor = Color.FromArgb(8, 9, 18),
                Cursor = Cursors.Hand
            };
            areaCps.Paint += (s2, e2) =>
            {
                var g = e2.Graphics;
                using (var pen = new Pen(Cores.Accent, 2))
                    g.DrawRectangle(pen, 1, 1, areaCps.Width - 3, areaCps.Height - 3);
                string grande = cpsCliques.ToString();
                using (var f = new Font("Segoe UI", 44, FontStyle.Bold))
                {
                    var tam = g.MeasureString(grande, f);
                    g.DrawString(grande, f, Brushes.White, (areaCps.Width - tam.Width) / 2, 34);
                }
                string sub = cpsTerminado ? "teste encerrado - reinicie para tentar de novo"
                           : cpsRodando ? "clique! clique! clique!" : "clique aqui para começar";
                using (var f = new Font("Segoe UI", 10))
                using (var b = new SolidBrush(Cores.Muted))
                {
                    var tam = g.MeasureString(sub, f);
                    g.DrawString(sub, f, b, (areaCps.Width - tam.Width) / 2, 116);
                }
            };
            cardMouse.Controls.Add(areaCps);
            var timerCps = new System.Windows.Forms.Timer { Interval = 50 };
            Action cpsReiniciar = () =>
            {
                cpsCliques = 0; cpsRodando = false; cpsTerminado = false; cpsMax = 0;
                cpsSw.Reset(); timerCps.Stop();
                lblCps.Text = "Teste de " + cpsDuracao + "s armado: clique na área para começar.";
                areaCps.Invalidate();
            };
            timerCps.Tick += (s2, e2) =>
            {
                if (!cpsRodando) return;
                double decorrido = cpsSw.Elapsed.TotalSeconds;
                double atual = decorrido > 0.05 ? cpsCliques / decorrido : 0;
                if (decorrido > 0.5 && atual > cpsMax) cpsMax = atual;
                if (decorrido >= cpsDuracao)
                {
                    cpsRodando = false; cpsTerminado = true;
                    timerCps.Stop(); cpsSw.Stop();
                    double final = cpsCliques / (double)cpsDuracao;
                    if (final > cpsMax) cpsMax = final;
                    lblCps.Text = "Resultado: " + cpsCliques + " cliques em " + cpsDuracao + "s = " +
                                  final.ToString("0.0") + " CPS (máximo no teste: " + cpsMax.ToString("0.0") + " CPS).";
                    Log("Teste CPS " + cpsDuracao + "s: " + cpsCliques + " cliques, " + final.ToString("0.0") + " CPS.");
                }
                else
                {
                    lblCps.Text = "Cliques: " + cpsCliques + "   CPS atual: " + atual.ToString("0.0") +
                                  "   CPS máximo: " + cpsMax.ToString("0.0") +
                                  "   Restam: " + (cpsDuracao - decorrido).ToString("0.0") + "s";
                }
                areaCps.Invalidate();
            };
            areaCps.MouseDown += (s2, e2) =>
            {
                if (e2.Button != MouseButtons.Left || cpsTerminado) return;
                if (!cpsRodando)
                {
                    cpsRodando = true;
                    cpsSw.Restart();
                    timerCps.Start();
                }
                cpsCliques++;
                areaCps.Invalidate();
            };
            Novo_Botao(cardMouse, "Teste 5s", 14, 262, 100, 36, Cores.Card2).Click += (s2, e2) => { cpsDuracao = 5; cpsReiniciar(); };
            Novo_Botao(cardMouse, "Teste 10s", 124, 262, 100, 36, Cores.Card2).Click += (s2, e2) => { cpsDuracao = 10; cpsReiniciar(); };
            Novo_Botao(cardMouse, "Reiniciar", 234, 262, 110, 36, Cores.Roxo).Click += (s2, e2) => cpsReiniciar();

            int pollEventos = 0, pollAtual = 0, pollMax = 0;
            var pollUltimo = new Point(-1, -1);
            var lblPoll = Novo_Label(cardMouse,
                "Polling estimado: 0 Hz (máximo: 0 Hz). Mexa o mouse rápido em círculos dentro da área.\n" +
                "E uma estimativa: o Windows limita os eventos entregues ao programa.",
                490, 306, 440, 44, Cores.Muted, 9.5f);
            var areaPoll = new Novo_PainelDesenho {
                Location = new Point(490, 96), Size = new Size(440, 158), BackColor = Color.FromArgb(8, 9, 18)
            };
            areaPoll.Paint += (s2, e2) =>
            {
                var g = e2.Graphics;
                using (var pen = new Pen(Cores.Roxo, 2))
                    g.DrawRectangle(pen, 1, 1, areaPoll.Width - 3, areaPoll.Height - 3);
                string grande = pollAtual + " Hz";
                using (var f = new Font("Segoe UI", 36, FontStyle.Bold))
                {
                    var tam = g.MeasureString(grande, f);
                    g.DrawString(grande, f, Brushes.White, (areaPoll.Width - tam.Width) / 2, 38);
                }
                using (var f = new Font("Segoe UI", 10))
                using (var b = new SolidBrush(Cores.Muted))
                {
                    string sub = "mova o mouse aqui dentro, sem parar";
                    var tam = g.MeasureString(sub, f);
                    g.DrawString(sub, f, b, (areaPoll.Width - tam.Width) / 2, 116);
                }
            };
            areaPoll.MouseMove += (s2, e2) =>
            {
                if (e2.Location != pollUltimo)
                {
                    pollEventos++;
                    pollUltimo = e2.Location;
                }
            };
            cardMouse.Controls.Add(areaPoll);
            var timerPoll = new System.Windows.Forms.Timer { Interval = 1000 };
            timerPoll.Tick += (s2, e2) =>
            {
                pollAtual = pollEventos;
                pollEventos = 0;
                if (pollAtual > pollMax) pollMax = pollAtual;
                if (!lblPoll.IsDisposed)
                    lblPoll.Text = "Polling estimado: " + pollAtual + " Hz (máximo: " + pollMax + " Hz). " +
                                   "Mexa o mouse rápido em círculos dentro da área.\n" +
                                   "E uma estimativa: o Windows limita os eventos entregues ao programa.";
                if (!areaPoll.IsDisposed) areaPoll.Invalidate();
            };
            p.VisibleChanged += (s2, e2) => { if (p.Visible) timerPoll.Start(); else timerPoll.Stop(); };
            Novo_Botao(cardMouse, "Zerar máximo", 490, 262, 140, 36, Cores.Card2).Click += (s2, e2) => { pollMax = 0; };
            y += 356 + 14;

            // ----- (c) Velocidade de internet -----
            var cardVel = CardBase(p, 26, y, 944, 216);
            Novo_TituloCard(cardVel, "rede", "Velocidade de internet (download)",
                "Baixa um arquivo de teste de 25 MB do servidor da Cloudflare e mede a velocidade real. Atenção: consome cerca de 25 MB do seu plano.");
            var barraVel = new BarraProgressoNeon {
                Location = new Point(14, 104), Size = new Size(916, 22)
            };
            cardVel.Controls.Add(barraVel);
            var lblVel = Novo_Label(cardVel, "Nenhum teste ainda nesta sessão.", 14, 136, 700, 56, Cores.Muted, 10.5f);
            var btnVel = Novo_Botao(cardVel, "Testar velocidade", 712, 136, 218, 44, Cores.Roxo);
            btnVel.Click += async (s2, e2) =>
            {
                btnVel.Enabled = false;
                barraVel.Value = 0;
                lblVel.ForeColor = Cores.Texto;
                lblVel.Text = "Baixando arquivo de teste (25 MB)...";
                Etapa("▶ Teste de velocidade: baixando 25 MB da Cloudflare para medir...");
                try
                {
                    const long totalEsperado = 25000000;
                    long baixado = 0;
                    var sw = Stopwatch.StartNew();
                    using (var http = new HttpClient { Timeout = TimeSpan.FromSeconds(90) })
                    using (var resp = await http.GetAsync("https://speed.cloudflare.com/__down?bytes=25000000",
                               HttpCompletionOption.ResponseHeadersRead))
                    {
                        resp.EnsureSuccessStatusCode();
                        using (var fluxo = await resp.Content.ReadAsStreamAsync())
                        {
                            var buffer = new byte[81920];
                            long ultimoUpdate = 0;
                            int lido;
                            while ((lido = await fluxo.ReadAsync(buffer, 0, buffer.Length)) > 0)
                            {
                                baixado += lido;
                                if (sw.ElapsedMilliseconds - ultimoUpdate > 150)
                                {
                                    ultimoUpdate = sw.ElapsedMilliseconds;
                                    double mbpsParcial = baixado * 8.0 / sw.Elapsed.TotalSeconds / 1000000.0;
                                    barraVel.Value = (int)Math.Min(100, baixado * 100.0 / totalEsperado);
                                    lblVel.Text = "Baixando... " + (baixado / 1048576.0).ToString("0.0") + " MB de 25 MB - " +
                                                  mbpsParcial.ToString("0") + " Mbps até agora";
                                }
                            }
                        }
                    }
                    sw.Stop();
                    double mbps = baixado * 8.0 / sw.Elapsed.TotalSeconds / 1000000.0;
                    barraVel.Value = 100;
                    // ping medio logo depois do download
                    double somaPing = 0; int okPing = 0;
                    for (int i = 0; i < 4; i++)
                    {
                        try
                        {
                            using (var ping = new Ping())
                            {
                                var r = await ping.SendPingAsync(IPAddress.Parse("1.1.1.1"), 1000);
                                if (r.Status == IPStatus.Success) { somaPing += r.RoundtripTime; okPing++; }
                            }
                        }
                        catch { }
                    }
                    string pingTxt = okPing > 0 ? (somaPing / okPing).ToString("0") + " ms" : "sem resposta";
                    lblVel.Text = "Download: " + mbps.ToString("0.0") + " Mbps (" + (baixado / 1048576.0).ToString("0.0") +
                                  " MB em " + sw.Elapsed.TotalSeconds.ToString("0.0") + "s)\nPing médio (1.1.1.1): " + pingTxt;
                    Etapa("✔ Velocidade: " + mbps.ToString("0.0") + " Mbps de download, ping médio " + pingTxt + ".");
                }
                catch (Exception ex)
                {
                    lblVel.ForeColor = Cores.Vermelho;
                    lblVel.Text = "Não foi possível concluir o teste: " + ex.Message;
                    Log("ERRO no teste de velocidade: " + ex.Message);
                }
                btnVel.Enabled = true;
            };
            y += 216 + 14;

            // ----- (d) Monitor -----
            var cardMon = CardBase(p, 26, y, 944, 238);
            Novo_TituloCard(cardMon, "monitor", "Monitor: pixels mortos e ghosting",
                "Detectado: " + hw.Monitor + " - " + (hw.Resolucao != "" ? hw.Resolucao : "resolução não lida") +
                " @ " + (hw.Hz > 0 ? hw.Hz + " Hz" : "Hz não lido") +
                ". Se o seu monitor suporta mais Hz, confira em Configurações > Sistema > Tela > Tela avançada.");
            Novo_Label(cardMon,
                "Pixels mortos: a tela fica toda de uma cor; clique para trocar (preto, branco, vermelho, verde, azul, cinza) e procure pontinhos de outra cor. Esc fecha.\n" +
                "Ghosting: uma caixa neon atravessa a tela; observe o rastro atras dela (quanto menor, melhor a resposta do painel). Esc fecha, clique pausa.",
                14, 86, 916, 58, Cores.Muted, 9.5f);
            Novo_Botao(cardMon, "Teste de pixels mortos (tela cheia)", 14, 160, 340, 48, Cores.Roxo).Click += (s2, e2) =>
            {
                try { Novo_AbrirTestePixels(); }
                catch (Exception ex) { Log("ERRO no teste de pixels: " + ex.Message); }
            };
            Novo_Botao(cardMon, "Teste de ghosting", 374, 160, 260, 48, Cores.Card2).Click += (s2, e2) =>
            {
                try { Novo_AbrirGhosting(); }
                catch (Exception ex) { Log("ERRO no teste de ghosting: " + ex.Message); }
            };
            y += 238 + 14;
            Novo_Espacador(p, y + 10);
        }

        void Novo_AbrirTestePixels()
        {
            var cores = new[] { Color.Black, Color.White, Color.Red, Color.Lime, Color.Blue, Color.Gray };
            var nomes = new[] { "preto", "branco", "vermelho", "verde", "azul", "cinza" };
            int indice = 0;
            var f = new Form {
                FormBorderStyle = FormBorderStyle.None, WindowState = FormWindowState.Maximized,
                TopMost = true, KeyPreview = true, BackColor = cores[0], Text = "Teste de pixels mortos",
                Cursor = Cursors.Hand
            };
            var dica = new Etiqueta {
                Dock = DockStyle.Bottom, Height = 34, TextAlign = ContentAlignment.MiddleCenter,
                BackColor = Color.Transparent, ForeColor = Color.White,
                Font = new Font("Segoe UI", 11, FontStyle.Bold),
                Text = "Cor: preto - clique para trocar de cor, Esc para sair"
            };
            f.Controls.Add(dica);
            Action trocar = () =>
            {
                indice = (indice + 1) % cores.Length;
                f.BackColor = cores[indice];
                dica.ForeColor = cores[indice] == Color.White || cores[indice] == Color.Lime ? Color.Black : Color.White;
                dica.Text = "Cor: " + nomes[indice] + " - clique para trocar de cor, Esc para sair";
            };
            f.Click += (s2, e2) => trocar();
            dica.Click += (s2, e2) => trocar();
            f.KeyDown += (s2, e2) =>
            {
                if (e2.KeyCode == Keys.Escape) f.Close();
                else if (e2.KeyCode == Keys.Space || e2.KeyCode == Keys.Enter) trocar();
            };
            f.ShowDialog(this);
            f.Dispose();
        }

        void Novo_AbrirGhosting()
        {
            var f = new Form {
                Size = new Size(920, 620), StartPosition = FormStartPosition.CenterScreen,
                BackColor = Color.FromArgb(5, 5, 12), KeyPreview = true,
                Text = "Teste de ghosting - Esc fecha, clique pausa"
            };
            var area = new Novo_PainelDesenho { Dock = DockStyle.Fill, BackColor = Color.FromArgb(5, 5, 12) };
            f.Controls.Add(area);
            float posX = 40, velocidade = 11;
            bool pausado = false;
            var rastro = new Queue<PointF>();
            area.Paint += (s2, e2) =>
            {
                var g = e2.Graphics;
                int centroY = area.Height / 2 - 35;
                int i = 0;
                foreach (var pt in rastro)
                {
                    int alfa = 12 + i * 10;
                    using (var b = new SolidBrush(Color.FromArgb(Math.Min(140, alfa), Cores.Accent)))
                        g.FillRectangle(b, pt.X, centroY, 70, 70);
                    i++;
                }
                using (var b = new SolidBrush(Cores.Accent))
                    g.FillRectangle(b, posX, centroY, 70, 70);
                using (var pen = new Pen(Color.White, 2))
                    g.DrawRectangle(pen, posX, centroY, 70, 70);
                using (var fonte = new Font("Segoe UI", 11, FontStyle.Bold))
                using (var b = new SolidBrush(Cores.Muted))
                    g.DrawString(pausado ? "PAUSADO - clique para continuar (Esc fecha)"
                                         : "Observe o rastro atras da caixa neon (Esc fecha, clique pausa)",
                                 fonte, b, 16, 14);
            };
            var timer = new System.Windows.Forms.Timer { Interval = 15 };
            timer.Tick += (s2, e2) =>
            {
                if (pausado || area.IsDisposed) return;
                rastro.Enqueue(new PointF(posX, 0));
                while (rastro.Count > 14) rastro.Dequeue();
                posX += velocidade;
                if (posX > area.Width - 90) { posX = area.Width - 90; velocidade = -Math.Abs(velocidade); rastro.Clear(); }
                if (posX < 20) { posX = 20; velocidade = Math.Abs(velocidade); rastro.Clear(); }
                area.Invalidate();
            };
            area.Click += (s2, e2) => { pausado = !pausado; area.Invalidate(); };
            f.KeyDown += (s2, e2) => { if (e2.KeyCode == Keys.Escape) f.Close(); };
            f.FormClosed += (s2, e2) => { timer.Stop(); timer.Dispose(); };
            f.Show(this);
            timer.Start();
        }

        // ---------- 2. Instalar apps (winget) ----------
        List<Novo_AppInfo> Novo_ListaApps()
        {
            var lista = new List<Novo_AppInfo>();
            void Add(string cat, string nome, string desc, string id, string icone) =>
                lista.Add(new Novo_AppInfo { Categoria = cat, Nome = nome, Desc = desc, Id = id, Icone = icone });

            Add("Favoritos dos gamers", "Discord", "Voz e texto com a galera da partida", "Discord.Discord", "gamepad");
            Add("Favoritos dos gamers", "Steam", "A maior loja de jogos do PC", "Valve.Steam", "gamepad");
            Add("Favoritos dos gamers", "Epic Games Launcher", "Loja da Epic, com jogo grátis toda semana", "EpicGames.EpicGamesLauncher", "gamepad");
            Add("Favoritos dos gamers", "GOG Galaxy", "Jogos sem DRM e biblioteca unificada", "GOG.Galaxy", "gamepad");
            Add("Favoritos dos gamers", "OBS Studio", "Gravar e transmitir gameplay", "OBSProject.OBSStudio", "monitor");
            Add("Favoritos dos gamers", "ShareX", "Captura de tela e GIF com atalhos", "ShareX.ShareX", "olho");

            Add("Comunicação", "Telegram", "Mensagens rápidas no PC e no celular", "Telegram.TelegramDesktop", "sino");
            Add("Comunicação", "WhatsApp", "WhatsApp oficial para Windows", "WhatsApp.WhatsApp", "sino");
            Add("Comunicação", "Zoom", "Reunioes e chamadas de vídeo", "Zoom.Zoom", "monitor");
            Add("Comunicação", "Microsoft Teams", "Reunioes e chat do trabalho/estudo", "Microsoft.Teams", "sino");
            Add("Comunicação", "Slack", "Chat de equipes e comunidades", "SlackTechnologies.Slack", "sino");

            Add("Desenvolvimento", "Visual Studio Code", "Editor de código leve e completo", "Microsoft.VisualStudioCode", "ferramenta");
            Add("Desenvolvimento", "Git", "Controle de versão de código", "Git.Git", "ferramenta");
            Add("Desenvolvimento", "Node.js LTS", "JavaScript fora do navegador", "OpenJS.NodeJS.LTS", "chip");
            Add("Desenvolvimento", "Python 3.12", "Linguagem para scripts e automação", "Python.Python.3.12", "chip");
            Add("Desenvolvimento", "IntelliJ IDEA Community", "IDE Java gratuita da JetBrains", "JetBrains.IntelliJIDEA.Community", "ferramenta");
            Add("Desenvolvimento", "GitHub Desktop", "Git com interface visual simples", "GitHub.GitHubDesktop", "nuvem");

            Add("Documentos", "LibreOffice", "Word, Excel e PowerPoint gratuitos", "TheDocumentFoundation.LibreOffice", "monitor");
            Add("Documentos", "Adobe Acrobat Reader", "Leitor de PDF oficial da Adobe", "Adobe.Acrobat.Reader.64-bit", "olho");
            Add("Documentos", "Notepad++", "Bloco de notas turbinado para texto e código", "Notepad++.Notepad++", "teclado");
            Add("Documentos", "Sumatra PDF", "Leitor de PDF minúsculo e instantâneo", "SumatraPDF.SumatraPDF", "olho");

            Add("Ferramentas Microsoft", "PowerToys", "Utilitários oficiais: FancyZones, renomear em lote e mais", "Microsoft.PowerToys", "ferramenta");
            Add("Ferramentas Microsoft", "Sysinternals Suite", "Diagnóstico avançado: Process Explorer, Autoruns e mais", "Microsoft.Sysinternals.Suite", "chip");
            Add("Ferramentas Microsoft", "Windows Terminal", "Terminal moderno com abas", "Microsoft.WindowsTerminal", "teclado");
            Add("Ferramentas Microsoft", "PowerShell", "Shell e automação da Microsoft", "Microsoft.PowerShell", "teclado");

            Add("Ferramentas Pro", "HWiNFO", "Sensores, temperaturas e detalhes do hardware", "REALiX.HWiNFO", "chip");
            Add("Ferramentas Pro", "GPU-Z", "Tudo sobre a placa de vídeo", "TechPowerUp.GPU-Z", "gpu");
            Add("Ferramentas Pro", "CPU-Z", "Processador, placa-mãe e memória em detalhe", "CPUID.CPU-Z", "chip");
            Add("Ferramentas Pro", "CrystalDiskInfo", "Saúde do SSD/HD (SMART)", "CrystalDewWorld.CrystalDiskInfo", "disco");
            Add("Ferramentas Pro", "CrystalDiskMark", "Benchmark de velocidade do disco", "CrystalDewWorld.CrystalDiskMark", "disco");
            Add("Ferramentas Pro", "Wireshark", "Análise de pacotes de rede", "WiresharkFoundation.Wireshark", "rede");
            Add("Ferramentas Pro", "VirtualBox", "Máquinas virtuais gratuitas", "Oracle.VirtualBox", "monitor");

            Add("Jogos", "Minecraft Launcher", "Launcher oficial do Minecraft", "Mojang.MinecraftLauncher", "gamepad");
            Add("Jogos", "EA app", "Loja e biblioteca da Electronic Arts", "ElectronicArts.EADesktop", "gamepad");
            Add("Jogos", "Ubisoft Connect", "Loja e biblioteca da Ubisoft", "Ubisoft.Connect", "gamepad");
            Add("Jogos", "Unity Hub", "Gerencia o motor de jogos Unity", "Unity.UnityHub", "ferramenta");

            Add("Multimídia", "VLC", "Toca qualquer vídeo ou áudio", "VideoLAN.VLC", "monitor");
            Add("Multimídia", "Spotify", "Música e podcasts em streaming", "Spotify.Spotify", "sino");
            Add("Multimídia", "MPC-HC", "Player de vídeo leve e direto", "clsid2.mpc-hc", "monitor");
            Add("Multimídia", "Audacity", "Gravar e editar áudio", "Audacity.Audacity", "sino");
            Add("Multimídia", "HandBrake", "Converter e comprimir vídeos", "HandBrake.HandBrake", "monitor");
            Add("Multimídia", "GIMP", "Editor de imagens gratuito", "GIMP.GIMP", "olho");
            Add("Multimídia", "Blender", "Modelagem e animação 3D", "BlenderFoundation.Blender", "olho");

            Add("Utilitários", "7-Zip", "Compactador ZIP/RAR/7z rápido e grátis", "7zip.7zip", "vassoura");
            Add("Utilitários", "qBittorrent", "Cliente torrent sem propaganda", "qBittorrent.qBittorrent", "rede");
            Add("Utilitários", "KeePassXC", "Cofre de senhas offline", "KeePassXCTeam.KeePassXC", "cadeado");
            Add("Utilitários", "Bitwarden", "Gerenciador de senhas na nuvem", "Bitwarden.Bitwarden", "cadeado");
            Add("Utilitários", "Rufus", "Criar pendrive de instalação do Windows/Linux", "Rufus.Rufus", "disco");
            Add("Utilitários", "Everything", "Busca de arquivos instantânea pelo nome", "voidtools.Everything", "olho");
            Add("Utilitários", "PuTTY", "SSH e terminal para servidores", "PuTTY.PuTTY", "teclado");
            Add("Utilitários", "WinSCP", "Transferir arquivos por SFTP/FTP", "WinSCP.WinSCP", "rede");

            Add("Navegadores", "Google Chrome", "O navegador mais usado do mundo", "Google.Chrome", "rede");
            Add("Navegadores", "Mozilla Firefox", "Navegador aberto focado em privacidade", "Mozilla.Firefox", "rede");
            Add("Navegadores", "Brave", "Chrome sem rastreio e com bloqueador embutido", "Brave.Brave", "escudo");
            Add("Navegadores", "Microsoft Edge", "Navegador padrão do Windows, atualizado", "Microsoft.Edge", "rede");

            Add("Auto-hospedados", "Docker Desktop", "Containers para rodar serviços próprios", "Docker.DockerDesktop", "nuvem");
            Add("Auto-hospedados", "Jellyfin", "Seu servidor de filmes e séries, grátis", "Jellyfin.Jellyfin", "monitor");
            Add("Auto-hospedados", "Plex Média Server", "Servidor de mídia pessoal", "Plex.PlexMediaServer", "monitor");
            Add("Auto-hospedados", "Syncthing", "Sincroniza pastas entre aparelhos sem nuvem", "Syncthing.Syncthing", "nuvem");
            Add("Auto-hospedados", "Tailscale", "Rede privada fácil entre seus aparelhos", "Tailscale.Tailscale", "rede");

            return lista;
        }

        void MontarInstalarApps()
        {
            var p = NovoPainel("Instalar Apps", "Programas oficiais instalados pelo winget (gerenciador da Microsoft). Marque vários e instale de uma vez.");
            var apps = Novo_ListaApps();
            var selecionados = new HashSet<string>();
            bool instalando = false;

            // pilulas de categoria no topo (Tudo + categorias do catalogo)
            var catsApps = new List<(string, string, Func<string>)>
            {
                ("Tudo", "lista", () => apps.Count.ToString())
            };
            foreach (var cat in apps.Select(a => a.Categoria).Distinct())
            {
                string c = cat;
                string iconeCat = apps.First(a => a.Categoria == c).Icone;
                catsApps.Add((c, iconeCat, () => apps.Count(a => a.Categoria == c).ToString()));
            }
            var barraCatsApps = new BarraCategorias(catsApps, 944) { Location = new Point(26, 94) };
            p.Controls.Add(barraCatsApps);
            int yTopoApps = 94 + barraCatsApps.Height + 14;

            var topo = CardBase(p, 26, yTopoApps, 944, 122);
            Novo_TituloCard(topo, "vassoura", "Catálogo de programas (" + apps.Count + " apps)",
                "Alguns instaladores pedem permissão de administrador (janela do UAC). Se o programa já estiver instalado, o winget avisa no log.");
            Novo_Label(topo, "Buscar:", 14, 88, 56, 24, Cores.Muted, 9.5f);
            var busca = new TextBox {
                Location = new Point(72, 88), Size = new Size(360, 26),
                BackColor = Color.FromArgb(16, 19, 38), ForeColor = Cores.Texto,
                BorderStyle = BorderStyle.None, Font = new Font("Segoe UI", 10),
                PlaceholderText = "nome, descrição ou categoria..."
            };
            topo.Controls.Add(busca);
            var lblSel = Novo_Label(topo, "0 selecionado(s)", 452, 88, 180, 24, Cores.Accent, 10f, true);
            var btnLote = Novo_Botao(topo, "Instalar selecionados", 660, 80, 262, 36, Cores.Roxo);

            var container = new PainelSolido { Location = new Point(26, yTopoApps + 136), Size = new Size(944, 100), BackColor = Cores.BG };
            p.Controls.Add(container);
            var espacador = new Etiqueta { Text = "", Size = new Size(10, 10) };
            p.Controls.Add(espacador);

            async Task<bool> InstalarCore(Novo_AppInfo app)
            {
                IniciarOperacao("Instalar " + app.Nome, cancelavel: true, abrirJa: true);
                Etapa("▶ Instalando " + app.Nome + " (" + app.Id + ") via winget — acompanhe cada passo abaixo (dá para cancelar).");
                var r = await Novo_RodarProcesso("winget",
                    "install --id " + app.Id + " -e --accept-source-agreements --accept-package-agreements",
                    30 * 60 * 1000, LinhaSaida, cancelavel: true);
                if (r.codigo == 0)
                {
                    Etapa("✔ " + app.Nome + " instalado com sucesso.");
                    EncerrarOperacao(app.Nome + " instalado.");
                    RegistrarHistorico("Instalação", app.Nome + " instalado", "Via winget (" + app.Id + ").",
                        sucesso: true);
                    return true;
                }
                bool cancelado = Novo_FoiCancelado(r.saida);
                Etapa(cancelado
                    ? "■ Instalação de " + app.Nome + " cancelada por você."
                    : app.Nome + (r.timeout
                        ? ": instalação interrompida por passar de 30 min."
                        : ": winget terminou com código " + r.codigo +
                          " (pode já estar instalado ou precisar de administrador; veja a saída acima)."));
                EncerrarOperacao(cancelado ? "Instalação cancelada." : "Falha ao instalar " + app.Nome + ".");
                RegistrarHistorico("Instalação", app.Nome + " FALHOU ao instalar",
                    "Via winget (" + app.Id + "), código " + r.codigo + (r.timeout ? " (timeout)" : "") +
                    (cancelado ? " (cancelado pelo usuário)" : "") + ".",
                    sucesso: false);
                return false;
            }

            void Desenhar(string filtro)
            {
                Novo_LimparContainer(container);
                int yy = 0;
                string categoriaAtual = "";
                foreach (var app in apps)
                {
                    if (barraCatsApps.Selecionada != "Tudo" && app.Categoria != barraCatsApps.Selecionada)
                        continue;
                    if (filtro != "" &&
                        !NormalizarBusca(app.Nome).Contains(NormalizarBusca(filtro)) &&
                        !NormalizarBusca(app.Desc).Contains(NormalizarBusca(filtro)) &&
                        app.Id.IndexOf(filtro, StringComparison.OrdinalIgnoreCase) < 0 &&
                        !NormalizarBusca(app.Categoria).Contains(NormalizarBusca(filtro)))
                        continue;
                    if (app.Categoria != categoriaAtual)
                    {
                        categoriaAtual = app.Categoria;
                        var cab = new FaixaCategoria {
                            Location = new Point(0, yy), Size = new Size(944, 44),
                            Titulo = categoriaAtual.ToUpper(), IconeTipo = app.Icone
                        };
                        container.Controls.Add(cab);
                        yy += 50;
                    }
                    var linha = new PainelRedondo { Location = new Point(0, yy), Size = new Size(944, 56), Raio = 18, NeonTopo = false, Sombra = false };
                    var chk = new CaixaMarcacao {
                        Location = new Point(14, 16), Size = new Size(24, 24),
                        BackColor = Color.Transparent,
                        Checked = selecionados.Contains(app.Id)
                    };
                    chk.AccessibleName = "Selecionar " + app.Nome;
                    var appLocal = app;
                    chk.CheckedChanged += (s2, e2) =>
                    {
                        if (chk.Checked) selecionados.Add(appLocal.Id);
                        else selecionados.Remove(appLocal.Id);
                        lblSel.Text = selecionados.Count + " selecionado(s)";
                    };
                    linha.Controls.Add(chk);
                    linha.Controls.Add(new IconeApp(app.Id, app.Icone) { Location = new Point(42, 8) });
                    Novo_Label(linha, app.Nome, 86, 6, 700, 22, Cores.Texto, 10.5f, true);
                    Novo_Label(linha, app.Desc + "   [" + app.Id + "]", 86, 30, 720, 20, Cores.Muted, 8.5f);
                    var btn = Novo_Botao(linha, "Instalar", 828, 12, 102, 32, Cores.Card2);
                    btn.Click += async (s2, e2) =>
                    {
                        if (instalando) { Log("Aguarde a instalação atual terminar."); return; }
                        instalando = true;
                        btn.Enabled = false;
                        btn.Text = "Instalando";
                        try
                        {
                            bool ok = await InstalarCore(appLocal);
                            if (!btn.IsDisposed)
                            {
                                btn.Text = ok ? "Instalado" : "Instalar";
                                btn.Enabled = true;
                            }
                        }
                        catch (Exception ex) { Log("ERRO ao instalar " + appLocal.Nome + ": " + ex.Message); }
                        instalando = false;
                    };
                    container.Controls.Add(linha);
                    yy += 62;
                }
                if (yy == 0)
                {
                    Novo_Label(container, "Nenhum programa encontrado para essa busca.", 10, 10, 700, 26, Cores.Muted, 10.5f);
                    yy = 46;
                }
                container.Height = yy + 6;
                espacador.Location = new Point(26, yTopoApps + 136 + container.Height + 16);
                EscalarConteudo();
            }

            busca.TextChanged += (s2, e2) => Desenhar(busca.Text.Trim());
            barraCatsApps.Mudou += nome => Desenhar(busca.Text.Trim());
            btnLote.Click += async (s2, e2) =>
            {
                if (instalando) { Log("Aguarde a instalação atual terminar."); return; }
                var fila = apps.Where(a => selecionados.Contains(a.Id)).ToList();
                if (fila.Count == 0) { Log("Marque pelo menos um programa para instalar em lote."); return; }
                instalando = true;
                btnLote.Enabled = false;
                AbrirLogProgresso();
                Etapa("=== Instalação em lote: " + fila.Count + " programa(s), um de cada vez ===");
                int ok = 0;
                for (int i = 0; i < fila.Count; i++)
                {
                    btnLote.Text = "Instalando " + (i + 1) + " de " + fila.Count + "...";
                    Etapa("Programa " + (i + 1) + " de " + fila.Count + ": " + fila[i].Nome);
                    if (await InstalarCore(fila[i])) ok++;
                }
                Etapa("=== Lote concluído: " + ok + " de " + fila.Count + " instalado(s) com sucesso ===");
                btnLote.Text = "Instalar selecionados";
                btnLote.Enabled = true;
                instalando = false;
            };
            Desenhar("");
        }

        // ---------- 3. Limpeza ----------
        // Limpeza segura (v10.1): nunca segue juncao/symlink (reparse point),
        // nunca toca a Lixeira, e temporario so apaga com mais de 24h.
        // A medicao usa as mesmas regras da limpeza (numero honesto).
        static bool Novo_EhReparse(string caminho)
        {
            try { return (File.GetAttributes(caminho) & FileAttributes.ReparsePoint) != 0; }
            catch { return true; } // na duvida, nao mexe
        }
        static bool Novo_PodeApagar(FileInfo arquivo, bool somenteAntigos24h)
        {
            try
            {
                if ((arquivo.Attributes & FileAttributes.ReparsePoint) != 0) return false;
                if (somenteAntigos24h &&
                    arquivo.LastWriteTimeUtc > DateTime.UtcNow.AddHours(-24)) return false;
                return true;
            }
            catch { return false; }
        }
        // Percorre a pasta manualmente, sem descer em juncoes/symlinks.
        static IEnumerable<FileInfo> Novo_ArquivosSeguros(string pasta, bool somenteAntigos24h)
        {
            var pilha = new Stack<string>();
            if (Directory.Exists(pasta) && !Novo_EhReparse(pasta)) pilha.Push(pasta);
            while (pilha.Count > 0)
            {
                string atual = pilha.Pop();
                string[] subpastas;
                try { subpastas = Directory.GetDirectories(atual); }
                catch { subpastas = new string[0]; }
                foreach (var sub in subpastas)
                    if (!Novo_EhReparse(sub)) pilha.Push(sub);
                string[] arquivos;
                try { arquivos = Directory.GetFiles(atual); }
                catch { arquivos = new string[0]; }
                foreach (var caminho in arquivos)
                {
                    FileInfo info;
                    try { info = new FileInfo(caminho); } catch { continue; }
                    if (Novo_PodeApagar(info, somenteAntigos24h)) yield return info;
                }
            }
        }
        long Novo_TamanhoPasta(string pasta, bool somenteAntigos24h = false)
        {
            long total = 0;
            foreach (var arquivo in Novo_ArquivosSeguros(pasta, somenteAntigos24h))
            {
                try { total += arquivo.Length; } catch { }
            }
            return total;
        }
        long Novo_TamanhoCat(Novo_CatLimpeza cat)
        {
            long total = 0;
            foreach (var pasta in cat.Pastas) total += Novo_TamanhoPasta(pasta, cat.SomenteAntigos24h);
            foreach (var padrao in cat.Padroes)
            {
                try
                {
                    var partes = padrao.Split('|');
                    if (partes.Length == 2 && Directory.Exists(partes[0]) && !Novo_EhReparse(partes[0]))
                    {
                        foreach (var caminho in Directory.GetFiles(partes[0], partes[1]))
                        {
                            try
                            {
                                var info = new FileInfo(caminho);
                                if (Novo_PodeApagar(info, cat.SomenteAntigos24h))
                                    total += info.Length;
                            }
                            catch { }
                        }
                    }
                }
                catch { }
            }
            return total;
        }
        // Apaga o CONTEUDO das pastas (nunca a pasta raiz, nunca a Lixeira,
        // nunca atraves de juncao/symlink). Devolve bytes liberados.
        long Novo_LimparCat(Novo_CatLimpeza cat)
        {
            long liberado = 0;
            foreach (var pasta in cat.Pastas)
            {
                foreach (var arquivo in Novo_ArquivosSeguros(pasta, cat.SomenteAntigos24h).ToList())
                {
                    try
                    {
                        long tam = arquivo.Length;
                        File.SetAttributes(arquivo.FullName, FileAttributes.Normal);
                        File.Delete(arquivo.FullName);
                        liberado += tam;
                    }
                    catch { }
                }
                // Remove subpastas que ficaram vazias (sem tocar em juncoes).
                try
                {
                    if (Directory.Exists(pasta) && !Novo_EhReparse(pasta))
                    {
                        var subpastas = new List<string>();
                        var pilha = new Stack<string>();
                        pilha.Push(pasta);
                        while (pilha.Count > 0)
                        {
                            string atual = pilha.Pop();
                            string[] subs;
                            try { subs = Directory.GetDirectories(atual); }
                            catch { subs = new string[0]; }
                            foreach (var sub in subs)
                            {
                                if (Novo_EhReparse(sub)) continue;
                                subpastas.Add(sub);
                                pilha.Push(sub);
                            }
                        }
                        subpastas.Sort((a, b) => b.Length.CompareTo(a.Length));
                        foreach (var sub in subpastas)
                        {
                            try { Directory.Delete(sub, false); } catch { }
                        }
                    }
                }
                catch { }
            }
            foreach (var padrao in cat.Padroes)
            {
                try
                {
                    var partes = padrao.Split('|');
                    if (partes.Length != 2 || !Directory.Exists(partes[0]) || Novo_EhReparse(partes[0])) continue;
                    foreach (var caminho in Directory.GetFiles(partes[0], partes[1]))
                    {
                        try
                        {
                            var info = new FileInfo(caminho);
                            if (!Novo_PodeApagar(info, cat.SomenteAntigos24h)) continue;
                            long tam = info.Length;
                            File.SetAttributes(caminho, FileAttributes.Normal);
                            File.Delete(caminho);
                            liberado += tam;
                        }
                        catch { }
                    }
                }
                catch { }
            }
            return liberado;
        }

        void MontarLimpeza()
        {
            var p = NovoPainel("Limpeza", "Análise de espaço por categoria e limpeza seletiva. A Lixeira nunca é tocada.");
            string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            string windows = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
            string programData = Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData);
            var cats = new List<Novo_CatLimpeza>
            {
                new Novo_CatLimpeza { Nome = "Temporários do usuário", Icone = "vassoura",
                    Desc = "Arquivos temporários dos programas (%TEMP%) com mais de 24h. Os recentes e os em uso são poupados.",
                    Pastas = new[] { Path.GetTempPath() }, SomenteAntigos24h = true },
                new Novo_CatLimpeza { Nome = "Temporários do Windows", Icone = "vassoura",
                    Desc = "Pasta Temp do sistema (C:\\Windows\\Temp), só arquivos com mais de 24h.",
                    Pastas = new[] { Path.Combine(windows, "Temp") }, SomenteAntigos24h = true },
                new Novo_CatLimpeza { Nome = "Cache do Windows Update", Icone = "rede",
                    Desc = "Instaladores de atualizações já baixados. O serviço wuauserv e parado e religado durante a limpeza.",
                    Pastas = new[] { Path.Combine(windows, "SoftwareDistribution", "Download") }, PararUpdate = true },
                new Novo_CatLimpeza { Nome = "Relatórios de erro (WER)", Icone = "alerta",
                    Desc = "Relatórios de travamento que o Windows guarda para enviar a Microsoft.",
                    Pastas = new[] { Path.Combine(programData, "Microsoft", "Windows", "WER", "ReportArchive"),
                                     Path.Combine(programData, "Microsoft", "Windows", "WER", "ReportQueue") } },
                new Novo_CatLimpeza { Nome = "Cache de miniaturas", Icone = "olho",
                    Desc = "Miniaturas de fotos e vídeos do Explorer; são recriadas sozinhas quando precisar.",
                    Padroes = new[] { Path.Combine(local, "Microsoft", "Windows", "Explorer") + "|thumbcache_*.db" } },
                new Novo_CatLimpeza { Nome = "Cache de shaders (jogos)", Icone = "gpu",
                    Desc = "Shaders compilados (D3DSCache e NVIDIA DXCache). O jogo recompila no próximo uso; pode dar um engasgo inicial.",
                    Pastas = new[] { Path.Combine(local, "D3DSCache"),
                                     Path.Combine(local, "NVIDIA", "DXCache") } },
                new Novo_CatLimpeza { Nome = "Dumps de erro (tela azul e travamentos)", Icone = "disco",
                    Desc = "Arquivos de despejo de memória (Minidump e CrashDumps). Só servem para diagnóstico técnico.",
                    Pastas = new[] { Path.Combine(windows, "Minidump"),
                                     Path.Combine(local, "CrashDumps") },
                    Padroes = new[] { windows + "|MEMORY.DMP" } },
                new Novo_CatLimpeza { Nome = "Cache do Delivery Optimization", Icone = "nuvem",
                    Desc = "Pedaços de atualizações compartilhados com outros PCs da rede.",
                    Pastas = new[] { Path.Combine(windows, "SoftwareDistribution", "DeliveryOptimization"),
                                     Path.Combine(windows, "ServiceProfiles", "NetworkService", "AppData", "Local",
                                                  "Microsoft", "Windows", "DeliveryOptimization", "Cache") } },
            };

            var topo = CardBase(p, 26, 96, 944, 150);
            Novo_TituloCard(topo, "vassoura", "Espaço recuperável",
                "Clique em Analisar para medir cada categoria, marque o que quer apagar e clique em Limpar selecionados. Arquivos em uso são pulados sem erro.");
            var lblTotal = Novo_Label(topo, "Total: aguardando análise", 14, 92, 420, 34, Cores.Accent, 15f, true);
            var lblStatus = Novo_Label(topo, "", 14, 122, 560, 22, Cores.Muted, 9f);
            var btnAnalisar = Novo_Botao(topo, "Analisar", 596, 92, 150, 44, Cores.Card2);
            var btnLimpar = Novo_Botao(topo, "Limpar selecionados", 758, 92, 172, 44, Cores.Roxo);

            int y = 262;
            foreach (var cat in cats)
            {
                var card = CardBase(p, 26, y, 944, 76);
                cat.Chk = new CaixaMarcacao {
                    Location = new Point(16, 26), Size = new Size(24, 24),
                    BackColor = Color.Transparent, Checked = true
                };
                cat.Chk.AccessibleName = "Limpar " + cat.Nome;
                card.Controls.Add(cat.Chk);
                card.Controls.Add(new Icone(cat.Icone, Cores.CorIcone(cat.Icone), 32) { Location = new Point(50, 22) });
                Novo_Label(card, cat.Nome, 94, 10, 600, 24, Cores.Texto, 11f, true);
                Novo_Label(card, cat.Desc, 94, 36, 640, 36, Cores.Muted, 8.5f);
                cat.Lbl = Novo_Label(card, "-", 748, 22, 182, 32, Cores.Accent, 13f, true);
                cat.Lbl.TextAlign = ContentAlignment.MiddleRight;
                y += 76 + 12;
            }
            Novo_Espacador(p, y + 10);

            bool ocupado = false;
            void AtualizarTotal()
            {
                long total = 0;
                bool algum = false;
                foreach (var cat in cats)
                    if (cat.Bytes >= 0) { total += cat.Bytes; algum = true; }
                lblTotal.Text = algum ? "Total: " + Novo_FormatarBytes(total) : "Total: aguardando análise";
            }
            async Task Analisar()
            {
                if (ocupado) return;
                ocupado = true;
                btnAnalisar.Enabled = false;
                btnLimpar.Enabled = false;
                IniciarOperacao("Análise de limpeza", cancelavel: false);
                try
                {
                    int idxCat = 0;
                    foreach (var cat in cats)
                    {
                        idxCat++;
                        lblStatus.Text = "Medindo: " + cat.Nome + "...";
                        Etapa("Análise " + idxCat + " de " + cats.Count + ": medindo " + cat.Nome + "...");
                        cat.Lbl.Text = "...";
                        var catLocal = cat;
                        cat.Bytes = await Task.Run(() => Novo_TamanhoCat(catLocal));
                        cat.Lbl.Text = Novo_FormatarBytes(cat.Bytes);
                        Etapa("    " + cat.Nome + ": " + Novo_FormatarBytes(cat.Bytes) + " recuperáveis.");
                        AtualizarTotal();
                    }
                    lblStatus.Text = "Análise concluída. Marque as categorias e clique em Limpar selecionados.";
                    Etapa("✔ Análise de limpeza concluída. " + lblTotal.Text + " recuperáveis nas categorias listadas.");
                    EncerrarOperacao("Análise de limpeza concluída.");
                }
                catch (Exception ex)
                {
                    lblStatus.Text = "Erro na análise: " + ex.Message;
                    Log("ERRO na análise de limpeza: " + ex.Message);
                }
                btnAnalisar.Enabled = true;
                btnLimpar.Enabled = true;
                ocupado = false;
            }
            btnAnalisar.Click += async (s2, e2) => await Analisar();
            btnLimpar.Click += async (s2, e2) =>
            {
                if (ocupado) return;
                var escolhidas = cats.Where(c => c.Chk.Checked).ToList();
                if (escolhidas.Count == 0) { Log("Marque pelo menos uma categoria para limpar."); return; }
                long estimado = escolhidas.Where(c => c.Bytes > 0).Sum(c => c.Bytes);
                var resp = MessageBox.Show(
                    "Apagar o conteúdo de " + escolhidas.Count + " categoria(s)" +
                    (estimado > 0 ? " (cerca de " + Novo_FormatarBytes(estimado) + ")" : "") + "?\n\n" +
                    "A Lixeira não será tocada. Arquivos em uso serão pulados.",
                    "Confirmar limpeza", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
                if (resp != DialogResult.Yes) return;
                ocupado = true;
                btnAnalisar.Enabled = false;
                btnLimpar.Enabled = false;
                IniciarOperacao("Limpeza", cancelavel: false, abrirJa: true);
                Etapa("▶ Limpeza de " + escolhidas.Count + " categoria(s) — acompanhe cada passo abaixo. A Lixeira não será tocada.");
                bool pararUpdate = escolhidas.Any(c => c.PararUpdate);
                bool parouUpdate = false;
                try
                {
                    if (pararUpdate)
                    {
                        lblStatus.Text = "Parando o serviço Windows Update (wuauserv)...";
                        Etapa("Parando o serviço Windows Update (wuauserv) para limpar o cache dele...");
                        var rStop = await Novo_RodarProcesso("net", "stop wuauserv", 60000);
                        parouUpdate = rStop.codigo == 0 || rStop.timeout;
                        if (rStop.codigo != 0)
                            Log("Limpeza: não foi possível parar o wuauserv (código " + rStop.codigo +
                                "); limpando o que der.");
                    }
                    long liberadoTotal = 0;
                    int idxLimpeza = 0;
                    foreach (var cat in escolhidas)
                    {
                        idxLimpeza++;
                        lblStatus.Text = "Limpando: " + cat.Nome + "...";
                        Etapa("Limpeza " + idxLimpeza + " de " + escolhidas.Count + ": " + cat.Nome + "...");
                        var catLocal = cat;
                        long liberado = await Task.Run(() => Novo_LimparCat(catLocal));
                        liberadoTotal += liberado;
                        Etapa("✔ " + cat.Nome + ": " + Novo_FormatarBytes(liberado) + " liberados.");
                    }
                    Etapa("✔ Limpeza concluída: " + Novo_FormatarBytes(liberadoTotal) + " liberados no total. Lixeira não foi tocada.");
                    EncerrarOperacao("Limpeza concluída: " + Novo_FormatarBytes(liberadoTotal) + " liberados.");
                    RegistrarHistorico("Limpeza", "Limpeza seletiva concluída",
                        Novo_FormatarBytes(liberadoTotal) + " liberados em " + escolhidas.Count + " categoria(s). Lixeira não foi tocada.");
                    lblStatus.Text = "Limpeza concluída: " + Novo_FormatarBytes(liberadoTotal) + " liberados. Remedindo...";
                }
                catch (Exception ex)
                {
                    Log("ERRO na limpeza: " + ex.Message);
                    LogArquivo.Registrar("Limpeza seletiva", ex);
                    lblStatus.Text = "Erro na limpeza: " + ex.Message;
                }
                finally
                {
                    // Religa o Windows Update mesmo se a limpeza falhar no meio.
                    if (pararUpdate && parouUpdate)
                    {
                        lblStatus.Text = "Religando o serviço Windows Update (wuauserv)...";
                        Etapa("Religando o serviço Windows Update (wuauserv)...");
                        var rStart = await Novo_RodarProcesso("net", "start wuauserv", 60000);
                        if (rStart.codigo != 0)
                            Log("ATENÇÃO: não foi possível religar o wuauserv (código " + rStart.codigo +
                                "). Ele volta sozinho ao reiniciar, ou rode 'net start wuauserv' como administrador.");
                    }
                }
                ocupado = false;
                await Analisar();
            };
            bool jaAnalisou = false;
            p.VisibleChanged += async (s2, e2) =>
            {
                if (p.Visible && !jaAnalisou)
                {
                    jaAnalisou = true;
                    await Analisar();
                }
            };
        }

        // ---------- 4. Inicializacao ----------
        List<Novo_EntradaInicio> Novo_CarregarInicio()
        {
            var lista = new List<Novo_EntradaInicio>();
            var specs = new[]
            {
                ("HKCU", @"Software\Microsoft\Windows\CurrentVersion\Run",
                 @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run", "Registro (seu usuário)"),
                ("HKLM", @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run",
                 @"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run", "Registro (todos os usuários)"),
                ("HKLM", @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Run",
                 @"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run32", "Registro 32 bits (todos os usuários)"),
            };
            foreach (var spec in specs)
            {
                try
                {
                    var raiz = spec.Item1 == "HKCU" ? Registry.CurrentUser : Registry.LocalMachine;
                    using (var chaveRun = raiz.OpenSubKey(spec.Item2))
                    {
                        if (chaveRun == null) continue;
                        using (var chaveAprov = raiz.OpenSubKey(spec.Item3))
                        {
                            foreach (var nome in chaveRun.GetValueNames())
                            {
                                if (nome == "") continue;
                                string comando = "";
                                try { comando = chaveRun.GetValue(nome)?.ToString() ?? ""; } catch { }
                                bool ativo = true;
                                try
                                {
                                    var bytes = chaveAprov?.GetValue(nome) as byte[];
                                    // padrao do Gerenciador de Tarefas: 0x02 = ativado, 0x03 = desativado
                                    if (bytes != null && bytes.Length > 0 && bytes[0] % 2 == 1) ativo = false;
                                }
                                catch { }
                                lista.Add(new Novo_EntradaInicio {
                                    Nome = nome, Comando = comando, Origem = spec.Item4,
                                    RaizNome = spec.Item1, ChaveAprovado = spec.Item3, Ativo = ativo
                                });
                            }
                        }
                    }
                }
                catch { }
            }
            try
            {
                string pastaStartup = Environment.GetFolderPath(Environment.SpecialFolder.Startup);
                if (Directory.Exists(pastaStartup))
                {
                    foreach (var lnk in Directory.GetFiles(pastaStartup, "*.lnk"))
                        lista.Add(new Novo_EntradaInicio {
                            Nome = Path.GetFileNameWithoutExtension(lnk), Comando = lnk,
                            Origem = "Pasta Inicializar", EhAtalho = true, Caminho = lnk, Ativo = true
                        });
                    string pastaDesativados = Path.Combine(pastaStartup, "Desativados");
                    if (Directory.Exists(pastaDesativados))
                    {
                        foreach (var lnk in Directory.GetFiles(pastaDesativados, "*.lnk"))
                            lista.Add(new Novo_EntradaInicio {
                                Nome = Path.GetFileNameWithoutExtension(lnk), Comando = lnk,
                                Origem = "Pasta Inicializar (desativado)", EhAtalho = true, Caminho = lnk, Ativo = false
                            });
                    }
                }
            }
            catch { }
            foreach (var e in lista)
            {
                string texto = (e.Nome + " " + e.Comando);
                e.Protegido =
                    texto.IndexOf("SecurityHealth", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    texto.IndexOf("MsMpEng", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    texto.IndexOf("Windows Defender", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    texto.IndexOf("Microsoft Defender", StringComparison.OrdinalIgnoreCase) >= 0;
            }
            lista.Sort((a, b) => string.Compare(a.Nome, b.Nome, StringComparison.OrdinalIgnoreCase));
            return lista;
        }
        bool Novo_DefinirInicio(Novo_EntradaInicio entrada, bool ativar, out string erro)
        {
            erro = "";
            try
            {
                if (entrada.EhAtalho)
                {
                    string pastaStartup = Environment.GetFolderPath(Environment.SpecialFolder.Startup);
                    string pastaDesativados = Path.Combine(pastaStartup, "Desativados");
                    string destino = ativar
                        ? Path.Combine(pastaStartup, Path.GetFileName(entrada.Caminho))
                        : Path.Combine(pastaDesativados, Path.GetFileName(entrada.Caminho));
                    if (!ativar) Directory.CreateDirectory(pastaDesativados);
                    if (File.Exists(destino))
                    {
                        erro = "já existe um atalho com esse nome no destino";
                        return false;
                    }
                    File.Move(entrada.Caminho, destino);
                    entrada.Caminho = destino;
                    entrada.Comando = destino;
                    entrada.Origem = ativar ? "Pasta Inicializar" : "Pasta Inicializar (desativado)";
                }
                else
                {
                    var raiz = entrada.RaizNome == "HKCU" ? Registry.CurrentUser : Registry.LocalMachine;
                    using (var chave = raiz.CreateSubKey(entrada.ChaveAprovado))
                    {
                        var valor = new byte[12];
                        valor[0] = ativar ? (byte)0x02 : (byte)0x03;
                        var tempo = BitConverter.GetBytes(DateTime.Now.ToFileTime());
                        Array.Copy(tempo, 0, valor, 4, 8);
                        chave.SetValue(entrada.Nome, valor, RegistryValueKind.Binary);
                    }
                }
                entrada.Ativo = ativar;
                return true;
            }
            catch (Exception ex)
            {
                erro = ex.Message;
                return false;
            }
        }

        void MontarInicializacao()
        {
            var p = NovoPainel("Inicialização", "O que abre sozinho quando você entra no Windows. Desativar aqui é reversível, igual ao Gerenciador de Tarefas.");
            var topo = CardBase(p, 26, 96, 944, 132);
            Novo_TituloCard(topo, "relogio", "Programas que iniciam com o Windows",
                "Menos coisa iniciando = PC pronto mais rápido e mais RAM livre para jogar. Entradas do antivírus/segurança ficam protegidas e não podem ser desativadas aqui.");
            var lblContagem = Novo_Label(topo, "", 14, 92, 500, 26, Cores.Accent, 11f, true);
            var btnRecarregar = Novo_Botao(topo, "Recarregar lista", 742, 84, 188, 40, Cores.Card2);

            var container = new PainelSolido { Location = new Point(26, 242), Size = new Size(944, 100), BackColor = Cores.BG };
            p.Controls.Add(container);
            var espacador = new Etiqueta { Text = "", Size = new Size(10, 10) };
            p.Controls.Add(espacador);

            void Desenhar()
            {
                Novo_LimparContainer(container);
                var entradas = Novo_CarregarInicio();
                int ativos = entradas.Count(e => e.Ativo);
                lblContagem.Text = ativos + " de " + entradas.Count + " entrada(s) ativa(s)";
                int yy = 0;
                if (entradas.Count == 0)
                {
                    Novo_Label(container, "Nenhuma entrada de inicialização encontrada. PC enxuto!", 10, 10, 800, 26, Cores.Muted, 10.5f);
                    yy = 46;
                }
                foreach (var entrada in entradas)
                {
                    var card = CardBase(container, 0, yy, 944, 78);
                    card.Controls.Add(new Icone("engrenagem", Cores.CorIcone("engrenagem"), 32) { Location = new Point(14, 22) });
                    Novo_Label(card, entrada.Nome, 58, 8, 640, 24, Cores.Texto, 11f, true);
                    Novo_Label(card, entrada.Origem, 58, 33, 400, 18, Cores.Accent, 8.5f, true);
                    Novo_Label(card, Novo_Truncar(entrada.Comando, 118), 58, 52, 780, 20, Cores.Muted, 8.5f);
                    var tgl = new Toggle { Location = new Point(862, 25) };
                    tgl.Definir(entrada.Ativo);
                    if (entrada.Protegido)
                    {
                        tgl.Enabled = false;
                        Novo_Label(card, "protegido", 762, 30, 92, 20, Cores.Amarelo, 8.5f, true);
                    }
                    var entradaLocal = entrada;
                    var tglLocal = tgl;
                    tgl.Mudou += v =>
                    {
                        if (entradaLocal.Protegido) { tglLocal.Definir(true); return; }
                        string erro;
                        if (Novo_DefinirInicio(entradaLocal, v, out erro))
                        {
                            Log(entradaLocal.Nome + (v ? " ativado" : " desativado") + " na inicialização (vale no próximo login).");
                            RegistrarHistorico("Inicialização", entradaLocal.Nome + (v ? " ativado" : " desativado"),
                                "Programa de inicialização do Windows.");
                            lblContagem.Text = entradas.Count(e => e.Ativo) + " de " + entradas.Count + " entrada(s) ativa(s)";
                        }
                        else
                        {
                            tglLocal.Definir(!v);
                            Log("ERRO ao " + (v ? "ativar " : "desativar ") + entradaLocal.Nome + ": " + erro +
                                (entradaLocal.RaizNome == "HKLM" ? " (entradas de todos os usuários pedem administrador)" : ""));
                        }
                    };
                    card.Controls.Add(tgl);
                    yy += 78 + 12;
                }
                container.Height = yy + 6;
                espacador.Location = new Point(26, 242 + container.Height + 16);
                EscalarConteudo();
            }
            btnRecarregar.Click += (s2, e2) => { Desenhar(); Log("Lista de inicialização recarregada."); };
            Desenhar();
        }

        // ---------- 5. Jogos ----------
        string Novo_CaminhoSteam()
        {
            try
            {
                using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Valve\Steam"))
                    return k?.GetValue("SteamPath")?.ToString() ?? "";
            }
            catch { return ""; }
        }
        List<Novo_JogoSteam> Novo_CarregarJogosSteam()
        {
            var jogos = new Dictionary<string, string>();
            string steamPath = Novo_CaminhoSteam();
            if (steamPath == "" || !Directory.Exists(steamPath)) return new List<Novo_JogoSteam>();
            var bibliotecas = new HashSet<string> { steamPath };
            try
            {
                string vdf = Path.Combine(steamPath, "steamapps", "libraryfolders.vdf");
                if (File.Exists(vdf))
                {
                    string texto = File.ReadAllText(vdf);
                    foreach (Match m in Regex.Matches(texto, "\"path\"\\s*\"([^\"]+)\""))
                    {
                        string caminho = m.Groups[1].Value.Replace("\\\\", "\\");
                        if (Directory.Exists(caminho)) bibliotecas.Add(caminho);
                    }
                }
            }
            catch { }
            foreach (var biblioteca in bibliotecas)
            {
                try
                {
                    string pastaApps = Path.Combine(biblioteca, "steamapps");
                    if (!Directory.Exists(pastaApps)) continue;
                    foreach (var manifesto in Directory.GetFiles(pastaApps, "appmanifest_*.acf"))
                    {
                        try
                        {
                            string texto = File.ReadAllText(manifesto);
                            var mId = Regex.Match(texto, "\"appid\"\\s*\"(\\d+)\"");
                            var mNome = Regex.Match(texto, "\"name\"\\s*\"([^\"]+)\"");
                            if (!mId.Success || !mNome.Success) continue;
                            string nome = mNome.Groups[1].Value;
                            if (nome.IndexOf("Steamworks Common", StringComparison.OrdinalIgnoreCase) >= 0) continue;
                            if (nome.IndexOf("Steam Linux Runtime", StringComparison.OrdinalIgnoreCase) >= 0) continue;
                            if (nome.StartsWith("Proton", StringComparison.OrdinalIgnoreCase)) continue;
                            jogos[mId.Groups[1].Value] = nome;
                        }
                        catch { }
                    }
                }
                catch { }
            }
            return jogos.Select(kv => new Novo_JogoSteam { AppId = kv.Key, Nome = kv.Value })
                        .OrderBy(j => j.Nome, StringComparer.OrdinalIgnoreCase).ToList();
        }
        async Task Novo_PrepararParaJogar()
        {
            AbrirLogProgresso(); Etapa("▶ Preparando o PC para jogar: liberar RAM, Modo de Jogo e energia...");
            string r = await Task.Run(() => LiberarMemoria());
            Log(r);
            try
            {
                using (var k = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\GameBar"))
                    k.SetValue("AutoGameModeEnabled", 1, RegistryValueKind.DWord);
                Etapa("✔ Modo de Jogo ativado.");
            }
            catch (Exception ex) { Log("ERRO ao ativar Modo de Jogo: " + ex.Message); }
            var energia = await Novo_RodarProcesso("powercfg", "/setactive 8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c", 30000);
            Etapa(energia.codigo == 0 ? "✔ Energia em alto desempenho." : "Não foi possível mudar o plano de energia (código " + energia.codigo + ").");
        }
        void Novo_AbrirPrograma(string caminhoOuUrl, string nome)
        {
            try
            {
                Process.Start(new ProcessStartInfo(caminhoOuUrl) { UseShellExecute = true });
                Log("Abrindo " + nome + "...");
            }
            catch (Exception ex) { Log("ERRO ao abrir " + nome + ": " + ex.Message); }
        }

        void MontarJogos()
        {
            var p = NovoPainel("Jogos", "Suas bibliotecas detectadas e um lancador que prepara o PC (RAM, Modo de Jogo e energia) antes de jogar.");
            string steamPath = Novo_CaminhoSteam();
            string steamExe = steamPath != "" ? Path.Combine(steamPath, "Steam.exe") : "";
            string pf86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
            string pf = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
            string epicExe = new[]
            {
                Path.Combine(pf86, "Epic Games", "Launcher", "Portal", "Binaries", "Win32", "EpicGamesLauncher.exe"),
                Path.Combine(pf, "Epic Games", "Launcher", "Portal", "Binaries", "Win32", "EpicGamesLauncher.exe")
            }.FirstOrDefault(File.Exists) ?? "";
            string gogExe = new[]
            {
                Path.Combine(pf86, "GOG Galaxy", "GalaxyClient.exe"),
                Path.Combine(pf, "GOG Galaxy", "GalaxyClient.exe")
            }.FirstOrDefault(File.Exists) ?? "";

            var cardLojas = CardBase(p, 26, 96, 944, 196);
            Novo_TituloCard(cardLojas, "gamepad", "Lojas detectadas neste PC",
                "Steam e lida do registro; Epic e GOG são procuradas nas pastas padrão de instalação.");
            var lojas = new[]
            {
                ("Steam", steamExe, steamPath != "" ? steamPath : "não encontrada"),
                ("Epic Games", epicExe, epicExe != "" ? Path.GetDirectoryName(epicExe) : "não encontrada"),
                ("GOG Galaxy", gogExe, gogExe != "" ? Path.GetDirectoryName(gogExe) : "não encontrada"),
            };
            int ly = 86;
            foreach (var loja in lojas)
            {
                bool achou = loja.Item2 != "" && File.Exists(loja.Item2);
                cardLojas.Controls.Add(new Icone("gamepad", achou ? Cores.Verde : Cores.Muted, 26) { Location = new Point(14, ly) });
                Novo_Label(cardLojas, loja.Item1, 50, ly + 2, 150, 24, Cores.Texto, 10.5f, true);
                Novo_Label(cardLojas, Novo_Truncar(loja.Item3, 78), 206, ly + 4, 560, 22, achou ? Cores.Muted : Cores.Vermelho, 9f);
                var btnAbrir = Novo_Botao(cardLojas, "Abrir", 800, ly, 110, 32, Cores.Card2);
                btnAbrir.Enabled = achou;
                string exeLocal = loja.Item2, nomeLocal = loja.Item1;
                btnAbrir.Click += (s2, e2) => Novo_AbrirPrograma(exeLocal, nomeLocal);
                ly += 38;
            }

            int y = 96 + 196 + 14;
            var cardLista = CardBase(p, 26, y, 944, 110);
            Novo_TituloCard(cardLista, "gamepad", "Jogos da Steam instalados",
                "Lidos dos manifestos da sua biblioteca (todas as pastas de biblioteca). Preparar e jogar libera RAM, liga o Modo de Jogo e põe a energia em alto desempenho antes de abrir.");
            var lblQtd = Novo_Label(cardLista, "Carregando...", 14, 82, 400, 22, Cores.Accent, 10f, true);
            var btnRecarregar = Novo_Botao(cardLista, "Recarregar lista", 742, 74, 188, 36, Cores.Card2);
            y += 110 + 12;

            var container = new PainelSolido { Location = new Point(26, y), Size = new Size(944, 60), BackColor = Cores.BG };
            p.Controls.Add(container);
            int yManual = y + 80;
            var espacador = new Etiqueta { Text = "", Size = new Size(10, 10) };
            p.Controls.Add(espacador);

            // card de jogo manual (reposicionado conforme o tamanho da lista)
            var cardManual = CardBase(p, 26, yManual, 944, 238);
            Novo_TituloCard(cardManual, "ferramenta", "Adicionar jogo manualmente (.exe)",
                "Para jogos fora das lojas: escolha o executável e o que preparar antes de abrir.");
            string exeManual = "";
            var lblExe = Novo_Label(cardManual, "Nenhum arquivo escolhido.", 14, 92, 760, 24, Cores.Muted, 9.5f);
            Novo_Botao(cardManual, "Escolher .exe", 790, 86, 140, 38, Cores.Card2).Click += (s2, e2) =>
            {
                using (var dlg = new OpenFileDialog {
                    Filter = "Programas (*.exe)|*.exe|Todos os arquivos (*.*)|*.*",
                    Title = "Escolha o executável do jogo"
                })
                {
                    if (dlg.ShowDialog(this) == DialogResult.OK)
                    {
                        exeManual = dlg.FileName;
                        lblExe.Text = Novo_Truncar(exeManual, 104);
                        lblExe.ForeColor = Cores.Texto;
                        Log("Jogo manual escolhido: " + exeManual);
                    }
                }
            };
            var chkRam = Novo_Check(cardManual, "Liberar RAM antes de abrir", 14, 132, 300, true);
            var chkPrioridade = Novo_Check(cardManual, "Prioridade alta do processo", 326, 132, 300, true);
            var chkModo = Novo_Check(cardManual, "Modo de Jogo + energia alta", 638, 132, 292, true);
            var btnManual = Novo_Botao(cardManual, "Preparar e jogar", 14, 172, 260, 48, Cores.Roxo);
            btnManual.Click += async (s2, e2) =>
            {
                if (exeManual == "" || !File.Exists(exeManual))
                {
                    Log("Escolha primeiro o arquivo .exe do jogo.");
                    return;
                }
                btnManual.Enabled = false;
                try
                {
                    if (chkModo.Checked && chkRam.Checked)
                    {
                        await Novo_PrepararParaJogar();
                    }
                    else
                    {
                        if (chkRam.Checked) Log(await Task.Run(() => LiberarMemoria()));
                        if (chkModo.Checked)
                        {
                            try
                            {
                                using (var k = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\GameBar"))
                                    k.SetValue("AutoGameModeEnabled", 1, RegistryValueKind.DWord);
                            }
                            catch { }
                            await Novo_RodarProcesso("powercfg", "/setactive 8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c", 30000);
                            Log("Modo de Jogo e energia alta aplicados.");
                        }
                    }
                    Process proc = null;
                    try
                    {
                        proc = Process.Start(new ProcessStartInfo(exeManual) {
                            UseShellExecute = false,
                            WorkingDirectory = Path.GetDirectoryName(exeManual) ?? ""
                        });
                    }
                    catch
                    {
                        Novo_AbrirPrograma(exeManual, Path.GetFileNameWithoutExtension(exeManual));
                    }
                    if (proc != null)
                    {
                        Log("Jogo aberto: " + Path.GetFileName(exeManual));
                        if (chkPrioridade.Checked)
                        {
                            await Task.Delay(700);
                            try
                            {
                                proc.Refresh();
                                if (!proc.HasExited)
                                {
                                    proc.PriorityClass = ProcessPriorityClass.High;
                                    Log("Prioridade do processo definida como alta.");
                                }
                                else Log("O processo inicial já encerrou (o jogo pode ter aberto outro processo); prioridade não aplicada.");
                            }
                            catch (Exception ex) { Log("Não foi possível definir prioridade alta: " + ex.Message); }
                        }
                    }
                }
                catch (Exception ex) { Log("ERRO ao abrir o jogo manual: " + ex.Message); }
                btnManual.Enabled = true;
            };

            async Task CarregarLista()
            {
                btnRecarregar.Enabled = false;
                lblQtd.Text = "Carregando...";
                try
                {
                    var jogos = await Task.Run(() => Novo_CarregarJogosSteam());
                    Novo_LimparContainer(container);
                    int yy = 0;
                    if (jogos.Count == 0)
                    {
                        Novo_Label(container,
                            steamPath == "" ? "Steam não encontrada neste PC."
                                            : "Nenhum jogo instalado encontrado nas bibliotecas da Steam.",
                            10, 10, 850, 26, Cores.Muted, 10.5f);
                        yy = 46;
                    }
                    foreach (var jogo in jogos)
                    {
                        var linha = new PainelRedondo { Location = new Point(0, yy), Size = new Size(944, 58), Raio = 18, NeonTopo = false, Sombra = false };
                        linha.Controls.Add(new Icone("gamepad", Cores.CorIcone("gamepad"), 32) { Location = new Point(14, 13) });
                        Novo_Label(linha, Novo_Truncar(jogo.Nome, 58), 58, 7, 520, 24, Cores.Texto, 11f, true);
                        Novo_Label(linha, "Steam - appid " + jogo.AppId, 58, 33, 300, 20, Cores.Muted, 8.5f);
                        var jogoLocal = jogo;
                        Novo_Botao(linha, "Jogar", 612, 12, 100, 34, Cores.Card2).Click += (s2, e2) =>
                            Novo_AbrirPrograma("steam://rungameid/" + jogoLocal.AppId, jogoLocal.Nome);
                        var btnPrep = Novo_Botao(linha, "Preparar e jogar", 724, 12, 206, 34, Cores.Roxo);
                        btnPrep.Click += async (s2, e2) =>
                        {
                            btnPrep.Enabled = false;
                            try
                            {
                                await Novo_PrepararParaJogar();
                                Novo_AbrirPrograma("steam://rungameid/" + jogoLocal.AppId, jogoLocal.Nome);
                            }
                            catch (Exception ex) { Log("ERRO ao preparar e jogar: " + ex.Message); }
                            if (!btnPrep.IsDisposed) btnPrep.Enabled = true;
                        };
                        container.Controls.Add(linha);
                        yy += 64;
                    }
                    container.Height = yy + 6;
                    lblQtd.Text = jogos.Count + " jogo(s) instalado(s)";
                    cardManual.Location = new Point(26, container.Location.Y + container.Height + 14);
                    espacador.Location = new Point(26, cardManual.Location.Y + cardManual.Height + 16);
                    EscalarConteudo();
                }
                catch (Exception ex)
                {
                    lblQtd.Text = "Erro ao carregar a lista.";
                    Log("ERRO ao listar jogos da Steam: " + ex.Message);
                }
                btnRecarregar.Enabled = true;
            }
            btnRecarregar.Click += async (s2, e2) => await CarregarLista();
            bool jaCarregou = false;
            p.VisibleChanged += async (s2, e2) =>
            {
                if (p.Visible && !jaCarregou)
                {
                    jaCarregou = true;
                    await CarregarLista();
                }
            };
        }

        // ---------- 6. Checkup ----------
        (int nominal, int configurada) Novo_RamVelocidades()
        {
            // Mesmo leitor do Painel (WMI + SMBIOS bruto, v11.1).
            var v = LerVelocidadesRam();
            int nominal = Math.Max(v.nominal, hw.RamMHzNominal);
            int configurada = v.atual > 0 ? v.atual : hw.RamMHz;
            if (nominal > 0 && configurada > nominal) (nominal, configurada) = (configurada, nominal);
            return (nominal, configurada);
        }
        (string nome, string versao, DateTime? data) Novo_GpuDriver()
        {
            string nome = "", versao = "";
            DateTime? data = null;
            try
            {
                using (var busca = new ManagementObjectSearcher(
                    "SELECT Name, DriverVersion, DriverDate FROM Win32_VideoController"))
                {
                    foreach (ManagementObject o in busca.Get())
                    {
                        try
                        {
                            string n = o["Name"]?.ToString() ?? "";
                            string v = o["DriverVersion"]?.ToString() ?? "";
                            string d = o["DriverDate"]?.ToString() ?? "";
                            DateTime dt = DateTime.MinValue;
                            bool temData = d.Length >= 8 && DateTime.TryParseExact(
                                d.Substring(0, 8), "yyyyMMdd", CultureInfo.InvariantCulture,
                                DateTimeStyles.None, out dt);
                            if (temData && (data == null || dt > data.Value))
                            {
                                nome = n; versao = v; data = dt;
                            }
                            else if (nome == "" && n != "")
                            {
                                nome = n; versao = v;
                            }
                        }
                        catch { }
                    }
                }
            }
            catch { }
            return (nome, versao, data);
        }

        void MontarCheckup()
        {
            var p = NovoPainel("Check-up", "14 verificações de saúde, segurança e desempenho, com nota de 0 a 100 e dica para cada item.");
            var topo = CardBase(p, 26, 96, 944, 168);
            Novo_TituloCard(topo, "escudo", "Check-up completo do PC",
                "Nada e alterado aqui: e só diagnóstico. O Defender e apenas consultado (nunca desativado). Itens informativos não entram na nota.");
            var btnExecutar = Novo_Botao(topo, "Executar check-up", 14, 90, 220, 42, Cores.Roxo);
            var btnUpdate = Novo_Botao(topo, "Abrir Windows Update", 248, 90, 220, 42, Cores.Card2);
            btnUpdate.Click += (s2, e2) => Novo_AbrirPrograma("ms-settings:windowsupdate", "Windows Update");
            var lblStatus = Novo_Label(topo, "Clique em Executar check-up para começar.", 14, 140, 700, 22, Cores.Muted, 9f);
            var lblNota = Novo_Label(topo, "--/100", 700, 84, 230, 56, Cores.Muted, 28f, true);
            lblNota.TextAlign = ContentAlignment.MiddleRight;

            var container = new PainelSolido { Location = new Point(26, 278), Size = new Size(944, 60), BackColor = Cores.BG };
            p.Controls.Add(container);
            var espacador = new Etiqueta { Text = "", Size = new Size(10, 10) };
            p.Controls.Add(espacador);
            Novo_Label(container, "Os resultados aparecem aqui, um por linha, com ícone de ok ou alerta e uma dica.",
                       10, 10, 850, 26, Cores.Muted, 10.5f);

            void Desenhar(List<Novo_ItemCheckup> itens)
            {
                Novo_LimparContainer(container);
                int yy = 0;
                foreach (var item in itens)
                {
                    var linha = new PainelRedondo { Location = new Point(0, yy), Size = new Size(944, 78), Raio = 18, NeonTopo = false, Sombra = false };
                    string icone = item.Ok == true ? "escudo" : item.Ok == false ? "alerta" : "relogio";
                    Color corIcone = item.Ok == true ? Cores.Verde : item.Ok == false ? Cores.Amarelo : Cores.Muted;
                    linha.Controls.Add(new Icone(icone, corIcone, 34) { Location = new Point(14, 22) });
                    Novo_Label(linha, item.Titulo, 60, 8, 760, 24, Cores.Texto, 11f, true);
                    Novo_Label(linha, item.Resultado, 60, 33, 860, 22,
                               item.Ok == false ? Cores.Amarelo : Cores.Texto, 9.5f);
                    Novo_Label(linha, item.Dica, 60, 55, 860, 20, Cores.Muted, 8.5f);
                    string selo = item.Ok == true ? "OK" : item.Ok == false ? "MELHORAR" : "INFO";
                    var lblSelo = Novo_Label(linha, selo, 820, 10, 110, 22, corIcone, 9f, true);
                    lblSelo.TextAlign = ContentAlignment.MiddleRight;
                    container.Controls.Add(linha);
                    yy += 84;
                }
                container.Height = yy + 6;
                espacador.Location = new Point(26, 278 + container.Height + 16);
                EscalarConteudo();
            }

            btnExecutar.Click += async (s2, e2) =>
            {
                btnExecutar.Enabled = false;
                lblNota.Text = "...";
                lblNota.ForeColor = Cores.Muted;
                var itens = new List<Novo_ItemCheckup>();
                void Add(string titulo, bool? ok, string resultado, string dica)
                {
                    itens.Add(new Novo_ItemCheckup { Titulo = titulo, Ok = ok, Resultado = resultado, Dica = dica });
                    Etapa("Check-up " + itens.Count + ": " + titulo + " — " + resultado);
                    Desenhar(itens);
                }
                IniciarOperacao("Check-up completo", cancelavel: false, abrirJa: true);
                Etapa("▶ Check-up completo — cada verificação aparece aqui e na tela, uma de cada vez.");
                try
                {
                    lblStatus.Text = "Consultando segurança do Windows (Secure Boot, TPM, Defender, firewall, disco)...";
                    string script =
                        "$sb='erro'; try { $sb=Confirm-SecureBootUEFI } catch {}; 'SB=' + $sb; " +
                        "$t=$null; try { $t=Get-Tpm } catch {}; if ($t) { 'TPM=' + $t.TpmPresent + '|' + $t.TpmReady } else { 'TPM=erro' }; " +
                        "$d=$null; try { $d=Get-MpComputerStatus } catch {}; if ($d) { 'DEF=' + $d.AntivirusEnabled + '|' + $d.RealTimeProtectionEnabled } else { 'DEF=erro' }; " +
                        "try { 'FW=' + ((Get-NetFirewallProfile | Where-Object { -not $_.Enabled }).Count) } catch { 'FW=erro' }; " +
                        "try { 'DISCO=' + ((Get-PhysicalDisk | Select-Object -ExpandProperty HealthStatus) -join ',') } catch { 'DISCO=erro' }";
                    string saida = await Novo_PS_Saida(script, 90000);
                    var valores = new Dictionary<string, string>();
                    foreach (var linhaSaida in saida.Split('\n'))
                    {
                        var partes = linhaSaida.Trim().Split(new[] { '=' }, 2);
                        if (partes.Length == 2) valores[partes[0].Trim()] = partes[1].Trim();
                    }
                    string Valor(string chave) => valores.TryGetValue(chave, out var v) ? v : "erro";

                    // 1. Secure Boot
                    string sb = Valor("SB");
                    if (sb == "True") Add("Secure Boot", true, "Ativado.", "O PC só carrega software de boot assinado. Perfeito.");
                    else if (sb == "False") Add("Secure Boot", false, "Desativado.", "Ative na BIOS/UEFI (geralmente em Boot ou Security). Exigido por alguns jogos com anti-cheat.");
                    else Add("Secure Boot", null, "Não foi possível verificar (PC sem UEFI ou sem permissão).", "Confira na BIOS/UEFI se o Secure Boot está ativado.");

                    // 2. TPM
                    string tpm = Valor("TPM");
                    if (tpm.StartsWith("True")) Add("TPM", true, "Presente" + (tpm.Contains("|True") ? " e pronto." : ", mas não está pronto."),
                        "Chip de segurança usado pelo Windows 11 e pelo BitLocker.");
                    else if (tpm.StartsWith("False")) Add("TPM", false, "Não detectado.", "Veja na BIOS se o TPM/fTPM/PTT está ativado; muitas placas vêm com ele desligado.");
                    else Add("TPM", null, "Não foi possível verificar.", "Confira na BIOS/UEFI (TPM, fTPM ou PTT).");

                    // 3. TRIM
                    lblStatus.Text = "Verificando TRIM do SSD...";
                    var trim = await Novo_RodarProcesso("fsutil", "behavior query DisableDeleteNotify", 30000);
                    if (trim.saida.Contains("= 0"))
                        Add("TRIM do SSD", true, "Ativo (DisableDeleteNotify = 0).", "O SSD mantem a velocidade ao longo do tempo.");
                    else if (trim.saida.Contains("= 1"))
                        Add("TRIM do SSD", false, "Desativado (DisableDeleteNotify = 1).", "Rode como administrador: fsutil behavior set DisableDeleteNotify 0");
                    else Add("TRIM do SSD", null, "Não foi possível verificar.", "Rode: fsutil behavior query DisableDeleteNotify");

                    // 4. Espaco livre
                    try
                    {
                        var discoC = new DriveInfo("C");
                        double pctLivre = discoC.TotalSize > 0 ? discoC.AvailableFreeSpace * 100.0 / discoC.TotalSize : 0;
                        string res = Novo_FormatarBytes(discoC.AvailableFreeSpace) + " livres de " +
                                     Novo_FormatarBytes(discoC.TotalSize) + " (" + pctLivre.ToString("0") + "%).";
                        if (pctLivre > 15) Add("Espaço livre no C:", true, res, "Folga boa para atualizações e jogos.");
                        else Add("Espaço livre no C:", false, res, "Abaixo de 15% o Windows e os jogos sofrem. Use a tela Limpeza e desinstale o que não usa.");
                    }
                    catch { Add("Espaço livre no C:", null, "Não foi possível medir.", "Confira em Este Computador."); }

                    // 5. Dual channel
                    if (hw.Pentes >= 2)
                        Add("RAM em dual channel", true, hw.Pentes + " pentes detectados (" + hw.RamGB + " GB).",
                            "Dois canais dobram a banda de memória; ótimo para FPS.");
                    else
                        Add("RAM em dual channel", false, "Apenas " + hw.Pentes + " pente detectado (" + hw.RamGB + " GB).",
                            "Um segundo pente igual (mesma capacidade e velocidade) costuma dar um salto grande de FPS.");

                    // 6. Velocidade da RAM
                    lblStatus.Text = "Verificando velocidade da RAM...";
                    var vel = await Task.Run(() => Novo_RamVelocidades());
                    if (vel.nominal > 0 && vel.configurada > 0)
                    {
                        if (vel.configurada >= vel.nominal * 0.95)
                            Add("RAM na velocidade nominal", true, "Rodando a " + vel.configurada + " MHz (nominal " + vel.nominal + " MHz).",
                                "XMP/EXPO está fazendo o trabalho dele.");
                        else
                            Add("RAM na velocidade nominal", false, "Rodando a " + vel.configurada + " MHz, mas o pente e de " + vel.nominal + " MHz.",
                                "Ative o XMP (Intel) ou EXPO/DOCP (AMD) na BIOS para liberar a velocidade total.");
                    }
                    else Add("RAM na velocidade nominal", null, "Não foi possível ler as velocidades.",
                             "Confira na BIOS se XMP/EXPO está ativado.");

                    // 7. Driver de video
                    lblStatus.Text = "Verificando driver de vídeo...";
                    var gpu = await Task.Run(() => Novo_GpuDriver());
                    if (gpu.data != null)
                    {
                        int dias = (int)(DateTime.Now - gpu.data.Value).TotalDays;
                        string res = (gpu.nome != "" ? gpu.nome : hw.GPU) + " - driver " + gpu.versao +
                                     " de " + gpu.data.Value.ToString("dd/MM/yyyy") + " (" + dias + " dias atras).";
                        if (dias <= 180) Add("Driver de vídeo", true, res, "Driver recente o bastante para os jogos atuais.");
                        else Add("Driver de vídeo", false, res, "Driver com mais de 6 meses: atualize no site da NVIDIA/AMD/Intel (evite o driver genérico do Windows Update).");
                    }
                    else Add("Driver de vídeo", null, "Não foi possível ler a data do driver.",
                             "Confira no Gerenciador de Dispositivos ou no painel da placa de vídeo.");

                    // 8. Inicializacao
                    int qtdInicio = 0;
                    try { qtdInicio = Novo_CarregarInicio().Count(e => e.Ativo); } catch { }
                    if (qtdInicio <= 12)
                        Add("Programas na inicialização", true, qtdInicio + " entrada(s) ativa(s).",
                            "Quantidade saudável; o PC fica pronto rápido após o login.");
                    else
                        Add("Programas na inicialização", false, qtdInicio + " entradas ativas (muita coisa).",
                            "Desative o que não precisa abrir sozinho na tela Inicialização.");

                    // 9. Defender (somente leitura)
                    string def = Valor("DEF");
                    if (def.StartsWith("True"))
                        Add("Antivírus (Defender)", true, "Ativo" + (def.Contains("|True") ? " com proteção em tempo real." : ", mas a proteção em tempo real está desligada."),
                            def.Contains("|True") ? "Proteção ligada, como deve ser." : "Religue a proteção em tempo real em Segurança do Windows.");
                    else if (def.StartsWith("False"))
                        Add("Antivírus (Defender)", false, "Desativado ou substituido por outro antivírus.",
                            "Se não houver outro antivírus instalado, reative em Segurança do Windows > Proteção contra virus.");
                    else Add("Antivírus (Defender)", null, "Não foi possível verificar.",
                             "Confira em Segurança do Windows. Este app nunca desativa o antivírus.");

                    // 10. Firewall
                    string fw = Valor("FW");
                    int fwDesligados;
                    if (int.TryParse(fw, out fwDesligados))
                    {
                        if (fwDesligados == 0) Add("Firewall do Windows", true, "Ativo em todos os perfis (domínio, privado e público).",
                            "Barreira básica contra conexões indesejadas, ligada.");
                        else Add("Firewall do Windows", false, fwDesligados + " perfil(is) com o firewall desligado.",
                            "Religue em Segurança do Windows > Firewall e proteção de rede.");
                    }
                    else Add("Firewall do Windows", null, "Não foi possível verificar.",
                             "Confira em Segurança do Windows > Firewall e proteção de rede.");

                    // 11. Saude do disco
                    string disco = Valor("DISCO");
                    if (disco != "erro" && disco != "")
                    {
                        bool saudavel = disco.Split(',').All(s => s.Trim().Equals("Healthy", StringComparison.OrdinalIgnoreCase));
                        if (saudavel) Add("Saúde do disco", true, "Status: " + disco + ".", "SSD/HD sem sinais de falha reportados.");
                        else Add("Saúde do disco", false, "Status: " + disco + ".",
                                 "Faça backup dos arquivos importantes agora e investigue com o CrystalDiskInfo (tela Instalar apps).");
                    }
                    else Add("Saúde do disco", null, "Não foi possível verificar.",
                             "Use o CrystalDiskInfo para ver o SMART do disco.");

                    // 12. Modo de Jogo
                    bool modoJogo = true;
                    try
                    {
                        using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\GameBar"))
                        {
                            var v = k?.GetValue("AutoGameModeEnabled");
                            if (v != null && Convert.ToInt32(v) == 0) modoJogo = false;
                        }
                    }
                    catch { }
                    if (modoJogo) Add("Modo de Jogo", true, "Ligado.", "O Windows prioriza o jogo e segura notificações e atualizações.");
                    else Add("Modo de Jogo", false, "Desligado.", "Ligue na tela Windows (Modo de Jogo) ou em Configurações > Jogos > Modo de Jogo.");

                    // 13. Hz do monitor
                    if (hw.Hz >= 120)
                        Add("Taxa de atualização do monitor", true, hw.Resolucao + " @ " + hw.Hz + " Hz.",
                            "Fluidez de sobra para FPS competitivo.");
                    else if (hw.Hz >= 60)
                        Add("Taxa de atualização do monitor", true, hw.Resolucao + " @ " + hw.Hz + " Hz.",
                            "Se o monitor suporta 120/144/165 Hz, confira se está no máximo em Configurações > Tela > Tela avançada.");
                    else if (hw.Hz > 0)
                        Add("Taxa de atualização do monitor", false, hw.Resolucao + " @ " + hw.Hz + " Hz (abaixo de 60).",
                            "Ajuste em Configurações > Sistema > Tela > Tela avançada e confira o cabo (HDMI/DisplayPort).");
                    else Add("Taxa de atualização do monitor", null, "Não foi possível ler os Hz.",
                             "Confira em Configurações > Sistema > Tela > Tela avançada.");

                    // 14. Atualizacoes (informativo)
                    Add("Atualizações do Windows", null, "Verifique no Windows Update (botão acima).",
                        "Consultar atualizações pendentes de forma confiável demora; o Windows Update mostra na hora. Mantenha em dia por segurança.");

                    int considerados = itens.Count(i => i.Ok.HasValue);
                    int oks = itens.Count(i => i.Ok == true);
                    int melhorar = itens.Count(i => i.Ok == false);
                    int nota = considerados > 0 ? (int)Math.Round(oks * 100.0 / considerados) : 0;
                    // v12: guarda o resultado para o relatório PDF do cliente.
                    ultimoCheckupItens = itens;
                    ultimoCheckupNota = nota;
                    ultimoCheckupQuando = DateTime.Now;
                    lblNota.Text = nota + "/100";
                    lblNota.ForeColor = nota >= 80 ? Cores.Verde : nota >= 50 ? Cores.Amarelo : Cores.Vermelho;
                    lblStatus.Text = "Check-up concluído: " + oks + " ok, " + melhorar + " para melhorar, " +
                                     (itens.Count - considerados) + " informativo(s) fora da nota.";
                    Etapa("✔ Check-up concluído: nota " + nota + "/100 (" + oks + " ok, " + melhorar + " para melhorar).");
                    EncerrarOperacao("Check-up concluído: nota " + nota + "/100.");
                }
                catch (Exception ex)
                {
                    lblStatus.Text = "Erro durante o check-up: " + ex.Message;
                    Etapa("ERRO no check-up: " + ex.Message);
                    EncerrarOperacao("Check-up interrompido por erro.");
                }
                btnExecutar.Enabled = true;
            };
        }

        // ---------- 7. Ferramentas ----------
        void MontarFerramentas()
        {
            var p = NovoPainel("Ferramentas", "Perfil de ajustes (exportar/importar/desfazer), DNS com um clique e revisão semanal agendada.");
            int y = 96;

            // ----- (a) Perfil -----
            var cardPerfil = CardBase(p, 26, y, 944, 232);
            Novo_TituloCard(cardPerfil, "ferramenta", "Perfil de ajustes",
                "Exporta um JSON com o estado de todos os interruptores (nome do ajuste -> ligado). Importar reaplica o perfil neste ou em outro PC. " +
                "Ajustes que funcionam por comando (energia, hibernação etc.) não tem estado detectável e são ignorados no perfil.");
            var lblPerfil = Novo_Label(cardPerfil, Catalogo.Todos.Count + " ajustes no catálogo.", 14, 196, 900, 24, Cores.Muted, 9f);
            Novo_Botao(cardPerfil, "Exportar perfil", 14, 132, 220, 48, Cores.Roxo).Click += (s2, e2) =>
            {
                try
                {
                    using (var dlg = new SaveFileDialog {
                        Filter = "Perfil JSON (*.json)|*.json|Todos os arquivos (*.*)|*.*",
                        FileName = "perfil-impulso.json",
                        Title = "Salvar perfil de ajustes"
                    })
                    {
                        if (dlg.ShowDialog(this) != DialogResult.OK) return;
                        var mapa = new Dictionary<string, bool>();
                        foreach (var a in Catalogo.Todos) mapa[a.Nome] = AjusteLigado(a);
                        string json = JsonSerializer.Serialize(mapa, new JsonSerializerOptions { WriteIndented = true });
                        File.WriteAllText(dlg.FileName, json);
                        int ligados = mapa.Values.Count(v => v);
                        lblPerfil.Text = "Perfil exportado: " + mapa.Count + " ajustes (" + ligados + " ligados) em " + dlg.FileName;
                        Log("Perfil exportado para " + dlg.FileName + " (" + ligados + " de " + mapa.Count + " ajustes ligados).");
                    }
                }
                catch (Exception ex)
                {
                    lblPerfil.Text = "Erro ao exportar: " + ex.Message;
                    Log("ERRO ao exportar perfil: " + ex.Message);
                }
            };
            var btnImportar = Novo_Botao(cardPerfil, "Importar perfil", 248, 132, 220, 48, Cores.Card2);
            btnImportar.Click += async (s2, e2) =>
            {
                if (!btnImportar.Enabled) return;
                try
                {
                    using (var dlg = new OpenFileDialog {
                        Filter = "Perfil JSON (*.json)|*.json|Todos os arquivos (*.*)|*.*",
                        Title = "Abrir perfil de ajustes"
                    })
                    {
                        if (dlg.ShowDialog(this) != DialogResult.OK) return;
                        string json = File.ReadAllText(dlg.FileName);
                        var mapa = JsonSerializer.Deserialize<Dictionary<string, bool>>(json);
                        if (mapa == null || mapa.Count == 0)
                        {
                            lblPerfil.Text = "Arquivo de perfil vazio ou inválido.";
                            return;
                        }
                        // v12: mesma lógica dos perfis nomeados (prévia +
                        // confirmação + ponto de restauração + passo a passo).
                        btnImportar.Enabled = false;
                        await AplicarMapaPerfilAsync(mapa,
                            "Importar perfil", "Importar este perfil",
                            "Prévia da importação de perfil",
                            "Antes de importar perfil " + ImpulsoInfo.VersaoCompleta,
                            "Perfil importado", "Perfil importado com falhas",
                            (aplicados, falhas) => aplicados + " aplicado(s), " + falhas +
                                " falha(s), de " + Path.GetFileName(dlg.FileName) + ".",
                            texto => lblPerfil.Text = texto);
                        btnImportar.Enabled = true;
                    }
                }
                catch (Exception ex)
                {
                    lblPerfil.Text = "Erro ao importar: " + ex.Message;
                    Log("ERRO ao importar perfil: " + ex.Message);
                    LogArquivo.Registrar("Importar perfil", ex);
                    btnImportar.Enabled = true;
                }
            };
            var btnDesfazerTudo = Novo_Botao(cardPerfil, "Desfazer tudo", 482, 132, 220, 48, Color.FromArgb(140, 40, 50));
            btnDesfazerTudo.Click += async (s2, e2) =>
            {
                if (!btnDesfazerTudo.Enabled) return;
                var resp = MessageBox.Show(
                    "Desfazer TODOS os " + Catalogo.Todos.Count + " ajustes do catálogo?\n\n" +
                    "Cada ajuste volta ao valor que tinha antes de o Impulso ligar (quando há registro " +
                    "no Histórico); sem registro, volta ao valor padrão (desligado). " +
                    "Isso inclui ajustes por comando (ex.: plano de energia, hibernação). " +
                    "Dica: exporte o perfil antes, para poder restaurar depois.",
                    "Desfazer tudo", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
                if (resp != DialogResult.Yes) return;
                btnDesfazerTudo.Enabled = false;
                try
                {
                    int ok = 0, falhas = 0, idxDesf = 0;
                    IniciarOperacao("Desfazer tudo", cancelavel: false, abrirJa: true);
                    Etapa("▶ Desfazendo todos os " + Catalogo.Todos.Count + " ajustes, um de cada vez — acompanhe abaixo.");
                    foreach (var a in Catalogo.Todos)
                    {
                        idxDesf++;
                        lblPerfil.Text = "Desfazendo: " + a.Nome + "...";
                        Etapa("Desfazendo " + idxDesf + " de " + Catalogo.Todos.Count + ": " + a.Nome + "...");
                        if (await AplicarAjuste(a, false)) ok++;
                        else falhas++;
                    }
                    AtualizarTogglesAjustes();
                    EncerrarOperacao("Desfazer tudo: " + ok + " desfeito(s), " + falhas + " falha(s).");
                    Etapa("✔ Desfazer tudo concluído: " + ok + " de " + Catalogo.Todos.Count + " ajuste(s) desfeito(s), " + falhas + " falha(s).");
                    lblPerfil.Text = "Desfazer tudo: " + ok + " ajuste(s) desfeito(s)" +
                                     (falhas > 0 ? ", " + falhas + " FALHOU/FALHARAM (veja o log)" : "") + ".";
                    Log("Desfazer tudo: " + ok + " de " + Catalogo.Todos.Count + " ajuste(s) desfeito(s)" +
                        (falhas > 0 ? ", " + falhas + " falha(s)." : "."));
                    RegistrarHistorico("Perfil",
                        falhas == 0 ? "Desfazer tudo concluído" : "Desfazer tudo com falhas",
                        ok + " de " + Catalogo.Todos.Count + " ajuste(s) desfeito(s).",
                        sucesso: falhas == 0);
                }
                catch (Exception ex)
                {
                    lblPerfil.Text = "Erro ao desfazer: " + ex.Message;
                    Log("ERRO no desfazer tudo: " + ex.Message);
                    LogArquivo.Registrar("Desfazer tudo", ex);
                }
                btnDesfazerTudo.Enabled = true;
            };
            y += 232 + 14;

            // ----- (b) DNS com um clique -----
            var cardDns = CardBase(p, 26, y, 944, 292);
            Novo_TituloCard(cardDns, "rede", "DNS com um clique",
                "Troca o servidor DNS do adaptador de rede ativo. AdGuard bloqueia anúncios e rastreio; Cloudflare e rápido e privado; Automático volta ao do roteador/provedor. Pode pedir administrador.");
            var lblDnsAtual = Novo_Label(cardDns, "DNS atual: consultando...", 14, 86, 916, 48, Cores.Texto, 9.5f);
            void AtualizarDns()
            {
                try
                {
                    var linhas = new List<string>();
                    foreach (var nic in NetworkInterface.GetAllNetworkInterfaces())
                    {
                        if (nic.OperationalStatus != OperationalStatus.Up) continue;
                        if (nic.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;
                        if (nic.NetworkInterfaceType != NetworkInterfaceType.Ethernet &&
                            nic.NetworkInterfaceType != NetworkInterfaceType.Wireless80211) continue;
                        var enderecos = new List<string>();
                        foreach (var ip in nic.GetIPProperties().DnsAddresses)
                            enderecos.Add(ip.ToString());
                        linhas.Add(nic.Name + ": " + (enderecos.Count > 0 ? string.Join(", ", enderecos) : "(automático)"));
                    }
                    lblDnsAtual.Text = linhas.Count > 0
                        ? "DNS atual:\n" + string.Join("\n", linhas)
                        : "DNS atual: nenhum adaptador físico (cabo/Wi-Fi) ativo encontrado.";
                }
                catch (Exception ex)
                {
                    lblDnsAtual.Text = "DNS atual: erro ao consultar (" + ex.Message + ").";
                }
            }
            // Le adaptador + DNS atuais (o mesmo adaptador que o script altera).
            async Task<(string adaptador, string servidores)?> LerDnsAtual()
            {
                // NameServer vazio no registro da interface = DNS automatico (DHCP),
                // mesmo o Windows mostrando o servidor do roteador.
                string saida = await Novo_PS_Saida(
                    "$a=Get-NetAdapter -Physical | Where-Object Status -eq 'Up' | Select-Object -First 1; " +
                    "if ($a) { $g=$a.InterfaceGuid; " +
                    "$ns4=(Get-ItemProperty -Path \"HKLM:\\SYSTEM\\CurrentControlSet\\Services\\Tcpip\\Parameters\\Interfaces\\$g\" -Name NameServer -ErrorAction SilentlyContinue).NameServer; " +
                    "$ns6=(Get-ItemProperty -Path \"HKLM:\\SYSTEM\\CurrentControlSet\\Services\\Tcpip6\\Parameters\\Interfaces\\$g\" -Name NameServer -ErrorAction SilentlyContinue).NameServer; " +
                    "if (-not $ns4 -and -not $ns6) { $a.Name + '|' } " +
                    "else { $d=Get-DnsClientServerAddress -InterfaceIndex $a.ifIndex; " +
                    "$s=($d | ForEach-Object { $_.ServerAddresses }) -join ','; $a.Name + '|' + $s } }", 30000);
                var partes = saida.Trim().Split(new[] { '|' }, 2);
                if (partes.Length != 2 || partes[0].Trim() == "") return null;
                return (partes[0].Trim(), partes[1].Trim());
            }
            async Task<bool> AplicarDns(string nome, string[] servidores)
            {
                // Antes da primeira troca, salva o DNS que estava (p/ restaurar depois).
                if (servidores != null && !config.DnsAnteriorSalvo)
                {
                    var atual = await LerDnsAtual();
                    if (atual.HasValue)
                    {
                        config.DnsAnteriorSalvo = true;
                        config.DnsAnteriorAdaptador = atual.Value.adaptador;
                        config.DnsAnterior = atual.Value.servidores;
                        DadosApp.SalvarConfig(config);
                        Log("DNS anterior salvo (" + atual.Value.adaptador + ": " +
                            (atual.Value.servidores == "" ? "automático/DHCP" : atual.Value.servidores) +
                            "). O botão Automático restaura esse valor.");
                    }
                }
                // "Automatico" com anterior salvo restaura o anterior, nao so o DHCP.
                string[] efetivos = servidores;
                string nomeEfetivo = nome;
                if (servidores == null && config.DnsAnteriorSalvo && config.DnsAnterior != "")
                {
                    efetivos = config.DnsAnterior.Split(',');
                    nomeEfetivo = "anterior (" + config.DnsAnterior + ")";
                }
                string script;
                if (efetivos == null)
                {
                    script = "$a=Get-NetAdapter -Physical | Where-Object Status -eq 'Up' | Select-Object -First 1; " +
                             "if (-not $a) { throw 'Nenhum adaptador físico ativo encontrado.' } " +
                             "Set-DnsClientServerAddress -InterfaceIndex $a.ifIndex -ResetServerAddresses; " +
                             "'DNS automático (DHCP) no adaptador ' + $a.Name";
                }
                else
                {
                    script = "$a=Get-NetAdapter -Physical | Where-Object Status -eq 'Up' | Select-Object -First 1; " +
                             "if (-not $a) { throw 'Nenhum adaptador físico ativo encontrado.' } " +
                             "Set-DnsClientServerAddress -InterfaceIndex $a.ifIndex -ServerAddresses ('" +
                             string.Join("','", efetivos) + "'); " +
                             "'DNS " + nomeEfetivo + " aplicado no adaptador ' + $a.Name";
                }
                bool ok = await RodarPS("DNS " + nome, script);
                RegistrarHistorico("DNS",
                    ok ? "DNS " + nomeEfetivo + " aplicado" : "DNS " + nome + " FALHOU",
                    ok ? "Servidores: " + (efetivos == null ? "automático (DHCP)" : string.Join(", ", efetivos))
                       : "Veja o log.",
                    sucesso: ok);
                if (ok && servidores == null)
                {
                    // Restaurou: limpa o salvo p/ a proxima troca capturar o atual.
                    config.DnsAnteriorSalvo = false;
                    config.DnsAnterior = "";
                    config.DnsAnteriorAdaptador = "";
                    DadosApp.SalvarConfig(config);
                }
                await Task.Delay(600);
                AtualizarDns();
                return ok;
            }
            var btnAdGuard = Novo_Botao(cardDns, "AdGuard (sem anúncios)", 14, 148, 262, 46, Cores.Roxo);
            Novo_Label(cardDns, "94.140.14.14 / 94.140.15.15 (+ IPv6)", 14, 198, 262, 20, Cores.Muted, 8.5f);
            var btnCloudflare = Novo_Botao(cardDns, "Cloudflare (rápido)", 290, 148, 262, 46, Cores.Card2);
            Novo_Label(cardDns, "1.1.1.1 / 1.0.0.1 (+ IPv6)", 290, 198, 262, 20, Cores.Muted, 8.5f);
            var btnAuto = Novo_Botao(cardDns, "Automático (DHCP)", 566, 148, 220, 46, Cores.Card2);
            async Task ClicarDns(string nome, string[] servidores)
            {
                btnAdGuard.Enabled = btnCloudflare.Enabled = btnAuto.Enabled = false;
                try { await AplicarDns(nome, servidores); }
                finally
                {
                    if (!btnAdGuard.IsDisposed)
                        btnAdGuard.Enabled = btnCloudflare.Enabled = btnAuto.Enabled = true;
                }
            }
            btnAdGuard.Click += async (s2, e2) =>
                await ClicarDns("AdGuard", new[] { "94.140.14.14", "94.140.15.15", "2a10:50c0::ad1:ff", "2a10:50c0::ad2:ff" });
            btnCloudflare.Click += async (s2, e2) =>
                await ClicarDns("Cloudflare", new[] { "1.1.1.1", "1.0.0.1", "2606:4700:4700::1111", "2606:4700:4700::1001" });
            btnAuto.Click += async (s2, e2) => await ClicarDns("Automático", null);
            Novo_Label(cardDns, "Volta ao DNS do roteador/provedor", 566, 198, 260, 20, Cores.Muted, 8.5f);
            Novo_Botao(cardDns, "Atualizar", 800, 148, 130, 46, Cores.Card2).Click += (s2, e2) => AtualizarDns();
            Novo_Label(cardDns, "Depois de trocar, sites podem levar alguns segundos para responder no novo DNS. O DNS que estava antes fica salvo: clique em Automático para restaurá-lo.",
                       14, 248, 916, 24, Cores.Muted, 9f);
            AtualizarDns();
            y += 292 + 14;

            // ----- (c) Revisao semanal agendada -----
            var cardRevisao = CardBase(p, 26, y, 944, 222);
            Novo_TituloCard(cardRevisao, "relogio", "Revisão semanal agendada",
                "Cria uma tarefa do Windows que abre este programa todo domingo as 10:00, para você rodar a revisão semanal da tela Manutenção. A tarefa só abre o app; nada roda escondido.");
            var lblRevisao = Novo_Label(cardRevisao, "Estado da tarefa: consultando...", 14, 92, 700, 28, Cores.Texto, 10.5f, true);
            async Task AtualizarRevisao()
            {
                var r = await Novo_RodarProcesso("schtasks", "/query /tn ImpulsoRevisao", 30000);
                Novo_UI(() =>
                {
                    if (lblRevisao.IsDisposed) return;
                    if (r.codigo == 0)
                    {
                        lblRevisao.Text = "Estado da tarefa: ATIVA (domingo as 10:00 abre " +
                                          Path.GetFileName(Application.ExecutablePath) + ")";
                        lblRevisao.ForeColor = Cores.Verde;
                    }
                    else
                    {
                        lblRevisao.Text = "Estado da tarefa: desativada";
                        lblRevisao.ForeColor = Cores.Muted;
                    }
                });
            }
            var btnAtivarRev = Novo_Botao(cardRevisao, "Ativar (domingo 10:00)", 14, 134, 260, 46, Cores.Roxo);
            btnAtivarRev.Click += async (s2, e2) =>
            {
                btnAtivarRev.Enabled = false;
                try
                {
                    string exe = Application.ExecutablePath;
                    string args = "/create /tn ImpulsoRevisao /tr \"\\\"" + exe +
                                  "\\\"\" /sc WEEKLY /d SUN /st 10:00 /f";
                    var r = await Novo_RodarProcesso("schtasks", args, 30000);
                    if (r.codigo == 0) Log("Revisão semanal ativada: todo domingo as 10:00 o Otimizador abre sozinho.");
                    else Log("ERRO ao criar a tarefa agendada (código " + r.codigo + "): " + Novo_Truncar(r.saida, 300));
                }
                catch (Exception ex) { Log("ERRO ao criar a tarefa agendada: " + ex.Message); }
                await AtualizarRevisao();
                btnAtivarRev.Enabled = true;
            };
            var btnDesativarRev = Novo_Botao(cardRevisao, "Desativar", 288, 134, 180, 46, Color.FromArgb(140, 40, 50));
            btnDesativarRev.Click += async (s2, e2) =>
            {
                btnDesativarRev.Enabled = false;
                try
                {
                    var r = await Novo_RodarProcesso("schtasks", "/delete /tn ImpulsoRevisao /f", 30000);
                    if (r.codigo == 0) Log("Revisão semanal desativada (tarefa removida).");
                    else Log("Não foi possível remover a tarefa (código " + r.codigo + "): " + Novo_Truncar(r.saida, 300));
                }
                catch (Exception ex) { Log("ERRO ao remover a tarefa agendada: " + ex.Message); }
                await AtualizarRevisao();
                btnDesativarRev.Enabled = true;
            };
            Novo_Botao(cardRevisao, "Atualizar estado", 482, 134, 200, 46, Cores.Card2).Click += async (s2, e2) =>
                await AtualizarRevisao();
            _ = AtualizarRevisao();
            y += 222 + 14;
            Novo_Espacador(p, y + 10);
        }
    }
}
