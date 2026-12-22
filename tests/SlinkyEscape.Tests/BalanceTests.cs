using SlinkyEscape.Core.Controllers;
using SlinkyEscape.Core.Simulation;
using SlinkyEscape.Core.Stages;
using Xunit;

namespace SlinkyEscape.Tests;

/// <summary>
/// Quick versions of the balance simulation (the full one, with hundreds of escapes per stage,
/// is described in the stages chapter). They guard the difficulty curve against accidental
/// changes: a "harmless" tweak that makes the first stage hard fails here.
/// </summary>
public class BalanceTests
{
    private const int Runs = 30;

    [Fact]
    public void The_first_stage_is_easy_even_for_the_weak_bot()
    {
        var report = BalanceSimulator.Measure(StageCatalog.Get(StageId.LivingRoom), BotProfile.Weak, Runs);

        Assert.True(report.EscapeRate >= 0.6, $"Weak bot escaped only {report.EscapeRate:P0}.");
        Assert.Equal(0, report.Crashed);
    }

    [Fact]
    public void The_strong_bot_beats_the_weak_bot_on_later_stages()
    {
        foreach (var id in new[] { StageId.Backyard, StageId.Street })
        {
            var stage = StageCatalog.Get(id);
            var weak = BalanceSimulator.Measure(stage, BotProfile.Weak, Runs);
            var strong = BalanceSimulator.Measure(stage, BotProfile.Strong, Runs);

            Assert.True(strong.EscapeRate > weak.EscapeRate, $"{id}: strong {strong.EscapeRate:P0} vs weak {weak.EscapeRate:P0}.");
        }
    }

    [Fact]
    public void The_secret_stage_is_still_hard_for_the_strong_bot()
    {
        var report = BalanceSimulator.Measure(StageCatalog.Get(StageId.Sewer), BotProfile.Strong, Runs);

        // 30 escapes swing about ±9 points, and the bot sees through the darkness that people
        // play in, so the upper bound leaves room above the 200-escape result in the docs (56%).
        Assert.InRange(report.EscapeRate, 0.03, 0.75);
    }

    [Fact]
    public void A_simulated_escape_is_repeatable()
    {
        var stage = StageCatalog.Get(StageId.Kitchen);

        var first = BalanceSimulator.PlayOnce(stage, BotProfile.Medium, 7);
        var second = BalanceSimulator.PlayOnce(stage, BotProfile.Medium, 7);

        Assert.Equal(first, second);
    }
}
