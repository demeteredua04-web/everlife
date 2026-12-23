using System;

namespace Everlife.Geometry
{
    /// <summary>Hitting triangles with a ray, for clicking on walls and roofs.</summary>
    public static class Hit
    {
        /// <summary>Nearest triangle before "best"; best then holds its distance. d must have length 1. Back faces only count when bothSides is set.</summary>
        public static bool Cast(MeshData m, V3 o, V3 d, bool bothSides, ref double best)
        {
            bool any = false; int n = m.TriangleCount; var P = m.P; var I = m.I;
            for (int t = 0; t < n; t++)
            {
                int a = (I != null ? I[t * 3] : t * 3) * 3, b = (I != null ? I[t * 3 + 1] : t * 3 + 1) * 3, c = (I != null ? I[t * 3 + 2] : t * 3 + 2) * 3; double ax = P[a], ay = P[a + 1], az = P[a + 2], ux = P[b] - ax, uy = P[b + 1] - ay, uz = P[b + 2] - az, vx = P[c] - ax, vy = P[c + 1] - ay, vz = P[c + 2] - az;
                double px = d.y * vz - d.z * vy, py = d.z * vx - d.x * vz, pz = d.x * vy - d.y * vx, det = ux * px + uy * py + uz * pz; if (bothSides ? Math.Abs(det) < 1e-12 : det < 1e-12) continue; double sx = o.x - ax, sy = o.y - ay, sz = o.z - az, u = (sx * px + sy * py + sz * pz) / det; if (u < 0 || u > 1) continue;
                double qx = sy * uz - sz * uy, qy = sz * ux - sx * uz, qz = sx * uy - sy * ux, v = (d.x * qx + d.y * qy + d.z * qz) / det; if (v < 0 || u + v > 1) continue; double w = (vx * qx + vy * qy + vz * qz) / det; if (w > 0 && w < best) { best = w; any = true; }
            }
            return any;
        }
        /// <summary>One mesh made of many placed copies of another.</summary>
        public static MeshData Repeat(MeshData m, M4[] at)
        {
            int n = m.VertexCount, t = m.TriangleCount; var r = new MeshData { P = new float[at.Length * n * 3], N = m.N == null ? null : new float[at.Length * n * 3], UV = m.UV == null ? null : new float[at.Length * n * 2], I = new int[at.Length * t * 3], Material = m.Material };
            for (int k = 0; k < at.Length; k++)
            {
                var a = at[k]; for (int i = 0; i < n; i++)
                {
                    int s = i * 3, o = (k * n + i) * 3; var p = a.Point(new V3(m.P[s], m.P[s + 1], m.P[s + 2])); r.P[o] = (float)p.x; r.P[o + 1] = (float)p.y; r.P[o + 2] = (float)p.z;
                    if (m.N != null) { double x = m.N[s], y = m.N[s + 1], z = m.N[s + 2], X = a.m00 * x + a.m01 * y + a.m02 * z, Y = a.m10 * x + a.m11 * y + a.m12 * z, Z = a.m20 * x + a.m21 * y + a.m22 * z, l = Math.Sqrt(X * X + Y * Y + Z * Z); if (l == 0) l = 1; r.N[o] = (float)(X / l); r.N[o + 1] = (float)(Y / l); r.N[o + 2] = (float)(Z / l); }
                }
                if (m.UV != null) Array.Copy(m.UV, 0, r.UV, k * n * 2, n * 2); for (int i = 0; i < t * 3; i++) r.I[k * t * 3 + i] = (m.I != null ? m.I[i] : i) + k * n;
            }
            return r;
        }
    }
}
