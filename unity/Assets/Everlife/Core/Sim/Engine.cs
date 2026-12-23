using System;
using System.Collections.Generic;
using System.Linq;

namespace Everlife.Core
{
    /// <summary>Something the player should hear about. kind: info, jo, rossz, penz, csalad.</summary>
    public sealed class GameEvent { public string text, kind, simId; }

    /// <summary>
    /// The simulation: who does what, walking, needs, days. Knows nothing about 3D or the screen.
    /// The order of random calls is the same as in the browser game, so both can be compared step by step.
    /// </summary>
    public sealed partial class Engine
    {
        public const int MaxFamily = 10, MaxQueue = 6; public const double WalkSpeed = 1.5;
        static readonly HashSet<string> Silent = new HashSet<string> { "wc", "zuhanyzas", "furdes", "liturgia", "mise", "ima", "terdeles", "telefon", "fogmosas", "uszas", "alvas", "szundi", "gyertyagyujtas", "ikoncsok", "varakozik" };
        /// <summary>Done from a little further away.</summary>
        static readonly HashSet<string> Afar = new HashSet<string> { "nezegetes", "melegedes", "zenehallgatas", "pihenes" };
        static readonly HashSet<string> Close = new HashSet<string> { "olel", "csok", "puszi", "osszebuj", "tancol", "integet" };

        public readonly GameState st; public Nav nav; public Rooms rooms;
        public Action<GameEvent> OnEvent = e => { }; public Action<Sim> OnBaby = s => { }; public Action OnChange = () => { }, OnTravel = () => { }, OnMail = () => { }, OnLights = () => { }; public Action<Sim, Sim> OnChurch = (a, b) => { };
        public readonly List<Chat> chats = new List<Chat>(); readonly List<Chat> chatQ = new List<Chat>(); double chatT, lightT; int hourMark = -1, qid = 1;
        /// <summary>Jumping ahead to the morning right now.</summary>
        public bool skipping; bool leaveSoon;
        readonly HashSet<int> bath = new HashSet<int>(); readonly Dictionary<int, string> claim = new Dictionary<int, string>(); readonly Dictionary<string, int> waiting = new Dictionary<string, int>();

        public Engine(GameState state) { st = state; Rebuild(); }
        void Rebuild() { nav = new Nav(Lot); rooms = Lots.FindRooms(Lot); FindBaths(); }

        /// <summary>Where they are: at home, or during a church visit the church.</summary>
        public Lot Lot => (st.outing != null ? st.lots[st.outing.lotId] : null) ?? HomeLot;
        public Lot HomeLot => st.lots[House.lotId]; public Household House => st.households[st.householdId];
        public List<Sim> Members { get { var ids = House.memberIds; var l = new List<Sim>(ids.Count); foreach (var i in ids) l.Add(st.sims[i]); return l; } }
        public List<Sim> Visitors { get { var l = new List<Sim>(st.visitors.Count); foreach (var v in st.visitors) l.Add(st.sims[v.simId]); return l; } }
        /// <summary>Everyone who is here: family first, then guests.</summary>
        public List<Sim> Present { get { var l = new List<Sim>(House.memberIds.Count + st.visitors.Count); foreach (var i in House.memberIds) { var s = st.sims[i]; if (s.location == "home") l.Add(s); } foreach (var v in st.visitors) { var s = st.sims[v.simId]; if (s.location == "home") l.Add(s); } return l; } }
        public double Now => Clock.AbsMinute(st.time);
        public bool IsMember(Sim s) => House.memberIds.Contains(s.id);
        public void Note(string text, string kind = "info", string simId = null) => OnEvent(new GameEvent { text = text, kind = kind, simId = simId });
        static Cell CellOf(Sim s) => new Cell(Js.Floor(s.position.x), Js.Floor(s.position.z));
        static Cell From(Sim s) => s.seat != null ? s.seat.from : CellOf(s);
        static double Dist(Sim a, Sim b) => Js.Hypot(a.position.x - b.position.x, a.position.z - b.position.z);
        static bool Is(string v, params string[] l) => Array.IndexOf(l, v) >= 0;

        /// <summary>After building or furnishing: new paths, new rooms, and nobody gets stuck.</summary>
        public void RefreshLot()
        {
            Rebuild(); var all = Members; all.AddRange(Visitors); var objs = Lot.objects;
            foreach (var s in all)
            {
                s.path = new List<Cell>();
                if (s.seat != null && (!objs.Has(s.seat.objectId) || s.Now?.phase == "do"))
                {
                    if (objs.Has(s.seat.objectId)) { var p = SlotPos(s.seat.objectId, s.seat.slot, s.Now?.actionId == "szundi"); if (p != null) { s.position.x = p.Value.x; s.position.z = p.Value.z; s.position.rotY = p.Value.rot; } }
                    else s.seat = null;
                }
                s.queue = s.queue.Where(q => string.IsNullOrEmpty(q.targetObjectId) || objs.Has(q.targetObjectId)).ToList();
                if (s.Now != null) { if (s.seat == null && s.Now.phase == "do" && s.Now.targetSimId == null) s.Now.phase = "walk"; } else s.asleep = false;
                if (s.seat == null) Unstick(s);
            }
            // if the stairs are gone, nobody stays trapped upstairs
            if (Lots.Levels(Lot) > 1) { var R = nav.Reach(Gate()); foreach (var s in Present) { int z = Js.Floor(s.position.z); if (Lots.LevelOf(Lot, z) != 0 && s.seat == null && !At(R, Js.Floor(s.position.x), z)) { var c = Spot(Gate(), s); s.position = new Position { x = c.x + 0.5, z = c.z + 0.5 }; s.queue = new List<QueuedAction>(); } } }
        }
        bool At(bool[] r, int x, int z) { int i = Lots.Idx(Lot, x, z); return i >= 0 && i < r.Length && r[i]; }
        public void Unstick(Sim s)
        {
            if (s.position.z >= Lots.Rows(Lot) || Lots.LevelOf(Lot, s.position.z) * Lots.Stride(Lot) + Lot.size.d < s.position.z) { var g = Gate(); s.position.x = g.x + 0.5; s.position.z = g.z + 0.5; } s.position.h = null;
            var c = CellOf(s); if (!nav.Free(c)) { var f = nav.NearestFree(c); s.position.x = f.x + 0.5; s.position.z = f.z + 0.5; }
        }
        public Cell Gate() => nav.NearestFree(Lots.GateX(Lot), Lot.size.d - 1);

        // ---- room for others: nobody stands inside someone else ----
        /// <summary>Is someone else standing on this cell, or on the way to stop there?</summary>
        public bool Held(int x, int z, Sim s = null, List<Sim> here = null)
        {
            foreach (var o in here ?? Present) { if (o == s || o.seat != null || o.stage == "ujszulott") continue; int n = o.path.Count; if (n > 0 ? o.path[n - 1].x == x && o.path[n - 1].z == z : Js.Floor(o.position.x) == x && Js.Floor(o.position.z) == z) return true; } return false;
        }
        bool Held(Cell c, Sim s, List<Sim> here = null) => Held(c.x, c.z, s, here);
        /// <summary>Nearest free cell where nobody stands, preferably in the same room.</summary>
        public Cell Spot(int x, int z, Sim s = null)
        {
            int room = Lots.In(Lot, x, z) ? rooms.ids[Lots.Idx(Lot, x, z)] : 0; Cell? best = null; double bd = 1e9; var here = Present; var l = Lot;
            for (int i = -6; i <= 6; i++) for (int j = -6; j <= 6; j++) { int a = x + i, b = z + j; if (!nav.Free(a, b) || Held(a, b, s, here)) continue; double d = Js.Hypot(i, j) + (rooms.ids[Lots.Idx(l, a, b)] == room ? 0 : 5); if (d < bd) { bd = d; best = new Cell(a, b); } }
            return best ?? nav.NearestFree(x, z);
        }
        public Cell Spot(Cell c, Sim s = null) => Spot(c.x, c.z, s);

        // ---- bathroom: one person at a time ----
        void FindBaths()
        {
            bath.Clear(); claim.Clear(); var living = new HashSet<int>();
            foreach (var o in Lot.objects.Values) { var c = Lots.Center(o); int r = RoomAt(c.x, c.z); var k = Db.KindOf(o.defId); if (r <= 0) continue; if (k == "wc" || k == "zuhany" || k == "kad") bath.Add(r); else if (k.EndsWith("agy", StringComparison.Ordinal) || k == "tuzhely" || k == "huto" || k == "kanape") living.Add(r); }
            bath.ExceptWith(living); // in a one-room home the whole place is not locked
        }
        public bool IsBath(double x, double z) { int r = RoomAt(x, z); return r > 0 && bath.Contains(r); }
        /// <summary>Who is in this bathroom right now, or just entering.</summary>
        public Sim BathUser(int room, Sim s = null)
        {
            foreach (var o in Present) if (o != s && o.stage != "ujszulott" && RoomAt(o.position.x, o.position.z) == room) return o;
            if (!claim.TryGetValue(room, out var c) || c == s?.id) return null; var u = st.sims[c];
            if (u != null && u.location == "home" && u.path.Count > 0 && RoomAt(u.path[0].x, u.path[0].z) == room) return u; claim.Remove(room); return null;
        }
        public int RoomAt(double x, double z) { int a = Js.Floor(x), b = Js.Floor(z); return Lots.In(Lot, a, b) ? rooms.ids[Lots.Idx(Lot, a, b)] : 0; }

        // ================= main step =================
        /// <summary>Moves the game on by dt game minutes.</summary>
        public void Step(double dt)
        {
            int days = Clock.Advance(st.time, dt), hour = Js.Floor(st.time.minute / 60); if (hour != hourMark) { hourMark = hour; Hourly(hour); }
            if (days > 0) Midnight(); if (leaveSoon || (st.outing != null && Members.Any(m => m.location == "home" && Math.Min(m.needs.energia, Math.Min(m.needs.ehseg, m.needs.mosdo)) < 6))) { leaveSoon = false; if (st.outing != null) { Note("Ideje volt hazamenni."); GoHome(); } }
            StepChats(dt); if ((lightT += dt) > 0.4) { lightT = 0; AutoLights(); }
            foreach (var s in Members) StepSim(s, dt);
            foreach (var v in st.visitors.ToArray())
            {
                var s = st.sims[v.simId]; foreach (var n in Names.Needs) s.needs[n] = Math.Max(s.needs[n], 45); StepSim(s, dt);
                if (st.outing == null && Now > v.leaveAt && !s.queue.Any(q => q.actionId == "hazamegy")) { ClearQueue(s); s.queue.Add(Make("hazamegy", false)); }
            }
        }

        void StepSim(Sim s, double dt)
        {
            Rules.DecayNeeds(s, s.location == "home" ? dt : dt * 0.55); var N = s.needs;
            if (s.location == "work" || s.location == "school") { N.ehseg = Math.Max(N.ehseg, 42); N.mosdo = Math.Max(N.mosdo, 42); N.tarsasag = Math.Max(N.tarsasag, 42); N.szorakozas = Math.Max(N.szorakozas, 25); CheckReturn(s); return; }
            if (s.location == "away")
            {
                foreach (var n in Names.Needs) N[n] = Math.Max(N[n], 55);
                if (s.stage != "ujszulott" && IsMember(s)) { var d = DutyStart(s); int mark = st.time.day * 10 + (d == "munkaba" ? 1 : 2); if (d != null && s.stats["lastDuty"] != mark && !(d == "munkaba" && s.stats["skipWork"] == st.time.day)) { s.stats["lastDuty"] = mark; Depart(s, d); } } return;
            }
            if (s.stage == "ujszulott") { StepBaby(s, dt); return; }
            CheckDuty(s); var q = s.Now;
            if (q == null)
            {
                s.asleep = false; s.idle += dt; // gets out of bed or bath, but stays on a chair
                if (s.seat != null) { var o = Lot.objects[s.seat.objectId]; if (o == null || !Db.Obj[o.defId].seat) LeaveSeat(s); }
                if (MakeRoom(s)) return; if (ChatOf(s.id) != null) s.idle = Math.Min(s.idle, 0.5); if (N.energia <= 0.5 && IsMember(s)) Collapse(s); else if (s.idle > 1.5) { s.idle = 0; Autonomy(s); }
            }
            else if (q.phase == "walk") Walk(s, q, dt); else Perform(s, q, dt);
            Emergencies(s);
        }

        /// <summary>When idle, don't stand inside others and don't block a bathroom someone waits for.</summary>
        bool MakeRoom(Sim s)
        {
            if (s.stage == "ujszulott") return false; int br = RoomAt(s.position.x, s.position.z); bool wanted = bath.Contains(br) && waiting.Any(p => p.Value == br && p.Key != s.id); if (s.seat != null) { if (!wanted) return false; LeaveSeat(s); }
            int x = Js.Floor(s.position.x), z = Js.Floor(s.position.z);
            if (wanted)
            {
                Cell? best = null; double bd = 1e9; var l = Lot; var here = Present;
                for (int i = -8; i <= 8; i++) for (int j = -8; j <= 8; j++) { int a = x + i, b = z + j; double d = Js.Hypot(i, j); if (d < bd && d > 1.5 && nav.Free(a, b) && !Held(a, b, s, here) && !bath.Contains(rooms.ids[Lots.Idx(l, a, b)]) && nav.Path(new Cell(x, z), new List<Cell> { new Cell(a, b) }) != null) { bd = d; best = new Cell(a, b); } }
                if (best != null) { s.queue.Add(Make("odamegy", true, new QueuedAction { cell = best })); return true; }
            }
            foreach (var o in Present) if (o != s && o.seat == null && o.path.Count == 0 && o.stage != "ujszulott" && (o.queue.Count > 0 || string.CompareOrdinal(o.id, s.id) < 0) && Js.Floor(o.position.x) == x && Js.Floor(o.position.z) == z) { s.queue.Add(Make("odamegy", true, new QueuedAction { cell = Spot(x, z, s) })); return true; }
            return false;
        }
        void Collapse(Sim s) { LeaveSeat(s); var q = Make("foldon_alvas", true); q.phase = "do"; s.queue.Insert(0, q); Note(s.firstName + " a kimerültségtől a földön aludt el.", "rossz", s.id); }
        void Emergencies(Sim s)
        {
            if (!IsMember(s)) return; var N = s.needs;
            if (N.mosdo <= 0.05 && s.Now?.actionId != "wc") { N.mosdo = 70; N.higienia = Math.Min(N.higienia, 8); Rules.AddMoodlet(s, Now, "baleset", -14, 4, "Nem ért ki időben a mosdóba"); Note(s.firstName + " nem ért ki időben a mosdóba…", "rossz", s.id); }
            var q = s.Now; if (N.energia > 0.05 || s.asleep || q == null || q.actionId == "foldon_alvas") return; var a = Db.Action[q.actionId];
            if (!(a?.gains != null && a.gains["energia"] != 0 && a.@base == "lie")) { ClearQueue(s); Collapse(s); }
        }

        // ---- newborns ----
        void StepBaby(Sim s, double dt)
        {
            var N = s.needs; if (s.asleep) { N.energia = Js.Clamp(N.energia + 14 * dt / 60, 0, 100); if (N.energia > 96 || (N.ehseg < 15 && N.energia > 40)) s.asleep = false; } else if (N.energia < 45) s.asleep = true;
            // if nobody older is at home, the babysitter takes care
            bool alone = !Members.Any(m => m.location == "home" && Rules.CanCare(m)); foreach (var n in Names.Needs) N[n] = Math.Max(N[n], alone ? 40 : 3);
            if (s.seat == null || !Lot.objects.Has(s.seat.objectId)) PlaceBaby(s);
        }
        public void PlaceBaby(Sim s)
        {
            var used = new HashSet<string>(Members.Where(m => m != s && m.seat != null).Select(m => m.seat.objectId)); var crib = Lot.objects.Values.FirstOrDefault(o => o.defId == "kisagy" && !used.Contains(o.id));
            if (crib != null) { var c = Lots.Center(crib); s.seat = new Seat { objectId = crib.id, slot = 0, from = new Cell(Js.Floor(crib.x), Js.Floor(crib.z)) }; s.position = new Position { x = c.x, z = c.z, rotY = crib.rot * Math.PI / 2 }; } else { s.seat = null; Unstick(s); }
        }

        // ---- work and school ----
        string DutyStart(Sim s)
        {
            double minute = st.time.minute; int wd = Clock.Weekday(st.time.day);
            if (s.career != null) { var c = Db.Career[s.career.careerId]; if (c.days.Contains(wd) && minute >= c.start * 60 - 15 && minute < c.start * 60 + 90) return "munkaba"; }
            var h = s.school != null ? Db.T.SCHOOL[s.stage] : null; if (h != null && !Clock.IsWeekend(st.time.day) && minute >= h.start * 60 - 20 && minute < h.start * 60 + 90) return "iskolaba"; return null;
        }
        void CheckDuty(Sim s)
        {
            if (!IsMember(s)) return; var d = DutyStart(s); if (d == null) return; int mark = st.time.day * 10 + (d == "munkaba" ? 1 : 2);
            if (s.stats["lastDuty"] == mark || (d == "munkaba" && s.stats["skipWork"] == st.time.day)) return; s.stats["lastDuty"] = mark; ClearQueue(s); s.queue.Add(Make(d, false));
        }
        void CheckReturn(Sim s)
        {
            int day = st.time.day; double end = s.location == "work" && s.career != null ? Db.Career[s.career.careerId].end : Db.T.SCHOOL[s.stage]?.end ?? 14; if ((day - s.stats.Get("leftDay", day)) * 1440 + st.time.minute < end * 60) return;
            bool wasWork = s.location == "work"; var g = Spot(Gate()); s.location = "home"; s.position = new Position { x = g.x + 0.5, z = g.z + 0.5, rotY = Math.PI }; s.path = new List<Cell>(); s.queue = new List<QueuedAction>(); s.seat = null; s.asleep = false; if (st.outing != null) s.location = "away";
            if (wasWork && s.career != null)
            {
                var c = s.career; var def = Db.Career[c.careerId]; double hours = Js.Clamp(end - Math.Max(def.start, s.stats.Get("leftAt", def.start * 60) / 60), 0, end - def.start), got = Rules.Earn(st, Rules.WagePerHour(c.careerId, c.level) * hours);
                bool up = Rules.WorkDay(s, s.stats.Get("leftMood", 50)); Rules.AddXp(s, def.skill, 25); s.stats["kereset"] += got; Note(s.firstName + " hazaért a munkából: +" + Js.Fmt(got) + " krajcár.", "penz", s.id);
                if (up) { double b = Rules.Earn(st, Rules.WagePerHour(c.careerId, c.level) * 6); Rules.AddMoodlet(s, Now, "elolepes", 20, 24, "Előléptették"); Note("Előléptetés! " + s.firstName + " új beosztása: " + def.titles[c.level - 1] + ". Jutalom: " + Js.Fmt(b) + " krajcár.", "jo", s.id); }
            }
            else if (s.school != null)
            {
                var sc = s.school; sc.performance = Js.Clamp(sc.performance + (s.stats.Get("leftMood", 50) - 45) * 0.25 + (sc.homework ? 7 : -8), 0, 100); sc.homework = s.stage == "ovodas";
                int gr = (int)Js.Clamp(Js.Round(1 + sc.performance / 22), 1, 5), old = sc.grade; sc.grade = gr; s.stats["jegy"] = gr; Rules.AddXp(s, "logika", 30); s.needs.tarsasag = Math.Max(s.needs.tarsasag, 70);
                if (s.stage != "ovodas" && gr > old) { double b = Rules.Earn(st, 25 * gr); Rules.AddMoodlet(s, Now, "jojegy", 10, 12, "Jobb jegyet kapott"); Note(s.firstName + " javított: " + gr + "-es átlag! Ösztöndíj: " + Js.Fmt(b) + " krajcár.", "jo", s.id); }
                else Note(s.firstName + " hazaért: " + Db.T.SCHOOL[s.stage].name + (s.stage == "ovodas" ? "" : ", átlag: " + gr) + ".", "info", s.id);
            }
            Aspirations(s);
        }

        // ================= queue =================
        /// <summary>A new entry for someone's list of things to do; "t" carries the target and details.</summary>
        public QueuedAction Make(string actionId, bool auto, QueuedAction t = null) { t = t ?? new QueuedAction(); t.id = "q" + qid++ + "_" + st.nextId++; t.actionId = actionId; t.auto = auto; return t; }
        /// <summary>The player's order: interrupts what they do on their own.</summary>
        public bool Command(Sim s, string actionId, QueuedAction t = null)
        {
            if (s.location != "home" || s.stage == "ujszulott") return false; var so = Db.Social[actionId]; var other = t?.targetSimId != null ? st.sims[t.targetSimId] : null;
            // two people sitting side by side can cuddle where they are
            if (so?.anim == "osszebuj" && other != null && s.seat != null && other.seat?.objectId == s.seat.objectId && !other.asleep && !s.asleep)
            {
                var a = Make(actionId, false, new QueuedAction { targetSimId = other.id, phase = "do" }); a.bad = Refuses(s, other, so); s.queue = new List<QueuedAction> { a }; other.queue = new List<QueuedAction> { Make("varakozik", true, new QueuedAction { targetSimId = s.id, phase = "do" }) }; return true;
            }
            if (so != null && other != null && so.Verbal && Hears(s, other, 5.5) && CanTalk(s)) { if (!CanTalk(other)) { Note(other.firstName + " most nem tud beszélgetni.", "info", other.id); return false; } Say(s, other, so, false); return true; }
            while (s.Now != null && s.Now.auto) Cancel(s, s.Now.id); s.queue = s.queue.Where(q => !q.auto).ToList();
            if (s.queue.Count >= MaxQueue) { Note("A teendők listája megtelt (legfeljebb 6)."); return false; } s.queue.Add(Make(actionId, false, t)); return true;
        }
        public void Cancel(Sim s, string qId) { int i = s.queue.FindIndex(q => q.id == qId); if (i < 0) return; if (i == 0) { s.path = new List<Cell>(); s.asleep = false; } s.queue.RemoveAt(i); }
        public void ClearQueue(Sim s) { s.queue = new List<QueuedAction>(); s.path = new List<Cell>(); s.asleep = false; }
        public void LeaveSeat(Sim s) { if (s.seat == null) return; var f = s.seat.from; s.seat = null; var c = nav.Free(f) && !Held(f, s) ? f : Spot(f, s); s.position.x = c.x + 0.5; s.position.z = c.z + 0.5; }
        public struct SlotAt { public double x, y, z, rot; }
        /// <summary>Exactly where someone sits or lies on an object.</summary>
        public SlotAt? SlotPos(string objId, int slot, bool lie = false)
        {
            var o = Lot.objects[objId]; if (o == null) return null; var def = Db.Obj[o.defId]; var sl = lie && def.lie != null ? def.lie : def.slots != null && slot >= 0 && slot < def.slots.Count ? def.slots[slot] : null; if (sl == null) return null;
            var p = Lots.ToWorld(o, sl.x, sl.z); return new SlotAt { x = p.x, z = p.z, y = sl.y, rot = (o.rot + sl.rot) * Math.PI / 2 };
        }
        /// <summary>How many others use this object or are going to.</summary>
        int Taken(string objId, Sim except, List<Sim> here = null) { int n = 0; foreach (var s in here ?? Present) if (s != except && (s.seat?.objectId == objId || s.Now?.targetObjectId == objId)) n++; return n; }
        /// <summary>A free seat on the object, or -1.</summary>
        public int FreeSlot(PlacedObject o, Sim s, bool whole = false, List<Sim> here = null)
        {
            var d = Db.Obj[o.defId]; int n = d.slots?.Count ?? 1; ulong used = 0; bool any = false; foreach (var x in here ?? Present) if (x != s && x.seat?.objectId == o.id) { any = true; if (x.Now?.actionId == "szundi" && d.lie != null && !whole) return -1; if (x.seat.slot >= 0 && x.seat.slot < 64) used |= 1UL << x.seat.slot; }
            if (whole) return any ? -1 : 0; for (int i = 0; i < n; i++) if ((used >> i & 1) == 0) return i; return -1;
        }
        /// <summary>If there is no room at an object, the id of another one of the same kind nearby.</summary>
        public string Spare(PlacedObject o, Sim s)
        {
            int n = Db.Obj[o.defId].slots?.Count ?? 0; if (n == 0 || (FreeSlot(o, s) >= 0 && Taken(o.id, s) < n)) return o.id; var c = Lots.Center(o); string best = o.id; double bd = double.MaxValue;
            foreach (var x in Lot.objects.Values) if (Db.KindOf(x.defId) == Db.KindOf(o.defId) && FreeSlot(x, s) >= 0) { var q = Lots.Center(x); double d = Js.Hypot(q.x - c.x, q.z - c.z); if (d < bd) { bd = d; best = x.id; } } return best;
        }
        PlacedObject FindSeat(Sim s, double nx, double nz, double maxD, bool atTable = false)
        {
            PlacedObject best = null; double bd = 1e9; var l = Lot; bool tables = atTable && l.objects.Values.Any(o => Db.Obj[o.defId].table); int room = RoomAt(nx, nz); var here = Present;
            foreach (var o in l.objects.Values)
            {
                var def = Db.Obj[o.defId]; if (!def.seat || FreeSlot(o, s, false, here) < 0 || Taken(o.id, s, here) >= (def.slots?.Count ?? 1)) continue;
                var c = Lots.Center(o); double d = Js.Hypot(c.x - nx, c.z - nz) + Math.Abs(Lots.LevelOf(l, c.z) - Lots.LevelOf(l, nz)) * 6; if (RoomAt(c.x, c.z) != room && !atTable) continue;
                if (atTable) d += tables && (Lots.FacingTable(l, c.x, c.z, o.rot * Math.PI / 2, 0.85) ?? 0) != 0 ? 0 : 6; if (d < bd && d <= maxD) { bd = d; best = o; }
            }
            return best;
        }

        // ================= walking =================
        List<Cell> Goals(Sim s, QueuedAction q)
        {
            if (q.actionId == "odamegy" && q.cell != null && Held(q.cell.Value, s)) q.cell = Spot(q.cell.Value, s); if (q.cell != null) return new List<Cell> { q.cell.Value };
            if (Leaves(q)) return new List<Cell> { Gate() };
            if (q.targetSimId != null)
            {
                var t = st.sims[q.targetSimId]; var on = t.seat != null ? Lot.objects[t.seat.objectId] : null; if (on != null) return nav.Approach(on); var c = CellOf(t); var g = new List<Cell>();
                if (nav.CanStep(c.x, c.z, 1, 0)) g.Add(new Cell(c.x + 1, c.z)); if (nav.CanStep(c.x, c.z, -1, 0)) g.Add(new Cell(c.x - 1, c.z)); if (nav.CanStep(c.x, c.z, 0, 1)) g.Add(new Cell(c.x, c.z + 1)); if (nav.CanStep(c.x, c.z, 0, -1)) g.Add(new Cell(c.x, c.z - 1));
                if (g.Count == 0) g.Add(nav.NearestFree(c)); return g;
            }
            return q.targetObjectId != null ? nav.Approach(Lot.objects[q.targetObjectId]) : new List<Cell> { CellOf(s) };
        }
        static bool Leaves(QueuedAction q) => q.actionId == "munkaba" || q.actionId == "iskolaba" || q.actionId == "hazamegy";
        /// <summary>Waiting for a busy bathroom or place.</summary>
        void Wait(Sim s, QueuedAction q, double dt, string why, int room = 0)
        {
            if (room != 0) waiting[s.id] = room; if (q.wait == 0 && !q.auto) Note(why, "info", s.id); q.wait += dt; if (q.wait > (q.auto ? 25 : 120)) { waiting.Remove(s.id); Cancel(s, q.id); s.stats["blockedUntil"] = Now + 4; }
        }
        void Walk(Sim s, QueuedAction q, double dt)
        {
            s.asleep = false; waiting.Remove(s.id); if (q.targetObjectId != null && !Lot.objects.Has(q.targetObjectId)) { Cancel(s, q.id); return; }
            if (q.targetSimId != null)
            {
                var t = st.sims[q.targetSimId]; if (t == null || t.location != "home") { Cancel(s, q.id); return; } var so = Db.Social[q.actionId];
                if (so != null && so.Verbal && Hears(s, t, 2.7)) { s.queue.Remove(q); s.path = new List<Cell>(); if (CanTalk(t)) Say(s, t, so, q.auto); else if (!q.auto) Note(t.firstName + " most nem tud beszélgetni.", "info", t.id); return; }
            }
            if (q.fineSet && s.seat == null) { CloseIn(s, q, dt); return; }
            if (s.seat != null && q.targetObjectId == s.seat.objectId) { s.path = new List<Cell>(); Arrive(s, q); return; } // already sits there
            if (s.path.Count == 0)
            {
                var from = From(s); var all = Goals(s, q); bool leaving = Leaves(q); var here = Present; var goals = leaving ? all : all.Where(g => !Held(g, s, here)).ToList();
                if (goals.Count == 0 && all.Count > 0)
                {   // someone stands there: an idler steps aside, otherwise we wait
                    var by = here.Find(o => o != s && o.seat == null && all.Contains(CellOf(o))); if (by != null && by.queue.Count == 0) by.queue.Add(Make("odamegy", true, new QueuedAction { cell = Spot(CellOf(by), by) }));
                    if (Js.Hypot(all[0].x + 0.5 - s.position.x, all[0].z + 0.5 - s.position.z) < 2.6) { Wait(s, q, dt, (by?.firstName ?? "Valaki") + " épp ott áll, " + s.firstName + " megvárja."); return; }
                    goals.Add(Spot(all[0], s)); s.path = nav.Path(from, goals) ?? new List<Cell>(); LeaveSeat(s); if (s.path.Count == 0) { Wait(s, q, dt, s.firstName + " várakozik."); return; } if (++q.tries > 8) Cancel(s, q.id); return;
                }
                if (goals.Contains(from))
                {
                    LeaveSeat(s); double tx = from.x + 0.5, tz = from.z + 0.5, d = Js.Hypot(tx - s.position.x, tz - s.position.z);
                    if (d > 0.08) { double k = Math.Min(1, WalkSpeed * dt / d); s.position.x += (tx - s.position.x) * k; s.position.z += (tz - s.position.z) * k; if (k < 1) return; }
                    CloseIn(s, q, dt); return;
                }
                var p = nav.Path(nav.Free(from) ? from : nav.NearestFree(from), goals);
                if (p == null) { if (leaving) { LeaveSeat(s); Arrive(s, q); return; } if (!q.auto) Note(s.firstName + " nem fér oda.", "rossz", s.id); Cancel(s, q.id); s.stats["blockedUntil"] = Now + 20; return; }
                LeaveSeat(s); s.path = p;
            }
            double left = WalkSpeed * dt * (s.stage == "idos" ? 0.75 : s.stage == "ovodas" ? 0.8 : 1); var lot = Lot;
            while (left > 0 && s.path.Count > 0)
            {
                var c = s.path[0]; int room = RoomAt(c.x, c.z); var P = s.position;
                if (bath.Contains(room) && RoomAt(P.x, P.z) != room) { var u = BathUser(room, s); if (u != null) { Wait(s, q, dt, "Foglalt a mosdó: " + s.firstName + " megvárja, amíg " + u.firstName + " végez.", room); return; } claim[room] = s.id; }
                int L = Lots.Levels(lot) > 1 ? Lots.LevelOf(lot, c.z) - Lots.LevelOf(lot, P.z) : 0; if (L < 0) { P.z -= Lots.Stride(lot); P.h = Lots.LevelH; } else if (L > 0) P.h = P.h ?? 0;
                double dx = c.x + 0.5 - P.x, dz = c.z + 0.5 - (L > 0 ? Lots.Stride(lot) : 0) - P.z, d = Js.Hypot(dx, dz) * (P.h == null ? 1 : 1.6); if (d > 1e-4) P.rotY = Math.Atan2(dx, dz);
                if (d <= left) { P.x = c.x + 0.5; P.z = c.z + 0.5; s.path.RemoveAt(0); left -= d; if (L > 0 || Lots.ClimbAt(lot, P.x, P.z) == null) P.h = null; }
                else { P.x += dx / d * left; P.z += dz / d * left; left = 0; if (P.h != null) { var h = Lots.ClimbAt(lot, P.x, P.z); if (h == null && L <= 0) P.h = null; else P.h = h ?? P.h; } }
            }
            if (s.path.Count == 0) { var g = Goals(s, q); if (g.Count > 0 && !g.Contains(CellOf(s)) && q.targetSimId == null) return; CloseIn(s, q, 0); }
        }
        /// <summary>The last step: stands right in front of the object, not in the middle of the cell.</summary>
        void CloseIn(Sim s, QueuedAction q, double dt)
        {
            if (!q.fineSet)
            {
                var o = q.targetObjectId != null ? Lot.objects[q.targetObjectId] : null; var a = Db.Action[q.actionId]; var d = o != null ? Db.Obj[o.defId] : null; q.fineSet = true;
                q.fine = o != null && a != null && string.IsNullOrEmpty(a.@base) && !a.seatNear && q.cell == null && d.slots == null && d.layer == "normal" && !Afar.Contains(a.id) && Db.KindOf(o.defId) != "tv" ? nav.Stand(o, s.position.x, s.position.z) : null;
            }
            var f = q.fine; if (f != null) { double dx = f.x - s.position.x, dz = f.z - s.position.z, d = Js.Hypot(dx, dz); if (d > 0.02) { double k = Math.Min(1, WalkSpeed * 0.8 * dt / d); if (d > 0.2) s.position.rotY = Math.Atan2(dx, dz); s.position.x += dx * k; s.position.z += dz * k; if (k < 1) return; } }
            Arrive(s, q);
        }
        static void Face(Sim s, double x, double z) { if (Js.Hypot(x - s.position.x, z - s.position.z) > 0.05) s.position.rotY = Math.Atan2(x - s.position.x, z - s.position.z); }

        /// <summary>Is a family member standing where this object would go?</summary>
        public bool Occupied(PlacedObject o) { var cs = Lots.Cells(o); return Present.Any(s => s.seat == null && cs.Contains(CellOf(s))); }
        public bool AnyAsleep => Members.Any(m => m.location == "home" && m.stage != "ujszulott" && m.asleep);
        public bool AllAsleep { get { var h = Members.Where(m => m.location == "home" && m.stage != "ujszulott").ToList(); return h.Count > 0 && h.All(m => m.asleep) && Members.All(m => m.location == "home"); } }
        public string Describe(Sim s)
        {
            if (s.location == "work") return s.career != null ? "Dolgozik (" + Clock.Text(Db.Career[s.career.careerId].end * 60 % 1440) + "-ig)" : "Dolgozik"; if (s.location == "school") return (s.stage == "ovodas" ? "Óvodában" : "Iskolában") + " van";
            if (s.location == "away") return IsMember(s) ? "Otthon maradt" : "Nincs itt"; if (s.stage == "ujszulott") return s.asleep ? "Békésen alszik" : Math.Min(s.needs.ehseg, Math.Min(s.needs.mosdo, s.needs.tarsasag)) < 35 ? "Sír, szüksége van valakire" : "Nézelődik";
            var q = s.Now; if (q == null) { var p = Partner(s.id); return p != null ? "Beszélget (" + p.firstName + ")" : "Ráér"; } if (waiting.ContainsKey(s.id)) return "A mosdóra vár";
            var a = Db.Action[q.actionId]; var b = a == null ? Db.Social[q.actionId] : null; string label = a?.label ?? b?.label ?? "", verb = a?.verb ?? b?.verb ?? "", t = q.targetSimId != null ? " (" + st.sims[q.targetSimId].firstName + ")" : ""; var x = Db.Recipes[q.recipe];
            if (x != null && q.phase == "do" && Is(q.actionId, "fozes", "grillezes", "eves", "melegit")) return verb + ": " + x.name.ToLowerInvariant();
            return q.phase == "walk" && !Is(q.actionId, "odamegy", "munkaba", "iskolaba", "hazamegy") ? "Odamegy: " + label.ToLowerInvariant() + t : verb + (q.actionId == "varakozik" ? "" : t);
        }
    }
}
