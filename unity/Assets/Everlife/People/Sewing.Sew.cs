using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Everlife.Geometry;

namespace Everlife.People
{
    public static partial class Sewing
    {
        /// <summary>p: positions; aF: place on the unrolled cloth (direction x/y, length in metres, part of the body); rib: knitted edge; alt: aF of the neighbouring part, for Unseam.</summary>
        public sealed class Sewn { public float[] p, aF, rib, alt, fold; }
        /// <summary>Switched on by looks that draw folds (Resources/Cloth/folds.bytes). Garments then get "aFold": room between cloth and body in metres, strength of the folds, 1 = mirrored folds, rounding of the outline.</summary>
        public static volatile bool Folds;
        /// <summary>No folds where two parts of the body meet: their places on the cloth do not fit together there.</summary>
        static void Still(Fine F, int[] idx, float[] aF, float[] fold)
        {
            var W = welds.GetValue(F, Weld); var still = new bool[F.n]; for (int i = 0; i + 2 < idx.Length; i += 3) { float a = aF[idx[i] * 4 + 3], b = aF[idx[i + 1] * 4 + 3], c = aF[idx[i + 2] * 4 + 3]; if (a != b || b != c) for (int k = 0; k < 3; k++) still[W[idx[i + k]]] = true; }
            for (int i = 0; i < F.n; i++) if (still[W[i]]) fold[i * 4 + 1] = 0;
        }

        static double Wn(double x, double y) => Math.Sin(x * 3.1 + Math.Sin(y * 2.3 + x) * 1.6) * 0.5 + Math.Sin(y * 4.7 + Math.Sin(x * 5.1) * 1.2) * 0.5;

        /// <summary>Axis of an arm or leg: two straight pieces.</summary>
        sealed class Limb
        {
            readonly double[] a = new double[6], d = new double[6], l = new double[2], u = new double[6], w = new double[6];
            public Limb(double[] p0, double[] p1, double[] p2, double sg)
            {
                for (int k = 0; k < 2; k++)
                {
                    double[] p = k == 0 ? p0 : p1, q = k == 0 ? p1 : p2; int o = k * 3; l[k] = Hyp(q[0] - p[0], q[1] - p[1], q[2] - p[2]); for (int i = 0; i < 3; i++) { a[o + i] = p[i]; d[o + i] = (q[i] - p[i]) / l[k]; }
                    // directions around the axis: u sideways (mirrored on the right), w to the front
                    var D = new V3(d[o], d[o + 1], d[o + 2]); var U = Unit(D.Cross(Math.Abs(D.z) > 0.95 ? new V3(0, 1, 0) : new V3(0, 0, 1))); var W = Unit(U.Cross(D)); u[o] = U.x * sg; u[o + 1] = U.y * sg; u[o + 2] = U.z * sg; w[o] = W.x; w[o + 1] = W.y; w[o + 2] = W.z;
                }
            }
            static V3 Unit(V3 v) { double n = v.Length; return n == 0 ? v : new V3(v.x / n, v.y / n, v.z / n); }
            /// <summary>Nearest point c on the axis; t runs 0…1…2 along it, s is the length in metres, k the piece.</summary>
            public void On(double x, double y, double z, out double t, out double s, out int seg, out double cx, out double cy, out double cz)
            {
                double bd = 9, acc = 0; t = s = cx = cy = cz = 0; seg = 0;
                for (int k = 0; k < 2; k++)
                {
                    int o = k * 3; double q = (x - a[o]) * d[o] + (y - a[o + 1]) * d[o + 1] + (z - a[o + 2]) * d[o + 2], g = k != 0 ? Math.Max(0, q) : Math.Max(-9, Math.Min(l[k], q)), X = a[o] + d[o] * g, Y = a[o + 1] + d[o + 1] * g, Z = a[o + 2] + d[o + 2] * g, D = Hyp(x - X, y - Y, z - Z);
                    if (D < bd - 1e-5) { bd = D; t = k + g / l[k]; s = acc + g; seg = k; cx = X; cy = Y; cz = Z; } acc += l[k];
                }
            }
            public double Side(int k, double x, double y, double z) => x * u[k * 3] + y * u[k * 3 + 1] + z * u[k * 3 + 2];
            public double Front(int k, double x, double y, double z) => x * w[k * 3] + y * w[k * 3 + 1] + z * w[k * 3 + 2];
        }

        /// <summary>Widens the mesh lying on the body into the garment. p is changed in place; n: the body's normals at the same vertices.</summary>
        public static Sewn Sew(SewnPart part, Fine F, float[] p, float[] n, BodyShape S, Body B)
        {
            var J = S.J; var c = part.cut; double U = S.height / 1.72, e0 = (part.ease ?? 0.004) * U; int N = F.n; float[] aF = new float[N * 4], rib = new float[N];
            if (!string.IsNullOrEmpty(c.shoe)) { SewShoe(c.shoe, F, p, n, J, U, e0, aF); return new Sewn { p = p, aF = aF, rib = rib }; }
            var alt = new float[N * 4]; var room = Folds ? new float[N * 4] : null; int turned = (int)(S.height * 1000) & 1; double loose = part.loose, cuff = part.rib, puff = part.puffer, wrinkle = part.wrinkle ?? 0, waist = part.waist, flare = part.flare, ribTight = part.ribTight ?? 0.7, hem0 = c.hem ?? 0, end = c.sleeve ?? 2, armCuff = part.cuff, legCuff = part.legCuff, crease = part.crease, @long = part.@long, legWrinkle = part.wrinkle ?? 0.0022;
            var H = Hang(B.R, B, J["chest"][1] + 0.14 * U, part.drop ?? 0.32); double s0 = part.sleeve != null ? part.sleeve[0] : e0 / U, s1 = part.sleeve != null ? part.sleeve[1] : e0 / U, s2 = part.sleeve != null ? part.sleeve[2] : e0 / U; var lg = part.leg; bool garbo = c.neck == "garbo", hasHem = c.hem.HasValue, hasLeg = c.leg.HasValue;
            Limb armL = new Limb(J["armL"], J["foreL"], J["handL"], 1), armR = new Limb(J["armR"], J["foreR"], J["handR"], -1), legL = new Limb(J["thighL"], J["shinL"], J["footL"], 1), legR = new Limb(J["thighR"], J["shinR"], J["footR"], -1);
            for (int i = 0; i < N; i++)
            {
                int a = i * 3, f = i * 4; double x = p[a], y = p[a + 1], z = p[a + 2], by = F.pos[a + 1], wa = 0, wl = 0, nx = n[a], ny = n[a + 1], nz = n[a + 2]; for (int k = 0; k < 4; k++) { int b = F.si[f + k]; double w = F.sw[f + k] / 255.0; if (b >= 7 && b <= 12) wa += w; else if (b >= 13) wl += w; }
                bool L = x >= 0; double sg = L ? 1 : -1, dx = 0, dy = 0, dz = 0, wt = Math.Max(0, 1 - wa - wl), f0, f1, f2, f3, g0, g1, g2, g3, rb0 = 0;
                { // trunk
                    double cz = ZAt(B, y), ox = x, oz = z - cz, r = Hyp(ox, oz); if (r == 0) r = 1e-4; double ang = Math.Atan2(ox, oz), up = Sm(4.75, 5.3, by), rb = cuff != 0 && hasHem ? Sm(hem0 + cuff, hem0 + cuff * 0.5, by) : 0, e = e0 * (1 - rb * ribTight);
                    if (garbo) e = Lp(e, 0.004 * U + (by > 5.55 ? 0.0055 * U * Math.Max(0, Math.Sin((by - 5.55) * 4.6)) : 0), Sm(5.2, 5.7, by));
                    double hg = At(H, B, ang, y), h1 = Math.Max(0, hg - r) * loose, tr = r + e + h1 * (1 - rb * 0.6); if (waist != 0) { double q0 = (by - 1.7) / 0.7; tr -= h1 * waist * Math.Exp(-(q0 * q0)); } if (flare != 0) tr += flare * U * Math.Pow(Sm(1.9, hem0, by), 1.3);
                    double fold = wrinkle != 0 ? wrinkle * U * Wn(ang * 2.2, by * 0.9) * (1 - up) : 0, q = puff != 0 ? puff * U * Math.Pow(Math.Abs(Math.Sin((by - hem0) * Math.PI / 0.92)), 0.6) : 0, rr = tr + fold + q - r, k = 1 - up;
                    dx += wt * ((ox / r) * rr * k + nx * (e + q) * up); dy += wt * ny * (e + q) * up; dz += wt * ((oz / r) * rr * k + nz * (e + q) * up); f0 = g0 = ox / r; f1 = g1 = oz / r; f2 = g2 = y; f3 = g3 = 0; rb0 = Math.Max(rb0, rb * wt);
                }
                if (wa > 0.01)
                {
                    var A = L ? armL : armR; A.On(x, y, z, out double t, out double s, out int seg, out double cx, out double cy, out double cz); double vx = x - cx, vy = y - cy, vz = z - cz, r = Hyp(vx, vy, vz); if (r == 0) r = 1e-4;
                    double rb = armCuff != 0 ? Sm(end - armCuff, end - armCuff * 0.6, t) : 0, prof = t < 1 ? Lp(s0, s1, Sm(0, 1, t)) : Lp(s1, s2, Sm(1, 1.75, t)), e = Lp(prof, 0.003, rb) * U;
                    if (wrinkle != 0) e += wrinkle * U * Wn(t * 5, Math.Atan2(vx, vz) * 1.5) * Sm(0.3, 0.8, t) * (1 - rb); if (puff != 0) e += puff * U * Math.Pow(Math.Abs(Math.Sin(t * 7.2)), 0.6) * (1 - rb);
                    double near = Sm(-0.05, 0.3, t); dx += wa * Lp(nx * e, (vx / r) * e, near); double ey = Lp(ny * e, (vy / r) * e, near); if (part.droop != 0) ey -= part.droop * U * Sm(0.4, end, t) * (vy < 0 ? 1 : 0.15); dy += wa * ey; dz += wa * Lp(nz * e, (vz / r) * e, near);
                    double h0 = A.Side(seg, vx, vy, vz) / r, h1 = A.Front(seg, vx, vy, vz) / r; if (wa > 0.5) { f0 = h0; f1 = h1; f2 = s; f3 = 2; } else { g0 = h0; g1 = h1; g2 = s; g3 = 2; } rb0 = Math.Max((float)rb0, rb * wa);
                }
                if (wl > 0.01)
                {
                    (L ? legL : legR).On(x, y, z, out double t, out double s, out int seg, out double cx, out double cy, out double cz); double vx = x - cx, vz = z - cz, r = Hyp(vx, vz); if (r == 0) r = 1e-4; double k = Sm(0.02, 0.4, t), R = r + e0 * 0.8, an = Math.Atan2(vx, vz);
                    if (lg != null) { double T = (t < 1 ? Lp(lg[0], lg[1], Sm(0.15, 1, t)) : Lp(lg[1], lg[2], Sm(1, 1.95, t))) * U; R = Math.Max(R, Lp(R, T, k * (0.86 + 0.14 * Sm(-0.6, 0.6, (vx * sg) / r)))); }
                    double cre = 0; if (crease != 0 && t > 0.12) { double q0 = an / 0.16, q1 = (Math.Abs(an) - Math.PI) / 0.16; cre = crease * U * (Math.Exp(-(q0 * q0)) + Math.Exp(-(q1 * q1))); }
                    double rb = legCuff != 0 ? Sm(legCuff + 0.05, legCuff, by) : 0, fold = lg != null ? legWrinkle * U * Wn(an * 1.7, t * 5) * k : 0, q = puff != 0 ? puff * 0.8 * U * Math.Pow(Math.Abs(Math.Sin(t * 8)), 0.6) : 0, e = R + cre + fold + q - r; if (rb != 0) e = Lp(e, 0.004 * U, rb);
                    double mx = x + (vx / r) * e; if (L ? mx < 0.0015 : mx > -0.0015) mx = sg * 0.0015; dx += wl * (mx - x); dz += wl * (vz / r) * e; if (@long != 0 && t > 1.6) dy -= wl * @long * U * Sm(1.6, 1.95, t);
                    if (hasLeg) { double h0 = (vx * sg) / r, h1 = vz / r; if (wl > 0.5) { f0 = h0; f1 = h1; f2 = y; f3 = 1; } else { g0 = h0; g1 = h1; g2 = y; g3 = 1; } } rb0 = Math.Max((float)rb0, rb * wl);
                }
                if (room != null) { double pure = f3 == 2 ? wa : f3 == 1 ? wl : hasLeg ? wt : 1 - wa; room[f] = (float)Hyp(dx, dy, dz); room[f + 1] = (float)(Sm(0.5, 0.95, pure) * (1 - 0.7 * rb0) * Math.Min(1.1, U)); room[f + 2] = (turned == 1) != (f3 != 0 && !L) ? 1 : 0; room[f + 3] = 1; }
                p[a] = (float)(p[a] + dx); p[a + 1] = (float)(p[a + 1] + dy); p[a + 2] = (float)(p[a + 2] + dz); rib[i] = (float)rb0; aF[f] = (float)f0; aF[f + 1] = (float)f1; aF[f + 2] = (float)(f2 / U); aF[f + 3] = (float)f3; alt[f] = (float)g0; alt[f + 1] = (float)g1; alt[f + 2] = (float)(g2 / U); alt[f + 3] = (float)g3;
            }
            if (room != null) Still(F, F.idx, aF, room); return new Sewn { p = p, aF = aF, rib = rib, alt = alt, fold = room };
        }

        static void SewShoe(string shoe, Fine F, float[] p, float[] n, Dictionary<string, double[]> J, double U, double e0, float[] aF)
        {
            double[] fl = J["footL"], fr = J["footR"];
            for (int i = 0; i < F.n; i++)
            {
                int a = i * 3; bool L = p[a] >= 0; var f = L ? fl : fr; double z = p[a + 2] - f[2], up = shoe == "belelt" ? Sm(-7.0, -6.35, F.pos[a + 1]) : 0, e = e0 * (1 + 0.12 * up); for (int d = 0; d < 3; d++) p[a + d] = (float)(p[a + d] + n[a + d] * e);
                double toe = Sm(0.1 * U, 0.215 * U, z); if (shoe == "hegyes") { double mid = f[0]; p[a] = (float)Lp(p[a], mid + (p[a] - mid) * 0.35 + (L ? 0.012 : -0.012) * U, toe * 0.8); p[a + 2] = (float)(p[a + 2] + toe * 0.028 * U); }
                if (p[a + 1] < 0.002) p[a + 1] = (float)0.002; aF[i * 4] = n[a]; aF[i * 4 + 1] = n[a + 2]; aF[i * 4 + 2] = (float)(p[a + 1] / U + z); aF[i * 4 + 3] = 1;
            }
        }

        /// <summary>Triangles on the border of two body parts get their place on the cloth from one of them: the vertices are doubled there. Changes g.</summary>
        public static void Unseam(MeshData g, float[] alt)
        {
            var F = g.Get("aF"); var ix = g.I; int n = F.Length / 4; int[] dup = null, o = null; var src = new List<int>(); var fv = new List<float>(); var t = new int[3]; var w = new float[3];
            for (int i = 0; i < ix.Length; i += 3)
            {
                for (int k = 0; k < 3; k++) { t[k] = ix[i + k]; w[k] = F[t[k] * 4 + 3]; } if (w[0] == w[1] && w[1] == w[2]) continue; float m = w[0] == w[1] || w[0] == w[2] ? w[0] : w[1];
                for (int k = 0; k < 3; k++)
                {
                    int v = t[k]; if (w[k] == m || alt[v * 4 + 3] != m) continue; if (dup == null) { dup = new int[n]; o = (int[])ix.Clone(); }
                    // like the original: the first part asked for decides, later triangles reuse the copy
                    if (dup[v] == 0) { dup[v] = n + src.Count; src.Add(v); fv.Add(alt[v * 4]); fv.Add(alt[v * 4 + 1]); fv.Add(alt[v * 4 + 2]); fv.Add(m); } o[i + k] = dup[v];
                }
            }
            if (src.Count == 0) return;
            float[] Grow(float[] a, int s, bool f) { if (a == null) return null; var b = new float[(n + src.Count) * s]; Array.Copy(a, b, n * s); for (int i = 0; i < src.Count; i++) for (int d = 0; d < s; d++) b[(n + i) * s + d] = f ? fv[i * 4 + d] : a[src[i] * s + d]; return b; }
            g.P = Grow(g.P, 3, false); g.N = Grow(g.N, 3, false); g.UV = Grow(g.UV, 2, false); foreach (var k in new List<string>(g.Extra.Keys)) { var a = g.Extra[k]; g.Set(k, Grow(a.data, a.size, k == "aF"), a.size); } g.I = o;
        }

        // Vertices that belong together at the seams of the base mesh, so shading stays continuous there. One table per Fine, shared by all threads.
        static readonly ConditionalWeakTable<Fine, int[]> welds = new ConditionalWeakTable<Fine, int[]>();
        static int[] Weld(Fine F)
        {
            var W = new int[F.n]; var m = new Dictionary<long, int>(F.n); long R(double v) => (long)Math.Floor(v * 2000 + 0.5) + (1 << 20);
            for (int i = 0; i < F.n; i++) { long k = (R(F.pos[i * 3]) << 42) | (R(F.pos[i * 3 + 1]) << 21) | R(F.pos[i * 3 + 2]); if (m.TryGetValue(k, out int v)) W[i] = v; else { m[k] = i; W[i] = i; } } return W;
        }
        /// <summary>Normals of the finished garment, smooth across the seams of the base mesh.</summary>
        public static float[] SmoothNormals(Fine F, float[] p, int[] idx)
        {
            var W = welds.GetValue(F, Weld); var o = new float[F.n * 3];
            for (int i = 0; i + 2 < idx.Length; i += 3)
            {
                int a = idx[i] * 3, b = idx[i + 1] * 3, c = idx[i + 2] * 3; double ux = (double)p[b] - p[a], uy = (double)p[b + 1] - p[a + 1], uz = (double)p[b + 2] - p[a + 2], vx = (double)p[c] - p[a], vy = (double)p[c + 1] - p[a + 1], vz = (double)p[c + 2] - p[a + 2], x = uy * vz - uz * vy, y = uz * vx - ux * vz, z = ux * vy - uy * vx;
                for (int k = 0; k < 3; k++) { int w = W[idx[i + k]] * 3; o[w] = (float)(o[w] + x); o[w + 1] = (float)(o[w + 1] + y); o[w + 2] = (float)(o[w + 2] + z); }
            }
            for (int i = 0; i < F.n; i++) { int w = W[i] * 3, j = i * 3; if (w == j) { double l = Hyp(o[w], o[w + 1], o[w + 2]); if (l == 0) l = 1; o[w] = (float)(o[w] / l); o[w + 1] = (float)(o[w + 1] / l); o[w + 2] = (float)(o[w + 2] / l); } else { o[j] = o[w]; o[j + 1] = o[w + 1]; o[j + 2] = o[w + 2]; } }
            return o;
        }
    }
}
