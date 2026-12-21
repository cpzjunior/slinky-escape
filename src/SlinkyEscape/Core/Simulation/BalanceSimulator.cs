using System;
using System.Collections.Generic;
using System.Linq;
using SlinkyEscape.Core.Controllers;
using SlinkyEscape.Core.Events;
using SlinkyEscape.Core.Stages;

namespace SlinkyEscape.Core.Simulation;

/// <summary>Summary of many simulated escapes of one bot on one stage.</summary>
/// <param name="Stage">Stage played.</param>
/// <param name="Bot">Bot profile name.</param>
/// <param name="Runs">Escapes simulated.</param>
/// <param name="EscapeRate">Fraction that got out (0 to 1).</param>
/// <param name="AverageStars">Average stars per run.</param>
/// <param name="AverageSeconds">Average length of the successful escapes.</param>
/// <param name="Caught">Runs that ended caught by a chaser.</param>
/// <param name="Crashed">Runs that ended in a crash.</param>
/// <param name="TimedOut">Runs stopped at the time limit.</param>
/// <param name="AverageCoins">Average coins earned per run.</param>
public sealed record BalanceReport(
    StageId Stage,
    string Bot,
    int Runs,
    double EscapeRate,
    double AverageStars,
    double AverageSeconds,
    int Caught,
    int Crashed,
    int TimedOut,
    double AverageCoins);

/// <summary>
/// Plays stages with bots, without graphics, as fast as the CPU allows. Used to tune the stage
/// numbers: the first stage must be easy even for the weak bot, and the last one still hard
/// for the strong bot.
/// </summary>
public static class BalanceSimulator
{
    /// <summary>Simulated escapes stop after this many seconds (counted as failures).</summary>
    public const float TimeLimitSeconds = 240f;

    private const float StepSeconds = 1f / 60f;

    /// <summary>Plays one escape to the end.</summary>
    /// <param name="stage">Stage to play.</param>
    /// <param name="bot">Bot profile.</param>
    /// <param name="seed">Seed of the escape and of the bot.</param>
    /// <param name="rules">Rules to use instead of the stage rules, if any.</param>
    /// <returns>The result, or null if the time limit was reached.</returns>
    public static EscapeResult? PlayOnce(StageDefinition stage, BotProfile bot, int seed, EscapeRules? rules = null)
    {
        var run = new EscapeRun(stage.CreateMap(), rules ?? stage.Rules, new EventBus(), seed);
        var controller = new SnakeBot(bot, new Random(seed ^ 0x2F6B));
        var steps = (int)((TimeLimitSeconds + EscapeRun.CountdownSeconds) / StepSeconds);
        for (var i = 0; i < steps && run.Phase != EscapePhase.Over; i++)
        {
            run.Update(StepSeconds, controller.GetCommand(run, StepSeconds));
        }

        return run.Result;
    }

    /// <summary>Plays many escapes with consecutive seeds and summarizes them.</summary>
    /// <param name="stage">Stage to play.</param>
    /// <param name="bot">Bot profile.</param>
    /// <param name="runs">How many escapes.</param>
    /// <param name="firstSeed">Seed of the first escape.</param>
    public static BalanceReport Measure(StageDefinition stage, BotProfile bot, int runs, int firstSeed = 1)
    {
        var results = new List<EscapeResult?>();
        for (var i = 0; i < runs; i++)
        {
            results.Add(PlayOnce(stage, bot, firstSeed + i));
        }

        var finished = results.Where(result => result is not null).Select(result => result!).ToList();
        var escaped = finished.Where(result => result.Escaped).ToList();
        return new BalanceReport(
            stage.Id,
            bot.Name,
            runs,
            escaped.Count / (double)runs,
            finished.Sum(result => result.Stars) / (double)runs,
            escaped.Count == 0 ? 0 : escaped.Average(result => result.Seconds),
            finished.Count(result => result.Cause == EndCause.Caught),
            finished.Count(result => result.Cause == EndCause.Crashed),
            results.Count(result => result is null),
            finished.Sum(result => Shop.Coins.ForEscape(result)) / (double)runs);
    }
}
