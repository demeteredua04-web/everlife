using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Everlife.Core;
using Everlife.Geometry;

namespace Everlife.People
{
    /// <summary>
    /// Simplified surface of the head and upper body that hair, hats and scarves lie on (hair.ts "HeadMap").
    /// Immutable after construction, so one map may be used by several threads. Angles: th = from the top of the head downwards,
    /// az = around the head, 0 = face, PI = nape, positive = the person's left (+x).
    /// </summary>
    public sealed class HeadMap
    {
        internal const int TH = 28, AZ = 48, LV = 26, LA = 40, N = 13380; internal const double TMAX = 2.72, TAU = Math.PI * 2;
        /// <summary>Distance from the surface (negative = inside) and the outward direction.</summary>
        public struct Hit { public double d; public V3 n; }

        /// <summary>Middle of the head.</summary>
        public readonly V3 C;
        /// <summary>Head size: 1 = 14.3 cm from the head joint to the top.</summary>
        public readonly double K;
        /// <summary>Height of the top of the head.</summary>
        public readonly double Top;
        readonly double cx, cy, cz; readonly float[] R = new float[TH * AZ], L = new float[LV * LA], Y = new float[LV], line = new float[AZ];

        // hairline: forehead, temple, above the ear, nape
        static readonly double[] KA = { 0, 0.35, 0.62, 0.86, 0.98, 1.1, 1.19, 1.3, 1.55, 1.7, 1.88, 2.12, 2.4, 2.75, 3.15 }, KY = { 0.4, 0.385, 0.3, 0.13, -0.04, -0.3, -0.26, -0.06, -0.08, -0.16, -0.45, -0.64, -0.75, -0.8, -0.8 };

        public HeadMap(BodyShape S)
        {
            var s = Rays.Get(); var P = S.P; double h = S.head / 1.43; var hj = S.J["head"]; K = S.head / 0.143; C = new V3(0, hj[1] + 0.55 * h, hj[2] - 0.14 * h); cx = 0; cy = C.y; cz = C.z; Top = hj[1] + S.head;
            // on the shaped head the sample points lie in slightly different directions: bring them back to the grid
            float[] Q = new float[TH * AZ], D = new float[TH * AZ * 3]; double px, py, pz;
            for (int i = 0; i < TH; i++) for (int j = 0; j < AZ; j++)
                {
                    int n = i * AZ + j; if (!s.Sph.At(P, n, out px, out py, out pz)) { Q[n] = i > 0 ? Q[n - AZ] : 0.09f; continue; }
                    double x = px - cx, y = py - cy, z = pz - cz, r = Math.Sqrt(x * x + y * y + z * z); Q[n] = (float)r; if (i < 24) { D[n * 3] = (float)(x / r - s.Sin[i] * s.AzSin[j]); D[n * 3 + 1] = (float)(y / r - s.Cos[i]); D[n * 3 + 2] = (float)(z / r - s.Sin[i] * s.AzCos[j]); }
                }
            Array.Copy(Q, R, Q.Length);
            for (int i = 0; i < TH; i++) for (int j = 0; j < AZ; j++) { int n = i * AZ + j; double x = s.Sin[i] * s.AzSin[j] - D[n * 3], y = s.Cos[i] - D[n * 3 + 1], z = s.Sin[i] * s.AzCos[j] - D[n * 3 + 2]; Q[n] = (float)Rad(Math.Acos(Js.Clamp(y / Math.Sqrt(x * x + y * y + z * z), -1, 1)), Math.Atan2(x, z)); }
            Array.Copy(Q, R, Q.Length);
            for (int i = 0; i < LV; i++)
            {
                double y = 0; int n = 0;
                for (int j = 0; j < LA; j++) { bool ok = s.Cyl.At(P, i * LA + j, out px, out py, out pz); if (ok) { y += py; n++; double z = pz - cz; L[i * LA + j] = (float)Math.Sqrt(px * px + z * z); } else L[i * LA + j] = i > 0 ? L[(i - 1) * LA + j] : 0.08f; }
                Y[i] = n > 0 ? (float)(y / n) : i > 0 ? (float)(Y[i - 1] - 0.029) : (float)cy;
            }
            // smoothed, so that hair does not fall into the hollow of chin and neck
            { var o = (float[])L.Clone(); for (int i = 1; i < LV - 1; i++) for (int j = 0; j < LA; j++) L[i * LA + j] = (float)Math.Max(o[i * LA + j], ((double)o[(i - 1) * LA + j] + o[(i + 1) * LA + j] + o[i * LA + (j + 1) % LA] + o[i * LA + (j + LA - 1) % LA]) / 4); }
            for (int j = 0; j < AZ; j++)
            {
                double a = (double)j / AZ * Math.PI * 2; if (a > Math.PI) a = Math.PI * 2 - a; int i = 0; while (i < KA.Length - 2 && KA[i + 1] < a) i++;
                double u = Js.Clamp((a - KA[i]) / (KA[i + 1] - KA[i])), y = Js.Lerp(KY[i], KY[i + 1], u * u * (3 - 2 * u)) * h * 1.02, th = 0.3; while (th < TMAX - 0.05 && Math.Cos(th) * Rad(th, a) > y) th += 0.02; line[j] = (float)th;
            }
        }

        /// <summary>Short fingerprint of the head and shoulders: while it stays the same, the hair does too.</summary>
        public string Sig()
        {
            var s = new StringBuilder(1200); var c = CultureInfo.InvariantCulture; for (int i = 0; i < TH; i += 3) for (int j = 0; j < AZ; j += 4) s.Append(((int)Js.Round(R[i * AZ + j] * 2500.0)).ToString(c)).Append(',');
            for (int i = 0; i < LV; i += 4) for (int j = 0; j < LA; j += 5) s.Append(((int)Js.Round(L[i * LA + j] * 700.0)).ToString(c)).Append(',');
            return s.Append(((int)Js.Round(Top * 2000)).ToString(c)).Append('|').Append(((int)Js.Round(C.z * 2000)).ToString(c)).ToString();
        }

        /// <summary>((az / 2PI) mod 1) * n, always in 0..n.</summary>
        static double Turn(double az, int n) { double t = az / TAU; if (t >= 1 || t <= -1) t -= Math.Truncate(t); t += 1; if (t >= 1) t -= 1; return t * n; }

        /// <summary>Distance of the surface from the middle of the head in the given direction.</summary>
        public double Rad(double th, double az)
        {
            double a = Turn(az, AZ), b = Js.Clamp(th / TMAX) * (TH - 1); int fa = (int)a, j = fa >= AZ ? fa - AZ : fa, i = Math.Min(TH - 2, (int)b), j2 = j + 1 == AZ ? 0 : j + 1, p = i * AZ, q = p + AZ; double u = a - fa, v = b - i;
            double r0 = R[p + j], r1 = R[q + j]; r0 += (R[p + j2] - r0) * u; r1 += (R[q + j2] - r1) * u; return r0 + (r1 - r0) * v;
        }
        /// <summary>Angle (th) at which the hair begins.</summary>
        public double Hairline(double az) { double a = Turn(az, AZ); int f = (int)a, j = f >= AZ ? f - AZ : f; double l = line[j]; return l + (line[j + 1 == AZ ? 0 : j + 1] - l) * (a - f); }
        /// <summary>Point on the head, off metres above the surface.</summary>
        public V3 At(double th, double az, double off = 0) { double r = Rad(th, az) + off, s = Math.Sin(th); return new V3(cx + r * s * Math.Sin(az), cy + r * Math.Cos(th), cz + r * s * Math.Cos(az)); }

        /// <summary>How far a point is from the surface, and which way is out.</summary>
        public Hit Dist(V3 p) { Hit h; h.d = Dist(p, out h.n); return h; }
        internal double Dist(in V3 p, out V3 n)
        {
            double x = p.x - cx, y = p.y - cy, z = p.z - cz, r;
            if (y >= 0) { r = Math.Sqrt(x * x + y * y + z * z); if (r == 0) r = 1e-6; n.x = x / r; n.y = y / r; n.z = z / r; return r - Rad(Math.Acos(Js.Clamp(n.y, -1, 1)), Math.Atan2(x, z)); }
            r = Math.Sqrt(x * x + z * z); if (r == 0) r = 1e-6; n.x = x / r; n.y = 0; n.z = z / r;
            double a = Turn(Math.Atan2(x, z), LA); int fa = (int)a, j = fa >= LA ? fa - LA : fa, j2 = j + 1 == LA ? 0 : j + 1, i = 0; while (i < LV - 2 && Y[i + 1] > p.y) i++;
            double u = a - fa, v = Js.Clamp((Y[i] - p.y) / Math.Max(1e-4, (double)Y[i] - Y[i + 1])); int o = i * LA, q = o + LA; double l0 = L[o + j], l1 = L[q + j]; l0 += (L[o + j2] - l0) * u; l1 += (L[q + j2] - l1) * u; return r - (l0 + (l1 - l0) * v);
        }
        /// <summary>Only the outward direction of Dist: much cheaper.</summary>
        internal void Out(in V3 p, out V3 n)
        {
            double x = p.x - cx, y = p.y - cy, z = p.z - cz, r = y >= 0 ? Math.Sqrt(x * x + y * y + z * z) : Math.Sqrt(x * x + z * z); if (r == 0) r = 1e-6; n.x = x / r; n.y = y >= 0 ? y / r : 0; n.z = z / r;
        }

        /// <summary>Which triangle of the base body each sample ray hits. The same for everybody, worked out once; later read back from the shaped body.</summary>
        internal sealed class Rays
        {
            internal sealed class Set
            {
                public readonly int[] T; public readonly float[] W; public Set(int n) { T = new int[n * 3]; W = new float[n * 3]; for (int i = 0; i < T.Length; i++) T[i] = -1; }
                public bool At(float[] P, int i, out double x, out double y, out double z)
                {
                    x = y = z = 0; i *= 3; if (T[i] < 0) return false; for (int k = 0; k < 3; k++) { int v = T[i + k] * 3; double w = W[i + k]; x += P[v] * w; y += P[v + 1] * w; z += P[v + 2] * w; } return true;
                }
            }
            public readonly Set Sph = new Set(TH * AZ), Cyl = new Set(LV * LA); public readonly double[] Sin = new double[TH], Cos = new double[TH], AzSin = new double[AZ], AzCos = new double[AZ];
            static readonly object gate = new object(); static volatile Rays one;
            public static Rays Get() { var r = one; if (r != null) return r; lock (gate) return one ?? (one = new Rays()); }

            Rays()
            {
                var B = PeopleData.I16("base"); var hj = PeopleData.Meta.joints["head"]; double CB = 0.55, CZ = -0.14; foreach (int v in hj) { CB += B[v * 3 + 1] / 1000.0 / hj.Length; CZ += B[v * 3 + 2] / 1000.0 / hj.Length; }
                var rv = PeopleData.U16("b.rv"); var ix = PeopleData.U16("b.idx"); var si = PeopleData.U8("si"); var sw = PeopleData.U8("sw"); List<int> head = new List<int>(), torso = new List<int>();
                for (int i = 0; i < ix.Length; i += 3)
                {
                    int a = rv[ix[i]], b = rv[ix[i + 1]], c = rv[ix[i + 2]], d = 0, m = -1; for (int k = 0; k < 4; k++) if (sw[a * 4 + k] > m) { m = sw[a * 4 + k]; d = si[a * 4 + k]; }
                    double y = B[a * 3 + 1] / 1000.0; if (Math.Abs((int)B[a * 3]) / 1000.0 > 0.76 && y > 6.6) continue; /* ear */ if (d == 3 || d == 4) { head.Add(a); head.Add(b); head.Add(c); } if (d < 7 && y < 7.6) { torso.Add(a); torso.Add(b); torso.Add(c); }
                }
                for (int i = 0; i < TH; i++) { double t = Math.Max(0.01, (double)i / (TH - 1) * TMAX); Sin[i] = Math.Sin(t); Cos[i] = Math.Cos(t); } for (int j = 0; j < AZ; j++) { double t = (double)j / AZ * Math.PI * 2; AzSin[j] = Math.Sin(t); AzCos[j] = Math.Cos(t); }
                var T = new Tris(B, head); var o = new V3(0, CB, CZ); T.Cones(o);
                for (int i = 0; i < TH; i++) for (int j = 0; j < AZ; j++) T.Cast(o, new V3(Sin[i] * AzSin[j], Cos[i], Sin[i] * AzCos[j]), Sph, i * AZ + j, true);
                T = new Tris(B, torso);
                for (int i = 0; i < LV; i++) { o = new V3(0, CB - 0.05 - i * 0.29, CZ - 0.12 * Math.Min(1, i / 5.0)); T.Slice(o.y); for (int j = 0; j < LA; j++) { double az = (double)j / LA * Math.PI * 2; T.Cast(o, new V3(Math.Sin(az), 0, Math.Cos(az)), Cyl, i * LA + j, false); } }
            }
        }

        /// <summary>Ray casting with quick rejection; gives the same triangle as testing all of them.</summary>
        sealed class Tris
        {
            readonly List<int> t; readonly V3[] a, e1, e2, dir; readonly double[] cos; readonly int[] use; int n;
            public Tris(short[] B, List<int> tris)
            {
                t = tris; n = tris.Count / 3; a = new V3[n]; e1 = new V3[n]; e2 = new V3[n]; dir = new V3[n]; cos = new double[n]; use = new int[n];
                for (int i = 0; i < n; i++) { int p = t[i * 3] * 3, q = t[i * 3 + 1] * 3, r = t[i * 3 + 2] * 3; a[i] = new V3(B[p] / 1000.0, B[p + 1] / 1000.0, B[p + 2] / 1000.0); e1[i] = new V3((B[q] - B[p]) / 1000.0, (B[q + 1] - B[p + 1]) / 1000.0, (B[q + 2] - B[p + 2]) / 1000.0); e2[i] = new V3((B[r] - B[p]) / 1000.0, (B[r + 1] - B[p + 1]) / 1000.0, (B[r + 2] - B[p + 2]) / 1000.0); use[i] = i; }
            }
            /// <summary>For rays from one point: the cone (either way) that holds each triangle.</summary>
            public void Cones(V3 o)
            {
                for (int i = 0; i < n; i++) { V3 p = a[i] - o, q = p + e1[i], r = p + e2[i]; double size = Math.Max(e1[i].Length, e2[i].Length), min = Math.Min(p.Length, Math.Min(q.Length, r.Length)) - size; p = p.Normalized; q = q.Normalized; r = r.Normalized; dir[i] = (p + q + r).Normalized; cos[i] = min < 0.05 ? -2 : Math.Min(dir[i].Dot(p), Math.Min(dir[i].Dot(q), dir[i].Dot(r))) - 0.003; if (cos[i] < 0.05) cos[i] = -2; }
            }
            /// <summary>For level rays: only the triangles at that height.</summary>
            public void Slice(double y) { n = 0; for (int i = 0; i < a.Length; i++) { double y1 = a[i].y + e1[i].y, y2 = a[i].y + e2[i].y, lo = Math.Min(a[i].y, Math.Min(y1, y2)), hi = Math.Max(a[i].y, Math.Max(y1, y2)), m = (hi - lo) * 0.01 + 1e-4; if (y >= lo - m && y <= hi + m) use[n++] = i; } }
            public void Cast(V3 o, V3 d, Rays.Set to, int at, bool cones)
            {
                double best = -1; at *= 3;
                for (int z = 0; z < n; z++)
                {
                    int i = use[z]; if (cones && Math.Abs(d.x * dir[i].x + d.y * dir[i].y + d.z * dir[i].z) < cos[i]) continue; V3 f = e1[i], g = e2[i]; double hx = d.y * g.z - d.z * g.y, hy = d.z * g.x - d.x * g.z, hz = d.x * g.y - d.y * g.x, q = f.x * hx + f.y * hy + f.z * hz; if (Math.Abs(q) < 1e-9) continue;
                    double sx = o.x - a[i].x, sy = o.y - a[i].y, sz = o.z - a[i].z, u = (sx * hx + sy * hy + sz * hz) / q; if (u < -1e-3 || u > 1.001) continue;
                    double rx = sy * f.z - sz * f.y, ry = sz * f.x - sx * f.z, rz = sx * f.y - sy * f.x, v = (d.x * rx + d.y * ry + d.z * rz) / q; if (v < -1e-3 || u + v > 1.001) continue;
                    double k = (g.x * rx + g.y * ry + g.z * rz) / q; if (k > best) { best = k; to.T[at] = t[i * 3]; to.T[at + 1] = t[i * 3 + 1]; to.T[at + 2] = t[i * 3 + 2]; to.W[at] = (float)(1 - u - v); to.W[at + 1] = (float)u; to.W[at + 2] = (float)v; }
                }
            }
        }
    }
}
