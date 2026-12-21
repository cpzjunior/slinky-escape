| 🇺🇸 [en](README.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|

# 2. Movement and the chase

This chapter follows one frame from the keyboard to the screen, then looks inside the rules:
how the snake moves and grows, how collisions work and how the chasers decide where to go.

## The life of a frame

MonoGame calls `Update` and `Draw` 60 times per second (`IsFixedTimeStep`). One frame of an
escape:

1. `InputState.Update` reads the keyboard, mouse and gamepad once.
2. `SceneManager.Update` applies a pending scene switch, then updates the current scene.
3. `EscapeScene.Update` asks the controller for a `SnakeCommand` and calls
   `EscapeRun.Update(deltaSeconds, command)`.
4. The run moves everything, checks collisions and **publishes events** (`FoodEaten`,
   `TailCut`, `EscapeEnded`...).
5. The scene's subscribers react: sounds, particles, floating "+1", the banner.
6. `Draw` paints the arena, the snake, the chasers and the HUD on the virtual screen, which
   is then scaled to the window.

The step is capped at 1/30 s (`EscapeRun.MaxStepSeconds`): after a hiccup (a window drag, a
slow disk) the game slows down for a moment instead of teleporting the snake through a wall.

## Commands: controllers say what they want

```csharp
public readonly record struct SnakeCommand(Vector2 Direction);
```

A controller only says **where it wants to go**. The keyboard builds the direction from the
arrows, the mouse from the head to the cursor, the gamepad from the stick, and the bot from
its route. The snake then turns toward that direction, never faster than
`EscapeRules.TurnRate`. Every controller obeys the same limit, which is what makes the bot a
fair stand-in for a player in the balance simulation.

## The snake is a trail

The head always moves forward. Each step it turns toward the wanted angle by at most
`TurnRate x dt`, the short way round (`Geometry.WrapAngle` keeps angles in -π..π), then
moves `speed x dt` pixels.

The body is **not** a list of segments that chase each other: that would cut corners and
slowly straighten out. Instead, `Snake` keeps the path the head took (the *trail*, one point
every 2 pixels) and places a segment every 14 pixels along it (`Snake.SegmentSpacing`). The
body therefore lies exactly where the head has been, like a train on its rails.

- **Growing** only raises `SegmentCount`. The trail stops being trimmed, the tail waits and
  the new segments appear as the head moves on.
- **Shrinking** (the pill, a bump) and **cutting** (a stepped-on tail) lower the count and
  trim the trail. Never below `Snake.MinSegments` (3).

### The turning radius, in numbers

A snake that turns at full rate draws a circle of radius `speed / turnRate`:

| Situation | Speed | Turn rate | Radius |
|---|---|---|---|
| Normal | 160 px/s | 4.6 rad/s | 160 / 4.6 ≈ 35 px |
| Living room | 150 px/s | 4.6 rad/s | ≈ 33 px |
| Ice cube | 160 x 0.6 = 96 px/s | 4.6 x 1.25 = 5.75 rad/s | ≈ 17 px |

A cell is 40 px. That is why corridors are at least two cells wide and why food never
appears in a cell that touches a wall: a U-turn needs about 70 px plus the head.

### Why the neck never bites the head

The two segments right behind the head (`Snake.NeckSegments`) are ignored when checking
whether the snake bit itself. Is that safe? On a circle of radius `r`, two points that are
`s` apart along the curve are `2r · sin(s / 2r)` apart in a straight line. The third segment
is 42 px behind the head along the trail. In the tightest turn (the ice cube, `r` ≈ 17 px):

`2 x 17 x sin(42 / 34) ≈ 32 px`, more than the 21 px of head radius plus body radius.

So the head cannot touch it by turning, and only a real loop (a long snake going round)
can bite. `SnakeTests.The_neck_never_counts_as_touching_the_head` checks it.

## Collisions

Everything is a circle (head, body segments, chasers, pedestrians, food) or an
axis-aligned rectangle (cells, cars).

- **Circle against circle:** the distance between centers is below the sum of the radii.
- **Circle against rectangle:** clamp the center into the rectangle to get its closest point
  (`Geometry.ClosestPointOnRect`); compare that distance with the radius.

### Are sub-steps needed?

An object that moves farther than a collider's radius in one step can jump through it
("tunneling"). The fastest snake is `160 x 1.45` (pepper) `x 1.2` (fast quick play) ≈
278 px/s. With the step capped at 1/30 s that is 9.3 px per step, less than the 11 px of the
head's radius. Cars at 210 px/s move 7 px, less than half their 30 px width. So one step per
frame is enough, and `EscapeRun` does not need sub-steps.

### What a crash does

`EscapeRules.CrashesAreFatal` decides:

- **Fatal** (from the kitchen on): the escape ends with `EndCause.Crashed`.
- **Forgiving** (the living room): the snake **bounces**, loses `CrashPenaltySegments` (3)
  and one food, and blinks for 1.2 s, during which crashes and tail cuts are ignored.

The bounce mirrors the heading on the obstacle, like a ball off a wall:

```
reflected = d - 2 (d · n) n
```

`d` is the direction of the snake and `n` the unit vector from the contact point to the
head. Walls push back even while blinking: no blinking snake goes through a sofa.

## The chasers

A `Chaser` is a small state machine (`ChaserState`): **Waiting** until the stage's wake-up
delay, then **Chasing**; the dog switches to **Resting** every few seconds; the bell sends
everyone to **Distracted**.

### Planning a route: A*

The level is a grid, so routes are planned on cells with A* (`Core/Arena/Pathfinder.cs`). It
explores cells in order of *distance walked so far + straight-line guess of what is left*,
so it heads toward the goal first and spreads out only around obstacles. Diagonal moves cost
√2 and may not squeeze between two blocked corners. The guess ("octile distance") never
overestimates, so the route is always the shortest.

A route from cell to cell zigzags, so the chaser looks ahead along it and walks straight to
the **farthest cell it can see** (`Pathfinder.HasClearLine`). The result looks like someone
walking around the furniture, not a robot on a grid.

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

### Fair is fair

Water (sprinklers, sewer channels) slows the chasers as much as the snake, and chasers wait
at the curb when a car is coming (`Traffic.IsBusy`). Rules that only hurt the player feel
like cheating.

## Events, and why some are debounced

The run never plays a sound or draws a particle; it publishes events and the scene reacts.
Some contacts last many frames: a chaser standing on the tail touches it 60 times per
second. Without a pause, one step would cut the whole snake. So each chaser waits 1.2 s
(`TailCooldown`) before it can cut again, cars wait 0.6 s, and a non-fatal bump makes the
snake immune for 1.2 s.

Previous: [1. Architecture](../01-architecture/README.md) · Next: [3. How-to recipes](../03-how-to/README.md)
