using System;
using System.Linq;
using SlinkyEscape.Core.Stages;
using SlinkyEscape.Rendering;
using SlinkyEscape.Settings;
using SlinkyEscape.UI;

namespace SlinkyEscape.Scenes;

/// <summary>
/// Quick play: any unlocked stage with custom rules. The choices are remembered between
/// sessions. Quick play earns coins but no stars, so the story keeps its meaning.
/// </summary>
public sealed class QuickPlayScene : Scene
{
    private static readonly bool[] OnOff = { false, true };

    private readonly IScene _back;
    private readonly Menu _menu;
    private readonly MenuItem[] _rows;
    private readonly string[] _helpKeys;

    /// <summary>Builds the quick play menu.</summary>
    /// <param name="services">Shared game services.</param>
    /// <param name="back">Scene to go back to.</param>
    public QuickPlayScene(GameServices services, IScene back)
        : base(services)
    {
        _back = back;
        var quick = services.Settings.QuickPlay;
        var unlocked = StageCatalog.All.Where(stage => services.Story.IsUnlocked(stage.Id)).Select(stage => stage.Id).ToArray();
        if (!unlocked.Contains(quick.Stage))
        {
            quick.Stage = StageId.LivingRoom;
        }

        _rows = new MenuItem[]
        {
            new ChoiceItem<StageId>(() => Text.Get("quick.stage"), unlocked, () => quick.Stage, value => Change(() => quick.Stage = value), stage => Text.Get($"stage.{stage}")),
            new ChoiceItem<SnakeSpeed>(() => Text.Get("quick.speed"), Enum.GetValues<SnakeSpeed>(), () => quick.Speed, value => Change(() => quick.Speed = value), speed => Text.Get($"speed.{speed}")),
            new ChoiceItem<ChaserLevel>(() => Text.Get("quick.chasers"), Enum.GetValues<ChaserLevel>(), () => quick.Chasers, value => Change(() => quick.Chasers = value), level => Text.Get($"chasers.{level}")),
            new ChoiceItem<CrashMode>(() => Text.Get("quick.crashes"), Enum.GetValues<CrashMode>(), () => quick.Crashes, value => Change(() => quick.Crashes = value), mode => Text.Get($"crashes.{mode}")),
            new SliderItem(() => Text.Get("quick.foodGoal"), () => quick.FoodGoal, value => Change(() => quick.FoodGoal = value), 1, QuickPlaySettings.MinFoodGoal, QuickPlaySettings.MaxFoodGoal, value => value.ToString(Text.Culture)),
            new ChoiceItem<bool>(() => Text.Get("quick.specials"), OnOff, () => quick.Specials, value => Change(() => quick.Specials = value), on => Text.Get(on ? "options.on" : "options.off")),
            new ButtonItem(() => Text.Get("quick.start"), Start),
            new ButtonItem(() => Text.Get("quick.back"), GoBack),
        };
        _helpKeys = new[] { "quick.stage.help", "quick.speed.help", "quick.chasers.help", "quick.crashes.help", "quick.foodGoal.help", "quick.specials.help", "quick.start.help", "quick.back.help" };

        _menu = new Menu { Top = 130f, Width = services.Input.UsingTouch ? TouchLayout.MenuRoom : 960f, RowHeight = 54f, TextScale = 0.85f, OnBack = GoBack };
        foreach (var row in _rows)
        {
            _menu.Add(row);
        }

        _menu.Select(_rows.Length - 2);
    }

    /// <inheritdoc />
    public override void Update(float deltaSeconds)
    {
        Services.Backdrop.Update(deltaSeconds);
        _menu.Update(Input, Services.Audio);
    }

    /// <inheritdoc />
    public override void Draw(Renderer renderer)
    {
        Services.Backdrop.Draw(renderer, Services.PlayerLook);
        ScreenDrawing.DrawTitle(renderer, Text.Get("quick.title"), 36f);
        _menu.Draw(renderer);
        renderer.DrawWrapped(renderer.UiFont, Text.Get(_helpKeys[_menu.SelectedIndex]), 640f, 580f, 1000f, renderer.Theme.TextDim, 0.68f);
        ScreenDrawing.DrawFooter(renderer, Services.Hint("menu.hint"));
    }

    /// <summary>Applies a change and saves it, so the choices survive a restart.</summary>
    private void Change(Action change)
    {
        change();
        Services.SaveSettings();
    }

    private void Start()
    {
        var quick = Services.Settings.QuickPlay;
        var stage = StageCatalog.Get(quick.Stage);
        Services.Scenes.Switch(new EscapeScene(Services, new EscapeSetup(stage.Id, quick.ToRules(stage), IsStory: false, GameServices.NewSeed(), this)));
    }

    private void GoBack() => Services.Scenes.Switch(_back);
}
