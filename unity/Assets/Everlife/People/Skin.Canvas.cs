using System;
using System.Collections.Generic;
using Everlife.Core;

namespace Everlife.People
{
    public static partial class SkinPaint
    {
        internal struct Rgb { public double r, g, b; public Rgb(double r, double g, double b) { this.r = r; this.g = g; this.b = b; } }

        /// <summary>
        /// A square, opaque drawing surface with the few brushes the skin needs. Colours are 0 … 255 sRGB and are mixed as such, like on a browser canvas,
        /// but without rounding to 8 bits after every stroke, so soft spots do not band.
        /// </summary>
        internal sealed class Canvas
        {
            readonly int Z; readonly float[] c;
            public Canvas(int size) { Z = size; c = new float[size * size * 3]; }
            public void Clear(double r, double g, double b) { for (int i = 0; i < c.Length; i += 3) { c[i] = (float)r; c[i + 1] = (float)g; c[i + 2] = (float)b; } }
            void Mix(int i, in Rgb q, double a) { c[i] = (float)(c[i] + (q.r - c[i]) * a); c[i + 1] = (float)(c[i + 1] + (q.g - c[i + 1]) * a); c[i + 2] = (float)(c[i + 2] + (q.b - c[i + 2]) * a); }
            public void Wash(double r, double g, double b, double a) { var q = new Rgb(r, g, b); for (int i = 0; i < c.Length; i += 3) Mix(i, q, a); }
            public byte[] Bytes() { var o = new byte[Z * Z * 4]; for (int i = 0, j = 0; i < c.Length; i += 3, j += 4) { o[j] = B(c[i]); o[j + 1] = B(c[i + 1]); o[j + 2] = B(c[i + 2]); o[j + 3] = 255; } return o; }
            static byte B(double v) => (byte)Js.Clamp(Js.Round(v), 0, 255);

            /// <summary>Draws a picture over the whole surface: averaged when it gets smaller, blended between pixels when it gets larger.</summary>
            public void Draw(Picture p, double alpha)
            {
                if (p.w == Z && p.h == Z) { for (int i = 0, j = 0; i < c.Length; i += 3, j += 4) Mix(i, new Rgb(p.rgba[j], p.rgba[j + 1], p.rgba[j + 2]), alpha * p.rgba[j + 3] / 255); return; }
                Axis(p.w, out var x0, out var xw); Axis(p.h, out var y0, out var yw);
                for (int y = 0, o = 0; y < Z; y++) for (int x = 0; x < Z; x++, o += 3)
                    {
                        double r = 0, g = 0, b = 0, a = 0; for (int j = 0; j < yw[y].Length; j++) { int row = (y0[y] + j) * p.w; double wy = yw[y][j]; for (int i = 0; i < xw[x].Length; i++) { int k = (row + x0[x] + i) * 4; double w = wy * xw[x][i] * p.rgba[k + 3]; r += p.rgba[k] * w; g += p.rgba[k + 1] * w; b += p.rgba[k + 2] * w; a += w; } }
                        if (a > 0) Mix(o, new Rgb(r / a, g / a, b / a), alpha * a / 255);
                    }
            }
            void Axis(int n, out int[] at, out double[][] weight)
            {
                at = new int[Z]; weight = new double[Z][]; double k = (double)n / Z;
                for (int i = 0; i < Z; i++)
                {
                    if (k <= 1) { double x = Js.Clamp((i + 0.5) * k - 0.5, 0, n - 1); int f = Math.Min(Math.Max(0, n - 2), (int)x); at[i] = f; weight[i] = n == 1 ? new[] { 1.0 } : new[] { 1 - (x - f), x - f }; continue; }
                    double a = i * k, b = a + k; int s = (int)a, e = Math.Min(n, (int)Math.Ceiling(b - 1e-9)); var w = new double[e - s]; double t = 0; for (int j = s; j < e; j++) t += w[j - s] = Math.Min(b, j + 1) - Math.Max(a, j); for (int j = 0; j < w.Length; j++) w[j] /= t; at[i] = s; weight[i] = w;
                }
            }

            /// <summary>Soft oval: full strength up to "inner", 0.55 of it halfway, nothing at the edge. turn: rotation in radians.</summary>
            public void Blob(double cx, double cy, double rx, double ry, in Rgb q, double al, double inner, double turn)
            {
                double cs = Math.Cos(turn), sn = Math.Sin(turn), ex = Math.Sqrt(rx * cs * rx * cs + ry * sn * ry * sn), ey = Math.Sqrt(rx * sn * rx * sn + ry * cs * ry * cs), small = Math.Min(rx, ry); int x0 = Math.Max(0, Js.Floor(cx - ex)), x1 = Math.Min(Z - 1, Js.Floor(cx + ex)), y0 = Math.Max(0, Js.Floor(cy - ey)), y1 = Math.Min(Z - 1, Js.Floor(cy + ey));
                for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++)
                    {
                        double dx = x + 0.5 - cx, dy = y + 0.5 - cy, a = (dx * cs + dy * sn) / rx, b = (dy * cs - dx * sn) / ry, d = Math.Sqrt(a * a + b * b); if (d >= 1) continue; double t = (d - inner) / (1 - inner), k = t <= 0 ? 1 : t < 0.5 ? 1 - 0.9 * t : 1.1 - 1.1 * t;
                        Mix((y * Z + x) * 3, q, al * k * Math.Min(1, 0.5 + (1 - d) * small));
                    }
            }

            /// <summary>A short straight line with square ends (one hair of a beard).</summary>
            public void Hair(double xa, double ya, double xb, double yb, double w, in Rgb q, double al)
            {
                double dx = xb - xa, dy = yb - ya, L = Math.Sqrt(dx * dx + dy * dy); if (L == 0) return; dx /= L; dy /= L; double h = w / 2; int x0 = Math.Max(0, Js.Floor(Math.Min(xa, xb) - h)), x1 = Math.Min(Z - 1, Js.Floor(Math.Max(xa, xb) + h)), y0 = Math.Max(0, Js.Floor(Math.Min(ya, yb) - h)), y1 = Math.Min(Z - 1, Js.Floor(Math.Max(ya, yb) + h));
                for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++) { int n = 0; for (int j = 0; j < 4; j++) for (int i = 0; i < 4; i++) { double px = x + (i + 0.5) / 4 - xa, py = y + (j + 0.5) / 4 - ya, t = px * dx + py * dy; if (t >= 0 && t <= L && Math.Abs(py * dx - px * dy) <= h) n++; } if (n > 0) Mix((y * Z + x) * 3, q, al * n / 16); }
            }

            // ---- outlines ----
            readonly List<double> path = new List<double>(); double px, py;
            public void Begin() => path.Clear();
            public void Move(double x, double y) { px = x; py = y; path.Add(x); path.Add(y); }
            public void Line(double x, double y) => Move(x, y);
            const int Steps = 12;
            public void Bezier(double ax, double ay, double bx, double by, double x, double y) { double sx = px, sy = py; for (int i = 1; i <= Steps; i++) { double t = (double)i / Steps, u = 1 - t, a = u * u * u, b = 3 * u * u * t, d = 3 * u * t * t, e = t * t * t; Move(a * sx + b * ax + d * bx + e * x, a * sy + b * ay + d * by + e * y); } }
            public void Quad(double ax, double ay, double x, double y) { double sx = px, sy = py; for (int i = 1; i <= Steps; i++) { double t = (double)i / Steps, u = 1 - t, a = u * u, b = 2 * u * t, d = t * t; Move(a * sx + b * ax + d * x, a * sy + b * ay + d * y); } }
            /// <summary>The outline is always closed when it is used.</summary>
            public void Close() { }

            /// <summary>Fills the outline (non-zero winding), softened by a Gaussian of this many pixels.</summary>
            public void Fill(in Rgb q, double al, double blur)
            {
                Frame(blur, 1, out int x0, out int y0, out int w, out int h); if (w <= 0 || h <= 0) return; var m = new float[w * h]; int n = path.Count / 2; var xs = new List<KeyValuePair<double, int>>();
                for (int y = 0; y < h; y++) for (int s = 0; s < 4; s++)
                    {
                        double yy = y0 + y + (s + 0.5) / 4; xs.Clear(); for (int i = 0; i < n; i++) { int j = (i + 1) % n; double ya = path[i * 2 + 1], yb = path[j * 2 + 1]; if (ya <= yy == yb <= yy) continue; double xa = path[i * 2], xb = path[j * 2]; xs.Add(new KeyValuePair<double, int>(xa + (yy - ya) / (yb - ya) * (xb - xa), yb > ya ? 1 : -1)); }
                        Js.Sort(xs, (a, b) => a.Key - b.Key); int wind = 0; for (int i = 0; i + 1 < xs.Count; i++) { wind += xs[i].Value; if (wind == 0) continue; Span(m, y * w, w, xs[i].Key - x0, xs[i + 1].Key - x0); }
                    }
                Lay(m, x0, y0, w, h, q, al, blur);
            }
            static void Span(float[] m, int row, int w, double a, double b) { a = Math.Max(0, a); b = Math.Min(w, b); if (b <= a) return; int i = (int)a, e = Math.Min(w - 1, (int)b); for (; i <= e; i++) { double k = Math.Min(b, i + 1) - Math.Max(a, i); if (k > 0) m[row + i] = (float)(m[row + i] + k / 4); } }
            /// <summary>Draws the closed outline as a line of this width with round corners.</summary>
            public void Stroke(in Rgb q, double al, double width, double blur)
            {
                Frame(blur, width / 2 + 1, out int x0, out int y0, out int w, out int h); if (w <= 0 || h <= 0) return; var m = new float[w * h]; int n = path.Count / 2; double r = width / 2;
                for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) { double cx = x0 + x + 0.5, cy = y0 + y + 0.5, best = 1e9; for (int i = 0; i < n; i++) { int j = (i + 1) % n; double ax = path[i * 2], ay = path[i * 2 + 1], dx = path[j * 2] - ax, dy = path[j * 2 + 1] - ay, L = dx * dx + dy * dy, t = L > 0 ? Js.Clamp(((cx - ax) * dx + (cy - ay) * dy) / L) : 0, ex = cx - ax - dx * t, ey = cy - ay - dy * t; best = Math.Min(best, ex * ex + ey * ey); } m[y * w + x] = (float)Js.Clamp(r - Math.Sqrt(best) + 0.5); }
                Lay(m, x0, y0, w, h, q, al, blur);
            }
            void Frame(double blur, double more, out int x0, out int y0, out int w, out int h)
            {
                double ax = 1e9, ay = 1e9, bx = -1e9, by = -1e9; for (int i = 0; i < path.Count; i += 2) { ax = Math.Min(ax, path[i]); bx = Math.Max(bx, path[i]); ay = Math.Min(ay, path[i + 1]); by = Math.Max(by, path[i + 1]); }
                double r = Math.Ceiling(blur * 3) + more; x0 = Math.Max(0, Js.Floor(ax - r)); y0 = Math.Max(0, Js.Floor(ay - r)); w = Math.Min(Z, Js.Floor(bx + r) + 1) - x0; h = Math.Min(Z, Js.Floor(by + r) + 1) - y0;
            }
            void Lay(float[] m, int x0, int y0, int w, int h, in Rgb q, double al, double blur)
            {
                if (blur > 0)
                {
                    int r = (int)Math.Ceiling(blur * 3); var k = new double[r + 1]; double s = 0; for (int i = 0; i <= r; i++) { k[i] = Math.Exp(-i * i / (2 * blur * blur)); s += i > 0 ? 2 * k[i] : k[i]; } for (int i = 0; i <= r; i++) k[i] /= s; var t = new float[m.Length];
                    for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) { double v = 0; for (int i = -r; i <= r; i++) if (x + i >= 0 && x + i < w) v += m[y * w + x + i] * k[Math.Abs(i)]; t[y * w + x] = (float)v; }
                    for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) { double v = 0; for (int i = -r; i <= r; i++) if (y + i >= 0 && y + i < h) v += t[(y + i) * w + x] * k[Math.Abs(i)]; m[y * w + x] = (float)v; }
                }
                for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) { double v = m[y * w + x]; if (v > 0) Mix(((y0 + y) * Z + x0 + x) * 3, q, al * Math.Min(1, v)); }
            }
        }

        // ---- the other pictures of src/assets/people (data.ts, materials.ts) ----
        // Pictures with "a" in info.json are twice as wide: colour on the left, transparency as grey on the right.

        /// <summary>Tintable grey picture for hair and clothes. Two bytes per pixel, bottom row first: brightness, transparency (255 without alpha; 12% stronger, so hair does not thin out from afar).</summary>
        public static byte[] Grey(Picture p, bool alpha, out int w, out int h)
        {
            w = alpha ? p.w / 2 : p.w; h = p.h; var o = new byte[w * h * 2]; for (int y = 0; y < h; y++) { int row = (h - 1 - y) * p.w; for (int x = 0; x < w; x++) { int q = (y * w + x) * 2; o[q] = p.rgba[(row + x) * 4]; o[q + 1] = alpha ? (byte)Math.Min(255, p.rgba[(row + x + w) * 4] * 1.12) : (byte)255; } } return o;
        }
        /// <summary>Coloured picture (eyes, teeth, glasses). RGBA, top row first.</summary>
        public static Picture Coloured(Picture p, bool alpha)
        {
            int w = alpha ? p.w / 2 : p.w; var o = new byte[w * p.h * 4]; for (int y = 0; y < p.h; y++) for (int x = 0; x < w; x++) { int q = (y * w + x) * 4, s = (y * p.w + x) * 4; o[q] = p.rgba[s]; o[q + 1] = p.rgba[s + 1]; o[q + 2] = p.rgba[s + 2]; o[q + 3] = alpha ? p.rgba[(y * p.w + x + w) * 4] : p.rgba[s + 3]; } return new Picture { w = w, h = p.h, rgba = o };
        }
        /// <summary>Paints the iris of both eyes in this colour onto the eye picture ("szem", already through Coloured). Changes and returns it.</summary>
        public static Picture Iris(Picture p, string color)
        {
            int w = p.w, h = p.h; var d = p.rgba; var c = Linear(color); double r0 = ToSrgb(c[0]), g0 = ToSrgb(c[1]), b0 = ToSrgb(c[2]), mean = (r0 + g0 + b0) / 3; const double R = 0.121;
            for (int eye = 0; eye < 2; eye++)
            {
                double cx = eye == 0 ? 0.703 : 0.287, cy = eye == 0 ? 0.3 : 0.71;
                for (int y = Js.Floor((cy - R) * h); y < (cy + R) * h; y++) for (int x = Js.Floor((cx - R) * w); x < (cx + R) * w; x++)
                    {
                        double r = Js.Hypot((double)x / w - cx, (double)y / h - cy) / R; if (r > 1) continue; int i = (y * w + x) * 4; double l = (d[i] * 0.5 + d[i + 1] * 0.3 + d[i + 2] * 0.2) / 38, pup = Math.Min(1, Math.Max(0, (r - 0.36) / 0.07)), lm = Math.Max(0, (r - 0.72) / 0.28), lim = 1 - lm * lm * 0.72, glow = 0.72 + 0.55 * Math.Max(0, ((double)y / h - cy) / R), e = Math.Min(1, (1 - r) / 0.06), v = Math.Min(1.5, 0.45 + l * 0.5) * lim * pup * glow;
                        d[i] = Px(d[i], r0); d[i + 1] = Px(d[i + 1], g0); d[i + 2] = Px(d[i + 2], b0); byte Px(byte old, double q) => Even(old * (1 - e) + Math.Min(255, (Js.Lerp(q, mean, 0.28) * 0.8 + 0.02) * 255 * v + 5) * e);
                    }
            }
            for (int i = 0; i < d.Length; i += 4) if (d[i] > 120) { d[i] = Even(Math.Min(255, d[i] * 0.99)); d[i + 2] = Even(Math.Min(255, d[i + 2] * 0.98)); }
            return p;
        }
        /// <summary>Rounding of a browser's clamped byte array: halves go to the even number.</summary>
        static byte Even(double v) => (byte)Js.Clamp(Math.Round(v, MidpointRounding.ToEven), 0, 255);
    }
}
