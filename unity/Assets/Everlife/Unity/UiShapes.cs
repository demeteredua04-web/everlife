using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using Everlife.Game;
using UnityEngine;
using UnityEngine.UIElements;

namespace Everlife.Unity
{
    /// <summary>The game's line drawings (Icons.Shape are SVG shapes) made ready for Unity's painter: only moves, lines, curves and closings are left.</summary>
    sealed class Drawing
    {
        struct Step { public char op; public Vector2 a, b, c; }
        sealed class Part { public readonly List<Step> steps = new List<Step>(); public Color? fill; }
        readonly List<Part> parts = new List<Part>(); static readonly Dictionary<string, Drawing> all = new Dictionary<string, Drawing>();
        public static Drawing Of(string name) { if (!all.TryGetValue(name, out var d)) all[name] = d = new Drawing(name == Icons.Heart ? Icons.HeartShape : name == Icons.Logo ? Icons.LogoShape : name == "le" ? "<path d='M6 9l6 6 6-6'/>" : Icons.Shape[name] ?? ""); return d; }

        static readonly Regex Tag = new Regex("<(path|circle|rect)([^>]*)/>"), Attr = new Regex("([\\w-]+)='([^']*)'");
        static float F(string s) => float.Parse(s, CultureInfo.InvariantCulture);
        Drawing(string svg)
        {
            foreach (Match m in Tag.Matches(svg))
            {
                var at = new Dictionary<string, string>(); foreach (Match q in Attr.Matches(m.Groups[2].Value)) at[q.Groups[1].Value] = q.Groups[2].Value; float N(string k) => at.TryGetValue(k, out var v) ? F(v) : 0;
                var p = new Part(); if (at.TryGetValue("fill", out var f) && f != "none" && f != "currentColor" && ColorUtility.TryParseHtmlString(f, out var c)) p.fill = c; parts.Add(p);
                switch (m.Groups[1].Value)
                {
                    case "path": Path(p, at["d"]); break;
                    case "circle": { float x = N("cx"), y = N("cy"), r = N("r"); p.steps.Add(new Step { op = 'M', a = new Vector2(x + r, y) }); var from = new Vector2(x + r, y); var mid = new Vector2(x - r, y); Arc(p, from, r, r, 0, false, true, mid); Arc(p, mid, r, r, 0, false, true, from); p.steps.Add(new Step { op = 'Z' }); break; }
                    case "rect":
                    {
                        float x = N("x"), y = N("y"), w = N("width"), h = N("height"), r = N("rx"); Vector2 V(float a, float b) => new Vector2(a, b); void L(Vector2 v) => p.steps.Add(new Step { op = 'L', a = v });
                        p.steps.Add(new Step { op = 'M', a = V(x + r, y) }); L(V(x + w - r, y)); Arc(p, V(x + w - r, y), r, r, 0, false, true, V(x + w, y + r)); L(V(x + w, y + h - r)); Arc(p, V(x + w, y + h - r), r, r, 0, false, true, V(x + w - r, y + h)); L(V(x + r, y + h)); Arc(p, V(x + r, y + h), r, r, 0, false, true, V(x, y + h - r)); L(V(x, y + r)); Arc(p, V(x, y + r), r, r, 0, false, true, V(x + r, y)); p.steps.Add(new Step { op = 'Z' }); break;
                    }
                }
            }
        }
        static void Path(Part p, string d)
        {
            int i = 0; char cmd = 'M'; Vector2 at = default, start = default, bend = default; bool curved = false; void Skip() { while (i < d.Length && (d[i] == ' ' || d[i] == ',')) i++; }
            float Num() { Skip(); int s = i; if (i < d.Length && (d[i] == '-' || d[i] == '+')) i++; bool dot = false; while (i < d.Length && (char.IsDigit(d[i]) || (d[i] == '.' && !dot))) { if (d[i] == '.') dot = true; i++; } return F(d.Substring(s, i - s)); }
            bool Flag() { Skip(); return d[i++] == '1'; }
            while (true)
            {
                Skip(); if (i >= d.Length) break; if (char.IsLetter(d[i])) cmd = d[i++]; bool wasCurve = curved; curved = false; bool rel = char.IsLower(cmd); var o = rel ? at : Vector2.zero; Vector2 P() { float x = Num(); return o + new Vector2(x, Num()); }
                switch (char.ToUpperInvariant(cmd))
                {
                    case 'M': at = start = P(); p.steps.Add(new Step { op = 'M', a = at }); cmd = rel ? 'l' : 'L'; break;
                    case 'L': at = P(); p.steps.Add(new Step { op = 'L', a = at }); break;
                    case 'H': at.x = o.x + Num(); p.steps.Add(new Step { op = 'L', a = at }); break;
                    case 'V': at.y = o.y + Num(); p.steps.Add(new Step { op = 'L', a = at }); break;
                    case 'C': { var a = P(); var b = P(); at = P(); p.steps.Add(new Step { op = 'C', a = a, b = b, c = at }); bend = b; curved = true; break; }
                    case 'S': { var a = wasCurve ? 2 * at - bend : at; var b = P(); at = P(); p.steps.Add(new Step { op = 'C', a = a, b = b, c = at }); bend = b; curved = true; break; }
                    case 'A': { float rx = Num(), ry = Num(), turn = Num(); bool large = Flag(), sweep = Flag(); var to = P(); Arc(p, at, rx, ry, turn, large, sweep, to); at = to; break; }
                    case 'Z': p.steps.Add(new Step { op = 'Z' }); at = start; break;
                    default: throw new FormatException("icon: " + cmd);
                }
            }
        }
        /// <summary>An SVG arc as curves of at most a quarter turn each.</summary>
        static void Arc(Part p, Vector2 from, float rx, float ry, float turn, bool large, bool sweep, Vector2 to)
        {
            if (rx <= 0 || ry <= 0 || from == to) { p.steps.Add(new Step { op = 'L', a = to }); return; } double phi = turn * Math.PI / 180, cp = Math.Cos(phi), sp = Math.Sin(phi), dx = (from.x - to.x) / 2.0, dy = (from.y - to.y) / 2.0, x1 = cp * dx + sp * dy, y1 = -sp * dx + cp * dy, big = x1 * x1 / (rx * (double)rx) + y1 * y1 / (ry * (double)ry), Rx = rx, Ry = ry; if (big > 1) { Rx *= Math.Sqrt(big); Ry *= Math.Sqrt(big); }
            double q = Math.Max(0, (Rx * Rx * Ry * Ry - Rx * Rx * y1 * y1 - Ry * Ry * x1 * x1) / (Rx * Rx * y1 * y1 + Ry * Ry * x1 * x1)), k = (large == sweep ? -1 : 1) * Math.Sqrt(q), cx1 = k * Rx * y1 / Ry, cy1 = -k * Ry * x1 / Rx, cx = cp * cx1 - sp * cy1 + (from.x + to.x) / 2.0, cy = sp * cx1 + cp * cy1 + (from.y + to.y) / 2.0;
            double a0 = Math.Atan2((y1 - cy1) / Ry, (x1 - cx1) / Rx), a1 = Math.Atan2((-y1 - cy1) / Ry, (-x1 - cx1) / Rx), da = a1 - a0; if (sweep && da < 0) da += 2 * Math.PI; if (!sweep && da > 0) da -= 2 * Math.PI; int n = (int)Math.Ceiling(Math.Abs(da) / (Math.PI / 2) - 1e-6); double s = da / n, t = 4.0 / 3 * Math.Tan(s / 4);
            Vector2 At(double x, double y) => new Vector2((float)(cp * Rx * x - sp * Ry * y + cx), (float)(sp * Rx * x + cp * Ry * y + cy));
            for (int i = 0; i < n; i++) { double u = a0 + i * s, v = u + s; p.steps.Add(new Step { op = 'C', a = At(Math.Cos(u) - t * Math.Sin(u), Math.Sin(u) + t * Math.Cos(u)), b = At(Math.Cos(v) + t * Math.Sin(v), Math.Sin(v) - t * Math.Cos(v)), c = i == n - 1 ? to : At(Math.Cos(v), Math.Sin(v)) }); }
        }
        static void Trace(Painter2D g, Part p, float k, Vector2 o) { g.BeginPath(); foreach (var s in p.steps) switch (s.op) { case 'M': g.MoveTo(o + s.a * k); break; case 'L': g.LineTo(o + s.a * k); break; case 'C': g.BezierCurveTo(o + s.a * k, o + s.b * k, o + s.c * k); break; default: g.ClosePath(); break; } }
        public void Lines(Painter2D g, float k, Color c) { g.strokeColor = c; g.lineWidth = 2 * k; g.lineCap = LineCap.Round; g.lineJoin = LineJoin.Round; foreach (var p in parts) { Trace(g, p, k, Vector2.zero); g.Stroke(); } }
        public void Filled(Painter2D g, float k, Color c) { foreach (var p in parts) { g.fillColor = p.fill ?? c; Trace(g, p, k, Vector2.zero); g.Fill(FillRule.NonZero); } }
    }

    /// <summary>A line drawing in the colour of the text around it, or a filled one (heart, logo) in its own.</summary>
    sealed class IconBox : VisualElement
    {
        string shape; bool filled; Color last, tint; public IconBox() { pickingMode = PickingMode.Ignore; generateVisualContent += Draw; }
        public void Show(string n, int size, bool fill, Color c) { if (shape == n && filled == fill && tint == c && style.width == size) return; shape = n; filled = fill; tint = c; style.width = style.height = size; MarkDirtyRepaint(); }
        /// <summary>Every frame: drawn again if the text colour changed.</summary>
        public void Check() { if (!filled && resolvedStyle.color != last) MarkDirtyRepaint(); }
        void Draw(MeshGenerationContext c) { last = resolvedStyle.color; float w = contentRect.width; if (shape == null || !(w > 0)) return; if (filled) Drawing.Of(shape).Filled(c.painter2D, w / (shape == Icons.Logo ? 64 : 24), tint); else Drawing.Of(shape).Lines(c.painter2D, w / 24, last); }
    }

    /// <summary>A house from above, as large as it fits.</summary>
    sealed class PlanBox : VisualElement
    {
        PlanDrawing plan; public PlanBox() { pickingMode = PickingMode.Ignore; generateVisualContent += Draw; } public void Show(PlanDrawing p) { if (plan == p) return; plan = p; style.backgroundColor = UiView.Hex(p.ground); MarkDirtyRepaint(); }
        void Draw(MeshGenerationContext c)
        {
            float W = contentRect.width, H = contentRect.height; if (plan == null || !(W > 0) || !(H > 0)) return; var g = c.painter2D; float k = Mathf.Min(W / (float)plan.w, H / (float)plan.d), ox = (W - (float)plan.w * k) / 2, oy = (H - (float)plan.d * k) / 2; Vector2 V(double x, double y) => new Vector2(ox + (float)x * k, oy + (float)y * k);
            for (int i = 0; i < plan.rects.Count;)
            {
                // neighbours of one colour are filled together
                var first = plan.rects[i]; g.fillColor = UiView.Hex(first.color); g.BeginPath(); int from = i;
                for (; i < plan.rects.Count && plan.rects[i].color == first.color && plan.rects[i].edge == first.edge; i++)
                {
                    var r = plan.rects[i]; if (r.r * 2 == r.w && r.r > 0) { var m = V(r.x + r.r, r.y + r.r); g.MoveTo(m + new Vector2((float)r.r * k, 0)); g.Arc(m, (float)r.r * k, 0, 360); g.ClosePath(); continue; }
                    double q = r.r, over = q > 0 || first.edge ? 0 : 0.6 / k; /* no thin gaps between floor tiles */ r.w += over; r.h += over; g.MoveTo(V(r.x + q, r.y)); void Corner(double x0, double y0, double x1, double y1) { if (q > 0) g.ArcTo(V(x0, y0), V(x1, y1), (float)q * k); else g.LineTo(V(x0, y0)); } Corner(r.x + r.w, r.y, r.x + r.w, r.y + r.h); Corner(r.x + r.w, r.y + r.h, r.x, r.y + r.h); Corner(r.x, r.y + r.h, r.x, r.y); Corner(r.x, r.y, r.x + r.w, r.y); g.ClosePath();
                }
                g.Fill(FillRule.NonZero); if (first.edge) { g.strokeColor = new Color(0, 0, 0, 0.2f); g.lineWidth = 0.05f * k; g.Stroke(); } if (i == from) i++;
            }
            g.lineCap = LineCap.Round; foreach (var l in plan.lines) { g.strokeColor = UiView.Hex(l.color); g.lineWidth = (float)l.width * k; g.BeginPath(); g.MoveTo(V(l.x1, l.y1)); g.LineTo(V(l.x2, l.y2)); g.Stroke(); }
        }
    }

    /// <summary>A dashed line along the edge of a rounded box, which style sheets do not have here.</summary>
    static class UiDashes
    {
        public static void Draw(MeshGenerationContext c, Color color, float width, float round)
        {
            var r = c.visualElement.localBound; float w = r.width - width, h = r.height - width, q = Mathf.Min(round - width / 2, Mathf.Min(w, h) / 2); if (!(w > 0) || !(h > 0)) return; float arc = Mathf.PI / 2 * q, a = w - 2 * q, b = h - 2 * q, all = 2 * (a + b) + 4 * arc; int n = Mathf.Max(4, Mathf.RoundToInt(all / (width * 3))); float step = all / n; var g = c.painter2D; g.strokeColor = color; g.lineWidth = width; g.lineCap = LineCap.Butt;
            Vector2 At(float s)
            {
                float o = width / 2; for (int side = 0; side < 4; side++)
                {
                    float len = side % 2 == 0 ? a : b; Vector2 from = side == 0 ? new Vector2(o + q, o) : side == 1 ? new Vector2(o + w, o + q) : side == 2 ? new Vector2(o + w - q, o + h) : new Vector2(o, o + h - q), dir = side == 0 ? Vector2.right : side == 1 ? Vector2.up : side == 2 ? Vector2.left : Vector2.down, inward = side == 0 ? Vector2.up : side == 1 ? Vector2.left : side == 2 ? Vector2.down : Vector2.right;
                    if (s <= len) return from + dir * s; s -= len; if (s <= arc) { float t = s / q; return from + dir * len + inward * q + dir * (Mathf.Sin(t) * q) - inward * (Mathf.Cos(t) * q); } s -= arc;
                }
                return new Vector2(o + q, o);
            }
            for (int i = 0; i < n; i++) { g.BeginPath(); for (int k = 0; k <= 4; k++) { var p = At(i * step + k * step * 2 / 3 / 4); if (k == 0) g.MoveTo(p); else g.LineTo(p); } g.Stroke(); }
        }
    }

    /// <summary>Small painted pictures for what the style sheet cannot say: the ring of all colours, and the fields of the colour picker.</summary>
    static class UiPaint
    {
        static Texture2D ring, hues; static readonly Color[] Ring = { UiView.Hex("#e8674a"), UiView.Hex("#f0b437"), UiView.Hex("#58b368"), UiView.Hex("#4a9ec4"), UiView.Hex("#8a62a8"), UiView.Hex("#e8674a") };
        static Texture2D New(int w, int h) => new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.HideAndDontSave };
        public static Texture2D AllColors
        {
            get
            {
                if (ring != null) return ring; const int N = 96; ring = New(N, N); var p = new Color[N * N]; for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) { double a = Math.Atan2(x + 0.5 - N / 2.0, y + 0.5 - N / 2.0) / (2 * Math.PI); if (a < 0) a += 1; float t = (float)a * 5; int i = Mathf.Min(4, (int)t); p[y * N + x] = Color.Lerp(Ring[i], Ring[i + 1], t - i); } ring.SetPixels(p); ring.Apply(false, true); return ring;
            }
        }
        public static Texture2D Hues { get { if (hues != null) return hues; hues = New(96, 1); for (int i = 0; i < 96; i++) hues.SetPixel(i, 0, Color.HSVToRGB(i / 95f, 1, 1)); hues.Apply(false, true); return hues; } }
        /// <summary>Brightness upwards, strength to the right.</summary>
        public static void Field(ref Texture2D t, float hue) { const int N = 32; if (t == null) t = New(N, N); var p = new Color[N * N]; for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) p[y * N + x] = Color.HSVToRGB(hue, x / (N - 1f), y / (N - 1f)); t.SetPixels(p); t.Apply(); }
    }
}
