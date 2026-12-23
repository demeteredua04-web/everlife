using System;
using System.Collections.Generic;
using Everlife.Core;
using Everlife.Geometry;

namespace Everlife.People
{
    // Port of src/render/people/trims.ts: buttons, zips, belts, bows, cords, collars, ties and pockets for the sewn
    // clothes, and headscarves, caps, scarves and hair bows.
    //   Trims.cs           bows, skin weights, everything that belongs to a garment (Extras)
    //   Trims.Headwear.cs  headwear and what it does to the hair
    // Material names: "trim|#rrggbb|kind|units", kind = fem (metal), gomb (button), anyag (cloth), units = depth offset;
    // parts cut from the garment's own cloth (Piece.cloth, Hat) use Fabrics.FabricMat instead. See SHADERS-clothes.md.
    // Pure functions of their arguments; safe on background threads.
    public static partial class Trims
    {
        const int HEAD = 4, NECK = 3, CHEST = 2;
        /// <summary>kind: fem, gomb or anyag. cloth: "minta" = cut from the garment's own cloth with its pattern, "szaten" = satin; empty = plain material in colour c.</summary>
        public sealed class Piece { public MeshData g; public string c, kind, cloth; }

        /// <summary>Name of the plain material for a piece (trimMat in the browser game).</summary>
        public static string TrimMat(string c, string kind, int units = -900) => "trim|" + c + "|" + kind + "|" + units;

        static double Sm(double a, double b, double t) => Sewing.Sm(a, b, t);
        static double Lp(double a, double b, double t) => a + (b - a) * t;
        const double Tau = Math.PI * 2;

        /// <summary>Skin weights by height for small things on the trunk. Changes g and returns it.</summary>
        public static MeshData Torso(MeshData g, BodyShape S)
        {
            int n = g.VertexCount; float[] si = new float[n * 4], sw = new float[n * 4]; double y0 = S.J["spine"][1], y1 = S.J["chest"][1];
            for (int i = 0; i < n; i++) { double y = g.P[i * 3 + 1], a = Sm(y0 - 0.03, y0 + 0.08, y), b = Sm(y1 - 0.06, y1 + 0.06, y); si[i * 4 + 1] = 1; si[i * 4 + 2] = 2; sw[i * 4] = (float)(1 - a); sw[i * 4 + 1] = (float)(a * (1 - b)); sw[i * 4 + 2] = (float)(a * b); }
            g.Set(Sewing.SkinIndex, si, 4); g.Set(Sewing.SkinWeight, sw, 4); return g;
        }
        /// <summary>One mesh without shared vertices, with positions and normals only.</summary>
        static MeshData Clean(List<MeshData> l)
        {
            int n = 0; foreach (var g in l) n += g.I?.Length ?? g.VertexCount; var r = new MeshData { P = new float[n * 3], N = new float[n * 3] }; int o = 0;
            foreach (var g in l) { int m = g.I?.Length ?? g.VertexCount; for (int i = 0; i < m; i++, o += 3) { int v = (g.I != null ? g.I[i] : i) * 3; for (int d = 0; d < 3; d++) { r.P[o + d] = g.P[v + d]; r.N[o + d] = g.N[v + d]; } } } return r;
        }

        /// <summary>A strip along a curve, w(t) wide on both sides; flat shaded.</summary>
        static MeshData Ribbon(V3[] pts, Func<double, double> w)
        {
            const int N = 18; var P = new Catmull(pts).Sample(N); var e = new V3[(N + 1) * 2];
            for (int k = 0; k <= N; k++) { var t = P[Math.Min(N, k + 1)] - P[Math.Max(0, k - 1)]; var up = new V3(-t.y, t.x, 0).Normalized; double q = w((double)k / N); e[k * 2] = new V3(P[k].x + up.x * q, P[k].y + up.y * q, P[k].z); e[k * 2 + 1] = new V3(P[k].x - up.x * q, P[k].y - up.y * q, P[k].z); }
            var p = new float[N * 18]; var ix = new int[N * 6]; int o = 0; void Put(V3 v) { p[o] = (float)v.x; p[o + 1] = (float)v.y; p[o + 2] = (float)v.z; ix[o / 3] = o / 3; o += 3; }
            for (int i = 0; i < N; i++) { V3 a = e[i * 2], b = e[i * 2 + 1], c = e[i * 2 + 2], d = e[i * 2 + 3]; Put(a); Put(b); Put(d); Put(a); Put(d); Put(c); }
            return new MeshData { P = p, N = Sewing.VertexNormals(p, ix) };
        }
        /// <summary>A ribbon bow on a surface: two loops, a knot, two hanging ends. s: size, tail: length of the ends in s.</summary>
        public static MeshData Bow(double x, double y, double z, double s, double tail, Surf S = null)
        {
            var L = new List<MeshData>(5); double Zz(double px, double py, double d) => (S != null ? Math.Max(z - 0.03 * s * 10, S(px, py)) : z) + d;
            for (int e = -1; e <= 1; e += 2)
            {
                L.Add(Ribbon(new[] { new V3(x, y, z + 0.1 * s), new V3(x + e * 0.5 * s, y + 0.22 * s, z + 0.32 * s), new V3(x + e * 1.05 * s, y + 0.12 * s, z + 0.2 * s), new V3(x + e * 1.0 * s, y - 0.12 * s, z + 0.08 * s), new V3(x + e * 0.45 * s, y - 0.1 * s, z + 0.06 * s), new V3(x, y, z + 0.06 * s) }, t => s * (0.1 + 0.24 * Math.Pow(Math.Sin(Math.PI * t), 0.7))));
                V3 End(double t) { double X = x + e * (0.12 + 0.5 * t) * s * (tail > 3 ? 0.7 : 1), Y = y - tail * s * t; return new V3(X, Y, Zz(X, Y, 0.08 * s)); }
                L.Add(Ribbon(new[] { End(0), End(0.33), End(0.66), End(1) }, t => s * (0.1 + 0.14 * t)));
            }
            L.Add(Prim.Sphere(0.17 * s, 10, 8).Scale(1, 1.15, 0.8).Translate(x, y, z + 0.14 * s)); return Clean(L);
        }

        static readonly HashSet<string> Shut = new HashSet<string> { "ing_nyakkendo", "ing_csokor", "galleros_ruha" };

        /// <summary>
        /// The small parts of a garment. geos: the body, then the garment's own meshes (with triangles and skin indices);
        /// open, hem: Cut values of the garment's first piece (0 and 1 if it has none).
        /// </summary>
        public static List<Piece> Extras(IList<string> kinds, IList<string> colors, string id, IList<MeshData> geos, BodyShape S, Sewing.Body B, string slot, double open, double hem) => new Maker(kinds, colors, id, geos, S, B, slot, open, hem).All();

        sealed class Maker
        {
            readonly IList<string> kinds, colors; readonly string id, slot, c0, c1; readonly IList<MeshData> geos; readonly BodyShape S; readonly Sewing.Body B; readonly double open, hem, U, ny, waist, spine, chest; readonly Dictionary<string, double[]> J; readonly Surf F; readonly List<Piece> o = new List<Piece>();
            public Maker(IList<string> kinds, IList<string> colors, string id, IList<MeshData> geos, BodyShape S, Sewing.Body B, string slot, double open, double hem)
            {
                this.kinds = kinds; this.colors = colors; this.id = id; this.geos = geos; this.S = S; this.B = B; this.slot = slot; this.open = open; this.hem = hem; J = S.J; U = S.height / 1.72; ny = J["neck"][1]; spine = J["spine"][1]; chest = J["chest"][1]; waist = spine + 0.045 * U;
                c0 = colors[0]; c1 = colors.Count > 1 && colors[1] != null ? colors[1] : "#8a6a4b"; F = Jewels.Front(geos, J["thighL"][1] - 0.12 * U, ny + 0.05 * U, U, 0);
            }
            void Add(MeshData g, string c, string kind) => o.Add(new Piece { g = Torso(g, S), c = c, kind = kind });

            /// <summary>How far the garment reaches at a height, all around.</summary>
            Func<double, double> Ring(double y)
            {
                const int N = 48; const double T = 6.28318; var R = new float[N]; double cz = Sewing.ZAt(B, y);
                foreach (var g in geos) { var p = g.P; var b = Sewing.Bones4(g); for (int i = 0, n = g.VertexCount; i < n; i++) { if (Math.Abs(p[i * 3 + 1] - y) > 0.012 * U) continue; float q = b[i * 4]; if (q > 2 && q < 13) continue; double x = p[i * 3], z = p[i * 3 + 2] - cz; if (Math.Abs(x) > 0.24 * U) continue; int a = (int)(Math.Floor((Math.Atan2(x, z) / T + 1) * N + 0.5) % N); R[a] = (float)Math.Max(R[a], Math.Sqrt(x * x + z * z)); } }
                var q0 = new float[N]; for (int r = 0; r < 4; r++) { Array.Copy(R, q0, N); for (int i = 0; i < N; i++) R[i] = (float)Math.Max(R[i] * 0.985, ((double)q0[(i + 1) % N] + q0[(i + N - 1) % N]) / 2); }
                return a => { double f = ((a / T + 1) % 1) * N; int i = (int)f; return Lp(R[i % N], R[(i + 1) % N], f - i); };
            }
            void Strip(double y, double h, double off, string c, string metal)
            {
                var l = Sewing.Belt(S, B, y, h, off, Sewing.Linear(c), metal != null ? Sewing.Linear(metal) : null, Ring(y));
                for (int i = 0; i < l.Count; i++) o.Add(new Piece { g = Plain(l[i]), c = i > 0 ? metal : c, kind = i > 0 ? "fem" : "anyag" });
            }
            static MeshData Plain(MeshData g) { foreach (var a in new[] { "aTint", "aTwo", "aCut", "aF", "aRib" }) g.Extra.Remove(a); return g; }

            /// <summary>Shirt collar: stands around the neck, folds over and lies down on the shoulders and chest.</summary>
            void Collar(double gap, double low, double w0, double w1, string c)
            {
                const int C = 57, Q = 9; double cz = Sewing.ZAt(B, ny + 0.012 * U); var near = new List<double>();
                for (int k = 1; k < geos.Count; k++) { var p = geos[k].P; for (int i = 0; i < p.Length; i += 3) if (p[i + 1] > ny - 0.09 * U && p[i + 1] < ny + 0.012 * U && Math.Abs(p[i]) < 0.14 * U) { near.Add(p[i]); near.Add(p[i + 1]); near.Add(p[i + 2]); } }
                double High(double x, double z) { double m = -9, e = 0.011 * U; for (int i = 0; i < near.Count; i += 3) if (near[i + 1] > m && Math.Abs(near[i] - x) < e && Math.Abs(near[i + 2] - z) < e) m = near[i + 1]; return m; }
                var X = new double[C, Q]; var Y = new double[C, Q]; var Z = new double[C, Q]; double[] sa = new double[C], ca = new double[C], yf = new double[C];
                for (int j = 0; j < C; j++)
                {
                    double u = ((double)j / (C - 1)) * 2 - 1, q = Math.Abs(u), a = Math.PI + u * (Math.PI - gap), rn = Math.Min(0.085 * U, Sewing.BodyAt(B, a, ny + 0.012 * U)) + 0.004 * U, w = Lp(w0, w1, Sm(0.62, 1, q)) * U; sa[j] = Math.Sin(a); ca[j] = Math.Cos(a); yf[j] = ny + Lp(0.014, low, Sm(0.3, 1, q)) * U; int i = 0;
                    void Put(double r, double y) { X[j, i] = sa[j] * r; Y[j, i] = y; Z[j, i] = cz + ca[j] * r; i++; }
                    Put(rn, yf[j] - 0.03 * U); Put(rn + 0.001 * U, yf[j] - 0.014 * U); Put(rn + 0.0025 * U, yf[j] - 0.002 * U); Put(rn + 0.005 * U, yf[j] + 0.0015 * U); Put(rn + 0.008 * U, yf[j] - 0.002 * U); for (int k = 1; k <= Q - 5; k++) { double t = (double)k / (Q - 5); Put(rn + (0.009 + 0.011 * t) * U + w * t * 0.34, yf[j] - 0.003 * U - w * t * 0.92); }
                }
                // the fold lies smoothly: lifting is evened out along the edge
                double[] d = new double[C], b = new double[C];
                void Blur() { for (int j = 0; j < C; j++) b[j] = Math.Max(Math.Max(d[j], d[Math.Max(0, j - 1)]), d[Math.Min(C - 1, j + 1)]); for (int k = 0; k < 5; k++) { for (int j = 0; j < C; j++) d[j] = (b[Math.Max(0, j - 1)] + b[j] * 2 + b[Math.Min(C - 1, j + 1)]) / 4; var s = b; b = d; d = s; } }
                for (int i = 5; i < Q; i++)
                {
                    for (int j = 0; j < C; j++) { double h = High(X[j, i], Z[j, i]); d[j] = h > Y[j, i] - 0.004 * U && h < yf[j] + 0.004 * U ? (h + 0.004 * U - Y[j, i]) * (1 - Sm(0.3, 0.7, ca[j])) : 0; } Blur(); for (int j = 0; j < C; j++) Y[j, i] += b[j];
                    for (int j = 0; j < C; j++) d[j] = ca[j] > 0 ? Math.Max(0, F(X[j, i], Y[j, i]) + 0.004 * U - Z[j, i]) * Sm(0, 0.35, ca[j]) : 0; Blur(); for (int j = 0; j < C; j++) Z[j, i] += b[j];
                }
                var M = new Sewing.Mesher(C * Q, C * Q * 6); for (int j = 0; j < C; j++) for (int i = 0; i < Q; i++) { if (i < 4) M.Bone(NECK, 0.45).Bone(CHEST, 0.55); else M.Bone(CHEST, 0.85).Bone(NECK, 0.15); M.V(X[j, i], Y[j, i], Z[j, i], sa[j], 0.3, ca[j], sa[j], ca[j], Y[j, i] / U, 0, 1); }
                M.Grid(C, Q, 0, false); var l = Sewing.Linear(c); o.Add(new Piece { g = M.Done(l, l), c = c, kind = "anyag", cloth = "minta" });
            }

            /// <summary>Flat strip of cloth on the chest (tie, pocket).</summary>
            void Panel(double y1, double y2, Func<double, double, double> x, Func<double, double, double> off, string c, string cloth, int R = 22, int C = 7)
            {
                var M = new Sewing.Mesher(R * C, R * C * 6); for (int i = 0; i < R; i++) for (int j = 0; j < C; j++) { double t = (double)i / (R - 1), u = ((double)j / (C - 1)) * 2 - 1, X = x(t, u), y = Lp(y1, y2, t) - (cloth == "szaten" ? 0.02 * U * (1 - Math.Abs(u)) * Sm(0.9, 1, t) : 0), k = Sm(spine, chest, y); M.Bone(CHEST, k).Bone(1, 1 - k).V(X, y, F(X, y) + off(t, u) * U, 0, 0, 1, X / (0.15 * U), 1, y / U, 0, 1); }
                M.Grid(R, C, 0, false); var l = Sewing.Linear(c); o.Add(new Piece { g = M.Done(l, l), c = c, kind = "anyag", cloth = cloth });
            }
            /// <summary>Pocket on the outside of a trouser leg.</summary>
            void Flap(int s, double cz, double y1, double y2, double off, string c, double ww)
            {
                const int R = 5, C = 7; var M = new Sewing.Mesher(R * C, R * C * 6);
                for (int i = 0; i < R; i++) for (int j = 0; j < C; j++)
                    {
                        double y = Lp(y1, y2, (double)i / (R - 1)), z = cz + ((double)j / (C - 1) * 2 - 1) * ww, m = 0, e = 0.022 * U; for (int k = 1; k < geos.Count; k++) { var p = geos[k].P; for (int q = 0; q < p.Length; q += 3) if ((double)p[q] * s > m && Math.Abs(p[q + 1] - y) < e && Math.Abs(p[q + 2] - z) < e) m = (double)p[q] * s; }
                        bool edge = i == 0 || i == R - 1 || j == 0 || j == C - 1; M.Bone(s > 0 ? 13 : 16, 1).V(s * (m + (edge ? -0.002 : off) * U), y, z, s, 0, 0, 0, 1, 0, 1, 1);
                    }
                M.Grid(R, C, 0, false); o.Add(new Piece { g = M.Bare(), c = c, kind = "anyag" });
            }
            void Buttons()
            {
                bool low = slot == "also", zk = id == "noi_zako" || id == "ferfi_zako", big = slot == "kabat" || id == "kantaros_ruha", top = slot == "felso";
                double y1 = low ? waist - 0.018 * U : ny - (id == "henley" ? 0.03 : kinds.Contains("gallér") && !Shut.Contains(id) && open < 0.1 ? 0.165 : 0.13) * U - (open > 0.1 ? 0.06 * U : 0);
                double y0 = low ? y1 - 0.001 : id == "henley" ? y1 - 0.1 * U : slot == "egybe" || hem > 0.15 && hem < 0.25 && top ? waist + (top ? 0.035 * U : 0) - (id == "kantaros_ruha" ? 0.26 : 0) * U : Math.Max(J["thighL"][1], Lp(spine, chest, (hem - 1.19) / 1.61)) + 0.03 * U;
                double r = (big ? 0.0085 : low ? 0.0075 : 0.0052) * U; double[] xs = id == "ballonkabat" ? new[] { -0.055, 0.055 } : new[] { id == "ferfi_zako" ? 0.04 : id == "kiskabat" ? 0.028 : open > 0.05 ? (open * 0.1 + 0.014) * (id == "noi_zako" ? 0.4 : 1) : 0 };
                int n = id == "ferfi_zako" ? 2 : id == "noi_zako" ? 1 : low ? 1 : (int)Math.Max(2, Js.Round((y1 - y0) / ((big ? 0.085 : 0.07) * U))); var L = new List<MeshData>(xs.Length * n);
                foreach (double x0 in xs) for (int i = 0; i < n; i++)
                    {
                        double y = zk ? waist + (0.02 - i * 0.1) * U : n == 1 ? y1 : Lp(y1, y0, (double)i / (n - 1)), x = x0 * U, z = F(x, y), t = Math.Atan2(F(x, y - 0.012 * U) - F(x, y + 0.012 * U), 0.024 * U);
                        L.Add(Prim.Cylinder(r, r * 0.94, 0.0028 * U, 16).Rotate(Math.PI / 2 - Js.Clamp(t, -0.4, 0.4), 0, 0).Rotate(0, Js.Clamp(Math.Atan2(F(x - 0.01 * U, y) - F(x + 0.01 * U, y), 0.02 * U), -0.45, 0.45), 0).Translate(x, y, z + 0.0016 * U));
                    }
                Add(Clean(L), c1, low ? "fem" : "gomb");
            }

            public List<Piece> All()
            {
                bool inShirt = id == "inges_pulover" || id == "nyakkendos_pulover";
                foreach (string k in kinds) switch (k)
                    {
                        case "gallér":
                            if (id == "galleros_ruha") Collar(0.1, -0.022, 0.045, 0.05, c1); else if (kinds.Contains("nyakkendo") || kinds.Contains("csokor") || inShirt) Collar(0.13, -0.016, 0.036, 0.052, inShirt ? c1 : c0); else Collar(open > 0.1 ? 1.0 : 0.62, -0.03, 0.038, 0.062, c0); break;
                        case "nyakkendo":
                            {
                                bool v = id == "nyakkendos_pulover"; string c = v ? "#2b3247" : c1; double y = ny - 0.012 * U;
                                Panel(y - 0.02 * U, v ? ny - 0.125 * U : waist + 0.015 * U, (t, u) => u * Lp(0.013, v ? 0.022 : 0.036, t) * U, (t, u) => 0.006 + 0.003 * (1 - u * u), c, "szaten"); Panel(y + 0.004 * U, y - 0.03 * U, (t, u) => u * Lp(0.02, 0.012, t) * U, (t, u) => 0.011 + 0.006 * (1 - u * u), c, "szaten", 6, 9); break;
                            }
                        case "csokor": { double y = ny - 0.016 * U; Add(Bow(0, y, F(0, y) + 0.009 * U, 0.042 * U, 0.12), c1, "anyag"); break; }
                        case "zsebek":
                            if (slot == "felso") { double y0 = J["hips"][1] + 0.05 * U, h = 0.13 * U; Panel(y0 + h, y0, (t, u) => u * Lp(0.075, 0.12, Sm(0.25, 0.75, t)) * U, (t, u) => Math.Abs(u) > 0.98 || t > 0.98 || t < 0.02 ? 0.001 : 0.007, c0, "minta", 12, 15); }
                            else if (slot == "also") for (int s = -1; s <= 1; s += 2) { double y0 = Lp(J["thighL"][1], J["shinL"][1], 0.62), h = 0.15 * U, w = 0.058 * U, cz = J["shinL"][2] - 0.005 * U; Flap(s, cz, y0 + h / 2, y0 - h / 2, 0.011, c0, w); Flap(s, cz, y0 + h / 2 + 0.008 * U, y0 + h * 0.18, 0.016, c0, w * 1.05); }
                            break;
                        case "gombok": Buttons(); break;
                        case "cipzar":
                            {
                                double y1 = ny + 0.005 * U, y0 = id == "cipzaras_nyaku" ? ny - 0.14 * U : id == "sidzseki" ? J["thighL"][1] : waist + 0.03 * U; var pts = new V3[25]; for (int i = 0; i <= 24; i++) { double y = Lp(y1, y0, i / 24.0); pts[i] = new V3(0, y, Math.Min(F(0, y), F(0, y - 0.02 * U) + 0.01 * U) + 0.0006 * U); }
                                Add(Clean(new List<MeshData> { Prim.Tube(pts, 48, 0.0028 * U, 6) }), c1, "fem"); break;
                            }
                        case "ov": Strip(waist - 0.012 * U, 0.024, 0.0035, slot == "also" ? "#26201d" : c1, "#d9b45a"); break;
                        case "derekpant": if (id != "kantaros_nadrag") Strip(waist - 0.014 * U, 0.032, 0.0022, c0, null); else Strip(waist - 0.014 * U, 0.03, 0.002, c0, null); break;
                        case "megkoto": { double y = waist - 0.004 * U, x = 0.035 * U; Strip(y, 0.034, 0.004, c0, null); if (slot == "egybe" || id == "ballonkabat") Add(Bow(x, y, F(x, y) + 0.006 * U, 0.034 * U, 5, F), c0, "anyag"); break; }
                        case "nyakmasni": case "masni": { bool top = id == "masnis_bluz"; double y = top ? ny - 0.03 * U : ny - 0.135 * U; Add(Bow(0, y, F(0, y) + 0.002 * U, (top ? 0.034 : 0.017) * U, top ? 4.2 : 1.7, F), c1, "anyag"); break; }
                        case "zsinor":
                            {
                                bool nk = slot == "felso"; double y = nk ? ny - 0.045 * U : waist - 0.035 * U; var L = new List<MeshData>(2);
                                for (int e = -1; e <= 1; e += 2) { var pts = new V3[4]; for (int i = 0; i < 4; i++) { double t = i == 0 ? 0 : i == 1 ? 0.3 : i == 2 ? 0.65 : 1, X = e * (nk ? 0.03 : 0.008 + 0.012 * t) * U, Y = y - t * (nk ? 0.12 : 0.09) * U; pts[i] = new V3(X, Y, F(X, Y) + 0.004 * U); } L.Add(Prim.Tube(pts, 16, 0.0022 * U, 6)); }
                                Add(Clean(L), c1, "anyag"); break;
                            }
                    }
                return o;
            }
        }
    }
}
