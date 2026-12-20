using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace Impulso
{
    // ================= v12 (etapa 2): relatório "PC do cliente" em PDF =================
    // PDF REAL gerado pelo próprio app, sem biblioteca nova: escritor PDF mínimo
    // (PDF 1.4, A4, fontes padrão Helvetica/Helvetica-Bold com WinAnsiEncoding,
    // conteúdo sem compressão). Acentos PT-BR (á, ç, ã, õ...) são codificados em
    // WinAnsi e escapados em octal na string literal; parênteses e barra também
    // são escapados. Símbolos fora do WinAnsi (✔, ▶, →...) viram equivalentes
    // legíveis (OK, >, ->) em vez de quadradinho. Este arquivo não depende de
    // WinForms: recebe os dados prontos e devolve os bytes do PDF.

    class RelatorioPdfItem
    {
        public string Titulo = "";
        public string Resultado = "";
        public string Dica = "";
        public bool? Ok = null; // true = ok, false = melhorar, null = informativo
    }

    class RelatorioPdfDados
    {
        public string Cliente = "";
        public string DataTexto = "";       // ex.: 20/12/2026 às 15:30
        public string Versao = "";          // ex.: v11.4.1
        public List<(string rotulo, string valor)> Hardware =
            new List<(string, string)>();
        public int Nota = 0;
        public string NotaTitulo = "";      // ex.: Nota do check-up completo
        public string NotaResumo = "";
        public List<RelatorioPdfItem> Itens = new List<RelatorioPdfItem>();
        public List<string> Alertas = new List<string>();
        // (quando, titulo, detalhe) mais recente primeiro
        public List<(string quando, string titulo, string detalhe)> Historico =
            new List<(string, string, string)>();
    }

    static class GeradorPdfRelatorio
    {
        // ---------- geometria / cores ----------
        const double PaginaLargura = 595.28;  // A4 em pontos
        const double PaginaAltura = 841.89;
        const double Margem = 48;
        const double LarguraUtil = PaginaLargura - Margem * 2;
        const double LimiteInferior = PaginaAltura - 58; // espaço do rodapé

        struct Cor
        {
            public double R, G, B;
            public Cor(int r, int g, int b) { R = r / 255.0; G = g / 255.0; B = b / 255.0; }
        }
        static readonly Cor FundoEscuro = new Cor(7, 9, 17);       // quase-preto azulado do app
        static readonly Cor Accent = new Cor(0, 224, 184);
        static readonly Cor AccentEscuro = new Cor(0, 138, 116);   // legível no papel
        static readonly Cor Roxo = new Cor(124, 92, 255);
        static readonly Cor Amarelo = new Cor(255, 190, 60);
        static readonly Cor Branco = new Cor(255, 255, 255);
        static readonly Cor CorTexto = new Cor(28, 32, 48);
        static readonly Cor Suave = new Cor(92, 100, 124);
        static readonly Cor SuaveClaro = new Cor(175, 183, 215);
        static readonly Cor FundoLinha = new Cor(238, 241, 248);
        static readonly Cor FundoAlerta = new Cor(255, 246, 224);
        static readonly Cor BordaAlerta = new Cor(232, 176, 60);
        static readonly Cor TextoAlerta = new Cor(122, 84, 0);
        static readonly Cor Verde = new Cor(18, 150, 92);
        static readonly Cor FundoOk = new Cor(230, 248, 238);
        static readonly Cor Vermelho = new Cor(205, 52, 82);

        static string Num(double v) => v.ToString("0.##", CultureInfo.InvariantCulture);
        static double Y(double yTopo) => PaginaAltura - yTopo; // topo -> coordenada PDF

        // ---------- WinAnsi + escape de string literal ----------
        // Devolve o conteúdo (sem os parênteses) já escapado, só ASCII.
        internal static string EscaparTextoPdf(string texto)
        {
            var sb = new StringBuilder();
            foreach (char ch in texto ?? "")
            {
                string substituto = SubstituirSimbolo(ch);
                if (substituto != null)
                {
                    foreach (char s in substituto) AnexarByte(sb, (byte)s);
                    continue;
                }
                int codigo = CodigoWinAnsi(ch);
                AnexarByte(sb, (byte)codigo);
            }
            return sb.ToString();
        }

        static void AnexarByte(StringBuilder sb, byte b)
        {
            if (b == (byte)'(') sb.Append("\\(");
            else if (b == (byte)')') sb.Append("\\)");
            else if (b == (byte)'\\') sb.Append("\\\\");
            else if (b < 32 || b >= 127)
                sb.Append('\\').Append(Convert.ToString(b, 8).PadLeft(3, '0'));
            else sb.Append((char)b);
        }

        // Símbolos comuns do app sem equivalente no WinAnsi.
        static string SubstituirSimbolo(char ch)
        {
            switch (ch)
            {
                case '✔': case '✓': return "OK";
                case '▶': return ">";
                case '■': return "-";
                case '○': return "o";
                case '⚠': return "!";
                case '→': return "->";
                case '←': return "<-";
                case '≤': return "<=";
                case '≥': return ">=";
                case '−': return "-";       // menos tipográfico
                case '\u00A0': return " ";       // espaço não separável
                case '\t': return "    ";
                case '\r': case '\n': return " ";
                default: return null;
            }
        }

        static int CodigoWinAnsi(char ch)
        {
            if (ch >= 32 && ch <= 126) return ch;          // ASCII imprimível
            if (ch >= 0xA0 && ch <= 0xFF) return ch;       // Latin-1 = WinAnsi nesta faixa
            switch (ch)                                     // pontuação WinAnsi 0x80-0x9F
            {
                case '€': return 0x80;
                case '‚': return 0x82;
                case 'ƒ': return 0x83;
                case '„': return 0x84;
                case '…': return 0x85;
                case '†': return 0x86;
                case '‡': return 0x87;
                case 'ˆ': return 0x88;
                case '‰': return 0x89;
                case 'Š': return 0x8A;
                case '‹': return 0x8B;
                case 'Œ': return 0x8C;
                case 'Ž': return 0x8E;
                case '‘': return 0x91;
                case '’': return 0x92;
                case '“': return 0x93;
                case '”': return 0x94;
                case '•': return 0x95;
                case '–': return 0x96;
                case '—': return 0x97;
                case '˜': return 0x98;
                case '™': return 0x99;
                case 'š': return 0x9A;
                case '›': return 0x9B;
                case 'œ': return 0x9C;
                case 'ž': return 0x9E;
                case 'Ÿ': return 0x9F;
                case '●': return 0x95; // vira bullet
                default: return '?';
            }
        }

        // ---------- largura aproximada da Helvetica (para quebrar linhas) ----------
        // Fatores em "em" por classe de caractere, com folga de segurança:
        // melhor quebrar um pouco antes do que vazar da margem.
        internal static double LarguraTexto(string texto, double tamanho, bool negrito)
        {
            double soma = 0;
            foreach (char ch in texto ?? "")
            {
                string sub = SubstituirSimbolo(ch);
                if (sub != null)
                {
                    soma += LarguraTexto(sub, 1, false);
                    continue;
                }
                double f;
                if (ch == ' ') f = 0.28;
                else if ("ilj.,:;|'!".IndexOf(ch) >= 0) f = 0.30;
                else if ("tfI()[]/\\-".IndexOf(ch) >= 0) f = 0.36;
                else if ("mwMW".IndexOf(ch) >= 0) f = 0.90;
                else if (ch == '%') f = 0.90;
                else if (ch == '@') f = 0.92;
                else if (ch == '•') f = 0.50;
                else if (ch == '—') f = 1.00;
                else if (ch == '–') f = 0.55;
                else if (char.IsDigit(ch)) f = 0.56;
                else if (char.IsUpper(ch)) f = 0.70;
                else f = 0.53;
                soma += f;
            }
            return soma * tamanho * (negrito ? 1.05 : 1.0) * 1.02;
        }

        internal static List<string> QuebrarLinhas(string texto, double larguraMax,
                                                   double tamanho, bool negrito)
        {
            var linhas = new List<string>();
            string limpo = (texto ?? "").Replace("\r", " ").Replace("\n", " ").Trim();
            if (limpo == "") { linhas.Add(""); return linhas; }
            var atual = new StringBuilder();
            foreach (string palavraBruta in limpo.Split(new[] { ' ' },
                                                        StringSplitOptions.RemoveEmptyEntries))
            {
                string palavra = palavraBruta;
                // Palavra maior que a linha inteira: corta no limite.
                while (LarguraTexto(palavra, tamanho, negrito) > larguraMax && palavra.Length > 1)
                {
                    int corte = palavra.Length - 1;
                    while (corte > 1 &&
                           LarguraTexto(palavra.Substring(0, corte), tamanho, negrito) > larguraMax)
                        corte--;
                    if (atual.Length > 0) { linhas.Add(atual.ToString()); atual.Clear(); }
                    linhas.Add(palavra.Substring(0, corte));
                    palavra = palavra.Substring(corte);
                }
                string candidata = atual.Length == 0 ? palavra : atual + " " + palavra;
                if (LarguraTexto(candidata, tamanho, negrito) <= larguraMax)
                {
                    atual.Clear(); atual.Append(candidata);
                }
                else
                {
                    if (atual.Length > 0) linhas.Add(atual.ToString());
                    atual.Clear(); atual.Append(palavra);
                }
            }
            if (atual.Length > 0) linhas.Add(atual.ToString());
            if (linhas.Count == 0) linhas.Add("");
            return linhas;
        }

        // ---------- construtor de páginas ----------
        class Construtor
        {
            public readonly List<StringBuilder> Paginas = new List<StringBuilder>();
            readonly RelatorioPdfDados dados;
            StringBuilder pagina = new StringBuilder();
            double cursor; // distância do topo da página

            public Construtor(RelatorioPdfDados dados) { this.dados = dados; }

            StringBuilder P => pagina;

            void CorPreenchimento(Cor c) =>
                P.Append(Num(c.R)).Append(' ').Append(Num(c.G)).Append(' ')
                 .Append(Num(c.B)).Append(" rg\n");
            void CorTraco(Cor c) =>
                P.Append(Num(c.R)).Append(' ').Append(Num(c.G)).Append(' ')
                 .Append(Num(c.B)).Append(" RG\n");

            void Retangulo(double x, double yTopo, double w, double h, Cor cor,
                           double raio = 0)
            {
                CorPreenchimento(cor);
                if (raio <= 0)
                {
                    P.Append(Num(x)).Append(' ').Append(Num(Y(yTopo + h))).Append(' ')
                     .Append(Num(w)).Append(' ').Append(Num(h)).Append(" re f\n");
                    return;
                }
                CaminhoArredondado(x, yTopo, w, h, raio);
                P.Append("f\n");
            }

            void RetanguloContorno(double x, double yTopo, double w, double h,
                                   Cor cor, double raio, double larguraTraco)
            {
                CorTraco(cor);
                P.Append(Num(larguraTraco)).Append(" w\n");
                if (raio <= 0)
                    P.Append(Num(x)).Append(' ').Append(Num(Y(yTopo + h))).Append(' ')
                     .Append(Num(w)).Append(' ').Append(Num(h)).Append(" re S\n");
                else
                {
                    CaminhoArredondado(x, yTopo, w, h, raio);
                    P.Append("S\n");
                }
            }

            void CaminhoArredondado(double x, double yTopo, double w, double h, double r)
            {
                double yBase = Y(yTopo + h);       // base em coordenada PDF
                double yTopoPdf = Y(yTopo);        // topo em coordenada PDF
                double k = r * 0.5523;
                P.Append(Num(x + r)).Append(' ').Append(Num(yBase)).Append(" m\n");
                P.Append(Num(x + w - r)).Append(' ').Append(Num(yBase)).Append(" l\n");
                Curva(x + w - r + k, yBase, x + w, yBase + r - k, x + w, yBase + r);
                P.Append(Num(x + w)).Append(' ').Append(Num(yTopoPdf - r)).Append(" l\n");
                Curva(x + w, yTopoPdf - r + k, x + w - r + k, yTopoPdf, x + w - r, yTopoPdf);
                P.Append(Num(x + r)).Append(' ').Append(Num(yTopoPdf)).Append(" l\n");
                Curva(x + r - k, yTopoPdf, x, yTopoPdf - r + k, x, yTopoPdf - r);
                P.Append(Num(x)).Append(' ').Append(Num(yBase + r)).Append(" l\n");
                Curva(x, yBase + r - k, x + r - k, yBase, x + r, yBase);
                P.Append("h\n");
            }

            void Curva(double x1, double y1, double x2, double y2, double x3, double y3) =>
                P.Append(Num(x1)).Append(' ').Append(Num(y1)).Append(' ')
                 .Append(Num(x2)).Append(' ').Append(Num(y2)).Append(' ')
                 .Append(Num(x3)).Append(' ').Append(Num(y3)).Append(" c\n");

            void Linha(double x1, double yTopo1, double x2, double yTopo2,
                       Cor cor, double larguraTraco)
            {
                CorTraco(cor);
                P.Append(Num(larguraTraco)).Append(" w\n");
                P.Append(Num(x1)).Append(' ').Append(Num(Y(yTopo1))).Append(" m ")
                 .Append(Num(x2)).Append(' ').Append(Num(Y(yTopo2))).Append(" l S\n");
            }

            void Circulo(double cx, double cyTopo, double r, Cor preenchimento,
                         Cor traco, double larguraTraco)
            {
                double cy = Y(cyTopo);
                double k = r * 0.5523;
                CorPreenchimento(preenchimento);
                CorTraco(traco);
                P.Append(Num(larguraTraco)).Append(" w\n");
                P.Append(Num(cx + r)).Append(' ').Append(Num(cy)).Append(" m\n");
                Curva(cx + r, cy + k, cx + k, cy + r, cx, cy + r);
                Curva(cx - k, cy + r, cx - r, cy + k, cx - r, cy);
                Curva(cx - r, cy - k, cx - k, cy - r, cx, cy - r);
                Curva(cx + k, cy - r, cx + r, cy - k, cx + r, cy);
                P.Append("h B\n"); // preenche e contorna
            }

            void Poligono((double x, double yTopo)[] pontos, Cor cor)
            {
                CorPreenchimento(cor);
                for (int i = 0; i < pontos.Length; i++)
                    P.Append(Num(pontos[i].x)).Append(' ').Append(Num(Y(pontos[i].yTopo)))
                     .Append(i == 0 ? " m\n" : " l\n");
                P.Append("h f\n");
            }

            // yTopo = topo do texto; a linha de base fica ~0,85 do tamanho abaixo.
            void Texto(double x, double yTopo, string texto, double tamanho,
                       bool negrito, Cor cor)
            {
                CorPreenchimento(cor);
                P.Append("BT /").Append(negrito ? "F2" : "F1").Append(' ')
                 .Append(Num(tamanho)).Append(" Tf ")
                 .Append(Num(x)).Append(' ').Append(Num(Y(yTopo + tamanho * 0.85)))
                 .Append(" Td (").Append(EscaparTextoPdf(texto)).Append(") Tj ET\n");
            }

            void TextoDireita(double xDireita, double yTopo, string texto,
                              double tamanho, bool negrito, Cor cor) =>
                Texto(xDireita - LarguraTexto(texto, tamanho, negrito), yTopo,
                      texto, tamanho, negrito, cor);

            void TextoCentro(double cx, double yTopo, string texto,
                             double tamanho, bool negrito, Cor cor) =>
                Texto(cx - LarguraTexto(texto, tamanho, negrito) / 2, yTopo,
                      texto, tamanho, negrito, cor);

            // Parágrafo com quebra; avança o cursor. Quebra de página linha a linha.
            void Paragrafo(string texto, double x, double largura, double tamanho,
                           bool negrito, Cor cor, double alturaLinha)
            {
                foreach (string linha in QuebrarLinhas(texto, largura, tamanho, negrito))
                {
                    GarantirEspaco(alturaLinha);
                    if (linha != "") Texto(x, cursor, linha, tamanho, negrito, cor);
                    cursor += alturaLinha;
                }
            }

            void GarantirEspaco(double altura)
            {
                if (cursor + altura > LimiteInferior) NovaPagina();
            }

            void NovaPagina()
            {
                Paginas.Add(pagina);
                pagina = new StringBuilder();
                // Mini-cabeçalho nas páginas seguintes.
                Retangulo(0, 0, PaginaLargura, 38, FundoEscuro);
                Retangulo(0, 38, PaginaLargura / 2, 2.5, Accent);
                Retangulo(PaginaLargura / 2, 38, PaginaLargura / 2, 2.5, Roxo);
                Texto(Margem, 11, "IMPULSO", 13, true, Branco);
                Texto(Margem + 86, 13.5, "Relatório do PC do cliente", 10, false, Accent);
                if (dados.Cliente != "")
                    TextoDireita(PaginaLargura - Margem, 13.5, dados.Cliente,
                                 10, false, SuaveClaro);
                cursor = 58;
            }

            void TituloSecao(string titulo)
            {
                GarantirEspaco(48);
                cursor += 10;
                Retangulo(Margem, cursor + 1, 4, 17, Accent);
                Texto(Margem + 12, cursor, titulo, 14.5, true, CorTexto);
                cursor += 24;
                Linha(Margem, cursor, PaginaLargura - Margem, cursor, FundoLinha, 1.2);
                cursor += 10;
            }

            public void Montar()
            {
                pagina = new StringBuilder();
                CabecalhoPrincipal();
                BlocoCliente();
                SecaoHardware();
                SecaoSaude();
                SecaoAlertas();
                SecaoHistorico();
                Observacoes();
                Paginas.Add(pagina);
                Rodapes();
            }

            void CabecalhoPrincipal()
            {
                Retangulo(0, 0, PaginaLargura, 98, FundoEscuro);
                Retangulo(0, 98, PaginaLargura / 2, 3, Accent);
                Retangulo(PaginaLargura / 2, 98, PaginaLargura / 2, 3, Roxo);
                // Raio do Impulso (polígono simples, amarelo neon).
                Poligono(new[]
                {
                    (Margem + 16, 16.0), (Margem + 2, 54.0), (Margem + 13, 54.0),
                    (Margem + 8, 82.0), (Margem + 30, 44.0), (Margem + 18, 44.0)
                }, Amarelo);
                Texto(Margem + 44, 20, "IMPULSO", 27, true, Branco);
                Texto(Margem + 46, 56, "Relatório do PC do cliente", 13.5, false, Accent);
                TextoDireita(PaginaLargura - Margem, 24, dados.DataTexto, 11, false, Branco);
                TextoDireita(PaginaLargura - Margem, 44,
                             "Impulso " + dados.Versao, 10, false, SuaveClaro);
                cursor = 122;
            }

            void BlocoCliente()
            {
                string nome = dados.Cliente != "" ? dados.Cliente : "(nome não informado)";
                Texto(Margem, cursor, "Cliente:", 11, true, AccentEscuro);
                // Nome pode ser comprido: quebra em até 2 linhas ao lado do rótulo.
                var linhasNome = QuebrarLinhas(nome, LarguraUtil - 72, 16, true);
                for (int i = 0; i < Math.Min(2, linhasNome.Count); i++)
                    Texto(Margem + 66, cursor - 4 + i * 20, linhasNome[i], 16, true, CorTexto);
                cursor += Math.Max(24, Math.Min(2, linhasNome.Count) * 20 + 2);
                Paragrafo("Gerado em " + dados.DataTexto + " pelo Impulso " + dados.Versao +
                          ". Este relatório traz apenas o nome informado acima e dados " +
                          "técnicos deste computador — nenhum outro dado pessoal.",
                          Margem, LarguraUtil, 9.5, false, Suave, 13.5);
                cursor += 4;
            }

            void SecaoHardware()
            {
                TituloSecao("Hardware resumido");
                if (dados.Hardware.Count == 0)
                {
                    Paragrafo("Não foi possível ler o hardware desta máquina.",
                              Margem, LarguraUtil, 10.5, false, Suave, 15);
                    return;
                }
                bool alternar = false;
                foreach (var (rotulo, valor) in dados.Hardware)
                {
                    var linhasValor = QuebrarLinhas(valor, 318, 10.5, false);
                    var linhasRotulo = QuebrarLinhas(rotulo, 140, 10, true);
                    double altura = Math.Max(linhasValor.Count * 14,
                                             linhasRotulo.Count * 13.5) + 9;
                    GarantirEspaco(altura);
                    if (alternar)
                        Retangulo(Margem, cursor - 2, LarguraUtil, altura, FundoLinha, 6);
                    double yRotulo = cursor + 2;
                    foreach (string l in linhasRotulo)
                    {
                        Texto(Margem + 10, yRotulo, l, 10, true, AccentEscuro);
                        yRotulo += 13.5;
                    }
                    double yValor = cursor + 2;
                    foreach (string l in linhasValor)
                    {
                        Texto(Margem + 162, yValor, l, 10.5, false, CorTexto);
                        yValor += 14;
                    }
                    cursor += altura + 2;
                    alternar = !alternar;
                }
            }

            void SecaoSaude()
            {
                TituloSecao("Saúde do PC");
                GarantirEspaco(96);
                double cy = cursor + 42;
                Circulo(Margem + 44, cy, 40, FundoOk, Accent, 3);
                TextoCentro(Margem + 44, cy - 22, dados.Nota.ToString(), 25, true, CorTexto);
                TextoCentro(Margem + 44, cy + 8, "de 100", 9.5, false, Suave);
                double xTexto = Margem + 102;
                double yTexto = cursor + 4;
                foreach (string l in QuebrarLinhas(dados.NotaTitulo,
                                                    LarguraUtil - 102, 13, true))
                {
                    Texto(xTexto, yTexto, l, 13, true, CorTexto);
                    yTexto += 17;
                }
                foreach (string l in QuebrarLinhas(dados.NotaResumo,
                                                    LarguraUtil - 102, 10.5, false))
                {
                    Texto(xTexto, yTexto + 2, l, 10.5, false, Suave);
                    yTexto += 15;
                }
                cursor += 94;

                foreach (var item in dados.Itens)
                {
                    GarantirEspaco(42);
                    string selo = item.Ok == true ? "OK" : item.Ok == false ? "!" : "i";
                    Cor corSelo = item.Ok == true ? Verde
                                  : item.Ok == false ? BordaAlerta : Suave;
                    Retangulo(Margem, cursor + 1, 34, 17, corSelo, 8);
                    TextoCentro(Margem + 17, cursor + 3.5, selo, 9.5, true,
                                item.Ok == false ? TextoAlerta : Branco);
                    double xItem = Margem + 46;
                    double larguraItem = LarguraUtil - 46;
                    foreach (string l in QuebrarLinhas(item.Titulo, larguraItem, 11, true))
                    {
                        GarantirEspaco(15);
                        Texto(xItem, cursor, l, 11, true, CorTexto);
                        cursor += 15;
                    }
                    if (item.Resultado != "")
                    {
                        double antes = cursor;
                        Paragrafo(item.Resultado, xItem, larguraItem, 10.5, false,
                                  item.Ok == false ? TextoAlerta : CorTexto, 14);
                        if (cursor == antes) cursor += 14;
                    }
                    if (item.Ok == false && item.Dica != "")
                        Paragrafo("Dica: " + item.Dica, xItem, larguraItem,
                                  9.5, false, Suave, 13);
                    cursor += 7;
                }
            }

            void SecaoAlertas()
            {
                TituloSecao("Alertas");
                if (dados.Alertas.Count == 0)
                {
                    GarantirEspaco(40);
                    Retangulo(Margem, cursor, LarguraUtil, 34, FundoOk, 8);
                    RetanguloContorno(Margem, cursor, LarguraUtil, 34, Verde, 8, 1);
                    Texto(Margem + 14, cursor + 9,
                          "Nenhum alerta: RAM, disco e canais de memória sem nada chamando atenção.",
                          10.5, false, CorTexto);
                    cursor += 44;
                    return;
                }
                foreach (string alerta in dados.Alertas)
                {
                    var linhas = QuebrarLinhas(alerta, LarguraUtil - 44, 10.5, false);
                    double altura = linhas.Count * 14.5 + 16;
                    GarantirEspaco(altura + 8);
                    Retangulo(Margem, cursor, LarguraUtil, altura, FundoAlerta, 8);
                    RetanguloContorno(Margem, cursor, LarguraUtil, altura, BordaAlerta, 8, 1);
                    Texto(Margem + 14, cursor + 8, "!", 13, true, TextoAlerta);
                    double y = cursor + 8;
                    foreach (string l in linhas)
                    {
                        Texto(Margem + 32, y, l, 10.5, false, TextoAlerta);
                        y += 14.5;
                    }
                    cursor += altura + 8;
                }
            }

            void SecaoHistorico()
            {
                TituloSecao("O que foi feito neste PC");
                if (dados.Historico.Count == 0)
                {
                    Paragrafo("Nenhuma ação do Impulso registrada ainda neste computador.",
                              Margem, LarguraUtil, 10.5, false, Suave, 15);
                    return;
                }
                Paragrafo("Ações mais recentes registradas pelo Impulso (histórico local do app):",
                          Margem, LarguraUtil, 9.5, false, Suave, 13.5);
                cursor += 4;
                foreach (var (quando, titulo, detalhe) in dados.Historico)
                {
                    GarantirEspaco(38);
                    Texto(Margem, cursor, quando, 9, true, AccentEscuro);
                    double xItem = Margem + 108;
                    double larguraItem = LarguraUtil - 108;
                    foreach (string l in QuebrarLinhas(titulo, larguraItem, 10.5, true))
                    {
                        GarantirEspaco(14);
                        Texto(xItem, cursor, l, 10.5, true, CorTexto);
                        cursor += 14;
                    }
                    if (detalhe != "")
                        Paragrafo(detalhe, xItem, larguraItem, 9.5, false, Suave, 13);
                    cursor += 6;
                }
            }

            void Observacoes()
            {
                cursor += 8;
                GarantirEspaco(52);
                Linha(Margem, cursor, PaginaLargura - Margem, cursor, FundoLinha, 1.2);
                cursor += 8;
                Paragrafo("Observações: XMP/DOCP/EXPO é um ajuste na BIOS da placa-mãe (o Impulso " +
                          "detecta, mas não altera a BIOS). Este relatório é um diagnóstico feito " +
                          "pelo software e não substitui a avaliação de bancada em caso de defeito físico.",
                          Margem, LarguraUtil, 9, false, Suave, 12.5);
            }

            // Rodapé em todas as páginas (só agora o total é conhecido).
            void Rodapes()
            {
                for (int i = 0; i < Paginas.Count; i++)
                {
                    var atual = pagina;
                    pagina = Paginas[i];
                    Linha(Margem, PaginaAltura - 46, PaginaLargura - Margem,
                          PaginaAltura - 46, FundoLinha, 1.2);
                    Texto(Margem, PaginaAltura - 38,
                          "Impulso — otimizador de Windows gratuito e de código aberto",
                          8.5, false, Suave);
                    TextoDireita(PaginaLargura - Margem, PaginaAltura - 38,
                                 "Página " + (i + 1) + " de " + Paginas.Count,
                                 8.5, false, Suave);
                    pagina = atual;
                }
            }
        }

        // ---------- montagem do arquivo PDF (xref com offsets exatos) ----------
        public static byte[] Gerar(RelatorioPdfDados dados)
        {
            if (dados == null) dados = new RelatorioPdfDados();
            var construtor = new Construtor(dados);
            construtor.Montar();
            var paginas = construtor.Paginas;

            // Objetos: 1 catálogo, 2 páginas, 3 fonte normal, 4 fonte negrito,
            // 5 informações, depois página+conteúdo para cada página.
            var objetos = new List<byte[]>();
            objetos.Add(Ascii("<< /Type /Catalog /Pages 2 0 R >>"));
            var filhos = new StringBuilder();
            for (int i = 0; i < paginas.Count; i++)
                filhos.Append(6 + i * 2).Append(" 0 R ");
            objetos.Add(Ascii("<< /Type /Pages /Kids [" + filhos + "] /Count " +
                              paginas.Count + " >>"));
            objetos.Add(Ascii("<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica " +
                              "/Encoding /WinAnsiEncoding >>"));
            objetos.Add(Ascii("<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica-Bold " +
                              "/Encoding /WinAnsiEncoding >>"));
            string titulo = "Impulso - Relatório do PC do cliente" +
                            (dados.Cliente != "" ? " (" + dados.Cliente + ")" : "");
            objetos.Add(Ascii("<< /Title (" + EscaparTextoPdf(titulo) + ") " +
                              "/Author (Impulso " + EscaparTextoPdf(dados.Versao) + ") " +
                              "/Creator (Impulso) >>"));
            for (int i = 0; i < paginas.Count; i++)
            {
                int objConteudo = 7 + i * 2;
                objetos.Add(Ascii(
                    "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 " +
                    Num(PaginaLargura) + " " + Num(PaginaAltura) + "] " +
                    "/Resources << /Font << /F1 3 0 R /F2 4 0 R >> >> " +
                    "/Contents " + objConteudo + " 0 R >>"));
                byte[] fluxo = Ascii(paginas[i].ToString());
                using (var ms = new MemoryStream())
                {
                    byte[] cab = Ascii("<< /Length " + fluxo.Length + " >>\nstream\n");
                    ms.Write(cab, 0, cab.Length);
                    ms.Write(fluxo, 0, fluxo.Length);
                    byte[] fim = Ascii("endstream");
                    ms.Write(fim, 0, fim.Length);
                    objetos.Add(ms.ToArray());
                }
            }

            using (var saida = new MemoryStream())
            {
                void Escrever(byte[] bytes) => saida.Write(bytes, 0, bytes.Length);
                Escrever(Ascii("%PDF-1.4\n%"));
                // Comentário binário: avisa leitores de que o arquivo tem bytes altos.
                Escrever(new byte[] { 0xE2, 0xE3, 0xCF, 0xD3, (byte)'\n' });

                var offsets = new List<long>();
                for (int i = 0; i < objetos.Count; i++)
                {
                    offsets.Add(saida.Position);
                    Escrever(Ascii((i + 1) + " 0 obj\n"));
                    Escrever(objetos[i]);
                    Escrever(Ascii("\nendobj\n"));
                }

                long inicioXref = saida.Position;
                var xref = new StringBuilder();
                xref.Append("xref\n0 ").Append(objetos.Count + 1).Append('\n');
                xref.Append("0000000000 65535 f \n");
                foreach (long offset in offsets)
                    xref.Append(offset.ToString("D10", CultureInfo.InvariantCulture))
                        .Append(" 00000 n \n");
                xref.Append("trailer\n<< /Size ").Append(objetos.Count + 1)
                    .Append(" /Root 1 0 R /Info 5 0 R >>\nstartxref\n")
                    .Append(inicioXref).Append("\n%%EOF\n");
                Escrever(Ascii(xref.ToString()));
                return saida.ToArray();
            }
        }

        static byte[] Ascii(string texto) => Encoding.ASCII.GetBytes(texto);
    }
}
