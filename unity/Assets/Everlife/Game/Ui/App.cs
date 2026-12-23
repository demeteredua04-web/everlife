using System;
using System.Collections.Generic;
using System.Linq;
using Everlife.Core;
using Everlife.Geometry;
using static Everlife.Game.Kit;

namespace Everlife.Game
{
    /// <summary>
    /// The whole interface as data (src/ui/app.ts). Root holds everything that is on the screen, in drawing order; every screen, panel and menu has its own class.
    /// The view draws Root, tells the size of the screen (Resize) and of things it has laid out (Measure), and calls Tick once per frame.
    /// </summary>
    public sealed class App
    {
        public readonly GameSession Game; public readonly Ui Root = El("div.ui"), Hud = El("div.hud");
        public readonly TopBar Top; public readonly LevelBox Levels; public readonly CamPad Pad; public readonly NavBar Nav; public readonly FaceStrip Strip; public readonly Toasts Toasts; public readonly Bubbles Bubbles; public readonly Dock Dock; public readonly TurnScreen Turn;
        /// <summary>The open panel, the open small menu and the open editor, if any.</summary>
        public Panel Panel { get; private set; } public PopupMenu Pop { get; private set; } public Editor Editor;
        /// <summary>Names of the baby box, the start screen etc. are in Root; this one is kept for the view's convenience.</summary>
        public StartScreen StartScreen;

        // ---- what the view tells ----
        public double ScreenW { get; private set; } = 1280; public double ScreenH { get; private set; } = 720;
        /// <summary>A phone lying on its side: menus and panels stand at the sides.</summary>
        public bool Low { get; private set; }
        /// <summary>Size of an element in pixels, as last laid out.</summary>
        public Func<Ui, (double w, double h)> Measure = u => (0, 0);
        /// <summary>The keyboard focus is on a button (then the space key presses that button).</summary>
        public bool ButtonFocused;
        /// <summary>Something in the panel is being pressed or typed into: it is not redrawn meanwhile.</summary>
        public bool PanelBusy;
        /// <summary>Puts a text on the clipboard; false if that is not possible.</summary>
        public Func<string, bool> Copy = s => false;

        internal string LastDish = ""; internal string SimTab = "allapot"; internal bool FacesStale { set { if (value) Strip.Stale(); } }
        double speechT = 1; int cooldown;

        public App(GameSession game)
        {
            Game = game; var g = game; Top = new TopBar(this); Levels = new LevelBox(this); Pad = new CamPad(this); Nav = new NavBar(this); Strip = new FaceStrip(this); Toasts = new Toasts(this); Bubbles = new Bubbles(this); Dock = new Dock(this); Turn = new TurnScreen(); Hud.Hidden = true;
            Hud.Add(Top.View, Top.Skip, Pad.View, Levels.View, Dock.View, El("div.bottom", Strip.View, Nav.View)); Root.Add(Bubbles.View, Hud, Toasts.View);
            g.OnHud = Refresh; g.OnMail = () => Open(new MailPanel(this)); g.OnChange = () => { Strip.Stale(); Refresh(); RedrawPanel(); if (g.Mode == Modes.Build) Dock.Build(); }; g.OnMsg = t => Toast(t);
            g.OnEvent = e => { Toast(e.text, e.kind, e.simId); if (e.kind == "jo" || e.kind == "csalad") g.Beep(Sounds.Good); else if (e.kind == "penz") g.Beep(Sounds.Money); else if (e.kind == "rossz") g.Beep(Sounds.Bad); };
            g.OnTapSim = (s, heart) => { ClosePop(); if (heart || s.id == g.Selected) ShowSim(s); else PersonMenu.Open(this, s); };
            g.OnTapObject = (o, x, y) => { if (g.Mode == Modes.Buy || g.Mode == Modes.Build) Dock.Object(o); else ObjectMenu.Open(this, o, x, y); };
            g.OnTapGround = (x, z, px, py) => { ClosePop(); if (g.Mode == Modes.Live && g.Selected != null) GroundMenu.Open(this, x, z, px, py); else if (g.Mode == Modes.Buy || g.Mode == Modes.Build) Dock.Draw(); };
            g.OnGhost = () => Dock.Draw(); g.OnKey = Key; g.OnFrame = Bubbles.Draw; g.OnLevel = () => { Levels.Stale(); Levels.Draw(); if (g.Mode == Modes.Build) Dock.Build(); };
            Start();
        }
        public Engine E => Game.Engine; public GameState St => Game.State;
        /// <summary>The selected person.</summary>
        public Sim Sel => Game.Selected != null ? St.sims[Game.Selected] : null;
        internal bool Tight => ScreenW <= 820;

        /// <summary>Size of the window in interface pixels. touch: the main way of pointing is a finger.</summary>
        public void Resize(double w, double h, bool touch)
        {
            ScreenW = w; ScreenH = h; Low = w > h && h <= 520; Game.Camera.Resize(w, h); Game.Studio.Width = w; Game.Studio.Height = h; Editor?.Inset();
            bool up = w <= h && w <= 600 && touch; if (up != Game.Upright) { if (up) Root.Add(Turn.View); else Turn.View.Remove(); Game.Upright = up; if (E != null) Refresh(); }
        }
        /// <summary>Once per frame, with the real seconds passed.</summary>
        public void Tick(double elapsed) { Toasts.Tick(elapsed); if ((speechT += elapsed) >= 0.1) { speechT = 0; Bubbles.Due = true; } Game.Tick(elapsed); }

        /// <summary>Back to the start screen.</summary>
        public void Start() { Hud.Hidden = true; ClosePanel(); ClosePop(); StartScreen.Open(this); }
        /// <summary>A game was loaded or started: the usual screen comes up.</summary>
        internal void Begin()
        {
            StartScreen = null; E.OnBaby = b => new BabyBox(this, b); Hud.Hidden = false; Strip.Stale(); Top.Stale(); Nav.Stale(); Bubbles.Clear(); E.OnChurch = (a, b) => ChurchBox.Open(this, a, b); Dock.View.Clear(); Refresh();
            if (St.time.day == 1 && St.time.minute < 490) new HelpBox(this);
            if (Game.Lot.walls.Count == 0) { St.time.speed = 0; Refresh(); Toast("Üres a telek, ezért megállítottam az időt. Az Építés gombbal húzz fel egy szobát, a Vásárlásban vegyél ágyat, hűtőt, WC-t, zuhanyt."); }
        }
        public void Toast(string text, string kind = "info", string simId = null) => Toasts.Show(text, kind, simId);
        /// <summary>Saves and says whether it worked.</summary>
        public void SaveNow() => Toast(Game.Save() ? "Elmentve. Innen folytathatod legközelebb." : "A böngésző nem engedi a mentést. A Beállításokban másold ki a mentéskódot!");

        void Key(string k)
        {
            var g = Game; if (g.Engine == null || g.InStudio) return; var t = g.State.time;
            if (k == " ") { if (g.Mode != Modes.Build && g.Mode != Modes.Buy && !ButtonFocused) t.speed = t.speed != 0 ? 0 : 1; } else if (k == "1" || k == "2" || k == "3") t.speed = k[0] - '0';
            else if (k == "escape") { if (g.Ghost != null) g.CancelGhost(); else if (Pop != null) ClosePop(); else ClosePanel(); } Refresh();
        }
        public void CycleWalls()
        {
            string n = Game.WallMode == WallModes.Cut ? WallModes.Up : Game.WallMode == WallModes.Up ? WallModes.Down : WallModes.Cut; Game.SetWalls(n); Toast(n == WallModes.Cut ? "Falak: kivágott nézet" : n == WallModes.Up ? "Falak: teljes magasság" : "Falak: leengedve");
        }
        public void SetMode(string m)
        {
            var g = Game; if (St.outing != null && (m == Modes.Build || m == Modes.Buy)) { Toast("A templomot nem lehet átépíteni. Otthon újra építhetsz."); return; }
            ClosePop(); ClosePanel(); g.SetMode(m); Dock.View.Clear(); Refresh(); if (m == Modes.Build || m == Modes.Buy) Dock.Draw(); if (m == Modes.Family) Open(new FamilyPanel(this)); if (m == Modes.Setup) Open(new SettingsPanel(this));
        }
        /// <summary>Brings the numbers and buttons up to date; the game calls it four times a second.</summary>
        public void Refresh()
        {
            Levels.Draw(); var g = Game; if (g.Engine == null) return; Top.Draw(); Nav.Draw();
            bool dock = g.Mode == Modes.Build || g.Mode == Modes.Buy; g.Camera.Lift = Low ? 0 : dock ? Measure(Dock.View).h + 60 : Panel != null && Tight ? ScreenH * 0.6 : 0; g.Camera.Side = !Low ? 0 : (dock ? Measure(Dock.View).w + 8 : Panel != null ? Measure(Panel.View).w + 8 : 0) - 84;
            bool live = g.Mode == Modes.Live || g.Mode == Modes.Family; Strip.View.Hidden = !live; if (!live) return; Strip.Draw(); if (Panel != null && Panel.Live && (cooldown = (cooldown + 1) % 4) == 0) RedrawPanel();
        }

        // ---- panels and menus ----
        public void Open(Panel p) { Panel?.View.Remove(); Root.Add(p.View); Panel = p; Hud.Style = "hud has-panel"; p.Redraw(); }
        public void ClosePanel() { Panel?.View.Remove(); Panel = null; Hud.Style = "hud"; if (Game.Mode == Modes.Family || Game.Mode == Modes.Setup) Game.BackToLive(); }
        void RedrawPanel() { if (Panel != null && Panel.Live && !PanelBusy) Panel.Redraw(); }
        public void ShowSim(Sim s) { if (Game.Mode != Modes.Live) { Game.BackToLive(); Dock.View.Clear(); } Open(new SimPanel(this, s)); }
        public void ClosePop() { Pop?.View.Remove(); Pop = null; }
        internal void Popup(string title, double x, double y, List<PopItem> items, Action back = null) { ClosePop(); Pop = new PopupMenu(this, title, x, y, items, back); Root.Add(Pop.View); Pop.Place(); }
        public void Confirm(string title, string text, string yes, Action f) => new ConfirmBox(this, title, text, yes, f);
        /// <summary>Church, or home from there.</summary>
        public void Church() => ChurchBox.Open(this);
        internal bool HasCrib => Game.Lot.objects.Values.Any(o => o.defId == "kisagy");
    }
}
