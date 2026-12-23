using System;
using System.Collections.Generic;
using System.Linq;

namespace Everlife.Core
{
    /// <summary>Walkability map: walls on the edges, furniture with its real size. Rebuild it when the lot changes.</summary>
    public sealed class Nav
    {
        const double Core = 0.24, Body = 0.17;
        public readonly Lot lot; public readonly byte[] blocked; public readonly WallGrid walls;
        readonly List<Rect3>[] near; readonly Dictionary<int, int> links = new Dictionary<int, int>(); readonly int D, W;
        // reused between path searches so walking makes no garbage
        readonly float[] g; readonly int[] prev; readonly bool[] closed, goal; readonly List<KeyValuePair<double, int>> open = new List<KeyValuePair<double, int>>(); readonly List<KeyValuePair<int, double>> step = new List<KeyValuePair<int, double>>();

        public struct Ends { public Cell low, high; public List<Cell> hole; }
        public static Ends StairEnds(Lot l, PlacedObject o)
        {
            int n = Db.Obj[o.defId].d; double d = n / 2.0; P2 a = Lots.ToWorld(o, 0, d + 0.5), b = Lots.ToWorld(o, 0, -d - 0.5); int S = Lots.Stride(l); var hole = new List<Cell>(); for (int i = 0; i < n; i++) { var p = Lots.ToWorld(o, 0, -d + 0.5 + i); hole.Add(new Cell(Js.Floor(p.x), Js.Floor(p.z) + S)); }
            return new Ends { low = new Cell(Js.Floor(a.x), Js.Floor(a.z)), high = new Cell(Js.Floor(b.x), Js.Floor(b.z) + S), hole = hole };
        }

        public Nav(Lot lot, string skip = null)
        {
            this.lot = lot; W = lot.size.w; D = Lots.Rows(lot); int n = W * D; blocked = new byte[n]; near = new List<Rect3>[n]; walls = new WallGrid(lot); g = new float[n]; prev = new int[n]; closed = new bool[n]; goal = new bool[n];
            if (Lots.Levels(lot) > 1) for (int z = 0; z < D; z++) for (int x = 0; x < W; x++) if (!Lots.In(lot, x, z) || (Lots.LevelOf(lot, z) > 0 && lot.tiles[I(x, z)] == null)) blocked[I(x, z)] = 1;
            foreach (var o in lot.objects.Values)
            {
                if (o.id == skip) continue;
                if (Db.Obj[o.defId].stairs)
                {
                    var e = StairEnds(lot, o); foreach (var c in Lots.Cells(o).Concat(e.hole)) if (Lots.In(lot, c)) blocked[I(c.x, c.z)] = 1;
                    if (Lots.In(lot, e.low) && Lots.In(lot, e.high)) { links[I(e.low)] = I(e.high); links[I(e.high)] = I(e.low); } continue;
                }
                if (!Lots.IsSolid(o)) continue; var r = Lots.RectOf(o); if (r.y1 < 0.06) continue;
                for (int z = Js.Floor(r.z0 - 0.6); z <= Js.Floor(r.z1 + 0.6); z++) for (int x = Js.Floor(r.x0 - 0.6); x <= Js.Floor(r.x1 + 0.6); x++)
                    {
                        if (!Lots.In(lot, x, z)) continue; int i = I(x, z); (near[i] ?? (near[i] = new List<Rect3>())).Add(r);
                        if (r.x0 < x + 0.5 + Core && r.x1 > x + 0.5 - Core && r.z0 < z + 0.5 + Core && r.z1 > z + 0.5 - Core) blocked[i] = 1;
                    }
            }
        }
        int I(int x, int z) => z * W + x; int I(Cell c) => c.z * W + c.x;
        List<Rect3> Near(double x, double z) { int i = I(Js.Floor(x), Js.Floor(z)); return i >= 0 && i < near.Length ? near[i] : null; }
        public bool Free(int x, int z) => Lots.In(lot, x, z) && blocked[I(x, z)] == 0;
        public bool Free(Cell c) => Free(c.x, c.z);

        /// <summary>Does a person fit through straight between two points?</summary>
        public bool Clear(double ax, double az, double bx, double bz, double b = Body)
        {
            var p = Near(ax, az); var q = Near(bx, bz); if ((p != null && Cuts(p, ax, az, bx, bz, b)) || (q != null && Cuts(q, ax, az, bx, bz, b))) return false; return !walls.Between(ax, az, bx, bz);
        }
        static bool Cuts(List<Rect3> l, double ax, double az, double bx, double bz, double b)
        {
            foreach (var r in l) { double t0 = 0, t1 = 1; Clip(ax, bx - ax, r.x0 - b, r.x1 + b, ref t0, ref t1); Clip(az, bz - az, r.z0 - b, r.z1 + b, ref t0, ref t1); if (t0 < t1 - 1e-6) return true; } return false;
        }
        static void Clip(double p, double d, double lo, double hi, ref double t0, ref double t1) { if (Math.Abs(d) < 1e-6) { if (p <= lo || p >= hi) t0 = 2; return; } double u = (lo - p) / d, v = (hi - p) / d; t0 = Math.Max(t0, Math.Min(u, v)); t1 = Math.Min(t1, Math.Max(u, v)); }

        /// <summary>One step in one of 8 directions.</summary>
        public bool CanStep(int x, int z, int dx, int dz)
        {
            if (!Free(x + dx, z + dz)) return false;
            if (dx != 0 && dz != 0)
            {
                int kx = dx > 0 ? 1 : 3, kz = dz > 0 ? 0 : 2; // no cutting corners, and doors only straight
                if (!Free(x + dx, z) || !Free(x, z + dz) || walls.At(x, z, kx) != 0 || walls.At(x, z, kz) != 0 || walls.At(x + dx, z, kz) != 0 || walls.At(x, z + dz, kx) != 0) return false;
            }
            else if (WallGrid.Blocks(walls.At(x, z, dz == 1 ? 0 : dx == 1 ? 1 : dz == -1 ? 2 : 3))) return false;
            return near[I(x, z)] == null || Squeeze(x + 0.5, z + 0.5, x + dx + 0.5, z + dz + 0.5);
        }
        bool Squeeze(double ax, double az, double bx, double bz)
        {   // someone standing in a bad place may always step out
            var l = Near(ax, az); if (l != null) foreach (var r in l) if (ax > r.x0 - Body && ax < r.x1 + Body && az > r.z0 - Body && az < r.z1 + Body) return true; return Clear(ax, az, bx, bz);
        }
        List<KeyValuePair<int, double>> Next(int c)
        {
            step.Clear(); int x = c % W, z = c / W;
            for (int dx = -1; dx <= 1; dx++) for (int dz = -1; dz <= 1; dz++) if ((dx != 0 || dz != 0) && CanStep(x, z, dx, dz)) step.Add(new KeyValuePair<int, double>(I(x + dx, z + dz), dx != 0 && dz != 0 ? 1.4142 : 1));
            if (links.TryGetValue(c, out int L) && blocked[L] == 0) step.Add(new KeyValuePair<int, double>(L, 4)); return step;
        }
        /// <summary>Every cell that can be reached from here.</summary>
        public bool[] Reach(Cell from) { var seen = new bool[blocked.Length]; var st = new Stack<int>(); st.Push(I(from)); seen[I(from)] = true; while (st.Count > 0) foreach (var n in Next(st.Pop())) if (!seen[n.Key]) { seen[n.Key] = true; st.Push(n.Key); } return seen; }

        /// <summary>Shortest way to the nearest goal, without the starting cell. Empty if there is none.</summary>
        public List<Cell> Path(Cell from, List<Cell> goals)
        {
            var gs = goals.Where(Free).ToList(); if (gs.Count == 0 || !Lots.In(lot, from)) return null; bool flat = links.Count == 0;
            for (int i = 0; i < g.Length; i++) { g[i] = 1e9f; prev[i] = -1; closed[i] = false; goal[i] = false; } foreach (var c in gs) goal[I(c)] = true;
            double H(int x, int z) { if (!flat) return 0; double m = 1e9; foreach (var c in gs) { int a = Math.Abs(c.x - x), b = Math.Abs(c.z - z); m = Math.Min(m, Math.Max(a, b) + 0.4142 * Math.Min(a, b)); } return m; }
            int s = I(from); g[s] = 0; open.Clear(); open.Add(new KeyValuePair<double, int>(H(from.x, from.z), s));
            while (open.Count > 0)
            {
                int bi = 0; for (int i = 1; i < open.Count; i++) if (open[i].Key < open[bi].Key) bi = i; int c = open[bi].Value; open[bi] = open[open.Count - 1]; open.RemoveAt(open.Count - 1);
                if (closed[c]) continue; closed[c] = true;
                if (goal[c]) { var r = new List<Cell>(); for (int k = c; k != s; k = prev[k]) r.Add(new Cell(k % W, k / W)); r.Reverse(); return r; }
                foreach (var n in Next(c)) { double ng = (double)g[c] + n.Value; if (ng < (double)g[n.Key] - 1e-4) { g[n.Key] = (float)ng; prev[n.Key] = c; open.Add(new KeyValuePair<double, int>(ng + H(n.Key % W, n.Key / W), n.Key)); } }
            }
            return null;
        }
        public Cell NearestFree(int x, int z)
        {
            int S = Lots.Stride(lot), lv = Lots.LevelOf(lot, z); bool many = Lots.Levels(lot) > 1;
            for (int r = 0; r < Math.Max(W, S); r++)
            {
                Cell? best = null; double bd = 1e9;
                for (int i = -r; i <= r; i++) for (int j = -r; j <= r; j++) if (Math.Max(Math.Abs(i), Math.Abs(j)) == r && Free(x + i, z + j) && (!many || Lots.LevelOf(lot, z + j) == lv)) { double d = Js.Hypot(i, j) + (r > 0 && walls.Between(x + 0.5, z + 0.5, x + i + 0.5, z + j + 0.5) ? 1.5 : 0); if (d < bd) { bd = d; best = new Cell(x + i, z + j); } }
                if (best != null) return best.Value;
            }
            return new Cell(Math.Max(0, x), Math.Max(0, z));
        }
        public Cell NearestFree(Cell c) => NearestFree(c.x, c.z);

        /// <summary>Cells from which an object can be used.</summary>
        public List<Cell> Approach(PlacedObject o)
        {
            var def = Db.Obj[o.defId]; var host = o.on != null ? lot.objects[o.on] : null; if (host != null) return Approach(host);
            if (def.stairs) { var e = StairEnds(lot, o); return Free(e.low) && Free(e.high) ? new List<Cell> { e.low, e.high } : new List<Cell>(); }
            var r = Lots.RectOf(o); var c = Lots.Center(o); var s = Lots.SizeOf(o.defId); double hw = (s[3] - s[0]) / 2, mx = (s[0] + s[3]) / 2; bool front = def.use == "front" || def.layer == "wall"; var res = new List<KeyValuePair<Cell, double>>();
            if (def.layer == "floor" || def.layer == "ceiling") { var own = Lots.Cells(o).Where(Free).ToList(); if (own.Count > 0) return own; }
            for (int z = Js.Floor(r.z0 - 1.4); z <= Js.Floor(r.z1 + 1.4); z++) for (int x = Js.Floor(r.x0 - 1.4); x <= Js.Floor(r.x1 + 1.4); x++)
                {
                    if (!Free(x, z)) continue; double px = x + 0.5, pz = z + 0.5, nx = Math.Max(r.x0, Math.Min(r.x1, px)), nz = Math.Max(r.z0, Math.Min(r.z1, pz)), d = Js.Hypot(px - nx, pz - nz); if (d > 1.42) continue;
                    if (front) { var q = Lots.ToLocal(o, px, pz); if (q.z < s[5] - 0.05) continue; double side = Math.Abs(q.x - mx) - hw; if (side > 0.55) continue; d += Math.Max(0, side) * 0.8; }
                    if (walls.Between(px, pz, nx + (c.x - nx) * 0.02, nz + (c.z - nz) * 0.02)) continue; res.Add(new KeyValuePair<Cell, double>(new Cell(x, z), d));
                }
            if (res.Count == 0) return front && Lots.IsBlocking(def) ? new List<Cell>() : Around(Lots.Cells(o));
            double m = res.Min(q => q.Value); return res.Where(q => q.Value <= Math.Max(1.02, m + 0.12)).Select(q => q.Key).ToList();
        }
        /// <summary>Exactly where the user of an object should stand.</summary>
        public Spot Stand(PlacedObject o, double x, double z, double gap = 0.36)
        {
            if (o.on != null && lot.objects[o.on] != null) o = lot.objects[o.on]; var def = Db.Obj[o.defId]; var s = Lots.SizeOf(o.defId); var q = Lots.ToLocal(o, x, z); double Cl(double v, double a, double b) => a > b ? (a + b) / 2 : Math.Max(a, Math.Min(b, v)); P2 p;
            if (def.use == "front") p = Lots.ToWorld(o, def.w <= 1.2 ? (s[0] + s[3]) / 2 : Cl(q.x, s[0] + 0.3, s[3] - 0.3), s[5] + gap);
            else { var e = new[] { q.x - s[3], s[0] - q.x, q.z - s[5], s[2] - q.z }; int k = Array.IndexOf(e, e.Max()); p = k < 2 ? Lots.ToWorld(o, k != 0 ? s[0] - gap : s[3] + gap, Cl(q.z, s[2] + 0.12, s[5] - 0.12)) : Lots.ToWorld(o, Cl(q.x, s[0] + 0.12, s[3] - 0.12), k == 2 ? s[5] + gap : s[2] - gap); }
            if (Js.Hypot(p.x - x, p.z - z) > 1.25 || !Lots.In(lot, Js.Floor(p.x), Js.Floor(p.z)) || !Clear(x, z, p.x, p.z, 0.12)) return null; return new Spot { x = p.x, z = p.z };
        }
        /// <summary>For something surrounded by furniture: nearest free cells in the same room.</summary>
        List<Cell> Around(List<Cell> cs)
        {
            var ring = cs; var seen = new HashSet<Cell>(cs);
            for (int i = 0; i < 3; i++)
            {
                var next = new List<Cell>(); foreach (var a in ring) for (int k = 0; k < 4; k++) { var c = new Cell(a.x + Lots.Dirs[k].x, a.z + Lots.Dirs[k].z); if (seen.Contains(c) || !Lots.In(lot, c) || walls.At(a.x, a.z, k) != 0) continue; seen.Add(c); next.Add(c); }
                var f = next.Where(Free).ToList(); if (f.Count > 0) return f; ring = next;
            }
            return new List<Cell>();
        }

        public static Cell GateOf(Lot l, Nav n) => n.NearestFree(Lots.GateX(l), l.size.d - 1);
        /// <summary>Every object that can be reached from the gate.</summary>
        public static HashSet<string> Usable(Lot l, string skip = null) { var n = new Nav(l, skip); var R = n.Reach(GateOf(l, n)); var s = new HashSet<string>(); foreach (var o in l.objects.Values) if (o.id != skip && n.Approach(o).Any(c => R[n.I(c)])) s.Add(o.id); return s; }
        /// <summary>Would it block the way to something if it were placed here? Returns the reason, or nothing.</summary>
        public static string BlocksWay(Lot l, PlacedObject o)
        {
            if (o.on != null || !Lots.IsBlocking(Db.Obj[o.defId])) return null; var before = Usable(l, o.id); var objs = l.objects.Clone(); objs[o.id] = o;
            var t = new Lot { id = l.id, name = l.name, size = l.size, value = l.value, tiles = l.tiles, walls = l.walls, objects = objs, wallH = l.wallH, levels = l.levels, roof = l.roof }; var after = Usable(t);
            foreach (var x in l.objects.Values) if (before.Contains(x.id) && !after.Contains(x.id)) return "Elállná az utat ehhez: " + Db.Obj[x.defId].name + "."; return after.Contains(o.id) || Db.Obj[o.defId].outdoor ? null : "Itt nem lehetne odaférni hozzá.";
        }
    }
}
