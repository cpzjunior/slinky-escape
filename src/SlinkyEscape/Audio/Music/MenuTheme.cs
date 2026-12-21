using System.Collections.Generic;

namespace SlinkyEscape.Audio.Music;

/// <summary>
/// The menu music: an original 16-bar loop composed for this game, with a sneaky, tiptoeing
/// feel, like a snake sliding along the skirting board.
/// </summary>
/// <remarks>
/// Choices that keep it pleasant for hours:
/// <list type="bullet">
/// <item>Relaxed tempo (104 BPM) and an E minor progression: Em - C - Am - B7, with a brighter
/// C - D contrast in the third section.</item>
/// <item>Melody only on the E minor pentatonic scale (E G A B D): no clashing notes.</item>
/// <item>Nothing above G5 (784 Hz): no piercing highs.</item>
/// <item>A walking, staccato bass (root, fifth, octave, fifth) gives the "sneaking" step;
/// the contrast section drops the drum to give the ear a break.</item>
/// </list>
/// </remarks>
public static class MenuTheme
{
    /// <summary>Highest MIDI note any instrument may use (G5).</summary>
    public const int HighestNote = 79;

    /// <summary>Pitch classes of the E minor pentatonic scale (E=4, G=7, A=9, B=11, D=2).</summary>
    public static readonly int[] MelodyScale = { 2, 4, 7, 9, 11 };

    private const int BeatsPerBar = 4;

    // Chords as (bass root, arpeggio notes); MIDI numbers.
    private static readonly (int Bass, int[] Arp) Em = (40, new[] { 52, 55, 59, 64 });
    private static readonly (int Bass, int[] Arp) C = (36, new[] { 48, 52, 55, 60 });
    private static readonly (int Bass, int[] Arp) Am = (45, new[] { 57, 60, 64, 69 });
    private static readonly (int Bass, int[] Arp) B7 = (47, new[] { 59, 63, 66, 69 });
    private static readonly (int Bass, int[] Arp) D = (38, new[] { 50, 54, 57, 62 });

    /// <summary>Builds the song.</summary>
    public static Song Create()
    {
        var chords = new[]
        {
            Em, Em, C, B7, // A
            Em, Em, Am, B7, // A'
            C, D, Em, Em, // B: contrast, no kick drum
            Em, Em, Am, B7, // A''
        };

        // Melody per bar: (MIDI note or 0 for a rest, length in beats). Each bar sums to 4 beats.
        var melody = new (int Midi, float Beats)[][]
        {
            new[] { (64, 0.5f), (67, 0.5f), (69, 0.5f), (71, 1.5f), (0, 1f) },
            new[] { (69, 0.5f), (67, 0.5f), (64, 1f), (0, 0.5f), (62, 0.5f), (64, 1f) },
            new[] { (71, 0.5f), (74, 0.5f), (76, 1f), (74, 0.5f), (71, 1.5f) },
            new[] { (69, 1f), (71, 0.5f), (69, 0.5f), (67, 2f) },

            new[] { (64, 0.5f), (67, 0.5f), (69, 0.5f), (71, 1.5f), (0, 1f) },
            new[] { (74, 0.5f), (76, 0.5f), (79, 1f), (76, 1f), (74, 1f) },
            new[] { (76, 0.5f), (74, 0.5f), (71, 1f), (69, 1f), (67, 1f) },
            new[] { (64, 3f), (0, 1f) },

            new[] { (0, 1f), (71, 1f), (69, 1f), (71, 1f) },
            new[] { (74, 2f), (71, 2f) },
            new[] { (0, 1f), (67, 1f), (69, 1f), (71, 1f) },
            new[] { (64, 3f), (0, 1f) },

            new[] { (64, 0.5f), (67, 0.5f), (69, 0.5f), (71, 1.5f), (0, 1f) },
            new[] { (69, 0.5f), (71, 0.5f), (74, 1f), (76, 2f) },
            new[] { (79, 1f), (76, 1f), (74, 1f), (71, 1f) },
            new[] { (64, 2f), (59, 1f), (0, 1f) },
        };

        var notes = new List<Note>();
        for (var bar = 0; bar < chords.Length; bar++)
        {
            var start = bar * BeatsPerBar;
            var chord = chords[bar];
            var isContrastSection = bar is >= 8 and < 12;

            AddBass(notes, chord.Bass, start);
            AddArpeggio(notes, chord.Arp, start);
            if (!isContrastSection)
            {
                notes.Add(new Note(Instrument.Kick, 0, start, 0.5f));
                notes.Add(new Note(Instrument.Kick, 0, start + 2.5f, 0.5f));
            }

            var beat = (float)start;
            foreach (var (midi, length) in melody[bar])
            {
                if (midi > 0)
                {
                    notes.Add(new Note(Instrument.Lead, midi, beat, length));
                }

                beat += length;
            }
        }

        return new Song(104f, chords.Length * BeatsPerBar, notes);
    }

    /// <summary>A walking bass, short notes on every beat: root, fifth, octave, fifth.</summary>
    private static void AddBass(List<Note> notes, int root, int barStart)
    {
        notes.Add(new Note(Instrument.Bass, root, barStart, 0.45f));
        notes.Add(new Note(Instrument.Bass, root + 7, barStart + 1f, 0.45f));
        notes.Add(new Note(Instrument.Bass, root + 12, barStart + 2f, 0.45f));
        notes.Add(new Note(Instrument.Bass, root + 7, barStart + 3f, 0.45f));
    }

    /// <summary>Eight eighth notes skipping around the chord.</summary>
    private static void AddArpeggio(List<Note> notes, int[] chord, int barStart)
    {
        var pattern = new[] { 0, 2, 1, 3, 2, 1, 3, 2 };
        for (var i = 0; i < pattern.Length; i++)
        {
            notes.Add(new Note(Instrument.Arpeggio, chord[pattern[i]], barStart + i * 0.5f, 0.4f));
        }
    }
}
