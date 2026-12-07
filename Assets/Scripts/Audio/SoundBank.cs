using System.Collections.Generic;
using UnityEngine;
using static BlockBuddies.Audio.Synth;

namespace BlockBuddies.Audio
{
    public enum Sfx
    {
        Move, Rotate, Lock, HardDrop, Hold,
        Clear1, Clear2, Clear3, Clear4,
        LevelUp, GameOver, NewBest, HighScoreFanfare, Click, Pause
    }

    /// <summary>All sound effects, synthesized once at startup.</summary>
    public static class SoundBank
    {
        public static Dictionary<Sfx, AudioClip> Build()
        {
            var d = new Dictionary<Sfx, AudioClip>();

            var b = Buffer(0.05f);
            Tone(b, 0, 0.05f, 760, 700, Wave.Pulse25, 0.22f, decay: 50);
            d[Sfx.Move] = ToClip("move", b, 0.5f);

            b = Buffer(0.09f);
            Tone(b, 0, 0.09f, 520, 1040, Wave.Triangle, 0.6f, decay: 18);
            d[Sfx.Rotate] = ToClip("rotate", b, 0.55f);

            b = Buffer(0.14f);
            Tone(b, 0, 0.14f, 240, 110, Wave.Sine, 0.9f, decay: 22);
            Tone(b, 0, 0.03f, 1, 1, Wave.Noise, 0.15f, decay: 80);
            d[Sfx.Lock] = ToClip("lock", b, 0.6f);

            b = Buffer(0.22f);
            Tone(b, 0, 0.08f, 1, 1, Wave.Noise, 0.35f, decay: 35);
            Tone(b, 0, 0.22f, 200, 55, Wave.Sine, 1f, decay: 14);
            Tone(b, 0, 0.1f, 900, 300, Wave.Triangle, 0.25f, decay: 30);
            d[Sfx.HardDrop] = ToClip("harddrop", b, 0.8f);

            b = Buffer(0.16f);
            Note(b, 0, 0.07f, "E5", Wave.Triangle, 0.6f);
            Note(b, 0.07f, 0.09f, "B5", Wave.Triangle, 0.6f, decay: 10);
            d[Sfx.Hold] = ToClip("hold", b, 0.55f);

            string[] arp = { "C5", "E5", "G5", "C6", "E6", "G6" };
            for (int lines = 1; lines <= 3; lines++)
            {
                int notes = lines + 2;
                float step = 0.065f;
                b = Buffer(step * notes + 0.35f);
                for (int i = 0; i < notes; i++)
                {
                    bool last = i == notes - 1;
                    float len = last ? 0.35f : step + 0.02f;
                    Note(b, i * step, len, arp[i], Wave.Triangle, 0.5f, decay: last ? 6 : 0);
                    Note(b, i * step, len, arp[i], Wave.Pulse25, 0.12f, decay: last ? 8 : 0);
                }
                Sparkle(b, step * (notes - 1), 0.3f);
                d[lines == 1 ? Sfx.Clear1 : lines == 2 ? Sfx.Clear2 : Sfx.Clear3] = ToClip("clear" + lines, b, 0.7f);
            }

            // Four lines: quick run up, then a bright held chord.
            b = Buffer(1.2f);
            string[] run = { "C5", "E5", "G5", "C6", "E6" };
            for (int i = 0; i < run.Length; i++)
                Note(b, i * 0.055f, 0.07f, run[i], Wave.Pulse25, 0.25f);
            float t0 = run.Length * 0.055f;
            foreach (var n in new[] { "C5", "E5", "G5", "C6", "G6" })
            {
                Note(b, t0, 0.8f, n, Wave.Triangle, 0.35f, decay: 2.5f, release: 0.2f);
                Note(b, t0, 0.8f, n, Wave.Square, 0.05f, decay: 3f, release: 0.2f);
            }
            Sparkle(b, t0, 0.8f);
            d[Sfx.Clear4] = ToClip("clear4", b, 0.85f);

            b = Buffer(0.7f);
            string[] up = { "G4", "C5", "E5", "G5", "C6" };
            for (int i = 0; i < up.Length; i++)
            {
                bool last = i == up.Length - 1;
                Note(b, i * 0.07f, last ? 0.35f : 0.08f, up[i], Wave.Pulse25, 0.25f, decay: last ? 5 : 0);
                Note(b, i * 0.07f, last ? 0.35f : 0.08f, up[i], Wave.Triangle, 0.35f, decay: last ? 5 : 0);
            }
            d[Sfx.LevelUp] = ToClip("levelup", b, 0.75f);

            b = Buffer(1.5f);
            string[] down = { "G4", "E4", "C4" };
            for (int i = 0; i < down.Length; i++)
                Note(b, i * 0.22f, 0.22f, down[i], Wave.Triangle, 0.6f, release: 0.05f);
            Tone(b, 0.66f, 0.8f, NoteFrequency("C4"), NoteFrequency("G3"), Wave.Triangle, 0.6f, decay: 2, release: 0.3f);
            Tone(b, 0.66f, 0.8f, NoteFrequency("C4") * 1.01f, NoteFrequency("G3"), Wave.Pulse25, 0.1f, decay: 3, release: 0.3f);
            d[Sfx.GameOver] = ToClip("gameover", b, 0.7f);

            b = Buffer(0.8f);
            string[] best = { "G5", "C6", "E6", "G6" };
            for (int i = 0; i < best.Length; i++)
            {
                bool last = i == best.Length - 1;
                Note(b, i * 0.08f, last ? 0.4f : 0.09f, best[i], Wave.Triangle, 0.45f, decay: last ? 5 : 0);
                Note(b, i * 0.08f, last ? 0.4f : 0.09f, best[i], Wave.Pulse25, 0.12f, decay: last ? 6 : 0);
            }
            Sparkle(b, 0.24f, 0.5f);
            d[Sfx.NewBest] = ToClip("newbest", b, 0.75f);

            // Original little victory fanfare.
            b = Buffer(2.2f);
            (string n, float t, float len)[] fan =
            {
                ("C5", 0f, 0.13f), ("C5", 0.15f, 0.13f), ("C5", 0.3f, 0.13f), ("G5", 0.45f, 0.4f),
                ("E5", 0.9f, 0.13f), ("G5", 1.05f, 0.13f), ("C6", 1.2f, 0.9f),
            };
            foreach (var f in fan)
            {
                bool last = f.t > 1.1f;
                Note(b, f.t, f.len, f.n, Wave.Pulse25, 0.22f, decay: last ? 2 : 0, release: 0.05f);
                Note(b, f.t, f.len, f.n, Wave.Triangle, 0.35f, decay: last ? 2 : 0, release: 0.05f);
            }
            foreach (var n in new[] { "C4", "E4", "G4" })
                Note(b, 1.2f, 0.9f, n, Wave.Triangle, 0.25f, decay: 2, release: 0.2f);
            Sparkle(b, 1.2f, 0.9f);
            d[Sfx.HighScoreFanfare] = ToClip("fanfare", b, 0.85f);

            b = Buffer(0.05f);
            Tone(b, 0, 0.05f, 1100, 1500, Wave.Sine, 0.5f, decay: 40);
            d[Sfx.Click] = ToClip("click", b, 0.45f);

            b = Buffer(0.2f);
            Note(b, 0, 0.09f, "C6", Wave.Triangle, 0.5f);
            Note(b, 0.09f, 0.11f, "G5", Wave.Triangle, 0.5f, decay: 10);
            d[Sfx.Pause] = ToClip("pause", b, 0.5f);

            return d;
        }

        static void Sparkle(float[] b, float start, float length)
        {
            string[] sp = { "C7", "G7", "E7", "C8", "G7" };
            for (int i = 0; i < sp.Length; i++)
            {
                float t = start + i * length / sp.Length;
                Note(b, t, 0.08f, sp[i], Wave.Sine, 0.12f, decay: 25);
            }
        }
    }
}
