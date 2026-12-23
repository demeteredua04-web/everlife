using System;
using System.Collections.Generic;
using System.Linq;

namespace Everlife.Core
{
    // The course of life: births, guests, church visits, hours and days, life goals, free will.
    public sealed partial class Engine
    {
        public void Birth(Sim mum)
        {
            var dad = st.sims[mum.pregnancy.otherParentId] ?? mum; mum.pregnancy = null; if (House.memberIds.Count >= MaxFamily) return;
            string body = Js.Random() < 0.5 ? "female" : "male"; var b = Create.NewSim(body, "ujszulott", mum.lastName); b.appearance = Create.Inherit(mum.appearance, dad.appearance, body); b.parentIds = dad == mum ? new List<string> { mum.id } : new List<string> { mum.id, dad.id };
            AddMember(b, mum); Rules.AddMoodlet(mum, Now, "baba", 20, 48, "Megszületett a gyermeke"); if (dad != mum) Rules.AddMoodlet(dad, Now, "baba", 20, 48, "Megszületett a gyermeke"); Note("Megszületett " + b.firstName + "! Gratulálunk a családnak.", "csalad", b.id); OnBaby(b);
        }
        public void AddMember(Sim b, Sim near = null)
        {
            st.sims[b.id] = b; if (!House.memberIds.Contains(b.id)) House.memberIds.Add(b.id); b.location = "home"; var c = Spot(near != null ? CellOf(near) : Gate(), b); b.position = new Position { x = c.x + 0.5, z = c.z + 0.5 };
            foreach (var m in Members) if (m != b) Rules.ChangeRel(st, m.id, b.id, Rules.Rel(st, m.id, b.id).friendship != 0 ? 0 : b.parentIds.Contains(m.id) ? 60 : 35); if (b.stage == "ujszulott") PlaceBaby(b); OnChange();
        }
        public void RemoveMember(string id) { var s = st.sims[id]; House.memberIds = House.memberIds.Where(x => x != id).ToList(); ClearQueue(s); s.seat = null; s.location = "away"; OnChange(); }
        /// <summary>Neighbours who are not here and could come.</summary>
        List<Sim> Folk() => st.sims.Values.Where(s => !IsMember(s) && !Rules.IsPriest(s) && s.location == "away" && s.stage != "ujszulott" && !st.memorial.Any(m => m.name == s.FullName)).ToList();
        public Sim Invite(string id = null)
        {
            if (st.visitors.Count >= 3 || st.outing != null) return null; Sim s; if (!string.IsNullOrEmpty(id)) s = st.sims[id]; else { var c = Folk(); s = c.Count > 0 ? Js.Pick(c) : null; } if (s == null || IsMember(s) || s.location != "away") return null;
            var g = Spot(Gate()); s.location = "home"; s.position = new Position { x = g.x + 0.5, z = g.z + 0.5, rotY = Math.PI }; ClearQueue(s); s.seat = null; s.needs.energia = 90; st.visitors.Add(new Visitor { simId = s.id, leaveAt = Now + 300 }); Note(s.FullName + " átjött látogatóba.", "info", s.id); OnChange(); return s;
        }

        // ================= church visit =================
        /// <summary>They set off for church. Those who don't come stay at home and look after themselves.</summary>
        public bool GoOut(string churchId, IList<string> ids)
        {
            var def = Db.Church[churchId]; var who = ids.Select(i => st.sims[i]).Where(s => s != null && s.location == "home" && s.stage != "ujszulott").ToList(); if (def == null || who.Count == 0 || st.outing != null) return false;
            foreach (var s in who) { var y = Db.ChurchWear(s); if (!string.IsNullOrEmpty(y)) { Note(s.firstName + " így nem léphet be a templomba: " + y + ". A „Kinézet” lapon, a Templom ruháknál lehet átöltözni.", "rossz"); return false; } }
            foreach (var s in Present) { LeaveSeat(s); ClearQueue(s); s.idle = 0; } foreach (var v in Visitors) if (!who.Contains(v)) v.location = "away";
            st.visitors = st.visitors.Where(v => who.Any(w => w.id == v.simId)).Select(v => new Visitor { simId = v.simId, leaveAt = 1e12 }).ToList(); foreach (var m in Members) if (m.location == "home" && !who.Contains(m)) m.location = "away";
            st.lots[def.id] = def.Make(); st.outing = new Outing { lotId = def.id, simIds = who.Select(s => s.id).ToList() }; waiting.Clear(); RefreshLot();
            void Put(Sim s, int x, int z) { var c = Spot(x, z, s); s.position = new Position { x = c.x + 0.5, z = c.z + 0.5, rotY = Math.PI }; s.seat = null; s.path = new List<Cell>(); s.location = "home"; }
            foreach (var s in who) s.position = new Position { x = -9, z = -9 }; for (int i = 0; i < who.Count; i++) Put(who[i], 15 + i % 2, 40 + (i >> 1));
            string pid = "atya_" + def.id; var pr = st.sims[pid]; if (pr == null) st.sims[pid] = pr = Create.NewPriest(pid, def.id == "templom_ort"); Put(pr, def.priest.x, def.priest.z); st.visitors.Add(new Visitor { simId = pr.id, leaveAt = 1e12 });
            var folk = Js.Sort(Folk(), (a, b) => Js.Random() - 0.5).Take(5).ToList(); for (int i = 0; i < folk.Count; i++) { var s = folk[i]; ClearQueue(s); s.needs.energia = 90; Put(s, 15 + i % 2, 24 + i); st.visitors.Add(new Visitor { simId = s.id, leaveAt = 1e12 }); }
            for (int i = 0; i < who.Count; i++) who[i].queue.Add(Make("odamegy", true, new QueuedAction { cell = Spot(15 + i % 2, 33 - (i >> 1), who[i]) })); Note("Megérkeztetek: " + def.name + ".", "csalad"); OnTravel(); OnChange(); return true;
        }
        public void GoHome()
        {
            var o = st.outing; if (o == null) return; var was = Present; foreach (var s in was) { ClearQueue(s); s.seat = null; } foreach (var v in Visitors) v.location = "away"; st.visitors = new List<Visitor>(); st.outing = null; st.lots.Remove(o.lotId); waiting.Clear(); Rebuild();
            foreach (var m in Members) if (m.location == "away") { m.location = "home"; Unstick(m); } var back = was.Where(IsMember).ToList(); foreach (var s in back) s.position = new Position { x = -9, z = -9 }; foreach (var s in back) { var c = Spot(Gate(), s); s.position = new Position { x = c.x + 0.5, z = c.z + 0.5, rotY = Math.PI }; }
            RefreshLot(); Note("Hazaértetek a templomból."); OnTravel(); OnChange();
        }
        /// <summary>When the service begins, people sit down in the pews.</summary>
        void Gather()
        {
            var pews = Js.Sort(Lot.objects.Values.Where(o => o.defId == "templompad").ToList(), (a, b) => a.z != b.z ? a.z - b.z : a.x - b.x);
            foreach (var v in Visitors) { if (Rules.IsPriest(v) || v.Now?.actionId == "mise") continue; if (v.Now?.targetSimId != null && IsMember(st.sims[v.Now.targetSimId])) continue; var o = pews.Find(p => Taken(p.id, v) < 2); if (o == null) continue; ClearQueue(v); v.queue.Add(Make("mise", true, new QueuedAction { targetObjectId = o.id })); }
        }
        /// <summary>The priest's duties: starts the service when someone would attend.</summary>
        bool PriestDay(Sim s)
        {
            var def = st.outing != null ? Db.Church[st.outing.lotId] : null; if (def == null) return false; var t = Lot.objects.Values.FirstOrDefault(x => x.defId == def.at);
            bool waits = Members.Any(p => p.location == "home" && p.Now?.actionId == "mise" && p.Now.progress < 12), sunday = Clock.Weekday(st.time.day) == 6 && st.time.minute < 720;
            if (t != null && (waits || sunday || Js.Random() < 0.12) && Now - s.stats.Get("last_liturgia", -999) > 8) { s.stats["last_liturgia"] = Now; s.queue.Add(Make("liturgia", true, new QueuedAction { targetObjectId = t.id, cell = def.priest })); if (waits) Note(def.service + " kezdődik.", "info", s.id); Gather(); return true; }
            return false;
        }

        // ================= every hour, every day =================
        void Hourly(int hour)
        {
            if (st.outing != null && hour == 22) { Note("Késő van, hazaindultatok."); GoHome(); } var lot = Lot; Home.Spoil(this); if (hour == 9) Home.Postman(this);
            foreach (var o in HomeLot.objects.Values) if (o.defId == "agyas" && o.state.stage != 0)
                {
                    double g0 = o.state.growth; o.state.water = Math.Max(0, o.state.water - 3.2); if (o.state.water > 0) o.state.growth = Math.Min(100, g0 + 2.4);
                    if (Js.Floor(g0 / 25) != Js.Floor(o.state.growth / 25)) OnChange(); if (g0 < 100 && o.state.growth >= 100) Note("Beérett a termés az ágyásban!", "jo");
                }
            foreach (var s in Members) if (s.location == "home" && s.stage != "ujszulott")
                {
                    int room = RoomAt(s.position.x, s.position.z);
                    if (room > 0) { double b = 0; foreach (var o in lot.objects.Values) { var c = Lots.Center(o); if (RoomAt(c.x, c.z) == room) b += Db.Obj[o.defId].beauty; } if (b >= 22) Rules.AddMoodlet(s, Now, "szepszoba", 5, 2, "Szép szobában van"); }
                    else if (hour >= 9 && hour <= 18) Rules.AddMoodlet(s, Now, "levego", 3, 2, "Jót tesz a friss levegő"); if (House.dishes > 9) Rules.AddMoodlet(s, Now, "koszosedeny", -5, 2, "Halomban áll a mosatlan");
                }
            if (st.settings.visitors && hour == 16 && st.visitors.Count == 0 && Js.Random() < 0.3 && Members.Any(m => m.location == "home")) Invite();
        }
        void Midnight()
        {
            var aging = Members; // a baby born tonight does not age yet
            Home.Overdue(this); if (Clock.Weekday(st.time.day) == 0 && st.settings.bills && Home.Mailbox(this) == null) { double b = Rules.WeeklyBill(Lots.LotValue(HomeLot)); st.money = Math.Max(0, st.money - b); Note("Heti számlák: −" + Js.Fmt(b) + " krajcár.", "penz"); }
            foreach (var s in Members) { if (s.pregnancy != null && --s.pregnancy.daysLeft <= 0) Birth(s); if (s.stage == "idos" && s.career == null) Rules.Earn(st, 45); }
            foreach (var s in aging) { var r = Rules.AgeOneDay(s, st.settings); if (r == Rules.Aged.GrewUp) Birthday(s); if (r == Rules.Aged.Farewell) Farewell(s); }
        }
        public void Birthday(Sim s)
        {
            LeaveSeat(s); ClearQueue(s); Unstick(s); Rules.AddMoodlet(s, Now, "szulinap", 15, 24, "Születésnapja volt"); Note("Boldog születésnapot! " + s.firstName + " mostantól " + Db.T.STAGE_INFO[s.stage].name.ToLowerInvariant() + ".", "csalad", s.id); OnChange();
            foreach (var p in s.parentIds) if (st.sims[p] != null) Aspirations(st.sims[p]);
        }
        void Farewell(Sim s)
        {
            var others = Members.Where(m => m != s).ToList(); if (!others.Any(Rules.CanCare)) return; st.memorial.Add(new Memorial { name = s.FullName, day = st.time.day }); if (s.partnerId != null && st.sims[s.partnerId] != null) st.sims[s.partnerId].partnerId = null;
            RemoveMember(s.id); foreach (var o in others) Rules.AddMoodlet(o, Now, "gyasz", -15, 48, "Hiányzik neki " + s.firstName); Note(s.firstName + " hosszú, szép élet után elbúcsúzott. Az emlékét a család őrzi.", "csalad");
        }

        public double AspirationProgress(Sim s)
        {
            switch (s.aspiration)
            {
                case "mesterszakacs": return s.skills["fozes"].level; case "atleta": return s.skills["sport"].level; case "kodmester": return s.skills["programozas"].level;
                case "gazdagsag": return st.money; case "karrier": return s.career?.level ?? 0; case "muvesz": return s.stats["festmeny"]; case "zoldujj": return s.stats["termes"];
                case "nagycsalad": return st.sims.Values.Count(x => x.parentIds.Contains(s.id)); case "baratsag": return st.relationships.Count(p => p.Value.friendship >= 60 && Array.IndexOf(p.Key.Split('|'), s.id) >= 0);
            }
            return 0;
        }
        public void Aspirations(Sim s)
        {
            if (s.aspirationDone || !IsMember(s)) return; var a = Db.T.ASPIRATIONS.Find(x => x.id == s.aspiration); if (a == null || AspirationProgress(s) < a.target) return;
            s.aspirationDone = true; double b = Rules.Earn(st, a.reward); Rules.AddMoodlet(s, Now, "eletcel", 25, 72, "Elérte az életcélját"); Note(s.firstName + " elérte az életcélját: " + a.name + "! Jutalom: " + Js.Fmt(b) + " krajcár.", "jo", s.id);
        }
        public void SetCareer(Sim s, string id)
        {
            s.career = !string.IsNullOrEmpty(id) ? new CareerState { careerId = id, level = 1, performance = 25 } : null; if (s.career != null && s.stage == "ifjuFelnott" && s.stats["jegy"] >= 4) s.career.level = 2; // good students start higher
            s.stats["lastDuty"] = st.time.day * 10 + 1; // no need to go in today
        }

        // ================= free will =================
        /// <summary>Can this person do this with this object?</summary>
        public Why Available(Sim s, ActionDef a, PlacedObject o)
        {
            if (!a.stages.Contains(s.stage)) return Why.No("Ehhez más életkor kell"); if (a.minSkill != 0 && s.skills[a.skill].level < a.minSkill) return Why.No(Db.T.SKILLS[a.skill] + " " + a.minSkill + ". szint kell");
            switch (a.id)
            {
                case "foetel": if (Home.Leftovers(this) == 0) return Why.No("Nincs maradék, főzni kell"); break;
                case "szed": case "hivas": if (o.state.bad) return Why.No("Megromlott, ki kell dobni"); break;
                case "elrak": if (o.state.bad) return Why.No("Megromlott, ki kell dobni"); if (!Home.HasFridge(this)) return Why.No("Nincs hűtő"); break;
                case "mosogatas": if (House.dishes <= 0) return Why.No("Minden edény tiszta"); break;
                case "ultetes": if (o.state.stage != 0) return Why.No("Már van benne növény"); break;
                case "ontozes": if (o.state.stage == 0) return Why.No("Előbb ültetni kell"); break;
                case "betakaritas": if (o.state.growth < 100) return Why.No(o.state.stage != 0 ? "Még nő (" + Js.Floor(o.state.growth) + "%)" : "Nincs benne növény"); break;
                case "hazifeladat": if (s.school == null || s.school.homework) return Why.No("Nincs házi feladat"); break;
                case "mise": if (st.outing == null) return Why.No("Ehhez templomba kell menni"); break;
                case "alvas": if (s.needs.energia > 92) return Why.No("Most nem álmos"); break;
            }
            return Why.Yes;
        }
        static readonly HashSet<string> NotForGuests = new HashSet<string> { "alvas", "szundi", "zuhanyzas", "furdes", "fozes", "ultetes", "betakaritas", "grillezes", "hazifeladat" }, Repeatable = new HashSet<string> { "wc", "nasi", "foetel", "szed", "elrak", "kidob", "posta", "alvas" }, ForCouples = new HashSet<string> { "flort", "csok", "t_puszi", "t_szeretlek", "t_kezfogas", "bok" };
        readonly double[] urge = new double[6]; readonly Dictionary<string, string> lastKey = new Dictionary<string, string>();
        string LastKey(string id) => lastKey.TryGetValue(id, out var k) ? k : lastKey[id] = "last_" + id;
        void Autonomy(Sim s)
        {
            bool member = IsMember(s), priest = Rules.IsPriest(s); double now = Now; if (member && (!st.settings.freeWill || !s.freeWill)) return; if (s.stats["blockedUntil"] > now) return; if (priest && PriestDay(s)) return;
            double minute = st.time.minute; bool night = minute >= 21.5 * 60 || minute < 6 * 60, outing = st.outing != null; var sc = new List<KeyValuePair<double, QueuedAction>>(); var N = s.needs; var here = Present; var lot = Lot;
            for (int i = 0; i < 6; i++) urge[i] = Math.Pow((100 - N[Names.Needs[i]]) / 100, 2.2) * 2.4 * Db.T.NEED_INFO[Names.Needs[i]].weight; double Urgency(string n) => urge[Array.IndexOf(Names.Needs, n)]; double minNeed = N.Lowest;
            if (!(priest && outing)) foreach (var o in lot.objects.Values)
                {
                    var od = Db.Obj[o.defId]; if (Taken(o.id, s, here) >= (od.id == "etel" ? o.state.portions ?? 1 : od.id == "tarsasjatek" ? 4 : od.slots?.Count ?? 1)) continue;
                    var c = Lots.Center(o); double dist = Js.Hypot(c.x - s.position.x, c.z - s.position.z); int oroom = RoomAt(c.x, c.z); bool busy = bath.Contains(oroom) && BathUser(oroom, s) != null; if (od.actions == null) continue;
                    foreach (var id in od.actions)
                    {
                        var a = Db.Action[id]; if (a.auto == null && id != "mosogatas") continue; if (!member && NotForGuests.Contains(id)) continue; if (!Available(s, a, o).ok) continue; if (a.cost != 0 && st.money < a.cost && id != "nasi") continue;
                        double v = a.auto ?? -4, hours = a.dur / 60; for (int i = 0; i < 6; i++) { var n = Names.Needs[i]; double amt = (a.advert != null ? a.advert[n] : 0) + (a.gains != null ? a.gains[n] : 0) * hours; if (amt > 0) v += Math.Min(amt, 100 - N[n]) * urge[i]; else v += amt * 0.06; }
                        if (id == "alvas") { if (night) v += N.energia < 82 ? 38 : 0; else if (N.energia > 28) continue; } else if (night && N.energia < 60 && minNeed > 20) v -= 25;
                        switch (id)
                        {
                            case "mosogatas": if (House.dishes < 5) continue; v += House.dishes * 0.9 + 4; break;
                            case "ontozes": if (o.state.water > 45) continue; v += 12; break;
                            case "betakaritas": v += 18; break;
                            case "ultetes": if (!s.traits.Contains("termeszet") && s.favorites.hobby != "kerteszkedes") continue; v += 6; break;
                            case "hazifeladat": v += minNeed > 25 ? 22 : 0; break;
                            case "fozes": case "grillezes": { if (Home.HasGoodDish(this)) continue; int n = House.memberIds.Count; v += Home.Leftovers(this) >= n ? -20 : n > 1 ? 6 : 0; break; }
                            case "foetel": if (Home.HasGoodDish(this)) v -= 12; break;
                            case "szed": if (N.ehseg > 72) continue; v += 12; break;
                            case "elrak": if (!member || now - (o.state.born ?? 0) < 110 || here.Any(p => p.queue.Any(x => x.actionId == "szed"))) continue; v += 24; break;
                            case "kidob": if (!member || !o.state.bad) continue; v += 28; break;
                            case "posta": if (!member || Home.Waiting(this).Count == 0) continue; v += 14; break;
                        }
                        if (Db.Together.Contains(id) && here.Any(p => p != s && p.Now?.phase == "do" && p.Now.actionId == id && p.Now.targetObjectId == o.id)) v += 6; if (id == "wc" && N.mosdo > 65) continue; if (a.skill != null && a.skill == s.favorites.hobby) v += 9;
                        foreach (var t in s.traits) if (Db.Trait[t]?.likes?.Contains(id) == true) v += 7; if ((od.outdoor || oroom == 0) && night) v -= 14; double last = s.stats[LastKey(id)]; if (last != 0 && now - last < 240 && !Repeatable.Contains(id)) v -= 9;
                        if (busy) { if (N.mosdo > 25 || id != "wc") continue; v -= 8; } if (outing && od.cat == "Hit") v += id == "mise" && here.Any(p => p.Now?.actionId == "liturgia") ? 24 : 11; v -= dist * 0.35; v += Js.Random() * 5;
                        sc.Add(new KeyValuePair<double, QueuedAction>(v, Make(id, true, new QueuedAction { targetObjectId = o.id })));
                    }
                }
            bool asleepHour = night && N.energia < 75;
            foreach (var t in here)
            {
                if (t == s) continue; double dist = Dist(t, s);
                if (t.stage == "ujszulott")
                {
                    if (!Rules.CanCare(s) || !member) continue; if (here.Any(x => x != s && x.queue.Any(q => q.targetSimId == t.id))) continue;
                    void Cry(string id, string need) { if (t.needs[need] < 45) sc.Add(new KeyValuePair<double, QueuedAction>(26 + (50 - t.needs[need]) * 1.1 - dist * 0.3, Make(id, true, new QueuedAction { targetSimId = t.id }))); }
                    Cry("etetes", "ehseg"); Cry("pelenkazas", "mosdo"); if (!t.asleep) { Cry("ringatas", "tarsasag"); Cry("jatek_babaval", "szorakozas"); } continue;
                }
                var now0 = t.Now?.actionId; if (IsBath(t.position.x, t.position.z) || t.asleep || asleepHour || now0 == "zuhanyzas" || now0 == "wc" || now0 == "furdes") continue;
                foreach (var d in Db.Social.Values)
                {
                    bool romantic = s.partnerId == t.id && ForCouples.Contains(d.id) && !outing; if (d.auto == null && !romantic) continue; if (!SocialAllowed(s, t, d).ok) continue;
                    double v = (d.auto ?? 0) + Math.Min(d.social, 100 - N.tarsasag) * Urgency("tarsasag") + (d.fun != 0 ? Math.Min(d.fun, 100 - N.szorakozas) * Urgency("szorakozas") : 0) - dist * 0.35 + Js.Random() * 6; if (!member) v += 6; if (d.likes != null && d.likes.Any(l => s.traits.Contains(l) || s.favorites.hobby == l)) v += 4;
                    foreach (var tr in s.traits) if (Db.Trait[tr]?.likes?.Contains(d.id) == true) v += 4; double last = s.stats[LastKey(d.id)]; if (last != 0 && now - last < 300) v -= 7; if (outing) v += d.group == "Hit" ? 4 : d.group == "Vicces" || d.group == "Vitás" ? -30 : -7;
                    sc.Add(new KeyValuePair<double, QueuedAction>(v, Make(d.id, true, new QueuedAction { targetSimId = t.id })));
                }
            }
            Js.Sort(sc, (a, b) => b.Key - a.Key);
            // from the best ones, takes the first that can be reached
            for (int i = 0; i < sc.Count && i < 6; i++)
            {
                if (sc[i].Key < 3) break; var q = sc[i].Value; var from = From(s); var g = Goals(s, q); if (g.Contains(from) || nav.Path(nav.Free(from) ? from : nav.NearestFree(from), g) != null) { s.stats[LastKey(q.actionId)] = now; s.queue.Add(q); return; }
            }
            if (Js.Random() < 0.25 && s.seat == null) { int x = Js.Floor(s.position.x) + Js.Floor(Js.Random() * 7) - 3, z = Js.Floor(s.position.z) + Js.Floor(Js.Random() * 7) - 3; if (nav.Free(x, z) && !Held(x, z, s) && !IsBath(x + 0.5, z + 0.5)) s.queue.Add(Make("odamegy", true, new QueuedAction { cell = new Cell(x, z) })); }
        }
    }
}
