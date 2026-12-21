using System;
using System.Collections.Generic;
using System.Numerics;
using SlinkyEscape.Core.Arena;
using SlinkyEscape.Core.Chasers;
using SlinkyEscape.Core.Events;

namespace SlinkyEscape.Core;

/// <summary>Where an escape is in its life.</summary>
public enum EscapePhase
{
    /// <summary>3, 2, 1...</summary>
    Countdown,

    /// <summary>The snake is moving.</summary>
    Running,

    /// <summary>Escaped, caught or crashed.</summary>
    Over,
}

/// <summary>Read-only view of an escape, for controllers (the bot) and for drawing.</summary>
public interface IEscapeView
{
    /// <summary>The level.</summary>
    StageMap Map { get; }

    /// <summary>Current rules.</summary>
    EscapeRules Rules { get; }

    /// <summary>The snake.</summary>
    Snake Snake { get; }

    /// <summary>Everyone chasing the snake.</summary>
    IReadOnlyList<Chaser> Chasers { get; }

    /// <summary>Cars on the road.</summary>
    IReadOnlyList<Vehicle> Vehicles { get; }

    /// <summary>Pedestrians.</summary>
    IReadOnlyList<Walker> Walkers { get; }

    /// <summary>Food lying on the floor.</summary>
    IReadOnlyList<Food> Foods { get; }

    /// <summary>Special items lying on the floor.</summary>
    IReadOnlyList<SpecialItem> Specials { get; }

    /// <summary>Food in the hunger meter.</summary>
    int FoodEaten { get; }

    /// <summary>True once the exit is open.</summary>
    bool ExitOpen { get; }

    /// <summary>Current phase.</summary>
    EscapePhase Phase { get; }

    /// <summary>Seconds since "GO".</summary>
    float ElapsedSeconds { get; }

    /// <summary>True while hazards hurt.</summary>
    bool HazardsActive { get; }

    /// <summary>True while sprinklers are wet.</summary>
    bool SprinklersWet { get; }

    /// <summary>True if the snake cannot enter a cell right now (walls, active hazards, the closed exit).</summary>
    /// <param name="cell">The cell.</param>
    bool IsBlockedForSnake(Cell cell);
}

/// <summary>
/// One escape attempt: the rules of the game, with no drawing and no MonoGame. The scene feeds
/// it a <see cref="SnakeCommand"/> every frame, and it reports what happened through events.
/// Everything random comes from the seed, so a test (or a balance simulation) can replay
/// exactly the same situation.
/// </summary>
public sealed class EscapeRun : IEscapeView
{
    /// <summary>Length of the countdown before the snake moves.</summary>
    public const float CountdownSeconds = 3f;

    /// <summary>Longest step accepted; a slow frame is simulated as several normal ones' worth at most.</summary>
    public const float MaxStepSeconds = 1f / 30f;

    /// <summary>Speed multiplier of the hot pepper.</summary>
    public const float PepperSpeedFactor = 1.45f;

    /// <summary>Seconds the hot pepper lasts.</summary>
    public const float PepperSeconds = 4f;

    /// <summary>Speed multiplier of the ice cube.</summary>
    public const float IceSpeedFactor = 0.6f;

    /// <summary>Turn rate multiplier of the ice cube.</summary>
    public const float IceTurnFactor = 1.25f;

    /// <summary>Seconds the ice cube lasts.</summary>
    public const float IceSeconds = 5f;

    /// <summary>Tail segments the pill removes.</summary>
    public const int PillSegments = 4;

    /// <summary>Seconds the bell keeps the chasers busy.</summary>
    public const float BellSeconds = 5f;

    /// <summary>New food never appears closer than this to the head (no free food under the nose).</summary>
    private const float SpawnClearance = 110f;

    /// <summary>A car may run over the tail at most once per this many seconds (debounce).</summary>
    private const float CarCutCooldownSeconds = 0.6f;

    /// <summary>A chaser may step on the tail at most once per this many seconds (debounce).</summary>
    private const float ChaserCutCooldownSeconds = 1.2f;

    private readonly IEventBus _events;
    private readonly Random _spawnRandom;
    private readonly Random _aiRandom;
    private readonly List<Chaser> _chasers = new();
    private readonly List<Walker> _walkers = new();
    private readonly List<Food> _foods = new();
    private readonly List<SpecialItem> _specials = new();
    private readonly List<Cell> _foodCells = new();
    private readonly Traffic _traffic;
    private readonly ChaserContextFactory _contextFactory;
    private float _countdown = CountdownSeconds;
    private int _lastTick = (int)CountdownSeconds + 1;
    private bool _chasersAwake;
    private float _pepper;
    private float _ice;
    private float _bell;
    private float _invulnerable;
    private float _carCutCooldown;
    private int _specialsEaten;

    // Where the head was before the last move: a bounce puts it back there.
    private Vector2 _previousHead;

    /// <summary>Sets up the level: snake, chasers, walkers, traffic and the first food.</summary>
    /// <param name="map">The level.</param>
    /// <param name="rules">Rules of this escape.</param>
    /// <param name="events">Where events are published.</param>
    /// <param name="seed">Seed of every random choice.</param>
    public EscapeRun(StageMap map, EscapeRules rules, IEventBus events, int seed)
    {
        Map = map;
        Rules = rules;
        _events = events;
        _spawnRandom = new Random(seed);
        _aiRandom = new Random(unchecked(seed * 31 + 7));

        Snake = new Snake(StageMap.CenterOf(map.SnakeStart), 0f, rules.StartSegments);
        foreach (var spawn in map.Spawns)
        {
            if (ChaserCatalog.FromSpawn(spawn.Kind) is { } kind)
            {
                _chasers.Add(new Chaser(ChaserCatalog.Get(kind), StageMap.CenterOf(spawn.Cell)));
            }
            else if (spawn.Kind == Spawn.Walker)
            {
                _walkers.Add(new Walker(StageMap.CenterOf(spawn.Cell), _spawnRandom.Next(2) == 0 ? -1 : 1, _spawnRandom.Next(4)));
            }
        }

        _foodCells.AddRange(FindFoodCells(map));

        _traffic = new Traffic(map.LaneRows, rules, _spawnRandom);
        _contextFactory = new ChaserContextFactory(this);
        RefillFood();
    }

    /// <inheritdoc />
    public StageMap Map { get; }

    /// <inheritdoc />
    public EscapeRules Rules { get; }

    /// <inheritdoc />
    public Snake Snake { get; }

    /// <inheritdoc />
    public IReadOnlyList<Chaser> Chasers => _chasers;

    /// <inheritdoc />
    public IReadOnlyList<Vehicle> Vehicles => _traffic.Vehicles;

    /// <inheritdoc />
    public IReadOnlyList<Walker> Walkers => _walkers;

    /// <inheritdoc />
    public IReadOnlyList<Food> Foods => _foods;

    /// <inheritdoc />
    public IReadOnlyList<SpecialItem> Specials => _specials;

    /// <inheritdoc />
    public int FoodEaten { get; private set; }

    /// <inheritdoc />
    public bool ExitOpen { get; private set; }

    /// <inheritdoc />
    public EscapePhase Phase { get; private set; } = EscapePhase.Countdown;

    /// <inheritdoc />
    public float ElapsedSeconds { get; private set; }

    /// <summary>Seconds left in the countdown.</summary>
    public float CountdownLeft => _countdown;

    /// <summary>Final numbers, once <see cref="Phase"/> is <see cref="EscapePhase.Over"/>.</summary>
    public EscapeResult? Result { get; private set; }

    /// <summary>Seconds left of the hot pepper (0 when inactive).</summary>
    public float PepperSecondsLeft => _pepper;

    /// <summary>Seconds left of the ice cube (0 when inactive).</summary>
    public float IceSecondsLeft => _ice;

    /// <summary>Seconds left of the bell (0 when inactive).</summary>
    public float BellSecondsLeft => _bell;

    /// <summary>Seconds left of the blinking after a bump (0 when inactive).</summary>
    public float InvulnerableSecondsLeft => _invulnerable;

    /// <inheritdoc />
    public bool HazardsActive => IsOnInCycle(Rules.HazardPeriodSeconds);

    /// <inheritdoc />
    public bool SprinklersWet => IsOnInCycle(Rules.SprinklerPeriodSeconds);

    /// <summary>
    /// Fraction (0 to 1) of the current hazard on/off period that has passed. Used to warn the
    /// player shortly before a burner switches on.
    /// </summary>
    public float HazardCycleProgress => CycleProgress(Rules.HazardPeriodSeconds);

    /// <summary>Fraction (0 to 1) of the current sprinkler on/off period that has passed.</summary>
    public float SprinklerCycleProgress => CycleProgress(Rules.SprinklerPeriodSeconds);

    /// <inheritdoc />
    public bool IsBlockedForSnake(Cell cell)
    {
        var tile = Map.TileAt(cell);
        return StageMap.IsBlocking(tile)
            || (tile == Tile.Hazard && HazardsActive)
            || (tile == Tile.Exit && !ExitOpen);
    }

    /// <summary>Advances the escape by one step.</summary>
    /// <param name="deltaSeconds">Frame duration (capped at <see cref="MaxStepSeconds"/>).</param>
    /// <param name="command">What the snake's controller wants.</param>
    public void Update(float deltaSeconds, SnakeCommand command)
    {
        var dt = Math.Clamp(deltaSeconds, 0f, MaxStepSeconds);
        switch (Phase)
        {
            case EscapePhase.Countdown:
                UpdateCountdown(dt);
                return;
            case EscapePhase.Over:
                return;
        }

        ElapsedSeconds += dt;
        UpdateTimers(dt);
        _traffic.Update(dt);
        foreach (var walker in _walkers)
        {
            walker.Move(Rules.WalkerSpeed, IsWalkableForWalker, dt);
        }

        MoveSnake(command, dt);
        if (Phase == EscapePhase.Over || CheckExit() || CheckCrashes() || CheckChasers())
        {
            return;
        }

        CheckTraffic();
        EatWhatIsUnderTheHead();
        UpdateChasers(dt);
        CheckChasers();
    }

    /// <summary>Removes every food and special item (tests set up exact situations with it).</summary>
    internal void ClearPickups()
    {
        _foods.Clear();
        _specials.Clear();
    }

    /// <summary>Puts a food at an exact point (tests only). The floor is not refilled until something is eaten.</summary>
    /// <param name="position">Where.</param>
    internal void AddFood(Vector2 position) => _foods.Add(new Food(position, 0));

    /// <summary>Puts a special item at an exact point (tests only).</summary>
    /// <param name="kind">Which item.</param>
    /// <param name="position">Where.</param>
    internal void AddSpecial(SpecialKind kind, Vector2 position) => _specials.Add(new SpecialItem(kind, position));

    /// <summary>Puts a car on a lane (tests only).</summary>
    /// <param name="vehicle">The car.</param>
    internal void AddVehicle(Vehicle vehicle) => _traffic.Add(vehicle);

    /// <summary>Removes every car (tests only).</summary>
    internal void ClearVehicles() => _traffic.Clear();

    /// <summary>Ends the escape at once (debug keys F9 and F10). A forced escape counts the goal as eaten.</summary>
    /// <param name="escaped">True to escape, false to be caught.</param>
    public void ForceEnd(bool escaped)
    {
        if (Phase == EscapePhase.Over)
        {
            return;
        }

        if (escaped)
        {
            FoodEaten = Math.Max(FoodEaten, Rules.FoodGoal);
            End(EndCause.Escaped, Map.ExitCenter, null, null);
        }
        else
        {
            End(EndCause.Caught, Snake.Head, _chasers.Count > 0 ? _chasers[0].Profile.Kind : ChaserKind.Owner, null);
        }
    }

    private void UpdateCountdown(float dt)
    {
        _countdown -= dt;
        var tick = (int)MathF.Ceiling(_countdown);
        if (tick < _lastTick && tick > 0)
        {
            _lastTick = tick;
            _events.Publish(new CountdownTicked(tick));
        }

        if (_countdown <= 0f)
        {
            _countdown = 0f;
            Phase = EscapePhase.Running;
            _events.Publish(new EscapeStarted());
        }
    }

    private void UpdateTimers(float dt)
    {
        if (!_chasersAwake && ElapsedSeconds >= Rules.ChaserWakeSeconds)
        {
            _chasersAwake = true;
            foreach (var chaser in _chasers)
            {
                chaser.Wake();
            }

            _events.Publish(new ChasersWoke());
        }

        _invulnerable = MathF.Max(0f, _invulnerable - dt);
        _carCutCooldown = MathF.Max(0f, _carCutCooldown - dt);
        TickEffect(ref _pepper, SpecialKind.Pepper, dt);
        TickEffect(ref _ice, SpecialKind.Ice, dt);
        if (_bell > 0f)
        {
            TickEffect(ref _bell, SpecialKind.Bell, dt);
            if (_bell <= 0f)
            {
                foreach (var chaser in _chasers)
                {
                    chaser.StopDistraction();
                }
            }
        }

        for (var i = _specials.Count - 1; i >= 0; i--)
        {
            _specials[i].AgeSeconds += dt;
            if (_specials[i].AgeSeconds >= Rules.SpecialLifetimeSeconds)
            {
                _specials.RemoveAt(i);
            }
        }
    }

    private void TickEffect(ref float timer, SpecialKind kind, float dt)
    {
        if (timer <= 0f)
        {
            return;
        }

        timer = MathF.Max(0f, timer - dt);
        if (timer <= 0f)
        {
            _events.Publish(new SpecialEnded(kind));
        }
    }

    private void MoveSnake(SnakeCommand command, float dt)
    {
        var tile = Map.TileAt(Snake.Head);
        var speed = Rules.SnakeSpeed;
        var turn = Rules.TurnRate;
        if (_pepper > 0f)
        {
            speed *= PepperSpeedFactor;
        }

        if (_ice > 0f)
        {
            speed *= IceSpeedFactor;
            turn *= IceTurnFactor;
        }

        if (tile == Tile.Sprinkler && SprinklersWet)
        {
            speed *= Rules.WetSpeedFactor;
        }

        if (tile == Tile.Slippery)
        {
            turn *= Rules.SlipperyTurnFactor;
        }

        float? target = command.HasDirection ? Geometry.AngleOf(command.Direction) : null;
        _previousHead = Snake.Head;
        Snake.Advance(target, speed, turn, dt);
    }

    /// <summary>The head entered the open exit: escaped.</summary>
    private bool CheckExit()
    {
        if (!ExitOpen)
        {
            return false;
        }

        foreach (var cell in Map.ExitCells)
        {
            if (Vector2.Distance(Snake.Head, StageMap.CenterOf(cell)) < StageMap.CellSize * 0.6f)
            {
                End(EndCause.Escaped, Map.ExitCenter, null, null);
                return true;
            }
        }

        return false;
    }

    /// <summary>Walls, hazards, the own body, cars and pedestrians against the head.</summary>
    private bool CheckCrashes()
    {
        var head = Snake.Head;
        if (FindBlockedContact(head, Snake.HeadRadius) is { } wall)
        {
            return Crash(wall.Cause, wall.Point, blocksTheWay: true);
        }

        if (_invulnerable > 0f)
        {
            return false;
        }

        var segment = Snake.FindSegmentTouching(head, Snake.HeadRadius, Snake.NeckSegments);
        if (segment >= 0)
        {
            return Crash(CrashCause.OwnBody, Snake.Segments[segment], blocksTheWay: false);
        }

        foreach (var vehicle in _traffic.Vehicles)
        {
            if (vehicle.Touches(head, Snake.HeadRadius))
            {
                var point = Geometry.ClosestPointOnRect(head, vehicle.Left, vehicle.Top, vehicle.Right, vehicle.Bottom);
                return Crash(CrashCause.Car, point, blocksTheWay: false);
            }
        }

        foreach (var walker in _walkers)
        {
            if (Geometry.CirclesOverlap(head, Snake.HeadRadius, walker.Position, Walker.Radius))
            {
                return Crash(CrashCause.Walker, walker.Position, blocksTheWay: false);
            }
        }

        return false;
    }

    /// <summary>
    /// Handles a crash: game over in strict stages; otherwise a bounce, a shorter tail, one food
    /// less and a short blink. Walls always push back, even while blinking.
    /// </summary>
    /// <returns>True if the escape ended.</returns>
    private bool Crash(CrashCause cause, Vector2 point, bool blocksTheWay)
    {
        if (Rules.CrashesAreFatal && _invulnerable <= 0f)
        {
            End(EndCause.Crashed, Snake.Head, null, cause);
            return true;
        }

        // Bounce off the obstacle, like a ball: the heading is mirrored on the surface.
        var normal = Snake.Head - point;
        normal = normal.LengthSquared() > 0.0001f ? Vector2.Normalize(normal) : -Snake.Forward;
        var bounced = Geometry.Reflect(Snake.Forward, normal);
        if (blocksTheWay || _invulnerable <= 0f)
        {
            Snake.Bounce(_previousHead, Geometry.AngleOf(bounced));
        }

        if (_invulnerable > 0f)
        {
            return false;
        }

        var lost = Snake.Shrink(Rules.CrashPenaltySegments);
        FoodEaten = Math.Max(0, FoodEaten - 1);
        _invulnerable = Rules.InvulnerableSeconds;
        _events.Publish(new SnakeBumped(point, cause, lost));
        return false;
    }

    /// <summary>Cars running over the tail (the head was checked in <see cref="CheckCrashes"/>).</summary>
    private void CheckTraffic()
    {
        if (_invulnerable > 0f || _carCutCooldown > 0f)
        {
            return;
        }

        foreach (var vehicle in _traffic.Vehicles)
        {
            for (var i = 0; i < Snake.Segments.Count; i++)
            {
                if (vehicle.Touches(Snake.Segments[i], Snake.BodyRadius))
                {
                    CutTail(i, Snake.Segments[i], byCar: true);
                    _carCutCooldown = CarCutCooldownSeconds;
                    return;
                }
            }
        }
    }

    /// <summary>A chaser on the head catches the snake; a chaser on the body steps on the tail.</summary>
    /// <returns>True if the snake was caught.</returns>
    private bool CheckChasers()
    {
        foreach (var chaser in _chasers)
        {
            if (chaser.State == ChaserState.Waiting)
            {
                continue;
            }

            if (Vector2.Distance(chaser.Position, Snake.Head) < chaser.CatchDistance)
            {
                End(EndCause.Caught, Snake.Head, chaser.Profile.Kind, null);
                return true;
            }

            if (_invulnerable > 0f || chaser.TailCooldown > 0f)
            {
                continue;
            }

            var segment = Snake.FindSegmentTouching(chaser.Position, chaser.Profile.Radius, Snake.NeckSegments);
            if (segment >= 0)
            {
                chaser.TailCooldown = ChaserCutCooldownSeconds;
                CutTail(segment, Snake.Segments[segment], byCar: false);
            }
        }

        return false;
    }

    private void CutTail(int segment, Vector2 point, bool byCar)
    {
        var lost = Snake.CutAt(segment);
        if (lost <= 0)
        {
            return;
        }

        FoodEaten = Math.Max(0, FoodEaten - 1);
        _events.Publish(new TailCut(point, byCar, lost));
    }

    private void EatWhatIsUnderTheHead()
    {
        var reach = Snake.HeadRadius + Pickup.Radius;
        for (var i = _foods.Count - 1; i >= 0; i--)
        {
            if (Vector2.Distance(_foods[i].Position, Snake.Head) >= reach)
            {
                continue;
            }

            var food = _foods[i];
            _foods.RemoveAt(i);
            FoodEaten++;
            Snake.Grow(Rules.GrowthPerFood);
            _events.Publish(new FoodEaten(food.Position, FoodEaten, Rules.FoodGoal));
            if (!ExitOpen && FoodEaten >= Rules.FoodGoal)
            {
                ExitOpen = true;
                _events.Publish(new ExitOpened(Map.ExitCenter));
            }
        }

        for (var i = _specials.Count - 1; i >= 0; i--)
        {
            if (Vector2.Distance(_specials[i].Position, Snake.Head) < reach)
            {
                var special = _specials[i];
                _specials.RemoveAt(i);
                ApplySpecial(special);
            }
        }

        RefillFood();
    }

    private void ApplySpecial(SpecialItem special)
    {
        _specialsEaten++;
        switch (special.Kind)
        {
            case SpecialKind.Pepper:
                _pepper = PepperSeconds;
                _ice = 0f;
                break;
            case SpecialKind.Ice:
                _ice = IceSeconds;
                _pepper = 0f;
                break;
            case SpecialKind.Pill:
                Snake.Shrink(PillSegments);
                break;
            case SpecialKind.Bell:
                _bell = BellSeconds;
                foreach (var chaser in _chasers)
                {
                    if (chaser.State != ChaserState.Waiting)
                    {
                        chaser.Distract(special.Position);
                    }
                }

                break;
        }

        _events.Publish(new SpecialEaten(special.Kind, special.Position));
    }

    private void UpdateChasers(float dt)
    {
        var context = _contextFactory.Create();
        foreach (var chaser in _chasers)
        {
            var wasResting = chaser.State == ChaserState.Resting;
            chaser.Update(context, _aiRandom, dt);
            if (wasResting && chaser.State == ChaserState.Chasing)
            {
                _events.Publish(new DogBarked(chaser.Position));
            }
        }
    }

    /// <summary>Puts food on the floor until there are <see cref="EscapeRules.FoodOnField"/> items.</summary>
    private void RefillFood()
    {
        while (_foods.Count < Rules.FoodOnField)
        {
            if (FindSpawnPoint() is not { } point)
            {
                return;
            }

            _foods.Add(new Food(point, _spawnRandom.Next(4)));
            if (_specials.Count == 0 && _spawnRandom.NextDouble() < Rules.SpecialChance && FindSpawnPoint() is { } specialPoint)
            {
                var kinds = Enum.GetValues<SpecialKind>();
                _specials.Add(new SpecialItem(kinds[_spawnRandom.Next(kinds.Length)], specialPoint));
            }
        }
    }

    /// <summary>
    /// Floor cells whose eight neighbors are all open. Food in a tight corner would force the
    /// snake into a turn it cannot make, which feels unfair; one cell of room is enough.
    /// </summary>
    private static List<Cell> FindFoodCells(StageMap map)
    {
        static bool IsOpen(Tile tile) => tile is Tile.Floor or Tile.Slippery or Tile.Sprinkler or Tile.Road;

        var cells = new List<Cell>();
        foreach (var tile in new[] { Tile.Floor, Tile.Slippery, Tile.Sprinkler })
        {
            foreach (var cell in map.CellsOf(tile))
            {
                var roomy = true;
                for (var dy = -1; dy <= 1 && roomy; dy++)
                {
                    for (var dx = -1; dx <= 1 && roomy; dx++)
                    {
                        roomy = IsOpen(map.TileAt(new Cell(cell.Column + dx, cell.Row + dy)));
                    }
                }

                if (roomy)
                {
                    cells.Add(cell);
                }
            }
        }

        return cells;
    }

    /// <summary>A random free floor point away from the head, the body, the chasers and other items.</summary>
    private Vector2? FindSpawnPoint()
    {
        for (var attempt = 0; attempt < 200; attempt++)
        {
            var cell = _foodCells[_spawnRandom.Next(_foodCells.Count)];
            var point = StageMap.CenterOf(cell);
            if (IsGoodSpawn(point, attempt < 150))
            {
                return point;
            }
        }

        return null;
    }

    private bool IsGoodSpawn(Vector2 point, bool strict)
    {
        if (strict && Vector2.Distance(point, Snake.Head) < SpawnClearance)
        {
            return false;
        }

        if (Snake.FindSegmentTouching(point, Pickup.Radius + 4f) >= 0 || Vector2.Distance(point, Snake.Head) < Snake.HeadRadius + Pickup.Radius + 4f)
        {
            return false;
        }

        foreach (var food in _foods)
        {
            if (Vector2.Distance(food.Position, point) < StageMap.CellSize)
            {
                return false;
            }
        }

        foreach (var special in _specials)
        {
            if (Vector2.Distance(special.Position, point) < StageMap.CellSize)
            {
                return false;
            }
        }

        foreach (var chaser in _chasers)
        {
            if (Vector2.Distance(chaser.Position, point) < chaser.CatchDistance + Pickup.Radius)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>The first blocked cell the head overlaps, with the closest point on it.</summary>
    private (CrashCause Cause, Vector2 Point)? FindBlockedContact(Vector2 center, float radius)
    {
        var size = StageMap.CellSize;
        (CrashCause, Vector2)? best = null;
        var bestDistance = float.MaxValue;
        for (var row = (int)MathF.Floor((center.Y - radius) / size); row <= (int)MathF.Floor((center.Y + radius) / size); row++)
        {
            for (var column = (int)MathF.Floor((center.X - radius) / size); column <= (int)MathF.Floor((center.X + radius) / size); column++)
            {
                var cell = new Cell(column, row);
                if (!IsBlockedForSnake(cell))
                {
                    continue;
                }

                var point = Geometry.ClosestPointOnRect(center, column * size, row * size, (column + 1) * size, (row + 1) * size);
                var distance = Vector2.Distance(center, point);
                if (distance < radius && distance < bestDistance)
                {
                    bestDistance = distance;
                    best = (Map.TileAt(cell) == Tile.Hazard ? CrashCause.Hazard : CrashCause.Wall, point);
                }
            }
        }

        return best;
    }

    private void End(EndCause cause, Vector2 position, ChaserKind? catcher, CrashCause? crash)
    {
        Phase = EscapePhase.Over;
        Result = new EscapeResult(
            cause,
            FoodEaten,
            Rules.FoodGoal,
            Rules.BonusFoodForStar,
            ElapsedSeconds,
            Rules.ParSeconds,
            Snake.SegmentCount,
            _specialsEaten);
        _events.Publish(new EscapeEnded(Result, position, catcher, crash));
    }

    /// <summary>
    /// True during the "on" half of a cycle that alternates on and off every
    /// <paramref name="period"/> seconds; always true when the period is 0.
    /// </summary>
    private bool IsOnInCycle(float period) => period <= 0f || (int)(ElapsedSeconds / period) % 2 == 0;

    private float CycleProgress(float period) => period <= 0f ? 0f : ElapsedSeconds / period % 1f;

    /// <summary>Cells a chaser may walk on: no furniture, no hazards, never the exit itself.</summary>
    private bool IsWalkableForChaser(Cell cell)
    {
        var tile = Map.TileAt(cell);
        return !StageMap.IsBlocking(tile) && tile is not Tile.Hazard and not Tile.Exit;
    }

    /// <summary>Cells a pedestrian may walk on: floors only.</summary>
    private bool IsWalkableForWalker(Cell cell) =>
        Map.TileAt(cell) is Tile.Floor or Tile.Slippery or Tile.Sprinkler;

    /// <summary>Builds the chasers' view once per step (the delegates are created only once).</summary>
    private sealed class ChaserContextFactory
    {
        private readonly EscapeRun _run;
        private readonly Func<Cell, bool> _walkable;
        private readonly Func<Cell, bool> _roadBusy;
        private readonly Func<Cell, bool> _wet;

        public ChaserContextFactory(EscapeRun run)
        {
            _run = run;
            _walkable = run.IsWalkableForChaser;
            _roadBusy = cell => run.Map.TileAt(cell) == Tile.Road && run._traffic.IsBusy(cell);
            _wet = cell => run.Map.TileAt(cell) == Tile.Sprinkler && run.SprinklersWet;
        }

        public ChaserContext Create() => new(
            _run.Snake.Head,
            _run.Snake.Forward,
            _run.ExitOpen,
            _run.Map.ExitCenter,
            _run.Rules.SnakeSpeed,
            _run.Rules,
            _walkable,
            _roadBusy,
            _wet);
    }
}
