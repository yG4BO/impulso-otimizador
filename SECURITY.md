# Segurança

O Impulso altera configurações do Windows, então é justo você querer saber como verificar o que está executando. Esta página explica como reportar um problema de segurança, como conferir se o download é o oficial e por que o Windows mostra avisos ao abrir o app.

## Achou uma falha de segurança?

Se for algo que possa prejudicar quem usa o app — um ajuste que enfraquece uma proteção sem avisar, um comando executado de forma insegura, qualquer coisa nesse sentido — por favor **não publique os detalhes numa issue aberta** antes da correção. Isso expõe quem já usa.

O caminho é o relato privado do GitHub: na página do repositório, **Security → Report a vulnerability**. Se esse canal não estiver disponível, abre uma issue sem detalhe técnico nenhum, só dizendo que é assunto de segurança e pedindo um canal privado.

No relato, ajuda muito incluir: versão do app, versão do Windows, o que acontece, como reproduzir e qual o impacto que você enxerga.

Eu respondo assim que conseguir e corrijo com prioridade — mas sendo honesto: é um projeto gratuito mantido por uma pessoa, então não prometo prazo. Se quiser, te credito na correção.

Bug comum, sem impacto de segurança, vai em issue pública mesmo. Veja o [CONTRIBUTING.md](CONTRIBUTING.md).

## Conferindo se o download é o oficial

Cada Release vem com um `checksums.txt` com os códigos SHA-256 dos arquivos. Conferir leva menos de um minuto:

1. Baixe o `.zip` (ou o `.exe`) **só** da página de Releases deste repositório.
2. Abra o PowerShell na pasta do download (Shift + botão direito num espaço vazio da pasta → "Abrir janela do PowerShell aqui"; no Windows 11 pode estar como "Abrir no Terminal").
3. Rode:

   ```powershell
   Get-FileHash .\Impulso-v10.zip -Algorithm SHA256
   ```

4. Compare o código da coluna `Hash` com o do `checksums.txt`. Tem que ser idêntico, letra por letra (maiúscula/minúscula não importa).

Se for diferente, não executa. Apaga, baixa de novo da Release e confere outra vez. Continuou diferente? Me avisa por uma issue, porque aí ou o download corrompeu ou tem cópia adulterada circulando — nos dois casos eu quero saber.

Explicação mais detalhada, pra quem nunca fez isso: [docs/SEGURANCA-VERIFICACAO.md](docs/SEGURANCA-VERIFICACAO.md).

## Por que o SmartScreen avisa?

Na primeira abertura o Windows provavelmente mostra a tela azul do SmartScreen: "o Windows protegeu o seu PC". Isso acontece por dois motivos:

- O executável não tem assinatura digital. Certificado de assinatura de código é pago, e caro pra um projeto gratuito de uma pessoa só.
- O programa é novo e tem poucos downloads, então ainda não acumulou a "reputação" que o SmartScreen usa.

O aviso não significa que foi detectado vírus. Significa que o Windows não consegue confirmar quem publicou. É por isso que o código é aberto e as Releases têm checksum: em vez de pedir confiança, dá pra verificar.

Baixou da Release oficial e o SHA-256 bateu? **Mais informações → Executar assim mesmo**. Baixou de outro lugar ou o código não bate? Não executa.

E nunca baixe o Impulso de site de terceiros, grupo de mensagem ou link encurtado. A única fonte oficial é a página de Releases daqui.

## Por que pede administrador?

Porque o próprio Windows exige privilégio elevado pra boa parte do que um otimizador faz:

- Ajustes que gravam no registro do sistema (HKLM) e em políticas
- Reparos oficiais: DISM, SFC, CHKDSK
- Serviços, tarefas agendadas e inicialização
- Limpeza de pastas do sistema e do cache do Windows Update
- Instalar programa pra todos os usuários pelo winget

O pedido aparece logo na abertura pra nenhuma operação falhar no meio do caminho. Esse privilégio só é usado nas ações que você aciona na tela. Não tem coleta de dados, não tem comunicação com servidor meu, e o app funciona offline — a rede só entra quando você pede, na tela de Instalar Apps e nos testes.

## O que o app não faz

Esses são limites do projeto, não decisões temporárias. Valem pra mim e pra qualquer contribuição:

- Não desativa o antivírus (Microsoft Defender) nem nenhuma proteção dele
- Não desativa o UAC, o pedido de permissão do Windows
- Não desativa o HVCI / isolamento de núcleo (integridade de memória)
- Não esvazia a Lixeira automaticamente, nem no Boost nem na Limpeza
- Não pede conta, mensalidade ou pagamento, e não reverte ajuste quando fecha
- Não coleta nem envia dado pessoal; não tem telemetria própria
- Não instala nada escondido — a tela de apps usa o winget oficial da Microsoft e só instala o que você marcar

Ajuste que enfraquece segurança, quando aparece no catálogo pra você saber que existe, vem marcado como **NÃO RECOMENDO**.

## Versões suportadas

Correção de segurança sai só pra versão mais recente. Mantém o app atualizado baixando da página de Releases.
