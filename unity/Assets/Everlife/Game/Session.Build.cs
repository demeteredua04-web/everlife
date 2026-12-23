using System;
using System.Collections.Generic;
using System.Linq;
using Everlife.Core;
using Everlife.Geometry;

namespace Everlife.Game
{
    /// <summary>What the pipette found: a colour, all colours of the thing, and where it came from (fal, padlo, ajto, ablak, butor).</summary>
    public sealed class Sample { public string color, from, pattern, variant, objectId; public List<string> all; }
    /// <summary>A door or window as it is chosen in the build panel.</summary>
    public sealed class OpeningBrush { public string variant, color, color2; }
    /// <summary>What the tools paint with.</summary>
    public sealed class Brushes
    {
        public TileSurface floor = new TileSurface { pattern = "parketta", color = "#c99f70" }, wall = new TileSurface { pattern = "sima", color = "#f3e6d2" };
        /// <summary>Paint the whole room (outside: the whole front), not only one cell or wall.</summary>
        public bool room = true; public OpeningBrush door = Of(Db.Door["fa"]), window = Of(Db.Window["alap"]);
        public static OpeningBrush Of(Opening o) => new OpeningBrush { variant = o.id, color = o.color, color2 = o.color2 };
        public OpeningBrush Opening(string tool) => tool == Tools.Door ? door : window;
    }
    /// <summary>A wall and one of its sides: 'A' faces north/west, 'B' faces south/east. u: place along the wall 0…1, y: height, d: distance.</summary>
    public struct WallHit { public string k; public char s; public double u, y, d; }

    public sealed partial class GameSession
    {
        public string Tool { get; private set; } public Brushes Brush = new Brushes();
        /// <summary>Colours copied with the pipette, newest first, at most 8.</summary>
        public List<string> Clip = new List<string>();
        /// <summary>When set, the next tap picks up a colour and gives it to this.</summary>
        public Action<Sample> Sampler;
        /// <summary>Selected furniture: can be dragged at once.</summary>
        public string Picked; Cell? drag;

        public void SetTool(string t)
        {
            Tool = t; if (t == Tools.Roof) SetLevel(LevelCount - 1, true); else if (t != null && Outside) SetLevel(Level, false); Sampler = null; if (t == Tools.Pipette) Sampler = s =>
            {
                if (s.from == "padlo") { Brush.floor = new TileSurface { pattern = s.pattern, color = s.color }; SetTool(Tools.Floor); }
                else if (s.from == "ajto" || s.from == "ablak") { var o = Brush.Opening(s.from); o.variant = s.variant; o.color = s.all[0]; o.color2 = s.all[1]; SetTool(s.from); }
                else { Brush.wall = new TileSurface { pattern = s.pattern ?? Brush.wall.pattern, color = s.color }; SetTool(Tools.Paint); }
                OnMsg(s.from == "butor" ? "Szín kimásolva: most falra festheted, vagy a Padlónál, Ajtónál is ott van a színek elején." : "Kimásolva! Koppints oda, ahová ugyanilyet szeretnél. Előtte még módosíthatod."); OnChange();
            }; Picked = null; ClearMarks(); drag = null;
        }

        // ================= helper shapes =================
        /// <summary>Shapes that show what a tool would do. MarksVersion changes whenever they do.</summary>
        public readonly List<Mark> Marks = new List<Mark>(); public int MarksVersion { get; private set; }
        void ClearMarks() { if (Marks.Count == 0) return; Marks.Clear(); MarksVersion++; }
        void Show(List<string> edges, List<Cell> tiles, string color)
        {
            Marks.Clear(); MarksVersion++; double up = Level * Lots.LevelH; if (edges != null) foreach (var k in edges) { Lots.ParseWall(k, out char o, out int x, out int z); bool h = o == 'h'; Marks.Add(new Mark { kind = MarkKind.Box, pos = new V3(h ? x + 0.5 : x, 0.36 + up, (h ? z : z + 0.5) - Z0), size = new V3(h ? 1 : 0.18, 0.7, h ? 0.18 : 1), color = color, opacity = 0.6, order = 5 }); }
            if (tiles != null) foreach (var t in tiles) Marks.Add(new Mark { kind = MarkKind.Tile, pos = new V3(t.x + 0.5, 0.05 + up, t.z + 0.5 - Z0), size = new V3(0.96, 0, 0.96), color = color, opacity = 0.6, order = 5 });
        }
        void ShowSides(List<WallHit> l, string color)
        {
            Show(null, null, color); double up = Level * Lots.LevelH;
            foreach (var q in l)
            {
                Lots.ParseWall(q.k, out char o, out int x, out int z); double H = ShownHeight(q.k), n = q.s == 'B' ? 0.1 : -0.1; bool h = o == 'h';
                void Add(double y0, double y1, double th, string c, double op) => Marks.Add(new Mark { kind = MarkKind.Box, pos = new V3(h ? x + 0.5 : x + n, (y0 + y1) / 2 + up, (h ? z + n : z + 0.5) - Z0), size = new V3(h ? 1 : th, y1 - y0, h ? th : 1), color = c, opacity = op, order = 5 });
                Add(0, H, 0.03, color, 0.55); Add(0, 0.05, 0.09, "#2f9e6e", 0.95); Add(H - 0.05, H, 0.09, "#2f9e6e", 0.95);
            }
        }

        // ================= pipette =================
        /// <summary>What can be copied at this point; null if nothing.</summary>
        public Sample SampleAt(Ray r)
        {
            World.PickObjects(r, hits); ObjectHit thing = default; bool any = false; foreach (var h in hits) if (h.plain) { thing = h; any = true; break; } bool wall = WallAt(r, true, out var w); double gd = CameraRig.Ground(r, Level * Lots.LevelH, out double gx, out double gz) ? (Camera.Position - new V3(gx, Level * Lots.LevelH, gz)).Length : 1e9;
            if (any && thing.distance < (wall ? w.d : 1e9) && thing.distance < gd + 0.05)
            {
                var ob = Lot.objects[thing.id]; if (ob != null) { string near = null; double best = 1e9; foreach (var c in ob.colors) { double d = Rgb.Hex(c).Distance(thing.color); if (d < best) { best = d; near = c; } } return new Sample { color = near ?? thing.color.ToHex(), all = ob.colors.ToList(), from = "butor", objectId = ob.id }; }
            }
            if (wall && w.d < gd + 0.3)
            {
                var W = Lot.walls[w.k]; if (W.kind != "fal" && OpeningHit(w)) { var D = Lots.OpeningOf(W); string a = W.color ?? D.color, b = W.color2 ?? D.color2; return new Sample { color = a, all = new List<string> { a, b }, from = W.kind, variant = D.id }; }
                string col = w.s == 'A' ? W.colorA : W.colorB; return new Sample { color = col, all = new List<string> { col }, from = "fal", pattern = w.s == 'A' ? W.patternA : W.patternB };
            }
            var q = CellAt(r); var t = q != null ? Lot.tiles[Lots.Idx(Lot, q.Value)] : null; return t != null ? new Sample { color = t.color, all = new List<string> { t.color }, from = "padlo", pattern = t.pattern } : null;
        }
        /// <summary>On the door or window itself, not on the wall beside it.</summary>
        bool OpeningHit(WallHit h) { var D = Lots.OpeningOf(Lot.walls[h.k]); return h.u > D.g - 0.03 && h.u < 1.03 - D.g && h.y > D.y0 - 0.05 && h.y < D.y1 + 0.05; }
        public void AddClip(IEnumerable<string> c) => Clip = c.Select(x => x.ToLowerInvariant()).Concat(Clip).Distinct().Take(8).ToList();
        void TakeSample(Ray r)
        {
            var s = SampleAt(r); if (s == null) { OnMsg("Itt nincs mit másolni. Koppints falra, padlóra, ajtóra, ablakra vagy bútorra."); return; }
            Beep(Sounds.Tap); AddClip(s.from == "butor" ? new[] { s.color }.Concat(s.all) : s.all); var f = Sampler; Sampler = null; f?.Invoke(s); OnHud();
        }

        // ================= finding walls and cells =================
        /// <summary>Which wall, and which side of it, is seen at this point. strict: only a direct hit; otherwise the foot of a wall counts, too.</summary>
        public bool WallAt(Ray r, bool strict, out WallHit best)
        {
            const double T = 0.08; best = default; bool any = false; double B0 = Level * Lots.LevelH; var l = Lot;
            foreach (var k in l.walls.Keys)
            {
                Lots.ParseWall(k, out char o, out int x, out int z); if (Lots.LevelOf(l, z) != Level) continue; bool h = o == 'h'; double H = ShownHeight(k), Z = z - Z0, t0 = 0, t1 = 1e9;
                BoxWorld.Slab(r.o.x, r.d.x, h ? x : x - T, h ? x + 1 : x + T, ref t0, ref t1); BoxWorld.Slab(r.o.y, r.d.y, B0, B0 + H, ref t0, ref t1); BoxWorld.Slab(r.o.z, r.d.z, h ? Z - T : Z, h ? Z + T : Z + 1, ref t0, ref t1); if (t0 > t1 || (any && best.d <= t0)) continue;
                var p = r.o + r.d * t0; double n = h ? p.z - Z : p.x - x; any = true; best = new WallHit { k = k, s = n > 0 ? 'B' : 'A', u = h ? p.x - x : p.z - Z, y = p.y - B0, d = t0 };
            }
            if (any || strict) return any; string e = EdgeNear(r); if (e == null || !Gnd(r, 0, out double gx, out double gz)) return false; Lots.ParseWall(e, out char eo, out int ex, out int ez); best = new WallHit { k = e, s = (eo == 'h' ? gz > ez : gx > ex) ? 'B' : 'A', u = 0.5 }; return true;
        }
        /// <summary>The standing wall meant by this point: a direct hit, or the nearest one on the ground.</summary>
        public string EdgeNear(Ray r)
        {
            if (WallAt(r, true, out var hit)) return hit.k; if (!Gnd(r, 0.1, out _, out _)) return null; string best = null; double bd = 1e9; var l = Lot;
            void Near(double y, double lim)
            {
                if (!Gnd(r, y, out double qx, out double qz)) return;
                foreach (var k in l.walls.Keys) { Lots.ParseWall(k, out char o, out int x, out int z); if (Lots.LevelOf(l, z) != Level) continue; double dx = o == 'h' ? Math.Max(0, Math.Max(x - qx, qx - x - 1)) : Math.Abs(qx - x), dz = o == 'h' ? Math.Abs(qz - z) : Math.Max(0, Math.Max(z - qz, qz - z - 1)), d = Js.Hypot(dx, dz) + y * 0.02; if (d < lim && d < bd) { bd = d; best = k; } }
            }
            Near(0.1, 0.42); Near(0.35, 0.4); if (WallMode != WallModes.Down) { Near(0.9, 0.2); Near(1.5, 0.2); Near(2.1, 0.2); } return best;
        }
        /// <summary>Nearest corner of the grid.</summary>
        Cell? Corner(Ray r) { if (!Gnd(r, 0, out double x, out double z)) return null; return new Cell((int)Math.Max(0, Math.Min(Lot.size.w, Js.Round(x))), Z0 + (int)Math.Max(0, Math.Min(Lot.size.d, Js.Round(z - Z0)))); }
        Cell? CellAt(Ray r) { if (!Gnd(r, 0, out double gx, out double gz)) return null; int x = Js.Floor(gx), z = Js.Floor(gz); return Lots.In(Lot, x, z) && Lots.LevelOf(Lot, z) == Level ? new Cell(x, z) : (Cell?)null; }
        static List<string> WallLine(Cell a, Cell b)
        {
            var r = new List<string>(); if (Math.Abs(b.x - a.x) >= Math.Abs(b.z - a.z)) for (int x = Math.Min(a.x, b.x); x < Math.Max(a.x, b.x); x++) r.Add(Lots.WallKey('h', x, a.z)); else for (int z = Math.Min(a.z, b.z); z < Math.Max(a.z, b.z); z++) r.Add(Lots.WallKey('v', a.x, z)); return r;
        }
        static List<string> RoomWalls(Cell a, Cell b)
        {
            int x0 = Math.Min(a.x, b.x), x1 = Math.Max(a.x, b.x), z0 = Math.Min(a.z, b.z), z1 = Math.Max(a.z, b.z); var r = new List<string>(); if (x0 == x1 || z0 == z1) return r;
            for (int x = x0; x < x1; x++) { r.Add(Lots.WallKey('h', x, z0)); r.Add(Lots.WallKey('h', x, z1)); } for (int z = z0; z < z1; z++) { r.Add(Lots.WallKey('v', x0, z)); r.Add(Lots.WallKey('v', x1, z)); } return r;
        }
        static List<Cell> FloorCells(Cell a, Cell b) { var r = new List<Cell>(); for (int x = Math.Min(a.x, b.x); x <= Math.Max(a.x, b.x); x++) for (int z = Math.Min(a.z, b.z); z <= Math.Max(a.z, b.z); z++) r.Add(new Cell(x, z)); return r; }
        /// <summary>All cells of the closed room around a cell; null outdoors.</summary>
        List<Cell> RoomCells(Cell c)
        {
            var R = Lots.FindRooms(Lot); int id = R.ids[Lots.Idx(Lot, c)]; if (id <= 0) return null; var r = new List<Cell>(); for (int z = Z0; z < Z0 + Lot.size.d; z++) for (int x = 0; x < Lot.size.w; x++) if (R.ids[Lots.Idx(Lot, x, z)] == id) r.Add(new Cell(x, z)); return r;
        }
        /// <summary>A wall cannot go through furniture.</summary>
        bool WallsFree(List<string> keys)
        {
            var l = Lot; var t = new Lot { size = l.size, levels = l.levels, wallH = l.wallH }; foreach (var k in keys) { t.walls = new Map<Wall> { { k, new Wall() } }; foreach (var ob in l.objects.Values) { string y = Db.Obj[ob.defId].layer; if (ob.on == null && y != "wall" && y != "ceiling" && Lots.CrossesWall(t, Lots.RectOf(ob), 0.06)) return false; } } return true;
        }
        /// <summary>The sides to paint: one wall, or the whole room (outside: the whole front).</summary>
        List<WallHit> PaintSides(WallHit h)
        {
            if (!Brush.room) return new List<WallHit> { h }; var l = Lot; var R = Lots.FindRooms(l); int Id(int x, int z) => Lots.In(l, x, z) ? Math.Max(0, (int)R.ids[Lots.Idx(l, x, z)]) : 0; int Of(string k, char s) { Lots.ParseWall(k, out char o, out int x, out int z); return s == 'B' ? Id(x, z) : o == 'h' ? Id(x, z - 1) : Id(x - 1, z); }
            int me = Of(h.k, h.s); var r = new List<WallHit>(); foreach (var k in l.walls.Keys) for (int i = 0; i < 2; i++) { char s = i == 0 ? 'A' : 'B'; if (Of(k, s) == me && (me > 0 || Of(k, s == 'A' ? 'B' : 'A') > 0 || k == h.k)) r.Add(new WallHit { k = k, s = s }); } return r;
        }

        // ================= drawing =================
        const string Good = "#3fae7f", Wrong = "#d8433b";
        /// <summary>Starts drawing a wall, a room or a floor.</summary>
        public bool StartDraw(Ray r) { if (Engine == null || Mode != Modes.Build || Tool == null || InStudio) return false; if (Tool == Tools.Wall || Tool == Tools.Room) drag = Corner(r); else if (Tool == Tools.Floor) drag = CellAt(r); MoveDraw(r); return true; }
        /// <summary>Shows what the tool would do here. hover: the mouse moves without a button.</summary>
        public void MoveDraw(Ray r, bool hover = false)
        {
            string t = Tool; if (t == Tools.Pipette || t == Tools.Roof || t == Tools.Storey) return;
            if (hover && t != Tools.Door && t != Tools.Window && t != Tools.Demolish && t != Tools.Paint)
            {
                bool f = t == Tools.Floor; var c = f ? CellAt(r) : Corner(r); Show(null, null, "#fff"); if (c == null) return; double e = f ? 0.5 : 0, y = (f ? 0.06 : 0.25) + Level * Lots.LevelH;
                Marks.Add(new Mark { kind = f ? MarkKind.Tile : MarkKind.Post, pos = new V3(c.Value.x + e, y, c.Value.z + e - Z0), size = f ? new V3(0.96, 0, 0.96) : new V3(0.26, 0.5, 0.26), color = f ? Brush.floor.color : Good, opacity = 0.75, order = 6 }); return;
            }
            if (t == Tools.Wall || t == Tools.Room) { var c = Corner(r); if (c == null) return; if (drag == null) drag = c; var e = t == Tools.Wall ? WallLine(drag.Value, c.Value) : RoomWalls(drag.Value, c.Value); Show(e, null, WallsFree(e) ? Good : Wrong); return; }
            if (t == Tools.Floor) { var c = CellAt(r); if (c == null) return; if (drag == null) drag = c; Show(null, (Brush.room ? RoomCells(c.Value) : null) ?? FloorCells(drag.Value, c.Value), Brush.floor.color); return; }
            if (t == Tools.Paint) { if (WallAt(r, false, out var h)) ShowSides(PaintSides(h), Brush.wall.color); else Show(null, null, "#fff"); return; }
            var k = EdgeNear(r); Show(k != null ? new List<string> { k } : null, null, t == Tools.Demolish ? Wrong : Good);
        }
        void NoStep() => undo.RemoveAt(undo.Count - 1);
        /// <summary>Does what the tool is for. moved: it was a drag, not a tap.</summary>
        public void EndDraw(Ray r, bool moved)
        {
            string t = Tool; var l = Lot; var W = l.walls; if (t == Tools.Roof || t == Tools.Storey) return; ClearMarks(); var from = drag; drag = null;
            if (t == Tools.Wall || t == Tools.Room)
            {
                var to = Corner(r); if (to == null || from == null) return; Cell c = to.Value, d = from.Value; var all = t == Tools.Wall ? WallLine(d, c) : RoomWalls(d, c); var e = all.Where(q => W[q] == null).ToList();
                if (all.Count == 0) { if (!moved) OnMsg(t == Tools.Wall ? "Húzd az ujjad vagy az egeret a fal egyik végétől a másikig." : "Húzz egy téglalapot a szoba két sarka között."); return; } if (!WallsFree(all)) { OnMsg("Bútor van útban, előbb told arrébb."); Beep(Sounds.Bad); return; } if (e.Count == 0) return;
                Begin(); if (!Pay(e.Count * Lots.WallCost)) { NoStep(); return; } foreach (var q in e) W[q] = new Wall { kind = "fal", variant = "alap", colorA = Lots.OuterColor, colorB = Lots.OuterColor, patternA = Lots.OuterPattern, patternB = Lots.OuterPattern };
                if (t == Tools.Room) for (int x = Math.Min(d.x, c.x); x < Math.Max(d.x, c.x); x++) for (int z = Math.Min(d.z, c.z); z < Math.Max(d.z, c.z); z++) { int i = Lots.Idx(l, x, z); if (l.tiles[i] == null) l.tiles[i] = Copy(Brush.floor); } Beep(Sounds.Drop); Changed(true); return;
            }
            if (t == Tools.Floor)
            {
                var c = CellAt(r); if (c == null || from == null) return; var rc = Brush.room ? RoomCells(c.Value) : null; if (Brush.room && rc == null && !moved) OnMsg("Ez nem zárt szoba, ezért csak ezt a mezőt festettem.");
                var cs = (rc ?? FloorCells(from.Value, c.Value)).Where(q => { var o = l.tiles[Lots.Idx(l, q)]; return o == null || o.pattern != Brush.floor.pattern || o.color != Brush.floor.color; }).ToList(); if (cs.Count == 0) return;
                Begin(); if (!Pay(cs.Count * Lots.FloorCost)) { NoStep(); return; } foreach (var q in cs) l.tiles[Lots.Idx(l, q)] = Copy(Brush.floor); Beep(Sounds.Drop); Changed(true); return;
            }
            var k = EdgeNear(r);
            if (t == Tools.Demolish)
            {
                if (k != null) { Begin(); var o = W[k]; foreach (var h in Lots.HungOn(l, k)) Take(h); W.Remove(k); Earn(o.kind == "fal" ? Lots.WallCost : o.kind == "ajto" ? Lots.DoorCost : Lots.WindowCost); Beep(Sounds.Drop); Changed(true); }
                else { var c = CellAt(r); if (c != null && l.tiles[Lots.Idx(l, c.Value)] != null) { Begin(); l.tiles[Lots.Idx(l, c.Value)] = null; Beep(Sounds.Drop); Changed(true); } } return;
            }
            if (k == null) { OnMsg("Koppints egy falra."); return; } var w = W[k];
            if (t == Tools.Door || t == Tools.Window)
            {
                var br = Brush.Opening(t); var D = t == Tools.Door ? Db.Door : Db.Window; var std = t == Tools.Door ? Db.Door["fa"] : Db.Window["alap"];
                if (w.kind == t) { var cur = D[w.variant] ?? std; Begin(); if (cur.id == br.variant && (w.color ?? cur.color) == br.color && (w.color2 ?? cur.color2) == br.color2) { w.kind = "fal"; w.variant = "alap"; w.color = w.color2 = null; } else { w.variant = br.variant; w.color = br.color; w.color2 = br.color2; } Beep(Sounds.Drop); Changed(true); return; }
                if (Lots.WallBusy(l, k, D[br.variant] ?? std, t)) { OnMsg("Előbb vedd le a falról, ami rajta van."); return; } if (t == Tools.Door && !Lots.DoorFree(l, k)) { OnMsg("Bútor áll a fal előtt, oda nem nyílna az ajtó."); Beep(Sounds.Bad); return; }
                Begin(); if (!Pay(t == Tools.Door ? Lots.DoorCost : Lots.WindowCost)) { NoStep(); return; } w.kind = t; w.variant = br.variant; w.color = br.color; w.color2 = br.color2; Beep(Sounds.Drop); Changed(true); return;
            }
            if (t == Tools.Paint)
            {
                if (!WallAt(r, false, out var hit)) return; var b = Brush.wall; var need = PaintSides(hit).Where(q => { var o = W[q.k]; return q.s == 'A' ? o.colorA != b.color || o.patternA != b.pattern : o.colorB != b.color || o.patternB != b.pattern; }).ToList(); if (need.Count == 0) return;
                Begin(); if (!Pay(need.Count * Lots.PaintCost)) { NoStep(); return; } foreach (var q in need) { var o = W[q.k]; if (q.s == 'A') { o.colorA = b.color; o.patternA = b.pattern; } else { o.colorB = b.color; o.patternB = b.pattern; } } Beep(Sounds.Drop); Changed(true);
            }
        }
    }
}
