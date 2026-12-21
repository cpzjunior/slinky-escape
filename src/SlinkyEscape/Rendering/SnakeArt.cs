using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using SlinkyEscape.Core.Shop;
using NVector2 = System.Numerics.Vector2;

namespace SlinkyEscape.Rendering;

/// <summary>
/// Draws the snake from circles: tail first, so the head ends on top. Everything is
/// primitive shapes, so a new skin or hat is a few lines here and no image files.
/// </summary>
public static class SnakeArt
{
    /// <summary>Drawn radius of the head (a bit bigger than its collision circle).</summary>
    private const float HeadDrawRadius = 13f;

    /// <summary>Drawn radius of the thickest body segment.</summary>
    private const float BodyDrawRadius = 11f;

    /// <summary>Draws a snake.</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="head">Head position on screen.</param>
    /// <param name="heading">Direction the head faces, in radians.</param>
    /// <param name="segments">Body segments on screen, neck first.</param>
    /// <param name="look">Cosmetics.</param>
    /// <param name="time">Seconds, for animations (rainbow, tongue, googly eyes).</param>
    /// <param name="opacity">1 normally; lower while blinking.</param>
    /// <param name="scale">Size multiplier (the shop preview draws it bigger).</param>
    public static void Draw(
        Renderer renderer,
        Vector2 head,
        float heading,
        IReadOnlyList<Vector2> segments,
        SnakeLook look,
        float time,
        float opacity = 1f,
        float scale = 1f)
    {
        var count = segments.Count;
        for (var i = count - 1; i >= 0; i--)
        {
            // The body tapers toward the tail.
            var taper = 1f - 0.5f * i / Math.Max(1, count);
            var radius = BodyDrawRadius * taper * scale;
            var color = SkinColor(look.Skin, i, time);
            renderer.FillCircle(segments[i], radius + 1.5f * scale, Shade(color, 0.6f) * opacity);
            renderer.FillCircle(segments[i], radius, color * opacity);
            DrawPattern(renderer, look, segments, i, radius, color, opacity);
        }

        DrawHead(renderer, head, heading, look, time, opacity, scale);
    }

    /// <summary>Main color of a skin at a body segment.</summary>
    /// <param name="skin">The skin.</param>
    /// <param name="segment">Segment index (the rainbow flows along the body).</param>
    /// <param name="time">Seconds, for the rainbow.</param>
    public static Color SkinColor(Skin skin, int segment, float time) => skin switch
    {
        Skin.Coral => new Color(240, 110, 90),
        Skin.Banana => new Color(240, 210, 70),
        Skin.Ocean => new Color(60, 140, 220),
        Skin.Grape => new Color(150, 90, 200),
        Skin.Albino => new Color(245, 240, 230),
        Skin.Midnight => new Color(40, 44, 70),
        Skin.Rainbow => FromHue((segment * 0.06f + time * 0.25f) % 1f),
        Skin.Gold => new Color(236, 190, 60),
        _ => new Color(70, 180, 90),
    };

    /// <summary>A darker or lighter version of a color.</summary>
    /// <param name="color">Original color.</param>
    /// <param name="factor">Below 1 darkens, above 1 lightens.</param>
    public static Color Shade(Color color, float factor) => factor <= 1f
        ? new Color((int)(color.R * factor), (int)(color.G * factor), (int)(color.B * factor), color.A)
        : Color.Lerp(color, Color.White, Math.Clamp(factor - 1f, 0f, 1f));

    /// <summary>A fully saturated color from a hue between 0 and 1.</summary>
    /// <param name="hue">0 red, 1/3 green, 2/3 blue.</param>
    public static Color FromHue(float hue)
    {
        var h = hue * 6f;
        var x = 1f - MathF.Abs(h % 2f - 1f);
        var (r, g, b) = (int)h switch
        {
            0 => (1f, x, 0f),
            1 => (x, 1f, 0f),
            2 => (0f, 1f, x),
            3 => (0f, x, 1f),
            4 => (x, 0f, 1f),
            _ => (1f, 0f, x),
        };

        // Pastel: mixed with white so it is never harsh.
        return Color.Lerp(new Color(r, g, b), Color.White, 0.25f);
    }

    /// <summary>Converts the Core body to screen points.</summary>
    /// <param name="segments">Segments in arena pixels.</param>
    /// <param name="offset">Screen shake.</param>
    /// <param name="buffer">Reused list that receives the points.</param>
    public static List<Vector2> ToScreen(IReadOnlyList<NVector2> segments, Vector2 offset, List<Vector2> buffer)
    {
        buffer.Clear();
        foreach (var segment in segments)
        {
            buffer.Add(ArenaLayout.ToScreen(segment) + offset);
        }

        return buffer;
    }

    private static void DrawPattern(Renderer renderer, SnakeLook look, IReadOnlyList<Vector2> segments, int i, float radius, Color color, float opacity)
    {
        var dark = Shade(color, 0.55f) * opacity;
        var point = segments[i];
        var along = i > 0 ? segments[i - 1] - point : Vector2.UnitX;
        var angle = MathF.Atan2(along.Y, along.X);
        switch (look.Pattern)
        {
            case Pattern.Stripes when i % 3 == 0:
                renderer.FillRotatedRect(point, new Vector2(radius * 0.6f, radius * 1.9f), angle, dark);
                break;
            case Pattern.Spots when i % 2 == 0:
                renderer.FillCircle(point + Perpendicular(angle) * radius * (i % 4 == 0 ? 0.35f : -0.35f), radius * 0.35f, dark);
                break;
            case Pattern.Diamonds when i % 2 == 1:
                renderer.FillRotatedRect(point, new Vector2(radius * 0.8f, radius * 0.8f), angle + MathF.PI / 4f, dark);
                break;
            case Pattern.Rings:
                var band = (i / 2) % 3;
                if (band == 1)
                {
                    renderer.FillCircle(point, radius * 0.8f, new Color(30, 30, 30) * opacity);
                }
                else if (band == 2)
                {
                    renderer.FillCircle(point, radius * 0.8f, new Color(250, 220, 80) * opacity);
                }

                break;
            case Pattern.Zigzag:
                var side = i % 2 == 0 ? 0.45f : -0.45f;
                renderer.FillCircle(point + Perpendicular(angle) * radius * side, radius * 0.3f, dark);
                break;
        }
    }

    private static void DrawHead(Renderer renderer, Vector2 head, float heading, SnakeLook look, float time, float opacity, float scale)
    {
        var forward = new Vector2(MathF.Cos(heading), MathF.Sin(heading));
        var side = Perpendicular(heading);
        var color = SkinColor(look.Skin, 0, time);
        var radius = HeadDrawRadius * scale;

        // Tongue: flicks out for a moment every couple of seconds.
        if (time % 2.2f < 0.25f)
        {
            var tip = head + forward * radius * 1.8f;
            var tongue = new Color(220, 50, 70) * opacity;
            renderer.DrawLine(head + forward * radius * 0.8f, tip, 2.5f * scale, tongue);
            renderer.DrawLine(tip, tip + (forward + side) * 4f * scale, 2f * scale, tongue);
            renderer.DrawLine(tip, tip + (forward - side) * 4f * scale, 2f * scale, tongue);
        }

        renderer.FillCircle(head, radius + 1.5f * scale, Shade(color, 0.6f) * opacity);
        renderer.FillCircle(head, radius, color * opacity);
        if (look.Skin == Skin.Gold)
        {
            // A glint that slides over the gold.
            renderer.FillCircle(head - side * radius * 0.4f + forward * MathF.Sin(time * 3f) * radius * 0.3f, radius * 0.25f, Color.White * 0.7f * opacity);
        }

        DrawEyes(renderer, head, forward, side, look, time, opacity, radius);
        DrawHat(renderer, head, forward, side, heading, look.Hat, opacity, radius);
    }

    private static void DrawEyes(Renderer renderer, Vector2 head, Vector2 forward, Vector2 side, SnakeLook look, float time, float opacity, float radius)
    {
        var left = head + forward * radius * 0.35f + side * radius * 0.45f;
        var right = head + forward * radius * 0.35f - side * radius * 0.45f;
        var white = Color.White * opacity;
        var pupil = (look.Skin == Skin.Albino ? new Color(220, 60, 110) : new Color(20, 20, 24)) * opacity;

        switch (look.Eyes)
        {
            case Eyes.Sleepy:
                foreach (var eye in new[] { left, right })
                {
                    renderer.FillCircle(eye, radius * 0.28f, white);
                    renderer.FillCircle(eye + forward * radius * 0.08f, radius * 0.14f, pupil);
                    renderer.FillRotatedRect(eye - forward * radius * 0.08f, new Vector2(radius * 0.3f, radius * 0.6f), MathF.Atan2(forward.Y, forward.X), SkinColor(look.Skin, 0, time) * opacity);
                }

                break;
            case Eyes.Sunglasses:
                renderer.DrawLine(left, right, radius * 0.18f, new Color(20, 20, 24) * opacity);
                renderer.FillCircle(left, radius * 0.32f, new Color(20, 20, 24) * opacity);
                renderer.FillCircle(right, radius * 0.32f, new Color(20, 20, 24) * opacity);
                renderer.FillCircle(left - side * radius * 0.1f, radius * 0.08f, Color.White * 0.6f * opacity);
                break;
            case Eyes.Googly:
                foreach (var eye in new[] { left, right })
                {
                    var wobble = new Vector2(MathF.Cos(time * 9f + eye.X), MathF.Sin(time * 7f + eye.Y)) * radius * 0.12f;
                    renderer.FillCircle(eye, radius * 0.38f, white);
                    renderer.FillCircle(eye + wobble, radius * 0.18f, pupil);
                }

                break;
            case Eyes.Hearts:
                foreach (var eye in new[] { left, right })
                {
                    var heart = new Color(235, 60, 100) * opacity;
                    renderer.FillCircle(eye - side * radius * 0.1f, radius * 0.18f, heart);
                    renderer.FillCircle(eye + side * radius * 0.1f, radius * 0.18f, heart);
                    renderer.FillRotatedRect(eye + forward * radius * 0.12f, new Vector2(radius * 0.3f, radius * 0.3f), MathF.Atan2(forward.Y, forward.X) + MathF.PI / 4f, heart);
                }

                break;
            default:
                foreach (var eye in new[] { left, right })
                {
                    renderer.FillCircle(eye, radius * 0.28f, white);
                    renderer.FillCircle(eye + forward * radius * 0.08f, radius * 0.15f, pupil);
                    if (look.Eyes == Eyes.Lashes)
                    {
                        var outward = eye == left ? side : -side;
                        for (var k = -1; k <= 1; k++)
                        {
                            renderer.DrawLine(eye + outward * radius * 0.25f, eye + outward * radius * 0.45f + forward * k * radius * 0.15f, 1.5f, pupil);
                        }
                    }
                }

                break;
        }
    }

    private static void DrawHat(Renderer renderer, Vector2 head, Vector2 forward, Vector2 side, float heading, Hat hat, float opacity, float radius)
    {
        // Seen from above, a hat sits a little behind the eyes.
        var top = head - forward * radius * 0.25f;
        switch (hat)
        {
            case Hat.Cap:
                renderer.FillRotatedRect(top + forward * radius * 0.55f, new Vector2(radius * 0.7f, radius * 1.3f), heading, new Color(200, 40, 40) * opacity);
                renderer.FillCircle(top, radius * 0.7f, new Color(220, 50, 50) * opacity);
                break;
            case Hat.Beanie:
                renderer.FillCircle(top, radius * 0.75f, new Color(60, 110, 200) * opacity);
                renderer.FillCircle(top, radius * 0.28f, Color.White * opacity);
                break;
            case Hat.PartyHat:
                renderer.FillCircle(top, radius * 0.6f, new Color(250, 120, 180) * opacity);
                renderer.FillCircle(top, radius * 0.38f, new Color(250, 220, 80) * opacity);
                renderer.FillCircle(top, radius * 0.16f, new Color(90, 200, 240) * opacity);
                break;
            case Hat.TopHat:
                renderer.FillCircle(top, radius * 0.85f, new Color(30, 30, 34) * opacity);
                renderer.FillCircle(top, radius * 0.55f, new Color(50, 50, 56) * opacity);
                renderer.DrawRing(top, radius * 0.55f, 2f, new Color(180, 40, 40) * opacity);
                break;
            case Hat.Bow:
                var bow = new Color(240, 80, 150) * opacity;
                renderer.FillCircle(top + side * radius * 0.45f, radius * 0.35f, bow);
                renderer.FillCircle(top - side * radius * 0.45f, radius * 0.35f, bow);
                renderer.FillCircle(top, radius * 0.2f, Shade(bow, 0.7f));
                break;
            case Hat.Crown:
                var gold = new Color(245, 200, 60) * opacity;
                renderer.FillCircle(top, radius * 0.6f, gold);
                for (var k = 0; k < 5; k++)
                {
                    var angle = heading + k * MathF.Tau / 5f;
                    renderer.FillCircle(top + new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * radius * 0.55f, radius * 0.18f, gold);
                }

                renderer.FillCircle(top, radius * 0.18f, new Color(220, 40, 60) * opacity);
                break;
        }
    }

    /// <summary>Unit vector 90 degrees from an angle (to the snake's left on screen).</summary>
    private static Vector2 Perpendicular(float angle) => new(-MathF.Sin(angle), MathF.Cos(angle));
}
