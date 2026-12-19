using System.Collections.Generic;

namespace Impulso
{
    // v7: grupo (subcategoria), icone, aviso e motivo de cada ajuste
    public static class Enriquecimento
    {
        static readonly Dictionary<string, string[]> Mapa = new Dictionary<string, string[]>()
        {
            { "Telemetria no nível mínimo", new[] { "Telemetria", "escudo", "Nível zero total só existe em edições Enterprise/Education; aqui fica o mínimo.", "Menos dados enviados sem quebrar nada." } },
            { "Serviço de telemetria manual", new[] { "Telemetria", "escudo", "Algumas funções de diagnóstico podem parar de coletar relatórios.", "Corta a coleta na raiz." } },
            { "Desligar CEIP", new[] { "Telemetria", "escudo", "", "Estatística que só serve para a Microsoft." } },
            { "Sem tarefas de coleta CEIP", new[] { "Telemetria", "relogio", "Tarefas agendadas ficam desativadas até você religar aqui.", "Complementa o desligamento do CEIP." } },
            { "Telemetria do Office desligada", new[] { "Telemetria", "escudo", "Vale para Office 2016/365 instalado neste PC.", "Se você usa Office, menos coleta." } },
            { "Sem pedidos de feedback", new[] { "Telemetria", "sino", "", "Acaba com as janelinhas pedindo opinião." } },
            { "Desligar Gravador de Passos", new[] { "Telemetria", "escudo", "Programas antigos podem perder dicas de compatibilidade automáticas.", "Coleta antiga que ninguem usa." } },
            { "Desligar Copilot", new[] { "IA", "robo", "O Copilot some do Windows; o site e o app continuam acessíveis se quiser.", "Libera memória e limpa a barra." } },
            { "Remover botão do Copilot", new[] { "IA", "robo", "Só remove o ícone; o Copilot continua ativo em segundo plano.", "Visual mais limpo." } },
            { "Desligar Recall", new[] { "IA", "robo", "Em PCs sem NPU compatível, o Recall já nem roda; o ajuste fica preventivo.", "Ninguem precisa de print da tela a cada poucos segundos." } },
            { "Desligar Cortana", new[] { "IA", "robo", "Comandos de voz da Cortana param de funcionar.", "Ela já foi aposentada pela Microsoft." } },
            { "Reconhecimento de voz offline", new[] { "IA", "robo", "A ditado pode ficar menos precisa sem a nuvem.", "Sua voz não sai do PC." } },
            { "Sem recursos do consumidor", new[] { "Apps e sugestões", "vassoura", "Vale após reiniciar ou entrar de novo na conta.", "Para de instalar app patrocinado sozinho." } },
            { "Sem apps patrocinados", new[] { "Apps e sugestões", "vassoura", "Apps já instalados não são removidos, só os futuros são barrados.", "Chega de Candy Crush aparecendo do nada." } },
            { "Sem sugestões no menu Iniciar", new[] { "Apps e sugestões", "vassoura", "", "Menu Iniciar sem propaganda." } },
            { "Sem recomendações no Iniciar", new[] { "Apps e sugestões", "vassoura", "Você perde o atalho rápido para arquivos recentes no Iniciar.", "Iniciar mais limpo e privado." } },
            { "Desligar Widgets", new[] { "Apps e sugestões", "olho", "Clima e notícias somem da barra; nada mais e afetado.", "Menos distração e menos processo rodando." } },
            { "Sem Chat do Teams", new[] { "Apps e sugestões", "sino", "O Teams continua instalado e acessível pelo ícone normal.", "Ícone inútil para a maioria." } },
            { "Pesquisa sem web", new[] { "Apps e sugestões", "rede", "Resultados da internet não aparecem mais na pesquisa do Windows.", "Pesquisa mais rápida e só do seu PC." } },
            { "Bing fora da pesquisa", new[] { "Apps e sugestões", "rede", "Combine com 'Pesquisa sem web' para efeito completo.", "Sem empurrar o Bing na sua busca." } },
            { "Desligar Spotlight", new[] { "Apps e sugestões", "olho", "A tela de bloqueio volta a usar uma imagem fixa sua.", "Sem dica nem anúncio na tela de bloqueio." } },
            { "Sem dicas na tela de bloqueio", new[] { "Apps e sugestões", "olho", "", "Tela de bloqueio limpa." } },
            { "Sem notícias e interesses", new[] { "Apps e sugestões", "olho", "", "Feed de notícias só consome atenção e rede." } },
            { "Sem conteúdo sugerido nas Configurações", new[] { "Apps e sugestões", "vassoura", "", "Configurações sem propaganda." } },
            { "Sem dicas de uso do Windows", new[] { "Apps e sugestões", "sino", "", "Você já sabe usar o Windows." } },
            { "Sem sugestões da linha do tempo", new[] { "Apps e sugestões", "relogio", "", "Conteúdo sugerido que ninguem pediu." } },
            { "Sem experiências personalizadas", new[] { "Apps e sugestões", "escudo", "", "Anúncio personalizado com seus dados? Não." } },
            { "Apps em segundo plano desligados", new[] { "Privacidade", "ram", "Notificações de alguns apps da Store podem atrasar.", "Economiza RAM e bateria." } },
            { "Sem sincronizar área de transferência", new[] { "Privacidade", "nuvem", "Copiar no PC e colar no celular pela conta Microsoft para de funcionar.", "O que você cópia fica só aqui." } },
            { "Desligar Localizar Meu Dispositivo", new[] { "Privacidade", "cadeado", "Se o PC for roubado, você não consegue rastrea-lo pela conta Microsoft.", "Em desktop fixo, rastreio não faz sentido." } },
            { "Sem histórico de atividades", new[] { "Privacidade", "relogio", "O atalho de arquivos recentes em outros aparelhos para de sincronizar.", "Sua rotina não vira histórico na nuvem." } },
            { "Desligar ID de publicidade", new[] { "Privacidade", "escudo", "", "Anúncio direcionado desligado na fonte." } },
            { "Sem rastrear abertura de apps", new[] { "Privacidade", "escudo", "A lista de 'mais usados' do Iniciar para de se atualizar.", "Menos perfil de uso montado." } },
            { "Digitação sem coleta", new[] { "Privacidade", "teclado", "A previsão de texto pode ficar um pouco menos esperta.", "O que você digita e seu." } },
            { "Escrita a mão sem coleta", new[] { "Privacidade", "teclado", "", "Mesma lógica da digitação." } },
            { "Sites sem lista de idiomas", new[] { "Privacidade", "rede", "Sites podem abrir no idioma padrão em vez do seu.", "Um dado a menos para rastreamento." } },
            { "Sem dados de entrada para nuvem", new[] { "Privacidade", "nuvem", "Complementa os itens de digitação e escrita a mão.", "Fecha a torneira de dados de entrada." } },
            { "Sensores de localização restritos", new[] { "Privacidade", "cadeado", "Apps de mapa e clima podem pedir permissão de novo.", "Localização só com sua permissão." } },
            { "Desligar Game DVR", new[] { "Sistema", "gamepad", "Você perde a gravação automática de últimos segundos (Win+G continua manual).", "FPS de volta para o jogo." } },
            { "OneDrive fora da inicialização", new[] { "Sistema", "nuvem", "Arquivos do OneDrive param de sincronizar até você abrir o app manualmente.", "Se você não usa, e só peso na inicialização." } },
            { "Desligar hibernação", new[] { "Sistema", "disco", "A Inicialização Rápida do Windows também e desligada junto; o PC pode ligar um pouco mais devagar.", "Libera vários GB de uma vez." } },
            { "Energia: alto desempenho", new[] { "Desempenho", "raio", "A conta de luz sobe um pouco e o PC esquenta mais em repouso.", "CPU sempre pronta, sem engasgo ao abrir jogo." } },
            { "Efeitos visuais para desempenho", new[] { "Desempenho", "raio", "A interface fica mais seca, sem animações e sombras.", "Em PC fraco faz diferença; no seu, e gosto." } },
            { "Sem atraso na inicialização", new[] { "Desempenho", "relogio", "Tudo abre de uma vez ao ligar; pode pesar nos primeiros segundos.", "PC pronto mais rápido após o login." } },
            { "Encerrar apps travados rápido", new[] { "Desempenho", "relogio", "Programas tem menos tempo para salvar ao desligar; salve antes.", "Desligar sem ficar esperando app travado." } },
            { "Aviso de travamento mais rápido", new[] { "Desempenho", "relogio", "Apps pesados carregando podem ser marcados como travados sem estar.", "Feedback mais rápido quando algo congela." } },
            { "Prioridade do primeiro plano", new[] { "Desempenho", "chip", "Pode deixar programas em segundo plano (Discord, gravação) engasgando.", "Só para quem quer espremer FPS; teste e compare." } },
            { "SysMain em manual", new[] { "Desempenho", "ram", "Em HD mecânico, abrir programas pode ficar mais lento.", "Em SSD, o SysMain só atrapalha." } },
            { "Windows Search em manual", new[] { "Desempenho", "disco", "A busca de arquivos fica bem mais lenta sem índice.", "Só vale se você quase não usa a busca." } },
            { "Desligar Prefetch", new[] { "Desempenho", "disco", "A primeira abertura de cada programa pode ficar mais lenta.", "Em SSD o ganho e duvidoso; teste." } },
            { "Agendamento de GPU por hardware", new[] { "Desempenho", "chip", "Exige reiniciar; em drivers antigos pode causar travamentos.", "Pode reduzir latência em jogos; teste no seu PC." } },
            { "Inicialização rápida", new[] { "Desempenho", "raio", "Exige a hibernação ligada; pode atrapalhar dual boot e alguns drivers.", "Liga mais rápido, mas nem sempre compensa." } },
            { "Modo de Jogo", new[] { "Jogos", "gamepad", "Alguns jogos antigos não gostam; se der problema, desligue só nele.", "Windows focado no jogo, sem interrupção." } },
            { "Game Bar permitida", new[] { "Jogos", "gamepad", "A barra em si consome um pouco; o que rouba FPS e a gravação (Game DVR).", "Útil para ver FPS e gravar clipe manual." } },
            { "Sem drivers pelo Windows Update", new[] { "Rede", "rede", "Você fica responsável por atualizar drivers manualmente (site da NVIDIA etc.).", "Evita o Windows trocar seu driver bom por um genérico." } },
            { "Sem reinicio forçado com usuário logado", new[] { "Rede", "relogio", "A atualização fica pendente até você reiniciar; não esqueca por semanas.", "Nunca mais reiniciar no meio da partida." } },
            { "Windows Update só avisa, não instala sozinho", new[] { "Rede", "escudo", "Evite se você esquece de atualizar: correções de segurança dependem disso.", "Só para quem atualiza manualmente toda semana." } },
            { "Histórico da área de transferência", new[] { "Privacidade", "nuvem", "Senhas copiadas ficam no histórico até você limpar (Win+V).", "Muito prático no dia a dia; cuidado com senhas." } },
            { "Tema escuro nos apps", new[] { "Aparência", "olho", "", "Combina com o visual neon e cansa menos a vista." } },
            { "Tema escuro no sistema", new[] { "Aparência", "olho", "", "Barra e Iniciar escuros, do seu gosto." } },
            { "Papel de parede sem perda de qualidade", new[] { "Aparência", "olho", "Vale para o próximo papel de parede escolhido; reaplique a imagem atual.", "Seu monitor 1440p merece imagem sem compressão." } },
            { "Mostrar extensões de arquivo", new[] { "Aparência", "olho", "", "Segurança: você vê se é .exe disfarcado de foto." } },
            { "Mostrar arquivos ocultos", new[] { "Aparência", "olho", "Não apague arquivos de sistema que aparecerem.", "Útil para manutenção; cuidado ao apagar." } },
            { "Menu de contexto clássico", new[] { "Aparência", "mouse", "Reinicie o Explorer (ou o PC) para valer.", "Menu completo sem clicar em 'mostrar mais'." } },
            { "Desligar transparência", new[] { "Aparência", "olho", "", "Interface mais solida e um pouco mais leve." } },
            { "Sem animação de janelas", new[] { "Aparência", "raio", "", "Sensação de resposta imediata." } },
            { "Sem sombra nos ícones", new[] { "Aparência", "olho", "Com papel de parede claro, o texto pode ficar difícil de ler.", "Visual mais limpo na área de trabalho." } },
            { "Menu Iniciar a esquerda", new[] { "Aparência", "monitor", "", "Clássico estilo Windows 10." } },
            { "Segundos no relógio", new[] { "Aparência", "relogio", "Consome um fio de CPU a mais para atualizar a cada segundo.", "Bom para conferir horário exato." } },
            { "Barra de tarefas sem agrupar", new[] { "Aparência", "monitor", "", "Cada janela com seu botão, mais fácil de achar." } },
            { "Ocultar ícones da área de trabalho", new[] { "Aparência", "olho", "Os arquivos continuam lá, só ficam invisíveis.", "Área de trabalho limpa para o wallpaper brilhar." } },
            { "Ocultar caixa de pesquisa", new[] { "Aparência", "monitor", "A pesquisa continua acessível pelo menu Iniciar.", "Barra mais limpa." } },
            { "Ocultar Visão de Tarefas", new[] { "Aparência", "monitor", "Win+Tab continua funcionando.", "Menos ícone inútil na barra." } },
            { "Ocultar teclado virtual", new[] { "Aparência", "teclado", "", "Só faz sentido em tela sensível ao toque." } },
            { "Menus instantâneos", new[] { "Aparência", "raio", "", "Resposta imediata ao clicar." } },
            { "Arrastar sem conteúdo", new[] { "Aparência", "monitor", "Você vê só o contorno da janela ao arrastar.", "Economiza GPU em PC fraco." } },
            { "Desligar notificações toast", new[] { "Aparência", "sino", "Você pode perder avisos importantes de apps e do sistema.", "Silêncio total; use com consciência." } },
            { "Sem encaixe automático de janelas", new[] { "Aparência", "monitor", "Você perde o encaixe rápido com Win+setas? Não: só o arrastar com mouse.", "Para quem odeia janela grudando sozinha." } },
            { "Sem tela de bloqueio", new[] { "Aparência", "cadeado", "Qualquer pessoa que ligar o PC cai direto na tela de senha.", "Um clique a menos para entrar." } },
            { "Inicialização detalhada", new[] { "Sistema", "engrenagem", "", "Ajuda a diagnosticar onde o Windows demora." } },
            { "Tela azul detalhada", new[] { "Sistema", "engrenagem", "", "Informação técnica útil se der tela azul." } },
            { "Caminhos longos de arquivo", new[] { "Sistema", "disco", "Nem todo programa respeita o ajuste; alguns continuam limitados.", "Evita erro bobo com pasta profunda." } },
            { "Relógio em UTC", new[] { "Sistema", "relogio", "Sem dual boot Linux, o horário do Windows pode ficar errado.", "Só para quem usa Linux no mesmo PC." } },
            { "Aceleração de mouse desligada no sistema", new[] { "Sistema", "mouse", "Vale para a tela de login e outros usuários; faça logoff para aplicar.", "Consistencia total da mira." } },
            { "Desligar aceleração do mouse", new[] { "Mouse", "mouse", "Faça logoff ou reinicie para valer em todos os jogos. A mira vai parecer diferente nos primeiros dias.", "Essencial para FPS: mira consistente." } },
            { "Velocidade do ponteiro alta", new[] { "Mouse", "mouse", "Velocidade alta no Windows pode pular pixels; prefira ajustar o DPI do mouse.", "Melhor deixar no padrão e usar o DPI." } },
            { "Sem rastro do ponteiro", new[] { "Mouse", "mouse", "", "Rastro só atrapalha a mira." } },
            { "Rolagem de página inteira", new[] { "Mouse", "mouse", "Rolar listas longas fica impreciso.", "Bom para ler documento, ruim para o resto." } },
            { "Clique duplo rápido", new[] { "Mouse", "mouse", "Pode dificultar abrir pastas se você clica devagar.", "Resposta mais ágil para quem clica rápido." } },
            { "Trocar botões do mouse", new[] { "Mouse", "mouse", "Tudo inverte na hora, inclusive para desligar aqui.", "Para canhotos." } },
            { "Sem Teclas de Aderência", new[] { "Teclado", "teclado", "", "Nunca mais o aviso no meio da partida." } },
            { "Sem atraso de repetição", new[] { "Teclado", "teclado", "Faça logoff para aplicar. Apagar texto fica mais sensível.", "Resposta imediata ao segurar a tecla." } },
            { "Repetição na velocidade máxima", new[] { "Teclado", "teclado", "Faça logoff para aplicar. Letras duplicadas ao digitar podem aumentar.", "Bom para jogo, exige mão leve digitando." } },
            { "Num Lock ao iniciar", new[] { "Teclado", "teclado", "Em notebook sem teclado numérico, pode ativar números nas letras.", "Senha com número sem apertar Num Lock." } },
            { "Sem troca de idioma por atalho", new[] { "Teclado", "teclado", "Para trocar de idioma, use Win+Espaço ou o ícone da barra.", "Acaba o teclado mudando sozinho no jogo." } },
            { "Sem atalho do Narrador", new[] { "Teclado", "sino", "O Narrador continua acessível pelas Configurações.", "Sem voz robótica abrindo por acidente." } },
            { "Sem Teclas de Filtragem", new[] { "Teclado", "teclado", "", "Teclas rápidas não são ignoradas." } },
            { "Sem Teclas de Alternância", new[] { "Teclado", "sino", "", "Sem apito ao apertar Caps Lock." } },
        };
        static readonly Dictionary<string, string> Selos = new Dictionary<string, string>()
        {
            { "Velocidade do ponteiro alta", "NÃO RECOMENDO" },
            { "Relógio em UTC", "NÃO RECOMENDO" },
            { "Windows Search em manual", "AVANÇADO" },
            { "Desligar notificações toast", "AVANÇADO" },
        };
        static bool feito = false;
        public static void Preparar()
        {
            if (feito) return; feito = true;
            foreach (var a in Catalogo.Todos)
            {
                if (Mapa.TryGetValue(a.Nome, out var v))
                { a.Grupo = v[0]; a.Icone = v[1]; a.Aviso = v[2]; a.Motivo = v[3]; }
                else { a.Grupo = a.Categoria; }
                if (Selos.TryGetValue(a.Nome, out var s)) a.Selo = s;
            }
        }
    }
}
