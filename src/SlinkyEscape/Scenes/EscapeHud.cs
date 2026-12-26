using System;
using Microsoft.Xna.Framework;
using SlinkyEscape.Core;
using SlinkyEscape.Localization;
using SlinkyEscape.Rendering;

namespace SlinkyEscape.Scenes;

/// <summary>
/// The bar above the arena: stage name, hunger meter, time against par and the specials in
/// effect. Everything the player needs at a glance, and nothing else.
/// </summary>
public static class EscapeHud
{
    private const float MeterLeft = 330f;
    private const float MeterWidth = 360f;

    private static float _spacing = 125f;

    /// <summary>Draws the HUD.</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="text">Translations.</param>
    /// <param name="run">The escape.</param>
    /// <param name="setup">What is being played.</param>
    /// <param name="time">Seconds, for blinking.</param>
    /// <param name="hasPauseButton">True if the corner belongs to the pause button.</param>
    public static void Draw(Renderer renderer, Localizer text, EscapeRun run, EscapeSetup setup, float time, bool hasPauseButton)
    {
        var theme = renderer.Theme;
        var font = renderer.UiFont;
        renderer.FillRect(0f, 0f, renderer.Width, ArenaLayout.HudHeight, theme.Panel);
        renderer.FillRect(0f, ArenaLayout.HudHeight - 3f, renderer.Width, 3f, theme.Line);

        var title = text.Get($"stage.{setup.Stage}");
        renderer.DrawText(font, title, new Vector2(20f, 12f), theme.Text, TextAlign.Left, 0.75f);
        renderer.DrawText(font, text.Get(setup.IsStory ? "hud.story" : "hud.quickPlay"), new Vector2(20f, 44f), theme.TextDim, TextAlign.Left, 0.55f);

        DrawHungerMeter(renderer, text, run, time);

        // Time: the par turns red once it has passed, since the speedy star is gone.
        var overPar = run.ElapsedSeconds > run.Rules.ParSeconds;
        renderer.DrawText(font, ScreenDrawing.Clock(run.ElapsedSeconds), new Vector2(800f, 10f), overPar ? theme.Bad : theme.Text, TextAlign.Center, 0.9f);
        renderer.DrawText(font, text.Format("hud.par", ScreenDrawing.Clock(run.Rules.ParSeconds)), new Vector2(800f, 46f), theme.TextDim, TextAlign.Center, 0.5f);

        DrawEffects(renderer, text, run, hasPauseButton ? 1200f : renderer.Width);
    }

    private static void DrawHungerMeter(Renderer renderer, Localizer text, EscapeRun run, float time)
    {
        var theme = renderer.Theme;
        var goal = run.Rules.FoodGoal;
        var bonusGoal = goal + run.Rules.BonusFoodForStar;
        var eaten = run.FoodEaten;
        var label = run.ExitOpen
            ? text.Format("hud.exitOpen", eaten, bonusGoal)
            : text.Format("hud.hunger", eaten, goal);
        var labelColor = run.ExitOpen && time * 3f % 2f < 1f ? theme.Good : theme.Text;
        renderer.DrawText(renderer.UiFont, label, new Vector2(MeterLeft, 8f), labelColor, TextAlign.Left, 0.6f);

        // One box per food up to the glutton star; the goal boxes first, the bonus ones after.
        var boxes = bonusGoal;
        var gap = 3f;
        var width = (MeterWidth - gap * (boxes - 1)) / boxes;
        for (var i = 0; i < boxes; i++)
        {
            var x = MeterLeft + i * (width + gap);
            var bonus = i >= goal;
            var filled = i < eaten;
            var color = filled ? (bonus ? theme.Accent : theme.Good) : theme.Line;
            renderer.FillRect(x, 42f, width, 20f, color);
            if (bonus && !filled)
            {
                renderer.FillRect(x + 2f, 44f, width - 4f, 16f, theme.Panel);
            }
        }
    }

    private static void DrawEffects(Renderer renderer, Localizer text, EscapeRun run, float right)
    {
        // Up to three effects fit with their names; a fourth squeezes them together.
        var active = (run.PepperSecondsLeft > 0f ? 1 : 0) + (run.IceSecondsLeft > 0f ? 1 : 0)
            + (run.ShieldSecondsLeft > 0f ? 1 : 0) + (run.BellSecondsLeft > 0f ? 1 : 0);
        // The pause button of touch screens takes the corner, and the third effect moves a little.
        const float left = 900f;
        _spacing = active > 3 ? (right - left) / 4f : MathF.Min(125f, (right - left) / Math.Max(1, active));
        var x = left;
        DrawEffect(renderer, text, ref x, SpecialKind.Pepper, run.PepperSecondsLeft, EscapeRun.PepperSeconds);
        DrawEffect(renderer, text, ref x, SpecialKind.Ice, run.IceSecondsLeft, EscapeRun.IceSeconds);
        DrawEffect(renderer, text, ref x, SpecialKind.Shield, run.ShieldSecondsLeft, EscapeRun.ShieldSeconds);
        DrawEffect(renderer, text, ref x, SpecialKind.Bell, run.BellSecondsLeft, EscapeRun.BellSeconds);
    }

    private static void DrawEffect(Renderer renderer, Localizer text, ref float x, SpecialKind kind, float left, float total)
    {
        if (left <= 0f)
        {
            return;
        }

        ArenaArt.DrawSpecial(renderer, new Vector2(x + 16f, 30f), kind, 1.1f);
        var bar = _spacing - 14f;
        renderer.FillRect(x, 54f, bar, 8f, renderer.Theme.Line);
        renderer.FillRect(x, 54f, bar * Math.Clamp(left / total, 0f, 1f), 8f, renderer.Theme.Accent);
        if (_spacing > 99f)
        {
            // Long names ("Peperoncino") shrink a little instead of touching the next effect.
            var name = text.Get($"special.{kind}");
            var scale = MathF.Min(0.42f, (_spacing - 42f) / renderer.MeasureWidth(renderer.UiFont, name));
            renderer.DrawText(renderer.UiFont, name, new Vector2(x + 36f, 20f), renderer.Theme.Text, TextAlign.Left, scale);
        }

        x += _spacing;
    }
}
