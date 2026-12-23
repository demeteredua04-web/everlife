using System;
using System.Collections.Generic;
using Everlife.Core;
using Everlife.Geometry;

namespace Everlife.Building
{
    /// <summary>One piece of furniture on the lot. The model itself comes from the exported furniture files.</summary>
    public sealed class ObjectView
    {
        public PlacedObject o;
        /// <summary>Model to draw: usually o.defId, but "oszlop_t" and "piller_t" (pillars cut low) when church walls are cut.</summary>
        public string model;
        /// <summary>Everything the model's look depends on; when it changes, take a new model and set Fresh to false.</summary>
        public string look; public bool Fresh = true;
        /// <summary>Place within the storey (add LotMesh.LevelOffset), and turn about the vertical axis.</summary>
        public int level; public V3 pos; public double rotY; public bool visible;
    }
    public struct LampSpot { public V3 pos; public string color; public double power; }
    /// <summary>What has to be sent to the graphics side again.</summary>
    [Flags] public enum LotParts { None = 0, Ground = 1, Grass = 2, Floors = 4, Walls = 8, Roofs = 16, Objects = 32, Visibility = 64, All = 127 }

    /// <summary>
    /// The picture of a lot without any engine: keeps the finished meshes, rebuilds only what a change needs, and says
    /// what is visible. The glue reads Changed (TakeChanged), sends those parts, and calls Update every frame.
    ///   opening a lot: everything · walls or floors edited: Rebuild · furniture moved, bought, switched: SyncObjects, then RefreshGrass
    ///   camera turned past an eighth: walls only (Update does it) · roof options: MakeRoof · storey or outside view: SetView
    /// Church buildings (outer shell, vaults) are separate models; ChurchOuter/ChurchInner say when they show.
    /// </summary>
    public sealed class LotView
    {
        public readonly Lot lot; public readonly bool church; public Rooms rooms;
        public GroundMesh ground; public GrassMesh grass; public List<LevelMesh> floors, walls, roofs = new List<LevelMesh>(); public List<DoorSwing> doors = new List<DoorSwing>();
        public readonly Map<ObjectView> objects = new Map<ObjectView>(); public readonly List<LampSpot> lamps = new List<LampSpot>(); public readonly HashSet<string> hidden = new HashSet<string>();
        /// <summary>The storey looked at; higher ones are not shown. From outside the whole house shows, with its roof.</summary>
        public int view { get; private set; } public bool outside { get; private set; } public bool eye { get; private set; } public WallMode mode { get; private set; } = WallMode.Kivagott; public bool showCeiling { get; private set; } public double density { get; private set; }
        /// <summary>Seconds, for the grass shader (see GrassMesh).</summary>
        public double Wind;
        /// <summary>Camera turn; Update sets it, but set it yourself before SetView or SetWallMode if the camera jumped.</summary>
        public double Yaw { get => yaw; set => yaw = value; } double yaw; int lastQuad = -1; LotParts changed = LotParts.All; readonly HashSet<string> nudged = new HashSet<string>(); readonly List<string> gone = new List<string>();

        public LotView(Lot lot, double yaw = 0.5, double density = 1, WallMode mode = WallMode.Kivagott) { this.lot = lot; this.yaw = yaw; this.density = density; this.mode = mode; church = lot.wallH != 0; ground = LotMesh.Ground(lot); Rebuild(); }

        public LotParts TakeChanged() { var c = changed; changed = LotParts.None; return c; }
        public WallView Walling => new WallView(mode, yaw, view, outside, eye);

        // ---- what is visible ----
        public bool FloorVisible(int level) => outside || level <= view;
        public bool WallVisible(int level) => (outside || level <= view) && !(church && outside);
        public bool RoofVisible(int level) => outside || level < view;
        public bool GrassVisible { get; private set; } = true;
        public bool ChurchOuter => church && outside; public bool ChurchInner => church && eye;
        /// <summary>Can this object be clicked? Only on the storey looked at; from outside on all.</summary>
        public bool Pickable(ObjectView e) => e.visible && (outside || e.level == view);
        /// <summary>Box to click on, in the object's own space.</summary>
        public static void PickBox(string defId, out V3 center, out V3 size)
        {
            var s = Db.T.SIZE[defId]; double big = Db.Obj[defId].small ? 0.03 : 0.02; size = new V3(s[3] - s[0] + big, Math.Max(0.06, s[4] - s[1]), s[5] - s[2] + big); center = new V3((s[0] + s[3]) / 2, Math.Max(0.03, (s[1] + s[4]) / 2), (s[2] + s[5]) / 2);
        }
        public double ShownHeight(string wallKey) => LotMesh.ShownHeight(lot, rooms, Walling, wallKey);

        // ---- rebuilding ----
        public void Rebuild() { rooms = Lots.FindRooms(lot); MakeFloors(); MakeWalls(); SyncObjects(); MakeRoof(); RefreshGrass(); }
        public void MakeFloors() { floors = LotMesh.Floors(lot, rooms); changed |= LotParts.Floors; }
        /// <summary>One storey after painting its floor. Rooms must not have changed.</summary>
        public void MakeFloor(int level) { floors[level] = LotMesh.Floor(lot, rooms, level); changed |= LotParts.Floors; }
        public void MakeWalls() { lastQuad = LotMesh.Quadrant(yaw); walls = LotMesh.Walls(lot, rooms, Walling); doors = LotMesh.Doors(lot, rooms, Walling); changed |= LotParts.Walls | LotParts.Visibility; }
        public void MakeRoof() { roofs = LotMesh.Roofs(lot, rooms); changed |= LotParts.Roofs | LotParts.Visibility; }
        public void RefreshGrass() { grass = LotMesh.Grass(lot, rooms, density); GrassVisible = true; changed |= LotParts.Grass; }
        /// <summary>0.25 low, 1 medium, 2 high quality.</summary>
        public void SetDensity(double d) { if (d == density) return; density = d; RefreshGrass(); }
        public void SetView(int level, bool outside, bool eye = false) { view = level; this.outside = outside; this.eye = eye; if (grass != null) GrassVisible = !(church && eye); MakeWalls(); SyncObjects(); }
        public void SetWallMode(WallMode m) { mode = m; MakeWalls(); if (church) SyncObjects(); else Ceilings(); }
        /// <summary>Ceiling lamps also show while buying furniture.</summary>
        public void SetShowCeiling(bool v) { showCeiling = v; SyncObjects(); }

        /// <summary>Every frame. Returns true when the walls were rebuilt because the camera turned.</summary>
        public bool Update(double dt, double cameraYaw, IList<P2> people)
        {
            Wind += dt; yaw = cameraYaw; bool turned = mode == WallMode.Kivagott && !outside && LotMesh.Quadrant(yaw) != lastQuad; if (turned) { MakeWalls(); Ceilings(); }
            DoorSwing.Update(doors, dt, people); return turned;
        }

        // ---- furniture ----
        bool Inside(P2 c) { int x = Js.Floor(c.x), z = Js.Floor(c.z); return Lots.In(lot, x, z) && rooms.ids[Lots.Idx(lot, x, z)] > 0; }
        public void SyncObjects()
        {
            int S = Lots.Stride(lot); lamps.Clear();
            foreach (var o in lot.objects.Values)
            {
                var def = Db.Obj[o.defId]; var c = Lots.Center(o); int n = Lots.LevelOf(lot, c.z); bool low = church && !eye && !outside && mode != WallMode.Fel && (o.defId == "oszlop" || o.defId == "piller"); string model = low ? o.defId + "_t" : o.defId;
                string look = model + "|" + (o.colors == null ? "" : string.Join(",", o.colors)) + "|" + o.state.stage + "|" + Js.Floor(o.state.growth / 25) + "|" + o.state.art; var e = objects[o.id];
                if (e == null || e.look != look) objects[o.id] = e = new ObjectView { model = model, look = look }; e.o = o; e.level = n; e.pos = new V3(c.x, o.y, c.z); e.rotY = o.rot * Math.PI / 2;
                e.visible = !hidden.Contains(o.id) && !(church && eye && !Inside(c)) && !(church && outside && Inside(c));
                if (def.light != null && !o.state.off && (outside || n == view || (def.outdoor && n == 0))) lamps.Add(new LampSpot { pos = new V3(c.x, def.light.y + o.y + n * Lots.LevelH, c.z - n * S), color = def.light.color, power = def.light.power });
            }
            foreach (var id in objects.Keys) if (!lot.objects.Has(id)) objects.Remove(id); Ceilings(); changed |= LotParts.Objects;
        }
        // The browser version also treats these three standing things as if they hung on the wall behind them; kept as it was.
        static bool AsIfOnWall(string id) => id == "fesulkodo" || id == "allotukor" || id == "akvarium";
        /// <summary>Things on a wall only show while their wall stands; ceiling lamps step aside when walls are cut.</summary>
        void Ceilings()
        {
            changed |= LotParts.Visibility; if (church && outside) return; var v = Walling;
            foreach (var e in objects.Values)
            {
                string layer = Db.Obj[e.o.defId].layer; if (layer == "ceiling") e.visible = (mode == WallMode.Fel || showCeiling || outside || eye || e.level < view) && !hidden.Contains(e.o.id);
                else if (layer == "wall" || AsIfOnWall(e.o.defId)) { var q = Lots.WallSpan(e.o); int i = Js.Floor((q.u0 + q.u1) / 2); e.visible = !LotMesh.IsCut(lot, rooms, v, q.h ? 'h' : 'v', q.h ? i : q.line, q.h ? q.line : i) && !hidden.Contains(e.o.id); }
            }
        }
        /// <summary>Chairs pushed to the table move with whoever sits on them: object id and shift. Call every frame; returns true if something moved.</summary>
        public bool Nudge(Dictionary<string, P2> shift)
        {
            bool any = false; gone.Clear(); foreach (var id in nudged) if (!shift.ContainsKey(id)) gone.Add(id); for (int i = 0; i < gone.Count; i++) { any |= Shift(gone[i], 0, 0); nudged.Remove(gone[i]); }
            foreach (var p in shift) if (Shift(p.Key, p.Value.x, p.Value.z)) { nudged.Add(p.Key); any = true; } return any;
        }
        bool Shift(string id, double x, double z) { var e = objects[id]; var o = lot.objects[id]; if (e == null || o == null) return false; var c = Lots.Center(o); double a = c.x + x, b = c.z + z; bool m = a != e.pos.x || b != e.pos.z; e.pos.x = a; e.pos.z = b; return m; }
    }
}
