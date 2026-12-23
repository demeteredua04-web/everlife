using System;
using System.Collections.Generic;
using System.Linq;
using Everlife.Core;
using Everlife.Geometry;

namespace Everlife.People
{
    /// <summary>
    /// Eyelashes as real geometry (lashes.ts): they grow out of the rim of the eyelid and move with every blink.
    /// Also the line of the eyelids on the skin picture, for the eyeliner.
    /// </summary>
    public static class Lashes
    {
        static readonly double[][] UP = Rows(0.07, 0.56, 0.13, 0.56, 0.18, 0.58, 0.26, 0.6, 0.33, 0.6, 0.41, 0.59, 0.47, 0.57, 0.52, 0.54, 0.57, 0.5, 0.6, 0.48), LOW = Rows(0.44, 0.16, 0.48, 0.15, 0.52, 0.13, 0.58, 0.11, 0.65, 0.1, 0.72, 0.11, 0.79, 0.13, 0.84, 0.15, 0.87, 0.18);
        static double[][] Rows(params double[] v) { var r = new double[v.Length / 2][]; for (int i = 0; i < r.Length; i++) r[i] = new[] { v[i * 2], v[i * 2 + 1] }; return r; }
        /// <summary>Points of the rim from the inner corner outwards: [0] left eye, [1] right eye.</summary>
        sealed class Rim { public int[][] up, low; }
        static readonly Once<Rim> Rims = new Once<Rim>();
        static Rim GetRim() => Rims.Get("", () =>
        {
            var p = PeopleData.Meta.extra["pilla1"]; var f = Shaping.Fit(p, Shaping.BaseBody()); var rv = PeopleData.U16(p.k + ".rv"); var uv = PeopleData.I16(p.k + ".uv");
            int Find(double u, double v) { int b = 0; double bd = 1e9; for (int i = 0; i < rv.Length; i++) { if (f[rv[i] * 3] < 0) continue; double e0 = uv[i * 2] / 8192.0 - u, e1 = uv[i * 2 + 1] / 8192.0 - v, d = e0 * e0 + e1 * e1; if (d < bd) { bd = d; b = rv[i]; } } return b; }
            int Mir(int v) { int b = 0; double bd = 1e9; for (int i = 0; i < f.Length / 3; i++) { double e0 = (double)f[i * 3] + f[v * 3], e1 = (double)f[i * 3 + 1] - f[v * 3 + 1], e2 = (double)f[i * 3 + 2] - f[v * 3 + 2], d = e0 * e0 + e1 * e1 + e2 * e2; if (d < bd) { bd = d; b = i; } } return b; }
            int[][] Mk(double[][] l) { var a = l.Select(q => Find(q[0], q[1])).ToArray(); return new[] { a, a.Select(Mir).ToArray() }; } return new Rim { up = Mk(UP), low = Mk(LOW) };
        });
        /// <summary>Edges of the eyelids on the skin picture, from the inner corner outwards: { along, distance from the middle line }.</summary>
        public sealed class Lids { public double[][] up, low; }
        static readonly Once<Lids> LidMemo = new Once<Lids>();
        public static Lids LidLine() => LidMemo.Get("", () =>
        {
            var p = PeopleData.Meta.extra["pilla1"]; var f = Shaping.Fit(p, Shaping.BaseBody()); var B = PeopleData.I16("base"); var rv = PeopleData.U16("b.rv"); var uv = PeopleData.I16("b.uv"); var rim = GetRim(); var U = new Dictionary<int, int>(); for (int i = 0; i < rv.Length; i++) if (rv[i] < Shaping.Body && !U.ContainsKey(rv[i])) U[rv[i]] = i;
            double[] At(int q)
            {
                var l = new List<KeyValuePair<double, int>>(); for (int v = 0; v < Shaping.Body; v++) { double e0 = (double)B[v * 3] - f[q * 3], e1 = (double)B[v * 3 + 1] - f[q * 3 + 1], e2 = (double)B[v * 3 + 2] - f[q * 3 + 2], d = e0 * e0 + e1 * e1 + e2 * e2; if (d < 40000) l.Add(new KeyValuePair<double, int>(d, v)); }
                double s = 0, x = 0, y = 0; foreach (var e in l.OrderBy(k => k.Key).Take(3)) { double w = 1 / (e.Key + 4); int i = U[e.Value]; s += w; x += w * uv[i * 2] / 8192; y += w * (1 - uv[i * 2 + 1] / 8192.0); } return new[] { x / s, Math.Abs(y / s - 0.5172) };
            }
            double[][] Ord(IEnumerable<double[]> l) { var o = l.OrderBy(q => q[1]).ToArray(); return o.Select((q, i) => i > 0 && i < o.Length - 1 ? new[] { (o[i - 1][0] + q[0] * 2 + o[i + 1][0]) / 4, q[1] } : q).ToArray(); }
            return new Lids { up = Ord(rim.up[0].Select(At)), low = Ord(rim.low[0].Select(At)) };
        });

        sealed class Style { public int n; public double len, w, fan, @out, group, low; }
        static Style St(int n, double len, double w, double fan, double o, double group, double low) => new Style { n = n, len = len, w = w, fan = fan, @out = o, group = group, low = low };
        static readonly Dictionary<string, Style> Styles = new Dictionary<string, Style> { { "termeszetes", St(24, 0.0068, 0.00062, 1, 0.25, 0, 0.6) }, { "dus", St(38, 0.0082, 0.00085, 1, 0.3, 0.2, 0.9) }, { "hosszu", St(27, 0.0112, 0.0006, 1.1, 0.35, 0, 0.8) }, { "cicas", St(30, 0.0085, 0.00072, 1.6, 1.15, 0.2, 0.4) }, { "babas", St(30, 0.0098, 0.0008, 1, 0.15, 1, 1.3) } };

        sealed class Pen
        {
            public readonly List<float> P = new List<float>(), N = new List<float>(); public readonly List<int> I = new List<int>(); public List<float>[] M;
            public int Put(double x, double y, double z, double ny, double nz, double[][] d) { P.Add((float)x); P.Add((float)y); P.Add((float)z); N.Add(0); N.Add((float)ny); N.Add((float)nz); for (int i = 0; i < M.Length; i++) for (int k = 0; k < 3; k++) M[i].Add((float)d[i][k]); return P.Count / 3 - 1; }
            public void Tri(int a, int b, int c) { I.Add(a); I.Add(b); I.Add(c); }
        }
        static void At(float[] A, int[] l, double u, double[] o) { double x = Js.Clamp(u) * (l.Length - 1); int i = Math.Min(l.Length - 2, Js.Floor(x)); double t = x - i; for (int d = 0; d < 3; d++) o[d] = Js.Lerp(A[l[i] * 3 + d], A[l[i + 1] * 3 + d], t); }
        /// <summary>
        /// P: body points; E: movement of the body points for each expression (blink first); k: size of the head / 0.235; morphs: movement of the lashes for each of E.
        /// Null for "nincs". detail below 1 gives fewer and simpler lashes (1 = as in the original).
        /// </summary>
        public static MeshData Build(Appearance a, float[] P, IList<float[]> E, double k, bool child, out float[][] morphs, double detail = 1)
        {
            morphs = null; bool f = a.baseBody == "female"; var K = a.makeup; string id = K.lash ?? "termeszetes"; if (id == "nincs") return null; if (!Styles.TryGetValue(id, out var st)) st = Styles["termeszetes"];
            double L = st.len * (f ? 1.15 : id == "termeszetes" ? 0.68 : 1.1) * (child ? 0.8 : 1) * (1 + Js.Clamp(K.lashLen ?? 0, -1, 1) * 0.5) * k, thick = st.w * (f ? 1.4 : 0.9) * k; var piece = PeopleData.Meta.extra["pilla1"]; var p = Shaping.Fit(piece, P); var D = E.Select(e => Shaping.FitDelta(piece, e)).ToArray(); var R = Js.Rng(7); var rim = GetRim();
            var o = new Pen { M = D.Select(_ => new List<float>()).ToArray() }; var q = new double[3]; var d = D.Select(_ => new double[3]).ToArray(); var dd = D.Select(_ => new double[3]).ToArray(); int seg = detail >= 1 ? 4 : detail >= 0.5 ? 3 : 2, line = detail >= 1 ? 18 : Math.Max(6, (int)(18 * detail)); double grow = detail < 1 ? 1 / Math.Sqrt(Math.Max(0.1, detail)) : 1;
            for (int side = 0; side < 2; side++)
            {
                double s = side == 1 ? -1 : 1;
                for (int lw = 0; lw < 2; lw++)
                {
                    bool lowr = lw == 1; var l = lowr ? rim.low[side] : rim.up[side]; int n = lowr ? (int)Js.Round(st.n * 0.6) : st.n; if (detail < 1) n = Math.Max(5, (int)Js.Round(n * detail)); double len0 = lowr ? L * 0.42 * st.low : L; if (lowr && !f && id == "termeszetes") continue;
                    // a dark line at the roots
                    if (!lowr) for (int i = 0, p0 = -1, p1 = -1; i <= line; i++)
                        {
                            double u = (double)i / line; At(p, l, u, q); for (int m = 0; m < D.Length; m++) At(D[m], l, u, d[m]); double h = thick * Js.Lerp(0.5, f ? 2.1 : 1.1, Math.Sin(Math.Min(1, u * 1.15) * Math.PI * 0.6));
                            int a0 = o.Put(q[0], q[1] - h * 0.3, q[2] + 0.0004 * k, 0, 1, d), a1 = o.Put(q[0], q[1] + h * 0.7, q[2] + 0.0004 * k, 0, 1, d); if (p0 >= 0) { o.Tri(p0, a0, p1); o.Tri(p1, a0, a1); } p0 = a0; p1 = a1;
                        }
                    for (int i = 0; i < n; i++)
                    {
                        double u = (i + 0.5 + (R() - 0.5) * 0.5) / n; if (st.group != 0) { double g = st.group == 1 ? 7 : 10, c = (Math.Floor(u * g) + 0.5) / g; u = Js.Lerp(u, c, 0.35 * st.group); } u = Js.Lerp(0.1, 1, u); At(p, l, u, q); for (int m = 0; m < D.Length; m++) At(D[m], l, u, d[m]);
                        double len = len0 * (0.55 + 0.45 * Math.Sin(Math.Min(1, u * 1.1) * Math.PI * 0.62) + st.@out * 0.5 * Math.Max(0, u - 0.5)) * (0.85 + R() * 0.3), fx = s * ((u - 0.42) * 1.25 * st.fan + (R() - 0.5) * 0.16), v = lowr ? -1 : 1, tilt = st.group != 0 ? (Math.Abs(u * 10 % 1 - 0.5) - 0.25) * 0.5 : 0;
                        for (int j = 0, p0 = -1, p1 = -1; j <= seg; j++)
                        {
                            double t = (double)j / seg, w = thick * grow * 0.5 * (1 - t * 0.92), y = v * len * (0.22 * t + 0.62 * t * t), z = len * (0.62 * t - 0.2 * t * t) * (lowr ? 0.7 : 1), x = len * fx * (0.75 * t + 0.2 * t * t) + tilt * len * t * 0.4, c0 = q[0] + x, c1 = q[1] + y, c2 = q[2] + z + 0.0003 * k;
                            for (int m = 0; m < D.Length; m++) { dd[m][0] = d[m][0]; dd[m][1] = m == 0 ? d[m][1] - (lowr ? 0 : y * 1.7) : d[m][1]; dd[m][2] = m == 0 ? d[m][2] + (lowr ? 0 : len * 0.12 * t) : d[m][2]; }
                            int a0 = o.Put(c0 - w, c1, c2, 0.3, 1, dd), a1 = o.Put(c0 + w, c1, c2, 0.3, 1, dd); if (p0 >= 0) { o.Tri(p0, p1, a0); o.Tri(p1, a1, a0); } p0 = a0; p1 = a1;
                        }
                    }
                }
            }
            int cnt = o.P.Count / 3; var si = new float[cnt * 4]; var sw = new float[cnt * 4]; for (int i = 0; i < cnt; i++) { si[i * 4] = 4; sw[i * 4] = 1; }
            var r = new MeshData { P = o.P.ToArray(), N = o.N.ToArray(), UV = new float[cnt * 2], I = o.I.ToArray(), Material = "pilla|" + (K.lashColor ?? "#120c0a") }; r.Set("si", si, 4); r.Set("sw", sw, 4); morphs = o.M.Select(m => m.ToArray()).ToArray(); return r;
        }
    }
}
