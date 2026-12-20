# Segurança e verificação

Um otimizador altera configuração do Windows. Então a pergunta certa antes de executar qualquer um — inclusive este — é: como eu sei que esse arquivo é o que o autor publicou, e que ele não faz nada escondido?

Este documento responde sem pedir que você confie na minha palavra.

Voltar pro [README](../README.md) · Instalação: [INSTALACAO.md](INSTALACAO.md) · Política de segurança: [SECURITY.md](../SECURITY.md)

## O que dá pra verificar

| O que você quer saber | Como verifica |
| --- | --- |
| O arquivo baixado é o oficial | Comparando o SHA-256 com o `checksums.txt` da Release |
| O app não faz nada escondido | Lendo o código-fonte aberto neste repositório — ou compilando seu próprio executável a partir dele |
| O app respeita limites de segurança | Os compromissos públicos do projeto: nunca desativar antivírus/UAC/HVCI, nunca esvaziar a Lixeira |

## Conferindo o SHA-256

SHA-256 é uma "impressão digital" do arquivo: um código longo calculado a partir do conteúdo dele. Se um único bit mudar, o código muda por completo. Comparando o código do seu download com o que eu publiquei, você sabe se o arquivo chegou intacto e sem adulteração.

Passo a passo:

1. Baixe o arquivo (`.zip` ou `.exe`) **e** o `checksums.txt` da mesma Release oficial no GitHub.
2. Abra o `checksums.txt` no Bloco de Notas. Ele tem uma linha por arquivo, mais ou menos assim:

   ```text
   <código-sha256>  Impulso.exe
   <código-sha256>  Impulso-v12.0.zip
   ```

3. Abra o PowerShell na pasta do download: Shift + botão direito num espaço vazio da pasta → "Abrir janela do PowerShell aqui" (no Windows 11 pode estar como "Abrir no Terminal").
4. Rode o comando do arquivo que você baixou:

   ```powershell
   Get-FileHash .\Impulso-v12.0.zip -Algorithm SHA256
   ```

   ```powershell
   Get-FileHash .\Impulso.exe -Algorithm SHA256
   ```

5. O PowerShell mostra uma tabela com `Algorithm`, `Hash` e `Path`. Compare o valor de `Hash` com o código do `checksums.txt`:
   - **Igual** (maiúscula/minúscula não importa): arquivo oficial e íntegro, pode executar.
   - **Diferente**: não executa. Apaga, baixa de novo da Release oficial e repete. Continuou diferente? Me avisa por uma issue — pode ser download corrompido ou, pior, cópia adulterada circulando.

Dica pra não comparar 64 caracteres no olho: copia o código do `checksums.txt` e usa a busca (Ctrl + F) na janela do PowerShell, ou cola os dois códigos um embaixo do outro no Bloco de Notas.

## Por que o SmartScreen mostra aquela tela azul?

Ao abrir o app pela primeira vez, o Windows pode mostrar:

> **O Windows protegeu o seu PC** — O Microsoft Defender SmartScreen impediu a inicialização de um aplicativo não reconhecido.

Isso acontece por dois motivos, e nenhum deles é "foi detectado um vírus":

1. **Sem assinatura digital.** Empresa paga por um certificado que assina o executável e identifica quem publicou. Pra um projeto gratuito e independente, esse custo anual é alto, então ele sai sem assinatura — de forma transparente, tá avisado aqui e no README.
2. **Programa novo.** O SmartScreen também usa reputação: arquivo baixado por muita gente, sem incidente, para de gerar aviso. Um app recém-lançado ainda não acumulou isso.

Pra prosseguir com segurança: confirma que baixou da Release oficial, confere o SHA-256 e, batendo, clica em **Mais informações → Executar assim mesmo**. Se baixou de outro lugar ou o código não confere, não clica — apaga o arquivo.

### E se o antivírus alertar?

Otimizador mexe em registro, serviço e pasta de sistema; antivírus pode sinalizar esse comportamento de forma genérica (alerta por "heurística"), ainda mais sem assinatura digital. O procedimento é o mesmo: origem oficial + SHA-256 conferindo = é o arquivo publicado, e o código aberto deixa qualquer um auditar o que ele faz. Código diferente = apaga sem executar.

## O que o app faz — e o que nunca faz

O que ele faz, sempre com explicação na tela e só quando você aciona:

- Lê o estado atual dos ajustes do Windows e mostra ligado/desligado de verdade
- Aplica e desfaz os ajustes que você ligar, cada um com descrição, aviso e recomendação
- Roda os reparos oficiais do Windows (DISM, SFC, CHKDSK, TRIM) quando você pede
- Limpa temporários e caches nas categorias que você selecionar
- Instala os programas que você marcar, pelo winget oficial da Microsoft
- Guarda um histórico local das alterações pra você desfazer item a item

O que ele nunca faz — são compromissos permanentes do projeto, valem pra contribuição também:

- Desativar o antivírus (Microsoft Defender) ou qualquer proteção dele
- Desativar o UAC, o pedido de permissão de administrador
- Desativar o HVCI / isolamento de núcleo (integridade de memória)
- Esvaziar a Lixeira automaticamente, nem no Boost nem na Limpeza
- Exigir conta, mensalidade ou pagamento, ou reverter ajuste ao fechar
- Coletar ou enviar dado pessoal — não tem telemetria própria e funciona offline, exceto winget e testes de rede que você acionar
- Instalar qualquer coisa escondido ou sem a sua seleção

## Não quer confiar no executável? Compila o seu

O código é aberto (licença MIT), então dá pra gerar o executável a partir do código-fonte e usar esse em vez do arquivo da Release. Só precisa do [.NET 8 SDK](https://dotnet.microsoft.com/pt-br/download/dotnet/8.0):

```powershell
git clone https://github.com/yG4BO/impulso-otimizador.git
cd impulso-otimizador\src
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true
```

O executável sai em `bin\Release\net8.0-windows\win-x64\publish\Impulso.exe`. É o mesmo processo que gera os arquivos das Releases.

Um aviso honesto: o hash do seu build pode não ser idêntico ao da Release mesmo com o mesmo código, porque caminho de compilação e metadados influenciam o binário. A garantia aqui é outra — você sabe exatamente qual código está executando, porque compilou na sua máquina.

## Por que pede administrador?

Porque o próprio Windows exige privilégio elevado pras tarefas que um otimizador faz: gravar ajuste de sistema, rodar DISM/SFC/CHKDSK, gerenciar serviço e inicialização, limpar pasta de sistema e instalar programa pra todos os usuários pelo winget. O pedido aparece na abertura (UAC) pra nenhuma operação falhar no meio. O app usa esse privilégio só nas ações que você aciona na interface. Detalhes no [SECURITY.md](../SECURITY.md).

## Boas práticas com qualquer otimizador (inclusive este)

1. Baixa só da fonte oficial e confere o SHA-256.
2. Cria um ponto de restauração antes de aplicar vários ajustes — o app oferece na primeira abertura.
3. Lê a explicação e o aviso de cada item; começa pelos marcados como RECOMENDADO.
4. Aplica em lotes pequenos e usa o PC entre eles. Se algo ficar estranho, você sabe o que desfazer — e o Histórico ajuda nisso.
5. Desconfia de promessa milagrosa e de "otimizador" que pede pra desativar o antivírus. Este projeto faz o oposto, de propósito.

## Achou um problema de segurança?

Não publica os detalhes numa issue aberta. Segue o canal privado descrito no [SECURITY.md](../SECURITY.md). Relato de segurança tem prioridade máxima aqui.
