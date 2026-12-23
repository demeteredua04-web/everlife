using System;
using System.Collections.Generic;
using Everlife.Core;
using Everlife.Geometry;

namespace Everlife.People
{
    public static partial class Trims
    {
        public static readonly HashSet<string> HeadwearIds = new HashSet<string> { "fejkendo", "csipkekendo", "kotott_sapka", "baseball", "forditott_sapka", "hajmasni", "sal" };
        /// <summary>Headwear under which the hair is combed back flat.</summary>
        public static readonly HashSet<string> FlatHair = new HashSet<string> { "fejkendo", "csipkekendo" };
        /// <summary>fab: selyem, csipke, kotott or pamut (Fabrics.FabricMat, order 9); rib: the edge is ribbed.</summary>
        public sealed class Hat { public MeshData g; public string fab; public bool rib; }

        /// <summary>Angle from the front, 0…π on both sides.</summary>
        static double Aside(double a) => Math.Abs(a > Math.PI ? a - Math.PI * 2 : a);

        /// <summary>Headscarf, cap, scarf, laid over the real shape of head and shoulders. geos: everything worn, body first; c0, c1: colour and pattern colour (linear). "hajmasni" gives nothing, see HairBow.</summary>
        public static List<Hat> Headwear(string id, BodyShape S, HeadMap H, IList<MeshData> geos, double[] c0, double[] c1)
        {
            double U = S.height / 1.72, k = S.head / 0.235, ny = S.J["neck"][1], chest = S.J["chest"][1]; var neck = S.J["neck"]; var o = new List<Hat>(3);

            MeshData Cap(Func<double, double> edge, Func<double, double, double> off, int R, int C, double fold = 0, double rib = 0)
            {
                var M = new Sewing.Mesher(R * C, R * C * 6); double[] ed = new double[C]; for (int j = 0; j < C; j++) ed[j] = edge(((double)j / C) * Math.PI * 2);
                for (int i = 0; i < R; i++) for (int j = 0; j < C; j++) { double a = ((double)j / C) * Math.PI * 2, t = (double)i / (R - 1), th = Math.Max(0.012, ed[j] * t), sa = Math.Sin(a), ca = Math.Cos(a); var p = H.At(th, a, off(a, t) * k + fold * k * Math.Sin(a * 9 + t * 5) * t); M.Bone(HEAD, 1).V(p.x, p.y, p.z, sa, 0.3, ca, sa, ca, p.y / U, 1, (1 - t) * 0.1 + 0.0001, rib != 0 && t > 1 - rib ? 1 : 0); }
                M.Grid(R, C, 0); return M.Done(c0, c1);
            }
            // loose coil around the neck
            MeshData Wrap(double y, double r, double h, int turns)
            {
                const int C = 72, Q = 16; var M = new Sewing.Mesher(turns * C * Q, turns * C * Q * 6);
                for (int n = 0; n < turns; n++)
                {
                    int at = M.Count;
                    for (int i = 0; i < C; i++)
                    {
                        double a = ((double)i / C) * 6.28318, sa = Math.Sin(a), ca = Math.Cos(a), dip = 0.5 + 0.5 * ca, cy = y + (n * 0.55 - 0.2) * h * 2 - dip * 0.03 * U + 0.004 * U * Math.Sin(a * 3 + n), d = H.Dist(new V3(neck[0] + sa * 0.3 * U, cy, neck[2] + ca * 0.3 * U)).d, nk = 0.3 * U - Math.Max(0, d), R = Math.Min(0.125 * U, Math.Max(0.052 * U, nk)) + r * 0.75;
                        for (int q = 0; q < Q; q++) { double b = ((double)q / Q) * 6.28318, w = 1 + 0.16 * Math.Sin(b * 3 + a * 4 + n * 2), cb = Math.Cos(b), sb = Math.Sin(b), x = cb * r * w, v = sb * h * w; M.Bone(NECK, 0.45).Bone(CHEST, 0.55).V(neck[0] + sa * (R + x), cy + v, neck[2] + ca * (R + x), sa * cb, sb, ca * cb, sa, ca, (cy + b * h) / U, 1, 1); }
                    }
                    for (int i = 0; i < C; i++) for (int q = 0; q < Q; q++) { int i2 = (i + 1) % C, q2 = (q + 1) % Q, a = at + i * Q + q, b = at + i * Q + q2, c = at + i2 * Q + q, d = at + i2 * Q + q2; M.Tri(a, c, b); M.Tri(b, c, d); }
                }
                return M.Done(c0, c1);
            }
            // hanging end on the chest
            MeshData Tail(double x0, double x1, double len, double w, double z, bool fringe = false)
            {
                const int R = 26, C = 9; var M = new Sewing.Mesher(R * C, R * C * 6); var F = Jewels.Front(geos, ny - 0.5 * U, ny + 0.05 * U, U, 2);
                for (int i = 0; i < R; i++) for (int j = 0; j < C; j++)
                    {
                        double t = (double)i / (R - 1), u = (double)j / (C - 1) * 2 - 1, y = ny - 0.02 * U - t * len, x = Lp(x0, x1, Sm(0, 0.5, t)) + u * w * (0.6 + 0.4 * Sm(0, 0.25, t)), f = Math.Sin(u * 5 + t * 2) * 0.0035 * U, e = 1 - t; bool up = y > chest;
                        M.Bone(CHEST, up ? 1 : 0.55).Bone(1, up ? 0 : 0.45).V(x, y, F(Js.Clamp(x, -0.19 * U, 0.19 * U), y) + z + f + 0.012 * U * (e * e * e), u * 0.3, 0, 1, u * w * 9, 1, y / U, 1, fringe && t > 0.93 ? (Math.Abs(((u * 9) % 1 + 1) % 1 - 0.5) > 0.24 ? 0.02 : -0.01) : 0.02);
                    }
                M.Grid(R, C, 0, false); return M.Done(c0, c1);
            }

            switch (id)
            {
                case "fejkendo":
                case "csipkekendo":
                    {
                        bool lace = id == "csipkekendo"; string fab = lace ? "csipke" : "selyem"; double Ed(double a) { double q = Aside(a), hl = H.Hairline(a) * 0.8; return q < 0.6 ? hl : Lp(hl, 2.6, Sm(0.6, 1.12, q)); }
                        o.Add(new Hat { g = Cap(Ed, (a, t) => { double q = Aside(a), th = Ed(a) * t, e = (q - 1.62) / 0.42, g = (th - 1.75) / 0.42; return 0.015 + 0.02 * Math.Exp(-(e * e) - g * g) + 0.012 * Sm(0.9, 1.6, q) * t + 0.014 * Sm(2, 3.1, q) * t; }, 34, 84, 0.0022), fab = fab });
                        o.Add(new Hat { g = Wrap(ny + 0.02 * U, 0.017 * U, 0.024 * U, 2), fab = fab }); o.Add(new Hat { g = Tail(0.02 * U, 0.05 * U, 0.3 * U, 0.05 * U, 0.012 * U, lace), fab = fab }); break;
                    }
                case "sal": o.Add(new Hat { g = Wrap(ny + 0.012 * U, 0.024 * U, 0.03 * U, 2), fab = "kotott" }); o.Add(new Hat { g = Tail(0.03 * U, 0.07 * U, 0.42 * U, 0.05 * U, 0.02 * U, true), fab = "kotott" }); break;
                case "kotott_sapka": { double h0 = H.Hairline(0) * 0.96; o.Add(new Hat { g = Cap(a => Lp(h0, 1.72, Sm(0.4, 2.2, Aside(a))), (a, t) => 0.026 + 0.012 * ((1 - t) * (1 - t)) + (t > 0.78 ? 0.006 * Sm(0.78, 0.83, t) : 0), 40, 84, 0, 0.21), fab = "kotott", rib = true }); break; }
                case "baseball":
                case "forditott_sapka":
                    {
                        int back = id == "forditott_sapka" ? -1 : 1; double h0 = H.Hairline(0) * 0.9; double E(double a) => Lp(h0, 1.45, Sm(0.5, 2.4, Aside(a))); o.Add(new Hat { g = Cap(E, (a, t) => 0.024 + 0.006 * (1 - t), 30, 72), fab = "pamut" });
                        const int R = 9, C = 25; var M = new Sewing.Mesher(2 * R * C, 2 * R * C * 6); for (int s = 0; s < 2; s++) { int at = M.Count; for (int i = 0; i < R; i++) for (int j = 0; j < C; j++) { double u = ((double)j / (C - 1)) * 2 - 1, a = u * 0.95 + (back < 0 ? Math.PI : 0), t = (double)i / (R - 1), l = 0.07 * k * Math.Sqrt(Math.Max(0, 1 - u * u * 0.98)) * t; var p = H.At(E((a + 6.28318) % 6.28318), a, 0.024 * k); M.Bone(HEAD, 1).V(p.x * (1 + 0.05 * t), p.y - l * 0.28 - s * 0.003 * k + 0.004 * k - 0.012 * k * u * u * t, p.z + l * back, 0, s != 0 ? -1 : 1, 0.2, u, 1, 0, 1, 1); } M.Grid(R, C, at, false); }
                        o.Add(new Hat { g = M.Done(c0, c1), fab = "pamut" }); break;
                    }
            }
            return o;
        }

        /// <summary>Presses the hair flat under scarves and caps so that it does not stick out of the cloth. Changes the positions of g only.</summary>
        public static void Flatten(MeshData g, HeadMap H, BodyShape S, IEnumerable<string> ids)
        {
            bool scarf = false, cap = false; foreach (string i in ids) { scarf |= FlatHair.Contains(i); cap |= i.EndsWith("sapka", StringComparison.Ordinal) || i == "baseball"; } if (!scarf && !cap) return;
            double k = S.head / 0.235, lim = scarf ? 0.009 * k : 0.017 * k, h0 = H.Hairline(0) * 0.92; var c = H.C; var p = g.P;
            for (int i = 0; i < p.Length; i += 3)
            {
                double x = p[i] - c.x, y = p[i + 1] - c.y, z = p[i + 2] - c.z, r = Math.Sqrt(x * x + y * y + z * z), th = Math.Acos(Js.Clamp(y / r, -1, 1)), az = Math.Atan2(x, z), e = scarf ? 9 : Lp(h0, 1.6, Sm(0.4, 2.3, Math.Abs(az))), f = 1 - Sm(e - 0.05, e + 0.35, th); if (f <= 0) continue;
                double R = H.Rad(Math.Min(2.6, th), az) + lim; if (r > R) { double m = Lp(r, R, f) / r; p[i] = (float)(c.x + x * m); p[i + 1] = (float)(c.y + y * m); p[i + 2] = (float)(c.z + z * m); }
            }
        }

        /// <summary>Hair bow on the upper back of the head.</summary>
        public static MeshData HairBow(BodyShape S, HeadMap H)
        {
            double k = S.head / 0.235; var p = H.At(0.85, Math.PI, 0.05 * k); var g = Bow(0, 0, 0, 0.042 * k, 2.3).Rotate(-0.35, 0, 0).Rotate(0, Math.PI, 0).Translate(p.x, p.y, p.z); int n = g.VertexCount;
            float[] si = new float[n * 4], sw = new float[n * 4]; for (int i = 0; i < si.Length; i++) si[i] = HEAD; for (int i = 0; i < n; i++) sw[i * 4] = 1; g.Set(Sewing.SkinIndex, si, 4); g.Set(Sewing.SkinWeight, sw, 4); return g;
        }
    }
}
