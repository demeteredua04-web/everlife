using System;
using Everlife.Geometry;

namespace Everlife.Nature
{
    /// <summary>Repeatable random numbers without allocations.</summary>
    public struct Dice
    {
        uint s; public Dice(uint seed) { s = seed * 2654435761u ^ 0x9E3779B9u; if (s == 0) s = 1; Next(); Next(); Next(); }
        public uint Next() { unchecked { s ^= s << 13; s ^= s >> 17; s ^= s << 5; return s; } }
        public double D => Next() / 4294967296.0;
        public double In(double a, double b) => a + (b - a) * D;
        /// <summary>-1 to 1, mostly near 0.</summary>
        public double Bell => (D + D + D) / 1.5 - 1;
        public int To(int n) => (int)(D * n);
        public V3 Ball { get { for (int i = 0; i < 16; i++) { var v = new V3(D * 2 - 1, D * 2 - 1, D * 2 - 1); if (v.LengthSq <= 1) return v; } return V3.Zero; } }
        public V3 Dir { get { double z = D * 2 - 1, a = D * Math.PI * 2, r = Math.Sqrt(1 - z * z); return new V3(r * Math.Cos(a), z, r * Math.Sin(a)); } }
    }

    /// <summary>Smooth noise. "period" (0 = none) makes it repeat after so many cells, for textures that must join at their edges.</summary>
    public static class Noise
    {
        public static double Hash(int x, int y, int seed) { unchecked { uint h = (uint)(x * 374761393 + y * 668265263 + seed * 1274126177); h = (h ^ (h >> 13)) * 1274126177u; h ^= h >> 16; h *= 2246822519u; h ^= h >> 13; return h / 4294967296.0; } }
        static int Wrap(int a, int p) { if (p <= 0) return a; a %= p; return a < 0 ? a + p : a; }
        /// <summary>0 to 1.</summary>
        public static double At(double x, double y, int seed, int period = 0)
        {
            int i = (int)Math.Floor(x), j = (int)Math.Floor(y); double u = x - i, v = y - j; u = u * u * u * (u * (u * 6 - 15) + 10); v = v * v * v * (v * (v * 6 - 15) + 10); int i1 = Wrap(i + 1, period), j1 = Wrap(j + 1, period); i = Wrap(i, period); j = Wrap(j, period);
            double a = Hash(i, j, seed), b = Hash(i1, j, seed), c = Hash(i, j1, seed), d = Hash(i1, j1, seed); return a + (b - a) * u + (c - a) * v + (a - b - c + d) * u * v;
        }
        /// <summary>Several sizes on top of each other, 0 to 1 with 0.5 in the middle.</summary>
        public static double Fbm(double x, double y, int seed, int n, int period = 0, double gain = 0.5) { double s = 0, w = 1, t = 0; for (int k = 0; k < n; k++) { s += w * At(x, y, seed + k * 17, period); t += w; w *= gain; x *= 2; y *= 2; period *= 2; } return s / t; }
        /// <summary>Sharp crests, 0 to 1.</summary>
        public static double Ridge(double x, double y, int seed, int n, int period = 0, double gain = 0.5) { double s = 0, w = 1, t = 0, prev = 1; for (int k = 0; k < n; k++) { double r = 1 - Math.Abs(At(x, y, seed + k * 31, period) * 2 - 1); r *= r; s += w * r * prev; prev = Math.Min(1, r * 1.6); t += w; w *= gain; x *= 2; y *= 2; period *= 2; } return s / t; }
        /// <summary>Distance to the nearest and the second nearest of scattered points, and a number for the nearest cell.</summary>
        public static void Cells(double x, double y, int seed, int period, out double d1, out double d2, out double id) => Cells(x, y, seed, period, period, out d1, out d2, out id);
        public static void Cells(double x, double y, int seed, int px, int py, out double d1, out double d2, out double id)
        {
            int i = (int)Math.Floor(x), j = (int)Math.Floor(y); d1 = d2 = 9; id = 0;
            for (int b = -1; b <= 1; b++) for (int a = -1; a <= 1; a++) { int p = Wrap(i + a, px), q = Wrap(j + b, py); double dx = i + a + Hash(p, q, seed) - x, dy = j + b + Hash(p, q, seed + 7) - y, d = dx * dx + dy * dy; if (d < d1) { d2 = d1; d1 = d; id = Hash(p, q, seed + 13); } else if (d < d2) d2 = d; }
            d1 = Math.Sqrt(d1); d2 = Math.Sqrt(d2);
        }
        public static double Step(double a, double b, double x) { x = (x - a) / (b - a); x = x < 0 ? 0 : x > 1 ? 1 : x; return x * x * (3 - 2 * x); }
    }
}
