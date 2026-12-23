using System;
using System.Collections.Generic;
using System.Linq;

namespace Everlife.Core
{
    // Arriving somewhere, doing things and finishing them.
    public sealed partial class Engine
    {
        void Arrive(Sim s, QueuedAction q)
        {
            if (q.actionId == "odamegy") { s.queue.RemoveAt(0); return; } if (q.actionId == "munkaba" || q.actionId == "iskolaba") { Depart(s, q.actionId); return; }
            if (q.actionId == "hazamegy") { s.location = "away"; s.queue = new List<QueuedAction>(); st.visitors = st.visitors.Where(v => v.simId != s.id).ToList(); Note(s.firstName + " hazament."); OnChange(); return; }
            if (q.targetSimId != null) { ArriveAtSim(s, q); return; }
            var def = Db.Action[q.actionId]; var o = q.targetObjectId != null ? Lot.objects[q.targetObjectId] : null;
            if (o != null)
            {
                var od = Db.Obj[o.defId]; var from = From(s);
                if (!string.IsNullOrEmpty(def.@base))
                {
                    if (s.seat == null || s.seat.objectId != o.id) { int slot = FreeSlot(o, s, def.id == "szundi" && od.lie != null); if (slot < 0) { if (!q.auto) Note("Ez most foglalt (" + od.name + ").", "info", s.id); Cancel(s, q.id); return; } s.seat = new Seat { objectId = o.id, slot = slot, from = from }; }
                    var p = SlotPos(o.id, s.seat.slot, def.id == "szundi"); if (p == null) { s.seat = null; Cancel(s, q.id); return; } Sit(s, p);
                }
                else if (q.actionId == "eves" && od.seat) { if (s.seat == null) { int slot = FreeSlot(o, s); if (slot >= 0) s.seat = new Seat { objectId = o.id, slot = slot, from = from }; } if (s.seat != null) Sit(s, SlotPos(o.id, s.seat.slot)); }
                else if (def.seatNear)
                {
                    if (!(od.seat && s.seat != null))
                    {   // sits down nearby if there is a place
                        var c = Lots.Center(o); var seat = FindSeat(s, c.x, c.z, 7);
                        if (seat != null)
                        {
                            var g = nav.Approach(seat); var p = nav.Path(from, g); Cell? at = g.Contains(from) ? from : p != null && p.Count > 0 ? p[p.Count - 1] : (Cell?)null;
                            if (at != null && q.cell == null) { q.cell = at; q.food = 0; q.seatId = seat.id; s.path = p ?? new List<Cell>(); if (s.path.Count > 0) return; }
                        }
                        var so = q.seatId != null ? Lot.objects[q.seatId] : null; if (so != null && s.seat == null) { int slot = FreeSlot(so, s); if (slot >= 0) { s.seat = new Seat { objectId = so.id, slot = slot, from = from }; Sit(s, SlotPos(so.id, slot)); } } if (s.seat == null) Face(s, c.x, c.z);
                    }
                }
                else { var c = Lots.Center(o); Face(s, c.x, c.z); if (od.use == "front") s.position.rotY = (o.rot + 2) % 4 * (Math.PI / 2); }
            }
            q.phase = "do"; Begin(s, q, def);
        }
        static void Sit(Sim s, SlotAt? p) { if (p != null) s.position = new Position { x = p.Value.x, z = p.Value.z, rotY = p.Value.rot }; }
        void ArriveAtSim(Sim s, QueuedAction q)
        {
            var t = st.sims[q.targetSimId]; var so = Db.Social[q.actionId]; if (so == null) { Cancel(s, q.id); return; }
            if (Dist(t, s) > 1.75 || RoomAt(t.position.x, t.position.z) != RoomAt(s.position.x, s.position.z)) { if (t.seat != null && Close.Contains(so.anim) && StandUp(t)) return; if (++q.tries > 5) Cancel(s, q.id); return; }
            if (t.asleep && !so.babyOnly) { Note(t.firstName + " alszik, most ne zavarjuk.", "info", t.id); Cancel(s, q.id); return; }
            if (t.seat != null && Close.Contains(so.anim)) { if (!StandUp(t)) { Note(t.firstName + " épp mással van elfoglalva.", "info", t.id); Cancel(s, q.id); } return; }
            Face(s, t.position.x, t.position.z); if (q.seed == null) q.seed = Js.Floor(Js.Random() * 1000);
            if (!so.babyOnly && t.stage != "ujszulott")
            {
                var tq = t.Now;
                if (tq == null || (tq.auto && (tq.phase == "walk" || t.seat == null))) { t.path = new List<Cell>(); var l = new List<QueuedAction> { Make("varakozik", true, new QueuedAction { targetSimId = s.id, phase = "do" }) }; l.AddRange(t.queue.Where(x => !x.auto)); t.queue = l; Face(t, s.position.x, s.position.z); }
                else if (tq.phase == "walk") { if (++q.tries > 6) Cancel(s, q.id); return; }
            }
            q.bad = Refuses(s, t, so); q.phase = "do";
        }

        /// <summary>The moment of starting: costs and conditions.</summary>
        void Begin(Sim s, QueuedAction q, ActionDef def)
        {
            if (def.special == "fozes" && q.recipe == null && Home.OwnChoice(this, s, q.actionId, out var r, out var n)) { q.recipe = r; q.portions = n; } if (def.special == "fozes" && q.recipe != null) q.dur = Db.CookTime(Db.Recipes[q.recipe], q.portions ?? 1);
            double cost = Home.CostOf(q, def.cost); if (cost != 0 && IsMember(s)) { if (st.money < cost && (def.special == "fozes" || def.income != null || def.id == "festes")) { Note("Nincs elég krajcár a hozzávalókra.", "rossz", s.id); Cancel(s, q.id); return; } st.money -= Math.Min(st.money, cost); }
            if (def.anim == "fekszik") s.asleep = true;
        }
        void Depart(Sim s, string what)
        {
            s.queue = new List<QueuedAction>(); s.path = new List<Cell>(); s.seat = null; s.asleep = false; s.stats["leftDay"] = st.time.day; s.stats["leftAt"] = st.time.minute; s.stats["leftMood"] = Rules.Mood(s, Now);
            s.location = what == "munkaba" ? "work" : "school"; if (st.outing != null && !Members.Any(m => m.location == "home")) leaveSoon = true;
        }

        // ================= doing it =================
        void Perform(Sim s, QueuedAction q, double dt)
        {
            q.progress += dt; var social = q.targetSimId != null ? Db.Social[q.actionId] : null; if (social != null) { PerformSocial(s, q, dt, social); return; }
            var def = Db.Action[q.actionId]; double dur = q.dur ?? def.dur; var N = s.needs; if (Db.Together.Contains(q.actionId) && !s.asleep) Together(s, q, dt);
            if (def.gains != null) foreach (var n in Names.Needs) { double g = def.gains[n]; if (g != 0) N[n] = Js.Clamp(N[n] + g * dt / 60, 0, 100); }
            if (def.anim == "fekszik" && !s.asleep) s.asleep = true; if (q.actionId == "eves") N.ehseg = Js.Clamp(N.ehseg + (q.food ?? 40) * dt / dur, 0, 100);
            if (def.skill != null && def.xp != 0 && Rules.AddXp(s, def.skill, def.xp * dt / 60) > 0) LevelUp(s, def.skill);
            bool full = def.until != null && N[def.until] >= 99.5 && q.progress > 10, stop = q.auto && q.progress > 8 && def.until == null && q.actionId != "eves" && Math.Min(N.mosdo, Math.Min(N.ehseg, N.energia)) < 9;
            if (skipping && s.asleep) { N.mosdo = Math.Max(N.mosdo, 24); N.ehseg = Math.Max(N.ehseg, 24); }
            bool wake = q.actionId == "alvas" && q.auto && (N.mosdo < 6 || N.ehseg < 6); if (q.progress >= dur || full || wake) Finish(s, q, def); else if (stop) Cancel(s, q.id);
        }
        /// <summary>People doing the same thing side by side grow closer.</summary>
        void Together(Sim s, QueuedAction q, double dt)
        {
            var o = q.targetObjectId != null ? Lot.objects[q.targetObjectId] : null; if (o == null) return; var c = Lots.Center(o); int room = -1; bool any = false;
            foreach (var x in Present)
            {
                var p = x.Now; if (x == s || p?.phase != "do" || p.actionId != q.actionId || p.targetObjectId == null) continue;
                if (p.targetObjectId != q.targetObjectId) { var t = Lot.objects[p.targetObjectId]; if (t == null) continue; var d = Lots.Center(t); if (room < 0) room = RoomAt(c.x, c.z); if (!(Js.Hypot(d.x - c.x, d.z - c.z) < 5) || room != RoomAt(d.x, d.z)) continue; }
                if (!any) { any = true; s.needs.tarsasag = Js.Clamp(s.needs.tarsasag + 26 * dt / 60, 0, 100); s.needs.szorakozas = Js.Clamp(s.needs.szorakozas + 8 * dt / 60, 0, 100); }
                if (string.CompareOrdinal(s.id, x.id) < 0) Rules.ChangeRel(st, s.id, x.id, 7 * dt / 60);
            }
            if (any && q.progress > 8) Rules.AddMoodlet(s, Now, "kozosprogram", 7, 6, "Jól érezte magát a többiekkel");
        }
        void LevelUp(Sim s, string skill) { Note(s.firstName + " fejlődött: " + Db.T.SKILLS[skill] + " " + s.skills[skill].level + ". szint.", "jo", s.id); Rules.AddMoodlet(s, Now, "fejlodes", 6, 5, "Új dolgot tanult"); Aspirations(s); }

        void Finish(Sim s, QueuedAction q, ActionDef def)
        {
            s.asleep = false; s.queue.RemoveAt(0); s.path = new List<Cell>(); var o = q.targetObjectId != null ? Lot.objects[q.targetObjectId] : null; var h = House; double now = Now; bool member = IsMember(s);
            if (def.mood != null) Rules.AddMoodlet(s, now, def.mood); if (def.skill != null && s.favorites.hobby == def.skill) Rules.AddMoodlet(s, now, "kedvenc", 7, 5, "A kedvenc hobbijával foglalkozott");
            if (def.income != null && member) { double got = Rules.Earn(st, (def.income.@base + def.income.perLevel * s.skills[def.skill].level) * (0.85 + Js.Random() * 0.3)); s.stats["hobbi"] += got; Note(def.income.what + ": +" + Js.Fmt(got) + " krajcár.", "penz", s.id); }
            void Eat(double food, double quality, string recipe = null) { var seat = FindSeat(s, s.position.x, s.position.z, 14, true); s.queue.Insert(0, Make("eves", q.auto, new QueuedAction { food = food, quality = quality, recipe = recipe, targetObjectId = seat?.id })); }
            switch (def.special)
            {
                case "nasi": Eat(38, 0); break;
                case "gyorsetel": Eat(52, 1); break;
                case "szendvics": Eat(46 + s.skills["fozes"].level * 2, 2); break;
                case "fozes": Home.Cooked(this, s, q, (f, k, r) => Eat(f, k, r)); break;
                case "szed": if (o != null && !o.state.bad && (o.state.portions ?? 0) > 0) { var x = Db.Recipes[o.state.food]; Home.TakeDish(this, o); Eat(x?.food ?? 70, o.state.quality ?? 3, x?.id); } break;
                case "hivas": if (o != null) Home.CallAll(this, s, o, 96); break;
                case "elrak": if (o != null) { Home.Store(this, new Dish { food = o.state.food, portions = o.state.portions ?? 1, quality = o.state.quality ?? 3, born = o.state.born ?? now }); Lot.objects.Remove(o.id); Home.DirtyDish(h); Note(s.firstName + " eltette a maradékot a hűtőbe.", "info", s.id); OnChange(); } break;
                case "kidob": if (o != null) { Lot.objects.Remove(o.id); Home.DirtyDish(h); OnChange(); } break;
                case "foetel":
                    {
                        h.fridge = Home.Fridge(this).Where(y => !y.bad).ToList(); var d = h.fridge.Find(y => y.food == q.recipe) ?? h.fridge.FirstOrDefault(); if (d == null) { Eat(38, 0); break; } if (--d.portions <= 0) h.fridge.Remove(d);
                        var x = Db.Recipes[d.food]; var all = Lot.objects.Values; var heat = x?.cold == true ? null : all.FirstOrDefault(t => Db.KindOf(t.defId) == "mikro") ?? all.FirstOrDefault(t => Db.KindOf(t.defId) == "tuzhely");
                        if (heat != null) s.queue.Insert(0, Make("melegit", q.auto, new QueuedAction { targetObjectId = heat.id, recipe = d.food, food = x?.food ?? 70, quality = Math.Max(0, d.quality - 1), dur = Db.KindOf(heat.defId) == "mikro" ? 5 : 12 })); else Eat(x?.food ?? 70, x?.cold == true ? d.quality : Math.Max(0, d.quality - 4), d.food); break;
                    }
                case "melegit": Eat(q.food ?? 70, q.quality ?? 2, q.recipe); break;
                case "posta":
                    {
                        var l = Home.Waiting(this); foreach (var m in l) m.read = true; Home.Flag(this); if (l.Any(m => m.kind == "level" || m.kind == "kepeslap")) Rules.AddMoodlet(s, now, "level", 6, 8, "Kedves levelet kapott"); if (l.Any(m => m.kind == "ajandek")) Rules.AddMoodlet(s, now, "ajandek", 8, 8, "Ajándékot kapott");
                        if (!q.auto) OnMail(); else if (l.Count > 0) Note(s.firstName + " behozta a postát (" + l.Count + " darab). A postaládánál elolvasható.", "info", s.id); break;
                    }
                case "eves":
                    {
                        Home.DirtyDish(h); double ql = q.quality ?? 0;
                        if (ql >= 9) Rules.AddMoodlet(s, now, "etel", 14, 8, "Fenséges ételt evett"); else if (ql >= 5) Rules.AddMoodlet(s, now, "etel", 9, 7, "Finomat evett"); else if (ql >= 2) Rules.AddMoodlet(s, now, "etel", 4, 5, "Jóllakott"); var x = Db.Recipes[q.recipe]; if (q.recipe != null && x?.fav == s.favorites.food) Rules.AddMoodlet(s, now, "kedvencetel", 9, 8, "A kedvenc ételét ette");
                        if (s.seat == null) Rules.AddMoodlet(s, now, "allva", -3, 3, "Állva kellett ennie");
                        else { var near = Present.Find(p => p != s && p.Now?.actionId == "eves" && p.Now.phase == "do" && Dist(p, s) < 3); if (near != null) { Rules.ChangeRel(st, s.id, near.id, 3); s.needs.tarsasag = Js.Clamp(s.needs.tarsasag + 15, 0, 100); Rules.AddMoodlet(s, now, "kozoseb", 6, 6, "Együtt evett valakivel"); } }
                        break;
                    }
                case "gyertya": if (o != null) { o.state.art++; OnChange(); } break;
                case "mosogatas": h.dishes = 0; Rules.AddMoodlet(s, now, "rend", 4, 5, "Rendet rakott a konyhában"); break;
                case "kapcsolas": if (o != null) { o.state.off = !o.state.off; OnChange(); } break;
                case "hazi": if (s.school != null) { s.school.homework = true; Rules.AddMoodlet(s, now, "hazi", 5, 6, "Kész a házi feladat"); } break;
                case "ultetes": if (o != null) { o.state.stage = 1; o.state.growth = 0; o.state.water = 60; OnChange(); } break;
                case "ontozes": if (o != null) o.state.water = 100; break;
                case "betakaritas":
                    if (o != null && o.state.growth >= 100)
                    {
                        int lvl = s.skills["kerteszkedes"].level, n = 4 + lvl; o.state.stage = 0; o.state.growth = 0; h.veggies += 2; s.stats["termes"] += 1;
                        double got = Rules.Earn(st, n * (9 + lvl * 2)); Note("Betakarítás: " + n + " kosár zöldség, a felesleg ára +" + Js.Fmt(got) + " krajcár. Kettő a konyhába került.", "penz", s.id); OnChange();
                    }
                    break;
                case "festmeny": s.stats["festmeny"] += 1; if (o != null) { o.state.art++; OnChange(); } break;
            }
            Aspirations(s);
        }
    }
}
