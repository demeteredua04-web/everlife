using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Everlife.Core;

namespace Everlife.People
{
    /// <summary>
    /// The calculated hairs of the realistic look: fine single hairs with soft edges, in columns from dense to one stray hair. (The browser look has its own picture: HairTexture.cs.)
    /// Pixels only; Unity/HairLook.cs makes the texture. Row 0 = roots (v = 0). RGBA, linear, 4 bytes per pixel:
    ///   R = a number of its own for every hair (tone, place of the highlight) · G = how high it lies in the lock, 0 = at the bottom · B = direction, 0.5 + sideways / along * 1/3, in units of the card · A = how much of the pixel is hair
    /// The smaller versions (mipmaps) are averaged here, colours weighted with A, so that nothing shines through between the hairs in the distance.
    /// </summary>
    public sealed class HairSheet
    {
        public const int Width = 2048, Height = 1024, Levels = 9;
        /// <summary>Dense: covers · Medium: most of the visible hair · Thin: ends of locks · Wisp: a few hairs · Stray: one or two · Base: closed, for braids and buns.</summary>
        public enum Kind { Dense, Medium, Thin, Wisp, Stray, Base }
        static readonly int[] Count = { 2, 3, 4, 4, 3, 1 }, Wide = { 240, 176, 112, 64, 24, 264 };
        /// <summary>Hairs per column, and into how many clumps their tips draw together.</summary>
        static readonly int[] Hairs = { 330, 135, 56, 13, 2, 900 }, Clumps = { 9, 6, 4, 2, 1, 1 };
        /// <summary>Left and right edge of one of the columns of that kind; pick = any number from 0 to 1.</summary>
        public static void Column(Kind k, double pick, out double u0, out double u1)
        {
            int x = 0; for (int i = 0; i < (int)k; i++) x += Count[i] * Wide[i]; int w = Wide[(int)k]; x += Math.Min(Count[(int)k] - 1, (int)(pick * Count[(int)k])) * w; u0 = (x + 1.0) / Width; u1 = (x + w - 1.0) / Width;
        }
        /// <summary>One array per size, the largest first.</summary>
        public byte[][] levels;

        struct One { public double x, to, pull, v0, v1, w, id, z, a1, f1, p1, a2, f2, p2; }
        static double Lerp(double a, double b, double t) => a + (b - a) * t;
        static double At(in One h, double v) => Lerp(h.x, h.to, h.pull * Js.Smooth(0.12, 1, v)) + (Math.Sin(v * h.f1 + h.p1) * h.a1 + Math.Sin(v * h.f2 + h.p2) * h.a2) * Js.Smooth(0, 0.35, v);

        /// <summary>Takes about a third of a second on a PC, on any thread.</summary>
        public static HairSheet Paint()
        {
            const int W = Width, H = Height; var px = new float[W * H * 4]; var jobs = new List<(int x, int kind, uint seed)>(); { int x = 0; for (int k = 0; k < Wide.Length; k++) for (int i = 0; i < Count[k]; i++) { jobs.Add((x, k, (uint)(101 + k * 17 + i))); x += Wide[k]; } }
            Parallel.ForEach(jobs, j =>
            {
                var r = Js.Rng(j.seed); var kind = (Kind)j.kind; int w = Wide[j.kind], n = Hairs[j.kind]; bool closed = kind == Kind.Base, dense = kind == Kind.Dense, stray = kind == Kind.Stray; double pad = closed ? 0 : stray ? 7 : 4; var clump = new double[Clumps[j.kind]]; for (int i = 0; i < clump.Length; i++) clump[i] = (i + 0.5 + (r() - 0.5) * 0.7) / clump.Length * 0.86 + 0.07; var all = new List<One>(n);
                for (int i = 0; i < n; i++)
                {
                    One h; h.x = closed || dense ? r() : Lerp(r(), (r() + r()) / 2, 0.55); h.to = clump[0]; foreach (double c in clump) if (Math.Abs(c - h.x) < Math.Abs(h.to - h.x)) h.to = c; h.to += (r() - 0.5) * 0.05; h.pull = closed ? 0 : dense ? 0.25 + r() * 0.45 : 0.45 + r() * 0.5; if (r() < 0.08 && !closed) h.pull = -0.25 * r(); // some leave the lock
                    h.v0 = closed ? 0 : dense ? r() * 0.03 : r() * r() * 0.12; h.v1 = closed ? 1.01 : dense ? Lerp(0.62, 1, Math.Pow(r(), 0.75)) : stray ? Lerp(0.75, 1, r()) : Lerp(0.5, 1, Math.Pow(r(), 0.7)); h.w = (stray ? 2.0 : 2.1) + r() * 1.1; h.id = r(); h.z = r(); double k = kind == Kind.Wisp ? 2 : stray ? 3 : closed ? 0.5 : 1;
                    h.a1 = (0.008 + r() * 0.022) * k; h.f1 = 2 + r() * 5; h.p1 = r() * 6.28; h.a2 = (0.002 + r() * 0.007) * k; h.f2 = 9 + r() * 14; h.p2 = r() * 6.28; all.Add(h);
                }
                all.Sort((a, b) => a.z.CompareTo(b.z)); // the lowest first, the others lie over them
                foreach (var h in all) for (int y = (int)(h.v0 * H); y < H && y < h.v1 * H; y++)
                    {
                        double v = (y + 0.5) / H, x = pad + At(h, v) * (w - 2 * pad), lean = (At(h, v + 0.004) - At(h, v - 0.004)) / 0.008, half = h.w * 0.5 * Lerp(0.35, 1, Js.Smooth(h.v1, h.v1 - 0.22, v)) * (closed ? 1 : Lerp(0.5, 1, Js.Smooth(h.v0, h.v0 + 0.03, v))); int a = Math.Max(0, (int)Math.Floor(x - half - 0.5)), b = Math.Min(w - 1, (int)Math.Ceiling(x + half + 0.5));
                        for (int i = a; i <= b; i++)
                        {
                            double c = Math.Min(1, Math.Min(2 * half, half + 0.5 - Math.Abs(i + 0.5 - x))); if (c <= 0) continue; int q = (y * W + j.x + i) * 4; double old = px[q + 3] * (1 - c), sum = c + old, m = c / sum; double dip = 1 - 0.35 * Math.Pow(Math.Min(1, Math.Abs(i + 0.5 - x) / (half + 0.5)), 2); // hairs are round: darker at their sides
                            px[q] = (float)Lerp(px[q], h.id, m); px[q + 1] = (float)Lerp(px[q + 1], (0.25 + 0.75 * h.z) * dip, m); px[q + 2] = (float)Lerp(px[q + 2], Math.Max(0, Math.Min(1, 0.5 + lean / 3)), m); px[q + 3] = (float)sum;
                        }
                    }
            });
            var t = new HairSheet { levels = new byte[Levels][] }; int lw = W, lh = H; for (int l = 0; ; l++)
            {
                var o = t.levels[l] = new byte[lw * lh * 4]; for (int i = 0; i < o.Length; i += 4) { bool none = px[i + 3] < 0.002f; o[i] = none ? (byte)128 : B(px[i]); o[i + 1] = none ? (byte)110 : B(px[i + 1]); o[i + 2] = none ? (byte)128 : B(px[i + 2]); o[i + 3] = B(px[i + 3]); }
                if (l == Levels - 1) return t; int nw = lw / 2, nh = lh / 2; var s = new float[nw * nh * 4]; int row = lw * 4; var from = px;
                Parallel.For(0, nh, y => { for (int x = 0; x < nw; x++) { int q = (y * nw + x) * 4, p = y * 2 * row + x * 8; float a = from[p + 3], b = from[p + 7], c = from[p + row + 3], d = from[p + row + 7], sum = a + b + c + d; if (sum > 0) for (int e = 0; e < 3; e++) s[q + e] = (from[p + e] * a + from[p + 4 + e] * b + from[p + row + e] * c + from[p + row + 4 + e] * d) / sum; s[q + 3] = sum / 4; } });
                px = s; lw = nw; lh = nh;
            }
        }
        static byte B(float v) => (byte)Math.Max(0, Math.Min(255, v * 255 + 0.5f));
    }
}
