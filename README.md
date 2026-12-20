# ⚡ Impulso

Otimizador de Windows gratuito e de código aberto, feito em C# (WinForms, .NET 8).

![Windows 10/11](https://img.shields.io/badge/Windows-10%20%7C%2011-blue) ![Licença MIT](https://img.shields.io/badge/licen%C3%A7a-MIT-green)

Eu criei o Impulso porque cansei dos otimizadores que existem por aí. Ou cobram mensalidade, ou pedem pra criar conta, ou aplicam um monte de mudança no Windows sem explicar nenhuma — e tem uns que ainda desativam o antivírus e outras proteções em nome de "desempenho". Eu só queria uma ferramenta que mostrasse o que cada ajuste faz, avisasse o efeito colateral e me deixasse decidir.

Então fiz a minha. Uso no meu PC todo dia, e resolvi abrir o código pra quem quiser usar, auditar ou melhorar.

A ideia central é simples: **nenhum ajuste é aplicado sem explicação**. São 168 ajustes, e cada um tem descrição do que muda, um aviso quando existe efeito colateral e um selo dizendo se eu recomendo, se é opcional, se é avançado ou se não recomendo mexer. Tem até item marcado como "não recomendo" — coloquei de propósito, pra você saber o que evitar.

## O que tem dentro

**Ajustes (168 no total)**

- **Debloat** (54) — telemetria, Copilot/Recall e outras coisas de IA, apps patrocinados, sugestões, privacidade
- **Windows** (100) — desempenho, jogos, rede, privacidade, aparência, IA e sistema
- **Mouse** (6) — aceleração e precisão do ponteiro
- **Teclado** (8) — repetição, atraso, teclas de acessibilidade

Cada tela tem busca, filtro de "só recomendados" e categorias clicáveis. O interruptor de cada ajuste mostra o estado real do seu Windows, lido do registro — não é chute.

**O resto do app**

- **Painel** — saúde do PC, RAM ao vivo com gráfico, espaço em disco e o hardware detectado (funciona em qualquer PC, nada é fixo pra minha máquina). Daqui saem o Boost e o Liberar memória.
- **Boost** — limpeza rápida com as etapas na tela e um relatório no final do que foi liberado. Não toca na Lixeira.
- **Manutenção** — revisão semanal (DISM, SFC, CHKDSK, TRIM), ponto de restauração e reparos pontuais: Windows Update, Microsoft Store, rede, áudio, Bluetooth, Explorer, impressora...
- **Memória** — quanto de RAM está em uso, liberar memória na mão ou automático (quando passar de 85% ou antes de abrir um jogo), e a lista do que mais está consumindo.
- **Meu PC** — as peças detectadas e, embaixo, os detalhes completos em abas: CPU (núcleos, clock, cache), RAM pente a pente (rodando vs. nominal, slots), discos com tipo/interface e SMART básico, placa-mãe e BIOS, vídeo e monitor, Windows e segurança (Secure Boot/TPM). O que não der pra ler aparece como "não detectado" — sem número chutado. Tem telemetria ao vivo e relatório completo pra exportar.
- **Limpeza** — ele mede quanto cada categoria ocupa *antes* de apagar qualquer coisa. Você escolhe o que sai. A Lixeira nunca entra.
- **Inicialização** — o que abre junto com o Windows, com liga/desliga reversível. O antivírus fica protegido, não dá pra desativar por aqui.
- **Jogos** — detecta Steam, Epic e GOG, lista os jogos da Steam e tem o "Preparar e jogar", que libera RAM, liga o Modo de Jogo e põe a energia em alto desempenho antes de abrir.
- **Instalar Apps** — 60 programas em 11 categorias, com o ícone real de cada um, instalados pelo winget, que é o gerenciador oficial da Microsoft. Dá pra marcar vários e instalar de uma vez, acompanhando cada passo da instalação ao vivo no registro (com botão de cancelar).
- **Remover apps** — o caminho contrário: lista os apps que já vieram com o Windows, cada um com selo (seguro remover, cuidado ou protegido) e explicação. Protegido — Microsoft Store, Defender, menu Iniciar, winget, frameworks — nem caixa de seleção tem, pra ninguém quebrar o Windows sem querer. Remove um a um conferindo o resultado, e dá pra reinstalar pela Store depois.
- **Benchmark** — medição rápida de CPU, RAM e disco pra comparar o mesmo PC antes e depois do Boost ou dos ajustes. Não é benchmark profissional, é pra você ver com número se melhorou na sua máquina.
- **Relatório em PDF** — gera um PDF do PC (hardware, saúde, o que foi feito, antes/depois) pra entregar pra quem você otimizou o computador. Eu faço uns serviços pra conhecidos e cansei de mandar print solto no WhatsApp.
- **Perfis nomeados** — salva conjuntos de ajustes com nome, tipo "meu PC" e "PC do cliente", e aplica com prévia do que muda, confirmação e ponto de restauração antes.
- **Bandeja e atalhos** — se quiser, fechar a janela minimiza pra bandeja. Ctrl+Alt+I traz o Impulso pra frente de qualquer lugar e Ctrl+Alt+L libera memória sem abrir a janela.
- **Testes** — perda de pacotes com gráfico ao vivo, CPS e polling do mouse, velocidade da internet e teste de monitor (pixel morto e ghosting).
- **Check-up** — 14 verificações com nota de 0 a 100 e uma dica pra cada item que não passar.
- **Cores da tela** — perfis de vibração digital (Padrão, FPS, Filme, Vivo). Eu gosto de cor viva sem exagerar, foi daí que saiu essa tela.
- **Histórico e Ferramentas** — tudo que você aplicou fica registrado com data e botão de desfazer, tem "Desfazer tudo", exportar/importar perfil de ajustes pra usar em outro PC, trocar o DNS com um clique (AdGuard, Cloudflare ou automático) e agendar a revisão semanal.
- **Aviso de versão nova** — ao abrir, o app consulta a release mais recente aqui no GitHub e avisa se saiu uma versão mais nova, com botão pra página oficial. Ele não baixa nem instala nada sozinho, e dá pra desligar a consulta em Sobre > Atualizações.

## Capturas de tela

![Painel](docs/imagens/painel.png)
*Painel — saúde do PC, RAM ao vivo e o hardware detectado. Print da v11.2 no meu PC; na v12 a tela é a mesma, só o menu ganhou itens novos.*

![Meu PC](docs/imagens/meu-pc.png)
*Meu PC — hardware detectado automaticamente.*

![Ajustes do Windows](docs/imagens/windows.png)
*Cada ajuste explica o que faz, avisa o efeito colateral e traz minha recomendação.*

![Instalar Apps](docs/imagens/instalar-apps.png)
*Instalar Apps — 60 programas pelo winget, com o ícone real de cada um e o passo a passo da instalação no registro embaixo (print da v11.3, instalando o Discord).*

![Testes](docs/imagens/testes.png)
*Testes de perda de pacotes, mouse, internet e monitor.*

![Limpeza](docs/imagens/limpeza.png)
*Limpeza com análise de espaço antes de apagar.*

![Jogos](docs/imagens/jogos.png)
*Jogos da Steam detectados, com "Preparar e jogar".*

Tem mais em [docs/imagens](docs/imagens): Mouse, Teclado, Check-up, Cores da tela e Histórico.

## Como usar

Requisitos: Windows 10 ou 11, 64 bits. Só isso. Internet faz falta pra tela de Instalar Apps, pros testes de rede e pra consulta de versão nova no GitHub (que dá pra desligar em Sobre > Atualizações); o resto funciona offline.

1. Baixe o `Impulso-v12.0.zip` (ou o instalador `Impulso-v12.0-instalador.exe`, se preferir instalado) na [página de Releases](https://github.com/yG4BO/impulso-otimizador/releases) — é a única fonte oficial.
2. Extraia o zip onde quiser (Documentos, Área de Trabalho...).
3. Se quiser conferir o arquivo antes de abrir — eu recomendo — compare o SHA-256 com o `checksums.txt` da mesma Release. É rapidinho, explico [aqui embaixo](#segurança).
4. Abra o `Impulso.exe`. Ele pede permissão de administrador, porque ajuste e reparo de sistema exigem isso no Windows.
5. Na primeira abertura ele se apresenta, oferece criar um ponto de restauração (aceita, é sua rede de segurança) e mostra os ajustes recomendados pra você revisar antes de aplicar.

Não tem cadastro nem conta. Se usar o zip, pra remover é só apagar a pasta; se usar o instalador, desinstala pelo Windows mesmo. Se quiser voltar os ajustes ao padrão antes, usa o "Desfazer tudo" em Ferramentas.

Guia mais detalhado, com solução de problemas: [docs/INSTALACAO.md](docs/INSTALACAO.md).

### A tela azul do Windows (SmartScreen)

Na primeira vez que abrir, provavelmente vai aparecer aquela tela azul dizendo que "o Windows protegeu o seu PC". Isso acontece porque o executável não tem assinatura digital paga — certificado de assinatura custa caro pra um projeto gratuito feito por uma pessoa — e porque o programa é novo, ainda sem reputação acumulada.

Não quer dizer que tem vírus. Quer dizer que o Windows não sabe quem publicou. É justamente por isso que o código é aberto e cada Release tem checksum: você não precisa acreditar em mim, dá pra verificar.

Se baixou daqui e o SHA-256 bateu, clica em **Mais informações → Executar assim mesmo**. Se baixou de outro lugar ou o código não bate, não executa — apaga o arquivo.

## Segurança

Otimizador mexe em configuração de sistema, então desconfiar é o certo. O que dá pra verificar:

- **O código inteiro está aqui.** Lê, audita, ou compila o seu executável a partir dele.
- **Checksum em cada Release.** No PowerShell, na pasta do download:

  ```powershell
  Get-FileHash .\Impulso-v12.0.zip -Algorithm SHA256
  ```

  Compara com o código do `checksums.txt`. Igual, é o arquivo que eu publiquei. Diferente, não executa. Passo a passo completo em [docs/SEGURANCA-VERIFICACAO.md](docs/SEGURANCA-VERIFICACAO.md).
- **Teste automático antes de publicar.** Cada release roda `Impulso.exe --selftest` numa máquina do GitHub antes de gerar os arquivos: ele confere o catálogo inteiro (nomes únicos, chave/valor/tipo de cada ajuste, descrição e motivo em todos, os 60 ícones) e principalmente se nenhum item proibido entrou — nada que desative Defender, UAC ou HVCI, nada que esvazie a Lixeira. Se o teste falhar, a release nem é criada. Você pode rodar o mesmo comando no seu PC pra ver o relatório.
- **Sem coleta de dados.** Sem conta, sem telemetria minha, sem servidor meu. O app usa a rede quando você pede (winget e testes) e, se a opção estiver ligada, faz uma consulta ao GitHub ao abrir pra saber se saiu versão nova — sem enviar dado nenhum seu, e dá pra desligar em Sobre > Atualizações.

E os limites que eu coloquei no projeto, que valem pra qualquer contribuição também:

- Nunca desativa o antivírus (Microsoft Defender)
- Nunca desativa o UAC, aquele pedido de permissão do Windows
- Nunca desativa o HVCI / isolamento de núcleo
- Nunca esvazia a Lixeira sozinho, nem no Boost nem na Limpeza
- Nada de conta, mensalidade ou função trancada atrás de pagamento
- Os ajustes não revertem quando você fecha o app

Achou uma falha de segurança? Não abre issue pública com os detalhes — o caminho tá no [SECURITY.md](SECURITY.md).

## Compilando você mesmo

Se preferir não usar o executável pronto, compila o seu. Precisa do [.NET 8 SDK](https://dotnet.microsoft.com/pt-br/download/dotnet/8.0):

```powershell
git clone https://github.com/yG4BO/impulso-otimizador.git
cd impulso-otimizador\src
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true
```

O executável sai em `bin\Release\net8.0-windows\win-x64\publish\Impulso.exe`. É o mesmo processo que gera o arquivo das Releases. (O hash do seu build pode não ser idêntico ao da Release — caminho de compilação e metadados mudam o binário. A garantia aqui é outra: você sabe exatamente que código tá rodando, porque compilou na sua máquina.)

O app é C# com Windows Forms, sem framework pesado de interface. Os desenhos das peças eu faço em código (GDI+), os ícones reais dos 60 apps eu embuti em base64 direto no código-fonte (assim a fonte fica 100% texto, sem arquivo binário junto) e a detecção de hardware usa WMI.

## Perguntas que me fazem

**É grátis mesmo?**
É. Sem conta, sem mensalidade, sem versão PRO. Licença MIT.

**Vai deixar meu PC mais rápido?**
Depende do seu PC. Ele tira o que pesa sem necessidade — telemetria, sugestão, app em segundo plano, inicialização cheia, cache acumulado — e aplica os ajustes conhecidos de desempenho e jogo. Em PC cheio de coisa, a diferença aparece. Em PC já limpo, vai ser pouca. Desconfia de quem promete milagre com um clique; a proposta aqui é você entender o que tá ligando.

**Por que pede administrador toda vez?**
Porque gravar ajuste de sistema, rodar DISM/SFC e gerenciar serviço exige privilégio elevado no Windows. Sem isso, as coisas falham no meio. E não, o app não desativa essa proteção — é justamente uma das regras do projeto.

**Posso desfazer o que apliquei?**
Pode. Cada ajuste volta ao padrão do Windows desligando o interruptor, o Histórico tem desfazer item a item e em Ferramentas tem o "Desfazer tudo". Fora o ponto de restauração que ele oferece criar na primeira abertura.

**Funciona no meu notebook?**
Se é Windows 10 ou 11 64 bits, sim. O hardware é detectado na hora e as telas se adaptam ao que a máquina tem.

**Como desinstalo?**
Se baixou o zip, apaga a pasta. Se usou o instalador, desinstala pelo Windows. Se quiser, desfaz os ajustes antes pelo app.

**Achei um bug / tenho uma ideia.**
Abre uma issue contando o que aconteceu, sua versão do Windows e, se der, um print. Tem modelo pronto pra bug e pra sugestão.

## Contribuindo

Relato de bug, sugestão de ajuste, correção de texto, teste num hardware diferente — tudo ajuda, o projeto é mantido por uma pessoa só. Dá uma lida no [CONTRIBUTING.md](CONTRIBUTING.md) antes. A regra que não negocio: nada que desative proteção do Windows ou esvazie a Lixeira automaticamente entra, nem como opção "avançada".

## Licença

MIT — usa, copia, modifica e redistribui, inclusive comercialmente, mantendo o aviso de copyright. Detalhes em [LICENSE](LICENSE).

Copyright © 2026 Gabriel Cerquiaro Camargo.

---

Projeto independente, sem afiliação com Microsoft, NVIDIA, AMD ou Valve. Os nomes aparecem só pra descrever compatibilidade. O software é fornecido "como está", sem garantias, conforme a licença MIT. Lê a explicação de cada ajuste antes de ligar e mantém um ponto de restauração — na dúvida, fica nos marcados como RECOMENDADO.

Se o Impulso te ajudou, uma estrela no repositório já faz diferença pra ele chegar em mais gente.
