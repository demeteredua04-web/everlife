using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using Everlife.Core;
using Everlife.People;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Everlife.Unity
{
    /// <summary>
    /// Materials for skin, eyes, teeth, lashes, glasses, ready-made clothes and shoes, by the names listed at the top of People/Person.cs. Shaders: Skin, Eye, SkinPart, Tight.
    /// The skin belongs to one person and goes with them; people with the same painted picture share it. Everything else exists once and is shared by everybody.
    /// </summary>
    public sealed class SkinLook : ILook
    {
        /// <summary>A picture ready for the graphics card: all smaller versions included, bottom row first.</summary>
        sealed class Pixels { public byte[][] levels; public int w, h, bytes; public bool linear, split; }
        sealed class Painted { public int users; public readonly object gate = new object(); public Pixels pixels; public Texture2D texture; }
        sealed class Worn { public int users; public string key; public Material skin; public Vector4 stubble, scalp, more; }

        readonly IPictures files; readonly SkinMaps maps = new SkinMaps(); bool lite; readonly bool hairs; /* short beards and shaved heads as single hairs, natural skin colours */ Shader skin, eye, part, tight; readonly List<Material> own = new List<Material>();
        readonly Dictionary<string, Painted> painted = new Dictionary<string, Painted>(StringComparer.Ordinal); readonly Dictionary<Person, Worn> people = new Dictionary<Person, Worn>(); // both: lock (painted)
        readonly Dictionary<string, Material> made = new Dictionary<string, Material>(StringComparer.Ordinal); readonly Dictionary<string, Texture2D> pictures = new Dictionary<string, Texture2D>(StringComparer.Ordinal);
        readonly HashSet<string> split = new HashSet<string>(StringComparer.Ordinal); // pictures with an opacity
        readonly ConcurrentDictionary<string, Lazy<Pixels>> ready = new ConcurrentDictionary<string, Lazy<Pixels>>(StringComparer.Ordinal); readonly ConcurrentDictionary<string, bool> done = new ConcurrentDictionary<string, bool>(StringComparer.Ordinal);

        /// <param name="files">Where the pictures come from (Unity/Pictures.cs).</param>
        public SkinLook(IPictures files) { this.files = files; hairs = RealLook.On; if (hairs) Size = 2048; }
        /// <summary>Width of the painted skin. The browser game uses 1024, 2048 in the character editor; the realistic look starts with 2048 (22 MB for each person). Applies to bodies made from now on.</summary>
        public int Size = 1024;
        /// <summary>For phones: no bumps, no reflections, no wet layer on the eyes. May be switched at any time; the size of the skin (512) applies to new bodies.</summary>
        public bool Lite { get => lite; set { if (lite == value) return; lite = value; foreach (var m in own) Detail(m); lock (painted) foreach (var w in people.Values) if (w.skin != null) Detail(w.skin); } }
        void Detail(Material m) { if (lite) m.EnableKeyword("_LITE"); else m.DisableKeyword("_LITE"); }

        // ---- names ----
        /// <summary>festett|picture|kind|cut|order|plain. Beards and brows (haj, szor) belong to HairLook.</summary>
        static bool Tight(string name, out string[] f) { f = null; if (!name.StartsWith("festett|", StringComparison.Ordinal)) return false; f = name.Split('|'); return f.Length == 6 && f[2] != "haj" && f[2] != "szor"; }
        /// <summary>The picture a material needs: "kind:file[:colour]", or null.</summary>
        static string Wanted(string name)
        {
            if (name == "fog") return "c:fog"; if (name.StartsWith("szem|", StringComparison.Ordinal)) return "i:szem:" + name.Substring(5); if (name.StartsWith("szemuveg|", StringComparison.Ordinal)) return "c:" + name.Substring(9);
            return Tight(name, out var f) && f[1] != "-" ? "g:" + f[1] : null;
        }

        // ---- worker thread ----
        public void Prepare(Person p, Appearance a, string stage)
        {
            SkinFit.Brows(p); if (hairs) SkinFit.Beard(p); if (lite) SkinDetail.Eyes(p); else { maps.Begin(); SkinDetail.Add(p); } // data for the realistic look
            foreach (var x in p.parts)
            {
                if (x.material == "bor") { Paint(p, a, stage); continue; } string w = Wanted(x.material); if (w != null && !done.ContainsKey(w)) _ = Order(w).Value;
            }
        }
        /// <summary>Lazy: two people at once decode a picture only once.</summary>
        Lazy<Pixels> Order(string w) => ready.GetOrAdd(w, k => new Lazy<Pixels>(() => Load(k)));
        void Paint(Person p, Appearance a, string stage)
        {
            int size = lite ? Math.Min(512, Size) : Size; var bare = hairs && !lite ? SkinBeard.Shaved(a) : null; bool beard = bare != null && SkinBeard.Has(a, stage); Vector4 stubble = beard ? SkinBeard.Look(a.facialHair) : Vector4.zero, scalp = default, more = default; if (bare != null) SkinBeard.Scalp(a, out scalp, out more); string key = SkinPaint.Key(bare ?? a, stage, size) + (beard ? "|" + a.facialHair.style : ""); Painted e; lock (painted) { if (people.TryGetValue(p, out var w)) { w.users++; return; } people[p] = new Worn { users = 1, key = key, stubble = stubble, scalp = scalp, more = more }; if (!painted.TryGetValue(key, out e)) painted[key] = e = new Painted(); e.users++; }
            lock (e.gate) { if (e.pixels != null || e.texture != null) return; var t = SkinPaint.Take(bare ?? a, stage, size, files); try { var px = Upright(t.rgba, size, size); if (beard) SkinBeard.Mark(px, size, a.facialHair.style); e.pixels = Levels(px, size, size, 4, false); } finally { SkinPaint.Release(t.key); } }
        }
        Pixels Load(string w)
        {
            var f = w.Split(':'); var p = files.Get(f[1]); if (p == null) return null; bool split = Split(f[1], p); if (f[0] == "g") { var g = SkinPaint.Grey(p, split, out int gw, out int gh); var o = Levels(g, gw, gh, 2, true); o.split = split; return o; }
            var c = SkinPaint.Coloured(p, split); if (f[0] == "i") c = SkinPaint.Iris(c, f[2]); return Levels(Upright(c.rgba, c.w, c.h), c.w, c.h, 4, false);
        }
        /// <summary>Pictures with an opacity are twice as wide as high: colour on the left, opacity on the right.</summary>
        static bool Split(string name, Picture p) => p.w == 2 * p.h;
        /// <summary>Unity starts pictures at the bottom row.</summary>
        static byte[] Upright(byte[] px, int w, int h) { var o = new byte[px.Length]; int n = w * 4; for (int y = 0; y < h; y++) Buffer.BlockCopy(px, y * n, o, (h - 1 - y) * n, n); return o; }

        static readonly float[] Light = MakeLight(); static float[] MakeLight() { var t = new float[256]; for (int i = 0; i < 256; i++) { double v = i / 255.0; t[i] = (float)(v <= 0.04045 ? v / 12.92 : Math.Pow((v + 0.055) / 1.055, 2.4)); } return t; }
        static readonly byte[] Dark = MakeDark(); static byte[] MakeDark() { var t = new byte[4097]; for (int i = 0; i <= 4096; i++) { double v = i / 4096.0; t[i] = (byte)Math.Round(255 * (v <= 0.0031308 ? v * 12.92 : 1.055 * Math.Pow(v, 1 / 2.4) - 0.055)); } return t; }
        /// <summary>The picture and all its smaller versions, averaged as light and not as numbers. Made here, because on the main thread it would cost several frames.</summary>
        static Pixels Levels(byte[] px, int w, int h, int bytes, bool linear)
        {
            var all = new List<byte[]> { px }; int W = w, H = h; while (W > 1 || H > 1)
            {
                int nw = Math.Max(1, W / 2), nh = Math.Max(1, H / 2); var s = all[all.Count - 1]; var o = new byte[nw * nh * bytes];
                for (int y = 0, q = 0; y < nh; y++) for (int x = 0; x < nw; x++) { int a = (Math.Min(2 * y, H - 1) * W + Math.Min(2 * x, W - 1)) * bytes, b = (Math.Min(2 * y, H - 1) * W + Math.Min(2 * x + 1, W - 1)) * bytes, c = (Math.Min(2 * y + 1, H - 1) * W + Math.Min(2 * x, W - 1)) * bytes, d = (Math.Min(2 * y + 1, H - 1) * W + Math.Min(2 * x + 1, W - 1)) * bytes; for (int k = 0; k < bytes; k++, q++) o[q] = linear || k == 3 ? (byte)((s[a + k] + s[b + k] + s[c + k] + s[d + k] + 2) >> 2) : Dark[(int)((Light[s[a + k]] + Light[s[b + k]] + Light[s[c + k]] + Light[s[d + k]]) * 1024 + 0.5f)]; }
                all.Add(o); W = nw; H = nh;
            }
            return new Pixels { levels = all.ToArray(), w = w, h = h, bytes = bytes, linear = linear };
        }

        // ---- main thread ----
        static Texture2D Make(string name, Pixels p, int aniso)
        {
            var t = new Texture2D(p.w, p.h, p.bytes == 2 ? TextureFormat.RG16 : TextureFormat.RGBA32, true, p.linear) { name = name, wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = aniso }; for (int i = 0; i < p.levels.Length; i++) t.SetPixelData(p.levels[i], i); t.Apply(false, true); return t;
        }
        /// <summary>Never waits: takes what a worker has finished, otherwise (only if Prepare was left out) loads it here. Null if the file is missing.</summary>
        Texture2D Picture(string w)
        {
            if (w == null) return null; if (pictures.TryGetValue(w, out var t)) return t; var p = ready.TryGetValue(w, out var l) && l.IsValueCreated ? l.Value : Load(w); done[w] = true; ready.TryRemove(w, out _); if (p != null && p.split) this.split.Add(w); return pictures[w] = p == null ? null : Make(w, p, lite ? 2 : 4);
        }
        Material New(ref Shader s, string file, string name) { if (s == null) { s = Resources.Load<Shader>("Shaders/" + file); if (file == "Skin") s.maximumLOD = lite ? 300 : 600; } var m = new Material(s) { name = name }; Detail(m); return m; }
        Material Shared(ref Shader s, string file, string name) { var m = New(ref s, file, name); own.Add(m); return made[name] = m; }

        public Material Of(Person p, PersonPart x)
        {
            maps.Serve(); if (QualitySettings.skinWeights != SkinWeights.FourBones) QualitySettings.skinWeights = SkinWeights.FourBones; /* the quality levels allow 2 bones, phones 1: body and clothes would bend differently and skin would show through */ if (skin != null) skin.maximumLOD = lite ? 300 : 600; /* round heads */ string n = x.material; if (n == null) return null; if (n == "bor") return Skin(p); if (made.TryGetValue(n, out var m)) return m;
            if (n == "fog") { m = Shared(ref part, "SkinPart", n); m.SetTexture("_BaseMap", Picture(Wanted(n))); m.SetFloat("_Mouth", 1); return m; }
            if (n.StartsWith("szem|", StringComparison.Ordinal)) { m = Shared(ref eye, "Eye", n); m.SetTexture("_BaseMap", Picture(Wanted(n))); return m; }
            if (n.StartsWith("pilla|", StringComparison.Ordinal)) { m = Shared(ref part, "SkinPart", n); m.SetColor("_BaseColor", Convert.Hex(n.Substring(6))); m.SetFloat("_Smoothness", 0.3f); m.SetFloat("_Cull", (float)CullMode.Off); return m; }
            if (n.StartsWith("szemuveg|", StringComparison.Ordinal))
            {
                m = Shared(ref part, "SkinPart", n); m.SetTexture("_BaseMap", Picture(Wanted(n))); m.SetFloat("_Smoothness", 0.75f); m.SetFloat("_Metallic", 0.2f); m.SetFloat("_Cutoff", 0.04f); m.SetFloat("_Cull", (float)CullMode.Off);
                m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha); m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha); m.SetOverrideTag("RenderType", "Transparent"); m.renderQueue = (int)RenderQueue.Transparent; return m;
            }
            if (!Tight(n, out var f)) return null; m = Shared(ref tight, "Tight", n); var t = Picture(Wanted(n)); bool cut = f[3] == "1", holes = t != null && split.Contains(Wanted(n)), plain = f[5] == "1";
            if (t != null) m.SetTexture("_BaseMap", t); m.SetFloat("_Picture", t != null ? 1 : 0); m.SetFloat("_Plain", plain ? 1 : 0); m.SetFloat("_BumpScale", t != null && !plain ? 0.9f : 0); m.SetFloat("_Smoothness", f[2] == "selyem" ? 0.5f : f[2] == "cipo" ? 0.55f : 0.12f); m.SetFloat("_Kind", f[2] == "selyem" ? 1 : f[2] == "cipo" ? 2 : 0); m.SetFloat("_DepthUnits", -60 * int.Parse(f[4], CultureInfo.InvariantCulture));
            if (cut) m.EnableKeyword("_CUT"); if (holes) m.EnableKeyword("_HOLES"); if (cut || holes) { m.SetFloat("_AlphaToMask", 1); m.SetOverrideTag("RenderType", "TransparentCutout"); m.renderQueue = (int)RenderQueue.AlphaTest; } return m;
        }

        Material Skin(Person p)
        {
            Worn w; Painted e; lock (painted) { if (!people.TryGetValue(p, out w)) return null; e = painted[w.key]; } if (w.skin != null) return w.skin;
            if (e.texture == null && e.pixels != null) { e.texture = Make("skin", e.pixels, 8); e.pixels = null; } w.skin = New(ref skin, "Skin", "bor"); var c = hairs ? SkinBeard.Natural(p.skinColor) : p.skinColor; if (e.texture != null) w.skin.SetTexture("_BaseMap", e.texture); w.skin.SetVector("_Tone", new Vector4((float)c[0], (float)c[1], (float)c[2], 1)); w.skin.SetVector("_Stubble", w.stubble); w.skin.SetVector("_Scalp", w.scalp); w.skin.SetVector("_ScalpMore", w.more); return w.skin;
        }
        public void Release(Person p)
        {
            if (p == null) return; Material m; Texture2D t = null; lock (painted) { if (!people.TryGetValue(p, out var w) || --w.users > 0) return; people.Remove(p); m = w.skin; if (painted.TryGetValue(w.key, out var e) && --e.users <= 0) { painted.Remove(w.key); t = e.texture; } } if (m != null) Object.Destroy(m); if (t != null) Object.Destroy(t);
        }
    }
}
