using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Impulso
{
    // ================= v12 (etapa 2): PDF do cliente, perfis nomeados, bandeja =================
    // Regras mantidas: fundo sólido quase-preto azulado (Cores.BG), nenhum
    // BackColor transparente sem SupportsTransparentBackColor antes (Etiqueta e
    // CaixaMarcacao já declaram), passo a passo ao vivo via IniciarOperacao/Etapa,
    // histórico só após resultado real, prévia + confirmação + ponto de restauração
    // antes de aplicar perfil. Nada aqui esvazia a Lixeira nem desativa o Defender
    // (o check-up só consulta a proteção, como antes).

    // ---------- instância única: segunda abertura traz a janela pra frente ----------
    // A primeira instância cria um evento nomeado; a segunda só sinaliza e sai.
    // Funciona mesmo com a janela escondida na bandeja (sem handle visível).
    static class SinalSegundaInstancia
    {
        public const string NomeEvento = @"Local\ImpulsoOtimizador_MostrarJanela";
        public static EventWaitHandle Evento;

        public static void Criar()
        {
            try { Evento = new EventWaitHandle(false, EventResetMode.AutoReset, NomeEvento); }
            catch { Evento = null; }
        }

        public static bool TentarAvisar()
        {
            try
            {
                using (var e = EventWaitHandle.OpenExisting(NomeEvento))
                {
                    e.Set();
                    return true;
                }
            }
            catch { return false; }
        }
    }

    // ---------- perfis nomeados (%AppData%\Impulso\perfis.json) ----------
    public class PerfilNomeado
    {
        public string Nome { get; set; } = "";
        public string CriadoEm { get; set; } = "";
        public string AtualizadoEm { get; set; } = "";
        public Dictionary<string, bool> Ajustes { get; set; } =
            new Dictionary<string, bool>();
    }

    static class PerfisNomeadosDados
    {
        public static string Arquivo => Path.Combine(DadosApp.Pasta, "perfis.json");

        public static List<PerfilNomeado> Carregar()
        {
            try
            {
                if (!File.Exists(Arquivo)) return new List<PerfilNomeado>();
                var lista = JsonSerializer.Deserialize<List<PerfilNomeado>>(
                    File.ReadAllText(Arquivo));
                if (lista == null) return new List<PerfilNomeado>();
                return lista
                    .Where(p => p != null && !string.IsNullOrWhiteSpace(p.Nome))
                    .Select(p =>
                    {
                        if (p.Ajustes == null) p.Ajustes = new Dictionary<string, bool>();
                        return p;
                    })
                    .ToList();
            }
            catch (Exception ex)
            {
                // Arquivo corrompido não é apagado no escuro: vira cópia de
                // segurança com data e a lista recomeça vazia.
                LogArquivo.Registrar("Perfis nomeados (arquivo inválido)", ex);
                try
                {
                    string copia = Path.Combine(DadosApp.Pasta,
                        "perfis-corrompido-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".json");
                    if (File.Exists(Arquivo)) File.Move(Arquivo, copia);
                }
                catch { }
                return new List<PerfilNomeado>();
            }
        }

        public static void Salvar(List<PerfilNomeado> lista)
        {
            Directory.CreateDirectory(DadosApp.Pasta);
            string tmp = Arquivo + ".tmp";
            File.WriteAllText(tmp, JsonSerializer.Serialize(lista,
                new JsonSerializerOptions { WriteIndented = true }));
            File.Move(tmp, Arquivo, true);
        }
    }

    partial class Janela
    {
        // Último check-up completo desta sessão (preenchido em MontarCheckup);
        // o relatório PDF usa ele quando existe.
        List<Novo_ItemCheckup> ultimoCheckupItens;
        int ultimoCheckupNota = 0;
        DateTime ultimoCheckupQuando;

        void MontarEtapa2V12()
        {
            MontarRelatorioClienteCard();
            MontarPerfisNomeadosCard();
            MontarBandejaCard();
            DesenharPerfisNomeados();
        }

        // Caixa de texto no tema (mesmo padrão da busca de ajustes).
        TextBox CaixaTextoEtapa2(Control pai, int x, int y, int w, string placeholder)
        {
            var caixa = new PainelRedondo {
                Location = new Point(x, y), Size = new Size(w, 46), Raio = 16, NeonTopo = false,
                CorFundoPai = pai is PainelRedondo ? Cores.Card : Cores.BG
            };
            pai.Controls.Add(caixa);
            var txt = new TextBox {
                Location = new Point(14, 11), Size = new Size(w - 28, 26),
                BorderStyle = BorderStyle.None, BackColor = Color.FromArgb(25, 29, 54),
                ForeColor = Cores.Texto, Font = new Font("Segoe UI", 11),
                PlaceholderText = placeholder, MaxLength = 80
            };
            caixa.Controls.Add(txt);
            return txt;
        }

        // Alertas proativos (mesma fonte do card do Painel, em V11.cs).
        List<string> ColetarAlertas()
        {
            var alertas = new List<string>();
            if (hw.RamMHzNominal > 0 && hw.RamMHz > 0 && hw.RamMHz < hw.RamMHzNominal * 0.95)
                alertas.Add("RAM rodando a " + hw.RamMHz + " MHz, mas os pentes são de " +
                            hw.RamMHzNominal + " MHz — ativar o XMP/DOCP na BIOS libera esse desempenho de graça.");
            if (hw.Pentes == 1)
                alertas.Add("Só 1 pente de RAM detectado (single channel). Um segundo pente igual dobra a largura de banda da memória.");
            double discoPctLivre = hw.TotalGB > 0 ? hw.LivreGB / hw.TotalGB * 100 : 100;
            if (hw.TotalGB > 0 && (discoPctLivre < 15 || hw.LivreGB < 30))
                alertas.Add("Disco C: com só " + hw.LivreGB + " GB livres (" +
                            Math.Round(discoPctLivre) + "%). Rode a Limpeza ou o Boost para recuperar espaço.");
            return alertas;
        }

        // ================= 3. Relatório "PC do cliente" em PDF =================
        TextBox txtNomeCliente;
        Label lblStatusRelatorio;
        Button btnGerarPdf;

        void MontarRelatorioClienteCard()
        {
            if (!paineis.TryGetValue("Meu PC", out var p)) return;
            // Entre os cards de ação (terminam ~508) e os detalhes (744).
            var card = CardBase(p, 26, 524, 944, 202);
            Novo_TituloCard(card, "monitor", "Relatório do PC do cliente (PDF)",
                "Gera um PDF bonito com hardware, saúde/check-up, alertas e o que foi feito neste PC. " +
                "Salva em Documentos e abre ao final. Só entra o nome que você digitar — nenhum outro dado pessoal.");
            txtNomeCliente = CaixaTextoEtapa2(card, 14, 92, 560,
                "Nome do cliente (ex.: Maria, PC da mãe)");
            btnGerarPdf = Novo_Botao(card, "Gerar PDF e abrir", 588, 92, 342, 46, Cores.Roxo);
            lblStatusRelatorio = Novo_Label(card,
                "Dica: rode o Check-up antes para a nota completa entrar no relatório; " +
                "sem ele, o PDF usa a nota de saúde do Painel com verificações rápidas.",
                14, 150, 916, 40, Cores.Muted, 9f);
            btnGerarPdf.Click += async (s, e) => await GerarRelatorioClientePdfAsync();
            txtNomeCliente.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Enter)
                {
                    e.SuppressKeyPress = true;
                    btnGerarPdf.PerformClick();
                }
            };
        }

        async Task GerarRelatorioClientePdfAsync()
        {
            if (btnGerarPdf == null || !btnGerarPdf.Enabled) return;
            string cliente = (txtNomeCliente.Text ?? "").Trim();
            btnGerarPdf.Enabled = false;
            lblStatusRelatorio.Text = "Gerando o PDF...";
            lblStatusRelatorio.ForeColor = Cores.Muted;
            IniciarOperacao("Relatório do PC do cliente (PDF)", cancelavel: false, abrirJa: true);
            Etapa("▶ Gerando o relatório do PC do cliente" +
                  (cliente != "" ? " (" + cliente + ")" : "") + "...");
            try
            {
                Etapa("Coletando o hardware (dados do Meu PC detalhado)...");
                if (detalhesPC == null) await ColetarDetalhesPCAsync(forcar: false);
                AtualizarTelemetria(); // nota de saúde fresca
                Etapa("Montando o PDF: hardware, saúde/check-up, alertas e histórico...");
                var dados = await Task.Run(() => MontarDadosRelatorio(cliente));
                byte[] pdf = await Task.Run(() => GeradorPdfRelatorio.Gerar(dados));

                string documentos = Environment.GetFolderPath(
                    Environment.SpecialFolder.MyDocuments);
                Directory.CreateDirectory(documentos);
                string arquivo = CaminhoRelatorioPdf(documentos, cliente);
                Etapa("Salvando em Documentos: " + Path.GetFileName(arquivo) + "...");
                await Task.Run(() => File.WriteAllBytes(arquivo, pdf));

                RegistrarHistorico("Relatório",
                    "Relatório do PC do cliente gerado (PDF)",
                    "Cliente: " + (cliente != "" ? cliente : "(nome não informado)") +
                    ". Arquivo " + Path.GetFileName(arquivo) + " em Documentos. Nota " +
                    dados.Nota + "/100.",
                    sucesso: true);
                Etapa("✔ PDF salvo em " + arquivo);
                lblStatusRelatorio.Text = "PDF salvo em Documentos\\" +
                    Path.GetFileName(arquivo) + " (nota " + dados.Nota + "/100).";
                lblStatusRelatorio.ForeColor = Cores.Verde;
                try
                {
                    Process.Start(new ProcessStartInfo(arquivo) { UseShellExecute = true });
                    Etapa("Abrindo o PDF no leitor padrão...");
                }
                catch (Exception exAbrir)
                {
                    Log("ATENÇÃO: o PDF foi salvo, mas não consegui abrir automaticamente: " +
                        exAbrir.Message);
                    lblStatusRelatorio.Text +=
                        " Não consegui abrir sozinho — abra o arquivo em Documentos.";
                    lblStatusRelatorio.ForeColor = Cores.Amarelo;
                }
                EncerrarOperacao("Relatório PDF gerado: " + Path.GetFileName(arquivo));
            }
            catch (Exception ex)
            {
                Etapa("ERRO ao gerar o relatório: " + ex.Message);
                LogArquivo.Registrar("Relatório PDF do cliente", ex);
                lblStatusRelatorio.Text = "Erro ao gerar o PDF: " + ex.Message;
                lblStatusRelatorio.ForeColor = Cores.Vermelho;
                RegistrarHistorico("Relatório", "Relatório do PC do cliente FALHOU",
                    ex.Message, sucesso: false);
                EncerrarOperacao("Relatório PDF interrompido por erro.");
            }
            finally
            {
                if (btnGerarPdf != null && !btnGerarPdf.IsDisposed)
                    btnGerarPdf.Enabled = true;
            }
        }

        static string CaminhoRelatorioPdf(string pasta, string cliente)
        {
            string nomeSeguro = SanitizarNomeArquivo(cliente);
            string baseNome = "Impulso-relatorio-" +
                (nomeSeguro != "" ? nomeSeguro + "-" : "") +
                DateTime.Now.ToString("yyyyMMdd-HHmm");
            string caminho = Path.Combine(pasta, baseNome + ".pdf");
            for (int i = 2; File.Exists(caminho); i++)
                caminho = Path.Combine(pasta, baseNome + "-" + i + ".pdf");
            return caminho;
        }

        static string SanitizarNomeArquivo(string nome)
        {
            var sb = new StringBuilder();
            foreach (char ch in (nome ?? "").Trim())
            {
                if (char.IsLetterOrDigit(ch) || ch == '-' || ch == '_') sb.Append(ch);
                else if (ch == ' ') sb.Append('-');
                // resto (/, \, :, acento fica: é letra) é descartado
                if (sb.Length >= 40) break;
            }
            return sb.ToString().Trim('-');
        }

        string ValorSecaoPC(string secao, string rotulo)
        {
            try
            {
                var s = detalhesPC?.FirstOrDefault(x => x.Nome == secao);
                if (s == null) return null;
                foreach (var (r, v) in s.Itens)
                    if (r == rotulo) return v;
            }
            catch { }
            return null;
        }

        // Monta os dados do PDF (roda em segundo plano: lê WMI/registro).
        RelatorioPdfDados MontarDadosRelatorio(string cliente)
        {
            var dados = new RelatorioPdfDados {
                Cliente = cliente,
                DataTexto = DateTime.Now.ToString("dd/MM/yyyy 'às' HH:mm"),
                Versao = ImpulsoInfo.VersaoCompleta
            };

            // ----- hardware resumido (Visão geral + pentes do Meu PC detalhado) -----
            var geral = detalhesPC?.FirstOrDefault(s => s.Nome == "Visão geral");
            if (geral != null && geral.Itens.Count > 0)
            {
                foreach (var item in geral.Itens)
                {
                    dados.Hardware.Add(item);
                    if (item.rotulo == "Memória RAM")
                    {
                        var secRam = detalhesPC.FirstOrDefault(s => s.Nome == "RAM");
                        if (secRam != null)
                            foreach (var pente in secRam.Itens)
                                if (pente.rotulo.StartsWith("Pente "))
                                    dados.Hardware.Add(pente);
                    }
                }
            }
            else
            {
                dados.Hardware.Add(("Processador", hw.CPU + " — " + hw.Nucleos +
                                    " núcleos / " + hw.Threads + " threads"));
                dados.Hardware.Add(("Placa de vídeo", hw.GPU +
                                    (hw.VramGB > 0 ? " — " + hw.VramGB + " GB de VRAM" : "")));
                dados.Hardware.Add(("Memória RAM", hw.RamGB + " GB em " + hw.Pentes +
                                    " pente(s) a " + hw.TextoMHz()));
                dados.Hardware.Add(("Placa-mãe", hw.Mobo));
                dados.Hardware.Add(("Armazenamento", hw.Disco + " — " + hw.LivreGB +
                                    " GB livres de " + hw.TotalGB + " GB no C:"));
                dados.Hardware.Add(("Monitor", hw.Monitor + " — " + hw.Resolucao +
                                    (hw.Hz > 0 ? " @ " + hw.Hz + " Hz" : "")));
            }

            // ----- saúde / check-up -----
            if (ultimoCheckupItens != null && ultimoCheckupItens.Count > 0)
            {
                int oks = ultimoCheckupItens.Count(i => i.Ok == true);
                int melhorar = ultimoCheckupItens.Count(i => i.Ok == false);
                int info = ultimoCheckupItens.Count - oks - melhorar;
                dados.Nota = ultimoCheckupNota;
                dados.NotaTitulo = "Nota do check-up completo (" +
                    ultimoCheckupQuando.ToString("dd/MM/yyyy 'às' HH:mm") + ")";
                dados.NotaResumo = oks + " verificação(ões) ok, " + melhorar +
                    " para melhorar" +
                    (info > 0 ? " e " + info + " informativa(s) fora da nota" : "") +
                    ". Itens abaixo, com dica nos pontos de melhoria.";
                foreach (var item in ultimoCheckupItens)
                    dados.Itens.Add(new RelatorioPdfItem {
                        Titulo = item.Titulo, Resultado = item.Resultado,
                        Dica = item.Dica, Ok = item.Ok
                    });
            }
            else
            {
                dados.Nota = score;
                dados.NotaTitulo = "Nota de saúde do Painel";
                dados.NotaResumo = (score >= 75 ? "PC saudável pela nota do Painel. "
                    : score >= 50 ? "Dá para melhorar — veja os alertas. "
                    : "Atenção: vale rodar o Boost e o Check-up. ") +
                    "O check-up completo ainda não foi executado nesta sessão; " +
                    "abaixo vão verificações rápidas. Rode o Check-up para a nota completa.";
                dados.Itens.AddRange(ItensRapidosSaude());
            }

            dados.Alertas.AddRange(ColetarAlertas());

            // ----- o que foi feito (histórico recente, só após resultado real) -----
            foreach (var e in Historico.Listar().Take(15))
            {
                string quando = e.DataHora;
                if (DateTime.TryParseExact(e.DataHora, "yyyy-MM-dd HH:mm:ss",
                        CultureInfo.InvariantCulture, DateTimeStyles.None, out var dt))
                    quando = dt.ToString("dd/MM/yyyy HH:mm");
                dados.Historico.Add((quando,
                    e.Tipo + " — " + e.Titulo + (e.Sucesso == false ? " (falhou)" : ""),
                    Novo_Truncar(e.Detalhe ?? "", 220)));
            }
            return dados;
        }

        // Verificações rápidas quando o check-up completo não rodou nesta sessão.
        List<RelatorioPdfItem> ItensRapidosSaude()
        {
            var itens = new List<RelatorioPdfItem>();
            void Add(string titulo, bool? ok, string resultado, string dica = "") =>
                itens.Add(new RelatorioPdfItem {
                    Titulo = titulo, Ok = ok, Resultado = resultado, Dica = dica });

            var vel = Novo_RamVelocidades();
            if (vel.nominal > 0 && vel.configurada > 0)
            {
                if (vel.configurada >= vel.nominal * 0.95)
                    Add("RAM na velocidade nominal", true,
                        "Rodando a " + vel.configurada + " MHz (nominal " + vel.nominal + " MHz).");
                else
                    Add("RAM na velocidade nominal", false,
                        "Rodando a " + vel.configurada + " MHz, mas o pente é de " +
                        vel.nominal + " MHz.",
                        "Ative o XMP (Intel) ou EXPO/DOCP (AMD) na BIOS.");
            }
            else Add("RAM na velocidade nominal", null,
                     "Não foi possível ler as velocidades da memória.");

            Add("RAM em dual channel", hw.Pentes >= 2,
                hw.Pentes >= 2
                    ? hw.Pentes + " pentes detectados (" + hw.RamGB + " GB)."
                    : "Apenas 1 pente detectado (" + hw.RamGB + " GB), single channel.",
                hw.Pentes >= 2 ? "" : "Um segundo pente igual costuma dar um salto grande de FPS.");

            try
            {
                var discoC = new DriveInfo("C");
                double pctLivre = discoC.TotalSize > 0
                    ? discoC.AvailableFreeSpace * 100.0 / discoC.TotalSize : 0;
                Add("Espaço livre no C:", pctLivre > 15,
                    Novo_FormatarBytes(discoC.AvailableFreeSpace) + " livres de " +
                    Novo_FormatarBytes(discoC.TotalSize) + " (" +
                    pctLivre.ToString("0") + "%).",
                    pctLivre > 15 ? "" : "Abaixo de 15% o Windows e os jogos sofrem; use a Limpeza.");
            }
            catch { Add("Espaço livre no C:", null, "Não foi possível medir."); }

            var ram = RamUso();
            Add("Memória em uso agora", ram.pct < 85,
                ram.usado + " GB de " + ram.total + " GB em uso (" + ram.pct + "%).",
                ram.pct < 85 ? "" : "Uso alto: feche programas pesados ou use Liberar memória.");

            string secureBoot = ValorSecaoPC("Visão geral", "Secure Boot");
            if (secureBoot != null && secureBoot != "não detectado")
                Add("Secure Boot", secureBoot.StartsWith("ativado"),
                    secureBoot.StartsWith("ativado") ? "Ativado." : "Desativado.",
                    secureBoot.StartsWith("ativado") ? "" : "Ative na BIOS/UEFI (Boot ou Security).");
            string tpm = ValorSecaoPC("Visão geral", "TPM");
            if (tpm != null && tpm != "não detectado")
                Add("TPM", tpm.StartsWith("presente e habilitado"),
                    char.ToUpperInvariant(tpm[0]) + tpm.Substring(1) + ".",
                    tpm.StartsWith("presente e habilitado") ? ""
                        : "Veja na BIOS se o TPM/fTPM/PTT está ativado.");
            string smart = ValorSecaoPC("Discos", "SMART (básico)");
            if (smart != null)
                Add("Saúde do disco (SMART básico)",
                    smart.StartsWith("ALERTA") ? false
                        : smart.StartsWith("sem alerta") ? true : (bool?)null,
                    char.ToUpperInvariant(smart[0]) + smart.Substring(1) +
                    (smart.EndsWith(".") ? "" : "."),
                    smart.StartsWith("ALERTA")
                        ? "Faça backup agora e troque o disco." : "");
            if (hw.Hz > 0)
                Add("Taxa de atualização do monitor", hw.Hz >= 60,
                    hw.Resolucao + " @ " + hw.Hz + " Hz.",
                    hw.Hz >= 60 ? "" : "Ajuste em Configurações > Sistema > Tela > Tela avançada.");
            return itens;
        }

        // ================= aplicar perfil (lógica única: importar + nomeado) =================
        // Prévia do que muda -> confirmação -> ponto de restauração -> passo a
        // passo ajuste a ajuste -> histórico só com o resultado real.
        async Task<(bool executou, int aplicados, int falhas)> AplicarMapaPerfilAsync(
            Dictionary<string, bool> mapa, string nomeAcao, string frasePrevia,
            string tituloPrevia, string descricaoPonto,
            string tituloHistoricoOk, string tituloHistoricoFalha,
            Func<int, int, string> detalheHistorico, Action<string> atualizarStatus)
        {
            var paraAplicar = new List<(Ajuste ajuste, bool desejado)>();
            int jaEstavam = 0, ignorados = 0;
            foreach (var a in Catalogo.Todos)
            {
                if (!mapa.TryGetValue(a.Nome, out bool desejado)) continue;
                if (a.Chave == null) { ignorados++; continue; }
                if (AjusteLigado(a) == desejado) { jaEstavam++; continue; }
                paraAplicar.Add((a, desejado));
            }
            int desconhecidos = mapa.Keys.Count(
                nome => !Catalogo.Todos.Any(a => a.Nome == nome));

            if (paraAplicar.Count == 0)
            {
                atualizarStatus("Nada para mudar: " + jaEstavam +
                    " ajuste(s) já estavam assim" +
                    (ignorados > 0 ? ", " + ignorados + " por comando ignorado(s)" : "") +
                    (desconhecidos > 0 ? ", " + desconhecidos + " nome(s) desconhecido(s)" : "") + ".");
                Log(nomeAcao + ": nenhum ajuste mudaria (" + jaEstavam +
                    " já estavam assim). Nada foi alterado e nenhum ponto foi criado.");
                MessageBox.Show(
                    "Nenhum ajuste mudaria: este PC já está igual ao perfil (" +
                    jaEstavam + " ajuste(s) já estavam assim" +
                    (ignorados > 0 ? ", " + ignorados + " por comando são ignorados" : "") +
                    ").\n\nNada foi alterado.",
                    tituloPrevia, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return (false, 0, 0);
            }

            int avancados = paraAplicar.Count(t => t.desejado &&
                (t.ajuste.Selo == "AVANÇADO" || t.ajuste.Selo == "NÃO RECOMENDO"));
            string listaPrevia = string.Join("\n", paraAplicar.Take(20).Select(t =>
                "• " + (t.desejado ? "LIGAR  " : "DESLIGAR  ") + t.ajuste.Nome +
                "  [" + t.ajuste.Selo + "]"));
            if (paraAplicar.Count > 20)
                listaPrevia += "\n• ... e mais " + (paraAplicar.Count - 20) + " ajuste(s)";
            var resp = MessageBox.Show(
                frasePrevia + " vai mudar " + paraAplicar.Count + " ajuste(s):\n\n" +
                listaPrevia + "\n\n" +
                jaEstavam + " já estavam assim, " + ignorados +
                " por comando serão ignorados" +
                (desconhecidos > 0 ? ", " + desconhecidos + " nome(s) desconhecido(s)" : "") + "." +
                (avancados > 0
                    ? "\n\nATENÇÃO: " + avancados + " deles é/são AVANÇADO ou NÃO RECOMENDO."
                    : "") +
                "\n\nUm ponto de restauração será criado antes. Continuar?",
                tituloPrevia, MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
            if (resp != DialogResult.Yes)
            {
                Log(nomeAcao + " cancelado na prévia. Nada foi alterado.");
                atualizarStatus("Cancelado na prévia. Nada foi alterado.");
                return (false, 0, 0);
            }

            atualizarStatus("Criando ponto de restauração antes de aplicar...");
            bool pontoOk = await RodarPS("Ponto de restauração (" + nomeAcao + ")",
                "Enable-ComputerRestore -Drive 'C:\\'; Checkpoint-Computer -Description '" +
                descricaoPonto.Replace("'", "''") +
                "' -RestorePointType MODIFY_SETTINGS; 'Ponto criado.'");
            if (!pontoOk)
            {
                var resp2 = MessageBox.Show(
                    "Não foi possível criar o ponto de restauração (veja o log; o Windows " +
                    "limita a 1 ponto a cada 24h).\n\nAplicar mesmo assim?",
                    "Sem ponto de restauração",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
                if (resp2 != DialogResult.Yes)
                {
                    Log(nomeAcao + " cancelado: sem ponto de restauração.");
                    atualizarStatus("Cancelado (sem ponto de restauração).");
                    return (false, 0, 0);
                }
            }

            int aplicados = 0, falhas = 0, idx = 0;
            IniciarOperacao(nomeAcao, cancelavel: false, abrirJa: true);
            Etapa("▶ " + nomeAcao + ": " + paraAplicar.Count +
                  " ajuste(s), um de cada vez — acompanhe abaixo.");
            foreach (var (ajuste, desejado) in paraAplicar)
            {
                idx++;
                atualizarStatus("Aplicando: " + ajuste.Nome + "...");
                Etapa("Aplicando " + idx + " de " + paraAplicar.Count + ": " +
                      (desejado ? "ligar " : "desligar ") + ajuste.Nome + "...");
                if (await AplicarAjuste(ajuste, desejado)) aplicados++;
                else falhas++;
            }
            atualizarStatus(nomeAcao + ": " + aplicados + " ajuste(s) aplicado(s)" +
                (falhas > 0 ? ", " + falhas + " FALHOU/FALHARAM" : "") +
                ", " + jaEstavam + " já estavam assim, " + ignorados +
                " por comando ignorado(s)" +
                (desconhecidos > 0 ? ", " + desconhecidos + " nome(s) desconhecido(s)" : "") + ".");
            AtualizarTogglesAjustes();
            EncerrarOperacao(nomeAcao + ": " + aplicados + " aplicado(s), " +
                             falhas + " falha(s).");
            Etapa("✔ " + nomeAcao + ": " + aplicados + " aplicado(s), " +
                  falhas + " falha(s).");
            Log(nomeAcao + ": " + aplicados + " aplicado(s), " + falhas +
                " falha(s), " + jaEstavam + " já estavam, " + ignorados +
                " ignorado(s) (comando), " + desconhecidos + " desconhecido(s).");
            RegistrarHistorico("Perfil",
                falhas == 0 ? tituloHistoricoOk : tituloHistoricoFalha,
                detalheHistorico(aplicados, falhas), sucesso: falhas == 0);
            return (true, aplicados, falhas);
        }

        // ================= 4. Perfis nomeados (tela Ferramentas) =================
        Panel cardPerfisNomeados, containerPerfisNomeados, cardBandeja;
        Label lblStatusPerfis, lblStatusAtalhos;
        TextBox txtNomePerfil;
        Etiqueta espacadorEtapa2;
        bool aplicandoPerfilNomeado = false;
        const int YPerfisNomeados = 1124; // abaixo do card "Começo rápido" (898+196)

        void MontarPerfisNomeadosCard()
        {
            if (!paineis.TryGetValue("Ferramentas", out var p)) return;
            cardPerfisNomeados = CardBase(p, 26, YPerfisNomeados, 944, 260);
            Novo_TituloCard(cardPerfisNomeados, "lista", "Perfis nomeados",
                "Salve o conjunto atual de ajustes com um nome (\"Meu PC\", \"PC da mãe\") dentro do app, " +
                "em %AppData%\\Impulso\\perfis.json — além de exportar/importar arquivo acima. " +
                "Aplicar mostra a prévia do que muda, cria ponto de restauração e registra no Histórico.");
            txtNomePerfil = CaixaTextoEtapa2(cardPerfisNomeados, 14, 92, 560,
                "Nome do perfil (ex.: Meu PC, PC da mãe)");
            var btnSalvar = Novo_Botao(cardPerfisNomeados, "Salvar perfil atual",
                588, 92, 342, 46, Cores.Roxo);
            btnSalvar.Click += (s, e) => SalvarPerfilNomeado();
            txtNomePerfil.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Enter)
                {
                    e.SuppressKeyPress = true;
                    SalvarPerfilNomeado();
                }
            };
            lblStatusPerfis = Novo_Label(cardPerfisNomeados,
                "Nenhum perfil nomeado ainda. Ajuste os interruptores do seu jeito e salve com um nome.",
                14, 148, 916, 24, Cores.Muted, 9f);
            containerPerfisNomeados = new PainelSolido {
                Location = new Point(14, 180), Size = new Size(916, 40), BackColor = Cores.Card
            };
            cardPerfisNomeados.Controls.Add(containerPerfisNomeados);
        }

        void PosicionarCardsEtapa2Ferramentas()
        {
            if (cardPerfisNomeados == null) return;
            if (cardBandeja != null)
                cardBandeja.Top = cardPerfisNomeados.Top + cardPerfisNomeados.Height + 14;
            if (espacadorEtapa2 != null && cardBandeja != null)
                espacadorEtapa2.Location = new Point(26,
                    cardBandeja.Top + cardBandeja.Height + 18);
        }

        void DesenharPerfisNomeados()
        {
            if (containerPerfisNomeados == null || containerPerfisNomeados.IsDisposed) return;
            var perfis = PerfisNomeadosDados.Carregar()
                .OrderBy(p => p.Nome, StringComparer.CurrentCultureIgnoreCase).ToList();
            Novo_LimparContainer(containerPerfisNomeados);
            int y = 0;
            if (perfis.Count == 0)
            {
                Novo_Label(containerPerfisNomeados,
                    "Perfis salvos aparecem aqui, com Aplicar, Renomear e Excluir.",
                    4, 6, 880, 24, Cores.Muted, 10f);
                y = 38;
            }
            foreach (var perfil in perfis)
            {
                string nome = perfil.Nome;
                var linha = new PainelRedondo {
                    Location = new Point(0, y), Size = new Size(916, 62),
                    Raio = 16, NeonTopo = false, Sombra = false, CorFundoPai = Cores.Card
                };
                Novo_Label(linha, nome, 16, 7, 520, 24, Cores.Texto, 11.5f, true);
                int ligados = perfil.Ajustes.Values.Count(v => v);
                string atualizado = perfil.AtualizadoEm;
                if (DateTime.TryParseExact(perfil.AtualizadoEm, "yyyy-MM-dd HH:mm:ss",
                        CultureInfo.InvariantCulture, DateTimeStyles.None, out var dt))
                    atualizado = dt.ToString("dd/MM/yyyy 'às' HH:mm");
                Novo_Label(linha, ligados + " de " + perfil.Ajustes.Count +
                    " ajustes ligados • atualizado em " + atualizado,
                    16, 33, 520, 20, Cores.Muted, 9f);
                var btnAplicar = Novo_Botao(linha, "Aplicar", 552, 10, 112, 42, Cores.Roxo);
                btnAplicar.Click += async (s, e) => await AplicarPerfilNomeadoAsync(nome);
                var btnRenomear = Novo_Botao(linha, "Renomear", 674, 10, 112, 42, Cores.Card2);
                btnRenomear.Click += (s, e) => RenomearPerfilNomeado(nome);
                var btnExcluir = Novo_Botao(linha, "Excluir", 796, 10, 104, 42,
                    Color.FromArgb(140, 40, 50));
                btnExcluir.Click += (s, e) => ExcluirPerfilNomeado(nome);
                containerPerfisNomeados.Controls.Add(linha);
                y += 70;
            }
            containerPerfisNomeados.Height = Math.Max(38, y - 8);
            cardPerfisNomeados.Height = 180 + containerPerfisNomeados.Height + 14;
            PosicionarCardsEtapa2Ferramentas();
            EscalarConteudo();
            EscurecerRolagens(containerPerfisNomeados);
        }

        void SalvarPerfilNomeado()
        {
            string nome = (txtNomePerfil.Text ?? "").Trim();
            if (nome == "")
            {
                lblStatusPerfis.Text = "Digite um nome para o perfil (ex.: Meu PC) e clique em Salvar.";
                lblStatusPerfis.ForeColor = Cores.Amarelo;
                txtNomePerfil.Focus();
                return;
            }
            if (nome.Length > 60) nome = nome.Substring(0, 60).Trim();
            try
            {
                var perfis = PerfisNomeadosDados.Carregar();
                var existente = perfis.FirstOrDefault(p =>
                    string.Equals(p.Nome, nome, StringComparison.CurrentCultureIgnoreCase));
                if (existente != null)
                {
                    var resp = MessageBox.Show(
                        "Já existe um perfil chamado \"" + existente.Nome +
                        "\". Substituir pelo conjunto atual de ajustes?",
                        "Perfil já existe", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
                    if (resp != DialogResult.Yes) return;
                    nome = existente.Nome; // mantém a grafia original
                }
                var mapa = new Dictionary<string, bool>();
                foreach (var a in Catalogo.Todos) mapa[a.Nome] = AjusteLigado(a);
                string agora = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
                if (existente != null)
                {
                    existente.Ajustes = mapa;
                    existente.AtualizadoEm = agora;
                }
                else
                {
                    perfis.Add(new PerfilNomeado {
                        Nome = nome, CriadoEm = agora, AtualizadoEm = agora, Ajustes = mapa
                    });
                }
                PerfisNomeadosDados.Salvar(perfis);
                int ligados = mapa.Values.Count(v => v);
                lblStatusPerfis.Text = "Perfil \"" + nome + "\" salvo: " + ligados +
                    " de " + mapa.Count + " ajustes ligados (em %AppData%\\Impulso\\perfis.json).";
                lblStatusPerfis.ForeColor = Cores.Verde;
                Log("Perfil nomeado \"" + nome + "\" salvo (" + ligados + " de " +
                    mapa.Count + " ajustes ligados).");
                RegistrarHistorico("Perfil", "Perfil \"" + nome + "\" salvo",
                    ligados + " de " + mapa.Count +
                    " ajustes ligados, em perfis.json.", sucesso: true);
                DesenharPerfisNomeados();
            }
            catch (Exception ex)
            {
                lblStatusPerfis.Text = "Erro ao salvar o perfil: " + ex.Message;
                lblStatusPerfis.ForeColor = Cores.Vermelho;
                Log("ERRO ao salvar perfil nomeado: " + ex.Message);
                LogArquivo.Registrar("Salvar perfil nomeado", ex);
            }
        }

        async Task AplicarPerfilNomeadoAsync(string nome)
        {
            if (aplicandoPerfilNomeado) return;
            var perfil = PerfisNomeadosDados.Carregar().FirstOrDefault(p =>
                string.Equals(p.Nome, nome, StringComparison.CurrentCultureIgnoreCase));
            if (perfil == null)
            {
                lblStatusPerfis.Text = "O perfil \"" + nome +
                    "\" não existe mais (a lista foi atualizada).";
                lblStatusPerfis.ForeColor = Cores.Amarelo;
                DesenharPerfisNomeados();
                return;
            }
            aplicandoPerfilNomeado = true;
            lblStatusPerfis.ForeColor = Cores.Muted;
            try
            {
                await AplicarMapaPerfilAsync(perfil.Ajustes,
                    "Aplicar perfil \"" + perfil.Nome + "\"",
                    "Aplicar o perfil \"" + perfil.Nome + "\"",
                    "Prévia do perfil \"" + perfil.Nome + "\"",
                    "Antes de aplicar perfil " + perfil.Nome + " " +
                        ImpulsoInfo.VersaoCompleta,
                    "Perfil \"" + perfil.Nome + "\" aplicado",
                    "Perfil \"" + perfil.Nome + "\" aplicado com falhas",
                    (aplicados, falhas) => aplicados + " aplicado(s), " + falhas +
                        " falha(s), do perfil nomeado \"" + perfil.Nome + "\".",
                    texto => lblStatusPerfis.Text = texto);
            }
            catch (Exception ex)
            {
                lblStatusPerfis.Text = "Erro ao aplicar o perfil: " + ex.Message;
                lblStatusPerfis.ForeColor = Cores.Vermelho;
                Log("ERRO ao aplicar perfil nomeado: " + ex.Message);
                LogArquivo.Registrar("Aplicar perfil nomeado", ex);
            }
            finally { aplicandoPerfilNomeado = false; }
        }

        void RenomearPerfilNomeado(string nomeAtual)
        {
            string novoNome = null;
            using (var f = NovoDialogo("Renomear perfil", 540, 252))
            {
                TextoDialogo(f, "Novo nome para o perfil \"" + nomeAtual + "\":",
                    24, 58, 492, 24);
                var txt = CaixaTextoEtapa2(f, 24, 90, 492, "Nome do perfil");
                txt.Text = nomeAtual;
                var lblErro = TextoDialogo(f, "", 24, 146, 492, 22, 9.5f, Cores.Vermelho);
                var btnCancelar = BotaoDialogo(f, "Cancelar", 24, 180, 180, 46, Cores.Card2);
                btnCancelar.Click += (s, e) => f.Close();
                var btnSalvar = BotaoDialogo(f, "Salvar nome", 336, 180, 180, 46, Cores.Roxo);
                btnSalvar.Click += (s, e) =>
                {
                    string candidato = (txt.Text ?? "").Trim();
                    if (candidato == "")
                    {
                        lblErro.Text = "O nome não pode ficar vazio.";
                        return;
                    }
                    if (candidato.Length > 60) candidato = candidato.Substring(0, 60).Trim();
                    bool duplicado = PerfisNomeadosDados.Carregar().Any(p =>
                        !string.Equals(p.Nome, nomeAtual,
                            StringComparison.CurrentCultureIgnoreCase) &&
                        string.Equals(p.Nome, candidato,
                            StringComparison.CurrentCultureIgnoreCase));
                    if (duplicado)
                    {
                        lblErro.Text = "Já existe outro perfil com esse nome.";
                        return;
                    }
                    novoNome = candidato;
                    f.Close();
                };
                txt.KeyDown += (s, e) =>
                {
                    if (e.KeyCode == Keys.Enter)
                    {
                        e.SuppressKeyPress = true;
                        btnSalvar.PerformClick();
                    }
                };
                f.Shown += (s, e) => { txt.Focus(); txt.SelectAll(); };
                f.ShowDialog(this);
            }
            if (novoNome == null ||
                string.Equals(novoNome, nomeAtual, StringComparison.Ordinal)) return;
            try
            {
                var perfis = PerfisNomeadosDados.Carregar();
                var perfil = perfis.FirstOrDefault(p =>
                    string.Equals(p.Nome, nomeAtual,
                        StringComparison.CurrentCultureIgnoreCase));
                if (perfil == null)
                {
                    lblStatusPerfis.Text = "O perfil \"" + nomeAtual +
                        "\" não existe mais (a lista foi atualizada).";
                    DesenharPerfisNomeados();
                    return;
                }
                perfil.Nome = novoNome;
                perfil.AtualizadoEm = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
                PerfisNomeadosDados.Salvar(perfis);
                lblStatusPerfis.Text = "Perfil renomeado para \"" + novoNome + "\".";
                lblStatusPerfis.ForeColor = Cores.Verde;
                Log("Perfil nomeado renomeado: \"" + nomeAtual + "\" -> \"" + novoNome + "\".");
                RegistrarHistorico("Perfil", "Perfil renomeado",
                    "\"" + nomeAtual + "\" virou \"" + novoNome + "\".", sucesso: true);
                DesenharPerfisNomeados();
            }
            catch (Exception ex)
            {
                lblStatusPerfis.Text = "Erro ao renomear: " + ex.Message;
                lblStatusPerfis.ForeColor = Cores.Vermelho;
                Log("ERRO ao renomear perfil nomeado: " + ex.Message);
                LogArquivo.Registrar("Renomear perfil nomeado", ex);
            }
        }

        void ExcluirPerfilNomeado(string nome)
        {
            var resp = MessageBox.Show(
                "Excluir o perfil \"" + nome + "\"?\n\n" +
                "Isso apaga só o perfil salvo no app — nenhum ajuste deste PC é alterado.",
                "Excluir perfil", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
            if (resp != DialogResult.Yes) return;
            try
            {
                var perfis = PerfisNomeadosDados.Carregar();
                int removidos = perfis.RemoveAll(p =>
                    string.Equals(p.Nome, nome, StringComparison.CurrentCultureIgnoreCase));
                if (removidos == 0)
                {
                    lblStatusPerfis.Text = "O perfil \"" + nome +
                        "\" já não existia (a lista foi atualizada).";
                    DesenharPerfisNomeados();
                    return;
                }
                PerfisNomeadosDados.Salvar(perfis);
                lblStatusPerfis.Text = "Perfil \"" + nome + "\" excluído.";
                lblStatusPerfis.ForeColor = Cores.Muted;
                Log("Perfil nomeado \"" + nome + "\" excluído.");
                RegistrarHistorico("Perfil", "Perfil \"" + nome + "\" excluído",
                    "Só o perfil salvo foi apagado; nenhum ajuste foi alterado.",
                    sucesso: true);
                DesenharPerfisNomeados();
            }
            catch (Exception ex)
            {
                lblStatusPerfis.Text = "Erro ao excluir: " + ex.Message;
                lblStatusPerfis.ForeColor = Cores.Vermelho;
                Log("ERRO ao excluir perfil nomeado: " + ex.Message);
                LogArquivo.Registrar("Excluir perfil nomeado", ex);
            }
        }

        // ================= 5. Bandeja + atalhos globais =================
        NotifyIcon iconeBandeja;
        bool saindoDeVerdade = false;
        bool avisoBandejaMostrado = false;
        bool atalhosTentados = false;
        bool liberandoMemoriaRapido = false;
        FormWindowState estadoAntesMinimizar = FormWindowState.Normal;

        const int WmHotkey = 0x0312;
        const int IdAtalhoAbrir = 0xB001;
        const int IdAtalhoLiberar = 0xB002;
        const uint ModAlt = 0x0001, ModControl = 0x0002, ModNoRepeat = 0x4000;

        [DllImport("user32.dll", SetLastError = true)]
        static extern bool RegisterHotKey(IntPtr hWnd, int id, uint modificadores, uint tecla);
        [DllImport("user32.dll")]
        static extern bool UnregisterHotKey(IntPtr hWnd, int id);
        [DllImport("user32.dll")]
        static extern bool SetForegroundWindow(IntPtr hWnd);

        void MontarBandejaCard()
        {
            if (!paineis.TryGetValue("Ferramentas", out var p)) return;
            cardBandeja = CardBase(p, 26, YPerfisNomeados + 300, 944, 244);
            Novo_TituloCard(cardBandeja, "sino", "Bandeja do sistema e atalhos globais",
                "Com a opção ligada, fechar a janela minimiza o Impulso para a bandeja (perto do relógio) " +
                "em vez de encerrar: os automáticos de memória continuam funcionando lá. " +
                "Clique duplo no ícone abre; o menu tem Abrir, Liberar memória, Boost total e Sair de verdade.");
            Novo_Label(cardBandeja, "Fechar minimiza para a bandeja",
                14, 98, 360, 26, Cores.Texto, 10.5f, true);
            var estado = Novo_Label(cardBandeja,
                config.FecharParaBandeja ? "LIGADO" : "DESLIGADO",
                386, 100, 90, 22,
                config.FecharParaBandeja ? Cores.Verde : Cores.Muted, 8.5f, true);
            var toggle = new Toggle { Location = new Point(482, 96) };
            toggle.Definir(config.FecharParaBandeja);
            toggle.Mudou += ligado =>
            {
                config.FecharParaBandeja = ligado;
                DadosApp.SalvarConfig(config);
                estado.Text = ligado ? "LIGADO" : "DESLIGADO";
                estado.ForeColor = ligado ? Cores.Verde : Cores.Muted;
                AtualizarIconeBandeja();
                Log("Fechar minimiza para a bandeja: " +
                    (ligado ? "ligado (o ícone já está perto do relógio)."
                            : "desligado (fechar a janela encerra o Impulso)."));
                if (ligado && iconeBandeja != null && iconeBandeja.Visible)
                {
                    avisoBandejaMostrado = true;
                    try
                    {
                        iconeBandeja.ShowBalloonTip(6000, "Impulso na bandeja",
                            "Fechar a janela agora minimiza para cá. Ctrl+Alt+I traz de volta; " +
                            "\"Sair de verdade\" no menu do ícone encerra.",
                            ToolTipIcon.Info);
                    }
                    catch { }
                }
            };
            cardBandeja.Controls.Add(toggle);
            Novo_Label(cardBandeja,
                "Atalhos globais (funcionam de qualquer programa, mesmo com a bandeja desligada): " +
                "Ctrl+Alt+I abre/traz o Impulso pra frente • Ctrl+Alt+L libera memória.",
                14, 140, 916, 40, Cores.Texto, 10f);
            lblStatusAtalhos = Novo_Label(cardBandeja,
                "Registrando os atalhos globais...",
                14, 188, 916, 24, Cores.Muted, 9.5f);
            Novo_Label(cardBandeja,
                "Padrão: desligado. Nada muda no fechamento até você ligar a opção acima.",
                14, 214, 916, 22, Cores.Muted, 9f);
            espacadorEtapa2 = new Etiqueta { Text = "", Size = new Size(10, 10) };
            p.Controls.Add(espacadorEtapa2);
            PosicionarCardsEtapa2Ferramentas();
        }

        void AtualizarIconeBandeja()
        {
            try
            {
                if (iconeBandeja != null)
                    iconeBandeja.Visible = config.FecharParaBandeja && !saindoDeVerdade;
            }
            catch { }
        }

        void InicializarBandejaEAtalhos()
        {
            // Ícone da bandeja (visível só com a opção ligada).
            try
            {
                var menu = new ContextMenuStrip {
                    BackColor = Cores.Card, ForeColor = Cores.Texto,
                    Font = new Font("Segoe UI", 10)
                };
                ToolStripMenuItem ItemMenu(string texto, Action acao)
                {
                    var item = new ToolStripMenuItem(texto) {
                        BackColor = Cores.Card, ForeColor = Cores.Texto
                    };
                    item.Click += (s, e) => acao();
                    menu.Items.Add(item);
                    return item;
                }
                ItemMenu("Abrir Impulso", () => MostrarJanelaImpulso());
                ItemMenu("Liberar memória",
                    () => { _ = LiberarMemoriaRapidoAsync("menu da bandeja"); });
                ItemMenu("Boost total", () => { _ = BoostDaBandejaAsync(); });
                menu.Items.Add(new ToolStripSeparator());
                ItemMenu("Sair de verdade", () => SairDeVerdade());

                iconeBandeja = new NotifyIcon {
                    Text = "Impulso " + ImpulsoInfo.VersaoCompleta +
                           " — clique duplo para abrir",
                    ContextMenuStrip = menu,
                    Visible = false
                };
                try { iconeBandeja.Icon = Icon; }
                catch
                {
                    try
                    {
                        iconeBandeja.Icon =
                            Icon.ExtractAssociatedIcon(Application.ExecutablePath);
                    }
                    catch { }
                }
                iconeBandeja.DoubleClick += (s, e) => MostrarJanelaImpulso();
                iconeBandeja.BalloonTipClicked += (s, e) => MostrarJanelaImpulso();
                AtualizarIconeBandeja();
            }
            catch (Exception ex) { LogArquivo.Registrar("Ícone da bandeja", ex); }

            Resize += (s, e) =>
            {
                if (WindowState != FormWindowState.Minimized)
                    estadoAntesMinimizar = WindowState;
            };
            FormClosing += (s, e) =>
            {
                if (saindoDeVerdade || !config.FecharParaBandeja ||
                    e.CloseReason != CloseReason.UserClosing) return;
                e.Cancel = true;
                SalvarEstadoJanela();
                Hide();
                ShowInTaskbar = false;
                Log("Impulso minimizado para a bandeja (automáticos de memória " +
                    "continuam). Ctrl+Alt+I ou clique duplo no ícone para voltar; " +
                    "\"Sair de verdade\" encerra.");
                if (!avisoBandejaMostrado && iconeBandeja != null && iconeBandeja.Visible)
                {
                    avisoBandejaMostrado = true;
                    try
                    {
                        iconeBandeja.ShowBalloonTip(6000, "Impulso continua na bandeja",
                            "Os automáticos de memória seguem funcionando. " +
                            "Ctrl+Alt+I traz a janela de volta.",
                            ToolTipIcon.Info);
                    }
                    catch { }
                }
            };
            FormClosed += (s, e) =>
            {
                try { UnregisterHotKey(Handle, IdAtalhoAbrir); } catch { }
                try { UnregisterHotKey(Handle, IdAtalhoLiberar); } catch { }
                try
                {
                    if (iconeBandeja != null)
                    {
                        iconeBandeja.Visible = false;
                        iconeBandeja.Dispose();
                    }
                }
                catch { }
            };
            Shown += (s, e) => RegistrarAtalhosGlobais();
            HandleCreated += (s, e) =>
            {
                // ShowInTaskbar (bandeja) pode recriar o handle: o registro
                // antigo morre com o HWND velho, registra no novo.
                atalhosTentados = false;
                RegistrarAtalhosGlobais();
            };

            // Segunda abertura do app sinaliza aqui e a janela vem pra frente,
            // mesmo escondida na bandeja.
            if (SinalSegundaInstancia.Evento != null)
            {
                var fio = new Thread(() =>
                {
                    try
                    {
                        while (!saindoDeVerdade)
                        {
                            SinalSegundaInstancia.Evento.WaitOne();
                            if (saindoDeVerdade || IsDisposed) break;
                            try { BeginInvoke(new Action(MostrarJanelaImpulso)); }
                            catch { break; }
                        }
                    }
                    catch { }
                }) { IsBackground = true, Name = "ImpulsoSegundaInstancia" };
                fio.Start();
            }
        }

        void RegistrarAtalhosGlobais()
        {
            if (atalhosTentados) return;
            atalhosTentados = true;
            bool okAbrir = false, okLiberar = false;
            int erroAbrir = 0, erroLiberar = 0;
            try
            {
                okAbrir = RegisterHotKey(Handle, IdAtalhoAbrir,
                    ModControl | ModAlt | ModNoRepeat, (uint)Keys.I);
                if (!okAbrir) erroAbrir = Marshal.GetLastWin32Error();
                okLiberar = RegisterHotKey(Handle, IdAtalhoLiberar,
                    ModControl | ModAlt | ModNoRepeat, (uint)Keys.L);
                if (!okLiberar) erroLiberar = Marshal.GetLastWin32Error();
            }
            catch (Exception ex) { LogArquivo.Registrar("Atalhos globais", ex); }

            string status;
            if (okAbrir && okLiberar)
            {
                status = "Atalhos registrados: Ctrl+Alt+I (abrir) e Ctrl+Alt+L (liberar memória).";
                Log(status);
            }
            else
            {
                var falhas = new List<string>();
                if (!okAbrir) falhas.Add("Ctrl+Alt+I");
                if (!okLiberar) falhas.Add("Ctrl+Alt+L");
                status = "ATENÇÃO: não consegui registrar " + string.Join(" e ", falhas) +
                    " — outro programa já usa esse atalho. O resto do Impulso funciona normal.";
                Log(status + " (códigos " + erroAbrir + "/" + erroLiberar + ")");
                LogArquivo.Registrar("Atalhos globais em conflito", null,
                    "abrir=" + okAbrir + " (" + erroAbrir + "), liberar=" +
                    okLiberar + " (" + erroLiberar + ")");
            }
            if (lblStatusAtalhos != null && !lblStatusAtalhos.IsDisposed)
            {
                lblStatusAtalhos.Text = status;
                lblStatusAtalhos.ForeColor =
                    okAbrir && okLiberar ? Cores.Verde : Cores.Amarelo;
            }
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WmHotkey)
            {
                int id = m.WParam.ToInt32();
                if (id == IdAtalhoAbrir) MostrarJanelaImpulso();
                else if (id == IdAtalhoLiberar)
                    _ = LiberarMemoriaRapidoAsync("atalho Ctrl+Alt+L");
                return;
            }
            base.WndProc(ref m);
        }

        void MostrarJanelaImpulso()
        {
            if (IsDisposed) return;
            if (InvokeRequired) { BeginInvoke(new Action(MostrarJanelaImpulso)); return; }
            try
            {
                Show();
                ShowInTaskbar = true;
                if (WindowState == FormWindowState.Minimized)
                    WindowState = estadoAntesMinimizar;
                BringToFront();
                Activate();
                try { SetForegroundWindow(Handle); } catch { }
            }
            catch (Exception ex) { LogArquivo.Registrar("Mostrar janela", ex); }
        }

        async Task LiberarMemoriaRapidoAsync(string origem)
        {
            if (liberandoMemoriaRapido)
            {
                Log("Liberar memória já está rodando (" + origem + " ignorado).");
                return;
            }
            liberandoMemoriaRapido = true;
            IniciarOperacao("Liberar memória", cancelavel: false);
            Etapa("▶ Liberando memória (" + origem + ")...");
            try
            {
                string r = await Task.Run(() => LiberarMemoria());
                Etapa("✔ " + r);
                EncerrarOperacao("Memória liberada.");
                AtualizarTelemetria();
                if (!Visible && iconeBandeja != null && iconeBandeja.Visible)
                {
                    try
                    {
                        iconeBandeja.ShowBalloonTip(5000,
                            "Impulso — memória liberada", r, ToolTipIcon.Info);
                    }
                    catch { }
                }
            }
            catch (Exception ex)
            {
                Etapa("ERRO ao liberar memória: " + ex.Message);
                LogArquivo.Registrar("Liberar memória (" + origem + ")", ex);
                EncerrarOperacao("Liberar memória falhou.");
            }
            finally { liberandoMemoriaRapido = false; }
        }

        async Task BoostDaBandejaAsync()
        {
            MostrarJanelaImpulso();
            Mostrar("Painel");
            await BoostGuiado();
        }

        void SairDeVerdade()
        {
            saindoDeVerdade = true;
            try { if (iconeBandeja != null) iconeBandeja.Visible = false; } catch { }
            Log("Saindo de verdade (menu da bandeja).");
            Close();
        }
    }
}
