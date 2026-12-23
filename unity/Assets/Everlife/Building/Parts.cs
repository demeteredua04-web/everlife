using System;
using System.Collections.Generic;
using Everlife.Core;
using Everlife.Geometry;

namespace Everlife.Building
{
    // MATERIAL NAMES used by everything in this folder. Fields are separated by '|'; colours are the game's own hex strings.
    //   matt|#rrggbb  fa|…  fem|…  fenyes|…  uveg|…  level|…   material(kind, colour) of the browser game (uveg = glass, see-through, casts no shadow)
    //   floor|pattern|#rrggbb    surfaceMaterial(pattern, colour, true): one texture covers 2 x 2 m
    //   wall|pattern|#rrggbb     surfaceMaterial(pattern, colour, false)
    //   roof|pattern|#rrggbb     roofMaterial(pattern, colour): like wall, double sided; "lemez" is roughness 0.42, metalness 0.35
    //   stained|#rrggbb          stainedMaterial(colour): the coloured glass of church windows
    //   grass                    see GrassMesh
    // Extra fields may follow, in this order: rep=x,y (texture repeat)   rough=n   env=n (reflection strength)   2s (double sided)
    public static class Mats
    {
        static readonly Dictionary<(string, string, string), string> Names = new Dictionary<(string, string, string), string>();
        static string Name(string kind, string a, string b) { lock (Names) { if (!Names.TryGetValue((kind, a, b), out var s)) Names[(kind, a, b)] = s = b == null ? kind + "|" + a : kind + "|" + a + "|" + b; return s; } }
        public static string Of(string kind, string color) => Name(kind, color, null);
        public static string Surface(string pattern, string color, bool floor) => Name(floor ? "floor" : "wall", pattern, color);
        public static string Roof(string pattern, string color) => Name("roof", pattern, color);
        public static string Stained(string color) => Name("stained", color, null);
        public static string DoubleSided(string name) => Name(name, "2s", null);
        public static bool Transparent(string name) => name.StartsWith("uveg|", StringComparison.Ordinal);
    }

    /// <summary>One mesh with one material.</summary>
    public sealed class Piece { public MeshData mesh; public bool cast, receive = true; public string Material => mesh.Material; }
    /// <summary>The same mesh many times; the material is in the mesh.</summary>
    public sealed class Instances { public MeshData mesh; public M4[] at; public bool cast = true, receive = true; }
    /// <summary>Things belonging to one storey, in that storey's own space: put them at LotMesh.LevelOffset(lot, level).</summary>
    public sealed class LevelMesh { public int level; public V3 offset; public List<Piece> pieces = new List<Piece>(); public List<Instances> instances = new List<Instances>(); }

    /// <summary>Outline of a flat shape, sampled like THREE.Shape.getPoints(20).</summary>
    sealed class Outline
    {
        public readonly List<double[]> P = new List<double[]>();
        public Outline To(double x, double y) { P.Add(new[] { x, y }); return this; }
        public Outline Arc(double cx, double cy, double rx, double ry, double length, int divisions = 20)
        {
            for (int i = 0; i <= divisions * 2; i++) { double a = (double)i / (divisions * 2) * length; To(cx + rx * Math.Cos(a), cy + ry * Math.Sin(a)); } return this;
        }
        public Outline Close() { double[] a = P[0], b = P[P.Count - 1]; if (a[0] != b[0] || a[1] != b[1]) To(a[0], a[1]); return this; }
    }

    /// <summary>
    /// Collects geometry by material and gives one mesh per material. Buffers are kept and used again, so rebuilding
    /// walls while the camera turns only allocates the finished arrays.
    /// </summary>
    sealed class Batch
    {
        sealed class Buf
        {
            public float[] p = new float[768], n = new float[768], t = new float[512]; public int[] ix = new int[512]; public int nv, ni;
            public void Room(int v, int i)
            {
                int need = nv + v; if (need * 3 > p.Length) { int s = Math.Max(need, p.Length / 3 * 2); Array.Resize(ref p, s * 3); Array.Resize(ref n, s * 3); Array.Resize(ref t, s * 2); }
                if (ni + i > ix.Length) Array.Resize(ref ix, Math.Max(ni + i, ix.Length * 2));
            }
            public void V(double x, double y, double z, double nx, double ny, double nz, double u, double v)
            {
                int a = nv * 3, b = nv * 2; p[a] = (float)x; p[a + 1] = (float)y; p[a + 2] = (float)z; n[a] = (float)nx; n[a + 1] = (float)ny; n[a + 2] = (float)nz; t[b] = (float)u; t[b + 1] = (float)v; nv++;
            }
        }
        // solid pieces and wall faces are kept apart until the end, so the order within a mesh is that of the original
        sealed class Slot { public string mat; public readonly Buf solid = new Buf(), faces = new Buf(); }
        readonly Dictionary<string, Slot> map = new Dictionary<string, Slot>(); readonly List<Slot> slots = new List<Slot>(); int used; Slot last;

        [ThreadStatic] static Stack<Batch> pool;
        public static Batch Rent() { if (pool == null) pool = new Stack<Batch>(); return pool.Count > 0 ? pool.Pop() : new Batch(); }
        /// <summary>The finished meshes; the batch goes back to the pool and must not be used any more.</summary>
        public void Finish(List<Piece> to, bool cast)
        {
            for (int i = 0; i < used; i++)
            {
                var s = slots[i]; Buf a = s.solid, b = s.faces; int nv = a.nv + b.nv, ni = a.ni + b.ni; var m = new MeshData { Material = s.mat, P = new float[nv * 3], N = new float[nv * 3], UV = new float[nv * 2], I = new int[ni] };
                Array.Copy(a.p, 0, m.P, 0, a.nv * 3); Array.Copy(b.p, 0, m.P, a.nv * 3, b.nv * 3); Array.Copy(a.n, 0, m.N, 0, a.nv * 3); Array.Copy(b.n, 0, m.N, a.nv * 3, b.nv * 3);
                Array.Copy(a.t, 0, m.UV, 0, a.nv * 2); Array.Copy(b.t, 0, m.UV, a.nv * 2, b.nv * 2); Array.Copy(a.ix, m.I, a.ni); for (int k = 0; k < b.ni; k++) m.I[a.ni + k] = b.ix[k] + a.nv;
                to.Add(new Piece { mesh = m, cast = cast && !Mats.Transparent(s.mat) }); a.nv = a.ni = b.nv = b.ni = 0;
            }
            map.Clear(); used = 0; last = null; pool.Push(this);
        }

        Slot Of(string mat)
        {
            if (last != null && (object)last.mat == mat) return last; if (map.TryGetValue(mat, out var s)) return last = s;
            if (used == slots.Count) slots.Add(new Slot()); s = slots[used++]; s.mat = mat; map[mat] = s; return last = s;
        }

        /// <summary>Flat four-cornered face with corners a, b, c, d going round.</summary>
        public void Quad(string mat, V3 a, V3 b, V3 c, V3 d, V3 n, double au, double av, double bu, double bv, double cu, double cv, double du, double dv)
        {
            var o = Of(mat).faces; o.Room(4, 6); int i = o.nv, k = o.ni; o.V(a.x, a.y, a.z, n.x, n.y, n.z, au, av); o.V(b.x, b.y, b.z, n.x, n.y, n.z, bu, bv); o.V(c.x, c.y, c.z, n.x, n.y, n.z, cu, cv); o.V(d.x, d.y, d.z, n.x, n.y, n.z, du, dv);
            var x = o.ix; x[k] = i; x[k + 1] = i + 1; x[k + 2] = i + 2; x[k + 3] = i; x[k + 4] = i + 2; x[k + 5] = i + 3; o.ni += 6;
        }
        /// <summary>The same, optionally going round the other way.</summary>
        public void Quad(string mat, V3 a, V3 b, V3 c, V3 d, V3 n, double au, double av, double bu, double bv, double cu, double cv, double du, double dv, bool flip)
        {
            if (flip) Quad(mat, d, c, b, a, n, du, dv, cu, cv, bu, bv, au, av); else Quad(mat, a, b, c, d, n, au, av, bu, bv, cu, cv, du, dv);
        }
        /// <summary>Triangle with its flat normal, worked out from the rounded corners as computeVertexNormals does.</summary>
        public void Tri(string mat, V3 a, V3 b, V3 c, double au, double av, double bu, double bv, double cu, double cv)
        {
            var o = Of(mat).faces; o.Room(3, 3); V3 F(V3 v) => new V3((float)v.x, (float)v.y, (float)v.z); V3 pb = F(b), f = F((F(c) - pb).Cross(F(a) - pb)).Normalized;
            int i = o.nv; o.V(a.x, a.y, a.z, f.x, f.y, f.z, au, av); o.V(b.x, b.y, b.z, f.x, f.y, f.z, bu, bv); o.V(c.x, c.y, c.z, f.x, f.y, f.z, cu, cv); o.ix[o.ni++] = i; o.ix[o.ni++] = i + 1; o.ix[o.ni++] = i + 2;
        }

        static readonly MeshData Unit = Prim.Box(2, 2, 2);
        /// <summary>BoxGeometry(w, h, d) in the given place.</summary>
        public void Box(string mat, double w, double h, double d, in M4 m)
        {
            var o = Of(mat).solid; o.Room(24, 36); int first = o.nv; double a = w / 2, b = h / 2, c = d / 2; var u = Unit;
            for (int i = 0; i < 24; i++) { var p = m.Point(new V3(u.P[i * 3] * a, u.P[i * 3 + 1] * b, u.P[i * 3 + 2] * c)); var n = m.Direction(new V3(u.N[i * 3], u.N[i * 3 + 1], u.N[i * 3 + 2])); o.V(p.x, p.y, p.z, n.x, n.y, n.z, u.UV[i * 2], u.UV[i * 2 + 1]); }
            for (int i = 0; i < 36; i++) o.ix[o.ni++] = first + u.I[i];
        }
        public void Box(string mat, double w, double h, double d, double x, double y, double z) { var m = M4.Identity; m.m03 = x; m.m13 = y; m.m23 = z; Box(mat, w, h, d, m); }
        /// <summary>Any ready mesh in the given place.</summary>
        public void Add(string mat, MeshData g, in M4 m)
        {
            int nv = g.VertexCount, ni = g.I != null ? g.I.Length : nv; var o = Of(mat).solid; o.Room(nv, ni); int first = o.nv;
            for (int i = 0; i < nv; i++) { V3 p = m.Point(g.Pos(i)), n = m.Normal(g.Nor(i)); o.V(p.x, p.y, p.z, n.x, n.y, n.z, g.UV[i * 2], g.UV[i * 2 + 1]); }
            for (int i = 0; i < ni; i++) o.ix[o.ni++] = first + (g.I != null ? g.I[i] : i);
        }
    }
}
