using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Everlife.Geometry;
using Everlife.People;

namespace Everlife.Unity
{
    /// <summary>
    /// Puts right two faults that the original meshes have, for every look, before a mesh goes to the graphics card (worker thread):
    ///   brows   the strip is crumpled by up to 4 mm, stands off the skin and dives into it at its edge, where the skin cut the hairs off in a zigzag. Now it is smooth, lies on the skin and moves with it.
    ///   eyes    a few points of the iris have a wrong place on the picture, which gave the pupil a notch.
    /// </summary>
    static class SkinFit
    {
        const double Above = 0.0007; // metres between skin and brow; the depth offset of the material does the rest
        static readonly ConditionalWeakTable<MeshData, object> fitted = new ConditionalWeakTable<MeshData, object>();
        /// <summary>Marks the mesh of the full beard for Beard.shader, whose material is the same for all beards: aF.x = 1.</summary>
        public static void Beard(Person p) { foreach (var x in p.parts) { var m = x.mesh; if (m == null || x.material == null || !x.material.StartsWith("festett|szakall_teljes|", StringComparison.Ordinal)) continue; lock (m) { if (m.Get("aF") != null) continue; var f = new float[m.VertexCount * 4]; for (int i = 0; i < f.Length; i += 4) f[i] = 1; m.Set("aF", f, 4); } } }
        public static void Brows(Person p)
        {
            foreach (var x in p.parts)
            {
                var m = x.mesh; if (m == null || x.material == null || !x.material.StartsWith("festett|", StringComparison.Ordinal) || !x.material.Contains("|szor|")) continue;
                lock (m) { if (fitted.TryGetValue(m, out _)) continue; fitted.Add(m, m); Lay(p, x, m); }
            }
        }
        static void Lay(Person p, PersonPart brow, MeshData m)
        {
            var S = p.shape.P; var ix = PeopleData.U16("b.idx"); var rv = PeopleData.U16("b.rv"); int n = m.VertexCount; if (n == 0) return; double x0 = 9, x1 = -9, y0 = 9, y1 = -9, z0 = 9; const double Edge = 0.015;
            for (int i = 0; i < n; i++) { x0 = Math.Min(x0, m.P[i * 3]); x1 = Math.Max(x1, m.P[i * 3]); y0 = Math.Min(y0, m.P[i * 3 + 1]); y1 = Math.Max(y1, m.P[i * 3 + 1]); z0 = Math.Min(z0, m.P[i * 3 + 2]); }
            var near = new List<int>(); var N = new Dictionary<int, double[]>(); // skin around the brows, normals by points (seams of the picture do not count)
            for (int t = 0; t + 2 < ix.Length; t += 3)
            {
                int a = rv[ix[t]], b = rv[ix[t + 1]], c = rv[ix[t + 2]]; if (a >= Shaping.Body || b >= Shaping.Body || c >= Shaping.Body) continue; double x = S[a * 3], y = S[a * 3 + 1]; if (x < x0 - Edge || x > x1 + Edge || y < y0 - Edge || y > y1 + Edge || S[a * 3 + 2] < z0 - Edge) continue; near.Add(a); near.Add(b); near.Add(c);
                double ex = S[b * 3] - S[a * 3], ey = S[b * 3 + 1] - S[a * 3 + 1], ez = S[b * 3 + 2] - S[a * 3 + 2], fx = S[c * 3] - S[a * 3], fy = S[c * 3 + 1] - S[a * 3 + 1], fz = S[c * 3 + 2] - S[a * 3 + 2], u = ey * fz - ez * fy, v = ez * fx - ex * fz, w = ex * fy - ey * fx; foreach (int k in new[] { a, b, c }) { if (!N.TryGetValue(k, out var s)) N[k] = s = new double[3]; s[0] += u; s[1] += v; s[2] += w; }
            }
            if (near.Count == 0) return; var P = Smooth(m); var under = new int[n * 3]; var share = new double[n * 2]; var normals = m.N != null ? (float[])m.N.Clone() : null; var at = new double[3];
            for (int i = 0; i < n; i++)
            {
                double best = 1e9, px = 0, py = 0, pz = 0, nx = 0, ny = 0, nz = 0, ox = P[i * 3], oy = P[i * 3 + 1], oz = P[i * 3 + 2]; under[i * 3] = -1;
                for (int t = 0; t < near.Count; t += 3)
                {
                    int a = near[t], b = near[t + 1], c = near[t + 2]; Nearest(S, a * 3, b * 3, c * 3, ox, oy, oz, at); double u = 1 - at[0] - at[1], x = S[a * 3] * u + S[b * 3] * at[0] + S[c * 3] * at[1], y = S[a * 3 + 1] * u + S[b * 3 + 1] * at[0] + S[c * 3 + 1] * at[1], z = S[a * 3 + 2] * u + S[b * 3 + 2] * at[0] + S[c * 3 + 2] * at[1], d = (x - ox) * (x - ox) + (y - oy) * (y - oy) + (z - oz) * (z - oz); if (d >= best) continue;
                    best = d; px = x; py = y; pz = z; under[i * 3] = a; under[i * 3 + 1] = b; under[i * 3 + 2] = c; share[i * 2] = at[0]; share[i * 2 + 1] = at[1]; var A = N[a]; var B = N[b]; var C = N[c]; double la = Len(A), lb = Len(B), lc = Len(C); nx = A[0] / la * u + B[0] / lb * at[0] + C[0] / lc * at[1]; ny = A[1] / la * u + B[1] / lb * at[0] + C[1] / lc * at[1]; nz = A[2] / la * u + B[2] / lb * at[0] + C[2] / lc * at[1];
                }
                double l = Math.Sqrt(nx * nx + ny * ny + nz * nz); if (best > 0.02 * 0.02 || l < 1e-6) continue; nx /= l; ny /= l; nz /= l; P[i * 3] = (float)(px + nx * Above); P[i * 3 + 1] = (float)(py + ny * Above); P[i * 3 + 2] = (float)(pz + nz * Above); if (normals != null) { normals[i * 3] = (float)nx; normals[i * 3 + 1] = (float)ny; normals[i * 3 + 2] = (float)nz; }
            }
            m.P = P; m.N = normals; var skin = p.parts.FirstOrDefault(x => x.material == "bor"); if (brow.morphs == null || skin?.morphs == null) return;
            // expressions: every point moves like the skin below it
            var first = new Dictionary<int, int>(); foreach (int k in under) if (k >= 0) first[k] = -1; for (int i = 0; i < rv.Length; i++) if (first.TryGetValue(rv[i], out int have) && have < 0) first[rv[i]] = i; var all = (float[][])brow.morphs.Clone();
            for (int k = 0; k < all.Length && k < skin.morphs.Length; k++)
            {
                var D = skin.morphs[k]; if (all[k] == null || D == null) continue; var o = (float[])all[k].Clone(); for (int i = 0; i < n; i++) { if (under[i * 3] < 0) continue; int a = first[under[i * 3]] * 3, b = first[under[i * 3 + 1]] * 3, c = first[under[i * 3 + 2]] * 3; if (Math.Max(a, Math.Max(b, c)) + 2 >= D.Length || a < 0 || b < 0 || c < 0) continue; for (int e = 0; e < 3; e++) o[i * 3 + e] = (float)(D[a + e] * (1 - share[i * 2] - share[i * 2 + 1]) + D[b + e] * share[i * 2] + D[c + e] * share[i * 2 + 1]); } all[k] = o;
            }
            brow.morphs = all;
        }
        /// <summary>For each brow the smooth surface that comes nearest to its points: fourth power along the brow, straight across it, by the places on the picture.</summary>
        static float[] Smooth(MeshData m)
        {
            var P = (float[])m.P.Clone(); if (m.UV == null) return P; const int K = 10; foreach (int side in new[] { -1, 1 })
            {
                var mine = Enumerable.Range(0, m.VertexCount).Where(i => m.P[i * 3] * side > 0).ToList(); if (mine.Count < 2 * K) continue; double u0 = mine.Min(i => m.UV[i * 2]), u1 = mine.Max(i => m.UV[i * 2]), v0 = mine.Min(i => m.UV[i * 2 + 1]), v1 = mine.Max(i => m.UV[i * 2 + 1]); if (u1 - u0 < 1e-4 || v1 - v0 < 1e-4) continue;
                var A = new double[K, K + 3]; var f = new double[K]; void At(int i) { double u = (m.UV[i * 2] - u0) / (u1 - u0) * 2 - 1, v = (m.UV[i * 2 + 1] - v0) / (v1 - v0) * 2 - 1, q = 1; for (int k = 0; k < 5; k++) { f[k] = q; f[k + 5] = q * v; q *= u; } }
                foreach (int i in mine) { At(i); for (int a = 0; a < K; a++) { for (int b = 0; b < K; b++) A[a, b] += f[a] * f[b]; for (int e = 0; e < 3; e++) A[a, K + e] += f[a] * m.P[i * 3 + e]; } } for (int a = 0; a < K; a++) A[a, a] += 1e-4 * mine.Count;
                for (int a = 0; a < K; a++) { int best = a; for (int b = a + 1; b < K; b++) if (Math.Abs(A[b, a]) > Math.Abs(A[best, a])) best = b; for (int c = 0; c < K + 3; c++) { double t = A[a, c]; A[a, c] = A[best, c]; A[best, c] = t; } if (Math.Abs(A[a, a]) < 1e-12) return P; for (int b = 0; b < K; b++) { if (b == a) continue; double k = A[b, a] / A[a, a]; if (k != 0) for (int c = a; c < K + 3; c++) A[b, c] -= k * A[a, c]; } }
                foreach (int i in mine) { At(i); for (int e = 0; e < 3; e++) { double s = 0; for (int a = 0; a < K; a++) s += f[a] * A[a, K + e] / A[a, a]; P[i * 3 + e] = (float)s; } }
            }
            return P;
        }
        static double Len(double[] v) => Math.Max(1e-12, Math.Sqrt(v[0] * v[0] + v[1] * v[1] + v[2] * v[2]));
        /// <summary>The point of a triangle that is nearest to o, as shares of b and c (Ericson, Real-Time Collision Detection 5.1.5).</summary>
        static void Nearest(float[] S, int a, int b, int c, double ox, double oy, double oz, double[] r)
        {
            double Dot(int i, int j, double x, double y, double z) => (S[i] - S[j]) * x + (S[i + 1] - S[j + 1]) * y + (S[i + 2] - S[j + 2]) * z; void Set(double v, double w) { r[0] = v; r[1] = w; }
            double d1 = Dot(b, a, ox - S[a], oy - S[a + 1], oz - S[a + 2]), d2 = Dot(c, a, ox - S[a], oy - S[a + 1], oz - S[a + 2]); if (d1 <= 0 && d2 <= 0) { Set(0, 0); return; } double d3 = Dot(b, a, ox - S[b], oy - S[b + 1], oz - S[b + 2]), d4 = Dot(c, a, ox - S[b], oy - S[b + 1], oz - S[b + 2]); if (d3 >= 0 && d4 <= d3) { Set(1, 0); return; }
            double vc = d1 * d4 - d3 * d2; if (vc <= 0 && d1 >= 0 && d3 <= 0) { Set(d1 / (d1 - d3), 0); return; } double d5 = Dot(b, a, ox - S[c], oy - S[c + 1], oz - S[c + 2]), d6 = Dot(c, a, ox - S[c], oy - S[c + 1], oz - S[c + 2]); if (d6 >= 0 && d5 <= d6) { Set(0, 1); return; }
            double vb = d5 * d2 - d1 * d6; if (vb <= 0 && d2 >= 0 && d6 <= 0) { Set(0, d2 / (d2 - d6)); return; } double va = d3 * d6 - d5 * d4; if (va <= 0 && d4 - d3 >= 0 && d5 - d6 >= 0) { double w = (d4 - d3) / (d4 - d3 + (d5 - d6)); Set(1 - w, w); return; } double k = 1 / (va + vb + vc); Set(vb * k, vc * k);
        }
        /// <summary>f = place of every point on the eye in iris radii (SkinDetail.Eyes); middle and radius of the iris on the picture. Only points that are clearly wrong are moved.</summary>
        public static int Straighten(MeshData m, List<int> mine, float[] f, double u, double v, double radius)
        {
            float[] uv = null; int moved = 0; foreach (int i in mine) { double x = f[i * 4], y = f[i * 4 + 1]; if (f[i * 4 + 2] <= 0 || x * x + y * y > 1.7) continue; double a = u + radius * x, b = v + radius * y; if (Math.Abs(a - m.UV[i * 2]) + Math.Abs(b - m.UV[i * 2 + 1]) < 0.05 * radius) continue; if (uv == null) uv = (float[])m.UV.Clone(); uv[i * 2] = (float)a; uv[i * 2 + 1] = (float)b; moved++; }
            if (uv != null) m.UV = uv; return moved;
        }
    }
}
