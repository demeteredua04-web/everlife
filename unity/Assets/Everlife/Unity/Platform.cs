using System;
using System.Collections.Generic;
using System.IO;
using Everlife.Game;
using UnityEngine;

namespace Everlife.Unity
{
    /// <summary>Saved games as files in the player's own folder on this device. A save is first written beside the old one and only then takes its place, so a flat battery cannot destroy it.</summary>
    public sealed class FileStore : ISaveStore
    {
        readonly string dir; public FileStore(string dir) { this.dir = dir; Directory.CreateDirectory(dir); }
        string Of(string slot) { foreach (var c in Path.GetInvalidFileNameChars()) slot = slot.Replace(c, '_'); return Path.Combine(dir, slot + ".json"); }
        public IEnumerable<string> Slots() { foreach (var f in Directory.GetFiles(dir, "*.json")) yield return Path.GetFileNameWithoutExtension(f); }
        public string Read(string slot) { var f = Of(slot); return File.Exists(f) ? File.ReadAllText(f) : null; }
        public void Write(string slot, string json) { string f = Of(slot), n = f + ".new"; File.WriteAllText(n, json); if (File.Exists(f)) File.Replace(n, f, null); else File.Move(n, f); }
        public void Delete(string slot) => File.Delete(Of(slot));
    }

    /// <summary>The game's short sounds, made here from sine tones exactly as the browser game makes them.</summary>
    public sealed class Audio
    {
        const int Hz = 44100; readonly AudioSource source; readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>(); public bool on = true;
        public Audio(GameObject host) { source = host.AddComponent<AudioSource>(); source.playOnAwake = false; source.spatialBlend = 0; }
        public void Play(string kind) { if (!on) return; if (!clips.TryGetValue(kind, out var c)) clips[kind] = c = Make(kind); source.PlayOneShot(c); }
        static AudioClip Make(string kind) { var d = Samples(kind); var c = AudioClip.Create(kind, d.Length, 1, Hz, false); c.SetData(d, 0); return c; }
        /// <summary>Each tone swells from near silence within 12 ms and fades out until its end.</summary>
        public static float[] Samples(string kind)
        {
            const double Low = 0.0001; var tones = Sounds.Of(kind); double top = Sounds.Gain(kind), len = 0; foreach (var t in tones) len = Math.Max(len, t.at + t.len + 0.02); var d = new float[(int)(len * Hz)];
            foreach (var t in tones) for (int i = 0, a = (int)(t.at * Hz); i < (t.len + 0.02) * Hz && a + i < d.Length; i++)
                { double s = (double)i / Hz, g = s < 0.012 ? Low * Math.Pow(top / Low, s / 0.012) : s < t.len ? top * Math.Pow(Low / top, (s - 0.012) / (t.len - 0.012)) : Low; d[a + i] += (float)(Math.Sin(2 * Math.PI * t.hz * s) * g); }
            return d;
        }
    }

    /// <summary>Files that ship with the game, below a Resources folder.</summary>
    public static class Files
    {
        public static byte[] Bytes(string path) { var a = Resources.Load<TextAsset>(path); if (a == null) throw new FileNotFoundException("Hiányzó fájl: " + path); var b = a.bytes; Resources.UnloadAsset(a); return b; }
        public static string Text(string path) { var a = Resources.Load<TextAsset>(path); if (a == null) throw new FileNotFoundException("Hiányzó fájl: " + path); var s = a.text; Resources.UnloadAsset(a); return s; }
        static readonly Dictionary<string, Texture2D> pictures = new Dictionary<string, Texture2D>();
        /// <summary>A picture by its name in Textures, without ending. Null when it is missing.</summary>
        public static Texture2D Picture(string name) { if (!pictures.TryGetValue(name, out var t)) { t = Resources.Load<Texture2D>("Textures/" + name); if (t == null) Debug.LogWarning("Hiányzó kép: " + name); pictures[name] = t; } return t; }
    }
}
