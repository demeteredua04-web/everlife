using System;
using System.Collections.Generic;
using System.Linq;
using Everlife.Core;
using Everlife.Geometry;
using static Everlife.Game.Kit;

namespace Everlife.Game
{
    /// <summary>One line of a small menu. off: greyed out, and note says why.</summary>
    public sealed class PopItem { public string label, note, icon; public bool off; public Action f; }

    /// <summary>A small menu near the place that was tapped.</summary>
    public sealed class PopupMenu
    {
        readonly App app; public readonly Ui View; public readonly string Title; public readonly List<PopItem> Items;
        /// <summary>Wanted middle of the menu on the screen; Place turns it into the top left corner (View.X, View.Y).</summary>
        public readonly double X, Y;
        internal PopupMenu(App a, string title, double x, double y, List<PopItem> items, Action back)
        {
            app = a; Title = title; Items = items; X = x; Y = y;
            View = El("div.pop", El("header", back != null ? Btn(Icon("back", 18), back, "round ghost tiny", false, "Vissza") : null, El("b", title), Btn(Icon("close", 18), () => app.ClosePop(), "round ghost tiny", false, "Bezárás")),
                El("div.pop-l", items.Select(i => { var b = Key("", false, () => Choose(i), i.icon != null ? El("span.pi", Icon(i.icon, 20), i.label) : (object)i.label, string.IsNullOrEmpty(i.note) ? null : El("small", i.note)); b.Off = i.off; return b; })));
        }
        public void Choose(PopItem i) { if (i.off) return; app.ClosePop(); app.Game.Beep(Sounds.Tap); i.f?.Invoke(); }
        /// <summary>Puts it on the screen. The view calls it again when it knows the real size.</summary>
        public void Place() { var (w, h) = app.Measure(View); bool L = app.Low; View.X = Math.Max(L ? 96 : 8, Math.Min(app.ScreenW - w - 8, X - w / 2)); View.Y = Math.Max(L ? 8 : 64, Math.Min(app.ScreenH - h - (L ? 8 : 96), Y - h / 2)); }
    }

    /// <summary>What the selected person can do with a piece of furniture.</summary>
    public static class ObjectMenu
    {
        public static void Open(App app, PlacedObject o, double x, double y)
        {
            var s = app.Sel; if (s == null || s.location != "home" || s.stage == "ujszulott") { app.Toast(s != null ? (s.stage == "ujszulott" ? "Egy kisbaba ezt még nem tudja használni." : s.firstName + " most nincs itthon.") : "Előbb válassz valakit alul."); return; }
            var def = Db.Obj[o.defId]; app.Popup(o.defId == "etel" ? (Db.Recipes[o.state.food]?.name ?? "Étel") + ", " + (o.state.portions ?? 0) + " adag" + (o.state.bad ? " (megromlott)" : "") : def.name, x, y, Items(app, s, o, x, y));
        }
        /// <summary>The lines of the menu; x, y: where a menu opened from here should be.</summary>
        public static List<PopItem> Items(App app, Sim s, PlacedObject o, double x = 0, double y = 0)
        {
            var e = app.E; var def = Db.Obj[o.defId]; string kind = Db.KindOf(o.defId); var items = new List<PopItem>();
            void Walk(string id, string recipe = null) { if (e.Command(s, id, new QueuedAction { targetObjectId = o.id, recipe = recipe })) app.Refresh(); }
            foreach (var id in def.actions)
            {
                var a = Db.Action[id]; var ok = e.Available(s, a, o); bool cook = a.special == "fozes";
                if (id == "foetel")
                {
                    var f = Home.Fridge(e).Where(d => !d.bad).ToList(); foreach (var d in f) { var R0 = Db.Recipes[d.food]; items.Add(new PopItem { label = (R0?.name ?? "Maradék") + ": " + d.portions + " adag", note = (R0 != null && R0.cold ? "Hidegen is jó" : "Megmelegíti") + ", még " + N(Math.Max(1, Math.Ceiling((Db.KeepCold - (e.Now - d.born)) / 1440))) + " napig jó", f = () => Walk(id, d.food) }); }
                    if (f.Count == 0) items.Add(new PopItem { label = "Nincs maradék", note = "A megmaradt ételt az asztalról lehet ide eltenni", off = true }); continue;
                }
                var n = new List<string>(); if (!cook && a.cost != 0) n.Add(N(a.cost) + " krajcár"); if (a.income != null) n.Add("pénzt hoz"); if (!string.IsNullOrEmpty(a.skill)) n.Add(Db.T.SKILLS[a.skill]); if (cook) n.Add("Étel és adag választása");
                items.Add(new PopItem { label = id == "kapcsolas" ? (o.state.off ? "Felkapcsolás" : "Lekapcsolás") : a.label, note = ok.ok ? string.Join(", ", n) : ok.why, off = !ok.ok, f = cook ? () => new CookBox(app, s, o, id) : (Action)(() => Walk(id)) });
            }
            if (def.light != null && def.actions.Contains("kapcsolas")) items.Add(new PopItem { label = o.state.auto ? "Önműködő: bekapcsolva" : "Önműködő: kikapcsolva", note = "Magától felgyullad, ha valaki a szobában van, és elalszik, ha mindenki kiment", f = () => { o.state.auto = !o.state.auto; e.OnLights(); app.Toast(o.state.auto ? "Ez a lámpa mostantól magától kapcsol." : "Ezt a lámpát mostantól kézzel kell kapcsolni."); } });
            if (e.Present.Any(p => p != s && p.stage != "ujszulott")) foreach (var id in def.actions) if (Db.Together.Contains(id) && id != "nezegetes" && id != "pihenes") items.Add(new PopItem { label = "Együtt: " + Db.Action[id].label.ToLowerInvariant(), note = "Te választod ki, kik csinálják", icon = "people", f = () => TogetherBox.Open(app, s, o, id) });
            if (kind == "postalada" && app.St.mail != null && app.St.mail.Any(m => m.read)) items.Add(new PopItem { label = "Korábbi levelek", note = "Levelek és számlák", f = () => app.Open(new MailPanel(app)) });
            if (o.defId == "telefon") items.Add(new PopItem { label = "Vendég meghívása", note = "Egy szomszéd átjön", f = () => GuestMenu.Open(app, x, y) });
            if (o.defId == "kisagy") foreach (var b in e.Members.Where(m => m.seat?.objectId == o.id)) items.Insert(0, new PopItem { label = b.firstName + " megnézése", note = "Etetés, pelenkázás, ringatás", f = () => app.ShowSim(b) });
            return items;
        }
    }

    /// <summary>Neighbours who can be invited.</summary>
    public static class GuestMenu
    {
        public static void Open(App app, double x, double y) => app.Popup("Kit hívunk át?", x, y, app.St.sims.Values.Where(q => !app.E.IsMember(q) && q.location == "away" && q.stage != "ujszulott" && !app.St.memorial.Any(m => m.name == q.FullName)).Select(q =>
        {
            double f = app.Sel != null ? Rules.Rel(app.St, app.Sel.id, q.id).friendship : 0; return new PopItem { label = q.FullName, note = Db.T.STAGE_INFO[q.stage].name + (f != 0 ? ", barátság " + R(f) : ""), f = () => { if (app.E.Invite(q.id) == null) app.Toast("Egyszerre legfeljebb 3 vendég lehet nálatok."); } };
        }).ToList());
    }

    /// <summary>Tapped the ground: go there.</summary>
    public static class GroundMenu
    {
        public static void Open(App app, double x, double z, double px, double py)
        {
            var s = app.Sel; int cx = Js.Floor(x), cz = Js.Floor(z); if (s == null || s.location != "home" || s.stage == "ujszulott" || !app.E.nav.Free(cx, cz)) return;
            app.Popup(s.firstName, px, py, new List<PopItem> { new PopItem { label = "Menj ide", f = () => { app.E.Command(s, "odamegy", new QueuedAction { cell = new Cell(cx, cz) }); app.Refresh(); } } });
        }
    }

    /// <summary>Tapped someone: groups of topics, in each the things the selected person can say or do, those that are not possible last with the reason.</summary>
    public static class PersonMenu
    {
        public static void Open(App app, Sim b, double? px = null, double? py = null)
        {
            var a = app.Sel; var g = app.Game; app.ClosePanel(); if (g.Mode != Modes.Live) app.SetMode(Modes.Live); if (a == null || a == b || a.location != "home" || a.stage == "ujszulott") { app.ShowSim(b); return; }
            Lots.Lift(g.Lot, b.position.z, out double ly, out double lz, out _); g.Camera.Screen(new V3(b.position.x, 1 + ly, lz), out double sx, out double sy); double x = px ?? sx, y = py ?? sy; var groups = new Map<List<PopItem>>();
            foreach (var d in Db.Social.Values)
            {
                var ok = app.E.SocialAllowed(a, b, d); if (!ok.ok && string.IsNullOrEmpty(ok.why)) continue; if (!groups.Has(d.group)) groups[d.group] = new List<PopItem>();
                groups[d.group].Add(new PopItem { label = d.label, note = ok.why, off = !ok.ok, f = () => { app.E.Command(a, d.id, new QueuedAction { targetSimId = b.id }); app.Refresh(); } });
            }
            void Root()
            {
                var l = groups.Select(q => new PopItem { label = q.Key, note = q.Value.Count(i => !i.off) + " lehetőség", icon = More.GroupIcon[q.Key] ?? "chat", f = () => app.Popup(q.Key, x, y, Js.Sort(q.Value, (u, w) => (u.off ? 1 : 0) - (w.off ? 1 : 0)), Root) }).ToList();
                l.Add(new PopItem { label = "Részletek", note = b.firstName + " hangulata, kapcsolatai", icon = "heart", f = () => app.ShowSim(b) }); if (app.E.IsMember(b)) l.Add(new PopItem { label = "Őt irányítom", icon = "target", f = () => { g.Select(b.id); app.Refresh(); } });
                app.Popup(a.firstName + " és " + b.firstName, x, y, l);
            }
            Root();
        }
    }

    /// <summary>Changing how old someone is.</summary>
    public static class StageMenu
    {
        public static void Open(App app, Sim s)
        {
            var e = app.E; var l = Names.Stages.Select(x => new PopItem { label = Db.T.STAGE_INFO[x].name, note = Db.T.STAGE_INFO[x].desc, off = x == s.stage, f = () =>
            {
                if ((x == "ujszulott" || x == "ovodas" || x == "kisiskolas") && !e.Members.Any(m => m != s && Rules.CanCare(m))) { app.Toast("Kell mellé egy nagyobb családtag."); return; }
                e.LeaveSeat(s); e.ClearQueue(s); Rules.SetStage(s, x); if (x == "ujszulott") { s.location = "home"; e.PlaceBaby(s); } app.FacesStale = true; app.Open(new FamilyPanel(app));
            } }).ToList();
            l.Add(new PopItem { label = s.agingEnabled ? "Öregedés kikapcsolása nála" : "Öregedés bekapcsolása nála", f = () => { s.agingEnabled = !s.agingEnabled; app.Toast(s.agingEnabled ? s.firstName + " újra öregszik." : s.firstName + " nem öregszik tovább."); } });
            app.Popup(s.firstName + " életszakasza", app.ScreenW / 2, app.ScreenH / 2, l);
        }
    }
}
