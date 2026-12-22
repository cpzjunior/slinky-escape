using System.Collections.Generic;
using System.Numerics;
using SlinkyEscape.Core;
using SlinkyEscape.Core.Arena;
using Xunit;

namespace SlinkyEscape.Tests;

public class SnakeTests
{
    [Fact]
    public void A_new_snake_is_curled_up_and_unrolls_behind_the_head()
    {
        var snake = new Snake(new GridPos(10, 10), Direction.Right, 4);

        Assert.All(snake.BodyCells, cell => Assert.Equal(new GridPos(10, 10), cell));

        for (var i = 0; i < 4; i++)
        {
            snake.Step(Direction.Right);
        }

        Assert.Equal(new GridPos(14, 10), snake.HeadCell);
        Assert.Equal(new[] { new GridPos(13, 10), new GridPos(12, 10), new GridPos(11, 10), new GridPos(10, 10) }, snake.BodyCells);
    }

    [Fact]
    public void A_step_moves_the_head_one_square_and_the_body_follows()
    {
        var snake = new Snake(new GridPos(10, 10), Direction.Right, 3);
        for (var i = 0; i < 3; i++)
        {
            snake.Step(Direction.Right);
        }

        snake.Step(Direction.Down);

        Assert.Equal(new GridPos(13, 11), snake.HeadCell);
        Assert.Equal(new[] { new GridPos(13, 10), new GridPos(12, 10), new GridPos(11, 10) }, snake.BodyCells);
        Assert.Equal(Direction.Down, snake.Direction);
    }

    [Fact]
    public void Growing_keeps_the_tail_still_for_that_many_steps()
    {
        var snake = new Snake(new GridPos(10, 10), Direction.Right, 3);
        for (var i = 0; i < 3; i++)
        {
            snake.Step(Direction.Right);
        }

        snake.Grow(2);
        snake.Step(Direction.Right);
        snake.Step(Direction.Right);

        Assert.Equal(5, snake.BodyCells.Count);
        Assert.Equal(new GridPos(10, 10), snake.BodyCells[^1]);
    }

    [Fact]
    public void Shrinking_and_cutting_never_go_below_the_minimum()
    {
        var snake = new Snake(new GridPos(30, 10), Direction.Right, 10);

        Assert.Equal(4, snake.Shrink(4));
        Assert.Equal(6, snake.SegmentCount);
        Assert.Equal(3, snake.Shrink(50));
        Assert.Equal(Snake.MinSegments, snake.SegmentCount);
        Assert.Equal(Snake.MinSegments, snake.BodyCells.Count);
    }

    [Fact]
    public void Cutting_removes_everything_from_the_cut_to_the_tail()
    {
        var snake = new Snake(new GridPos(30, 10), Direction.Right, 10);

        Assert.Equal(4, snake.CutAt(6));
        Assert.Equal(6, snake.SegmentCount);
    }

    [Fact]
    public void The_tail_square_counts_as_free_when_the_tail_is_about_to_move()
    {
        var snake = new Snake(new GridPos(10, 10), Direction.Right, 3);
        snake.Step(Direction.Right);
        snake.Step(Direction.Right);
        snake.Step(Direction.Right);
        var tail = snake.BodyCells[^1];

        Assert.True(snake.Occupies(tail, ignoreMovingTail: false));
        Assert.False(snake.Occupies(tail, ignoreMovingTail: true));

        snake.Grow(1);
        Assert.True(snake.Occupies(tail, ignoreMovingTail: true));
    }

    [Fact]
    public void Drawing_slides_every_square_between_two_steps()
    {
        var snake = new Snake(new GridPos(10, 10), Direction.Right, 3);
        snake.Step(Direction.Right);
        var points = new List<Vector2>();

        snake.Interpolate(0.5f, points);

        var halfway = (MoveGrid.CenterOf(new GridPos(10, 10)) + MoveGrid.CenterOf(new GridPos(11, 10))) / 2f;
        Assert.Equal(halfway, points[0]);
        Assert.Equal(snake.BodyCells.Count + 1, points.Count);
    }
}

public class MoveGridTests
{
    [Theory]
    [InlineData(-1f, -1f, Direction.Down, Direction.Left)]
    [InlineData(-1f, -1f, Direction.Right, Direction.Up)]
    [InlineData(1f, 1f, Direction.Up, Direction.Right)]
    [InlineData(0f, -1f, Direction.Right, Direction.Up)]
    [InlineData(5f, 1f, Direction.Up, Direction.Right)]
    public void Two_keys_at_once_turn_the_snake_across_its_movement(float x, float y, Direction current, Direction expected)
    {
        Assert.Equal(expected, MoveGrid.Quantize(new Vector2(x, y), current));
    }

    [Fact]
    public void No_wish_gives_no_direction()
    {
        Assert.Null(MoveGrid.Quantize(Vector2.Zero, Direction.Left));
    }

    [Fact]
    public void Every_map_tile_is_two_by_two_squares()
    {
        Assert.Equal(new Cell(3, 4), MoveGrid.TileOf(new GridPos(7, 8)));
        Assert.Equal(new Cell(3, 4), MoveGrid.TileOf(new GridPos(6, 9)));
        Assert.Equal(MoveGrid.Columns, Core.Arena.StageMap.Columns * 2);
    }
}
