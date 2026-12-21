using System;
using System.Collections.Generic;
using System.Numerics;

namespace SlinkyEscape.Core.Arena;

/// <summary>
/// Finds the shortest walkable route between two cells with A* ("A star"): it explores
/// cells in order of "distance walked so far + straight-line guess of what is left", so it
/// heads toward the goal first and only spreads out around obstacles.
/// </summary>
/// <remarks>
/// Moves go to the 8 neighbors; a diagonal costs √2 and may not squeeze between two blocked
/// corners. The grid is tiny (32 x 16 = 512 cells), so a simple list as the open set is fast
/// enough and much easier to read than a priority queue.
/// </remarks>
public static class Pathfinder
{
    private static readonly (int Dx, int Dy)[] Neighbors =
    {
        (1, 0), (-1, 0), (0, 1), (0, -1), (1, 1), (1, -1), (-1, 1), (-1, -1),
    };

    /// <summary>Route from <paramref name="start"/> to <paramref name="goal"/>, both included; empty if there is none.</summary>
    /// <param name="start">First cell (always allowed, even if blocked: the walker is already there).</param>
    /// <param name="goal">Last cell.</param>
    /// <param name="isWalkable">Tells which cells may be entered.</param>
    public static List<Cell> FindPath(Cell start, Cell goal, Func<Cell, bool> isWalkable)
    {
        var path = new List<Cell>();
        if (!StageMap.IsInside(start) || !StageMap.IsInside(goal) || !isWalkable(goal))
        {
            return path;
        }

        const int size = StageMap.Columns * StageMap.Rows;
        var walked = new float[size];
        var cameFrom = new int[size];
        var closed = new bool[size];
        Array.Fill(walked, float.MaxValue);
        Array.Fill(cameFrom, -1);

        var open = new List<int> { Index(start) };
        walked[Index(start)] = 0f;

        while (open.Count > 0)
        {
            // Pick the open cell with the best "walked + guess".
            var bestSlot = 0;
            var bestScore = float.MaxValue;
            for (var i = 0; i < open.Count; i++)
            {
                var score = walked[open[i]] + Guess(CellAt(open[i]), goal);
                if (score < bestScore)
                {
                    bestScore = score;
                    bestSlot = i;
                }
            }

            var current = open[bestSlot];
            open.RemoveAt(bestSlot);
            if (closed[current])
            {
                continue;
            }

            closed[current] = true;
            var cell = CellAt(current);
            if (cell == goal)
            {
                for (var step = current; step >= 0; step = cameFrom[step])
                {
                    path.Add(CellAt(step));
                }

                path.Reverse();
                return path;
            }

            foreach (var (dx, dy) in Neighbors)
            {
                var next = new Cell(cell.Column + dx, cell.Row + dy);
                if (!StageMap.IsInside(next) || closed[Index(next)] || !isWalkable(next))
                {
                    continue;
                }

                var diagonal = dx != 0 && dy != 0;
                if (diagonal && (!isWalkable(new Cell(cell.Column + dx, cell.Row)) || !isWalkable(new Cell(cell.Column, cell.Row + dy))))
                {
                    // No corner cutting: a body would scrape the wall.
                    continue;
                }

                var cost = walked[current] + (diagonal ? MathF.Sqrt(2f) : 1f);
                if (cost < walked[Index(next)])
                {
                    walked[Index(next)] = cost;
                    cameFrom[Index(next)] = current;
                    open.Add(Index(next));
                }
            }
        }

        return path;
    }

    /// <summary>
    /// True if a circle can slide in a straight line from <paramref name="from"/> to
    /// <paramref name="to"/> without touching a blocked cell. Used to skip waypoints, so
    /// chasers walk straight across open rooms instead of zigzagging from cell to cell.
    /// </summary>
    /// <param name="from">Start point.</param>
    /// <param name="to">End point.</param>
    /// <param name="radius">Radius of the moving circle.</param>
    /// <param name="isWalkable">Tells which cells may be crossed.</param>
    public static bool HasClearLine(Vector2 from, Vector2 to, float radius, Func<Cell, bool> isWalkable)
    {
        var distance = Vector2.Distance(from, to);
        var steps = Math.Max(1, (int)(distance / 8f));
        for (var i = 0; i <= steps; i++)
        {
            var point = Vector2.Lerp(from, to, i / (float)steps);
            if (TouchesBlocked(point, radius, isWalkable))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>True if a circle overlaps any cell that is not walkable.</summary>
    /// <param name="center">Circle center.</param>
    /// <param name="radius">Circle radius.</param>
    /// <param name="isWalkable">Tells which cells may be touched.</param>
    public static bool TouchesBlocked(Vector2 center, float radius, Func<Cell, bool> isWalkable)
    {
        var size = StageMap.CellSize;
        var minColumn = (int)MathF.Floor((center.X - radius) / size);
        var maxColumn = (int)MathF.Floor((center.X + radius) / size);
        var minRow = (int)MathF.Floor((center.Y - radius) / size);
        var maxRow = (int)MathF.Floor((center.Y + radius) / size);

        for (var row = minRow; row <= maxRow; row++)
        {
            for (var column = minColumn; column <= maxColumn; column++)
            {
                var cell = new Cell(column, row);
                if (!isWalkable(cell)
                    && Geometry.CircleOverlapsRect(center, radius, column * size, row * size, (column + 1) * size, (row + 1) * size))
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>Straight-line distance in cells ("octile": diagonals cost √2). Never overestimates, so A* stays exact.</summary>
    private static float Guess(Cell a, Cell b)
    {
        var dx = Math.Abs(a.Column - b.Column);
        var dy = Math.Abs(a.Row - b.Row);
        return Math.Max(dx, dy) + (MathF.Sqrt(2f) - 1f) * Math.Min(dx, dy);
    }

    private static int Index(Cell cell) => cell.Row * StageMap.Columns + cell.Column;

    private static Cell CellAt(int index) => new(index % StageMap.Columns, index / StageMap.Columns);
}
