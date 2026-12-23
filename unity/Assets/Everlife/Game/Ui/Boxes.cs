using System;
using System.Collections.Generic;
using System.Linq;
using Everlife.Core;
using static Everlife.Game.Kit;

namespace Everlife.Game
{
    /// <summary>A box in the middle of the screen; everything behind it is covered until it closes.</summary>
    public abstract class Modal
    {
        protected readonly App app; public readonly Ui View = El("div.modal"), Card; protected Modal(App a, string card = "div.card") { app = a; Card = El(card); View.Add(Card); }
        protected void Show() => app.Root.Add(View); public virtual void Close() => View.Remove();
    }

    /// <summary>"Are you sure?"</summary>
    public sealed class ConfirmBox : Modal
    {
        internal ConfirmBox(App a, string title, string text, string yes, Action f) : base(a) { Card.Add(El("h2", title), El("p", text), El("div.row end", Btn("Mégse", Close, "ghost"), Btn(yes, () => { Close(); f(); }, "primary"))); Show(); }
    }

    /// <summary>Welcome and how to play.</summary>
    public sealed class HelpBox : Modal
    {
        static readonly string[,] Lines =
        {
            { "Körbenézés: ", "húzd a képet, ha odébb mennél; csippentéssel vagy görgővel nagyíts; két ujjal vagy a jobb egérgombbal forgass. A kerek gombok építés közben is működnek." }, { "Irányítás: ", "válassz valakit az arcképek közül, majd koppints egy bútorra, és döntsd el, mit csináljon." },
            { "A szív: ", "a színe a hangulatot mutatja. Rákoppintva mindent megtudsz a karakterről." }, { "Beszélgetés: ", "koppints egy másik emberre, és válassz témát. Amit mondanak, a fejük fölött olvashatod." },
            { "Templom: ", "a jobb felső templomgombbal katolikus vagy ortodox templomba mehettek." }, { "Pénz: ", "a karakter ablakában a Munka fülön vállalhat állást, de a hobbik is fizetnek." },
        };
        internal HelpBox(App a) : base(a) { Card.Add(El("h2", "Üdv az Everlife-ban!"), El("ul.help", Enumerable.Range(0, 6).Select(i => El("li", El("b", Lines[i, 0]), Lines[i, 1]))), El("div.row end", Btn("Kezdjük!", Close, "primary"))); Show(); }
    }

    /// <summary>The game menu. Time stands still while it is open.</summary>
    public sealed class GameMenu : Modal
    {
        readonly bool was;
        internal GameMenu(App a) : base(a, "div.card menu")
        {
            was = a.Game.Paused; a.Game.Paused = true; a.ClosePop(); View.Click = Close; Card.Label = "Menü";
            Card.Add(El("h2", "Menü"), El("p.hint", "Az idő most áll. A játék magától is ment percenként és kilépéskor."), Btn(Of(Icon("play"), "Játék folytatása"), Close, "primary wide"), Btn(Of(Icon("save"), "Mentés"), () => app.SaveNow(), "wide"), Btn(Of(Icon("gear"), "Beállítások"), () => { Close(); app.SetMode(Modes.Setup); }, "wide"),
                Btn(Of(Icon("chat"), "Segítség"), () => { Close(); new HelpBox(app); }, "wide"), Btn(Of(Icon("exit"), "Mentés és kilépés a főmenübe"), Exit, "wide")); Show(); a.Refresh();
        }
        public override void Close() { base.Close(); app.Game.Paused = was; app.Refresh(); }
        public void Exit() { if (!app.Game.Save()) { app.Toast("A mentés nem sikerült, ezért nem léptem ki. A Beállításokban másold ki a mentéskódot!"); return; } Close(); app.Start(); }
    }

    /// <summary>A baby was born: the player gives the name. Time stops meanwhile.</summary>
    public sealed class BabyBox : Modal
    {
        internal BabyBox(App a, Sim s) : base(a)
        {
            int was = a.St.time.speed; a.St.time.speed = 0; var i = TextInput(s.firstName, null, 24, "A baba neve");
            Card.Add(El("h2", s.appearance.baseBody == "female" ? "Kislány született!" : "Kisfiú született!"), Field("Mi legyen a neve?", i), El("div.row end", Btn("Isten hozott!", () =>
            {
                string n = i.Value.Trim(); if (n != "") s.firstName = n; app.St.time.speed = was != 0 ? was : 1; app.FacesStale = true; Close(); if (!app.HasCrib) app.Toast("Vegyél neki kiságyat a Vásárlás módban!"); app.Refresh();
            }, "primary"))); Show();
        }
    }

    /// <summary>What to cook and how much of it.</summary>
    public sealed class CookBox : Modal
    {
        readonly Sim s; readonly PlacedObject o; readonly string action; readonly List<Recipe> all; readonly int lvl; readonly List<Sim> fam; public string Size { get; private set; } public string Dish { get; private set; }
        internal CookBox(App a, Sim s, PlacedObject o, string action) : base(a, "div.card wide cook")
        {
            this.s = s; this.o = o; this.action = action; all = Db.RecipesFor(action); lvl = s.skills["fozes"].level; fam = a.E.Members.Where(m => m.stage != "ujszulott").ToList(); Size = fam.Count > 1 ? "csalad" : "egy"; Dish = (all.Find(x => x.id == a.LastDish && x.lvl <= lvl) ?? all.First(x => x.lvl <= lvl)).id; Show(); Draw();
        }
        public int Portions(string size) => Db.PortionsOf(size, app.E.Members.Count);
        public void Choose(string dish) { Dish = dish; Draw(); }
        public void SetSize(string size) { Size = size; Draw(); }
        public void Start() { Close(); app.LastDish = Dish; if (app.E.Command(s, action, new QueuedAction { targetObjectId = o.id, recipe = Dish, portions = Portions(Size) })) app.Refresh(); }
        void Draw()
        {
            var x = Db.Recipes[Dish]; int n = Portions(Size); double cost = Db.CookCost(x, n); bool poor = cost > app.St.money;
            Card.Replace(El("h2", "Mit főzzön " + s.firstName + "?"), Segmented(MealTables.All.SIZES.Select(q => (q.Key, q.Value.name + " (" + Portions(q.Key) + ")")), Size, SetSize),
                El("div.dishes", all.Select(q => q.group).Distinct().ToList().Select(g => new[] { El("h3", g), El("div.dgrid", all.Where(q => q.group == g).Select(Tile)) })),
                El("div.row end", El("small.grow" + (poor ? " bad" : ""), x.name + ": " + n + " adag, " + Js.Fmt(cost) + " krajcár, kb. " + N(Db.CookTime(x, n)) + " perc"), Btn("Mégse", Close, "ghost"), Btn(Of(Icon("food"), "Főzzük meg!"), Start, "primary", poor)));
        }
        Ui Tile(Recipe q)
        {
            bool off = q.lvl > lvl; var likes = fam.Where(m => q.fav != null && m.favorites.food == q.fav).Select(m => m.firstName).ToList();
            var b = Key("dish", q.id == Dish, () => Choose(q.id), Img(Picture.Of(Picture.Food, q.id)), El("b", q.name), El("small", off ? "Főzés " + q.lvl + ". szint kell" : likes.Count > 0 ? string.Join(", ", likes) + " kedvence" : q.tip ?? (q.cold ? "Hidegen is jó" : q.lvl != 0 ? "Főzés " + q.lvl + ". szint" : "Könnyű"))); b.Off = off; return b;
        }
    }

    /// <summary>Who should join in something done together.</summary>
    public sealed class TogetherBox : Modal
    {
        readonly Sim s; readonly PlacedObject o; readonly string action; readonly List<Sim> who; readonly HashSet<string> go;
        TogetherBox(App a, Sim s, PlacedObject o, string action, List<Sim> who) : base(a) { this.s = s; this.o = o; this.action = action; this.who = who; go = new HashSet<string>(who.Select(p => p.id)); Show(); Draw(); }
        public static void Open(App app, Sim s, PlacedObject o, string action)
        {
            var a = Db.Action[action]; var who = app.E.Present.Where(p => p != s && p.stage != "ujszulott" && !p.asleep && app.E.Available(p, a, o).ok).ToList(); if (who.Count == 0) { app.Toast("Most nincs, aki csatlakozhatna."); return; } new TogetherBox(app, s, o, action, who);
        }
        public void Toggle(string id) { if (!go.Remove(id)) go.Add(id); Draw(); }
        public void Start() { Close(); var l = new List<Sim> { s }; l.AddRange(who.Where(q => go.Contains(q.id))); foreach (var p in l) app.E.Command(p, action, new QueuedAction { targetObjectId = app.E.Spare(o, p) }); app.Refresh(); }
        void Draw() => Card.Replace(El("h2", "Együtt: " + Db.Action[action].label.ToLowerInvariant()), El("p.hint", s.firstName + " mellé kik jöjjenek?"), El("div.chips", who.Select(p => Key("chip who2", go.Contains(p.id), () => Toggle(p.id), Img(Picture.Of(p)), p.firstName))), El("div.row end", Btn("Mégse", Close, "ghost"), Btn(Of(Icon("people"), "Kezdjük!"), Start, "primary", go.Count == 0)));
    }

    /// <summary>Which church, and who goes. While they are there: shall they go home?</summary>
    public sealed class ChurchBox : Modal
    {
        readonly List<Sim> who; readonly List<string> go; public string Church { get; private set; } = Db.T.CHURCHES[0].id;
        ChurchBox(App a, List<Sim> who, List<string> go) : base(a, "div.card wide") { this.who = who; this.go = go; Show(); Draw(); }
        public static void Open(App app, params Sim[] pre)
        {
            if (app.St.outing != null) { app.Confirm("Hazamentek?", "A család hazaindul a templomból.", "Haza", () => app.E.GoHome()); return; }
            var who = app.E.Present.Where(s => s.stage != "ujszulott").ToList(); if (who.Count == 0) { app.Toast("Most senki sincs itthon, aki mehetne."); return; } new ChurchBox(app, who, (pre.Length > 0 ? pre : who.Where(s => app.E.IsMember(s))).Select(s => s.id).Distinct().ToList());
        }
        public void Choose(string church) { Church = church; Draw(); }
        public void Toggle(string id) { if (!go.Remove(id)) go.Add(id); Draw(); }
        public void Start() { Close(); if (app.E.GoOut(Church, go.ToList())) app.Toast("Koppints egy padra, ikonra vagy gyertyatartóra. A pappal beszélgetni is lehet."); app.FacesStale = true; app.Refresh(); }
        void Draw() => Card.Replace(El("h2", "Melyik templomba menjetek?"), El("div.two", Db.T.CHURCHES.Select(c => Key("church", c.id == Church, () => Choose(c.id), Img(Picture.Of(Picture.Church, c.id)), El("div", El("b", c.@short), El("small", c.name), El("small", c.desc))))), El("h3", "Ki megy?"),
            El("div.chips", who.Select(s => Key("chip who2", go.Contains(s.id), () => Toggle(s.id), Img(Picture.Of(s)), s.firstName))), El("p.hint", "Aki itthon marad, ellátja magát, a kisbabára is vigyáznak. Este tízkor magatoktól hazaindultok."),
            El("div.row end", Btn("Mégse", Close, "ghost"), Btn(Of(Icon("church"), "Induljunk!"), Start, "primary", !go.Any(i => app.E.IsMember(app.St.sims[i])))));
    }
}
