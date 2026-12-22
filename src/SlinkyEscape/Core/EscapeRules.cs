namespace SlinkyEscape.Core;

/// <summary>
/// Every number that shapes an escape. Stages are this record changed with <c>with</c>, and
/// the quick play screen changes it the same way, so a new variant is a new set of values,
/// never a new <c>if</c> in the rules.
/// </summary>
public sealed record EscapeRules
{
    /// <summary>Standard rules: those of the first stage before its own changes.</summary>
    public static EscapeRules Default { get; } = new();

    /// <summary>
    /// Snake speed in pixels per second. The snake moves one 20-pixel square per step, so 160
    /// means 8 squares per second (a step every 0.125 s).
    /// </summary>
    public float SnakeSpeed { get; init; } = 160f;

    /// <summary>Body segments at the start.</summary>
    public int StartSegments { get; init; } = 5;

    /// <summary>Segments added by each food.</summary>
    public int GrowthPerFood { get; init; } = 2;

    /// <summary>Food needed to open the exit.</summary>
    public int FoodGoal { get; init; } = 8;

    /// <summary>Food items lying on the floor at the same time.</summary>
    public int FoodOnField { get; init; } = 5;

    /// <summary>Extra food (beyond the goal) that earns the "glutton" star.</summary>
    public int BonusFoodForStar { get; init; } = 3;

    /// <summary>Escaping within this many seconds earns the "speedy" star.</summary>
    public float ParSeconds { get; init; } = 90f;

    /// <summary>
    /// True: hitting a wall, an obstacle or the own body ends the escape. False: the snake
    /// stops, loses some tail and one food, blinks for a moment and waits for the player to
    /// pick a free direction.
    /// </summary>
    public bool CrashesAreFatal { get; init; } = true;

    /// <summary>Segments lost in a non-fatal crash.</summary>
    public int CrashPenaltySegments { get; init; } = 3;

    /// <summary>Seconds of blinking after a non-fatal crash, during which crashes are ignored.</summary>
    public float InvulnerableSeconds { get; init; } = 1.2f;

    /// <summary>Multiplies the speed of every chaser.</summary>
    public float ChaserSpeedFactor { get; init; } = 1f;

    /// <summary>How far (pixels) chasers may aim off the snake; bigger is easier.</summary>
    public float ChaserAimError { get; init; } = 40f;

    /// <summary>Seconds after "GO" before the chasers notice the snake.</summary>
    public float ChaserWakeSeconds { get; init; } = 2f;

    /// <summary>Chance (0 to 1) that a new food also brings a special item, if none is lying around.</summary>
    public float SpecialChance { get; init; } = 0.3f;

    /// <summary>Seconds a special item stays on the floor before it disappears.</summary>
    public float SpecialLifetimeSeconds { get; init; } = 9f;

    /// <summary>Speed multiplier while the head is on a wet sprinkler tile.</summary>
    public float WetSpeedFactor { get; init; } = 0.6f;

    /// <summary>Sprinklers switch on and off every this many seconds; 0 keeps them always wet.</summary>
    public float SprinklerPeriodSeconds { get; init; }

    /// <summary>Hazards switch on and off every this many seconds; 0 keeps them always on.</summary>
    public float HazardPeriodSeconds { get; init; }

    /// <summary>Car speed in pixels per second.</summary>
    public float CarSpeed { get; init; } = 210f;

    /// <summary>Shortest pause, in seconds, between two cars on the same lane.</summary>
    public float CarGapMinSeconds { get; init; } = 1.8f;

    /// <summary>Longest pause, in seconds, between two cars on the same lane.</summary>
    public float CarGapMaxSeconds { get; init; } = 3.6f;

    /// <summary>Pedestrian speed in pixels per second.</summary>
    public float WalkerSpeed { get; init; } = 60f;

    /// <summary>Radius of light around the snake's head; 0 means no darkness.</summary>
    public float VisionRadius { get; init; }

    /// <summary>
    /// How far the flashlights of the chasers reach; 0 means they carry none. Only drawn: the
    /// chasers know where the snake is with or without light.
    /// </summary>
    public float FlashlightRange { get; init; }
}
