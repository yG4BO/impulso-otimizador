# ⬇️ Guia de Instalação — Impulso

Este guia mostra, passo a passo e sem linguagem técnica desnecessária, como
baixar, verificar e usar o **Impulso** no Windows 10 ou 11.
Não é preciso instalar nada de verdade: o app é um único arquivo executável.

> Voltar para a página principal: [README](../README.md) ·
> Verificação de segurança detalhada: [SEGURANCA-VERIFICACAO.md](SEGURANCA-VERIFICACAO.md)

---

## 1. Requisitos

| Item | Necessário |
| --- | --- |
| Sistema | Windows **10 ou 11**, 64 bits |
| Permissão | Conta de **administrador** (o Windows vai pedir ao abrir o app) |
| Espaço em disco | Espaço livre para o download e a extração do arquivo |
| Internet | **Não** é necessária para otimizar. Só para instalar apps via winget e para os testes de rede |
| Conta/cadastro | **Nenhum.** Sem conta, sem mensalidade, sem pagamento |

> Não sabe se o seu Windows é 64 bits? Aperte `Win + Pause/Break` (ou vá em
> Configurações → Sistema → Sobre) e veja "Tipo de sistema". Praticamente todos
> os PCs atuais são 64 bits.

## 2. Baixar da fonte oficial

1. Acesse a página do projeto no GitHub e clique em **Releases**
   (no lado direito da página, ou em "Releases" no topo).
2. Na versão mais recente (**v10.0**), baixe um dos arquivos:
   - **`Impulso-v10.zip`** — recomendado (menor para baixar);
   - **`Impulso.exe`** — o executável avulso, se preferir.
3. Baixe também o **`checksums.txt`** da mesma Release — ele serve para
   verificar se o arquivo chegou intacto e é o oficial (passo 4).

> ⚠️ **Baixe somente da página oficial de Releases.** Não baixe de sites de
> terceiros, grupos de mensagens ou links encurtados: versões adulteradas são
> um golpe comum contra programas gratuitos populares.

## 3. Extrair o arquivo (se baixou o .zip)

1. Abra a pasta **Downloads**.
2. Clique com o botão direito em `Impulso-v10.zip`.
3. Clique em **Extrair tudo...** e depois em **Extrair**.
4. Uma pasta nova será criada com o `Impulso.exe` dentro.

Dica: mova a pasta extraída para um lugar definitivo (por exemplo, Documentos
ou a Área de Trabalho) antes de criar atalhos, para o atalho não quebrar depois.

## 4. Verificar o arquivo (SHA-256) — recomendado

Esta conferência garante que o arquivo baixado é exatamente o publicado pelo
autor. Leva menos de um minuto:

1. Abra o `checksums.txt` baixado e veja o código ao lado do arquivo que você
   baixou.
2. Na pasta do arquivo, abra o **PowerShell**:
   segure **Shift**, clique com o botão direito em um espaço vazio da pasta e
   escolha **"Abrir janela do PowerShell aqui"**
   (no Windows 11 pode aparecer como **"Abrir no Terminal"**).
3. Digite o comando abaixo e aperte **Enter**:

   ```powershell
   Get-FileHash .\Impulso.exe -Algorithm SHA256
   ```

   Se você baixou o `.zip` e quer conferir antes de extrair, use:

   ```powershell
   Get-FileHash .\Impulso-v10.zip -Algorithm SHA256
   ```

4. Compare o código exibido na coluna **Hash** com o código do
   `checksums.txt`. Eles precisam ser **idênticos** (maiúsculas/minúsculas não
   importam).

- ✅ **Bateu:** o arquivo é o oficial. Pode executar.
- ❌ **Não bateu:** não execute. Apague o arquivo, baixe de novo da Release
  oficial e confira outra vez. Se continuar diferente, avise o autor abrindo
  uma *issue* no GitHub.

Explicação completa, com o porquê disso tudo: [SEGURANCA-VERIFICACAO.md](SEGURANCA-VERIFICACAO.md).

## 5. Executar pela primeira vez

1. Dê dois cliques em **`Impulso.exe`**.
2. Se aparecer a **tela azul do SmartScreen** ("O Windows protegeu o seu PC"),
   isso é esperado em programas novos sem assinatura digital paga:
   clique em **"Mais informações"** e depois em **"Executar assim mesmo"**.
   (Só faça isso se baixou da fonte oficial e, de preferência, conferiu o
   SHA-256. Entenda o aviso em [SEGURANCA-VERIFICACAO.md](SEGURANCA-VERIFICACAO.md).)
3. O Windows pedirá **permissão de administrador** (janela do UAC):
   clique em **Sim**. O app precisa dessa permissão para aplicar ajustes e
   reparos do sistema — veja o porquê no [SECURITY.md](../SECURITY.md).
4. Na primeira abertura, o **onboarding** guia você:
   - apresentação rápida do que o app faz;
   - criação de um **ponto de restauração** (recomendado: é a sua rede de
     segurança para voltar atrás);
   - opção **"Aplicar recomendados"**, que lista os ajustes recomendados ainda
     não ativos para você **revisar antes** de aplicar qualquer coisa.

Pronto. A partir daí, explore as telas pelo menu lateral. Cada ajuste explica o
que faz e mostra um selo (RECOMENDADO, OPCIONAL, AVANÇADO ou NÃO RECOMENDO) —
na dúvida, fique nos recomendados.

## 6. Criar um atalho (opcional)

1. Clique com o botão direito em `Impulso.exe`.
2. Escolha **Enviar para → Área de trabalho (criar atalho)**
   (no Windows 11: **Mostrar mais opções → Enviar para → Área de trabalho**).

## 7. Atualizar para uma nova versão

1. Baixe a nova versão na página de **Releases** e confira o SHA-256.
2. Feche o app, se estiver aberto.
3. Substitua o `Impulso.exe` antigo pelo novo (ou extraia o novo
   `.zip` por cima da pasta).

Seus ajustes do Windows não são perdidos na atualização: eles vivem no próprio
Windows, e o app lê o estado atual ao abrir. Se você exportou um perfil em
**Ferramentas**, pode importá-lo na nova versão.

## 8. Desinstalar

Não há instalador, então não há o que desinstalar no Painel de Controle:

1. (Opcional, recomendado) Abra o app, vá em **Ferramentas** e use
   **"Desfazer tudo"** se quiser voltar todos os ajustes ao padrão do Windows.
2. Apague a pasta do app e o atalho, se tiver criado.

## 9. Problemas comuns

**"O Windows protegeu o seu PC" (tela azul).**
É o SmartScreen, por falta de assinatura digital paga. Confira a origem e o
SHA-256; depois, "Mais informações" → "Executar assim mesmo".
Detalhes: [SEGURANCA-VERIFICACAO.md](SEGURANCA-VERIFICACAO.md).

**O antivírus reclamou do arquivo.**
Programas que mexem em configurações do sistema às vezes geram alerta genérico
("heurística") em antivírus, principalmente sem assinatura digital. Confira se
o SHA-256 bate com o oficial e se você baixou da Release. Se bater, o arquivo é
o publicado; o código-fonte é aberto e pode ser auditado. Se **não** bater,
apague o arquivo imediatamente.

**"Este aplicativo não pode ser executado no seu PC".**
Provavelmente seu Windows é 32 bits ou uma edição muito antiga. O app exige
Windows 10/11 de 64 bits.

**O app pede administrador toda vez. Tem como tirar?**
Não é recomendado: sem administrador, ajustes e reparos falham no meio do
caminho. O pedido é do próprio Windows (UAC) e o app nunca desativa essa
proteção.

**A tela "Instalar Apps" não funciona / winget não encontrado.**
Ela usa o `winget`, o gerenciador oficial da Microsoft, presente no Windows 11
e nas versões recentes do Windows 10. Atualize o Windows e o aplicativo
"Instalador de Aplicativo" (App Installer) na Microsoft Store e tente de novo.
Também é preciso estar conectado à internet.

**Um ajuste não ligou/desligou ou voltou sozinho.**
Algumas edições do Windows (principalmente corporativas/gerenciadas) reaplicam
políticas por cima de ajustes. Reinicie o PC e confira de novo; se persistir,
abra uma *issue* informando o nome do ajuste e sua versão do Windows.

**A janela ficou grande/pequena demais.**
A v10 tem janela redimensionável e suporte à escala do Windows: arraste as
bordas para o tamanho que preferir — o app lembra do tamanho na próxima abertura.

**Quero voltar tudo ao que era antes.**
Use o histórico com desfazer por item ou o **"Desfazer tudo"** em Ferramentas.
Se algo mais sério tiver mudado no sistema, restaure o ponto de restauração
criado no onboarding (busque "Criar um ponto de restauração" no menu Iniciar →
**Restauração do Sistema**).

---

Ainda com dúvida? Veja as perguntas frequentes no [README](../README.md#-perguntas-frequentes-faq)
ou abra uma *issue* no repositório.
