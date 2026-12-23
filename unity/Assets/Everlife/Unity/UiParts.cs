using System;
using System.Collections.Generic;
using System.Globalization;
using Everlife.Game;
using UnityEngine;
using UnityEngine.TextCore.Text;
using UnityEngine.UIElements;
using TextElement = UnityEngine.UIElements.TextElement;

namespace Everlife.Unity
{
    /// <summary>
    /// The typefaces of the interface. They come from the device itself, like in the browser: Segoe UI on Windows, Roboto on Android. Every weight is a face of its own.
    /// If none is found, Unity's built-in one is used, with its artificial bold.
    /// </summary>
    static class UiFonts
    {
        static readonly string[] Families = { "Segoe UI", "Roboto", "Noto Sans", "SF Pro Text", "Helvetica Neue", "Arial" }; static readonly Dictionary<int, FontAsset> faces = new Dictionary<int, FontAsset>(); static readonly Dictionary<string, float> widths = new Dictionary<string, float>(); static string family; static bool looked;
        /// <summary>Drawn right away: when Unity fetches letters for several faces later in one go, it can take them from the wrong face (seen with Black and Bold in 6000.7.1).</summary>
        const string Usual = " !\"%&'()*+,-./0123456789:;=?ABCDEFGHIJKLMNOPQRSTUVWXYZ[]_abcdefghijklmnopqrstuvwxyzÁÉÍÓÖŐÚÜŰáéíóöőúüű²–—„”’…•−×♥", Probe = "Szerkesztés nomád";
        /// <summary>high: height of a line in hundredths of the text size. Unity takes it from the face, so another height needs another copy of the face.</summary>
        static FontAsset Make(string f, string face, int high)
        {
            for (int again = 0; again < 6; again++)
            {
                FontAsset a; try { a = FontAsset.CreateFontAsset(f, face); } catch (Exception) { return null; } if (a == null) return null;
                a.hideFlags = HideFlags.HideAndDontSave; a.name = f + " " + face + " " + high; var i = a.faceInfo; float more = high / 100f * i.pointSize - i.lineHeight; i.lineHeight += more; float up = 0.05f * i.pointSize; i.ascentLine += more / 2 - up; i.descentLine -= more / 2 + up; /* the browser sets text a little higher */ a.faceInfo = i; a.TryAddCharacters(Usual, out string _);
                if (Right(a, f, face) || again == 5) { Fresh.Enqueue(a); return a; } Debug.LogWarning("Font made again: " + a.name); UnityEngine.Object.Destroy(a);
            }
            return null;
        }
        /// <summary>Faces that have not been measured by FontProof yet.</summary>
        internal static readonly Queue<FontAsset> Fresh = new Queue<FontAsset>();
        /// <summary>Width of a text by the letters of the face itself, for text size 1.</summary>
        internal static float Width(FontAsset a, string s) { float w = 0; foreach (char c in s) if (a.characterLookupTable.TryGetValue(c, out var x) && x.glyph != null) w += x.glyph.metrics.horizontalAdvance; return w / a.faceInfo.pointSize; }
        /// <summary>Has every letter, and a heavier face is wider than a lighter one: otherwise the letters come from another face.</summary>
        static bool Right(FontAsset a, string f, string face)
        {
            float w = 0; foreach (char c in Probe) { if (!a.characterLookupTable.TryGetValue(c, out var x) || x.glyph == null) return false; w += x.glyph.metrics.horizontalAdvance / a.faceInfo.pointSize; }
            int Rank(string n) => n == "Black" ? 3 : n == "Bold" ? 2 : n == "Regular" ? 0 : 1; string k = f + "|" + face; if (k == "Segoe UI|Semibold" && Mathf.Abs(w - 8.651f) > 0.05f) return false; if (widths.TryGetValue(k, out float had)) return Mathf.Abs(w - had) < 0.02f; foreach (var p in widths) { var q = p.Key.Split('|'); if (q[0] == f && Rank(q[1]) < Rank(face) && w <= p.Value) return false; } widths[k] = w; return true;
        }
        /// <summary>The browser's choice for a weight: 500 is Semibold too (measured in Edge), 650 is Bold, 800 is Black.</summary>
        static FontAsset Of(int w, int high)
        {
            if (!looked) { looked = true; foreach (var f in Families) if ((Make(f, "Semibold", 140) ?? Make(f, "SemiBold", 140) ?? Make(f, "Medium", 140) ?? Make(f, "Regular", 140)) is FontAsset a) { family = f; faces[600140] = a; if (Of(700, 140) is FontAsset bold) a.fontWeightTable[7].regularTypeface = bold; Of(900, 140); break; } }
            if (family == null) return null; int k = (w <= 600 ? 600 : w <= 700 ? 700 : 900) * 1000 + high; if (faces.TryGetValue(k, out var have)) return have; FontAsset made = null;
            foreach (var n in w <= 600 ? new[] { "Semibold", "SemiBold", "Medium", "Regular" } : w <= 700 ? new[] { "Bold" } : new[] { "Black", "Bold" }) if ((made = Make(family, n, high)) != null) break; made = made ?? faces[600140]; if (w <= 600 && Of(700, high) is FontAsset heavy) made.fontWeightTable[7].regularTypeface = heavy; faces[k] = made; return made;
        }
        public static void Wear(TextElement t, int w, int high = 140) { var a = Of(w, high); if (a == null) t.style.unityFontStyleAndWeight = w >= 600 ? FontStyle.Bold : FontStyle.Normal; else t.style.unityFontDefinition = new StyleFontDefinition(a); }
    }

    /// <summary>
    /// The advanced text generator (Unity's default) draws with its own copy of a font, and in 2 of about 25 starts that copy was another typeface.
    /// So every new face is measured once, unseen, and compared with its own letters.
    /// </summary>
    sealed class FontProof : TextElement
    {
        static readonly string[] Samples = { "mmmmmmmmmm", "SSSSSSSSSS", "iiiiiiiiii", "aaaaaaaaaa" }; FontAsset now;
        public FontProof() { pickingMode = PickingMode.Ignore; enableRichText = false; style.position = Position.Absolute; style.visibility = Visibility.Hidden; style.fontSize = 100; style.whiteSpace = WhiteSpace.NoWrap; }
        /// <summary>Once per frame. The name of a face that is drawn with the wrong letters, otherwise null.</summary>
        public string Next()
        {
            if (now == null && UiFonts.Fresh.Count == 0 || panel == null) return null; string bad = null;
            if (now != null) foreach (var s in Samples) { float want = 100 * UiFonts.Width(now, s), got = MeasureTextSize(s, 0, MeasureMode.Undefined, 0, MeasureMode.Undefined).x; if (Mathf.Abs(got - want) > 0.02f * want) bad = now.name; }
            now = UiFonts.Fresh.Count > 0 ? UiFonts.Fresh.Dequeue() : null; if (now != null) style.unityFontDefinition = new StyleFontDefinition(now); return bad;
        }
    }

    /// <summary>Text in one of the faces. The height of a line is part of the face in Unity, so both are chosen together.</summary>
    class WordBox : TextElement
    {
        int weight, high; public WordBox(string text = "", string cls = null, int weight = 500) { pickingMode = PickingMode.Ignore; enableRichText = false; displayTooltipWhenElided = false; this.text = text; if (cls != null) AddToClassList(cls); Wear(weight, 140); }
        public void Wear(int w, int h) { if (w == weight && h == high) return; weight = w; high = h; UiFonts.Wear(this, w, h); }
    }

    /// <summary>Anything that can be tapped, or pressed with Enter or the space key.</summary>
    class Tap : VisualElement
    {
        public Action Do; public Action Press, Release; bool held;
        public Tap(Action f = null, string cls = null)
        {
            Do = f; if (cls != null) AddToClassList(cls); focusable = true;
            // before Clickable, because that keeps the events to itself
            RegisterCallback<PointerDownEvent>(e => { if (Press == null || held) return; held = true; AddToClassList("held"); Press(); }); RegisterCallback<PointerCaptureOutEvent>(e => Let()); RegisterCallback<DetachFromPanelEvent>(e => Let());
            this.AddManipulator(new Clickable(() => Do?.Invoke())); RegisterCallback<KeyDownEvent>(e => { if (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter || e.keyCode == KeyCode.Space) Do?.Invoke(); });
        }
        void Let() { if (!held) return; held = false; RemoveFromClassList("held"); Release?.Invoke(); }
    }

    /// <summary>A part that shows one Ui and can be given another one later.</summary>
    interface IPart { void Show(Ui u); }

    /// <summary>A switch with its name and a note under it.</summary>
    sealed class SwitchBox : Tap, IPart
    {
        readonly WordBox label = new WordBox(), note = new WordBox("", "t-small"); Ui u;
        public SwitchBox() { var l = new VisualElement { pickingMode = PickingMode.Ignore }; l.AddToClassList("sw-text"); l.Add(label); l.Add(note); var i = new VisualElement { pickingMode = PickingMode.Ignore }; i.AddToClassList("sw-track"); var k = new VisualElement { pickingMode = PickingMode.Ignore }; k.AddToClassList("sw-knob"); i.Add(k); Add(l); Add(i); Do = () => u.Switch(!u.On); }
        public void Show(Ui x) { u = x; label.text = x.Label; note.text = x.Note ?? ""; note.style.display = string.IsNullOrEmpty(x.Note) ? DisplayStyle.None : DisplayStyle.Flex; }
    }

    /// <summary>A slider with its name and value above it. With a finger it moves only when dragged sideways, so that the page can still be scrolled.</summary>
    sealed class SlideBox : VisualElement, IPart
    {
        readonly WordBox label = new WordBox("", "s-name"), val = new WordBox("", "s-val", 600); readonly VisualElement hit = new VisualElement(), fill = new VisualElement(), knob = new VisualElement(); Ui u; int id = -1; Vector2 from; bool sure; const float Knob = 28;
        public SlideBox()
        {
            var head = new VisualElement { pickingMode = PickingMode.Ignore }; head.AddToClassList("s-head"); head.Add(label); head.Add(val); hit.AddToClassList("s-hit"); hit.focusable = true; var track = new VisualElement { pickingMode = PickingMode.Ignore }; track.AddToClassList("s-track"); fill.AddToClassList("s-fill"); fill.pickingMode = knob.pickingMode = PickingMode.Ignore; knob.AddToClassList("s-knob"); track.Add(fill); hit.Add(track); hit.Add(knob); Add(head); Add(hit);
            hit.RegisterCallback<PointerDownEvent>(e => { if (id >= 0 || e.button != 0) return; id = e.pointerId; from = e.position; sure = e.pointerType == UnityEngine.UIElements.PointerType.mouse; if (sure) { hit.CapturePointer(id); To(e.localPosition.x); e.StopPropagation(); } });
            hit.RegisterCallback<PointerMoveEvent>(e => { if (e.pointerId != id) return; if (!sure) { float x = Mathf.Abs(e.position.x - from.x), y = Mathf.Abs(e.position.y - from.y); if (y > 8 && y > x) { id = -1; return; } if (x < 5) return; sure = true; hit.CapturePointer(id); } To(e.localPosition.x); e.StopPropagation(); });
            hit.RegisterCallback<PointerUpEvent>(e => { if (e.pointerId != id) return; if (!sure) To(e.localPosition.x); id = -1; if (hit.HasPointerCapture(e.pointerId)) hit.ReleasePointer(e.pointerId); e.StopPropagation(); }); hit.RegisterCallback<PointerCancelEvent>(e => id = -1); hit.RegisterCallback<PointerCaptureOutEvent>(e => id = -1);
            hit.RegisterCallback<KeyDownEvent>(e => { int d = e.keyCode == KeyCode.LeftArrow || e.keyCode == KeyCode.DownArrow ? -1 : e.keyCode == KeyCode.RightArrow || e.keyCode == KeyCode.UpArrow ? 1 : 0; if (d == 0) return; Set(u.Number + d * u.Step); e.StopPropagation(); }); hit.RegisterCallback<GeometryChangedEvent>(e => Place());
        }
        void To(float x) { float w = hit.contentRect.width - Knob; if (w > 0) Set(u.Min + Mathf.Clamp01((x - Knob / 2) / w) * (u.Max - u.Min)); }
        void Set(double v) { v = u.Min + Math.Round((v - u.Min) / u.Step) * u.Step; v = Math.Round(Math.Max(u.Min, Math.Min(u.Max, v)), 6); if (v != u.Number) u.Slide(v); }
        void Place() { if (u == null) return; float t = u.Max > u.Min ? Mathf.Clamp01((float)((u.Number - u.Min) / (u.Max - u.Min))) : 0, w = hit.contentRect.width; fill.style.width = Length.Percent(t * 100); if (w > 0) knob.style.left = t * (w - Knob); }
        public void Show(Ui x) { u = x; label.text = x.Label; val.text = x.ValueText; Place(); }
    }

    /// <summary>Typed text, one line or more. Very long texts (codes of saved games) are kept whole, but only their beginning is shown.</summary>
    sealed class TypeBox : TextField, IPart
    {
        const int Long = 3000; Ui u; string whole; static string Short(string s) => s.Length > Long ? s.Substring(0, 400) + "…" : s;
        public TypeBox(bool lines) : base(-1, lines, false, '*')
        {
            AddToClassList("type"); if (lines) { AddToClassList("type-lines"); verticalScrollerVisibility = ScrollerVisibility.Auto; } textSelection.selectAllOnFocus = false; textSelection.selectAllOnMouseUp = false; var t = this.Q<TextElement>(className: "unity-text-element--inner-input-field-component"); if (t != null) UiFonts.Wear(t, 500);
            this.RegisterValueChangedCallback(e => { if (e.target != this || u == null) return; if (whole != null && e.newValue == Short(whole)) return; whole = null; u.Enter(e.newValue); });
            RegisterCallback<KeyDownEvent>(e => { if (!lines || e.keyCode != KeyCode.V || !(e.ctrlKey || e.commandKey) || isReadOnly) return; string s = GUIUtility.systemCopyBuffer; if (s == null || s.Length <= Long) return; e.StopImmediatePropagation(); focusController?.IgnoreEvent(e); whole = s; u.Enter(s); }, TrickleDown.TrickleDown);
        }
        public void Show(Ui x)
        {
            u = x; isDelayed = x.WhenDone; maxLength = x.MaxLength > 0 ? x.MaxLength : -1; isReadOnly = x.ReadOnly; textEdition.placeholder = x.Placeholder ?? ""; textEdition.hidePlaceholderOnFocus = false; if (x.Rows > 0) style.height = x.Rows * 21 + 20; string v = x.Value ?? ""; whole = v.Length > Long ? v : null; v = Short(v); if (value != v) SetValueWithoutNotify(v);
        }
    }

    /// <summary>A field that opens a list to choose from.</summary>
    sealed class ChoiceBox : Tap, IPart
    {
        readonly WordBox text = new WordBox("", "choice-text"); Ui u; public ChoiceBox(UiView view) { Add(text); var i = new IconBox(); i.Show("le", 20, false, default); Add(i); Do = () => view.OpenList(this, u); }
        public void Show(Ui x) { u = x; text.text = x.Options.Find(o => o.value == x.Value)?.name ?? ""; }
    }

    /// <summary>The round button with all the colours, which opens the colour picker.</summary>
    sealed class AnyColorBox : Tap, IPart { Ui u; public AnyColorBox(UiView view) { style.backgroundImage = UiPaint.AllColors; Do = () => view.OpenColors(this, u); } public void Show(Ui x) => u = x; }

    /// <summary>A field of strength and brightness, a bar of hues, and the colour as text. The chosen colour is used at once, as in the browser.</summary>
    sealed class ColorPicker : VisualElement
    {
        readonly VisualElement field = new VisualElement(), dot = new VisualElement(), bar = new VisualElement(), mark = new VisualElement(), now = new VisualElement(); readonly TextField code = new TextField { maxLength = 7 }; float h, s, v; Texture2D paint; readonly Action<string> to;
        public ColorPicker(string start, Action<string> to, Action close)
        {
            this.to = to; AddToClassList("picker"); field.AddToClassList("pick-field"); dot.AddToClassList("pick-dot"); bar.AddToClassList("pick-bar"); mark.AddToClassList("pick-dot"); now.AddToClassList("pick-now"); code.AddToClassList("type"); code.AddToClassList("pick-code"); dot.pickingMode = mark.pickingMode = PickingMode.Ignore; bar.style.backgroundImage = UiPaint.Hues; field.Add(dot); bar.Add(mark); var row = new VisualElement(); row.AddToClassList("pick-row"); row.Add(now); row.Add(code); var ok = new Tap(close, "btn"); ok.AddToClassList("t-button"); ok.AddToClassList("primary"); ok.AddToClassList("round"); var i = new IconBox(); i.Show("check", 24, false, default); ok.Add(i); row.Add(ok); Add(field); Add(bar); Add(row);
            var t = code.Q<TextElement>(className: "unity-text-element--inner-input-field-component"); if (t != null) UiFonts.Wear(t, 500); Color.RGBToHSV(UiView.Hex(string.IsNullOrEmpty(start) ? "#808080" : start), out h, out s, out v); Drag(field, p => { s = p.x; v = 1 - p.y; }); Drag(bar, p => h = p.x); code.isDelayed = true; code.RegisterValueChangedCallback(e => { string x = e.newValue.Trim(); if (!x.StartsWith("#", StringComparison.Ordinal)) x = "#" + x; if (x.Length == 7 && ColorUtility.TryParseHtmlString(x, out var c)) { Color.RGBToHSV(c, out h, out s, out v); Draw(); to(x.ToLowerInvariant()); } else Draw(); });
            RegisterCallback<GeometryChangedEvent>(e => Draw()); RegisterCallback<DetachFromPanelEvent>(e => { if (paint != null) UnityEngine.Object.Destroy(paint); });
        }
        string Code => "#" + ColorUtility.ToHtmlStringRGB(Color.HSVToRGB(h, s, v)).ToLowerInvariant();
        void Drag(VisualElement e, Action<Vector2> f)
        {
            void At(Vector2 p) { var r = e.contentRect; if (!(r.width > 0)) return; f(new Vector2(Mathf.Clamp01(p.x / r.width), Mathf.Clamp01(p.y / r.height))); Draw(); to(Code); }
            e.RegisterCallback<PointerDownEvent>(q => { e.CapturePointer(q.pointerId); At(q.localPosition); q.StopPropagation(); }); e.RegisterCallback<PointerMoveEvent>(q => { if (e.HasPointerCapture(q.pointerId)) At(q.localPosition); }); e.RegisterCallback<PointerUpEvent>(q => { if (e.HasPointerCapture(q.pointerId)) e.ReleasePointer(q.pointerId); });
        }
        void Draw() { UiPaint.Field(ref paint, h); field.style.backgroundImage = paint; dot.style.left = Length.Percent(s * 100); dot.style.top = Length.Percent(100 - v * 100); mark.style.left = Length.Percent(h * 100); mark.style.top = Length.Percent(50); now.style.backgroundColor = Color.HSVToRGB(h, s, v); code.SetValueWithoutNotify(Code); }
    }
}
