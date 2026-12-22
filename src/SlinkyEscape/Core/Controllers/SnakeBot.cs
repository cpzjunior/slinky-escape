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
/// <param name="MistakeChance">Chance, at each square, of turning the wrong way.</param>
/// <param name="ChaserMargin">Extra distance it keeps from chasers when planning.</param>
/// <param name="CarMargin">Extra distance it keeps in front of cars when planning.</param>
/// <param name="GreedExtra">Food beyond the goal it tries to eat before leaving.</param>
/// <param name="PanicDistance">A chaser this close sends it straight to the open exit.</param>
public sealed record BotProfile(
    string Name,
    float MistakeChance,
    float ChaserMargin,
    float CarMargin,
    int GreedExtra,
    float PanicDistance)
{
    /// <summary>A beginner: turns the wrong way now and then and cuts things close.</summary>
    public static BotProfile Weak { get; } = new("weak", 0.06f, 0f, 20f, 0, 110f);

    /// <summary>An average player.</summary>
    public static BotProfile Medium { get; } = new("medium", 0.02f, 15f, 60f, 0, 150f);

    /// <summary>A careful, practiced player.</summary>
    public static BotProfile Strong { get; } = new("strong", 0f, 30f, 100f, 1, 170f);

    /// <summary>The three profiles, weakest first.</summary>
    public static IReadOnlyList<BotProfile> All { get; } = new[] { Weak, Medium, Strong };
}

/// <summary>
/// A computer player. Each time the head reaches a new square it marks the dangerous squares
/// (walls, the body that will still be there, chasers, cars, pedestrians), finds the closest
/// food with a breadth-first search and takes the first step of that route. If that step is
/// not safe right now, it picks the safe neighbor with the most free room around it, so it
/// does not coil itself into a dead end.
/// </summary>
public sealed class SnakeBot : ISnakeController
{
    private const int Size = MoveGrid.Columns * MoveGrid.Rows;

    /// <summary>Most squares counted when measuring the room behind a move.</summary>
    private const int RoomLimit = 300;

    private static readonly Direction[] Directions = { Direction.Up, Direction.Down, Direction.Left, Direction.Right };

    private readonly BotProfile _profile;
    private readonly Random _random;
    private readonly bool[] _blocked = new bool[Size];
    private readonly int[] _distance = new int[Size];
    private readonly int[] _parent = new int[Size];
    private readonly int[] _bodyIndex = new int[Size];
    private GridPos _lastHead = new(-1, -1);
    private Direction _choice = Direction.Right;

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

        var head = escape.Snake.HeadCell;
        if (head != _lastHead || IsUnsafe(escape, head.Step(_choice), 1))
        {
            _lastHead = head;
            _choice = Decide(escape);
        }

        return new SnakeCommand(MoveGrid.VectorOf(_choice));
    }

    /// <summary>Chooses the direction for the next step.</summary>
    private Direction Decide(IEscapeView escape)
    {
        var snake = escape.Snake;
        var head = snake.HeadCell;
        var current = snake.Direction;

        MarkBlocked(escape);
        SearchFrom(head, snake);

        var wanted = current;
        var goal = ChooseGoal(escape);
        if (goal >= 0)
        {
            var step = goal;
            while (_parent[step] >= 0 && _parent[step] != Index(head))
            {
                step = _parent[step];
            }

            wanted = DirectionTo(head, At(step)) ?? current;
        }

        if (_random.NextDouble() < _profile.MistakeChance)
        {
            wanted = Directions[_random.Next(Directions.Length)];
        }

        // The way back would bite the neck: the rules ignore it anyway.
        if (wanted == MoveGrid.Opposite(current) && snake.BodyCells[0] != head)
        {
            wanted = current;
        }

        if (!IsUnsafe(escape, head.Step(wanted), 2) && Room(escape, head.Step(wanted)) >= Math.Min(RoomLimit, snake.SegmentCount))
        {
            return wanted;
        }

        // The planned step is dangerous now: take the safe neighbor with the most room.
        var best = wanted;
        var bestRoom = -1;
        foreach (var direction in Directions)
        {
            if (direction == MoveGrid.Opposite(current) && snake.BodyCells[0] != head)
            {
                continue;
            }

            var next = head.Step(direction);
            if (IsUnsafe(escape, next, 2))
            {
                continue;
            }

            var room = Room(escape, next);
            if (room > bestRoom)
            {
                bestRoom = room;
                best = direction;
            }
        }

        return best;
    }

    /// <summary>The square index of the best target, or -1 if nothing is reachable.</summary>
    private int ChooseGoal(IEscapeView escape)
    {
        var head = escape.Snake.Head;
        var nearestChaser = float.MaxValue;
        foreach (var chaser in escape.Chasers)
        {
            nearestChaser = MathF.Min(nearestChaser, Vector2.Distance(chaser.Position, head));
        }

        var leave = escape.ExitOpen
            && (escape.FoodEaten >= escape.Rules.FoodGoal + _profile.GreedExtra || nearestChaser < _profile.PanicDistance);

        var best = -1;
        void Consider(GridPos square)
        {
            if (!MoveGrid.IsInside(square))
            {
                return;
            }

            var index = Index(square);
            if (_distance[index] > 0 && (best < 0 || _distance[index] < _distance[best]))
            {
                best = index;
            }
        }

        if (leave)
        {
            foreach (var cell in escape.Map.ExitCells)
            {
                for (var s = 0; s < 4; s++)
                {
                    Consider(new GridPos(cell.Column * 2 + s % 2, cell.Row * 2 + s / 2));
                }
            }

            if (best >= 0)
            {
                return best;
            }
        }

        foreach (var food in escape.Foods)
        {
            Consider(MoveGrid.Of(food.Position));
        }

        foreach (var special in escape.Specials)
        {
            Consider(MoveGrid.Of(special.Position));
        }

        return best;
    }

    /// <summary>Marks squares the snake should not plan through right now.</summary>
    private void MarkBlocked(IEscapeView escape)
    {
        Array.Fill(_bodyIndex, -1);
        for (var i = 0; i < Size; i++)
        {
            var tile = MoveGrid.TileOf(At(i));
            _blocked[i] = escape.IsBlockedForSnake(tile) || escape.Map.TileAt(tile) == Tile.Hazard;
        }

        var body = escape.Snake.BodyCells;
        for (var i = body.Count - 1; i >= 0; i--)
        {
            if (MoveGrid.IsInside(body[i]))
            {
                _bodyIndex[Index(body[i])] = i;
            }
        }

        foreach (var chaser in escape.Chasers)
        {
            if (!chaser.IsFrozen && chaser.State != ChaserState.Waiting)
            {
                BlockAround(chaser.Position, chaser.CatchDistance + _profile.ChaserMargin);
            }
        }

        foreach (var vehicle in escape.Vehicles)
        {
            var front = vehicle.X + vehicle.Direction * (Vehicle.Length / 2f + _profile.CarMargin);
            var back = vehicle.X - vehicle.Direction * Vehicle.Length / 2f;
            for (var x = MathF.Min(front, back); x <= MathF.Max(front, back); x += MoveGrid.SquareSize / 2f)
            {
                BlockAround(new Vector2(x, vehicle.Center.Y), Vehicle.Width / 2f);
            }
        }

        foreach (var walker in escape.Walkers)
        {
            BlockAround(walker.Position, Walker.Radius + 6f);
            BlockAround(walker.Position + new Vector2(walker.Direction * MoveGrid.SquareSize, 0f), Walker.Radius);
        }
    }

    /// <summary>
    /// Breadth-first search from the head. A body square counts as free if the tail will have
    /// left it by the time the head gets there.
    /// </summary>
    private void SearchFrom(GridPos start, Snake snake)
    {
        Array.Fill(_distance, -1);
        Array.Fill(_parent, -1);
        if (!MoveGrid.IsInside(start))
        {
            return;
        }

        var queue = new Queue<int>();
        _distance[Index(start)] = 0;
        queue.Enqueue(Index(start));
        var length = snake.BodyCells.Count;
        while (queue.Count > 0)
        {
            var current = queue.Dequeue();
            var square = At(current);
            foreach (var direction in Directions)
            {
                var next = square.Step(direction);
                if (!MoveGrid.IsInside(next))
                {
                    continue;
                }

                var index = Index(next);
                if (_distance[index] >= 0 || _blocked[index])
                {
                    continue;
                }

                var arrival = _distance[current] + 1;
                var body = _bodyIndex[index];
                if (body >= 0 && arrival <= length - body)
                {
                    continue;
                }

                _distance[index] = arrival;
                _parent[index] = current;
                queue.Enqueue(index);
            }
        }
    }

    /// <summary>True if moving into a square within the next few steps would crash or get caught.</summary>
    private static bool IsUnsafe(IEscapeView escape, GridPos square, int steps)
    {
        if (!MoveGrid.IsInside(square))
        {
            return true;
        }

        var tile = MoveGrid.TileOf(square);
        if (escape.Map.TileAt(tile) == Tile.Exit && escape.ExitOpen)
        {
            return false;
        }

        if (escape.IsBlockedForSnake(tile) || escape.Map.TileAt(tile) == Tile.Hazard || escape.Snake.Occupies(square, ignoreMovingTail: true))
        {
            return true;
        }

        var center = MoveGrid.CenterOf(square);
        var horizon = escape.StepSeconds * steps;
        foreach (var vehicle in escape.Vehicles)
        {
            // Every position the car takes until the head has left the square.
            var travel = vehicle.Direction * escape.Rules.CarSpeed * horizon;
            var left = MathF.Min(vehicle.Left, vehicle.Left + travel);
            var right = MathF.Max(vehicle.Right, vehicle.Right + travel);
            if (Geometry.CircleOverlapsRect(center, Snake.HeadRadius + 2f, left, vehicle.Top, right, vehicle.Bottom))
            {
                return true;
            }
        }

        foreach (var walker in escape.Walkers)
        {
            var future = walker.Position + new Vector2(walker.Direction * escape.Rules.WalkerSpeed * horizon, 0f);
            if (Geometry.CirclesOverlap(center, Snake.HeadRadius + 2f, future, Walker.Radius)
                || Geometry.CirclesOverlap(center, Snake.HeadRadius + 2f, walker.Position, Walker.Radius))
            {
                return true;
            }
        }

        foreach (var chaser in escape.Chasers)
        {
            if (chaser.IsFrozen || chaser.State == ChaserState.Waiting)
            {
                continue;
            }

            var chaserSpeed = escape.Rules.SnakeSpeed * escape.Rules.ChaserSpeedFactor * chaser.Profile.SpeedFactor;
            if (Vector2.Distance(center, chaser.Position) < chaser.CatchDistance + chaserSpeed * horizon)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>How many free squares can be reached from a square (capped): little room means a dead end.</summary>
    private int Room(IEscapeView escape, GridPos start)
    {
        if (!MoveGrid.IsInside(start) || _blocked[Index(start)] || escape.Snake.Occupies(start, ignoreMovingTail: true))
        {
            return 0;
        }

        var seen = new HashSet<int> { Index(start) };
        var queue = new Queue<GridPos>();
        queue.Enqueue(start);
        while (queue.Count > 0 && seen.Count < RoomLimit)
        {
            var square = queue.Dequeue();
            foreach (var direction in Directions)
            {
                var next = square.Step(direction);
                if (!MoveGrid.IsInside(next) || _blocked[Index(next)] || next == escape.Snake.HeadCell || escape.Snake.Occupies(next, ignoreMovingTail: true))
                {
                    continue;
                }

                if (seen.Add(Index(next)))
                {
                    queue.Enqueue(next);
                }
            }
        }

        return seen.Count;
    }

    private void BlockAround(Vector2 center, float radius)
    {
        var reach = (int)MathF.Ceiling(radius / MoveGrid.SquareSize) + 1;
        var middle = MoveGrid.Of(center);
        for (var dy = -reach; dy <= reach; dy++)
        {
            for (var dx = -reach; dx <= reach; dx++)
            {
                var square = new GridPos(middle.Column + dx, middle.Row + dy);
                if (MoveGrid.IsInside(square) && Vector2.Distance(MoveGrid.CenterOf(square), center) <= radius + MoveGrid.SquareSize * 0.5f)
                {
                    _blocked[Index(square)] = true;
                }
            }
        }
    }

    private static Direction? DirectionTo(GridPos from, GridPos to)
    {
        foreach (var direction in Directions)
        {
            if (from.Step(direction) == to)
            {
                return direction;
            }
        }

        return null;
    }

    private static int Index(GridPos square) => square.Row * MoveGrid.Columns + square.Column;

    private static GridPos At(int index) => new(index % MoveGrid.Columns, index / MoveGrid.Columns);
}
