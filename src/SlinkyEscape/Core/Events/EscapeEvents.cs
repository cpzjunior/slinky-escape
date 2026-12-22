using System.Numerics;
using SlinkyEscape.Core.Chasers;

namespace SlinkyEscape.Core.Events;

/// <summary>What the snake bumped into.</summary>
public enum CrashCause
{
    /// <summary>A wall, furniture or the closed exit.</summary>
    Wall,

    /// <summary>A hot burner, a rose bush or an open drain.</summary>
    Hazard,

    /// <summary>Its own body.</summary>
    OwnBody,

    /// <summary>A car.</summary>
    Car,

    /// <summary>A pedestrian.</summary>
    Walker,
}

/// <summary>Why an escape ended.</summary>
public enum EndCause
{
    /// <summary>The snake got out.</summary>
    Escaped,

    /// <summary>Caught by a chaser.</summary>
    Caught,

    /// <summary>Crashed in a stage where crashes are fatal.</summary>
    Crashed,
}

/// <summary>A second of the countdown before the escape starts (3, 2, 1).</summary>
/// <param name="SecondsLeft">Number shown.</param>
public readonly record struct CountdownTicked(int SecondsLeft);

/// <summary>"GO": the snake starts moving.</summary>
public readonly record struct EscapeStarted;

/// <summary>The chasers noticed the snake.</summary>
public readonly record struct ChasersWoke;

/// <summary>The snake ate a food.</summary>
/// <param name="Position">Where.</param>
/// <param name="Eaten">Food in the hunger meter now.</param>
/// <param name="Goal">Food needed to open the exit.</param>
public readonly record struct FoodEaten(Vector2 Position, int Eaten, int Goal);

/// <summary>The snake ate a special item.</summary>
/// <param name="Kind">Which one.</param>
/// <param name="Position">Where.</param>
public readonly record struct SpecialEaten(SpecialKind Kind, Vector2 Position);

/// <summary>A timed special effect wore off.</summary>
/// <param name="Kind">Which one.</param>
public readonly record struct SpecialEnded(SpecialKind Kind);

/// <summary>The hunger meter is full: the exit opens.</summary>
/// <param name="Position">Center of the exit.</param>
public readonly record struct ExitOpened(Vector2 Position);

/// <summary>A non-fatal crash: the snake stopped and lost some tail and one food.</summary>
/// <param name="Position">Where.</param>
/// <param name="Cause">What it hit.</param>
/// <param name="SegmentsLost">Tail segments lost.</param>
public readonly record struct SnakeBumped(Vector2 Position, CrashCause Cause, int SegmentsLost);

/// <summary>Someone stepped on the tail, or a car ran over it: the tail is gone and so is one food.</summary>
/// <param name="Position">Where.</param>
/// <param name="ByCar">True for a car, false for a chaser.</param>
/// <param name="SegmentsLost">Tail segments lost.</param>
public readonly record struct TailCut(Vector2 Position, bool ByCar, int SegmentsLost);

/// <summary>The dog finished resting and runs again.</summary>
/// <param name="Position">Where the dog is.</param>
public readonly record struct DogBarked(Vector2 Position);

/// <summary>The escape is over.</summary>
/// <param name="Result">Final numbers.</param>
/// <param name="Position">Where it happened (the exit, the catch, the crash).</param>
/// <param name="Catcher">Who caught the snake, when <see cref="EscapeResult.Cause"/> is <see cref="EndCause.Caught"/>.</param>
/// <param name="Crash">What the snake hit, when <see cref="EscapeResult.Cause"/> is <see cref="EndCause.Crashed"/>.</param>
public readonly record struct EscapeEnded(EscapeResult Result, Vector2 Position, ChaserKind? Catcher, CrashCause? Crash);
