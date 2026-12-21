| 🇺🇸 [en](README.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|

# 5. Audio: sounds and music without audio files

The game ships no `.wav` or `.mp3` files. Every sound is **synthesized in code** when the
game starts and handed to MonoGame as a `SoundEffect`.

## How a sound is made

Sound is a list of numbers (*samples*), tens of thousands per second, describing how the
speaker moves. `ToneGenerator` writes those numbers:

1. **Oscillator:** a repeating wave. A *square* wave sounds buzzy (the classic arcade); a
   *triangle* wave sounds soft, closer to a flute.
2. **Pitch slide:** the frequency moves from a start to an end value. Rising sounds happy,
   falling sounds like a loss.
3. **Envelope:** how loud the sound is over time. A 4 ms rise avoids clicks; the linear
   fade-out gives the "blip".
4. **16-bit PCM:** each sample becomes a number between -32768 and 32767, the format
   MonoGame plays.

Worked example: `ToneGenerator.Generate(330f, 660f, 0.07f, Waveform.Triangle, 0.45f)` is
70 ms long, so it has `44100 x 0.07 = 3087` samples, and its pitch goes up one octave
(330 Hz to 660 Hz): a quick "gulp".

## The sounds of the escape

| Cue | Recipe | Feel |
|---|---|---|
| `Eat` | Triangle, 330 → 660 Hz, 70 ms | A gulp; its pitch rises as the hunger meter fills |
| `Special` | Triangle, 520 → 1040 Hz, 160 ms | Something unusual happened |
| `Bell` | Triangle, 1320 Hz, 450 ms | A small bell, long enough to "ring" |
| `ExitOpen` | Triangle, 392 → 1175 Hz, 500 ms | The door opens: go! |
| `Bump` | Soft square, 180 → 90 Hz | A thud, not a punishment |
| `TailCut` | Soft square, 600 → 200 Hz | A sharp "ouch" |
| `Bark` | Square, 420 → 220 Hz, 120 ms | The dog is back on the chase |
| `Countdown`, `Go` | Triangle, 440 Hz then 880 Hz | 3, 2, 1, one octave up for GO |
| `Escaped`, `Lost` | Long rise, long fall | The end of the escape |
| `Star` | Short rise, pitch up for each star | Stars appearing one by one |

The eating pitch is set when the sound plays (`AudioService.Play(cue, pitch)`), not
synthesized again: MonoGame shifts the same buffer up to one octave in either direction.

## The music

`Audio/Music/` holds a tiny synthesizer:

- `Song` and `Note` describe music as data (pitch, start, length, instrument).
- `MenuTheme` is the score: 16 bars at 104 BPM in E minor, chords Em - Em - C - B7, a
  variation ending on Am - B7, and a brighter middle section (C - D - Em - Em) without drums.
- The **bass walks** in short notes on every beat: root, fifth, octave, fifth. Those
  tiptoeing steps are the "sneaking snake" of the theme.
- `SongRenderer` turns the score into samples: lead with a light vibrato, broken chords,
  bass and a soft kick drum, then a gentle low-pass filter.

### Rules that keep it pleasant for hours

| Rule | Why | Checked by |
|---|---|---|
| Melody only on E G A B D (E minor pentatonic) | No dissonant notes over any chord | `MusicTests` |
| Nothing above G5 (784 Hz) | High pitches tire the ear | `MusicTests` |
| A complete 16-bar loop (64 beats) | The loop never stumbles | `MusicTests` |
| Every note ends inside the loop | No note is cut when the loop restarts | `MusicTests` |
| Triangle waves and a low-pass filter | Soft timbre, no harshness | — |
| Rests and a section without drums | The ear gets breaks | — |
| Peak level 0.55 | Never louder than the game | `MusicTests` (peak) |

`MusicService` loops it with fades: it plays on menus (and in the pause menu), fades out
during escapes, and resumes where it stopped.

Previous: [4. Stages, stars and the shop](../04-stages-and-shop/README.md) · Back to the [README](../../README.md)
