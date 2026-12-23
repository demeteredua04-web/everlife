using System;
using System.Collections.Generic;
using System.Linq;
using Everlife.Core;
using static Everlife.Game.Kit;

namespace Everlife.Game
{
    /// <summary>A panel at the side of the screen, with a title and a close button. Body is written again by Draw.</summary>
    public abstract class Panel
    {
        protected readonly App app; public readonly Ui View, Body = El("div.panel-b");
        protected Panel(App a, Ui title) { app = a; View = El("aside.panel", El("header", title, Btn(Icon("close"), () => { app.ClosePanel(); app.Refresh(); }, "round ghost", false, "Bezárás")), Body); }
        /// <summary>Redrawn about once a second while open.</summary>
        public virtual bool Live => false;
        /// <summary>The view keeps the scroll position.</summary>
        internal void Redraw() { Body.Clear(); Draw(Body); }
        protected abstract void Draw(Ui b);
        /// <summary>Redraws a live panel; the others stay as they are until opened again.</summary>
        protected void Again() { if (Live) Redraw(); }
    }

    /// <summary>Letters, bills, cards.</summary>
    public sealed class MailPanel : Panel
    {
        static string Name(string kind) => kind == "level" ? "Levél" : kind == "szamla" ? "Számla" : kind == "kepeslap" ? "Képeslap" : "Ajándék";
        internal MailPanel(App a) : base(a, El("h2", "Posta")) { }
        public void Pay(Mail m) { if (Home.PayBill(app.E, m)) { app.Game.Beep(Sounds.Good); app.Toast("A számla befizetve."); } else app.Toast("Nincs rá elég krajcár."); Again(); app.Refresh(); }
        public void Thank(Mail m) { Home.TakeGift(app.E, m); app.Game.Beep(Sounds.Good); Again(); app.Refresh(); }
        protected override void Draw(Ui b)
        {
            var l = (app.St.mail ?? new List<Mail>()).Where(m => m.read).ToList(); int w = Home.Waiting(app.E).Count; if (w > 0) b.Add(El("p.note", "Még " + w + " küldemény vár a postaládában.")); if (l.Count == 0) b.Add(El("p.hint", "Most nincs levél. A postás reggel kilenc körül jár."));
            foreach (var m in l)
            {
                bool bill = m.kind == "szamla", open = bill && !m.done; string sum = Js.Fmt(m.amount ?? 0) + " krajcár";
                b.Add(El("article.mail " + m.kind + (m.done && bill ? " done" : ""), El("small", Name(m.kind) + ", " + m.day + ". nap"), El("b", m.title), El("p", m.text), El("small", "Feladó: " + m.from),
                    bill ? El("div.row", El("b.grow", sum), open ? Btn("Befizetés", () => Pay(m), "primary small") : El("small", "Befizetve")) : m.kind == "ajandek" ? (m.done ? El("small", "Átvéve") : Btn("Köszönjük! +" + sum, () => Thank(m), "primary small")) : null, open ? El("small", "Határidő: " + m.due + ". nap") : null));
            }
        }
    }

    /// <summary>Everything about one person, on tabs: state, relationships, work or school, skills, personality.</summary>
    public sealed class SimPanel : Panel
    {
        public readonly Sim Sim; readonly bool member; readonly Sim me; public readonly List<(string id, string name)> Tabs = new List<(string, string)>(); public string Tab => app.SimTab; public override bool Live => true;
        static Ui Head(App a, Sim s) => El("div.sim-h", Img(Picture.Of(s)), El("div", El("h2", s.FullName), El("small", Db.T.STAGE_INFO[s.stage].name + (a.E.IsMember(s) ? "" : ", vendég"))));
        internal SimPanel(App a, Sim s) : base(a, Head(a, s))
        {
            Sim = s; member = a.E.IsMember(s); me = a.Sel; Tabs.Add(("allapot", "Állapot")); Tabs.Add(("kapcsolat", "Kapcsolatok")); if (member && s.stage != "ujszulott") { Tabs.Add(("munka", s.school != null && s.career == null && s.stage != "kamasz" ? "Iskola" : "Munka")); Tabs.Add(("kepesseg", "Képességek")); } Tabs.Add(("szemelyiseg", "Személyiség"));
            if (!Tabs.Any(t => t.id == a.SimTab)) a.SimTab = "allapot";
        }
        public void SetTab(string id) { app.SimTab = id; Redraw(); }
        public void Control() { app.Game.Select(Sim.id); app.ShowSim(Sim); }
        public void Cancel(string queueId) { app.E.Cancel(Sim, queueId); Redraw(); }
        protected override void Draw(Ui b)
        {
            var s = Sim; double now = app.E.Now, m = Rules.Mood(s, now); string c = Rules.MoodColor(m);
            b.Add(El("div.moodline", new Ui(UiKind.Badge, "span", "hh") { Icon = Icons.Heart, Size = 34, Color = Rules.MoodHex(c) }, El("div", El("b", Rules.MoodName(c)), El("small", app.E.Describe(s))), El("b.num", R(m))));
            if (me != null && me != s && me.location == "home" && s.location == "home" && me.stage != "ujszulott") b.Add(Btn(Of(Icon("chat"), s.stage == "ujszulott" ? me.firstName + " gondoskodjon róla" : me.firstName + " lépjen kapcsolatba vele"), () => PersonMenu.Open(app, s), "primary wide"));
            if (member && me != s) b.Add(Btn("Őt irányítom", Control, "wide")); b.Add(El("div.tabs", Tabs.Select(t => Key("", t.id == app.SimTab, () => SetTab(t.id), t.name))));
            switch (app.SimTab) { case "allapot": State(b, now); break; case "kapcsolat": Relations(b); break; case "munka": Job(b); break; case "kepesseg": Skills(b); break; case "szemelyiseg": Personality(b); break; }
        }
        static string LabelOf(string id) => Db.Action[id]?.label ?? Db.Social[id].label;
        void State(Ui b, double now)
        {
            var s = Sim; var q = s.queue.Where(x => x.actionId != "varakozik" && member).ToList(); var set = app.St.settings;
            if (q.Count > 0)
            {
                var cur = q[0]; string u = Db.Action[cur.actionId]?.until; double dur = cur.dur ?? Db.Action[cur.actionId]?.dur ?? Db.Social[cur.actionId].dur;
                b.Add(El("h3", "Mit csinál?"), cur.phase == "do" ? Bar(!string.IsNullOrEmpty(u) ? s.needs[u] : Math.Min(100, cur.progress / Math.Max(1, dur) * 100), Theme.Leaf) : El("span"),
                    El("div.queue", q.Select(x => { var k = Key(x.auto ? "auto" : "", false, () => Cancel(x.id), LabelOf(x.actionId), Icon("close", 14)); k.Title = "Koppints a törléshez"; k.Label = "Törlés: " + LabelOf(x.actionId); return k; })));
            }
            b.Add(El("h3", "Igények"), Names.Needs.Select(n => El("div.line", Icon(Db.T.NEED_INFO[n].icon, 20), El("span", Db.T.NEED_INFO[n].name), Bar(s.needs[n]), El("small", R(s.needs[n])))), El("h3", "Miért ilyen a kedve?"));
            var l = Rules.MoodReasons(s, now); b.Add(El("ul.reasons", l.Count > 0 ? l.Select(x => El(x.value > 0 ? "li.up" : "li.down", El("b", (x.value > 0 ? "+" : "−") + N(Math.Abs(x.value))), x.text)) : (object)El("li", "Semmi különös, átlagos nap.")));
            if (s.pregnancy != null) b.Add(El("p.note", "Babát vár: még " + s.pregnancy.daysLeft + " nap.")); if (!member) return;
            b.Add(El("p.hint", set.aging && s.agingEnabled ? "Ebben az életszakaszban " + s.daysInStage + "/" + set.stageDays[s.stage] + " nap telt el." : "Az öregedése ki van kapcsolva."), s.stage != "ujszulott" ? Switch("Szabad akarat", s.freeWill, v => s.freeWill = v, "Magától is ellátja magát") : El("span"));
        }
        void Relations(Ui b)
        {
            var s = Sim; var st = app.St; var l = st.sims.Values.Where(x => x.id != s.id && (st.relationships.Has(Rules.RelKey(s.id, x.id)) || Rules.Kinship(st, s.id, x.id) != null)).ToList(); if (l.Count == 0) b.Add(El("p.hint", "Még nem ismer senkit. A telefonasztalkáról vendéget hívhatsz."));
            foreach (var x in Js.Sort(l, (p, q) => Rules.Rel(st, s.id, q.id).friendship - Rules.Rel(st, s.id, p.id).friendship))
            {
                var r = Rules.Rel(st, s.id, x.id); double f = r.friendship;
                b.Add(El("div.relrow", Img(Picture.Of(x)), El("div", El("b", x.FullName), El("small", Rules.Kinship(st, s.id, x.id) ?? (f >= 60 ? "Jó barát" : f >= 25 ? "Barát" : f < -15 ? "Haragosok" : "Ismerős")), El("div.line2", El("small", "Barátság"), Bar((f + 100) / 2, f < 0 ? Theme.Bad : Theme.Leaf), El("small", R(f))),
                    r.romance > 0 ? El("div.line2", El("small", "Vonzalom"), Bar(r.romance, "#dc6f93"), El("small", R(r.romance))) : null)));
            }
        }
        void Job(Ui b)
        {
            var s = Sim; double mult = app.St.settings.moneyMult; bool kid = s.stage == "ovodas";
            if (s.school != null) b.Add(El("h3", kid ? "Óvoda" : "Iskola"), El("p", kid ? "Hétköznap 8–12 óráig óvodában van." : "Hétköznap 8–14 óráig tanul."), !kid ? El("div.line", El("span", "Átlag: " + s.school.grade), Bar(s.school.performance), El("small", s.school.homework ? "házi kész" : "házi hátra van")) : El("span"), !kid ? El("p.hint", "A házi feladatot számítógépes asztalnál vagy sakkasztalnál írhatja meg.") : El("span"));
            if (s.career != null)
            {
                var c = s.career; var d = Db.Career[c.careerId]; string Day(int x) => Clock.Weekdays[x].Substring(0, x == 3 || x == 2 || x == 5 ? 3 : 1);
                b.Add(El("h3", d.name), El("p", El("b", d.titles[c.level - 1]), " (" + c.level + "/" + d.titles.Count + ". szint)"), El("div.line", El("span", "Teljesítmény"), Bar(c.performance, Theme.Leaf), El("small", R(c.performance) + "%")),
                    El("dl.dl", El("dt", "Munkaidő"), El("dd", N(d.start) + "–" + N(d.end) + " óra"), El("dt", "Munkanapok"), El("dd", string.Join(", ", d.days.Select(Day))), El("dt", "Napi fizetés"), El("dd", Js.Fmt(Rules.WagePerHour(c.careerId, c.level) * More.ShiftHours(c.careerId) * mult) + " krajcár"), El("dt", "Fontos képesség"), El("dd", Db.T.SKILLS[d.skill])),
                    El("p.hint", "Jókedvűen és ügyesen dolgozva gyorsabban lép előre. Munkaidőben magától elindul."), Btn("Felmondás", () => app.Confirm("Biztosan felmond?", "Az eddig elért szintje elvész.", "Felmond", () => { app.E.SetCareer(s, null); if (app.Panel != null && app.Panel.Live) app.Panel.Redraw(); }), "ghost wide")); return;
            }
            var l = Db.T.CAREERS.Where(c => c.stages.Contains(s.stage)).ToList(); if (l.Count > 0) b.Add(El("h3", "Állásajánlatok"), l.Select(c => El("div.job", El("div", El("b", c.name), El("small", N(c.start) + "–" + N(c.end) + " óra, heti " + c.days.Count + " nap, " + Db.T.SKILLS[c.skill].ToLowerInvariant()), El("small", "Napi " + Js.Fmt(c.wage * (c.end - c.start) * mult) + " krajcár")), Btn("Elvállalja", () => TakeJob(c), "small primary"))));
            if (s.stage == "idos") b.Add(El("p.hint", "Munka nélkül naponta kis nyugdíjat kap."));
        }
        public void TakeJob(CareerDef c) { app.E.SetCareer(Sim, c.id); app.Toast(Sim.firstName + " új munkája: " + c.titles[0] + " (" + c.name + ").", "jo", Sim.id); Redraw(); }
        void Skills(Ui b)
        {
            b.Add(El("p.hint", "A képességek használattal fejlődnek. Magasabb szinten több pénzt hoznak."));
            foreach (var k in Db.T.SKILLS) { var v = Sim.skills[k.Key]; int level = v?.level ?? 0; b.Add(El("div.line", El("span", k.Value + (Sim.favorites.hobby == k.Key ? " (kedvenc)" : "")), Bar(level >= 10 ? 100 : (v?.xp ?? 0) / Rules.XpForLevel(level) * 100, Theme.Leaf), El("small", level + ". szint"))); }
        }
        void Personality(Ui b)
        {
            var s = Sim; var a = Db.T.ASPIRATIONS.Find(x => x.id == s.aspiration); var f = s.favorites;
            b.Add(El("h3", "Jellemvonások"), s.traits.Select(t => El("div.trait", El("b", Db.Trait[t]?.name), El("small", Db.Trait[t]?.desc))), El("h3", "Életcél"), El("div.trait", El("b", a.name + (s.aspirationDone ? ": elérte!" : "")), El("small", a.desc + ". Jutalom: " + Js.Fmt(a.reward * app.St.settings.moneyMult) + " krajcár."), Bar(s.aspirationDone ? 100 : app.E.AspirationProgress(s) / a.target * 100, Theme.Sun)), El("h3", "Kedvencek"),
                El("dl.dl", El("dt", "Szín"), El("dd", f.color), El("dt", "Étel"), El("dd", f.food), El("dt", "Zene"), El("dd", f.music), El("dt", "Hobbi"), El("dd", Db.T.SKILLS[f.hobby]), El("dt", "Nem szereti"), El("dd", f.dislike)));
        }
    }

    /// <summary>The household: editing, age, moving out, new members, those remembered, family tree.</summary>
    public sealed class FamilyPanel : Panel
    {
        internal FamilyPanel(App a) : base(a, El("h2", a.E.House.name + " család")) { }
        protected override void Draw(Ui b)
        {
            var e = app.E; var st = app.St; var ms = e.Members; b.Add(El("p.hint", ms.Count + "/10 fő. Koppints a képre a részletekért."));
            foreach (var s in ms)
            {
                var pic = Key("imgb", false, () => { app.Game.Select(s.id); app.ShowSim(s); }, Img(Picture.Of(s))); pic.Label = "Részletek";
                b.Add(El("div.relrow", pic, El("div", El("b", s.FullName), El("small", Db.T.STAGE_INFO[s.stage].name + ", " + s.daysInStage + "/" + st.settings.stageDays[s.stage] + " nap"), El("div.row wrap", Btn("Szerkesztés", () => Edit(app, s), "small"), Btn("Életszakasz", () => StageMenu.Open(app, s), "small"), ms.Count > 1 ? Btn("Elköltözik", () => app.Confirm(s.firstName + " elköltözik?", "Szomszéd lesz belőle: később vendégként visszahívhatod.", "Elköltözik", () => MoveOut(app, s)), "small ghost") : null))));
            }
            if (ms.Count < 10) b.Add(El("h3", "Bővül a család"), Btn(Of(Icon("plus"), "Új családtag tervezése"), () => { string body = Js.Random() < 0.5 ? "female" : "male"; Edit(app, Create.NewSim(body, "ifjuFelnott", e.House.name), true); }, "primary wide"), Btn(Of(Icon("heart"), "Örökbefogadás (kisbaba)"), () => Adopt(app), "wide"));
            if (st.memorial.Count > 0) b.Add(El("h3", "Emlékezünk rájuk"), st.memorial.Select(m => El("p", m.name + ", " + m.day + ". nap"))); b.Add(El("h3", "Családfa"), Tree(app));
        }
        static void MoveOut(App app, Sim s)
        {
            var e = app.E; if (!e.Members.Any(m => m != s && Rules.CanCare(m))) { app.Toast("Kell itthon legalább egy kamasz vagy felnőtt."); return; } if (s.stage == "ujszulott") { app.Toast("Egy kisbaba nem költözhet el egyedül."); return; }
            e.RemoveMember(s.id); if (app.Game.Selected == s.id) app.Game.Select(e.Members[0].id); app.FacesStale = true; app.Open(new FamilyPanel(app));
        }
        /// <summary>Couples together, their children under them.</summary>
        public static Ui Tree(App app)
        {
            var S = app.St.sims; var ids = app.E.Members; var seen = new HashSet<string>(); var o = new List<Ui>();
            Ui Node(Sim s)
            {
                seen.Add(s.id); var p = !string.IsNullOrEmpty(s.partnerId) && !seen.Contains(s.partnerId) ? S[s.partnerId] : null; if (p != null) seen.Add(p.id); var kids = S.Values.Where(k => (k.parentIds.Contains(s.id) || (p != null && k.parentIds.Contains(p.id))) && !seen.Contains(k.id)).ToList();
                return El("li", El("span", s.firstName + (p != null ? " + " + p.firstName : "")), kids.Count > 0 ? El("ul", kids.Select(Node).ToList()) : null);
            }
            foreach (var r in ids.Where(s => !s.parentIds.Any(p => S[p] != null)).Concat(ids).ToList()) if (!seen.Contains(r.id)) o.Add(Node(r)); return El("ul.tree", o);
        }
        /// <summary>Opens the character editor for someone in the family, or for a new member.</summary>
        public static void Edit(App app, Sim s, bool isNew = false)
        {
            app.ClosePanel(); app.Hud.Hidden = true; void Back() { app.Hud.Hidden = false; app.FacesStale = true; app.SetMode(Modes.Family); app.Game.Save(); }
            new Editor(app, new EditorOptions { sim = s, others = app.E.Members.Where(m => m != s).ToList(), title = isNew ? "Új családtag" : "Szerkesztés", onDone = x =>
            {
                var e = app.E; if (isNew) { e.AddMember(x); foreach (var m in e.Members) if (m != x) { var k = Rules.Kinship(app.St, m.id, x.id); if (k != null) Rules.ChangeRel(app.St, m.id, x.id, 25, k == "Pár" ? 70 : 0); } app.Toast(x.firstName + " beköltözött!", "csalad", x.id); }
                else if (x.stage == "ujszulott") e.PlaceBaby(x); else if (x.seat != null && x.queue.Count == 0) e.LeaveSeat(x); Back();
            }, onCancel = () => { if (isNew) foreach (var m in app.E.Members) { if (m.partnerId == s.id) m.partnerId = null; m.parentIds = m.parentIds.Where(i => i != s.id).ToList(); } Back(); } });
        }
        public static void Adopt(App app)
        {
            var e = app.E; var ad = e.Members.Where(Rules.IsAdult).ToList(); if (ad.Count == 0) { app.Toast("Örökbe fogadni csak felnőtt tud."); return; } var p = app.Sel != null && Rules.IsAdult(app.Sel) ? app.Sel : ad[0]; var par = !string.IsNullOrEmpty(p.partnerId) && e.IsMember(app.St.sims[p.partnerId]) ? app.St.sims[p.partnerId] : null;
            app.Confirm("Örökbefogadás", p.firstName + (par != null ? " és " + par.firstName : "") + " örökbe fogad egy kisbabát?", "Igen", () =>
            {
                string body = Js.Random() < 0.5 ? "female" : "male"; var b = Create.NewSim(body, "ujszulott", p.lastName); b.parentIds = par != null ? new List<string> { p.id, par.id } : new List<string> { p.id }; e.AddMember(b, p); app.Toast("Isten hozott, " + b.firstName + "!", "csalad", b.id);
                if (!app.HasCrib) app.Toast("Vegyél neki kiságyat a Vásárlás módban!"); app.FacesStale = true; app.Open(new FamilyPanel(app));
            });
        }
    }

    /// <summary>Settings: money, ageing, play, picture and sound, saving.</summary>
    public sealed class SettingsPanel : Panel
    {
        internal SettingsPanel(App a) : base(a, El("h2", "Beállítások")) { }
        static string Days(double v) => N(v) + " nap";
        public void Gift() { app.St.money += 10000; app.Game.Beep(Sounds.Money); app.Toast("+10 000 krajcár ajándék!", "penz"); app.Refresh(); }
        protected override void Draw(Ui b)
        {
            var S = app.St.settings; var g = app.Game; void Sec(string t, params object[] k) => b.Add(El("section.set", El("h3", t), k));
            Sec("Pénz", El("p.hint", "Pénzszorzó: minden fizetésre és hobbibevételre hat."), Segmented(new[] { (1.0, "1×"), (2.0, "2×"), (5.0, "5×"), (10.0, "10×") }, S.moneyMult, v => S.moneyMult = v), Btn(Of(Icon("gift"), "Ajándék pénz: +10 000"), Gift, "primary wide"), Switch("Heti számlák", S.bills, v => S.bills = v, "A ház értékének 1%-a hetente"), Switch("Ingyen építés és vásárlás", S.freeBuild, v => S.freeBuild = v));
            var days = El("div"); void DrawDays() => days.Replace(Names.Stages.Select(x => Slider(Db.T.STAGE_INFO[x].name, S.stageDays[x], 1, 60, 1, v => S.stageDays[x] = (int)v, Days))); DrawDays();
            Sec("Életszakaszok", Switch("Öregedés", S.aging, v => S.aging = v), El("div.chips", Db.T.STAGE_PRESETS.Select(p => Key("chip", false, () => { foreach (var x in Names.Stages) S.stageDays[x] = (int)Math.Max(1, Math.Min(60, Js.Round(Db.T.STAGE_INFO[x].days * p.Value))); DrawDays(); }, p.Key))), days, El("h4", "Az idős kor végén"), Segmented(new[] { ("vegtelen", "Velünk marad"), ("bucsu", "Búcsút vesz") }, S.endOfLife, v => S.endOfLife = v), Slider("Várandósság", S.pregnancyDays, 1, 14, 1, v => S.pregnancyDays = (int)v, Days));
            Sec("Játékmenet", Switch("Szabad akarat", S.freeWill, v => S.freeWill = v, "A karakterek maguktól is cselekszenek"), Switch("Szomszédok átjönnek", S.visitors, v => S.visitors = v));
            Sec("Kép és hang", Segmented(new[] { ("alacsony", "Gyors"), ("kozepes", "Közepes"), ("magas", "Szép") }, S.quality, v => { S.quality = v; g.ApplySettings(); }), El("p.hint", "Ha akadozik a telefonon, válaszd a Gyors beállítást."), Switch("Hangok", S.sound, v => { S.sound = v; g.ApplySettings(); }), Slider("Kamera érzékenysége", S.camSpeed, 0.4, 2, 0.1, v => S.camSpeed = v, Percent), Slider("Szövegméret", S.textScale, 0.85, 1.35, 0.05, v => { S.textScale = v; g.ApplySettings(); }, Percent));
            var ta = new Ui(UiKind.Area, "textarea") { Rows = 3, ReadOnly = true, Label = "Mentéskód", Hidden = true };
            Sec("Mentés", El("p.hint", "A játék magától ment percenként és kilépéskor."), Btn("Mentés most", () => app.SaveNow(), "wide"), Btn(Of(Icon("copy"), "Mentéskód másik eszközre"), () => { ta.Value = Everlife.Core.Saves.ToCode(app.St); ta.Hidden = false; app.Toast(app.Copy(ta.Value) ? "A kód a vágólapra került. A másik eszközön a kezdőképernyőn illeszd be." : "Jelöld ki és másold ki a kódot."); }, "wide"), ta, Btn("Segítség", () => new HelpBox(app), "wide"), Btn("Kilépés a kezdőképernyőre", () => { g.Save(); app.Start(); }, "wide ghost"));
        }
    }
}
