using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using Everlife.Core;

namespace Everlife.Game
{
    public enum UiKind
    {
        /// <summary>A box with other things in it; Tag and Style say what sort.</summary>
        Box,
        /// <summary>A piece of text.</summary>
        Text,
        /// <summary>Can be tapped; what is written on it is in Kids.</summary>
        Button,
        /// <summary>A line drawing by name (Icons.Shape), Size pixels.</summary>
        Icon,
        /// <summary>A picture that has to be drawn (Picture).</summary>
        Picture,
        /// <summary>A filled drawing by name (Icons.Shape), Size pixels, in Color.</summary>
        Badge,
        /// <summary>A bar filled to Value percent with Color.</summary>
        Bar,
        /// <summary>Label, ValueText, and a slider from Min to Max in steps of Step.</summary>
        Slider,
        /// <summary>A switch: Label, Note, On.</summary>
        Toggle,
        /// <summary>One line of typed text.</summary>
        Input,
        /// <summary>Several lines of typed text.</summary>
        Area,
        /// <summary>A drop-down list.</summary>
        Select,
        /// <summary>Any colour from a colour picker.</summary>
        AnyColor,
        /// <summary>The floor plan of a house.</summary>
        Plan,
    }

    /// <summary>Something that has to be drawn for the interface. Equal keys mean the same picture.</summary>
    public sealed class Picture
    {
        public const string Food = "etel", Church = "templom", Object = "butor", Portrait = "arckep", Opening = "nyilas", Surface = "felulet";
        /// <summary>Which sort, one of the names above.</summary>
        public string Kind;
        /// <summary>Recipe, church, object, person, kind of door or window ("ajto:fa"), or pattern of a surface.</summary>
        public string Id;
        public string Color, Color2;
        /// <summary>For portraits: the person (may not be in the saved game yet). Draw it again when their looks, everyday clothes or age change.</summary>
        public Sim Sim;
        public string Key => Kind + ":" + Id + (Color != null ? ":" + Color : "") + (Color2 != null ? ":" + Color2 : "");
        public static Picture Of(Sim s) => new Picture { Kind = Portrait, Id = s.id, Sim = s };
        public static Picture Of(string kind, string id, string color = null, string color2 = null) => new Picture { Kind = kind, Id = id, Color = color, Color2 = color2 };
    }

    public sealed class UiOption { public string value, name; }

    /// <summary>
    /// One element of the interface as plain data: what it is, what it says, whether it can be used, and what happens when it is.
    /// The drawing side makes one widget for each and looks at Version (own values changed) and KidsVersion (other things inside).
    /// Tag and Style are the element and class names of the browser game, so its style sheet can be used as the pattern.
    /// </summary>
    public sealed class Ui
    {
        public readonly UiKind Kind; public readonly string Tag; public Ui Parent { get; private set; }
        public Ui(UiKind kind, string tag, string style = "") { Kind = kind; Tag = tag; this.style = style; }
        public int Version { get; private set; } public int KidsVersion { get; private set; }
        void Set<T>(ref T f, T v) { if (EqualityComparer<T>.Default.Equals(f, v)) return; f = v; Version++; }

        string style, text, label, title, note, color, value = "", placeholder; bool on, off, hidden; double number, x, y; Picture picture;
        /// <summary>Class names, separated by spaces.</summary>
        public string Style { get => style; set => Set(ref style, value); }
        public string Text { get => text; set => Set(ref text, value); }
        /// <summary>For sliders and switches the visible label, otherwise the name for screen readers.</summary>
        public string Label { get => label; set => Set(ref label, value); }
        /// <summary>Shown when the mouse rests on it.</summary>
        public string Title { get => title; set => Set(ref title, value); }
        public string Note { get => note; set => Set(ref note, value); }
        /// <summary>"#rrggbb" or a name from Theme.</summary>
        public string Color { get => color; set => Set(ref color, value); }
        /// <summary>Selected, pressed or switched on.</summary>
        public bool On { get => on; set => Set(ref on, value); }
        /// <summary>Greyed out: cannot be tapped.</summary>
        public bool Off { get => off; set => Set(ref off, value); }
        public bool Hidden { get => hidden; set => Set(ref hidden, value); }
        public Picture Picture { get => picture; set { if (picture?.Key == value?.Key && ReferenceEquals(picture?.Sim, value?.Sim)) return; picture = value; Version++; } }
        /// <summary>Place on the screen in pixels, for things that move (bubbles, knob).</summary>
        public double X { get => x; set => Set(ref x, value); } public double Y { get => y; set => Set(ref y, value); }
        /// <summary>Icon name; Size in pixels.</summary>
        public string Icon; public int Size;
        /// <summary>Bars and sliders.</summary>
        public double Number { get => number; set => Set(ref number, value); } public double Min, Max, Step; public Func<double, string> Show;
        /// <summary>What is written beside a slider.</summary>
        public string ValueText => Show != null ? Show(number) : "";
        /// <summary>Typed text, chosen option or colour.</summary>
        public string Value { get => value; set => Set(ref this.value, value); } public string Placeholder { get => placeholder; set => Set(ref placeholder, value); } public int MaxLength, Rows; public bool ReadOnly;
        /// <summary>The text counts only when typing is finished (Enter or leaving the field), not letter by letter.</summary>
        public bool WhenDone;
        public List<UiOption> Options; public PlanDrawing Plan;

        /// <summary>Commands. The view calls Tap, Slide, Switch and Enter below, not these.</summary>
        public Action Click; public Action<double> Slid; public Action<bool> Switched; public Action<string> Entered;
        /// <summary>For buttons that work while held down.</summary>
        public Action Press, Release;

        /// <summary>Tapped. A box may also have a command: then it counts only if the box itself was hit, not something in it.</summary>
        public void Tap() { if (!off) Click?.Invoke(); }
        public void Slide(double v) { Number = v; Slid?.Invoke(v); }
        public void Switch(bool v) { On = v; Switched?.Invoke(v); }
        public void Enter(string v) { Value = v; Entered?.Invoke(v); }

        readonly List<Ui> kids = new List<Ui>(); public IReadOnlyList<Ui> Kids => kids;
        public Ui Add(params object[] l) { AddAll(l); KidsVersion++; return this; }
        void AddAll(IEnumerable l)
        {
            foreach (object o in l)
            {
                switch (o)
                {
                    case null: case bool _: break;
                    case string s: Put(new Ui(UiKind.Text, "#") { text = s }, kids.Count); break;
                    case Ui u: Put(u, kids.Count); break;
                    case IEnumerable e: AddAll(e); break;
                    default: throw new ArgumentException("not for the interface: " + o.GetType());
                }
            }
        }
        void Put(Ui u, int i) { if (u.Parent != null) u.Remove(); u.Parent = this; kids.Insert(Math.Min(i, kids.Count), u); }
        public void Insert(int i, Ui u) { Put(u, i); KidsVersion++; }
        public void Clear() { if (kids.Count == 0) return; foreach (var k in kids) k.Parent = null; kids.Clear(); KidsVersion++; }
        public Ui Replace(params object[] l) { foreach (var k in kids) k.Parent = null; kids.Clear(); return Add(l); }
        public void Remove() { if (Parent == null) return; Parent.kids.Remove(this); Parent.KidsVersion++; Parent = null; }
        /// <summary>Changes the text of a box that holds only text.</summary>
        public void Say(string s) { if (kids.Count == 1 && kids[0].Kind == UiKind.Text) kids[0].Text = s; else Replace(s); }
        /// <summary>All text in it, joined.</summary>
        public string AllText { get { if (Kind == UiKind.Text) return text; string r = ""; foreach (var k in kids) r += k.AllText; return r; } }
        public bool Contains(Ui u) { while (u != null) { if (u == this) return true; u = u.Parent; } return false; }
    }

    /// <summary>Short names for making interface elements (src/ui/dom.ts).</summary>
    public static class Kit
    {
        /// <summary>"tag.class names": a box with the given things in it. Texts, elements and lists of them may be given; null and false are left out.</summary>
        public static Ui El(string what, params object[] kids) { int i = what.IndexOf('.'); return new Ui(UiKind.Box, i < 0 ? what : what.Substring(0, i), i < 0 ? "" : what.Substring(i + 1)).Add(kids); }
        public static Ui Icon(string name, int size = 24) => new Ui(UiKind.Icon, "span", "ic") { Icon = name, Size = size };
        public static Ui Img(Picture p) => new Ui(UiKind.Picture, "img") { Picture = p };
        /// <summary>A button of any look.</summary>
        public static Ui Key(string style, bool on, Action f, params object[] kids) => new Ui(UiKind.Button, "button", style) { On = on, Click = f }.Add(kids);
        /// <summary>A usual button.</summary>
        public static Ui Btn(object label, Action f, string style = "", bool off = false, string name = null, string title = null) => new Ui(UiKind.Button, "button", style == "" ? "btn" : "btn " + style) { Click = f, Off = off, Label = name, Title = title }.Add(label);
        public static object[] Of(params object[] l) => l;

        public static Ui Slider(string label, double v, double min, double max, double step, Action<double> f, Func<double, string> show = null) => new Ui(UiKind.Slider, "label", "slider") { Label = label, Number = v, Min = min, Max = max, Step = step, Slid = f, Show = show };
        public static Ui Switch(string label, bool on, Action<bool> f, string note = "") => new Ui(UiKind.Toggle, "label", "toggle") { Label = label, Note = note, On = on, Switched = f };
        /// <summary>value: percent. Without a colour it is green, yellow or red by itself.</summary>
        public static Ui Bar(double value, string color = null) => new Ui(UiKind.Bar, "div", "bar") { Number = Math.Max(0, Math.Min(100, value)), Color = color ?? (value > 60 ? Theme.Good : value > 30 ? Theme.Mid : Theme.Bad) };
        /// <summary>Buttons in a row, one of them chosen.</summary>
        public static Ui Segmented<T>(IEnumerable<(T, string)> options, T cur, Action<T> f) => OneOf("div.seg", "", options, cur, f);
        /// <summary>Small round buttons, one of them chosen.</summary>
        public static Ui OneOf<T>(string box, string style, IEnumerable<(T, string)> options, T cur, Action<T> f)
        {
            var w = El(box); foreach (var (v, n) in options) { Ui b = null; b = Key(style, EqualityComparer<T>.Default.Equals(v, cur), () => { foreach (var k in w.Kids) k.On = false; b.On = true; f(v); }, n); w.Add(b); } return w;
        }
        /// <summary>Colours to choose from, and any other colour at the end.</summary>
        public static Ui Swatches(IEnumerable<string> colors, string cur, Action<string> f)
        {
            var w = El("div.swatches"); void Mark(string c) { foreach (var k in w.Kids) if (k.Kind == UiKind.Button && k.Color != null) k.On = string.Equals(k.Color, c, StringComparison.OrdinalIgnoreCase); }
            foreach (var c in colors) w.Add(new Ui(UiKind.Button, "button", "sw") { Color = c, Label = "Szín " + c, Click = () => { Mark(c); f(c); } });
            w.Add(new Ui(UiKind.AnyColor, "label", "sw any") { Title = "Bármilyen szín", Label = "Bármilyen szín", Value = cur, Entered = c => { Mark(c); f(c); } }); Mark(cur); return w;
        }
        public static Ui TextInput(string value, Action<string> f, int max = 24, string name = null) => new Ui(UiKind.Input, "input") { Value = value, MaxLength = max, Entered = f, Label = name };
        public static Ui Field(string label, Ui input) => El("label.field", El("span", label), input);
        public static Ui Select(IEnumerable<(string, string)> options, string cur, Action<string> f)
        {
            var l = new List<UiOption>(); foreach (var (v, n) in options) l.Add(new UiOption { value = v, name = n }); /* a value that is not on offer shows as the first one */ return new Ui(UiKind.Select, "select") { Options = l, Value = l.Exists(x => x.value == cur) || l.Count == 0 ? cur : l[0].value, Entered = f };
        }
        /// <summary>A number as the browser writes it.</summary>
        public static string N(double v) => v == 0 ? "0" : v.ToString("R", CultureInfo.InvariantCulture);
        /// <summary>Rounded to a whole number.</summary>
        public static string R(double v) => N(Js.Round(v));
        public static string Percent(double v) => R(v * 100) + "%";
        /// <summary>-1…1 as "+25%".</summary>
        public static string Signed(double v) => (v > 0 ? "+" : "") + R(v * 100) + "%";
    }

    /// <summary>Colours of the interface (style.css).</summary>
    public static class Theme
    {
        public const string Ink = "#20362f", Soft = "#5b7068", Paper = "#fdfefb", Tint = "#eaf2ea", Line = "#d3e0d5", Leaf = "#2f8272", LeafDark = "#23655a", Sun = "#f0b437", Coral = "#e8674a", Good = "#58b368", Mid = "#ecc443", Bad = "#d8433b";
    }

    /// <summary>A house from above, in cells: draw areas, then rounds and things in order, then lines.</summary>
    public sealed class PlanDrawing
    {
        public struct Rect { public double x, y, w, h, r; public string color; public bool edge; }
        public struct Line { public double x1, y1, x2, y2, width; public string color; }
        public double w, d; public string ground = "#a9c487";
        /// <summary>Floors, and then furniture (rounded, with a thin dark edge) and plants (a circle: r is half of w).</summary>
        public readonly List<Rect> rects = new List<Rect>(); public readonly List<Line> lines = new List<Line>();
    }
}
