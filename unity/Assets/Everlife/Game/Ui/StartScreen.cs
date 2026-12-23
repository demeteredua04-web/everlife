using System;
using System.Collections.Generic;
using System.Linq;
using Everlife.Core;
using static Everlife.Game.Kit;

namespace Everlife.Game
{
    /// <summary>The first screen: go on, new game, saved games, bringing a game over from another device (src/ui/start.ts).</summary>
    public sealed class StartScreen
    {
        readonly App app; public readonly Ui View; readonly List<SaveSlot> list; Ui code;
        public static void Open(App app) { app.Game.Unload(); app.Game.InStudio = false; app.StartScreen = new StartScreen(app); }
        StartScreen(App a)
        {
            app = a; list = a.Game.Saves.List(); var last = list.FirstOrDefault(); var shown = list.Take(Saves.MaxSlots).ToList(); code = new Ui(UiKind.Area, "textarea") { Rows = 3, Label = "Mentéskód", Placeholder = "EVERLIFE1:…" };
            View = El("main.start", El("div.start-in", El("div.logo", new Ui(UiKind.Badge, "span", "logo-h") { Icon = Icons.Logo, Size = 76 }, El("h1", "Everlife")), El("p.lead", "Építs otthont, nevelj családot, éld végig a történetüket."),
                El("div.start-btns", last != null ? Btn(Of(Icon("play"), "Folytatás"), () => Load(last), "primary big") : null, Btn(Of(Icon("plus"), "Új játék"), NewGame, last != null ? "big" : "primary big")), shown.Count > 0 ? El("h3", "Mentett játékok") : null, El("div.slots", shown.Select(Slot)),
                El("details.imp", El("summary", "Játék áthozása másik eszközről"), El("p.hint", "A Beállításokban kimásolt mentéskódot ide illeszd be."), El("div", code, Btn("Betöltés", () => Import(code.Value), "primary"))))); app.Root.Add(View);
        }
        Ui Slot(SaveSlot s) => El("div.slot", Key("slot-main", false, () => Load(s), El("b", s.name + " család"), El("small", s.day + ". nap, " + s.members + " fő, " + Js.Fmt(s.money) + " krajcár")), Btn(Icon("trash", 20), () => app.Confirm("Törlöd ezt a játékot?", "A(z) " + s.name + " család története végleg elvész.", "Törlés", () => { app.Game.Saves.Remove(s.slot); View.Remove(); Open(app); }), "round ghost", false, "Mentés törlése"));
        public void Load(SaveSlot s)
        {
            try { app.Game.Load(Saves.Migrate(s.state), s.slot); } catch (Exception) { app.Game.Unload(); app.Toast("Ezt a mentést nem sikerült megnyitni."); return; } View.Remove(); app.Begin();
        }
        public void NewGame() { if (list.Count >= Saves.MaxSlots) { app.Toast("Mind az 5 mentéshely foglalt, előbb törölj egyet."); return; } View.Remove(); app.StartScreen = null; new FamilyScreen(app); }
        /// <summary>Opens a game from a save code.</summary>
        public void Import(string text)
        {
            try { app.Game.Load(Saves.FromCode(text), Js.Uid("m")); } catch (Exception e) { app.Game.Unload(); app.Toast(e.Message.StartsWith("Ez nem", StringComparison.Ordinal) ? e.Message : "A kód hiányos vagy sérült."); return; } app.Game.Save(); View.Remove(); app.Begin();
        }
    }

    /// <summary>New game, first page: name and members of the family.</summary>
    public sealed class FamilyScreen
    {
        readonly App app; public readonly Ui View = El("main.page"); public string Name { get; private set; } public readonly List<Sim> Family; bool nameSet = false;
        internal FamilyScreen(App a)
        {
            app = a; Name = Js.Pick(Db.T.NAMES["last"]); Sim f = Create.NewSim("female", "ifjuFelnott", Name), m = Create.NewSim("male", "ifjuFelnott", Name); f.partnerId = m.id; m.partnerId = f.id; Family = new List<Sim> { f, m }; app.Root.Add(View); Draw();
        }
        public void Rename(string v) { if (!nameSet) foreach (var s in Family) if (s.lastName == Name) s.lastName = v; Name = v; }
        void Forget(Sim s) { foreach (var q in Family) { if (q.partnerId == s.id) q.partnerId = null; q.parentIds = q.parentIds.Where(i => i != s.id).ToList(); } }
        public void Edit(Sim s, bool isNew)
        {
            View.Hidden = true; new Editor(app, new EditorOptions { sim = s, others = Family.Where(x => x != s).ToList(), title = isNew ? "Új családtag" : "Szerkesztés", onDone = x => { if (isNew) Family.Add(x); View.Hidden = false; Draw(); }, onCancel = () => { if (isNew) Forget(s); View.Hidden = false; Draw(); } });
        }
        public void Remove(Sim s) { Family.Remove(s); Forget(s); Draw(); }
        public void AddNew() { string body = Js.Random() < 0.5 ? "female" : "male", stage = Js.Pick(new[] { "kisiskolas", "kamasz", "ifjuFelnott" }); Edit(Create.NewSim(body, stage, Name), true); }
        public void Next()
        {
            if (!Family.Any(Rules.CanCare)) { app.Toast("Kell legalább egy kamasz vagy felnőtt, aki a kicsikről gondoskodik."); return; } View.Remove(); string n = Name.Trim(); new HomeScreen(app, Family, n != "" ? n : "Család", () => { app.Root.Add(View); Draw(); });
        }
        void Draw() => View.Replace(El("div.page-in", El("header.page-h", Btn(Of(Icon("back"), "Vissza"), () => { View.Remove(); StartScreen.Open(app); }, "ghost"), El("h1", "A család")), Field("Család neve", TextInput(Name, Rename)), El("p.hint", "Egy háztartásban 1–10 fő élhet. Később is bármikor bővítheted és szerkesztheted."),
            El("div.fam-grid", Family.Select(Card).ToList(), Family.Count < 10 ? Key("fam-card add", false, AddNew, Icon("plus", 40), El("b", "Új családtag")) : null), El("div.page-f", Btn("Tovább: hol lakjanak?", Next, "primary big"))));
        Ui Card(Sim s)
        {
            var pic = Key("fam-pic", false, () => Edit(s, false), Img(Picture.Of(s))); pic.Label = s.firstName + " szerkesztése"; return El("article.fam-card", pic, El("b", s.FullName), El("small", Db.T.STAGE_INFO[s.stage].name), El("div.row", Btn("Szerkesztés", () => Edit(s, false), "small"), Family.Count > 1 ? Btn(Icon("trash", 18), () => Remove(s), "small ghost", false, "Eltávolítás") : null));
        }
    }

    /// <summary>New game, second page: a furnished house or an empty plot.</summary>
    public sealed class HomeScreen
    {
        readonly App app; readonly List<Sim> fam; readonly string name; public readonly Ui View;
        internal HomeScreen(App a, List<Sim> fam, string name, Action back)
        {
            app = a; this.fam = fam; this.name = name; double start = Db.T.START_MONEY;
            View = El("main.page", El("div.page-in", El("header.page-h", Btn(Of(Icon("back"), "Vissza"), () => { View.Remove(); back(); }, "ghost"), El("h1", "Hol lakjanak?")), El("p.hint", Js.Fmt(start) + " krajcárral indulsz. Ami a házvásárlás után marad, azt elköltheted."), El("h3", "Kész, berendezett házak"),
                El("div.home-grid", Db.T.HOUSES.Select(H => Key("home", false, () => Choose(H.id), new Ui(UiKind.Plan, "div", "plan") { Plan = PlanOf(H.Make()) }, El("b", H.name), El("p", H.desc), El("span.price", Js.Fmt(H.price) + " krajcár, marad " + Js.Fmt(start - H.price))))), El("h3", "Üres telkek"),
                El("div.home-grid", More.EmptyLots.Select(l => Key("home empty", false, () => Choose("ures", l.size), Icon("floor", 44), El("b", l.name), El("p", "Csupa fű: mindent te építesz fel."), El("span.price", "Ingyen, marad " + Js.Fmt(start))))))); app.Root.Add(View);
        }
        /// <summary>Starts the game in this house; size is for an empty plot.</summary>
        public void Choose(string house, int size = 0)
        {
            var H = Db.T.HOUSES.Find(x => x.id == house); var lot = H != null ? H.Make() : Lots.Empty("telek", "Üres telek", size, size); var st = Create.NewGame(name, fam, lot, Db.T.START_MONEY - (H?.price ?? 0));
            for (int i = 0; i < fam.Count; i++) for (int j = i + 1; j < fam.Count; j++) { var k = Rules.Kinship(st, fam[i].id, fam[j].id); Rules.ChangeRel(st, fam[i].id, fam[j].id, k == "Pár" ? 70 : k != null ? 55 : 25, k == "Pár" ? 75 : 0); }
            View.Remove(); app.Game.Load(st, Js.Uid("m")); var e = app.E; var g = e.Gate();
            for (int i = 0; i < fam.Count; i++) { var s = fam[i]; var c = e.nav.NearestFree(g.x + i % 5 - 2, g.z - 5 - i / 5); s.position = new Position { x = c.x + 0.5, z = c.z + 0.5, rotY = 0.4 }; if (s.stage == "ujszulott") e.PlaceBaby(s); } app.Game.Save(); app.Begin();
        }
        static readonly HashSet<string> Flat = new HashSet<string> { "szonyeg", "kerekszonyeg", "mennyezeti", "tukor", "falikep" };
        /// <summary>The house from above.</summary>
        public static PlanDrawing PlanOf(Lot l)
        {
            int W = l.size.w; var p = new PlanDrawing { w = W, d = l.size.d }; for (int i = 0; i < l.tiles.Count; i++) if (l.tiles[i] != null) p.rects.Add(new PlanDrawing.Rect { x = i % W, y = i / W, w = 1.02, h = 1.02, color = l.tiles[i].color });
            foreach (var o in l.objects.Values)
            {
                if (o.defId == "fa" || o.defId == "fenyo" || o.defId == "bokor") { double r = o.defId == "bokor" ? 0.5 : 1.2; p.rects.Add(new PlanDrawing.Rect { x = o.x + 0.5 - r, y = o.z + 0.5 - r, w = r * 2, h = r * 2, r = r, color = "#5f8f45" }); }
                else if (!Flat.Contains(o.defId)) p.rects.Add(new PlanDrawing.Rect { x = o.x + 0.1, y = o.z + 0.1, w = 0.8, h = 0.8, r = 0.15, color = o.colors[0], edge = true });
            }
            foreach (var q in l.walls) { Lots.ParseWall(q.Key, out char o, out int x, out int z); string k = q.Value.kind; p.lines.Add(new PlanDrawing.Line { x1 = x, y1 = z, x2 = o == 'h' ? x + 1 : x, y2 = o == 'h' ? z : z + 1, color = k == "fal" ? "#4b4038" : k == "ajto" ? "#e8674a" : "#8fc4d8", width = k == "ajto" ? 0.16 : 0.24 }); } return p;
        }
    }

    /// <summary>A phone held upright: please turn it (src/ui/screen.ts). The button is only for devices that can turn the picture by themselves.</summary>
    public sealed class TurnScreen
    {
        public readonly Ui View; readonly Ui button; /// <summary>Turns the picture; leave it empty if the device cannot.</summary>
        public Action Lay { set { button.Click = value; button.Hidden = value == null; } }
        internal TurnScreen() { button = Btn(Of(Icon("rotate"), "Átváltás fektetett képre"), null, "primary"); button.Hidden = true; View = El("div.turn", El("div.turn-ph"), El("h2", "Fordítsd el a telefont!"), El("p", "Az Everlife fektetve játszható. Amíg elfordítod, a játék megáll."), button, El("small", "Ha nem fordul el a kép, kapcsold ki a telefonodon az elforgatás zárolását.")); View.Label = "Fordítsd el a telefont"; }
    }

    /// <summary>What to show while loading, and if loading fails (src/main.ts; the browser advice is left out).</summary>
    public static class Notices
    {
        public const string LoadingTitle = "Everlife", Loading = "Egy pillanat, készülődnek a lakók…", FailedTitle = "A játék nem tudott betöltődni";
        public static Ui Card(string title, string text) => El("div.modal", El("div.card", El("h2", title), El("p", text)));
    }
}
