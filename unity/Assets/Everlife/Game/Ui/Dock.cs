using System;
using System.Collections.Generic;
using System.Linq;
using Everlife.Core;
using Everlife.Geometry;
using static Everlife.Game.Kit;

namespace Everlife.Game
{
    /// <summary>
    /// The sheet for shopping and building. It always holds one of: catalogue, the furniture in hand, a chosen piece of furniture, or the tools.
    /// When it is redrawn, the view keeps the scroll position of parts with the same Style.
    /// </summary>
    public sealed class Dock
    {
        readonly App app; readonly GameSession g; public readonly Ui View = El("div.dock"); public string Category = "Hálószoba", Query = ""; int colorPart; string toolKey;
        /// <summary>Open tab of the floor and wall materials.</summary>
        readonly Map<string> surfTab = new Map<string>(); bool keepFloor, keepWall;
        internal Dock(App a) { app = a; g = a.Game; }

        public void Draw()
        {
            if (g.Mode != Modes.Buy && g.Mode != Modes.Build) { View.Clear(); return; } if (g.Ghost != null) Carried(); else if (g.Mode == Modes.Build) Build(); else Catalogue();
        }

        // ---- furniture ----
        /// <summary>A piece of furniture in hand: turn, put down, cancel, colours; or why it cannot stand there.</summary>
        void Carried()
        {
            var G = g.Ghost; var d = Db.Obj[G.defId]; View.Replace(El("div.sheet ghosted", El("div.gh", El("b", d.name), El(G.ok ? "small" : "small.bad", G.ok ? (G.moving != null ? "Válaszd ki az új helyét" : Js.Fmt(d.price) + " krajcár") : G.why)),
                El("div.row wrap ctr", Btn(Of(Icon("rotate"), "Forgat"), () => g.RotateGhost()), Btn(Of(Icon("check"), "Lerak"), () => g.PlaceGhost(), "primary", !G.ok), Btn(Of(Icon("close"), "Mégse"), () => g.CancelGhost(), "ghost")), Colors(d.parts, G.colors, (i, c) => g.RecolorGhost(i, c))));
        }
        public void SetCategory(string c) { Category = c; Query = ""; Draw(); }
        public void Search(string q) { Query = q; Draw(); }
        /// <summary>What the catalogue lists: things with the typed text in their name, or else the open category.</summary>
        public List<ObjDef> Listed() => Db.T.OBJECTS.Where(o => !o.hidden && (Query != "" ? o.name.ToLowerInvariant().Contains(Query.ToLowerInvariant()) : o.cat == Category)).ToList();
        void Catalogue()
        {
            var list = Listed(); var find = new Ui(UiKind.Input, "input") { Value = Query, Placeholder = "Bútor keresése", Label = "Bútor keresése", WhenDone = true, Entered = Search };
            var items = El("div.items", list.Count > 0 ? list.Select(o => Key("item", false, () => { g.Beep(Sounds.Tap); g.StartGhost(o.id); }, Img(Picture.Of(Picture.Object, o.id)), El("b", o.name), El(app.St.money < o.price && !app.St.settings.freeBuild ? "small.bad" : "small", Js.Fmt(o.price)))) : (object)El("p.hint", "Nincs ilyen bútor. Próbálj más szót."));
            View.Replace(El("div.sheet", El("div.row", El("label.search", Icon("search", 18), find), UndoButtons()), El("div.tabs cat", Db.T.CATS.Select(c => Key("", Query == "" && c == Category, () => SetCategory(c), c))), items));
        }
        /// <summary>A piece of furniture was tapped: move, one more, sell, colours.</summary>
        public void Object(PlacedObject o)
        {
            var d = Db.Obj[o.defId]; bool begun = false; View.Replace(El("div.sheet ghosted", El("div.gh", El("b", d.name), El("small", "Eladási ár: " + Js.Fmt(Rules.SellPrice(d.price)) + " krajcár")),
                El("div.row wrap ctr", Btn(Of(Icon("move"), "Mozgat"), () => g.StartGhost(o.defId, o.colors.ToList(), o), "primary"), Btn(Of(Icon("copy"), "Még egy ilyen"), () => g.StartGhost(o.defId, o.colors.ToList())), Btn(Of(Icon("sell"), "Eladás"), () => { g.Sell(o); Draw(); }), Btn(Of(Icon("back"), "Vissza"), Draw, "ghost")),
                Colors(d.parts, o.colors, (i, c) => { if (!begun) { g.Begin(); begun = true; } g.Recolor(o, i, c); })));
        }
        Ui UndoButtons() => El("div.row", Btn(Icon("undo"), () => { g.Undo(); Draw(); }, "round", !g.CanUndo, "Visszavonás"), Btn(Icon("redo"), () => { g.Redo(); Draw(); }, "round", !g.CanRedo, "Újra"));

        // ---- colours ----
        /// <summary>Colours of the parts of something: the parts on top, under them one scrolling row of colours.</summary>
        Ui Colors(IList<string> parts, IList<string> cur, Action<int, string> f)
        {
            var row = El("div.color-row"); var dots = El("div.color-parts"); int i = Math.Min(colorPart, parts.Count - 1);
            void Show()
            {
                colorPart = i; dots.Clear(); for (int k = 0; k < parts.Count; k++) { int n = k; var dot = El("i"); dot.Color = cur[k]; dots.Add(Key("", k == i, () => { i = n; Show(); }, dot, parts[k])); }
                row.Replace(Palette(Db.T.FURNITURE_COLORS, cur[i], c => { f(i, c); cur[i] = c; if (i < dots.Kids.Count) dots.Kids[i].Kids[0].Color = c; }));
            }
            Show(); return El("div.colors", El("b.color-t", "Szín"), dots, row);
        }
        /// <summary>A row of colours: pipette, copied colours, shades of the present one, and all the rest.</summary>
        Ui Palette(IEnumerable<string> all, string cur, Action<string> f)
        {
            var host = El("div.color-row");
            void Show(string c)
            {
                var clip = g.Clip; var shades = new[] { Js.MixHex(c, "#ffffff", 0.35), Js.MixHex(c, "#ffffff", 0.18), Js.MixHex(c, "#1c1a18", 0.16), Js.MixHex(c, "#1c1a18", 0.32) }; var w = Swatches(clip.Concat(shades).Concat(all.Where(x => !clip.Contains(x.ToLowerInvariant()))), c, f);
                w.Insert(clip.Count + shades.Length, El("i.sep")); if (clip.Count > 0) w.Insert(clip.Count, El("i.sep")); Ui p = null;
                p = Key("sw pip", g.Sampler != null, () => { if (g.Sampler != null) { g.Sampler = null; p.On = false; return; } p.On = true; app.Toast("Koppints arra, aminek a színét kéred."); g.Sampler = q => { f(q.color); Show(q.color); }; }, Icon("pipette", 20)); p.Title = p.Label = "Pipetta: szín kimásolása"; w.Insert(0, p); host.Replace(w);
            }
            Show(cur); return host;
        }

        // ---- building ----
        static readonly string[,] ToolList =
        {
            { Tools.Wall, "Fal", "wall", null }, { Tools.Room, "Szoba", "room", null }, { Tools.Door, "Ajtó", "door", null }, { Tools.Window, "Ablak", "window", null }, { Tools.Storey, "Szintek", "levels", "emelet" }, { Tools.Roof, "Tető", "roof", "ingyen" }, { Tools.Floor, "Padló", "floor", null }, { Tools.Paint, "Falszín", "brush", null }, { Tools.Pipette, "Pipetta", "pipette", "másolás" }, { Tools.Demolish, "Bontás", "hammer", "80% vissza" },
        };
        static string Price(string tool) => tool == Tools.Wall || tool == Tools.Room ? N(Lots.WallCost) + "/m" : tool == Tools.Door ? N(Lots.DoorCost) : tool == Tools.Window ? N(Lots.WindowCost) : tool == Tools.Floor ? N(Lots.FloorCost) + "/m²" : N(Lots.PaintCost);
        static readonly Map<string> Help = new Map<string>
        {
            { Tools.Storey, "Itt adhatsz a házhoz emeletet, vagy bonthatod le. Azt a szintet építed, amelyik látszik." }, { Tools.Roof, "Válaszd ki a tető formáját, meredekségét, anyagát és színét." }, { Tools.Wall, "Húzd végig, ahol a fal legyen." }, { Tools.Room, "Húzz téglalapot két sarok között." },
            { Tools.Door, "Koppints egy falra. Meglévő ajtót átcserél; ha már pont ilyen, visszaáll fallá." }, { Tools.Window, "Koppints egy falra. Meglévő ablakot átcserél; ha már pont ilyen, visszaáll fallá." }, { Tools.Demolish, "Koppints egy falra vagy padlóra." }, { Tools.Floor, "Koppints vagy húzz a padlón." },
            { Tools.Paint, "Koppints a falra: mindig az az oldala lesz festve, amelyiket látod és megérinted." }, { Tools.Pipette, "Koppints falra, padlóra, ajtóra, ablakra vagy bútorra: a színét és a mintáját is kimásolja." },
        };
        /// <summary>Takes a tool in hand, or puts it away if it is the one in hand.</summary>
        public void ChooseTool(string id) { g.Beep(Sounds.Tap); g.SetTool(g.Tool == id ? null : id); Build(); }
        /// <summary>The tools, and under them what belongs to the one in hand.</summary>
        internal void Build()
        {
            string t = g.Tool; if (t != toolKey) { toolKey = t; if (t == Tools.Floor || t == Tools.Paint) surfTab.Remove(t); }
            var opts = t == Tools.Floor || t == Tools.Paint ? SurfaceBox(t) : t == Tools.Door || t == Tools.Window ? OpeningBox(t) : t == Tools.Roof ? RoofBox() : t == Tools.Storey ? StoreyBox() : null; var tools = El(opts != null ? "div.tools slim" : "div.tools");
            for (int i = 0; i < 10; i++) { string id = ToolList[i, 0]; tools.Add(Key("", t == id, () => ChooseTool(id), Icon(ToolList[i, 2]), El("b", ToolList[i, 1]), El("small", ToolList[i, 3] ?? Price(id)))); }
            View.Replace(El("div.sheet build", El("div.row spread", El("p.hint", t != null ? Help[t] : "Válassz szerszámot, vagy koppints egy bútorra. Közben bármikor mozgathatod a képet."), UndoButtons()), tools, opts, t == null ? El("p.hint", "A ház értéke: " + Js.Fmt(Lots.LotValue(g.Lot)) + " krajcár") : null));
        }
        /// <summary>Material and colour of floors or walls, and whether the whole room is done at once.</summary>
        Ui SurfaceBox(string t)
        {
            bool floor = t == Tools.Floor; var B = floor ? g.Brush.floor : g.Brush.wall; var L = floor ? Surfaces.Floors : Surfaces.Walls; if (!surfTab.Has(t)) surfTab[t] = (Array.Find(L, x => x.id == B.pattern) ?? L[0]).group; string tab = surfTab[t]; bool keep = floor ? keepFloor : keepWall;
            var items = El("div.items thin", L.Where(x => x.group == tab).Select(x => Key("item surf", x.id == B.pattern, () => { B.pattern = x.id; if (!(floor ? keepFloor : keepWall)) B.color = x.color; g.Beep(Sounds.Tap); Build(); }, Img(Picture.Of(Picture.Surface, x.id, keep || x.id == B.pattern ? B.color : x.color)), x.name)));
            var room = Key("chip room", g.Brush.room, () => { g.Brush.room = !g.Brush.room; g.Beep(Sounds.Tap); Build(); }, g.Brush.room ? Icon("check", 18) : null, "Egész szoba"); room.Title = floor ? "Az egész szoba padlója egyszerre" : "A szoba minden fala egyszerre, kívül az egész homlokzat";
            return El("div.bopts", El("div.tabs", L.Select(x => x.group).Distinct().Select(n => Key("", n == tab, () => { surfTab[t] = n; Build(); }, n)), room), items, Palette(Surfaces.Paints, B.color, c => { B.color = c; if (floor) keepFloor = true; else keepWall = true; var on = items.Kids.FirstOrDefault(k => k.On); if (on != null) on.Kids[0].Picture = Picture.Of(Picture.Surface, B.pattern, c); }));
        }
        /// <summary>Kind and colours of doors or windows.</summary>
        Ui OpeningBox(string t)
        {
            bool door = t == Tools.Door; var B = g.Brush.Opening(t); var L = door ? Db.T.DOORS : Db.T.WINDOWS; var D = L.Find(x => x.id == B.variant) ?? L[0]; Picture Pic(string id, string a, string b) => Picture.Of(Picture.Opening, t + ":" + id, a, b);
            var items = El("div.items thin", L.Select(x => Key("item open", x.id == B.variant, () => { if (door) g.Brush.door = Brushes.Of(x); else g.Brush.window = Brushes.Of(x); g.Beep(Sounds.Tap); Build(); }, Img(x.id == B.variant ? Pic(x.id, B.color, B.color2) : Pic(x.id, x.color, x.color2)), x.name)));
            bool bare = More.NoLeaf(B.variant); var parts = bare ? new List<string> { D.parts[1] } : !door && B.variant != "zsalus" && B.variant != "viragos" && B.variant != "templomi" ? new List<string> { D.parts[0] } : D.parts; var cols = bare ? new List<string> { B.color2 } : new List<string> { B.color, B.color2 };
            return El("div.bopts", items, Colors(parts, cols, (i, c) => { if (i == 1 || bare) B.color2 = c; else B.color = c; var on = items.Kids.FirstOrDefault(k => k.On); if (on != null) on.Kids[0].Picture = Pic(B.variant, B.color, B.color2); }));
        }
        /// <summary>Adding and taking away storeys.</summary>
        Ui StoreyBox()
        {
            int n = g.LevelCount; bool more = n < Lots.MaxLevels; var p = more ? Storey.PlanFor(g.Lot) : null; string Name(int i) => i > 0 ? i + ". emelet" : "Földszint";
            return El("div.bopts", Segmented(Enumerable.Range(0, n).Select(i => (i, Name(i))), g.Level, i => g.SetLevel(i)), more ? El("div.row wrap", Btn(Of(Icon("plus"), "Új emelet a szobák fölé" + (p.tiles.Count > 0 ? " (" + Js.Fmt(p.cost + Db.Obj["lepcso"].price) + ")" : "")), () => g.AddLevel(false), "primary"), Btn(Of(Icon("plus"), "Üres szint"), () => g.AddLevel(true))) : null,
                El("p.hint", more ? "Az új emelet padlót, külső falakat, ablakokat és lépcsőt kap. A falait, szobáit, színeit utána szabadon alakíthatod. Ahol az emeleten padló van fal nélkül, ott erkély lesz korláttal." : "Ennél magasabb ház már nem lehet."), n > 1 ? Btn(Of(Icon("hammer"), Name(n - 1) + " lebontása"), () => g.DropLevel(), "ghost") : null);
        }
        /// <summary>Shape, steepness, material and colour of the roof.</summary>
        Ui RoofBox()
        {
            var r = GameSession.RoofOf(g.Lot); bool none = r.kind == "nincs"; void Set(Action<Roof> x) { g.SetRoof(x); Build(); }
            return El("div.bopts", Segmented(new[] { ("nyereg", "Nyereg"), ("kontyolt", "Kontyolt"), ("felnyereg", "Félnyereg"), ("lapos", "Lapos"), ("nincs", "Nincs") }, r.kind, v => Set(x => x.kind = v)),
                !none && r.kind != "lapos" ? El("div.row wrap", Segmented(new[] { (0.35, "Enyhe"), (0.6, "Közepes"), (0.95, "Meredek") }, r.pitch, v => Set(x => x.pitch = v)), r.kind != "kontyolt" ? Btn(Of(Icon("rotate"), "Gerinc fordítása"), () => Set(x => x.turn = !r.turn)) : null) : null,
                !none ? El("div.items thin", Surfaces.Roofs.Select(s => Key("item surf", s.id == r.pattern, () => { g.Beep(Sounds.Tap); Set(x => { x.pattern = s.id; x.color = s.color; }); }, Img(Picture.Of(Picture.Surface, s.id, s.id == r.pattern ? r.color : s.color)), s.name))) : null, !none ? Palette(Surfaces.RoofColors, r.color, c => g.SetRoof(x => x.color = c)) : null);
        }
    }
}
