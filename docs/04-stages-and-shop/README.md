| 🇺🇸 [en](README.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|

# 4. Stages, stars and the shop

This chapter explains the progression: what each stage changes, how stars open new stages,
how points and coins are counted, and how the numbers were tested.

## Every stage changes the rules

A new stage is not only a new layout. Each one adds one idea, and the first one is really
easy on purpose: a player who has never played should escape on the first try.

| # | Stage | New idea | Food | Par | Stars to open |
|---|---|---|---|---|---|
| 1 | Living Room | Only the owner, slow and late. **Crashes only cost tail** | 8 | 1:15 | 0 |
| 2 | Kitchen | Greasy tiles (slow turns), burners that switch on every 5 s. **Crashes are fatal from here on** | 10 | 1:25 | 1 |
| 3 | Backyard | Sprinklers that slow everyone, rose bushes, **the dog** | 12 | 1:35 | 3 |
| 4 | The Street | **Traffic**: two lanes, cars at 190 px/s | 12 | 1:40 | 5 |
| 5 | Street Market | **Six pedestrians** walking the aisles; owner and dog | 14 | 1:50 | 8 |
| 6 | The Sewers (secret) | **Darkness** (light only around the head), water channels, open drains, **the catcher** | 14 | 1:55 | 12 |

All of it lives in `Core/Stages/StageCatalog.cs`: the map as text and the rules as
`EscapeRules.Default with { ... }`. Quick play uses the same definitions and changes the
rules with `QuickPlaySettings.ToRules`, so a new stage is available in quick play
automatically.

### Fairness rules

Some decisions are not about difficulty but about fairness:

- **Food never appears in a tight corner.** A cell is used only when its eight neighbors are
  open: food against a wall would demand a turn the snake cannot make.
- **New food never appears under the snake's nose** (less than 110 px from the head), nor on
  its body, nor next to a chaser.
- **The snake starts facing right with room ahead**, and the countdown gives three seconds to
  read the room. Chasers wait 2 to 3 more seconds before they notice the snake.
- **Hazards warn first:** a burner flickers before it switches on.
- **Special items warn before vanishing:** they blink during their last two seconds.

## Stars

Each stage gives up to three stars per escape (`EscapeResult`):

| Star | Condition |
|---|---|
| Escape | Get out |
| Speedy | Get out within the par time |
| Glutton | Get out with 3 food beyond the goal (`BonusFoodForStar`) |

The glutton star is the interesting one: once the exit is open, the owner starts guarding
it. Staying to eat more is a real risk, and the HUD shows the bonus boxes in another color.

`StoryProgress` keeps the **best** stars of each stage, so replaying never loses stars.
Stages open when the **total** reaches their requirement, which lets a player stuck on one
stage go back and polish an earlier one instead. The secret stage needs 12 of the 15 stars
of the first five stages.

## Story as data

The story is a set of translation keys: `intro.{Stage}` (the page before the stage, shown
letter by letter the first time), `stage.{Stage}.help` (what is new and how to deal with
it), `outro.{Stage}` (one line after escaping) and the lines for being caught
(`result.caught.{Chaser}`) or crashing (`result.crash.{Cause}`). The tests list every key
built from an enum, so a new stage or chaser cannot ship without its texts.

## Points and coins

`Scoring.ScoreOf` counts:

| What | Points |
|---|---|
| Each food up to the goal | 10 |
| Each food beyond the goal | 15 |
| Each special item | 5 |
| Escaping | 100 |
| Each second under par (escapes only) | 2 |
| Each body segment at the end (escapes only) | 2 |

Worked example: goal 10, 13 food, 2 specials, out in 50 s with par 80 s, 31 segments long:
`10x10 + 3x15 + 2x5 + 100 + 30x2 + 31x2 = 377` points and three stars.

Coins (`Coins.ForEscape`) are simpler, because they pay for playing, not for perfection:
**4 per food + 25 for escaping + 10 per star** of that escape. Even a failed escape pays for
the food eaten, so a stuck player still moves toward the next cosmetic. The same example pays
`13x4 + 25 + 3x10 = 107` coins.

## The shop

The shop sells cosmetics only: 9 skins, 6 patterns, 7 hats, 6 eye styles and 5 trails, one
free item per shelf. They never change the rules, so buying cannot make a stage easier, and
the balance numbers stay valid.

The whole catalog costs **5,670 coins**. In the simulation an average player earns about 45
coins per escape across the six stages (more on the early stages they replay for stars, less
on the hard ones). An escape, with its menus, takes about a minute, so the whole shop takes
about **two hours** of play. `ShopTests.The_whole_shop_takes_about_two_hours_of_play` fails if
a price change breaks that pacing.

The wallet is saved in `shop.json`, apart from `story.json`: resetting the story never takes
back what the player bought.

## Balance by simulation

Because an escape is plain C#, `Core/Simulation/BalanceSimulator.cs` plays whole escapes
with a computer snake (`SnakeBot`) as fast as the CPU allows. The bot plans a route to the
closest food with a breadth-first search, avoiding the body, the chasers, the cars and the
pedestrians, and every frame it "feels" ahead along a few possible turns, with the same turn
limit as the player. Three profiles stand in for different players:

| Profile | Reaction | Looks ahead | Steering error | Greed |
|---|---|---|---|---|
| Weak | 0.30 s | 40 px | ±0.30 rad | Leaves at once |
| Medium | 0.15 s | 50 px | ±0.12 rad | Leaves at once |
| Strong | 0.07 s | 50 to 75 px | ±0.04 rad | Eats 1 extra food |

Targets: the first stage almost always escapable, even for the weak bot; each stage harder
than the previous one; the last one still hard for the strong bot, because people learn the
levels and bots do not.

Results with **200 escapes per stage and profile** (escape rate, average stars):

| Stage | Weak | Medium | Strong |
|---|---|---|---|
| Living Room | 81% (1.60) | 94% (1.88) | 92% (1.85) |
| Kitchen | 47% (0.94) | 60% (1.21) | 65% (1.30) |
| Backyard | 18% (0.36) | 41% (0.82) | 55% (1.09) |
| The Street | 1% (0.02) | 17% (0.33) | 37% (0.70) |
| Street Market | 7% (0.13) | 20% (0.41) | 35% (0.71) |
| The Sewers | 3% (0.05) | 7% (0.14) | 23% (0.46) |

What the simulation changed during development:

- The first bot played **worse** with longer lookahead: near walls every turn looked unsafe
  and it picked the "least bad" one blindly. Separating hard dangers (walls, body, cars)
  from soft ones (where a chaser might be soon) fixed it.
- Food in corners caused many wall crashes; the eight-open-neighbors rule removed them.
- The street originally had four lanes and lane ends open to the screen edge: almost no bot
  escaped, and some crashed into the invisible edge. Two lanes and walled lane ends fixed
  both.
- In the sewer, water slowed only the snake. Slowing everyone on water is fairer and made the
  stage hard instead of hopeless.

The darkness of the sewer is not simulated (the bot sees everything), so for people that
stage is harder than the table says, as a secret stage should be.

`BalanceTests` repeats a quick version (30 escapes) on every `dotnet test`: the first stage
must stay easy for the weak bot, the strong bot must beat the weak one later on, and the
secret stage must stay hard but possible.

## Debug mode

In Debug builds (the default of `dotnet run`), during an escape:

- **F9** escapes at once, counting the food goal as eaten;
- **F10** gets caught at once.

Both go through the normal end of an escape, so stars, coins and unlocks are recorded as
usual. That is the quickest way to see every stage, the secret one included. Release builds
do not include the keys.

Previous: [3. How-to recipes](../03-how-to/README.md) · Next: [5. Audio](../05-audio/README.md)
