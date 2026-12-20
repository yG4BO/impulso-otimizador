using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;

namespace Impulso
{
    // ================= v12: teste automático do catálogo =================
    // Modo --selftest: sem interface, sem aplicar nada, sem ler/gravar
    // registro. Valida o catálogo de ajustes, a lista de apps removíveis,
    // os ícones embutidos e a consistência da versão. Imprime o relatório
    // no console e devolve 0 (tudo certo) ou 1 (alguma falha).
    //
    // Uso:  Impulso.exe --selftest
    //       Impulso.exe --selftest=relatorio.txt   (também grava em arquivo)
    //
    // No GitHub Actions a release roda isso no runner Windows e para se
    // der erro. Observação: o manifesto do exe pede administrador (o app
    // precisa disso para os ajustes), então num PC comum o Windows mostra
    // o UAC mesmo no selftest; o teste em si não faz nada privilegiado.
    static class SelfTest
    {
        [DllImport("kernel32.dll")]
        static extern bool AttachConsole(int dwProcessId);
        [DllImport("kernel32.dll")]
        static extern bool AllocConsole();
        const int ATTACH_PARENT_PROCESS = -1;

        public static bool Pedido(string[] args) =>
            args.Any(a => a.Equals("--selftest", StringComparison.OrdinalIgnoreCase) ||
                          a.StartsWith("--selftest=", StringComparison.OrdinalIgnoreCase));

        public static int Executar(string[] args)
        {
            var relatorio = new StringBuilder();
            int falhas = 0, avisos = 0;
            void Ok(string msg) => relatorio.AppendLine("[ OK ] " + msg);
            void Falha(string msg) { falhas++; relatorio.AppendLine("[FALHA] " + msg); }
            void Aviso(string msg) { avisos++; relatorio.AppendLine("[aviso] " + msg); }

            relatorio.AppendLine("Impulso " + ImpulsoInfo.VersaoCompleta + " — selftest do catálogo");
            relatorio.AppendLine(new string('-', 60));

            try
            {
                // Mesma montagem do catálogo que a janela faz ao abrir.
                if (!Catalogo.Todos.Any(a => a.Nome == "Desligar compressão de memória"))
                    Catalogo.Todos.AddRange(CatalogoExtra.Itens());
                Enriquecimento.Preparar();
                CatalogoExtra.AplicarEnriquecimento(Catalogo.Todos);
                var todos = Catalogo.Todos;

                // ---------- ajustes: estrutura ----------
                if (todos.Count == 0) Falha("Catálogo de ajustes vazio.");
                else Ok(todos.Count + " ajustes no catálogo (" +
                        string.Join(", ", todos.GroupBy(a => a.Categoria)
                            .OrderBy(g => g.Key)
                            .Select(g => g.Key + ": " + g.Count())) + ").");

                var duplicados = todos.GroupBy(a => a.Nome.Trim(), StringComparer.OrdinalIgnoreCase)
                                      .Where(g => g.Count() > 1).Select(g => g.Key).ToList();
                if (duplicados.Count > 0)
                    Falha("Nomes de ajuste duplicados: " + string.Join("; ", duplicados));
                else Ok("Nomes dos ajustes são únicos.");

                string[] categoriasValidas = { "Debloat", "Windows", "Mouse", "Teclado" };
                string[] selosValidos = { "RECOMENDADO", "OPCIONAL", "AVANÇADO", "NÃO RECOMENDO" };
                foreach (var a in todos)
                {
                    string id = string.IsNullOrWhiteSpace(a.Nome) ? "(sem nome)" : "'" + a.Nome + "'";
                    if (string.IsNullOrWhiteSpace(a.Nome)) Falha("Ajuste sem nome.");
                    if (!categoriasValidas.Contains(a.Categoria))
                        Falha(id + ": categoria inválida '" + a.Categoria + "'.");
                    if (string.IsNullOrWhiteSpace(a.Desc)) Falha(id + ": sem descrição.");
                    if (string.IsNullOrWhiteSpace(a.Grupo)) Falha(id + ": sem grupo.");
                    if (string.IsNullOrWhiteSpace(a.Motivo)) Falha(id + ": sem motivo/recomendação.");
                    if (string.IsNullOrWhiteSpace(a.Icone)) Falha(id + ": sem ícone.");
                    if (!selosValidos.Contains(a.Selo))
                        Falha(id + ": selo inválido '" + a.Selo + "'.");

                    // ---------- chave / valor / tipo ----------
                    if (a.Chave != null)
                    {
                        if (!Regex.IsMatch(a.Chave, @"^HK(LM|CU|CR|U|CC)\\.+"))
                            Falha(id + ": chave de registro inválida '" + a.Chave + "'.");
                        // ValorNome "" é válido: é o valor padrão da chave
                        // (ex.: menu de contexto clássico). Nulo é que não pode.
                        if (a.ValorNome == null)
                            Falha(id + ": chave sem nome de valor.");
                        if (a.Tipo != "DWord" && a.Tipo != "String")
                            Falha(id + ": tipo '" + a.Tipo + "' não suportado (só DWord/String).");
                        if (a.Ligado == null)
                            Falha(id + ": valor 'ligado' nulo com chave de registro.");
                        else if (!TipoConfere(a.Tipo, a.Ligado))
                            Falha(id + ": valor ligado (" + a.Ligado.GetType().Name +
                                  ") não confere com o tipo " + a.Tipo + ".");
                        if (a.Desligado != null && !TipoConfere(a.Tipo, a.Desligado))
                            Falha(id + ": valor desligado (" + a.Desligado.GetType().Name +
                                  ") não confere com o tipo " + a.Tipo + ".");
                        if (a.Ligado != null && a.Desligado != null && a.Ligado.Equals(a.Desligado))
                            Falha(id + ": ligado e desligado são iguais (" + a.Ligado + ").");
                    }
                    else if (string.IsNullOrWhiteSpace(a.ComandoLigar) ||
                             string.IsNullOrWhiteSpace(a.ComandoDesligar))
                    {
                        Falha(id + ": sem chave de registro e sem comando ligar/desligar.");
                    }

                    // ---------- lista proibida ----------
                    string? proibido = MotivoProibido(a);
                    if (proibido != null) Falha(id + ": ITEM PROIBIDO — " + proibido);
                }
                if (falhas == 0)
                    Ok("Todos os ajustes têm grupo, descrição, motivo, selo válido e " +
                       "chave/valor/tipo coerentes.");
                Ok("Lista proibida conferida em todos os ajustes (Defender, UAC, HVCI, Lixeira).");

                // ---------- Remover apps: lista curada ----------
                var apps = V12_CatalogoApps.Itens;
                var padroesDup = apps.GroupBy(x => x.Padrao, StringComparer.OrdinalIgnoreCase)
                                     .Where(g => g.Count() > 1).Select(g => g.Key).ToList();
                if (padroesDup.Count > 0)
                    Falha("Remover apps: padrões duplicados: " + string.Join("; ", padroesDup));
                foreach (var x in apps)
                {
                    if (string.IsNullOrWhiteSpace(x.Padrao) || string.IsNullOrWhiteSpace(x.Nome) ||
                        string.IsNullOrWhiteSpace(x.Desc))
                        Falha("Remover apps: item incompleto '" + x.Padrao + "'.");
                    if (x.Selo < V12_CatalogoApps.Seguro || x.Selo > V12_CatalogoApps.Protegido)
                        Falha("Remover apps: selo inválido em '" + x.Padrao + "'.");
                }
                string[] criticos = {
                    "Microsoft.WindowsStore", "Microsoft.SecHealthUI",
                    "Microsoft.Windows.ShellExperienceHost",
                    "Microsoft.Windows.StartMenuExperienceHost",
                    "Microsoft.DesktopAppInstaller"
                };
                foreach (string c in criticos)
                {
                    var item = apps.FirstOrDefault(x =>
                        x.Padrao.Equals(c, StringComparison.OrdinalIgnoreCase));
                    if (item == null)
                        Falha("Remover apps: '" + c + "' sumiu da lista de protegidos.");
                    else if (item.Selo != V12_CatalogoApps.Protegido)
                        Falha("Remover apps: '" + c + "' não está como protegido.");
                    // e a classificação ao vivo também tem que proteger
                    if (V12_CatalogoApps.Classificar(c, c + "_1.0_x64__teste", false, false).Selo
                            != V12_CatalogoApps.Protegido)
                        Falha("Remover apps: Classificar não protegeu '" + c + "'.");
                }
                Ok("Remover apps: " + apps.Count + " itens curados (" +
                   apps.Count(x => x.Selo == V12_CatalogoApps.Seguro) + " seguros, " +
                   apps.Count(x => x.Selo == V12_CatalogoApps.Cuidado) + " cuidado, " +
                   apps.Count(x => x.Selo == V12_CatalogoApps.Protegido) + " protegidos).");

                // ---------- ícones dos 60 apps ----------
                // Os PNGs vão em base64 no código-fonte (IconesAppsDados.cs),
                // para o fonte ser 100% texto e publicar sem binários.
                var icones = IconesAppsDados.Base64PorSlug;
                var slugs = IconeApp.SlugPorId.Values.ToList();
                if (IconeApp.SlugPorId.Count != 60)
                    Falha("Instalar Apps: mapa de ícones tem " + IconeApp.SlugPorId.Count +
                          " apps, esperado 60.");
                if (slugs.Distinct(StringComparer.OrdinalIgnoreCase).Count() != slugs.Count)
                    Falha("Instalar Apps: slugs de ícone duplicados.");
                foreach (string slug in slugs)
                {
                    string base64;
                    if (!icones.TryGetValue(slug, out base64))
                    { Falha("Ícone ausente em base64: " + slug); continue; }
                    byte[] png;
                    try { png = Convert.FromBase64String(base64); }
                    catch (FormatException)
                    { Falha("Ícone em base64 inválido: " + slug); continue; }
                    if (png.Length < 100)
                    { Falha("Ícone vazio/curto demais: " + slug); continue; }
                    byte[] assinatura = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };
                    if (!png.Take(8).SequenceEqual(assinatura))
                        Falha("Ícone não é PNG válido: " + slug);
                }
                var sobrando = icones.Keys.Where(k => !slugs.Any(s =>
                    k.Equals(s, StringComparison.OrdinalIgnoreCase)))
                    .ToList();
                if (sobrando.Count > 0)
                    Aviso("Ícones em base64 sem app correspondente: " + string.Join(", ", sobrando));
                if (icones.Count == 60)
                    Ok("Ícones: 60 PNGs embutidos em base64, um para cada app do Instalar Apps.");
                else
                    Falha("Ícones: " + icones.Count + " ícones em base64 embutidos, esperado 60.");

                // ---------- versão consistente ----------
                var asm = typeof(SelfTest).Assembly;
                if (!Version.TryParse(ImpulsoInfo.Versao, out var vConstante))
                    Falha("Versão central inválida: '" + ImpulsoInfo.Versao + "'.");
                else
                {
                    var vAsm = asm.GetName().Version;
                    bool bate = vAsm != null &&
                        vAsm.Major == vConstante.Major && vAsm.Minor == vConstante.Minor &&
                        vAsm.Build == Math.Max(vConstante.Build, 0);
                    if (!bate)
                        Falha("Versão divergente: constante " + ImpulsoInfo.Versao +
                              " vs assembly " + vAsm + ".");
                    else
                        Ok("Versão consistente: constante " + ImpulsoInfo.Versao +
                           " = assembly " + vAsm + ".");
                    var info = asm.GetCustomAttribute<AssemblyInformationalVersionAttribute>()
                                  ?.InformationalVersion ?? "";
                    if (!info.StartsWith(ImpulsoInfo.Versao, StringComparison.Ordinal))
                        Falha("InformationalVersion '" + info + "' não começa com " +
                              ImpulsoInfo.Versao + ".");
                }
            }
            catch (Exception ex)
            {
                Falha("Exceção durante o selftest: " + ex.GetType().Name + ": " + ex.Message);
            }

            relatorio.AppendLine(new string('-', 60));
            relatorio.AppendLine(falhas == 0
                ? "RESULTADO: OK" + (avisos > 0 ? " (" + avisos + " aviso(s))" : "") +
                  " — catálogo aprovado."
                : "RESULTADO: FALHOU com " + falhas + " falha(s)" +
                  (avisos > 0 ? " e " + avisos + " aviso(s)" : "") + ".");
            string texto = relatorio.ToString();

            // Saída no console (o exe é WinExe: anexa no console de quem chamou)
            try
            {
                if (!AttachConsole(ATTACH_PARENT_PROCESS)) AllocConsole();
                using (var saida = new StreamWriter(Console.OpenStandardOutput()) { AutoFlush = true })
                    saida.Write(texto);
            }
            catch { try { Console.Write(texto); } catch { } }

            // --selftest=arquivo.txt também grava o relatório
            foreach (string a in args)
            {
                if (a.StartsWith("--selftest=", StringComparison.OrdinalIgnoreCase))
                {
                    try { File.WriteAllText(a.Substring("--selftest=".Length), texto); }
                    catch { return 1; }
                }
            }
            return falhas == 0 ? 0 : 1;
        }

        static bool TipoConfere(string tipo, object valor) =>
            tipo == "String" ? valor is string : valor is int;

        // Regras que o projeto nunca quebra. Só olha chave/valor/comandos
        // (descrição mencionar Defender/Lixeira é explicação, não ação).
        static string? MotivoProibido(Ajuste a)
        {
            string chave = (a.Chave ?? "").ToLowerInvariant();
            string valorNome = (a.ValorNome ?? "").ToLowerInvariant();
            string cmds = ((a.ComandoLigar ?? "") + "\n" + (a.ComandoDesligar ?? ""))
                          .ToLowerInvariant();
            string ligado = a.Ligado?.ToString() ?? "";

            // Defender desligado
            if (chave.Contains("windows defender") &&
                (valorNome == "disableantispyware" || valorNome == "disableantivirus" ||
                 valorNome.StartsWith("disablerealtime") || valorNome == "tamperprotection"))
                return "desativa o Microsoft Defender (" + a.Chave + "\\" + a.ValorNome + ").";
            if (chave.EndsWith("services\\windefend") && valorNome == "start" && ligado == "4")
                return "desativa o serviço do Defender (WinDefend Start=4).";
            if (Regex.IsMatch(cmds, @"set-mppreference[^\n]*-disable|disablerealtimemonitoring|disableantispyware|disableantivirus|windefend"))
                return "comando mexe no Microsoft Defender.";

            // UAC nunca notificar / desligado
            if (valorNome == "enablelua" && ligado == "0")
                return "desliga o UAC (EnableLUA=0).";
            if (valorNome == "consentpromptbehavioradmin" && ligado == "0")
                return "UAC em 'nunca notificar' (ConsentPromptBehaviorAdmin=0).";
            if (Regex.IsMatch(cmds, @"enablelua|consentpromptbehavioradmin"))
                return "comando mexe no UAC.";

            // HVCI / isolamento de núcleo desligado
            if ((valorNome == "hypervisorenforcedcodeintegrity" ||
                 valorNome == "enablevirtualizationbasedsecurity" ||
                 chave.Contains("hypervisorenforcedcodeintegrity")) && ligado == "0")
                return "desliga o HVCI/isolamento de núcleo.";
            if (Regex.IsMatch(cmds, @"hypervisorenforcedcodeintegrity|hypervisorlaunchtype\s+off|vsmlaunchtype\s+off"))
                return "comando desliga HVCI/hipervisor.";

            // Esvaziar a Lixeira
            if (Regex.IsMatch(cmds, @"clear-recyclebin|shemptyrecyclebin|recycle\.bin|emptyrecyclebin"))
                return "esvazia a Lixeira.";
            return null;
        }
    }
}
