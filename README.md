<div align="center">

# ⚡ Impulso

**Otimize, limpe, teste e entenda o seu Windows — de graça, sem conta e sem pegadinha.**

Um otimizador de Windows gratuito e de código aberto, feito em C# (WinForms, .NET 8),
em que **cada ajuste explica o que faz, avisa o efeito colateral e diz se vale a pena** —
antes de você clicar.

[![Windows](https://img.shields.io/badge/Windows-10%20%7C%2011-0078D6?style=for-the-badge&logo=windows&logoColor=white)](#-instalação)
[![.NET 8](https://img.shields.io/badge/.NET-8.0-512BD4?style=for-the-badge&logo=dotnet&logoColor=white)](#-compilação-a-partir-do-código-fonte)
[![Licença MIT](https://img.shields.io/badge/Licença-MIT-green?style=for-the-badge)](LICENSE)
[![Versão](https://img.shields.io/badge/Versão-v10.0-00C2A8?style=for-the-badge)](#-instalação)
[![Código aberto](https://img.shields.io/badge/Código-aberto-orange?style=for-the-badge&logo=github&logoColor=white)](#-segurança-e-verificação)

**168 ajustes explicados** · **60 apps via winget** · **100% gratuito** · **Sem conta** · **Sem mensalidade** · **Ajustes reversíveis**

</div>

---

## 📑 Sumário

- [Sobre](#-sobre)
- [Funcionalidades](#-funcionalidades)
- [Capturas de tela](#-capturas-de-tela)
- [Instalação](#-instalação)
- [Segurança e verificação](#-segurança-e-verificação)
- [Compilação a partir do código-fonte](#-compilação-a-partir-do-código-fonte)
- [Estrutura do projeto](#-estrutura-do-projeto)
- [Perguntas frequentes (FAQ)](#-perguntas-frequentes-faq)
- [Contribuição](#-contribuição)
- [Licença](#-licença)
- [Aviso importante](#-aviso-importante)

---

## 💡 Sobre

O **Impulso** nasceu de uma insatisfação simples: a maioria dos
"otimizadores" ou cobra mensalidade, ou exige conta, ou aplica dezenas de mudanças
no seu Windows sem explicar nenhuma — e alguns ainda desativam proteções importantes
do sistema em nome de "desempenho".

Aqui a proposta é o contrário:

- **Transparência total:** os 168 ajustes têm descrição, motivo, aviso de efeito
  colateral (quando existe) e um selo de recomendação — **RECOMENDADO**, **OPCIONAL**,
  **AVANÇADO** ou **NÃO RECOMENDO**. Inclusive há itens marcados como "não recomendo",
  para você saber o que evitar.
- **Segurança em primeiro lugar:** o app **nunca** desativa o antivírus (Microsoft
  Defender), o UAC nem o HVCI/isolamento de núcleo, e **nunca** esvazia a Lixeira
  automaticamente.
- **Reversível:** todo ajuste pode ser desfeito no próprio app; a v10 traz histórico
  de alterações com desfazer por item e a opção "Desfazer tudo".
- **Grátis de verdade:** sem conta, sem mensalidade, sem reversão dos ajustes quando
  você fecha o app e sem recursos trancados atrás de pagamento.
- **Código aberto:** qualquer pessoa pode ler, auditar e compilar o código-fonte.
  Se você não confia no executável pronto, compile o seu (veja
  [Compilação](#-compilação-a-partir-do-código-fonte)).
- **Funciona em qualquer PC:** o hardware (CPU, GPU, placa-mãe, memória, discos e
  monitor) é detectado automaticamente — nada é fixo para um computador específico.

> Criado por **Gabriel Cerquiaro Camargo**. Projeto independente, sem afiliação com
> Microsoft, NVIDIA, AMD ou Valve.

---

## ✨ Funcionalidades

### Ajustes explicados (168 no total)

| Tela | Itens | O que você encontra |
| --- | :---: | --- |
| **Debloat** | 54 | Telemetria, IA, apps e sugestões, privacidade e sistema — reduza o que o Windows faz sem você pedir. |
| **Windows** | 100 | Desempenho, jogos, rede, privacidade, aparência, IA, geral e sistema. |
| **Mouse** | 6 | Aceleração, precisão e respostas do ponteiro, explicadas uma a uma. |
| **Teclado** | 8 | Repetição, atraso e acessibilidade do teclado. |

Todos os itens têm **busca**, **filtro "só recomendados"** e **categorias clicáveis**
com contador de ativos/total. Cada cartão mostra o estado atual real do seu Windows:
ligado ou desligado, sem achismo.

### Telas do app

| Tela | O que faz |
| --- | --- |
| **Painel** | Visão geral em cartões (estilo *bento*): saúde do PC, memória RAM ao vivo, disco, hardware detectado, **Boost** e **Liberar memória**. |
| **Boost** | Limpeza rápida com etapas visíveis e relatório final do que foi liberado (temporários, caches, DNS, TRIM, Modo de Jogo e memória) — **sem tocar na Lixeira**. |
| **Manutenção** | Revisão semanal completa e reparos do Windows: DISM, SFC, CHKDSK, TRIM, ponto de restauração, Windows Update, Microsoft Store, rede, áudio, Bluetooth, Explorer, impressora e mais. |
| **Memória** | Uso de RAM ao vivo, liberar memória, automáticos (ao passar de 85% e antes de abrir um jogo conhecido) e os processos que mais consomem, com opção de fechar. |
| **Meu PC** | Hardware detectado de qualquer computador, telemetria ao vivo, checagem de segurança (Secure Boot/TPM) e relatório exportável. |
| **Limpeza** | Análise de tamanho por categoria **antes** de limpar; você escolhe o que apagar. A Lixeira nunca é tocada. |
| **Inicialização** | Programas que abrem com o Windows, com liga/desliga reversível. O antivírus é protegido e não pode ser desativado aqui. |
| **Debloat / Windows / Mouse / Teclado** | Os 168 ajustes explicados descritos acima. |
| **Jogos** | Detecta bibliotecas (Steam, Epic, GOG), lista seus jogos da Steam e tem o **"Preparar e jogar"** (libera RAM, Modo de Jogo e energia). Também aceita jogo manual (.exe) com prioridade. |
| **Instalar Apps** | **60 aplicativos em 11 categorias** instalados via `winget` (o gerenciador oficial da Microsoft): navegadores, comunicação, desenvolvimento, multimídia, jogos, utilitários e mais — com busca e seleção em lote. |
| **Testes** | Perda de pacotes (ping contínuo, %, jitter e gráfico), mouse (CPS e polling estimado), velocidade da internet e monitor (pixels mortos e ghosting em tela cheia). |
| **Check-up** | 14 verificações do seu PC com **nota de 0 a 100** e uma dica prática para cada item. |
| **Ferramentas** | Exportar/importar perfil de ajustes em arquivo, **DNS com um clique** (AdGuard, Cloudflare ou automático), agendar a revisão semanal, histórico de alterações com desfazer e "Desfazer tudo". |
| **Cores da tela** *(v10)* | Vibração digital com perfis (Padrão, FPS e Filme) para deixar as cores mais vivas — sem exagerar. |

### Novidades da v10

- Português com **acentos corretos** em toda a interface.
- **Janela redimensionável**, suporte a DPI/escala do Windows e memória de tamanho/posição.
- **Onboarding** na primeira abertura, com criação de ponto de restauração e
  **"Aplicar recomendados"** guiado (você revisa antes de aplicar).
- **Boost com etapas e relatório** final do que foi feito e liberado.
- **Histórico de alterações** com desfazer por item.
- **Cores da tela** com perfis de vibração digital.

O histórico completo está no [CHANGELOG.md](CHANGELOG.md).

---

## 📸 Capturas de tela

> 📌 **As capturas serão adicionadas em `docs/imagens/`.**
> Enquanto isso, baixe a [Release](#-instalação) e veja o app rodando — ele é
> gratuito e não exige instalação para testar.
>
> Imagens planejadas (veja as instruções em [`docs/imagens/README.md`](docs/imagens/README.md)):
>
> - `painel.png` — Painel principal com saúde do PC e hardware detectado
> - `debloat.png` — Ajustes com explicação, aviso e selo de recomendação
> - `boost.png` — Boost com etapas e relatório final
> - `testes.png` — Testes de perda de pacotes, mouse, internet e monitor
> - `instalar-apps.png` — Catálogo de apps via winget
> - `checkup.png` — Check-up com nota de 0 a 100

<!--
  Quando as imagens existirem, descomente e ajuste:

  <div align="center">
    <img src="docs/imagens/painel.png" alt="Painel do Impulso" width="800">
    <br><em>Painel: saúde do PC, memória, disco e hardware detectado.</em>
  </div>
-->

---

## ⬇️ Instalação

> Guia detalhado, passo a passo e com solução de problemas: **[docs/INSTALACAO.md](docs/INSTALACAO.md)**

### Requisitos

- Windows **10 ou 11**, 64 bits
- Permissão de **administrador** (o app pede ao abrir — veja o porquê em
  [Segurança](#-segurança-e-verificação))
- Internet apenas para a tela *Instalar Apps* (winget) e testes de rede;
  o restante funciona offline

### Passo a passo (recomendado)

1. Acesse a página de **Releases** deste repositório e baixe a versão mais recente
   (**v10.0**): o arquivo `.zip` (recomendado) ou o `.exe` avulso.
2. Se baixou o `.zip`, clique com o botão direito → **Extrair tudo**.
3. **Verifique o arquivo** comparando o SHA-256 com o `checksums.txt` da Release
   (leva 30 segundos — veja [Segurança e verificação](#-segurança-e-verificação)).
4. Execute `Impulso.exe` e aceite o pedido de administrador do Windows.
5. Na primeira abertura, siga o onboarding: crie o ponto de restauração e, se quiser,
   aplique os ajustes recomendados revisando a lista antes.

Não precisa instalar nada além disso: é um executável único, sem instalador,
sem conta e sem cadastro. Para remover, basta apagar a pasta.

### ⚠️ O Windows mostrou um aviso azul (SmartScreen). E agora?

Isso é **esperado** e não significa que o app tenha vírus. O aviso aparece porque o
executável **não tem assinatura digital paga** (um certificado custa caro para um
projeto gratuito e independente) e ainda é um programa novo, com poucos downloads.

Se você baixou **desta página oficial** e conferiu o **SHA-256**, pode prosseguir:

1. Na tela azul, clique em **"Mais informações"**.
2. Clique em **"Executar assim mesmo"**.

Nunca baixe o Impulso de sites de terceiros. Se o SHA-256 não bater
com o publicado na Release, **não execute** o arquivo. Detalhes em
[docs/SEGURANCA-VERIFICACAO.md](docs/SEGURANCA-VERIFICACAO.md).

---

## 🔒 Segurança e verificação

Um otimizador mexe em configurações do sistema — então confiança aqui não é detalhe,
é o produto. Por isso:

### ✅ O que você pode verificar

- **Código-fonte aberto:** todo o código está neste repositório. Leia, audite ou
  compile você mesmo a partir dele.
- **Checksums SHA-256:** cada Release publica um `checksums.txt`. Compare o hash do
  arquivo baixado com o publicado:

  ```powershell
  Get-FileHash .\Impulso.exe -Algorithm SHA256
  ```

  Se os códigos forem idênticos, o arquivo é exatamente o que foi publicado.
  Guia completo: [docs/SEGURANCA-VERIFICACAO.md](docs/SEGURANCA-VERIFICACAO.md).
- **Sem coleta de dados:** o app não exige conta, não envia seus dados para servidor
  nenhum e funciona offline (exceto winget e testes de rede, que você aciona).

### 🚫 O que o app NÃO faz

- ❌ **Não desativa o antivírus** (Microsoft Defender) nem qualquer proteção dele.
- ❌ **Não desativa o UAC** (o aviso de permissão do Windows).
- ❌ **Não desativa o HVCI** / isolamento de núcleo (integridade de memória).
- ❌ **Não esvazia a Lixeira** automaticamente — nem no Boost, nem na Limpeza.
- ❌ **Não exige conta, mensalidade ou pagamento** para liberar funções.
- ❌ **Não reverte seus ajustes** quando você fecha o app.
- ❌ **Não instala nada escondido:** a tela de apps usa o `winget` oficial da
  Microsoft, só com o que você selecionar.

### 🔑 Por que ele pede administrador?

Porque vários ajustes e reparos (registro do sistema, DISM/SFC/CHKDSK, serviços,
inicialização de outros usuários) exigem privilégio elevado no Windows — é uma
limitação do próprio sistema, não uma escolha do app. O pedido aparece na abertura
para o app não falhar no meio de uma operação. Detalhes e como reportar
vulnerabilidades: [SECURITY.md](SECURITY.md).

> Mesmo com todos os cuidados, ajustes de sistema são de responsabilidade de quem
> aplica. Crie um ponto de restauração (o onboarding oferece isso) e leia o aviso
> de cada item antes de ligar. Todos os ajustes são reversíveis no próprio app.

---

## 🛠️ Compilação a partir do código-fonte

Prefere não confiar no executável pronto? Compile o seu. É simples:

### Requisitos

- [.NET 8 SDK](https://dotnet.microsoft.com/pt-br/download/dotnet/8.0)
- Windows 10/11 (o projeto é WinForms; compilar em outro sistema exige
  `EnableWindowsTargeting`, já configurado no projeto)

### Comandos

```powershell
# 1. Clone o repositório (ou baixe o ZIP do código em "Code > Download ZIP")
git clone <URL-DO-REPOSITORIO>
cd <PASTA-DO-REPOSITORIO>

# 2. Compile e gere o executável único (self-contained, win-x64)
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true

# O executável fica em:
# bin\Release\net8.0-windows\win-x64\publish\Impulso.exe
```

> A versão publicada nas Releases é gerada exatamente assim, a partir do código
> deste repositório. Se o seu build se comportar diferente do executável da Release,
> abra uma *issue* — isso é um bug (ou algo sério) e queremos saber.

---

## 🗂️ Estrutura do projeto

```text
.
├── README.md                  # Este arquivo
├── LICENSE                    # Licença MIT
├── SECURITY.md                # Segurança e como reportar vulnerabilidades
├── CONTRIBUTING.md            # Como contribuir
├── CODE_OF_CONDUCT.md         # Código de conduta
├── CHANGELOG.md               # Histórico de versões (v1 → v10)
├── GUIA-PUBLICACAO.md         # Guia de publicação do mantenedor
├── docs/
│   ├── INSTALACAO.md          # Instalação detalhada e solução de problemas
│   ├── SEGURANCA-VERIFICACAO.md  # Como verificar SHA-256 e o SmartScreen
│   └── imagens/               # Capturas de tela (veja o README da pasta)
└── (código-fonte .cs)         # C# WinForms (.NET 8): interface, catálogo de
                               # ajustes, telas, testes e ferramentas
```

O app é escrito em **C# com Windows Forms (.NET 8)**, sem frameworks pesados de
interface: os ícones e peças (memória, GPU etc.) são desenhados em código (GDI+),
e a detecção de hardware usa WMI — por isso ele reconhece qualquer PC.

---

## ❓ Perguntas frequentes (FAQ)

**O Impulso é realmente gratuito?**
Sim. Sem conta, sem mensalidade, sem versão "PRO" e sem reversão de ajustes.
O código é aberto sob licença MIT.

**Ele vai deixar meu PC mais rápido?**
Ele ajuda a remover o que pesa sem necessidade (telemetria, sugestões, apps em
segundo plano, inicialização cheia, caches) e a aplicar ajustes conhecidos de
desempenho e jogos. O ganho varia de PC para PC — por isso cada item explica o
que faz e o selo indica o que realmente vale a pena. Desconfie de quem promete
milagre com um clique; aqui a proposta é transparência.

**É seguro? Por que o Windows avisa ao abrir?**
O aviso do SmartScreen aparece porque o executável não tem assinatura digital
paga e é um programa novo. Baixe só da Release oficial, confira o SHA-256 e,
se preferir, compile a partir do código-fonte. Veja
[Segurança e verificação](#-segurança-e-verificação).

**Ele desativa o antivírus ou outras proteções?**
Não. Nunca. Defender, UAC e HVCI/isolamento de núcleo ficam intactos — de propósito.
Ajustes que enfraquecem a segurança aparecem, quando muito, marcados como
**NÃO RECOMENDO**, para você saber que existem e por que evitá-los.

**Posso desfazer o que apliquei?**
Sim. Cada ajuste é um liga/desliga que volta ao padrão do Windows, a v10 guarda
histórico com desfazer por item, e há o "Desfazer tudo" em Ferramentas. Além disso,
você pode exportar seu perfil de ajustes em arquivo e importar em outro PC.

**Precisa de internet?**
Não para otimizar. Internet só é usada quando você pede: instalar apps via winget,
testes de velocidade/perda de pacotes e atualizações do Windows na Manutenção.

**Funciona no meu PC/notebook?**
Se é Windows 10 ou 11, 64 bits, sim. O hardware é detectado automaticamente
(CPU, GPU NVIDIA/AMD/Intel, memória, discos e monitor) e os recursos se adaptam
ao que o seu computador tem.

**Por que ele pede permissão de administrador?**
Porque reparos e ajustes do sistema exigem esse privilégio no Windows.
Detalhes em [SECURITY.md](SECURITY.md).

**Como desinstalo?**
Apague a pasta do app. Não há instalador nem resíduos. Se quiser, antes use
"Desfazer tudo" em Ferramentas para voltar os ajustes ao padrão.

**Encontrei um bug ou tenho uma sugestão. E agora?**
Abra uma *issue* neste repositório contando o que aconteceu, sua versão do Windows
e, se possível, uma captura de tela. Veja [CONTRIBUTING.md](CONTRIBUTING.md).

---

## 🤝 Contribuição

Contribuições são bem-vindas: relatos de bug, sugestões de ajustes, correções de
texto, melhorias de código e testes em hardware diferente.

Antes de abrir um *pull request*, leia o [CONTRIBUTING.md](CONTRIBUTING.md) e o
[CODE_OF_CONDUCT.md](CODE_OF_CONDUCT.md). Regra de ouro do projeto: **nenhuma
contribuição pode desativar proteções do Windows** (Defender, UAC, HVCI) nem
esvaziar a Lixeira automaticamente.

---

## 📄 Licença

Distribuído sob a **licença MIT**. Você pode usar, copiar, modificar e redistribuir,
inclusive comercialmente, mantendo o aviso de direitos autorais. Veja [LICENSE](LICENSE).

Copyright © 2026 **Gabriel Cerquiaro Camargo**.

---

## ⚠️ Aviso importante

Este é um **projeto independente**, criado por Gabriel Cerquiaro Camargo.
Ele **não é afiliado, patrocinado nem endossado** pela Microsoft, NVIDIA, AMD ou
Valve. Windows, Microsoft Defender e winget são marcas da Microsoft; GeForce/NVIDIA
são marcas da NVIDIA; Radeon/AMD são marcas da AMD; Steam é marca da Valve.
Os nomes são citados apenas para descrever compatibilidade.

O software é fornecido "como está", sem garantias, conforme a licença MIT.
Ajustes de sistema devem ser aplicados com atenção: leia a explicação e o aviso de
cada item, mantenha um ponto de restauração e, em caso de dúvida, prefira os itens
marcados como **RECOMENDADO**.

---

<div align="center">

Feito com ⚡ por **Gabriel Cerquiaro Camargo** — gratuito e de código aberto, para sempre.

Se o app te ajudou, deixe uma ⭐ no repositório e compartilhe com quem precisa.

</div>
