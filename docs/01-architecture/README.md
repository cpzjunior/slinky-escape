| 🇺🇸 [en](README.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|

# 1. Architecture

This chapter explains **how the code is organized and why**. The goal is a structure simple
enough to follow from `Program.cs` down to the last rule, without a framework to learn first.

## The one rule: Core does not know MonoGame

```mermaid
flowchart TD
    Program --> SlinkyEscapeGame
    SlinkyEscapeGame -->|creates| Services[GameServices]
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
    subgraph Core [Core: pure C#, no MonoGame]
        EscapeRun
        Snake
        Chaser
        Pathfinder
        StageCatalog
        ShopProgress
        EventBus
    end
```

Everything in `Core/` is plain C#. It uses `System.Numerics.Vector2`, never MonoGame's
types. The arrows only point **into** Core, never out of it.

Why it matters:

- **Testable.** Movement, collisions, chasers, stars and the shop run inside unit tests, in
  milliseconds, without a window. `EscapeTests` builds tiny rooms and checks exactly what
  happens when the snake eats, bumps or gets its tail stepped on.
- **Reusable.** Story escapes and quick play use the same `EscapeRun` class; only the
  `EscapeRules` change.
- **Simulatable.** Because an escape is just C#, computer-controlled snakes can play
  hundreds of escapes per stage in seconds. That is how the stage numbers were tuned (see
  [chapter 4](../04-stages-and-shop/README.md#balance-by-simulation)).

## Folder by folder

| Folder | What lives there | Business-app equivalent |
|---|---|---|
| `Core/` | `EscapeRun`, `Snake`, `EscapeRules`, scoring, pickups, traffic, geometry | Domain |
| `Core/Arena/` | `StageMap` (the map parsed from text), `MoveGrid` (the squares the snake moves on) and `Pathfinder` (A*) | Domain |
| `Core/Chasers/` | Chaser personalities (`ChaserCatalog`) and their brain (`Chaser`) | Domain services |
| `Core/Controllers/` | The controller interface and the computer snake (`SnakeBot`) | Domain services |
| `Core/Stages/` | The stage catalog and the story progress (stars, records) | Domain (another aggregate) |
| `Core/Shop/` | Cosmetics, prices, coins and the wallet | Domain (another aggregate) |
| `Core/Simulation/` | The balance simulator | Test tooling that ships with the domain |
| `Core/Events/` | The event bus and the escape events | Domain events |
| `Scenes/` | One class per screen, the HUD, visual effects, the scene state machine | Application / controllers |
| `UI/` | The `Menu` widget used by every screen | UI components |
| `Rendering/` | Drawing primitives, the level and snake art, themes, frame capture | Infrastructure (output) |
| `Input/` | Keyboard, mouse and gamepad, and the snake controllers that read them | Infrastructure (input) |
| `Platform/` | What changes between desktop, browser and Android | MonoGame |
| `Audio/`, `Audio/Music/` | Sound effects and music synthesized in code | Infrastructure |
| `Localization/` | Translations loaded from `Content/Lang/*.json` | Infrastructure |
| `Settings/` | Preferences and quick play choices, `JsonFileStore<T>` | Infrastructure (persistence) |
| `SlinkyEscapeGame.cs` | Creates and wires everything | Composition root (`Program.cs` of an API) |

There is a single game project: layers are separated by folder and namespace, not by
assembly. That is enough for a game this size and keeps the build simple.

## One game, several platforms

`Platform/IGamePlatform.cs` lists everything that changes between systems: where the saves go,
whether the game can quit, whether it runs in a window, which controls exist.
Scenes ask it questions ("can I quit?") and never check which system they run on.

| Project | Platform class | Saves | Left out |
|---|---|---|---|
| `src/SlinkyEscape` | `DesktopPlatform` | Files | — |
| `src/SlinkyEscape.Web` | `WebPlatform` | The browser's `localStorage` | Captures, "Quit" |
| `src/SlinkyEscape.Android` | `AndroidPlatform` | Files of the app | Captures, window options |

The web and Android projects include the source files of the desktop project, instead of
referencing a library, because each one compiles against a different MonoGame package.

Touch follows the same idea: `TouchStick` turns a finger into a direction and knows nothing about snakes. Its
center is wherever the finger lands, so it works both as a swipe and as a stick that is held. The rules
already queue the turns until the next square, so a swipe can end long before the turn.

## Two coordinate systems

Core measures everything in **arena pixels**, with (0, 0) at the top-left corner of the
playing field. The arena is a grid of 32 x 16 cells of 40 pixels: 1280 x 640. The screen is
a fixed virtual area of 1280 x 720, so 80 pixels are left above the arena for the HUD.

`Rendering/ArenaLayout.cs` is the only place that knows where the arena sits on screen:

- `ArenaLayout.ToScreen` when drawing the snake, the food and the chasers;
- `ArenaLayout.ToArena` when the mouse controller turns the cursor into a direction.

Moving the arena on screen means changing one constant; the rules never notice.

## What is different from a business application

| Business application | This game | Why |
|---|---|---|
| Requests come and go | A **loop** runs 60 times per second | The world changes even when nobody presses a key |
| Async I/O everywhere | Everything is **synchronous** inside a frame | A frame must finish in about 16 ms, predictably |
| Repositories, ORMs | One JSON file per object (`JsonFileStore<T>`) | Tiny, local data: settings, story, shop |
| Services call each other | The escape **publishes events**; others react | Adding a sound never touches the rules |
| Dependency injection container | A hand-written **composition root** | Few services; explicit wiring is easier to follow |
| Random IDs and timestamps | **Seeded randomness** | The same seed replays the same escape, in tests too |

An *Entity Component System* (ECS) would pay off with thousands of similar objects. Here
there is one snake, a few chasers and a handful of cars, so a few well-named classes are
clearer.

## Patterns, and where to find them

| Pattern | Where | In one sentence |
|---|---|---|
| State machine | `Scenes/SceneManager.cs`, `EscapePhase`, `ChaserState` | One state at a time; transitions are explicit |
| Observer / event bus | `Core/Events/` | Publishers don't know their listeners |
| Strategy | `ISnakeController`: keyboard, mouse, gamepad, touch, bot | Same interface, interchangeable behaviors |
| Command | `SnakeCommand` | Controllers say where they want to go; the rules turn it into one of four directions and queue it |
| Composition root | `SlinkyEscapeGame.LoadContent` | All services are created in one place |
| Value objects / records | `EscapeRules`, `EscapeResult`, `ChaserProfile`, `SnakeLook` | Immutable data, changed with `with` |
| Data-driven rules | `StageCatalog`, `ChaserCatalog`, `ShopCatalog` | New variants are new data, not new code paths |
| Parsing data into a model | `StageMap.Parse` | A level is a block of text; a typo fails a test |
| Seeded randomness | `EscapeRun`, `Traffic`, `SnakeBot`, tests | Same seed, same result |

## Quality rules enforced by the build

They live in `Directory.Build.props` and `SlinkyEscape.csproj`:

- **Warnings are errors** (`TreatWarningsAsErrors`).
- **No implicit usings**: every file lists what it uses.
- **Nullable reference types**: the compiler flags possible `null`s.
- **Mandatory XML documentation**: a public type or member without `/// <summary>` breaks
  the build (warning `CS1591`). Private members are documented too, by convention.

Next: [2. Movement and the chase](../02-movement-and-chase/README.md)
