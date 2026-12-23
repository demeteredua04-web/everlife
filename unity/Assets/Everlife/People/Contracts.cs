using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using Everlife.Core;
using Everlife.Geometry;

namespace Everlife.People
{
    // Shared by all files about people. Change only by agreement: several files are written against it.

    /// <summary>A piece fitted to the body (garment, eyes, teeth, brows…): data prefix, scale references per axis, texture.</summary>
    public sealed class PieceRef { public string k; public List<double[]> sc; public string tex; }
    public sealed class PeopleMeta
    {
        public Map<List<object>> arr; public Map<Map<List<PieceRef>>> garments; public Map<PieceRef> hair, extra; public List<string> targets; public Map<int[]> joints; public int N;
    }

    /// <summary>Reads people.bin (body, morph targets, garments). Same content and names as src/render/people/data.ts.</summary>
    public static class PeopleData
    {
        struct Entry { public int o, n, st; public char t; }
        static byte[] raw; static int head; static readonly Dictionary<string, Entry> dir = new Dictionary<string, Entry>(StringComparer.Ordinal); static readonly Dictionary<string, Array> cache = new Dictionary<string, Array>(StringComparer.Ordinal);
        public static PeopleMeta Meta { get; private set; } public static bool Ready => raw != null;
        public static void Load(byte[] file)
        {
            int size = BitConverter.ToInt32(file, 0); var b = new byte[size];
            using (var z = new DeflateStream(new MemoryStream(file, 6, file.Length - 6), CompressionMode.Decompress)) { int p = 0, r; while (p < size && (r = z.Read(b, p, size - p)) > 0) p += r; if (p != size) throw new InvalidDataException("people.bin"); }
            int n = BitConverter.ToInt32(b, 0); Meta = Json.Read<PeopleMeta>(Encoding.UTF8.GetString(b, 4, n)); head = 4 + n; dir.Clear(); cache.Clear();
            foreach (var p in Meta.arr) { var e = p.Value; dir[p.Key] = new Entry { o = (int)(double)e[0], n = (int)(double)e[1], t = ((string)e[2])[0], st = (int)(double)e[3] }; } raw = b;
        }
        public static bool Has(string k) => dir.ContainsKey(k);
        static readonly object gate = new object();
        /// <summary>People may be built on several threads at once.</summary>
        static Array Get(string k) { lock (gate) return Read(k); }
        static Array Read(string k)
        {
            if (cache.TryGetValue(k, out var c)) return c; if (!dir.TryGetValue(k, out var e)) throw new KeyNotFoundException("hiányzó adat: " + k); int at = head + e.o; Array r;
            if (e.t == 'b') { var a = new byte[e.n]; Array.Copy(raw, at, a, 0, e.n); r = a; }
            else if (e.t == 'u') { var a = new ushort[e.n]; for (int i = 0; i < e.n; i++) a[i] = unchecked((ushort)((raw[at + i] | (raw[at + e.n + i] << 8)) + (i >= e.st ? a[i - e.st] : 0))); r = a; }
            else { var a = new short[e.n]; for (int i = 0; i < e.n; i++) a[i] = unchecked((short)((raw[at + i] | (raw[at + e.n + i] << 8)) + (i >= e.st ? a[i - e.st] : 0))); r = a; }
            return cache[k] = r;
        }
        public static short[] I16(string k) => (short[])Get(k); public static ushort[] U16(string k) => (ushort[])Get(k); public static byte[] U8(string k) => (byte[])Get(k);
    }

    /// <summary>A person's finished body form, in metres (shape.ts "Shape").</summary>
    public sealed class BodyShape { public float[] P; public Dictionary<string, double[]> J; public double height, ground, head, unit; }
    /// <summary>Refined tight-garment mesh (clothes.ts "Fine").</summary>
    public sealed class Fine { public ushort[] pa, pb; public int[] idx; public float[] cut, pos; public int n0, n; public float[] uv; public byte[] si, sw; public int[] near; }
    /// <summary>Height field in front of the chest (jewel.ts "Surf").</summary>
    public delegate double Surf(double x, double y);
    /// <summary>A finished mesh part of a person. Mesh.Material names the material; skin indices/weights are in Extra "si"/"sw" (4 each).</summary>
    public sealed class Part { public MeshData mesh; public string material; public int[] near; }

    public static class Skeleton
    {
        public static readonly string[] Bones = { "hips", "spine", "chest", "neck", "head", "clavL", "clavR", "armL", "foreL", "handL", "armR", "foreR", "handR", "thighL", "shinL", "footL", "thighR", "shinR", "footR" };
        public static int Index(string b) => Array.IndexOf(Bones, b);
    }
    /// <summary>Someone they are close to (motion.ts "Mate").</summary>
    public sealed class Mate { public double d, back, sh; public int side = 1; public V3? aim; public double? drop; }
    /// <summary>What a person looks like doing right now (character.ts "AnimState").</summary>
    public sealed class AnimState
    {
        public string stance = "stand", pose = "all"; public double surface; public bool asleep; public double mood = 50; public bool talking; public double walked; public string blanket; public bool crying, still, table, run;
        public string talk; public V3? touch; public bool pot; public string food; public double? look; public Mate mate;
    }
    public sealed class Girth { public double front, back, sh, my, mz; }
    /// <summary>Body measures the movements need (motion.ts "Body").</summary>
    public sealed class RigBody { public double ab, ank, legL, thigh, U, hipX; }
}
