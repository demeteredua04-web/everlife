using System;
using System.IO;
using System.Threading.Tasks;
using Everlife.Geometry;
using Everlife.Nature;

/// <summary>Bark, turf seen from above, soil, and the grain that varies all of them. Every picture joins at its edges.</summary>
public static class Ground
{
    /// <summary>height in metres over a square of "metres"; colour gets x, y (0..1), the height 0..1 and the openness.</summary>
    static void Relief(string to, string name, int side, double metres, float[] h, Func<double, double, double, double, (double, double, double)> colour, Func<double, double, double> rough, double aoSize)
    {
        var c = new byte[side * side * 4]; var n = new byte[side * side * 4]; double cell = metres / side; float lo = 1e9f, hi = -1e9f; foreach (float v in h) { lo = Math.Min(lo, v); hi = Math.Max(hi, v); } int R = Math.Max(1, (int)(aoSize / cell));
        Parallel.For(0, side, new ParallelOptions { MaxDegreeOfParallelism = 6 }, y =>
        {
            for (int x = 0; x < side; x++)
            {
                float At(int a, int b) => h[((b % side + side) % side) * side + (a % side + side) % side]; double z = At(x, y), dx = (At(x + 1, y) - At(x - 1, y)) / (2 * cell), dy = (At(x, y + 1) - At(x, y - 1)) / (2 * cell), l = 1 / Math.Sqrt(1 + dx * dx + dy * dy), sum = 0; const int rays = 10;
                for (int a = 0; a < rays; a++) { double A = (a + Noise.Hash(x, y, 5)) * 6.28318 / rays, best = 0; for (int s = 1; s <= 5; s++) { double d = R * s / 5.0; double up = (At(x + (int)(Math.Cos(A) * d), y + (int)(Math.Sin(A) * d)) - z) / (d * cell); best = Math.Max(best, up); } sum += best / Math.Sqrt(1 + best * best); }
                double open = Math.Max(0.1, 1 - sum / rays), k = (z - lo) / (hi - lo), u = (x + 0.5) / side, v = (y + 0.5) / side; var q = colour(u, v, k, open); int o = (y * side + x) * 4; c[o] = Out.Srgb(q.Item1); c[o + 1] = Out.Srgb(q.Item2); c[o + 2] = Out.Srgb(q.Item3); c[o + 3] = Out.B(k); n[o] = Out.B(-dx * l * 0.5 + 0.5); n[o + 1] = Out.B(-dy * l * 0.5 + 0.5); n[o + 2] = Out.B(rough(k, open)); n[o + 3] = Out.B(open);
            }
        });
        Out.Png(Path.Combine(to, name + "_c.png"), side, side, 4, c); Out.Png(Path.Combine(to, name + "_n.png"), side, side, 4, n);
    }

    public static void Bark(string to)
    {
        const int N = 1024; var h = new float[N * N]; const double G = 0.25;
        // broad-leaved trees: long ribs that part and meet again, deep furrows between them, fibres on top. One picture is 0.5 m around and 0.5 m high
        Parallel.For(0, N, new ParallelOptions { MaxDegreeOfParallelism = 6 }, y => { for (int x = 0; x < N; x++) { double u = (double)x / N, v = (double)y / N, wx = Noise.Fbm(u * 6, v * 6, 3, 4, 6) - 0.5, jag = Noise.Fbm(u * 24, v * 24, 13, 4, 24) - 0.5; double f1 = Math.Abs(Noise.At(u * 16 + wx * 1.1 + jag * 0.5, v * 4 + wx, 21, 4) * 2 - 1), f2 = Math.Abs(Noise.At(u * 16 + 5.3 - wx * 1.3 + jag * 0.5, v * 4 + 2.7, 23, 4) * 2 - 1), f3 = Math.Abs(Noise.At(u * 32 + jag, v * 12 + jag * 1.4, 27, 4) * 2 - 1), cross = Math.Abs(Noise.At(u * 16 + jag, v * 24 + jag * 2, 29, 8) * 2 - 1); double r = Math.Min(f1, f2 * 1.25), rib = Noise.Step(0.02, 0.30, r) * 0.65 + 0.35 * Noise.Step(0.1, 0.75, r), fibre = Noise.Fbm(u * 160, v * 20, 5, 3, 20), crumb = Noise.Fbm(u * 96, v * 64, 6, 3, 32); h[y * N + x] = (float)(0.0115 * rib + 0.0022 * Noise.Step(0, 0.22, f3) * rib + 0.0011 * Noise.Step(0, 0.16, cross) * rib + 0.0021 * fibre + 0.0021 * crumb); } });
        Relief(to, "bark1", N, 0.5, h, (u, v, k, open) => { double t = (0.38 + 0.85 * k) * (0.35 + 0.65 * open) * (0.72 + 0.56 * Noise.Fbm(u * 120, v * 24, 12, 4, 24)), moss = Noise.Step(0.56, 0.72, Noise.Fbm(u * 5, v * 5, 44, 5, 5)) * k * 0.55; return (G * t * (1 - moss) + 0.12 * moss * t, G * t * (1 - moss) + 0.15 * moss * t, G * t * (1 - moss) + 0.06 * moss * t); }, (k, o) => 0.92, 0.02);
        // conifers: thin loose flakes at different heights, small ones on large ones
        Parallel.For(0, N, new ParallelOptions { MaxDegreeOfParallelism = 6 }, y => { for (int x = 0; x < N; x++) { double u = (double)x / N, v = (double)y / N, wx = Noise.Fbm(u * 8, v * 8, 53, 5, 8) - 0.5, wy = Noise.Fbm(u * 8, v * 8, 59, 5, 8) - 0.5; Noise.Cells(u * 13 + wx * 2.2, v * 9 + wy * 2.2, 61, 13, 9, out double a, out double b, out double id); Noise.Cells(u * 30 + wx * 5 + 7, v * 22 + wy * 5, 67, 30, 22, out double a2, out double b2, out double id2); double big = Noise.Step(0, 0.13, b - a) * (0.35 + 0.65 * id), small = Noise.Step(0, 0.16, b2 - a2) * id2; h[y * N + x] = (float)(0.0046 * big + 0.0026 * small * (0.4 + 0.6 * big) + 0.0016 * Noise.Fbm(u * 64, v * 32, 5, 5, 32) + 0.0009 * Noise.Fbm(u * 200, v * 100, 6, 2, 100)); } });
        Relief(to, "bark2", N, 0.5, h, (u, v, k, open) => { double t = (0.45 + 0.8 * k) * (0.35 + 0.65 * open) * (0.7 + 0.6 * Noise.Fbm(u * 60, v * 40, 72, 4, 20)), red = 0.30 * (1 - k) * Noise.Step(0.3, 0.7, Noise.Fbm(u * 8, v * 8, 74, 3, 8)); return (G * t * (1 + red), G * t, G * t * (1 - red)); }, (k, o) => 0.9, 0.012);
    }

    // ---- turf and soil ----
    /// <summary>Tens of thousands of blades laid down and seen from above, 1.6 m wide.</summary>
    public static void Turf(string to)
    {
        const int N = 2048, F = 2, M = N * F; const double metres = 1.6, px = M / metres; var z = new float[M * M]; var col = new uint[M * M]; var nor = new uint[M * M]; var d = new Dice(5);
        for (int y = 0; y < M; y++) for (int x = 0; x < M; x++) { double k = Noise.Fbm(x * 24.0 / M, y * 24.0 / M, 3, 5, 24); z[y * M + x] = (float)(0.012 * k); double t = 0.4 + 0.9 * k; col[y * M + x] = Pack(0.075 * t, 0.055 * t, 0.032 * t); nor[y * M + x] = Pack(0.5, 0.5, 1); }
        int blades = 105000; for (int i = 0; i < blades; i++)
        {
            double x = d.D * metres, y = d.D * metres, tuft = Noise.Fbm(x * 10 / metres, y * 10 / metres, 8, 3, 10), len = d.In(0.018, 0.055) * (0.6 + 0.9 * tuft), a = d.D * 6.283 + (tuft - 0.5) * 3, turn = d.Bell * 1.2, w = d.In(0.0011, 0.0021), rise = d.In(0.35, 0.95), kind = d.D, age = d.D, z0 = d.In(0, 0.012);
            double r, g, b; if (kind < 0.09) { r = 0.30; g = 0.24; b = 0.115; } else if (kind < 0.2) { r = 0.17; g = 0.19; b = 0.05; } else { double q = d.D; r = 0.055 + 0.05 * q; g = 0.125 + 0.05 * q; b = 0.022 + 0.014 * q; } if (kind < 0.09) { rise *= 0.35; z0 *= 0.5; } double tone = 0.75 + 0.5 * age; int steps = (int)(len * px / 1.5) + 2; double cx = x * px, cy = y * px;
            for (int s = 0; s <= steps; s++)
            {
                double f = (double)s / steps, an = a + turn * f, hw = w * px * (1 - f * f) + 0.45, up = z0 + len * rise * Math.Sin(f * 1.45); cx += Math.Cos(an) * 1.5 * Math.Sqrt(1 - rise * rise * 0.5); cy += Math.Sin(an) * 1.5 * Math.Sqrt(1 - rise * rise * 0.5); int R = (int)Math.Ceiling(hw);
                for (int q = -R; q <= R; q++) { if (Math.Abs(q) > hw) continue; double ox = cx - Math.Sin(an) * q, oy = cy + Math.Cos(an) * q, side = q / hw; int ix = ((int)Math.Floor(ox) % M + M) % M, iy = ((int)Math.Floor(oy) % M + M) % M, o = iy * M + ix; double h = up + 0.0008 * (1 - side * side); if (h <= z[o]) continue; z[o] = (float)h; double t = tone * (0.6 + 0.55 * f) * (Math.Abs(side) < 0.2 ? 1.12 : 1); col[o] = Pack(r * t, g * t, b * t); double nx = -Math.Sin(an) * side * 0.55 - Math.Cos(an) * rise * 0.45, ny = Math.Cos(an) * side * 0.55 - Math.Sin(an) * rise * 0.45; nor[o] = Pack(nx * 0.5 + 0.5, ny * 0.5 + 0.5, 1); }
            }
        }
        var c = new byte[N * N * 4]; var n = new byte[N * N * 4]; var low = new float[N * N]; for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) { double zz = 0; for (int j = 0; j < F; j++) for (int i = 0; i < F; i++) zz += z[(y * F + j) * M + x * F + i]; low[y * N + x] = (float)(zz / (F * F)); }
        Parallel.For(0, N, new ParallelOptions { MaxDegreeOfParallelism = 6 }, y =>
        {
            for (int x = 0; x < N; x++)
            {
                double r = 0, g = 0, b = 0, nx = 0, ny = 0; for (int j = 0; j < F; j++) for (int i = 0; i < F; i++) { int q = (y * F + j) * M + x * F + i; uint v = col[q], m = nor[q]; r += (v & 1023) / 1023.0; g += (v >> 10 & 1023) / 1023.0; b += (v >> 20 & 1023) / 1023.0; nx += (m & 1023) / 1023.0; ny += (m >> 10 & 1023) / 1023.0; } double k = 1.0 / (F * F), z0 = low[y * N + x], sum = 0; const int rays = 10;
                for (int a = 0; a < rays; a++) { double A = (a + Noise.Hash(x, y, 5)) * 6.28318 / rays, best = 0; for (int s = 1; s <= 4; s++) { double e = 14.0 * s / 4; int xx = (x + (int)(Math.Cos(A) * e) + N) % N, yy = (y + (int)(Math.Sin(A) * e) + N) % N; best = Math.Max(best, (low[yy * N + xx] - z0) / (e * metres / N)); } sum += best / Math.Sqrt(1 + best * best); }
                double open = Math.Max(0.12, 1 - sum / rays); int o = (y * N + x) * 4; c[o] = Out.Srgb(r * k); c[o + 1] = Out.Srgb(g * k); c[o + 2] = Out.Srgb(b * k); c[o + 3] = Out.B(z0 / 0.05); n[o] = Out.B(nx * k); n[o + 1] = Out.B(ny * k); n[o + 2] = 220; n[o + 3] = Out.B(open);
            }
        });
        Out.Png(Path.Combine(to, "turf_c.png"), N, N, 4, c); Out.Png(Path.Combine(to, "turf_n.png"), N, N, 4, n); Soil(to);
    }
    static uint Pack(double a, double b, double c) { uint Q(double v) => (uint)Math.Max(0, Math.Min(1023, v * 1023 + 0.5)); return Q(a) | Q(b) << 10 | Q(c) << 20; }
    static void Soil(string to)
    {
        const int N = 1024; var h = new float[N * N]; var stone = new float[N * N];
        Parallel.For(0, N, new ParallelOptions { MaxDegreeOfParallelism = 6 }, y => { for (int x = 0; x < N; x++) { double u = (double)x / N, v = (double)y / N; Noise.Cells(u * 26 + Noise.Fbm(u * 16, v * 16, 2, 3, 16), v * 26 + Noise.Fbm(u * 16, v * 16, 4, 3, 16), 11, 26, out double a, out double b, out double id); Noise.Cells(u * 60, v * 60, 15, 60, out double a2, out _, out double id2); double lump = Math.Max(0, 1 - a * a * 1.7) * id, crumb = Math.Max(0, 1 - a2 * a2 * 2.4) * id2; h[y * N + x] = (float)(0.018 * Noise.Fbm(u * 5, v * 5, 7, 5, 5) + 0.012 * lump + 0.004 * crumb + 0.002 * Noise.Fbm(u * 128, v * 128, 9, 2, 128)); stone[y * N + x] = id2 > 0.975 && a2 < 0.42 ? 1 : 0; } });
        Relief(to, "soil", N, 0.6, h, (u, v, k, open) => { double t = (0.55 + 0.6 * k) * (0.35 + 0.65 * open) * (0.8 + 0.4 * Noise.Fbm(u * 50, v * 50, 21, 3, 50)); double s = stone[Math.Min(N - 1, (int)(v * N)) * N + Math.Min(N - 1, (int)(u * N))]; return (Lerp(0.085, 0.26, s) * t, Lerp(0.056, 0.235, s) * t, Lerp(0.034, 0.20, s) * t); }, (k, o) => 0.95, 0.02);
    }
    static double Lerp(double a, double b, double t) => a + (b - a) * t;

    /// <summary>Four independent kinds of patchiness: large clouds, smaller clouds, clumps with an edge, fine grain.</summary>
    public static void Grain(string to)
    {
        const int N = 512; var o = new byte[N * N * 4]; Parallel.For(0, N, y => { for (int x = 0; x < N; x++) { double u = (double)x / N, v = (double)y / N; Noise.Cells(u * 12 + 1.3 * Noise.Fbm(u * 8, v * 8, 91, 3, 8), v * 12 + 1.3 * Noise.Fbm(u * 8, v * 8, 95, 3, 8), 97, 12, out double a, out double b, out double id); int q = (y * N + x) * 4; double S(double k) => (k - 0.5) * 1.9 + 0.5; o[q] = Out.B(S(Noise.Fbm(u * 4, v * 4, 81, 6, 4))); o[q + 1] = Out.B(S(Noise.Fbm(u * 6, v * 6, 85, 6, 6, 0.6))); o[q + 2] = Out.B(id * Noise.Step(0, 0.25, b - a)); o[q + 3] = Out.B(S(Noise.Fbm(u * 32, v * 32, 89, 4, 32, 0.7))); } });
        Out.Png(Path.Combine(to, "grain.png"), N, N, 4, o);
    }
}
