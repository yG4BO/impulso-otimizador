# 📸 Capturas de tela (imagens do README)

Esta pasta guarda as capturas de tela exibidas no [README principal](../../README.md).
Por enquanto ela está vazia de propósito: as imagens devem ser capturadas da
**versão final v10** rodando, para não mostrar telas antigas.

## Imagens para colocar aqui

| Arquivo | Tela | O que deve aparecer |
| --- | --- | --- |
| `painel.png` | Painel | Saúde do PC, memória, disco, hardware detectado e botão Boost |
| `debloat.png` | Debloat (ou Windows) | Cartões de ajuste com explicação, aviso e selo de recomendação |
| `boost.png` | Boost | Etapas em andamento ou o relatório final do que foi liberado |
| `testes.png` | Testes | Perda de pacotes com gráfico (ou a tela de testes completa) |
| `instalar-apps.png` | Instalar Apps | Catálogo de aplicativos por categoria |
| `checkup.png` | Check-up | Nota de 0 a 100 e a lista de verificações |

## Como capturar

1. Abra o app na versão final e maximize a janela (ou use um tamanho grande e
   consistente em todas as capturas, por exemplo 1600×1000).
2. Use a ferramenta de captura do Windows: `Win + Shift + S` e selecione a
   janela do app — ou `Alt + Print Screen` para capturar só a janela ativa.
3. **Antes de salvar, confira se não aparece nenhum dado pessoal** na imagem
   (nome de usuário, nome do PC, pastas pessoais, notificações). Se aparecer,
   recorte ou capture de novo.
4. Salve em **PNG** com exatamente os nomes da tabela acima, nesta pasta
   (`docs/imagens/`).

## Como exibir no README depois

No `README.md` da raiz, na seção **"Capturas de tela"**, há um bloco comentado
pronto para uso. Basta remover os marcadores de comentário (`<!--` e `-->`) e
duplicar o bloco `<img ...>` para cada imagem, ajustando o nome do arquivo e a
legenda. Exemplo:

```html
<div align="center">
  <img src="docs/imagens/painel.png" alt="Painel do Impulso" width="800">
  <br><em>Painel: saúde do PC, memória, disco e hardware detectado.</em>
</div>
```

Dica: mantenha cada imagem abaixo de ~1 MB para a página carregar rápido.
Se o PNG ficar pesado, reduza a largura para 1600 px em qualquer editor de
imagens antes de enviar.
