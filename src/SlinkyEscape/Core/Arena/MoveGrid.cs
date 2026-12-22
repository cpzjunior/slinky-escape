using System;
using System.Numerics;

namespace SlinkyEscape.Core.Arena;

/// <summary>The four ways the snake can move.</summary>
public enum Direction
{
    /// <summary>Toward the top of the screen.</summary>
    Up,

    /// <summary>Toward the bottom of the screen.</summary>
    Down,

    /// <summary>Toward the left.</summary>
    Left,

    /// <summary>Toward the right.</summary>
    Right,
}

/// <summary>A square of the movement grid: column and row.</summary>
/// <param name="Column">0 = leftmost column.</param>
/// <param name="Row">0 = top row.</param>
public readonly record struct GridPos(int Column, int Row)
{
    /// <summary>The neighboring square in a direction.</summary>
    /// <param name="direction">Which way.</param>
    public GridPos Step(Direction direction) => direction switch
    {
        Direction.Up => new GridPos(Column, Row - 1),
        Direction.Down => new GridPos(Column, Row + 1),
        Direction.Left => new GridPos(Column - 1, Row),
        _ => new GridPos(Column + 1, Row),
    };
}

/// <summary>
/// The grid the snake moves on. It is twice as fine as the level map: every map tile of 40
/// pixels is 2 x 2 squares of 20 pixels, so the levels stay as they are and the snake still
/// has room to turn in a corridor two tiles wide.
/// </summary>
public static class MoveGrid
{
    /// <summary>Size of a square in arena pixels.</summary>
    public const float SquareSize = StageMap.CellSize / 2f;

    /// <summary>Squares per row: 64.</summary>
    public const int Columns = StageMap.Columns * 2;

    /// <summary>Squares per column: 32.</summary>
    public const int Rows = StageMap.Rows * 2;

    /// <summary>Center of a square, in arena pixels.</summary>
    /// <param name="square">The square.</param>
    public static Vector2 CenterOf(GridPos square) =>
        new((square.Column + 0.5f) * SquareSize, (square.Row + 0.5f) * SquareSize);

    /// <summary>The square that contains a point.</summary>
    /// <param name="point">Arena position.</param>
    public static GridPos Of(Vector2 point) =>
        new((int)MathF.Floor(point.X / SquareSize), (int)MathF.Floor(point.Y / SquareSize));

    /// <summary>The map tile a square belongs to.</summary>
    /// <param name="square">The square.</param>
    public static Cell TileOf(GridPos square) =>
        new((int)MathF.Floor(square.Column / 2f), (int)MathF.Floor(square.Row / 2f));

    /// <summary>True if the square is on the grid.</summary>
    /// <param name="square">The square.</param>
    public static bool IsInside(GridPos square) =>
        square.Column >= 0 && square.Column < Columns && square.Row >= 0 && square.Row < Rows;

    /// <summary>Unit vector of a direction (screen Y grows downward).</summary>
    /// <param name="direction">The direction.</param>
    public static Vector2 VectorOf(Direction direction) => direction switch
    {
        Direction.Up => -Vector2.UnitY,
        Direction.Down => Vector2.UnitY,
        Direction.Left => -Vector2.UnitX,
        _ => Vector2.UnitX,
    };

    /// <summary>The direction that goes back the way it came.</summary>
    /// <param name="direction">The direction.</param>
    public static Direction Opposite(Direction direction) => direction switch
    {
        Direction.Up => Direction.Down,
        Direction.Down => Direction.Up,
        Direction.Left => Direction.Right,
        _ => Direction.Left,
    };

    /// <summary>True for left and right.</summary>
    /// <param name="direction">The direction.</param>
    public static bool IsHorizontal(Direction direction) => direction is Direction.Left or Direction.Right;

    /// <summary>
    /// Turns a wanted direction (any vector, from keys, the mouse or a stick) into one of the
    /// four directions. When the vector points diagonally, the axis <b>across</b> the current
    /// movement wins: going down, "left + up" means "turn left". That is the only choice that
    /// turns the snake at once, and it is what players expect when they press two keys.
    /// </summary>
    /// <param name="wanted">Wanted direction; zero means none.</param>
    /// <param name="current">Direction the snake is moving in.</param>
    /// <returns>The direction, or null for no wish.</returns>
    public static Direction? Quantize(Vector2 wanted, Direction current)
    {
        const float deadZone = 0.0001f;
        var horizontal = MathF.Abs(wanted.X) > deadZone ? (wanted.X < 0f ? Direction.Left : Direction.Right) : (Direction?)null;
        var vertical = MathF.Abs(wanted.Y) > deadZone ? (wanted.Y < 0f ? Direction.Up : Direction.Down) : (Direction?)null;
        if (horizontal is null || vertical is null)
        {
            return horizontal ?? vertical;
        }

        // A clearly dominant axis (a mouse far to one side, a stick pushed mostly one way) wins.
        var ratio = MathF.Abs(wanted.X) / MathF.Abs(wanted.Y);
        if (ratio > 2.5f)
        {
            return horizontal;
        }

        if (ratio < 0.4f)
        {
            return vertical;
        }

        return IsHorizontal(current) ? vertical : horizontal;
    }
}
