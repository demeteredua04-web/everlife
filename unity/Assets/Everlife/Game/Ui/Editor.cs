using System;
using System.Collections.Generic;
using System.Linq;
using Everlife.Core;
using static Everlife.Game.Kit;

namespace Everlife.Game
{
    public sealed class EditorOptions { public Sim sim; public List<Sim> others; public string title; public List<string> stages; public Action<Sim> onDone; public Action onCancel; }

    /// <summary>The character editor (src/ui/editor.ts): changes the person directly, the figure on the Studio follows. Cancel puts everything back.</summary>
    public sealed class Editor
    {
        public static readonly (string id, string name)[] Tabs =
        {
            ("alap", "Alapok"), ("face", "Arc"), ("eyes", "Szem"), ("brows", "Szemöldök"), ("nose", "Orr"), ("mouth", "Száj"), ("ears", "Fül"), ("bor", "Bőr"), ("haj", "Haj"), ("szakall", "Szakáll"), ("smink", "Smink, szemüveg"), ("body", "Test"), ("ruha", "Ruhák"), ("alsonemu", "Alsónemű"), ("ekszer", "Ékszerek"), ("szemelyiseg", "Személyiség"), ("csalad", "Rokonság"),
        };
        static readonly HashSet<string> Sculpting = new HashSet<string> { "face", "eyes", "brows", "nose", "mouth", "ears", "body" }, FaceTabs = new HashSet<string> { "face", "eyes", "brows", "nose", "mouth", "ears", "bor", "haj", "szakall", "smink", "ekszer" };

        readonly App app; readonly EditorOptions o; readonly Sim s; readonly Studio studio; readonly string backup; bool sculptOn = true; string outfit = "hetkoznapi";
        public readonly Ui View, Body = El("div.ed-body"), TabRow = El("div.tabs"); public string Tab { get; private set; } = "alap";
        static LookTables L => LookTables.All; Appearance A => s.appearance; Makeup M => s.appearance.makeup;

        public Editor(App app, EditorOptions o)
        {
            this.app = app; this.o = o; s = o.sim; studio = app.Game.Studio; backup = Json.Write(s); app.Game.InStudio = true; studio.Reset(); app.Editor = this;
            Ui under = null, bald = null; under = Btn("Ruha nélkül, alsóneműben", () => { studio.ViewUnder = under.On = !studio.ViewUnder; studio.Refresh(); }, "small"); bald = Btn("Haj nélkül", () => { studio.ViewBald = bald.On = !studio.ViewBald; studio.Refresh(); }, "small");
            View = El("section.editor", El("header", El("h2", o.title), El("div.row", o.onCancel != null ? Btn("Mégse", Cancel, "ghost") : null, Btn("Kész", Done, "primary"))), TabRow, El("div.ed-view", under, bald), Body); View.Label = "Karakterszerkesztő"; app.Root.Add(View); Draw(); studio.Frame(false); Inset();
        }
        /// <summary>The figure stands in the part of the screen that the editor leaves free. The view calls it when sizes change.</summary>
        public void Inset() { var (w, h) = app.Measure(View); bool wide = app.ScreenW > 820 || app.Low; studio.InsetLeft = wide ? w : 0; studio.InsetBottom = wide ? 0 : h; }
        void Close() { studio.Close(); app.Game.InStudio = false; app.Editor = null; View.Remove(); }
        public void Cancel() { var old = Json.Read<Sim>(backup); foreach (var f in typeof(Sim).GetFields()) f.SetValue(s, f.GetValue(old)); Close(); o.onCancel?.Invoke(); }
        public void Done() { string a = s.firstName.Trim(), b = s.lastName.Trim(); s.firstName = a != "" ? a : "Névtelen"; s.lastName = b != "" ? b : "Család"; Create.FixStage(s); Close(); o.onDone(s); }

        void Show() { studio.ForceUnder = Tab == "alsonemu"; studio.Refresh(); studio.Set(s.appearance, s.stage, Tab == "ruha" ? outfit : "hetkoznapi"); }
        public void SetTab(string id) { bool same = Tab == id; Tab = id; studio.Frame(FaceTabs.Contains(id), same ? (double?)null : id == "nose" ? 0.62 : id == "ears" ? 1.1 : 0); Draw(); }
        /// <summary>Writes the page again; the view keeps the scroll position, except when another tab was opened.</summary>
        void Draw()
        {
            if (studio.Part != "" && BodyParts.Of(studio.Part)?.face != FaceTabs.Contains(Tab)) studio.Unpick(); studio.SculptOn = Sculpting.Contains(Tab) && sculptOn;
            TabRow.Replace(Tabs.Select(t => Key("", t.id == Tab, () => SetTab(t.id), t.name))); Body.Replace(Page()); Show();
        }
        object[] Page()
        {
            switch (Tab)
            {
                case "alap": return Basics(); case "bor": return SkinPage(); case "haj": return HairPage(); case "szakall": return BeardPage(); case "smink": return MakeupPage(); case "ekszer": return JewelPage(); case "alsonemu": return UnderPage(); case "ruha": return ClothesPage(); case "szemelyiseg": return Personality(); case "csalad": return Relatives(); default: return PartPage(Tab);
            }
        }

        // ---- pieces ----
        static Ui Sec(string title, params object[] k) => El("section.ed-sec", El("h3", title), k);
        Ui Head(string title, Action reset, Action random) => El("div.part-head", El("h3", title), El("div.row", Btn(Of(Icon("reset", 18), "Alaphelyzet"), () => { reset(); Draw(); }, "small"), Btn(Of(Icon("dice", 18), "Véletlen"), () => { random(); Draw(); }, "small")));
        Ui Chips(IEnumerable<(string, string)> options, string cur, Action<string> f) => OneOf("div.chips", "chip", options, cur, v => { f(v); Show(); });
        Ui Chips(IEnumerable<List<string>> options, string cur, Action<string> f) => Chips(options.Select(x => (x[0], x[1])), cur, f);
        Ui Sl(string label, double v, double a, double b, Action<double> f) => Slider(label, v, a, b, 0.01, x => { f(x); Show(); }, Signed);
        Ui Colors(IEnumerable<string> l, string cur, Action<string> f) => Swatches(l, cur ?? l.First(), c => { f(c); Show(); });
        static List<string> RandomTraits() => Js.Sort(Db.T.TRAITS.ToList(), (a, b) => Js.Random() - 0.5).Take(3).Select(t => t.id).ToList();

        /// <summary>Shaping directly on the figure, with the mouse or a finger.</summary>
        Ui SculptBox()
        {
            Ui box = null; void Again() { var p = box.Parent; if (p == null) return; int i = 0; while (p.Kids[i] != box) i++; box.Remove(); p.Insert(i, SculptBox()); }
            bool face = FaceTabs.Contains(Tab), on = studio.SculptOn; var undo = Btn(Of(Icon("undo", 18), "Vissza"), () => studio.Undo(), "small", !studio.CanUndo); studio.OnPart = Again; studio.OnSculpt = () => undo.Off = !studio.CanUndo; var part = BodyParts.Of(studio.Part);
            box = El(on ? "section.sculpt on" : "section.sculpt", El("div.part-head", El("h3", "Formálás egérrel vagy ujjal"), Btn(on ? "Kikapcsolom" : "Bekapcsolom", () => { studio.SculptOn = sculptOn = !studio.SculptOn; Again(); }, on ? "small" : "small primary"))); if (!on) return box;
            return box.Add(El("p.hint", part != null ? "Most csak ezt formálod: " + part.name + ". A többi rész nem mozdul. Másik részhez kattints rá a figurán." : "Kattints a figurán arra a részre, amelyiket formálni szeretnéd, vagy válaszd ki itt."), Chips(BodyParts.All.Where(r => r.face == face).Select(r => (r.id, r.name)), studio.Part, v => studio.Pick(v)),
                Segmented(new[] { (Studio.Pull, "Húzás"), (Studio.Swell, "Teltebb, laposabb"), (Studio.Smooth, "Visszasimítás") }, studio.SculptMode, v => { studio.SculptMode = v; Again(); }), El("p.hint", studio.SculptMode == Studio.Pull ? "A megfogott rész arra mozdul, amerre húzod." : studio.SculptMode == Studio.Swell ? "Felfelé húzva kidomborodik, lefelé húzva laposabb lesz." : "Simogasd végig, ahol az eredeti formát kéred vissza."),
                Slider("Mekkora részt mozgasson", studio.BrushSize, 0, 1, 0.01, v => studio.BrushSize = v, v => v < 0.25 ? "apró" : v < 0.6 ? "közepes" : "nagy"), El("div.row", Flag(Btn(studio.Mirror ? "Mindkét oldalt" : "Csak azt az oldalt", () => { studio.Mirror = !studio.Mirror; Again(); }, "small"), studio.Mirror), undo, Btn(part != null ? "Eredeti forma" : "Mind törlése", () => studio.Clear(face), "small")));
        }
        static Ui Flag(Ui b, bool on) { b.On = on; return b; }

        // ---- pages ----
        object[] Basics()
        {
            string body = A.baseBody; return Of(El("div.two", Field("Vezetéknév", TextInput(s.lastName, v => s.lastName = v)), Field("Keresztnév", TextInput(s.firstName, v => s.firstName = v))), Sec("Test", Segmented(new[] { ("female", "Női"), ("male", "Férfi") }, body, SetBody)),
                Sec("Életszakasz", Chips((o.stages ?? Names.Stages.ToList()).Select(x => (x, Db.T.STAGE_INFO[x].name)), s.stage, v => { s.stage = v; s.daysInStage = 0; Create.FixStage(s); }), El("p.hint", "A figura kinézete az életkorral magától változik.")),
                Sec("Magasság", Slider("Magasság", A.height, 0.9, 1.1, 0.005, v => { A.height = v; Show(); }, Percent)), Btn(Of(Icon("dice"), "Teljesen véletlen karakter"), () => { s.appearance = Create.RandomAppearance(A.baseBody); s.traits = RandomTraits(); Draw(); }, "wide"));
        }
        /// <summary>The other body keeps everything that fits: skin, eyes, colours, shape and height.</summary>
        void SetBody(string v) { var old = A; var n = Create.DefaultAppearance(v); n.skin = old.skin; n.eyeColor = old.eyeColor; n.hair.color = old.hair.color; n.hair.color2 = old.hair.color2; n.morphs = old.morphs; n.sculpt = old.sculpt; n.presets = old.presets; n.height = old.height; s.appearance = n; Show(); }
        object[] SkinPage() => Of(Head("Bőr", () => A.skin = new Skin { tone = Db.T.SKIN_TONES[2], blush = 0.35 }, () => A.skin = Create.RandomAppearance(A.baseBody).skin), Colors(Db.T.SKIN_TONES, A.skin.tone, c => A.skin.tone = c),
            Sl("Világosság", A.skin.lightness, -1, 1, v => A.skin.lightness = v), Sl("Árnyalat (hűvös – meleg)", A.skin.warmth, -1, 1, v => A.skin.warmth = v), Sl("Pír", A.skin.blush, 0, 1, v => A.skin.blush = v), Sl("Szeplő", A.skin.freckles, 0, 1, v => A.skin.freckles = v), Sl("Anyajegy", A.skin.moles, 0, 1, v => A.skin.moles = v), Sl("Ráncok", A.skin.wrinkles, 0, 1, v => A.skin.wrinkles = v));
        object[] HairPage()
        {
            var h = A.hair; return Of(Head("Haj", () => A.hair = Create.DefaultAppearance(A.baseBody).hair, () => { var n = Create.RandomAppearance(A.baseBody).hair; n.style = Js.Pick(Db.T.HAIRS).id; A.hair = n; }), L.HAIR_GROUPS.Select(g => El("div", El("h4", g), Chips(Db.T.HAIRS.Where(x => x.group == g).Select(x => (x.id, x.name)), h.style, v => { A.hair.style = v; Draw(); }))), El("h4", "Hajszín"), Colors(Db.T.HAIR_COLORS, h.color, c => A.hair.color = c),
                El("h4", "Festés"), Segmented(new[] { ("egyszinu", "Egyszínű"), ("melir", "Melír"), ("ombre", "Átmenetes") }, h.mode, v => { A.hair.mode = v; Show(); Draw(); }), h.mode != "egyszinu" ? Colors(Db.T.HAIR_COLORS, h.color2, c => A.hair.color2 = c) : El("span"), Sl("Hossz", h.length, -1, 1, v => A.hair.length = v), Sl("Dússág", h.volume, -1, 1, v => A.hair.volume = v),
                Sec("Frufru", Chips(Db.T.BANGS, h.bangs ?? "nincs", v => { A.hair.bangs = v; Draw(); }), (h.bangs ?? "nincs") != "nincs" ? Sl("Frufru hossza", h.bangLen ?? 0, -1, 1, v => A.hair.bangLen = v) : null), Sec("Kilógó tincsek", Chips(Db.T.STRANDS, h.strands ?? "nincs", v => { A.hair.strands = v; Draw(); }), (h.strands ?? "nincs") != "nincs" ? Sl("Tincsek hossza", h.strandLen ?? 0, -1, 1, v => A.hair.strandLen = v) : null));
        }
        object[] BeardPage() => Of(Head("Szakáll, bajusz", () => A.facialHair = new StyleColor { style = "nincs", color = A.hair.color }, () => A.facialHair.style = Js.Pick(Db.T.BEARDS)[0]), Chips(Db.T.BEARDS, A.facialHair.style, v => A.facialHair.style = v), El("h4", "Szín"), Colors(Db.T.HAIR_COLORS, A.facialHair.color, c => A.facialHair.color = c), El("p.hint", "Gyerekeknél nem látszik, felnőve jelenik meg."));
        void Eyes() { if (M.eyes < 0.1) { M.eyes = 0.6; Draw(); } }
        void Lips() { if (M.lips < 0.1) { M.lips = 0.7; Draw(); } }
        object[] MakeupPage() => Of(Head("Smink és szemüveg", () => { A.makeup = new Makeup { lips = 0, lipColor = L.LIP_COLORS[0], eyes = 0 }; A.glasses = new StyleColor { style = "nincs", color = "#33302e" }; }, () => { A.makeup = Js.Pick(L.LOOKS).m.Clone(); A.glasses.style = Js.Random() < 0.3 ? Js.Pick(Db.T.GLASSES)[0] : "nincs"; }),
            El("h4", "Kész sminkek"), El("div.chips", L.LOOKS.Select(l => Key("chip", false, () => { A.makeup = l.m.Clone(); Draw(); }, l.name))),
            Sec("Szempilla", Chips(L.LASHES, M.lash ?? "termeszetes", v => M.lash = v), Sl("Hossza", M.lashLen ?? 0, -1, 1, v => M.lashLen = v), Colors(new[] { "#120c0a", "#3a2418", "#1d2540", "#40203a" }, M.lashColor, c => M.lashColor = c)), Sec("Szemkihúzás", Chips(L.LINERS, M.liner ?? "nincs", v => M.liner = v), Colors(new[] { "#17100f", "#4a2d1e", "#2a3560", "#2f5a48", "#6a3350", "#f2efe8" }, M.linerColor, c => M.linerColor = c)),
            Sec("Szemhéjfesték", Chips(L.SHADOW_STYLES, M.shadowStyle ?? "lagy", v => { M.shadowStyle = v; Eyes(); }), Sl("Erőssége", M.eyes, 0, 1, v => M.eyes = v), Colors(L.SHADOW_COLORS, M.shadow, c => { M.shadow = c; Eyes(); })), Sec("Rúzs", Chips(L.LIP_STYLES, M.lipStyle ?? "teljes", v => { M.lipStyle = v; Lips(); }), Sl("Erőssége", M.lips, 0, 1, v => M.lips = v), Colors(L.LIP_COLORS, M.lipColor, c => { M.lipColor = c; Lips(); })),
            Sec("Pirosító", Chips(L.BLUSH_STYLES, M.blushStyle ?? "lagy", v => { M.blushStyle = v; if ((M.blush ?? 0) == 0) { M.blush = 0.5; Draw(); } }), Sl("Erőssége", M.blush ?? 0, 0, 1, v => M.blush = v), Colors(new[] { "#d9797a", "#e58f78", "#c9606f", "#d98fa6", "#b5634f", "#a34f63" }, M.blushColor, c => M.blushColor = c)),
            Sec("Bőrsmink", Sl("Alapozó", M.@base ?? 0, 0, 1, v => M.@base = v), Sl("Árnyékolás", M.contour ?? 0, 0, 1, v => M.contour = v), Sl("Ragyogás", M.glow ?? 0, 0, 1, v => M.glow = v)), Sec("Szemüveg", Chips(Db.T.GLASSES, A.glasses.style, v => A.glasses.style = v)));
        object[] JewelPage()
        {
            Jewel J() => A.jewel ?? (A.jewel = new Jewel { style = "nincs", color = "#d9b45a" }); return Of(Head("Ékszerek", () => A.jewel = new Jewel { style = "nincs", color = "#d9b45a" }, () => A.jewel = new Jewel { style = Js.Pick(L.JEWELS.Take(12).ToList())[0], color = Js.Pick(new[] { "#d9b45a", "#d6d9dd" }), ear = Js.Pick(L.EARS)[0], wrist = Js.Pick(L.WRISTS)[0], ring = Js.Pick(L.RINGS)[0] }),
                Sec("Nyaklánc", Chips(L.JEWELS, J().style, v => J().style = v)), Sec("Fülbevaló", Chips(L.EARS, J().ear ?? "nincs", v => J().ear = v)), Sec("Karkötő, óra", Chips(L.WRISTS, J().wrist ?? "nincs", v => J().wrist = v)), Sec("Gyűrű", Chips(L.RINGS, J().ring ?? "nincs", v => J().ring = v)), El("h4", "Anyaga"), Chips(new[] { ("#d9b45a", "Arany"), ("#d6d9dd", "Ezüst"), ("#d9a08a", "Rozéarany"), ("#8a5a34", "Fa") }, J().color, v => J().color = v));
        }
        static bool IsYoung(string st) => st == "ujszulott" || st == "ovodas" || st == "kisiskolas" || st == "kamasz";
        object[] UnderPage()
        {
            bool f = A.baseBody == "female", y = IsYoung(s.stage); Under U() => A.under ?? (A.under = new Under { top = "triko", bottom = "short", colors = new List<string> { "#f1ece2", "#f1ece2" } });
            return Of(El("h3", "Alsónemű"), El("p.hint", y ? "Gyerekeknél és kamaszoknál mindig trikó és rövidnadrág." : "Ezt a lapot nézve a ruha nem látszik."), !y && f ? Sec("Felső", Chips(L.UNDER_TOPS, U().top, v => U().top = v)) : null, !y ? Sec("Alsó", Chips(L.UNDER_LOWS, U().bottom, v => U().bottom = v)) : null,
                f || y ? Sec("Felső színe", Colors(L.CLOTH_COLORS, U().colors[0], c => U().colors[0] = c)) : null, Sec("Alsó színe", Colors(L.CLOTH_COLORS, U().colors[1], c => U().colors[1] = c)));
        }

        // ---- clothes ----
        static readonly (string, string)[] Slots = { ("Felső", "felso"), ("Alsó", "also"), ("Egyrészes", "egybe"), ("Zokni, harisnya", "zokni"), ("Cipő", "cipo"), ("Kabát, kardigán", "kabat"), ("Kendő, sapka, sál", "fej") };
        static string SlotOf(OutfitItem i) => Db.Cloth[i.id].slot;
        static OutfitItem Wear(ClothDef d) => new OutfitItem { id = d.id, colors = d.colors.ToList(), pat = d.pat };
        /// <summary>Clothes offered for this person: right body, right age, and in the church outfit only what may be worn there.</summary>
        bool Fits(ClothDef c)
        {
            bool kid = s.stage == "ovodas" || s.stage == "kisiskolas" || s.stage == "ujszulott"; if (c.pap || (IsYoung(s.stage) && Db.T.YOUNG.Has(c.id)) || (!string.IsNullOrEmpty(c.sex) && c.sex != (A.baseBody == "female" ? "f" : "m")) || (c.kid && !kid && s.stage != "kamasz")) return false;
            return outfit != "templom" || !(c.slot == "felso" || c.slot == "also" || c.slot == "egybe") || More.ChurchFault(new[] { c.id, c.slot == "also" ? "ing" : c.slot == "felso" ? "szovet" : c.id }) == "";
        }
        /// <summary>Puts on a piece: what it replaces comes off, and nobody stays without a top or bottom.</summary>
        public void PutOn(string id)
        {
            var d = Db.Cloth[id]; var l = A.outfits[outfit].items.Where(x => { string q = SlotOf(x); return q != d.slot && !(d.slot == "egybe" && (q == "felso" || q == "also")) && !((d.slot == "felso" || d.slot == "also") && q == "egybe"); }).ToList(); l.Add(Wear(d));
            if (d.slot == "felso" && !l.Any(x => SlotOf(x) == "also")) l.Add(new OutfitItem { id = "farmer", colors = Db.Cloth["farmer"].colors.ToList() }); if (d.slot == "also" && !l.Any(x => SlotOf(x) == "felso")) l.Add(new OutfitItem { id = "polo", colors = Db.Cloth["polo"].colors.ToList() }); A.outfits[outfit].items = l; Draw();
        }
        object[] ClothesPage()
        {
            var it = A.outfits[outfit].items; string fault = outfit == "templom" ? More.ChurchFault(it.Select(i => i.id)) : "";
            return Of(Head("Ruhák", () => A.outfits[outfit] = Create.RandomOutfits(A.baseBody, () => 0.5)[outfit], () => A.outfits[outfit] = Create.RandomOutfits(A.baseBody)[outfit]), Chips(Names.Outfits.Select(k => (k, L.OUTFIT_NAMES[k])), outfit, v => { outfit = v; Draw(); }), El("p.hint", outfit == "templom" ? (fault != "" ? "Így nem lehet belépni a templomba: " + fault + "." : "Ebben a ruhában beléphet a templomba.") : "A karakter magától átöltözik, amikor kell."),
                Slots.Select(q => Slot(q.Item1, q.Item2, it)));
        }
        Ui Slot(string name, string slot, List<OutfitItem> it) => El("section.ed-sec", El("h3", name), El("div.chips", slot == "zokni" || slot == "kabat" || slot == "fej" ? Key("chip", !it.Any(i => SlotOf(i) == slot), () => { A.outfits[outfit].items = it.Where(i => SlotOf(i) != slot).ToList(); Draw(); }, "Nincs") : null, L.CLOTHES.Where(c => c.slot == slot && Fits(c)).Select(c => Key("chip", it.Any(i => i.id == c.id), () => PutOn(c.id), c.name))),
            it.Where(i => SlotOf(i) == slot).Select(i =>
            {
                var d = Db.Cloth[i.id]; void Pat(string v) => i.pat = v == "sima" ? null : v;
                return Of((Db.T.SEWING.Has(i.id) && d.slot != "cipo") || i.id == "fejkendo" || i.id == "sal" ? El("div", El("h4", d.name + ": minta"), Chips(L.PATTERNS, i.pat ?? "sima", Pat)) : null, L.PATTERNED.Contains(i.id) ? El("div", El("h4", d.name + ": minta"), Chips(new[] { ("sima", "Egyszínű"), ("mintas", "Mintás") }, i.pat ?? "sima", Pat)) : null,
                    d.parts.Select((p, k) => El("div", El("h4", d.name + ": " + p.ToLowerInvariant() + " színe"), Colors(L.CLOTH_COLORS, i.colors[k], c => i.colors[k] = c))));
            }));

        // ---- personality and relatives ----
        /// <summary>At most three traits: a fourth one pushes out the first.</summary>
        public void ToggleTrait(string id) { if (!s.traits.Remove(id)) { if (s.traits.Count >= 3) s.traits.RemoveAt(0); s.traits.Add(id); } Draw(); }
        object[] Personality()
        {
            var F = Db.T.FAV; var f = s.favorites; Ui Sel(string label, IEnumerable<string> l, string cur, Action<string> set, Map<string> names = null) => Field(label, Select(l.Select(x => (x, names?[x] ?? x)), cur, set));
            return Of(Head("Jellemvonások (" + s.traits.Count + "/3)", () => s.traits = new List<string>(), () => { s.traits = RandomTraits(); s.aspiration = Js.Pick(Db.T.ASPIRATIONS).id; }), El("div.cards2", Db.T.TRAITS.Select(t => Key("pick", s.traits.Contains(t.id), () => ToggleTrait(t.id), El("b", t.name), El("small", t.desc)))),
                Sec("Életcél", El("div.cards2", Db.T.ASPIRATIONS.Select(a => Key("pick", s.aspiration == a.id, () => { if (s.aspiration != a.id) { s.aspiration = a.id; s.aspirationDone = false; } Draw(); }, El("b", a.name), El("small", a.desc))))),
                Sec("Kedvencek", El("div.two", Sel("Szín", F.color.Select(c => c[0]), f.color, v => f.color = v), Sel("Étel", F.food, f.food, v => f.food = v), Sel("Zene", F.music, f.music, v => f.music = v), Sel("Hobbi", F.hobby, f.hobby, v => f.hobby = v, Db.T.SKILLS), Sel("Nem szereti", F.dislike, f.dislike, v => f.dislike = v))));
        }
        /// <summary>What x is to this person: semmi, szulo, gyerek or par.</summary>
        public void SetRelation(Sim x, string v)
        {
            if (s.partnerId == x.id) { s.partnerId = null; x.partnerId = null; } s.parentIds = s.parentIds.Where(i => i != x.id).ToList(); x.parentIds = x.parentIds.Where(i => i != s.id).ToList();
            if (v == "par") { foreach (var q in new[] { s, x }) { var old = o.others.Concat(new[] { s }).FirstOrDefault(z => z.id == q.partnerId); if (old != null) old.partnerId = null; } s.partnerId = x.id; x.partnerId = s.id; }
            if (v == "szulo") s.parentIds = Last2(s.parentIds, x.id); if (v == "gyerek") x.parentIds = Last2(x.parentIds, s.id); Draw();
        }
        static List<string> Last2(List<string> l, string id) { var r = new List<string>(l) { id }; while (r.Count > 2) r.RemoveAt(0); return r; }
        object[] Relatives()
        {
            if (o.others.Count == 0) return Of(El("p.hint", "Ha már többen vannak a családban, itt adhatod meg, ki kinek a kije."));
            return Of(El("p.hint", "Ki kicsodája " + (s.firstName != "" ? s.firstName : "a karakter") + " számára?"), o.others.Select(x =>
            {
                string cur = s.partnerId == x.id ? "par" : s.parentIds.Contains(x.id) ? "szulo" : x.parentIds.Contains(s.id) ? "gyerek" : "semmi"; var l = new List<(string, string)> { ("semmi", "Lakótárs"), ("szulo", "Szülője"), ("gyerek", "Gyermeke") }; if (Rules.IsAdult(s) && Rules.IsAdult(x)) l.Add(("par", "Párja"));
                return Field(x.FullName, Select(l, cur, v => SetRelation(x, v)));
            }), El("p.hint", "A testvérek a közös szülőkből maguktól kiderülnek."));
        }
        /// <summary>Face, eyes, brows, nose, mouth, ears, body: shaping, basic types and sliders.</summary>
        object[] PartPage(string id)
        {
            var P = Db.T.PARTS.Find(x => x.id == id); return Of(SculptBox(), Head(P.name, () => { foreach (var k in P.sliders) A.morphs.Remove(k[0]); }, () => Create.RandomPart(A, id)), El("h4", "Alaptípus"), Chips(P.presets.Select(x => (x.id, x.name)), A.presets?[P.id], v => A.presets[P.id] = v),
                id == "eyes" ? El("div", El("h4", "Szemszín"), Colors(Db.T.EYE_COLORS.Select(c => c[1]), A.eyeColor, c => A.eyeColor = c)) : El("span"), El("h4", "Finomítás"), P.sliders.Select(k => Sl(k[1], A.morphs[k[0]], -1, 1, v => A.morphs[k[0]] = v)));
        }
    }
}
