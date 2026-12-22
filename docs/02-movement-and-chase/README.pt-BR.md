| 🇺🇸 [en](README.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|

# 2. Movimento e perseguição

Este capítulo acompanha um quadro do teclado até a tela e depois olha por dentro das regras:
como a cobra anda casa a casa, como as viradas são lidas das teclas, como funcionam as
colisões e como os perseguidores decidem para onde ir.

## A vida de um quadro

O MonoGame chama `Update` e `Draw` 60 vezes por segundo (`IsFixedTimeStep`). Um quadro de uma
fuga:

1. `InputState.Update` lê teclado, mouse e controle uma única vez.
2. `SceneManager.Update` aplica uma troca de tela pendente e atualiza a tela atual.
3. `EscapeScene.Update` pede um `SnakeCommand` ao controle e chama
   `EscapeRun.Update(deltaSeconds, command)`.
4. A fuga enfileira a virada, faz os passos da cobra que já venceram, move perseguidores,
   carros e pedestres, verifica colisões e **publica eventos** (`FoodEaten`, `TailCut`,
   `EscapeEnded`...).
5. Os assinantes da tela reagem: sons, partículas, o "+1" flutuante, a faixa de aviso.
6. `Draw` pinta a arena, a cobra, os perseguidores e o HUD na tela virtual, que depois é
   escalada para a janela.

Um quadro é limitado a 1/30 s (`EscapeRun.MaxStepSeconds`): depois de um engasgo (arrastar a
janela, um disco lento) o jogo fica lento por um instante em vez de pular para a frente.

## A cobra anda numa grade

A cobra é uma cobrinha clássica: anda uma casa por vez, em quatro direções, e vira na hora.
As casas pertencem a `MoveGrid`, que é duas vezes mais fina que o mapa da fase: cada piso de
40 pixels do mapa vira 2 x 2 casas de 20 pixels, uma grade de 64 x 32. As fases continuam
como estão, e um corredor de dois pisos tem quatro casas de largura, espaço suficiente para
dar a volta.

| Número | Valor | Onde |
|---|---|---|
| Casa | 20 px | `MoveGrid.SquareSize` |
| Velocidade | 160 px/s = 8 casas por segundo, um passo a cada 0,125 s | `EscapeRules.SnakeSpeed` |
| Com a pimenta | x 1,5 = 12 casas por segundo | `EscapeRun.PepperSpeedFactor` |
| No molhado | x 0,6 = 4,8 casas por segundo | `EscapeRules.WetSpeedFactor` |

`EscapeRun` soma o tempo dos quadros; sempre que passa de `StepSeconds` (tamanho da casa /
velocidade), a cobra dá um passo:

1. pega a próxima virada da fila, se houver;
2. olha a casa à frente: a saída aberta é fuga; parede, perigo ativo, saída fechada ou o
   corpo é batida;
3. senão anda: `Snake.Step` põe a cabeça na casa nova, a casa antiga da cabeça vira a
   primeira do corpo, e a última casa do corpo sai;
4. come o que estiver na casa nova.

`Snake` guarda as casas, cabeça primeiro. Crescer só aumenta `SegmentCount`: a cauda fica
parada por essa quantidade de passos. Encolher e cortar tiram casas da cauda, nunca abaixo de
`Snake.MinSegments` (3). A cobra começa **enrolada** na primeira casa e se desenrola atrás da
cabeça nos primeiros passos, então nunca começa dentro de uma parede.

Dois detalhes da cobrinha clássica:

- **A cabeça pode seguir a cauda de perto.** Quando a cauda está para sair, a casa dela conta
  como livre (`Snake.Occupies(square, ignoreMovingTail: true)`).
- **Na tela ela desliza.** As regras só conhecem casas inteiras, mas o desenho desliza cada
  casa de onde estava para onde está (`Snake.Interpolate`, com `EscapeRun.StepProgress` de 0
  a 1). Fica suave na tela e exato nas regras.

## Lendo as teclas

O controle só diz **para onde quer ir** (`SnakeCommand`, qualquer vetor). A fuga transforma
esse desejo numa das quatro direções com `MoveGrid.Quantize` e o coloca na fila.

O caso interessante são duas teclas juntas. Indo para baixo, o jogador aperta esquerda +
cima. "Cima" é impossível (morderia o pescoço) e "continuar descendo" ignoraria as teclas. A
única escolha que vira a cobra na hora é o eixo **atravessado** ao movimento: esquerda. Por
isso `Quantize` sempre prefere o eixo perpendicular numa diagonal; um mouse ou analógico que
aponta claramente para um lado (um eixo mais de 2,5 vezes maior que o outro) fica com esse
eixo.

Mais duas regras fazem os dedos rápidos funcionarem:

- **Uma fila de viradas.** Até duas viradas esperam os próximos passos (`MaxQueuedTurns`),
  então "cima, esquerda" apertados entre dois passos fazem as duas, uma por passo.
- **Sem volta.** Virar para trás morderia o pescoço, então é ignorado, assim como apertar a
  direção em que ela já vai.

O teclado mantém a direção enquanto a tecla está apertada, então o mesmo comando chega a cada
quadro; só uma mudança vira uma virada nova.

## Colisões

Dois tipos de coisa encontram a cobra:

- **Coisas na grade** (paredes, móveis, perigos, a saída, comida, o corpo) são verificadas
  casa a casa quando a cobra dá um passo: a próxima casa está livre?
- **Coisas que se movem livremente** (perseguidores, carros, pedestres) são círculos e
  retângulos, verificados a cada quadro contra o centro das casas da cabeça e do corpo, com
  raio de 9 pixels.

Círculo com círculo: a distância entre os centros é menor que a soma dos raios. Círculo com
retângulo: prende o centro dentro do retângulo para achar o ponto mais próximo
(`Geometry.ClosestPointOnRect`) e compara essa distância com o raio.

### Por que nada é pulado

A cobra pula uma casa inteira por passo, mas toda casa em que ela entra é verificada antes,
então ela nunca atravessa uma parede. As coisas que se movem são verificadas a cada quadro:
carros a 210 px/s andam 7 px por quadro limitado, menos da metade dos seus 30 px de largura,
então não atravessam a cobra entre duas verificações. Não precisa de sub-passos.

### O que uma batida faz

`EscapeRules.CrashesAreFatal` decide:

- **Fatal** (da cozinha em diante): a fuga acaba com `EndCause.Crashed`.
- **Tolerante** (a sala): a cobra **para**, perde `CrashPenaltySegments` (3) e uma comida, e
  pisca por 1,2 s, período em que batidas e cortes de cauda são ignorados. Um "?" sobre a
  cabeça mostra que ela espera: qualquer direção livre a faz andar de novo
  (`EscapeRun.IsStopped`).

O **escudo** transforma qualquer batida numa parada inofensiva, sem perder nada, por 5 s.

<table>
<tr>
<td align="center"><a href="../media/videos/video-20261222-092129.mp4"><img src="../media/images/screenshot-20261222-092017.png" alt="História: a cozinha, terminando em batida"></a><br><sub>▶ História: a cozinha, terminando em batida</sub></td>
</tr>
</table>

### Piso engordurado

Num piso escorregadio a cobra **não consegue virar**: as viradas da fila esperam até ela sair
deslizando. É fácil de ver e de planejar, e combina com o chão de uma cozinha.

<table>
<tr>
<td align="center"><img src="../media/images/screenshot-20261222-092017.png" alt="Cozinha: piso engordurado (azul-claro) e bocas de fogão"><br><sub>Cozinha: piso engordurado (azul-claro) e bocas de fogão</sub></td>
</tr>
</table>

## Os perseguidores

Um `Chaser` é uma pequena máquina de estados (`ChaserState`): **Waiting** (esperando) até o
atraso da fase, depois **Chasing** (perseguindo); o cachorro passa para **Resting**
(descansando) a cada poucos segundos; o sino manda todos para **Distracted** (distraídos). O
gelo os congela (`Chaser.Freeze`): um perseguidor congelado não anda, não pega e não pisa na
cauda.

### Planejando uma rota: A*

A fase é uma grade, então as rotas são planejadas piso a piso com A*
(`Core/Arena/Pathfinder.cs`). Ele explora os pisos em ordem de *distância já andada + palpite
em linha reta do que falta*, então vai primeiro na direção do objetivo e só se espalha em
volta dos obstáculos. Movimentos na diagonal custam √2 e não podem se espremer entre dois
cantos bloqueados. O palpite ("distância octil") nunca superestima, então a rota é sempre a
mais curta.

Uma rota de piso em piso faz zigue-zague, então o perseguidor olha adiante e anda em linha
reta até o **piso mais distante que consegue ver** (`Pathfinder.HasClearLine`). Parece alguém
contornando os móveis, não um robô numa grade.

### Tempo de reação e mira: o que o deixa vencível

Um perseguidor que soubesse onde a cobra vai estar e reagisse na hora seria imbatível. Dois
números o deixam humano:

| Ajuste | Onde | Efeito |
|---|---|---|
| `RepathSeconds` | `ChaserProfile` | Só replaneja a cada 0,25 a 0,45 s: o tempo de reação |
| `ChaserAimError` | `EscapeRules` (por fase) | Cada plano mira num ponto aleatório até essa quantidade de pixels de distância |

Além disso, as personalidades são diferentes:

| Perseguidor | Velocidade (x cobra) | Alcance | Comportamento |
|---|---|---|---|
| Dono | 0,62 | +6 px | Mira 70 px à frente da cabeça para cortar a frente; com a saída aberta e a cobra longe, fica entre as duas |
| Cachorro | 0,78 | +2 px | Direto na cabeça; descansa 3 s a cada 5 s de corrida |
| Agente | 0,55 | +22 px (a rede) | Lento, intercepta e vigia a saída |

Exemplo, sala de estar: o dono anda a `150 x 0,62 x 0,8` (fator da fase) ≈ 74 px/s, metade da
velocidade da cobra. Na feira: `160 x 0,62 x 1,0` ≈ 99 px/s.

### Vigiando a saída

Quando a saída abre e a cobra está a mais de 200 px, o dono mira num ponto a 35% do caminho
entre a saída e a cobra: ele fica **entre** as duas. A cobra precisa atraí-lo para longe ou
contorná-lo, e esse é o clímax de toda fase.

<table>
<tr>
<td align="center"><img src="../media/images/screenshot-20261222-091958.png" alt="Fuga pela saída, com o dono logo atrás"><br><sub>Fuga pela saída, com o dono logo atrás</sub></td>
</tr>
</table>

### O justo é justo

A água (irrigadores, canais do esgoto) deixa os perseguidores tão lentos quanto a cobra, e
eles esperam no meio-fio quando vem um carro (`Traffic.IsBusy`). Regras que só prejudicam o
jogador parecem trapaça.

### Lanternas no escuro

O esgoto é escuro (`EscapeRules.VisionRadius`): o jogador só enxerga 90 px em volta da cabeça,
cerca de meio segundo de movimento. O dono e o agente carregam lanternas (`FlashlightRange`,
280 px), então os fachos avisam de onde eles vêm.

`Core/Arena/LightCone.cs` traça cada facho como um leque de 41 raios que param na primeira
parede, então a luz nunca vaza para o túnel ao lado. `Renderer.DrawDarkness` enche uma imagem
separada de preto, apaga essa imagem onde há luz e a coloca sobre a arena. Desenhar uma "imagem
escura com um furo" por luz não funcionaria: cada uma escureceria o furo das outras.

A luz serve só para os olhos do jogador: o perseguidor sabe onde a cobra está com ou sem ela,
então os números de equilíbrio não dependem das lanternas.

## Eventos, e por que alguns têm intervalo mínimo

A fuga nunca toca um som nem desenha uma partícula; ela publica eventos e a tela reage.
Alguns contatos duram muitos quadros: um perseguidor parado sobre a cauda encosta nela 60
vezes por segundo. Sem uma pausa, um passo cortaria a cobra inteira. Por isso cada
perseguidor espera 1,2 s (`TailCooldown`) antes de cortar de novo, os carros esperam 0,6 s, e
uma batida não fatal deixa a cobra imune por 1,2 s.

Anterior: [1. Arquitetura](../01-architecture/README.pt-BR.md) · Próximo: [3. Receitas](../03-how-to/README.pt-BR.md)
