using System;
using SlinkyEscape.Core;
using SlinkyEscape.Core.Stages;

namespace SlinkyEscape.Settings;

/// <summary>Speed of the snake in quick play.</summary>
public enum SnakeSpeed
{
    /// <summary>Slower: more time to steer.</summary>
    Slow,

    /// <summary>The stage's own speed.</summary>
    Normal,

    /// <summary>Faster: pure reflexes.</summary>
    Fast,
}

/// <summary>How hard the chasers try in quick play.</summary>
public enum ChaserLevel
{
    /// <summary>Slower and clumsier.</summary>
    Calm,

    /// <summary>As in the story.</summary>
    Normal,

    /// <summary>Faster and sharper.</summary>
    Relentless,
}

/// <summary>What a crash does in quick play.</summary>
public enum CrashMode
{
    /// <summary>Whatever the stage does in the story.</summary>
    Stage,

    /// <summary>Crashes only cost some tail.</summary>
    Forgiving,

    /// <summary>Any crash ends the escape.</summary>
    Fatal,
}

/// <summary>
/// Choices of the quick play screen. They only affect quick play: story stages keep their own
/// rules, otherwise the stars could be earned the easy way.
/// </summary>
public sealed class QuickPlaySettings
{
    /// <summary>Smallest food goal.</summary>
    public const int MinFoodGoal = 4;

    /// <summary>Largest food goal.</summary>
    public const int MaxFoodGoal = 24;

    /// <summary>Stage to play (only unlocked stages can be picked on screen).</summary>
    public StageId Stage { get; set; } = StageId.LivingRoom;

    /// <summary>Snake speed.</summary>
    public SnakeSpeed Speed { get; set; } = SnakeSpeed.Normal;

    /// <summary>Chaser strength.</summary>
    public ChaserLevel Chasers { get; set; } = ChaserLevel.Normal;

    /// <summary>What a crash does.</summary>
    public CrashMode Crashes { get; set; } = CrashMode.Stage;

    /// <summary>Food needed to open the exit.</summary>
    public int FoodGoal { get; set; } = 10;

    /// <summary>Special items on or off.</summary>
    public bool Specials { get; set; } = true;

    /// <summary>Turns the menu choices into the numbers the escape understands.</summary>
    /// <param name="stage">The chosen stage.</param>
    public EscapeRules ToRules(StageDefinition stage)
    {
        var rules = stage.Rules;
        var speedFactor = Speed switch
        {
            SnakeSpeed.Slow => 0.8f,
            SnakeSpeed.Fast => 1.2f,
            _ => 1f,
        };

        return rules with
        {
            SnakeSpeed = rules.SnakeSpeed * speedFactor,

            // Turning scales with speed, so the tightest circle keeps the same size.
            TurnRate = rules.TurnRate * speedFactor,
            FoodGoal = FoodGoal,
            SpecialChance = Specials ? rules.SpecialChance : 0f,
            CrashesAreFatal = Crashes switch
            {
                CrashMode.Forgiving => false,
                CrashMode.Fatal => true,
                _ => rules.CrashesAreFatal,
            },
            ChaserSpeedFactor = rules.ChaserSpeedFactor * Chasers switch
            {
                ChaserLevel.Calm => 0.8f,
                ChaserLevel.Relentless => 1.15f,
                _ => 1f,
            },
            ChaserAimError = Chasers switch
            {
                ChaserLevel.Calm => rules.ChaserAimError * 1.6f,
                ChaserLevel.Relentless => rules.ChaserAimError * 0.5f,
                _ => rules.ChaserAimError,
            },
        };
    }

    /// <summary>Brings every value back into its valid range.</summary>
    public void Sanitize()
    {
        Stage = Enum.IsDefined(Stage) ? Stage : StageId.LivingRoom;
        Speed = Enum.IsDefined(Speed) ? Speed : SnakeSpeed.Normal;
        Chasers = Enum.IsDefined(Chasers) ? Chasers : ChaserLevel.Normal;
        Crashes = Enum.IsDefined(Crashes) ? Crashes : CrashMode.Stage;
        FoodGoal = Math.Clamp(FoodGoal, MinFoodGoal, MaxFoodGoal);
    }
}
