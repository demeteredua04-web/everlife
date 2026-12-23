// Compares Prim.cs with the numbers from dump.mjs:  prim.exe <out.json>
using System; using System.Collections.Generic; using System.IO; using System.Linq; using Everlife.Core; using Everlife.Geometry;
static class Program
{
    static double D(object o) => o == null ? double.NaN : (double)o; static List<object> L(object o) => (List<object>)o; static double[] Arr(object o) => o == null ? null : L(o).Select(D).ToArray();
    static List<double[]> Pts(object o) => L(o).Select(Arr).ToList();
    static int Main(string[] argv)
    {
        var all = L(Json.Parse(File.ReadAllText(argv[0]))); var stat = new Dictionary<string, double[]>(); int bad = 0, no = 0;
        foreach (Map<object> t in all)
        {
            string k = (string)t["kind"]; var a = L(t["args"]).Select(o => o is bool b ? (b ? 1 : 0) : D(o)).ToArray(); int I(int i) => (int)a[i]; MeshData m; double extra = 0;
            switch (k)
            {
                case "box": m = a.Length == 3 ? Prim.Box(a[0], a[1], a[2]) : Prim.Box(a[0], a[1], a[2], I(3), I(4), I(5)); break;
                case "rbox": m = Prim.RoundedBox(a[0], a[1], a[2], I(3), a[4]); break;
                case "cyl": m = Prim.Cylinder(a[0], a[1], a[2], I(3), I(4), a[5] != 0, a[6], a[7]); break;
                case "cone": m = Prim.Cone(a[0], a[1], I(2), I(3), a[4] != 0); break;
                case "sph": m = Prim.Sphere(a[0], I(1), I(2), a[3], a[4], a[5], a[6]); break;
                case "tor": m = Prim.Torus(a[0], a[1], I(2), I(3), a[4]); break;
                case "pla": m = Prim.Plane(a[0], a[1], I(2), I(3)); break;
                case "cir": m = Prim.Circle(a[0], I(1), a[2], a[3]); break;
                case "rin": m = Prim.Ring(a[0], a[1], I(2), I(3), a[4], a[5]); break;
                case "cap": m = Prim.Capsule(a[0], a[1], I(2), I(3), I(4)); break;
                case "ico": m = Prim.Icosahedron(a[0], I(1)); break;
                case "oct": m = Prim.Octahedron(a[0], I(1)); break;
                case "lat": m = Prim.Lathe(Pts(t["pts"]), I(0), a[1], a[2]); break;
                case "tub":
                    {
                        var c = new Catmull(Pts(t["pts"]).Select(p => new V3(p[0], p[1], p[2])).ToList(), (bool)t["closed"]); m = Prim.Tube(c, I(0), a[1], I(2), (bool)t["cc"]); var at = Arr(t["at"]); int q = 0;
                        foreach (double u in new[] { 0, 0.013, 0.25, 0.5, 0.77, 1 }) foreach (var v in new[] { c.Point(u), c.PointAt(u), c.Tangent(u), c.TangentAt(u) }) for (int i = 0; i < 3; i++) extra = Math.Max(extra, Math.Abs(v[i] - at[q++])); break;
                    }
                case "sha": m = Prim.Shape(Pts(t["o"]), L(t["h"]).Select(Pts).ToList()); break;
                default: m = Prim.Extrude(Pts(t["o"]), L(t["h"]).Select(Pts).ToList(), a[0], a[1] != 0, a[2], a[3], I(4)); break;
            }
            double dp = Diff(m.P, Arr(t["p"])), dn = Diff(m.N, Arr(t["n"])), du = Diff(m.UV, Arr(t["u"])); var ix = Arr(t["i"]); bool ok = (ix == null) == (m.I == null) && (ix == null || (ix.Length == m.I.Length && !ix.Where((x, i) => x != m.I[i]).Any())) && dp < 1e-5 && dn < 1e-4 && du < 1e-5 && extra < 1e-9;
            if (!ok) { bad++; Console.WriteLine("DIFF #" + no + " " + k + " (" + string.Join(",", a) + ") pos " + dp + " nor " + dn + " uv " + du + " curve " + extra + " verts " + m.VertexCount + "/" + L(t["p"]).Count / 3); }
            if (!stat.TryGetValue(k, out var s)) stat[k] = s = new double[5]; s[0]++; s[1] += m.VertexCount; s[2] = Math.Max(s[2], dp); s[3] = Math.Max(s[3], dn); s[4] = Math.Max(s[4], du); no++;
        }
        foreach (var s in stat) Console.WriteLine($"{s.Key,-5} {s.Value[0],4} shapes {s.Value[1],8} vertices, largest difference: position {s.Value[2]:0.0e0}, normal {s.Value[3]:0.0e0}, uv {s.Value[4]:0.0e0}");
        Console.WriteLine(all.Count + " shapes, " + bad + " different"); return bad == 0 ? 0 : 1;
    }
    static double Diff(float[] a, double[] b) { if (a.Length != b.Length) return 1e9; double m = 0; for (int i = 0; i < a.Length; i++) { if (double.IsNaN(b[i]) && float.IsNaN(a[i])) continue; double d = Math.Abs(a[i] - b[i]); if (!(d <= m)) m = double.IsNaN(d) ? 1e8 : d; } return m; }
}
