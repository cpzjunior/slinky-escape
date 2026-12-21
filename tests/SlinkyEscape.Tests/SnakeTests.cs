using System;
using System.Numerics;
using SlinkyEscape.Core;
using Xunit;

namespace SlinkyEscape.Tests;

public class SnakeTests
{
    [Fact]
    public void A_new_snake_is_straight_behind_its_head()
    {
        var snake = new Snake(new Vector2(200f, 100f), 0f, 5);

        Assert.Equal(5, snake.Segments.Count);
        for (var i = 0; i < snake.Segments.Count; i++)
        {
            Assert.Equal(200f - (i + 1) * Snake.SegmentSpacing, snake.Segments[i].X, 1);
            Assert.Equal(100f, snake.Segments[i].Y, 1);
        }
    }

    [Fact]
    public void The_head_never_turns_faster_than_the_turn_rate()
    {
        var snake = new Snake(new Vector2(200f, 200f), 0f, 5);

        // Asks for a full U-turn in a single tenth of a second.
        snake.Advance(MathF.PI, 100f, 4f, 0.1f);

        Assert.Equal(0.4f, MathF.Abs(snake.Heading), 3);
    }

    [Fact]
    public void Turning_takes_the_short_way_round()
    {
        var snake = new Snake(new Vector2(200f, 200f), 0.1f, 5);

        snake.Advance(-0.1f, 100f, 10f, 0.01f);

        Assert.True(snake.Heading < 0.1f, "Turned the long way round.");
    }

    [Fact]
    public void The_body_follows_the_path_of_the_head()
    {
        var snake = new Snake(new Vector2(100f, 100f), 0f, 6);

        // Right, then straight down: the body must go around the corner, not cut it.
        for (var i = 0; i < 30; i++)
        {
            snake.Advance(0f, 120f, 100f, 1f / 60f);
        }

        for (var i = 0; i < 60; i++)
        {
            snake.Advance(MathF.PI / 2f, 120f, 100f, 1f / 60f);
        }

        var corner = snake.Head with { Y = 100f };
        foreach (var segment in snake.Segments)
        {
            // Every segment lies on the vertical leg (x = corner) or on the horizontal one (y = 100).
            var onVertical = MathF.Abs(segment.X - corner.X) < 3f;
            var onHorizontal = MathF.Abs(segment.Y - 100f) < 3f;
            Assert.True(onVertical || onHorizontal, $"Segment {segment} cut the corner.");
        }
    }

    [Fact]
    public void Growing_adds_segments_at_the_tail_as_the_head_moves()
    {
        var snake = new Snake(new Vector2(100f, 100f), 0f, 5);
        snake.Grow(2);

        Assert.Equal(7, snake.SegmentCount);
        Assert.Equal(5, snake.Segments.Count);

        for (var i = 0; i < 30; i++)
        {
            snake.Advance(null, 120f, 4f, 1f / 60f);
        }

        Assert.Equal(7, snake.Segments.Count);
    }

    [Fact]
    public void Shrinking_and_cutting_never_go_below_the_minimum()
    {
        var snake = new Snake(new Vector2(300f, 100f), 0f, 10);

        Assert.Equal(4, snake.Shrink(4));
        Assert.Equal(6, snake.SegmentCount);
        Assert.Equal(3, snake.Shrink(50));
        Assert.Equal(Snake.MinSegments, snake.SegmentCount);
        Assert.Equal(Snake.MinSegments, snake.Segments.Count);
    }

    [Fact]
    public void Cutting_removes_everything_from_the_cut_to_the_tail()
    {
        var snake = new Snake(new Vector2(300f, 100f), 0f, 10);

        var lost = snake.CutAt(6);

        Assert.Equal(4, lost);
        Assert.Equal(6, snake.SegmentCount);
    }

    [Fact]
    public void The_neck_never_counts_as_touching_the_head()
    {
        // The tightest possible circle (speed / turn rate) must not make the head hit the neck.
        var rules = EscapeRules.Default;
        var snake = new Snake(new Vector2(300f, 300f), 0f, 6);
        for (var i = 0; i < 20; i++)
        {
            snake.Advance(snake.Heading + 1f, rules.SnakeSpeed, rules.TurnRate, 1f / 60f);
            Assert.False(snake.HeadTouchesBody());
        }
    }

    [Fact]
    public void A_long_snake_turning_in_circles_bites_its_own_body()
    {
        var rules = EscapeRules.Default;
        var snake = new Snake(new Vector2(300f, 300f), 0f, 30);
        var bitten = false;
        for (var i = 0; i < 240 && !bitten; i++)
        {
            snake.Advance(snake.Heading + 1f, rules.SnakeSpeed, rules.TurnRate, 1f / 60f);
            bitten = snake.HeadTouchesBody();
        }

        Assert.True(bitten);
    }
}
