using System;
using System.Runtime.CompilerServices;
using Everlife.Core;

namespace Everlife.People
{
    public static partial class Fabrics
    {
        // Single precision on purpose: the hash below takes fractions of large products, so the flowers grow in the same places as on a graphics card.
        [MethodImpl(MethodImplOptions.AggressiveInlining)] static float Fl(float x) => (float)Math.Floor(x);
        [MethodImpl(MethodImplOptions.AggressiveInlining)] static float Fr(float x) => x - (float)Math.Floor(x);
        static float Sin(float x) => (float)Math.Sin(x); static float Cos(float x) => (float)Math.Cos(x); static float Len(float x, float y) => (float)Math.Sqrt(x * x + y * y);
        [MethodImpl(MethodImplOptions.AggressiveInlining)] static float Mix(float a, float b, float t) => a + (b - a) * t;
        [MethodImpl(MethodImplOptions.AggressiveInlining)] static float C01(float x) => x < 0 ? 0 : x > 1 ? 1 : x;
        static float Ss(float a, float b, float x) { float t = C01((x - a) / (b - a)); return t * t * (3 - 2 * t); }
        static float Soft(float s, float px) => 1 - Ss(0.22f, 0.6f, px / s);
        const float T2 = 6.28318f;
        static float Hash(float x, float y, float z) { x = Fr(x * 0.3183099f + 0.1f) * 17; y = Fr(y * 0.3183099f + 0.1f) * 17; z = Fr(z * 0.3183099f + 0.1f) * 17; return Fr(x * y * z * (x + y + z)); }
        static float Noise(float x, float y, float z)
        {
            float a = Fl(x), b = Fl(y), c = Fl(z), u = x - a, v = y - b, w = z - c; u = u * u * (3 - 2 * u); v = v * v * (3 - 2 * v); w = w * w * (3 - 2 * w);
            return Mix(Mix(Mix(Hash(a, b, c), Hash(a + 1, b, c), u), Mix(Hash(a, b + 1, c), Hash(a + 1, b + 1, c), u), v), Mix(Mix(Hash(a, b, c + 1), Hash(a + 1, b, c + 1), u), Mix(Hash(a, b + 1, c + 1), Hash(a + 1, b + 1, c + 1), u), v), w);
        }

        /// <summary>A place on a sewn piece, from the vertex attribute aF: x, y = direction around the trunk or limb, z = length in metres, w = 0 trunk, 1 leg, 2 arm.</summary>
        public readonly struct Spot
        {
            public readonly float z, w, turn, R, px, py;
            public Spot(double fx, double fy, double fz, double fw) { float x = (float)fx, y = (float)fy; z = (float)fz; w = (float)fw; turn = (float)Math.Atan2(x, y); R = Radius(w); float a = x + 1e-5f, b = y + 1e-5f, l = Len(a, b); px = a / l * R; py = b / l * R; }
            /// <summary>Cells of size s; a whole number of them goes around, so there is no seam at the back.</summary>
            internal void Cells(float s, out float x, out float y) { float n = Around(s); x = turn / T2 * n + n; y = z / s; }
            internal float Around(float s) => Math.Max(4, Fl(T2 * R / s + 0.5f)); internal float CellX(float s) { float n = Around(s); return turn / T2 * n + n; }
            internal float U => turn * R;
            internal float N(float k) => Noise(px * k, py * k, z * k); internal float N(float kx, float ky, float kz) => Noise(px * kx, py * ky, z * kz);
        }
        /// <summary>The radius the cloth is unrolled with, in metres.</summary>
        public static float Radius(double part) => part < 0.5 ? 0.158f : part < 1.5 ? 0.092f : 0.058f;

        static float Rosette(float x, float y, float r, float a0) { float a = (float)Math.Atan2(y, x) + a0; return Len(x, y) - r * (0.72f + 0.28f * Cos(a * 5)); }
        static void Flower(in Spot p, float s, float r, float dens, float ap, ref float k, ref float k2)
        {
            p.Cells(s, out float qx, out float qy); float n = p.Around(s), cx = Fl(qx), cy = Fl(qy), w = ap / s;
            for (int i = -1; i <= 1; i++) for (int j = -1; j <= 1; j++)
                {
                    float gx = cx + i, gy = cy + j, hx = gx - n * Fl(gx / n), a = Hash(hx, gy, 3); if (a > dens) continue; float dx = qx - gx - (Hash(hx + 5.1f, gy + 5.1f, 3 + 5.1f) * 0.56f + 0.22f), dy = qy - gy - (Hash(hx + 9.7f, gy + 9.7f, 3 + 9.7f) * 0.56f + 0.22f), rr = r * (0.55f + 0.6f * Hash(hx + 2.3f, gy + 2.3f, 3 + 2.3f)), f = Rosette(dx, dy, rr, a * 6), l = Len(dx, dy);
                    k = Math.Max(k, (1 - Ss(-w, w, f)) * (0.72f + 0.28f * Ss(0, rr, l))); k2 = Math.Max(k2, 1 - Ss(-w, w, l - rr * 0.22f)); float b = a * 20, c = Cos(b), sn = Sin(b), ex = dx - c * rr * 1.25f, ey = dy - sn * rr * 1.25f, lx = c * ex + sn * ey, ly = -sn * ex + c * ey; k2 = Math.Max(k2, (1 - Ss(-w, w, Len(lx, ly * 2.4f) - rr * 0.42f)) * (1 - k) * 0.8f);
                }
        }
        /// <summary>The pattern at a place. ap: size of a pixel in metres. k: how much pattern colour; k2: how much of the second tone (leaves, thin lines); green: 1 if the leaves are green in any colour.</summary>
        public static void Pattern(int no, in Spot p, float ap, out float k, out float k2, out float green)
        {
            k = k2 = green = 0; float x, y, w, d;
            switch (no)
            {
                case 1: p.Cells(0.03f, out x, out y); x += Odd(y) * 0.5f; w = ap / 0.03f; k = 1 - Ss(0.2f - w, 0.2f + w, Len(Fr(x) - 0.5f, Fr(y) - 0.5f)); break;
                case 2: x = Fr(p.z / 0.052f); w = ap / 0.052f; k = Ss(0, w, x - 0.3f) * (1 - Ss(0, w, x - 0.62f)); break;
                case 3: x = Math.Abs(Fr(p.CellX(0.019f)) - 0.5f); k = 1 - Ss(0.09f, 0.09f + ap / 0.019f, x); break;
                case 4: p.Cells(0.022f, out x, out y); w = ap / 0.022f; k = (Ss(0.25f - w, 0.25f + w, Math.Abs(Fr(x) - 0.5f)) + Ss(0.25f - w, 0.25f + w, Math.Abs(Fr(y) - 0.5f))) * 0.5f; break;
                case 5:
                    p.Cells(0.085f, out x, out y); x = Math.Abs(Fr(x) - 0.5f); y = Math.Abs(Fr(y) - 0.5f); w = ap / 0.085f; k = (1 - Ss(0.17f - w, 0.17f + w, x) + (1 - Ss(0.17f - w, 0.17f + w, y))) * 0.42f;
                    k2 = Math.Max(1 - Ss(0.012f, 0.012f + w, Math.Abs(x - 0.33f)), 1 - Ss(0.012f, 0.012f + w, Math.Abs(y - 0.33f))) * 0.75f; break;
                case 6: Flower(p, 0.075f, 0.3f, 0.9f, ap, ref k, ref k2); break;
                case 7: Flower(p, 0.034f, 0.27f, 0.72f, ap, ref k, ref k2); break;
                case 8:
                    p.Cells(0.058f, out x, out y); x += Odd(y) * 0.5f; x = Fr(x) - 0.5f; y = Fr(y) - 0.5f; w = ap / 0.058f; d = Math.Min(Len(x + 0.08f, y + 0.08f), Len(x - 0.09f, y + 0.1f)) - 0.075f; k = 1 - Ss(-w, w, d);
                    d = Math.Min(Math.Abs(x - 0.05f + y * 0.35f), Math.Abs(x - 0.03f - y * 0.4f)); k2 = y >= -0.03f && y <= 0.14f ? 1 - Ss(0.01f, 0.01f + w, d) : 0; k2 = Math.Max(k2, 1 - Ss(-w, w, Len(x - 0.1f, (y - 0.14f) * 1.9f) - 0.07f)); green = 1; break;
                case 9: p.Cells(0.034f, out x, out y); x += Odd(y) * 0.5f; x = Fr(x) - 0.5f; y = Fr(y) - 0.5f; w = ap / 0.034f; k = 1 - Ss(-w, w, Len(x, y) - 0.17f * (0.68f + 0.32f * Cos((float)Math.Atan2(y, x) * 5 - 1.57f))); break;
                case 10: d = Math.Abs(p.turn - 1.5708f); if (!(p.w > 0.5f)) d = Math.Min(d, Math.Abs(p.turn + 1.5708f)); d *= p.R; k = Math.Max(1 - Ss(0.0032f, 0.0032f + ap, Math.Abs(Math.Abs(d) - 0.011f)), 1 - Ss(0.0032f, 0.0032f + ap, d)); break;
                case 11: d = Math.Abs(Fr(p.CellX(0.024f)) - 0.5f); k = Ss(0.35f, 0.65f, Math.Abs(Fr((p.z + d * 0.024f) / 0.006f) - 0.5f) * 2) * 0.32f * Soft(0.006f, ap); break;
            }
        }
        /// <summary>1 in every other row of cells.</summary>
        static float Odd(float y) { float r = Fl(y); return r - 2 * Fl(r / 2); }

        /// <summary>Height of the weave at a place in metres. edge: aRib there, if the garment has ribbed edges (otherwise 0).</summary>
        public static float Height(string fab, in Spot p, float px, float edge = 0)
        {
            float h, x; switch (fab)
            {
                case "pamut": h = p.N(900) * 0.00005f * Soft(0.0022f, px); break;
                case "selyem": h = p.N(24) * 0.0011f; break;
                case "szaten": h = p.N(26, 26, 9) * 0.0016f; break;
                case "bordas": h = Math.Abs(Fr(p.CellX(0.0052f)) - 0.5f) * 0.0021f * Soft(0.0052f, px); break;
                case "kotott": x = p.CellX(0.0075f); h = ((0.5f + 0.5f * Cos(T2 * x)) * 0.0011f + Math.Abs(Fr(p.z / 0.0058f + Math.Abs(Fr(x) - 0.5f)) - 0.5f) * 0.0011f) * Soft(0.0075f, px) + p.N(300) * 0.0003f; break;
                case "csavart":
                    {
                        x = (Fr(p.CellX(0.05f)) - 0.5f) * 2; float s = 0.23f * Sin(p.z * 105), rope = Math.Max(0, 0.42f - Math.Abs(x - s)) + Math.Max(0, 0.42f - Math.Abs(x + s)), side = Math.Abs(x) > 0.66f ? (0.5f + 0.5f * Cos(x * 42)) * 0.25f : 0; h = rope * 0.0068f + side * 0.004f * Soft(0.006f, px) + p.N(300) * 0.0004f; break;
                    }
                case "farmer": h = Math.Abs(Fr((p.U + p.z * 0.7f) / 0.0019f) - 0.5f) * 0.00028f * Soft(0.0019f, px) + p.N(38) * 0.0009f; break;
                case "bor": h = p.N(420) * 0.00028f * Soft(0.004f, px) + p.N(32) * 0.0014f; break;
                case "gyapju": h = p.N(340) * 0.0006f * Soft(0.005f, px) + p.N(120) * 0.0004f; break;
                case "barany": h = p.N(130) * 0.0042f + p.N(260) * 0.002f; break;
                case "pufi": h = p.N(34, 34, 60) * 0.0032f; break;
                case "szovet": h = p.N(700) * 0.00012f * Soft(0.003f, px) + p.N(14) * 0.0014f; break;
                case "sport": h = p.N(18) * 0.0011f; break;
                default: h = 0; break;
            }
            return edge > 0 ? Mix(h, (0.5f + 0.5f * Cos(T2 * p.CellX(0.0062f))) * 0.0024f * Soft(0.0062f, px), Ss(0.3f, 0.6f, edge)) : h;
        }

        /// <summary>
        /// Colour of the cloth at a place: linear r, g, b into o[0..2], opacity into o[3] (negative = cut away). tint, two: colour and pattern colour,
        /// seam: seam colour (linear); cut: aCut.x, distance from the cutting line; ndv: cosine between surface and view direction (sheer stockings only).
        /// </summary>
        public static void Colour(Spec m, int pattern, in Spot p, float ap, float cut, double[] tint, double[] two, double[] seam, float ndv, float[] o)
        {
            o[3] = 1; if (cut < 0) { o[0] = o[1] = o[2] = 0; o[3] = -1; return; } Pattern(pattern, p, ap, out float k, out float k2, out float green); k = C01(k); k2 = C01(k2);
            for (int i = 0; i < 3; i++) { float c = (float)tint[i], t = (float)two[i], leaf = pattern == 5 ? t * 0.35f + 0.35f : Mix(t * 0.55f + (i == 0 ? 0.02f : i == 1 ? 0.06f : 0.01f), i == 1 ? 0.14f : 0.03f, green); o[i] = Mix(Mix(c, t, k), leaf, k2); }
            if (m.fab == "farmer")
            {
                float w = p.N(9, 9, 5), fy = Cos(p.turn), front = p.w > 0.5f ? Ss(0.1f, 1, fy) : 0.35f, fade = front * (0.16f + 0.42f * w), lum = 0.35f + 0.65f * ((float)(tint[0] + tint[1] + tint[2]) * 0.6f), twill = 0.86f + 0.28f * Math.Abs(Fr((p.U + p.z * 0.7f) / 0.0019f) - 0.5f) * 2 * Soft(0.0019f, ap);
                for (int i = 0; i < 3; i++) o[i] = Mix(o[i], o[i] * 0.45f + (i == 0 ? 0.42f : i == 1 ? 0.5f : 0.6f) * lum, fade) * twill;
                if (p.w > 0.5f && p.w < 1.5f) { float a = Math.Abs(Math.Abs(p.turn) - 1.5708f) * p.R, dark = 1 - 0.34f * (1 - Ss(0.0008f, 0.0022f + ap, a)), st = Fr(p.z / 0.006f) >= 0.35f ? (1 - Ss(0.0005f, 0.0009f + ap, Math.Abs(a - 0.004f))) * 0.55f : 0; for (int i = 0; i < 3; i++) o[i] = Mix(o[i] * dark, i == 0 ? 0.42f : i == 1 ? 0.22f : 0.07f, st); }
            }
            float mul = m.fab == "gyapju" || m.fab == "kotott" || m.fab == "csavart" ? 0.84f + 0.32f * p.N(420) : m.fab == "barany" ? 0.72f + 0.5f * p.N(130) : 1; if (!m.trim && cut < 0.0009f) mul *= 0.82f; for (int i = 0; i < 3; i++) o[i] *= mul; if (m.trim && cut < 0.0014f) for (int i = 0; i < 3; i++) o[i] = (float)seam[i];
            if (m.Lace) { p.Cells(0.013f, out float x, out float y); x = Fr(x) - 0.5f; y = Fr(y) - 0.5f; float la = Rosette(x, y, 0.34f, 0), net = Math.Min(Math.Abs(Math.Abs(x) - 0.5f), Math.Abs(Math.Abs(y) - 0.5f)); o[3] = la < 0 && la > -0.13f || net < 0.07f || Len(x, y) < 0.09f || cut < 0.0035f || ap > 0.0045f ? 1 : 0; }
            if (m.Sheer) o[3] = Mix(0.93f, (float)Js.Fixed(m.cover, 2), Ss(0.05f, 0.75f, ndv));
        }

        static byte Srgb(float c) { double v = c < 0.0031308 ? c * 12.92 : 1.055 * Math.Pow(c, 0.41666) - 0.055; return (byte)(Js.Clamp(v) * 255 + 0.5); }
        static Spot At(int part, double z0, double len, int w, int h, int x, int y) { double a = ((x + 0.5) / w - 0.5) * Math.PI * 2; return new Spot(Math.Sin(a), Math.Cos(a), z0 + len * (1 - (y + 0.5) / h), part); }
        /// <summary>
        /// Bakes cloth into an image: once around the trunk (part 0), leg (1) or arm (2), and from z0 to z0 + len metres along it (first row = top).
        /// Texture coordinates to use it: u = atan2(aF.x, aF.y) / 2pi + 0.5, v = (aF.z - z0) / len. No seams or cut edges; colours as '#rrggbb'.
        /// </summary>
        public static Pixels Paint(Spec m, int part, string color, string color2, double z0, double len, int w, int h)
        {
            var im = new Pixels(w, h); double[] c = Sewing.Linear(color), t = Sewing.Linear(color2); int no = PatternNo(m.pat); float ap = PixelSize(part, len, w, h); var o = new float[4];
            for (int y = 0, i = 0; y < h; y++) for (int x = 0; x < w; x++, i += 4) { Colour(m, no, At(part, z0, len, w, h, x, y), ap, 1, c, t, t, 1, o); im.rgba[i] = Srgb(o[0]); im.rgba[i + 1] = Srgb(o[1]); im.rgba[i + 2] = Srgb(o[2]); im.rgba[i + 3] = (byte)(C01(o[3]) * 255 + 0.5f); } return im;
        }
        /// <summary>The relief of the same patch as a tangent-space normal map (x along u, y up, z out; linear, 0.5 = zero); alpha holds the height, 255 = highest.</summary>
        public static Pixels Relief(Spec m, int part, double z0, double len, int w, int h, bool ribbed = false)
        {
            var im = new Pixels(w, h); float ap = PixelSize(part, len, w, h), sx = (float)(2 * Math.PI * Radius(part) / w), sy = (float)(len / h), top = 1e-9f; var H = new float[(h + 2) * w]; for (int y = -1; y <= h; y++) for (int x = 0; x < w; x++) { float q = Height(m.fab, At(part, z0, len, w, h, x, y), ap, ribbed ? 1 : 0); H[(y + 1) * w + x] = q; if (q > top) top = q; }
            for (int y = 0, i = 0; y < h; y++) for (int x = 0; x < w; x++, i += 4)
                {
                    int r = (y + 1) * w; float nx = -(H[r + (x + 1) % w] - H[r + (x + w - 1) % w]) / (2 * sx), ny = -(H[r - w + x] - H[r + w + x]) / (2 * sy), l = (float)Math.Sqrt(nx * nx + ny * ny + 1); nx = nx / l * 0.85f; ny = ny / l * 0.85f; float nz = 0.15f + 0.85f / l; l = (float)Math.Sqrt(nx * nx + ny * ny + nz * nz);
                    im.rgba[i] = (byte)((nx / l * 0.5f + 0.5f) * 255 + 0.5f); im.rgba[i + 1] = (byte)((ny / l * 0.5f + 0.5f) * 255 + 0.5f); im.rgba[i + 2] = (byte)((nz / l * 0.5f + 0.5f) * 255 + 0.5f); im.rgba[i + 3] = (byte)(C01(H[r + x] / top) * 255 + 0.5f);
                }
            return im;
        }
        static float PixelSize(int part, double len, int w, int h) => (float)Math.Max(2 * Math.PI * Radius(part) / w, len / h) + 1e-6f;
    }
}
