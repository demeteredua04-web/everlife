using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Everlife.Core;
using Everlife.Geometry;

namespace Everlife.People
{
    // From what the engine says people are doing to what is seen of them (src/render/simview.ts).
    //   Actor   one person: posture, smoothed place, clothes to wear, what is shown above the head
    //   Actors  everyone on the lot; also moves people together or apart. Call Update once per frame, then draw every Actor.
    // Nothing allocates per frame while nothing changes (a new sentence, a new person or a new body does).

    /// <summary>Where the camera is: position, turn around the vertical, field of view in degrees.</summary>
    public struct Eyes { public V3 pos; public double yaw, fov; }

    public sealed class Actor
    {
        public readonly Sim Sim; public readonly string Id;
        /// <summary>The skeleton. Call Rig.Fit when the body for the present looks is ready, and set Girth from Rig.Measure.</summary>
        public readonly Rig Rig = new Rig(); public Girth Girth = new Girth { front = 0.14, back = 0.12, sh = 1.4, my = 1.55, mz = 0.1 };

        // ---- looks ----
        /// <summary>Clothes to wear now; whether glasses are off (bath, sleep); expecting a baby. LookVersion changes when the body or clothes must be rebuilt.</summary>
        public string Outfit; public bool NoGlasses, Pregnant; public string Stage; public int LookVersion; Appearance looks;
        /// <summary>To be called when something inside the appearance was edited.</summary>
        public void Touch() => looks = null;

        // ---- place and posture ----
        public readonly AnimState Anim = new AnimState();
        /// <summary>Where the figure stands (feet) and which way it faces.</summary>
        public V3 Place; public double Turned;
        /// <summary>Smoothed place without leaning towards things or people.</summary>
        public V3 Pos;
        /// <summary>Level of the building; Hidden = on a floor that is not being looked at; Held = a baby in someone's arms, which the prop shows.</summary>
        public int Level; public bool Hidden, Held; public bool Visible => !Hidden && !Held;
        /// <summary>Near enough for eyelashes and teeth to be worth drawing.</summary>
        public bool Fine = true;
        /// <summary>Waiting for the way to become free.</summary>
        public bool Waits; public string Stance = "stand";
        /// <summary>Under a running shower, and where the water falls.</summary>
        public bool Shower; public V3 ShowerAt;

        // ---- above the head ----
        /// <summary>The heart: colour by mood, place, turn and size.</summary>
        public string HeartColor = "#58b368"; public V3 Heart; public double HeartTurn, HeartSize = 1;
        /// <summary>The need that is urgent (null = none), and the place and size of its little sign.</summary>
        public string Need; public V3 NeedAt; public double NeedSize;
        /// <summary>What they are saying right now (null = nothing).</summary>
        public string Says;
        /// <summary>Where the speech bubble points to.</summary>
        public V3 Bubble => new V3(Heart.x, Heart.y + 0.12 * HeartSize, Heart.z);

        // ---- for picking with the mouse or a finger ----
        /// <summary>A capsule (radius 0.3, straight part 1.1) times PickSize; Heart is a ball of 0.2 * HeartSize.</summary>
        public V3 Pick; public double PickSize = 1; public Quat PickTurn = Quat.Identity;

        internal double rot, turn, offX, offZ, stepX, stepZ, wantX, wantZ; internal bool hug, mated, seen; internal string matePose; internal readonly Mate mate = new Mate();
        internal Actor(Sim s, V3 at) { Sim = s; Id = s.id; Pos = at; rot = s.position.rotY; }

        internal bool Dress(string outfit)
        {
            var a = Sim.appearance; bool bare = (outfit == "furdo" || outfit == "alvas") && a.glasses != null && a.glasses.style != "nincs", preg = Sim.pregnancy != null; if (ReferenceEquals(a, looks) && outfit == Outfit && bare == NoGlasses && preg == Pregnant && Sim.stage == Stage) return false;
            looks = a; Outfit = outfit; NoGlasses = bare; Pregnant = preg; Stage = Sim.stage; LookVersion++; Fine = true; return true;
        }
        internal void Pair(string pose, double d, Girth other, double sit, int side) { mated = true; matePose = pose; mate.d = d; mate.back = other.back; mate.sh = other.sh - sit; mate.side = side; mate.aim = null; mate.drop = null; }

        public const int Drops = 90;
        /// <summary>Falling drops of the shower as line segments (Drops * 2 points), relative to (0, ShowerAt.y, 0).</summary>
        public void Spray(float[] p, double time)
        {
            double top = Math.Max(2.02, Rig.Height + 0.2); for (int i = 0; i < Drops; i++)
            {
                double a = i * 2.399, r = 0.21 * Math.Sqrt((double)i / Drops), f = (time * (1.5 + i % 7 * 0.09) + i * 0.137) % 1, y = top - f * top, s = 0.5 + f * 0.75, x = ShowerAt.x + Math.Cos(a) * r * s, z = ShowerAt.z + Math.Sin(a) * r * s; int k = i * 6;
                p[k] = p[k + 3] = (float)x; p[k + 1] = (float)y; p[k + 4] = (float)Math.Max(0.05, y - 0.09); p[k + 2] = p[k + 5] = (float)z;
            }
        }
    }

    public sealed class Actors
    {
        public readonly Engine Engine;
        /// <summary>The floor being looked at, and whether the house is seen from outside (then every floor shows).</summary>
        public int View; public bool Outside; public string Selected;
        /// <summary>Everyone, in order of appearance.</summary>
        public readonly List<Actor> All = new List<Actor>(); readonly Dictionary<string, Actor> map = new Dictionary<string, Actor>(StringComparer.Ordinal);
        /// <summary>The ring under the selected person.</summary>
        public bool RingVisible; public V3 Ring; public double RingSize = 1;
        /// <summary>Chairs pulled to the table: how far they stand from their place (x, z), by object id.</summary>
        public readonly Dictionary<string, P2> Chairs = new Dictionary<string, P2>(StringComparer.Ordinal);
        /// <summary>Seconds since the start, for the drops of the shower.</summary>
        public double Time { get; private set; }
        /// <summary>Someone needs a (new) body or clothes: build it, then call Rig.Fit and set Girth, now or later. Called before the first posture.</summary>
        public Action<Actor> OnLook = a => { };
        public Action<Actor> OnGone = a => { };

        readonly List<Sim> present = new List<Sim>(), awake = new List<Sim>(); readonly HashSet<string> held = new HashSet<string>(StringComparer.Ordinal), hug = new HashSet<string>(StringComparer.Ordinal);
        readonly Dictionary<string, string> says = new Dictionary<string, string>(StringComparer.Ordinal); Lot lot; double now; double[] weights; Tables tables;
        public Actors(Engine e) { Engine = e; }
        public Actor Find(string id) => id != null && map.TryGetValue(id, out var a) ? a : null;

        static double Norm(double a) => Math.Atan2(Math.Sin(a), Math.Cos(a));
        static bool Doing(QueuedAction q) => q != null && q.phase == "do";

        // ================= what the engine knows, read without making garbage =================
        void Gather()
        {
            var st = Engine.st; lot = Engine.Lot; now = Engine.Now; present.Clear(); foreach (var id in Engine.House.memberIds) { var s = st.sims[id]; if (s.location == "home") present.Add(s); } foreach (var v in st.visitors) { var s = st.sims[v.simId]; if (s.location == "home") present.Add(s); }
            if (tables != Db.T) { tables = Db.T; weights = new double[Names.Needs.Length]; for (int i = 0; i < weights.Length; i++) weights[i] = Db.T.NEED_INFO[Names.Needs[i]].weight; }
            long sign = Sentence(); if (sign != sentence) { sentence = sign; says.Clear(); if (sign != 0) foreach (var l in Engine.Speech()) says[l.simId] = l.text; }
        }
        struct Lines { public int version, n; }
        readonly Dictionary<object, Lines> lines = new Dictionary<object, Lines>(); long sentence = -1, sign;
        void Mix(long v) => sign = unchecked((sign ^ (v + 0x51ed27)) * 1099511628211L + 7);
        int Part(object of, string id, int seed, bool bad, double p) { int version = seed * 2 + (bad ? 1 : 0); if (!lines.TryGetValue(of, out var l) || l.version != version) lines[of] = l = new Lines { version = version, n = Db.Lines(id, seed, "", bad).Count }; return l.n == 0 ? -1 : (int)Math.Min(l.n - 1, Math.Floor(p / Db.Social[id].dur * l.n)); }
        /// <summary>A number that changes whenever somebody may be saying something else (0 = silence). Engine.Speech makes new lists each time, so it is only asked then.</summary>
        long Sentence()
        {
            sign = 0; if (lines.Count > 64) lines.Clear(); bool mass = false; foreach (var s in present)
            {
                var q = s.Now; if (!Doing(q)) continue; if (q.actionId == "liturgia" && !mass) { mass = true; Mix((long)Math.Floor(q.progress / 5) * 2 + (q.progress % 5 < 3.4 ? 0 : 1)); foreach (var x in present) if (Doing(x.Now) && x.Now.actionId == "mise") Mix(RuntimeHelpers.GetHashCode(x)); }
                else if (q.targetSimId != null && Db.Social[q.actionId]?.talks != null) { Mix(RuntimeHelpers.GetHashCode(q)); Mix(Part(q, q.actionId, (int)(q.seed ?? 0), q.bad, q.progress)); }
            }
            foreach (var c in Engine.chats) if (!(c.wait > 0)) { Mix(RuntimeHelpers.GetHashCode(c)); Mix(Part(c, c.id, (int)c.seed, c.bad, c.p)); } return sign;
        }
        bool Guest(Sim s) { foreach (var v in Engine.st.visitors) if (v.simId == s.id) return true; return false; }
        /// <summary>The same number as Rules.Mood, without lists.</summary>
        double Mood(Sim s)
        {
            double w = 0, t = 0; for (int i = 0; i < weights.Length; i++) { t += s.needs[Names.Needs[i]] * weights[i]; w += weights[i]; } double m = t / w; for (int i = 0; i < weights.Length; i++) { double v = s.needs[Names.Needs[i]]; if (v < 12) m -= 16; else if (v < 30) m -= 7; }
            foreach (var x in s.traits) m += Db.Trait[x]?.mood ?? 0; foreach (var x in s.moodlets) if (x.expiresAtMinute > now) m += x.value; double low = s.needs.Lowest; if (low < 15) m = Math.Min(m, 36 + low * 1.8); return Js.Clamp(m, 0, 100);
        }
        /// <summary>Whoever is doing something with this person.</summary>
        Sim By(string id, bool social) { foreach (var x in present) { var q = x.Now; if (Doing(q) && q.targetSimId == id && (!social || Db.Social[q.actionId] != null)) return x; } return null; }

        string OutfitOf(Sim s)
        {
            var q = s.Now; if (Doing(q)) { var o = Db.Action[q.actionId]?.outfit; if (!string.IsNullOrEmpty(o)) return o; } if (q != null && q.phase == "walk" && q.actionId == "munkaba") return "munka"; if (Engine.st.outing != null) return "templom"; if (s.asleep) return "alvas";
            if (Guest(s)) return "hetkoznapi"; foreach (var m in s.moodlets) if (m.id == "szulinap" && m.expiresAtMinute > now) return "unnepi"; return "hetkoznapi";
        }
        static bool SitsOn(string k) => k == "szamitogep" || k == "zongora" || k == "sakkasztal" || k == "wc" || k == "hintalo";

        /// <summary>What they look like doing: fills in A.</summary>
        void Pose(Sim s, double walked, AnimState A)
        {
            var q = s.Now; var a = q != null ? Db.Action[q.actionId] : null; var so = q != null ? Db.Social[q.actionId] : null; bool doing = Doing(q); var obj = s.seat != null ? lot.objects[s.seat.objectId] : null;
            A.stance = "stand"; A.pose = "all"; A.surface = 0; A.asleep = s.asleep; A.mood = Mood(s); A.talking = false; A.walked = walked; A.blanket = null; A.crying = A.still = A.table = A.run = A.pot = false; A.talk = null; A.touch = null; A.food = null; A.look = null; A.mate = null;
            if (s.stage == "ujszulott") { A.stance = "lie"; A.pose = "fekszik"; A.surface = obj != null ? 0.47 : 0.03; A.walked = 0; A.crying = !s.asleep && Math.Min(s.needs.ehseg, Math.Min(s.needs.mosdo, s.needs.tarsasag)) < 32; return; }
            string stance = walked > 0.0005 ? "walk" : "stand", pose = "all", aid = a?.id;
            if (obj != null)
            {
                A.surface = Engine.SlotPos(s.seat.objectId, s.seat.slot, doing && q.actionId == "szundi")?.y ?? 0.45; var use = Db.Obj[obj.defId]; string k = Db.KindOf(obj.defId);
                stance = doing && a?.@base == "lie" ? "lie" : doing && aid == "furdes" ? "tub" : doing && aid == "uszas" ? "swim" : doing && a?.@base == "on" ? "stand" : use.seat || a?.@base == "sit" || SitsOn(k) ? "sit" : k == "kad" ? "tub" : k.IndexOf("agy", StringComparison.Ordinal) >= 0 ? "sit" : "stand";
                if (stance == "lie" && aid == "alvas" && k.EndsWith("agy", StringComparison.Ordinal) && obj.colors != null && obj.colors.Count > 1) A.blanket = obj.colors[1];
            }
            else if (doing && aid == "foldon_alvas") { stance = "lie"; A.surface = 0.02; }
            if (doing) { pose = so != null ? so.anim : a?.anim ?? "all"; if (so != null) A.talking = so.anim == "beszel" || so.anim == "nevet"; if (aid == "telefon" || aid == "tukor") A.talking = true; }
            bool waits = q != null && q.actionId == "varakozik"; if (waits) { var by = By(s.id, true); if (by != null) pose = Db.Social[by.Now.actionId].other; }
            // whoever is saying their sentence gestures; the other one listens
            if (doing && so != null || waits) { bool say = says.ContainsKey(s.id); string pair = doing ? q.targetSimId : By(s.id, false)?.id; bool other = pair != null && says.ContainsKey(pair); A.talking = say; if ((say || other) && (pose == "beszel" || pose == "hallgat" || pose == "all")) pose = say ? "beszel" : "hallgat"; }
            if (doing && aid == "liturgia") { double p = q.progress % 16 / 16; pose = p < 0.4 ? "pap" : p < 0.6 ? "beszel" : p < 0.75 ? "aldas" : "olvas"; A.talking = p < 0.75; }
            if (doing && aid == "mise") pose = (q.progress + s.id.Length) % 14 < 7 ? "all" : "ima";
            // they can also talk while eating, sitting, walking, working: the activity stays, only the attention goes to the other one
            var c = Engine.ChatOf(s.id); var t = c != null ? Engine.st.sims[c.a == s.id ? c.b : c.a] : null;
            if (t != null) { A.talk = says.ContainsKey(s.id) ? "mond" : "hallgat"; A.talking = A.talk == "mond"; if (pose == "all" && c.b == s.id && !A.talking && Db.Social[c.id].other == "nevet") pose = "nevet"; double w = Norm(Math.Atan2(t.position.x - s.position.x, t.position.z - s.position.z) - s.position.rotY); if (Math.Abs(w) < 2.2) A.look = w; }
            if (stance == "sit" && obj != null && Db.Obj[obj.defId].seat) A.table = Lots.FacingTable(lot, s.position.x, s.position.z, s.position.rotY, 0.85).HasValue;
            A.stance = stance; A.pose = pose == "ul" || pose == "fekszik" ? "all" : pose;
        }

        // ================= one frame =================
        /// <summary>dt = real seconds; speed = speed of the game (0 = paused).</summary>
        public void Update(double dt, int speed, in Eyes cam)
        {
            Time += dt; Gather(); Spread(dt); Chairs.Clear(); int budget = 1, ST = Lots.Stride(lot); foreach (var v in All) v.seen = false; RingVisible = RingVisible && Selected != null;
            foreach (var s in present)
            {
                int lv = Lots.LevelOf(lot, s.position.z); double Y = lv * Lots.LevelH + (s.position.h ?? 0), Z = s.position.z - lv * ST;
                // one new person per frame, so that arriving guests do not make the game stutter
                if (!map.TryGetValue(s.id, out var v)) { if (budget-- <= 0) continue; v = new Actor(s, new V3(s.position.x, Y, Z)); map[s.id] = v; All.Add(v); } v.seen = true; v.Level = lv; var q = s.Now;
                if (v.Dress(OutfitOf(s))) OnLook(v); v.Shower = Doing(q) && q.actionId == "zuhanyzas" && speed > 0; v.ShowerAt = v.Pos;
                double px = v.Pos.x, pz = v.Pos.z, far = Js.Hypot(s.position.x - px, Z - pz) + (Math.Abs(Y - v.Pos.y) > 1.4 ? 9 : 0), k = far > 3 ? 1 : 1 - Math.Exp(-dt * (s.seat != null ? 8 : 18)); v.Pos.x += (s.position.x - px) * k; v.Pos.z += (Z - pz) * k; v.Pos.y += (Y - v.Pos.y) * k;
                bool walking = q != null && q.phase == "walk" && s.path.Count > 0 && speed > 0; double moved = walking ? Js.Hypot(v.Pos.x - px, v.Pos.z - pz) : 0; v.rot += Norm(Norm(s.position.rotY - v.rot) + v.turn) * (1 - Math.Exp(-dt * 11));
                v.Waits = speed > 0 && q != null && q.phase == "walk" && q.wait != 0 && moved < dt * 0.25; var A = v.Anim; Pose(s, moved, A); if (walking && !v.Waits) A.stance = "walk"; else if (v.Waits && A.stance == "walk") A.stance = "stand"; v.Stance = A.stance; bool walk = A.stance == "walk";
                if (v.mated && !walk) { A.mate = v.mate; A.pose = v.matePose; } var w = default(Reach); bool near = !walk && Reaching(s, A, v.Girth, out w); double rk = 1 - Math.Exp(-dt * (near ? 6 : 12)); if (near) { A.touch = w.touch; A.pot = w.pot; } if (A.pose == "eszik") A.food = q?.recipe;
                double cs = Math.Cos(v.rot), sn = Math.Sin(v.rot); v.stepX += (sn * w.step + cs * w.side - v.stepX) * rk; v.stepZ += (cs * w.step - sn * w.side - v.stepZ) * rk; if (w.chair) Chairs[s.seat.objectId] = new P2(v.stepX, v.stepZ);
                v.Place = new V3(v.Pos.x + v.offX + v.stepX, v.Pos.y, v.Pos.z + v.offZ + v.stepZ); v.Turned = v.rot; v.Hidden = !Outside && lv > View; v.Held = s.stage == "ujszulott" && held.Contains(s.id);
                v.Rig.Update(speed == 0 ? 0.0001 : dt * Math.Min(1.6, 0.8 + speed * 0.2), A); if (Js.Random() < 0.12) v.Fine = (v.Place - cam.pos).Length * Math.Tan(cam.fov * Math.PI / 360) < 2.6;
                Above(v, s, cam);
                double H = v.Rig.Height; bool lies = A.stance == "lie"; v.Pick = new V3(v.Place.x, v.Pos.y + (lies ? A.surface + 0.15 : H * 0.5 + (A.stance == "sit" ? -0.1 : 0)), v.Place.z); v.PickSize = H / 1.7; v.PickTurn = lies ? Quat.Euler(Math.PI / 2, 0, -v.rot) : Quat.Identity;
                if (s.id == Selected) { RingVisible = !lies && !v.Hidden; Ring = new V3(v.Place.x, v.Pos.y + 0.035, v.Place.z); RingSize = 1 + Math.Sin(Time * 3) * 0.04; }
            }
            if (Selected == null || !Here(Selected)) RingVisible = false;
            for (int i = 0; i < All.Count; i++) { var v = All[i]; if (v.seen) continue; v.Shower = false; All.RemoveAt(i--); map.Remove(v.Id); OnGone(v); }
        }
        bool Here(string id) { foreach (var s in present) if (s.id == id) return true; return false; }

        void Above(Actor v, Sim s, in Eyes cam)
        {
            var top = v.Rig.HeadTop(v.Place, v.rot); v.HeartColor = Rules.MoodHex(Rules.MoodColor(v.Anim.mood)); double D = (cam.pos - v.Pos).Length, z = Math.Max(0.75, Math.Min(3, D / 11)) * (s.id == Selected ? 1.18 : 1);
            v.Heart = new V3(top.x, top.y + 0.13 * z + 0.08 + Math.Sin(Time * 2 + v.Pos.x) * 0.02, top.z); v.HeartTurn = cam.yaw + Math.Sin(Time * 1.3 + v.Pos.z) * 0.45; v.HeartSize = z; v.Says = says.TryGetValue(s.id, out var l) ? l : null;
            string low = Names.Needs[0]; foreach (var n in Names.Needs) if (s.needs[n] < s.needs[low]) low = n; v.Need = s.needs[low] < 22 && !v.Hidden ? low : null;
            if (v.Need != null) { v.NeedAt = new V3(v.Heart.x + Math.Cos(cam.yaw) * 0.17 * z, v.Heart.y + 0.03, v.Heart.z - Math.Sin(cam.yaw) * 0.17 * z); v.NeedSize = 0.15 * z; }
        }

        // ================= reaching for things =================
        struct Reach { public V3 touch; public double step, side; public bool pot, chair; }
        /// <summary>Where the hand has to touch a thing (in its own space), how far its front reaches, where to stand and how far away.</summary>
        sealed class Spot { public readonly double edge, x, y, z, stand, gap; public Spot(double edge, double x, double y, double z, double? stand = null, double gap = 0.05) { this.edge = edge; this.x = x; this.y = y; this.z = z; this.stand = stand ?? x; this.gap = gap; } }
        static readonly Dictionary<string, Spot> Stand = new Dictionary<string, Spot>(StringComparer.Ordinal) {
            { "tuzhely", new Spot(0.33, 0.22, 0.99, 0.08, 0.12) }, { "mosogato", new Spot(0.33, 0, 0.855, 0.03) }, { "pult", new Spot(0.33, 0, 0.906, 0.12) }, { "konyhasziget", new Spot(0.47, 0, 0.93, 0.25) }, { "postalada", new Spot(0.27, 0.02, 1.13, 0.27, null, 0.12) }, { "mikro", new Spot(0.33, 0.1, 1.06, 0.15, 0.04) },
            { "kavefozo", new Spot(0.33, 0, 1.05, 0.1) }, { "huto", new Spot(0.3, -0.31, 1.15, 0.31, -0.42, 0.16) }, { "mosdo", new Spot(0.07, 0, 0.89, -0.23) }, { "grill", new Spot(0.33, 0.04, 0.88, 0.02) }, { "festoallvany", new Spot(0.12, 0, 1.22, 0.04, null, 0.3) }, { "gyertyatarto", new Spot(0.36, 0, 0.99, 0.15) },
            { "gardrob", new Spot(0.3, 0.05, 1.05, 0.3, null, 0.16) }, { "komod", new Spot(0.27, 0.05, 0.75, 0.28, null, 0.14) }, { "konyvespolc", new Spot(0.2, 0.05, 1.25, 0.2, null, 0.16) }, { "hifi", new Spot(0.27, 0.05, 0.85, 0.05, null, 0.08) } };
        static readonly Dictionary<string, V3> Seated = new Dictionary<string, V3>(StringComparer.Ordinal) { { "zongora", new V3(0, 0.75, -0.34) }, { "szamitogep", new V3(0, 0.78, -0.46) }, { "sakkasztal", new V3(0, 0.74, -0.33) } };
        static bool Works(string p) { switch (p) { case "hasznal": case "foz": case "vag": case "mosogat": case "mosakszik": case "fogmos": case "fest": case "gyertya": return true; } return false; }

        /// <summary>Where to reach and how much to step there, so that the hand really touches the thing.</summary>
        bool Reaching(Sim s, AnimState A, Girth G, out Reach r)
        {
            r = default; var q = s.Now; if (!Doing(q)) return false; double X = s.position.x, Z = s.position.z, sn = Math.Sin(s.position.rotY), cs = Math.Cos(s.position.rotY); P2 Loc(P2 p) { double dx = p.x - X, dz = p.z - Z; return new P2(dx * cs - dz * sn, dx * sn + dz * cs); } string pose = A.pose;
            if (A.stance == "sit" && s.seat != null)
            {
                var o = lot.objects[s.seat.objectId]; if (o == null) return false; string kind = Db.KindOf(o.defId); bool plays = pose == "ir" || pose == "jatszik";
                if ((plays || pose == "zongora" || pose == "gepel") && Seated.TryGetValue(kind, out var at)) { var p = Loc(Lots.ToWorld(o, at.x, at.z)); r.touch = new V3(p.x, at.y, p.z); return true; }
                // at a table: the chair rolls closer, the plate is put on the top
                if ((plays || pose == "eszik") && Db.Obj[o.defId].seat) { var edge = Lots.FacingTable(lot, X, Z, s.position.rotY); if (edge.HasValue) { double step = Math.Max(-0.4, Math.Min(0.4, edge.Value - G.front - 0.09)); r.touch = new V3(0, 0.77, edge.Value - step + 0.17); r.step = step; r.chair = Math.Abs(step) > 0.005 && kind == "szek"; return true; } }
                return false;
            }
            var a = Db.Action[q.actionId]; var t = q.targetObjectId != null ? lot.objects[q.targetObjectId] : null; if (A.stance != "stand" || t == null || a == null || !string.IsNullOrEmpty(a.@base)) return false; string k = Db.KindOf(t.defId);
            if (Works(pose) && Stand.TryGetValue(k, out var S))
            {
                P2 p = Loc(Lots.ToWorld(t, S.x, S.z)), f = Loc(Lots.ToWorld(t, S.stand, S.edge + G.front + S.gap)); if (Math.Abs(f.z) > 0.8 || Math.Abs(f.x) > 0.6) return false; r.touch = new V3(p.x - f.x, S.y, p.z - f.z); r.step = f.z; r.side = f.x; r.pot = k == "tuzhely"; return true;
            }
            if (pose == "as" || pose == "kertesz")
            {
                var c = Loc(Lots.Center(t)); var R = Lots.RectOf(t); bool bed = k == "agyas"; double near = Math.Abs(sn) > 0.7 ? R.x1 - R.x0 : R.z1 - R.z0, edge = c.z - near / 2 + (bed ? 0.05 : 0.12), step = Math.Max(-0.1, Math.Min(0.5, edge - (pose == "as" ? 0.33 : 0.3))), side = Math.Max(-0.4, Math.Min(0.4, c.x));
                r.touch = new V3(c.x - side, bed ? 0.21 : k == "viragagyas" ? 0.05 : 0.4, edge - step + 0.2); r.step = step; return true;
            }
            return false;
        }

        // ================= together and apart =================
        static bool Closeness(string p) => p == "olel" || p == "csok" || p == "puszi" || p == "osszebuj";
        /// <summary>For a hug or a kiss they move together; otherwise people who stand or walk may not overlap.</summary>
        void Spread(double dt)
        {
            held.Clear(); hug.Clear(); foreach (var v in All) { v.mated = false; v.turn = v.wantX = v.wantZ = 0; } awake.Clear(); foreach (var s in present) if (s.stage != "ujszulott") awake.Add(s);
            foreach (var s in awake)
            {
                var q = s.Now; var so = q != null ? Db.Social[q.actionId] : null; if (so == null || !Doing(q) || q.targetSimId == null) continue; if (so.anim == "ringat") held.Add(q.targetSimId); if (!Closeness(so.anim) || !map.TryGetValue(s.id, out var a) || !map.TryGetValue(q.targetSimId, out var b)) continue;
                var t = Engine.st.sims[q.targetSimId]; hug.Add(s.id); hug.Add(t.id); bool seated = t.seat != null || s.seat != null; if (seated && so.anim != "osszebuj") continue;
                double dx = b.Pos.x - a.Pos.x, dz = b.Pos.z - a.Pos.z, d = Js.Hypot(dx, dz); if (d == 0) d = 1; double k = (d - Couple(a, b, so.anim, dx, dz, seated, d)) / 2 / d; a.wantX = dx * k; a.wantZ = dz * k; b.wantX = -dx * k; b.wantZ = -dz * k;
            }
            // (someone who is on the list twice – the engine adds a person who is asked to move in twice – steps aside from themselves, as in the original)
            for (int i = 0; i < awake.Count; i++) for (int j = i + 1; j < awake.Count; j++)
                {
                    Sim s = awake[i], t = awake[j]; if (s.seat != null || t.seat != null || hug.Contains(s.id) || hug.Contains(t.id) || !map.TryGetValue(s.id, out var a) || !map.TryGetValue(t.id, out var b) || Math.Abs(a.Pos.y - b.Pos.y) > 1) continue; double dx = b.Pos.x - a.Pos.x, dz = b.Pos.z - a.Pos.z, d = Js.Hypot(dx, dz); if (d >= 0.58) continue;
                    double gap = d; if (d < 0.02) { dx = Math.Sin(i * 2.4 + 1); dz = Math.Cos(i * 2.4 + 1); d = 1; } double k = Math.Min(0.29, (0.58 - gap) / 2) / d; if (a != b) { a.wantX -= dx * k; a.wantZ -= dz * k; } b.wantX += dx * k; b.wantZ += dz * k;
                }
            double e = 1 - Math.Exp(-dt * 7); foreach (var v in All) { v.offX += (v.wantX - v.offX) * e; v.offZ += (v.wantZ - v.offZ) * e; }
        }
        /// <summary>Matching postures for two people. The distance comes from the real sizes of their bodies, so they really touch.</summary>
        internal static double Couple(Actor a, Actor b, string kind, double dx, double dz, bool seated, double dist)
        {
            Girth A = a.Girth, B = b.Girth; double d;
            if (kind == "osszebuj") // they turn side by side
            {
                d = seated ? Math.Min(dist, 0.5) : 0.37 * (a.Rig.Height + b.Rig.Height) / 3.4; int side = 1; if (seated) side = Math.Sin(Math.Atan2(dx, dz) - a.Sim.position.rotY) > 0 ? 1 : -1; else { a.turn = -Math.PI / 2; b.turn = Math.PI / 2; } double sit = seated ? 0.42 : 0; a.Pair(kind, d, B, sit, side); b.Pair(kind, d, A, sit, -side); return d;
            }
            double lo = Math.Min(A.my, B.my), dh = Math.Max(A.my, B.my) - lo, far = Math.Min(0.24, Math.Max(0, dh - 0.2) * 0.6);
            if (kind == "olel") { d = A.front + B.front - 0.03 + far; a.Pair(kind, d, B, 0, 1); b.Pair(kind, d, A, 0, 1); return d; }
            if (kind == "csok") { d = Math.Max(A.front + B.front, A.mz + B.mz) + 0.01 + far; double Y = lo + Math.Min(0.06, dh * 0.5); a.Pair(kind, d, B, 0, 1); b.Pair(kind, d, A, 0, 1); a.mate.aim = b.mate.aim = new V3(0, Y, d / 2 + 0.002); a.mate.drop = A.my - Y; b.mate.drop = B.my - Y; return d; }
            // kiss on the cheek: leans towards the other's face; someone much taller bends down a little
            d = A.front + B.front + 0.07 + far; double bend = Math.Max(0, B.my - A.my - 0.05); a.Pair("puszi", d, B, 0, 1); a.mate.aim = new V3(0, B.my - bend + 0.018, d - B.mz + 0.012); a.mate.drop = A.my - B.my; b.Pair("puszitkap", d, A, 0, 1); b.mate.drop = bend; if (bend > 0.02) b.mate.aim = new V3(0, B.my - bend, B.mz + 0.02); return d;
        }

        // ================= for the rest of the game =================
        /// <summary>Where a speech bubble points to; false if the person cannot be seen.</summary>
        public bool BubbleAt(string id, out V3 p) { var v = Find(id); p = v != null ? v.Bubble : V3.Zero; return v != null && !v.Hidden; }
        /// <summary>Places on the plan where people stand or walk (doors open for them, grass bends).</summary>
        public void Walkers(List<P2> into) { into.Clear(); foreach (var v in All) if (!v.Waits && (v.Stance == "walk" || v.Stance == "stand")) into.Add(new P2(v.Pos.x, v.Pos.z + Js.Round(v.Pos.y / Lots.LevelH) * Lots.Stride(Engine.Lot))); }
    }
}
