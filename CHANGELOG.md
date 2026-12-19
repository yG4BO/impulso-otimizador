# Histórico de versões

Registro do que mudou em cada versão do Impulso, da primeira até a atual.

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
