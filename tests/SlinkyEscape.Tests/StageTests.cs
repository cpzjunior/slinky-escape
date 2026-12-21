using System;
using System.Collections.Generic;
using System.Linq;
using SlinkyEscape.Core;
using SlinkyEscape.Core.Arena;
using SlinkyEscape.Core.Events;
using SlinkyEscape.Core.Stages;
using Xunit;

namespace SlinkyEscape.Tests;

public class StageTests
{
    [Fact]
    public void Every_stage_map_parses_with_one_snake_and_an_exit_on_the_border()
    {
        foreach (var stage in StageCatalog.All)
        {
            var map = stage.CreateMap();

            Assert.Single(map.Spawns, spawn => spawn.Kind == Spawn.Snake);
            Assert.NotEmpty(map.ExitCells);
            Assert.All(map.ExitCells, cell => Assert.True(
                cell.Column == 0 || cell.Row == 0 || cell.Column == StageMap.Columns - 1 || cell.Row == StageMap.Rows - 1,
                $"{stage.Id}: exit {cell} is not on the border."));
        }
    }

    [Fact]
    public void The_whole_border_is_closed_except_the_exit()
    {
        // The snake must never leave the screen through a gap, and lanes end in walls.
        foreach (var stage in StageCatalog.All)
        {
            var map = stage.CreateMap();
            for (var row = 0; row < StageMap.Rows; row++)
            {
                for (var column = 0; column < StageMap.Columns; column++)
                {
                    var onBorder = row == 0 || column == 0 || row == StageMap.Rows - 1 || column == StageMap.Columns - 1;
                    var tile = map.TileAt(new Cell(column, row));
                    if (onBorder)
                    {
                        Assert.True(StageMap.IsBlocking(tile) || tile == Tile.Exit, $"{stage.Id}: gap at {column},{row}.");
                    }
                }
            }
        }
    }

    [Fact]
    public void The_exit_and_every_floor_cell_can_be_reached_from_the_start()
    {
        foreach (var stage in StageCatalog.All)
        {
            var map = stage.CreateMap();
            bool Walkable(Cell cell) => !StageMap.IsBlocking(map.TileAt(cell)) && map.TileAt(cell) != Tile.Hazard;

            foreach (var exit in map.ExitCells)
            {
                Assert.NotEmpty(Pathfinder.FindPath(map.SnakeStart, exit, Walkable));
            }

            foreach (var spawn in map.Spawns)
            {
                Assert.NotEmpty(Pathfinder.FindPath(map.SnakeStart, spawn.Cell, Walkable));
            }
        }
    }

    [Fact]
    public void The_snake_starts_with_room_ahead()
    {
        // It starts facing right and cannot stop: three free cells ahead give time to steer.
        foreach (var stage in StageCatalog.All)
        {
            var map = stage.CreateMap();
            var start = map.SnakeStart;
            for (var step = 1; step <= 3; step++)
            {
                Assert.False(StageMap.IsBlocking(map.TileAt(new Cell(start.Column + step, start.Row))), $"{stage.Id}: blocked ahead.");
            }
        }
    }

    [Fact]
    public void A_typo_in_a_map_fails_loudly()
    {
        var rows = StageCatalog.All[0].Rows.ToArray();
        rows[3] = rows[3][..5] + "?" + rows[3][6..];

        Assert.Throws<FormatException>(() => StageMap.Parse(rows));
        Assert.Throws<FormatException>(() => StageMap.Parse(rows.Take(10).ToArray()));
    }

    [Fact]
    public void Stages_get_harder_and_the_first_one_forgives()
    {
        var stages = StageCatalog.All;

        Assert.False(stages[0].Rules.CrashesAreFatal);
        Assert.All(stages.Skip(1), stage => Assert.True(stage.Rules.CrashesAreFatal));
        Assert.Equal(0, stages[0].StarsToUnlock);
        for (var i = 1; i < stages.Count; i++)
        {
            Assert.True(stages[i].StarsToUnlock > stages[i - 1].StarsToUnlock);
            Assert.True(stages[i].Rules.FoodGoal >= stages[i - 1].Rules.FoodGoal || stages[i].IsSecret);
        }

        Assert.True(stages[^1].IsSecret);
    }

    [Fact]
    public void Each_stage_brings_its_own_twist()
    {
        var map = new Dictionary<StageId, StageMap>();
        foreach (var stage in StageCatalog.All)
        {
            map[stage.Id] = stage.CreateMap();
        }

        Assert.NotEmpty(map[StageId.Kitchen].CellsOf(Tile.Slippery));
        Assert.True(StageCatalog.Get(StageId.Kitchen).Rules.HazardPeriodSeconds > 0f);
        Assert.Contains(map[StageId.Backyard].Spawns, spawn => spawn.Kind == Spawn.Dog);
        Assert.NotEmpty(map[StageId.Street].LaneRows);
        Assert.Contains(map[StageId.Market].Spawns, spawn => spawn.Kind == Spawn.Walker);
        Assert.Contains(map[StageId.Sewer].Spawns, spawn => spawn.Kind == Spawn.Catcher);
        Assert.True(StageCatalog.Get(StageId.Sewer).Rules.VisionRadius > 0f);
    }

    [Fact]
    public void Next_follows_the_story_order()
    {
        Assert.Equal(StageId.Kitchen, StageCatalog.Next(StageId.LivingRoom));
        Assert.Null(StageCatalog.Next(StageId.Sewer));
    }

    [Fact]
    public void Stars_and_score_follow_the_rules()
    {
        var fast = new EscapeResult(EndCause.Escaped, 13, 10, 3, 50f, 80f, 20, 2);
        var slow = fast with { Seconds = 90f, FoodEaten = 10 };
        var caught = fast with { Cause = EndCause.Caught };

        Assert.Equal(3, fast.Stars);
        Assert.Equal(1, slow.Stars);
        Assert.Equal(0, caught.Stars);
        Assert.Equal(10 * 10 + 3 * 15 + 2 * 5 + 100 + 30 * 2 + 20 * 2, fast.Score);
        Assert.Equal(10 * 10 + 3 * 15 + 2 * 5, caught.Score);
    }
}

public class PathfinderTests
{
    [Fact]
    public void Finds_a_way_around_a_wall()
    {
        var map = TestMaps.Room((10, 1, '#'), (10, 2, '#'), (10, 3, '#'), (10, 4, '#'), (10, 5, '#'), (10, 6, '#'), (10, 7, '#'), (10, 8, '#'));
        bool Walkable(Cell cell) => !StageMap.IsBlocking(map.TileAt(cell));

        var path = Pathfinder.FindPath(new Cell(5, 3), new Cell(15, 3), Walkable);

        Assert.Equal(new Cell(5, 3), path[0]);
        Assert.Equal(new Cell(15, 3), path[^1]);
        Assert.Contains(path, cell => cell.Row >= 9);
        Assert.All(path, cell => Assert.True(Walkable(cell)));
    }

    [Fact]
    public void Returns_nothing_when_the_goal_is_walled_in()
    {
        var map = TestMaps.Room((14, 2, '#'), (15, 2, '#'), (16, 2, '#'), (14, 3, '#'), (16, 3, '#'), (14, 4, '#'), (15, 4, '#'), (16, 4, '#'));
        bool Walkable(Cell cell) => !StageMap.IsBlocking(map.TileAt(cell));

        Assert.Empty(Pathfinder.FindPath(new Cell(5, 3), new Cell(15, 3), Walkable));
    }

    [Fact]
    public void Never_cuts_a_corner_between_two_walls()
    {
        var map = TestMaps.Room((6, 5, '#'), (5, 6, '#'));
        bool Walkable(Cell cell) => !StageMap.IsBlocking(map.TileAt(cell));

        var path = Pathfinder.FindPath(new Cell(5, 5), new Cell(6, 6), Walkable);

        Assert.True(path.Count > 2, "Squeezed diagonally between two blocked corners.");
    }

    [Fact]
    public void A_chaser_walks_toward_the_snake_around_obstacles()
    {
        var map = TestMaps.Room((20, 12, 'O'), (15, 10, 'T'), (15, 11, 'T'), (15, 12, 'T'), (15, 13, 'T'));
        var run = TestMaps.Start(map, TestMaps.Calm with { ChaserSpeedFactor = 1.5f }, new EventBus());
        var start = System.Numerics.Vector2.Distance(run.Chasers[0].Position, run.Snake.Head);

        TestMaps.Step(run, 1f, new SnakeCommand(System.Numerics.Vector2.UnitY));

        Assert.True(System.Numerics.Vector2.Distance(run.Chasers[0].Position, run.Snake.Head) < start);
    }
}
