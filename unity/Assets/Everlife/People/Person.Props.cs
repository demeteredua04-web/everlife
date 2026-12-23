using System;
using System.Collections.Generic;
using Everlife.Core;
using Everlife.Geometry;

namespace Everlife.People
{
    /// <summary>
    /// Things people hold or work with (prop in character.ts, plateFood in food.ts). Where they hang: Rig.Hang(holder, …).
    /// In the space of a hand: y towards the thumb, z towards the fingers, x towards the palm (right hand) or the back of the hand (left hand).
    /// Materials are "kind|#rrggbb" as for furniture (matt, fenyes, fem, fa, szovet, level, viz, feny). Results are shared: do not change them.
    /// </summary>
    public static class Props
    {
        public sealed class Prop { public Holder holder; public List<MeshData> meshes; }
        static readonly Once<List<Prop>> Memo = new Once<List<Prop>>();
        /// <summary>pose, table, pot, food: Rig.Prop, PropTable, PropPot, PropFood. detail below 1 makes round things less smooth.</summary>
        public static List<Prop> Of(string pose, bool table = false, bool pot = false, string food = null, double detail = 1) => Memo.Get(pose + (table ? "+" : "") + (pot ? "#" : "") + food + "|" + detail.ToString("R", System.Globalization.CultureInfo.InvariantCulture), () => Make(pose, table, pot, food, detail));

        // ---- collecting shapes by material ----
        sealed class Kit
        {
            readonly List<string> order = new List<string>(); readonly Dictionary<string, List<MeshData>> by = new Dictionary<string, List<MeshData>>(StringComparer.Ordinal); readonly double detail;
            public Kit(double detail) { this.detail = detail; }
            int Seg(int n, int least) => detail >= 1 ? n : Math.Max(Math.Min(n, least), (int)Math.Ceiling(n * detail));
            Kit Add(MeshData g, string kind, string color, V3 p, V3 r, V3 s) { var q = g.ToNonIndexed().Apply(M4.Compose(p, Quat.Euler(r.x, r.y, r.z), s)); string m = kind + "|" + color; q.Material = m; if (!by.TryGetValue(m, out var l)) { by[m] = l = new List<MeshData>(); order.Add(m); } l.Add(q); return this; }
            public Kit Box(string kind, string c, double w, double h, double d, double x, double y, double z, double rad = 0.015, double rx = 0, double ry = 0, double rz = 0) { double m = Math.Min(w, Math.Min(h, d)); return Add(rad > 0.004 && m > 0.012 ? Prim.RoundedBox(w, h, d, detail < 0.5 ? 1 : rad > 0.03 ? 4 : 2, Math.Min(rad, m / 2.05)) : Prim.Box(w, h, d), kind, c, new V3(x, y, z), new V3(rx, ry, rz), V3.One); }
            public Kit Cyl(string kind, string c, double r1, double r2, double h, double x, double y, double z, double rx = 0, double ry = 0, double rz = 0, int seg = 20) => Add(Prim.Cylinder(r1, r2, h, Seg(seg, 6)), kind, c, new V3(x, y, z), new V3(rx, ry, rz), V3.One);
            public Kit Ball(string kind, string c, double r, double x, double y, double z, double sx = 1, double sy = 1, double sz = 1, int seg = 18) { seg = Seg(seg, 6); return Add(Prim.Sphere(r, seg, (int)Math.Ceiling(seg * 0.7)), kind, c, new V3(x, y, z), V3.Zero, new V3(sx, sy, sz)); }
            public Kit Lathe(string kind, string c, double x, double y, double z, int seg, params double[] pts) { var l = new List<double[]>(); for (int i = 0; i < pts.Length; i += 2) l.Add(new[] { pts[i], pts[i + 1] }); return Add(Prim.Lathe(l, Seg(seg, 12)), kind, c, new V3(x, y, z), V3.Zero, V3.One); }
            public Kit Tube(string kind, string c, double r, params double[] pts) { var l = new List<V3>(); for (int i = 0; i < pts.Length; i += 3) l.Add(new V3(pts[i], pts[i + 1], pts[i + 2])); return Add(Prim.Tube(l, Seg(16, 8), r, Seg(8, 5)), kind, c, V3.Zero, V3.Zero, V3.One); }
            /// <summary>One mesh per material, turned and moved into place.</summary>
            public List<MeshData> Build(M4 at) { var o = new List<MeshData>(); foreach (var m in order) { var g = MeshData.Merge(by[m]).Apply(at); g.Material = m; o.Add(g); } return o; }
        }
        static M4 At(double x, double y, double z, double rx = 0, double ry = 0, double rz = 0) => M4.Compose(new V3(x, y, z), Quat.Euler(rx, ry, rz), V3.One);
        /// <summary>Lying on the open palm.</summary>
        static M4 Palm(double z) => At(0.012, 0, z, 0, 0, Math.PI / 2);
        /// <summary>Held like a pen.</summary>
        static M4 Pen(double a = 0.32) => At(0, 0, 0, Math.PI / 2 - a);

        static List<Prop> Make(string pose, bool table, bool pot, string food, double detail)
        {
            var o = new List<Prop>(); Kit New() => new Kit(detail); void Put(Holder h, Kit x, M4 at) => o.Add(new Prop { holder = h, meshes = x.Build(at) }); var I = M4.Identity; var k = New(); var q = New(); const double PI = Math.PI;
            Kit Plate() => New().Lathe("fenyes", "#f3efe8", 0, 0, 0, 36, 0, 0, 0.06, 0.002, 0.075, 0.008, 0.118, 0.02, 0.117, 0.024, 0.074, 0.013, 0, 0.009);
            switch (pose)
            {
                case "eszik":
                    q = Plate(); if (!string.IsNullOrEmpty(food)) PlateFood(q, food); else q.Ball("matt", "#d9a441", 0.03, 0.03, 0.018, 0.01, 1.2, 0.6, 1).Ball("matt", "#6f9a4a", 0.026, -0.03, 0.016, 0.02, 1.1, 0.6, 1).Ball("matt", "#b5573f", 0.024, 0, 0.016, -0.035, 1.3, 0.6, 1);
                    k.Cyl("fem", "#d5d9db", 0.0028, 0.004, 0.15, 0, 0.055, 0, seg: 6).Ball("fem", "#d5d9db", 0.013, 0, 0.142, 0, 0.95, 1.5, 0.4); if (table) Put(Holder.Work, q, I); else Put(Holder.HandL, q, Palm(0.05)); Put(Holder.HandR, k, Pen()); break;
                case "iszik": k.Lathe("fenyes", "#5d8a9c", 0.014, 0, 0, 24, 0, -0.045, 0.032, -0.045, 0.037, -0.03, 0.038, 0.05, 0.034, 0.05, 0.032, 0.03, 0, 0.03).Tube("fenyes", "#5d8a9c", 0.005, 0.014, 0.032, -0.036, 0.014, 0.03, -0.062, 0.014, -0.02, -0.062, 0.014, -0.028, -0.036); Put(Holder.HandR, k, I); break;
                case "vag":
                    k.Box("fem", "#d5d9db", 0.002, 0.15, 0.026, 0, 0.14, -0.012, 0).Box("fa", "#3a2a24", 0.016, 0.1, 0.022, 0, 0.01, -0.008, 0.006); q.Box("fa", "#b98a5e", 0.34, 0.018, 0.22, 0, 0.009, 0, 0.006).Box("matt", "#d9a55e", 0.13, 0.06, 0.09, 0.045, 0.05, 0.02, 0.03);
                    for (int i = 0; i < 3; i++) q.Box("matt", "#efd9ad", 0.012, 0.062, 0.088, -0.05 - i * 0.026, 0.05, 0.02, 0.005, 0, 0, 0.2 * i); q.Ball("fenyes", "#c8433a", 0.022, -0.12, 0.036, 0.07); Put(Holder.HandR, k, I); Put(Holder.Work, q, I); break;
                case "foz":
                    k.Cyl("fa", "#b98a5e", 0.006, 0.007, 0.27, 0, -0.07, 0, seg: 8).Ball("fa", "#b98a5e", 0.026, 0, -0.205, 0, 1, 1.3, 0.45); Put(Holder.HandR, k, I); if (!pot) break;
                    q.Lathe("fem", "#a5382e", 0, 0, 0, 36, 0, -0.07, 0.105, -0.07, 0.112, -0.06, 0.112, 0.055, 0.117, 0.06, 0.106, 0.06, 0.104, -0.05, 0, -0.055).Cyl("fenyes", "#c9743a", 0.104, 0.104, 0.004, 0, 0.012, 0, seg: 32);
                    for (int i = 0; i < 7; i++) q.Ball("matt", i % 3 == 0 ? "#e0a13c" : i % 3 == 1 ? "#6f9a4a" : "#d9643a", 0.012, Math.Cos(i * 2.2) * 0.07 * (0.4 + i % 3 * 0.3), 0.014, Math.Sin(i * 2.2) * 0.07 * (0.4 + i % 3 * 0.3), 1.2, 0.5, 1);
                    for (int s = -1; s <= 1; s += 2) q.Tube("matt", "#2a2522", 0.008, s * 0.108, 0.03, -0.03, s * 0.145, 0.034, -0.02, s * 0.145, 0.034, 0.02, s * 0.108, 0.03, 0.03); Put(Holder.Work, q, I); break;
                case "mosogat":
                    k.Box("matt", "#e6c34a", 0.028, 0.06, 0.09, 0.012, 0, 0.01, 0.008); q.Box("viz", "#a9d3dd", 0.53, 0.006, 0.35, 0, 0, 0, 0); for (int i = 0; i < 26; i++) q.Ball("fenyes", "#ffffff", 0.014 + i % 4 * 0.007, Math.Cos(i * 2.4) * 0.038 * Math.Sqrt(i), 0.004, Math.Sin(i * 2.4) * 0.026 * Math.Sqrt(i), 1, 0.55, 1, 8);
                    Put(Holder.HandL, Plate(), At(-0.012, 0.055, 0.085, 0, 0, PI / 2)); Put(Holder.HandR, k, I); Put(Holder.Work, q, I); break;
                case "fogmos": k.Box("fenyes", "#4a9ab0", 0.007, 0.16, 0.009, 0, 0.04, 0, 0.003).Box("matt", "#f7f7f2", 0.009, 0.024, 0.016, 0, 0.112, -0.01, 0.003); Put(Holder.HandR, k, Pen(0.2)); break;
                case "telefon": k.Box("fenyes", "#24272b", 0.009, 0.07, 0.145, 0.016, 0, 0.02, 0.004); Put(Holder.HandR, k, I); break;
                case "ir": k.Cyl("fenyes", "#2f4f7e", 0.004, 0.0035, 0.13, 0, 0.02, 0, seg: 8).Cyl("fem", "#d5d9db", 0.0032, 0.0008, 0.016, 0, 0.093, 0, PI, 0, 0, 8); q.Box("matt", "#7a2f3d", 0.32, 0.006, 0.22, 0, 0.004, 0, 0.002).Box("matt", "#f7f3ea", 0.3, 0.008, 0.205, 0, 0.008, 0, 0.002); Put(Holder.HandR, k, Pen(0)); Put(Holder.Work, q, I); break;
                case "olvas": k.Box("matt", "#7a2f3d", 0.3, 0.21, 0.012, 0, 0, 0, 0.003).Box("matt", "#f7f3ea", 0.28, 0.19, 0.02, 0, 0, -0.008, 0.004).Box("matt", "#cfc6b4", 0.003, 0.19, 0.003, 0, 0, -0.018); Put(Holder.Chest, k, At(0, -0.06, 0.34, 0.8)); break;
                case "gitar":
                    k.Cyl("fenyes", "#c07a3e", 0.17, 0.17, 0.08, 0, 0, 0, PI / 2, 0, 0, 30).Cyl("fenyes", "#c07a3e", 0.125, 0.125, 0.08, 0, 0.2, 0, PI / 2, 0, 0, 30).Cyl("matt", "#231a14", 0.045, 0.045, 0.084, 0, 0.11, 0, PI / 2).Box("fa", "#3a2a24", 0.045, 0.46, 0.024, 0, 0.52, 0.02, 0.006).Box("fa", "#8a5230", 0.065, 0.12, 0.02, 0, 0.8, 0.01, 0.006);
                    for (int i = 0; i < 6; i++) k.Cyl("fem", "#e6e2d6", 0.0007, 0.0007, 0.78, -0.014 + i * 0.0056, 0.4, 0.044, seg: 4); Put(Holder.Chest, k, At(-0.08, -0.1, 0.17, -0.12, 0, -1.15)); break;
                case "fest":
                    {
                        k.Cyl("fa", "#a9784f", 0.004, 0.005, 0.22, 0, 0.06, 0, seg: 8).Ball("matt", "#c9745a", 0.008, 0, 0.18, 0, 1, 1.8, 1); q.Cyl("fa", "#b98a5e", 0.13, 0.13, 0.008, 0, 0, 0, seg: 28); var c = new[] { "#c8433a", "#e6c34a", "#4a78b8", "#5a9a5c", "#f2efe8" };
                        for (int i = 0; i < 5; i++) q.Ball("fenyes", c[i], 0.017, Math.Cos(i * 1.1) * 0.08, 0.006, Math.Sin(i * 1.1) * 0.08, 1, 0.4, 1); Put(Holder.HandR, k, Pen()); Put(Holder.HandL, q, Palm(0.05)); break;
                    }
                case "suly": foreach (var h in new[] { Holder.HandL, Holder.HandR }) { var x = New().Cyl("fem", "#c3c7ca", 0.013, 0.013, 0.2, 0, 0, 0); for (int s = -1; s <= 1; s += 2) x.Cyl("matt", "#2b2d30", 0.05, 0.05, 0.05, 0, s * 0.085, 0, seg: 8); Put(h, x, I); } break;
                case "kertesz":
                    k.Cyl("fenyes", "#5d8a72", 0.075, 0.085, 0.15, 0, -0.15, 0).Tube("fenyes", "#5d8a72", 0.011, 0, -0.19, 0.07, 0, -0.12, 0.17, 0, -0.07, 0.23).Cyl("fenyes", "#5d8a72", 0.03, 0.014, 0.03, 0, -0.06, 0.24, 0.9).Tube("fenyes", "#5d8a72", 0.008, 0, -0.08, -0.07, 0, -0.01, -0.055, 0, 0, 0.03, 0, -0.08, 0.07); Put(Holder.HandR, k, At(0, 0, 0, -0.74)); break;
                case "as": k.Cyl("fa", "#a9784f", 0.013, 0.014, 0.12, 0, 0, 0, seg: 10).Cyl("fem", "#aab0b4", 0.005, 0.005, 0.06, 0, 0.085, 0, seg: 6).Ball("fem", "#aab0b4", 0.034, 0, 0.15, 0, 0.35, 1.9, 1); Put(Holder.HandR, k, I); break;
                case "ringat": k.Ball("matt", "#f1e6d2", 0.1, -0.01, 0, 0, 1.9, 0.95, 0.95).Ball("szovet", "#a9c8b4", 0.104, -0.05, 0, 0, 1.45, 0.98, 0.98).Ball("matt", "#eec3a2", 0.062, 0.17, 0.035, 0).Ball("matt", "#f1e6d2", 0.068, 0.178, 0.03, 0.012, 0.95, 1.02, 0.98); Put(Holder.Chest, k, At(0, -0.09, 0.21, 0, 0, 0.16)); break;
                case "gyertya": k.Cyl("matt", "#f1e2b8", 0.0045, 0.0045, 0.2, 0, 0.05, 0, seg: 8).Ball("feny", "#ffc65a", 0.008, 0, 0.163, 0, 0.8, 1.9, 0.8); Put(Holder.HandR, k, I); break;
            }
            return o;
        }

        // ---- food on the plate ----
        /// <summary>A portion on a plate of radius 0.118.</summary>
        static void PlateFood(Kit k, string id)
        {
            string s = Db.Recipes[id]?.shape;
            if (s == "leves") { k.Lathe("fenyes", "#f3efe8", 0, 0.008, 0, 32, 0, 0, 0.045, 0, 0.085, 0.035, 0.09, 0.036, 0.086, 0.032, 0.045, 0.008, 0, 0.008); Heap(k, id, 0.074, 0.036, 2); } else if (s == "pizza" || s == "pite" || s == "tepsi") Slice(k, id, 0, 0.012, 0); else Heap(k, id, 0.072, 0.012, 1);
        }
        static void Slice(Kit k, string id, double x, double y, double z)
        {
            var f = Db.Recipes[id]; bool cake = f.shape == "pite"; double h = cake ? 0.05 : f.shape == "tepsi" ? 0.034 : 0.012;
            if (cake || f.shape == "pizza") { k.Cyl("matt", f.c[0], 0.075, 0.075, h, x - 0.03, y + h / 2, z, seg: 3); for (int i = 0; i < 4; i++) k.Ball("fenyes", f.c[i % 2 != 0 ? 2 : 1], 0.01, x - 0.02 + Math.Cos(i * 1.6) * 0.025, y + h + 0.002, z + Math.Sin(i * 1.6) * 0.022, 1, 0.6, 1, 8); }
            else k.Box("matt", f.c[2], 0.09, h * 0.5, 0.075, x, y + h * 0.28, z, 0.004).Box("matt", f.c[1], 0.09, h * 0.2, 0.075, x, y + h * 0.6, z, 0.003).Box("fenyes", f.c[0], 0.09, h * 0.3, 0.075, x, y + h * 0.84, z, 0.004);
        }
        /// <summary>Food heaped in a circle of radius R at height y.</summary>
        static void Heap(Kit k, string id, double R, double y, int n)
        {
            var f = Db.Recipes[id] ?? Db.Recipes["porkolt"]; var r = Js.Rng(3); string a = f.c[0], b = f.c[1], c = f.c[2]; double u = Math.Min(1, R / 0.15);
            switch (f.shape)
            {
                case "leves": k.Cyl("fenyes", a, R, R * 0.96, 0.004, 0, y, 0, seg: 36); for (int i = 0; i < n * 5; i++) { double t = r() * 6.28, q = Math.Sqrt(r()) * R * 0.82, s = 0.011 + r() * 0.006; k.Ball("matt", i % 3 == 0 ? b : i % 3 == 1 ? c : Js.Shade(b, 0.15), s, Math.Cos(t) * q, y + 0.002, Math.Sin(t) * q, 1.2, 0.5, 1, 8); } return;
                case "teszta":
                    for (int i = 0; i < 5 + n * 4; i++) { double t = r() * 6.28, q = Math.Sqrt(r()) * R * 0.55, s = R * (0.2 + r() * 0.25); var p = new double[27]; for (int j = 0; j < 9; j++) { p[j * 3] = Math.Cos(t) * q + Math.Cos(j * 0.75) * s; p[j * 3 + 1] = y + 0.006 + r() * 0.022 * u; p[j * 3 + 2] = Math.Sin(t) * q + Math.Sin(j * 0.75) * s; } k.Tube("fenyes", Js.Shade(a, (r() - 0.5) * 0.12), 0.0032, p); }
                    for (int i = 0; i < 9 + n * 4; i++) { double t = r() * 6.28, q = Math.Sqrt(r()) * R * 0.45; k.Ball("matt", i % 4 != 0 ? b : c, 0.012 + r() * 0.006, Math.Cos(t) * q, y + 0.03 * u + 0.008, Math.Sin(t) * q, 1.2, 0.7, 1, 8); } return;
                case "salata":
                    for (int i = 0; i < 14 + n * 8; i++)
                    {
                        double t = r() * 6.28, q = Math.Sqrt(r()) * R * 0.85, h = (1 - q / R) * 0.035 * u, X = Math.Cos(t) * q, Z = Math.Sin(t) * q; int w = i % 5; if (w < 2) k.Ball("level", Js.Shade(a, (r() - 0.5) * 0.3), 0.024, X, y + h, Z, 1.3, 0.35, 0.9, 8); else if (w == 4) { double r0 = r(), r1 = r(); k.Box("matt", c, 0.018, 0.016, 0.018, X, y + h + 0.01, Z, 0.003, r0, r1); } else k.Ball("fenyes", w == 3 ? Js.Shade(b, 0.1) : b, 0.014, X, y + h + 0.006, Z, 1, 0.8, 1, 10);
                    }
                    return;
                case "halom":
                    {
                        bool bur = id == "hamburger"; int many = bur ? Math.Min(6, n) : 1, lay = Math.Min(12, 2 + n);
                        for (int j = 0; j < many; j++)
                        {
                            double t = (double)j / many * 6.28, d = many > 1 ? R * 0.58 : 0, x = Math.Cos(t) * d, z = Math.Sin(t) * d, s = bur ? 0.042 : R * 0.72;
                            if (bur) k.Cyl("matt", Js.Shade(a, 0.05), s, s * 0.95, 0.014, x, y + 0.008, z, seg: 20).Cyl("level", c, s * 1.1, s * 1.05, 0.005, x, y + 0.018, z, seg: 12).Cyl("matt", b, s, s, 0.013, x, y + 0.027, z, seg: 20).Ball("matt", a, s, x, y + 0.034, z, 1, 0.6, 1, 20);
                            else for (int i = 0; i < lay; i++) { string col = Js.Shade(a, (r() - 0.5) * 0.14); double r1 = s * (0.95 + r() * 0.08), X = (r() - 0.5) * 0.008, Z = (r() - 0.5) * 0.008; k.Cyl("matt", col, r1, s, 0.0055, X, y + 0.004 + i * 0.0065, Z, 0, r() * 3, 0, 28); }
                        }
                        if (!bur) { double h = y + lay * 0.0065 + 0.004; k.Ball("fenyes", b, R * 0.28, 0, h, 0, 1, 0.25, 1, 16); for (int i = 0; i < 8; i++) k.Ball("fenyes", c, 0.006, Math.Cos(i * 2.4) * R * 0.3, h + 0.004, Math.Sin(i * 2.4) * R * 0.3, 1, 0.6, 1, 6); } return;
                    }
            }
            // meat and the rest: meat, side dish, greens
            int m = Math.Max(1, Math.Min(9, n)); for (int i = 0; i < 26 * u + n * 4; i++) { double t = 1.9 + r() * 2.6, q = (0.35 + Math.Sqrt(r()) * 0.5) * R; string col = Js.Shade(b, (r() - 0.5) * 0.12); double s = 0.012 + r() * 0.007; k.Ball("matt", col, s, Math.Cos(t) * q, y + 0.006 + r() * 0.016 * u, Math.Sin(t) * q, 1.5, 0.7, 0.9, 7); }
            for (int i = 0; i < m; i++) { double t = -0.9 + (double)i / m * 2.7, q = R * (m > 1 ? 0.5 : 0.3); bool l = id == "kolbasz"; string col = Js.Shade(a, (r() - 0.5) * 0.1); if (l) k.Ball("fenyes", col, 0.016, Math.Cos(t) * q, y + 0.014, Math.Sin(t) * q, 3.1, 1, 1, 14); else k.Ball("matt", col, 0.036, Math.Cos(t) * q, y + 0.014, Math.Sin(t) * q, 1.25, 0.55, 0.9, 14).Ball("fenyes", Js.Shade(a, 0.14), 0.02, Math.Cos(t) * q, y + 0.028, Math.Sin(t) * q, 1.3, 0.35, 0.8, 10); }
            for (int i = 0; i < 5 + n; i++) { double t = r() * 6.28, q = Math.Sqrt(r()) * R * 0.75; k.Ball("level", c, 0.008, Math.Cos(t) * q, y + 0.03, Math.Sin(t) * q, 1.4, 0.4, 1, 6); }
        }
    }
}
