using System;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace Impulso
{
    // Versao central do app (v11.1): um lugar so para mudar na proxima versao.
    static class ImpulsoInfo
    {
        public const string Versao = "12.0";
        public const string VersaoCompleta = "v" + Versao;
    }

    // Log de erros em %AppData%\Impulso\logs, um arquivo por dia,
    // mantendo os ~10 mais recentes. Nunca lanca excecao.
    static class LogArquivo
    {
        static readonly object trava = new object();
        static bool mostrandoAviso = false;

        public static string PastaLogs =>
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                         "Impulso", "logs");

        public static void Registrar(string contexto, Exception? ex = null, string? detalhe = null)
        {
            try
            {
                lock (trava)
                {
                    Directory.CreateDirectory(PastaLogs);
                    string arquivo = Path.Combine(PastaLogs,
                        "impulso-" + DateTime.Now.ToString("yyyy-MM-dd") + ".log");
                    string linha = "[" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "] " + contexto +
                        (detalhe != null ? " - " + detalhe : "") +
                        (ex != null ? "\r\n" + ex : "") + "\r\n";
                    File.AppendAllText(arquivo, linha);
                    // Rotacao simples: mantem os 10 arquivos de log mais recentes.
                    try
                    {
                        var antigos = new DirectoryInfo(PastaLogs)
                            .GetFiles("impulso-*.log")
                            .OrderByDescending(f => f.Name)
                            .Skip(10);
                        foreach (var f in antigos)
                        {
                            try { f.Delete(); } catch { }
                        }
                    }
                    catch { }
                }
            }
            catch { }
        }

        // Mensagem amigavel para o usuario (sem pilha de erro na tela).
        public static void AvisarErroAmigavel(string contexto, Exception ex)
        {
            Registrar(contexto, ex);
            if (mostrandoAviso) return;
            mostrandoAviso = true;
            try
            {
                MessageBox.Show(
                    "Algo deu errado no Impulso, mas nada foi aplicado pela metade sem registro.\n\n" +
                    "O detalhe técnico ficou salvo em %AppData%\\Impulso\\logs para diagnóstico. " +
                    "Você pode continuar usando o app; se o problema repetir, feche e abra de novo.",
                    "Impulso " + ImpulsoInfo.VersaoCompleta,
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch { }
            finally { mostrandoAviso = false; }
        }
    }
}
