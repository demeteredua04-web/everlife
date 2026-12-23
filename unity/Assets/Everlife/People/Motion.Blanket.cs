using System;
using System.Collections.Generic;
using Everlife.Geometry;

namespace Everlife.People
{
    /// <summary>The blanket that settles on the real shape of a lying body. Made once, when Rig.CoverVersion changes and Rig.Cover is set; lies at height Rig.CoverY. Material: "takaro|colour".</summary>
    public static class Blanket
    {
        const int NX = 30, NZ = 44; const double Width = 0.94;
        /// <summary>S = the body, parts = everything drawn on the person (body, clothes, hair; skin data in Extra "si"/"sw"), floor = Rig.CoverY. The mesh is in the person's space, with y counted from "floor".</summary>
        public static MeshData Drape(Rig rig, BodyShape S, IList<Part> parts, double floor, string colour = null)
        {
            var m = new M4[Bn.Count + 2]; rig.Skin(m); var P = new List<V3>(40000); double H = rig.Height, z0 = -0.27 * H; byte[] bi = PeopleData.U8("si"), bw = PeopleData.U8("sw");
            for (int i = 0; i < 13380; i++)
            {
                var v = new V3(S.P[i * 3], S.P[i * 3 + 1], S.P[i * 3 + 2]); float x = 0, y = 0, z = 0; for (int k = 0; k < 4; k++) { double w = bw[i * 4 + k] / 255.0; if (w == 0) continue; var q = m[bi[i * 4 + k]].Point(v); x = (float)(x + w * q.x); y = (float)(y + w * q.y); z = (float)(z + w * q.z); } P.Add(new V3(x, y, z));
            }
            if (parts != null) foreach (var part in parts)
                {
                    var g = part.mesh; float[] si = g.Get("si"), sw = g.Get("sw"); if (g.I == null || si == null || sw == null) continue; var q = new V3[g.VertexCount]; var done = new bool[q.Length];
                    for (int i = 0; i + 2 < g.I.Length; i += 3)
                    {
                        V3 c = V3.Zero; for (int j = 0; j < 3; j++)
                        {
                            int a = g.I[i + j]; if (!done[a]) { done[a] = true; var v = g.Pos(a); double sum = 0; V3 o = V3.Zero; for (int k = 0; k < 4; k++) { double w = sw[a * 4 + k]; if (w == 0) continue; sum += w; o += m[(int)si[a * 4 + k]].Point(v) * w; } q[a] = sum > 0 ? o / sum : v; if (q[a].z > z0) P.Add(q[a]); }
                            c += q[a] / 3;
                        }
                        if (c.z > z0) P.Add(c);
                    }
                }
            double z1 = 0; foreach (var p in P) z1 = Math.Max(z1, p.z); z1 = Math.Min(1.05, z1 + 0.06); const int nx = NX + 1, nz = NZ + 1; float[] raw = new float[nx * nz], low = new float[nx * nz];
            foreach (var p in P) { double u = Math.Floor((p.x + Width / 2) / Width * NX + 0.5), v = Math.Floor((p.z - z0) / (z1 - z0) * NZ + 0.5); if (u < 0 || u > NX || v < 0 || v > NZ) continue; int i = (int)v * nx + (int)u; raw[i] = (float)Math.Max(raw[i], p.y - floor + 0.03); }
            float At(float[] a, int u, int v) => a[Math.Min(NZ, Math.Max(0, v)) * nx + Math.Min(NX, Math.Max(0, u))];
            for (int v = 0; v < nz; v++) for (int u = 0; u < nx; u++) { float t = 0; for (int j = -1; j <= 1; j++) for (int i = -1; i <= 1; i++) t = Math.Max(t, At(raw, u + i, v + j)); low[v * nx + u] = t; }
            // cloth: hangs between the points it rests on
            var h = (float[])low.Clone(); var n = new float[nx * nz]; for (int k = 0; k < 14; k++) { for (int v = 0; v < nz; v++) for (int u = 0; u < nx; u++) n[v * nx + u] = (float)Math.Max((double)low[v * nx + u], ((double)At(h, u - 1, v) + At(h, u + 1, v) + At(h, u, v - 1) + At(h, u, v + 1)) / 4); var s = h; h = n; n = s; }
            var r = new MeshData { P = new float[nx * nz * 3], UV = new float[nx * nz * 2], I = new int[NX * NZ * 6], Material = "takaro|" + (colour ?? rig.Cover) };
            for (int v = 0; v < nz; v++) for (int u = 0; u < nx; u++)
                {
                    double x = ((double)u / NX - 0.5) * Width, z = z0 + (double)v / NZ * (z1 - z0), e = Math.Min(1, Math.Min(Math.Min(u, NX - u) / 3.0, (NZ - v) / 1.2)); int i = v * nx + u;
                    r.P[i * 3] = (float)x; r.P[i * 3 + 1] = (float)(0.036 + (h[i] + 0.004 * Math.Sin(x * 22 + z * 9) * Math.Sin(z * 14)) * (0.12 + 0.88 * e)); r.P[i * 3 + 2] = (float)z; r.UV[i * 2] = (float)((double)u / NX); r.UV[i * 2 + 1] = (float)(1 - (double)v / NZ);
                }
            int o2 = 0; for (int v = 0; v < NZ; v++) for (int u = 0; u < NX; u++) { int a = u + nx * v, b = u + nx * (v + 1), c = b + 1, d = a + 1; r.I[o2++] = a; r.I[o2++] = b; r.I[o2++] = d; r.I[o2++] = b; r.I[o2++] = c; r.I[o2++] = d; }
            return r.ComputeNormals();
        }
    }
}
