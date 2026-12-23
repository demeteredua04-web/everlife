using System;
using System.Collections.Generic;
using System.Linq;
using Everlife.Core;
using Everlife.Geometry;

namespace Everlife.Game
{
    /// <summary>Furniture in the hand, not placed yet.</summary>
    public sealed class Ghost
    {
        public string defId; public double x, z; public int rot; public List<string> colors;
        /// <summary>Id of the piece being moved; null = a new one.</summary>
        public string moving;
        /// <summary>Stands on this object, at height y; for things on the wall y is how much higher they hang.</summary>
        public string on; public double y; public bool ok; public string why;
        internal PlacedObject AsObject(string id = null) => new PlacedObject { id = id, defId = defId, x = x, z = z, rot = rot, colors = colors, on = on, y = y };
    }
    /// <summary>One model of the ghost: the piece itself first, then what stands on it. Place and turn are relative to the ghost.</summary>
    public struct GhostPart { public string defId; public List<string> colors; public ObjState state; public V3 pos; public double rotY; }
    /// <summary>Everything needed to draw the ghost.</summary>
    public sealed class GhostView
    {
        public readonly List<GhostPart> parts = new List<GhostPart>();
        /// <summary>Changes when the models have to be made again (another piece or colour).</summary>
        public int version;
        /// <summary>Where the ghost stands, and its turn around y.</summary>
        public V3 pos; public double rotY;
        /// <summary>See-through plate under it (behind it on a wall), green or red, half transparent.</summary>
        public V3 plate; public double plateW, plateH; public bool plateUpright; public string color;
        /// <summary>Little arrow on the floor that shows the front.</summary>
        public bool arrow; public V3 arrowPos;
    }

    public sealed partial class GameSession
    {
        public Ghost Ghost { get; private set; } public readonly GhostView GhostView = new GhostView();
        static double Step(double v) => Js.Round(v * 20) / 20;
        /// <summary>What stands on an object.</summary>
        IEnumerable<PlacedObject> Kids(string id) => Lot.objects.Values.Where(o => o.on == id).ToList();

        /// <summary>Takes a new piece in the hand, or an existing one (from) to move it.</summary>
        public void StartGhost(string defId, List<string> colors = null, PlacedObject from = null)
        {
            var def = Db.Obj[defId]; colors = colors ?? def.colors.ToList(); if (Outside) SetLevel(from != null ? Lots.LevelOf(Lot, from.z) : Level, false);
            if (def.stairs && from == null && Level >= LevelCount - 1) { if (LevelCount < 2) { OnMsg("Lépcsőhöz előbb emelet kell: Építés, Szintek, Emelet hozzáadása."); return; } SetLevel(LevelCount - 2); }
            CancelGhost(); double tx = Camera.Target.x, tz = Camera.Target.z + Z0; int cx = Js.Floor(tx), cz = Js.Floor(tz); var f = from != null ? null : def.small ? NearTop(defId, tx, tz) ?? Lots.FreeSpot(Lot, defId, cx, cz) : Lots.FreeSpot(Lot, defId, cx, cz);
            var p = from ?? f; Ghost = new Ghost { defId = defId, colors = colors, x = p?.x ?? cx, z = p?.z ?? cz, rot = p?.rot ?? 0, on = p?.on, y = p?.y ?? 0, moving = from?.id };
            if (from != null) { Hidden.Clear(); Hidden.Add(from.id); foreach (var k in Kids(from.id)) Hidden.Add(k.id); } GhostModel(); Sync(); UpdateGhost(); OnGhost();
        }
        /// <summary>Free place for a small thing on the nearest table or shelf.</summary>
        PlacedObject NearTop(string defId, double x, double z)
        {
            var l = Lot.objects.Values.Where(o => Db.T.TOPS[o.defId] != null && Lots.LevelOf(Lot, o.z) == Level).Select(o => { var c = Lots.Center(o); return new KeyValuePair<PlacedObject, double>(o, Js.Hypot(c.x - x, c.z - z)); }).ToList();
            return Lots.TopSpot(Lot, defId, Js.Sort(l, (a, b) => a.Value - b.Value).Take(12).Select(q => q.Key).ToList());
        }
        void GhostModel()
        {
            var G = Ghost; var V = GhostView; V.version++; V.parts.Clear(); var h = G.moving != null ? Lot.objects[G.moving] : null; V.parts.Add(new GhostPart { defId = G.defId, colors = G.colors, state = h?.state ?? new ObjState() });
            if (h != null) foreach (var k in Kids(h.id)) { var c = Lots.Center(k); var q = Lots.ToLocal(h, c.x, c.z); V.parts.Add(new GhostPart { defId = k.defId, colors = k.colors, state = k.state, pos = new V3(q.x, k.y - h.y, q.z), rotY = (k.rot - h.rot) * Math.PI / 2 }); }
            var s = Lots.SizeOf(G.defId); bool wall = Db.Obj[G.defId].layer == "wall"; double mx = (s[0] + s[3]) / 2, mz = (s[2] + s[5]) / 2; V.plateUpright = wall; V.plateW = s[3] - s[0] + 0.04; V.plateH = (wall ? s[4] - s[1] : s[5] - s[2]) + 0.04; V.plate = wall ? new V3(mx, (s[1] + s[4]) / 2, s[2] - 0.01) : new V3(mx, 0.02, mz);
            V.arrow = !wall && !Db.Obj[G.defId].small; V.arrowPos = new V3(mx, 0.06, s[5] + 0.18);
        }
        /// <summary>Is this point on the ghost, or at most pad metres beside it?</summary>
        bool OnGhostAt(Ray r, double pad)
        {
            var q = Lots.RectOf(Ghost.AsObject()); for (int i = 0; i < 3; i++) { double y = i == 0 ? q.y0 + 0.05 : i == 1 ? (q.y0 + q.y1) / 2 : q.y1; if (Gnd(r, y, out double x, out double z) && x > q.x0 - pad && x < q.x1 + pad && z > q.z0 - pad && z < q.z1 + pad) return true; } return false;
        }
        /// <summary>Moves the ghost to where the pointer is: onto a wall, a table top or the floor.</summary>
        public void GhostTo(Ray r)
        {
            var G = Ghost; var d = Db.Obj[G.defId]; double x = G.x, z = G.z, y = 0; int rot = G.rot; string on = null;
            if (d.layer == "wall")
            {
                if (!WallAt(r, false, out var h)) return; Lots.ParseWall(h.k, out char po, out int px, out int pz); bool hz = po == 'h', B = h.s == 'B'; rot = hz ? (B ? 0 : 2) : B ? 1 : 3; Lots.Dims(d, rot, out int w, out int dd); double c = Step((hz ? px : pz) + h.u); var s = Lots.SizeOf(G.defId);
                if (hz) { x = c - w / 2.0; z = B ? pz : pz - dd; } else { z = c - dd / 2.0; x = B ? px : px - w; }
                if (s[4] - s[1] < 1.3 && s[1] > 0.25 && h.y > 0.9) { double dy = h.y - (s[1] + s[4]) / 2; if (Math.Abs(dy) > 0.12) y = Step(Math.Max(0.05 - s[1], Math.Min(WallTop - 0.03 - s[4], dy))); }
            }
            else
            {
                Lots.Dims(d, rot, out int w, out int dd);
                if (d.small)
                {
                    double by = -1; foreach (var o in Lot.objects.Values)
                    {
                        if (Db.T.TOPS[o.defId] == null || o.id == G.moving || Lots.LevelOf(Lot, o.z) != Level) continue;
                        foreach (var t in Lots.TopsOf(o)) { if (t.y <= by || !Gnd(r, t.y, out double gx, out double gz) || gx < t.x0 || gx > t.x1 || gz < t.z0 || gz > t.z1) continue; by = t.y; var q = Lots.RectOf(new PlacedObject { defId = G.defId, rot = rot }); on = o.id; y = t.y; x = Fit(gx - w / 2.0, t.x0, t.x1, q.x0, q.x1); z = Fit(gz - dd / 2.0, t.z0, t.z1, q.z0, q.z1); }
                    }
                }
                if (on == null) { if (!Gnd(r, 0, out double gx, out double gz)) return; Tidy(Step(gx - w / 2.0), Step(gz - dd / 2.0), rot, out x, out z); }
            }
            if (x == G.x && z == G.z && rot == G.rot && y == G.y && on == G.on) return; G.x = x; G.z = z; G.rot = rot; G.on = on; G.y = y; UpdateGhost(); OnGhost();
        }
        static double Fit(double v, double a, double b, double lo, double hi) => b - a < hi - lo ? (a + b - lo - hi) / 2 : Math.Max(a - lo, Math.Min(b - hi, v));
        /// <summary>Keeps it on the lot and smooths it to the wall or neighbour.</summary>
        void Tidy(double x, double z, int rot, out double ox, out double oz)
        {
            var G = Ghost; var l = Lot; var a = new PlacedObject { defId = G.defId, x = x, z = z, rot = rot }; if (Db.Obj[G.defId].layer != "ceiling") { var p = Lots.Settle(l, a, G.moving); a.x = p.x; a.z = p.z; }
            var r = Lots.RectOf(a); ox = a.x + Math.Max(0, -r.x0) - Math.Max(0, r.x1 - l.size.w); oz = a.z + Math.Max(0, Z0 - r.z0) - Math.Max(0, r.z1 - Z0 - l.size.d);
        }
        void UpdateGhost()
        {
            var G = Ghost; var r = Lots.CanPlace(Lot, G.defId, G.x, G.z, G.rot, G.moving, G.on, G.y); if (r.ok) { string why = Nav.BlocksWay(Lot, new PlacedObject { id = G.moving ?? "uj", defId = G.defId, x = G.x, z = G.z, rot = G.rot, on = G.on, colors = new List<string>() }); if (!string.IsNullOrEmpty(why)) r = Why.No(why); } G.ok = r.ok; G.why = r.why;
            var c = Lots.Center(G.AsObject()); GhostView.pos = new V3(c.x, 0.015 + G.y + Level * Lots.LevelH, c.z - Z0); GhostView.rotY = G.rot * Math.PI / 2; GhostView.color = G.ok ? Good : Wrong;
        }
        public void RotateGhost(int d = 1)
        {
            var G = Ghost; if (G == null) return; if (Db.Obj[G.defId].layer == "wall") { OnMsg("Ez falra való: húzd arra a falra, ahová tennéd, feljebb vagy lejjebb is."); return; }
            var c = Lots.Center(G.AsObject()); G.rot = (G.rot + d + 4) % 4; Lots.Dims(Db.Obj[G.defId], G.rot, out int w, out int dd); double x = c.x - w / 2.0, z = c.z - dd / 2.0; if (G.on == null) Tidy(x, z, G.rot, out x, out z); G.x = x; G.z = z; UpdateGhost(); OnGhost(); Beep(Sounds.Tap);
        }
        public void RecolorGhost(int i, string c) { if (Ghost == null) return; Ghost.colors[i] = c; GhostModel(); UpdateGhost(); }
        /// <summary>Puts the ghost down. After buying, another one of the same kind is in the hand at once.</summary>
        public bool PlaceGhost()
        {
            var G = Ghost; if (G == null) return false; if (!G.ok) { OnMsg(G.why ?? "Ide nem fér."); Beep(Sounds.Bad); return false; } Begin();
            if (G.moving != null)
            {
                var o = Lot.objects[G.moving]; var was = Copy(o); var ks = Kids(o.id); o.x = G.x; o.z = G.z; o.rot = G.rot; o.on = G.on; o.y = G.y; o.colors = G.colors.ToList();
                foreach (var k in ks) { var c = Lots.Center(k); var q = Lots.ToLocal(was, c.x, c.z); var p = Lots.ToWorld(o, q.x, q.z); k.rot = (k.rot + o.rot - was.rot + 4) % 4; Lots.Dims(Db.Obj[k.defId], k.rot, out int w, out int d); k.x = p.x - w / 2.0; k.z = p.z - d / 2.0; k.y = k.y + o.y - was.y; }
                EndGhost(); Beep(Sounds.Drop); Changed(false); World.RefreshGrass(); return true;
            }
            if (!Pay(Db.Obj[G.defId].price)) { NoStep(); return false; } string id = Js.Uid("o"); var n = G.AsObject(id); n.colors = G.colors.ToList(); Lot.objects[id] = n; Beep(Sounds.Drop); EndGhost(); Changed(false); World.RefreshGrass();
            StartGhost(G.defId, G.colors.ToList()); if (Ghost != null) { Ghost.rot = G.rot; Ghost.x = G.x; Ghost.z = G.z; Ghost.on = G.on; Ghost.y = G.y; UpdateGhost(); OnGhost(); } return true;
        }
        void EndGhost() { if (Ghost == null) return; Ghost = null; GhostView.parts.Clear(); Hidden.Clear(); OnGhost(); }
        public void CancelGhost() { if (Ghost != null) { EndGhost(); Sync(); } }
        /// <summary>Takes a piece away together with what stands on it; returns what it was worth.</summary>
        double Take(PlacedObject o) { double v = Rules.SellPrice(Db.Obj[o.defId].price); foreach (var k in Kids(o.id)) v += Take(k); Lot.objects.Remove(o.id); if (!State.settings.freeBuild) State.money += Rules.SellPrice(Db.Obj[o.defId].price); return v; }
        public void Sell(PlacedObject o) { Begin(); double v = Take(o); Beep(Sounds.Money); Changed(false); World.RefreshGrass(); OnMsg("Eladva: +" + Num(v) + " krajcár."); }
        public void Recolor(PlacedObject o, int i, string c) { o.colors[i] = c; Sync(); }
    }
}
