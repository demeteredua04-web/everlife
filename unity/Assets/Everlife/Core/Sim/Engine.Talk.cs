using System;
using System.Collections.Generic;
using System.Linq;

namespace Everlife.Core
{
    // People with each other: conversations, hugs, falling in love, moving in.
    public sealed partial class Engine
    {
        static readonly string[][] Liturgy = {
            new[] { "Az Atyának, és a Fiúnak, és a Szentléleknek nevében.", "Ámen." }, new[] { "Békesség mindnyájatoknak!", "És a te lelkednek." }, new[] { "Imádkozzunk békességben!", "Uram, irgalmazz!" }, new[] { "Imádkozzunk a betegekért és az úton levőkért!", "Uram, irgalmazz!" },
            new[] { "Emeljük fel szívünket!", "Felemeltük az Úrhoz." }, new[] { "Adjunk hálát az Úrnak!", "Méltó és igazságos." }, new[] { "Szeressétek egymást!", "Ámen." }, new[] { "Imádkozzunk a családjainkért!", "Uram, irgalmazz!" }, new[] { "Az Úr áldása legyen veletek!", "Ámen." }, new[] { "Menjetek békével!", "Istennek legyen hála!" } };

        static bool Kid(Sim x) => x.stage == "ovodas" || x.stage == "kisiskolas";
        public Why SocialAllowed(Sim a, Sim b, SocialDef d)
        {
            if (!d.babyOnly && b.stage != "ujszulott")
            {
                if (d.grown && (Kid(a) || Kid(b))) return Why.No(); if (d.kidOnly && b.stage != "kisiskolas" && b.stage != "kamasz") return Why.No(); if (d.priestOnly && !Rules.IsPriest(b)) return Why.No();
                if ((Rules.IsPriest(a) || Rules.IsPriest(b)) && (d.romantic || d.partnerOnly || d.special == "koltozz" || d.special == "templom" || d.group == "Vitás")) return Why.No(); if (d.special == "templom" && st.outing != null) return Why.No();
            }
            if (d.babyOnly) return b.stage == "ujszulott" && Rules.CanCare(a) ? Why.Yes : Why.No(); if (b.stage == "ujszulott") return Why.No();
            if (d.familyOnly && !(IsMember(a) && IsMember(b) && !Rules.IsAdult(b))) return Why.No(); if (d.id == "kozos_jatek" && Rules.IsAdult(a) && Rules.IsAdult(b)) return Why.No(); if (d.romantic && !Rules.CanRomance(st, a.id, b.id)) return Why.No();
            if (d.partnerOnly && a.partnerId != b.id) return Why.No(); if (d.notPartner && a.partnerId == b.id) return Why.No(); if (d.special == "koltozz" && (IsMember(b) || !IsMember(a))) return Why.No();
            var r = Rules.Rel(st, a.id, b.id); if (d.minF != 0 && r.friendship < d.minF) return Why.No(d.minF + " barátság kell"); if (d.minR != 0 && r.romance < d.minR) return Why.No(d.minR + " vonzalom kell");
            if (d.special == "par" && (a.partnerId != null || b.partnerId != null)) return Why.No("Valamelyiküknek már van párja"); bool full = House.memberIds.Count >= MaxFamily; if (d.special == "koltozz" && full) return Why.No("Betelt a ház (10 fő)");
            if (d.special == "gyerek") { if (full) return Why.No("Betelt a ház (10 fő)"); if (a.pregnancy != null || b.pregnancy != null) return Why.No("Már úton van a baba"); if (!Rules.CanBiologicalChild(a, b)) return Why.No("Az örökbefogadás a Család menüben érhető el"); if (!IsMember(a) || !IsMember(b)) return Why.No("Előbb költözzetek össze"); }
            return Why.Yes;
        }
        static void Enjoy(Sim x, SocialDef d, double k) { x.needs.tarsasag = Js.Clamp(x.needs.tarsasag + d.social * k, 0, 100); if (d.fun != 0) x.needs.szorakozas = Js.Clamp(x.needs.szorakozas + d.fun * k, 0, 100); }
        void PerformSocial(Sim s, QueuedAction q, double dt, SocialDef d)
        {
            var t = st.sims[q.targetSimId]; if (t == null || t.location != "home") { Cancel(s, q.id); return; } if (Dist(t, s) > 2.2) { q.phase = "walk"; q.progress = 0; if (++q.tries > 5) Cancel(s, q.id); return; }
            if (s.seat == null) Face(s, t.position.x, t.position.z); var w = t.Now; bool waits = w?.actionId == "varakozik"; if (waits) { w.progress = 0; if (t.seat == null) Face(t, s.position.x, s.position.z); }
            double k = dt / d.dur; Enjoy(s, d, k); Enjoy(t, d, k); var N = t.needs;
            if (d.id == "etetes") N.ehseg = Js.Clamp(N.ehseg + 95 * k, 0, 100); if (d.id == "pelenkazas") { N.mosdo = Js.Clamp(N.mosdo + 100 * k, 0, 100); N.higienia = Js.Clamp(N.higienia + 100 * k, 0, 100); } if (d.id == "ringatas") N.energia = Js.Clamp(N.energia + 12 * k, 0, 100);
            if (q.progress < d.dur) return; s.queue.RemoveAt(0); if (waits) t.queue.RemoveAt(0); SocialDone(s, t, d, q.bad);
        }
        void SocialDone(Sim s, Sim t, SocialDef d, bool bad)
        {
            double m = 1, rm = 1; foreach (var x in s.traits) m *= Db.Trait[x]?.social ?? 1; m *= 1 + s.skills["karizma"].level * 0.05; foreach (var x in s.traits) rm *= Db.Trait[x]?.romance ?? 1; foreach (var x in t.traits) rm *= Db.Trait[x]?.romance ?? 1;
            if (d.likes != null && d.likes.Any(l => t.traits.Contains(l) || t.favorites.hobby == l)) m *= 1.4;
            if (bad) { Rules.ChangeRel(st, s.id, t.id, -2, d.romantic ? -2 : 0); Note(t.firstName + " most nem volt vevő erre.", "info", t.id); } else Rules.ChangeRel(st, s.id, t.id, d.friend > 0 ? d.friend * m : d.friend, d.romance * (d.romance > 0 ? rm : 1));
            if (d.mood != null && !bad)
            {
                Rules.AddMoodlet(t, Now, d.mood); if (d.priestOnly || Is(d.id, "oleles", "csok", "vita", "t_puszi", "t_szeretlek", "t_hit", "t_ima", "t_bocsanat")) Rules.AddMoodlet(s, Now, d.mood, d.priestOnly || Is(d.id, "vita", "t_hit", "t_ima") ? null : string.Concat(d.label.Where(c => "!?„”".IndexOf(c) < 0)) + ": " + t.firstName);
            }
            if (Rules.AddXp(s, "karizma", d.dur * 1.2) > 0) LevelUp(s, "karizma"); if (d.special != null && !bad) SocialSpecial(s, t, d.special); Aspirations(s);
        }
        public struct Said { public string simId, text; }
        /// <summary>Who says what right now, for the speech bubbles.</summary>
        public List<Said> Speech()
        {
            var r = new List<Said>(); var here = Present;
            void Line(string id, int seed, bool bad, double p, Sim a, Sim b) { var l = Db.Lines(id, seed, b.firstName, bad); if (l.Count == 0) return; int i = Math.Min(l.Count - 1, Js.Floor(p / Db.Social[id].dur * l.Count)); r.Add(new Said { simId = i % 2 != 0 ? b.id : a.id, text = l[i] }); }
            foreach (var s in here) { var q = s.Now; if (q == null || q.phase != "do" || q.targetSimId == null || Db.Social[q.actionId]?.talks == null) continue; Line(q.actionId, q.seed ?? 0, q.bad, q.progress, s, st.sims[q.targetSimId]); }
            foreach (var c in chats) { Sim a = st.sims[c.a], b = st.sims[c.b]; if (a != null && b != null && !(c.wait > 0)) Line(c.id, c.seed, c.bad, c.p, a, b); }
            var pr = here.Find(s => s.Now?.actionId == "liturgia" && s.Now.phase == "do");
            if (pr != null) { double p = pr.Now.progress; var L = Liturgy[Math.Min(Liturgy.Length - 1, Js.Floor(p / 5))]; if (p % 5 < 3.4) r.Add(new Said { simId = pr.id, text = L[0] }); else foreach (var s in here) if (s.Now?.actionId == "mise" && s.Now.phase == "do") r.Add(new Said { simId = s.id, text = L[1] }); }
            return r;
        }

        // ================= talking while doing something else =================
        public Chat ChatOf(string id) { foreach (var c in chats) if (c.a == id || c.b == id) return c; return null; }
        /// <summary>The person they are talking to.</summary>
        public Sim Partner(string id) { var c = ChatOf(id); return c != null ? st.sims[c.a == id ? c.b : c.a] : null; }
        /// <summary>No talking through walls: same room (or both outside) and close enough.</summary>
        public bool Hears(Sim a, Sim b, double d = 5.5) => a.location == "home" && b.location == "home" && RoomAt(a.position.x, a.position.z) == RoomAt(b.position.x, b.position.z) && Dist(a, b) <= d;
        public bool CanTalk(Sim s) { var q = s.Now; return !s.asleep && s.stage != "ujszulott" && s.location == "home" && !(q?.phase == "do" && Silent.Contains(q.actionId)); }
        bool Refuses(Sim s, Sim t, SocialDef so) => !so.babyOnly && so.friend > 0 && (string.IsNullOrEmpty(so.special) || so.special == "templom") && so.group != "Hit" && Js.Random() < Js.Clamp(0.2 - Rules.Mood(t, Now) / 400 - Rules.Rel(st, s.id, t.id).friendship / 300 + (so.romantic ? 0.05 : 0), 0.02, 0.3);
        bool StandUp(Sim t) { if (t.asleep || (t.Now != null && !t.Now.auto)) return false; t.queue = t.queue.Where(x => !x.auto).ToList(); LeaveSeat(t); return true; }
        void Say(Sim s, Sim t, SocialDef d, bool auto)
        {
            var c = new Chat { a = s.id, b = t.id, id = d.id, auto = auto }; c.seed = Js.Floor(Js.Random() * 1000); c.bad = Refuses(s, t, d);
            if (ChatOf(s.id) != null || ChatOf(t.id) != null)
            {
                if (auto) return; chats.RemoveAll(x => x.auto && (x.a == s.id || x.b == s.id || x.a == t.id || x.b == t.id)); // the player's request comes before small talk
                if (ChatOf(s.id) != null || ChatOf(t.id) != null) { if (chatQ.Count < 8) chatQ.Add(c); return; }
            }
            chats.Add(c);
        }
        void StepChats(double dt)
        {
            if (chats.Count > 0) foreach (var c in chats.ToArray())
                {
                    Sim a = st.sims[c.a], b = st.sims[c.b]; var d = Db.Social[c.id]; if (a == null || b == null || d == null || !CanTalk(a) || !CanTalk(b)) { chats.Remove(c); continue; } bool near = Hears(a, b, 6.5);
                    if ((!near || Dist(a, b) > 2.6) && a.queue.Count == 0 && a.seat == null && a.idle < 90) { var s = Spot(CellOf(b), a); if (Js.Hypot(s.x + 0.5 - a.position.x, s.z + 0.5 - a.position.z) > 0.8) a.queue.Add(Make("odamegy", true, new QueuedAction { cell = s })); }
                    if (!near) { if ((c.wait += dt) > 14) chats.Remove(c); continue; } c.wait = 0; c.p += dt; double k = dt / d.dur;
                    Enjoy(a, d, k); if (a.seat == null && a.queue.Count == 0) Face(a, b.position.x, b.position.z); Enjoy(b, d, k); if (b.seat == null && b.queue.Count == 0) Face(b, a.position.x, a.position.z);
                    if (c.p >= d.dur) { chats.Remove(c); SocialDone(a, b, d, c.bad); }
                }
            if (chatQ.Count > 0) { int i = chatQ.FindIndex(c => ChatOf(c.a) == null && ChatOf(c.b) == null); if (i >= 0) { chats.Add(chatQ[i]); chatQ.RemoveAt(i); } }
            // while eating, sitting, cooking or walking they start chatting on their own, too
            if ((chatT += dt) < 4) return; chatT = 0; if (!st.settings.freeWill) return; var here = Present;
            foreach (var s in here)
            {
                var q = s.Now; if (q == null || !s.freeWill || Rules.IsPriest(s) || ChatOf(s.id) != null || !CanTalk(s) || Js.Random() > (q.actionId == "eves" ? 0.6 : 0.3)) continue;
                var o = here.Where(x => x != s && !Rules.IsPriest(x) && ChatOf(x.id) == null && CanTalk(x) && Hears(s, x, 4)).ToList(); if (o.Count == 0) continue; var t = Js.Pick(o);
                var l = Db.Social.Values.Where(d => d.Verbal && (d.auto ?? -1) >= 0 && string.IsNullOrEmpty(d.special) && SocialAllowed(s, t, d).ok && (st.outing == null || d.group == "Hit" || d.group == "Beszélgetés")).ToList(); if (l.Count > 0) Say(s, t, Js.Pick(l), true);
            }
        }
        /// <summary>Automatic lamps: on while someone awake is in the room, off when everyone has left.</summary>
        void AutoLights()
        {
            bool ch = false; List<Sim> here = null;
            foreach (var o in Lot.objects.Values)
            {
                if (!o.state.auto || Db.Obj[o.defId]?.light == null) continue; here = here ?? Present; var c = Lots.Center(o); int r = RoomAt(c.x, c.z); bool on = false;
                foreach (var s in here) if (!s.asleep && RoomAt(s.position.x, s.position.z) == r && (r > 0 || Js.Hypot(s.position.x - c.x, s.position.z - c.z) < 6)) { on = true; break; } if (o.state.off == on) { o.state.off = !on; ch = true; }
            }
            if (ch) OnLights();
        }
        void SocialSpecial(Sim s, Sim t, string sp)
        {
            void Both(string id, double v, string why, double h) { Rules.AddMoodlet(s, Now, id, v, h, why); Rules.AddMoodlet(t, Now, id, v, h, why); }
            if (sp == "templom") OnChurch(s, t);
            if (sp == "par") { s.partnerId = t.id; t.partnerId = s.id; Both("szerelem", 20, "Szerelmes", 48); Note(s.firstName + " és " + t.firstName + " egy pár lett!", "csalad", s.id); }
            if (sp == "szakitas") { s.partnerId = t.partnerId = null; Both("szakitas", -18, "Szakítás után van", 36); Note(s.firstName + " és " + t.firstName + " szakított.", "rossz", s.id); }
            if (sp == "koltozz") { st.visitors = st.visitors.Where(v => v.simId != t.id).ToList(); House.memberIds.Add(t.id); ClearQueue(t); Note(t.firstName + " beköltözött!", "csalad", t.id); OnChange(); }
            if (sp == "gyerek")
            {
                var mum = s.appearance.baseBody == "female" ? s : t; var dad = mum == s ? t : s; int days = st.settings.pregnancyDays;
                if (Js.Random() < 0.75) { mum.pregnancy = new Pregnancy { daysLeft = days, otherParentId = dad.id }; Rules.AddMoodlet(mum, Now, "babavaras", 15, 48, "Babát vár"); Rules.AddMoodlet(dad, Now, "babavaras", 15, 48, "Babát várnak"); Note(mum.firstName + " babát vár! " + days + " nap múlva érkezik.", "csalad", mum.id); }
                else Note("Most nem jött össze a baba, próbáljátok újra később.", "info", s.id);
            }
        }
    }
}
