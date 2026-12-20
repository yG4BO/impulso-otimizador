# Histórico de versões

Registro do que mudou em cada versão do Impulso, da primeira até a atual.

## 12.0 — 20/12/2026

- **Remover apps pré-instalados**: tela nova que lista os apps que vieram com o Windows com selo de segurança (seguro remover / cuidado / protegido). Protegido — Store, Defender, menu Iniciar, winget e frameworks — nem caixa de seleção tem. Remove um a um, confere se sumiu de verdade e dá pra reinstalar pela Microsoft Store
- **Benchmark antes/depois**: medição rápida de CPU, RAM e disco (uns 10 segundos) pra comparar o mesmo PC antes e depois do Boost ou dos ajustes. É estimativa pra comparar, não benchmark profissional — e o histórico de medições fica salvo
- **Relatório "PC do cliente" em PDF**: gera um PDF bonitinho com o hardware, a saúde do PC, o que foi feito e o antes/depois, pra entregar pra quem você formatou/otimizou o PC. Gerado no próprio app, sem programa externo
- **Perfis nomeados**: salva conjuntos de ajustes com nome (ex.: "PC do cliente", "meu PC gamer"), aplica com prévia do que vai mudar, confirmação e ponto de restauração antes. Dá pra exportar e importar
- **Bandeja e atalhos globais**: opção de fechar minimizando pra bandeja (perto do relógio), com menu rápido. Ctrl+Alt+I traz o Impulso pra frente de qualquer programa e Ctrl+Alt+L libera memória
- **Teste automático do catálogo**: `Impulso.exe --selftest` valida sem abrir a interface — nomes únicos, chave/valor/tipo de cada ajuste, grupo/descrição/motivo em todos, nenhum item proibido (Defender, UAC, HVCI, Lixeira), os 60 ícones embutidos e a versão. A release no GitHub roda esse teste antes de publicar qualquer arquivo; se falhar, não sai release
- **Ícones embutidos no código**: eu converti os ícones reais dos 60 apps pra base64 direto no código-fonte, pra fonte ficar 100% texto e eu publicar sem arquivo binário junto (na tela eles continuam os mesmos)

## 11.4.1 — 20/12/2026

- **Correção do crash de abertura da v11.4**: o checkbox novo (e a barra de progresso) pediam fundo transparente sem declarar suporte, e o Windows derrubava o app ao abrir. Agora o suporte é declarado antes da cor e quem pinta o fundo é o tema (cor/gradiente do card), sem transparência de verdade

## 11.4 — 20/12/2026

- **Aviso de versão nova**: ao abrir, o app consulta a release mais recente aqui no GitHub (só essa consulta, sem enviar dado nenhum) e avisa no Painel e na tela Sobre se saiu uma versão mais nova, com botão pra página oficial. Ele não baixa nem instala nada sozinho — e dá pra desligar a consulta em Sobre > Atualizações
- **Meu PC detalhado**: abas com visão geral, CPU, RAM pente a pente (rodando vs. nominal, slots, dual channel inferido com o rótulo honesto), discos com tipo/interface e SMART básico, placa-mãe e BIOS, vídeo e monitor, Windows e segurança (Secure Boot/TPM). O que não der pra ler aparece como "não detectado", sem chute. O relatório exportado agora traz tudo isso
- **Correções visuais**: checkbox desenhado no tema (o nativo aparecia como quadradinho cinza), botão sem cantinho branco, faixa de categoria arredondada sem barra preta e gaveta do registro sólida, sem degradê cinza
- Instalador (Inno Setup) atualizado pra v11.4 e workflow do GitHub Actions que compila exe, zip, instalador e checksums numa tag

## 11.3 — 20/12/2026

- **Passo a passo ao vivo**: toda operação longa mostra cada etapa na hora, a saída do comando chega linha a linha no registro, a gaveta abre sozinha e dá pra cancelar onde é seguro (winget e comandos comuns; DISM/SFC/CHKDSK não oferecem cancelamento pra não parar no meio)
- Alerta de RAM corrigido: quando a BIOS reporta os campos invertidos, o menor valor é o que está rodando e o maior é o do pente — o aviso de XMP/DOCP desligado volta a aparecer
- Tela cheia de verdade: o conteúdo escala e centraliza em monitor grande, em vez de ficar preso no canto

## 11.2 — 20/12/2026

- **Ícones reais dos 60 apps** na tela Instalar Apps (PNG oficial de cada programa, embutido no exe)
- Menu lateral redesenhado, arredondado e sem o bug quadrado de pintura

## 11.1 — 20/12/2026

- Fundo quase-preto azulado sólido (preto puro ficava transparente em alguns PCs com mods de interface)
- Cantos mais arredondados, mais respiro entre os itens e detecção melhor do alerta de XMP da RAM

## 11.0 — 20/12/2026

- Visual novo: menu agrupado por assunto, Painel com alertas do que vale olhar (RAM fora da velocidade do pente, single channel, disco apertado), registro recolhido em gaveta e tela Sobre

## 10.1 — 20/12/2026

- **Correções de confiança**: histórico só registra sucesso depois de verificar o resultado de verdade, desfazer restaura o valor que você tinha antes (não um padrão chutado), limpeza sem seguir junções/symlinks e só com temporário de mais de 24h, serviço do Windows Update sempre religado (try/finally), log de erros em arquivo, confirmações antes do que é destrutivo e instância única do app

## 10.0 — primeira versão pública

Antes de publicar, troquei o nome do projeto de "Otimizador do Gabriel" pra Impulso. A versão continua 10.0 porque nenhuma anterior tinha sido publicada — até aqui era só eu usando no meu PC.

O foco dessa versão foi deixar o app pronto pra sair da minha máquina e ir pra qualquer computador:

- Tela de boas-vindas na primeira abertura, com ponto de restauração e um "Aplicar recomendados" que mostra a lista pra revisar antes de aplicar qualquer coisa
- Boost com confirmação, etapas na tela e relatório final do que foi liberado
- Histórico de tudo que foi aplicado, com desfazer item a item
- Cores da tela: perfis de vibração digital (Padrão, FPS, Filme, Vivo)
- Português com acentos em toda a interface — antes era sem, e incomodava
- Janela redimensionável, com suporte à escala do Windows e memória de tamanho
- Código aberto sob licença MIT, com checksum SHA-256 na Release pra qualquer um conferir o download

O que não mudou: grátis, sem conta, sem mensalidade, nunca desativa antivírus/UAC/HVCI e nunca esvazia a Lixeira sozinho.

## 9.0 — painel novo e categorias clicáveis

- Painel redesenhado em cartões: saúde do PC com medidor, RAM com gráfico ao vivo, disco com anel de espaço livre e o hardware detectado
- Categorias clicáveis no topo das telas de ajustes, com contador de quantos estão ativos. Antes tinha que rolar a página inteira pra chegar na próxima categoria, era bem chato
- Busca e filtro de "só recomendados" funcionando junto com a categoria escolhida

## 8.0 — a versão que cresceu

Foi a maior expansão de funções:

- Catálogo chegou a 168 ajustes (Debloat 54, Windows 100, Mouse 6, Teclado 8), todos com explicação, aviso e recomendação
- Testes: perda de pacotes com gráfico, CPS e polling do mouse, velocidade da internet, pixel morto e ghosting do monitor
- Instalar Apps: 60 programas em 11 categorias pelo winget
- Limpeza que mede o tamanho de cada categoria antes de apagar
- Inicialização com liga/desliga reversível
- Jogos: detecta Steam/Epic/GOG, lista a biblioteca da Steam e ganhou o "Preparar e jogar"
- Check-up com 14 verificações e nota de 0 a 100
- Ferramentas: exportar/importar perfil, DNS com um clique, agendar a revisão semanal

## 7.0 — visual Neon Gamer

- Identidade nova: preto, verde-água e roxo, cantos arredondados, sombras e ícones desenhados em código
- Catálogo com 98 ajustes e os avisos de efeito colateral mais claros
- As peças do PC começaram a ser desenhadas na interface (pente de RAM, GPU...)

## 6.0 — virou aplicativo de verdade

- Saiu o script, entrou um .exe em C# WinForms (.NET 8), arquivo único, sem precisar instalar nada
- 95 ajustes com interruptor, lendo o estado real do Windows

## 5.0 — detecta qualquer PC

- O app passou a detectar o hardware da máquina onde está rodando (CPU, GPU, memória, disco, monitor) em vez de assumir a configuração do meu PC. Foi aqui que comecei a pensar em compartilhar.

## 4.0 — cartões explicativos

- Os ajustes viraram cartões com explicação: o que faz, por que aplicar, qual o cuidado. É a semente do que o app é hoje.

## 3.0 — interface gráfica

- Saiu o menu de texto, entraram telas e botões.

## 2.0 — organização

- Funções de otimização e manutenção organizadas e ampliadas, ainda em script.

## 1.0 — o começo

- Um script em PowerShell juntando os ajustes que eu aplicava na mão no meu PC. Era só pra mim.
