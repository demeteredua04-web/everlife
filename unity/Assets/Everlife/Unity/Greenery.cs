using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Everlife.Core;
using Everlife.Geometry;
using Everlife.Nature;
using UnityEngine;
using UnityEngine.Rendering;

namespace Everlife.Unity
{
    /// <summary>
    /// Trees, bushes, flowers and pot plants of the realistic look, in place of the simple models: grown by Nature/Garden.cs on other processor cores while the game starts, several individuals of each kind.
    /// The player's colours, the place and the turn stay as they are. Models.Make asks here first.
    /// </summary>
    public static class Greenery
    {
        [StructLayout(LayoutKind.Sequential)] internal struct Dot { public Vector3 p; public uint n, t, c; public Vector2 uv; public ulong w; }
        static readonly VertexAttributeDescriptor[] Layout = { new VertexAttributeDescriptor(VertexAttribute.Position), new VertexAttributeDescriptor(VertexAttribute.Normal, VertexAttributeFormat.SNorm8, 4), new VertexAttributeDescriptor(VertexAttribute.Tangent, VertexAttributeFormat.SNorm8, 4), new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4), new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 2), new VertexAttributeDescriptor(VertexAttribute.TexCoord1, VertexAttributeFormat.Float16, 4) };
        /// <summary>One plant at one level of detail, ready for the graphics card.</summary>
        public sealed class Raw { internal Dot[] v; public int[] i; public int woods; public Bounds box; }
        public sealed class Kind { internal Task<Raw[][]> grown; public Mesh[][] shapes; public Bounds[] boxes; public bool wood; }
        static readonly Dictionary<string, Kind> kinds = new Dictionary<string, Kind>(); static readonly Dictionary<string, Material> looks = new Dictionary<string, Material>(); static readonly Dictionary<string, string> Models = new Dictionary<string, string>(); static Mesh ball; static int count;
        static readonly string[] Names = { "fa", "fenyo", "gyumolcsfa", "bokor", "rozsabokor", "viragagyas", "palma", "szobanoveny", "futonoveny", "agyas_0", "agyas_25", "agyas_50", "agyas_75", "agyas_100" };

        /// <summary>Starts growing everything; returns at once.</summary>
        public static void Prepare()
        {
            if (kinds.Count > 0) return; Sprites.Of("oak"); foreach (var n in Names) { string k = n; Models["furniture/" + k] = k; kinds[k] = new Kind { grown = Task.Run(() => { var l = new Raw[Garden.Variants(k)][]; Parallel.For(0, l.Length, v => { var m = Garden.Make(k, v); l[v] = new Raw[m.Length]; for (int i = 0; i < m.Length; i++) l[v][i] = Pack(m[i]); }); return l; }) }; }
        }
        static uint S(float x, float y, float z, float w) { uint B(float a) => (uint)(byte)(sbyte)Mathf.RoundToInt(Mathf.Clamp(a, -1, 1) * 127); return B(x) | B(y) << 8 | B(z) << 16 | B(w) << 24; }
        static uint U(float x, float y, float z, float w) { uint B(float a) => (uint)Mathf.RoundToInt(Mathf.Clamp01(a) * 255); return B(x) | B(y) << 8 | B(z) << 16 | B(w) << 24; }
        static Raw Pack(PlantMesh m)
        {
            int a = m.wood.VertexCount, n = a + m.leaves.VertexCount; var r = new Raw { v = new Dot[n], i = new int[(m.wood.TriangleCount + m.leaves.TriangleCount) * 3], woods = m.wood.TriangleCount * 3 }; var lo = Vector3.one * 1e9f; var hi = -lo; int x = 0; for (int part = 0; part < 2; part++)
            {
                var d = part == 0 ? m.wood : m.leaves; int o = part == 0 ? 0 : a; var t = d.Get("t"); var c = d.Get("c"); var w = d.Get("w"); for (int i = 0; i < d.VertexCount; i++) { int q = i * 3, e = i * 4; var p = new Vector3(-d.P[q], d.P[q + 1], d.P[q + 2]); lo = Vector3.Min(lo, p); hi = Vector3.Max(hi, p); r.v[o + i] = new Dot { p = p, n = S(-d.N[q], d.N[q + 1], d.N[q + 2], 0), t = S(-t[e], t[e + 1], t[e + 2], t[e + 3]), c = U(c[e], c[e + 1], c[e + 2], c[e + 3]), uv = new Vector2(d.UV[i * 2], d.UV[i * 2 + 1]), w = Mathf.FloatToHalf(w[e] % 40) | (ulong)Mathf.FloatToHalf(w[e + 1]) << 16 | (ulong)Mathf.FloatToHalf(w[e + 2]) << 32 | (ulong)Mathf.FloatToHalf(w[e + 3]) << 48 }; }
                for (int i = 0; i < d.I.Length; i += 3) { r.i[x++] = o + d.I[i]; r.i[x++] = o + d.I[i + 2]; r.i[x++] = o + d.I[i + 1]; }
            }
            r.box.SetMinMax(lo - Vector3.one * 0.08f, hi + Vector3.one * 0.08f); return r;
        }
        /// <summary>The shapes of a kind: [individual][level of detail]. Part 0 = wood (if any), then leaves.</summary>
        public static Kind Of(string kind)
        {
            Prepare(); var k = kinds[kind]; if (k.shapes != null) return k; var raw = k.grown.Result; k.grown = null; k.shapes = new Mesh[raw.Length][]; k.boxes = new Bounds[raw.Length]; for (int v = 0; v < raw.Length; v++)
            {
                k.shapes[v] = new Mesh[raw[v].Length]; k.boxes[v] = raw[v][0].box; for (int i = 0; i < raw[v].Length; i++)
                {
                    var r = raw[v][i]; var m = new Mesh { name = kind + " " + v + "/" + i }; const MeshUpdateFlags quiet = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices; bool small = r.v.Length < 65536; m.SetVertexBufferParams(r.v.Length, Layout); m.SetVertexBufferData(r.v, 0, 0, r.v.Length, 0, quiet); m.SetIndexBufferParams(r.i.Length, small ? IndexFormat.UInt16 : IndexFormat.UInt32); if (small) { var s = new ushort[r.i.Length]; for (int q = 0; q < s.Length; q++) s[q] = (ushort)r.i[q]; m.SetIndexBufferData(s, 0, 0, s.Length, quiet); } else m.SetIndexBufferData(r.i, 0, 0, r.i.Length, quiet);
                    m.subMeshCount = 2; m.SetSubMesh(0, new SubMeshDescriptor(0, r.woods) { bounds = k.boxes[v], vertexCount = r.v.Length }, quiet); m.SetSubMesh(1, new SubMeshDescriptor(r.woods, r.i.Length - r.woods) { bounds = k.boxes[v], vertexCount = r.v.Length }, quiet); m.bounds = k.boxes[v]; k.shapes[v][i] = m; if (r.woods > 0) k.wood = true;
                }
            }
            return k;
        }

        // ---- colours ----
        static Vector4 Lin(string hex) { var c = Convert.Hex(hex).linear; return new Vector4(c.r, c.g, c.b, 1); }
        static Vector4 Dull(Vector4 c, float keep, float bright) { float l = c.x * 0.21f + c.y * 0.72f + c.z * 0.07f; return new Vector4(Mathf.Lerp(l, c.x, keep) * bright, Mathf.Lerp(l, c.y, keep) * bright, Mathf.Lerp(l, c.z, keep) * bright, 1); }
        /// <summary>The game's greens are those of a lit leaf in a drawing; a real leaf swallows far more light.</summary>
        static Vector4 Green(string hex, bool needles) { var c = Dull(Lin(hex), 0.90f, 0.70f); if (!needles) { c.x *= 1.10f; c.z *= 0.92f; return c; } float l = c.x * 0.21f + c.y * 0.72f + c.z * 0.07f, k = Mathf.Sqrt(0.062f / Mathf.Max(0.01f, l)); return new Vector4(c.x * k * 0.80f, c.y * k, c.z * k * 1.15f, 1); } // needles are dark whatever the colour // and it is yellower
        static Texture2D Map(string n) => Resources.Load<Texture2D>("Nature/" + n);
        public static Material Leaves(string leaf, string one = null, string two = null, bool needles = false, bool indoors = false)
        {
            string key = "leaf" + leaf + one + two + indoors + needles; if (looks.TryGetValue(key, out var m) && m != null) return m; m = new Material(Resources.Load<Shader>("Shaders/Leaf")) { name = key, enableInstancing = true }; m.SetTexture("_LeafC", Map("leaves_c")); m.SetTexture("_LeafN", Map("leaves_n")); m.SetVector("_Tint0", Green(leaf, needles)); m.SetVector("_Tint1", Dull(Lin(one ?? "#c2384a"), 0.95f, 0.85f)); m.SetVector("_Tint2", Dull(Lin(two ?? one ?? "#e9c04f"), 0.95f, 0.85f)); m.SetFloat("_Gloss", needles ? 0.5f : 0.8f); m.SetFloat("_Least", indoors ? 0.10f : 0.8f); m.SetFloat("_Grow", needles ? 0.05f : 0.22f); return looks[key] = m;
        }
        public static Material Wood(string bark, bool needles, bool soil = false)
        {
            string key = soil ? "soil" : "bark" + bark + needles; if (looks.TryGetValue(key, out var m) && m != null) return m; m = new Material(Resources.Load<Shader>("Shaders/Bark")) { name = key, enableInstancing = true }; string t = soil ? "soil" : needles ? "bark2" : "bark1"; m.SetTexture("_BarkC", Map(t + "_c")); m.SetTexture("_BarkN", Map(t + "_n")); m.SetVector("_Tint0", soil ? Vector4.one : Dull(Lin(bark), 0.50f, 1.45f)); m.SetFloat("_Own", soil ? 1 : 0); return looks[key] = m;
        }
        static Material Crown(string leaf) { string key = "crown" + leaf; if (looks.TryGetValue(key, out var m) && m != null) return m; m = new Material(Resources.Load<Shader>("Shaders/Crown")) { name = key }; var c = Green(leaf, false); m.SetColor("_BaseColor", new Color(c.x, c.y, c.z).gamma); return looks[key] = m; }

        // ---- making one ----
        static int Hash(string s) { unchecked { uint h = 2166136261; foreach (char c in s) h = (h ^ c) * 16777619; h ^= h >> 13; h *= 0x5bd1e995; h ^= h >> 15; return (int)(h & 0x7fffffff); } }
        /// <summary>A plant in place of the model, or null if this model is no plant. "pots": makes what stays of the old model (pot, box, shelf).</summary>
        public static GameObject Make(string model, IList<string> colors, string name, System.Action<Transform, System.Func<Art.Piece, int, bool>> pots)
        {
            Prepare(); if (!Models.TryGetValue(model, out string id)) return null; string C(int i, string other) => colors != null && colors.Count > i && !string.IsNullOrEmpty(colors[i]) ? colors[i] : other; int h = Hash(name ?? "scenery " + count++); var g = new GameObject(name ?? model); var k = Of(id); int v = h % k.shapes.Length; float size = 0.94f + (h >> 8 & 255) / 255f * 0.12f, turn = (h >> 16 & 255) / 255f * 360; Material wood = null, leaf; string green; float hold = 0;
            switch (id)
            {
                case "fa": wood = Wood(C(0, "#6f5139"), false); leaf = Leaves(green = C(1, "#5f8f45")); hold = 0.60f; break;
                case "fenyo": wood = Wood(C(0, "#5d4433"), true); leaf = Leaves(green = C(1, "#3f6b4a"), null, null, true); hold = 0.42f; break;
                case "gyumolcsfa": wood = Wood("#6f5139", false); leaf = Leaves(green = C(1, "#5f8f45"), C(0, "#c8433a")); hold = 0.60f; break;
                case "bokor": wood = Wood("#6f5139", false); leaf = Leaves(green = C(0, "#54843f")); hold = 0.52f; break;
                case "rozsabokor": wood = Wood("#5f6139", false); leaf = Leaves(green = C(1, "#5c8a50"), C(0, "#c2384a")); hold = 0.52f; break;
                case "viragagyas": wood = Wood(null, false, true); leaf = Leaves(green = "#5f8f45", C(0, "#d9688a"), C(1, C(0, "#e9c04f"))); break;
                case "palma": wood = Wood("#8a6a4b", false); leaf = Leaves(green = C(1, "#4f8248"), null, null, false, true); size = 1; pots(g.transform, (p, i) => p.look == "matt"); break;
                case "szobanoveny": leaf = Leaves(green = C(1, "#5c8a50"), null, null, false, true); size = 1; pots(g.transform, (p, i) => p.look == "matt"); break;
                case "futonoveny": leaf = Leaves(green = C(1, "#5c8a50"), null, null, false, true); size = 1; turn = 0; pots(g.transform, (p, i) => p.look != "level"); break;
                default: leaf = Leaves(green = "#5f8f45", "#d5392e", "#e8842e"); size = 1; turn = 0; pots(g.transform, (p, i) => i < 2); break;
            }
            var t = new GameObject(id).transform; t.SetParent(g.transform, false); t.localRotation = Quaternion.Euler(0, turn, 0); t.localScale = Vector3.one * size; var shapes = k.shapes[v]; var lods = new LOD[shapes.Length]; bool tree = hold > 0.55f || id == "fenyo"; float[] until = tree ? new[] { 0.19f, 0.055f, 0.004f } : shapes.Length == 3 ? new[] { 0.10f, 0.035f, 0.003f } : new[] { 0.06f, 0.003f };
            for (int i = 0; i < shapes.Length; i++) { var o = new GameObject("detail " + i); o.transform.SetParent(t, false); o.AddComponent<MeshFilter>().sharedMesh = shapes[i]; var r = o.AddComponent<MeshRenderer>(); r.sharedMaterials = new[] { wood != null ? wood : leaf, leaf }; r.motionVectorGenerationMode = MotionVectorGenerationMode.Object; lods[i] = new LOD(until[i], new Renderer[] { r }) { fadeTransitionWidth = 0.15f }; }
            var l = t.gameObject.AddComponent<LODGroup>(); l.fadeMode = LODFadeMode.CrossFade; l.SetLODs(lods); l.RecalculateBounds();
            if (hold > 0) { var b = k.boxes[v]; var o = new GameObject("for the soft light"); o.transform.SetParent(t, false); o.transform.localPosition = new Vector3(0, b.max.y * (id == "fenyo" ? 0.40f : tree ? 0.64f : 0.5f), 0); o.transform.localScale = new Vector3(b.extents.x * hold, b.max.y * (id == "fenyo" ? 0.34f : tree ? 0.22f : 0.30f), b.extents.z * hold); o.AddComponent<MeshFilter>().sharedMesh = Ball(); var r = o.AddComponent<MeshRenderer>(); r.sharedMaterial = Crown(green); r.shadowCastingMode = ShadowCastingMode.Off; }
            return g;
        }
        static Mesh Ball() => ball != null ? ball : ball = Convert.ToMesh(Prim.Sphere(1, 10, 7), "crown");
    }
}
