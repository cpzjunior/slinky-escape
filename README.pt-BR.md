| 🇺🇸 [en](README.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|

# Slinky Escape: No Cage Can Hold My Hunger

Uma cobrinha gulosa foge do terrário e sai comendo tudo pela casa, pelo quintal, pela rua e
pela cidade, enquanto o dono furioso tenta pegá-la. Um jogo casual de cobrinha feito com
MonoGame (C#/.NET): fases de história, um modo de jogo rápido com regras personalizadas e uma
loja de visuais.

Este é um **jogo didático**, feito com a skill
[create-didactic-monogame](https://github.com/cpzjunior/skills/tree/main/game-development/create-didactic-monogame):
o código é totalmente documentado, e a [documentação](#aprenda-com-o-código) explica como e
por que ele foi construído assim.

## Recursos

- **Movimento clássico de cobrinha:** a cobra anda casa a casa em quatro direções e vira na
  hora; duas teclas apertadas juntas viram para o lado esperado, e cliques rápidos entram
  numa fila, sem se perder.
- **Comer para sair:** cada fase pede uma quantidade de comida. Quando o medidor de fome
  enche, a saída abre; comer mais antes de sair vale uma estrela.
- **Perseguidores que pensam:** o dono planeja um caminho em volta dos móveis, corta a
  frente da cobra e vigia a saída aberta; o cachorro é rápido, mas para para ofegar; o agente
  da zoonoses tem uma rede comprida. Pisar na cauda custa comida.
- **Seis fases, seis novidades:** a sala (tolerante), a cozinha (gordura e bocas de fogão), o
  quintal (irrigadores, roseiras e o cachorro), a rua (trânsito), a feira (multidão) e uma
  fase secreta no escuro, onde os perseguidores usam lanternas.
- **Itens especiais:** pimenta (velocidade máxima), gelo (congela os perseguidores), escudo
  (um tempo sem batidas nem cortes de cauda) e um sino que manda todos os perseguidores para
  onde ele tocou.
- **Estrelas e recordes:** fuja, bata o tempo-alvo e seja gulosa; estrelas abrem novas fases.
- **Jogo rápido:** qualquer fase liberada, com velocidade, perseguidores, regra de batida,
  meta de comida e itens especiais à sua escolha.
- **Loja:** moedas de cada fuga compram peles, estampas, chapéus, olhos e rastros. Só visual:
  nunca muda as regras.
- **Opções:** 5 idiomas (English, Português, Español, Italiano, Deutsch); volume geral, da
  música e dos efeitos; teclado, mouse ou controle; tela cheia; 4 temas de cor; e uma chave
  para os efeitos de movimento.
- **Nenhum arquivo de mídia:** a arte é feita de formas simples, e os efeitos e a música do
  menu são sintetizados no código.

## Screenshots

> As capturas mostram o jogo em inglês; troque o idioma em **Opções**.

<table>
<tr>
<td align="center"><img src="docs/media/images/screenshot-20261222-091716.png" alt="Menu principal"><br><sub>Menu principal</sub></td>
<td align="center"><img src="docs/media/images/screenshot-20261222-091750.png" alt="Sala: o dono ainda não percebeu"><br><sub>Sala: o dono ainda não percebeu</sub></td>
<td align="center"><img src="docs/media/images/screenshot-20261222-091914.png" alt="Tela da história"><br><sub>Tela da história</sub></td>
</tr>
<tr>
<td align="center"><img src="docs/media/images/screenshot-20261222-091730.png" alt="Loja"><br><sub>Loja</sub></td>
<td align="center"><img src="docs/media/images/screenshot-20261222-091745.png" alt="Jogo rápido"><br><sub>Jogo rápido</sub></td>
<td align="center"><img src="docs/media/images/screenshot-20261222-091905.png" alt="Tela de resultado"><br><sub>Tela de resultado</sub></td>
</tr>
</table>

## Vídeos

> **Nota:** os vídeos não têm som. O MonoGame não expõe a mixagem de áudio, então o gravador do jogo (F3) captura só a imagem.

Clique numa imagem para abrir o vídeo.

<table>
<tr>
<td align="center"><a href="docs/media/videos/video-20261222-092034.mp4"><img src="docs/media/images/screenshot-20261222-091958.png" alt="História: fuga da sala"></a><br><sub>▶ História: fuga da sala</sub></td>
<td align="center"><a href="docs/media/videos/video-20261222-092129.mp4"><img src="docs/media/images/screenshot-20261222-092017.png" alt="História: a cozinha, terminando em batida"></a><br><sub>▶ História: a cozinha, terminando em batida</sub></td>
<td align="center"><a href="docs/media/videos/video-20261222-092214.mp4"><img src="docs/media/images/screenshot-20261222-092230.png" alt="Jogo rápido: o quintal, terminando em batida"></a><br><sub>▶ Jogo rápido: o quintal, terminando em batida</sub></td>
</tr>
</table>

## Requisitos

O jogo de desktop só precisa do [.NET 10 SDK](https://dotnet.microsoft.com/download). As outras
versões são opcionais:

| Versão | Projeto | MonoGame | O que instalar além do .NET |
|---|---|---|---|
| Desktop (Windows, Linux, macOS) | `src/SlinkyEscape` | DesktopGL 3.8.6.1 | Nada |
| Navegador | `src/SlinkyEscape.Web` | WebGL2 3.8.7-preview.1 (uma prévia) | Workload `wasm-tools` |
| Android 9 ou mais novo | `src/SlinkyEscape.Android` | Android 3.8.6.1 | Workload `android`, Android SDK e um JDK |

Os comandos estão em [Gerar as versões de navegador e Android](docs/03-how-to/README.pt-BR.md#gerar-as-versões-de-navegador-e-android).

## Executar

```bash
dotnet run --project src/SlinkyEscape
dotnet test
```

O primeiro build restaura as ferramentas de conteúdo do MonoGame
(`.config/dotnet-tools.json`) e compila as fontes.

## Como jogar

| | Teclado | Mouse | Controle | Toque |
|---|---|---|---|---|
| Guiar a cobra | Setas ou WASD | A cobra vai na direção do cursor | Analógico esquerdo ou direcional | Deslize o dedo em qualquer lugar |
| Menus | Setas, Enter, Esc | Passar, clicar, rodinha | Direcional, A, B | Botões na tela, ou dois toques na linha |
| Pausa | Esc ou P | — | Start | Botão no canto |
| Tela cheia | F11 ou Alt+Enter | — | — | — |
| Captura de tela | F2 | — | — | — |
| Gravar vídeo (precisa do ffmpeg) | F3 | — | — | — |

O teclado é o padrão; troque em **Opções**. Coma até o medidor de fome encher e depois
deslize para fora pela saída. Os perseguidores pegam a cobra pela cabeça; encostar no corpo
só corta a cauda, o que custa uma comida. Na primeira fase, bater nas coisas só custa um
pedaço da cauda: a cobra para e espera uma direção livre. Da segunda fase em diante, paredes,
perigos e o próprio corpo são fatais. A introdução de cada fase explica os quatro itens
especiais.

Nos builds de Debug, **F9** foge e **F10** é pega na hora, o que ajuda a explorar as fases
seguintes ([detalhes](docs/04-stages-and-shop/README.pt-BR.md#modo-debug)). Para começar de
novo, use **Apagar progresso da história** na tela da história (moedas e visuais ficam).

## Aprenda com o código

| Capítulo | O que você vai aprender |
|---|---|
| [1. Arquitetura](docs/01-architecture/README.pt-BR.md) | Camadas, a regra "o Core não conhece o MonoGame", padrões, sistemas de coordenadas |
| [2. Movimento e perseguição](docs/02-movement-and-chase/README.pt-BR.md) | Laço do jogo, movimento em grade, leitura das teclas, colisões, A*, comportamento dos perseguidores |
| [3. Receitas](docs/03-how-to/README.pt-BR.md) | Adicionar uma tela, um texto, um idioma, uma opção, uma fase, um perseguidor, um item, um som; capturar tela e vídeo; publicar |
| [4. Fases, estrelas e a loja](docs/04-stages-and-shop/README.pt-BR.md) | Fases como dados, estrelas e desbloqueios, pontuação, moedas, equilíbrio por simulação |
| [5. Áudio](docs/05-audio/README.pt-BR.md) | Como sons e música são sintetizados sem arquivos |

Regras garantidas pelo build: avisos são erros, sem usings implícitos, tipos de referência
anuláveis e **documentação XML obrigatória** em todo membro público.

## Versões

`scripts/publish.ps1` roda os testes e gera um pacote autocontido por sistema em
`artifacts/release/<versão>/` ([detalhes](docs/03-how-to/README.pt-BR.md#publicar-uma-versão)).

## Contribuição e licença

Contribuições são bem-vindas: veja [CONTRIBUTING](CONTRIBUTING.pt-BR.md). O código está sob a
[Licença MIT](LICENSE).

## Créditos

Conceito original: [Slinky Escape: No Cage Can Hold My Hunger](https://github.com/cpzjunior/project-ideas/tree/main/game-concepts/beginner/slinky-escape-no-cage-can-hold-my-hunger),
do repositório [project-ideas](https://github.com/cpzjunior/project-ideas).

Fontes: [Archivo Black](https://github.com/Omnibus-Type/ArchivoBlack) e Anonymous Pro
(Mark Simonson), ambas sob a SIL Open Font License (veja `src/SlinkyEscape/Content/Fonts`).
Música e efeitos sonoros: originais, gerados pelo código do jogo.
