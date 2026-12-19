# 🔒 Política de Segurança

O Impulso mexe em configurações do Windows. Por isso, segurança e
transparência são prioridades do projeto — não um detalhe. Esta página explica
como reportar problemas, como verificar se o arquivo baixado é o oficial e por
que o Windows mostra avisos ao abrir o app.

## Como reportar uma vulnerabilidade

Se você encontrou uma falha de segurança (por exemplo: um ajuste que enfraquece
uma proteção do Windows sem avisar, um comando executado de forma insegura ou
qualquer comportamento que possa prejudicar quem usa o app):

1. **Não publique os detalhes em uma issue pública** antes de o problema ser
   corrigido — isso expõe quem já usa o app.
2. Use o canal privado do GitHub: na página do repositório, vá em
   **Security → Report a vulnerability** (relato privado de vulnerabilidade),
   se estiver habilitado.
3. Se esse canal não estiver disponível, abra uma issue **sem detalhes técnicos**
   pedindo um canal privado de contato, apenas indicando que se trata de um
   assunto de segurança.
4. No relato, inclua: versão do app, versão do Windows, o que acontece, como
   reproduzir e qual o impacto esperado.

O mantenedor se compromete a responder assim que possível, corrigir o problema
e publicar uma nova versão com o devido crédito a quem reportou (se a pessoa
quiser ser citada). Como é um projeto gratuito e mantido por uma pessoa, não há
prazo garantido de resposta — mas relatos de segurança têm prioridade máxima.

> Bugs comuns (sem impacto de segurança) podem ser relatados normalmente em
> issues públicas. Veja o [CONTRIBUTING.md](CONTRIBUTING.md).

## Como verificar se o download é o oficial (SHA-256)

Cada Release publica, junto dos arquivos, um **`checksums.txt`** com os códigos
SHA-256 oficiais. Conferir leva menos de um minuto:

1. Baixe o `.exe` (ou o `.zip`) **somente** da página de Releases deste
   repositório.
2. Abra o **PowerShell** na pasta onde o arquivo foi baixado
   (Shift + botão direito na pasta → "Abrir janela do PowerShell aqui", ou abra
   o PowerShell e navegue com `cd`).
3. Execute:

   ```powershell
   Get-FileHash .\Impulso.exe -Algorithm SHA256
   ```

   Para o arquivo compactado:

   ```powershell
   Get-FileHash .\Impulso-v10.zip -Algorithm SHA256
   ```

4. Compare o código exibido (campo `Hash`) com o código publicado no
   `checksums.txt` da Release. **Eles precisam ser idênticos**, letra por letra.

Se forem diferentes, **não execute o arquivo**: ele foi alterado, corrompido ou
não veio da fonte oficial. Apague, baixe de novo da Release e confira novamente.
Se continuar diferente, avise o mantenedor por uma issue.

Guia ilustrado e detalhado: [docs/SEGURANCA-VERIFICACAO.md](docs/SEGURANCA-VERIFICACAO.md).

## Por que o SmartScreen avisa ao abrir o app?

Ao executar o app pela primeira vez, o Windows pode mostrar uma tela azul do
**SmartScreen** dizendo que "o Windows protegeu o seu PC". Isso acontece porque:

- O executável **não possui assinatura digital** (certificado de assinatura de
  código). Esses certificados são pagos e caros para um projeto gratuito e
  independente.
- O programa é **novo** e ainda tem poucos downloads, então o Windows não tem
  "reputação" acumulada para ele.

O aviso, por si só, **não significa que o arquivo tenha vírus** — significa que o
Windows não consegue confirmar quem publicou. É exatamente por isso que o projeto
é de código aberto e publica os checksums: você não precisa confiar na palavra de
ninguém; pode verificar o arquivo e até compilar o app você mesmo a partir do
código-fonte (veja "Compilação a partir do código-fonte" no [README](README.md)).

Se o arquivo veio da Release oficial e o SHA-256 confere, para prosseguir clique
em **"Mais informações" → "Executar assim mesmo"**.

> ⚠️ Nunca baixe o Impulso de sites de terceiros, grupos ou links
> encurtados. A única fonte oficial é a página de Releases deste repositório.

## Por que o app pede permissão de administrador?

Várias funções exigem privilégio elevado no Windows, por exigência do próprio
sistema operacional:

- Ajustes que gravam no registro do sistema (HKLM) e em políticas do Windows;
- Reparos oficiais do Windows: DISM, SFC e CHKDSK;
- Gerenciamento de serviços, tarefas agendadas e inicialização;
- Limpeza de pastas do sistema e cache do Windows Update;
- Instalação de aplicativos via `winget` para todos os usuários.

O pedido aparece logo na abertura para que nenhuma operação falhe no meio do
caminho. O app **não** usa esse privilégio para nada além do que você aciona na
interface: não há coleta de dados, não há comunicação com servidores do projeto
e o app funciona offline (exceto winget e testes de rede acionados por você).

## O que o app NÃO faz (compromissos do projeto)

Estes são limites permanentes do projeto, inclusive para contribuições:

- ❌ Não desativa o **antivírus** (Microsoft Defender) nem suas proteções.
- ❌ Não desativa o **UAC** (Controle de Conta de Usuário).
- ❌ Não desativa o **HVCI** / isolamento de núcleo (integridade de memória).
- ❌ Não esvazia a **Lixeira** automaticamente (nem no Boost, nem na Limpeza).
- ❌ Não exige **conta, mensalidade ou pagamento**; não reverte ajustes ao fechar.
- ❌ Não coleta nem envia **dados pessoais**; não tem telemetria própria.
- ❌ Não instala programas escondidos: a instalação de apps usa o `winget`
  oficial da Microsoft e só instala o que você selecionar.

Ajustes que enfraquecem a segurança, quando mencionados no catálogo para fins de
informação, são marcados com o selo **NÃO RECOMENDO**.

## Versões suportadas

Correções de segurança são publicadas apenas para a **versão mais recente**.
Mantenha o app atualizado baixando sempre da página de Releases.
