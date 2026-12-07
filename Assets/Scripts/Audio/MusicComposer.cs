using UnityEngine;
using static BlockBuddies.Audio.Synth;

namespace BlockBuddies.Audio
{
    /// <summary>
    /// An original, cheerful 16-bar loop written for this game, rendered with the synth.
    /// Melody notes are "Note:eighths"; each bar is 8 eighth notes long.
    /// </summary>
    public static class MusicComposer
    {
        const float Bpm = 128f;

        static readonly string[] Melody =
        {
            // A section
            "E5:1 G5:1 C6:2 G5:1 E5:1 G5:2",
            "D5:1 G5:1 B5:2 A5:1 G5:1 D5:2",
            "C5:1 E5:1 A5:2 G5:1 E5:1 C5:2",
            "F5:2 A5:1 G5:1 F5:2 E5:2",
            "E5:1 G5:1 C6:2 D6:1 C6:1 G5:2",
            "B5:1 A5:1 G5:2 D5:2 G5:2",
            "A5:1 G5:1 F5:1 A5:1 C6:2 A5:2",
            "G5:2 F5:1 E5:1 D5:4",
            // B section
            "A5:2 C6:2 A5:1 G5:1 F5:2",
            "B5:2 D6:2 B5:1 A5:1 G5:2",
            "G5:1 B5:1 E6:2 D6:1 B5:1 G5:2",
            "A5:1 C6:1 E6:2 D6:1 C6:1 A5:2",
            "F5:1 A5:1 C6:1 A5:1 F5:1 A5:1 C6:2",
            "G5:1 B5:1 D6:1 B5:1 G5:1 B5:1 D6:2",
            "E6:2 D6:1 C6:1 G5:2 E5:2",
            "C5:2 R:1 G4:1 C5:4",
        };

        // Bass root per bar (octave 2) and whether the chord is minor (affects the bounce note).
        static readonly string[] BassRoots =
        {
            "C2", "G2", "A2", "F2", "C2", "G2", "F2", "G2",
            "F2", "G2", "E2", "A2", "F2", "G2", "C2", "C2",
        };

        public static AudioClip Build()
        {
            float eighth = 60f / Bpm / 2f;
            float bar = eighth * 8;
            int bars = Melody.Length;
            var buf = Buffer(bar * bars);

            for (int b = 0; b < bars; b++)
            {
                float barStart = b * bar;

                // Melody
                float t = barStart;
                foreach (var token in Melody[b].Split(' '))
                {
                    var parts = token.Split(':');
                    int len = int.Parse(parts[1]);
                    float dur = len * eighth;
                    if (parts[0] != "R")
                    {
                        Note(buf, t, dur * 0.92f, parts[0], Wave.Triangle, 0.22f, decay: 1.5f, release: 0.04f);
                        Note(buf, t, dur * 0.92f, parts[0], Wave.Pulse25, 0.06f, decay: 3f, release: 0.04f);
                    }
                    t += dur;
                }

                // Bouncy bass: root, octave, fifth, octave...
                int root = NoteToMidi(BassRoots[b]);
                int[] pattern = { 0, 12, 7, 12, 0, 12, 7, 12 };
                for (int i = 0; i < 8; i++)
                {
                    float f = MidiToFrequency(root + pattern[i]);
                    Tone(buf, barStart + i * eighth, eighth * 0.85f, f, f, Wave.Triangle, 0.32f, decay: 4f, release: 0.03f);
                }

                // Soft drums
                for (int i = 0; i < 8; i++)
                {
                    float bt = barStart + i * eighth;
                    if (i == 0 || i == 4)
                        Tone(buf, bt, 0.12f, 140, 50, Wave.Sine, 0.45f, decay: 25);
                    if (i == 2 || i == 6)
                        Tone(buf, bt, 0.09f, 1, 1, Wave.Noise, 0.1f, decay: 35);
                    if (i % 2 == 1)
                        Tone(buf, bt, 0.025f, 1, 1, Wave.Noise, 0.04f, decay: 120);
                }
            }

            return ToClip("music", buf, 0.8f);
        }
    }
}
