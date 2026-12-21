using System;
using System.Collections.Generic;
using System.Numerics;
using SlinkyEscape.Core.Arena;
using SlinkyEscape.Core.Chasers;

namespace SlinkyEscape.Core.Controllers;

/// <summary>
/// Anything that steers the snake: the keyboard, the mouse, the gamepad or the bot. Controllers
/// only return a <see cref="SnakeCommand"/>; the rules decide what the snake can actually do.
/// </summary>
public interface ISnakeController
{
    /// <summary>The command for this step.</summary>
    /// <param name="escape">What the controller can see.</param>
    /// <param name="deltaSeconds">Step length.</param>
    SnakeCommand GetCommand(IEscapeView escape, float deltaSeconds);
}

/// <summary>
/// Skill of a computer-controlled snake. The bot plays the stages during the balance
/// simulation; weak, medium and strong bots stand in for different players.
/// </summary>
/// <param name="Name">Name shown in the simulation report.</param>
/// <param name="ThinkSeconds">How often it replans its route (its reaction time).</param>
/// <param name="ObstacleLookahead">How far ahead it checks for walls, its body and traffic before turning.</param>
/// <param name="ChaserLookahead">How far ahead it checks whether a chaser could get there first.</param>
/// <param name="AimNoise">Random steering error, in radians.</param>
/// <param name="ChaserMargin">Extra distance it keeps from chasers.</param>
/// <param name="CarMargin">Extra distance it keeps in front of cars.</param>
/// <param name="GreedExtra">Food beyond the goal it tries to eat before leaving.</param>
/// <param name="PanicDistance">A chaser this close sends it straight to the open exit.</param>
public sealed record BotProfile(
    string Name,
    float ThinkSeconds,
    float ObstacleLookahead,
    float ChaserLookahead,
    float AimNoise,
    float ChaserMargin,
    float CarMargin,
    int GreedExtra,
    float PanicDistance)
{
    /// <summary>A beginner: slow to react, short-sighted and a bit clumsy.</summary>
    public static BotProfile Weak { get; } = new("weak", 0.3f, 40f, 30f, 0.3f, 0f, 30f, 0, 110f);

    /// <summary>An average player.</summary>
    public static BotProfile Medium { get; } = new("medium", 0.15f, 50f, 40f, 0.12f, 0f, 80f, 0, 150f);

    /// <summary>A careful, practiced player.</summary>
    public static BotProfile Strong { get; } = new("strong", 0.07f, 50f, 75f, 0.04f, 0f, 120f, 1, 170f);

    /// <summary>The three profiles, weakest first.</summary>
    public static IReadOnlyList<BotProfile> All { get; } = new[] { Weak, Medium, Strong };
}

/// <summary>
/// A computer player. A few times per second it marks dangerous cells (body, chasers, cars,
/// walkers), finds the closest food with a breadth-first search and picks a waypoint on the
/// way; every frame it "feels" ahead along a few possible turns and takes the safe one
/// closest to where it wants to go.
/// </summary>
public sealed class SnakeBot : ISnakeController
{
    private const float ProbeStepSeconds = 1f / 30f;

    /// <summary>Steering candidates around the wanted direction: 0, +25°, -25°, +50°...</summary>
    private static readonly float[] CandidateOffsets = BuildOffsets();

    private readonly BotProfile _profile;
    private readonly Random _random;
    private readonly bool[] _blocked = new bool[StageMap.Columns * StageMap.Rows];
    private readonly int[] _distance = new int[StageMap.Columns * StageMap.Rows];
    private readonly int[] _parent = new int[StageMap.Columns * StageMap.Rows];
    private float _thinkTimer;
    private Vector2 _waypoint;
    private float _noise;

    /// <summary>Creates a bot.</summary>
    /// <param name="profile">How well it plays.</param>
    /// <param name="random">Seeded randomness for its mistakes.</param>
    public SnakeBot(BotProfile profile, Random random)
    {
        _profile = profile;
        _random = random;
    }

    /// <inheritdoc />
    public SnakeCommand GetCommand(IEscapeView escape, float deltaSeconds)
    {
        if (escape.Phase != EscapePhase.Running)
        {
            return SnakeCommand.Straight;
        }

        _thinkTimer -= deltaSeconds;
        if (_thinkTimer <= 0f)
        {
            _thinkTimer = _profile.ThinkSeconds;
            _noise = (float)(_random.NextDouble() * 2.0 - 1.0) * _profile.AimNoise;
            Think(escape);
        }

        var head = escape.Snake.Head;
        var wanted = _waypoint - head;
        var wantedAngle = wanted.LengthSquared() > 1f ? Geometry.AngleOf(wanted) + _noise : escape.Snake.Heading;
        return new SnakeCommand(Geometry.Direction(ChooseSafeAngle(escape, wantedAngle)));
    }

    /// <summary>Marks danger, picks a target and the next waypoint toward it.</summary>
    private void Think(IEscapeView escape)
    {
        MarkBlockedCells(escape);
        var start = StageMap.CellOf(escape.Snake.Head);
        SearchFrom(start);

        var goal = ChooseGoal(escape);
        if (goal < 0)
        {
            _waypoint = escape.Snake.Head + escape.Snake.Forward * StageMap.CellSize;
            return;
        }

        // Walk back from the goal to find the route, then aim at the farthest cell in clear view.
        var route = new List<int>();
        for (var step = goal; step >= 0; step = _parent[step])
        {
            route.Add(step);
        }

        route.Reverse();
        _waypoint = StageMap.CenterOf(CellAt(route[Math.Min(1, route.Count - 1)]));
        for (var i = 2; i < Math.Min(route.Count, 5); i++)
        {
            var candidate = StageMap.CenterOf(CellAt(route[i]));
            if (!Pathfinder.HasClearLine(escape.Snake.Head, candidate, Snake.HeadRadius + 2f, cell => !IsBlocked(cell)))
            {
                break;
            }

            _waypoint = candidate;
        }
    }

    /// <summary>The cell index of the best target, or -1 if nothing is reachable.</summary>
    private int ChooseGoal(IEscapeView escape)
    {
        var head = escape.Snake.Head;
        var nearestChaser = float.MaxValue;
        foreach (var chaser in escape.Chasers)
        {
            nearestChaser = MathF.Min(nearestChaser, Vector2.Distance(chaser.Position, head));
        }

        var rules = escape.Rules;
        var leave = escape.ExitOpen
            && (escape.FoodEaten >= rules.FoodGoal + _profile.GreedExtra || nearestChaser < _profile.PanicDistance);

        var best = -1;
        void Consider(Vector2 point)
        {
            var index = Index(StageMap.CellOf(point));
            if (_distance[index] >= 0 && (best < 0 || _distance[index] < _distance[best]))
            {
                best = index;
            }
        }

        if (leave)
        {
            foreach (var cell in escape.Map.ExitCells)
            {
                Consider(StageMap.CenterOf(cell));
            }

            if (best >= 0)
            {
                return best;
            }
        }

        foreach (var food in escape.Foods)
        {
            Consider(food.Position);
        }

        foreach (var special in escape.Specials)
        {
            Consider(special.Position);
        }

        if (best >= 0)
        {
            return best;
        }

        // Nothing reachable: go to the reachable cell farthest from every chaser.
        var bestRoom = -1f;
        for (var i = 0; i < _distance.Length; i++)
        {
            if (_distance[i] < 0)
            {
                continue;
            }

            var room = float.MaxValue;
            foreach (var chaser in escape.Chasers)
            {
                room = MathF.Min(room, Vector2.Distance(chaser.Position, StageMap.CenterOf(CellAt(i))));
            }

            if (room > bestRoom)
            {
                bestRoom = room;
                best = i;
            }
        }

        return best;
    }

    /// <summary>Marks cells the snake should not plan through right now.</summary>
    private void MarkBlockedCells(IEscapeView escape)
    {
        for (var i = 0; i < _blocked.Length; i++)
        {
            var cell = CellAt(i);
            _blocked[i] = escape.IsBlockedForSnake(cell) || escape.Map.TileAt(cell) == Tile.Hazard;
        }

        var segments = escape.Snake.Segments;
        for (var i = Snake.NeckSegments + 1; i < segments.Count; i++)
        {
            Block(StageMap.CellOf(segments[i]));
        }

        foreach (var chaser in escape.Chasers)
        {
            BlockAround(chaser.Position, chaser.CatchDistance + _profile.ChaserMargin);
        }

        foreach (var vehicle in escape.Vehicles)
        {
            var front = vehicle.X + vehicle.Direction * (Vehicle.Length / 2f + _profile.CarMargin);
            var back = vehicle.X - vehicle.Direction * Vehicle.Length / 2f;
            for (var x = MathF.Min(front, back); x <= MathF.Max(front, back); x += StageMap.CellSize / 2f)
            {
                Block(StageMap.CellOf(new Vector2(x, vehicle.Center.Y)));
            }
        }

        foreach (var walker in escape.Walkers)
        {
            Block(StageMap.CellOf(walker.Position));
            Block(StageMap.CellOf(walker.Position + new Vector2(walker.Direction * StageMap.CellSize, 0f)));
        }
    }

    /// <summary>Breadth-first search from the head over unblocked cells (8 directions, no corner cutting).</summary>
    private void SearchFrom(Cell start)
    {
        Array.Fill(_distance, -1);
        Array.Fill(_parent, -1);
        if (!StageMap.IsInside(start))
        {
            return;
        }

        var queue = new Queue<int>();
        _distance[Index(start)] = 0;
        queue.Enqueue(Index(start));
        while (queue.Count > 0)
        {
            var current = queue.Dequeue();
            var cell = CellAt(current);
            for (var dy = -1; dy <= 1; dy++)
            {
                for (var dx = -1; dx <= 1; dx++)
                {
                    if (dx == 0 && dy == 0)
                    {
                        continue;
                    }

                    var next = new Cell(cell.Column + dx, cell.Row + dy);
                    if (IsBlocked(next) || _distance[Index(next)] >= 0)
                    {
                        continue;
                    }

                    if (dx != 0 && dy != 0 && (IsBlocked(new Cell(cell.Column + dx, cell.Row)) || IsBlocked(new Cell(cell.Column, cell.Row + dy))))
                    {
                        continue;
                    }

                    _distance[Index(next)] = _distance[current] + 1;
                    _parent[Index(next)] = current;
                    queue.Enqueue(Index(next));
                }
            }
        }
    }

    /// <summary>
    /// Tries turns around the wanted angle, closest first. Hard dangers (walls, body, cars,
    /// pedestrians) always win over soft ones (where a chaser might be soon): a sure crash is
    /// worse than a possible catch. Order of preference: safe from both, then safe from hard
    /// dangers with the most room from chasers, then whatever goes farthest.
    /// </summary>
    private float ChooseSafeAngle(IEscapeView escape, float wantedAngle)
    {
        var fallbackAngle = wantedAngle;
        var fallbackHard = -1f;
        float? roomyAngle = null;
        var roomySoft = -1f;
        foreach (var offset in CandidateOffsets)
        {
            var angle = wantedAngle + offset;
            var (hard, soft) = SafeDistances(escape, angle);
            if (hard >= _profile.ObstacleLookahead)
            {
                if (soft >= _profile.ChaserLookahead)
                {
                    return angle;
                }

                if (soft > roomySoft)
                {
                    roomySoft = soft;
                    roomyAngle = angle;
                }
            }
            else if (hard > fallbackHard)
            {
                fallbackHard = hard;
                fallbackAngle = angle;
            }
        }

        return roomyAngle ?? fallbackAngle;
    }

    /// <summary>
    /// How far the head can travel while turning toward <paramref name="angle"/> before a hard
    /// danger (first value) and before a chaser could be there (second value).
    /// </summary>
    private (float Hard, float Soft) SafeDistances(IEscapeView escape, float angle)
    {
        var snake = escape.Snake;
        var rules = escape.Rules;
        var position = snake.Head;
        var heading = snake.Heading;
        var speed = rules.SnakeSpeed;
        var travelled = 0f;
        var time = 0f;
        var soft = -1f;
        var horizon = MathF.Max(_profile.ObstacleLookahead, _profile.ChaserLookahead);

        while (travelled < horizon)
        {
            time += ProbeStepSeconds;
            heading = Geometry.TurnToward(heading, angle, rules.TurnRate * ProbeStepSeconds);
            position += Geometry.Direction(heading) * speed * ProbeStepSeconds;
            travelled += speed * ProbeStepSeconds;

            // Walls and the body only matter close by; moving traffic matters as far as the bot looks.
            if (HitsObstacle(escape, position, time, travelled, includeStatic: travelled <= _profile.ObstacleLookahead))
            {
                return (travelled, soft < 0f ? travelled : soft);
            }

            if (soft < 0f && NearChaser(escape, position, time, _profile.ChaserMargin))
            {
                soft = travelled;
            }
        }

        return (travelled, soft < 0f ? travelled : soft);
    }

    private static bool HitsObstacle(IEscapeView escape, Vector2 position, float time, float travelled, bool includeStatic)
    {
        const float margin = 3f;
        var radius = Snake.HeadRadius + margin;
        if (includeStatic && HitsWallOrBody(escape, position, radius, travelled))
        {
            return true;
        }

        foreach (var vehicle in escape.Vehicles)
        {
            var shift = vehicle.Direction * escape.Rules.CarSpeed * time;
            if (Geometry.CircleOverlapsRect(position, radius + 8f, vehicle.Left + shift, vehicle.Top, vehicle.Right + shift, vehicle.Bottom))
            {
                return true;
            }
        }

        foreach (var walker in escape.Walkers)
        {
            var future = walker.Position + new Vector2(walker.Direction * escape.Rules.WalkerSpeed * time, 0f);
            if (Geometry.CirclesOverlap(position, radius + 4f, future, Walker.Radius))
            {
                return true;
            }
        }

        return false;
    }

    private static bool HitsWallOrBody(IEscapeView escape, Vector2 position, float radius, float travelled)
    {
        if (Pathfinder.TouchesBlocked(position, radius, cell => !escape.IsBlockedForSnake(cell) && escape.Map.TileAt(cell) != Tile.Hazard))
        {
            return true;
        }

        // The tail keeps moving away while the head travels, so its last segments are safe.
        var segments = escape.Snake.Segments;
        var freed = (int)(travelled / Snake.SegmentSpacing);
        for (var i = Snake.NeckSegments; i < segments.Count - freed; i++)
        {
            if (Geometry.CirclesOverlap(position, radius, segments[i], Snake.BodyRadius))
            {
                return true;
            }
        }

        return false;
    }

    private static bool NearChaser(IEscapeView escape, Vector2 position, float time, float chaserMargin)
    {
        foreach (var chaser in escape.Chasers)
        {
            if (chaser.State is ChaserState.Waiting or ChaserState.Resting)
            {
                continue;
            }

            // The chaser keeps walking while the head travels: assume it comes straight at it.
            var chaserSpeed = escape.Rules.SnakeSpeed * escape.Rules.ChaserSpeedFactor * chaser.Profile.SpeedFactor;
            var reach = chaser.CatchDistance + chaserMargin * 0.5f + chaserSpeed * time;
            if (Vector2.Distance(position, chaser.Position) < reach)
            {
                return true;
            }
        }

        return false;
    }

    private void Block(Cell cell)
    {
        if (StageMap.IsInside(cell))
        {
            _blocked[Index(cell)] = true;
        }
    }

    private void BlockAround(Vector2 center, float radius)
    {
        var reach = (int)MathF.Ceiling(radius / StageMap.CellSize);
        var middle = StageMap.CellOf(center);
        for (var dy = -reach; dy <= reach; dy++)
        {
            for (var dx = -reach; dx <= reach; dx++)
            {
                var cell = new Cell(middle.Column + dx, middle.Row + dy);
                if (Vector2.Distance(StageMap.CenterOf(cell), center) <= radius + StageMap.CellSize * 0.5f)
                {
                    Block(cell);
                }
            }
        }
    }

    private bool IsBlocked(Cell cell) => !StageMap.IsInside(cell) || _blocked[Index(cell)];

    private static int Index(Cell cell) => cell.Row * StageMap.Columns + cell.Column;

    private static Cell CellAt(int index) => new(index % StageMap.Columns, index / StageMap.Columns);

    private static float[] BuildOffsets()
    {
        var step = MathF.PI * 25f / 180f;
        var offsets = new List<float> { 0f };
        for (var i = 1; i <= 7; i++)
        {
            offsets.Add(step * i);
            offsets.Add(-step * i);
        }

        return offsets.ToArray();
    }
}
