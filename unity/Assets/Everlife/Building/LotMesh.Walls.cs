using System;
using System.Collections.Generic;
using Everlife.Core;
using Everlife.Geometry;

namespace Everlife.Building
{
    /// <summary>"fel" walls up, "kivagott" walls between the camera and a room are cut low, "le" all walls down.</summary>
    public enum WallMode { Fel, Kivagott, Le }
    /// <summary>Everything that decides which walls are cut: mode, camera turn, the storey looked at, seen from outside, seen from eye height.</summary>
    public struct WallView
    {
        public WallMode mode; public double yaw; public int level; public bool outside, eye;
        public WallView(WallMode mode, double yaw = 0, int level = 0, bool outside = false, bool eye = false) { this.mode = mode; this.yaw = yaw; this.level = level; this.outside = outside; this.eye = eye; }
    }

    public static partial class LotMesh
    {
        /// <summary>Height of a wall that is cut away, and of all walls when they are down.</summary>
        public const double Low = 0.34, LowAll = 0.14; const double T = Lots.WallT;

        public static string ModeId(WallMode m) => m == WallMode.Fel ? "fel" : m == WallMode.Le ? "le" : "kivagott";
        public static WallMode ModeOf(string id) => id == "fel" ? WallMode.Fel : id == "le" ? WallMode.Le : WallMode.Kivagott;
        /// <summary>One of nine camera directions; cut walls only change when this changes.</summary>
        public static int Quadrant(double yaw) { double sx = Math.Sin(yaw), cz = Math.Cos(yaw); return (sx > 0.22 ? 2 : sx < -0.22 ? 0 : 1) * 3 + (cz > 0.22 ? 2 : cz < -0.22 ? 0 : 1); }
        static bool IsRoom(Lot l, Rooms r, int x, int z) => Lots.In(l, x, z) && r.ids[Lots.Idx(l, x, z)] > 0;
        /// <summary>A wall between the camera and a room becomes low.</summary>
        public static bool IsCut(Lot l, Rooms r, in WallView v, char o, int x, int z)
        {
            if (v.mode == WallMode.Fel || v.outside || v.eye || Lots.LevelOf(l, z) < v.level) return false; if (v.mode == WallMode.Le) return true;
            if (o == 'h') { double cz = Math.Cos(v.yaw); return Math.Abs(cz) >= 0.22 && (cz > 0 ? IsRoom(l, r, x, z - 1) : IsRoom(l, r, x, z)); }
            double sx = Math.Sin(v.yaw); return Math.Abs(sx) >= 0.22 && (sx > 0 ? IsRoom(l, r, x - 1, z) : IsRoom(l, r, x, z));
        }
        /// <summary>How high this wall is in the picture now.</summary>
        public static double ShownHeight(Lot l, Rooms r, in WallView v, string key) { Lots.ParseWall(key, out char o, out int x, out int z); return IsCut(l, r, v, o, x, z) ? (v.mode == WallMode.Le ? LowAll : Low) : WallHeight(l); }
        public static bool NoLeaf(string variant) => variant == "atjaro" || variant == "ivesatjaro";

        /// <summary>Walls of all storeys with openings, frames, window parts and skirting boards; door leaves come from Doors.</summary>
        public static List<LevelMesh> Walls(Lot l, Rooms rooms, in WallView view)
        {
            var r = new List<LevelMesh>(); var k = new WallKit { l = l, rooms = rooms, wallH = WallHeight(l) }; int L = Lots.Levels(l); var bs = new Batch[L]; for (int n = 0; n < L; n++) { bs[n] = Batch.Rent(); r.Add(new LevelMesh { level = n, offset = LevelOffset(l, n) }); }
            foreach (var p in l.walls) { Lots.ParseWall(p.Key, out char o, out int x, out int z); bool cut = IsCut(l, rooms, view, o, x, z); k.b = bs[Lots.LevelOf(l, z)]; k.Wall(p.Value, o == 'h', x, z, cut ? (view.mode == WallMode.Le ? LowAll : Low) : k.wallH, cut); }
            for (int n = 0; n < L; n++) bs[n].Finish(r[n].pieces, true); return r;
        }
        /// <summary>Only the walls, for the small pictures in menus.</summary>
        public static List<LevelMesh> WallPiece(Lot l, out List<DoorSwing> doors) { var r = new Rooms { ids = new short[l.size.w * Lots.Rows(l)] }; var v = new WallView(WallMode.Fel); doors = Doors(l, r, v); return Walls(l, r, v); }

        // ---- shapes shared by many openings ----
        static readonly Dictionary<(string, bool, bool, int), MeshData> Shapes = new Dictionary<(string, bool, bool, int), MeshData>();
        static readonly MeshData Flower = Prim.Icosahedron(0.055, 1);
        static double Top(Opening D, bool door, bool tall) => tall ? (door ? 2.7 : 3.3) : D.y1;

        /// <summary>Outline of the opening made g narrower; x runs along the wall from its middle.</summary>
        static Outline Line(Opening D, bool door, bool tall, double g)
        {
            var s = new Outline(); double y0 = D.y0, y1 = Top(D, door, tall), wd = (1 - D.g - D.g) / 2, W = wd - g; if (D.round) return s.Arc(0, (y0 + y1) / 2, (y1 - y0) / 2 - g, (y1 - y0) / 2 - g, Math.PI * 2);
            double b0 = door ? 0 : y0 + g, spring = y1 - D.rise; s.To(-W, b0).To(W, b0); if (D.rise != 0) s.To(W, spring).Arc(0, spring, W, D.rise - g, Math.PI); else s.To(W, y1 - g).To(-W, y1 - g); return s.Close();
        }
        /// <summary>which: 0 frame, 1 glass, 2 stained glass (texture over the whole window).</summary>
        static MeshData Shape(Opening D, bool door, bool tall, int which)
        {
            lock (Shapes)
            {
                var key = (D.id, door, tall, which); if (Shapes.TryGetValue(key, out var m)) return m;
                if (which == 0) m = Prim.Extrude(Line(D, door, tall, door ? -0.045 : 0).P, new[] { Line(D, door, tall, door ? 0.045 : 0.05).P }, door ? T * 2 + 0.05 : 0.07);
                else { m = Prim.Shape(Line(D, door, tall, 0.03).P); if (which == 2) { double wd = (1 - D.g - D.g) / 2, y1 = Top(D, door, tall); for (int i = 0; i < m.VertexCount; i++) { m.UV[i * 2] = (float)(m.P[i * 3] / (wd * 2) + 0.5); m.UV[i * 2 + 1] = (float)((m.P[i * 3 + 1] - D.y0) / (y1 - D.y0)); } } }
                return Shapes[key] = m;
            }
        }

        /// <summary>Builds one wall after another into a batch.</summary>
        sealed class WallKit
        {
            public Lot l; public Rooms rooms; public double wallH; public Batch b;
            // the wall being built: u runs along it, n across it (side A = -n, side B = +n)
            bool h; int x, z; double bas; string mA, mB; V3 nA, nB; M4 F;
            const string Cap = "matt|#d9cfbf", Skirt = "matt|#f4eee2", Glass = "uveg|#cfe6ea", Dark = "matt|#2a2522";
            V3 At(double u, double y, double n) => h ? new V3(x + u, y, z + n) : new V3(x + n, y, z + u);
            bool Has(char o, int a, int c) => l.walls[Lots.WallKey(o, a, c)] != null;
            /// <summary>Is there a room on this side? k = -1: side A, 0: side B.</summary>
            bool CellRoom(int k) => IsRoom(l, rooms, h ? x : x + k, h ? z + k : z);
            /// <summary>At an L corner the end of the wall wears the outside of the other wall.</summary>
            string Outer(int end) { var v = l.walls[Lots.WallKey('v', x + end, z)] ?? l.walls[Lots.WallKey('v', x + end, z - 1)]; return v == null ? mB : end != 0 ? Mats.Surface(v.patternB, v.colorB, false) : Mats.Surface(v.patternA, v.colorA, false); }

            public void Wall(Wall w, bool horizontal, int wx, int wz, double H, bool cut)
            {
                h = horizontal; x = wx; z = wz; bas = h ? x : z; nB = h ? new V3(0, 0, 1) : new V3(1, 0, 0); nA = -nB; mA = Mats.Surface(w.patternA, w.colorA, false); mB = Mats.Surface(w.patternB, w.colorB, false); double u0 = 0, u1 = 1;
                if (h)
                { // the horizontal wall fills the corner
                    if (!Has('h', x - 1, z) && Has('v', x, z) != Has('v', x, z - 1)) u0 = -T + 0.001; if (!Has('h', x + 1, z) && Has('v', x + 1, z) != Has('v', x + 1, z - 1)) u1 = 1 + T - 0.001;
                }
                if (w.kind != "fal") { Opening(w, H, cut, u0, u1); return; }
                Seg(u0, u1, 0, H); if (H <= 1) return; for (int s = -1; s <= 1; s += 2) if (CellRoom(s < 0 ? -1 : 0)) { var p = At(0.5, 0.04, s * (T + 0.006)); b.Box(Skirt, h ? 1 : 0.014, 0.08, h ? 0.014 : 1, p.x, p.y, p.z); }
            }

            /// <summary>Straight piece of wall from a to c, y0 to y1.</summary>
            void Seg(double a, double c, double y0, double y1, bool ends = true)
            {
                if (y1 <= y0 || c <= a) return; double ua = (bas + a) / 2, uc = (bas + c) / 2, v0 = y0 / 2, v1 = y1 / 2;
                b.Quad(mB, At(a, y0, T), At(c, y0, T), At(c, y1, T), At(a, y1, T), nB, ua, v0, uc, v0, uc, v1, ua, v1, !h); b.Quad(mA, At(a, y0, -T), At(c, y0, -T), At(c, y1, -T), At(a, y1, -T), nA, ua, v0, uc, v0, uc, v1, ua, v1, h);
                b.Quad(Cap, At(a, y1, T), At(c, y1, T), At(c, y1, -T), At(a, y1, -T), V3.Up, 0, 0, 0.07, 0, 0.07, 0.5, 0, 0.5, !h); if (y0 > 0.01) b.Quad(Cap, At(a, y0, T), At(c, y0, T), At(c, y0, -T), At(a, y0, -T), -V3.Up, 0, 0, 0.07, 0, 0.07, 0.5, 0, 0.5, h);
                if (!ends) return; var eu = h ? new V3(1, 0, 0) : new V3(0, 0, 1);
                if (a < 0) b.Quad(Outer(0), At(a, y0, -T), At(a, y0, T), At(a, y1, T), At(a, y1, -T), -eu, ua, v0, uc, v0, uc, v1, ua, v1, !h); else b.Quad(Cap, At(a, y0, -T), At(a, y0, T), At(a, y1, T), At(a, y1, -T), -eu, 0, 0, 0.07, 0, 0.07, 0.5, 0, 0.5, !h);
                if (c > 1) b.Quad(Outer(1), At(c, y0, -T), At(c, y0, T), At(c, y1, T), At(c, y1, -T), eu, ua, v0, uc, v0, uc, v1, ua, v1, h); else b.Quad(Cap, At(c, y0, -T), At(c, y0, T), At(c, y1, T), At(c, y1, -T), eu, 0, 0, 0.07, 0, 0.07, 0.5, 0, 0.5, h);
            }

            /// <summary>Piece of wall above (or below) an arch: slanted on both sides, plus the inside of the arch.</summary>
            void Trap(double ua, double uc, double ya, double yc, double edge, bool up)
            {
                double y0 = up ? ya : edge, y1 = up ? yc : edge, y2 = up ? edge : yc, y3 = up ? edge : ya, a = (bas + ua) / 2, c = (bas + uc) / 2;
                b.Quad(mB, At(ua, y0, T), At(uc, y1, T), At(uc, y2, T), At(ua, y3, T), nB, a, y0 / 2, c, y1 / 2, c, y2 / 2, a, y3 / 2, !h); b.Quad(mA, At(ua, y0, -T), At(uc, y1, -T), At(uc, y2, -T), At(ua, y3, -T), nA, a, y0 / 2, c, y1 / 2, c, y2 / 2, a, y3 / 2, h);
                double L = Js.Hypot(uc - ua, yc - ya); if (L == 0) L = 1; int k = up ? -1 : 1; double nu = -(yc - ya) / L * k, ny = (uc - ua) / L * k; var n = h ? new V3(nu, ny, 0) : new V3(0, ny, nu); V3 p = At(ua, ya, -T), q = At(uc, yc, -T), r = At(uc, yc, T), s = At(ua, ya, T);
                if ((q - p).Cross(r - p).Dot(n) < 0) b.Quad(mB, s, r, q, p, n, 0, 0, 0.05, 0, 0.05, 0.07, 0, 0.07); else b.Quad(mB, p, q, r, s, n, 0, 0, 0.05, 0, 0.05, 0.07, 0, 0.07);
            }

            // parts of the opening: x along the wall from its middle, z across it
            void Bx(string m, double w, double hh, double d, double px, double py, double pz) { var t = F; var p = F.Point(new V3(px, py, pz)); t.m03 = p.x; t.m13 = p.y; t.m23 = p.z; b.Box(m, w, hh, d, t); }
            void Bx(string m, double w, double hh, double d, double px, double py, double pz, double rx, double ry, double rz) => b.Box(m, w, hh, d, F * M4.Compose(new V3(px, py, pz), Quat.Euler(rx, ry, rz), V3.One));
            void Put(string m, MeshData g, double px, double py, double pz, double scale = 1) => b.Add(m, g, F * M4.Compose(new V3(px, py, pz), Quat.Identity, V3.One * scale));

            /// <summary>Door or window: shape, frame and filling differ from kind to kind.</summary>
            void Opening(Wall w, double H, bool cut, double u0, double u1)
            {
                bool door = w.kind == "ajto"; var D = Lots.OpeningOf(w); string vr = w.variant, col = w.color ?? D.color, col2 = w.color2 ?? D.color2; bool tall = wallH > 3.4 && vr == "templomi"; double y0 = D.y0, y1 = Top(D, door, tall), a = D.g, c = 1 - D.g, wd = (c - a) / 2;
                F = Frame(h, x, z); string fr = Mats.Of("matt", door ? col2 : col);
                if (cut)
                { // only the lowest part of the wall
                    if (door) { Seg(u0, a, 0, H); Seg(c, u1, 0, H); for (int s = -1; s <= 1; s += 2) Bx(fr, 0.05, H + 0.02, T * 2 + 0.05, s * (wd - 0.02), (H + 0.02) / 2, 0); }
                    else { Seg(u0, u1, 0, Math.Min(H, y0)); if (y0 < H) { Seg(u0, a, y0, H); Seg(c, u1, y0, H); Bx(Glass, wd * 2, H - y0, 0.012, 0, (y0 + H) / 2, 0); } } return;
                }
                double rise = D.rise, spring = y1 - rise, top = wallH; const int N = 14;
                if (D.round)
                {
                    double R = (y1 - y0) / 2, cy = (y0 + y1) / 2; Seg(u0, 0.5 - R, 0, top); Seg(0.5 + R, u1, 0, top); Seg(0.5 - R, 0.5 + R, 0, cy - R, false);
                    for (int i = 0; i < N * 2; i++) { double q0 = (double)i / (N * 2) * Math.PI, q1 = (double)(i + 1) / (N * 2) * Math.PI, A = 0.5 - R * Math.Cos(q0), B = 0.5 - R * Math.Cos(q1); Trap(A, B, cy + R * Math.Sin(q0), cy + R * Math.Sin(q1), top, true); Trap(A, B, cy - R * Math.Sin(q0), cy - R * Math.Sin(q1), cy - R, false); }
                }
                else
                {
                    if (y0 != 0) Seg(u0, u1, 0, y0); Seg(u0, a, y0, top); Seg(c, u1, y0, top);
                    if (rise != 0) for (int i = 0; i < N; i++) { double q0 = (double)i / N * Math.PI, q1 = (double)(i + 1) / N * Math.PI; Trap(0.5 - wd * Math.Cos(q0), 0.5 - wd * Math.Cos(q1), spring + rise * Math.Sin(q0), spring + rise * Math.Sin(q1), top, true); } else Seg(a, c, y1, top);
                }
                if (door)
                {
                    Put(fr, Shape(D, true, tall, 0), 0, 0, -(T * 2 + 0.05) / 2); if (vr == "tolo") Bx(Dark, 1.9, 0.045, 0.02, 0.42, y1 - 0.045 + 0.1, T + 0.06); return; // the rail of the barn door stays, the leaf moves
                }
                Put(fr, Shape(D, false, tall, 0), 0, 0, -0.035);
                if (!D.round)
                {
                    Bx(fr, wd * 2 + 0.12, 0.035, T * 2 + 0.04, 0, y0 - 0.018, 0);
                    if (vr != "modern" && vr != "nagy")
                    {
                        double g = a - 0.03, hh = spring - y0 + (rise != 0 ? 0 : 0.06), my = (y0 + spring) / 2 + (rise != 0 ? 0 : 0.03); for (int s = -1; s <= 1; s += 2) { Bx(fr, 0.06, hh, 0.014, (0.5 - g) * (g < 0 ? -1 : 1), my, s * (T + 0.007)); Bx(fr, 0.06, hh, 0.014, -(0.5 - g), my, s * (T + 0.007)); }
                        if (rise == 0) for (int s = -1; s <= 1; s += 2) Bx(fr, wd * 2 + 0.12, 0.07, 0.016, 0, y1 + 0.035, s * (T + 0.008));
                    }
                }
                if (vr == "templomi") Put(Mats.Stained(col2), Shape(D, false, tall, 2), 0, 0, 0); else Put(Glass, Shape(D, false, tall, 1), 0, 0, 0);
                void V(double px, double th = 0.034) { double h1 = rise != 0 ? y1 - 0.03 : y1; Bx(fr, th, h1 - y0, 0.045, px, (y0 + h1) / 2, 0); } void Hz(double y, double th = 0.034) => Bx(fr, wd * 2, th, 0.045, 0, y, 0);
                switch (vr)
                {
                    case "alap": case "zsalus": case "viragos": V(0, 0.04); Hz(y0 + (y1 - y0) * 0.62); break;
                    case "spalettas": V(0, 0.04); Hz((y0 + y1) / 2, 0.022); break;
                    case "muhely": V(-0.24, 0.018); V(0, 0.018); V(0.24, 0.018); for (int i = 1; i < 5; i++) Hz(y0 + (y1 - y0) * i / 5, 0.018); break;
                    case "harmas": V(-0.2, 0.04); V(0.2, 0.04); Hz(y1 - 0.34, 0.03); break;
                    case "tolo": Hz((y0 + y1) / 2, 0.055); V(0, 0.02); break;
                    case "ivesfold": V(0, 0.045); Hz(spring, 0.036); Hz(0.95, 0.024); break;
                    case "rombusz":
                        {
                            double W = wd - 0.03, B = y0 + 0.03, H0 = y1 - 0.03; const double st = 0.17; const string lead = "fem|#5b5650";
                            for (int e = -1; e <= 1; e += 2) for (int t = -8; t < 16; t++)
                                {
                                    double ax = -W, ay = B + t * st, bx = W, by = ay + 2 * W * 1.35; if (ay < B) { ax += (B - ay) / 1.35; ay = B; } if (by > H0) { bx -= (by - H0) / 1.35; by = H0; } if (bx - ax < 0.03) continue;
                                    Bx(lead, Js.Hypot(bx - ax, by - ay), 0.011, 0.018, e * (ax + bx) / 2, (ay + by) / 2, 0, 0, 0, e * Math.Atan2(by - ay, bx - ax));
                                }
                            break;
                        }
                    case "nagy": V(0, 0.05); Hz(0.95, 0.025); break;
                    case "racsos": V(0, 0.036); V(-0.21, 0.018); V(0.21, 0.018); for (int i = 1; i < 4; i++) Hz(y0 + (y1 - y0) * i / 4, i == 2 ? 0.03 : 0.018); break;
                    case "ives": V(0, 0.036); Hz(spring, 0.036); Hz((y0 + spring) / 2, 0.02); break;
                    default: if (D.round) { Bx(fr, 0.026, y1 - y0, 0.04, 0, (y0 + y1) / 2, 0); Bx(fr, y1 - y0, 0.026, 0.04, 0, (y0 + y1) / 2, 0); } break;
                }
                // shutters and flower boxes go on the street side
                int o = (CellRoom(0) && !CellRoom(-1) ? -1 : 1) * (h ? 1 : -1); double mid = (y0 + y1) / 2, tallH = y1 - y0 + 0.08; const double w2 = 0.2;
                if (vr == "zsalus")
                {
                    string m = Mats.Of("matt", col2); double pz = o * (T + 0.03); for (int s = -1; s <= 1; s += 2)
                    {
                        Bx(m, 0.04, tallH, 0.035, s * wd, mid, pz); Bx(m, 0.03, tallH, 0.03, s * (wd - w2), mid, pz); Bx(m, w2, 0.05, 0.03, s * (wd - w2 / 2), y0 - 0.02, pz); Bx(m, w2, 0.05, 0.03, s * (wd - w2 / 2), mid, pz); Bx(m, w2, 0.05, 0.03, s * (wd - w2 / 2), y1 + 0.02, pz);
                        for (int i = 1; i < 18; i++) Bx(m, w2, 0.045, 0.012, s * (wd - w2 / 2), y0 + (y1 - y0) * i / 18, pz, 0.6 * o, 0, 0);
                    }
                }
                else if (vr == "spalettas")
                {
                    string m = Mats.Of("fa", col2); double pz = o * (T + 0.03); const string iron = "fem|#2a2522"; for (int s = -1; s <= 1; s += 2)
                    {
                        double px = s * (wd - w2 / 2 + 0.02); Bx(m, w2, tallH, 0.024, px, mid, pz); Bx(m, w2, 0.07, 0.014, px, y0 + 0.14, pz + o * 0.018); Bx(m, w2, 0.07, 0.014, px, y1 - 0.14, pz + o * 0.018);
                        Bx(iron, 0.1, 0.02, 0.006, s * (wd - 0.03), y0 + 0.24, pz + o * 0.02); Bx(iron, 0.1, 0.02, 0.006, s * (wd - 0.03), y1 - 0.24, pz + o * 0.02);
                    }
                }
                else if (vr == "viragos")
                {
                    double pz = o * (T + 0.12); Bx(Mats.Of("fa", col2), 0.8, 0.16, 0.18, 0, y0 - 0.12, pz);
                    for (int i = 0; i < 15; i++) { Put("level|#5d8a5a", Flower, -0.36 + i * 0.052, y0 - 0.02 + i % 2 * 0.03, pz + (i % 3 - 1) * 0.05); Put(Petals[i % 4], Flower, -0.36 + i * 0.052, y0 + 0.035 + i * 7 % 3 * 0.022, pz + (i * 5 % 3 - 1) * 0.055, 0.62); }
                }
            }
            static readonly string[] Petals = { "level|#c2384a", "level|#f3efe8", "level|#dd8fa8", "level|#e6c34a" };
        }
        /// <summary>Space of an opening: x along the wall from its middle, z across it.</summary>
        static M4 Frame(bool h, int x, int z) => M4.Compose(h ? new V3(x + 0.5, 0, z) : new V3(x, 0, z + 0.5), Quat.Axis(V3.Up, h ? 0 : -Math.PI / 2), V3.One);
    }
}
