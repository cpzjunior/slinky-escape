using System;
using SlinkyEscape.Core.Events;

namespace SlinkyEscape.Core;

/// <summary>Final numbers of an escape.</summary>
/// <param name="Cause">How it ended.</param>
/// <param name="FoodEaten">Food in the hunger meter at the end.</param>
/// <param name="FoodGoal">Food the stage asked for.</param>
/// <param name="BonusFoodForStar">Extra food the glutton star asked for.</param>
/// <param name="Seconds">Time from "GO" to the end.</param>
/// <param name="ParSeconds">Time the speedy star asked for.</param>
/// <param name="Segments">Length of the snake at the end.</param>
/// <param name="SpecialsEaten">Special items eaten.</param>
public sealed record EscapeResult(
    EndCause Cause,
    int FoodEaten,
    int FoodGoal,
    int BonusFoodForStar,
    float Seconds,
    float ParSeconds,
    int Segments,
    int SpecialsEaten)
{
    /// <summary>True if the snake got out.</summary>
    public bool Escaped => Cause == EndCause.Escaped;

    /// <summary>Star for getting out at all.</summary>
    public bool EscapeStar => Escaped;

    /// <summary>Star for getting out within the par time.</summary>
    public bool SpeedyStar => Escaped && Seconds <= ParSeconds;

    /// <summary>Star for eating the bonus food before leaving.</summary>
    public bool GluttonStar => Escaped && FoodEaten >= FoodGoal + BonusFoodForStar;

    /// <summary>Stars earned, 0 to 3.</summary>
    public int Stars => (EscapeStar ? 1 : 0) + (SpeedyStar ? 1 : 0) + (GluttonStar ? 1 : 0);

    /// <summary>Points, see <see cref="Scoring"/>.</summary>
    public int Score => Scoring.ScoreOf(this);
}

/// <summary>
/// How points are counted. Eating is always worth something, but most points come from
/// actually getting out, and from getting out fast.
/// </summary>
public static class Scoring
{
    /// <summary>Points per food up to the goal.</summary>
    public const int FoodPoints = 10;

    /// <summary>Points per food beyond the goal: greed is rewarded.</summary>
    public const int BonusFoodPoints = 15;

    /// <summary>Points per special item eaten.</summary>
    public const int SpecialPoints = 5;

    /// <summary>Points for escaping.</summary>
    public const int EscapePoints = 100;

    /// <summary>Points per second left under the par time.</summary>
    public const int PointsPerSecondUnderPar = 2;

    /// <summary>Points per body segment at the end (only when escaping).</summary>
    public const int PointsPerSegment = 2;

    /// <summary>Points of a result.</summary>
    /// <param name="result">The result.</param>
    public static int ScoreOf(EscapeResult result)
    {
        var normal = Math.Min(result.FoodEaten, result.FoodGoal);
        var bonus = Math.Max(0, result.FoodEaten - result.FoodGoal);
        var points = normal * FoodPoints + bonus * BonusFoodPoints + result.SpecialsEaten * SpecialPoints;
        if (result.Escaped)
        {
            points += EscapePoints
                + (int)MathF.Max(0f, result.ParSeconds - result.Seconds) * PointsPerSecondUnderPar
                + result.Segments * PointsPerSegment;
        }

        return points;
    }
}
