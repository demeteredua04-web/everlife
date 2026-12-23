using System;

namespace Everlife.Nature
{
    /// <summary>
    /// The country around the lot, read from Resources/Nature/land (made by Tools/nature/Mountains.cs). Middle = middle of the lot, x to the east, z to the south, metres.
    /// Around the lot and along the street everything is exactly flat (height 0).
    /// </summary>
    public sealed class Land
    {
        public const int Side = 2048; /// <summary>The middle of the street lies this far south of the middle of the map.</summary>
        public const double Street = 15.4;
        public const double Wide = 24000, NearWide = 5120, Top = 1600; const double Cell = Wide / Side; readonly byte[] h;
        public Land(byte[] heights) { h = heights; }
        double At(int i, int j) { i = i < 0 ? 0 : i >= Side ? Side - 1 : i; j = j < 0 ? 0 : j >= Side ? Side - 1 : j; int o = (j * Side + i) * 2; return (h[o] | h[o + 1] << 8) * (Top / 65535); }
        static double Cubic(double a, double b, double c, double d, double t) => b + 0.5 * t * (c - a + t * (2 * a - 5 * b + 4 * c - d + t * (3 * (b - c) + d - a)));
        public double Height(double x, double z)
        {
            double u = (x + Wide / 2) / Cell - 0.5, v = (z + Wide / 2) / Cell - 0.5; int i = (int)Math.Floor(u), j = (int)Math.Floor(v); u -= i; v -= j; double r0 = Cubic(At(i - 1, j - 1), At(i, j - 1), At(i + 1, j - 1), At(i + 2, j - 1), u), r1 = Cubic(At(i - 1, j), At(i, j), At(i + 1, j), At(i + 2, j), u), r2 = Cubic(At(i - 1, j + 1), At(i, j + 1), At(i + 1, j + 1), At(i + 2, j + 1), u), r3 = Cubic(At(i - 1, j + 2), At(i, j + 2), At(i + 1, j + 2), At(i + 2, j + 2), u); return Math.Max(0, Cubic(r0, r1, r2, r3, v));
        }
        public void Slope(double x, double z, out double dx, out double dz) { const double e = 4; dx = (Height(x + e, z) - Height(x - e, z)) / (2 * e); dz = (Height(x, z + e) - Height(x, z - e)) / (2 * e); }
        /// <summary>The road leaves the street straight and then swings gently; how far it is off to the south at x.</summary>
        public static double Bend(double x) { double a = Math.Abs(x) - 140; return a <= 0 ? 0 : 46 * Math.Sin(a / 330.0) * Noise.Step(0, 260, a) * (x > 0 ? 1 : -1); }
        /// <summary>0 where the land must stay flat, 1 where it may rise.</summary>
        public static double Rise(double x, double z) { double far = Math.Sqrt(x * x + z * z), road = Math.Abs(z - Street - Bend(x)); return Noise.Step(62, 260, far) * Math.Max(Noise.Step(16, 120, road), Noise.Step(2300, 3800, Math.Abs(x))); }
    }
}
