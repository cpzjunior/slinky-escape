using System;
using Microsoft.Xna.Framework;
using SlinkyEscape.Core;
using SlinkyEscape.Core.Stages;
using SlinkyEscape.Input;
using SlinkyEscape.Rendering;
using SlinkyEscape.UI;

namespace SlinkyEscape.Scenes;

/// <summary>
/// The page of the story before a stage: what is happening, what is new in this stage and
/// how to play. The text appears letter by letter; any key shows it all at once.
/// </summary>
public sealed class StageIntroScene : Scene
{
    /// <summary>Letters per second of the typewriter effect.</summary>
    private const float LettersPerSecond = 70f;

    private readonly StageId _stage;
    private readonly IScene _back;
    private readonly Menu _menu;
    private readonly string _storyKey;
    private float _letters;

    /// <summary>Prepares the page.</summary>
    /// <param name="services">Shared game services.</param>
    /// <param name="stage">Stage about to be played.</param>
    /// <param name="back">Scene to go back to.</param>
    public StageIntroScene(GameServices services, StageId stage, IScene back)
        : base(services)
    {
        _stage = stage;
        _back = back;
        _storyKey = $"intro.{stage}";
        _menu = new Menu { Top = 562f, RowHeight = 46f, OnBack = GoBack }
            .Add(new ButtonItem(() => Text.Get("intro.start"), Start))
            .Add(new ButtonItem(() => Text.Get("intro.back"), GoBack));

        // Seen before: no need to wait for the typewriter again.
        if (Services.Story.SeenIntros.Contains(stage))
        {
            _letters = float.MaxValue;
        }
    }

    /// <inheritdoc />
    public override void Update(float deltaSeconds)
    {
        Services.Backdrop.Update(deltaSeconds);
        var length = Text.Get(_storyKey).Length;
        if (_letters < length)
        {
            _letters += deltaSeconds * LettersPerSecond;
            if (Input.Confirm || Input.LeftClicked)
            {
                // The first press finishes the text; the next ones go to the menu.
                _letters = length;
            }

            return;
        }

        _menu.Update(Input, Services.Audio);
    }

    /// <inheritdoc />
    public override void Draw(Renderer renderer)
    {
        Services.Backdrop.Draw(renderer, Services.PlayerLook);
        var theme = renderer.Theme;
        var definition = StageCatalog.Get(_stage);
        var index = 1 + StageCatalog.All.IndexOfStage(_stage);

        renderer.DrawText(renderer.UiFont, Text.Format("intro.chapter", index), new Vector2(640f, 40f), theme.TextDim, TextAlign.Center, 0.8f);
        ScreenDrawing.DrawTitle(renderer, Text.Get($"stage.{_stage}"), 80f);

        var story = Text.Get(_storyKey);
        var shown = story[..(int)Math.Clamp(_letters, 0f, story.Length)];
        renderer.DrawWrapped(renderer.UiFont, shown, 640f, 160f, 980f, theme.Text, 0.78f);

        if (_letters >= story.Length)
        {
            var help = Text.Get($"stage.{_stage}.help");
            renderer.FillRect(150f, 330f, 980f, 128f, theme.Panel * 0.85f);
            renderer.DrawWrapped(renderer.UiFont, help, 640f, 342f, 940f, theme.Accent, 0.64f);
            var goal = Text.Format("intro.goal", definition.Rules.FoodGoal, ScreenDrawing.Clock(definition.Rules.ParSeconds), definition.Rules.BonusFoodForStar);
            renderer.DrawWrapped(renderer.UiFont, goal, 640f, 424f, 940f, theme.TextDim, 0.56f);
            DrawItemLegend(renderer);
            _menu.Draw(renderer);
        }

        ScreenDrawing.DrawFooter(renderer, Text.Get(ControlSchemes.HelpKey(Services.Settings.Control)));
    }

    /// <summary>The four special items, each with its icon and what it does.</summary>
    private void DrawItemLegend(Renderer renderer)
    {
        const float columnWidth = 245f;
        var kinds = new[] { SpecialKind.Pepper, SpecialKind.Ice, SpecialKind.Shield, SpecialKind.Bell };
        var left = 640f - columnWidth * kinds.Length / 2f;
        for (var i = 0; i < kinds.Length; i++)
        {
            var x = left + i * columnWidth;
            ArenaArt.DrawSpecial(renderer, new Vector2(x + 22f, 494f), kinds[i], 1.3f);
            renderer.DrawText(renderer.UiFont, Text.Get($"special.{kinds[i]}"), new Vector2(x + 44f, 470f), renderer.Theme.Text, TextAlign.Left, 0.5f);
            renderer.DrawWrapped(renderer.UiFont, Text.Get($"special.{kinds[i]}.help"), x + 44f + 95f, 492f, 190f, renderer.Theme.TextDim, 0.42f);
        }
    }

    private void Start()
    {
        if (!Services.Story.SeenIntros.Contains(_stage))
        {
            Services.Story.SeenIntros.Add(_stage);
            Services.SaveStory();
        }

        var definition = StageCatalog.Get(_stage);
        Services.Scenes.Switch(new EscapeScene(Services, new EscapeSetup(_stage, definition.Rules, IsStory: true, GameServices.NewSeed(), _back)));
    }

    private void GoBack() => Services.Scenes.Switch(_back);
}

/// <summary>Small lookups over the stage list.</summary>
public static class StageListExtensions
{
    /// <summary>Position of a stage in the story (0 for the first).</summary>
    /// <param name="stages">The stage list.</param>
    /// <param name="id">The stage to find.</param>
    public static int IndexOfStage(this System.Collections.Generic.IReadOnlyList<StageDefinition> stages, StageId id)
    {
        for (var i = 0; i < stages.Count; i++)
        {
            if (stages[i].Id == id)
            {
                return i;
            }
        }

        return -1;
    }
}
