# 🤝 Como contribuir

Obrigado pelo interesse em ajudar o **Impulso**! Este é um projeto
gratuito, de código aberto e mantido por uma pessoa — toda ajuda conta:
relato de bug, sugestão, correção de texto, melhoria de código ou teste em um
PC diferente.

## Antes de tudo: as regras de segurança do projeto

Estas regras são inegociáveis e valem para qualquer contribuição:

1. **Nunca** desativar o antivírus (Microsoft Defender), o UAC ou o
   HVCI/isolamento de núcleo — nem como opção "avançada".
2. **Nunca** esvaziar a Lixeira automaticamente.
3. Todo ajuste novo precisa de **explicação, aviso de efeito colateral** (quando
   houver) e **selo de recomendação** (RECOMENDADO, OPCIONAL, AVANÇADO ou
   NÃO RECOMENDO).
4. Todo ajuste precisa ser **reversível**: desligar deve voltar o Windows ao
   comportamento padrão.
5. Nada de coleta de dados, conta obrigatória, publicidade ou funções pagas.

Contribuições que violem essas regras serão recusadas, mesmo que "deixem o PC
mais rápido". A proposta do projeto é otimizar **sem** enfraquecer a segurança.

## Relatar um bug

Abra uma *issue* neste repositório incluindo:

- Versão do app (ex.: v10.0) e de onde baixou;
- Versão do Windows (10 ou 11, e a compilação, se souber — `winver` mostra);
- O que você fez, passo a passo;
- O que esperava que acontecesse e o que aconteceu;
- Captura de tela, se ajudar (apague dados pessoais antes de enviar);
- Se o problema envolve um ajuste específico, o nome exato dele.

> Falhas de **segurança** não vão em issue pública: veja o
> [SECURITY.md](SECURITY.md).

## Sugerir uma função ou ajuste

Abra uma *issue* de sugestão contando:

- Qual problema ela resolve e para quem;
- Como você imagina que funcionaria na interface;
- Se for um ajuste do Windows: o que ele muda, qual o efeito colateral conhecido
  e como desfazer (chave/valor padrão, se souber).

Sugestões bem explicadas têm muito mais chance de entrar. E lembre: o catálogo
prioriza qualidade e explicação sobre quantidade.

## Enviar código (pull request)

1. Faça um *fork* do repositório e crie uma branch descritiva
   (ex.: `correcao/texto-memoria`, `funcao/teste-teclado`).
2. Requisitos para compilar: **.NET 8 SDK** no Windows 10/11.
   Compile com:

   ```powershell
   dotnet build -c Release
   ```

   E gere o executável de teste com:

   ```powershell
   dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true
   ```

3. Mantenha o estilo do código existente: C# WinForms, nomes claros em português
   quando forem textos de interface, e comentários curtos explicando o *porquê*
   (não o óbvio).
4. Textos da interface em **português brasileiro com acentos corretos**,
   linguagem simples — pense em quem não é técnico.
5. Teste o que você mudou: aplicar **e desfazer** cada ajuste tocado, em uma
   máquina virtual ou PC de teste sempre que possível. Nunca teste ajustes de
   sistema direto no seu PC principal sem ponto de restauração.
6. Abra o *pull request* descrevendo o que mudou, por quê e como foi testado.
   PRs pequenos e focados são revisados muito mais rápido.

## Testar em hardware diferente

O app detecta o hardware automaticamente, mas cada PC é um PC. Relatos do tipo
"funcionou no notebook X com GPU integrada" ou "a tela Y quebrou em 1366×768 com
escala 125%" são extremamente valiosos — abra uma issue com essas informações.

## Código de conduta

Ao participar, você concorda com o [CODE_OF_CONDUCT.md](CODE_OF_CONDUCT.md).
Resumindo: seja respeitoso, critique ideias (não pessoas) e lembre que do outro
lado há gente de verdade, muitas vezes iniciante.

Obrigado por ajudar a manter o Windows rápido **e** seguro! ⚡
