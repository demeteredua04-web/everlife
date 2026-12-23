using System;
using System.Collections.Generic;
using Everlife.Core;
using Everlife.Geometry;

namespace Everlife.People
{
    // Port of src/render/people/vestment.ts: what priests wear over the alb or cassock (chasuble, phelonion, epitrachelion, klobuk).
    //   Vestments.cs        meshes
    //   Vestments.Paint.cs  the embroidered textures, painted in code
    // Materials: "papi|szovet|<id>" and "papi|epi|<id>" (textures from Vestments.Paint), "papi|arany" (gold hem), "papi|klobuk" (black felt).
    // Roughness, metalness and depth offsets are in SHADERS-clothes.md. Pure functions; safe on background threads.
    public static partial class Vestments
    {
        public sealed class Def { /// <summary>romai, gotikus or felon</summary>
            public string kind, @base, panel; /// <summary>Colour of the epitrachelion; empty = none.</summary>
            public string epi; /// <summary>With klobuk: hair under it is flattened like under "kotott_sapka".</summary>
            public bool hat; }
        public static readonly string[] Ids = { "romai_feher", "romai_bordo", "gotikus", "felon_arany", "felon_kek" };
        static readonly Dictionary<string, Def> Table = new Dictionary<string, Def>
        {
            ["romai_feher"] = new Def { kind = "romai", @base = "#f3ecdc", panel = "#ead9b0" }, ["romai_bordo"] = new Def { kind = "romai", @base = "#7a1f2b", panel = "#8f2a35" }, ["gotikus"] = new Def { kind = "gotikus", @base = "#efe6d2", panel = "#7a1f2b" },
            ["felon_arany"] = new Def { kind = "felon", @base = "#dcc188", panel = "#c79a3e", epi = "#e3cb94", hat = true }, ["felon_kek"] = new Def { kind = "felon", @base = "#274b7c", panel = "#1d3a63", epi = "#2c5389", hat = true }
        };
        /// <summary>null for an unknown id.</summary>
        public static Def Of(string id) => id != null && Table.TryGetValue(id, out var v) ? v : null;

        const int AN = 96, YN = 90, N = 192, R = 46;
        static double Sm(double a, double b, double t) => Sewing.Sm(a, b, t);
        static double Lp(double a, double b, double t) => a + (b - a) * t;
        static double Aside(double a) => Math.Abs(a > Math.PI ? a - 2 * Math.PI : a);

        /// <summary>worn: the body and all clothes under the vestment (with triangles and skin indices).</summary>
        public static List<Part> Make(string id, IList<MeshData> worn, BodyShape S, HeadMap H) { var v = Of(id); return v == null ? new List<Part>() : new Maker(id, v, worn, S, H).All(); }

        sealed class Maker
        {
            readonly string id; readonly Def v; readonly List<MeshData> worn; readonly BodyShape S; readonly HeadMap H; readonly double U, ny, cz, th, kn, spine, chest, arm, elb, wr, yl, yt, dy; readonly bool romai, orth, arms; readonly List<Part> o = new List<Part>(); float[] T0, T1;
            public Maker(string id, Def v, IList<MeshData> worn, BodyShape S, HeadMap H)
            {
                this.id = id; this.v = v; this.worn = new List<MeshData>(worn); this.S = S; this.H = H; var J = S.J; U = S.height / 1.72; ny = J["neck"][1]; cz = J["chest"][2] - 0.005 * U; th = J["thighL"][1]; kn = J["shinL"][1]; spine = J["spine"][1]; chest = J["chest"][1]; arm = J["armL"][1]; elb = J["foreL"][1]; wr = J["handL"][1];
                romai = v.kind == "romai"; orth = v.kind == "felon"; arms = !romai; yl = kn - 0.25 * U; yt = ny + 0.012 * U; dy = (yt - yl) / (YN - 1);
            }
            /// <summary>Trunk and leg bones by height, scaled by k.</summary>
            void Trunk(Sewing.Mesher M, double y, double x, double k = 1)
            {
                double a = Sm(spine - 0.03 * U, spine + 0.08 * U, y);
                if (a > 0.01) { double b = Sm(chest - 0.06 * U, chest + 0.06 * U, y); M.Bone(0, (1 - a) * k).Bone(1, a * (1 - b) * k).Bone(2, a * b * k); }
                else { double l = Sm(th + 0.05 * U, kn, y), s = Js.Clamp(x / (0.2 * U) + 0.5), wh = 1 - l * 0.55; M.Bone(0, wh * k).Bone(13, (1 - wh) * s * k).Bone(16, (1 - wh) * (1 - s) * k); }
            }
            /// <summary>Bones of a point of the mantle; over the arms it follows them.</summary>
            void Bones(Sewing.Mesher M, V3 p, double sd)
            {
                double s = arms ? sd : 0, x = Math.Abs(p.x), k = s * Sm(0.13 * U, 0.235 * U, x) * 0.96 * Sm(elb - 0.22 * U, elb - 0.08 * U, p.y), e = Sm(elb + 0.06 * U, elb - 0.06 * U, p.y) * 0.8, cl = Sm(0.06 * U, 0.15 * U, x) * Sm(arm - 0.06 * U, arm + 0.03 * U, p.y) * 0.5 * (1 - k); bool L = p.x > 0;
                Trunk(M, p.y, p.x, 1 - k - cl); if (cl > 0.01) M.Bone(L ? 5 : 6, cl); if (k > 0.01) M.Bone(L ? 7 : 10, k * (1 - e)).Bone(L ? 8 : 11, k * e);
            }
            void Put(Sewing.Mesher M, string mat, bool uv = false) { var g = M.Bare(false); if (uv) g.UV = M.F01(); g.Material = "papi|" + mat; o.Add(new Part { mesh = g, material = g.Material }); }

            /// <summary>Two bands sewn together in front, with fringes.</summary>
            void Epitrachelion()
            {
                const int R = 70, Q = 11; double y1 = ny - 0.01 * U, y0 = kn - 0.12 * U; var F = Jewels.Front(worn, y0 - 0.05 * U, ny + 0.05 * U, U, 5); var M = new Sewing.Mesher(R * Q, R * Q * 6);
                for (int i = 0; i < R; i++) for (int j = 0; j < Q; j++) { double t = (double)i / (R - 1), u = ((double)j / (Q - 1)) * 2 - 1, y = Lp(y1, y0, t), x = u * Lp(0.062, 0.088, t) * U; Trunk(M, y, x); M.V(x, y, F(x, y) + 0.008 * U, u * 0.3, 0.05, 1, u * 0.5 + 0.5, 1 - t, 0, 0, 0); if (i < R - 1 && j < Q - 1) { int a = i * Q + j; M.Tri(a, a + Q, a + 1); M.Tri(a + 1, a + Q, a + Q + 1); } }
                Put(M, "epi|" + id, true); worn.Add(o[o.Count - 1].mesh);
            }

            /// <summary>How far body and arms reach in each direction: T0 without, T1 with the arms.</summary>
            void Envelope()
            {
                T0 = new float[YN * AN]; T1 = new float[YN * AN];
                foreach (var g in worn)
                {
                    var p = g.P; var b = Sewing.Bones4(g); for (int i = 0, n = g.VertexCount; i < n; i++)
                    {
                        double y = p[i * 3 + 1]; float q = b[i * 4]; if (y > yt || y < yl || q == 4) continue; double x = p[i * 3], z = p[i * 3 + 2] - cz, f = (y - yl) / dy, a = ((Math.Atan2(x, z) / 6.28319 + 1) % 1) * AN; float r = (float)Math.Sqrt(x * x + z * z); bool lim = q >= 7 && q <= 12, t0 = !lim || y > arm + 0.015 * U, t1 = y > wr;
                        int j0 = (int)Math.Floor(f), j1 = Math.Min(YN - 1, (int)Math.Ceiling(f)), k0 = (int)Math.Floor(a) % AN, k1 = ((int)Math.Floor(a) + 1) % AN; Mark(j0 * AN + k0); Mark(j0 * AN + k1); Mark(j1 * AN + k0); Mark(j1 * AN + k1);
                        void Mark(int e) { if (t0 && r > T0[e]) T0[e] = r; if (t1 && r > T1[e]) T1[e] = r; }
                    }
                }
                var o = new float[YN * AN];
                foreach (var D in new[] { T0, T1 })
                {
                    for (int e = (YN - 1) * AN - 1; e >= 0; e--) D[e] = (float)Math.Max(D[e], D[e + AN] - 0.02 * dy);
                    for (int r = 0; r < 5; r++) { Array.Copy(D, o, o.Length); for (int j = 0; j < YN; j++) for (int k = 0; k < AN; k++) { int e = j * AN; double l = ((double)o[e + (k + AN - 1) % AN] + o[e + (k + 1) % AN]) / 2; D[e + k] = (float)Math.Max(o[e + k] * 0.75 + l * 0.25, l); } }
                }
            }
            double At(float[] D, double a, double y)
            {
                double f = Js.Clamp((y - yl) / dy, 0, YN - 1.001); int j = (int)f; double u = f - j, g = ((a / 6.28319 + 2) % 1) * AN; int k = (int)g; double w = g - k; int k1 = j * AN + k % AN, k2 = j * AN + (k + 1) % AN;
                return Lp(Lp(D[k1], D[k2], w), Lp(D[k1 + AN], D[k2 + AN], w), u);
            }
            static double Side(double a) { double q = Aside(a); return Sm(0.95, 1.32, q) * (1 - Sm(1.85, 2.2, q)); }
            double Hem(double a)
            {
                double q = Aside(a); bool bk = q > 1.57; if (romai) return Lp(bk ? kn + 0.1 * U : kn + 0.13 * U, arm + 0.028 * U, bk ? 1 - Sm(1.98, 2.16, q) : Sm(0.86, 1.02, q)); if (!orth) return Lp(kn - 0.03 * U, elb - 0.075 * U, Side(a));
                return bk ? Lp(kn - 0.14 * U, elb - 0.03 * U, 1 - Sm(1.6, 1.86, q)) : Lp(spine + 0.05 * U, elb - 0.03 * U, Sm(0.5, 1.3, q));
            }
            void Mantle()
            {
                var G = new V3[R * N]; var side = new double[N]; double ease = (romai ? 0.012 : 0.017) * U;
                for (int j = 0; j < N; j++)
                {
                    double a = ((double)j / N) * Math.PI * 2, h = Hem(a), sa = Math.Sin(a), ca = Math.Cos(a), wave = Math.Sin(a * 9 + 0.6); side[j] = Side(a); double s = arms ? side[j] : 0;
                    for (int i = 0; i < R; i++)
                    {
                        double t = (double)i / (R - 1), y = Lp(yt, h, Math.Pow(t, 1.15)), r0 = At(T0, a, y), r1 = At(T1, a, y), fold = romai ? 0 : 0.0075 * U * wave * Sm(0.35, 1, t) * (1 - s * 0.7);
                        double r = Math.Max(Lp(r0, Math.Max(r0, r1), s) + ease + (romai ? 0.042 * U * Sm(spine, kn, y) : 0.03 * U * Sm(0.3, 1, t) * (1 - s) + (orth && ca < 0 ? 0.05 * U * Sm(0.4, 1, t) * -ca : 0)) + fold, 0.074 * U); G[i * N + j] = new V3(sa * r, y, cz + ca * r);
                    }
                }
                var P = new float[R * N * 3]; for (int i = 0; i < G.Length; i++) { P[i * 3] = (float)G[i].x; P[i * 3 + 1] = (float)G[i].y; P[i * 3 + 2] = (float)G[i].z; }
                var ix = new int[(R - 1) * N * 6]; int c = 0; for (int i = 0; i < R - 1; i++) for (int j = 0; j < N; j++) { int a = i * N + j, b = i * N + (j + 1) % N; ix[c++] = a; ix[c++] = a + N; ix[c++] = b; ix[c++] = b; ix[c++] = a + N; ix[c++] = b + N; }
                var nr = Sewing.VertexNormals(P, ix); V3 Nr(int i) => new V3(nr[i * 3], nr[i * 3 + 1], nr[i * 3 + 2]);

                // front and back halves with their own place on the texture
                const int Mc = N / 2 + 1; double W = 1.5 * U, span = 1.5 * U; var M = new Sewing.Mesher(2 * R * Mc, 2 * R * Mc * 6);
                for (int bk = 0; bk < 2; bk++)
                {
                    int at = M.Count; for (int i = 0; i < R; i++) for (int j = 0; j < Mc; j++)
                        {
                            int jj = (bk != 0 ? N / 4 + j : j - N / 4 + N) % N; var q = G[i * N + jj]; var n = Nr(i * N + jj); Bones(M, q, side[jj]); M.V(q.x, q.y, q.z, n.x, n.y, n.z, bk != 0 ? 0.75 - q.x / W : 0.25 + q.x / W, 1 - (yt - q.y) / span, 0, 0, 0);
                            if (i < R - 1 && j < Mc - 1) { int e = at + i * Mc + j; M.Tri(e, e + Mc, e + 1); M.Tri(e + 1, e + Mc, e + Mc + 1); }
                        }
                }
                Put(M, "szovet|" + id, true);

                // gold hem along the edge and at the neck
                for (int hem = 0; hem < 2; hem++)
                {
                    int row = hem == 0 ? R - 1 : 0, e = row * N; double wd = hem != 0 ? 0.016 : orth ? 0.03 : 0.022; var K = new Sewing.Mesher(N * 2, N * 6);
                    for (int j = 0; j < N; j++)
                    {
                        V3 n = Nr(e + j), inn = (G[e + (j + 2) % N] - G[e + (j + N - 2) % N]).Normalized.Cross(n).Normalized, p = G[e + j]; if (inn.Dot(G[(row != 0 ? row - 3 : 3) * N + j] - p) < 0) inn = -inn;
                        for (int u = 0; u < 2; u++) { var q = p + inn * ((u == 0 ? -0.12 : 1) * wd * U) + n * (0.0016 * U); Bones(K, p, side[j]); K.V(q.x, q.y, q.z, n.x, n.y, n.z, 0, 0, 0, 0, 0); } int k = j * 2, m = ((j + 1) % N) * 2; K.Tri(k, k + 1, m); K.Tri(m, k + 1, m + 1);
                    }
                    Put(K, "arany");
                }
            }

            /// <summary>Black cylindrical hat with a veil falling down the back.</summary>
            void Klobuk()
            {
                const int C = 64, K = 9, VR = 30, VC = 41; double hs = S.head / 0.235, h0 = H.Hairline(0) * 0.98, mx = 0, mz = 0, ty = H.Top + 0.055 * hs; var B = new V3[C]; var M = new Sewing.Mesher(C * K + VR * VC, (C * K + VR * VC) * 6);
                for (int j = 0; j < C; j++) { double a = ((double)j / C) * Math.PI * 2; B[j] = H.At(Lp(h0, 1.62, Sm(0.5, 2.4, Aside(a))), a, 0.02 * hs); mx += B[j].x; mz += B[j].z; } mx /= C; mz /= C;
                for (int i = 0; i < K; i++) for (int j = 0; j < C; j++)
                    {
                        double t = Math.Min(1, (double)i / (K - 3)), a = ((double)j / C) * Math.PI * 2, f = (1 + 0.09 * t) * (i == K - 2 ? 0.93 : i == K - 1 ? 0.02 : 1), y = Lp(B[j].y, ty, t) + (i > K - 3 ? 0.006 * hs : 0); bool top = i > K - 3;
                        M.Bone(4, 1).V(mx + (B[j].x - mx) * f, y, mz + (B[j].z - mz) * f, top ? 0 : Math.Sin(a), top ? 1 : 0.05, top ? 0 : Math.Cos(a), 0, 0, 0, 0, 0); if (i < K - 1) { int c = i * C + j, d = i * C + (j + 1) % C; M.Tri(c, d, c + C); M.Tri(d, d + C, c + C); }
                    }
                int at = M.Count;
                for (int i = 0; i < VR; i++) for (int j = 0; j < VC; j++)
                    {
                        double t = (double)i / (VR - 1), u = ((double)j / (VC - 1)) * 2 - 1, a = Math.PI + u * Lp(1.6, 1.15, Sm(0.35, 1, t)); var bi = B[(int)(Js.Round(((a / (Math.PI * 2)) % 1 + 1) * C) % C)]; double y = Lp(ty, ny - 0.13 * U, t), bx = bi.x - mx, bz = bi.z - mz, hr = Math.Sqrt(bx * bx + bz * bz) * 1.1 + 0.004 * U, sh = Sm(ny + 0.17 * U, ny + 0.0 * U, y);
                        double body = At(T0, a, Math.Min(y, yt)) + 0.076 * U, r = Math.Max(Lp(hr, body, sh), hr * (1 - 0.05 * sh)) + 0.006 * U * Math.Sin(u * 14) * Sm(0.3, 0.8, t), zc = Lp(mz, cz, sh), hd = 1 - sh * 0.85, sa = Math.Sin(a), ca = Math.Cos(a);
                        M.Bone(4, hd).Bone(3, (1 - hd) * 0.3).Bone(2, (1 - hd) * 0.7).V(mx + sa * r, y, zc + ca * r, sa, 0.1, ca, 0, 0, 0, 0, 0); if (i < VR - 1 && j < VC - 1) { int c = at + i * VC + j; M.Tri(c, c + VC, c + 1); M.Tri(c + 1, c + VC, c + VC + 1); }
                    }
                Put(M, "klobuk");
            }
            public List<Part> All() { if (v.epi != null) Epitrachelion(); Envelope(); Mantle(); if (v.hat) Klobuk(); return o; }
        }
    }
}
