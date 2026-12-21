using System.Collections.Generic;
using System.Numerics;
using SlinkyEscape.Core;
using SlinkyEscape.Core.Arena;
using SlinkyEscape.Core.Events;

namespace SlinkyEscape.Tests;

/// <summary>Small helpers that build exact situations for the tests.</summary>
internal static class TestMaps
{
    /// <summary>
    /// An empty room with walls all around, an exit on the right wall (rows 7 and 8) and the
    /// given characters placed on top. The snake starts at column 4, row 7, facing right,
    /// unless a placement puts 'S' elsewhere.
    /// </summary>
    public static StageMap Room(params (int Column, int Row, char Tile)[] placements)
    {
        var rows = new char[StageMap.Rows][];
        for (var row = 0; row < StageMap.Rows; row++)
        {
            rows[row] = new char[StageMap.Columns];
            for (var column = 0; column < StageMap.Columns; column++)
            {
                var border = row == 0 || row == StageMap.Rows - 1 || column == 0 || column == StageMap.Columns - 1;
                rows[row][column] = border ? '#' : '.';
            }
        }

        rows[7][StageMap.Columns - 1] = 'E';
        rows[8][StageMap.Columns - 1] = 'E';
        var hasSnake = false;
        foreach (var (column, row, tile) in placements)
        {
            rows[row][column] = tile;
            hasSnake |= tile == 'S';
        }

        if (!hasSnake)
        {
            rows[7][4] = 'S';
        }

        var lines = new List<string>();
        foreach (var row in rows)
        {
            lines.Add(new string(row));
        }

        return StageMap.Parse(lines);
    }

    /// <summary>Rules for tests: no special items, no random surprises.</summary>
    public static EscapeRules Calm => EscapeRules.Default with { SpecialChance = 0f, ChaserWakeSeconds = 0f, ChaserAimError = 0f };

    /// <summary>Center of a cell.</summary>
    public static Vector2 At(int column, int row) => StageMap.CenterOf(new Cell(column, row));

    /// <summary>Creates an escape, skips the countdown and clears the random food.</summary>
    public static EscapeRun Start(StageMap map, EscapeRules rules, EventBus events, int seed = 1)
    {
        var run = new EscapeRun(map, rules, events, seed);
        run.Update(EscapeRun.CountdownSeconds + 0.01f, SnakeCommand.Straight);
        for (var i = 0; i < 200 && run.Phase == EscapePhase.Countdown; i++)
        {
            run.Update(EscapeRun.MaxStepSeconds, SnakeCommand.Straight);
        }

        run.ClearPickups();
        run.ClearVehicles();
        return run;
    }

    /// <summary>Runs steps of 1/60 s while the escape is not over.</summary>
    public static void Step(EscapeRun run, float seconds, SnakeCommand command)
    {
        for (var t = 0f; t < seconds && run.Phase != EscapePhase.Over; t += 1f / 60f)
        {
            run.Update(1f / 60f, command);
        }
    }
}
