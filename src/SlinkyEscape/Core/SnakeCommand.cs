using System.Numerics;

namespace SlinkyEscape.Core;

/// <summary>
/// What a controller asks the snake to do this step: the direction it wants to go. The snake
/// never turns faster than the rules allow, so every controller (keyboard, mouse, gamepad or
/// bot) obeys the same limits.
/// </summary>
/// <param name="Direction">Wanted direction (any length); zero keeps going straight.</param>
public readonly record struct SnakeCommand(Vector2 Direction)
{
    /// <summary>Keep going straight.</summary>
    public static SnakeCommand Straight => new(Vector2.Zero);

    /// <summary>True if the command asks for a direction.</summary>
    public bool HasDirection => Direction.LengthSquared() > 0.0001f;
}
