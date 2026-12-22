using System.Linq;
using SlinkyEscape.Core;
using SlinkyEscape.Core.Events;
using SlinkyEscape.Core.Stages;
using SlinkyEscape.Settings;
using Xunit;

namespace SlinkyEscape.Tests;

public class StoryProgressTests
{
    private static EscapeResult Escape(int stars) => stars switch
    {
        0 => new EscapeResult(EndCause.Caught, 3, 8, 3, 40f, 75f, 9, 0),
        1 => new EscapeResult(EndCause.Escaped, 8, 8, 3, 90f, 75f, 20, 0),
        2 => new EscapeResult(EndCause.Escaped, 8, 8, 3, 60f, 75f, 20, 0),
        _ => new EscapeResult(EndCause.Escaped, 11, 8, 3, 60f, 75f, 26, 0),
    };

    [Fact]
    public void Only_the_first_stage_is_open_at_the_start()
    {
        var story = new StoryProgress();

        Assert.True(story.IsUnlocked(StageId.LivingRoom));
        Assert.All(StageCatalog.All.Skip(1), stage => Assert.False(story.IsUnlocked(stage.Id)));
    }

    [Fact]
    public void Stars_count_only_once_per_stage_and_open_new_stages()
    {
        var story = new StoryProgress();

        var first = story.Record(StageId.LivingRoom, Escape(1));
        var again = story.Record(StageId.LivingRoom, Escape(1));
        var better = story.Record(StageId.LivingRoom, Escape(3));

        Assert.Equal(1, first.NewStars);
        Assert.Equal(new[] { StageId.Kitchen }, first.Unlocked);
        Assert.Equal(0, again.NewStars);
        Assert.Empty(again.Unlocked);
        Assert.Equal(2, better.NewStars);
        Assert.Equal(new[] { StageId.Backyard }, better.Unlocked);
        Assert.Equal(3, story.TotalStars);
    }

    [Fact]
    public void A_failed_escape_counts_as_an_attempt_but_not_as_a_best_time()
    {
        var story = new StoryProgress();

        story.Record(StageId.LivingRoom, Escape(0));
        story.Record(StageId.LivingRoom, Escape(2));
        story.Record(StageId.LivingRoom, Escape(1));

        var record = story.RecordOf(StageId.LivingRoom);
        Assert.Equal(3, record.Attempts);
        Assert.Equal(2, record.Escapes);
        Assert.Equal(60f, record.BestSeconds);
        Assert.Equal(2, record.Stars);
    }

    [Fact]
    public void The_secret_stage_needs_almost_every_star()
    {
        var story = new StoryProgress();
        foreach (var stage in StageCatalog.All.Where(stage => !stage.IsSecret))
        {
            story.Record(stage.Id, Escape(2));
        }

        Assert.False(story.IsUnlocked(StageId.Sewer));

        story.Record(StageId.LivingRoom, Escape(3));
        story.Record(StageId.Kitchen, Escape(3));
        Assert.True(story.IsUnlocked(StageId.Sewer));
    }

    [Fact]
    public void Sanitize_repairs_hand_edited_values()
    {
        var story = new StoryProgress();
        story.Records[StageId.Kitchen] = new StageRecord { Stars = 9, BestScore = -5, BestSeconds = float.NaN, Escapes = 3, Attempts = 1 };
        story.Records[(StageId)99] = new StageRecord { Stars = 3 };
        story.SeenIntros.AddRange(new[] { StageId.Kitchen, StageId.Kitchen, (StageId)42 });

        story.Sanitize();

        var record = story.RecordOf(StageId.Kitchen);
        Assert.Equal(StageCatalog.StarsPerStage, record.Stars);
        Assert.Equal(0, record.BestScore);
        Assert.Equal(0f, record.BestSeconds);
        Assert.Equal(3, record.Attempts);
        Assert.False(story.Records.ContainsKey((StageId)99));
        Assert.Equal(new[] { StageId.Kitchen }, story.SeenIntros);
    }
}

public class QuickPlayTests
{
    [Fact]
    public void Normal_choices_keep_the_stage_rules_except_the_food_goal()
    {
        var stage = StageCatalog.Get(StageId.Kitchen);
        var quick = new QuickPlaySettings { Stage = StageId.Kitchen, FoodGoal = 6 };

        var rules = quick.ToRules(stage);

        Assert.Equal(stage.Rules with { FoodGoal = 6 }, rules);
    }

    [Fact]
    public void Speed_changes_how_many_squares_per_second_the_snake_moves()
    {
        var stage = StageCatalog.Get(StageId.LivingRoom);

        var fast = new QuickPlaySettings { Speed = SnakeSpeed.Fast }.ToRules(stage);
        var slow = new QuickPlaySettings { Speed = SnakeSpeed.Slow }.ToRules(stage);

        Assert.True(fast.SnakeSpeed > stage.Rules.SnakeSpeed);
        Assert.True(slow.SnakeSpeed < stage.Rules.SnakeSpeed);
    }

    [Fact]
    public void Crash_mode_and_chasers_override_the_stage()
    {
        var stage = StageCatalog.Get(StageId.Kitchen);
        var quick = new QuickPlaySettings { Crashes = CrashMode.Forgiving, Chasers = ChaserLevel.Relentless, Specials = false };

        var rules = quick.ToRules(stage);

        Assert.False(rules.CrashesAreFatal);
        Assert.True(rules.ChaserSpeedFactor > stage.Rules.ChaserSpeedFactor);
        Assert.True(rules.ChaserAimError < stage.Rules.ChaserAimError);
        Assert.Equal(0f, rules.SpecialChance);
    }

    [Fact]
    public void Sanitize_clamps_the_food_goal_and_unknown_values()
    {
        var quick = new QuickPlaySettings { FoodGoal = 99, Speed = (SnakeSpeed)7, Stage = (StageId)12 };

        quick.Sanitize();

        Assert.Equal(QuickPlaySettings.MaxFoodGoal, quick.FoodGoal);
        Assert.Equal(SnakeSpeed.Normal, quick.Speed);
        Assert.Equal(StageId.LivingRoom, quick.Stage);
    }
}
