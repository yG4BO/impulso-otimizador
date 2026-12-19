# 📋 Histórico de versões (Changelog)

Todas as mudanças importantes do **Impulso**, da primeira versão
até a atual. O formato segue, de forma simplificada, o
[Keep a Changelog](https://keepachangelog.com/pt-BR/1.1.0/).

---

## [10.0] — A versão compartilhável

> Nota: antes da publicação, o projeto foi renomeado de "Otimizador do Gabriel"
> para **Impulso**. A versão continua 10.0, pois nenhuma versão anterior foi
> publicada.

A v10 é a primeira versão pensada para sair do PC do autor e ir para qualquer
computador, com acabamento e confiança para compartilhar.

### Adicionado

- **Onboarding** na primeira abertura: boas-vindas, criação de ponto de
  restauração e **"Aplicar recomendados"** guiado, com revisão da lista antes
  de aplicar qualquer coisa.
- **Boost com etapas e relatório:** tela de confirmação do que será feito,
  progresso por etapa e relatório final do que foi liberado.
- **Histórico de alterações** com data e **desfazer por item**, além do
  "Desfazer tudo" já existente.
- **Cores da tela:** vibração digital com perfis (Padrão, FPS e Filme) e aviso
  de dependência do driver de vídeo.

### Melhorado

- **Português com acentos corretos** em toda a interface.
- **Janela redimensionável**, com suporte a DPI/escala do Windows (notebooks e
  monitores menores) e memória de tamanho e posição.
- Publicação como projeto de **código aberto** (licença MIT), com checksums
  SHA-256 nas Releases para verificação do download.

### Mantido (compromissos do projeto)

- Grátis, sem conta e sem mensalidade.
- Nunca desativa antivírus, UAC ou HVCI; nunca esvazia a Lixeira automaticamente.

---

## [9.0] — Painel bento e categorias clicáveis

- **Painel redesenhado** em cartões estilo *bento*: saúde do PC com medidor,
  memória com gráfico ao vivo, disco com anel de espaço livre e hardware
  detectado (CPU, GPU, placa-mãe, monitor) em qualquer PC.
- **Categorias clicáveis** (pílulas com contador de ativos/total) nas telas de
  ajustes, somando-se à busca e ao filtro "só recomendados".
- Detecção de hardware e telemetria ao vivo refinadas no Painel e em Meu PC.

## [8.0] — Testes, apps, limpeza, jogos e check-up (168 ajustes)

A maior expansão de funções do app:

- Catálogo chega a **168 ajustes** (Debloat 54, Windows 100, Mouse 6, Teclado 8),
  todos com explicação, aviso e selo de recomendação.
- **Testes:** perda de pacotes com gráfico, mouse (CPS/polling), velocidade da
  internet e monitor (pixels mortos/ghosting).
- **Instalar Apps:** 60 aplicativos em 11 categorias via `winget`, com busca e
  seleção em lote.
- **Limpeza** com análise de tamanho antes de apagar (Lixeira intocada).
- **Inicialização** com liga/desliga reversível e antivírus protegido.
- **Jogos:** detecção de bibliotecas (Steam/Epic/GOG) e "Preparar e jogar".
- **Check-up** com 14 verificações, nota de 0 a 100 e dica por item.
- **Ferramentas:** exportar/importar perfil, DNS com um clique e agendar a
  revisão semanal.
- **Manutenção e Memória** completas: revisão semanal (DISM/SFC/CHKDSK/TRIM),
  liberar memória e automáticos.

## [7.0] — Identidade Neon Gamer

- Nova identidade visual **Neon Gamer** (preto, verde-água e roxo), cantos
  arredondados, sombras e ícones vetoriais desenhados em código.
- Catálogo com **98 ajustes**, avisos de efeito colateral e selos de
  recomendação mais claros.
- Peças do PC desenhadas na interface (memória, GPU e outros componentes).

## [6.0] — Vira aplicativo (.exe) com 95 ajustes

- O projeto deixa de ser script e vira um **aplicativo executável** em
  C# WinForms (.NET 8), arquivo único, sem precisar instalar nada.
- Catálogo com **95 ajustes** ligáveis/desligáveis, lendo o estado real do
  Windows.

## [5.0] — Detecção de hardware

- O app passa a **detectar o hardware de qualquer PC** (CPU, GPU, memória,
  discos e monitor), em vez de assumir uma configuração fixa.
- Remoção de aplicativos pré-instalados com seleção (recurso que evoluiu nas
  versões seguintes para o Debloat explicado).

## [4.0] — Cards explicativos

- Ajustes apresentados em **cartões com explicação**: o que faz, por que aplicar
  e qual o cuidado — a semente do diferencial do app até hoje.

## [3.0] — Interface gráfica

- Sai o menu de texto, entra a **interface gráfica** com telas e botões.

## [2.0] — Funções organizadas

- Funções de otimização e manutenção organizadas e ampliadas, ainda em script.

## [1.0] — O começo (script PowerShell)

- Primeira versão: um **script em PowerShell** com os ajustes que o autor
  aplicava no próprio PC, reunidos em um lugar só.
