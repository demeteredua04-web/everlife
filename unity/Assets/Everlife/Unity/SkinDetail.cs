using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Everlife.Core;
using Everlife.Geometry;
using Everlife.People;

namespace Everlife.Unity
{
    /// <summary>
    /// What the realistic look (_EVERLIFE_REAL) knows about every vertex of a person. Worked out on a worker thread before the mesh goes to the graphics card.
    ///   skin    aF = curvature, thinness, oiliness, openness to light · aTwo = lips, wet edges of the lids (below 0: scalp, see Scalp), strength of the pores, rounding of the outline
    ///   eyes    aF = place on the eye in iris radii (x and y along the picture, z = where the eye looks) and openness between the lids · aTwo = radius of the eyeball in iris radii, middle of the iris on the picture, shadow of the upper lid
    ///   teeth   aF.x = openness to light with the mouth open
    ///   tight   aF = along the limb, across it (metres), nearness of a joint, 0 at the border between limb and trunk
    /// Openness and thinness need many rays, so they are found once for babies, children and adults and then used by point number.
    /// </summary>
    static class SkinDetail
    {
        static double Far(double x, double y, double z) => Math.Sqrt(x * x + y * y + z * z); static double Sm(double a, double b, double t) { double k = Math.Max(0, Math.Min(1, (t - a) / (b - a))); return k * k * (3 - 2 * k); }

        // ---- rays ----
        /// <summary>Triangles sorted into cubes, for short rays.</summary>
        sealed class Rays
        {
            readonly float[] P; readonly int[] I, start, item; readonly float size, x0, y0, z0; readonly int nx, ny, nz;
            public Rays(float[] p, int[] ix, float cube)
            {
                P = p; I = ix; size = cube; float X = -1e9f, Y = -1e9f, Z = -1e9f; x0 = y0 = z0 = 1e9f; foreach (int v in ix) { x0 = Math.Min(x0, p[v * 3]); X = Math.Max(X, p[v * 3]); y0 = Math.Min(y0, p[v * 3 + 1]); Y = Math.Max(Y, p[v * 3 + 1]); z0 = Math.Min(z0, p[v * 3 + 2]); Z = Math.Max(Z, p[v * 3 + 2]); }
                nx = (int)((X - x0) / cube) + 1; ny = (int)((Y - y0) / cube) + 1; nz = (int)((Z - z0) / cube) + 1; start = new int[nx * ny * nz + 1]; Each((c, t) => start[c + 1]++); for (int i = 1; i < start.Length; i++) start[i] += start[i - 1]; item = new int[start[start.Length - 1]]; var at = new int[start.Length]; Each((c, t) => item[start[c] + at[c]++] = t);
            }
            void Each(Action<int, int> put)
            {
                for (int t = 0; t < I.Length; t += 3)
                {
                    int a = I[t] * 3, b = I[t + 1] * 3, c = I[t + 2] * 3; int Lo(int k, float o, int n) => Math.Max(0, Math.Min(n - 1, (int)((Math.Min(P[a + k], Math.Min(P[b + k], P[c + k])) - o) / size))); int Hi(int k, float o, int n) => Math.Max(0, Math.Min(n - 1, (int)((Math.Max(P[a + k], Math.Max(P[b + k], P[c + k])) - o) / size)));
                    for (int z = Lo(2, z0, nz), zz = Hi(2, z0, nz); z <= zz; z++) for (int y = Lo(1, y0, ny), yy = Hi(1, y0, ny); y <= yy; y++) for (int x = Lo(0, x0, nx), xx = Hi(0, x0, nx); x <= xx; x++) put((z * ny + y) * nx + x, t);
                }
            }
            /// <summary>Distance to the first triangle, or far. out only: triangles left through their outer side.</summary>
            public float Hit(float ox, float oy, float oz, float dx, float dy, float dz, float far, bool leaving = false)
            {
                int x = (int)Math.Floor((ox - x0) / size), y = (int)Math.Floor((oy - y0) / size), z = (int)Math.Floor((oz - z0) / size), sx = dx > 0 ? 1 : -1, sy = dy > 0 ? 1 : -1, sz = dz > 0 ? 1 : -1; float Next(float o, float d, int c, int s, float b) => Math.Abs(d) < 1e-9f ? 1e9f : (b + (c + (s > 0 ? 1 : 0)) * size - o) / d;
                float tx = Next(ox, dx, x, sx, x0), ty = Next(oy, dy, y, sy, y0), tz = Next(oz, dz, z, sz, z0), ax = Math.Abs(dx) < 1e-9f ? 1e9f : size / Math.Abs(dx), ay = Math.Abs(dy) < 1e-9f ? 1e9f : size / Math.Abs(dy), az = Math.Abs(dz) < 1e-9f ? 1e9f : size / Math.Abs(dz), best = far, from = 0;
                while (from < best)
                {
                    if (x >= 0 && y >= 0 && z >= 0 && x < nx && y < ny && z < nz) { int c = (z * ny + y) * nx + x; for (int i = start[c]; i < start[c + 1]; i++) { float t = One(item[i], ox, oy, oz, dx, dy, dz, leaving); if (t < best) best = t; } }
                    if (tx <= ty && tx <= tz) { from = tx; tx += ax; x += sx; } else if (ty <= tz) { from = ty; ty += ay; y += sy; } else { from = tz; tz += az; z += sz; }
                }
                return best;
            }
            float One(int t, float ox, float oy, float oz, float dx, float dy, float dz, bool leaving)
            {
                int a = I[t] * 3, b = I[t + 1] * 3, c = I[t + 2] * 3; float ex = P[b] - P[a], ey = P[b + 1] - P[a + 1], ez = P[b + 2] - P[a + 2], fx = P[c] - P[a], fy = P[c + 1] - P[a + 1], fz = P[c + 2] - P[a + 2], hx = dy * fz - dz * fy, hy = dz * fx - dx * fz, hz = dx * fy - dy * fx, q = ex * hx + ey * hy + ez * hz;
                if (Math.Abs(q) < 1e-14f || (leaving && q > 0)) return 1e9f; float k = 1 / q, sx = ox - P[a], sy = oy - P[a + 1], sz = oz - P[a + 2], u = (sx * hx + sy * hy + sz * hz) * k; if (u < 0 || u > 1) return 1e9f; float gx = sy * ez - sz * ey, gy = sz * ex - sx * ez, gz = sx * ey - sy * ex, w = (dx * gx + dy * gy + dz * gz) * k; if (w < 0 || u + w > 1) return 1e9f; float r = (fx * gx + fy * gy + fz * gz) * k; return r > 1e-6f ? r : 1e9f;
            }
        }
        /// <summary>Evenly spread directions around +z, denser in the middle as light counts.</summary>
        static readonly float[] Dome = Spread(32, 1), Few = Spread(14, 1), Narrow = Spread(5, 0.25f);
        static float[] Spread(int n, float wide) { var o = new float[n * 3]; for (int i = 0; i < n; i++) { double r = Math.Sqrt((i + 0.5) / n * wide), a = i * 2.399963229728653; o[i * 3] = (float)(r * Math.Cos(a)); o[i * 3 + 1] = (float)(r * Math.Sin(a)); o[i * 3 + 2] = (float)Math.Sqrt(Math.Max(0, 1 - r * r)); } return o; }
        static void Frame(float nx, float ny, float nz, out float ax, out float ay, out float az, out float bx, out float by, out float bz) { float s = nz >= 0 ? 1 : -1, a = -1 / (s + nz), b = nx * ny * a; ax = 1 + s * nx * nx * a; ay = s * b; az = -s * nx; bx = b; by = s + ny * ny * a; bz = -ny; }
        /// <summary>Share of the light from all sides that reaches the point; things further than "far" do not count.</summary>
        static float Open(Rays r, float[] Dome, float x, float y, float z, float nx, float ny, float nz, float lift, float far)
        {
            Frame(nx, ny, nz, out float ax, out float ay, out float az, out float bx, out float by, out float bz); x += nx * lift; y += ny * lift; z += nz * lift; float sum = 0; int n = Dome.Length / 3;
            for (int i = 0; i < n; i++) { float a = Dome[i * 3], b = Dome[i * 3 + 1], c = Dome[i * 3 + 2], t = r.Hit(x, y, z, ax * a + bx * b + nx * c, ay * a + by * b + ny * c, az * a + bz * b + nz * c, far); sum += t >= far ? 1 : t / far * 0.6f; } return sum / n;
        }
        /// <summary>How much of the light from above and in front the upper lid keeps off a point of the eye: 1 under the lid, 0 far below it.</summary>
        static float Lid(Rays r, float x, float y, float z, float far)
        {
            float sum = 0, all = 0; for (int j = 0; j < 8; j++) for (int i = -2; i <= 2; i++) { double up = (28 + j * 8) * Math.PI / 180, side = i * 0.35; float dx = (float)(Math.Cos(up) * Math.Sin(side)), dy = (float)Math.Sin(up), dz = (float)(Math.Cos(up) * Math.Cos(side)), t = r.Hit(x, y, z, dx, dy, dz, far); all++; if (t < far) sum += 1 - t / far * 0.5f; } return sum / all;
        }
        /// <summary>Scalp in aTwo.y: 0 = none, otherwise -(d + 1.2) / 2.4, d = place across the hairline as in People/Skin.cs (0 = first hairs, 1 = full). x, y, z: point of the unchanged body.</summary>
        static float Scalp(double x, double y, double z)
        {
            x = Math.Abs(x); if (y < 6.5 || x > 0.95 || (x > 0.72 && y < 7.75 && z > -0.35)) return 0; double line = z > 0.9 ? 8.02 : z > 0.35 ? 7.5 + (z - 0.35) / 0.55 * 0.52 : z > -0.15 ? 7.35 + (z + 0.15) / 0.5 * 0.15 : 6.75 + Math.Max(0, (z + 0.9) / 0.75) * 0.6; return -(float)Math.Max(0, Math.Min(1, ((y - line) / 0.22 + 0.35 + 1.2) / 2.4));
        }
        /// <summary>1 = as thin as paper, 0.5 = an ear, near 0 = more than 3 cm.</summary>
        static float Thin(Rays r, float x, float y, float z, float nx, float ny, float nz)
        {
            Frame(-nx, -ny, -nz, out float ax, out float ay, out float az, out float bx, out float by, out float bz); x -= nx * 0.0003f; y -= ny * 0.0003f; z -= nz * 0.0003f; float sum = 0; int n = Narrow.Length / 3;
            for (int i = 0; i < n; i++) { float a = Narrow[i * 3], b = Narrow[i * 3 + 1], c = Narrow[i * 3 + 2], t = r.Hit(x, y, z, ax * a + bx * b - nx * c, ay * a + by * b - ny * c, az * a + bz * b - nz * c, 0.03f, true); if (t < 0.03f) sum += (float)Math.Exp(-t / 0.006); } return sum / n;
        }

        // ---- once for babies, children, adults ----
        sealed class Group { public float[] open, thin, eyes, lid, teeth; }
        static readonly ConcurrentDictionary<int, Lazy<Group>> groups = new ConcurrentDictionary<int, Lazy<Group>>();
        static Group For(Person p) => groups.GetOrAdd(p.baby ? 0 : p.scale < 0.82 ? 1 : 2, _ => new Lazy<Group>(() => Find(p))).Value;
        static PersonPart Part(Person p, string material) => p.parts.FirstOrDefault(x => x.material != null && x.material.StartsWith(material, StringComparison.Ordinal));
        static int[] triangles; static int[] Triangles() { if (triangles != null) return triangles; var ix = PeopleData.U16("b.idx"); var rv = PeopleData.U16("b.rv"); var o = new int[ix.Length]; for (int i = 0; i < o.Length; i++) o[i] = rv[ix[i]]; return triangles = o; }
        static Group Find(Person p)
        {
            const int Body = Shaping.Body; var g = new Group { open = new float[Body], thin = new float[Body] }; var P = p.shape.P; var tri = Triangles(); var N = Shaping.Normals(P, tri, Same(P.Length / 3)); var r = new Rays(P, tri, 0.006f * (float)Math.Max(0.6, p.scale)); var hand = Regions.Weights("kez"); var foot = Regions.Weights("labfej"); float k = (float)Math.Max(0.45, p.scale); var small = new bool[Body];
            foreach (var id in new[] { "szem", "szemoldok", "felsoajak", "alsoajak", "orrhegy", "orrnyereg", "ful", "all", "allkapocs", "arc", "homlok", "koponya", "nyak", "kez", "labfej" }) { var w = Regions.Weights(id); for (int i = 0; i < Body; i++) if (w[i] > 0.02f) small[i] = true; }
            Parallel.For(0, Body, i => { g.open[i] = 1; if (!small[i]) return; int q = i * 3; bool limb = hand[i] > 0.02f || foot[i] > 0.02f; g.open[i] = Open(r, limb ? Few : Dome, P[q], P[q + 1], P[q + 2], N[q], N[q + 1], N[q + 2], 0.0005f, (limb ? 0.02f : 0.045f) * k); float t = Through(i); if (t > 0) g.thin[i] = t * Thin(r, P[q], P[q + 1], P[q + 2], N[q], N[q + 1], N[q + 2]); });
            g.open = Smooth(g.open, tri, 0.5f); g.thin = Smooth(g.thin, tri, 0.5f);
            var eyes = Part(p, "szem|"); if (eyes != null) { var m = eyes.mesh; g.eyes = new float[m.VertexCount]; g.lid = new float[m.VertexCount]; for (int i = 0; i < g.eyes.Length; i++) { var c = Centre(p, m.P[i * 3]); double x = m.P[i * 3] - c[0], y = m.P[i * 3 + 1] - c[1], z = m.P[i * 3 + 2] - c[2], l = 1 / Math.Sqrt(x * x + y * y + z * z); g.eyes[i] = z < 0 ? 0 : Open(r, Dome, m.P[i * 3], m.P[i * 3 + 1], m.P[i * 3 + 2], (float)(x * l), (float)(y * l), (float)(z * l), 0.0004f, 0.025f * k); if (z > 0) g.lid[i] = Lid(r, (float)(m.P[i * 3] + x * l * 0.0005), (float)(m.P[i * 3 + 1] + y * l * 0.0005), (float)(m.P[i * 3 + 2] + z * l * 0.0005), 0.011f * k); } }
            var teeth = Part(p, "fog"); var skin = Part(p, "bor"); if (teeth?.morphs != null && skin?.morphs != null && teeth.morphs.Length > 3 && skin.morphs.Length > 3)
            {
                // the mouth as it is when it speaks or laughs: teeth behind the open lips
                var rv = PeopleData.U16("b.rv"); var O = (float[])P.Clone(); var D = skin.morphs[3]; for (int i = 0; i < rv.Length && i * 3 + 2 < D.Length; i++) for (int e = 0; e < 3; e++) O[rv[i] * 3 + e] = P[rv[i] * 3 + e] + D[i * 3 + e] * 0.9f; var m = teeth.mesh; var T = new float[m.P.Length]; for (int i = 0; i < T.Length; i++) T[i] = m.P[i] + teeth.morphs[3][i] * 0.9f;
                var R = new Rays(O.Concat(T).ToArray(), tri.Concat(m.I.Select(i => i + O.Length / 3)).ToArray(), 0.006f * (float)Math.Max(0.6, p.scale)); g.teeth = new float[m.VertexCount]; Parallel.For(0, g.teeth.Length, i => { int q = i * 3; g.teeth[i] = Open(R, Few, T[q], T[q + 1], T[q + 2], m.N[q], m.N[q + 1], m.N[q + 2], 0.0004f, 0.06f * k); });
            }
            return g;
        }
        /// <summary>Where light may shine through: ears, nostrils, fingers. Not the lids, which lie on the eyeball.</summary>
        static float Through(int i) => Math.Min(1, Regions.Weights("ful")[i] * 1.6f + Regions.Weights("orrhegy")[i] * 0.35f + Regions.Weights("kez")[i] * 0.8f + (Regions.Weights("felsoajak")[i] + Regions.Weights("alsoajak")[i]) * 0.2f);
        /// <summary>How far the outline may be rounded (Shaders/SkinRound.hlsl): the head, but not where brows, lids and lips must keep their place, and nothing that clothes lie on.</summary>
        static float Round(int i) { float h = 0; foreach (var k in Head) h += Regions.Weights(k)[i]; return Math.Max(0, Math.Min(1, h) - Regions.Weights("szem")[i] - Regions.Weights("szemoldok")[i] * 4); }
        static readonly string[] Head = { "orrhegy", "orrnyereg", "ful", "all", "allkapocs", "arc", "homlok", "koponya", "szemoldok" };
        static ushort[] same; static ushort[] Same(int n) { var s = same; if (s != null && s.Length >= n) return s; s = new ushort[n]; for (int i = 0; i < n; i++) s[i] = (ushort)i; return same = s; }
        static float[] Smooth(float[] v, int[] tri, float k) { var s = new float[v.Length]; var n = new int[v.Length]; for (int i = 0; i < tri.Length; i += 3) for (int e = 0; e < 3; e++) { int a = tri[i + e], b = tri[i + (e + 1) % 3]; if (a >= v.Length || b >= v.Length) continue; s[a] += v[b]; s[b] += v[a]; n[a]++; n[b]++; } var o = new float[v.Length]; for (int i = 0; i < o.Length; i++) o[i] = n[i] == 0 ? v[i] : v[i] + (s[i] / n[i] - v[i]) * k; return o; }
        static double[] Centre(Person p, double x) { var l = p.shape.J["eyeL"]; var r = p.shape.J["eyeR"]; return Math.Abs(l[0] - x) < Math.Abs(r[0] - x) ? l : r; }

        // ---- every person ----
        /// <summary>Adds the data to the meshes of this person. A mesh that has it already is left alone.</summary>
        public static void Add(Person p)
        {
            foreach (var x in p.parts)
            {
                var m = x.mesh; if (m == null || x.material == null) continue; bool skin = x.material == "bor", eyes = x.material.StartsWith("szem|", StringComparison.Ordinal), teeth = x.material == "fog", tight = x.material.StartsWith("festett|", StringComparison.Ordinal) && !x.material.Contains("|haj|") && !x.material.Contains("|szor|"); if (!skin && !eyes && !teeth && !tight) continue;
                lock (m) { if (m.Get("aF") != null) continue; if (skin) Skin(p, m); else if (eyes) Eyes(p, m); else if (teeth) { var t = For(p).teeth; int n = m.VertexCount; var f = new float[n * 4]; double fs = Math.Max(0.5, p.scale); for (int i = 0; i < n; i++) f[i * 4] = (t != null && t.Length == n ? t[i] : 0.4f) * (float)(1 - 0.7 * Sm(0.012, 0.021, Math.Abs(m.P[i * 3]) / fs)); /* corners of the mouth stay dark */ m.Set("aF", f, 4); } else Limbs(p, m); }
            }
        }
        static readonly (string id, float oil, float pore)[] Zones = { ("szem", 0.5f, 0.15f), ("szemoldok", 0.6f, 0.5f), ("felsoajak", 0.5f, 0), ("alsoajak", 0.5f, 0), ("orrhegy", 1, 1), ("orrnyereg", 0.85f, 0.7f), ("ful", 0.35f, 0.25f), ("all", 0.65f, 0.8f), ("allkapocs", 0.35f, 0.6f), ("arc", 0.45f, 0.85f), ("homlok", 0.75f, 0.6f), ("koponya", 0.45f, 0.4f), ("nyak", 0.3f, 0.5f), ("vall", 0.3f, 0.5f), ("mellkas", 0.3f, 0.5f), ("hasresz", 0.2f, 0.5f), ("csipo", 0.2f, 0.5f), ("felkar", 0.2f, 0.6f), ("alkar", 0.2f, 0.7f), ("kez", 0.15f, 0.9f), ("comb", 0.2f, 0.6f), ("vadli", 0.25f, 0.6f), ("labfej", 0.15f, 0.6f) };
        static void Skin(Person p, MeshData m)
        {
            var rv = PeopleData.U16("b.rv"); int n = m.VertexCount; if (n != rv.Length) return; const int Body = Shaping.Body; var g = For(p); var P = p.shape.P; var tri = Triangles(); var N = Shaping.Normals(P, tri, Same(P.Length / 3));
            // curvature: how much the normal turns on the way to the neighbours
            var c = new float[Body]; var k = new int[Body]; for (int i = 0; i < tri.Length; i += 3) for (int e = 0; e < 3; e++) { int a = tri[i + e], b = tri[i + (e + 1) % 3]; if (a >= Body || b >= Body) continue; float d = 0, l = 0; for (int q = 0; q < 3; q++) { float s = P[b * 3 + q] - P[a * 3 + q]; l += s * s; d += s * (N[b * 3 + q] - N[a * 3 + q]); } if (l < 1e-10f) continue; d /= l; c[a] += d; c[b] += d; k[a]++; k[b]++; }
            for (int i = 0; i < Body; i++) c[i] = k[i] == 0 ? 0 : Math.Abs(c[i] / k[i]); c = Smooth(c, tri, 0.6f);
            var oil = new float[Body]; var pore = new float[Body]; var all = new float[Body]; foreach (var z in Zones) { var w = Regions.Weights(z.id); if (w == null) continue; for (int i = 0; i < Body; i++) { oil[i] += w[i] * z.oil; pore[i] += w[i] * z.pore; all[i] += w[i]; } } var top = Regions.Weights("felsoajak"); var low = Regions.Weights("alsoajak");
            var eye = new float[2]; var em = Part(p, "szem|")?.mesh; if (em != null) for (int s = 0; s < 2; s++) { var j = p.shape.J[s == 0 ? "eyeL" : "eyeR"]; for (int i = 0; i < em.VertexCount; i++) if (ReferenceEquals(Centre(p, em.P[i * 3]), j)) eye[s] = Math.Max(eye[s], (float)Far(em.P[i * 3] - j[0], em.P[i * 3 + 1] - j[1], em.P[i * 3 + 2] - j[2])); }
            var B = PeopleData.I16("base"); float young = p.baby ? 0.15f : p.scale < 0.82 ? 0.4f : 1; var f = new float[n * 4]; var two = new float[n * 4];
            for (int i = 0; i < n; i++)
            {
                int v = rv[i]; if (v >= Body) { f[i * 4 + 3] = 1; continue; } float w = Math.Max(all[v], 1e-3f), wet = 0; for (int s = 0; s < 2; s++) if (eye[s] > 0) { var j = p.shape.J[s == 0 ? "eyeL" : "eyeR"]; double d = Far(P[v * 3] - j[0], P[v * 3 + 1] - j[1], P[v * 3 + 2] - j[2]) - eye[s]; wet = Math.Max(wet, (float)(1 - Sm(0.0006, 0.0022, d))); }
                f[i * 4] = Math.Min(c[v], 600); f[i * 4 + 1] = g.thin[v]; f[i * 4 + 2] = oil[v] / w * (0.5f + 0.5f * young); f[i * 4 + 3] = g.open[v]; two[i * 4] = Math.Min(1, top[v] + low[v]); two[i * 4 + 1] = wet > 0 ? wet : Scalp(B[v * 3] / 1000.0, B[v * 3 + 1] / 1000.0, B[v * 3 + 2] / 1000.0); two[i * 4 + 2] = pore[v] / w * young; two[i * 4 + 3] = Round(v);
            }
            m.Set("aF", f, 4); m.Set("aTwo", two, 4);
        }

        /// <summary>Middle of the iris of each eye on the picture (v upwards) and its radius there.</summary>
        static readonly double[][] Iris = { new[] { 0.287, 0.29 }, new[] { 0.703, 0.70 } }; const double IrisRadius = 0.121;
        /// <summary>Phones: only the correction of the picture on the eye.</summary>
        public static void Eyes(Person p) { var x = Part(p, "szem|"); if (x?.mesh != null) lock (x.mesh) Eyes(p, x.mesh, true); }
        static void Eyes(Person p, MeshData m, bool simple = false)
        {
            var open = simple ? null : For(p).eyes; var lid = simple ? null : For(p).lid; int n = m.VertexCount; var f = new float[n * 4]; var two = new float[n * 4];
            foreach (var side in new[] { "eyeL", "eyeR" })
            {
                var c = p.shape.J[side]; var mine = Enumerable.Range(0, n).Where(i => ReferenceEquals(Centre(p, m.P[i * 3]), c)).ToList(); if (mine.Count == 0) continue; double R = mine.Max(i => Far(m.P[i * 3] - c[0], m.P[i * 3 + 1] - c[1], m.P[i * 3 + 2] - c[2])); double du = mine.Average(i => m.UV[i * 2]), dv = mine.Average(i => m.UV[i * 2 + 1]); var o = Far(du - Iris[0][0], dv - Iris[0][1], 0) < Far(du - Iris[1][0], dv - Iris[1][1], 0) ? Iris[0] : Iris[1];
                // the painted iris is not exactly in front: first find where it is, then look along that direction. Turn and size of the picture on the eye: uv - middle = (a + bi)(x + yi)
                var D = new[] { 0.0, 0, 1 }; double a = 0, b = 0;
                double[] At(int i) { double x = m.P[i * 3] - c[0], y = m.P[i * 3 + 1] - c[1], z = m.P[i * 3 + 2] - c[2], k = 1 / (1 + D[2]), xy = -D[0] * D[1] * k; return new[] { x * (1 - D[0] * D[0] * k) + y * xy - z * D[0], x * xy + y * (1 - D[1] * D[1] * k) - z * D[1], x * D[0] + y * D[1] + z * D[2] }; }
                for (int turn = 0; turn < 3; turn++)
                {
                    var near = mine.Select(i => (i: i, q: At(i))).Where(k => k.q[2] > 0.75 * R).ToList(); if (near.Count < 8) break; double mx = near.Average(k => k.q[0]), my = near.Average(k => k.q[1]), mu = near.Average(k => m.UV[k.i * 2]), mv = near.Average(k => m.UV[k.i * 2 + 1]), w = 0; a = b = 0;
                    foreach (var k in near) { double x = k.q[0] - mx, y = k.q[1] - my, u = m.UV[k.i * 2] - mu, v = m.UV[k.i * 2 + 1] - mv; a += u * x + v * y; b += v * x - u * y; w += x * x + y * y; } a /= w; b /= w; double s2 = a * a + b * b; if (s2 <= 0) break;
                    double Mid(IEnumerable<double> v) { var l = v.OrderBy(k => k).ToList(); return l[l.Count / 2]; } // middle values: single points of the mesh lie wrongly on the picture
                    double tu = Mid(near.Select(k => m.UV[k.i * 2] - o[0] - (a * k.q[0] - b * k.q[1]))), tv = Mid(near.Select(k => m.UV[k.i * 2 + 1] - o[1] - (b * k.q[0] + a * k.q[1]))), px = -(a * tu + b * tv) / s2, py = -(a * tv - b * tu) / s2, pz = Math.Sqrt(Math.Max(0.5 * R * R, R * R - px * px - py * py)), l1 = 1 / Far(px, py, pz); px *= l1; py *= l1; pz *= l1;
                    double kk = 1 / (1 + D[2]), xy2 = -D[0] * D[1] * kk; D = new[] { px * (1 - D[0] * D[0] * kk) + py * xy2 + pz * D[0], px * xy2 + py * (1 - D[1] * D[1] * kk) + pz * D[1], -px * D[0] - py * D[1] + pz * D[2] };
                }
                double size = Math.Sqrt(a * a + b * b) / IrisRadius; if (size <= 0) continue; // iris radii per metre
                foreach (int i in mine) { var q = At(i); f[i * 4] = (float)((a * q[0] - b * q[1]) / IrisRadius); f[i * 4 + 1] = (float)((b * q[0] + a * q[1]) / IrisRadius); f[i * 4 + 2] = (float)(q[2] * size); f[i * 4 + 3] = open != null && open.Length == n ? open[i] : 1; two[i * 4] = (float)(R * size); two[i * 4 + 1] = (float)o[0]; two[i * 4 + 2] = (float)o[1]; two[i * 4 + 3] = lid != null && lid.Length == n ? lid[i] : 0; } SkinFit.Straighten(m, mine, f, o[0], o[1], IrisRadius);
            }
            if (!simple) { m.Set("aF", f, 4); m.Set("aTwo", two, 4); }
        }

        /// <summary>Tight clothes: creases run around arms and legs and gather at the joints.</summary>
        static void Limbs(Person p, MeshData m)
        {
            int n = m.VertexCount; var si = m.Get("si"); var sw = m.Get("sw"); var f = new float[n * 4]; var which = new int[n]; for (int i = 0; i < n; i++) f[i * 4 + 3] = 1; int Piece(int b) => b < 7 || b > 18 ? 0 : 1 + (b - 7) / 3; // trunk, arms, legs
            if (si != null && sw != null)
            {
                var min = new Dictionary<int, double[]>(); for (int i = 0; i < n; i++) { int b = (int)si[i * 4]; for (int k = 1; k < 4; k++) if (sw[i * 4 + k] > sw[i * 4]) b = (int)si[i * 4 + k]; b = Piece(b); if (!min.TryGetValue(b, out var s)) min[b] = s = new double[10]; double x = m.P[i * 3], y = m.P[i * 3 + 1], z = m.P[i * 3 + 2]; s[0] += x; s[1] += y; s[2] += z; s[3]++; s[4] += x * x; s[5] += y * y; s[6] += x * y; }
                for (int i = 0; i < n; i++)
                {
                    int b = (int)si[i * 4], d = -1; float w = sw[i * 4], w2 = 0; for (int k = 1; k < 4; k++) { float q = sw[i * 4 + k]; if (q > w) { w2 = w; d = b; w = q; b = (int)si[i * 4 + k]; } else if (q > w2) { w2 = q; d = (int)si[i * 4 + k]; } }
                    int piece = Piece(b); var s = min[piece]; double cx = s[0] / s[3], cy = s[1] / s[3], xx = s[4] / s[3] - cx * cx, yy = s[5] / s[3] - cy * cy, xy = s[6] / s[3] - cx * cy, t = 0.5 * Math.Atan2(2 * xy, xx - yy), ax = Math.Cos(t), ay = Math.Sin(t); if (ay > 0) { ax = -ax; ay = -ay; } bool limb = piece > 0; float share = 0; for (int k = 0; k < 4; k++) if (Piece((int)si[i * 4 + k]) == piece) share += sw[i * 4 + k]; if (!limb) { ax = 0; ay = -1; } // long direction of this piece of the body, downwards
                    double X = m.P[i * 3], Y = m.P[i * 3 + 1], Z = m.P[i * 3 + 2]; f[i * 4] = (float)(X * ax + Y * ay); f[i * 4 + 1] = (float)(-X * ay + Y * ax + Z * 0.9); f[i * 4 + 2] = d < 0 ? 0 : Math.Min(1, w2 * 2.2f) * (limb ? 1 : 0.5f); f[i * 4 + 3] = (float)Sm(0.52, 0.8, share); which[i] = piece;
                }
                for (int t = 0; t + 2 < m.I.Length; t += 3) { int a = (int)m.I[t], b = (int)m.I[t + 1], c = (int)m.I[t + 2]; if (which[a] != which[b] || which[b] != which[c]) f[a * 4 + 3] = f[b * 4 + 3] = f[c * 4 + 3] = 0; } // no crease across the border, where the directions differ
            }
            m.Set("aF", f, 4);
        }
    }
}
