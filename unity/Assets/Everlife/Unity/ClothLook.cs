using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using Everlife.Core;
using Everlife.People;
using UnityEngine;
using UnityEngine.Rendering;

namespace Everlife.Unity
{
    /// <summary>
    /// Materials for sewn clothes, headwear, trims and vestments, by the names from Fabrics, Trims and Vestments ("szovet|…", "trim|…", "papi|…"). Each exists once and is shared by everybody.
    /// The colours of cloth are in the meshes (vertex data), so there are few materials: one per fabric, pattern and layer. Shaders: Cloth (fabrics), Trim (everything of one colour, and the embroidered vestments).
    /// </summary>
    public sealed class ClothLook : ILook
    {
        readonly Dictionary<string, Material> made = new Dictionary<string, Material>(StringComparer.Ordinal); Shader cloth, trim; bool lite;
        // Embroidery, painted by workers. Lazy: two priests at once paint it only once. A picture leaves this list when the graphics card has it.
        readonly ConcurrentDictionary<string, Lazy<Pixels>> painted = new ConcurrentDictionary<string, Lazy<Pixels>>(StringComparer.Ordinal); readonly ConcurrentDictionary<string, bool> done = new ConcurrentDictionary<string, bool>(StringComparer.Ordinal);

        /// <summary>The realistic look has folds: three pictures of simulated cloth (Tools/folds.mjs), see ClothFolds.hlsl.</summary>
        public ClothLook() { if (!RealLook.Trial) return; Sewing.Folds = true; var raw = Resources.Load<TextAsset>("Cloth/folds").bytes; const int n = 512; var t = new Texture2DArray(n, n, 3, TextureFormat.RGBA32, true, true) { name = "folds", filterMode = FilterMode.Trilinear, anisoLevel = 4, wrapModeU = TextureWrapMode.Repeat, wrapModeV = TextureWrapMode.Clamp }; for (int i = 0; i < 3; i++) t.SetPixelData(raw, 0, i, i * n * n * 4); t.Apply(true, true); Shader.SetGlobalTexture("_ClothFolds", t); Shader.SetGlobalFloat("_FoldsReady", 1); }
        /// <summary>Strength and softness (0 thin, 3 thick) of the folds of a fabric.</summary>
        static Vector2 Folds(string fab)
        {
            switch (fab) { case "selyem": case "szaten": return new Vector2(1.1f, 0.4f); case "bordas": return new Vector2(0.8f, 1); case "kotott": case "gyapju": return new Vector2(0.75f, 2); case "csavart": return new Vector2(0.6f, 2.4f); case "farmer": return new Vector2(0.95f, 0.6f); case "bor": return new Vector2(0.9f, 0.5f); case "barany": return new Vector2(0.4f, 3); case "pufi": return new Vector2(0.25f, 3); case "szovet": return new Vector2(0.8f, 1.2f); default: return new Vector2(1, 0.2f); }
        }

        /// <summary>For phones: pattern, cut and seams stay; no relief, sheen or reflections. May be switched at any time; embroidery already on the graphics card keeps its size.</summary>
        public bool Lite { get => lite; set { if (lite == value) return; lite = value; foreach (var m in made.Values) Detail(m); } }
        void Detail(Material m) { if (lite) m.EnableKeyword("_LITE"); else m.DisableKeyword("_LITE"); }

        static bool Embroidered(string name) => name != null && (name.StartsWith("papi|szovet|", StringComparison.Ordinal) || name.StartsWith("papi|epi|", StringComparison.Ordinal));
        public void Prepare(Person p, Appearance a, string stage)
        {
            foreach (var x in p.parts) { string n = x.material; if (Embroidered(n) && !done.ContainsKey(n)) _ = painted.GetOrAdd(n, k => new Lazy<Pixels>(() => Paint(k))).Value; }
        }
        public Material Of(Person p, PersonPart part) => Of(part.material);
        /// <summary>Nothing to do: the materials belong to everybody.</summary>
        public void Release(Person p) { }

        /// <summary>Main thread. The material of that name, or null if the name belongs to something else.</summary>
        public Material Of(string name)
        {
            if (name == null) return null; if (made.TryGetValue(name, out var m)) return m;
            if (name.StartsWith("szovet|", StringComparison.Ordinal)) { var s = Fabrics.Parse(name); if (s != null) m = Fabric(s); }
            else if (name.StartsWith("trim|", StringComparison.Ordinal))
            {
                var f = name.Split('|'); if (f.Length == 4) m = Plain(f[1], f[2] == "fem" ? 0.28f : f[2] == "gomb" ? 0.42f : 0.85f, f[2] == "fem" ? 0.75f : 0, int.Parse(f[3], CultureInfo.InvariantCulture));
            }
            else if (name == "papi|arany") m = Plain("#d6ab4b", 0.42f, 0.45f, -1100); else if (name == "papi|klobuk") m = Plain("#1b1a1e", 0.92f, 0, 0);
            else if (Embroidered(name)) { var t = Embroidery(name); if (t != null) { m = Plain("#ffffff", 0.5f, 0.08f, name.StartsWith("papi|epi|", StringComparison.Ordinal) ? -950 : -1000); m.SetTexture("_BaseMap", t); } }
            if (m == null) return null; m.name = name; return made[name] = m;
        }

        Material New(ref Shader s, string file) { if (s == null) s = Resources.Load<Shader>("Shaders/" + file); if (file == "Cloth") s.maximumLOD = RealLook.Trial && !lite ? 600 : 300; var m = new Material(s) { doubleSidedGI = true }; Detail(m); return m; }
        Material Plain(string color, float rough, float metal, int units) { var m = New(ref trim, "Trim"); m.SetColor("_BaseColor", Convert.Hex(color)); m.SetFloat("_Smoothness", 1 - rough); m.SetFloat("_Metallic", metal); m.SetFloat("_DepthUnits", units); return m; }

        /// <summary>Relief of a fabric: a weave (0 none, 1 ribbed, 2 knitted, 3 cables, 4 denim) and up to two noises. The heights are those of Fabrics.Height.</summary>
        static void Relief(string fab, out int weave, out Vector4 fine, out Vector4 broad, out Vector4 mottle)
        {
            weave = 0; fine = broad = Vector4.zero; mottle = new Vector4(0, 1, 0, 0); var wool = new Vector4(420, 0.84f, 0.32f, 0);
            switch (fab)
            {
                case "pamut": fine = new Vector4(900, 900, 0.00005f, 0.0022f); break; case "selyem": fine = new Vector4(24, 24, 0.0011f, 0); break; case "szaten": fine = new Vector4(26, 9, 0.0016f, 0); break;
                case "bordas": weave = 1; break; case "kotott": weave = 2; fine = new Vector4(300, 300, 0.0003f, 0); mottle = wool; break; case "csavart": weave = 3; fine = new Vector4(300, 300, 0.0004f, 0); mottle = wool; break;
                case "farmer": weave = 4; fine = new Vector4(38, 38, 0.0009f, 0); break; case "bor": fine = new Vector4(420, 420, 0.00028f, 0.004f); broad = new Vector4(32, 0.0014f, 0, 0); break;
                case "gyapju": fine = new Vector4(340, 340, 0.0006f, 0.005f); broad = new Vector4(120, 0.0004f, 0, 0); mottle = wool; break; case "barany": fine = new Vector4(130, 130, 0.0042f, 0); broad = new Vector4(260, 0.002f, 0, 0); mottle = new Vector4(130, 0.72f, 0.5f, 0); break;
                case "pufi": fine = new Vector4(34, 60, 0.0032f, 0); break; case "szovet": fine = new Vector4(700, 700, 0.00012f, 0.003f); broad = new Vector4(14, 0.0014f, 0, 0); break; case "sport": fine = new Vector4(18, 18, 0.0011f, 0); break;
            }
        }
        Material Fabric(Fabrics.Spec s)
        {
            var m = New(ref cloth, "Cloth"); Relief(s.fab, out int weave, out var fine, out var broad, out var mottle); m.SetFloat("_Pattern", Fabrics.PatternNo(s.pat)); m.SetFloat("_Weave", weave); m.SetVector("_Noise1", fine); m.SetVector("_Noise2", broad); m.SetVector("_Mottle", mottle);
            var crease = Folds(s.fab); m.SetFloat("_Folds", crease.x); m.SetFloat("_FoldSoft", crease.y); m.SetFloat("_Smoothness", 1 - (float)s.Look.rough); m.SetFloat("_Sheen", (float)s.Look.sheen * 0.35f); m.SetFloat("_SeamColour", s.trim ? 1 : 0); m.SetFloat("_Ribbed", s.rib ? 1 : 0); m.SetFloat("_Lace", s.Lace ? 1 : 0); m.SetFloat("_DepthUnits", s.DepthUnits); if (!s.Sheer) return m;
            // stockings: see-through, only the side towards the viewer, no shadow of their own (the leg inside throws the same one)
            m.SetFloat("_Cover", (float)s.cover); m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha); m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha); m.SetFloat("_ZWrite", 0); m.SetFloat("_AlphaToMask", 0); m.SetFloat("_Cull", (float)CullMode.Back);
            m.SetOverrideTag("RenderType", "Transparent"); m.renderQueue = (int)RenderQueue.Transparent; m.SetShaderPassEnabled("ShadowCaster", false); return m;
        }

        // ---- embroidery ----
        /// <summary>Unity starts pictures at the bottom row.</summary>
        static Pixels Upright(Pixels p) { if (p == null) return null; var o = new Pixels(p.w, p.h); int n = p.w * 4; for (int y = 0; y < p.h; y++) Buffer.BlockCopy(p.rgba, y * n, o.rgba, (p.h - 1 - y) * n, n); return o; }
        static Pixels Half(Pixels p) { var o = new Pixels(p.w / 2, p.h / 2); for (int y = 0, i = 0; y < o.h; y++) for (int x = 0; x < o.w; x++) for (int k = 0; k < 4; k++, i++) { int a = (y * 2 * p.w + x * 2) * 4 + k, b = a + p.w * 4; o.rgba[i] = (byte)((p.rgba[a] + p.rgba[a + 4] + p.rgba[b] + p.rgba[b + 4] + 2) / 4); } return o; }
        /// <summary>Ready for the graphics card; for phones half as wide and high.</summary>
        Pixels Paint(string name) { var p = Upright(Vestments.Paint(name)); return lite && p != null ? Half(p) : p; }
        /// <summary>Never waits: takes what a worker has finished, otherwise (only if Prepare was left out) paints it here.</summary>
        Texture2D Embroidery(string name)
        {
            var p = painted.TryGetValue(name, out var l) && l.IsValueCreated ? l.Value : Paint(name); done[name] = true; painted.TryRemove(name, out _); if (p == null) return null;
            var t = new Texture2D(p.w, p.h, TextureFormat.RGBA32, true, false) { name = name, wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = lite ? 2 : 8 }; t.SetPixelData(p.rgba, 0); t.Apply(true, true); return t;
        }
    }
}
