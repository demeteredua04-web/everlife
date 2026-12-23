using System;
using Everlife.Core;

namespace Everlife.People
{
    /// <summary>
    /// The painted hairs that all hair shares, and the unpacking of the beard and brow pictures. Pixels only: Unity/HairLook.cs makes textures of them.
    /// Row 0 is the bottom row (v = 0, the root of the hair), as in three.js data textures and in Unity.
    /// </summary>
    public sealed class HairTexture
    {
        public const int Columns = 8, ColumnWidth = 256, Width = Columns * ColumnWidth, Height = 512;
        /// <summary>RGBA, 4 bytes per pixel. color is sRGB with the shape of the hairs in alpha; normal is linear, x across the hair, plain RGB (not DXT5nm).</summary>
        public byte[] color, normal;

        static readonly int[] Hairs = { 230, 230, 78, 78, 30, 30, 10, 420 };

        /// <summary>Paints both pictures. The order of the random numbers is that of the original, so every hair lies where it lay there. Takes about a quarter of a second on a PC; may run on any thread.</summary>
        public static HairTexture Paint()
        {
            const int CW = ColumnWidth, W = Width, H = Height; var r = Js.Rng(5); float[] L = new float[W * H], A = new float[W * H], D = new float[W * H]; for (int i = 0; i < L.Length; i++) L[i] = 0.8f; var clump = new double[7];
            for (int c = 0; c < Columns; c++)
            {
                bool cap = c == 7; int pad = cap ? 0 : 7, inset = cap ? 0 : 8, clumps = cap ? 1 : c < 2 ? 7 : c < 4 ? 6 : 5; for (int i = 0; i < clumps; i++) clump[i] = 0.12 + r() * 0.76;
                if (cap || c < 2) for (int y = 0; y < H * (cap ? 0.6 : 0.42); y++) for (int x = pad + inset; x < CW - pad - inset; x++) { int q = y * W + c * CW + x; A[q] = 1; L[q] = 0.76f; }
                for (int i = 0; i < Hairs[c]; i++)
                {
                    double x0 = r(), g = clump[0]; for (int k = 1; k < clumps; k++) if (Math.Abs(clump[k] - x0) < Math.Abs(g - x0)) g = clump[k];
                    double pull = cap ? 0 : 0.35 + r() * 0.4, end = cap ? Js.Lerp(0.62, 1, Math.Pow(r(), 1.4)) : c < 2 ? Js.Lerp(0.72, 1, Math.Pow(r(), 0.7)) : Js.Lerp(0.6, 1, Math.Pow(r(), 0.6)), start = c < 4 || cap ? 0 : r() * 0.12;
                    double w = (cap ? 1.3 : c > 3 ? 2.4 : c > 1 ? 2.6 : 1.8) + r() * 1.6, l = 0.8 + r() * 0.2, f = r() * 6.28, am = (cap ? 0.004 : 0.012) * (0.4 + r());
                    for (int y = (int)Math.Floor(start * H); y < end * H; y++)
                    {
                        double v = (double)y / H, u = Js.Lerp(x0, g, pull * Js.Smooth(0.35, 1, v)) + Math.Sin(v * 5 + f) * am, px = pad + u * (CW - 2 * pad - 1), ww = w * (0.45 + 0.55 * Js.Smooth(end, end - 0.18, v)); int n = (int)Math.Ceiling(ww), at = (int)Js.Round(px);
                        for (int x = Math.Max(pad, at - n); x <= at + n && x < CW - pad; x++) { double d = Math.Abs(x - px) / ww; if (d > 1) continue; int q = y * W + c * CW + x; A[q] = 1; L[q] = (float)(l * (1 - d * d * 0.1)); D[q] = (float)((x - px) / ww); }
                    }
                }
            }
            var t = new HairTexture { color = new byte[W * H * 4], normal = new byte[W * H * 4] };
            for (int i = 0, k = 0; i < L.Length; i++, k += 4)
            {
                t.color[k] = t.color[k + 1] = t.color[k + 2] = Byte(L[i] * 255.0); t.color[k + 3] = Byte(A[i] * 255.0);
                t.normal[k] = Byte(127.5 + D[i] * 70.0); t.normal[k + 1] = 127; t.normal[k + 2] = 235; t.normal[k + 3] = 255;
            }
            return t;
        }
        /// <summary>As a browser canvas stores a number: halves go to the even neighbour.</summary>
        static byte Byte(double v) => (byte)Math.Max(0, Math.Min(255, Math.Round(v, MidpointRounding.ToEven)));

        /// <summary>
        /// Beard and brow pictures hold the brightness in their left half and the see-through part in their right half. Gives RGBA with R = brightness and G = alpha, half as wide;
        /// alpha is strengthened a little so that hair does not thin out in the distance. rgba: the picture as stored in the file, top row first (Png.Read); the result has the bottom row first.
        /// </summary>
        public static byte[] Unpack(byte[] rgba, int width, int height)
        {
            int w = width / 2; var o = new byte[w * height * 4];
            for (int y = 0; y < height; y++) for (int x = 0; x < w; x++) { int k = ((height - 1 - y) * w + x) * 4, s = (y * width + x) * 4; o[k] = o[k + 2] = rgba[s]; o[k + 1] = (byte)Math.Min(255, rgba[s + w * 4] * 1.12); o[k + 3] = 255; }
            return o;
        }
    }
}
