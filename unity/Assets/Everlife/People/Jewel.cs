using System;
using System.Collections.Generic;
using Everlife.Core;
using Everlife.Geometry;

namespace Everlife.People
{
    // Jewellery and the priest's stole (jewel.ts). This file: the height map of the chest that things lie on.
    // The pieces themselves, and the names of their materials, are in Jewel.Pieces.cs.
    public static partial class Jewels
    {
        /// <summary>
        /// Height map of the front of body and clothes between y0 and y1: drawn triangle by triangle, holes filled, then softened.
        /// U = height / 1.72; soft = how many rounds of softening. The result may be used from any thread.
        /// </summary>
        public static Surf Front(IList<MeshData> geos, double y0, double y1, double U, double soft)
        {
            const int NX = 57; double W = 0.2 * U; int NY = (int)Js.Round((y1 - y0) / U * 150) + 2; double sx = (NX - 1) / (2 * W), sy = (NY - 1) / (y1 - y0); float[] g = new float[NX * NY], h = new float[NX * NY]; for (int i = 0; i < g.Length; i++) g[i] = -1;
            foreach (var q in geos)
            {
                var p = q.P; var ix = q.I; int count = ix != null ? ix.Length : p.Length / 3; double back = -0.05 * U;
                for (int i = 0; i + 2 < count; i += 3)
                {
                    int a, b, c; if (ix != null) { a = ix[i] * 3; b = ix[i + 1] * 3; c = ix[i + 2] * 3; } else { a = i * 3; b = a + 3; c = a + 6; } if (p[a + 2] < back) continue;
                    double ay = (p[a + 1] - y0) * sy, by = (p[b + 1] - y0) * sy, cy = (p[c + 1] - y0) * sy, lo = Math.Min(ay, Math.Min(by, cy)), hi = Math.Max(ay, Math.Max(by, cy)); if (hi < 0 || lo > NY - 1) continue;
                    double ax = (p[a] + W) * sx, bx = (p[b] + W) * sx, cx = (p[c] + W) * sx, D = (by - cy) * (ax - cx) + (cx - bx) * (ay - cy); if (Math.Abs(D) < 1e-9) continue;
                    double left = Math.Min(ax, Math.Min(bx, cx)), right = Math.Max(ax, Math.Max(bx, cx)); if (right < 0 || left > NX - 1) continue;
                    int x0 = Math.Max(0, Js.Ceil(left)), x1 = Math.Min(NX - 1, Js.Floor(right)), z0 = Math.Max(0, Js.Ceil(lo)), z1 = Math.Min(NY - 1, Js.Floor(hi));
                    for (int y = z0; y <= z1; y++) for (int x = x0; x <= x1; x++) { double u = ((by - cy) * (x - cx) + (cx - bx) * (y - cy)) / D, v = ((cy - ay) * (x - cx) + (ax - cx) * (y - cy)) / D; if (u < -0.001 || v < -0.001 || u + v > 1.001) continue; double z = u * p[a + 2] + v * p[b + 2] + (1 - u - v) * p[c + 2]; int k = y * NX + x; if (z > g[k]) g[k] = (float)z; }
                }
            }
            // holes take the height of their highest neighbour, ring by ring; once nothing changes, further rounds would not either
            for (int t = 0; t < 30; t++) { bool changed = Highest(g, h, NX, NY, true); var o = g; g = h; h = o; if (!changed) break; }
            for (int t = 0; t < soft; t++) { Highest(g, h, NX, NY, false); var o = g; g = h; h = o; }
            for (int t = 0; t < soft * 2; t++)
            {
                for (int y = 0; y < NY; y++) for (int x = 0; x < NX; x++) { double s = 0; int n = 0, i0 = x > 0 ? -1 : 0, i1 = x < NX - 1 ? 1 : 0, j1 = y < NY - 1 ? 1 : 0; for (int j = y > 0 ? -1 : 0; j <= j1; j++) for (int i = i0; i <= i1; i++) { int w = i != 0 || j != 0 ? 1 : 2; s += g[(y + j) * NX + x + i] * (double)w; n += w; } h[y * NX + x] = (float)(s / n); }
                var o = g; g = h; h = o;
            }
            var G = g; double mx = NX - 1.001, my = NY - 1.001;
            return (x, y) => { double a = Math.Max(0, Math.Min(mx, (x + W) * sx)), b = Math.Max(0, Math.Min(my, (y - y0) * sy)); int i = (int)a, j = (int)b, k = j * NX + i; double u = a - i, v = b - j; return (G[k] * (1 - u) + G[k + 1] * u) * (1 - v) + (G[k + NX] * (1 - u) + G[k + NX + 1] * u) * v; };
        }
        static bool Highest(float[] g, float[] to, int NX, int NY, bool onlyHoles)
        {
            bool changed = false;
            for (int y = 0; y < NY; y++) for (int x = 0; x < NX; x++)
                {
                    int k = y * NX + x; float m = -1; if (onlyHoles && g[k] > -0.5) { to[k] = g[k]; continue; }
                    int i0 = x > 0 ? -1 : 0, i1 = x < NX - 1 ? 1 : 0, j1 = y < NY - 1 ? 1 : 0; for (int j = y > 0 ? -1 : 0; j <= j1; j++) for (int i = i0; i <= i1; i++) { float v = g[(y + j) * NX + x + i]; if (v > m) m = v; } to[k] = m; if (m != g[k]) changed = true;
                }
            return changed;
        }
    }
}
