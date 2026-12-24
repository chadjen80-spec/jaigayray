using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Mercurialz.EditorTools
{
    /// <summary>
    /// Synthesises every sound in the game, so no third-party audio is shipped.
    /// Music uses a pentatonic ranat-style mallet lead with ching cymbals over an arcade beat.
    /// All sounds use soft tones only: white noise came across as hiss, and saw, square or clipped waves as crackle.
    /// Only clear cues have a sound. Steps, dashes, bumps, shouts, voices and crowd murmur are silent on purpose: they sounded odd in play.
    /// </summary>
    static class AudioSynth
    {
        const int Rate = 22050;

        [MenuItem("Mercurialz/Rebuild Sounds")] static void Rebuild() { Generate(); AssetDatabase.SaveAssets(); }

        public static AudioLibrary Generate()
        {
            var lib = ScriptableObject.CreateInstance<AudioLibrary>();
            var sfx = new List<AudioLibrary.SfxEntry>();
            void Add(Sfx id, float vol, float[] d) => sfx.Add(new AudioLibrary.SfxEntry { id = id, volume = vol, clip = Write("SFX/" + id, d, false) });

            Add(Sfx.Click, 0.5f, Make(0.07f, t => Sin(900 + 500 * t / 0.07f, t) * Env(t, 0.07f)));
            Add(Sfx.Notify, 0.6f, Notes(new[] { 88, 93, 88, 93 }, 0.09f, 0.35f, Bell));
            Add(Sfx.Pickup, 0.7f, Notes(new[] { 72, 76, 79, 84 }, 0.055f, 0.3f, Mallet));
            Add(Sfx.Success, 0.8f, Notes(new[] { 72, 74, 76, 79, 84, 81, 84, 88 }, 0.1f, 0.7f, Mallet));
            Add(Sfx.Fail, 0.8f, Notes(new[] { 67, 66, 65, 60 }, 0.2f, 0.5f, (f, t) => Soft(f, t + 0.0003f * Mathf.Sin(t * 34)) * 0.6f * Mathf.Exp(-t * 3)));
            Add(Sfx.Coin, 0.6f, Notes(new[] { 83, 88 }, 0.07f, 0.4f, Bell));
            Add(Sfx.Intercept, 0.6f, Make(0.45f, t => Sin(150 * Mathf.Exp(-t * 7) + 60, t) * Mathf.Exp(-t * 7) * 1.2f + Sin(1300, t) * Mathf.Exp(-t * 18) * 0.4f));
            Add(Sfx.Alert, 0.8f, Notes(new[] { 79, 86 }, 0.07f, 0.35f, (f, t) => Soft(f, t) * 0.6f * Mathf.Exp(-t * 7)));
            Add(Sfx.Unlock, 0.7f, Notes(new[] { 76, 81, 88 }, 0.08f, 0.5f, Bell));
            lib.sfx = sfx.ToArray();

            lib.music = new[]
            {
                new AudioLibrary.MusicEntry { id = MusicTrack.Menu, clip = Write("Music/Menu", Song(112, 16, 11, 0.55f, false), true) },
                new AudioLibrary.MusicEntry { id = MusicTrack.Convention, clip = Write("Music/Convention", Song(126, 16, 23, 0.7f, false), true) },
                new AudioLibrary.MusicEntry { id = MusicTrack.Chase, clip = Write("Music/Chase", Song(164, 16, 37, 1f, true), true) }
            };
            return Paths.Save(lib, Paths.Data + "AudioLibrary.asset");
        }

        // ---- Oscillators ----
        static float Sin(float f, float t) => Mathf.Sin(2 * Mathf.PI * f * t);
        static float Soft(float f, float t) => (Sin(f, t) + 0.35f * Sin(f * 2, t) + 0.12f * Sin(f * 3, t)) * 0.7f;
        static float Env(float t, float d) => Mathf.Clamp01(1 - t / d);
        static float Freq(int midi) => 440f * Mathf.Pow(2, (midi - 69) / 12f);
        static float Mallet(float f, float t) => (Sin(f, t) + 0.45f * Sin(f * 3.9f, t) * Mathf.Exp(-t * 30) + 0.2f * Sin(f * 2, t)) * Mathf.Exp(-t * 9) * 0.6f;
        static float Bell(float f, float t) => (Sin(f, t) + 0.5f * Sin(f * 2.76f, t) * Mathf.Exp(-t * 8)) * Mathf.Exp(-t * 7) * 0.5f;

        static float[] Make(float dur, Func<float, float> f)
        {
            var d = new float[(int)(dur * Rate)];
            for (int i = 0; i < d.Length; i++) d[i] = f(i / (float)Rate);
            return d;
        }

        static float[] Notes(int[] midi, float step, float tail, Func<float, float, float> voice)
        {
            var d = new float[(int)((midi.Length * step + tail) * Rate)];
            for (int n = 0; n < midi.Length; n++) Mix(d, (int)(n * step * Rate), tail + step, Freq(midi[n]), voice, 1);
            return d;
        }

        static void Mix(float[] d, int start, float dur, float f, Func<float, float, float> voice, float gain)
        {
            int n = (int)(dur * Rate);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                d[(start + i) % d.Length] += voice(f, t) * gain * Mathf.Clamp01((dur - t) * 60);
            }
        }

        /// <summary>Loop with an AABA motif. All tails wrap around, so the loop point is seamless.</summary>
        static float[] Song(float bpm, int bars, int seed, float energy, bool chase)
        {
            var r = new System.Random(seed);
            float beat = 60f / bpm;
            int stepLen = (int)(beat / 4 * Rate);
            int steps = bars * 16;
            var d = new float[steps * stepLen];
            int[] scale = { 0, 2, 4, 7, 9 };
            int root = chase ? 57 : 60;
            int[] chords = chase ? new[] { 0, 0, -3, -5 } : new[] { 0, -3, 5, 7 };

            int[] Motif()
            {
                var m = new int[32];
                int p = 5 + r.Next(4);
                for (int i = 0; i < 32; i++)
                {
                    bool play = i % 4 == 0 || r.NextDouble() < 0.42 + energy * 0.25;
                    if (!play) { m[i] = -1; continue; }
                    p = Mathf.Clamp(p + r.Next(-2, 3), 2, 13);
                    m[i] = p;
                }
                return m;
            }
            int[] a = Motif(), b = Motif();

            for (int s = 0; s < steps; s++)
            {
                int at = s * stepLen, bar = s / 16, inBar = s % 16;
                int section = bar / 4 % 4;
                var motif = section == 2 ? b : a;
                int chord = chords[bar % 4];
                int note = motif[s % 32];
                if (note >= 0)
                {
                    int midi = root + 12 + scale[note % 5] + 12 * (note / 5) - 12;
                    Mix(d, at, 0.4f, Freq(midi), Mallet, 0.42f);
                    // Ranat players strike octaves.
                    Mix(d, at, 0.35f, Freq(midi + 12), Mallet, 0.2f);
                    if (chase || (s % 32) > 27) Mix(d, at + stepLen / 2, 0.2f, Freq(midi), Mallet, 0.2f);
                }
                if (inBar % (chase ? 2 : 4) == 0 || inBar == 10 || (energy > 0.6f && inBar == 6))
                    Mix(d, at, 0.22f, Freq(root - 24 + chord + (inBar == 10 ? 7 : 0)), (f, t) => Soft(f, t) * Mathf.Clamp01(t * 200) * Mathf.Exp(-t * 7), 0.55f);
                if (inBar % 8 == 0 || (energy > 0.6f && inBar % 4 == 0))
                    Mix(d, at, 0.25f, 0, (f, t) => Mathf.Sin(2 * Mathf.PI * (48 * t + 26 * (1 - Mathf.Exp(-t * 28)) / 6f)) * Mathf.Exp(-t * 13), 0.95f);
                if (inBar % 8 == 4) Mix(d, at, 0.16f, 0, (f, t) => Sin(150 + 90 * Mathf.Exp(-t * 30), t) * Mathf.Exp(-t * 20), 0.35f);
                // Ching (open) and chap (closed) alternate, the backbone of Thai ensemble timing.
                if (inBar % 8 == 2) Mix(d, at, 0.5f, 3150, (f, t) => (Sin(f, t) + Sin(f * 1.51f, t)) * Mathf.Exp(-t * 6), 0.055f);
                if (inBar % 8 == 6) Mix(d, at, 0.08f, 3150, (f, t) => Sin(f, t) * Mathf.Exp(-t * 55), 0.11f);
            }
            return d;
        }

        static AudioClip Write(string name, float[] d, bool music)
        {
            string path = Paths.Audio + name + ".wav";
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            if (!music) // Soft edges: a wave that starts or stops abruptly clicks.
                for (int i = 0; i < d.Length; i++) d[i] *= Mathf.Clamp01(i / (0.003f * Rate)) * Mathf.Clamp01((d.Length - 1 - i) / (0.01f * Rate));
            float peak = 0.001f;
            foreach (var x in d) peak = Mathf.Max(peak, Mathf.Abs(x));
            float g = 0.89f / peak;
            using (var w = new BinaryWriter(File.Create(path)))
            {
                int bytes = d.Length * 2;
                w.Write(new[] { 'R', 'I', 'F', 'F' }); w.Write(36 + bytes); w.Write(new[] { 'W', 'A', 'V', 'E', 'f', 'm', 't', ' ' });
                w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(Rate); w.Write(Rate * 2); w.Write((short)2); w.Write((short)16);
                w.Write(new[] { 'd', 'a', 't', 'a' }); w.Write(bytes);
                foreach (var x in d) w.Write((short)(Mathf.Clamp(x * g, -1, 1) * 32767));
            }
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var imp = (AudioImporter)AssetImporter.GetAtPath(path);
            var s = imp.defaultSampleSettings;
            s.loadType = music ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
            s.compressionFormat = AudioCompressionFormat.Vorbis;
            s.quality = music ? 0.55f : 0.7f;
            imp.defaultSampleSettings = s;
            imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        }
    }
}
