using System;
using System.Collections.Generic;
using Everlife.Core;
using Everlife.Geometry;

namespace Everlife.Building
{
    /// <summary>
    /// A moving door leaf. Draw its pieces at Pos, turned by Yaw about the vertical axis, inside the door's storey
    /// (LotMesh.LevelOffset). The meshes are shared between equal doors: do not change them.
    /// </summary>
    public sealed class DoorLeaf
    {
        public Piece[] pieces;
        /// <summary>The hinge, and which way a closed leaf is turned.</summary>
        public V3 pivot; public double closedYaw;
        /// <summary>Turn when fully open (radians), or the way it slides along the wall (metres). One of them is 0.</summary>
        public double turn, slide;
        public V3 Pos; public double Yaw;
        internal void Set(double open)
        {
            Yaw = closedYaw - open * turn; Pos = pivot; if (slide == 0) return; double s = open * slide; Pos.x += Math.Cos(closedYaw) * s; Pos.z -= Math.Sin(closedYaw) * s;
        }
    }
    /// <summary>A door that opens when somebody comes near.</summary>
    public sealed class DoorSwing
    {
        /// <summary>Middle of the door in stored lot coordinates, like the positions of people.</summary>
        public double x, z; public int level; public string key; public DoorLeaf[] leaves;
        /// <summary>0 closed … 1 open.</summary>
        public double open;
        /// <summary>False when the last Update left the door as good as still, so its transforms need not be sent again.</summary>
        public bool moved;
        public const double Near = 1.05;
        public void SetOpen(double v) { open = v; foreach (var f in leaves) f.Set(v); }
        public void Update(double dt, bool near)
        {
            double d = ((near ? 1 : 0) - open) * Math.Min(1, dt * 7); moved = Math.Abs(d) > 1e-6; open += d; for (int i = 0; i < leaves.Length; i++) leaves[i].Set(open);
        }
        /// <summary>Call every frame; makes no garbage. people: positions in stored lot coordinates.</summary>
        public static void Update(List<DoorSwing> doors, double dt, IList<P2> people)
        {
            int n = people == null ? 0 : people.Count;
            for (int i = 0; i < doors.Count; i++) { var d = doors[i]; bool near = false; for (int k = 0; k < n && !near; k++) { var p = people[k]; double a = p.x - d.x, b = p.z - d.z; near = a * a + b * b < Near * Near; } d.Update(dt, near); }
        }
        /// <summary>The browser version shuts every door when walls are rebuilt (they then open again). Calling this keeps them as they were.</summary>
        public static void KeepOpen(List<DoorSwing> old, List<DoorSwing> now) { if (old == null) return; foreach (var d in now) foreach (var o in old) if (o.key == d.key) { d.SetOpen(o.open); break; } }
    }

    public static partial class LotMesh
    {
        /// <summary>The leaves of every door, closed. Built for the same view as the walls, because leaves are cut with them.</summary>
        public static List<DoorSwing> Doors(Lot l, Rooms rooms, in WallView view)
        {
            var r = new List<DoorSwing>(); double wallH = WallHeight(l);
            foreach (var p in l.walls)
            {
                var w = p.Value; if (w.kind != "ajto" || NoLeaf(w.variant)) continue; Lots.ParseWall(p.Key, out char o, out int x, out int z); bool h = o == 'h', cut = IsCut(l, rooms, view, o, x, z), tall = wallH > 3.4 && w.variant == "templomi"; var D = Lots.OpeningOf(w); string v = w.variant;
                double wd = (1 - D.g - D.g) / 2, W = cut ? wd - 0.04 : wd - 0.045, H = cut ? (view.mode == WallMode.Le ? LowAll : Low) : Top(D, true, tall) - 0.045; var F = Frame(h, x, z); bool two = v == "ketszarnyu" || v == "templomi" || v == "ketszarnyufa"; var d = new DoorSwing { key = p.Key, x = h ? x + 0.5 : x, z = h ? z : z + 0.5, level = Lots.LevelOf(l, z), leaves = new DoorLeaf[two ? 2 : 1] };
                for (int i = 0; i < d.leaves.Length; i++)
                {
                    int s = i == 0 ? -1 : 1; bool sl = v == "tolo"; d.leaves[i] = new DoorLeaf { pieces = Leaf(v, w.color ?? D.color, W, H, cut ? 0 : D.rise, cut, two, s), pivot = F.Point(new V3(s * W, 0, sl ? T + 0.04 : 0)), closedYaw = h ? 0 : -Math.PI / 2, turn = sl ? 0 : -s * 1.5, slide = sl ? 0.86 : 0 };
                }
                d.SetOpen(0); r.Add(d);
            }
            return r;
        }

        static readonly Dictionary<(string, string, double, double, double, bool, int), Piece[]> Leaves = new Dictionary<(string, string, double, double, double, bool, int), Piece[]>();
        /// <summary>Mesh of one leaf; origin at the hinge, the leaf reaches out to the side away from s.</summary>
        static Piece[] Leaf(string v, string col, double W, double h, double rise, bool cut, bool two, int s)
        {
            lock (Leaves)
            {
                var key = (v, col, W, h, rise, cut, s); if (Leaves.TryGetValue(key, out var r)) return r; if (Leaves.Count > 400) Leaves.Clear(); // many repaintings in one session
                var k = new LeafKit(col, W, h, cut ? 0 : rise, two, s); k.Build(v, cut); return Leaves[key] = k.Done();
            }
        }

        static readonly MeshData Knob = Prim.Sphere(0.028, 12, 8), Ball = Prim.Sphere(1, 14, 10), Wheel = Prim.Cylinder(0.05, 0.05, 0.02, 18), Porthole = Prim.Torus(0.17, 0.022, 8, 32), PortGlass = Prim.Circle(0.17, 28), Ringlet = Prim.Torus(0.05, 0.011, 8, 20);

        sealed class LeafKit
        {
            const string glass = "uveg|#cfe6ea", metal = "fem|#b08d57", dark = "matt|#2a2522", mirror = "fenyes|#bcd8de";
            readonly Batch b = Batch.Rent(); readonly string paint, shade; readonly double W, h, lw, hr, sp; readonly int s, dir;
            public LeafKit(string col, double W, double h, double rise, bool two, int s) { paint = Mats.Of("fa", col); shade = Mats.Of("fa", Js.Shade(col, 0.1)); this.W = W; this.h = h; this.s = s; dir = -s; lw = two ? W - 0.003 : W * 2; hr = rise != 0 ? rise - 0.045 : 0; sp = h - hr; }
            public Piece[] Done() { var l = new List<Piece>(); b.Finish(l, true); return l.ToArray(); }

            double X(double u) => dir * u * lw;
            void Bx(string m, double w, double hh, double d, double x, double y, double z) => b.Box(m, w, hh, d, x, y, z);
            void Bx(string m, double w, double hh, double d, double x, double y, double z, double rx, double rz) => b.Box(m, w, hh, d, M4.Compose(new V3(x, y, z), Quat.Euler(rx, 0, rz), V3.One));
            void Put(string m, MeshData g, double x, double y, double z, double rx = 0, double ry = 0) => b.Add(m, g, M4.Compose(new V3(x, y, z), Quat.Euler(rx, ry, 0), V3.One));
            void Rail(double y, double th = 0.09) => Bx(paint, lw, th, 0.045, X(0.5), y, 0);
            void Stile(double u, double y0, double y1, double th = 0.08) => Bx(paint, th, y1 - y0, 0.045, X(u), (y0 + y1) / 2, 0);
            void Relief(double cx, double cy, double w, double hh) { for (int k = -1; k <= 1; k += 2) Bx(shade, w, hh, 0.012, X(cx), cy, k * 0.0265); }
            void Handle(double y = 1.02) { double x = X(1) - dir * 0.08; Put(metal, Knob, x, y, -0.055); Put(metal, Knob, x, y, 0.055); Bx(metal, 0.03, 0.12, 0.056, x, y, 0); }
            /// <summary>A board, arched at the top if the opening is.</summary>
            void Slab(double y0, double y1, string m, double th = 0.045)
            {
                if (hr == 0 || y1 <= sp) { Bx(m, lw, y1 - y0, th, X(0.5), (y0 + y1) / 2, 0); return; }
                var o = new Outline().To(0, y0).To(dir * lw, y0); const int n = 18; for (int i = 0; i <= n; i++) { double lx = dir * lw * (1 - (double)i / n), q = (s * W + lx) / W; o.To(lx, sp + hr * Math.Sqrt(Math.Max(0, 1 - q * q))); } Put(m, Prim.Extrude(o.Close().P, null, th), 0, 0, -th / 2);
            }

            public void Build(string v, bool cut)
            {
                if (cut)
                {
                    if (v == "uveges" || v == "ketszarnyu" || v == "racsosuveg" || v == "savos" || v == "ivesuveges") { Bx(glass, lw, h, 0.02, X(0.5), h / 2, 0); Rail(0.06, 0.1); } else Slab(0, h - 0.01, paint); return;
                }
                switch (v)
                {
                    case "uveges":
                    case "ketszarnyu":
                        Bx(glass, lw - 0.06, h - 0.1, 0.012, X(0.5), h / 2, 0); Stile(0.05, 0, h); Stile(0.95, 0, h); Rail(0.09, 0.18); Rail(h - 0.05, 0.1); if (v == "ketszarnyu") { Rail(0.75, 0.025); Rail(1.3, 0.025); } else Rail(1.0, 0.05); Handle(); break;
                    case "racsosuveg":
                        Bx(glass, lw - 0.06, h - 0.1, 0.012, X(0.5), h / 2, 0); Stile(0.05, 0, h); Stile(0.95, 0, h); Rail(0.32, 0.62); Relief(0.5, 0.32, lw * 0.66, 0.4); Rail(h - 0.05, 0.1); for (int i = 1; i < 5; i++) Rail(0.63 + (h - 0.73) * i / 5, 0.022); Stile(0.35, 0.6, h, 0.02); Stile(0.65, 0.6, h, 0.02); Handle(); break;
                    case "ivesuveges": Slab(0, h, glass, 0.012); Stile(0.05, 0, sp); Stile(0.95, 0, sp); Rail(0.13, 0.26); Rail(sp, 0.04); Rail(1.0, 0.04); Stile(0.5, 0.2, h - 0.03, 0.035); Handle(); break;
                    case "savos":
                        Slab(0, h, paint); for (int i = 0; i < 4; i++) for (int k = -1; k <= 1; k += 2) Bx("fenyes|#cfe2e6", lw * 0.62, 0.13, 0.004, X(0.42), 0.45 + i * 0.42, k * 0.0245); for (int k = -1; k <= 1; k += 2) Bx(metal, 0.02, 1.3, 0.03, X(0.88), 1.05, k * 0.045); break;
                    case "zsalus":
                        Bx(shade, lw - 0.06, h - 0.08, 0.012, X(0.5), h / 2, 0); Stile(0.06, 0, h); Stile(0.94, 0, h); Rail(0.07, 0.12); Rail(1.0, 0.12); Rail(h - 0.06, 0.12);
                        for (int i = 0; i < 34; i++) { double y = 0.17 + i * 0.054; if (Math.Abs(y - 1) > 0.08 && y < h - 0.14) for (int k = -1; k <= 1; k += 2) Bx(paint, lw - 0.14, 0.05, 0.008, X(0.5), y, k * 0.013, k * 0.5, 0); } Handle(); break;
                    case "halszalkas":
                        Slab(0, h, paint, 0.036); Stile(0.06, 0, h, 0.11); Stile(0.94, 0, h, 0.11); Rail(0.07, 0.13); Rail(h - 0.07, 0.13); Rail(h / 2, 0.11);
                        for (int k = -1; k <= 1; k += 2) for (int i = 0; i < 12; i++) { double y = 0.2 + i * 0.155; if (Math.Abs(y + 0.03 - h / 2) > 0.12 && y < h - 0.2) for (int e = -1; e <= 1; e += 2) Bx(dark, lw * 0.42, 0.007, 0.004, X(0.5 + e * 0.19), y, k * 0.0195, 0, -e * dir * 0.45); } Handle(); break;
                    case "nepi":
                        {
                            Slab(0, h, paint); const string cream = "matt|#e9dfcd", red = "matt|#c8433a", gr = "matt|#5f8f45", ye = "matt|#e6c34a";
                            for (int k = -1; k <= 1; k += 2) for (int j = 0; j < 2; j++)
                                {
                                    double cy = j == 0 ? 0.5 : 1.42, hh = j == 0 ? 0.62 : 0.86; Bx(cream, lw * 0.68, hh, 0.012, X(0.5), cy, k * 0.0255);
                                    void P(string m, double dx, double dy, double a, double c, double r = 0) => b.Add(m, Ball, M4.Compose(new V3(X(0.5) + dx, cy + dy, k * 0.032), Quat.Euler(0, 0, r), new V3(a, c, 0.003)));
                                    P(gr, 0, -0.08, 0.008, hh * 0.27); for (int q = -1; q <= 1; q += 2) { P(gr, q * 0.075, -0.1, 0.07, 0.022, q * 0.6); P(red, q * 0.035, 0.1, 0.026, 0.07, -q * 0.35); P(ye, q * 0.13, 0.02, 0.02, 0.02); } P(red, 0, 0.09, 0.03, 0.075); P(ye, 0, 0.06, 0.014, 0.014);
                                }
                            Handle(1.0); break;
                        }
                    case "ketszarnyufa": Slab(0, h, paint); Relief(0.5, 0.45, lw * 0.66, 0.6); Relief(0.5, 1.4, lw * 0.66, 1.0); Handle(); break;
                    case "kazettas": Slab(0, h, paint); for (int i = 0; i < 2; i++) { double cx = i == 0 ? 0.27 : 0.73; Relief(cx, 0.38, lw * 0.32, 0.46); Relief(cx, 1.05, lw * 0.32, 0.62); Relief(cx, 1.72, lw * 0.32, 0.44); } Handle(); break;
                    case "sima": Slab(0, h, paint); for (int k = -1; k <= 1; k += 2) { Bx(metal, 0.02, 1.1, 0.03, X(0.88), 1.05, k * 0.045); for (int i = 0; i < 3; i++) Bx(dark, lw * 0.72, 0.008, 0.003, X(0.42), 0.5 + i * 0.5, k * 0.024); } break;
                    case "tolo":
                        Slab(0, h + 0.04, paint);
                        for (int k = -1; k <= 1; k += 2)
                        {
                            Bx(shade, lw, 0.12, 0.02, X(0.5), 0.1, k * 0.03); Bx(shade, lw, 0.12, 0.02, X(0.5), h / 2, k * 0.03); Bx(shade, lw, 0.12, 0.02, X(0.5), h - 0.08, k * 0.03); Bx(shade, 0.1, h, 0.02, X(0.05), h / 2, k * 0.031); Bx(shade, 0.1, h, 0.02, X(0.95), h / 2, k * 0.031);
                            Bx(shade, 0.1, Js.Hypot(h / 2 - 0.2, lw - 0.1), 0.018, X(0.5), h * 0.26, k * 0.029, 0, dir * Math.Atan2(lw - 0.15, h / 2 - 0.15));
                        }
                        Bx(dark, 0.03, 0.22, 0.05, X(0.9), 1.02, 0.03); for (int i = 0; i < 2; i++) { double u = i == 0 ? 0.18 : 0.82; Put(dark, Wheel, X(u), h + 0.1, 0.03, Math.PI / 2); Bx(dark, 0.035, 0.24, 0.012, X(u), h - 0.02, 0.035); } break;
                    case "osztott":
                        Bx(paint, lw, 1.0, 0.045, X(0.5), 0.5, 0); Bx(shade, lw, 0.05, 0.09, X(0.5), 1.02, 0); Relief(0.5, 0.5, lw * 0.7, 0.66); Stile(0.05, 1.05, h); Stile(0.95, 1.05, h); Rail(1.1, 0.1); Rail(h - 0.05, 0.1); Bx(glass, lw - 0.1, h - 1.2, 0.012, X(0.5), (1.1 + h) / 2, 0); Stile(0.5, 1.1, h, 0.03); Rail((1.1 + h) / 2, 0.03); Handle(0.85); break;
                    case "kerekablakos":
                        Slab(0, h, paint); for (int k = -1; k <= 1; k += 2) { Put(metal, Porthole, X(0.5), 1.55, k * 0.028); Put(mirror, PortGlass, X(0.5), 1.55, k * 0.0245, 0, k < 0 ? Math.PI : 0); } Relief(0.5, 0.6, lw * 0.62, 0.7); Handle(); break;
                    case "templomi":
                        Slab(0, h, paint); for (int k = -1; k <= 1; k += 2) { Bx(dark, lw * 0.86, 0.055, 0.012, X(0.44), 0.45, k * 0.028); Bx(dark, lw * 0.86, 0.055, 0.012, X(0.44), 1.2, k * 0.028); Bx(dark, lw * 0.86, 0.055, 0.012, X(0.44), 1.9, k * 0.028); for (int i = 1; i < 4; i++) Bx(shade, 0.012, sp, 0.006, X(i / 4.0), sp / 2, k * 0.025); } Put(dark, Ringlet, X(0.86), 1.05, 0.045); break;
                    case "ives":
                        Slab(0, h, paint); for (int i = 1; i < 6; i++) for (int k = -1; k <= 1; k += 2) Bx(shade, 0.012, sp, 0.006, X(i / 6.0), sp / 2, k * 0.0245); for (int k = -1; k <= 1; k += 2) Bx(dark, lw * 0.7, 0.05, 0.01, X(0.36), 0.4, k * 0.028); for (int k = -1; k <= 1; k += 2) Bx(dark, lw * 0.7, 0.05, 0.01, X(0.36), 1.45, k * 0.028); Handle(); break;
                    default:
                        Slab(0, h, paint); Relief(0.5, 0.55, lw * 0.68, 0.62);
                        if (v == "bejarati") { Relief(0.5, 1.2, lw * 0.68, 0.42); for (int k = -1; k <= 1; k += 2) for (int i = 0; i < 3; i++) Bx(mirror, lw * 0.17, 0.28, 0.008, X(i == 0 ? 0.28 : i == 1 ? 0.5 : 0.72), 1.74, k * 0.025); } else Relief(0.5, 1.42, lw * 0.68, 0.72); Handle(); break;
                }
            }
        }
    }
}
