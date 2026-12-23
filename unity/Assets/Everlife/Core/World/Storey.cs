using System;
using System.Collections.Generic;
using System.Linq;

namespace Everlife.Core
{
    /// <summary>Adding and removing upper floors.</summary>
    public static class Storey
    {
        public struct NewWall { public string key, from; public char face; }
        public sealed class Plan { public List<Cell> tiles = new List<Cell>(); public List<NewWall> walls = new List<NewWall>(); public double cost; }
        /// <summary>A new floor above the rooms of the top one. Only the plan, changes nothing.</summary>
        public static Plan PlanFor(Lot l)
        {
            int n = Lots.Levels(l) - 1, S = Lots.Stride(l); var R = Lots.FindRooms(l); var p = new Plan(); bool Room(int x, int z) => x >= 0 && z >= 0 && x < l.size.w && z < l.size.d && R.ids[Lots.Idx(l, x, z + n * S)] > 0;
            for (int z = 0; z < l.size.d; z++) for (int x = 0; x < l.size.w; x++)
                {
                    if (!Room(x, z)) continue; p.tiles.Add(new Cell(x, z + (n + 1) * S));
                    void Edge(char o, int a, int b, int q, int r, char face) { if (!Room(q, r)) p.walls.Add(new NewWall { key = Lots.WallKey(o, a, b + (n + 1) * S), from = Lots.WallKey(o, a, b + n * S), face = face }); }
                    Edge('h', x, z, x, z - 1, 'A'); Edge('h', x, z + 1, x, z + 1, 'B'); Edge('v', x, z, x - 1, z, 'A'); Edge('v', x + 1, z, x + 1, z, 'B');
                }
            p.cost = p.tiles.Count * Lots.FloorCost + p.walls.Sum(w => l.walls[w.from]?.kind == "ablak" ? Lots.WindowCost : Lots.WallCost); return p;
        }
        public static bool Add(Lot l, bool empty, string floorPattern = "parketta", string floorColor = "#c99f70", string wallPattern = "sima", string wallColor = "#f3e6d2")
        {
            if (Lots.Levels(l) >= Lots.MaxLevels) return false; var p = empty ? null : PlanFor(l); Lots.SetLevels(l, Lots.Levels(l) + 1); if (p == null) return true;
            foreach (var c in p.tiles) l.tiles[Lots.Idx(l, c)] = new TileSurface { pattern = floorPattern, color = floorColor };
            foreach (var q in p.walls)
            {
                var w = l.walls[q.from]; bool A = q.face == 'A', win = w?.kind == "ablak"; string fp = w == null ? "sima" : A ? w.patternA : w.patternB, fc = w == null ? "#efe4d2" : A ? w.colorA : w.colorB;
                l.walls[q.key] = new Wall { kind = win ? "ablak" : "fal", variant = win ? w.variant : "alap", color = win ? w.color : null, color2 = win ? w.color2 : null, patternA = A ? fp : wallPattern, colorA = A ? fc : wallColor, patternB = A ? wallPattern : fp, colorB = A ? wallColor : fc };
            }
            return true;
        }
        /// <summary>Removes the top floor; returns the ids of objects that have to go with it.</summary>
        public static List<string> Drop(Lot l)
        {
            int n = Lots.Levels(l) - 1; var gone = new List<string>(); if (n < 1) return gone; int z0 = n * Lots.Stride(l); foreach (var k in l.walls.Keys) { Lots.ParseWall(k, out _, out _, out int z); if (z >= z0) l.walls.Remove(k); }
            foreach (var o in l.objects.Values) if (o.z >= z0 - 0.5 || (Db.Obj[o.defId].stairs && o.z >= z0 - Lots.Stride(l))) gone.Add(o.id); Lots.SetLevels(l, n); return gone;
        }
        /// <summary>A good place for stairs: fits and blocks nothing.</summary>
        public static PlacedObject StairSpot(Lot l, int n, string defId = "lepcso")
        {
            int S = Lots.Stride(l); var R = Lots.FindRooms(l); var g = new WallGrid(l); var found = new List<KeyValuePair<PlacedObject, int>>();
            for (int z = n * S; z < n * S + l.size.d; z++) for (int x = 0; x < l.size.w; x++) for (int rot = 0; rot < 4; rot++)
                    {
                        if (!(R.ids[Lots.Idx(l, x, z)] > 0) || !Lots.CanPlace(l, defId, x, z, rot).ok) continue; int s = 0, w = rot % 2 != 0 ? 3 : 1, d = rot % 2 != 0 ? 1 : 3;
                        for (int i = 0; i < w; i++) s += (g.H(x + i, z) != 0 ? 1 : 0) + (g.H(x + i, z + d) != 0 ? 1 : 0); for (int i = 0; i < d; i++) s += (g.V(x, z + i) != 0 ? 1 : 0) + (g.V(x + w, z + i) != 0 ? 1 : 0);
                        found.Add(new KeyValuePair<PlacedObject, int>(new PlacedObject { id = "uj", defId = defId, x = x, z = z, rot = rot, colors = new List<string>() }, s));
                    }
            Js.Sort(found, (a, b) => b.Value - a.Value); foreach (var f in found.Take(60)) if (Nav.BlocksWay(l, f.Key) == null) return f.Key; return null;
        }
    }
}
