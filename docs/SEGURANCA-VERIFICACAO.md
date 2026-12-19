# 🔒 Segurança e Verificação — Impulso

Um otimizador altera configurações do Windows. Então a pergunta certa antes de
executar qualquer um é: **"como eu sei que este arquivo é o que o autor
publicou — e que ele não faz nada escondido?"**

Este documento responde a isso em linguagem simples, sem pedir que você confie
na palavra de ninguém.

> Voltar: [README](../README.md) · Instalação: [INSTALACAO.md](INSTALACAO.md) ·
> Política de segurança: [SECURITY.md](../SECURITY.md)

---

## 1. As três garantias verificáveis

| Garantia | Como você verifica |
| --- | --- |
| O arquivo baixado é o oficial | Comparando o **SHA-256** com o `checksums.txt` da Release (seção 2) |
| O app não faz nada escondido | Lendo o **código-fonte aberto** neste repositório — ou compilando o seu próprio executável a partir dele (seção 5) |
| O app respeita limites de segurança | Os compromissos públicos do projeto: nunca desativar antivírus/UAC/HVCI, nunca esvaziar a Lixeira (seção 4) |

## 2. Verificar o SHA-256 (passo a passo)

### O que é SHA-256, em uma frase?

É uma "impressão digital" do arquivo: um código longo calculado a partir do
conteúdo dele. Se **um único bit** do arquivo mudar, o código muda por completo.
Comparando o código do seu download com o código publicado pelo autor, você
sabe se o arquivo chegou intacto e sem adulteração.

### Como conferir

1. Baixe o arquivo (`.exe` ou `.zip`) **e** o `checksums.txt` da mesma
   **Release oficial** no GitHub.
2. Abra o `checksums.txt` no Bloco de Notas. Ele tem linhas neste formato
   (exemplo ilustrativo):

   ```text
   <código-sha256>  Impulso.exe
   <código-sha256>  Impulso-v10.zip
   ```

3. Abra o **PowerShell** na pasta do download:
   **Shift + botão direito** em um espaço vazio da pasta →
   **"Abrir janela do PowerShell aqui"** (no Windows 11, pode ser
   **"Abrir no Terminal"**).
4. Execute o comando correspondente ao arquivo baixado:

   ```powershell
   Get-FileHash .\Impulso.exe -Algorithm SHA256
   ```

   ```powershell
   Get-FileHash .\Impulso-v10.zip -Algorithm SHA256
   ```

5. O PowerShell mostra uma tabela com `Algorithm`, `Hash` e `Path`. Compare o
   valor de **Hash** com o código do `checksums.txt`:
   - **Idênticos** (maiúsculas/minúsculas não importam) → arquivo oficial e
     íntegro. Pode executar.
   - **Diferentes** → **não execute**. Apague o arquivo, baixe novamente da
     Release oficial e repita a conferência. Se continuar diferente, avise o
     autor por uma *issue* no GitHub — pode ser download corrompido ou, pior,
     uma cópia adulterada circulando.

> Dica: para não comparar 64 caracteres "no olho", copie o código do
> `checksums.txt` e use a busca (`Ctrl + F`) na janela do PowerShell, ou cole
> os dois códigos um embaixo do outro no Bloco de Notas.

## 3. Por que o SmartScreen mostra aquela tela azul?

Ao abrir o app pela primeira vez, o Windows pode exibir:

> **O Windows protegeu o seu PC** — O Microsoft Defender SmartScreen impediu a
> inicialização de um aplicativo não reconhecido.

Isso acontece por dois motivos, nenhum deles é "foi detectado um vírus":

1. **Sem assinatura digital.** Empresas pagam por um certificado que assina o
   executável e identifica o publicador. Para um projeto gratuito e
   independente, esse custo anual é alto — então a v10 é publicada sem
   assinatura, de forma transparente.
2. **Programa novo.** O SmartScreen também usa "reputação": arquivos baixados
   por muita gente, sem incidentes, param de gerar o aviso. Um app recém-
   lançado ainda não acumulou essa reputação.

### Como prosseguir com segurança

1. Confirme que baixou da **Release oficial** deste repositório.
2. Confira o **SHA-256** (seção 2). Bateu? Então o arquivo é o publicado.
3. Na tela azul, clique em **"Mais informações"**.
4. Clique em **"Executar assim mesmo"**.

Se você baixou de outro lugar ou o hash não confere, **não** clique em executar
— apague o arquivo.

### E se o antivírus alertar?

Otimizadores mexem em registro, serviços e pastas do sistema; antivírus podem
sinalizar esse *comportamento* de forma genérica (alerta por "heurística"),
ainda mais sem assinatura digital. O procedimento é o mesmo: origem oficial +
SHA-256 conferindo = arquivo é o publicado, e o código-fonte aberto permite a
qualquer pessoa auditar o que ele faz. Hash diferente = apague sem executar.

## 4. O que o app faz — e o que ele nunca faz

### O que ele faz (sempre com explicação na tela)

- Lê o estado atual dos ajustes do Windows e mostra ligado/desligado de verdade.
- Aplica/desfaz ajustes **que você acionar**, cada um com descrição, aviso de
  efeito colateral e selo de recomendação.
- Executa reparos oficiais do Windows (DISM, SFC, CHKDSK, TRIM) quando você pede.
- Limpa arquivos temporários e caches nas categorias que você selecionar.
- Instala aplicativos **selecionados por você** via `winget`, o gerenciador
  oficial da Microsoft.
- Guarda histórico local das alterações para você desfazer item a item.

### O que ele nunca faz (compromissos permanentes do projeto)

- ❌ Desativar o **antivírus** (Microsoft Defender) ou qualquer proteção dele.
- ❌ Desativar o **UAC** (o pedido de permissão de administrador).
- ❌ Desativar o **HVCI / isolamento de núcleo** (integridade de memória).
- ❌ Esvaziar a **Lixeira** automaticamente — nem no Boost, nem na Limpeza.
- ❌ Exigir **conta, mensalidade ou pagamento**; reverter ajustes ao fechar.
- ❌ Coletar ou enviar **dados pessoais**; o app não tem telemetria própria e
  funciona offline (exceto winget e testes de rede que você acionar).
- ❌ Instalar qualquer coisa **escondido** ou sem a sua seleção.

Essas regras também valem para contribuições da comunidade — veja o
[CONTRIBUTING.md](../CONTRIBUTING.md).

## 5. Não quer confiar no executável? Compile o seu

Como o código é aberto (licença MIT), você pode gerar o executável a partir do
código-fonte e usar esse, em vez do arquivo da Release. Você só precisa do
[.NET 8 SDK](https://dotnet.microsoft.com/pt-br/download/dotnet/8.0):

```powershell
git clone <URL-DO-REPOSITORIO>
cd <PASTA-DO-REPOSITORIO>
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true
```

O executável gerado fica em
`bin\Release\net8.0-windows\win-x64\publish\Impulso.exe`.
É exatamente o processo usado para gerar os arquivos das Releases.

> Observação honesta: o hash do seu build pode não ser idêntico ao da Release
> mesmo com o mesmo código (caminhos de compilação e metadados influenciam o
> binário). A garantia aqui é outra: você sabe **exatamente** qual código está
> executando, porque ele foi compilado na sua máquina.

## 6. Por que o app pede administrador?

Porque o próprio Windows exige privilégio elevado para as tarefas que um
otimizador faz: gravar ajustes do sistema, rodar DISM/SFC/CHKDSK, gerenciar
serviços e inicialização, limpar pastas do sistema e instalar apps para todos
os usuários via winget. O pedido aparece na abertura (UAC) para nenhuma operação
falhar no meio. O app usa esse privilégio apenas nas ações que você aciona na
interface. Detalhes no [SECURITY.md](../SECURITY.md).

## 7. Boas práticas ao usar qualquer otimizador (inclusive este)

1. Baixe **só da fonte oficial** e confira o **SHA-256**.
2. Crie um **ponto de restauração** antes de aplicar vários ajustes
   (o onboarding da v10 oferece isso).
3. Leia a **explicação e o aviso** de cada item; comece pelos selos
   **RECOMENDADO**.
4. Aplique em **lotes pequenos** e use o PC entre eles — assim, se algo ficar
   estranho, você sabe o que desfazer (e o histórico ajuda nisso).
5. Desconfie de promessas milagrosas e de "otimizadores" que pedem para
   desativar o antivírus. Este projeto faz o oposto, de propósito.

## 8. Encontrou um problema de segurança?

Não publique os detalhes em issue aberta. Siga o canal privado descrito no
[SECURITY.md](../SECURITY.md). Relatos de segurança têm prioridade máxima.
