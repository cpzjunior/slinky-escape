using System;
using System.Collections.Generic;
using System.Linq;
using SlinkyEscape.Core.Arena;

namespace SlinkyEscape.Core.Stages;

/// <summary>The stages of the story, in order.</summary>
public enum StageId
{
    /// <summary>The living room with the terrarium. Forgiving: crashes only cost some tail.</summary>
    LivingRoom,

    /// <summary>The kitchen: greasy floor and burners that switch on and off.</summary>
    Kitchen,

    /// <summary>The backyard: sprinklers, rose bushes and the dog.</summary>
    Backyard,

    /// <summary>The street: four lanes of traffic.</summary>
    Street,

    /// <summary>The street market: crowds walking between the stalls.</summary>
    Market,

    /// <summary>Secret stage: the dark sewers, with the animal catcher.</summary>
    Sewer,
}

/// <summary>A stage: its level, its rules and what opens it.</summary>
/// <param name="Id">Which stage.</param>
/// <param name="Rows">Level layout as text (see <see cref="StageMap"/> for the legend).</param>
/// <param name="Rules">Rules of the stage.</param>
/// <param name="StarsToUnlock">Total stars needed to play it.</param>
/// <param name="IsSecret">True for the secret stage: its name shows from the start, but not what waits there.</param>
public sealed record StageDefinition(StageId Id, string[] Rows, EscapeRules Rules, int StarsToUnlock, bool IsSecret = false)
{
    /// <summary>Parses the layout (each call builds a fresh map).</summary>
    public StageMap CreateMap() => StageMap.Parse(Rows);
}

/// <summary>
/// Every stage as data. Each one changes the rules, not only the layout, and the first one is
/// really easy on purpose: a player who has never played should escape on the first try.
/// The numbers were tuned with the balance simulation (see the stages chapter of the docs).
/// </summary>
public static class StageCatalog
{
    /// <summary>Stars a single stage can give.</summary>
    public const int StarsPerStage = 3;

    private static readonly StageDefinition[] Stages =
    {
        new(
            StageId.LivingRoom,
            new[]
            {
                "################################",
                "#AAA........#..................#",
                "#AAA........#..................#",
                "#..S........#.......TTTT.......#",
                "#...........#.......TTTT.......#",
                "#..........................T...#",
                "#.....TT...................T...#",
                "#.....TT.......................E",
                "#..............................E",
                "#.........TTT..................#",
                "#.........TTT.........###......#",
                "#.....................#........#",
                "#.......T.............#....TT..#",
                "#.......T.....O.......#....TT..#",
                "#..............................#",
                "################################",
            },
            EscapeRules.Default with
            {
                SnakeSpeed = 150f,
                FoodGoal = 8,
                ParSeconds = 75f,
                CrashesAreFatal = false,
                ChaserSpeedFactor = 0.8f,
                ChaserAimError = 70f,
                ChaserWakeSeconds = 3f,
                SpecialChance = 0.35f,
            },
            StarsToUnlock: 0),
        new(
            StageId.Kitchen,
            new[]
            {
                "################################",
                "#TTTTTT^^TTTTTT.......TTTTTTTTT#",
                "#..............................#",
                "#.S............................#",
                "#.........~~~~.................#",
                "#.........~~~~......TTTT^^.....#",
                "#.....TT............TTTT^^.....#",
                "#.....TT.......................#",
                "#..............~~~~............#",
                "#.......^^.....~~~~.....TT.....#",
                "#.......TT..............TT.....#",
                "#..........................~~~.#",
                "#....~~~.........TTTT......~~~.#",
                "#....~~~...O.....TTTT..........#",
                "#..............................#",
                "##############EE################",
            },
            EscapeRules.Default with
            {
                FoodGoal = 9,
                ParSeconds = 85f,
                HazardPeriodSeconds = 5f,
                ChaserSpeedFactor = 0.6f,
                ChaserAimError = 100f,
            },
            StarsToUnlock: 1),
        new(
            StageId.Backyard,
            new[]
            {
                "################################",
                "#TTTTTTTT......................#",
                "#..S...........^^^.............#",
                "#..............^^^......wwww...#",
                "#.......................wwww...#",
                "#...wwww...........T...........#",
                "#...wwww...........T.......^^..#",
                "#..................T.......^^..#",
                "#.........^^^..................#",
                "#..............................#",
                "#......TT.........wwww.........#",
                "#......TT....D....wwww.........#",
                "#..............................E",
                "#...^^.........................E",
                "#...^^...........O.......TTT...#",
                "################################",
            },
            EscapeRules.Default with
            {
                FoodGoal = 12,
                ParSeconds = 95f,
                SprinklerPeriodSeconds = 6f,
                ChaserSpeedFactor = 0.95f,
                ChaserAimError = 45f,
            },
            StarsToUnlock: 3),
        new(
            StageId.Street,
            new[]
            {
                "################################",
                "#..............................#",
                "#..S...................O.......#",
                "#.......T..........T...........#",
                "#..............................#",
                "#....T.........T.........T.....#",
                "#..............................#",
                "#==============================#",
                "#==============================#",
                "#..............................#",
                "#....T.........T.........T.....#",
                "#..............................#",
                "#.......T..........T...........#",
                "#..............................#",
                "#..............................#",
                "#############EE#################",
            },
            EscapeRules.Default with
            {
                FoodGoal = 12,
                ParSeconds = 100f,
                ChaserSpeedFactor = 0.95f,
                ChaserAimError = 40f,
                CarSpeed = 190f,
                CarGapMinSeconds = 1.8f,
                CarGapMaxSeconds = 3.6f,
            },
            StarsToUnlock: 5),
        new(
            StageId.Market,
            new[]
            {
                "################################",
                "#..............................#",
                "#.S.............p..............#",
                "#..............................#",
                "#...TTT....TTT....TTT....TTT...#",
                "#..............................#",
                "#.......p............p.........#",
                "#..............................#",
                "#.TTT....TTT....TTT....TTT.....#",
                "#..............................E",
                "#.....p...........p............E",
                "#..............................#",
                "#...TTT....TTT....TTT....TTT...#",
                "#.........p....O........D......#",
                "#..............................#",
                "################################",
            },
            EscapeRules.Default with
            {
                FoodGoal = 14,
                ParSeconds = 110f,
                ChaserSpeedFactor = 0.92f,
                ChaserAimError = 42f,
            },
            StarsToUnlock: 8),
        new(
            StageId.Sewer,
            new[]
            {
                "############################EE##",
                "#..............#...............#",
                "#.S............#.......^.......#",
                "#..............#...............#",
                "#wwwwwwwwww....#....wwwwwwwwwww#",
                "#..............................#",
                "#.....^..............#.........#",
                "#######....#######...#....######",
                "#..........#.........#.........#",
                "#..........#....^....#.........#",
                "#wwwwwww........wwwwwwwwwwwwwww#",
                "#..............................#",
                "#....#######.......#######.....#",
                "#.....C........^.........O.....#",
                "#..............................#",
                "################################",
            },
            EscapeRules.Default with
            {
                FoodGoal = 14,
                ParSeconds = 115f,
                VisionRadius = 90f,
                FlashlightRange = 280f,
                ChaserSpeedFactor = 0.95f,
                ChaserAimError = 35f,
            },
            StarsToUnlock: 10,
            IsSecret: true),
    };

    /// <summary>Every stage, in story order.</summary>
    public static IReadOnlyList<StageDefinition> All => Stages;

    /// <summary>Most stars a player can have.</summary>
    public static int MaxStars => Stages.Length * StarsPerStage;

    /// <summary>The definition of a stage.</summary>
    /// <param name="id">Which stage.</param>
    public static StageDefinition Get(StageId id) =>
        Stages.FirstOrDefault(stage => stage.Id == id) ?? throw new ArgumentOutOfRangeException(nameof(id), id, "Unknown stage.");

    /// <summary>The stage after this one, or null after the last.</summary>
    /// <param name="id">Current stage.</param>
    public static StageId? Next(StageId id)
    {
        var index = Array.FindIndex(Stages, stage => stage.Id == id);
        return index >= 0 && index + 1 < Stages.Length ? Stages[index + 1].Id : null;
    }
}
