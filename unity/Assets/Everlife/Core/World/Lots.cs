using System;
using System.Collections.Generic;
using System.Linq;

namespace Everlife.Core
{
    public struct Rect3 { public double x0, z0, x1, z1, y0, y1; public Rect3(double x0, double z0, double x1, double z1, double y0, double y1) { this.x0 = x0; this.z0 = z0; this.x1 = x1; this.z1 = z1; this.y0 = y0; this.y1 = y1; } }
    public struct P2 { public double x, z; public P2(double x, double z) { this.x = x; this.z = z; } }
    public sealed class Rooms { public short[] ids; public int count; }
    /// <summary>Whether something is possible, and if not, why (shown to the player).</summary>
    public struct Why { public bool ok; public string why; public static readonly Why Yes = new Why { ok = true }; public static Why No(string w = null) => new Why { ok = false, why = w }; }

    /// <summary>All walls of a lot in two small number grids: fast, and makes no garbage while people walk.</summary>
    public sealed class WallGrid
    {
        public const byte None = 0, Solid = 1, Door = 2, Window = 3;
        readonly byte[] h, v; readonly int w, d;
        public WallGrid(Lot l)
        {
            w = l.size.w + 3; d = Lots.Rows(l) + 3; h = new byte[w * d]; v = new byte[w * d];
            foreach (var p in l.walls) { Lots.ParseWall(p.Key, out char o, out int x, out int z); if (x < -1 || z < -1 || x >= w - 1 || z >= d - 1) continue; (o == 'h' ? h : v)[(z + 1) * w + x + 1] = p.Value.kind == "fal" ? Solid : p.Value.kind == "ajto" ? Door : Window; }
        }
        public byte H(int x, int z) => x < -1 || z < -1 || x >= w - 1 || z >= d - 1 ? None : h[(z + 1) * w + x + 1];
        public byte V(int x, int z) => x < -1 || z < -1 || x >= w - 1 || z >= d - 1 ? None : v[(z + 1) * w + x + 1];
        /// <summary>The wall on one side of a cell; dir is the index in Lots.Dirs.</summary>
        public byte At(int x, int z, int dir) => dir == 0 ? H(x, z + 1) : dir == 1 ? V(x + 1, z) : dir == 2 ? H(x, z) : V(x, z);
        public static bool Blocks(byte k) => k != None && k != Door;
        /// <summary>Is there a wall between two points? (A door does not count.)</summary>
        public bool Between(double ax, double az, double bx, double bz)
        {
            double L = Js.Hypot(bx - ax, bz - az); int n = Math.Max(1, Js.Ceil(L / 0.05)), x = Js.Floor(ax), z = Js.Floor(az);
            for (int i = 1; i <= n; i++) { int X = Js.Floor(ax + (bx - ax) * i / n), Z = Js.Floor(az + (bz - az) * i / n); if (X == x && Z == z) continue; if (X != x && Blocks(V(Math.Max(x, X), z))) return true; if (Z != z && Blocks(H(X, Math.Max(z, Z)))) return true; x = X; z = Z; }
            return false;
        }
    }

    /// <summary>Lot geometry: storeys, walls, where furniture stands and where it may be placed.</summary>
    public static class Lots
    {
        public const double WallH = 2.7, WallT = 0.07, LevelH = 2.9; public const int MaxLevels = 3;
        public const double WallCost = 40, DoorCost = 120, WindowCost = 90, FloorCost = 8, PaintCost = 5;
        public const string OuterColor = "#efe4d2", OuterPattern = "sima";
        public static readonly Cell[] Dirs = { new Cell(0, 1), new Cell(1, 0), new Cell(0, -1), new Cell(-1, 0) };

        // ---- wall names ("h:3,4") ----
        const int KW = 48, KD = 160; static readonly string[] HK = new string[KW * KD], VK = new string[KW * KD];
        public static string WallKey(char o, int x, int z)
        {
            if (x < 0 || z < 0 || x >= KW || z >= KD) return o + ":" + x + "," + z;
            var t = o == 'h' ? HK : VK; int i = z * KW + x; return t[i] ?? (t[i] = o + ":" + x + "," + z);
        }
        public static void ParseWall(string k, out char o, out int x, out int z) { o = k[0]; int c = k.IndexOf(','); x = int.Parse(k.Substring(2, c - 2)); z = int.Parse(k.Substring(c + 1)); }
        /// <summary>Name of the edge between two neighbouring cells.</summary>
        public static string EdgeKey(int x, int z, int dir) => dir == 0 ? WallKey('h', x, z + 1) : dir == 1 ? WallKey('v', x + 1, z) : dir == 2 ? WallKey('h', x, z) : WallKey('v', x, z);
        /// <summary>Side of the wall facing the cell: 'A' faces north/west, 'B' faces south/east.</summary>
        public static char EdgeSide(int dir) => dir == 0 || dir == 1 ? 'A' : 'B';
        public static Wall WallAt(Lot l, int x, int z, int dir) => l.walls[EdgeKey(x, z, dir)];
        public static bool BlocksWalk(Wall w) => w != null && w.kind != "ajto";

        public static Lot Empty(string id, string name, int w, int d) => new Lot { id = id, name = name, size = new LotSize { w = w, d = d }, tiles = new List<TileSurface>(new TileSurface[w * d]), walls = new Map<Wall>(), objects = new Map<PlacedObject>() };

        // ---- storeys: the upper floors are stored after the ground floor's rows, with one empty row between ----
        public static int Levels(Lot l) => l.levels == 0 ? 1 : l.levels;
        public static int Stride(Lot l) => l.size.d + 1;
        public static int Rows(Lot l) => Levels(l) > 1 ? Levels(l) * Stride(l) - 1 : l.size.d;
        public static int LevelOf(Lot l, double z) => Levels(l) > 1 ? Math.Max(0, Math.Min(Levels(l) - 1, Js.Floor((z + 0.0001) / Stride(l)))) : 0;
        /// <summary>From a stored z to the visible height and z.</summary>
        public static void Lift(Lot l, double z, out double y, out double vz, out int n) { n = LevelOf(l, z); y = n * LevelH; vz = z - n * Stride(l); }
        public static void SetLevels(Lot l, int n) { l.levels = n; int k = Rows(l) * l.size.w; while (l.tiles.Count < k) l.tiles.Add(null); if (l.tiles.Count > k) l.tiles.RemoveRange(k, l.tiles.Count - k); }

        public static bool In(Lot l, int x, int z) => x >= 0 && z >= 0 && x < l.size.w && z < Rows(l) && (Levels(l) == 1 || z % Stride(l) != l.size.d);
        public static bool In(Lot l, Cell c) => In(l, c.x, c.z);
        public static int Idx(Lot l, int x, int z) => z * l.size.w + x;
        public static int Idx(Lot l, Cell c) => c.z * l.size.w + c.x;

        // ---- where furniture stands ----
        public static void Dims(ObjDef d, int rot, out int w, out int dd) { if (rot % 2 != 0) { w = d.d; dd = d.w; } else { w = d.w; dd = d.d; } }
        public static P2 Center(PlacedObject o) { Dims(Db.Obj[o.defId], o.rot, out int w, out int d); return new P2(o.x + w / 2.0, o.z + d / 2.0); }
        /// <summary>From the object's own coordinates (x right, z forward) to the lot's.</summary>
        public static P2 ToWorld(PlacedObject o, double lx, double lz) { var c = Center(o); double a = o.rot * Math.PI / 2, s = Math.Sin(a), k = Math.Cos(a); return new P2(c.x + lx * k + lz * s, c.z - lx * s + lz * k); }
        public static P2 ToLocal(PlacedObject o, double x, double z) { var c = Center(o); double a = o.rot * Math.PI / 2, s = Math.Sin(a), k = Math.Cos(a), dx = x - c.x, dz = z - c.z; return new P2(dx * k - dz * s, dx * s + dz * k); }

        /// <summary>The space really taken on the floor; people can walk under a tree's leaves.</summary>
        static readonly Dictionary<string, double[]> Foot = new Dictionary<string, double[]> { { "fa", new[] { 0.34, 0.34 } }, { "fenyo", new[] { 0.34, 0.34 } }, { "napernyosasztal", new[] { 0.44, 0.44 } }, { "allokereszt", new[] { 0.33, 0.3 } }, { "bokor", new[] { 0.44, 0.4 } }, { "sovenyes", new[] { 0.5, 0.24 } }, { "medence", new[] { 1.42, 1.9 } }, { "lepcso", new[] { 0.47, 1.49 } }, { "lepcsomodern", new[] { 0.47, 1.49 } }, { "lepcsoszonyeges", new[] { 0.47, 1.49 } } };
        static readonly double[] NoSize = { -0.4, 0, -0.4, 0.4, 0.8, 0.4 }; static readonly Dictionary<string, double[]> Sizes = new Dictionary<string, double[]>();
        public static double[] SizeOf(string id)
        {
            if (Sizes.TryGetValue(id, out var r)) return r; var s = Db.T.SIZE[id] ?? NoSize;
            return Sizes[id] = Foot.TryGetValue(id, out var f) ? new[] { -f[0], s[1], -f[1], f[0], s[4], f[1] } : s;
        }
        public static Rect3 RectOf(PlacedObject o)
        {
            var s = SizeOf(o.defId); P2 a = ToWorld(o, s[0], s[2]), b = ToWorld(o, s[3], s[5]);
            return new Rect3(Math.Min(a.x, b.x), Math.Min(a.z, b.z), Math.Max(a.x, b.x), Math.Max(a.z, b.z), s[1] + o.y, s[4] + o.y);
        }
        static bool Hit(in Rect3 a, in Rect3 b, double e = 0.03) => a.x0 + e < b.x1 - e && b.x0 + e < a.x1 - e && a.z0 + e < b.z1 - e && b.z0 + e < a.z1 - e && a.y0 + e < b.y1 - e && b.y0 + e < a.y1 - e;
        static bool HitFlat(Rect3 a, Rect3 b) { a.y0 = b.y0 = 0; a.y1 = b.y1 = 1; return Hit(a, b); }
        /// <summary>Cells the object noticeably reaches into.</summary>
        public static List<Cell> Cells(PlacedObject o)
        {
            var q = RectOf(o); const double e = 0.1; var r = new List<Cell>(); for (int x = Js.Floor(q.x0 + e); x <= Js.Floor(q.x1 - e); x++) for (int z = Js.Floor(q.z0 + e); z <= Js.Floor(q.z1 - e); z++) r.Add(new Cell(x, z));
            if (r.Count == 0) { var c = Center(o); r.Add(new Cell(Js.Floor(c.x), Js.Floor(c.z))); } return r;
        }
        public static bool IsBlocking(ObjDef d) => d.layer == "normal";
        /// <summary>Is it really in the way of people walking?</summary>
        public static bool IsSolid(PlacedObject o) => o.on == null && IsBlocking(Db.Obj[o.defId]) && !Db.Obj[o.defId].stairs;

        /// <summary>Connected areas closed by walls. 0 = outside, 1.. = rooms.</summary>
        public static Rooms FindRooms(Lot l)
        {
            int w = l.size.w, d = l.size.d, D = Rows(l), S = Stride(l), count = 0; bool many = Levels(l) > 1; var ids = new short[w * D]; for (int i = 0; i < ids.Length; i++) ids[i] = -1; var g = new WallGrid(l); var st = new Stack<Cell>();
            void Flood(int sx, int sz, short id)
            {
                st.Push(new Cell(sx, sz)); ids[Idx(l, sx, sz)] = id;
                while (st.Count > 0) { var c = st.Pop(); for (int k = 0; k < 4; k++) { int nx = c.x + Dirs[k].x, nz = c.z + Dirs[k].z; if (!In(l, nx, nz) || ids[Idx(l, nx, nz)] != -1 || g.At(c.x, c.z, k) != 0) continue; ids[Idx(l, nx, nz)] = id; st.Push(new Cell(nx, nz)); } }
            }
            for (int z = 0; z < D; z++) for (int x = 0; x < w; x++)
            {
                int q = many ? z % S : z; if (!In(l, x, z) || !(x == 0 || q == 0 || x == w - 1 || q == d - 1) || ids[Idx(l, x, z)] != -1) continue;
                bool open = false; for (int k = 0; k < 4; k++) if (!In(l, x + Dirs[k].x, z + Dirs[k].z) && g.At(x, z, k) == 0) open = true; if (open) Flood(x, z, 0);
            }
            for (int z = 0; z < D; z++) for (int x = 0; x < w; x++) if (!In(l, x, z)) ids[Idx(l, x, z)] = 0; else if (ids[Idx(l, x, z)] == -1) Flood(x, z, (short)++count);
            return new Rooms { ids = ids, count = count };
        }

        /// <summary>The wall something hangs on: direction, line, and how far it reaches.</summary>
        public struct Span { public bool h; public int line, k; public double u0, u1, y0, y1; public string Key(int i) => WallKey(h ? 'h' : 'v', h ? i : line, h ? line : i); }
        public static Span WallSpan(PlacedObject o) { int k = (o.rot + 2) % 4; var c = Center(o); bool h = k % 2 == 0; var r = RectOf(o); int cx = Js.Floor(c.x), cz = Js.Floor(c.z); return new Span { h = h, k = k, line = k == 0 ? cz + 1 : k == 1 ? cx + 1 : k == 2 ? cz : cx, u0 = h ? r.x0 : r.z0, u1 = h ? r.x1 : r.z1, y0 = r.y0, y1 = r.y1 }; }
        public static Opening OpeningOf(Wall w) => w.kind == "ajto" ? Db.Door[w.variant] ?? Db.Door["fa"] : Db.Window[w.variant] ?? Db.Window["alap"];
        static string Over(string id) => id == "fuggony" || id == "sotetito" || id == "csipkefuggony" || id == "virszekreny" ? "ablak" : null;

        public struct Stair { public Cell low, high; public Rect3 hole; }
        /// <summary>Bottom and top step of a stair, and the opening it needs on the floor above.</summary>
        public static Stair StairPlan(Lot l, PlacedObject o) { double d = Db.Obj[o.defId].d / 2.0; P2 a = ToWorld(o, 0, d + 0.5), b = ToWorld(o, 0, -d - 0.5); int S = Stride(l); var r = RectOf(o); r.z0 += S; r.z1 += S; r.y0 = 0; r.y1 = 9; return new Stair { low = new Cell(Js.Floor(a.x), Js.Floor(a.z)), high = new Cell(Js.Floor(b.x), Js.Floor(b.z) + S), hole = r }; }
        public static IEnumerable<PlacedObject> StairsOf(Lot l) => l.objects.Values.Where(o => Db.Obj[o.defId].stairs);
        public static List<Rect3> HolesOn(Lot l, int n) => StairsOf(l).Where(o => LevelOf(l, Center(o).z) == n - 1).Select(o => StairPlan(l, o).hole).ToList();
        /// <summary>How high someone walking on the stairs is above their floor; empty if there are no stairs here.</summary>
        public static double? ClimbAt(Lot l, double x, double z)
        {
            if (Levels(l) < 2 && !l.objects.Values.Any(o => Db.Obj[o.defId].stairs)) return null;
            foreach (var o in StairsOf(l)) { var q = ToLocal(o, x, z); double d = Db.Obj[o.defId].d / 2.0; if (Math.Abs(q.x) < 0.52 && q.z < d + 0.02 && q.z > -d - 0.6) return Math.Max(0, Math.Min(1, (d - q.z) / (2 * d))) * LevelH; }
            return null;
        }

        public struct Top { public double y, x0, x1, z0, z1; }
        /// <summary>Surfaces of a piece of furniture where small things can stand.</summary>
        public static List<Top> TopsOf(PlacedObject o)
        {
            var r = new List<Top>(); var t = Db.T.TOPS[o.defId]; if (t == null) return r;
            foreach (var q in t) { P2 a = ToWorld(o, q[1], q[2]), b = ToWorld(o, q[3], q[4]); r.Add(new Top { y = q[0] + o.y, x0 = Math.Min(a.x, b.x), x1 = Math.Max(a.x, b.x), z0 = Math.Min(a.z, b.z), z1 = Math.Max(a.z, b.z) }); } return r;
        }
        static readonly HashSet<string> GardenOnly = new HashSet<string> { "fa", "fenyo", "medence", "agyas", "szokokut", "postalada" };

        public static Why CanPlace(Lot l, string defId, double x, double z, int rot, string ignore = null, string on = null, double y = 0)
        {
            var def = Db.Obj[defId]; var me = new PlacedObject { defId = defId, x = x, z = z, rot = rot, on = on, y = y }; var r = RectOf(me); string layer = def.layer; var c = Center(me); int cx = Js.Floor(c.x), cz = Js.Floor(c.z), n = LevelOf(l, c.z), z0 = n * Stride(l);
            if (r.x0 < -0.06 || r.z0 < z0 - 0.06 || r.x1 > l.size.w + 0.06 || r.z1 > z0 + l.size.d + 0.06 || !In(l, cx, cz)) return Why.No("Ez már a telken kívül van.");
            if (n > 0 && layer != "wall") foreach (var q in Cells(me)) if (!In(l, q) || l.tiles[Idx(l, q)] == null) return Why.No("Itt az emeleten nincs padló.");
            if (def.outdoor && n > 0 && GardenOnly.Contains(def.like ?? def.id)) return Why.No("Ez csak a kertbe való.");
            if (def.stairs)
            {
                if (n + 1 >= Levels(l)) return Why.No("Lépcső csak ott kell, ahol van fölötte emelet. Előbb adj a házhoz emeletet.");
                var p = StairPlan(l, me); bool T(int a, int b) => In(l, a, b) && l.tiles[Idx(l, a, b)] != null; var H = p.hole; if (!In(l, p.low) || LevelOf(l, p.low.z) != n) return Why.No("A lépcső aljánál hely kell a fellépéshez.");
                if (LevelOf(l, p.high.z) != n + 1 || !T(p.high.x, p.high.z)) return Why.No("A lépcső teteje nem ér padlóhoz az emeleten."); for (int a = Js.Floor(H.x0 + 0.1); a <= Js.Floor(H.x1 - 0.1); a++) for (int b = Js.Floor(H.z0 + 0.1); b <= Js.Floor(H.z1 - 0.1); b++) if (!T(a, b)) return Why.No("Az emelet itt nem ér a lépcső fölé.");
                int f = rot % 4, dn = (f + 2) % 4; if (BlocksWalk(WallAt(l, p.low.x, p.low.z, dn)) || WallAt(l, p.high.x, p.high.z, f) != null) return Why.No("Fal van a lépcső végénél.");
                var big = new Rect3(Math.Min(H.x0, p.high.x + 0.2), Math.Min(H.z0, p.high.z + 0.2), Math.Max(H.x1, p.high.x + 0.8), Math.Max(H.z1, p.high.z + 0.8), 0, 9); if (CrossesWall(l, H, 0.06)) return Why.No("Az emeleten fal van a lépcső fölött.");
                foreach (var o in l.objects.Values)
                {
                    if (o.id == ignore || o.on != null) continue; var od = Db.Obj[o.defId]; var q = RectOf(o); q.y0 = 0; q.y1 = 9; int lv = LevelOf(l, Center(o).z);
                    if (od.layer == "ceiling") { var t = r; t.y0 = 0; t.y1 = 9; if (lv == n && Hit(t, q)) return Why.No("Lámpa van a lépcső útjában."); continue; }
                    if (lv == n + 1 && od.layer != "wall" && Hit(big, q)) return Why.No("Az emeleten bútor van a lépcső fölött.");
                }
            }
            if (on == null && layer != "wall") { foreach (var H in HolesOn(l, n)) if (HitFlat(r, H)) return Why.No("Itt van a lépcső nyílása."); if (layer == "ceiling") foreach (var o in StairsOf(l)) if (o.id != ignore && HitFlat(r, RectOf(o))) return Why.No("Itt a lépcső megy föl."); }
            if (on != null)
            {
                var h = l.objects[on]; if (h == null) return Why.No("Ide nem lehet tenni."); var tops = TopsOf(h); int i = tops.FindIndex(q => Math.Abs(q.y - y) < 0.02 && c.x > q.x0 - 0.02 && c.x < q.x1 + 0.02 && c.z > q.z0 - 0.02 && c.z < q.z1 + 0.02);
                if (i < 0) return Why.No("Itt nem fér el, lelógna."); var t = tops[i]; if (r.x0 < t.x0 - 0.05 || r.x1 > t.x1 + 0.05 || r.z0 < t.z0 - 0.05 || r.z1 > t.z1 + 0.05) return Why.No("Itt nem fér el, lelógna.");
                double up = 0; foreach (var q in tops) if (q.y > t.y + 0.05 && (up == 0 || q.y < up)) up = q.y; if (up != 0 && r.y1 > up - 0.02) return Why.No("Ehhez a polchoz túl magas.");
                foreach (var o in l.objects.Values) if (o.id != ignore && o.on == on && Hit(r, RectOf(o), 0.004)) return Why.No("Itt már van valami."); return Why.Yes;
            }
            foreach (var o in l.objects.Values)
            {
                if (o.id == ignore || o.on != null) continue; var od = Db.Obj[o.defId]; string ol = od.layer; if ((layer == "floor") != (ol == "floor") || (layer == "ceiling") != (ol == "ceiling")) continue;
                var q = RectOf(o); if (!Hit(r, q)) continue;
                // a chair may be pushed under the table while its middle stays outside
                if ((def.seat && od.table) || (def.table && od.seat)) { var ch = def.seat ? me : o; var t = def.seat ? q : r; var m = Center(ch); if (Db.Obj[ch.defId].w <= 1 && (m.x < t.x0 - 0.02 || m.x > t.x1 + 0.02 || m.z < t.z0 - 0.02 || m.z > t.z1 + 0.02)) continue; }
                return Why.No(layer == "wall" && ol == "wall" ? "Ezen a falon már van valami." : "Itt már áll valami (" + od.name + ").");
            }
            if (layer == "wall")
            {
                var s = WallSpan(me); string over = Over(defId);
                for (int i = Js.Floor(s.u0 + 0.05); i <= Js.Floor(s.u1 - 0.05); i++)
                {
                    var w = l.walls[s.Key(i)]; if (w == null) return Why.No("Ez falra való: tedd egy falhoz.");
                    if (w.kind != "fal" && over != w.kind) { var D = OpeningOf(w); double a = Math.Max(s.u0, i + D.g), b = Math.Min(s.u1, i + 1 - D.g); if (b - a > 0.03 && s.y0 < D.y1 - 0.02 && s.y1 > D.y0 + 0.02) return Why.No(w.kind == "ajto" ? "Itt ajtó van. Csak fölé fér." : "Itt ablak van."); }
                }
                for (int i = Js.Floor(s.u0 + 0.08) + 1; i <= Js.Floor(s.u1 - 0.08); i++) { int f = s.k == 0 || s.k == 1 ? s.line - 1 : s.line; if (l.walls[s.h ? WallKey('v', i, f) : WallKey('h', f, i)] != null) return Why.No("Fal van útban."); }
                return s.y1 > (l.wallH == 0 ? WallH : l.wallH) + 0.02 || s.y0 < -0.01 ? Why.No("Itt nem fér el a falon.") : Why.Yes;
            }
            if (layer == "ceiling") return Why.Yes;
            if (CrossesWall(l, r, 0.06)) return Why.No("Fal van útban.");
            if (layer == "normal" && r.y0 < 1.9) foreach (var u in DoorsNear(l, r)) if (HitFlat(r, u)) return Why.No("Az ajtó elé nem tehetsz bútort.");
            return Why.Yes;
        }
        public static bool CrossesWall(Lot l, in Rect3 r, double e)
        {
            for (int i = Js.Floor(r.x0); i <= Js.Floor(r.x1); i++) for (int z = Js.Ceil(r.z0 + e); z < r.z1 - e; z++) if (l.walls[WallKey('h', i, z)] != null && Math.Min(r.x1 - e, i + 1) > Math.Max(r.x0 + e, i)) return true;
            for (int j = Js.Floor(r.z0); j <= Js.Floor(r.z1); j++) for (int x = Js.Ceil(r.x0 + e); x < r.x1 - e; x++) if (l.walls[WallKey('v', x, j)] != null && Math.Min(r.z1 - e, j + 1) > Math.Max(r.z0 + e, j)) return true;
            return false;
        }
        static Rect3 DoorZone(char o, int i, int j) { const double D = 0.7; return o == 'h' ? new Rect3(i + 0.1, j - D, i + 0.9, j + D, 0, 1) : new Rect3(i - D, j + 0.1, i + D, j + 0.9, 0, 1); }
        /// <summary>Space to keep free in front of doors.</summary>
        static IEnumerable<Rect3> DoorsNear(Lot l, Rect3 r) { for (int i = Js.Floor(r.x0) - 1; i <= Js.Floor(r.x1) + 1; i++) for (int j = Js.Floor(r.z0) - 1; j <= Js.Floor(r.z1) + 1; j++) for (int t = 0; t < 2; t++) { char o = t == 0 ? 'h' : 'v'; if (l.walls[WallKey(o, i, j)]?.kind == "ajto") yield return DoorZone(o, i, j); } }
        /// <summary>Is there room before and behind a door here?</summary>
        public static bool DoorFree(Lot l, string key) { ParseWall(key, out char o, out int x, out int z); var u = DoorZone(o, x, z); return !l.objects.Values.Any(q => (IsSolid(q) || Db.Obj[q.defId].stairs) && HitFlat(RectOf(q), u)); }
        /// <summary>Does something hang where the opening would be?</summary>
        public static bool WallBusy(Lot l, string key, Opening D, string kind) { ParseWall(key, out char o, out int x, out int z); int b = o == 'h' ? x : z, line = o == 'h' ? z : x; return l.objects.Values.Any(q => { if (Db.Obj[q.defId].layer != "wall" || Over(q.defId) == kind) return false; var s = WallSpan(q); return s.h == (o == 'h') && s.line == line && Math.Min(s.u1, b + 1 - D.g) - Math.Max(s.u0, b + D.g) > 0.03 && s.y0 < D.y1 && s.y1 > D.y0; }); }
        public static List<PlacedObject> HungOn(Lot l, string key) { ParseWall(key, out char o, out int x, out int z); int b = o == 'h' ? x : z, line = o == 'h' ? z : x; return l.objects.Values.Where(q => { if (Db.Obj[q.defId].layer != "wall") return false; var s = WallSpan(q); return s.h == (o == 'h') && s.line == line && s.u0 < b + 0.95 && s.u1 > b + 0.05; }).ToList(); }
        public static bool CellFree(Lot l, int x, int z) => !l.objects.Values.Any(q => IsSolid(q) && Cells(q).Contains(new Cell(x, z)));

        /// <summary>Snaps furniture neatly to walls and neighbours.</summary>
        public static P2 Settle(Lot l, PlacedObject me, string ignore = null, bool free = false)
        {
            var def = Db.Obj[me.defId]; double M = free ? 0.02 : 0.16; const double G = WallT + 0.012; var t = new PlacedObject { defId = me.defId, x = me.x, z = me.z, rot = me.rot, on = me.on, y = me.y };
            for (int pass = 0; pass < 2; pass++)
            {
                var r = RectOf(t); var c = Center(t);
                for (int ax = 0; ax < 2; ax++)
                {
                    bool X = ax == 0; double best = 0, bd = 9, lo = X ? r.x0 : r.z0, hi = X ? r.x1 : r.z1, mid = X ? c.x : c.z, a0 = X ? r.z0 : r.x0, a1 = X ? r.z1 : r.x1;
                    bool Walls(int line) { for (int i = Js.Floor(a0 + 0.08); i <= Js.Floor(a1 - 0.08); i++) if (l.walls[X ? WallKey('v', line, i) : WallKey('h', i, line)] != null) return true; return false; }
                    for (int L = Js.Floor(lo) - 1; L <= Js.Ceil(hi) + 1; L++) { if (!Walls(L)) continue; double d = mid >= L ? L + G - lo : L - G - hi; bool deep = mid >= L ? lo < L + G : hi > L - G; if (Math.Abs(d) < bd && (deep ? Math.Abs(d) < 0.5 : Math.Abs(d) < M)) { bd = Math.Abs(d); best = d; } }
                    if (best == 0 && !free && def.layer == "normal") foreach (var o in l.objects.Values)
                        {
                            if (o.id == ignore || o.on != null || !IsBlocking(Db.Obj[o.defId])) continue; var q = RectOf(o); double b0 = X ? q.z0 : q.x0, b1 = X ? q.z1 : q.x1; if (b1 < a0 + 0.05 || b0 > a1 - 0.05) continue; double e0 = X ? q.x0 : q.z0, e1 = X ? q.x1 : q.z1;
                            foreach (double d in new[] { e1 - lo, e0 - hi }) if (Math.Abs(d) < Math.Min(bd, 0.1)) { bd = Math.Abs(d); best = d; }
                        }
                    if (X) t.x += best; else t.z += best; r = RectOf(t); c = Center(t);
                }
            }
            return new P2(t.x, t.z);
        }

        /// <summary>Free place for a small thing on the listed furniture.</summary>
        public static PlacedObject TopSpot(Lot l, string defId, IEnumerable<PlacedObject> hosts)
        {
            Dims(Db.Obj[defId], 0, out int w, out int d);
            foreach (var o in hosts) foreach (var t in TopsOf(o)) for (int i = 0; i < 9; i++) for (int j = 0; j < 3; j++)
                        {
                            double X = t.x0 + (t.x1 - t.x0) * ((i * 5 + 4) % 9 + 0.5) / 9 - w / 2.0, Z = t.z0 + (t.z1 - t.z0) * ((j + 1) % 3 + 0.5) / 3 - d / 2.0;
                            if (CanPlace(l, defId, X, Z, 0, null, o.id, t.y).ok) return new PlacedObject { defId = defId, x = X, z = Z, rot = 0, on = o.id, y = t.y };
                        }
            return null;
        }
        /// <summary>Nearest free place for new furniture; garden things outside, the rest preferably inside.</summary>
        public static PlacedObject FreeSpot(Lot l, string defId, int x, int z, int reach = 9)
        {
            var rooms = FindRooms(l).ids; var def = Db.Obj[defId]; bool wall = def.layer == "wall", tiny = Math.Max(def.w, def.d) < 1; int lv = LevelOf(l, z); PlacedObject best = null; double bd = 1e9;
            for (int dz = -reach; dz <= reach; dz++) for (int dx = -reach; dx <= reach; dx++) for (int rot = 0; rot < (wall ? 4 : 1); rot++)
                    {
                        int X = x + dx, Z = z + dz; if (!In(l, X, Z) || LevelOf(l, Z) != lv) continue; double d = Js.Hypot(dx, dz) + ((rooms[Idx(l, X, Z)] == 0) == def.outdoor ? 0 : 50); if (d >= bd) continue;
                        Dims(def, rot, out int w, out int dd); double px = tiny ? X + 0.5 - w / 2.0 : X, pz = tiny ? Z + 0.5 - dd / 2.0 : Z; if (wall && WallAt(l, X, Z, (rot + 2) % 4) == null) continue;
                        if (CanPlace(l, defId, px, pz, rot).ok) { bd = d; best = new PlacedObject { defId = defId, x = px, z = pz, rot = rot }; }
                    }
            return best;
        }
        /// <summary>Distance to the edge of the table someone is facing; negative-infinite if there is none.</summary>
        public static double? FacingTable(Lot l, double x, double z, double rotY, double far = 1.15)
        {
            double n = Math.Sin(rotY), c = Math.Cos(rotY); double? best = null;
            foreach (var o in l.objects.Values) { var d = Db.Obj[o.defId]; if (!d.table || d.h < 0.6) continue; var r = RectOf(o); if (Math.Abs((r.x0 + r.x1) / 2 - x) + Math.Abs((r.z0 + r.z1) / 2 - z) > 4) continue; for (double t = -0.1; t < far; t += 0.02) { double a = x + n * t, b = z + c * t; if (a > r.x0 && a < r.x1 && b > r.z0 && b < r.z1) { if (best == null || t < best) best = t; break; } } }
            return best;
        }
        /// <summary>Value of the walls and furniture together.</summary>
        public static double LotValue(Lot l) { double v = l.value; foreach (var o in l.objects.Values) v += Db.Obj[o.defId].price; foreach (var w in l.walls.Values) v += w.kind == "fal" ? WallCost : w.kind == "ajto" ? DoorCost : WindowCost; return v; }
        /// <summary>Place of the gate at the front of the lot; in the middle at churches.</summary>
        public static int GateX(Lot l) => Js.Floor(l.size.w * (l.wallH != 0 ? 0.5 : 0.4));
    }
}
