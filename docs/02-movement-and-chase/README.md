| 🇺🇸 [en](README.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|

# 2. Movement and the chase

This chapter follows one frame from the keyboard to the screen, then looks inside the rules:
how the snake moves square by square, how turns are read from the keys, how collisions work
and how the chasers decide where to go.

## The life of a frame

MonoGame calls `Update` and `Draw` 60 times per second (`IsFixedTimeStep`). One frame of an
escape:

1. `InputState.Update` reads the keyboard, mouse and gamepad once.
2. `SceneManager.Update` applies a pending scene switch, then updates the current scene.
3. `EscapeScene.Update` asks the controller for a `SnakeCommand` and calls
   `EscapeRun.Update(deltaSeconds, command)`.
4. The run queues the turn, makes the snake steps that are due, moves the chasers, cars and
   pedestrians, checks collisions and **publishes events** (`FoodEaten`, `TailCut`,
   `EscapeEnded`...).
5. The scene's subscribers react: sounds, particles, floating "+1", the banner.
6. `Draw` paints the arena, the snake, the chasers and the HUD on the virtual screen, which
   is then scaled to the window.

A frame is capped at 1/30 s (`EscapeRun.MaxStepSeconds`): after a hiccup (a window drag, a
slow disk) the game slows down for a moment instead of jumping ahead.

## The snake moves on a grid

The snake is a classic snake: it moves one square at a time, in four directions, and turns
at once. The squares belong to `MoveGrid`, which is twice as fine as the level map: every
40-pixel map tile is 2 x 2 squares of 20 pixels, a grid of 64 x 32. The levels stay as they
are, and a corridor two tiles wide is four squares wide, enough room to turn around.

| Number | Value | Where |
|---|---|---|
| Square | 20 px | `MoveGrid.SquareSize` |
| Speed | 160 px/s = 8 squares per second, a step every 0.125 s | `EscapeRules.SnakeSpeed` |
| With the hot pepper | x 1.5 = 12 squares per second | `EscapeRun.PepperSpeedFactor` |
| On wet tiles | x 0.6 = 4.8 squares per second | `EscapeRules.WetSpeedFactor` |

`EscapeRun` adds up the frame time; whenever it passes `StepSeconds` (square size / speed),
the snake makes one step:

1. take the next queued turn, if there is one;
2. look at the square ahead: the open exit means escape; a wall, active hazard, closed exit
   or the body means a crash;
3. otherwise move: `Snake.Step` puts the head on the new square, the old head square becomes
   the first body square, and the last body square is dropped;
4. eat what is on the new square.

`Snake` keeps the squares, head first. Growing only raises `SegmentCount`: the tail stays
still for that many steps. Shrinking and cutting drop squares from the tail, never below
`Snake.MinSegments` (3). The snake starts **curled up** on its first square and unrolls
behind the head during the first steps, so it never starts inside a wall.

Two details from classic snake:

- **The head may follow the tail closely.** When the tail is about to move, its square counts
  as free (`Snake.Occupies(square, ignoreMovingTail: true)`).
- **It glides on screen.** The rules only know whole squares, but the drawing slides every
  square from where it was to where it is (`Snake.Interpolate`, with
  `EscapeRun.StepProgress` from 0 to 1). It looks smooth and plays exactly.

## Reading the keys

A controller only says **where it wants to go** (`SnakeCommand`, any vector). The run turns
that wish into one of the four directions with `MoveGrid.Quantize` and queues it.

The interesting case is two keys at once. Going down, the player presses left + up. "Up" is
impossible (it would bite the neck) and "keep going down" would ignore the keys. The only
choice that turns the snake at once is the axis **across** the movement: left. So
`Quantize` always prefers the perpendicular axis for a diagonal; a mouse or stick that
points clearly to one side (one axis more than 2.5 times the other) gets that axis instead.

Two more rules make fast fingers work:

- **A queue of turns.** Up to two turns wait for the next steps (`MaxQueuedTurns`), so
  "up, left" pressed between two steps does both, one per step.
- **No way back.** A turn back the way the snake came would bite the neck, so it is ignored,
  as is pressing the direction it already goes.

The keyboard holds a direction as long as the key is down, so the same command arrives every
frame; only a change becomes a new turn.

## Collisions

Two kinds of things meet the snake:

- **Things on the grid** (walls, furniture, hazards, the exit, food, the body) are checked
  square by square when the snake steps: is the next square free?
- **Things that move freely** (chasers, cars, pedestrians) are circles and rectangles,
  checked every frame against the center of the head and body squares, with a 9-pixel
  radius.

Circle against circle: the distance between centers is below the sum of the radii. Circle
against rectangle: clamp the center into the rectangle to get its closest point
(`Geometry.ClosestPointOnRect`) and compare that distance with the radius.

### Why nothing can be skipped

The snake jumps a whole square per step, but every square it enters is checked before it
moves, so it can never jump over a wall. Moving things are checked every frame: cars at
210 px/s move 7 px per capped frame, less than half their 30 px width, so they cannot pass
through the snake between two checks. No sub-steps are needed.

### What a crash does

`EscapeRules.CrashesAreFatal` decides:

- **Fatal** (from the kitchen on): the escape ends with `EndCause.Crashed`.
- **Forgiving** (the living room): the snake **stops**, loses `CrashPenaltySegments` (3) and
  one food, and blinks for 1.2 s, during which crashes and tail cuts are ignored. A "?" over
  the head shows that it waits: any free direction starts it again (`EscapeRun.IsStopped`).

The **shield** turns any crash into a harmless stop, without losing anything, for 5 s.

<table>
<tr>
<td align="center"><a href="../media/videos/video-20261222-092129.mp4"><img src="../media/images/screenshot-20261222-092017.png" alt="Story: the kitchen, ending in a crash"></a><br><sub>▶ Story: the kitchen, ending in a crash</sub></td>
</tr>
</table>

### Greasy floor

On a slippery tile the snake **cannot turn**: queued turns wait until it slides off. It is
easy to see and to plan for, and it fits a kitchen floor.

<table>
<tr>
<td align="center"><img src="../media/images/screenshot-20261222-092017.png" alt="Kitchen: greasy tiles (light blue) and burners"><br><sub>Kitchen: greasy tiles (light blue) and burners</sub></td>
</tr>
</table>

## The chasers

A `Chaser` is a small state machine (`ChaserState`): **Waiting** until the stage's wake-up
delay, then **Chasing**; the dog switches to **Resting** every few seconds; the bell sends
everyone to **Distracted**. The ice cube freezes them (`Chaser.Freeze`): a frozen chaser does
not move, catch or step on the tail.

### Planning a route: A*

The level is a grid, so routes are planned on map tiles with A* (`Core/Arena/Pathfinder.cs`).
It explores tiles in order of *distance walked so far + straight-line guess of what is
left*, so it heads toward the goal first and spreads out only around obstacles. Diagonal
moves cost √2 and may not squeeze between two blocked corners. The guess ("octile
distance") never overestimates, so the route is always the shortest.

A route from tile to tile zigzags, so the chaser looks ahead along it and walks straight to
the **farthest tile it can see** (`Pathfinder.HasClearLine`). It looks like someone walking
around the furniture, not a robot on a grid.

### Reaction time and aim: what keeps it beatable

A chaser that knew where the snake would be and reacted instantly would be unbeatable. Two
numbers make it human:

| Knob | Where | Effect |
|---|---|---|
| `RepathSeconds` | `ChaserProfile` | It replans only every 0.25 to 0.45 s: its reaction time |
| `ChaserAimError` | `EscapeRules` (per stage) | Each plan aims at a random point up to this many pixels off |

On top of that, personalities differ:

| Chaser | Speed (x snake) | Reach | Behavior |
|---|---|---|---|
| Owner | 0.62 | +6 px | Aims 70 px ahead of the head to cut it off; once the exit is open and the snake is far, stands between them |
| Dog | 0.78 | +2 px | Straight at the head; rests 3 s after every 5 s of running |
| Catcher | 0.55 | +22 px (the net) | Slow, intercepts, guards the exit |

Worked example, living room: the owner walks at `150 x 0.62 x 0.8` (stage factor) ≈ 74 px/s,
half the snake's speed. In the market: `160 x 0.62 x 1.0` ≈ 99 px/s.

### Guarding the exit

When the exit opens and the snake is more than 200 px away, the owner aims at a point 35% of
the way from the exit to the snake: it stands **between** them. The snake has to bait it
away or go around, which is the climax of every stage.

<table>
<tr>
<td align="center"><img src="../media/images/screenshot-20261222-091958.png" alt="Escaped: out the exit, with the owner close behind"><br><sub>Escaped: out the exit, with the owner close behind</sub></td>
</tr>
</table>

### Fair is fair

Water (sprinklers, sewer channels) slows the chasers as much as the snake, and chasers wait
at the curb when a car is coming (`Traffic.IsBusy`). Rules that only hurt the player feel
like cheating.

### Flashlights in the dark

The sewer is dark (`EscapeRules.VisionRadius`): the player sees only 90 px around the head,
about half a second of movement. The owner and the catcher carry flashlights
(`FlashlightRange`, 280 px), so their beams announce where they come from.

`Core/Arena/LightCone.cs` traces each beam as a fan of 41 rays that stop at the first wall, so
light never leaks into the next tunnel. `Renderer.DrawDarkness` fills a separate image with
black, erases it wherever light falls and lays it over the arena. Drawing one "dark image with
a hole" per light would not work: each one would darken the hole of the others.

The light is only for the player's eyes: a chaser knows where the snake is with or without it,
so the balance numbers do not depend on the flashlights.

## Events, and why some are debounced

The run never plays a sound or draws a particle; it publishes events and the scene reacts.
Some contacts last many frames: a chaser standing on the tail touches it 60 times per
second. Without a pause, one step would cut the whole snake. So each chaser waits 1.2 s
(`TailCooldown`) before it can cut again, cars wait 0.6 s, and a non-fatal bump makes the
snake immune for 1.2 s.

Previous: [1. Architecture](../01-architecture/README.md) · Next: [3. How-to recipes](../03-how-to/README.md)
