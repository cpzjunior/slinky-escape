using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using SlinkyEscape.Core;
using SlinkyEscape.Core.Chasers;
using SlinkyEscape.Core.Events;
using Xunit;

namespace SlinkyEscape.Tests;

public class EscapeTests
{
    private static readonly SnakeCommand Right = new(Vector2.UnitX);
    private static readonly SnakeCommand Down = new(Vector2.UnitY);

    [Fact]
    public void The_countdown_ticks_three_times_then_starts()
    {
        var events = new EventBus();
        var ticks = new List<int>();
        var started = 0;
        events.Subscribe<CountdownTicked>(tick => ticks.Add(tick.SecondsLeft));
        events.Subscribe<EscapeStarted>(_ => started++);
        var run = new EscapeRun(TestMaps.Room(), TestMaps.Calm, events, 1);
        var head = run.Snake.Head;

        TestMaps.Step(run, EscapeRun.CountdownSeconds + 0.4f, Right);

        Assert.Equal(new[] { 3, 2, 1 }, ticks);
        Assert.Equal(1, started);
        Assert.Equal(EscapePhase.Running, run.Phase);
        Assert.True(run.Snake.Head.X > head.X, "The snake should move after GO.");
    }

    [Fact]
    public void The_snake_does_not_move_during_the_countdown()
    {
        var run = new EscapeRun(TestMaps.Room(), TestMaps.Calm, new EventBus(), 1);
        var head = run.Snake.Head;

        TestMaps.Step(run, 2f, Right);

        Assert.Equal(head, run.Snake.Head);
    }

    [Fact]
    public void Eating_fills_the_meter_grows_the_snake_and_brings_more_food()
    {
        var events = new EventBus();
        var eaten = new List<FoodEaten>();
        events.Subscribe<FoodEaten>(eaten.Add);
        var rules = TestMaps.Calm;
        var run = TestMaps.Start(TestMaps.Room(), rules, events);
        var length = run.Snake.SegmentCount;
        run.AddFood(run.Snake.Head + new Vector2(30f, 0f));

        TestMaps.Step(run, 0.4f, Right);

        Assert.Single(eaten);
        Assert.Equal(1, run.FoodEaten);
        Assert.Equal(length + rules.GrowthPerFood, run.Snake.SegmentCount);
        Assert.Equal(rules.FoodOnField, run.Foods.Count);
    }

    [Fact]
    public void The_exit_opens_at_the_goal_and_lets_the_snake_out()
    {
        var events = new EventBus();
        var opened = 0;
        EscapeEnded? ended = null;
        events.Subscribe<ExitOpened>(_ => opened++);
        events.Subscribe<EscapeEnded>(e => ended = e);
        var rules = TestMaps.Calm with { FoodGoal = 1 };
        var run = TestMaps.Start(TestMaps.Room(), rules, events);
        run.AddFood(run.Snake.Head + new Vector2(30f, 0f));

        // The snake is on row 7, which leads straight to the exit.
        TestMaps.Step(run, 12f, Right);

        Assert.Equal(1, opened);
        Assert.Equal(EndCause.Escaped, ended!.Value.Result.Cause);
        Assert.True(ended.Value.Result.EscapeStar);
    }

    [Fact]
    public void A_closed_exit_is_a_wall()
    {
        EscapeEnded? ended = null;
        var events = new EventBus();
        events.Subscribe<EscapeEnded>(e => ended = e);
        var run = TestMaps.Start(TestMaps.Room(), TestMaps.Calm, events);

        TestMaps.Step(run, 12f, Right);

        Assert.Equal(EndCause.Crashed, ended!.Value.Result.Cause);
        Assert.Equal(CrashCause.Wall, ended.Value.Crash);
    }

    [Fact]
    public void In_a_forgiving_stage_a_crash_stops_the_snake_and_costs_tail_and_one_food()
    {
        var events = new EventBus();
        var bumps = new List<SnakeBumped>();
        events.Subscribe<SnakeBumped>(bumps.Add);
        var rules = TestMaps.Calm with { CrashesAreFatal = false, StartSegments = 8 };
        var run = TestMaps.Start(TestMaps.Room(), rules, events);
        run.AddFood(run.Snake.Head + new Vector2(30f, 0f));
        TestMaps.Step(run, 0.4f, Right);
        var length = run.Snake.SegmentCount;

        // Straight into the closed exit on the right wall.
        TestMaps.Step(run, 10f, Right);

        Assert.NotEqual(EscapePhase.Over, run.Phase);
        Assert.Single(bumps);
        Assert.True(run.IsStopped);
        Assert.Equal(0, run.FoodEaten);
        Assert.True(run.Snake.SegmentCount < length);

        // A free direction starts it again.
        TestMaps.Step(run, 0.3f, Down);
        Assert.False(run.IsStopped);
    }

    [Fact]
    public void Biting_the_own_body_is_fatal_in_strict_stages()
    {
        EscapeEnded? ended = null;
        var events = new EventBus();
        events.Subscribe<EscapeEnded>(e => ended = e);
        var run = TestMaps.Start(TestMaps.Room(), TestMaps.Calm with { StartSegments = 10 }, events);
        TestMaps.Step(run, 1.5f, Right);

        // A tight square: down, left, up. The head runs into the body.
        foreach (var turn in new[] { Down, new SnakeCommand(-Vector2.UnitX), new SnakeCommand(-Vector2.UnitY) })
        {
            TestMaps.Step(run, run.StepSeconds * 1.01f, turn);
        }

        TestMaps.Step(run, 1f, new SnakeCommand(-Vector2.UnitY));
        Assert.Equal(CrashCause.OwnBody, ended!.Value.Crash);
    }

    [Fact]
    public void Two_keys_at_once_turn_the_snake_instead_of_being_ignored()
    {
        var run = TestMaps.Start(TestMaps.Room(), TestMaps.Calm, new EventBus());
        TestMaps.Step(run, 0.5f, Down);
        Assert.Equal(Core.Arena.Direction.Down, run.Snake.Direction);

        // Going down, left + up means "turn left".
        TestMaps.Step(run, run.StepSeconds * 1.5f, new SnakeCommand(new Vector2(-1f, -1f)));

        Assert.Equal(Core.Arena.Direction.Left, run.Snake.Direction);
    }

    [Fact]
    public void Quick_presses_between_two_steps_are_kept_and_the_way_back_is_ignored()
    {
        var run = TestMaps.Start(TestMaps.Room(), TestMaps.Calm, new EventBus());
        TestMaps.Step(run, 0.3f, Right);

        // Three presses within one step: up, left (kept), right (the way back from left: ignored).
        run.Update(0.001f, new SnakeCommand(-Vector2.UnitY));
        run.Update(0.001f, new SnakeCommand(-Vector2.UnitX));
        run.Update(0.001f, Right);
        TestMaps.Step(run, run.StepSeconds * 1.1f, SnakeCommand.Straight);
        Assert.Equal(Core.Arena.Direction.Up, run.Snake.Direction);
        TestMaps.Step(run, run.StepSeconds, SnakeCommand.Straight);
        Assert.Equal(Core.Arena.Direction.Left, run.Snake.Direction);
    }

    [Fact]
    public void On_greasy_floor_the_snake_cannot_turn()
    {
        var grease = Enumerable.Range(5, 6).Select(column => (column, 7, '~')).ToArray();
        var run = TestMaps.Start(TestMaps.Room(grease), TestMaps.Calm, new EventBus());
        TestMaps.Step(run, 0.3f, Right);

        TestMaps.Step(run, 0.5f, Down);

        Assert.Equal(Core.Arena.Direction.Right, run.Snake.Direction);
        TestMaps.Step(run, 2f, Down);
        Assert.Equal(Core.Arena.Direction.Down, run.Snake.Direction);
    }

    [Fact]
    public void A_chaser_on_the_head_catches_the_snake()
    {
        EscapeEnded? ended = null;
        var events = new EventBus();
        events.Subscribe<EscapeEnded>(e => ended = e);
        var run = TestMaps.Start(TestMaps.Room((10, 7, 'O')), TestMaps.Calm, events);

        TestMaps.Step(run, 5f, Right);

        Assert.Equal(EndCause.Caught, ended!.Value.Result.Cause);
        Assert.Equal(ChaserKind.Owner, ended.Value.Catcher);
    }

    [Fact]
    public void A_chaser_on_the_body_cuts_the_tail_and_one_food()
    {
        var events = new EventBus();
        var cuts = new List<TailCut>();
        events.Subscribe<TailCut>(cuts.Add);
        var rules = TestMaps.Calm with { StartSegments = 12, ChaserWakeSeconds = 100f };
        var run = TestMaps.Start(TestMaps.Room((20, 12, 'O')), rules, events);
        run.AddFood(run.Snake.Head + new Vector2(20f, 0f));
        TestMaps.Step(run, 0.3f, Right);

        // Wake the owner on the tail, far from the head.
        var owner = run.Chasers[0];
        owner.Position = run.Snake.Segments[^2];
        owner.Wake();
        run.Update(1f / 60f, Right);

        Assert.Single(cuts);
        Assert.False(cuts[0].ByCar);
        Assert.Equal(0, run.FoodEaten);
    }

    [Fact]
    public void Chasers_wait_before_noticing_the_snake()
    {
        var rules = TestMaps.Calm with { ChaserWakeSeconds = 2f };
        var run = TestMaps.Start(TestMaps.Room((25, 12, 'O')), rules, new EventBus());
        var start = run.Chasers[0].Position;

        TestMaps.Step(run, 1f, Right);
        Assert.Equal(start, run.Chasers[0].Position);

        TestMaps.Step(run, 2f, Down);
        Assert.NotEqual(start, run.Chasers[0].Position);
    }

    [Fact]
    public void The_bell_sends_every_chaser_to_where_it_rang()
    {
        var run = TestMaps.Start(TestMaps.Room((25, 12, 'O'), (26, 3, 'D')), TestMaps.Calm, new EventBus());
        TestMaps.Step(run, 0.1f, Right);
        run.AddSpecial(SpecialKind.Bell, run.Snake.Head + new Vector2(20f, 0f));

        TestMaps.Step(run, 0.3f, Right);

        Assert.All(run.Chasers, chaser => Assert.Equal(ChaserState.Distracted, chaser.State));
        TestMaps.Step(run, EscapeRun.BellSeconds + 0.5f, Down);
        Assert.True(run.Phase == EscapePhase.Over || run.Chasers.All(chaser => chaser.State != ChaserState.Distracted));
    }

    [Fact]
    public void The_pepper_makes_the_snake_faster_for_a_while()
    {
        var run = TestMaps.Start(TestMaps.Room(), TestMaps.Calm, new EventBus());
        run.AddSpecial(SpecialKind.Pepper, run.Snake.Head + new Vector2(20f, 0f));
        TestMaps.Step(run, 0.2f, Right);
        Assert.True(run.PepperSecondsLeft > 0f);

        var before = run.Snake.Head.X;
        TestMaps.Step(run, 0.5f, Right);
        var travelled = run.Snake.Head.X - before;

        var expected = run.Rules.SnakeSpeed * EscapeRun.PepperSpeedFactor * 0.5f;
        Assert.InRange(travelled, expected - Core.Arena.MoveGrid.SquareSize, expected + Core.Arena.MoveGrid.SquareSize);
    }

    [Fact]
    public void The_ice_cube_freezes_every_chaser()
    {
        var run = TestMaps.Start(TestMaps.Room((25, 12, 'O')), TestMaps.Calm, new EventBus());
        TestMaps.Step(run, 0.2f, Right);
        run.AddSpecial(SpecialKind.Ice, run.Snake.Head + new Vector2(20f, 0f));
        TestMaps.Step(run, 0.2f, Right);
        var frozenAt = run.Chasers[0].Position;

        TestMaps.Step(run, EscapeRun.IceSeconds - 0.5f, Right);

        Assert.True(run.Chasers[0].IsFrozen);
        Assert.Equal(frozenAt, run.Chasers[0].Position);
    }

    [Fact]
    public void The_shield_turns_a_fatal_crash_into_a_stop()
    {
        var run = TestMaps.Start(TestMaps.Room(), TestMaps.Calm, new EventBus());
        run.AddSpecial(SpecialKind.Shield, run.Snake.Head + new Vector2(0f, 20f));

        // Down onto the shield, then straight into the bottom wall.
        TestMaps.Step(run, EscapeRun.ShieldSeconds - 1f, Down);

        Assert.NotEqual(EscapePhase.Over, run.Phase);
        Assert.True(run.IsStopped);
    }

    [Fact]
    public void A_car_on_the_head_is_a_crash_and_on_the_body_a_cut()
    {
        // A lane on row 9; the snake starts above it and slithers down across it.
        var lane = Enumerable.Range(1, 30).Select(column => (column, 9, '=')).ToList();
        lane.Add((4, 3, 'S'));
        var map = TestMaps.Room(lane.ToArray());
        var rules = TestMaps.Calm with { CarGapMinSeconds = 1000f, CarGapMaxSeconds = 1000f, StartSegments = 12 };
        var laneY = TestMaps.At(0, 9).Y;

        // Head: a car arrives while the head is in the lane.
        EscapeEnded? ended = null;
        var events = new EventBus();
        events.Subscribe<EscapeEnded>(e => ended = e);
        var run = TestMaps.Start(map, rules, events);
        while (run.Snake.Head.Y < laneY && run.Phase != EscapePhase.Over)
        {
            run.Update(1f / 60f, Down);
        }

        run.AddVehicle(new Vehicle(9, run.Snake.Head.X - 60f, 1, 0));
        TestMaps.Step(run, 0.5f, Down);
        Assert.Equal(CrashCause.Car, ended?.Crash);

        // Body: the car arrives once the head is past the lane.
        var cuts = new List<TailCut>();
        var events2 = new EventBus();
        events2.Subscribe<TailCut>(cuts.Add);
        var run2 = TestMaps.Start(map, rules, events2);
        while (run2.Snake.Head.Y < laneY + 45f && run2.Phase != EscapePhase.Over)
        {
            run2.Update(1f / 60f, Down);
        }

        run2.AddVehicle(new Vehicle(9, run2.Snake.Head.X - 60f, 1, 0));
        TestMaps.Step(run2, 0.5f, Down);
        Assert.Contains(cuts, cut => cut.ByCar);
        Assert.NotEqual(EscapePhase.Over, run2.Phase);
    }

    [Fact]
    public void Hazards_switch_on_and_off_with_their_period()
    {
        var rules = TestMaps.Calm with { HazardPeriodSeconds = 2f, CrashesAreFatal = false };
        var run = TestMaps.Start(TestMaps.Room((20, 2, '^')), rules, new EventBus());

        Assert.True(run.HazardsActive);
        Assert.True(run.IsBlockedForSnake(new Core.Arena.Cell(20, 2)));
        TestMaps.Step(run, 2.1f, Down);
        Assert.False(run.HazardsActive);
        Assert.False(run.IsBlockedForSnake(new Core.Arena.Cell(20, 2)));
        TestMaps.Step(run, 2f, Down);
        Assert.True(run.HazardsActive);
    }

    [Fact]
    public void The_same_seed_plays_the_same_escape()
    {
        static (Vector2 Head, int Food, IReadOnlyList<Vector2> Foods) Play(int seed)
        {
            var stage = Core.Stages.StageCatalog.Get(Core.Stages.StageId.Backyard);
            var run = new EscapeRun(stage.CreateMap(), stage.Rules, new EventBus(), seed);
            var bot = new Core.Controllers.SnakeBot(Core.Controllers.BotProfile.Medium, new System.Random(seed));
            for (var i = 0; i < 60 * 20 && run.Phase != EscapePhase.Over; i++)
            {
                run.Update(1f / 60f, bot.GetCommand(run, 1f / 60f));
            }

            return (run.Snake.Head, run.FoodEaten, run.Foods.Select(food => food.Position).ToList());
        }

        var first = Play(42);
        var second = Play(42);

        Assert.Equal(first.Head, second.Head);
        Assert.Equal(first.Food, second.Food);
        Assert.Equal(first.Foods, second.Foods);
    }

    [Fact]
    public void Food_never_appears_in_a_tight_corner()
    {
        var stage = Core.Stages.StageCatalog.Get(Core.Stages.StageId.LivingRoom);
        for (var seed = 0; seed < 50; seed++)
        {
            var run = new EscapeRun(stage.CreateMap(), stage.Rules, new EventBus(), seed);
            foreach (var food in run.Foods)
            {
                var cell = Core.Arena.StageMap.CellOf(food.Position);
                for (var dy = -1; dy <= 1; dy++)
                {
                    for (var dx = -1; dx <= 1; dx++)
                    {
                        var neighbor = run.Map.TileAt(new Core.Arena.Cell(cell.Column + dx, cell.Row + dy));
                        Assert.False(Core.Arena.StageMap.IsBlocking(neighbor), $"Food at {cell} touches a wall.");
                    }
                }
            }
        }
    }
}
