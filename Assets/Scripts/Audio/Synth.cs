using System;
using UnityEngine;

namespace BlockBuddies.Audio
{
    /// <summary>Tiny software synthesizer: renders tones into float buffers and makes AudioClips.</summary>
    public static class Synth
    {
        public const int SampleRate = 22050;

        public enum Wave { Sine, Square, Pulse25, Triangle, Noise }

        static readonly System.Random NoiseRandom = new System.Random(12345);

        public static float[] Buffer(float seconds) => new float[Mathf.CeilToInt(seconds * SampleRate)];

        static float Osc(Wave w, double phase)
        {
            double p = phase - Math.Floor(phase);
            switch (w)
            {
                case Wave.Sine: return (float)Math.Sin(p * 2 * Math.PI);
                case Wave.Square: return p < 0.5 ? 1f : -1f;
                case Wave.Pulse25: return p < 0.25 ? 1f : -1f;
                case Wave.Triangle: return (float)(p < 0.5 ? 4 * p - 1 : 3 - 4 * p);
                case Wave.Noise: return (float)(NoiseRandom.NextDouble() * 2 - 1);
            }
            return 0;
        }

        /// <summary>
        /// Adds a tone. Frequency glides exponentially from f0 to f1.
        /// decay = exponential fade speed (0 = flat), attack/release in seconds.
        /// </summary>
        public static void Tone(float[] buf, float start, float duration, float f0, float f1, Wave wave, float volume,
            float decay = 0f, float attack = 0.004f, float release = 0.03f)
        {
            int s0 = Mathf.RoundToInt(start * SampleRate);
            int n = Mathf.RoundToInt(duration * SampleRate);
            double phase = 0;
            float ratio = f1 / f0;
            for (int i = 0; i < n; i++)
            {
                int idx = s0 + i;
                if (idx >= buf.Length) break;
                if (idx < 0) continue;
                float t = i / (float)SampleRate;
                float u = t / duration;
                float f = f0 * Mathf.Pow(ratio, u);
                phase += f / SampleRate;
                float env = 1f;
                if (t < attack) env = t / attack;
                float tl = duration - t;
                if (tl < release) env *= Mathf.Max(0, tl / release);
                if (decay > 0) env *= Mathf.Exp(-t * decay);
                buf[idx] += Osc(wave, phase) * volume * env;
            }
        }

        public static void Note(float[] buf, float start, float duration, string note, Wave wave, float volume,
            float decay = 0f, float attack = 0.004f, float release = 0.03f)
        {
            float f = NoteFrequency(note);
            if (f <= 0) return;
            Tone(buf, start, duration, f, f, wave, volume, decay, attack, release);
        }

        public static float MidiToFrequency(int midi) => 440f * Mathf.Pow(2f, (midi - 69) / 12f);

        /// <summary>"C5", "F#4", "Bb3" → MIDI number. "R" (rest) → -1.</summary>
        public static int NoteToMidi(string note)
        {
            if (string.IsNullOrEmpty(note) || note[0] == 'R') return -1;
            int semi;
            switch (char.ToUpperInvariant(note[0]))
            {
                case 'C': semi = 0; break;
                case 'D': semi = 2; break;
                case 'E': semi = 4; break;
                case 'F': semi = 5; break;
                case 'G': semi = 7; break;
                case 'A': semi = 9; break;
                case 'B': semi = 11; break;
                default: return -1;
            }
            int i = 1;
            if (i < note.Length && note[i] == '#') { semi++; i++; }
            else if (i < note.Length && note[i] == 'b') { semi--; i++; }
            int octave = int.Parse(note.Substring(i));
            return (octave + 1) * 12 + semi;
        }

        public static float NoteFrequency(string note)
        {
            int m = NoteToMidi(note);
            return m < 0 ? 0 : MidiToFrequency(m);
        }

        public static AudioClip ToClip(string name, float[] buf, float peak = 0.9f)
        {
            float max = 0.0001f;
            foreach (var s in buf) max = Mathf.Max(max, Mathf.Abs(s));
            float gain = max > peak ? peak / max : 1f;
            for (int i = 0; i < buf.Length; i++) buf[i] *= gain;
            var clip = AudioClip.Create(name, buf.Length, 1, SampleRate, false);
            clip.SetData(buf, 0);
            return clip;
        }
    }
}
