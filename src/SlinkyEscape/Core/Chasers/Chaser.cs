using System;
using System.Collections.Generic;
using System.Numerics;
using SlinkyEscape.Core.Arena;

namespace SlinkyEscape.Core.Chasers;

/// <summary>What a chaser is doing right now.</summary>
public enum ChaserState
{
    /// <summary>Has not noticed the snake yet.</summary>
    Waiting,

    /// <summary>Going after the snake.</summary>
    Chasing,

    /// <summary>Catching its breath (the dog).</summary>
    Resting,

    /// <summary>Walking to the sound of the bell.</summary>
    Distracted,
}

/// <summary>What a chaser can see of the escape when it decides where to go.</summary>
/// <param name="SnakeHead">Position of the snake's head.</param>
/// <param name="SnakeForward">Unit vector the snake is moving along.</param>
/// <param name="ExitOpen">True once the exit is open.</param>
/// <param name="ExitCenter">Center of the exit.</param>
/// <param name="BaseSpeed">The snake's base speed; chasers move at a fraction of it.</param>
/// <param name="Rules">Current rules.</param>
/// <param name="IsWalkable">Cells a chaser may enter.</param>
/// <param name="IsRoadBusy">True if a car is about to pass through a road cell (chasers wait at the curb).</param>
/// <param name="IsWet">True for cells where water slows everyone down.</param>
public sealed record ChaserContext(
    Vector2 SnakeHead,
    Vector2 SnakeForward,
    bool ExitOpen,
    Vector2 ExitCenter,
    float BaseSpeed,
    EscapeRules Rules,
    Func<Cell, bool> IsWalkable,
    Func<Cell, bool> IsRoadBusy,
    Func<Cell, bool> IsWet);

/// <summary>
/// Someone who wants the snake back in its terrarium. Every few tenths of a second it picks a
/// target point and plans a route there with <see cref="Pathfinder"/>; in between it walks
/// along that route. The pause between plans is its reaction time, and the small random aim
/// offset is what keeps it beatable: an opponent that never misses is no fun.
/// </summary>
public sealed class Chaser
{
    /// <summary>Distance from the owner's current position at which it stops guarding and lunges at the snake.</summary>
    private const float LungeDistance = 200f;

    /// <summary>How far from the exit, toward the snake, a guard stands (0 = in the doorway, 1 = on the snake).</summary>
    private const float GuardFraction = 0.35f;

    private List<Cell> _path = new();
    private float _repathTimer;
    private Vector2 _aimOffset;
    private Vector2 _distraction;

    /// <summary>Creates a chaser standing still.</summary>
    /// <param name="profile">Its personality.</param>
    /// <param name="position">Starting position.</param>
    public Chaser(ChaserProfile profile, Vector2 position)
    {
        Profile = profile;
        Position = position;
        Facing = Vector2.UnitX;
    }

    /// <summary>Its personality.</summary>
    public ChaserProfile Profile { get; }

    /// <summary>Current position (tests may move it).</summary>
    public Vector2 Position { get; internal set; }

    /// <summary>Unit vector it is facing (for drawing).</summary>
    public Vector2 Facing { get; private set; }

    /// <summary>What it is doing.</summary>
    public ChaserState State { get; private set; } = ChaserState.Waiting;

    /// <summary>Seconds spent in the current state.</summary>
    public float StateSeconds { get; private set; }

    /// <summary>True if it moved during the last update (for walking animations).</summary>
    public bool IsMoving { get; private set; }

    /// <summary>Distance at which it catches the snake's head.</summary>
    public float CatchDistance => Profile.Radius + Profile.Reach + Snake.HeadRadius;

    /// <summary>Seconds left before it may step on the snake's tail again.</summary>
    public float TailCooldown { get; set; }

    /// <summary>Seconds left frozen by the ice cube (0 when not frozen).</summary>
    public float FrozenSeconds { get; private set; }

    /// <summary>True while frozen: it does not move, catch or step on the tail.</summary>
    public bool IsFrozen => FrozenSeconds > 0f;

    /// <summary>Freezes it in place (the ice cube).</summary>
    /// <param name="seconds">How long.</param>
    public void Freeze(float seconds) => FrozenSeconds = MathF.Max(FrozenSeconds, seconds);

    /// <summary>Starts chasing (after the wake-up delay).</summary>
    public void Wake()
    {
        if (State == ChaserState.Waiting)
        {
            SetState(ChaserState.Chasing);
        }
    }

    /// <summary>Sends it to a point (the bell) for a while.</summary>
    /// <param name="point">Where the sound came from.</param>
    public void Distract(Vector2 point)
    {
        _distraction = point;
        _repathTimer = 0f;
        SetState(ChaserState.Distracted);
    }

    /// <summary>Ends a distraction and goes back to the chase.</summary>
    public void StopDistraction()
    {
        if (State == ChaserState.Distracted)
        {
            _repathTimer = 0f;
            SetState(ChaserState.Chasing);
        }
    }

    /// <summary>Decides and moves for one step.</summary>
    /// <param name="context">What it can see.</param>
    /// <param name="random">Seeded randomness for the aim error.</param>
    /// <param name="deltaSeconds">Step length.</param>
    public void Update(ChaserContext context, Random random, float deltaSeconds)
    {
        TailCooldown = MathF.Max(0f, TailCooldown - deltaSeconds);
        IsMoving = false;
        if (IsFrozen)
        {
            // Frozen time does not count: a resting dog does not wake up inside the ice.
            FrozenSeconds = MathF.Max(0f, FrozenSeconds - deltaSeconds);
            return;
        }

        StateSeconds += deltaSeconds;

        switch (State)
        {
            case ChaserState.Waiting:
                return;
            case ChaserState.Resting:
                if (StateSeconds >= Profile.RestSeconds)
                {
                    SetState(ChaserState.Chasing);
                }

                return;
            case ChaserState.Chasing when Profile.ChaseSeconds > 0f && StateSeconds >= Profile.ChaseSeconds:
                SetState(ChaserState.Resting);
                return;
        }

        _repathTimer -= deltaSeconds;
        if (_repathTimer <= 0f)
        {
            _repathTimer = Profile.RepathSeconds;
            _aimOffset = RandomInDisc(random, context.Rules.ChaserAimError);
            Replan(context);
        }

        var speed = context.BaseSpeed * Profile.SpeedFactor * context.Rules.ChaserSpeedFactor;
        if (context.IsWet(StageMap.CellOf(Position)))
        {
            // Water slows everyone, not only the snake: fair is fair.
            speed *= context.Rules.WetSpeedFactor;
        }

        Walk(NextWaypoint(context), speed, context, deltaSeconds);
    }

    /// <summary>Picks the target point and plans a route to it.</summary>
    private void Replan(ChaserContext context)
    {
        var target = ChooseTarget(context);
        var goal = StageMap.CellOf(target);
        if (!context.IsWalkable(goal))
        {
            // Aimed into a wall (the offset or the lookahead): fall back to the snake itself.
            goal = StageMap.CellOf(context.SnakeHead);
        }

        _path = Pathfinder.FindPath(StageMap.CellOf(Position), goal, context.IsWalkable);
    }

    /// <summary>The point it wants to reach, before planning a route.</summary>
    private Vector2 ChooseTarget(ChaserContext context)
    {
        if (State == ChaserState.Distracted)
        {
            return _distraction;
        }

        var head = context.SnakeHead;
        var far = Vector2.Distance(Position, head) > LungeDistance;
        if (Profile.GuardsExit && context.ExitOpen && far)
        {
            // Stand on the line between the exit and the snake: the snake has to get past.
            return Vector2.Lerp(context.ExitCenter, head, GuardFraction) + _aimOffset * 0.5f;
        }

        // Aim where the snake is going, not where it is: that is how it gets cut off.
        var ahead = head + context.SnakeForward * (far ? Profile.LookaheadPixels : Profile.LookaheadPixels * 0.3f);
        return ahead + _aimOffset;
    }

    /// <summary>The farthest point of the route it can walk to in a straight line.</summary>
    private Vector2 NextWaypoint(ChaserContext context)
    {
        if (_path.Count == 0)
        {
            return State == ChaserState.Distracted ? _distraction : context.SnakeHead;
        }

        // Drop the cells already reached.
        while (_path.Count > 1 && Vector2.Distance(Position, StageMap.CenterOf(_path[0])) < StageMap.CellSize * 0.5f)
        {
            _path.RemoveAt(0);
        }

        var best = StageMap.CenterOf(_path[0]);
        for (var i = 1; i < Math.Min(_path.Count, 6); i++)
        {
            var candidate = StageMap.CenterOf(_path[i]);
            if (!Pathfinder.HasClearLine(Position, candidate, Profile.Radius, context.IsWalkable))
            {
                break;
            }

            best = candidate;
        }

        return best;
    }

    /// <summary>Moves toward a point, sliding along walls and waiting at busy roads.</summary>
    private void Walk(Vector2 waypoint, float speed, ChaserContext context, float deltaSeconds)
    {
        var toWaypoint = waypoint - Position;
        var distance = toWaypoint.Length();
        if (distance < 1f)
        {
            return;
        }

        var direction = toWaypoint / distance;
        var step = direction * MathF.Min(distance, speed * deltaSeconds);
        var next = Position + step;

        if (context.IsRoadBusy(StageMap.CellOf(next + direction * Profile.Radius)))
        {
            // Look both ways before crossing.
            Facing = direction;
            return;
        }

        // Slide along walls: try the full step, then each axis alone.
        foreach (var candidate in new[] { next, Position + new Vector2(step.X, 0f), Position + new Vector2(0f, step.Y) })
        {
            if (!Pathfinder.TouchesBlocked(candidate, Profile.Radius * 0.9f, context.IsWalkable))
            {
                Position = candidate;
                Facing = direction;
                IsMoving = true;
                return;
            }
        }
    }

    private void SetState(ChaserState state)
    {
        State = state;
        StateSeconds = 0f;
    }

    /// <summary>A random point in a disc (uniform), for the aim error.</summary>
    private static Vector2 RandomInDisc(Random random, float radius)
    {
        var angle = (float)(random.NextDouble() * Math.Tau);
        var distance = radius * MathF.Sqrt((float)random.NextDouble());
        return Geometry.Direction(angle) * distance;
    }
}
