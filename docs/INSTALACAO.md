# Instalação

Na prática não tem instalação: o Impulso é um executável único. Baixa, extrai e abre. Este guia é o passo a passo pra quem prefere não errar em nada, incluindo a conferência do arquivo.

Voltar pro [README](../README.md) · Verificação detalhada: [SEGURANCA-VERIFICACAO.md](SEGURANCA-VERIFICACAO.md)

## O que precisa

- Windows 10 ou 11, 64 bits
- Permissão de administrador — o Windows pede ao abrir o app
- Internet só pra tela de Instalar Apps e pros testes de rede. Pra otimizar, não precisa
- Conta ou cadastro: nenhum

Não sabe se seu Windows é 64 bits? Configurações → Sistema → Sobre, em "Tipo de sistema". Praticamente todo PC atual é.

## Baixando

1. Na página do projeto no GitHub, clica em **Releases**.
2. Na versão mais recente (v12.0), baixa o `Impulso-v12.0.zip`. É o recomendado, menor pra baixar. Se a Release tiver o `Impulso.exe` avulso e você preferir, pode ser ele.
3. Baixa também o `checksums.txt` da mesma Release. É com ele que você confere se o arquivo chegou intacto e é o oficial.

Baixa só daqui. Site de terceiro, grupo de mensagem e link encurtado são o caminho clássico pra versão adulterada de programa gratuito.

## Extraindo

1. Abre a pasta Downloads.
2. Botão direito no `Impulso-v12.0.zip` → **Extrair tudo** → **Extrair**.
3. Vai aparecer uma pasta com o `Impulso.exe` dentro.

Dica: move essa pasta pra um lugar definitivo (Documentos, Área de Trabalho) antes de criar atalho, senão o atalho quebra quando você mexer nos Downloads.

## Conferindo o arquivo (recomendado)

Leva menos de um minuto e garante que o que você baixou é exatamente o que eu publiquei:

1. Abre o `checksums.txt` e vê o código ao lado do arquivo que você baixou.
2. Na pasta do download, abre o PowerShell: Shift + botão direito num espaço vazio da pasta → "Abrir janela do PowerShell aqui" (no Windows 11 pode estar como "Abrir no Terminal").
3. Roda o comando do arquivo que você baixou:

   ```powershell
   Get-FileHash .\Impulso-v12.0.zip -Algorithm SHA256
   ```

   ```powershell
   Get-FileHash .\Impulso.exe -Algorithm SHA256
   ```

4. Compara o código da coluna `Hash` com o do `checksums.txt`. Tem que ser idêntico — maiúscula e minúscula não importam.

Bateu: é o arquivo oficial, pode abrir. Não bateu: não executa. Apaga, baixa de novo da Release e confere outra vez. Se continuar diferente, me avisa abrindo uma issue.

A explicação completa do porquê disso tá em [SEGURANCA-VERIFICACAO.md](SEGURANCA-VERIFICACAO.md).

## Primeira abertura

1. Dois cliques no `Impulso.exe`.
2. Se aparecer a tela azul do SmartScreen ("O Windows protegeu o seu PC"), é o esperado num programa novo sem assinatura digital paga: **Mais informações → Executar assim mesmo**. Só faz isso se baixou da fonte oficial e, de preferência, conferiu o SHA-256.
3. O Windows pede permissão de administrador (janela do UAC): clica em **Sim**. Sem isso, ajuste e reparo de sistema falham no meio do caminho. O porquê tá no [SECURITY.md](../SECURITY.md).
4. Na primeira abertura o app se apresenta, oferece criar um ponto de restauração — aceita, é sua rede de segurança — e mostra os ajustes recomendados pra você revisar antes de aplicar.

Pronto. Depois é explorar pelo menu lateral. Cada ajuste explica o que faz e tem selo de recomendação; na dúvida, fica nos RECOMENDADO.

## Atalho na Área de Trabalho (opcional)

Botão direito no `Impulso.exe` → **Enviar para → Área de trabalho (criar atalho)**. No Windows 11: **Mostrar mais opções → Enviar para → Área de trabalho**.

## Atualizando

Baixa a versão nova na página de Releases, confere o SHA-256, fecha o app se estiver aberto e substitui o executável antigo pelo novo (ou extrai o zip novo por cima da pasta). Seus ajustes não se perdem: eles vivem no Windows, e o app lê o estado atual ao abrir. Se você exportou um perfil em Ferramentas, dá pra importar na versão nova.

## Removendo

Não tem instalador, então não tem o que desinstalar no Painel de Controle. Se quiser voltar os ajustes ao padrão antes, abre o app, vai em Ferramentas e usa o "Desfazer tudo". Depois apaga a pasta e o atalho, se criou.

## Problemas comuns

**"O Windows protegeu o seu PC" (tela azul)**
É o SmartScreen, por falta de assinatura digital paga. Confere a origem e o SHA-256; depois, Mais informações → Executar assim mesmo.

**O antivírus reclamou do arquivo**
Programa que mexe em configuração de sistema às vezes gera alerta genérico de antivírus, principalmente sem assinatura digital. Confere se o SHA-256 bate com o oficial e se você baixou da Release. Batendo, é o arquivo publicado — e o código é aberto pra auditar. Não bateu, apaga na hora.

**"Este aplicativo não pode ser executado no seu PC"**
Provavelmente seu Windows é 32 bits ou uma edição muito antiga. O Impulso exige Windows 10/11 de 64 bits.

**Pede administrador toda vez, tem como tirar?**
Não recomendo. Sem administrador, ajuste e reparo falham no meio. O pedido é do próprio Windows (UAC), e o app nunca desativa essa proteção — é regra do projeto.

**A tela Instalar Apps não funciona / winget não encontrado**
Ela usa o winget, gerenciador oficial da Microsoft, que vem no Windows 11 e nas versões recentes do Windows 10. Atualiza o Windows e o app "Instalador de Aplicativo" na Microsoft Store e tenta de novo. Também precisa de internet.

**Um ajuste não ligou, ou voltou sozinho**
Algumas edições do Windows, principalmente as corporativas/gerenciadas, reaplicam política por cima de ajuste. Reinicia o PC e confere de novo. Persistiu? Abre uma issue com o nome do ajuste e sua versão do Windows.

**A janela ficou grande ou pequena demais**
Ela é redimensionável e respeita a escala do Windows. Arrasta as bordas pro tamanho que preferir — o app lembra na próxima abertura.

**Quero voltar tudo ao que era antes**
Usa o Histórico pra desfazer item a item, ou o "Desfazer tudo" em Ferramentas. Se algo mais sério mudou no sistema, restaura o ponto de restauração criado na primeira abertura: busca "Criar um ponto de restauração" no menu Iniciar e abre a Restauração do Sistema.

---

Ainda com dúvida? Dá uma olhada nas perguntas frequentes do [README](../README.md) ou abre uma issue no repositório.
