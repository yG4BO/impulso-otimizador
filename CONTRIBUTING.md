# Como contribuir

O Impulso é mantido por uma pessoa só, então qualquer ajuda conta: relato de bug, sugestão, correção de texto, melhoria de código ou só testar num PC diferente do meu e contar como foi.

## As regras que não negocio

Antes de qualquer coisa, porque elas definem o projeto:

1. Nada de desativar antivírus (Microsoft Defender), UAC ou HVCI/isolamento de núcleo — nem como opção "avançada".
2. Nada de esvaziar a Lixeira automaticamente.
3. Ajuste novo só entra com explicação do que faz, aviso de efeito colateral quando houver e selo de recomendação (RECOMENDADO, OPCIONAL, AVANÇADO ou NÃO RECOMENDO).
4. Todo ajuste precisa ser reversível: desligar volta o Windows ao comportamento padrão.
5. Nada de coleta de dados, conta obrigatória, propaganda ou função paga.

Contribuição que quebra essas regras eu recuso, mesmo que "deixe o PC mais rápido". A proposta aqui é otimizar sem enfraquecer a segurança — se for pra fazer o contrário, já tem otimizador de sobra fazendo.

## Relatando um bug

Abre uma issue (tem modelo pronto) com:

- Versão do app e de onde você baixou
- Versão do Windows — `winver` mostra; se souber a compilação, melhor ainda
- O que você fez, passo a passo
- O que esperava e o que aconteceu
- Print, se ajudar (apaga dado pessoal antes de mandar)
- Se envolve um ajuste específico, o nome exato dele

Falha de segurança não vai em issue pública — veja o [SECURITY.md](SECURITY.md).

## Sugerindo função ou ajuste

Abre uma issue de sugestão contando qual problema ela resolve e pra quem. Se for ajuste do Windows, o que mais ajuda é: o que ele muda, efeito colateral conhecido e como desfaz (chave e valor padrão, se souber). Sugestão bem explicada tem muito mais chance de entrar. E o catálogo prioriza qualidade e explicação sobre quantidade — 168 ajustes bem documentados valem mais que 300 no escuro.

## Mandando código

1. Faz um fork e cria uma branch com nome descritivo, tipo `correcao/texto-memoria` ou `funcao/teste-teclado`.
2. Pra compilar precisa do .NET 8 SDK no Windows 10/11:

   ```powershell
   dotnet build -c Release
   dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true
   ```

3. Segue o estilo do código que já está lá: C# WinForms, texto de interface em português brasileiro com acento, comentário curto explicando o porquê quando não for óbvio.
4. Texto de interface em linguagem simples. Pensa em quem não é técnico usando — é pra essa pessoa que as explicações existem.
5. Testa o que mudou aplicando **e desfazendo**. Se der, numa máquina virtual ou PC de teste. Nunca testa ajuste de sistema direto no seu PC principal sem ponto de restauração.
6. Abre o pull request contando o que mudou, por quê e como testou. PR pequeno e focado eu reviso bem mais rápido.

## Testando em hardware diferente

O app detecta o hardware sozinho, mas cada PC é um PC. Relato do tipo "funcionou no notebook tal com GPU integrada" ou "a tela quebrou em 1366×768 com escala 125%" vale ouro. Abre uma issue com a configuração e o que aconteceu.

## Convivência

Vale o [CODE_OF_CONDUCT.md](CODE_OF_CONDUCT.md). Resumindo: respeita as pessoas, critica ideia e código (não gente) e lembra que do outro lado tem alguém, muitas vezes começando.

Obrigado por ajudar.
