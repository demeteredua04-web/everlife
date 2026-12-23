using System;
using System.Collections.Generic;
using System.Text;
using Everlife.Game;
using UnityEngine;
using UnityEngine.UIElements;

namespace Everlife.Unity
{
    /// <summary>
    /// Draws the interface: one element of Unity's UI Toolkit for every Ui in App.Root, kept up to date through Version and KidsVersion. The looks are in Resources/UI/Everlife.uss, under the class names of the browser game.
    /// When a menu is written again, the elements that are there already get the new contents, so scroll positions, pressed buttons and moving bars stay as they are.
    /// </summary>
    public sealed class UiView
    {
        /// <summary>One Ui on the screen. outer is what stands in the parent, v carries the looks, inside holds the contents (in things that scroll these are three different elements).</summary>
        sealed class Node { public Ui ui; public Node parent; public VisualElement outer, v, inside; public ScrollView scroll; public IconBox icon; public string shape, looks; public string[] worn = new string[0]; public int ver = -1, kids = -1, words = int.MinValue, weight = 500, high = 140; public List<Node> list = new List<Node>(); public Texture picture; public bool open; }

        readonly App app; readonly Thumbs thumbs; readonly PanelSettings settings; readonly UIDocument doc; readonly VisualElement root, top, above; readonly Node tree; readonly Dictionary<Ui, Node> map = new Dictionary<Ui, Node>(); readonly List<Node> icons = new List<Node>(), pictures = new List<Node>(); readonly WordBox tip = new WordBox("", "tip");
        /// <summary>Fills the screen behind every button and panel: whatever nothing else takes is for the game.</summary>
        public VisualElement Area { get; }
        /// <summary>Somebody is typing into a field, so letters are not for the game.</summary>
        public bool Typing => Inside<TextField>(root.focusController?.focusedElement as VisualElement);
        double time, tipAt = -1, looked; string scaleClass = "ts100"; Vector4 safe; double lastW, lastH; float lastScale; Rect lastPart; bool low, tight, touch, restack; Ui tipFor; Vector2 mouse; string editorTab; bool pressed; Node spinner; FontProof proof;

        public UiView(App app, Thumbs thumbs, GameObject host)
        {
            this.app = app; this.thumbs = thumbs; settings = ScriptableObject.CreateInstance<PanelSettings>(); settings.name = "Everlife"; settings.themeStyleSheet = Resources.Load<ThemeStyleSheet>("UI/Everlife"); settings.scaleMode = PanelScaleMode.ConstantPixelSize; settings.scale = Boot.Scale; settings.sortingOrder = 10;
            bool was = host.activeSelf; host.SetActive(false); doc = host.AddComponent<UIDocument>(); doc.panelSettings = settings; host.SetActive(was); root = doc.rootVisualElement; root.pickingMode = PickingMode.Ignore; root.Add(proof = new FontProof());
            root.style.position = Position.Absolute; root.style.left = root.style.top = root.style.right = root.style.bottom = 0; foreach (var n in new[] { "UI/Everlife", "UI/EverlifeText" }) { var s = Resources.Load<StyleSheet>(n); if (s != null) root.styleSheets.Add(s); else Debug.LogError("No style sheet " + n); }
            Area = new VisualElement { name = "Game" }; Area.AddToClassList("area"); top = new VisualElement { name = "Interface", pickingMode = PickingMode.Ignore }; above = new VisualElement { name = "Above", pickingMode = PickingMode.Ignore }; top.AddToClassList("top-layer"); top.AddToClassList(scaleClass); above.AddToClassList("top-layer"); above.AddToClassList(scaleClass); tip.style.display = DisplayStyle.None; root.Add(Area); root.Add(top); root.Add(above); above.Add(tip); tree = new Node { ui = app.Root, outer = top, v = top, inside = top, shape = "root" };
            app.Measure = u => map.TryGetValue(u, out var n) && n.v.layout.width > 0 ? (n.v.layout.width, n.v.layout.height) : (0, 0); app.Copy = s => { GUIUtility.systemCopyBuffer = s; return true; }; app.Game.OnTextScale = TextScale;
            root.RegisterCallback<PointerDownEvent>(e => { pressed = true; root.RemoveFromClassList("keys"); HideTip(); }, TrickleDown.TrickleDown); root.RegisterCallback<PointerUpEvent>(e => pressed = false, TrickleDown.TrickleDown); root.RegisterCallback<PointerCancelEvent>(e => pressed = false, TrickleDown.TrickleDown);
            root.RegisterCallback<PointerMoveEvent>(Hover, TrickleDown.TrickleDown); root.RegisterCallback<KeyDownEvent>(e => { if (e.keyCode == KeyCode.Tab) root.AddToClassList("keys"); }, TrickleDown.TrickleDown);
            // arrow keys and WASD move the camera, they must not jump from button to button
            root.RegisterCallback<NavigationMoveEvent>(e => { if (e.direction == NavigationMoveEvent.Direction.Next || e.direction == NavigationMoveEvent.Direction.Previous) return; e.StopPropagation(); root.focusController?.IgnoreEvent(e); }, TrickleDown.TrickleDown);
        }

        // ---- size ----
        /// <summary>w, h: the screen in points; touch: the player uses a finger. May be called every frame: it does something only when one of these, the density or the safe part of the screen has changed.</summary>
        public void Resize(double w, double h, bool touch)
        {
            touch |= TestTouch; var part = Boot.Size.x > 0 ? Rect.zero : Screen.safeArea; float dense = Boot.Scale; if (w == lastW && h == lastH && touch == this.touch && dense == lastScale && part == lastPart) return; lastW = w; lastH = h; lastScale = dense; lastPart = part; settings.scale = dense; app.Resize(w, h, touch); this.touch = touch; bool l = app.Low, t = !l && w <= 820; root.EnableInClassList("tiny", w <= 400); root.EnableInClassList("touch", touch); root.EnableInClassList("mouse", !touch); if (l != low || t != tight) { low = l; tight = t; root.EnableInClassList("low", low); root.EnableInClassList("tight", tight); root.EnableInClassList("wide", !low && !tight); Again(); }
            // safe: how much to keep free at the left, top, right and bottom
            safe = Boot.Size.x > 0 ? TestEdges : new Vector4(part.xMin, Screen.height - part.yMax, Screen.width - part.xMax, part.yMin) / dense; foreach (var n in tree.list) Fit(n); foreach (var n in map.Values) Limit(n);
        }
        /// <summary>For pictures taken by a tool: draws on top of what is in this texture instead of the screen; and edges to keep free, as on a phone with round corners.</summary>
        public void DrawTo(RenderTexture t) { settings.targetTexture = t; settings.clearColor = false; }
        public static Vector4 TestEdges; public static bool TestTouch;
        /// <summary>All elements are made anew (another layout needs other things to scroll).</summary>
        void Again() { CloseAbove(); top.Clear(); map.Clear(); icons.Clear(); pictures.Clear(); tree.list.Clear(); tree.kids = -1; spinner = null; }
        void TextScale(double v) { string c = "ts" + Mathf.RoundToInt((float)v * 100); if (c == scaleClass) return; foreach (var e in new[] { top, above }) { e.RemoveFromClassList(scaleClass); e.AddToClassList(c); } scaleClass = c; }
        /// <summary>Heights that depend on the height of the screen; what does not fit is scrolled.</summary>
        void Limit(Node n)
        {
            float H = (float)app.ScreenH; switch (First(n.ui.Style)) { case "sheet": n.v.style.maxHeight = low ? Length.Percent(100) : new Length(H * (tight ? 0.5f : 0.46f)); break; case "pop-l": n.v.style.maxHeight = low ? H - 90 : H * 0.46f; break; case "card": n.v.style.maxHeight = low ? H - 16 : H * 0.9f; break;
                // beside the panel at the right while building or buying on a phone
                case "views": n.v.style.right = low && (app.Hud.Note == "epites" || app.Hud.Note == "vasarlas") ? new StyleLength(Mathf.Min(350, 0.43f * ((float)app.ScreenW - safe.x - safe.z)) + 8) : new StyleLength(StyleKeyword.Null); break; }
        }
        /// <summary>Keeps things clear of cameras and round corners of the screen. Backgrounds still reach its edges.</summary>
        void Fit(Node n)
        {
            string c = First(n.ui.Style); var o = n.outer.style; if (c == "hud" || c == "toasts" || (c == "panel" && !tight)) { o.left = safe.x; o.top = safe.y; o.right = safe.z; o.bottom = safe.w; return; }
            if (c == "editor") { n.v.style.paddingLeft = tight ? 0 : safe.x; n.v.style.paddingTop = tight ? 0 : safe.y; n.v.style.paddingBottom = safe.w; } else if (c == "panel") n.v.style.paddingBottom = safe.w; else if (c == "start" || c == "page" || c == "modal") { float room = c != "modal" ? 0 : low ? 8 : 16; n.v.style.paddingLeft = safe.x + room; n.v.style.paddingRight = safe.z + room; n.v.style.paddingTop = safe.y + room; n.v.style.paddingBottom = safe.w + room; }
        }

        // ---- every frame ----
        /// <summary>After App.Tick.</summary>
        public void Tick(double dt)
        {
            if (proof?.Next() is string wrong) { Debug.LogWarning("Interface: Unity draws " + wrong + " with other letters, so the standard text generator takes over."); root.style.unityTextGenerator = TextGeneratorType.Standard; proof.RemoveFromHierarchy(); proof = null; }
            time += dt; var e = app.Editor; if (e != null && editorTab != e.Tab) { bool had = editorTab != null; editorTab = e.Tab; if (had && map.TryGetValue(e.Body, out var b) && b.scroll != null) b.scroll.scrollOffset = Vector2.zero; if (map.TryGetValue(e.TabRow, out var r) && r.scroll != null) top.schedule.Execute(() => { foreach (var k in r.list) if (k.ui.On) r.scroll.ScrollTo(k.outer); }).ExecuteLater(30); } else if (e == null) editorTab = null;
            Sync(tree); if (restack) { restack = false; Restack(tree); } foreach (var n in icons) n.icon.Check(); if (time - looked > 0.2 || dt == 0) { looked = time; foreach (var n in pictures) Look(n); }
            var f = root.focusController?.focusedElement as VisualElement; app.ButtonFocused = Inside<Tap>(f); app.PanelBusy = app.Panel != null && map.TryGetValue(app.Panel.View, out var p) && ((pressed && Under(root.panel?.GetCapturingElement(PointerId.mousePointerId) as VisualElement, p.v)) || (f != null && Under(f, p.v) && (Inside<TextField>(f) || f is ChoiceBox || f.ClassListContains("s-hit")) && (pressed || Inside<TextField>(f))));
            if (tipFor != null && tipAt >= 0 && time >= tipAt) { tipAt = -1; tip.text = tipFor.Title; tip.style.display = DisplayStyle.Flex; tip.style.left = Mathf.Min(mouse.x + 12, (float)app.ScreenW - 270); tip.style.top = mouse.y + 40 > app.ScreenH ? mouse.y - 34 : mouse.y + 20; }
            if (spinner != null) { double t = time % 2.6 / 2.6, k = t < 0.25 ? 0 : t < 0.6 ? (t - 0.25) / 0.35 : 1; k = k * k * (3 - 2 * k); spinner.v.style.rotate = new Rotate(new Angle((float)(-90 * k))); }
        }
        static bool Inside<T>(VisualElement v) where T : VisualElement { for (; v != null; v = v.parent) if (v is T) return true; return false; }
        static bool Under(VisualElement v, VisualElement p) { for (; v != null; v = v.parent) if (v == p) return true; return false; }

        void Sync(Node n)
        {
            var u = n.ui; if (u.Version != n.ver) { n.ver = u.Version; Apply(n); } if (u.Hidden && n.parent != null) return;
            if (n.shape == "words" || n.shape == "rich" || n.shape == "bullet" || n.shape == "bubble") { int s = u.KidsVersion * 7919; foreach (var k in u.Kids) s += k.Version + k.KidsVersion * 31; if (s == n.words) return; string now = Shape(u); if (now == n.shape) { n.words = s; Say(n); return; } Swap(n, now); }
            if (n.shape == "part" || n.shape == "leaf") return; if (u.KidsVersion != n.kids) { if (n.parent != null) { string now = Shape(u); if (now != n.shape) { Swap(n, now); Sync(n); return; } } n.kids = u.KidsVersion; Kids(n); } for (int i = 0; i < n.list.Count; i++) Sync(n.list[i]);
        }
        /// <summary>The contents changed: the same Ui keeps its element, and a new one takes over a free one of the same sort.</summary>
        void Kids(Node n)
        {
            var want = n.ui.Kids; var old = n.list; var now = new List<Node>(want.Count); var free = new List<Node>(); var same = new HashSet<Ui>(want); foreach (var o in old) if (!same.Contains(o.ui)) free.Add(o); int f = 0;
            foreach (var u in want)
            {
                if (map.TryGetValue(u, out var k) && k.parent == n && old.Contains(k)) { now.Add(k); continue; } Node take = null; if (n.parent != null) { string s = Shape(u); for (int i = f; i < free.Count; i++) if (free[i].ui.Kind == u.Kind && free[i].ui.Tag == u.Tag && free[i].shape == s && Alike(free[i], u)) { take = free[i]; f = i + 1; free.RemoveAt(i); f--; break; } }
                if (take == null) { take = new Node { parent = n }; Build(take, u, Shape(u)); } else { if (map.TryGetValue(take.ui, out var m) && m == take) map.Remove(take.ui); take.ui = u; map[u] = take; take.ver = take.kids = -1; take.words = int.MinValue; if (take.v is Tap t && !(take.v is IPart)) Wire(t, u); } now.Add(take);
            }
            foreach (var o in free) Drop(o); n.list = now; for (int i = 0; i < now.Count; i++) { var o = now[i].outer; if (i >= n.inside.childCount || n.inside[i] != o) n.inside.Insert(i, o); } while (n.inside.childCount > now.Count) n.inside.RemoveAt(n.inside.childCount - 1); /* the style sheets cannot ask what stands before or after something */ for (int i = 0; i < now.Count; i++) { now[i].v.EnableInClassList("after-bar", i > 0 && now[i - 1].ui.Kind == UiKind.Bar); now[i].v.EnableInClassList("first", i == 0); } restack = true;
        }
        /// <summary>Space above and below, where one under another shares it in the browser (the larger one counts). The numbers are those of the style sheet.</summary>
        static (float above, float below) Space(Ui u) { switch (u.Tag) { case "h3": return (18, 8); case "h4": return (12, 6); } switch (First(u.Style)) { case "slider": case "field": case "dl": return (8, 8); case "chips": return u.Parent != null && Has(u.Parent, "set") ? (6, 6) : (0, 0); case "moodline": return (0, 4); case "tabs": return u.Parent != null && Has(u.Parent, "panel-b") ? (12, 0) : (0, 0); case "colors": case "note": return (10, 0); case "mail": return (0, 10); case "trait": return (0, 6); case "part-head": return (0, 8); case "page-h": return (0, 14); case "sculpt": return (0, 18); case "fam-grid": return (16, 16); } return (0, 0); }
        static bool Plain(Ui u) => (u.Tag == "div" || u.Tag == "section") && u.Kind == UiKind.Box && (u.Style == "" || First(u.Style) == "ed-sec" || First(u.Style) == "set");
        static bool Stacks(Ui u) { string c = First(u.Style); return c == "panel-b" || c == "ed-body" || c == "page-in" || Plain(u); }
        void Restack(Node box)
        {
            bool s = Stacks(box.ui); for (int i = 0; i < box.list.Count; i++)
            {
                var n = box.list[i]; if (s && (i > 0 || !Plain(box.ui))) { var t = n; while (Plain(t.ui) && t.list.Count > 0) t = t.list[0]; float a = Space(t.ui).above, b = 0; if (a > 0) { if (i > 0) { var p = box.list[i - 1]; while (Plain(p.ui) && p.list.Count > 0) p = p.list[p.list.Count - 1]; b = Space(p.ui).below; } t.v.style.marginTop = b > 0 ? Mathf.Max(0, a - b) : StyleKeyword.Null; } } Restack(n);
            }
        }
        static string First(string style) { int i = style.IndexOf(' '); return i < 0 ? style : style.Substring(0, i); }
        /// <summary>Messages and other things that come and go are never reused for one another; things that scroll only for exactly the same sort.</summary>
        static bool Alike(Node n, Ui u) => First(n.ui.Style) == First(u.Style) && First(u.Style) != "toast" && First(u.Style) != "bubble" && (n.scroll == null || n.ui.Style == u.Style);
        void Drop(Node n) { if (map.TryGetValue(n.ui, out var m) && m == n) map.Remove(n.ui); if (n.icon != null) icons.Remove(n); if (n.ui.Kind == UiKind.Picture) pictures.Remove(n); if (n == spinner) spinner = null; foreach (var k in n.list) Drop(k); }
        void Swap(Node n, string shape) { var p = n.outer.parent; int i = p.IndexOf(n.outer); p.RemoveAt(i); foreach (var k in n.list) Drop(k); n.list = new List<Node>(); Build(n, n.ui, shape); p.Insert(i, n.outer); n.ver = n.ui.Version; Apply(n); }

        // ---- making elements ----
        static bool Has(Ui u, string c) { string s = u.Style; int i = s.IndexOf(c, StringComparison.Ordinal); return i >= 0 && (i == 0 || s[i - 1] == ' ') && (i + c.Length == s.Length || s[i + c.Length] == ' '); }
        static bool Within(Ui u, string c) { for (u = u.Parent; u != null; u = u.Parent) if (Has(u, c)) return true; return false; }
        static bool OnlyText(Ui u) { foreach (var k in u.Kids) if (k.Kind != UiKind.Text) return false; return true; }
        string Shape(Ui u)
        {
            switch (u.Kind)
            {
                case UiKind.Text: case UiKind.Icon: case UiKind.Badge: case UiKind.Picture: case UiKind.Bar: case UiKind.Plan: return "leaf"; case UiKind.Slider: case UiKind.Toggle: case UiKind.Input: case UiKind.Area: case UiKind.Select: case UiKind.AnyColor: return "part"; case UiKind.Button: return "box";
            }
            if (u.Style == "bubble") return "bubble"; if (u.Tag == "summary") return "box"; if (u.Kids.Count == 1 && u.Kids[0].Kind == UiKind.Text) return u.Tag == "li" && u.Parent != null && Has(u.Parent, "help") ? "bullet" : "words";
            if ((u.Tag == "p" || (u.Tag == "li" && u.Parent != null && !Has(u.Parent, "reasons"))) && u.Kids.Count > 1) { bool text = false, flat = true; foreach (var k in u.Kids) if (k.Kind == UiKind.Text) text = true; else if (k.Kind != UiKind.Box || !(k.Tag == "b" || k.Tag == "small" || k.Tag == "span") || !OnlyText(k)) flat = false; if (text && flat) return u.Tag == "li" ? "bullet" : "rich"; }
            switch (First(u.Style))
            {
                case "start": case "page": case "panel-b": case "pop-l": case "ed-body": case "dishes": case "sheet": return "down"; case "card": return Has(u, "cook") ? "box" : "down";
                case "strip": return "side"; case "items": case "tools": return low ? "box" : "side"; case "tabs": return Within(u, "sheet") || (Within(u, "editor") && !(!low && !tight)) ? "side" : "box"; case "swatches": return Within(u, "color-row") ? "side" : "box"; case "queue": return tight ? "side" : "box"; case "stick": return "stick";
            }
            return "box";
        }
        void Build(Node n, Ui u, string shape)
        {
            n.ui = u; n.shape = shape; n.scroll = null; n.icon = null; n.looks = null; n.worn = new string[0]; n.picture = null; n.ver = n.kids = -1; n.words = int.MinValue; map[u] = n;
            switch (u.Kind)
            {
                case UiKind.Text: n.v = new WordBox(); break; case UiKind.Icon: case UiKind.Badge: n.v = n.icon = new IconBox(); icons.Add(n); break; case UiKind.Picture: n.v = new VisualElement { pickingMode = PickingMode.Ignore }; pictures.Add(n); break; case UiKind.Plan: n.v = new PlanBox(); break;
                case UiKind.Bar: { n.v = new VisualElement { pickingMode = PickingMode.Ignore }; var f = new VisualElement { pickingMode = PickingMode.Ignore }; f.AddToClassList("bar-fill"); n.v.Add(f); break; }
                case UiKind.Slider: n.v = new SlideBox(); break; case UiKind.Toggle: n.v = new SwitchBox(); break; case UiKind.Input: n.v = new TypeBox(false); break; case UiKind.Area: n.v = new TypeBox(true); break; case UiKind.Select: n.v = new ChoiceBox(this); break; case UiKind.AnyColor: n.v = new AnyColorBox(this); break;
                case UiKind.Button: { var t = new Tap(); Wire(t, u); n.v = t; if (Has(u, "add")) t.generateVisualContent += c => UiDashes.Draw(c, Hex("#b3cbb8"), 3, 22); break; }
                default:
                    if (shape == "words") n.v = new WordBox(); else if (shape == "rich") n.v = new WordBox { enableRichText = true }; else if (shape == "bullet") { n.v = new VisualElement { pickingMode = PickingMode.Ignore }; n.v.Add(new WordBox("•", "dot")); n.v.Add(new WordBox("", "dot-text") { enableRichText = true }); }
                    else if (shape == "bubble") { n.v = new VisualElement(); var q = new VisualElement { pickingMode = PickingMode.Ignore }; q.AddToClassList("tail"); n.v.Add(q); n.v.Add(new WordBox("", "said")); } else if (shape == "down" || shape == "side") n.v = n.scroll = Scroller(shape == "side", First(u.Style)); else if (shape == "stick") n.v = Stick(); else if (u.Tag == "summary") { var t = new Tap(() => { var d = n.parent; d.open = !d.open; d.v.EnableInClassList("open", d.open); }); n.v = t; } else n.v = new VisualElement();
                    if (!Solid(u)) n.v.pickingMode = PickingMode.Ignore; { var v = n.v; v.RegisterCallback<ClickEvent>(e => { if (e.target == v || (n.scroll != null && e.target == n.scroll.contentContainer)) n.ui.Tap(); }); } break;
            }
            n.v.userData = n; n.outer = n.v; n.inside = n.scroll != null ? n.scroll.contentContainer : n.v; Limit(n); string c = First(u.Style); if (c == "turn-ph") spinner = n; if (c == "pop" || c == "toast" || c == "bubble") { var v = n.v; v.AddToClassList("fresh"); v.schedule.Execute(() => v.RemoveFromClassList("fresh")).ExecuteLater(c == "toast" ? 20 : 45); }
            if (c == "pop") n.v.RegisterCallback<GeometryChangedEvent>(e => { if (app.Pop != null && app.Pop.View == n.ui) app.Pop.Place(); }); if (c == "editor") n.v.RegisterCallback<GeometryChangedEvent>(e => app.Editor?.Inset());
            if (c == "page-f" || (low && Has(u, "end") && n.parent != null && Has(n.parent.ui, "card"))) Stay(n.v); if (n.parent == tree) { n.outer = new VisualElement { pickingMode = PickingMode.Ignore }; n.outer.AddToClassList("layer"); if (c == "start") foreach (var part in new[] { "start-sky", "start-grass" }) { var p = new VisualElement { pickingMode = PickingMode.Ignore }; p.AddToClassList(part); n.outer.Add(p); } n.outer.Add(n.v); Fit(n); }
        }
        /// <summary>The last row of a long page or box: its buttons stay in sight at the bottom while the rest is scrolled.</summary>
        static void Stay(VisualElement v)
        {
            v.AddToClassList("stays"); ScrollView s = null; void Move() { if (s == null || v.panel == null) return; float end = s.contentContainer.layout.y + s.contentContainer.resolvedStyle.translate.y; for (var p = v; p != null && p != s.contentContainer; p = p.parent) end += p.layout.y; float over = end + v.layout.height - s.contentViewport.layout.height; v.style.translate = new Translate(0, -Mathf.Max(0, over)); }
            v.RegisterCallback<AttachToPanelEvent>(e => { for (var p = v.parent; p != null; p = p.parent) if (p is ScrollView q) { if (s != q) { s = q; s.verticalScroller.valueChanged += x => Move(); s.contentViewport.RegisterCallback<GeometryChangedEvent>(k => Move()); s.contentContainer.RegisterCallback<GeometryChangedEvent>(k => Move()); } break; } }); v.RegisterCallback<GeometryChangedEvent>(e => Move());
        }
        /// <summary>Boxes that only hold other things in place let taps through to the game.</summary>
        static bool Solid(Ui u) { switch (First(u.Style)) { case "hud": case "top": case "bottom": case "dock": case "toasts": case "campad": case "bubbles": case "bubble": case "ui": case "views": case "levels": case "strip": return false; } return true; }
        static void Wire(Tap t, Ui u) { t.Do = () => u.Tap(); t.Press = u.Press; t.Release = u.Release; }
        static ScrollView Scroller(bool side, string c)
        {
            var s = new ScrollView(side ? ScrollViewMode.Horizontal : ScrollViewMode.Vertical) { touchScrollBehavior = ScrollView.TouchScrollBehavior.Clamped, mouseWheelScrollSize = 33, focusable = false }; if (c == "strip") for (VisualElement e = s.contentContainer; e != null; e = e == s ? null : e.hierarchy.parent) e.pickingMode = PickingMode.Ignore; /* taps beside the faces are for the game */ bool thin = !side || c == "items" || c == "swatches"; s.verticalScrollerVisibility = s.horizontalScrollerVisibility = ScrollerVisibility.Hidden; void Bars(GeometryChangedEvent e) { var a = s.contentContainer.layout; var b = s.contentViewport.layout; if (!side) s.verticalScrollerVisibility = a.height > b.height + 1 ? ScrollerVisibility.AlwaysVisible : ScrollerVisibility.Hidden; else if (thin) s.horizontalScrollerVisibility = a.width > b.width + 1 ? ScrollerVisibility.AlwaysVisible : ScrollerVisibility.Hidden; } s.contentContainer.RegisterCallback<GeometryChangedEvent>(Bars); s.contentViewport.RegisterCallback<GeometryChangedEvent>(Bars); s.AddToClassList(side ? "scroll-side" : "scroll-down"); return s;
        }
        /// <summary>The round stick that moves the camera.</summary>
        VisualElement Stick()
        {
            var v = new VisualElement(); int id = -1; void To(Vector3 p, bool first) { float r = v.layout.width / 2; if (!(r > 0)) return; if (first) app.Pad.StickDown(p.x - r, p.y - r, r); else app.Pad.StickMove(p.x - r, p.y - r, r); } void End(int i) { if (i != id) return; id = -1; app.Pad.StickUp(); if (v.HasPointerCapture(i)) v.ReleasePointer(i); }
            v.RegisterCallback<PointerDownEvent>(e => { if (id >= 0) return; id = e.pointerId; v.CapturePointer(id); To(e.localPosition, true); e.StopPropagation(); }); v.RegisterCallback<PointerMoveEvent>(e => { if (e.pointerId == id) To(e.localPosition, false); }); v.RegisterCallback<PointerUpEvent>(e => End(e.pointerId)); v.RegisterCallback<PointerCancelEvent>(e => End(e.pointerId)); v.RegisterCallback<PointerCaptureOutEvent>(e => End(e.pointerId)); return v;
        }

        // ---- writing values into elements ----
        static readonly Dictionary<string, Color> colors = new Dictionary<string, Color>();
        public static Color Hex(string s) { if (s == null) return Color.clear; if (!colors.TryGetValue(s, out var c)) { if (!ColorUtility.TryParseHtmlString(s, out c)) c = Color.magenta; colors[s] = c; } return c; }
        void Looks(Node n)
        {
            var u = n.ui; string key = u.Style + (u.On ? "|on" : "|") + (u.Off ? "|off" : "|") + (u == app.Hud ? u.Note : ""); if (key == n.looks) return; n.looks = key; if (u == app.Hud) foreach (var m in map.Values) if (First(m.ui.Style) == "views") Limit(m); var now = new List<string> { "t-" + (u.Tag == "#" ? "text" : u.Tag) }; foreach (var c in u.Style.Split(' ')) if (c.Length > 0) { now.Add(c); if (n.scroll == null) now.Add("in-" + c); } if (u.On) now.Add("on"); if (u.Off) now.Add("off"); if (u == app.Hud && !string.IsNullOrEmpty(u.Note)) now.Add("mode-" + u.Note);
            foreach (var c in n.worn) if (!now.Contains(c)) n.v.RemoveFromClassList(c); foreach (var c in now) n.v.AddToClassList(c); if (n.scroll != null) { foreach (var c in n.worn) n.inside.RemoveFromClassList("in-" + c); foreach (var c in now) n.inside.AddToClassList("in-" + c); } n.worn = now.ToArray();
        }
        /// <summary>How bold the text is and how high its lines are (hundredths of the size), handed down to everything inside, as in style.css.</summary>
        static void Weigh(Node n)
        {
            var u = n.ui; int w = n.parent.weight, h = n.parent.high; string c = First(u.Style), up = First(n.parent.ui.Style); switch (u.Tag) { case "h1": w = up == "logo" ? 800 : 700; h = 120; break; case "h2": w = 700; h = 120; break; case "h3": case "b": w = 700; break; case "h4": case "dd": w = 600; break; case "summary": w = 650; break; case "span": if (up == "face") w = 650; else if (up == "field" || Within(u, "tree")) w = 600; break; case "small": if (Within(u, "pop-l")) w = 500; break; }
            if (u.Kind == UiKind.Button) switch (up) { case "nav": case "queue": case "tabs": case "seg": case "pop-l": w = 650; break; case "levels": w = 700; break; case "color-parts": if (u.On) w = 600; break; } switch (c) { case "btn": case "price": w = 650; break; case "chip": w = 600; break; case "bubble": w = 600; h = 130; break; case "clock": h = 120; break; case "item": h = 120; if (u.On) w = 700; break; } if (u.Tag == "b" && up == "dish") h = 120;
            if (n.v is WordBox t) t.Wear(w, h); else if (n.shape == "bubble") ((WordBox)n.v[1]).Wear(w, h); if (w == n.weight && h == n.high) return; n.weight = w; n.high = h; foreach (var k in n.list) Weigh(k);
        }
        void Apply(Node n)
        {
            var u = n.ui; Looks(n); if (n.parent != null) Weigh(n); n.v.style.display = u.Hidden ? DisplayStyle.None : StyleKeyword.Null;
            switch (u.Kind)
            {
                case UiKind.Text: ((WordBox)n.v).text = u.Text ?? ""; return; case UiKind.Icon: n.icon.Show(u.Icon, u.Size, false, default); return; case UiKind.Badge: n.icon.Show(u.Icon, u.Size, true, Hex(u.Color)); return; case UiKind.Plan: ((PlanBox)n.v).Show(u.Plan); return; case UiKind.Bar: n.v[0].style.width = Length.Percent((float)u.Number); n.v[0].style.backgroundColor = Hex(u.Color); return;
                case UiKind.Picture: Look(n); return;
            }
            if (n.v is IPart p) { p.Show(u); return; } string c = First(u.Style); if (n.v is Tap t) t.focusable = !u.Off; if (u.Kind == UiKind.Button && c == "face") { var ring = Hex(u.Color); n.v.schedule.Execute(() => { if (n.v.childCount > 0) { var s = n.v[0].style; s.borderLeftColor = s.borderTopColor = s.borderRightColor = s.borderBottomColor = ring; } }); } else if (u.Color != null) n.v.style.backgroundColor = Hex(u.Color); else if (u.Kind == UiKind.Button || u.Tag == "i") n.v.style.backgroundColor = StyleKeyword.Null;
            if (c == "pop") { n.v.style.left = (float)u.X; n.v.style.top = (float)u.Y; } else if (c == "bubble") { n.v.style.translate = new Translate((float)u.X, (float)u.Y); /* the corner that points at the speaker */ n.v[0].style.left = (float)u.Number - 7; } else if (u == app.Pad.Knob) n.v.style.translate = new Translate((float)u.X, (float)u.Y);
        }
        void Say(Node n)
        {
            var u = n.ui; if (n.shape == "words") { ((WordBox)n.v).text = u.Kids[0].Text; return; } if (n.shape == "bubble") { ((WordBox)n.v[1]).text = u.AllText; return; } var b = new StringBuilder(); foreach (var k in u.Kids) { string s = "<noparse>" + k.AllText + "</noparse>"; b.Append(k.Kind == UiKind.Text || k.Tag == "span" ? s : k.Tag == "b" ? "<b>" + s + "</b>" : "<size=84%><color=" + Theme.Soft + ">" + s + "</color></size>"); } (n.shape == "bullet" ? (WordBox)n.v[1] : (WordBox)n.v).text = b.ToString();
        }
        /// <summary>Pictures are asked for only while they can be seen, and again now and then, because people's looks change.</summary>
        void Look(Node n)
        {
            if (thumbs == null || n.v.panel == null) return; for (var x = n; x != null; x = x.parent) if (x.ui.Hidden) return; var r = n.v.worldBound; if (!(r.width > 0)) return; if (!r.Overlaps(root.worldBound)) return; for (var x = n.parent; x != null; x = x.parent) if (x.scroll != null && !r.Overlaps(x.scroll.worldBound)) return; var t = thumbs.Get(n.ui.Picture); if (t == n.picture) return; n.picture = t; n.v.style.backgroundImage = t is RenderTexture q ? Background.FromRenderTexture(q) : t is Texture2D d ? Background.FromTexture2D(d) : default;
        }

        // ---- hints at the mouse ----
        void HideTip() { tipFor = null; tipAt = -1; tip.style.display = DisplayStyle.None; }
        void Hover(PointerMoveEvent e)
        {
            mouse = e.position; if (e.pointerType != UnityEngine.UIElements.PointerType.mouse) return; Ui over = null; for (var v = e.target as VisualElement; v != null && over == null; v = v.parent) if (v.userData is Node n && !string.IsNullOrEmpty(n.ui.Title)) over = n.ui; if (over == tipFor) return; HideTip(); if (over != null) { tipFor = over; tipAt = time + 0.6; }
        }

        // ---- lists and colours, above everything ----
        void CloseAbove() { for (int i = above.childCount - 1; i >= 0; i--) if (above[i] != tip) above.RemoveAt(i); }
        VisualElement Above(VisualElement by, VisualElement what, float w)
        {
            CloseAbove(); var back = new VisualElement(); back.AddToClassList("above-back"); back.RegisterCallback<PointerDownEvent>(e => { if (e.target == back) CloseAbove(); e.StopPropagation(); }); back.RegisterCallback<KeyDownEvent>(e => { if (e.keyCode == KeyCode.Escape) { CloseAbove(); e.StopPropagation(); } }); var r = by.worldBound; what.style.position = Position.Absolute; what.style.width = w; back.Add(what); above.Insert(0, back);
            what.RegisterCallback<GeometryChangedEvent>(e => { float h = what.layout.height, H = (float)app.ScreenH; what.style.left = Mathf.Clamp(r.xMin, 8, (float)app.ScreenW - w - 8); what.style.top = r.yMax + 4 + h > H - 8 && r.yMin - 4 - h >= 8 ? r.yMin - 4 - h : Mathf.Clamp(r.yMax + 4, 8, Mathf.Max(8, H - h - 8)); }); return back;
        }
        internal void OpenList(VisualElement by, Ui u)
        {
            var l = Scroller(false, "choices"); l.AddToClassList("choices"); foreach (var o in u.Options) { var q = o; var t = new Tap(() => { CloseAbove(); if (q.value != u.Value) u.Enter(q.value); by.Focus(); }, "choice"); t.EnableInClassList("on", o.value == u.Value); t.Add(new WordBox(o.name)); l.Add(t); } Above(by, l, Mathf.Max(160, by.worldBound.width)); l.style.maxHeight = (float)app.ScreenH * 0.46f; foreach (var c in l.Children()) { if (c.ClassListContains("on")) c.Focus(); }
        }
        internal void OpenColors(VisualElement by, Ui u) => Above(by, new ColorPicker(u.Value, c => u.Enter(c), CloseAbove), 260);
    }
}
