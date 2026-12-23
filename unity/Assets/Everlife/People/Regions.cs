using System;
using System.Collections.Generic;
using Everlife.Core;

namespace Everlife.People
{
    /// <summary>A part of the face or body that can be shaped on its own. lim: largest movement in 0.1 mm.</summary>
    public sealed class Region { public string id, name; public bool face; public double lim; }

    /// <summary>Which body point belongs to which region, and how strongly, so shaping one part leaves the others alone (regions.ts).</summary>
    public static class Regions
    {
        static Region R(string id, string name, bool face, double lim) => new Region { id = id, name = name, face = face, lim = lim };
        /// <summary>The more important ones come first: later ones do not get what these cover.</summary>
        public static readonly Region[] All =
        {
            R("szem", "Szemhéj", true, 22), R("szemoldok", "Szemöldök", true, 48), R("felsoajak", "Felső ajak", true, 38), R("alsoajak", "Alsó ajak", true, 42), R("orrhegy", "Orrhegy, orrcimpa", true, 75), R("orrnyereg", "Orrnyereg", true, 60), R("ful", "Fül", true, 95), R("all", "Áll", true, 100), R("allkapocs", "Állkapocs", true, 95), R("arc", "Arccsont, orca", true, 80), R("homlok", "Homlok, halánték", true, 60), R("koponya", "Fejforma", true, 90),
            R("nyak", "Nyak", false, 150), R("vall", "Váll", false, 190), R("mellkas", "Mellkas", false, 240), R("hasresz", "Has, derék", false, 240), R("csipo", "Csípő, fenék", false, 240), R("felkar", "Felkar", false, 170), R("alkar", "Alkar", false, 130), R("kez", "Kézfej", false, 50), R("comb", "Comb", false, 220), R("vadli", "Lábszár", false, 160), R("labfej", "Lábfej", false, 60)
        };
        const int Faces = 12; const double Mid = 0.5172;
        /// <summary>Outline of the lips on the skin picture, from the corner to the middle: height, distance from the middle line.</summary>
        public static readonly double[][] LipTop = { new[] { 0.9088, 0.0196 }, new[] { 0.9018, 0.0152 }, new[] { 0.8992, 0.0127 }, new[] { 0.8972, 0.0102 }, new[] { 0.8965, 0.0074 }, new[] { 0.8961, 0.0046 }, new[] { 0.8964, 0.0028 }, new[] { 0.8976, 0 } };
        public static readonly double[][] LipLow = { new[] { 0.9088, 0.0196 }, new[] { 0.9162, 0.0174 }, new[] { 0.9205, 0.0144 }, new[] { 0.9235, 0.0096 }, new[] { 0.9246, 0.0044 }, new[] { 0.9248, 0 } };
        static double Curve(double[][] l, double v) { for (int i = 0; i < l.Length - 1; i++) if (v <= l[i][1] && v >= l[i + 1][1]) return l[i][0] + (l[i + 1][0] - l[i][0]) * (l[i][1] - v) / (l[i][1] - l[i + 1][1]); return double.NaN; }
        /// <summary>Which bone is which part of the body.</summary>
        static readonly string[] Bone = { "csipo", "hasresz", "mellkas", "nyak", "", "vall", "vall", "felkar", "alkar", "kez", "felkar", "alkar", "kez", "comb", "vadli", "labfej", "comb", "vadli", "labfej" };

        static int IndexOf(string id) { for (int i = 0; i < All.Length; i++) if (All[i].id == id) return i; return -1; }
        public static Region Find(string id) { int i = IndexOf(id); return i < 0 ? null : All[i]; }

        sealed class Built { public float[][] w; public byte[] best; }
        static readonly Once<Built> Memo = new Once<Built>();
        static Built Get() => Memo.Get("", Build);
        static double Sm(double a, double b, double t) => Num.Sm(a, b, t);
        static long Key(int a, int b, int c) => (a + 90) * 40000L + (b + 90) * 200L + c + 90;
        static Built Build()
        {
            const int Body = Shaping.Body; int N = PeopleData.Meta.N, RN = All.Length; var B = PeopleData.I16("base"); var si = PeopleData.U8("si"); var sw = PeopleData.U8("sw"); var rv = PeopleData.U16("b.rv"); var uv = PeopleData.I16("b.uv"); var U = new float[Body]; var V = new float[Body];
            for (int i = 0; i < Body; i++) U[i] = -1; for (int i = 0; i < rv.Length; i++) if (rv[i] < Body && U[rv[i]] < 0) { U[rv[i]] = (float)(uv[i * 2] / 8192.0); V[rv[i]] = (float)Math.Abs(1 - uv[i * 2 + 1] / 8192.0 - Mid); }
            var res = new float[RN][]; for (int r = 0; r < RN; r++) res[r] = new float[N]; var raw = new float[RN]; var bone = new int[Bone.Length]; for (int i = 0; i < bone.Length; i++) bone[i] = IndexOf(Bone[i]);
            int szem = IndexOf("szem"), szemoldok = IndexOf("szemoldok"), felso = IndexOf("felsoajak"), also = IndexOf("alsoajak"), orrhegy = IndexOf("orrhegy"), orrnyereg = IndexOf("orrnyereg"), ful = IndexOf("ful"), all = IndexOf("all"), allkapocs = IndexOf("allkapocs"), arc = IndexOf("arc"), homlok = IndexOf("homlok"), koponya = IndexOf("koponya");
            var bp = Shaping.Fit(PeopleData.Meta.extra["szemoldok1"], Shaping.BaseBody());
            for (int v = 0; v < Body; v++)
            {
                Array.Clear(raw, 0, RN); double x = Math.Abs((double)B[v * 3]) / 1000, y = B[v * 3 + 1] / 1000.0, z = B[v * 3 + 2] / 1000.0, head = 0;
                for (int k = 0; k < 4; k++) { double w = sw[v * 4 + k] / 255.0; if (w == 0) continue; int b = si[v * 4 + k]; if (b == 4) head += w; else raw[bone[b]] = (float)(raw[bone[b]] + w); }
                if (head > 0.02)
                {
                    double u = U[v], d = V[v]; void F(int k, double w) { raw[k] = (float)(Math.Max(0, w) * head); }
                    if (x > 0.72 && y > 6.62 && y < 7.85 && z < 0.35 && z > -0.75) F(ful, Sm(0.7, 0.8, x)); else if (z < 0.1 || y > 8.05) F(koponya, 1);
                    else
                    {
                        F(szem, 1 - Sm(0.85, 1.25, Js.Hypot((u - 0.8385) / 0.0098, (d - 0.0362) / 0.0225))); double bd = 1e9;
                        if (y > 7.1) for (int q = 0; q < bp.Length; q += 3) { double e0 = (double)bp[q] - B[v * 3], e1 = (double)bp[q + 1] - B[v * 3 + 1], e2 = (double)bp[q + 2] - B[v * 3 + 2], e = e0 * e0 + e1 * e1 + e2 * e2; if (e < bd) bd = e; }
                        F(szemoldok, 1 - Sm(45, 130, Math.Sqrt(bd)));
                        double t = Curve(LipTop, d), l = Curve(LipLow, d); if (!double.IsNaN(t)) { F(felso, Sm(t - 0.0024, t + 0.0004, u) * (1 - Sm(0.9088, 0.9102, u))); F(also, (1 - Sm(l - 0.0004, l + 0.0024, u)) * Sm(0.908, 0.9094, u)); }
                        F(orrhegy, Sm(0.868, 0.878, u) * (1 - Sm(0.8925, 0.8965, u)) * (1 - Sm(0.0185, 0.0245, d))); F(orrnyereg, Sm(0.832, 0.842, u) * (1 - Sm(0.868, 0.878, u)) * (1 - Sm(0.0095, 0.0165, d)));
                        F(homlok, 1 - Sm(0.818, 0.834, u)); F(all, Sm(0.922, 0.931, u) * (1 - Sm(0.028, 0.042, d))); F(allkapocs, Sm(0.9, 0.915, u + (d - 0.05) * 0.28) * Sm(0.024, 0.042, d)); F(arc, Sm(0.832, 0.85, u)); F(koponya, Sm(0.25, 0.05, z) + 0.001);
                    }
                }
                double rest = 1; for (int r = 0; r < RN; r++) { if (r < Faces) { double q = Math.Min(1, (double)raw[r]); res[r][v] = (float)(q * rest); rest *= 1 - q; } else res[r][v] = raw[r]; }
            }
            // the helper surface (what clothes and brows hang on) moves with the nearest body point
            const double G = 260; var grid = new Dictionary<long, List<int>>(); int Fl(double a) => (int)Math.Floor(a / G);
            for (int v = 0; v < Body; v++) { long k = Key(Fl(B[v * 3]), Fl(B[v * 3 + 1]), Fl(B[v * 3 + 2])); if (!grid.TryGetValue(k, out var l)) grid[k] = l = new List<int>(); l.Add(v); }
            for (int v = Body; v < N; v++)
            {
                int c0 = Fl(B[v * 3]), c1 = Fl(B[v * 3 + 1]), c2 = Fl(B[v * 3 + 2]), b = -1; double bd = 1e12;
                for (int r = 1; r < 6 && b < 0; r++) for (int i = -r; i <= r; i++) for (int j = -r; j <= r; j++) for (int k = -r; k <= r; k++)
                                if (grid.TryGetValue(Key(c0 + i, c1 + j, c2 + k), out var l)) foreach (int q in l) { double e0 = B[q * 3] - B[v * 3], e1 = B[q * 3 + 1] - B[v * 3 + 1], e2 = B[q * 3 + 2] - B[v * 3 + 2], e = e0 * e0 + e1 * e1 + e2 * e2; if (e < bd) { bd = e; b = q; } }
                if (b >= 0) for (int r = 0; r < RN; r++) res[r][v] = res[r][b];
            }
            var best = new byte[Body]; for (int v = 0; v < Body; v++) { float m = 0; for (int r = 0; r < RN; r++) if (res[r][v] > m) { m = res[r][v]; best[v] = (byte)r; } }
            return new Built { w = res, best = best };
        }
        /// <summary>Strength of the region at every point (body and helper surface). Null for an unknown name. Read only.</summary>
        public static float[] Weights(string id) { int i = IndexOf(id); return i < 0 ? null : Get().w[i]; }
        /// <summary>The region a body point belongs to most.</summary>
        public static string Of(int v) => All[Get().best[v]].id;
    }
}
