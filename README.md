| 🇺🇸 [en](README.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|

# Slinky Escape: No Cage Can Hold My Hunger

A greedy little snake escapes its terrarium and eats its way through the house, the backyard,
the street and the city, while its angry owner tries to catch it. A casual snake game built
with MonoGame (C#/.NET): story stages, a quick play mode with custom rules, and a cosmetics
shop.

This is a **didactic game**, built with the skill
[create-didactic-monogame](https://github.com/cpzjunior/skills/tree/main/game-development/create-didactic-monogame):
the code is fully documented, and the [documentation](#learn-from-the-code) explains how and
why it is built this way.

## Features

- **Classic snake movement:** the snake moves square by square in four directions and turns
  at once; two keys pressed together turn it the way you expect, and quick presses are
  queued, not lost.
- **Eat to get out:** every stage asks for a number of food items. Once the hunger meter is
  full, the exit opens; eating more before leaving earns a star.
- **Chasers that think:** the owner plans a route around the furniture, cuts the snake off
  and guards the open exit; the dog is fast but stops to pant; the animal catcher has a long
  net. Stepping on the tail costs food.
- **Six stages, six twists:** the living room (forgiving), the kitchen (grease and burners),
  the backyard (sprinklers, roses and the dog), the street (traffic), the street market
  (crowds) and a secret stage in the dark, where the chasers carry flashlights.
- **Special items:** hot pepper (full speed), ice cube (freezes the chasers), shield (no
  crashes or tail cuts for a while) and a bell that sends every chaser to where it rang.
- **Stars and records:** escape, beat the par time and be a glutton; stars open new stages.
- **Quick play:** any unlocked stage with your own speed, chasers, crash rule, food goal and
  special items.
- **Shop:** coins from every escape buy skins, patterns, hats, eyes and trails. Cosmetics
  only: they never change the rules.
- **Options:** 5 languages (English, Português, Español, Italiano, Deutsch); master, music
  and effects volumes; keyboard, mouse or gamepad; fullscreen; 4 color themes; a switch for
  motion effects.
- **No asset files:** art is primitive shapes, and effects and menu music are synthesized in
  code.

## Screenshots

<table>
<tr>
<td align="center"><img src="docs/media/images/screenshot-20261222-091716.png" alt="Main menu"><br><sub>Main menu</sub></td>
<td align="center"><img src="docs/media/images/screenshot-20261222-091750.png" alt="Living room: the owner has not noticed yet"><br><sub>Living room: the owner has not noticed yet</sub></td>
<td align="center"><img src="docs/media/images/screenshot-20261222-091914.png" alt="Story screen"><br><sub>Story screen</sub></td>
</tr>
<tr>
<td align="center"><img src="docs/media/images/screenshot-20261222-091730.png" alt="Shop"><br><sub>Shop</sub></td>
<td align="center"><img src="docs/media/images/screenshot-20261222-091745.png" alt="Quick play"><br><sub>Quick play</sub></td>
<td align="center"><img src="docs/media/images/screenshot-20261222-091905.png" alt="Result screen"><br><sub>Result screen</sub></td>
</tr>
</table>

## Videos

> **Note:** the videos have no sound. MonoGame does not expose the mixed audio output, so the game's recorder (F3) captures only the picture.

Click an image to open the video.

<table>
<tr>
<td align="center"><a href="docs/media/videos/video-20261222-092034.mp4"><img src="docs/media/images/screenshot-20261222-091958.png" alt="Story: escaping the living room"></a><br><sub>▶ Story: escaping the living room</sub></td>
<td align="center"><a href="docs/media/videos/video-20261222-092129.mp4"><img src="docs/media/images/screenshot-20261222-092017.png" alt="Story: the kitchen, ending in a crash"></a><br><sub>▶ Story: the kitchen, ending in a crash</sub></td>
<td align="center"><a href="docs/media/videos/video-20261222-092214.mp4"><img src="docs/media/images/screenshot-20261222-092230.png" alt="Quick play: the backyard, ending in a crash"></a><br><sub>▶ Quick play: the backyard, ending in a crash</sub></td>
</tr>
</table>

## Requirements

The desktop game only needs the [.NET 10 SDK](https://dotnet.microsoft.com/download). The other
versions are optional:

| Version | Project | MonoGame | Install besides .NET |
|---|---|---|---|
| Desktop (Windows, Linux, macOS) | `src/SlinkyEscape` | DesktopGL 3.8.6.1 | Nothing |
| Browser | `src/SlinkyEscape.Web` | WebGL2 3.8.7-preview.1 (a preview) | `wasm-tools` workload |
| Android 9 or newer | `src/SlinkyEscape.Android` | Android 3.8.6.1 | `android` workload, Android SDK and a JDK |

The commands are in [Build the browser and Android versions](docs/03-how-to/README.md#build-the-browser-and-android-versions).

## Run

```bash
dotnet run --project src/SlinkyEscape
dotnet test
```

The first build restores the MonoGame content tools (`.config/dotnet-tools.json`) and
builds the fonts.

## How to play

| | Keyboard | Mouse | Gamepad | Touch |
|---|---|---|---|---|
| Steer the snake | Arrows or WASD | The snake heads toward the cursor | Left stick or D-pad | Swipe anywhere |
| Menus | Arrows, Enter, Esc | Hover, click, wheel | D-pad, A, B | Buttons on the screen, or two taps on the row |
| Pause | Esc or P | — | Start | Button in the corner |
| Fullscreen | F11 or Alt+Enter | — | — | — |
| Screenshot | F2 | — | — | — |
| Record video (needs ffmpeg) | F3 | — | — | — |

The keyboard is the default; change it in **Options**. Eat until the hunger meter is full,
then slither out through the exit. Chasers catch the snake by its head; touching the body
only cuts the tail, which costs one food. In the first stage, bumping into things only
costs some tail: the snake stops and waits for a free direction. From the second stage on,
walls, hazards and your own body are fatal. The stage intro explains the four special items.

In Debug builds, **F9** escapes and **F10** gets caught at once, handy for exploring the
later stages ([details](docs/04-stages-and-shop/README.md#debug-mode)). To start over, use
**Reset story progress** on the story screen (coins and cosmetics are kept).

## Learn from the code

| Chapter | What you will learn |
|---|---|
| [1. Architecture](docs/01-architecture/README.md) | Layers, the "Core doesn't know MonoGame" rule, patterns, coordinate systems |
| [2. Movement and the chase](docs/02-movement-and-chase/README.md) | Game loop, grid movement, reading the keys, collisions, A* pathfinding, chaser behavior |
| [3. How-to recipes](docs/03-how-to/README.md) | Add a screen, a text, a language, an option, a stage, a chaser, an item, a sound; capture screenshots and video; publish |
| [4. Stages, stars and the shop](docs/04-stages-and-shop/README.md) | Stage design as data, stars and unlocks, scoring, coins, balance by simulation |
| [5. Audio](docs/05-audio/README.md) | How sounds and music are synthesized without files |

Rules enforced by the build: warnings are errors, no implicit usings, nullable reference
types and **mandatory XML documentation** for every public member.

## Release

`scripts/publish.ps1` runs the tests and builds a self-contained package per system in
`artifacts/release/<version>/` ([details](docs/03-how-to/README.md#publish-a-release)).

## Contributing and license

Contributions are welcome: see [CONTRIBUTING](CONTRIBUTING.md). The code is under the
[MIT License](LICENSE).

## Credits

Original concept: [Slinky Escape: No Cage Can Hold My Hunger](https://github.com/cpzjunior/project-ideas/tree/main/game-concepts/beginner/slinky-escape-no-cage-can-hold-my-hunger),
from the [project-ideas](https://github.com/cpzjunior/project-ideas) repository.

Fonts: [Archivo Black](https://github.com/Omnibus-Type/ArchivoBlack) and Anonymous Pro
(Mark Simonson), both under the SIL Open Font License (see `src/SlinkyEscape/Content/Fonts`).
Music and sound effects: original, generated by the game's code.
