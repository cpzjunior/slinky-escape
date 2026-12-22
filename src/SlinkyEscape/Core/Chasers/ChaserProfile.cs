using System.Collections.Generic;
using SlinkyEscape.Core.Arena;

namespace SlinkyEscape.Core.Chasers;

/// <summary>Who is chasing the snake.</summary>
public enum ChaserKind
{
    /// <summary>The owner: cuts the snake off and guards the exit once it opens.</summary>
    Owner,

    /// <summary>The dog: fast and straight at the snake, but stops to pant now and then.</summary>
    Dog,

    /// <summary>The animal catcher: slow, but the net reaches far.</summary>
    Catcher,
}

/// <summary>
/// How a kind of chaser behaves. Personalities are data: a new chaser is a new entry in
/// <see cref="ChaserCatalog"/>, and <see cref="Chaser"/> needs no new branches.
/// </summary>
/// <param name="Kind">Who it is.</param>
/// <param name="SpeedFactor">Speed as a fraction of the snake's base speed.</param>
/// <param name="Radius">Body radius in pixels.</param>
/// <param name="Reach">Extra catching distance beyond the body (arms, the net).</param>
/// <param name="RepathSeconds">How often it rethinks its route: its reaction time.</param>
/// <param name="LookaheadPixels">How far ahead of the head it aims, to cut the snake off (0 = straight at it).</param>
/// <param name="ChaseSeconds">Seconds of chasing before a rest; 0 = never rests.</param>
/// <param name="RestSeconds">Length of each rest.</param>
/// <param name="GuardsExit">True if it stands between the snake and the open exit.</param>
/// <param name="CarriesFlashlight">True if it lights its way where <see cref="EscapeRules.FlashlightRange"/> is set.</param>
public sealed record ChaserProfile(
    ChaserKind Kind,
    float SpeedFactor,
    float Radius,
    float Reach,
    float RepathSeconds,
    float LookaheadPixels,
    float ChaseSeconds,
    float RestSeconds,
    bool GuardsExit,
    bool CarriesFlashlight);

/// <summary>The personalities of every chaser.</summary>
public static class ChaserCatalog
{
    private static readonly Dictionary<ChaserKind, ChaserProfile> Profiles = new()
    {
        [ChaserKind.Owner] = new(ChaserKind.Owner, 0.62f, 17f, 6f, 0.35f, 70f, 0f, 0f, GuardsExit: true, CarriesFlashlight: true),
        [ChaserKind.Dog] = new(ChaserKind.Dog, 0.78f, 14f, 2f, 0.25f, 0f, 5f, 3f, GuardsExit: false, CarriesFlashlight: false),
        [ChaserKind.Catcher] = new(ChaserKind.Catcher, 0.55f, 17f, 22f, 0.45f, 90f, 0f, 0f, GuardsExit: true, CarriesFlashlight: true),
    };

    /// <summary>Profile of a kind of chaser.</summary>
    /// <param name="kind">Which chaser.</param>
    public static ChaserProfile Get(ChaserKind kind) => Profiles[kind];

    /// <summary>The chaser that starts on a map spawn, or null for spawns that are not chasers.</summary>
    /// <param name="spawn">Map spawn.</param>
    public static ChaserKind? FromSpawn(Spawn spawn) => spawn switch
    {
        Spawn.Owner => ChaserKind.Owner,
        Spawn.Dog => ChaserKind.Dog,
        Spawn.Catcher => ChaserKind.Catcher,
        _ => null,
    };
}
