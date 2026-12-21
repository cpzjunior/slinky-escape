using System;
using System.Collections.Generic;
using System.Numerics;
using SlinkyEscape.Core.Arena;

namespace SlinkyEscape.Core;

/// <summary>A car driving along a lane. Cars are axis-aligned rectangles: lanes are horizontal.</summary>
public sealed class Vehicle
{
    /// <summary>Length of a car (along the lane).</summary>
    public const float Length = 74f;

    /// <summary>Width of a car (across the lane).</summary>
    public const float Width = 30f;

    /// <summary>Creates a car.</summary>
    /// <param name="row">Lane row.</param>
    /// <param name="x">Horizontal position of its center.</param>
    /// <param name="direction">+1 drives right, -1 drives left.</param>
    /// <param name="variant">Look of the car (color), chosen at random.</param>
    public Vehicle(int row, float x, int direction, int variant)
    {
        Row = row;
        X = x;
        Direction = direction;
        Variant = variant;
    }

    /// <summary>Lane row.</summary>
    public int Row { get; }

    /// <summary>Horizontal position of the center.</summary>
    public float X { get; private set; }

    /// <summary>+1 drives right, -1 drives left.</summary>
    public int Direction { get; }

    /// <summary>Look of the car (color), for drawing only.</summary>
    public int Variant { get; }

    /// <summary>Center of the car.</summary>
    public Vector2 Center => new(X, (Row + 0.5f) * StageMap.CellSize);

    /// <summary>Left edge.</summary>
    public float Left => X - Length / 2f;

    /// <summary>Right edge.</summary>
    public float Right => X + Length / 2f;

    /// <summary>Top edge.</summary>
    public float Top => Center.Y - Width / 2f;

    /// <summary>Bottom edge.</summary>
    public float Bottom => Center.Y + Width / 2f;

    /// <summary>True if a circle touches the car.</summary>
    /// <param name="center">Circle center.</param>
    /// <param name="radius">Circle radius.</param>
    public bool Touches(Vector2 center, float radius) => Geometry.CircleOverlapsRect(center, radius, Left, Top, Right, Bottom);

    /// <summary>Drives forward.</summary>
    /// <param name="speed">Pixels per second.</param>
    /// <param name="deltaSeconds">Step length.</param>
    public void Move(float speed, float deltaSeconds) => X += Direction * speed * deltaSeconds;
}

/// <summary>A pedestrian who walks back and forth along a row, turning at walls.</summary>
public sealed class Walker
{
    /// <summary>Body radius.</summary>
    public const float Radius = 15f;

    /// <summary>Creates a walker.</summary>
    /// <param name="position">Starting position.</param>
    /// <param name="direction">+1 walks right, -1 walks left.</param>
    /// <param name="variant">Look (clothes color), for drawing only.</param>
    public Walker(Vector2 position, int direction, int variant)
    {
        Position = position;
        Direction = direction;
        Variant = variant;
    }

    /// <summary>Current position.</summary>
    public Vector2 Position { get; private set; }

    /// <summary>+1 walks right, -1 walks left.</summary>
    public int Direction { get; private set; }

    /// <summary>Look (clothes color), for drawing only.</summary>
    public int Variant { get; }

    /// <summary>Walks, turning around before entering a cell it may not enter.</summary>
    /// <param name="speed">Pixels per second.</param>
    /// <param name="isWalkable">Cells a walker may enter.</param>
    /// <param name="deltaSeconds">Step length.</param>
    public void Move(float speed, Func<Cell, bool> isWalkable, float deltaSeconds)
    {
        var next = Position + new Vector2(Direction * speed * deltaSeconds, 0f);
        if (Pathfinder.TouchesBlocked(next, Radius, isWalkable))
        {
            Direction = -Direction;
            return;
        }

        Position = next;
    }
}

/// <summary>
/// Cars on every lane of the map: each lane releases a car after a random pause and removes it
/// once it leaves the screen. Lanes alternate direction, like a real two-way street.
/// </summary>
public sealed class Traffic
{
    /// <summary>How far ahead of a car (pixels) a road cell already counts as busy for pedestrians.</summary>
    private const float BusyDistance = 150f;

    private readonly List<Vehicle> _vehicles = new();
    private readonly IReadOnlyList<int> _lanes;
    private readonly float[] _timers;
    private readonly Random _random;
    private readonly EscapeRules _rules;

    /// <summary>Creates the traffic and lets it run for a few seconds, so the lanes are not empty at the start.</summary>
    /// <param name="lanes">Lane rows from the map.</param>
    /// <param name="rules">Car speed and gaps.</param>
    /// <param name="random">Seeded randomness.</param>
    public Traffic(IReadOnlyList<int> lanes, EscapeRules rules, Random random)
    {
        _lanes = lanes;
        _rules = rules;
        _random = random;
        _timers = new float[lanes.Count];
        for (var i = 0; i < _timers.Length; i++)
        {
            _timers[i] = NextGap() * 0.5f;
        }

        for (var warmUp = 0; warmUp < 6 * 30; warmUp++)
        {
            Update(1f / 30f);
        }
    }

    /// <summary>Cars currently on screen.</summary>
    public IReadOnlyList<Vehicle> Vehicles => _vehicles;

    /// <summary>Moves the cars and releases new ones.</summary>
    /// <param name="deltaSeconds">Step length.</param>
    public void Update(float deltaSeconds)
    {
        foreach (var vehicle in _vehicles)
        {
            vehicle.Move(_rules.CarSpeed, deltaSeconds);
        }

        _vehicles.RemoveAll(v => v.Right < -Vehicle.Length || v.Left > StageMap.Width + Vehicle.Length);

        for (var lane = 0; lane < _lanes.Count; lane++)
        {
            _timers[lane] -= deltaSeconds;
            if (_timers[lane] > 0f)
            {
                continue;
            }

            _timers[lane] = NextGap();
            var direction = lane % 2 == 0 ? 1 : -1;
            var x = direction > 0 ? -Vehicle.Length / 2f : StageMap.Width + Vehicle.Length / 2f;
            _vehicles.Add(new Vehicle(_lanes[lane], x, direction, _random.Next(4)));
        }
    }

    /// <summary>Adds a car (tests only).</summary>
    /// <param name="vehicle">The car.</param>
    internal void Add(Vehicle vehicle) => _vehicles.Add(vehicle);

    /// <summary>Removes every car (tests only).</summary>
    internal void Clear() => _vehicles.Clear();

    /// <summary>True if a car is on, or about to drive over, a road cell.</summary>
    /// <param name="cell">The cell.</param>
    public bool IsBusy(Cell cell)
    {
        var center = StageMap.CenterOf(cell);
        foreach (var vehicle in _vehicles)
        {
            if (vehicle.Row != cell.Row)
            {
                continue;
            }

            // Distance from the car's front bumper to the cell, measured along its direction.
            var ahead = (center.X - vehicle.X) * vehicle.Direction;
            if (ahead > -Vehicle.Length / 2f - StageMap.CellSize / 2f && ahead < BusyDistance)
            {
                return true;
            }
        }

        return false;
    }

    private float NextGap() =>
        _rules.CarGapMinSeconds + (float)_random.NextDouble() * (_rules.CarGapMaxSeconds - _rules.CarGapMinSeconds);
}
