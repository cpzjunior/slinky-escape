| 🇺🇸 [en](README.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|

# 5. Áudio: sons e música sem arquivos de áudio

O jogo não traz nenhum arquivo `.wav` ou `.mp3`. Todo som é **sintetizado no código** quando o
jogo abre e entregue ao MonoGame como um `SoundEffect`.

## Como um som é feito

Som é uma lista de números (*amostras*), dezenas de milhares por segundo, que descrevem como
o alto-falante se mexe. `ToneGenerator` escreve esses números:

1. **Oscilador:** uma onda que se repete. A onda *quadrada* soa áspera (o fliperama
   clássico); a *triangular* soa suave, mais perto de uma flauta.
2. **Deslize de altura:** a frequência vai de um valor inicial a um final. Subindo soa alegre;
   descendo soa como uma perda.
3. **Envelope:** o volume ao longo do tempo. Uma subida de 4 ms evita estalos; o desvanecer
   linear dá o "blip".
4. **PCM de 16 bits:** cada amostra vira um número entre -32768 e 32767, o formato que o
   MonoGame toca.

Exemplo: `ToneGenerator.Generate(330f, 660f, 0.07f, Waveform.Triangle, 0.45f)` dura 70 ms,
então tem `44100 x 0,07 = 3087` amostras, e sua altura sobe uma oitava (de 330 Hz a 660 Hz):
um "gulp" rápido.

## Os sons da fuga

| Som | Receita | Sensação |
|---|---|---|
| `Eat` | Triangular, 330 → 660 Hz, 70 ms | Um gole; a altura sobe conforme o medidor de fome enche |
| `Special` | Triangular, 520 → 1040 Hz, 160 ms | Aconteceu algo diferente |
| `Bell` | Triangular, 1320 Hz, 450 ms | Um sininho, longo o bastante para "tocar" |
| `ExitOpen` | Triangular, 392 → 1175 Hz, 500 ms | A porta abriu: vai! |
| `Bump` | Quadrada suave, 180 → 90 Hz | Uma pancada, não um castigo |
| `TailCut` | Quadrada suave, 600 → 200 Hz | Um "ai!" agudo |
| `Bark` | Quadrada, 420 → 220 Hz, 120 ms | O cachorro voltou à caçada |
| `Countdown`, `Go` | Triangular, 440 Hz e depois 880 Hz | 3, 2, 1, uma oitava acima no VAI |
| `Escaped`, `Lost` | Subida longa, descida longa | O fim da fuga |
| `Star` | Subida curta, mais aguda a cada estrela | Estrelas aparecendo uma a uma |

A altura do som de comer é definida na hora de tocar (`AudioService.Play(cue, pitch)`), sem
sintetizar de novo: o MonoGame desloca o mesmo buffer até uma oitava para cima ou para baixo.

## A música

`Audio/Music/` tem um sintetizador minúsculo:

- `Song` e `Note` descrevem a música como dados (altura, início, duração, instrumento).
- `MenuTheme` é a partitura: 16 compassos a 104 BPM em mi menor, acordes Em - Em - C - B7,
  uma variação terminando em Am - B7 e uma seção do meio mais clara (C - D - Em - Em) sem
  bateria.
- O **baixo caminha** em notas curtas a cada tempo: fundamental, quinta, oitava, quinta. Esses
  passinhos na ponta dos pés são a "cobra sorrateira" do tema.
- `SongRenderer` transforma a partitura em amostras: melodia com um vibrato leve, acordes
  quebrados, baixo e um bumbo suave, e depois um filtro passa-baixa delicado.

### Regras que a deixam agradável por horas

| Regra | Por quê | Conferido por |
|---|---|---|
| Melodia só em E G A B D (pentatônica de mi menor) | Nenhuma nota dissonante sobre nenhum acorde | `MusicTests` |
| Nada acima de G5 (784 Hz) | Sons agudos cansam o ouvido | `MusicTests` |
| Um loop completo de 16 compassos (64 tempos) | O loop nunca tropeça | `MusicTests` |
| Toda nota termina dentro do loop | Nenhuma nota é cortada quando o loop recomeça | `MusicTests` |
| Ondas triangulares e filtro passa-baixa | Timbre suave, sem aspereza | — |
| Pausas e uma seção sem bateria | O ouvido descansa | — |
| Pico em 0,55 | Nunca mais alta que o jogo | `MusicTests` (pico) |

`MusicService` toca em loop com transições suaves: toca nos menus (e no menu de pausa), some
durante as fugas e volta de onde parou.

Anterior: [4. Fases, estrelas e a loja](../04-stages-and-shop/README.pt-BR.md) · Voltar ao [README](../../README.pt-BR.md)
