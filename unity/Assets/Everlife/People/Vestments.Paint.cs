using System;
using Everlife.Core;

namespace Everlife.People
{
    /// <summary>An image as plain bytes: sRGB, RGBA, 4 bytes per pixel, first row = top of the picture (v = 1 in the meshes' texture coordinates).</summary>
    public sealed class Pixels { public readonly int w, h; public readonly byte[] rgba; public Pixels(int w, int h) { this.w = w; this.h = h; rgba = new byte[w * h * 4]; } }

    // The embroidery of the vestments: the drawings of vestment.ts (and "vines" of churchart.ts, "crossMark" of icons.ts), painted by a small
    // software rasteriser instead of a browser canvas. Wrap mode of all these textures: repeat.
    public static partial class Vestments
    {
        const string GOLD = "#d6ab4b";
        /// <summary>The texture of a material made by Make: "papi|szovet|id" (1024 x 1024, left half front, right half back; 512 pixels = 0.75 m at height 1.72) or "papi|epi|id" (256 x 1024). null for the others, which have plain colours. Takes some hundredths of a second; callers cache it.</summary>
        public static Pixels Paint(string material)
        {
            var p = material.Split('|'); if (p.Length < 3 || p[0] != "papi") return null; var v = Of(p[2]); return v == null ? null : p[1] == "szovet" ? Cloth(v) : p[1] == "epi" && v.epi != null ? Epi(v) : null;
        }
        static Pixels Cloth(Def v)
        {
            var c = new Canvas(1024, 1024); c.Rect(0, 0, 1024, 1024, v.@base); c.Alpha = v.kind == "gotikus" ? 0.12 : 0.55; Vines(c, 0, 0, 1024, 1024, v.kind == "felon" ? (v.@base == "#274b7c" ? GOLD : "#b98a35") : Js.Shade(v.@base, v.@base == "#7a1f2b" ? 0.3 : -0.12), 74); c.Alpha = 1;
            void Band(double x, double y, double w, double h) { c.Rect(x, y, w, h, GOLD); c.Rect(x + 6, y + 6, w - 12, h - 12, Js.Shade(GOLD, -0.35)); c.Rect(x + 9, y + 9, w - 18, h - 18, v.panel); Vines(c, x + 12, y + 12, w - 24, h - 24, GOLD, Math.Min(w, h) * 0.8); }
            if (v.kind == "romai") { Band(206, 0, 100, 1024); Band(718, 0, 100, 1024); Band(560, 170, 416, 100); Band(718, 160, 100, 120); Medal(c, 768, 220, 62, v.panel, false); Medal(c, 256, 330, 50, v.panel, false); }
            else if (v.kind == "gotikus") for (int x = 256; x <= 768; x += 512) { c.Rect(x - 46, 0, 92, 1024, v.panel); c.Rect(x - 50, 0, 6, 1024, GOLD); c.Rect(x + 44, 0, 6, 1024, GOLD); Vines(c, x - 40, 0, 80, 1024, GOLD, 76); Medal(c, x, 330, 52, v.panel, false); }
            else { for (int j = 0; j < 7; j++) for (int i = 0; i < 7; i++) Medal(c, 73 + i * 146 + (j % 2 != 0 ? 73 : 0), 90 + j * 146, 34, v.panel, true); c.Rect(512, 178, 512, 14, GOLD); Medal(c, 768, 330, 84, v.panel, true); }
            return c.To;
        }
        static Pixels Epi(Def v)
        {
            var c = new Canvas(256, 1024); c.Rect(0, 0, 256, 1024, v.epi); for (int x = 8; x <= 132; x += 124) { c.Rect(x, 0, 8, 1024, GOLD); c.Rect(x + 108, 0, 8, 1024, GOLD); for (int i = 0; i < 7; i++) { Medal(c, x + 58, 80 + i * 146, 42, v.panel, true); Vines(c, x + 12, 126 + i * 146, 92, 56, GOLD, 56); } }
            for (int i = 0; i < 24; i++) { c.Ellipse(128, 20 + i * 42, 6, 6, 0, "#f6dd8d"); c.Ring(128, 20 + i * 42, 6, 2, "#7d5a20"); } for (int i = 0; i < 40; i++) c.Rect(i * 6.4, 984, 5, 40, i % 2 != 0 ? GOLD : Js.Shade(GOLD, -0.3)); return c.To;
        }
        /// <summary>Embroidered medal with a cross; the western one has rays.</summary>
        static void Medal(Canvas c, double x, double y, double r, string bg, bool orth)
        {
            c.Ellipse(x, y, r, r, 0, GOLD); c.Ring(x, y, r, 3, Js.Shade(GOLD, -0.4)); c.Ellipse(x, y, r * 0.8, r * 0.8, 0, bg); c.Ring(x, y, r * 0.8, 2, Js.Shade(GOLD, -0.3)); for (int i = 0; i < 12; i++) { double a = i * 0.5236; c.Ellipse(x + Math.Cos(a) * r * 0.9, y + Math.Sin(a) * r * 0.9, r * 0.05, r * 0.05, 0, "#fbe9b4"); }
            double s = r * 0.52; c.Rect(x - s * 0.17, y - s, s * 0.34, s * 2, "#f3d98a"); c.Rect(x - s * 0.7, y - s * 0.5, s * 1.4, s * 0.34, "#f3d98a"); if (!orth) for (int i = 0; i < 8; i++) { double a = i * 0.7854 + 0.39, ca = Math.Cos(a), sa = Math.Sin(a); c.Line(x + ca * r * 0.3, y + sa * r * 0.3, x + ca * r * 0.68, y + sa * r * 0.68, 3, "#f3d98a"); }
        }
        /// <summary>Tendrils, clipped to the rectangle.</summary>
        static void Vines(Canvas c, double x, double y, double w, double h, string col, double step)
        {
            c.Clip(x, y, w, h); double q = step / 64; string[] tone = { Js.Shade(col, -0.45), col, Js.Shade(col, 0.4) }; double[] lw = { 7 * q, 5 * q, 1.8 * q }; string knob = Js.Shade(col, 0.25);
            for (int j = 0; j * step < h; j++) for (int i = 0; i * step < w; i++)
                {
                    double X = x + (i + 0.5) * step, Y = y + (j + 0.5) * step, f = (i + j) % 2 != 0 ? 1 : -1;
                    for (int k = 0; k < 3; k++)
                    {
                        c.Move(X - 32 * q, Y); c.Bezier(X - 14 * q, Y - 30 * q * f, X + 22 * q, Y - 24 * q * f, X + 16 * q, Y + 2 * q * f); c.Bezier(X + 10 * q, Y + 18 * q * f, X - 12 * q, Y + 12 * q * f, X - 4 * q, Y - 4 * q * f); c.Stroke(lw[k], tone[k]);
                        c.Move(X + 16 * q, Y); c.Quad(X + 24 * q, Y + 22 * q * f, X + 32 * q, Y); c.Stroke(lw[k], tone[k]);
                    }
                    c.Ellipse(X - 3 * q, Y - 3 * q * f, 5 * q, 5 * q, 0, knob); c.Ellipse(X + 22 * q, Y - 20 * q * f, 9 * q, 4 * q, 0.7 * f, col); c.Ellipse(X - 20 * q, Y + 16 * q * f, 9 * q, 4 * q, 0.7 * f, col);
                }
            c.Unclip();
        }

        /// <summary>Just enough of a canvas for the drawings above, on an opaque background, with smooth edges.</summary>
        sealed class Canvas
        {
            const int Sub = 16; public readonly Pixels To; public double Alpha = 1; readonly int w, h; int x0, y0, x1, y1; readonly float[] cov; readonly float[] dist; double px, py; int bx0, by0, bx1, by1; readonly double[] seg = new double[4 * 64]; int ns;
            public Canvas(int w, int h) { To = new Pixels(w, h); this.w = w; this.h = h; cov = new float[w + 2]; dist = new float[w * h]; for (int i = 0; i < dist.Length; i++) dist[i] = 1e9f; Unclip(); }
            public void Clip(double x, double y, double cw, double ch) { x0 = Math.Max(0, (int)Math.Round(x)); y0 = Math.Max(0, (int)Math.Round(y)); x1 = Math.Min(w, (int)Math.Round(x + cw)); y1 = Math.Min(h, (int)Math.Round(y + ch)); }
            public void Unclip() { x0 = y0 = 0; x1 = w; y1 = h; }
            void Put(int x, int y, double k, int r, int g, int b)
            {
                k *= Alpha; if (k <= 0) return; if (k > 1) k = 1; int o = (y * w + x) * 4; var d = To.rgba; d[o] = (byte)(d[o] + (r - d[o]) * k + 0.5); d[o + 1] = (byte)(d[o + 1] + (g - d[o + 1]) * k + 0.5); d[o + 2] = (byte)(d[o + 2] + (b - d[o + 2]) * k + 0.5); d[o + 3] = 255;
            }
            public void Rect(double x, double y, double rw, double rh, string col)
            {
                Js.HexToRgb(col, out int r, out int g, out int b); double X = x + rw, Y = y + rh; for (int j = Math.Max(y0, Js.Floor(y)); j < Math.Min(y1, Js.Ceil(Y)); j++) { double ky = Math.Min(Y, j + 1) - Math.Max(y, j); for (int i = Math.Max(x0, Js.Floor(x)); i < Math.Min(x1, Js.Ceil(X)); i++) Put(i, j, ky * (Math.Min(X, i + 1) - Math.Max(x, i)), r, g, b); }
            }
            /// <summary>Adds a stretch of one sub-row to the coverage of the current pixel row.</summary>
            void Span(double a, double b, float k) { a = Math.Max(a, x0); b = Math.Min(b, x1); if (b <= a) return; int i = (int)a, e = (int)b; if (i == e) { cov[i] += (float)(b - a) * k; return; } cov[i] += (float)(i + 1 - a) * k; for (int q = i + 1; q < e; q++) cov[q] += k; if (e < x1) cov[e] += (float)(b - e) * k; }
            void Row(int y, int from, int to, int r, int g, int b) { from = Math.Max(from, x0); to = Math.Min(to, x1); for (int i = from; i < to; i++) { if (cov[i] > 0) Put(i, y, cov[i], r, g, b); cov[i] = 0; } }
            public void Ellipse(double cx, double cy, double rx, double ry, double rot, string col) => Disc(cx, cy, rx, ry, rot, 0, col);
            /// <summary>Outline of a circle.</summary>
            public void Ring(double cx, double cy, double r, double lw, string col) => Disc(cx, cy, r + lw / 2, r + lw / 2, 0, Math.Max(0, r - lw / 2), col);
            void Disc(double cx, double cy, double rx, double ry, double rot, double hole, string col)
            {
                Js.HexToRgb(col, out int r, out int g, out int b); double c = Math.Cos(rot), s = Math.Sin(rot), A = c * c / (rx * rx) + s * s / (ry * ry), B = 2 * c * s * (1 / (rx * rx) - 1 / (ry * ry)), C = s * s / (rx * rx) + c * c / (ry * ry), ey = Math.Sqrt(rx * rx * s * s + ry * ry * c * c), ex = Math.Sqrt(rx * rx * c * c + ry * ry * s * s);
                for (int j = Math.Max(y0, Js.Floor(cy - ey)); j < Math.Min(y1, Js.Ceil(cy + ey)); j++)
                {
                    for (int q = 0; q < Sub; q++) { double y = j + (q + 0.5) / Sub - cy, D = B * B * y * y - 4 * A * (C * y * y - 1); if (D <= 0) continue; double m = -B * y / (2 * A), e = Math.Sqrt(D) / (2 * A), h2 = hole * hole - y * y; if (h2 > 0) { double e2 = Math.Sqrt(h2); Span(cx + m - e, cx - e2, 1f / Sub); Span(cx + e2, cx + m + e, 1f / Sub); } else Span(cx + m - e, cx + m + e, 1f / Sub); }
                    Row(j, Js.Floor(cx - ex), Js.Ceil(cx + ex) + 1, r, g, b);
                }
            }
            /// <summary>Straight line with flat ends.</summary>
            public void Line(double ax, double ay, double bx, double by, double lw, string col)
            {
                Js.HexToRgb(col, out int r, out int g, out int b); double dx = bx - ax, dy = by - ay, l = Math.Sqrt(dx * dx + dy * dy), nx = -dy / l * lw / 2, ny = dx / l * lw / 2; double[] X = { ax + nx, bx + nx, bx - nx, ax - nx }, Y = { ay + ny, by + ny, by - ny, ay - ny }; double lo = Math.Min(Math.Min(Y[0], Y[1]), Math.Min(Y[2], Y[3])), hi = Math.Max(Math.Max(Y[0], Y[1]), Math.Max(Y[2], Y[3])), le = Math.Min(Math.Min(X[0], X[1]), Math.Min(X[2], X[3])), ri = Math.Max(Math.Max(X[0], X[1]), Math.Max(X[2], X[3]));
                for (int j = Math.Max(y0, Js.Floor(lo)); j < Math.Min(y1, Js.Ceil(hi)); j++)
                {
                    for (int q = 0; q < Sub; q++) { double y = j + (q + 0.5) / Sub, a = 1e9, e = -1e9; for (int k = 0; k < 4; k++) { int m = (k + 1) % 4; if (Y[k] > y == Y[m] > y) continue; double x = X[k] + (X[m] - X[k]) * (y - Y[k]) / (Y[m] - Y[k]); a = Math.Min(a, x); e = Math.Max(e, x); } Span(a, e, 1f / Sub); } Row(j, Js.Floor(le), Js.Ceil(ri) + 1, r, g, b);
                }
            }
            public void Move(double x, double y) { px = x; py = y; ns = 0; }
            public void Quad(double ax, double ay, double x, double y) => Bezier(px + (ax - px) * 2 / 3, py + (ay - py) * 2 / 3, x + (ax - x) * 2 / 3, y + (ay - y) * 2 / 3, x, y);
            public void Bezier(double ax, double ay, double bx, double by, double x, double y)
            {
                const int N = 16; double sx = px, sy = py; for (int i = 1; i <= N; i++) { double t = (double)i / N, u = 1 - t, a = u * u * u, b = 3 * u * u * t, c = 3 * u * t * t, d = t * t * t, X = a * sx + b * ax + c * bx + d * x, Y = a * sy + b * ay + c * by + d * y; seg[ns * 4] = px; seg[ns * 4 + 1] = py; seg[ns * 4 + 2] = X; seg[ns * 4 + 3] = Y; ns++; px = X; py = Y; }
            }
            /// <summary>Draws the path so far with round ends and joints: every pixel by its distance from the line.</summary>
            public void Stroke(double lw, string col)
            {
                Js.HexToRgb(col, out int r, out int g, out int b); double hw = lw / 2, R = hw + 0.75; bx0 = w; by0 = h; bx1 = by1 = 0;
                for (int k = 0; k < ns; k++)
                {
                    double ax = seg[k * 4], ay = seg[k * 4 + 1], dx = seg[k * 4 + 2] - ax, dy = seg[k * 4 + 3] - ay, l = dx * dx + dy * dy; int i0 = Math.Max(x0, Js.Floor(Math.Min(ax, ax + dx) - R)), i1 = Math.Min(x1, Js.Ceil(Math.Max(ax, ax + dx) + R)), j0 = Math.Max(y0, Js.Floor(Math.Min(ay, ay + dy) - R)), j1 = Math.Min(y1, Js.Ceil(Math.Max(ay, ay + dy) + R)); if (i0 >= i1 || j0 >= j1) continue;
                    bx0 = Math.Min(bx0, i0); bx1 = Math.Max(bx1, i1); by0 = Math.Min(by0, j0); by1 = Math.Max(by1, j1);
                    for (int j = j0; j < j1; j++) for (int i = i0; i < i1; i++) { double x = i + 0.5 - ax, y = j + 0.5 - ay, t = l > 0 ? Js.Clamp((x * dx + y * dy) / l) : 0, ux = x - dx * t, uy = y - dy * t; float d = (float)(ux * ux + uy * uy); if (d < dist[j * w + i]) dist[j * w + i] = d; }
                }
                for (int j = by0; j < by1; j++) for (int i = bx0; i < bx1; i++) { int o = j * w + i; if (dist[o] > 1e8f) continue; double d = Math.Sqrt(dist[o]); dist[o] = 1e9f; Put(i, j, Js.Clamp(d + 0.5, -hw, hw) - Js.Clamp(d - 0.5, -hw, hw), r, g, b); }
                ns = 0;
            }
        }
    }
}
