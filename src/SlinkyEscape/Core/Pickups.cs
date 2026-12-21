using System.Numerics;

namespace SlinkyEscape.Core;

/// <summary>Special items that change the snake or the chasers for a while.</summary>
public enum SpecialKind
{
    /// <summary>Hot pepper: the snake goes much faster for a few seconds.</summary>
    Pepper,

    /// <summary>Ice cube: the snake goes slower and turns tighter, for precise moves.</summary>
    Ice,

    /// <summary>Diet pill: the snake loses some tail at once (the food eaten is kept).</summary>
    Pill,

    /// <summary>Squeaky toy bell: every chaser runs to where it rang.</summary>
    Bell,
}

/// <summary>Something the snake eats to fill its hunger meter.</summary>
/// <param name="Position">Where it lies.</param>
/// <param name="Variant">Which thing it is (a sock, a cookie...); for drawing only.</param>
public sealed record Food(Vector2 Position, int Variant);

/// <summary>A special item lying on the floor.</summary>
public sealed class SpecialItem
{
    /// <summary>Creates the item.</summary>
    /// <param name="kind">What it does.</param>
    /// <param name="position">Where it lies.</param>
    public SpecialItem(SpecialKind kind, Vector2 position)
    {
        Kind = kind;
        Position = position;
    }

    /// <summary>What it does.</summary>
    public SpecialKind Kind { get; }

    /// <summary>Where it lies.</summary>
    public Vector2 Position { get; }

    /// <summary>Seconds since it appeared (it vanishes after a while).</summary>
    public float AgeSeconds { get; set; }
}

/// <summary>Radii used for eating.</summary>
public static class Pickup
{
    /// <summary>Collision radius of food and special items.</summary>
    public const float Radius = 11f;
}
