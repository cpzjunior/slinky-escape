| 🇺🇸 [en](README.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|

# 2. Movimento e perseguição

Este capítulo acompanha um quadro do teclado até a tela e depois olha por dentro das regras:
como a cobra se move e cresce, como funcionam as colisões e como os perseguidores decidem
para onde ir.

## A vida de um quadro

O MonoGame chama `Update` e `Draw` 60 vezes por segundo (`IsFixedTimeStep`). Um quadro de uma
fuga:

1. `InputState.Update` lê teclado, mouse e controle uma única vez.
2. `SceneManager.Update` aplica uma troca de tela pendente e atualiza a tela atual.
3. `EscapeScene.Update` pede um `SnakeCommand` ao controle e chama
   `EscapeRun.Update(deltaSeconds, command)`.
4. A fuga move tudo, verifica colisões e **publica eventos** (`FoodEaten`, `TailCut`,
   `EscapeEnded`...).
5. Os assinantes da tela reagem: sons, partículas, o "+1" flutuante, a faixa de aviso.
6. `Draw` pinta a arena, a cobra, os perseguidores e o HUD na tela virtual, que depois é
   escalada para a janela.

O passo é limitado a 1/30 s (`EscapeRun.MaxStepSeconds`): depois de um engasgo (arrastar a
janela, um disco lento) o jogo fica lento por um instante em vez de teletransportar a cobra
através de uma parede.

## Comandos: o controle diz o que quer

```csharp
public readonly record struct SnakeCommand(Vector2 Direction);
```

O controle só diz **para onde quer ir**. O teclado monta a direção a partir das setas, o
mouse a partir da cabeça até o cursor, o controle a partir do analógico, e o bot a partir da
sua rota. A cobra então vira para essa direção, nunca mais rápido que `EscapeRules.TurnRate`.
Todo controle obedece ao mesmo limite, e é isso que faz o bot substituir um jogador de forma
justa na simulação de equilíbrio.

## A cobra é um rastro

A cabeça sempre anda para a frente. A cada passo ela vira para o ângulo desejado no máximo
`TurnRate x dt`, pelo caminho mais curto (`Geometry.WrapAngle` mantém os ângulos em -π..π), e
depois anda `velocidade x dt` pixels.

O corpo **não** é uma lista de segmentos que perseguem uns aos outros: isso cortaria as curvas
e endireitaria a cobra aos poucos. Em vez disso, `Snake` guarda o caminho que a cabeça fez (o
*rastro*, um ponto a cada 2 pixels) e coloca um segmento a cada 14 pixels ao longo dele
(`Snake.SegmentSpacing`). Assim o corpo fica exatamente onde a cabeça passou, como um trem nos
trilhos.

- **Crescer** só aumenta `SegmentCount`. O rastro deixa de ser cortado, a cauda espera e os
  segmentos novos aparecem conforme a cabeça avança.
- **Encolher** (a pílula, uma batida) e **cortar** (cauda pisada) diminuem a contagem e
  cortam o rastro. Nunca abaixo de `Snake.MinSegments` (3).

### O raio de curva, em números

Uma cobra virando no máximo desenha um círculo de raio `velocidade / taxa de curva`:

| Situação | Velocidade | Taxa de curva | Raio |
|---|---|---|---|
| Normal | 160 px/s | 4,6 rad/s | 160 / 4,6 ≈ 35 px |
| Sala de estar | 150 px/s | 4,6 rad/s | ≈ 33 px |
| Gelo | 160 x 0,6 = 96 px/s | 4,6 x 1,25 = 5,75 rad/s | ≈ 17 px |

Uma célula tem 40 px. É por isso que os corredores têm pelo menos duas células de largura e
que a comida nunca aparece numa célula encostada na parede: um retorno precisa de uns 70 px
mais a cabeça.

### Por que o pescoço nunca morde a cabeça

Os dois segmentos logo atrás da cabeça (`Snake.NeckSegments`) são ignorados ao verificar se a
cobra se mordeu. Isso é seguro? Num círculo de raio `r`, dois pontos separados por `s` ao
longo da curva ficam a `2r · sen(s / 2r)` em linha reta. O terceiro segmento está 42 px atrás
da cabeça ao longo do rastro. Na curva mais fechada (o gelo, `r` ≈ 17 px):

`2 x 17 x sen(42 / 34) ≈ 32 px`, mais que os 21 px do raio da cabeça somado ao do corpo.

Então a cabeça não consegue encostar nele virando, e só uma volta de verdade (uma cobra
comprida dando a volta) pode morder. `SnakeTests.The_neck_never_counts_as_touching_the_head`
confere isso.

## Colisões

Tudo é um círculo (cabeça, segmentos, perseguidores, pedestres, comida) ou um retângulo
alinhado aos eixos (células, carros).

- **Círculo com círculo:** a distância entre os centros é menor que a soma dos raios.
- **Círculo com retângulo:** prende o centro dentro do retângulo para achar o ponto mais
  próximo (`Geometry.ClosestPointOnRect`) e compara essa distância com o raio.

### Precisa de sub-passos?

Um objeto que anda mais que o raio de um colisor em um passo pode atravessá-lo ("tunneling").
A cobra mais rápida é `160 x 1,45` (pimenta) `x 1,2` (jogo rápido veloz) ≈ 278 px/s. Com o
passo limitado a 1/30 s, isso dá 9,3 px por passo, menos que os 11 px do raio da cabeça. Os
carros a 210 px/s andam 7 px, menos da metade dos seus 30 px de largura. Então um passo por
quadro basta, e `EscapeRun` não precisa de sub-passos.

### O que uma batida faz

`EscapeRules.CrashesAreFatal` decide:

- **Fatal** (da cozinha em diante): a fuga acaba com `EndCause.Crashed`.
- **Tolerante** (a sala): a cobra **quica**, perde `CrashPenaltySegments` (3) e uma comida, e
  pisca por 1,2 s, período em que batidas e cortes de cauda são ignorados.

O quique espelha a direção no obstáculo, como uma bola na parede:

```
refletida = d - 2 (d · n) n
```

`d` é a direção da cobra e `n` o vetor unitário do ponto de contato até a cabeça. As paredes
empurram de volta mesmo durante o pisca-pisca: nenhuma cobra piscando atravessa um sofá.

## Os perseguidores

Um `Chaser` é uma pequena máquina de estados (`ChaserState`): **Waiting** (esperando) até o
atraso da fase, depois **Chasing** (perseguindo); o cachorro passa para **Resting**
(descansando) a cada poucos segundos; o sino manda todos para **Distracted** (distraídos).

### Planejando uma rota: A*

A fase é uma grade, então as rotas são planejadas célula a célula com A*
(`Core/Arena/Pathfinder.cs`). Ele explora as células em ordem de *distância já andada +
palpite em linha reta do que falta*, então vai primeiro na direção do objetivo e só se espalha
em volta dos obstáculos. Movimentos na diagonal custam √2 e não podem se espremer entre dois
cantos bloqueados. O palpite ("distância octil") nunca superestima, então a rota é sempre a
mais curta.

Uma rota de célula em célula faz zigue-zague, então o perseguidor olha adiante e anda em linha
reta até a **célula mais distante que consegue ver** (`Pathfinder.HasClearLine`). O resultado
parece alguém contornando os móveis, não um robô numa grade.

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

### O justo é justo

A água (irrigadores, canais do esgoto) deixa os perseguidores tão lentos quanto a cobra, e
eles esperam no meio-fio quando vem um carro (`Traffic.IsBusy`). Regras que só prejudicam o
jogador parecem trapaça.

## Eventos, e por que alguns têm intervalo mínimo

A fuga nunca toca um som nem desenha uma partícula; ela publica eventos e a tela reage.
Alguns contatos duram muitos quadros: um perseguidor parado sobre a cauda encosta nela 60
vezes por segundo. Sem uma pausa, um passo cortaria a cobra inteira. Por isso cada
perseguidor espera 1,2 s (`TailCooldown`) antes de cortar de novo, os carros esperam 0,6 s, e
uma batida não fatal deixa a cobra imune por 1,2 s.

Anterior: [1. Arquitetura](../01-architecture/README.pt-BR.md) · Próximo: [3. Receitas](../03-how-to/README.pt-BR.md)
