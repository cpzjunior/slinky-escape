| 🇺🇸 [en](README.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|

# 1. Arquitetura

Este capítulo explica **como o código está organizado e por quê**. O objetivo é uma
estrutura simples o bastante para seguir de `Program.cs` até a última regra, sem um framework
para aprender antes.

## A única regra: o Core não conhece o MonoGame

```mermaid
flowchart TD
    Program --> SlinkyEscapeGame
    SlinkyEscapeGame -->|cria| Services[GameServices]
    SlinkyEscapeGame --> Scenes
    Scenes --> UI
    Scenes --> Rendering
    Scenes --> Input
    Scenes --> Audio
    Scenes --> Localization
    Scenes --> Settings
    Scenes --> Core
    Input --> Core
    Rendering --> Core
    Settings --> Core
    subgraph Core [Core: C# puro, sem MonoGame]
        EscapeRun
        Snake
        Chaser
        Pathfinder
        StageCatalog
        ShopProgress
        EventBus
    end
```

Tudo em `Core/` é C# puro. Ele usa `System.Numerics.Vector2`, nunca os tipos do MonoGame. As
setas só apontam **para dentro** do Core, nunca para fora.

Por que isso importa:

- **Testável.** Movimento, colisões, perseguidores, estrelas e a loja rodam em testes de
  unidade, em milissegundos, sem janela. `EscapeTests` monta salas minúsculas e confere
  exatamente o que acontece quando a cobra come, bate ou tem a cauda pisada.
- **Reutilizável.** As fugas da história e o jogo rápido usam a mesma classe `EscapeRun`; só
  as `EscapeRules` mudam.
- **Simulável.** Como uma fuga é só C#, cobras controladas pelo computador jogam centenas de
  fugas por fase em segundos. Foi assim que os números das fases foram ajustados (veja o
  [capítulo 4](../04-stages-and-shop/README.pt-BR.md#equilíbrio-por-simulação)).

## Pasta por pasta

| Pasta | O que mora ali | Equivalente em uma aplicação comercial |
|---|---|---|
| `Core/` | `EscapeRun`, `Snake`, `EscapeRules`, pontuação, itens, trânsito, geometria | Domínio |
| `Core/Arena/` | `StageMap` (o mapa lido de texto), `MoveGrid` (as casas em que a cobra anda) e `Pathfinder` (A*) | Domínio |
| `Core/Chasers/` | Personalidades dos perseguidores (`ChaserCatalog`) e o cérebro deles (`Chaser`) | Serviços de domínio |
| `Core/Controllers/` | A interface de controle e a cobra do computador (`SnakeBot`) | Serviços de domínio |
| `Core/Stages/` | O catálogo de fases e o progresso da história (estrelas, recordes) | Domínio (outro agregado) |
| `Core/Shop/` | Visuais, preços, moedas e a carteira | Domínio (outro agregado) |
| `Core/Simulation/` | O simulador de equilíbrio | Ferramenta de teste que acompanha o domínio |
| `Core/Events/` | O barramento de eventos e os eventos da fuga | Eventos de domínio |
| `Scenes/` | Uma classe por tela, o HUD, efeitos visuais, a máquina de estados de telas | Aplicação / controllers |
| `UI/` | O componente `Menu`, usado por todas as telas | Componentes de UI |
| `Rendering/` | Primitivas de desenho, a arte das fases e da cobra, temas, captura de tela | Infraestrutura (saída) |
| `Input/` | Teclado, mouse e controle, e os controles da cobra que os leem | Infraestrutura (entrada) |
| `Platform/` | O que muda entre desktop, navegador e Android | MonoGame |
| `Audio/`, `Audio/Music/` | Efeitos sonoros e música sintetizados no código | Infraestrutura |
| `Localization/` | Traduções carregadas de `Content/Lang/*.json` | Infraestrutura |
| `Settings/` | Preferências e escolhas do jogo rápido, `JsonFileStore<T>` | Infraestrutura (persistência) |
| `SlinkyEscapeGame.cs` | Cria e conecta tudo | Composition root (o `Program.cs` de uma API) |

Há um único projeto de jogo: as camadas são separadas por pasta e namespace, não por
assembly. Isso basta para um jogo deste tamanho e mantém o build simples.

## Um jogo, várias plataformas

`Platform/IGamePlatform.cs` lista tudo o que muda entre os sistemas: onde ficam os saves, se o
jogo pode fechar, se ele roda em uma janela, quais controles existem. As cenas fazem
perguntas ("posso sair?") e nunca verificam em que sistema estão.

| Projeto | Classe de plataforma | Saves | Fica de fora |
|---|---|---|---|
| `src/SlinkyEscape` | `DesktopPlatform` | Arquivos | — |
| `src/SlinkyEscape.Web` | `WebPlatform` | `localStorage` do navegador | Capturas, "Sair" |
| `src/SlinkyEscape.Android` | `AndroidPlatform` | Arquivos do aplicativo | Capturas, opções de janela |

Os projetos web e Android incluem os arquivos do projeto de desktop, em vez de referenciar uma
biblioteca, porque cada um compila com um pacote diferente do MonoGame.

O toque segue a mesma ideia: `TouchStick` transforma um dedo em direção e não sabe nada de cobras. O
centro dele é onde o dedo encosta, então ele funciona tanto como deslize quanto como direcional segurado. As
regras já põem as curvas na fila até o próximo quadrado, então o deslize pode terminar bem antes da curva.

## Dois sistemas de coordenadas

O Core mede tudo em **pixels da arena**, com (0, 0) no canto superior esquerdo do campo. A
arena é uma grade de 32 x 16 células de 40 pixels: 1280 x 640. A tela é uma área virtual fixa
de 1280 x 720, então sobram 80 pixels acima da arena para o HUD.

`Rendering/ArenaLayout.cs` é o único lugar que sabe onde a arena fica na tela:

- `ArenaLayout.ToScreen` ao desenhar a cobra, a comida e os perseguidores;
- `ArenaLayout.ToArena` quando o controle por mouse transforma o cursor em uma direção.

Mover a arena na tela é mudar uma constante; as regras nem percebem.

## O que muda em relação a uma aplicação comercial

| Aplicação comercial | Este jogo | Por quê |
|---|---|---|
| Requisições vêm e vão | Um **laço** roda 60 vezes por segundo | O mundo muda mesmo quando ninguém aperta nada |
| I/O assíncrono por toda parte | Tudo é **síncrono** dentro de um quadro | Um quadro precisa terminar em uns 16 ms, de forma previsível |
| Repositórios, ORMs | Um arquivo JSON por objeto (`JsonFileStore<T>`) | Dados pequenos e locais: configurações, história, loja |
| Serviços chamam uns aos outros | A fuga **publica eventos**; os outros reagem | Adicionar um som nunca mexe nas regras |
| Contêiner de injeção de dependência | Um **composition root** escrito à mão | Poucos serviços; a ligação explícita é mais fácil de seguir |
| IDs e horários aleatórios | **Aleatoriedade com semente** | A mesma semente repete a mesma fuga, inclusive nos testes |

Um *Entity Component System* (ECS) compensaria com milhares de objetos parecidos. Aqui há uma
cobra, alguns perseguidores e um punhado de carros, então algumas classes bem nomeadas são
mais claras.

## Padrões, e onde encontrá-los

| Padrão | Onde | Em uma frase |
|---|---|---|
| Máquina de estados | `Scenes/SceneManager.cs`, `EscapePhase`, `ChaserState` | Um estado por vez; transições explícitas |
| Observer / barramento de eventos | `Core/Events/` | Quem publica não conhece quem escuta |
| Strategy | `ISnakeController`: teclado, mouse, controle, toque, bot | Mesma interface, comportamentos intercambiáveis |
| Command | `SnakeCommand` | O controle diz para onde quer ir; as regras transformam isso numa das quatro direções e põem na fila |
| Composition root | `SlinkyEscapeGame.LoadContent` | Todos os serviços são criados em um só lugar |
| Objetos de valor / records | `EscapeRules`, `EscapeResult`, `ChaserProfile`, `SnakeLook` | Dados imutáveis, alterados com `with` |
| Regras orientadas a dados | `StageCatalog`, `ChaserCatalog`, `ShopCatalog` | Novas variações são novos dados, não novos caminhos no código |
| Ler dados para um modelo | `StageMap.Parse` | Uma fase é um bloco de texto; um erro de digitação quebra um teste |
| Aleatoriedade com semente | `EscapeRun`, `Traffic`, `SnakeBot`, testes | Mesma semente, mesmo resultado |

## Regras de qualidade garantidas pelo build

Ficam em `Directory.Build.props` e `SlinkyEscape.csproj`:

- **Avisos são erros** (`TreatWarningsAsErrors`).
- **Sem usings implícitos**: cada arquivo lista o que usa.
- **Tipos de referência anuláveis**: o compilador aponta possíveis `null`s.
- **Documentação XML obrigatória**: um tipo ou membro público sem `/// <summary>` quebra o
  build (aviso `CS1591`). Membros privados também são documentados, por convenção.

Próximo: [2. Movimento e perseguição](../02-movement-and-chase/README.pt-BR.md)
