using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework.Audio;
using SlinkyEscape.Settings;

namespace SlinkyEscape.Audio;

/// <summary>Every sound effect of the game.</summary>
public enum SoundCue
{
    /// <summary>A food is eaten: a short rising "gulp".</summary>
    Eat,

    /// <summary>A special item is eaten.</summary>
    Special,

    /// <summary>The bell rings.</summary>
    Bell,

    /// <summary>The exit opens.</summary>
    ExitOpen,

    /// <summary>A bump in a forgiving stage.</summary>
    Bump,

    /// <summary>The tail is stepped on or run over.</summary>
    TailCut,

    /// <summary>A second of the countdown.</summary>
    Countdown,

    /// <summary>"GO".</summary>
    Go,

    /// <summary>The dog barks.</summary>
    Bark,

    /// <summary>The snake got out.</summary>
    Escaped,

    /// <summary>Caught or crashed.</summary>
    Lost,

    /// <summary>A star appears on the result screen.</summary>
    Star,

    /// <summary>Something bought in the shop.</summary>
    Purchase,

    /// <summary>Menu selection moved or value changed.</summary>
    MenuMove,

    /// <summary>Menu item activated.</summary>
    MenuConfirm,

    /// <summary>Going back, or a disabled item.</summary>
    MenuBack,
}

/// <summary>
/// Plays the synthesized sound effects. Master volume goes to MonoGame's global
/// <c>SoundEffect.MasterVolume</c> (shared with the music); the effects volume is applied per sound.
/// </summary>
public sealed class AudioService : IDisposable
{
    private readonly Dictionary<SoundCue, SoundEffect> _effects = new();
    private float _sfxVolume = 1f;

    /// <summary>Synthesizes every effect. On machines without audio, the service stays silent.</summary>
    public AudioService()
    {
        try
        {
            Add(SoundCue.Eat, ToneGenerator.Generate(330f, 660f, 0.07f, Waveform.Triangle, 0.45f));
            Add(SoundCue.Special, ToneGenerator.Generate(520f, 1040f, 0.16f, Waveform.Triangle, 0.4f));
            Add(SoundCue.Bell, ToneGenerator.Generate(1320f, 1300f, 0.45f, Waveform.Triangle, 0.3f));
            Add(SoundCue.ExitOpen, ToneGenerator.Generate(392f, 1175f, 0.5f, Waveform.Triangle, 0.4f));
            Add(SoundCue.Bump, ToneGenerator.Generate(180f, 90f, 0.18f, Waveform.Square, 0.22f));
            Add(SoundCue.TailCut, ToneGenerator.Generate(600f, 200f, 0.22f, Waveform.Square, 0.18f));
            Add(SoundCue.Countdown, ToneGenerator.Generate(440f, 440f, 0.12f, Waveform.Triangle, 0.4f));
            Add(SoundCue.Go, ToneGenerator.Generate(880f, 880f, 0.3f, Waveform.Triangle, 0.4f));
            Add(SoundCue.Bark, ToneGenerator.Generate(420f, 220f, 0.12f, Waveform.Square, 0.25f));
            Add(SoundCue.Escaped, ToneGenerator.Generate(523f, 1568f, 0.7f, Waveform.Triangle, 0.4f));
            Add(SoundCue.Lost, ToneGenerator.Generate(330f, 110f, 0.7f, Waveform.Triangle, 0.45f));
            Add(SoundCue.Star, ToneGenerator.Generate(988f, 1480f, 0.14f, Waveform.Triangle, 0.35f));
            Add(SoundCue.Purchase, ToneGenerator.Generate(660f, 1320f, 0.2f, Waveform.Triangle, 0.4f));
            Add(SoundCue.MenuMove, ToneGenerator.Generate(520f, 520f, 0.03f, Waveform.Triangle, 0.35f));
            Add(SoundCue.MenuConfirm, ToneGenerator.Generate(660f, 990f, 0.09f, Waveform.Triangle, 0.35f));
            Add(SoundCue.MenuBack, ToneGenerator.Generate(440f, 300f, 0.08f, Waveform.Triangle, 0.35f));
        }
        catch (Exception)
        {
            // No audio device (e.g. OpenAL missing): run silently instead of crashing.
            Dispose();
        }
    }

    /// <summary>Applies the volumes chosen in the options.</summary>
    /// <param name="settings">Current settings.</param>
    public void ApplySettings(GameSettings settings)
    {
        if (_effects.Count == 0)
        {
            return;
        }

        SoundEffect.MasterVolume = settings.MasterVolume / (float)GameSettings.MaxVolume;
        _sfxVolume = settings.SfxVolume / (float)GameSettings.MaxVolume;
    }

    /// <summary>Plays an effect.</summary>
    /// <param name="cue">Which effect.</param>
    /// <param name="pitch">-1 (one octave down) to 1 (one octave up).</param>
    /// <param name="pan">-1 (left speaker) to 1 (right speaker).</param>
    public void Play(SoundCue cue, float pitch = 0f, float pan = 0f)
    {
        if (_sfxVolume <= 0f || !_effects.TryGetValue(cue, out var effect))
        {
            return;
        }

        effect.Play(_sfxVolume, Math.Clamp(pitch, -1f, 1f), Math.Clamp(pan, -1f, 1f));
    }

    /// <summary>Releases the sound buffers.</summary>
    public void Dispose()
    {
        foreach (var effect in _effects.Values)
        {
            effect.Dispose();
        }

        _effects.Clear();
    }

    /// <summary>Wraps PCM bytes into a MonoGame sound.</summary>
    private void Add(SoundCue cue, byte[] pcm) =>
        _effects[cue] = new SoundEffect(pcm, ToneGenerator.SampleRate, AudioChannels.Mono);
}
