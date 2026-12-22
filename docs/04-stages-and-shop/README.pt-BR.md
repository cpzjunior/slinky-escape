| 🇺🇸 [en](README.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|

# 4. Fases, estrelas e a loja

Este capítulo explica a progressão: o que cada fase muda, como as estrelas abrem novas fases,
como pontos e moedas são contados e como os números foram testados.

## Cada fase muda as regras

Uma fase nova não é só um mapa novo. Cada uma acrescenta uma ideia, e a primeira é bem fácil
de propósito: quem nunca jogou deve fugir na primeira tentativa.

| # | Fase | Ideia nova | Comida | Tempo-alvo | Estrelas para abrir |
|---|---|---|---|---|---|
| 1 | Sala de Estar | Só o dono, lento e atrasado. **Batidas só custam cauda** | 8 | 1:15 | 0 |
| 2 | Cozinha | Piso engordurado (não dá para virar nele), bocas de fogão que acendem a cada 5 s. **Daqui em diante, batidas são fatais** | 9 | 1:25 | 1 |
| 3 | Quintal | Irrigadores que deixam todos lentos, roseiras, **o cachorro** | 12 | 1:35 | 3 |
| 4 | A Rua | **Trânsito**: duas faixas, carros a 190 px/s | 12 | 1:40 | 5 |
| 5 | Feira | **Seis pedestres** andando pelos corredores; dono e cachorro | 14 | 1:50 | 8 |
| 6 | O Esgoto (secreta) | **Escuridão** (um brilho pequeno em volta da cabeça), **perseguidores com lanternas**, canais de água, bueiros abertos, **o agente** | 14 | 1:55 | 10 |

Tudo isso fica em `Core/Stages/StageCatalog.cs`: o mapa como texto e as regras como
`EscapeRules.Default with { ... }`. O jogo rápido usa as mesmas definições e muda as regras
com `QuickPlaySettings.ToRules`, então uma fase nova aparece no jogo rápido automaticamente.

<table>
<tr>
<td align="center"><img src="../media/images/screenshot-20261222-091914.png" alt="Tela da história"><br><sub>Tela da história</sub></td>
<td align="center"><img src="../media/images/screenshot-20261222-091745.png" alt="Jogo rápido"><br><sub>Jogo rápido</sub></td>
</tr>
</table>

### Regras de justiça

Algumas decisões não são sobre dificuldade, e sim sobre justiça:

- **A comida nunca aparece num canto apertado.** Uma célula só é usada quando as oito vizinhas
  estão livres: comida encostada na parede levaria a cobra a um beco sem saída.
- **Comida nova nunca aparece debaixo do nariz da cobra** (a menos de 110 px da cabeça), nem
  sobre o corpo, nem ao lado de um perseguidor.
- **A cobra começa virada para a direita, com espaço à frente**, e a contagem dá três
  segundos para ler a fase. Os perseguidores esperam mais 2 a 3 segundos antes de notar a
  cobra.
- **Os perigos avisam antes:** a boca de fogão pisca antes de acender.
- **Os itens especiais avisam antes de sumir:** eles piscam nos últimos dois segundos.
- **Os itens especiais se explicam:** a introdução da fase mostra os quatro, com uma linha
  cada, e comer um deles mostra o efeito numa faixa.

## Estrelas

Cada fase dá até três estrelas por fuga (`EscapeResult`):

| Estrela | Condição |
|---|---|
| Fuga | Sair |
| Rápida | Sair dentro do tempo-alvo |
| Gulosa | Sair com 3 comidas além da meta (`BonusFoodForStar`) |

A estrela gulosa é a interessante: quando a saída abre, o dono passa a vigiá-la. Ficar para
comer mais é um risco de verdade, e o HUD mostra as caixas de bônus em outra cor.

`StoryProgress` guarda as **melhores** estrelas de cada fase, então jogar de novo nunca faz
perder estrelas. As fases abrem quando o **total** atinge a exigência, o que deixa quem está
travado numa fase voltar e caprichar numa anterior. A fase secreta pede 10 das 15 estrelas
das cinco primeiras fases, duas por fase em média. O nome dela aparece desde o início; o que
espera lá dentro continua em segredo até ela abrir.

<table>
<tr>
<td align="center"><img src="../media/images/screenshot-20261222-091905.png" alt="Tela de resultado"><br><sub>Tela de resultado</sub></td>
</tr>
</table>

## A história como dados

A história é um conjunto de chaves de tradução: `intro.{Stage}` (a página antes da fase,
mostrada letra por letra na primeira vez), `stage.{Stage}.help` (o que há de novo e como
lidar), `outro.{Stage}` (uma frase depois da fuga) e as frases de captura
(`result.caught.{Chaser}`) ou de batida (`result.crash.{Cause}`). Os testes listam todas as
chaves montadas a partir de enums, então uma fase ou um perseguidor novo não sai sem os seus
textos.

<table>
<tr>
<td align="center"><img src="../media/images/screenshot-20261222-091917.png" alt="Introdução da sala"><br><sub>Introdução da sala</sub></td>
<td align="center"><img src="../media/images/screenshot-20261222-092010.png" alt="Introdução da cozinha"><br><sub>Introdução da cozinha</sub></td>
</tr>
</table>

## Pontos e moedas

`Scoring.ScoreOf` conta:

| O quê | Pontos |
|---|---|
| Cada comida até a meta | 10 |
| Cada comida além da meta | 15 |
| Cada item especial | 5 |
| Fugir | 100 |
| Cada segundo abaixo do tempo-alvo (só fugas) | 2 |
| Cada segmento do corpo no fim (só fugas) | 2 |

Exemplo: meta 10, 13 comidas, 2 especiais, fora em 50 s com tempo-alvo de 80 s, 31 segmentos
de comprimento: `10x10 + 3x15 + 2x5 + 100 + 30x2 + 31x2 = 377` pontos e três estrelas.

As moedas (`Coins.ForEscape`) são mais simples, porque pagam por jogar, não pela perfeição:
**4 por comida + 25 por fugir + 10 por estrela** daquela fuga. Até uma fuga fracassada paga a
comida que foi comida, então quem está travado continua avançando rumo ao próximo visual. O
mesmo exemplo paga `13x4 + 25 + 3x10 = 107` moedas.

## A loja

A loja vende só visuais: 9 peles, 6 estampas, 7 chapéus, 6 estilos de olhos e 5 rastros, com
um item grátis por prateleira. Eles nunca mudam as regras, então comprar não deixa uma fase
mais fácil, e os números de equilíbrio continuam valendo.

O catálogo inteiro custa **5.670 moedas**. Na simulação, um jogador médio ganha umas 70 moedas
por fuga considerando as seis fases (mais nas fases iniciais que ele repete atrás de
estrelas, menos nas difíceis). Uma fuga, com os menus, leva cerca de um minuto, então a loja
inteira leva cerca de **uma hora e meia** de jogo.
`ShopTests.The_whole_shop_takes_about_two_hours_of_play` falha se uma mudança de preço
estragar esse ritmo.

A carteira fica salva em `shop.json`, separada de `story.json`: apagar a história nunca tira
o que o jogador comprou.

<table>
<tr>
<td align="center"><img src="../media/images/screenshot-20261222-091730.png" alt="Loja"><br><sub>Loja</sub></td>
</tr>
</table>

## Equilíbrio por simulação

Como uma fuga é C# puro, `Core/Simulation/BalanceSimulator.cs` joga fugas inteiras com uma
cobra do computador (`SnakeBot`) tão rápido quanto a CPU permite. A cada casa nova, o bot
planeja uma rota até a comida mais próxima com uma busca em largura na grade de movimento,
evitando os perseguidores, os carros, os pedestres e as casas do corpo que a cauda ainda não
terá deixado, e dá o primeiro passo dela. Se esse passo não for seguro agora, ele vai para a
vizinha segura com mais espaço livre atrás, para não se enrolar num beco sem saída. Ele joga
com as mesmas regras do jogador. Três perfis representam jogadores diferentes:

| Perfil | Viradas erradas | Distância dos perseguidores | Distância dos carros | Gula |
|---|---|---|---|---|
| Fraco | 6% das casas | Distância de captura | +20 px | Sai na hora |
| Médio | 2% das casas | +15 px | +60 px | Sai na hora |
| Forte | Nunca | +30 px | +100 px | Come 1 comida a mais |

Metas: a primeira fase quase sempre vencível, até para o bot fraco; cada fase mais difícil
que a anterior; a última ainda difícil para o bot forte, porque pessoas aprendem as fases e
bots não.

Resultados com **200 fugas por fase e perfil** (taxa de fuga, média de estrelas):

| Fase | Fraco | Médio | Forte |
|---|---|---|---|
| Sala de Estar | 90% (1,79) | 99% (1,98) | 95% (1,92) |
| Cozinha | 67% (1,33) | 72% (1,44) | 73% (1,47) |
| Quintal | 43% (0,87) | 74% (1,48) | 81% (1,61) |
| A Rua | 43% (0,86) | 72% (1,45) | 83% (1,66) |
| Feira | 34% (0,69) | 62% (1,24) | 78% (1,56) |
| O Esgoto | 13% (0,26) | 43% (0,86) | 56% (1,10) |

Os números das fases foram ajustados quando a cobra ainda se movia livremente e virava com
limite. Com o movimento clássico em grade, os mesmos números deixaram a cozinha como a mais
difícil das fases iniciais e a feira bem mais difícil que a rua. Quase toda derrota ali era
captura, não batida: na grade a cobra não corta caminho na diagonal, e o dono corta. Por isso
a cozinha ganhou um dono mais lento e com mira pior (`ChaserSpeedFactor` 0,9 → 0,6,
`ChaserAimError` 55 → 100) e uma comida a menos, e a feira um pouco do mesmo (1,0 → 0,92,
35 → 42). O quintal e a rua ficaram como estavam e agora são um pouco mais fáceis do que a
posição delas na história sugere.

Depois a comida no chão passou de 3 para 5 itens (`EscapeRules.FoodOnField`), porque com 3 a
próxima ficava muitas vezes do outro lado da sala e o jogo parecia lento. As fugas ficaram de
20% a 30% mais curtas e a maioria das fases um pouco mais fácil, com as duas últimas ainda
sendo as mais difíceis. Com 6 itens a feira chegaria perto da rua. Na cozinha o bot forte mal
supera o médio: ele fica para comer uma comida a mais, e com a saída vigiada essa gula o faz
ser pego.

O que a simulação mudou durante o desenvolvimento:

- O primeiro bot jogava **pior** olhando mais longe: perto das paredes toda curva parecia
  insegura e ele escolhia a "menos ruim" às cegas. Separar perigos duros (paredes, corpo,
  carros) de perigos leves (onde um perseguidor pode estar logo) resolveu.
- Comida nos cantos causava muitas batidas na parede; a regra das oito vizinhas livres acabou
  com elas.
- A rua tinha quatro faixas e as pontas das faixas abertas até a borda da tela: quase nenhum
  bot fugia, e alguns batiam na borda invisível. Duas faixas e pontas fechadas com parede
  resolveram as duas coisas.
- No esgoto, a água só deixava a cobra lenta. Deixar todos lentos na água é mais justo e
  tornou a fase difícil em vez de impossível.
- Nos testes de jogo, o movimento livre com limite de curva pareceu pouco responsivo no
  teclado (duas teclas juntas podiam até mandar a cobra para o lado "errado" enquanto ela
  terminava uma curva larga). O jogo passou para o movimento clássico em grade, com viradas
  instantâneas e uma fila de viradas.

A escuridão do esgoto não é simulada (o bot enxerga tudo), então, para as pessoas, essa fase
é mais difícil do que a tabela diz, como uma fase secreta deve ser.

`BalanceTests` repete uma versão rápida (30 fugas) a cada `dotnet test`: a primeira fase
precisa continuar fácil para o bot fraco, o bot forte precisa vencer o fraco nas fases
seguintes, e a fase secreta precisa continuar difícil, mas possível.

## Modo debug

Nos builds de Debug (o padrão do `dotnet run`), durante uma fuga:

- **F9** foge na hora, contando a meta de comida como cumprida;
- **F10** é pega na hora.

Os dois passam pelo fim normal de uma fuga, então estrelas, moedas e desbloqueios são
registrados como sempre. É o jeito mais rápido de ver todas as fases, inclusive a secreta. Os
builds de Release não incluem essas teclas.

Anterior: [3. Receitas](../03-how-to/README.pt-BR.md) · Próximo: [5. Áudio](../05-audio/README.pt-BR.md)
