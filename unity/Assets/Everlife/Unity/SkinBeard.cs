using System;
using System.Threading.Tasks;
using Everlife.Core;
using Everlife.People;
using UnityEngine;

namespace Everlife.Unity
{
    /// <summary>
    /// Short beards and shaved heads of the realistic look. The browser game paints them into the skin picture as soft spots, which reads as a coloured patch. Here the skin is painted without them, and
    /// SkinSurface.hlsl draws single hairs from _SkinStubble. Thickness: beard = free fourth channel of the picture (255 = none), scalp = distance from the hairline in aTwo.y (SkinDetail.cs).
    /// </summary>
    static class SkinBeard
    {
        const double Mid = 0.5172, MouthU = 0.9095; // as in People/Skin.cs
        static double Sm(double a, double b, double t) { t = Math.Max(0, Math.Min(1, (t - a) / (b - a))); return t * t * (3 - 2 * t); }
        /// <summary>The same person without beard and hair, for the skin painter.</summary>
        public static Appearance Shaved(Appearance a) => new Appearance { baseBody = a.baseBody, skin = a.skin, makeup = a.makeup, hair = new Hair { style = "kopasz", color = a.hair.color }, facialHair = new StyleColor { style = "nincs", color = a.facialHair?.color } };
        public static bool Has(Appearance a, string stage) { string s = a.facialHair?.style; return !(Looks.IsKid(stage) || string.IsNullOrEmpty(s) || s == "nincs"); }
        /// <summary>For _Scalp (as Look) and _ScalpMore: thickness of the hairs on the skin of the head, and how far the hairline moves down, in the measure of aTwo.y.</summary>
        public static void Scalp(Appearance a, out Vector4 look, out Vector4 more)
        {
            string s = a.hair.style; if (s == "kopasz") { look = more = Vector4.zero; return; } bool shaved = s == "nullas", sides = Looks.Sides(s) < 0.05, tied = Looks.Tied(s); look = Colour(a.hair.color, shaved || sides ? 44 : 34); more = new Vector4(shaved ? 0.78f : sides ? 0.7f : tied ? 0.95f : 0.6f, tied ? 1.09f : 0, 0, 0);
        }
        /// <summary>For _Stubble: colour of the hairs in linear light, and how many tiles fit on the picture (few tiles = long hairs). Stubble is duller and darker than the hair of the head.</summary>
        public static Vector4 Look(StyleColor b) => Colour(b.color, b.style == "korszakall" || b.style == "kecske" ? 30 : b.style == "borosta" || b.style == "bajusz" ? 46 : 36);
        static Vector4 Colour(string hex, float tiles)
        {
            var c = SkinPaint.Linear(hex); double l = c[0] * 0.2126 + c[1] * 0.7152 + c[2] * 0.0722; float F(int i) => (float)((l + (c[i] - l) * 0.62) * 0.72); return new Vector4(F(0), F(1), F(2), tiles);
        }
        /// <summary>Thickness 0 … 1 at a place of the picture. The outlines are those of People/Skin.cs (Beard).</summary>
        static double At(string style, double u, double v)
        {
            double d = Math.Abs(v - Mid), x = (u - MouthU) / 0.0165, y = (v - Mid) / 0.0235, lip = Math.Sqrt(x * x + y * y), side = 0.879 + 0.012 * Sm(0.03, 0.06, d) - 0.05 * Sm(0.07, 0.13, d), low = 0.957 - 0.02 * Sm(0.05, 0.13, d);
            double jaw = Sm(side, side + 0.012, u) * (1 - Sm(low, low + 0.018, u)) * Sm(0.92, 1.12, lip) * (1 - Sm(0.125, 0.145, d)); if (d < 0.004 && u < 0.892) jaw *= 0.4; if (style == "korszakall") return jaw * (1 - Sm(0.029, 0.042, d)); if (style == "borosta") return jaw * 0.46; if (style == "bajusz") return jaw * 0.14;
            if (style != "kecske") return jaw * 0.85; double chin = (1 - Sm(0.017, 0.026, d)) * Sm(0.93, 1.1, lip) * Sm(0.886, 0.895, u) * (1 - Sm(0.955, 0.972, u)) * (u < MouthU ? 0.8 * Sm(0.002, 0.005, d) : 1); return Math.Max(chin * 0.95, jaw * 0.2);
        }
        /// <summary>Writes the thickness into the fourth channel. px: bottom row first.</summary>
        public static void Mark(byte[] px, int size, string style)
        {
            int x0 = (int)(0.81 * size), x1 = Math.Min(size, (int)(0.985 * size)), y0 = Math.Max(0, (int)((Mid - 0.15) * size)), y1 = Math.Min(size, (int)((Mid + 0.15) * size)); for (int y = y0; y < y1; y++) for (int x = x0; x < x1; x++) { double t = At(style, (x + 0.5) / size, (y + 0.5) / size); if (t > 0) px[((size - 1 - y) * size + x) * 4 + 3] = (byte)(255 - Math.Round(255 * t)); }
        }

        /// <summary>
        /// The game's darker skin colours are far more orange than real skin (red to green up to 2.85, green to blue up to 2.4; measured skin: 1.45 to 2.05 and 1.27 to 1.47, X-Rite ColorChecker and others). Brings the hue most of the way there, brightness stays.
        /// c: material colour in linear light, for a picture whose middle is 190.
        /// </summary>
        public static double[] Natural(double[] c)
        {
            double l = (c[0] * 0.2126 + c[1] * 0.7152 + c[2] * 0.0722) * 0.515; if (l <= 1e-4 || c[1] <= 1e-5 || c[2] <= 1e-5) return c; double t = Math.Max(0, Math.Min(1.1, Math.Log(0.58 / l) / Math.Log(0.58 / 0.08))), rg = 1.43 + 0.60 * t, gb = 1.27 + 0.20 * t;
            rg *= Math.Pow(c[0] / c[1] / rg, 0.25); gb *= Math.Pow(c[1] / c[2] / gb, 0.25); double g = l / 0.515 / (rg * 0.2126 + 0.7152 + 0.0722 / gb); return new[] { g * rg, g, g / gb };
        }

        public const int Tile = 512;
        /// <summary>_SkinStubble: four layers (R, G, B, A) of short hairs that grow to the right (down the face); one more layer for each quarter of thickness. Repeats without a seam.</summary>
        public static byte[] Hairs()
        {
            const int N = Tile, Count = 430; var o = new byte[N * N * 4]; Parallel.For(0, 4, k =>
            {
                var r = new System.Random(71 + k * 13); double R() => r.NextDouble(); var c = new float[N * N]; for (int i = 0; i < Count; i++)
                {
                    double x = R() * N, y = R() * N, turn = (R() + R() - 1) * 0.75, bend = (R() - 0.5) * 0.9, len = 26 + 34 * R(), wide = 1.25 + 0.75 * R(), tone = 0.55 + 0.45 * R(); int steps = (int)(len * 1.5);
                    for (int s = 0; s <= steps; s++)
                    {
                        double t = (double)s / steps, w = wide * (1 - 0.75 * t * t) * 0.5 + 0.35; int bx = (int)Math.Floor(x), by = (int)Math.Floor(y); for (int j = -2; j <= 2; j++) for (int q = -2; q <= 2; q++) { double dx = bx + q + 0.5 - x, dy = by + j + 0.5 - y, a = Math.Max(0, Math.Min(1, w + 0.5 - Math.Sqrt(dx * dx + dy * dy))) * tone; int at = ((by + j) % N + N) % N * N + ((bx + q) % N + N) % N; if (a > c[at]) c[at] = (float)a; }
                        x += Math.Cos(turn + bend * t) * len / steps; y += Math.Sin(turn + bend * t) * len / steps;
                    }
                }
                for (int i = 0; i < c.Length; i++) o[i * 4 + k] = (byte)(c[i] * 255 + 0.5f);
            }); return o;
        }
    }
}
