using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Everlife.Core;
using Everlife.Geometry;

namespace Everlife.Game
{
    /// <summary>What the player is doing: living, building, furnishing, family, settings.</summary>
    public static class Modes { public const string Live = "elet", Build = "epites", Buy = "vasarlas", Family = "csalad", Setup = "beallitas"; }
    /// <summary>Build tools; null = none in hand.</summary>
    public static class Tools { public const string Wall = "fal", Room = "szoba", Door = "ajto", Window = "ablak", Demolish = "bontas", Floor = "padlo", Paint = "falfestes", Pipette = "pipetta", Roof = "teto", Storey = "szint"; }
    /// <summary>How walls are shown: all up, those in front of a room cut low, all low.</summary>
    public static class WallModes { public const string Up = "fel", Cut = "kivagott", Down = "le"; }

    /// <summary>
    /// Everything between the simulation and the screen: modes, time, camera wishes, taps, building, furnishing (src/game.ts).
    /// The drawing side implements IWorld, passes on pointer and key events, calls Tick once per frame, and draws what the fields say.
    /// </summary>
    public sealed partial class GameSession
    {
        /// <summary>Game minutes per second: paused, normal, fast, very fast.</summary>
        public static readonly double[] Rate = { 0, 1, 4, 12 };

        public readonly CameraRig Camera = new CameraRig(); public readonly Daylight Light = new Daylight(); public readonly IWorld World; public readonly SaveSlots Saves; public readonly Studio Studio;
        public Engine Engine { get; private set; } public string Slot = ""; public string Mode { get; private set; } = Modes.Live;
        /// <summary>Id of the selected person.</summary>
        public string Selected { get; private set; }
        public bool Following, Paused;
        /// <summary>Skipping the night: time runs fast until everybody is awake.</summary>
        public bool Boost;
        /// <summary>The character editor is open: the pointer turns the figure instead of the game's camera.</summary>
        public bool InStudio;
        /// <summary>A phone held upright: the game stands still until it is turned.</summary>
        public bool Upright;
        /// <summary>The window is hidden or minimised.</summary>
        public bool InBackground;
        public GameState State => Engine.st; public Lot Lot => Engine.Lot;
        public bool Frozen => Paused || Upright || Mode == Modes.Build || Mode == Modes.Buy || InStudio;
        double hudT, saveT;

        // ---- events for the interface ----
        /// <summary>Numbers on the screen may have changed (at least four times a second).</summary>
        public Action OnHud = () => { };
        public Action OnFrame = () => { }, OnChange = () => { }, OnGhost = () => { }, OnMail = () => { }, OnLevel = () => { };
        public Action<Sim, bool> OnTapSim = (s, heart) => { };
        /// <summary>Tapped furniture and where on the screen.</summary>
        public Action<PlacedObject, double, double> OnTapObject = (o, x, y) => { };
        /// <summary>Tapped ground: place on the plan (-1, -1 while building: nothing hit) and on the screen.</summary>
        public Action<double, double, double, double> OnTapGround = (x, z, px, py) => { };
        public Action<string> OnMsg = s => { }, OnKey = k => { };
        public Action<GameEvent> OnEvent = e => { };
        /// <summary>A sound by name, see Sounds. Not called while sound is switched off.</summary>
        public Action<string> OnSound = k => { };
        /// <summary>Text size changed (1 = normal).</summary>
        public Action<double> OnTextScale = v => { };
        public bool SoundOn = true; public void Beep(string kind) { if (SoundOn) OnSound(kind); }

        public GameSession(IWorld world = null, ISaveStore store = null, IFigure figure = null) { World = world ?? new BoxWorld(); Saves = new SaveSlots(store ?? new MemoryStore()); Studio = new Studio(figure); Camera.Resize(Camera.Width, Camera.Height); }

        public void Load(GameState st, string slot)
        {
            Unload(); Eye = arriving = false; Camera.SetEye(null); Slot = slot; Engine = new Engine(st); ApplySettings(false); Camera.Frame(Lot.size.w, Lot.size.d); Level = 0; Outside = false; ShowCeiling = false; OpenWorld();
            Engine.OnTravel = Travel; Engine.OnEvent = e => OnEvent(e); Engine.OnLights = Sync; Engine.OnMail = () => OnMail(); Engine.OnChange = () => { Sync(); OnChange(); };
            Select(Engine.Members.FirstOrDefault(m => m.stage != "ujszulott")?.id); undo.Clear(); redo.Clear(); Mode = Modes.Live; InStudio = false; saveT = 0; SetTime(); if (InChurch) SetEye();
        }
        void OpenWorld() { rooms = Lots.FindRooms(Lot); World.Open(this); World.ApplyQuality(Quality.Of(State.settings.quality)); World.ShowLevel(); FindLamps(); }
        void SetTime() => Light.Set(State.time.minute / 60, Camera.BoundsW, Camera.BoundsD, Camera.Eye != null);
        /// <summary>Another place (church or home): a new lot comes into the picture.</summary>
        void Travel()
        {
            CancelGhost(); if (Eye) { Eye = false; Camera.SetEye(null); } Level = 0; Outside = false; World.Close(); OpenWorld(); undo.Clear(); redo.Clear(); Camera.Frame(Lot.size.w, Lot.size.d); Boost = false; arriving = false;
            if (InChurch) { SetLevel(0, true, false); Camera.Facade(); arriving = true; } else OnLevel();
            var s = Selected != null ? State.sims[Selected] : null; if (s == null || s.location != "home") Select(Engine.Present.FirstOrDefault(m => Engine.IsMember(m))?.id ?? Selected); Save();
        }
        public void Unload() { CancelGhost(); if (Engine != null) World.Close(); Engine = null; ClearMarks(); }
        public void ApplySettings() => ApplySettings(true);
        void ApplySettings(bool draw) { var s = State.settings; SoundOn = s.sound; OnTextScale(s.textScale); Camera.Resize(Camera.Width, Camera.Height); if (draw) { World.ApplyQuality(Quality.Of(s.quality)); World.RefreshGrass(); } }
        /// <summary>Saves the game; false if there is nothing to save or it did not work.</summary>
        public bool Save() { if (Engine == null || string.IsNullOrEmpty(Slot)) return false; saveT = 0; return Saves.Save(Slot, State); }
        public void Select(string id) { Selected = id; OnHud(); }
        public void SetMode(string m) { Mode = m; if (m == Modes.Buy && Outside) SetLevel(Level, false); Picked = null; SetTool(null); CancelGhost(); drag = null; ShowCeiling = m == Modes.Buy; if (Engine != null) { World.ShowLevel(); Sync(); } Save(); }
        /// <summary>A panel over the picture closes: life goes on, tools and camera stay as they are.</summary>
        internal void BackToLive() => Mode = Modes.Live;
        /// <summary>The app goes to the background or closes.</summary>
        public void Leave() => Save();

        // ================= what is shown =================
        public string WallMode { get; private set; } = WallModes.Cut;
        public void SetWalls(string m) { WallMode = m; if (Engine != null) World.ShowLevel(); }
        /// <summary>The storey shown and built on.</summary>
        public int Level { get; private set; }
        /// <summary>Seen from outside: the whole house with its roof.</summary>
        public bool Outside { get; private set; }
        /// <summary>In the church: from eye height, with the vault above.</summary>
        public bool Eye { get; private set; }
        bool arriving;
        /// <summary>Lamps on the ceiling stay visible while furnishing.</summary>
        public bool ShowCeiling { get; private set; }
        /// <summary>Furniture not to be drawn, because it is being moved right now.</summary>
        public readonly HashSet<string> Hidden = new HashSet<string>();
        public int LevelCount => Engine != null ? Lots.Levels(Lot) : 1;
        public bool InChurch => Engine != null && Lot.wallH > 0;
        double WallTop => Lot.wallH > 0 ? Lot.wallH : Lots.WallH;
        int Z0 => Level * Lots.Stride(Lot);
        Rooms rooms;

        public void SetLevel(int n, bool outside = false, bool move = true)
        {
            bool eye = Eye; if (eye) { Eye = false; Camera.SetEye(null); Level = -1; } n = Math.Max(0, Math.Min(LevelCount - 1, n)); if (n == Level && outside == Outside) return; bool was = Outside; Level = n; Outside = outside;
            if (Ghost != null && Ghost.moving == null) CancelGhost(); ClearMarks(); drag = null; if (Engine != null) { World.ShowLevel(); Sync(); }
            if (outside && InChurch) { if (move) Camera.Facade(); } else if (outside) { if (move && !was) Camera.Wide((LevelCount - 1) * Lots.LevelH); } else if (move) { if (was || eye) Camera.Frame(Lot.size.w, Lot.size.d); Camera.ToLevel(n * Lots.LevelH); } OnLevel();
        }
        /// <summary>Steps inside the church, to eye height.</summary>
        public void SetEye()
        {
            if (!InChurch || Eye) return; Eye = true; Outside = false; Level = 0; bool orth = Lot.id == "templom_ort";
            Camera.SetEye(new EyeBox { x0 = 8.7, x1 = 23.3, z0 = orth ? 13 : 8.8, z1 = 35.2, posts = new[] { new double[] { 11, 14 }, new double[] { 21, 14 }, new double[] { 11, 24 }, new double[] { 21, 24 } } }, 16, 31.5, 0, -0.1); World.ShowLevel(); Sync(); OnLevel();
        }
        /// <summary>The camera goes to someone, on their own storey.</summary>
        public void LookAt(Sim s) { if (s.location != "home") return; Lots.Lift(Lot, s.position.z, out double y, out double z, out int n); if (!Outside) SetLevel(n, false, false); Camera.Focus(s.position.x, 0.9 + y, z); }

        /// <summary>Walls between the camera and a room are shown low.</summary>
        public bool IsCut(string key)
        {
            Lots.ParseWall(key, out char o, out int x, out int z); if (WallMode == WallModes.Up || Outside || Eye || Lots.LevelOf(Lot, z) < Level) return false; if (WallMode == WallModes.Down) return true;
            double sx = Math.Sin(Camera.Yaw), cz = Math.Cos(Camera.Yaw); var l = Lot; bool Room(int a, int b) => Lots.In(l, a, b) && rooms.ids[Lots.Idx(l, a, b)] > 0;
            if (o == 'h') { if (Math.Abs(cz) < 0.22) return false; return cz > 0 ? Room(x, z - 1) : Room(x, z); }
            if (Math.Abs(sx) < 0.22) return false; return sx > 0 ? Room(x - 1, z) : Room(x, z);
        }
        /// <summary>How high this wall is in the picture right now.</summary>
        public double ShownHeight(string key) => IsCut(key) ? (WallMode == WallModes.Down ? 0.14 : 0.34) : WallTop;
        /// <summary>Changes when other walls have to be cut because the camera turned (one of nine directions).</summary>
        public int ViewSide { get { double s = Math.Sin(Camera.Yaw), c = Math.Cos(Camera.Yaw); return (s > 0.22 ? 2 : s < -0.22 ? 0 : 1) * 3 + (c > 0.22 ? 2 : c < -0.22 ? 0 : 1); } }

        /// <summary>Lamps that are switched on in the shown part of the house.</summary>
        public readonly List<LampSpot> Lamps = new List<LampSpot>();
        void Sync() { if (Engine == null) return; World.SyncObjects(); FindLamps(); }
        void FindLamps()
        {
            Lamps.Clear(); var l = Lot; int S = Lots.Stride(l);
            foreach (var o in l.objects.Values) { var d = Db.Obj[o.defId]; if (d.light == null || o.state.off) continue; var c = Lots.Center(o); int n = Lots.LevelOf(l, c.z); if (Outside || n == Level || (d.outdoor && n == 0)) Lamps.Add(new LampSpot { pos = new V3(c.x, d.light.y + o.y + n * Lots.LevelH, c.z - n * S), color = d.light.color, power = d.light.power }); }
        }

        // ================= every frame =================
        /// <summary>elapsed: real seconds since the last call.</summary>
        public void Tick(double elapsed)
        {
            double real = Math.Min(1.5, elapsed), dt = Math.Min(0.1, real); if (InStudio) { Studio.Update(dt); return; }
            if (Engine != null)
            {
                var e = Engine; double minute = e.st.time.minute; if (Boost && (!e.AnyAsleep || (minute > 360 && minute < 720))) { Boost = false; OnHud(); } e.skipping = Boost;
                // game time follows real time, even when the device draws only a few pictures per second
                double speed = Frozen ? 0 : Boost ? 6 : e.st.time.speed, rate = Frozen ? 0 : Boost ? 110 : Rate[e.st.time.speed], left = Math.Min(150, real * rate); while (left > 0) { double s = Math.Min(0.25, left); e.Step(s); left -= s; }
                if (arriving) { var s = Selected != null ? e.st.sims[Selected] : null; if (!Outside || s == null) arriving = false; else if (s.position.z < 35.4) { arriving = false; SetEye(); } }
                WatchSpeed(dt); CameraKeys(dt);
                if (Following && Selected != null && Mode == Modes.Live && World.PersonAt(Selected, out var p)) { int n = Lots.LevelOf(Lot, State.sims[Selected].position.z); if (!Outside && n != Level) SetLevel(n); Camera.Follow(p.x, p.z); }
                SetTime(); World.Update(dt, speed); if ((hudT += dt) > 0.25) { hudT = 0; OnHud(); } if ((saveT += dt) > 60) Save();
            }
            Camera.Update(dt); Light.SetLamps(Lamps, Camera.Target); OnFrame();
        }
        int fpsN; double fpsT;
        /// <summary>If the device cannot keep up, it switches to a simpler picture by itself.</summary>
        void WatchSpeed(double dt)
        {
            if (InBackground) return; fpsN++; if ((fpsT += dt) < 6) return; double fps = fpsN / fpsT; fpsN = 0; fpsT = 0; var s = State.settings;
            if (fps < 21 && s.quality != "alacsony") { s.quality = s.quality == "magas" ? "kozepes" : "alacsony"; ApplySettings(); OnMsg("Egyszerűbb képre váltottam, hogy ne akadozzon. A Beállításokban visszaállíthatod."); }
        }

        // ================= storeys and roof =================
        public void AddLevel(bool empty)
        {
            if (LevelCount >= Lots.MaxLevels) { OnMsg("Ennél magasabb ház már nem lehet."); return; } var p = empty ? null : Storey.PlanFor(Lot); if (p != null && p.tiles.Count == 0) { OnMsg("Előbb építs legalább egy szobát a legfelső szinten, arra kerül az emelet."); return; }
            CancelGhost(); Begin(); if (!Pay(p?.cost ?? 0)) { undo.RemoveAt(undo.Count - 1); return; } Storey.Add(Lot, empty, Brush.floor.pattern, Brush.floor.color); bool stairs = false; int n = LevelCount - 2;
            if (!empty) { var f = Storey.StairSpot(Lot, n); if (f != null && Pay(Db.Obj["lepcso"].price)) { f.id = Js.Uid("o"); f.defId = "lepcso"; f.colors = Db.Obj["lepcso"].colors.ToList(); f.state = new ObjState(); Lot.objects[f.id] = f; stairs = true; } }
            Beep(Sounds.Drop); Changed(true); SetLevel(n + 1); OnMsg(empty ? "Kész az üres szint. Rajzolj szobát, és tegyél be lépcsőt a Vásárlás Lépcső részéből." : stairs ? "Kész az emelet, lépcsőt is tettem hozzá. Bármelyik részét átalakíthatod." : "Kész az emelet. Lépcsőnek nem találtam elég helyet: a Vásárlás Lépcső részéből tegyél be egyet az alatta lévő szinten.");
        }
        public void DropLevel()
        {
            if (LevelCount < 2) return; CancelGhost(); Begin(); double v0 = Lots.LotValue(Lot); foreach (var id in Storey.Drop(Lot)) Lot.objects.Remove(id); if (!State.settings.freeBuild) State.money += Rules.SellPrice(v0 - Lots.LotValue(Lot));
            Beep(Sounds.Drop); if (Level >= LevelCount) SetLevel(LevelCount - 1, Outside); Changed(true); OnLevel();
        }
        /// <summary>The roof of a lot; until something else is chosen it is a gable roof.</summary>
        public static Roof RoofOf(Lot l) { var r = l.roof; return new Roof { kind = r?.kind ?? "nyereg", pattern = r?.pattern ?? "cserep", color = r?.color ?? "#a5583f", pitch = r != null ? r.pitch : 0.6, turn = r != null && r.turn }; }
        public void SetRoof(Action<Roof> change) { Begin(); var r = RoofOf(Lot); change(r); Lot.roof = r; World.MakeRoof(); Save(); }

        // ================= undo =================
        sealed class Snap { public List<TileSurface> tiles; public Map<Wall> walls; public Map<PlacedObject> objects; public double money; public int levels; public Roof roof; }
        readonly List<Snap> undo = new List<Snap>(), redo = new List<Snap>(); public bool CanUndo => undo.Count > 0; public bool CanRedo => redo.Count > 0; public int UndoCount => undo.Count; public int RedoCount => redo.Count;
        static Wall Copy(Wall w) => new Wall { kind = w.kind, variant = w.variant, colorA = w.colorA, colorB = w.colorB, patternA = w.patternA, patternB = w.patternB, color = w.color, color2 = w.color2 };
        static ObjState Copy(ObjState s) => new ObjState { off = s.off, stage = s.stage, water = s.water, growth = s.growth, art = s.art, auto = s.auto, portions = s.portions, quality = s.quality, born = s.born, bad = s.bad, food = s.food };
        static PlacedObject Copy(PlacedObject o) => new PlacedObject { id = o.id, defId = o.defId, x = o.x, z = o.z, rot = o.rot, colors = o.colors.ToList(), state = Copy(o.state), on = o.on, y = o.y };
        static TileSurface Copy(TileSurface t) => t == null ? null : new TileSurface { pattern = t.pattern, color = t.color };
        Snap TakeSnap()
        {
            var l = Lot; var s = new Snap { tiles = l.tiles.Select(Copy).ToList(), walls = new Map<Wall>(), objects = new Map<PlacedObject>(), money = State.money, levels = l.levels, roof = l.roof == null ? null : RoofOf(l) };
            foreach (var w in l.walls) s.walls[w.Key] = Copy(w.Value); foreach (var o in l.objects) s.objects[o.Key] = Copy(o.Value); return s;
        }
        /// <summary>Remembers how things are, before something is changed. The last 60 steps are kept.</summary>
        public void Begin() { undo.Add(TakeSnap()); if (undo.Count > 60) undo.RemoveAt(0); redo.Clear(); }
        void Restore(List<Snap> from) { var s = from[from.Count - 1]; from.RemoveAt(from.Count - 1); var l = Lot; l.tiles = s.tiles; l.walls = s.walls; l.objects = s.objects; l.levels = s.levels; l.roof = s.roof; State.money = s.money; if (Level >= LevelCount) SetLevel(LevelCount - 1, Outside); Changed(true); OnLevel(); }
        bool Building => Mode == Modes.Build || Mode == Modes.Buy;
        public void Undo() { if (undo.Count == 0 || !Building) return; CancelGhost(); redo.Add(TakeSnap()); Restore(undo); Beep(Sounds.Tap); }
        public void Redo() { if (redo.Count == 0 || !Building) return; undo.Add(TakeSnap()); Restore(redo); Beep(Sounds.Tap); }
        /// <summary>After any change of the house. full: walls or floors too, not only furniture.</summary>
        public void Changed(bool full) { Engine.RefreshLot(); if (full) { rooms = Lots.FindRooms(Lot); World.Rebuild(); FindLamps(); } else Sync(); OnChange(); OnHud(); }
        internal static string Num(double v) => v.ToString("R", CultureInfo.InvariantCulture);
        bool Pay(double cost) { if (State.settings.freeBuild || cost <= 0) return true; if (State.money < cost) { OnMsg("Nincs elég krajcár (" + Num(cost) + " kell)."); Beep(Sounds.Bad); return false; } State.money -= cost; return true; }
        /// <summary>80% comes back when something is pulled down.</summary>
        void Earn(double price) { if (!State.settings.freeBuild) State.money += Rules.SellPrice(price); }
    }
}
