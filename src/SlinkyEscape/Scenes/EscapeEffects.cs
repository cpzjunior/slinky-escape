using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using SlinkyEscape.Core.Shop;
using SlinkyEscape.Rendering;

namespace SlinkyEscape.Scenes;

/// <summary>
/// Visual feedback that is not part of the rules: particles (crumbs, bubbles, sparkles),
/// floating texts ("+1", "-1") and screen shake. When the player turns motion effects off,
/// particles and shake are skipped but floating texts stay, because they carry information.
/// </summary>
public sealed class EscapeEffects
{
    private const int MaxParticles = 400;

    private readonly List<Particle> _particles = new();
    private readonly List<FloatingText> _texts = new();
    private readonly Random _random = new();
    private float _shake;

    /// <summary>True to show particles and shake.</summary>
    public bool MotionEnabled { get; set; } = true;

    /// <summary>Current shake offset to add to everything drawn in the arena.</summary>
    public Vector2 ShakeOffset { get; private set; }

    /// <summary>Starts a shake (the strongest request wins).</summary>
    /// <param name="strength">Pixels of shake.</param>
    public void Shake(float strength) => _shake = MathF.Max(_shake, strength);

    /// <summary>Throws a few particles in every direction.</summary>
    /// <param name="position">Screen position.</param>
    /// <param name="color">Particle color.</param>
    /// <param name="count">How many.</param>
    /// <param name="speed">Typical speed in pixels per second.</param>
    public void Burst(Vector2 position, Color color, int count, float speed = 120f)
    {
        if (!MotionEnabled)
        {
            return;
        }

        for (var i = 0; i < count && _particles.Count < MaxParticles; i++)
        {
            var angle = (float)(_random.NextDouble() * Math.Tau);
            var velocity = new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * speed * (0.4f + (float)_random.NextDouble());
            _particles.Add(new Particle(position, velocity, color, 0.5f + (float)_random.NextDouble() * 0.4f, 2.5f + (float)_random.NextDouble() * 2.5f, ParticleShape.Dot));
        }
    }

    /// <summary>Leaves one trail particle behind the tail, styled after the snake's trail cosmetic.</summary>
    /// <param name="position">Screen position (the tail).</param>
    /// <param name="trail">Which trail.</param>
    public void TrailPuff(Vector2 position, Trail trail)
    {
        if (!MotionEnabled || trail == Trail.None || _particles.Count >= MaxParticles)
        {
            return;
        }

        var jitter = new Vector2((float)_random.NextDouble() * 10f - 5f, (float)_random.NextDouble() * 10f - 5f);
        var (color, velocity, shape) = trail switch
        {
            Trail.Bubbles => (new Color(200, 235, 255), new Vector2(0f, -25f), ParticleShape.Ring),
            Trail.Sparkles => (SnakeArt.FromHue((float)_random.NextDouble()), Vector2.Zero, ParticleShape.Dot),
            Trail.Hearts => (new Color(240, 90, 130), new Vector2(0f, -15f), ParticleShape.Heart),
            _ => (new Color(170, 120, 70), Vector2.Zero, ParticleShape.Dot),
        };
        _particles.Add(new Particle(position + jitter, velocity, color, 0.9f, 3.5f, shape));
    }

    /// <summary>Shows a short text that rises and fades.</summary>
    /// <param name="position">Screen position.</param>
    /// <param name="text">Already translated text.</param>
    /// <param name="color">Text color.</param>
    public void Float(Vector2 position, string text, Color color) =>
        _texts.Add(new FloatingText(position, text, color, 1.1f));

    /// <summary>Moves and ages everything.</summary>
    /// <param name="deltaSeconds">Frame duration.</param>
    public void Update(float deltaSeconds)
    {
        for (var i = _particles.Count - 1; i >= 0; i--)
        {
            var p = _particles[i];
            p.Life -= deltaSeconds;
            if (p.Life <= 0f)
            {
                _particles.RemoveAt(i);
                continue;
            }

            p.Position += p.Velocity * deltaSeconds;
            p.Velocity *= MathF.Exp(-3f * deltaSeconds);
        }

        for (var i = _texts.Count - 1; i >= 0; i--)
        {
            _texts[i].Life -= deltaSeconds;
            _texts[i].Position += new Vector2(0f, -40f * deltaSeconds);
            if (_texts[i].Life <= 0f)
            {
                _texts.RemoveAt(i);
            }
        }

        // Exponential decay: the shake fades the same way at any frame rate.
        _shake *= MathF.Exp(-10f * deltaSeconds);
        if (!MotionEnabled || _shake < 0.3f)
        {
            ShakeOffset = Vector2.Zero;
            return;
        }

        ShakeOffset = new Vector2((float)_random.NextDouble() * 2f - 1f, (float)_random.NextDouble() * 2f - 1f) * _shake;
    }

    /// <summary>Draws the particles (under the characters).</summary>
    /// <param name="renderer">Where to draw.</param>
    public void DrawParticles(Renderer renderer)
    {
        foreach (var p in _particles)
        {
            var alpha = MathF.Min(1f, p.Life * 2f);
            switch (p.Shape)
            {
                case ParticleShape.Ring:
                    renderer.DrawRing(p.Position, p.Size, 1.5f, p.Color * alpha);
                    break;
                case ParticleShape.Heart:
                    renderer.FillCircle(p.Position + new Vector2(-1.6f, 0f), p.Size * 0.55f, p.Color * alpha);
                    renderer.FillCircle(p.Position + new Vector2(1.6f, 0f), p.Size * 0.55f, p.Color * alpha);
                    renderer.FillRotatedRect(p.Position + new Vector2(0f, 1.8f), new Vector2(p.Size, p.Size), MathF.PI / 4f, p.Color * alpha);
                    break;
                default:
                    renderer.FillCircle(p.Position, p.Size, p.Color * alpha);
                    break;
            }
        }
    }

    /// <summary>Draws the floating texts (over everything in the arena).</summary>
    /// <param name="renderer">Where to draw.</param>
    public void DrawTexts(Renderer renderer)
    {
        foreach (var text in _texts)
        {
            var alpha = MathF.Min(1f, text.Life * 2f);
            renderer.DrawTextCentered(renderer.UiFont, text.Text, text.Position + new Vector2(2f, 2f), Color.Black * 0.5f * alpha, 0.8f);
            renderer.DrawTextCentered(renderer.UiFont, text.Text, text.Position, text.Color * alpha, 0.8f);
        }
    }

    private enum ParticleShape
    {
        Dot,
        Ring,
        Heart,
    }

    private sealed class Particle
    {
        public Particle(Vector2 position, Vector2 velocity, Color color, float life, float size, ParticleShape shape)
        {
            Position = position;
            Velocity = velocity;
            Color = color;
            Life = life;
            Size = size;
            Shape = shape;
        }

        public Vector2 Position { get; set; }

        public Vector2 Velocity { get; set; }

        public Color Color { get; }

        public float Life { get; set; }

        public float Size { get; }

        public ParticleShape Shape { get; }
    }

    private sealed class FloatingText
    {
        public FloatingText(Vector2 position, string text, Color color, float life)
        {
            Position = position;
            Text = text;
            Color = color;
            Life = life;
        }

        public Vector2 Position { get; set; }

        public string Text { get; }

        public Color Color { get; }

        public float Life { get; set; }
    }
}
