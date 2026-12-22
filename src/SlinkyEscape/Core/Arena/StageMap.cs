using System;
using System.Collections.Generic;
using System.Numerics;

namespace SlinkyEscape.Core.Arena;

/// <summary>What a cell of the map is made of.</summary>
public enum Tile
{
    /// <summary>Plain floor.</summary>
    Floor,

    /// <summary>A wall or a big piece of furniture: blocks everyone.</summary>
    Wall,

    /// <summary>Furniture, a market stall or a parked car: blocks everyone, drawn differently from walls.</summary>
    Furniture,

    /// <summary>The empty terrarium the snake escaped from: blocks everyone.</summary>
    Terrarium,

    /// <summary>Wet or greasy floor: the snake turns much slower on it.</summary>
    Slippery,

    /// <summary>A stove burner, a rose bush or an open drain: hurts the snake while active.</summary>
    Hazard,

    /// <summary>A lawn sprinkler or a water channel: slows the snake while wet.</summary>
    Sprinkler,

    /// <summary>A traffic lane: cars drive along these rows.</summary>
    Road,

    /// <summary>The way out: a door, a gate or a ladder. Closed until the snake has eaten enough.</summary>
    Exit,
}

/// <summary>Who starts on a cell of the map.</summary>
public enum Spawn
{
    /// <summary>The snake's head (it starts facing right).</summary>
    Snake,

    /// <summary>The owner, who chases the snake.</summary>
    Owner,

    /// <summary>The family dog.</summary>
    Dog,

    /// <summary>The animal catcher.</summary>
    Catcher,

    /// <summary>A pedestrian who walks back and forth along the row.</summary>
    Walker,
}

/// <summary>A grid position: column and row.</summary>
/// <param name="Column">0 = leftmost column.</param>
/// <param name="Row">0 = top row.</param>
public readonly record struct Cell(int Column, int Row);

/// <summary>Someone that starts on a cell.</summary>
/// <param name="Kind">Who.</param>
/// <param name="Cell">Where.</param>
public readonly record struct SpawnPoint(Spawn Kind, Cell Cell);

/// <summary>
/// The level layout: a grid of tiles parsed from text, so a new level is a new block of
/// characters in <c>StageCatalog</c>, not new code.
/// </summary>
/// <remarks>
/// Legend: <c>#</c> wall, <c>T</c> furniture, <c>A</c> terrarium, <c>.</c> floor, <c>~</c>
/// slippery, <c>^</c> hazard, <c>w</c> sprinkler, <c>=</c> road, <c>E</c> exit; spawns
/// (on floor): <c>S</c> snake, <c>O</c> owner, <c>D</c> dog, <c>C</c> catcher, <c>p</c> walker.
/// </remarks>
public sealed class StageMap
{
    /// <summary>Size of a cell in arena pixels.</summary>
    public const float CellSize = 40f;

    /// <summary>Columns of every map: 32 x 40 = 1280 pixels, the width of the screen.</summary>
    public const int Columns = 32;

    /// <summary>Rows of every map: 16 x 40 = 640 pixels, leaving 80 pixels for the HUD.</summary>
    public const int Rows = 16;

    private readonly Tile[,] _tiles;

    private StageMap(Tile[,] tiles, IReadOnlyList<SpawnPoint> spawns, IReadOnlyList<Cell> exitCells, IReadOnlyList<int> laneRows)
    {
        _tiles = tiles;
        Spawns = spawns;
        ExitCells = exitCells;
        LaneRows = laneRows;
    }

    /// <summary>Width of the arena in pixels.</summary>
    public static float Width => Columns * CellSize;

    /// <summary>Height of the arena in pixels.</summary>
    public static float Height => Rows * CellSize;

    /// <summary>Everyone who starts somewhere on the map, in reading order.</summary>
    public IReadOnlyList<SpawnPoint> Spawns { get; }

    /// <summary>Cells of the exit (usually two, side by side, on the border).</summary>
    public IReadOnlyList<Cell> ExitCells { get; }

    /// <summary>Rows that contain road; each one is a traffic lane.</summary>
    public IReadOnlyList<int> LaneRows { get; }

    /// <summary>Center of the exit, in pixels.</summary>
    public Vector2 ExitCenter
    {
        get
        {
            var sum = Vector2.Zero;
            foreach (var cell in ExitCells)
            {
                sum += CenterOf(cell);
            }

            return ExitCells.Count == 0 ? Vector2.Zero : sum / ExitCells.Count;
        }
    }

    /// <summary>Where the snake's head starts.</summary>
    public Cell SnakeStart
    {
        get
        {
            foreach (var spawn in Spawns)
            {
                if (spawn.Kind == Spawn.Snake)
                {
                    return spawn.Cell;
                }
            }

            throw new InvalidOperationException("The map has no snake start.");
        }
    }

    /// <summary>
    /// Builds a map from text rows. Throws on a wrong size or an unknown character, so a
    /// typo in a level fails the tests instead of producing a strange level.
    /// </summary>
    /// <param name="rows">Exactly <see cref="Rows"/> strings of <see cref="Columns"/> characters.</param>
    public static StageMap Parse(IReadOnlyList<string> rows)
    {
        if (rows.Count != Rows)
        {
            throw new FormatException($"A map needs {Rows} rows, got {rows.Count}.");
        }

        var tiles = new Tile[Columns, Rows];
        var spawns = new List<SpawnPoint>();
        var exits = new List<Cell>();
        var lanes = new List<int>();

        for (var row = 0; row < Rows; row++)
        {
            var line = rows[row];
            if (line.Length != Columns)
            {
                throw new FormatException($"Row {row} has {line.Length} characters instead of {Columns}.");
            }

            for (var column = 0; column < Columns; column++)
            {
                var cell = new Cell(column, row);
                var character = line[column];
                tiles[column, row] = character switch
                {
                    '#' => Tile.Wall,
                    'T' => Tile.Furniture,
                    'A' => Tile.Terrarium,
                    '.' => Tile.Floor,
                    '~' => Tile.Slippery,
                    '^' => Tile.Hazard,
                    'w' => Tile.Sprinkler,
                    '=' => Tile.Road,
                    'E' => Tile.Exit,
                    'S' or 'O' or 'D' or 'C' or 'p' => Tile.Floor,
                    _ => throw new FormatException($"Unknown map character '{character}' at column {column}, row {row}."),
                };

                switch (character)
                {
                    case 'S': spawns.Add(new SpawnPoint(Spawn.Snake, cell)); break;
                    case 'O': spawns.Add(new SpawnPoint(Spawn.Owner, cell)); break;
                    case 'D': spawns.Add(new SpawnPoint(Spawn.Dog, cell)); break;
                    case 'C': spawns.Add(new SpawnPoint(Spawn.Catcher, cell)); break;
                    case 'p': spawns.Add(new SpawnPoint(Spawn.Walker, cell)); break;
                    case 'E': exits.Add(cell); break;
                }

                if (character == '=' && !lanes.Contains(row))
                {
                    lanes.Add(row);
                }
            }
        }

        return new StageMap(tiles, spawns, exits, lanes);
    }

    /// <summary>Tile of a cell; anything outside the map counts as wall.</summary>
    /// <param name="cell">Grid position.</param>
    public Tile TileAt(Cell cell) => IsInside(cell) ? _tiles[cell.Column, cell.Row] : Tile.Wall;

    /// <summary>Tile under a point.</summary>
    /// <param name="point">Arena position.</param>
    public Tile TileAt(Vector2 point) => TileAt(CellOf(point));

    /// <summary>True if the cell is on the map.</summary>
    /// <param name="cell">Grid position.</param>
    public static bool IsInside(Cell cell) =>
        cell.Column >= 0 && cell.Column < Columns && cell.Row >= 0 && cell.Row < Rows;

    /// <summary>True for tiles nobody can walk through (walls, furniture, the terrarium).</summary>
    /// <param name="tile">The tile.</param>
    public static bool IsBlocking(Tile tile) => tile is Tile.Wall or Tile.Furniture or Tile.Terrarium;

    /// <summary>Cell that contains a point.</summary>
    /// <param name="point">Arena position.</param>
    public static Cell CellOf(Vector2 point) =>
        new((int)MathF.Floor(point.X / CellSize), (int)MathF.Floor(point.Y / CellSize));

    /// <summary>Center of a cell, in pixels.</summary>
    /// <param name="cell">Grid position.</param>
    public static Vector2 CenterOf(Cell cell) =>
        new((cell.Column + 0.5f) * CellSize, (cell.Row + 0.5f) * CellSize);

    /// <summary>Every cell of a given tile.</summary>
    /// <param name="tile">The tile to look for.</param>
    public IEnumerable<Cell> CellsOf(Tile tile)
    {
        for (var row = 0; row < Rows; row++)
        {
            for (var column = 0; column < Columns; column++)
            {
                if (_tiles[column, row] == tile)
                {
                    yield return new Cell(column, row);
                }
            }
        }
    }
}
