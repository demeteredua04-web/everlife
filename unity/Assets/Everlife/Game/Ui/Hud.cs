using System;
using System.Collections.Generic;
using System.Linq;
using Everlife.Core;
using Everlife.Geometry;
using static Everlife.Game.Kit;

namespace Everlife.Game
{
    /// <summary>Money, clock, speed, and the round buttons on the right: menu, church, walls, follow. Skip is the big "until morning" button.</summary>
    public sealed class TopBar
    {
        readonly App app; readonly Ui money = El("b"), time = El("b"), day = El("small"), speeds = El("div.speeds"), menu, church, walls, follow; int shown = -9; bool? away; public readonly Ui View, Skip;
        static readonly string[] Icons = { "pause", "play", "ff", "fff" }, Names = { "Szünet", "Normál sebesség", "Gyors: négyszeres", "Nagyon gyors: tizenkétszeres" };
        internal TopBar(App a)
        {
            app = a; var g = a.Game; menu = Btn(Icon("menu"), () => new GameMenu(app), "round", false, "Menü: mentés, kilépés", "Menü: mentés, kilépés"); church = Btn(Icon("church"), () => app.Church(), "round", false, "Templomba megyünk", "Templomba megyünk");
            walls = Btn(Icon("wall"), () => app.CycleWalls(), "round", false, "Falak nézete"); follow = Btn(Icon("target"), () => { g.Following = !g.Following; app.Refresh(); }, "round", false, "Kamera kövesse a kiválasztottat");
            View = El("div.top", El("div.pill money", Icon("coin"), money), El("div.pill clock", El("div", time, day)), speeds, El("div.views", menu, church, walls, follow)); Skip = Btn(Of(Icon("ff"), "Ugrás reggelig"), () => { g.Boost = true; app.Refresh(); }, "primary skip");
        }
        internal void Stale() => shown = -9;
        public void SetSpeed(int n) { app.St.time.speed = n; app.Game.Boost = false; app.Refresh(); }
        internal void Draw()
        {
            var g = app.Game; var st = g.State; var t = st.time; money.Say(Js.Fmt(st.money)); time.Say(Clock.Text(t.minute)); day.Say(Clock.Weekdays[Clock.Weekday(t.day)] + ", " + t.day + ". nap");
            int sp = g.Frozen ? -1 : t.speed; if (sp != shown) { shown = sp; speeds.Clear(); for (int i = 0; i < 4; i++) { int n = i; speeds.Add(new Ui(UiKind.Button, "button") { On = sp == n, Off = g.Frozen, Label = Names[n], Click = () => SetSpeed(n) }.Add(Icon(Icons[n], 20))); } }
            follow.On = g.Following; church.Hidden = !(g.Mode == Modes.Live || g.Mode == Modes.Family); bool o = st.outing != null; if (away != o) { away = o; church.Replace(Icon(o ? "home" : "church")); church.On = o; church.Label = church.Title = o ? "Hazamegyünk" : "Templomba megyünk"; }
            Skip.Hidden = !(!g.Frozen && !g.Boost && app.E.AllAsleep && (t.minute > 1200 || t.minute < 330));
        }
    }

    /// <summary>Which storey is shown, and the view from outside; in the church outside, eye height, from above.</summary>
    public sealed class LevelBox
    {
        readonly App app; public readonly Ui View = El("div.levels"); (int, int, bool, bool, bool)? key; internal LevelBox(App a) { app = a; View.Label = "Melyik szint látszik"; }
        internal void Stale() => key = null;
        Ui B(object t, string label, bool on, Action f) => new Ui(UiKind.Button, "button") { On = on, Label = label, Title = label, Click = () => { app.Game.Beep(Sounds.Tap); app.Game.Following = false; f(); app.Refresh(); } }.Add(t);
        internal void Draw()
        {
            var g = app.Game; if (g.Engine == null) return; var k = (g.LevelCount, g.Level, g.Outside, g.Eye, g.InChurch); if (key == k) return; key = k;
            if (g.InChurch) { View.Replace(B(Icon("church"), "A templom kívülről", g.Outside, () => g.SetLevel(0, true)), B(Icon("eye"), "Belülről, szemmagasságból", g.Eye, () => g.SetEye()), B(Icon("alaprajz"), "Belülről, fölülnézetből", !g.Outside && !g.Eye, () => g.SetLevel(0))); return; }
            View.Replace(B(Icon("house"), "Az egész ház kívülről", g.Outside, () => g.SetLevel(g.Level, !g.Outside))); if (g.LevelCount > 1) for (int i = g.LevelCount - 1; i >= 0; i--) { int n = i; View.Add(B(n > 0 ? N(n) : "F", n > 0 ? n + ". emelet" : "Földszint", !g.Outside && g.Level == n, () => g.SetLevel(n))); }
        }
    }

    /// <summary>Camera buttons that are always at hand, even with a tool or furniture in hand: turning and zooming while pressed, view from above, and a stick for moving.</summary>
    public sealed class CamPad
    {
        readonly GameSession g; public readonly Ui View, Stick, Knob;
        Ui Hold(string icon, string label, Action on, Action off) { var b = Btn(Icon(icon), null, "round", false, label, label); b.Press = on; b.Release = off; return b; }
        internal CamPad(App a)
        {
            g = a.Game; Knob = El("i", Icon("move")); Stick = El("div.stick", Knob); Stick.Title = "Húzd arra, amerre menni szeretnél"; Stick.Label = "Kamera mozgatása";
            View = El("div.campad", Hold("turnl", "Forgatás balra", () => g.PadTurn = -1, () => g.PadTurn = 0), Hold("turnr", "Forgatás jobbra", () => g.PadTurn = 1, () => g.PadTurn = 0), Hold("plus", "Közelebb", () => g.PadZoom = -1, () => g.PadZoom = 0), Hold("minus", "Távolabb", () => g.PadZoom = 1, () => g.PadZoom = 0),
                Btn(Icon("top"), () => g.Camera.TopView(), "round", false, "Felülnézet be vagy ki", "Felülnézet be vagy ki"), Stick);
        }
        /// <summary>The stick was touched.</summary>
        public void StickDown(double dx, double dy, double radius) { g.Following = false; StickMove(dx, dy, radius); }
        /// <summary>dx, dy: from the middle of the stick, pixels. Moves the knob (Knob.X, Knob.Y).</summary>
        public void StickMove(double dx, double dy, double radius) { double l = Js.Hypot(dx, dy); if (l == 0) l = 1; double k = Math.Min(1, l / radius); g.PadX = dx / l * k; g.PadY = dy / l * k; Knob.X = g.PadX * radius * 0.55; Knob.Y = g.PadY * radius * 0.55; }
        public void StickUp() { g.PadX = g.PadY = 0; Knob.X = Knob.Y = 0; }
    }

    /// <summary>The five main buttons: life, building, shopping, family, settings.</summary>
    public sealed class NavBar
    {
        readonly App app; public readonly Ui View = El("nav.nav"); string shown; internal NavBar(App a) { app = a; View.Label = "Módok"; } internal void Stale() => shown = null;
        static readonly string[,] Modes5 = { { Modes.Live, "Élet", "heart" }, { Modes.Build, "Építés", "wall" }, { Modes.Buy, "Vásárlás", "sofa" }, { Modes.Family, "Család", "people" }, { Modes.Setup, "Beállítások", "gear" } };
        /// <summary>Family and settings close when tapped again.</summary>
        public void Tap(string m) { var g = app.Game; g.Beep(Sounds.Tap); app.SetMode(g.Mode == m && (m == Modes.Family || m == Modes.Setup) ? Modes.Live : m); }
        internal void Draw()
        {
            string mode = app.Game.Mode; if (shown == mode) return; shown = mode; app.Hud.Note = mode; View.Clear();
            for (int i = 0; i < 5; i++) { string m = Modes5[i, 0]; View.Add(Key("", m == mode, () => Tap(m), Icon(Modes5[i, 2]), El("span", Modes5[i, 1]))); }
        }
    }

    /// <summary>Portraits of the family; the ring has the colour of the mood.</summary>
    public sealed class FaceStrip
    {
        readonly App app; public readonly Ui View = El("div.strip"); string key = ""; readonly System.Text.StringBuilder sb = new System.Text.StringBuilder(); internal FaceStrip(App a) { app = a; } internal void Stale() => key = "";
        public void Tap(Sim m) { var g = app.Game; if (g.Selected == m.id) { app.ShowSim(m); return; } g.Select(m.id); if (m.location == "home") g.LookAt(m); app.Refresh(); }
        internal void Draw()
        {
            var ms = app.E.Members; double now = app.E.Now; sb.Length = 0; foreach (var m in ms) sb.Append(m.id).Append(m.stage).Append(m.firstName).Append(m.location).Append(Rules.MoodColor(Rules.Mood(m, now))).Append(','); string k = sb.Append(app.Game.Selected).ToString(); if (k == key) return; key = k; View.Clear();
            foreach (var m in ms) { string c = Rules.MoodColor(Rules.Mood(m, now)); var b = Key("face" + (m.location != "home" ? " away" : ""), m.id == app.Game.Selected, () => Tap(m), Img(Picture.Of(m)), El("span", m.firstName)); b.Color = Rules.MoodHex(c); b.Label = m.firstName + ": " + Rules.MoodName(c); View.Add(b); }
        }
    }

    /// <summary>Messages at the edge of the screen: at most four, each for 6.5 seconds. Tapping one goes to the person it is about.</summary>
    public sealed class Toasts
    {
        public const double Seconds = 6.5; readonly App app; public readonly Ui View = El("div.toasts"); readonly List<(Ui, double)> life = new List<(Ui, double)>(); double clock; internal Toasts(App a) { app = a; }
        internal void Show(string text, string kind, string simId)
        {
            var s = !string.IsNullOrEmpty(simId) && app.E != null ? app.St.sims[simId] : null; Ui t = null; t = Key("toast " + kind, false, () => { t.Remove(); if (s != null && app.E != null && app.E.Present.Contains(s)) app.Game.LookAt(s); }, s != null ? Img(Picture.Of(s)) : null, El("span", text));
            View.Add(t); while (View.Kids.Count > 4) View.Kids[0].Remove(); life.Add((t, clock + Seconds));
        }
        internal void Tick(double dt) { clock += dt; for (int i = life.Count - 1; i >= 0; i--) if (life[i].Item2 <= clock + 1e-9) { life[i].Item1.Remove(); life.RemoveAt(i); } }
    }

    /// <summary>What people say, above their heads: the four nearest to the camera, not covering each other. X, Y is the top left corner; Number is where the tail points, from the left.</summary>
    public sealed class Bubbles
    {
        readonly App app; public readonly Ui View = El("div.bubbles"); readonly Dictionary<string, Ui> shown = new Dictionary<string, Ui>(); List<Engine.Said> says = new List<Engine.Said>(); internal Bubbles(App a) { app = a; }
        struct Line { public string id, text; public double d, x, y; } readonly List<Line> lines = new List<Line>(); readonly List<(double x, double y, double w, double h)> boxes = new List<(double, double, double, double)>(); readonly List<string> gone = new List<string>();
        internal void Clear() { shown.Clear(); View.Clear(); says.Clear(); }
        /// <summary>Time to ask the simulation again who says what; ten times a second is enough.</summary>
        internal bool Due = true;
        static bool Silent(string t) { if (t.Length == 0) return false; foreach (char c in t) if (c != '…' && c != '.') return false; return true; }
        internal void Draw()
        {
            var g = app.Game; bool show = g.Engine != null && !g.Boost && !g.InStudio && (g.Mode == Modes.Live || g.Mode == Modes.Family) && !app.Hud.Hidden; lines.Clear(); boxes.Clear(); if (Due) { Due = false; if (g.Engine != null) says = g.Engine.Speech(); else says.Clear(); }
            if (show)
            {
                for (int i = 0; i < says.Count; i++) { bool again = false; for (int k = i + 1; k < says.Count; k++) if (says[k].simId == says[i].simId) again = true; if (again || !g.World.BubbleAt(says[i].simId, out var p)) continue; double d = (p - g.Camera.Position).Length; if (!g.Camera.Screen(p, out double x, out double y) || !(d < 38)) continue; int at = lines.Count; while (at > 0 && lines[at - 1].d > d) at--; lines.Insert(at, new Line { id = says[i].simId, text = Silent(says[i].text) ? "♥" : says[i].text, d = d, x = x, y = y }); }
                if (lines.Count > 4) lines.RemoveRange(4, lines.Count - 4);
                foreach (var l in lines)
                {
                    if (!shown.TryGetValue(l.id, out var el)) { el = El("div.bubble", ""); shown[l.id] = el; View.Add(el); } el.Say(l.text); var (fw, h) = app.Measure(el); double w = fw / 2, X = Math.Max(w + 6, Math.Min(app.ScreenW - w - 6, l.x)), Y = l.y - h - 12;
                    for (int n = 0; n < 3; n++) foreach (var b in boxes) if (Math.Abs(b.x - X) < b.w + w + 6 && Y < b.y + b.h + 6 && Y + h + 6 > b.y) Y = b.y - h - 8; boxes.Add((X, Y, w, h)); el.X = Js.Round(X - w); el.Y = Js.Round(Y); el.Number = Js.Round(w + l.x - X);
                }
            }
            if (shown.Count == lines.Count) return; gone.Clear(); foreach (var k in shown.Keys) { bool here = false; foreach (var l in lines) if (l.id == k) here = true; if (!here) gone.Add(k); } foreach (var k in gone) { shown[k].Remove(); shown.Remove(k); }
        }
    }
}
