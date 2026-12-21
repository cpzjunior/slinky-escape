using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using SlinkyEscape.Audio;
using SlinkyEscape.Core;
using SlinkyEscape.Core.Events;
using SlinkyEscape.Core.Shop;
using SlinkyEscape.Core.Stages;
using SlinkyEscape.Rendering;
using SlinkyEscape.UI;

namespace SlinkyEscape.Scenes;

/// <summary>
/// After an escape: what happened, the numbers, the stars (revealed one by one), the coins
/// earned and what was unlocked. The progress is recorded and saved when the screen opens.
/// </summary>
public sealed class ResultScene : Scene
{
    /// <summary>Pause between two stars appearing.</summary>
    private const float StarInterval = 0.45f;

    /// <summary>Distance between the stars, wide enough for the longest label under them.</summary>
    private const float StarSpacing = 110f;

    private readonly EscapeSetup _setup;
    private readonly EscapeResult _result;
    private readonly EscapeEnded _ending;
    private readonly Menu _menu;
    private readonly int _coins;
    private readonly StoryUpdate? _update;
    private float _time;
    private int _starsShown;

    /// <summary>Records the result and builds the screen.</summary>
    /// <param name="services">Shared game services.</param>
    /// <param name="setup">What was played.</param>
    /// <param name="ending">How it ended.</param>
    public ResultScene(GameServices services, EscapeSetup setup, EscapeEnded ending)
        : base(services)
    {
        _setup = setup;
        _ending = ending;
        _result = ending.Result;
        _coins = Coins.ForEscape(_result);
        Services.Shop.Earn(_coins);
        Services.SaveShop();
        if (setup.IsStory)
        {
            _update = Services.Story.Record(setup.Stage, _result);
            Services.SaveStory();
        }

        _menu = new Menu { Top = 520f, RowHeight = 46f, TextScale = 0.85f, OnBack = GoBack };
        if (NextStage() is { } next)
        {
            _menu.Add(new ButtonItem(() => Text.Format("result.next", Text.Get($"stage.{next}")), () => Services.Scenes.Switch(new StageIntroScene(Services, next, setup.ReturnTo))));
        }

        _menu.Add(new ButtonItem(() => Text.Get("result.retry"), Retry))
            .Add(new ButtonItem(() => Text.Get("result.shop"), () => Services.Scenes.Switch(new ShopScene(Services, this))))
            .Add(new ButtonItem(() => Text.Get("result.back"), GoBack));
    }

    /// <inheritdoc />
    public override void Update(float deltaSeconds)
    {
        _time += deltaSeconds;
        Services.Backdrop.Update(deltaSeconds);

        var due = Math.Min(_result.Stars, (int)((_time - 0.4f) / StarInterval) + 1);
        if (_time > 0.4f && due > _starsShown)
        {
            _starsShown = due;
            Services.Audio.Play(SoundCue.Star, pitch: 0.15f * _starsShown);
        }

        _menu.Update(Input, Services.Audio);
    }

    /// <inheritdoc />
    public override void Draw(Renderer renderer)
    {
        Services.Backdrop.Draw(renderer, Services.PlayerLook);
        var theme = renderer.Theme;
        var font = renderer.UiFont;

        var titleKey = _result.Escaped ? "escape.escaped" : _result.Cause == EndCause.Caught ? "escape.caught" : "escape.crashed";
        renderer.DrawText(renderer.TitleFont, Text.Get(titleKey), new Vector2(640f, 30f), _result.Escaped ? theme.Good : theme.Bad, TextAlign.Center, 0.8f);
        renderer.DrawWrapped(font, Text.Get(ReasonKey()), 640f, 112f, 1000f, theme.Text, 0.7f);

        ScreenDrawing.DrawStarRow(renderer, new Vector2(640f - StarSpacing, 205f), _starsShown, StageCatalog.StarsPerStage, 20f, StarSpacing);
        DrawStarLabels(renderer);

        var y = 300f;
        var stats = new[]
        {
            Text.Format("result.food", _result.FoodEaten, _result.FoodGoal),
            Text.Format("result.time", ScreenDrawing.Clock(_result.Seconds)),
            Text.Format("result.length", _result.Segments),
            Text.Format("result.score", _result.Score),
        };
        foreach (var line in stats)
        {
            renderer.DrawText(font, line, new Vector2(640f, y), theme.Text, TextAlign.Center, 0.75f);
            y += 32f;
        }

        ScreenDrawing.DrawCoins(renderer, 700f, y + 4f, _coins, 0.75f);
        renderer.DrawText(font, "+", new Vector2(560f, y + 4f), theme.Accent, TextAlign.Center, 0.75f);
        DrawNews(renderer);

        _menu.Draw(renderer);
    }

    /// <summary>Small labels under the stars: which star is which.</summary>
    private void DrawStarLabels(Renderer renderer)
    {
        var labels = new[] { "result.star.escape", "result.star.speedy", "result.star.glutton" };
        var earned = new[] { _result.EscapeStar, _result.SpeedyStar, _result.GluttonStar };
        for (var i = 0; i < labels.Length; i++)
        {
            var color = earned[i] ? renderer.Theme.Accent : renderer.Theme.TextDim * 0.7f;
            renderer.DrawText(renderer.UiFont, Text.Get(labels[i]), new Vector2(640f + (i - 1) * StarSpacing, 232f), color, TextAlign.Center, 0.42f);
        }
    }

    /// <summary>New best score and unlocked stages, if any.</summary>
    private void DrawNews(Renderer renderer)
    {
        if (_update is null)
        {
            renderer.DrawText(renderer.UiFont, Text.Get("result.quickPlayNote"), new Vector2(640f, 470f), renderer.Theme.TextDim, TextAlign.Center, 0.6f);
            return;
        }

        var news = new List<string>();
        if (_update.NewBestScore)
        {
            news.Add(Text.Get("result.newBest"));
        }

        news.AddRange(_update.Unlocked.Select(stage => Text.Format("result.unlocked", Text.Get($"stage.{stage}"))));
        if (news.Count > 0 && _time * 2f % 2f < 1.6f)
        {
            renderer.DrawText(renderer.UiFont, string.Join("  ·  ", news), new Vector2(640f, 470f), renderer.Theme.Accent, TextAlign.Center, 0.65f);
        }
    }

    /// <summary>The sentence under the title: the stage's epilogue, who caught the snake or what it hit.</summary>
    private string ReasonKey()
    {
        if (_result.Escaped)
        {
            return $"outro.{_setup.Stage}";
        }

        return _result.Cause == EndCause.Caught
            ? $"result.caught.{_ending.Catcher ?? Core.Chasers.ChaserKind.Owner}"
            : $"result.crash.{_ending.Crash ?? CrashCause.Wall}";
    }

    /// <summary>The next story stage, if this was a story escape and the next stage is open.</summary>
    private StageId? NextStage()
    {
        if (!_setup.IsStory || !_result.Escaped || StageCatalog.Next(_setup.Stage) is not { } next)
        {
            return null;
        }

        return Services.Story.IsUnlocked(next) ? next : null;
    }

    private void Retry() => Services.Scenes.Switch(new EscapeScene(Services, _setup with { Seed = GameServices.NewSeed() }));

    private void GoBack() => Services.Scenes.Switch(_setup.ReturnTo);
}
