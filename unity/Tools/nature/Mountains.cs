using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Everlife.Nature;

/// <summary>
/// The country around the lot: a valley from west to east with the lot in it, fields and woods on gentle hills, wooded foothills, and high mountains to the north and south, worn down by simulated rain.
/// Middle of the map = middle of the lot. x to the east, z to the south (towards the street), as in the game.
///   land.bytes    2048 x 2048 heights, 16 bit, 24 km wide, 0 to 1600 m, rows from north to south
///   land_n        surface direction x and z, how much water ran there, openness          land_c: colour of fields near by (5.12 km wide), alpha = woods
///   trees.bytes   every tree of the woods and hedges: x, z (int16, 1/6 m), size (byte, 1/12 m), kind and shade (byte)
/// </summary>
public static class Mountains
{
    const int N = Land.Side, C = 2048; const double Wide = Land.Wide, Cell = Wide / N, Near = Land.NearWide;
    static double Mix(double a, double b, double t) => a + (b - a) * t; static double S(double a, double b, double x) => Noise.Step(a, b, x);
    static readonly ParallelOptions Six = new ParallelOptions { MaxDegreeOfParallelism = 6 };

    /// <summary>The country before the rain.</summary>
    static double Raw(double x, double z)
    {
        double axis = 420 * Math.Sin(x / 2600.0) * S(500, 3000, Math.Abs(x)), d = Math.Abs(z - axis), r = Math.Sqrt(x * x + z * z), km = 1 / 1000.0, wx = (Noise.Fbm(x * km * 0.35 + 7, z * km * 0.35, 11, 4) - 0.5) * 2600, wz = (Noise.Fbm(x * km * 0.35, z * km * 0.35 + 9, 17, 4) - 0.5) * 2600;
        double hills = (Noise.Fbm(x * km * 0.9 + 3, z * km * 0.9, 23, 4) - 0.30) * 150 * S(140, 1900, d) + (Noise.Fbm(x * km * 3.1, z * km * 3.1 + 5, 29, 3) - 0.35) * 26 * S(90, 700, d) + 34 * S(250, 1700, d);
        double ends = S(5200, 10500, Math.Abs(x)) * 0.42, side = Math.Max(S(1700, 7000, d) * (z < axis ? 1 : 0.8), ends), ridge = Noise.Ridge((x + wx) * km * 0.26 + 40, (z + wz) * km * 0.26 + 40, 37, 6, 0, 0.52), mass = Noise.Fbm(x * km * 0.16 + 2, z * km * 0.16 + 8, 41, 3);
        double foot = side * (120 + 330 * Noise.Fbm((x + wx * 0.4) * km * 0.5, (z + wz * 0.4) * km * 0.5, 43, 5)), spur = Noise.Ridge((x + wz * 0.35) * km * 0.85 + 20, (z - wx * 0.35) * km * 0.85 + 20, 47, 5, 0, 0.55), knob = Noise.Ridge((x + wx * 0.2) * km * 2.6 + 30, (z + wz * 0.2) * km * 2.6 + 30, 53, 4, 0, 0.55), high = Math.Pow(side, 1.35) * (90 + 840 * ridge * (0.40 + 1.05 * mass) + 430 * spur * (0.45 + 0.8 * ridge) + 120 * knob); return Math.Max(0, hills) + foot * 0.75 + high * 0.92;
    }
    public static void Make(string to)
    {
        var h = new float[N * N]; Parallel.For(0, N, Six, j => { for (int i = 0; i < N; i++) h[j * N + i] = (float)Raw((i + 0.5) * Cell - Wide / 2, (j + 0.5) * Cell - Wide / 2); }); var wet = Rain(h);
        // the lot, the street and the valley floor stay flat
        Parallel.For(0, N, Six, j => { for (int i = 0; i < N; i++) { double x = (i + 0.5) * Cell - Wide / 2, z = (j + 0.5) * Cell - Wide / 2; h[j * N + i] *= (float)Land.Rise(x, z); } });
        var o = new byte[N * N * 2]; for (int k = 0; k < h.Length; k++) { int v = (int)Math.Max(0, Math.Min(65535, h[k] / Land.Top * 65535 + 0.5)); o[k * 2] = (byte)v; o[k * 2 + 1] = (byte)(v >> 8); } File.WriteAllBytes(Path.Combine(to, "land.bytes"), o);
        var n = new byte[N * N * 4]; float Low(int i, int j) => h[Math.Max(0, Math.Min(N - 1, j)) * N + Math.Max(0, Math.Min(N - 1, i))]; double most = 0; foreach (float w in wet) most = Math.Max(most, w);
        Parallel.For(0, N, Six, j =>
        {
            for (int i = 0; i < N; i++)
            {
                double dx = (Low(i + 1, j) - Low(i - 1, j)) / (2 * Cell), dz = (Low(i, j + 1) - Low(i, j - 1)) / (2 * Cell), l = 1 / Math.Sqrt(1 + dx * dx + dz * dz), sum = 0; for (int a = 0; a < 12; a++) { double A = a * 0.5236, best = 0; for (int s = 1; s <= 12; s++) { double e = s * s * 0.55 + s; best = Math.Max(best, (Low(i + (int)(Math.Cos(A) * e), j + (int)(Math.Sin(A) * e)) - h[j * N + i]) / (e * Cell)); } sum += best / Math.Sqrt(1 + best * best); }
                int q = (j * N + i) * 4; n[q] = Out.B(-dx * l * 0.5 + 0.5); n[q + 1] = Out.B(-dz * l * 0.5 + 0.5); n[q + 2] = Out.B(Math.Log(1 + wet[j * N + i]) / Math.Log(1 + most)); n[q + 3] = Out.B(1 - sum / 12);
            }
        });
        Out.Png(Path.Combine(to, "land_n.png"), N, N, 4, n); var land = new Land(o); Fields(to, land); Panorama(to, land);
    }
    /// <summary>What one would see from the lot, in rough colours, for judging the skyline without the game: rows look north, east, south, west, 90 degrees each. Goes to the temporary folder.</summary>
    static void Panorama(string to, Land land)
    {
        const int W = 1400, H = 220; var o = new byte[W * H * 4 * 3]; const double per = 90.0 / W; Parallel.For(0, W * 4, Six, c =>
        {
            int row = c / W, x = c % W; double az = (row * 90 - 45 + (x + 0.5) * per) * Math.PI / 180, dx = Math.Sin(az), dz = -Math.Cos(az), top = -4; void Put(int y, double r, double g, double b) { int q = ((3 - row) * H + y) * W * 3 + x * 3; o[q] = Out.Srgb(r); o[q + 1] = Out.Srgb(g); o[q + 2] = Out.Srgb(b); } for (int y = 0; y < H; y++) { double e = Math.Max(0, y * per - 3) / 11; Put(y, Mix(0.62, 0.22, e), Mix(0.72, 0.40, e), Mix(0.82, 0.80, e)); }
            for (double d = 60; d < 11900; d *= 1.0015) { double X = dx * d, Z = dz * d; if (Math.Abs(X) > 11900 || Math.Abs(Z) > 11900) break; double h = land.Height(X, Z), r, g, b, w = 0; land.Slope(X, Z, out double sx, out double sz); if (Math.Max(Math.Abs(X), Math.Abs(Z)) < 2540) { Cover(X, Z, land, out r, out g, out b, out w, out _); if (w > 0.5) { h += 8 + 4 * Noise.At(X / 7, Z / 7, 3); r = 0.03; g = 0.05; b = 0.016; } } else { double st = Math.Sqrt(sx * sx + sz * sz), n = Noise.Fbm(X / 300, Z / 300, 5, 5), rock = S(0.80, 1.05, st + (n - 0.5) * 0.5 + S(700, 1200, h) * 0.2), alp = S(820, 960, h + (n - 0.5) * 500); r = Mix(0.028, 0.10, alp); g = Mix(0.045, 0.12, alp); b = Mix(0.018, 0.05, alp); r = Mix(r, 0.24, rock); g = Mix(g, 0.23, rock); b = Mix(b, 0.21, rock); }
                double an = Math.Atan2(h - 1.9 - d * d / 12.7e6, d) * 180 / Math.PI; if (an <= top) continue; double l = 1 / Math.Sqrt(1 + sx * sx + sz * sz), sun = Math.Max(0, (-sx * 0.55 + 0.6 - sz * 0.55) * l) * 2.6 + 0.55, f = d / 1000, fr = Math.Exp(-f * 0.10), fg = Math.Exp(-f * 0.135), fb = Math.Exp(-f * 0.20); for (int y = Math.Max(0, (int)((top + 3) / per)); y < Math.Min(H, (int)((an + 3) / per)); y++) Put(y, r * sun * fr + 0.50 * (1 - fr), g * sun * fg + 0.62 * (1 - fg), b * sun * fb + 0.78 * (1 - fb)); top = an; }
        });
        Out.Png(Path.Combine(Path.GetTempPath(), "ev", "nature", "panorama.png"), W, H * 4, 3, o);
    }

    // ---- rain: drops run down, take earth along and leave it where the water slows down ----
    static float[] Rain(float[] h)
    {
        var wet = new float[N * N]; int bands = 8; for (int round = 0; round < 6; round++) for (int odd = 0; odd < 2; odd++) Parallel.For(0, bands, Six, b => { if ((b & 1) != odd) return; var d = new Dice((uint)(round * 100 + b + 1)); int y0 = N / bands * b, y1 = N / bands * (b + 1); for (int k = 0; k < 46000; k++) Drop(h, wet, d.In(4, N - 5), d.In(Math.Max(4, y0), Math.Min(N - 5, y1)), ref d); });
        for (int k = 0; k < 6; k++) Slide(h); return wet;
    }
    static void Drop(float[] h, float[] wet, double x, double y, ref Dice d)
    {
        double vx = 0, vy = 0, speed = 1, water = 1, load = 0; const double hold = 0.10, inertia = 0.06; for (int s = 0; s < 110; s++)
        {
            int i = (int)x, j = (int)y; if (i < 2 || j < 2 || i > N - 4 || j > N - 4) return; double u = x - i, v = y - j; int o = j * N + i; double a = h[o], b = h[o + 1], c = h[o + N], e = h[o + N + 1], gx = (b - a) * (1 - v) + (e - c) * v, gy = (c - a) * (1 - u) + (e - b) * u, z = a * (1 - u) * (1 - v) + b * u * (1 - v) + c * (1 - u) * v + e * u * v; if (z < 1) return;
            vx = vx * inertia - gx * (1 - inertia); vy = vy * inertia - gy * (1 - inertia); double l = Math.Sqrt(vx * vx + vy * vy); if (l < 1e-6) return; vx /= l; vy /= l; double nx = x + vx, ny = y + vy; int i2 = (int)nx, j2 = (int)ny; double u2 = nx - i2, v2 = ny - j2; int o2 = j2 * N + i2; double z2 = h[o2] * (1 - u2) * (1 - v2) + h[o2 + 1] * u2 * (1 - v2) + h[o2 + N] * (1 - u2) * v2 + h[o2 + N + 1] * u2 * v2, dh = z2 - z;
            wet[o] += (float)water; double can = Math.Max(0.02, -dh) * speed * water * 1.6; if (load > can || dh > 0) { double drop = dh > 0 ? Math.Min(dh, load) : (load - can) * 0.12; load -= drop; h[o] += (float)(drop * (1 - u) * (1 - v)); h[o + 1] += (float)(drop * u * (1 - v)); h[o + N] += (float)(drop * (1 - u) * v); h[o + N + 1] += (float)(drop * u * v); }
            else { double take = Math.Min((can - load) * hold, -dh); load += take; for (int q = -1; q <= 2; q++) for (int p = -1; p <= 2; p++) { double w = Math.Max(0, 1.9 - Math.Sqrt((p - u) * (p - u) + (q - v) * (q - v))); h[o + q * N + p] -= (float)(take * w * 0.115); } }
            speed = Math.Sqrt(Math.Max(0, speed * speed - dh * 0.35)) * 0.98 + 0.01; if (speed > 8) speed = 8; water *= 0.985; x = nx; y = ny;
        }
    }
    /// <summary>Slopes steeper than loose rock can hold slide a little.</summary>
    static void Slide(float[] h) { var c = (float[])h.Clone(); double most = Cell * 1.15; Parallel.For(1, N - 1, Six, j => { for (int i = 1; i < N - 1; i++) { int o = j * N + i; double z = c[o], sum = 0; foreach (int k in new[] { 1, -1, N, -N }) { double e = c[o + k] - z; if (e > most) sum += (e - most) * 0.2; else if (e < -most) sum += (e + most) * 0.2; } h[o] = (float)(z + sum); } }); }

    // ---- fields, woods, hedges ----
    static readonly double[][] Crops = { new[] { 0.075, 0.118, 0.028 }, new[] { 0.095, 0.135, 0.034 }, new[] { 0.27, 0.215, 0.095 }, new[] { 0.23, 0.195, 0.090 }, new[] { 0.085, 0.120, 0.036 }, new[] { 0.115, 0.086, 0.056 }, new[] { 0.060, 0.105, 0.028 }, new[] { 0.115, 0.138, 0.042 }, new[] { 0.145, 0.150, 0.060 }, new[] { 0.105, 0.140, 0.040 }, new[] { 0.082, 0.112, 0.030 }, new[] { 0.31, 0.27, 0.045 } };
    /// <summary>What grows at a place: the colour, how much wood, and how near the edge of a field is.</summary>
    static void Cover(double x, double z, Land land, out double r, out double g, out double b, out double wood, out double edge)
    {
        double w1 = (Noise.Fbm(x / 260, z / 260, 61, 3) - 0.5) * 90, w2 = (Noise.Fbm(x / 260 + 9, z / 260, 67, 3) - 0.5) * 90; Noise.Cells((x + w1 + 170) / 340, (z + w2 + 60) / 340, 71, 0, out double d1, out double d2, out double id); double a = Math.Floor(id * 6) * 0.52 + 0.2, u = (x * Math.Cos(a) + z * Math.Sin(a)) / Mix(60, 260, Frac(id * 13.7)), strip = Math.Floor(u), rnd = Noise.Hash((int)strip, (int)(id * 9999), 73); var c = Crops[(int)(Math.Pow(rnd, 1.15) * (Crops.Length - (Frac(id * 31.3) < 0.75 ? 1 : 0)))]; double across = Math.Abs(Frac(u) - 0.5) * 2, tone = 0.88 + 0.24 * Noise.Hash((int)strip, (int)(id * 9999), 79);
        double way = Math.Abs(z - Land.Street - Land.Bend(x)), row = way < 15 ? 1 : 0, far = Math.Sqrt(x * x + z * z), rough = Noise.Fbm(x / 34, z / 34, 83, 4); r = c[0] * tone; g = c[1] * tone; b = c[2] * tone; double m = Math.Max(1 - S(150, 210, far + 60 * (rough - 0.5)), S(0.93, 0.985, across) * 0.8); m = Math.Max(m, 1 - S(0.02, 0.05, d2 - d1)); m = Math.Max(m, row); double t = 0.8 + 0.4 * rough; r = Mix(r, 0.088 * t, m); g = Mix(g, 0.122 * t, m); b = Mix(b, 0.034 * t, m); // grass near the lot and along the edges of fields
        double sx = (land.Height(x + 45, z) - land.Height(x - 45, z)) / 90, sz = (land.Height(x, z + 45) - land.Height(x, z - 45)) / 90; double steep = Math.Sqrt(sx * sx + sz * sz), height = land.Height(x, z), big = Noise.Fbm(x / 620 + 2.7, z / 620 + 1.3, 89, 4), need = 0.60 - 0.10 * S(40, 160, height) - 0.9 * S(0.12, 0.35, steep) - 0.045 * S(150, -150, z); double back = S(95, 120, far + (rough - 0.5) * 40) * (1 - S(230, 330, far + (rough - 0.5) * 60)) * (z < -40 ? S(0.49, 0.53, Noise.Fbm(x / 120 + 5.1, z / 120, 97, 2)) : 0);
        wood = Math.Max(S(need - 0.004, need + 0.004, big + (rough - 0.5) * 0.05), back) * S(75, 90, far + (rough - 0.5) * 30) * S(16, 24, way); edge = Math.Min((d2 - d1) * 170, 99);
    }
    static double Frac(double x) => x - Math.Floor(x);
    static void Fields(string to, Land land)
    {
        var o = new byte[C * C * 4]; Parallel.For(0, C, Six, j => { for (int i = 0; i < C; i++) { double x = (i + 0.5) * Near / C - Near / 2, z = (j + 0.5) * Near / C - Near / 2; Cover(x, z, land, out double r, out double g, out double b, out double w, out _); int q = (j * C + i) * 4; double k = 0.92 + 0.16 * Noise.At(x / 4.3, z / 4.3, 101); o[q] = Out.Srgb(Mix(r, 0.030, w) * k); o[q + 1] = Out.Srgb(Mix(g, 0.045, w) * k); o[q + 2] = Out.Srgb(Mix(b, 0.016, w) * k); o[q + 3] = Out.B(w); } }); Out.Png(Path.Combine(to, "land_c.png"), C, C, 4, o);
        var l = new List<byte>(); var d = new Dice(3); int woods = 0, hedges = 0; void Tree(double x, double z, double size, int kind) { if (Math.Abs(x) > 5400 || Math.Abs(z) > 5400) return; short a = (short)(x * 6), b = (short)(z * 6); l.Add((byte)a); l.Add((byte)(a >> 8)); l.Add((byte)b); l.Add((byte)(b >> 8)); l.Add(Out.B(size * 12 / 255)); l.Add((byte)(kind | d.To(32) << 3)); }
        // woods: dense near by, wider (and with larger trees) far away, where nobody can count them
        for (int ring = 0; ring < 3; ring++)
        {
            double step = ring == 0 ? 5.6 : ring == 1 ? 8.5 : 13, from = ring == 0 ? 0 : ring == 1 ? 620 : 1350, till = ring == 0 ? 620 : ring == 1 ? 1350 : 2540; int m = (int)(till / step) + 1; for (int j = -m; j <= m; j++) for (int i = -m; i <= m; i++) { double x = (i + d.In(-0.42, 0.42)) * step, z = (j + d.In(-0.42, 0.42)) * step, far = Math.Sqrt(x * x + z * z); if (far < from || far >= till) continue; Cover(x, z, land, out _, out _, out _, out double w, out double e); if (d.D > w) continue; double pine = Noise.Fbm(x / 210 + 3, z / 210, 103, 3) + S(60, 240, land.Height(x, z)) * 0.25; int kind = pine > 0.60 || (pine > 0.52 && d.D < 0.3) ? 4 + d.To(2) : d.To(4); Tree(x, z, (kind >= 4 ? d.In(9, 15) : d.In(7.5, 12.5)) * (ring == 0 ? 1 : ring == 1 ? 1.15 : 1.35), kind); woods++; }
        }
        // hedges and single trees along the edges of fields, and rows along the road
        for (double z = -1900; z < 1900; z += 5) for (double x = -1900; x < 1900; x += 5) { double px = x + d.In(-2, 2), pz = z + d.In(-2, 2), far = Math.Sqrt(px * px + pz * pz); if (far < 95 || far > 1900 || Math.Abs(pz - Land.Street - Land.Bend(px)) < 11) continue; Cover(px, pz, land, out _, out _, out _, out double w, out double e); if (w > 0.1 || e > 3.2) continue; double thick = Noise.Fbm(px / 120, pz / 120, 107, 2); if (d.D < (thick > 0.52 ? 0.62 : 0.05)) { Tree(px, pz, d.D < 0.55 ? d.In(2.6, 5) : d.In(5.5, 10), d.To(4)); hedges++; } }
        for (int s = -1; s <= 1; s += 2) for (double x = 135; x < 1500; x += 13) for (int q = -1; q <= 1; q += 2) if (d.D < 0.8) { double px = s * x + d.In(-1.5, 1.5); Tree(px, Land.Street + Land.Bend(px) + q * 7.5, d.In(7, 10), 0); }
        File.WriteAllBytes(Path.Combine(to, "trees.bytes"), l.ToArray()); Console.WriteLine($"trees: {woods} in woods, {hedges} in hedges");
    }
}
