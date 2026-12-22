using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using SlinkyEscape.Core;
using SlinkyEscape.Core.Arena;
using SlinkyEscape.Core.Shop;
using SlinkyEscape.Rendering;
using NVector2 = System.Numerics.Vector2;

namespace SlinkyEscape.Scenes;

/// <summary>
/// Dim "attract mode" behind the menus: a faint floor and a snake wandering around. It is the
/// same <see cref="Snake"/> the game uses, stepping toward a point that drifts slowly.
/// </summary>
public sealed class Backdrop
{
    private const float StepSeconds = 0.16f;

    private readonly Snake _snake;
    private readonly List<NVector2> _sliding = new();
    private readonly List<Vector2> _points = new();
    private readonly int _width;
    private readonly int _height;
    private float _time;
    private float _stepTimer;

    /// <summary>Creates the backdrop for a screen size.</summary>
    /// <param name="width">Virtual screen width.</param>
    /// <param name="height">Virtual screen height.</param>
    public Backdrop(int width, int height)
    {
        _width = width;
        _height = height;
        _snake = new Snake(MoveGrid.Of(new NVector2(width * 0.2f, height * 0.75f)), Direction.Right, 26);
    }

    /// <summary>Moves the decorative snake.</summary>
    /// <param name="deltaSeconds">Frame duration.</param>
    public void Update(float deltaSeconds)
    {
        _time += deltaSeconds;

        _stepTimer += MathF.Min(deltaSeconds, 1f / 30f);
        if (_stepTimer < StepSeconds)
        {
            return;
        }

        _stepTimer -= StepSeconds;

        // A target that traces a slow figure-eight keeps the snake turning, never stuck.
        var target = new NVector2(
            _width / 2f + MathF.Sin(_time * 0.23f) * _width * 0.38f,
            _height / 2f + MathF.Sin(_time * 0.41f) * _height * 0.34f);
        var wanted = MoveGrid.Quantize(target - _snake.Head, _snake.Direction) ?? _snake.Direction;
        if (wanted == MoveGrid.Opposite(_snake.Direction))
        {
            wanted = _snake.Direction;
        }

        _snake.Step(wanted);
    }

    /// <summary>Draws the faint floor and the snake.</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="look">What the snake wears (the player's cosmetics).</param>
    public void Draw(Renderer renderer, SnakeLook look)
    {
        var line = renderer.Theme.Line * 0.18f;
        for (var x = 0; x < _width; x += 80)
        {
            renderer.FillRect(x, 0f, 2f, _height, line);
        }

        for (var y = 0; y < _height; y += 80)
        {
            renderer.FillRect(0f, y, _width, 2f, line);
        }

        _snake.Interpolate(_stepTimer / StepSeconds, _sliding);
        _points.Clear();
        for (var i = 1; i < _sliding.Count; i++)
        {
            _points.Add(new Vector2(_sliding[i].X, _sliding[i].Y));
        }

        var head = new Vector2(_sliding[0].X, _sliding[0].Y);
        SnakeArt.Draw(renderer, head, _snake.Heading, _points, look, _time, 0.22f, 1.3f);
    }
}

/// <summary>Drawing helpers shared by every screen.</summary>
public static class ScreenDrawing
{
    /// <summary>Darkens everything drawn so far, for overlays and pause screens.</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="amount">0 (no change) to 1 (black).</param>
    public static void Dim(Renderer renderer, float amount = 0.65f) =>
        renderer.FillRect(0f, 0f, renderer.Width, renderer.Height, Color.Black * amount);

    /// <summary>Screen title in the standard position.</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="title">Text of the title.</param>
    /// <param name="y">Top of the title.</param>
    public static void DrawTitle(Renderer renderer, string title, float y = 60f) =>
        renderer.DrawText(renderer.TitleFont, title, new Vector2(renderer.Width / 2f, y), renderer.Theme.Text, TextAlign.Center, 0.8f);

    /// <summary>Small dim text centered near the bottom of the screen (hints, help).</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="text">Text to draw.</param>
    /// <param name="y">Top of the text.</param>
    public static void DrawFooter(Renderer renderer, string text, float y = 665f) =>
        renderer.DrawText(renderer.UiFont, text, new Vector2(renderer.Width / 2f, y), renderer.Theme.TextDim, TextAlign.Center, 0.7f);

    /// <summary>
    /// A five-pointed star made of five petals. The fonts only have Latin-1 characters, so the
    /// stars on screen are drawn, not typed.
    /// </summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="center">Center of the star.</param>
    /// <param name="radius">Distance from the center to a tip.</param>
    /// <param name="color">Fill color.</param>
    public static void DrawStar(Renderer renderer, Vector2 center, float radius, Color color)
    {
        for (var i = 0; i < 5; i++)
        {
            var angle = -MathF.PI / 2f + i * MathF.Tau / 5f;
            var direction = new Vector2(MathF.Cos(angle), MathF.Sin(angle));
            renderer.FillRotatedRect(center + direction * radius * 0.5f, new Vector2(radius, radius * 0.42f), angle, color);
        }

        renderer.FillCircle(center, radius * 0.42f, color);
    }

    /// <summary>A row of stars: earned ones in the accent color, the rest dim.</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="left">Center of the first star.</param>
    /// <param name="earned">Stars earned.</param>
    /// <param name="total">Stars in the row.</param>
    /// <param name="radius">Size of each star.</param>
    /// <param name="spacing">Distance between star centers; 0 packs them close together.</param>
    public static void DrawStarRow(Renderer renderer, Vector2 left, int earned, int total, float radius, float spacing = 0f)
    {
        var step = spacing > 0f ? spacing : radius * 2.4f;
        for (var i = 0; i < total; i++)
        {
            var color = i < earned ? renderer.Theme.Accent : renderer.Theme.Line;
            DrawStar(renderer, left + new Vector2(i * step, 0f), radius, color);
        }
    }

    /// <summary>A time as minutes and seconds, such as "1:05" (rounded up, like a countdown).</summary>
    /// <param name="seconds">Time in seconds.</param>
    public static string Clock(float seconds)
    {
        var whole = (int)MathF.Ceiling(MathF.Max(0f, seconds));
        return $"{whole / 60}:{(whole % 60).ToString("00", System.Globalization.CultureInfo.InvariantCulture)}";
    }

    /// <summary>A coin with its amount next to it.</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="right">Right edge of the text.</param>
    /// <param name="y">Top of the text.</param>
    /// <param name="amount">Number shown.</param>
    /// <param name="scale">Text size.</param>
    public static void DrawCoins(Renderer renderer, float right, float y, int amount, float scale = 0.8f)
    {
        var text = amount.ToString(System.Globalization.CultureInfo.InvariantCulture);
        var width = renderer.MeasureWidth(renderer.UiFont, text, scale);
        renderer.DrawText(renderer.UiFont, text, new Vector2(right, y), renderer.Theme.Accent, TextAlign.Right, scale);
        var coin = new Vector2(right - width - 18f, y + renderer.UiFont.LineSpacing * scale / 2f);
        renderer.FillCircle(coin, 11f, new Color(240, 190, 60));
        renderer.FillCircle(coin, 7f, new Color(250, 215, 100));
    }
}
