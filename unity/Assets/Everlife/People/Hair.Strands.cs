using System;
using System.Collections.Generic;
using Everlife.Core;
using Everlife.Geometry;

namespace Everlife.People
{
    public static partial class HairMaker
    {
        /// <summary>Same numbers as Js.Rng (mulberry32), without a delegate call per number.</summary>
        struct Rand
        {
            uint a; public Rand(uint seed) { a = seed; }
            public double Next() { unchecked { a += 0x6d2b79f5; uint t = a; t = (t ^ (t >> 15)) * (t | 1); t ^= t + (t ^ (t >> 7)) * (t | 61); return (t ^ (t >> 14)) / 4294967296.0; } }
        }
        /// <summary>Points of a lock; keeps its array when reused.</summary>
        sealed class Path
        {
            public V3[] p = new V3[64]; public int n; public void Clear() => n = 0;
            public void Add(V3 v) { if (n == p.Length) Array.Resize(ref p, n * 2); p[n++] = v; }
            public void Size(int m) { if (m > p.Length) Array.Resize(ref p, Math.Max(m, p.Length * 2)); n = m; }
            public void Reverse() => Array.Reverse(p, 0, n);
        }
        /// <summary>Columns of the hair picture: dense, medium, sparse, a few hairs, and the base that lies on the scalp.</summary>
        enum Kind { Tomott, Kozepes, Ritkas, Szal }
        struct LockO
        {
            public double bulge, tip, root, shade, v1; public bool hi, hasOut; public V3 dir; public Kind kind;
            public static readonly LockO Std = new LockO { bulge = 0.2, tip = 0.5, root = 0.55, shade = 1, v1 = 1 };
            public LockO Out(V3 d) { var o = this; o.dir = d; o.hasOut = true; return o; }
        }

        /// <summary>Which way the hair is combed. Original: small functions; here a name plus parameters, so that a lock costs no memory.</summary>
        enum Comb { Fixed, Style, Mess, Tie, TieShaky, Parting, Frame, SideBang, Curtain, Loose }
        struct Grow
        {
            /// <summary>Starts this much above the scalp.</summary>
            public double Base;
            /// <summary>Length, or (HasY) grows down to height Y.</summary>
            public double L, Y; public bool HasL, HasY;
            /// <summary>Pull downwards after length l: smooth(G0, G1, l) * G; constant G if G1 is 0.</summary>
            public double G0, G1, G; public double Off, Wave, WaveLen, Curl, End, Ph, Lift, Step, Stiff; public bool Face, Free; public Comb Comb; public V3 Dir; public double A, B;
            public static Grow New(Comb c, double off) => new Grow { Comb = c, Off = off, Step = 0.019, Stiff = 0.9 };
            public void Down(double y) { Y = y; HasY = true; } public void Long(double l) { L = l; HasL = true; } public void Grav(double g0, double g1, double g) { G0 = g0; G1 = g1; G = g; }
        }

        static V3 Mad(in V3 a, in V3 b, double k) { V3 r; r.x = a.x + b.x * k; r.y = a.y + b.y * k; r.z = a.z + b.z * k; return r; }
        static V3 Nor(in V3 a) { double l = Math.Sqrt(a.x * a.x + a.y * a.y + a.z * a.z); if (l == 0) return a; V3 r; r.x = a.x / l; r.y = a.y / l; r.z = a.z / l; return r; }
        static V3 Nor(double x, double y, double z) => Nor(new V3(x, y, z));
        static V3 Crs(in V3 a, in V3 b) { V3 r; r.x = a.y * b.z - a.z * b.y; r.y = a.z * b.x - a.x * b.z; r.z = a.x * b.y - a.y * b.x; return r; }
        /// <summary>n without its part along t, unit length.</summary>
        static V3 Across(in V3 n, in V3 t) => Nor(Mad(n, t, -(n.x * t.x + n.y * t.y + n.z * t.z)));
        static double Dist(in V3 a, in V3 b) { double x = a.x - b.x, y = a.y - b.y, z = a.z - b.z; return Math.Sqrt(x * x + y * y + z * z); }
        static double Lerp(double a, double b, double t) => a + (b - a) * t;
        static double Smooth(double a, double b, double v) { double t = (v - a) / (b - a); if (t <= 0) return 0; if (t >= 1) return 1; return t * t * (3 - 2 * t); }
        /// <summary>#rrggbb to linear colour, as THREE.Color.</summary>
        internal static V3 Lin(string h) { Js.HexToRgb(h, out int r, out int g, out int b); return new V3(Lin(r), Lin(g), Lin(b)); }
        static double Lin(int v) { double c = v / 255.0; return c < 0.04045 ? c * 0.0773993808 : Math.Pow(c * 0.9478672986 + 0.0521327014, 2.4); }

        /// <summary>Collects the locks of one hairdo. All arrays grow and are kept for the next person.</summary>
        sealed partial class Builder
        {
            float[] P = new float[3 << 15], N = new float[3 << 15], C = new float[3 << 15], UV = new float[2 << 15]; byte[] W = new byte[1 << 15]; int[] I = new int[3 << 16]; int nv, ni;
            readonly Path a = new Path(), b = new Path(), c = new Path(), tuft = new Path(), work = new Path(); double[] len = new double[64];
            HeadMap M; double k, cy, cz, y0, y1; V3 mid; Rand r;
            // colour
            enum Paint { Plain, Melir, Ombre } Paint paint; V3 c1, c2; bool byLength; double omTop, omLow;

            public void Begin(HeadMap map, BodyShape S, bool tied) { M = map; k = M.K; mid = M.C; real = false; cy = mid.y; cz = mid.z; r = new Rand(77); nv = ni = 0; y1 = S.J["head"][1] - 0.005; y0 = S.J["neck"][1] - (tied ? 0.2 : 0.07); paint = Paint.Plain; }
            V3 Col(double y, double s, bool hi)
            {
                if (paint == Paint.Plain) return c1; if (paint == Paint.Melir) return hi ? V3.Lerp(c1, c2, 0.35 + 0.45 * Smooth(0, 0.6, s)) : c1;
                return V3.Lerp(c1, c2, byLength ? Smooth(0.25, 0.95, s) : Smooth(omTop, omLow, y));
            }
            void Room(int v, int i)
            {
                if (nv + v > W.Length) { int m = Math.Max(nv + v, W.Length * 2); Array.Resize(ref P, m * 3); Array.Resize(ref N, m * 3); Array.Resize(ref C, m * 3); Array.Resize(ref UV, m * 2); Array.Resize(ref W, m); }
                if (ni + i > I.Length) Array.Resize(ref I, Math.Max(ni + i, I.Length * 2));
            }
            void Vert(in V3 p, in V3 n, double u, double v, in V3 col, double k)
            {
                int i = nv * 3; P[i] = (float)p.x; P[i + 1] = (float)p.y; P[i + 2] = (float)p.z; N[i] = (float)n.x; N[i + 1] = (float)n.y; N[i + 2] = (float)n.z; C[i] = (float)(col.x * k); C[i + 1] = (float)(col.y * k); C[i + 2] = (float)(col.z * k);
                UV[nv * 2] = (float)u; UV[nv * 2 + 1] = (float)v; W[nv++] = (byte)Js.Round(255 * Smooth(y0, y1, p.y));
            }
            void Tri(int a, int b, int c) { I[ni] = a; I[ni + 1] = b; I[ni + 2] = c; ni += 3; }

            /// <summary>A soft lock of hairs along the given points.</summary>
            void Lock(Path path, double w, in LockO o)
            {
                if (real) { RealLock(path, w, o); return; } int m = path.n; if (m < 3) return; var p = path.p; int cols = o.kind == Kind.Tomott ? 4 : 3, cell = o.kind == Kind.Szal ? 6 : (int)o.kind * 2 + 1; if (r.Next() < 0.5 && o.kind != Kind.Szal) cell--; bool flip = r.Next() < 0.5; int st = nv; double B = o.bulge, L = 0;
                if (len.Length < m) len = new double[Math.Max(m, len.Length * 2)]; len[0] = 0; for (int i = 1; i < m; i++) len[i] = L += Dist(p[i], p[i - 1]); if (L < 1e-5) return; Room(m * cols, (m - 1) * (cols - 1) * 6); V3 pn = default;
                for (int i = 0; i < m; i++)
                {
                    double s = len[i] / L; V3 q = p[i], t = Nor(p[i < m - 1 ? i + 1 : i] - p[i > 0 ? i - 1 : 0]), n; if (o.hasOut) n = o.dir; else M.Out(q, out n); n = Across(n, t); if (i > 0) n = Nor(Mad(n, pn, 1.2)); n = Across(n, t); pn = n; V3 b = Nor(Crs(t, n));
                    double ww = w * Lerp(o.root, 1, Smooth(0, 0.18, s)) * (1 - (1 - o.tip) * Smooth(0.55, 1, s)); V3 rad = Nor(q.x - mid.x, (q.y - cy) * 0.4, q.z - cz);
                    double sh = o.shade * Lerp(0.62, 1, Smooth(0, 0.2, s)) * Lerp(1, 1.1, Smooth(0.6, 1, s)); V3 cc = Col(q.y, s, o.hi);
                    for (int j = 0; j < cols; j++) { double u = (double)j / (cols - 1) * 2 - 1, h = (1 - u * u) * ww * B - ww * B * 0.45, f = u * ww * 0.5, g = u * 0.6; V3 pos, nn; pos.x = q.x + b.x * f + n.x * h; pos.y = q.y + b.y * f + n.y * h; pos.z = q.z + b.z * f + n.z * h; nn.x = n.x + b.x * g + rad.x * 0.5; nn.y = n.y + b.y * g + rad.y * 0.5; nn.z = n.z + b.z * g + rad.z * 0.5; Vert(pos, Nor(nn), (cell + 0.5 + (flip ? -u : u) * 0.49) / 8, s * o.v1, cc, sh); }
                }
                for (int i = 0; i < m - 1; i++) for (int j = 0; j < cols - 1; j++) { int a = st + i * cols + j, b = a + cols; Tri(a, a + 1, b); Tri(a + 1, b + 1, b); }
            }
            /// <summary>The same points moved sideways and up, for the loose layers of a tuft.</summary>
            Path Shifted(Path path, double lat, double up, in LockO o)
            {
                int m = path.n; var p = path.p; tuft.Size(m);
                for (int i = 0; i < m; i++) { V3 t = Nor(p[i < m - 1 ? i + 1 : i] - p[i > 0 ? i - 1 : 0]), n; if (o.hasOut) n = o.dir; else M.Out(p[i], out n); n = Across(n, t); double s = (double)i / (m - 1); tuft.p[i] = Mad(Mad(p[i], Crs(t, n), lat * Lerp(0.6, 1.25, s)), n, up * Smooth(0, 0.35, s)); }
                return tuft;
            }
            /// <summary>A lock in several layers: dense base, looser hairs above, stray hairs at the edge.</summary>
            void Tuft(Path p, double w, in LockO o, double air = 1)
            {
                if (real) { Bundle(p, w, o, air); return; } bool hs = o.hi; var q = o; q.hi = false; q.kind = Kind.Tomott; Lock(p, w, q); q.hi = hs;
                if (hs || r.Next() < 0.8) { double lat = (r.Next() - 0.5) * w * 0.9, up = (0.0012 + r.Next() * 0.0016) * k * air; Shifted(p, lat, up, o); q.kind = Kind.Kozepes; q.shade = o.shade * (0.94 + r.Next() * 0.16); Lock(tuft, w * (hs ? 0.6 : 0.85), q); }
                if (hs || r.Next() < 0.4) { double lat = (r.Next() - 0.5) * w * 1.4, up = (0.002 + r.Next() * 0.004) * k * air; Shifted(p, lat, up, o); q.kind = r.Next() < 0.6 ? Kind.Ritkas : Kind.Szal; q.shade = o.shade * 1.05; Lock(tuft, w * 0.8, q); }
            }
            const int Ring9 = 9; static readonly double[] RCos = Table(Math.Cos), RSin = Table(Math.Sin); static double[] Table(Func<double, double> f) { var t = new double[Ring9 + 1]; for (int q = 0; q <= Ring9; q++) t[q] = f((double)q / Ring9 * Math.PI * 2); return t; }
            /// <summary>Round, thick strand: for braids, buns, bands. radius: by place along it (0..1).</summary>
            void Tube(Path path, Func<double, double> radius, double shade = 1, bool hi = false, V3? color = null)
            {
                if (real) { RealTube(path, radius, shade, hi, color); return; } int m = path.n, st = nv; var p = path.p; Room(m * (Ring9 + 1), (m - 1) * Ring9 * 6); V3 dir = new V3(0.2, 0.1, 1);
                for (int i = 0; i < m; i++)
                {
                    double s = (double)i / (m - 1), rr = radius(s), v = 0.1 + 0.5 * Math.Abs(s * m / 12 % 2 - 1); V3 t = Nor(p[i < m - 1 ? i + 1 : i] - p[i > 0 ? i - 1 : 0]), n = Across(dir, t), b = Crs(t, n), cc = color ?? Col(p[i].y, s, hi); dir = n;
                    for (int q = 0; q <= Ring9; q++) { V3 d = Mad(n * RCos[q], b, RSin[q]); Vert(Mad(p[i], d, rr), d, (7.04 + 0.92 * Math.Abs((double)q / Ring9 * 2 % 2 - 1)) / 8, v, cc, shade); }
                }
                for (int i = 0; i < m - 1; i++) for (int q = 0; q < Ring9; q++) { int a = st + i * (Ring9 + 1) + q, b = a + Ring9 + 1; Tri(a, a + 1, b); Tri(a + 1, b + 1, b); }
            }
            /// <summary>The base on the scalp: without it the head would show between the locks.</summary>
            void Cap(double off, double front, double fade, double edge)
            {
                if (real) { RealCap(off, front, edge); return; } const int A = 64, R = 16; int st = nv; Room((A + 1) * (R + 1), A * R * 6);
                for (int i = 0; i <= R; i++) for (int j = 0; j <= A; j++)
                    {
                        double az = (double)j / A * Math.PI * 2, u = (double)i / R, th = u * (M.Hairline(az) + edge), ed = 1 - Smooth(0.55, 1, u), ca = Math.Cos(az), f = ca > 0.2 ? Lerp(1, front, Smooth(0.2, 0.9, ca) * Smooth(0.3, 0.9, u)) : 1;
                        V3 p = M.At(Math.Max(0.001, th), az, (0.0021 + 0.0045 * Smooth(1.7, 2.3, th)) * k + off * ed * f); Vert(p, Nor(p - mid), (7.02 + 0.96 * Math.Abs(j / 4.0 % 2 - 1)) / 8, u < fade ? 0.02 + u / fade * 0.576 : Lerp(0.596, 1.0, (u - fade) / (1 - fade)), Col(p.y, 0.05, false), 0.62);
                    }
                for (int i = 0; i < R; i++) for (int j = 0; j < A; j++) { int a = st + i * (A + 1) + j, b = a + A + 1; Tri(a, b, a + 1); Tri(a + 1, b, b + 1); }
            }
            public MeshData Finish()
            {
                var g = new MeshData { P = new float[nv * 3], N = new float[nv * 3], UV = new float[nv * 2], I = new int[ni], Material = Material }; float[] col = new float[nv * 3], si = new float[nv * 4], sw = new float[nv * 4]; Array.Copy(P, g.P, nv * 3); Array.Copy(N, g.N, nv * 3); Array.Copy(UV, g.UV, nv * 2); Array.Copy(I, g.I, ni); Array.Copy(C, col, nv * 3);
                for (int i = 0; i < nv; i++) { si[i * 4] = 4; si[i * 4 + 1] = 2; sw[i * 4] = W[i] / 255f; sw[i * 4 + 1] = (255 - W[i]) / 255f; } g.Set("color", col, 3); g.Set("si", si, 4); g.Set("sw", sw, 4); return g;
            }

            /// <summary>The path of a lock from its root: starts in the combing direction, then falls, and never enters the head or the shoulders. The result is valid until the next call.</summary>
            Path Growing(V3 root, in Grow o)
            {
                double h = o.Step * k, l = 0, max = o.HasL ? o.L : 1.3 * k, fy = cy + 0.028 * k; var P = a; P.Clear(); P.Add(root); V3 p = root, d = Nor(Flow(o, root, root));
                for (int i = 0; i < 60; i++)
                {
                    if (o.HasY ? p.y <= o.Y || l > max : l >= max - 1e-4) break; double st = o.HasY ? h : Math.Min(h, max - l), gr = o.G1 == 0 ? o.G : Smooth(o.G0, o.G1, l) * o.G; V3 f = Flow(o, p, root), t; t.x = f.x * (1 - gr) + d.x * o.Stiff; t.y = f.y * (1 - gr) - gr + d.y * o.Stiff; t.z = f.z * (1 - gr) + d.z * o.Stiff; d = Nor(t); V3 q = Mad(p, d, st);
                    double sd = M.Dist(q, out V3 sn), want = o.Base + o.Off * (1 - Math.Exp(-(l + st) / (0.022 * k))); if (o.Lift != 0) { double e = l - 0.03 * k; want += o.Lift * Math.Exp(-(e * e) / (0.0009 * k * k)); }
                    double over = want + (0.014 + 0.013 * Smooth(0, -0.6, sn.z)) * Smooth(cy - 0.1 * k, cy - 0.19 * k, q.y); if (sd < over) q = Mad(q, sn, over - sd); else if (!o.Free && q.y > cy - 0.015 * k && sd > over * 1.15) q = Mad(q, sn, (over - sd) * 0.6);
                    if (!o.Face && q.y < fy + 0.028 * k && q.z > cz)
                    { // keep the face free
                        double lim = Lerp(0.62, 0.98, Smooth(fy + 0.028 * k, fy - 0.03 * k, q.y)) - 0.3 * Smooth(cy - 0.12 * k, cy - 0.2 * k, q.y), x = q.x - mid.x, z = q.z - cz, az = Math.Atan2(x, z);
                        if (Math.Abs(az) < lim) { double rr = Math.Sqrt(x * x + z * z), an = Math.Sign(x != 0 ? x : root.x != 0 ? root.x : 1) * Lerp(Math.Abs(az), lim, 0.55); q = new V3(mid.x + Math.Sin(an) * rr, q.y, cz + Math.Cos(an) * rr); }
                    }
                    d = Nor(Mad(q - p, d, 0.004)); P.Add(q); l += st; p = q;
                }
                for (int e = 0; e < 2; e++) for (int i = 1; i < P.n - 1; i++) { V3 u = P.p[i - 1], v = P.p[i + 1], w = P.p[i]; P.p[i] = new V3(w.x * 0.5 + (u.x + v.x) * 0.25, w.y * 0.5 + (u.y + v.y) * 0.25, w.z * 0.5 + (u.z + v.z) * 0.25); }
                bool wave = o.WaveLen != 0, curl = o.Curl != 0; if (real) { curls = o; grown = P; wave = curl = false; } /* every sheet curls by itself, see Lay */ if (!wave && !curl && o.End == 0) return P;
                if (curl || wave)
                { // curls need more points
                    double sp = curl ? o.Curl * k * 0.95 : o.WaveLen * k / 11; b.Clear(); b.Add(P.p[0]);
                    for (int i = 1; i < P.n; i++) { V3 u = P.p[i - 1], v = P.p[i]; int n = (int)Math.Max(1, Js.Round(Dist(v, u) / sp)); for (int j = 1; j <= n; j++) b.Add(V3.Lerp(u, v, (double)j / n)); } P = b;
                }
                // wave, curls, tips bending in or out
                int m = P.n; double s = 0; c.Size(m); if (m > 0) c.p[0] = P.p[0];
                for (int i = 1; i < m; i++)
                {
                    V3 q = P.p[i]; s += Dist(q, P.p[i - 1]); V3 t = Nor(P.p[i < m - 1 ? i + 1 : i] - P.p[i - 1]), n; M.Out(q, out n); n = Across(n, t); V3 bb = Crs(t, n);
                    if (wave) { double am = o.Wave * k * Smooth(0.03 * k, 0.12 * k, s), w = s / (o.WaveLen * k) * Math.PI * 2 + o.Ph; q = Mad(Mad(q, bb, Math.Sin(w) * am), n, (Math.Cos(w) + 0.6) * am * 0.55); }
                    if (curl) { double am = o.Curl * k * Smooth(0, 0.05 * k, s), w = s / (o.Curl * 6.2 * k) * Math.PI * 2 + o.Ph; q = Mad(Mad(q, bb, Math.Sin(w) * am), n, (Math.Cos(w) + 1) * am); }
                    if (o.End != 0) { double e = Smooth(0.6, 1, (double)i / (m - 1)); if (e > 0) q = Mad(q, n, o.End * k * Math.Pow(e, 1.5)); }
                    double ed = M.Dist(q, out V3 en), lim = 0.003 + 0.011 * Smooth(cy - 0.12 * k, cy - 0.2 * k, q.y); if (ed < lim) q = Mad(q, en, lim - ed); c.p[i] = q;
                }
                if (real) grown = c; return c;
            }
        }
    }
}
