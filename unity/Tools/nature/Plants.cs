using System;
using System.Collections.Generic;
using Everlife.Geometry;
using Everlife.Nature;

/// <summary>Paints every picture of the leaf sheet (list and places: Assets/Everlife/Nature/Sprites.cs). Grey = will take the player's colour, 0.25 linear is "exactly that colour".</summary>
public static class Plants
{
    const double G = 0.25;
    /// <summary>The kinds of leaves: outline, teeth, veins.</summary>
    sealed class Blade { public double a, b, wide, teeth, toothSize, lobes, veins, veinAngle, gloss = 1; double top = -1; public double Half(double v) { if (top < 0) { double t = 0; for (int i = 1; i < 100; i++) t = Math.Max(t, Raw(i / 100.0)); top = t; } return Raw(v) / top * wide; } double Raw(double v) => v <= 0 || v >= 1 ? 0 : Math.Pow(v, a) * Math.Pow(1 - v, b); }
    static readonly Blade Linden = new Blade { a = 0.40, b = 1.08, wide = 0.41, teeth = 17, toothSize = 0.07, veins = 7, veinAngle = 0.75 }, Oak = new Blade { a = 0.95, b = 0.5, wide = 0.30, lobes = 4.6, veins = 5.2, veinAngle = 0.8 }, Apple = new Blade { a = 0.62, b = 0.66, wide = 0.29, teeth = 22, toothSize = 0.05, veins = 8, veinAngle = 0.7 }, Small = new Blade { a = 0.6, b = 0.55, wide = 0.27, veins = 6, veinAngle = 0.8 }, RoseLeaf = new Blade { a = 0.5, b = 0.6, wide = 0.34, teeth = 13, toothSize = 0.10, veins = 6, veinAngle = 0.7 }, Heart = new Blade { a = 0.36, b = 0.8, wide = 0.42, veins = 4, veinAngle = 1.1 }, Rubber = new Blade { a = 0.55, b = 0.55, wide = 0.26, veins = 13, veinAngle = 0.35 }, Lance = new Blade { a = 0.6, b = 0.9, wide = 0.13, veins = 6, veinAngle = 1.4 }, Broad = new Blade { a = 0.5, b = 0.4, wide = 0.42, teeth = 9, toothSize = 0.05, veins = 6, veinAngle = 0.9 };

    static void Leaf(Canvas c, ref Dice d, Blade k, V3 at, V3 along, V3 face, double length, double tone, double r = 0, double g = 0, double b = 0)
    {
        double seed = d.D * 50, bend = d.In(-0.1, 0.9), fold = d.In(0.08, 0.38), roll = d.In(0.0, 0.03); bool under = face.z < 0, own = g > 0; double shift = d.In(-1, 1);
        c.Leaf(at, along, face, length, k.wide * 1.12, bend, fold, roll, (double u, double v, ref Canvas.Dot o) =>
        {
            double x = (u * 2 - 1) * k.wide * 1.12, ax = Math.Abs(x), half = k.Half(v); if (k.lobes > 0) half *= 0.62 + 0.42 * Math.Pow(Math.Abs(Math.Cos(Math.PI * (k.lobes * v + 0.1 + 0.12 * Math.Sign(x) * shift))), 0.7); if (k.teeth > 0) { double tooth = v * k.teeth + (x > 0 ? 0.4 : 0); tooth -= Math.Floor(tooth); half *= 1 - k.toothSize * tooth; } half *= 1 + 0.05 * Math.Sin(v * 13 + seed);
            if (ax > half) { o.cut = true; return; }
            double mid = Math.Exp(-Math.Pow(ax / (0.012 * (1.25 - v)), 2)), q = (v - ax * k.veinAngle) * k.veins + (x > 0 ? 0.5 : 0) + 0.12 * Math.Sin(ax * 20), near = q - Math.Floor(q + 0.5), side = Math.Exp(-Math.Pow(near / (0.055 * k.veins / 7), 2)) * (1 - 0.7 * ax / Math.Max(0.01, half)), fine = Noise.At(x * 90 + seed, v * 90, 3), blot = Noise.Fbm(x * 7 + seed, v * 7, 9, 3);
            double tint = tone * (0.86 + 0.28 * blot) * (0.94 + 0.12 * fine) * (1 + 0.42 * mid + 0.13 * side) * (1 - 0.12 * Noise.Step(0.75, 1, ax / half)); if (under) tint = tint * 0.75 + 0.33; double rim = Noise.Step(0.6, 1, ax / half + 0.25 * (Noise.At(v * 12 + seed, 1, 8) - 0.5));
            o.dv = 0.11 * Math.Sin(near * Math.PI * 2); o.du = Math.Sign(x) * (0.45 * Math.Exp(-Math.Pow((ax - 0.02) / 0.03, 2)) - 0.05 * Math.Sin(near * Math.PI * 2)) + (fine - 0.5) * 0.16; o.thin = 1 - 0.55 * mid - 0.3 * side;
            if (own) { o.r = r * tint; o.g = g * tint; o.b = b * tint; } else { o.Grey(G * tint); if (rim > 0.97 && seed > 47) { o.r = 0.20 * tint; o.g = 0.17 * tint; o.b = 0.05; } } // some leaves have dry edges
        });
    }
    static V3 Flat(double a) => new V3(Math.Sin(a), Math.Cos(a), 0);
    /// <summary>A leaf's upper side, more or less towards the viewer.</summary>
    static V3 Up(ref Dice d, double tilt, double under = 0.06) { var f = new V3(d.Bell * tilt, d.Bell * tilt + 0.15, 1).Normalized; return d.D < under ? -f : f; }

    /// <summary>A twig with leaves on both sides and side twigs; big = seen from further away, with many small leaves.</summary>
    static void Twig(Canvas c, uint seed, Blade k, double leaf, int sides, double tilt, double spread, double wood = 1, bool blossom = false, double full = 1)
    {
        var d = new Dice(seed); void Branch(V3 a, double ang, double len, double thick, int depth, ref Dice e)
        {
            int n = Math.Max(3, (int)(len / (leaf * 0.36))); var p = a; double turn = e.In(-0.35, 0.35) / n; int side = e.D < 0.5 ? 1 : -1; double z = a.z;
            for (int i = 0; i < n; i++)
            {
                double step = len / n; ang += turn + e.Bell * 0.06; z += e.Bell * 0.012; var q = p + Flat(ang) * step; q.z = z; double r = thick * (1 - 0.7 * i / n); if (Beyond(q)) return; c.Stick(p, q, r, r * 0.93, 0.10 * wood, 0.062 * wood, 0.032 * wood); p = q; side = -side;
                if (depth > 0 && i > 0 && i < n - 1 && e.D < sides / (double)n * 1.5 * full) Branch(p, ang + side * e.In(0.45, 0.95), len * e.In(0.42, 0.62) * (1 - 0.4 * i / n), thick * 0.6, depth - 1, ref e);
                double out1 = ang + side * e.In(0.55, 1.35); if (e.D < 0.55 + 0.45 * full) Put(p, out1, ref e); if (e.D < 0.22 * full) Put(p, ang - side * e.In(0.5, 1.4), ref e); if (blossom && e.D < 0.75) Bloom(p, ref e);
            }
            Put(p, ang + e.In(-0.3, 0.3), ref e); if (e.D < 0.6) Put(p, ang + e.In(0.3, 0.9), ref e);
        }
        void Put(V3 p, double a, ref Dice e)
        {
            double L = leaf * e.In(0.72, 1.18), stalk = leaf * e.In(0.12, 0.3); var s = p + Flat(a) * stalk + new V3(0, 0, e.In(-0.01, 0.05)); var tip = s + Flat(a) * L; if (Beyond(tip)) { L *= 0.6; tip = s + Flat(a) * L; if (Beyond(tip)) return; } double deep = e.In(-0.05, 0.13); s.z += deep; p.z += deep * 0.7;
            c.Stick(p, s, leaf * 0.012, leaf * 0.01, 0.12, 0.15, 0.05, 0.3); Leaf(c, ref e, k, s, Flat(a) + new V3(0, 0, e.In(-0.25, 0.25)), Up(ref e, tilt), L, e.In(0.72, 1.28));
        }
        bool Beyond(V3 q) { double x = q.x / 0.485, y = (q.y - 0.53) / 0.455, g = Math.Atan2(y, x), lim = 0.22 + 1.02 * Noise.At(g * 2.9 + 9, seed % 97, 3); return q.y < -0.001 || Math.Pow(Math.Abs(x), 2.3) + Math.Pow(Math.Abs(Math.Max(y, -0.9)), 2.3) > lim + (q.y < 0.3 && Math.Abs(q.x) < 0.1 ? 1 : 0); }
        void Bloom(V3 p, ref Dice e) { double s = leaf * e.In(0.42, 0.6); var m = p + new V3(e.In(-1, 1), e.In(-1, 1), 0) * (leaf * 0.7) + new V3(0, 0, e.In(0.05, 0.11)); if (Math.Abs(m.x) + s > 0.49 || m.y + s > 0.99 || m.y < s) return; Petals(c, ref e, m, 5, s, 0.42, 0.25, e.In(-0.3, 0.5), (double u, double v, ref Canvas.Dot o) => { o.r = 0.86; o.g = 0.74 + 0.1 * v; o.b = 0.76 + 0.06 * v; }); Heart_(c, ref e, m, s * 0.22, 0.75, 0.6, 0.15, 0.02); }
        double lean = d.In(-0.12, 0.12); Branch(new V3(0, 0.0, 0), lean, spread, 0.0075, 2, ref d); if (sides > 3) { Branch(new V3(0.0, 0.05, 0.0), lean + d.In(0.55, 0.85), spread * 0.62, 0.005, 1, ref d); Branch(new V3(0.0, 0.07, 0.0), lean - d.In(0.55, 0.85), spread * 0.62, 0.005, 1, ref d); }
    }

    // ---- needles ----
    static void Spruce(Canvas c, uint seed, double needle, double len, bool big)
    {
        var d = new Dice(seed); void Shoot(V3 a, double ang, double L, int depth, ref Dice e)
        {
            int n = Math.Max(8, (int)(L / (needle * 0.09))); var p = a; double turn = e.In(-0.2, 0.2) / n, next = e.In(0.10, 0.2); int side = e.D < 0.5 ? 1 : -1; double tone = e.In(0.75, 1.15);
            for (int i = 0; i < n; i++)
            {
                double f = (double)i / n; ang += turn; var q = p + Flat(ang) * (L / n); c.Stick(p, q, 0.0055 * (1 - 0.6 * f), 0.0055 * (1 - 0.6 * f), 0.13, 0.075, 0.035); p = q; if (Math.Abs(p.x) > 0.485 || p.y > 0.985) return;
                for (int k = 0; k < (big ? 2 : 4); k++) { double s = (k & 1) == 0 ? 1 : -1, a1 = ang + s * e.In(0.45, 1.1) * (1 - 0.45 * f * f), l = needle * e.In(0.7, 1.1) * (1 - 0.35 * f), t = tone * e.In(0.7, 1.3) * (f > 0.85 ? 1.35 : 1); var tip = p + Flat(a1) * l + new V3(0, 0, e.In(-0.4, 1.0) * l); if (Math.Abs(tip.x) > 0.495 || tip.y > 0.995) continue; var side3 = new V3(0, 0, 0.002); c.Stick(p + side3, tip, big ? 0.0022 : 0.0019, 0.0009, G * t, G * t, G * t, 0.45); }
                if (depth > 0 && f > next && f < 0.86) { next = f + e.In(0.05, 0.11); side = -side; Shoot(p, ang + side * e.In(0.62, 0.9), L * (1 - f) * e.In(0.62, 0.8), depth - 1, ref e); }
            }
        }
        Shoot(new V3(0, 0, 0), d.In(-0.05, 0.05), len, big ? 2 : 2, ref d);
    }
    static void Pine(Canvas c, uint seed)
    {
        var d = new Dice(seed); void Tuft(V3 a, double ang, double L, ref Dice e) { var tip = a + Flat(ang) * L; c.Stick(a, tip, 0.012, 0.008, 0.16, 0.10, 0.05); for (int i = 0; i < 190; i++) { double f = Math.Pow(e.D, 0.6), a1 = ang + e.Bell * 1.15, l = e.In(0.17, 0.26), t = e.In(0.65, 1.3); var p = a + Flat(ang) * (L * f); var q = p + Flat(a1) * l + new V3(0, 0, e.In(-0.3, 0.8) * l); if (Math.Abs(q.x) > 0.49 || q.y > 0.99 || q.y < 0) continue; c.Stick(p, q, 0.0022, 0.0009, G * t, G * t, G * t * 1.03, 0.4); } }
        c.Stick(new V3(0, 0, 0), new V3(0, 0.5, 0), 0.014, 0.01, 0.16, 0.10, 0.05); Tuft(new V3(0, 0.45, 0), d.In(-0.1, 0.1), 0.3, ref d); Tuft(new V3(0, 0.3, 0), 0.85, 0.24, ref d); Tuft(new V3(0, 0.26, 0), -0.85, 0.24, ref d); Tuft(new V3(0, 0.12, 0), 1.2, 0.2, ref d); Tuft(new V3(0, 0.1, 0), -1.2, 0.2, ref d);
    }

    // ---- blossoms ----
    static void Petals(Canvas c, ref Dice d, V3 m, int n, double length, double wide, double cup, double turn, Canvas.Shade paint, double a = 0.75, double b = 0.28, double notch = 0)
    {
        var k = new Blade { a = a, b = b, wide = wide }; for (int i = 0; i < n; i++)
        {
            double ang = turn + i * Math.PI * 2 / n + d.Bell * 0.10, up = cup + d.Bell * 0.15, seed = d.D * 30, tone = d.In(0.88, 1.08); var dir = (Flat(ang) + new V3(0, 0, up)).Normalized; var face = (new V3(0, 0, 1) - Flat(ang) * up).Normalized; double lift = (i & 1) * 0.004;
            c.Leaf(m + new V3(0, 0, lift), dir, face, length * d.In(0.92, 1.06), wide, d.In(0.1, 0.7), d.In(-0.05, 0.25), 0.02, (double u, double v, ref Canvas.Dot o) =>
            { double x = (u * 2 - 1) * wide, h = k.Half(v), edge = 1 - notch * Math.Exp(-x * x / 0.006); if (Math.Abs(x) > h || v > edge) { o.cut = true; return; } paint(u, v, ref o); double ray = 0.93 + 0.12 * Noise.At(x * 60 + seed, v * 3, 4); double s = tone * ray * (0.82 + 0.2 * v); o.r *= s; o.g *= s; o.b *= s; o.du = (Noise.At(x * 40 + seed, v * 3, 6) - 0.5) * 0.4; o.thin = 1; });
        }
    }
    static void Heart_(Canvas c, ref Dice d, V3 m, double r, double red, double green, double blue, double bump) { for (int i = 0; i < 70; i++) { double f = Math.Sqrt(i / 70.0), a = i * 2.39996; var p = m + new V3(Math.Cos(a), Math.Sin(a), 0) * (r * f) + new V3(0, 0, 0.012 + r * 0.6 * (1 - f * f)); double t = d.In(0.65, 1.2); Ball(c, p, r * 0.17, red * t, green * t, blue * t); } }
    static void Ball(Canvas c, V3 m, double r, double red, double green, double blue, double thin = 0.2) { const int N = 4; var p = new V3[(N + 1) * (N + 1)]; for (int j = 0; j <= N; j++) for (int i = 0; i <= N; i++) { double x = i * 2.0 / N - 1, y = j * 2.0 / N - 1, l = Math.Max(1e-6, Math.Sqrt(x * x + y * y)), k = Math.Max(Math.Abs(x), Math.Abs(y)) / l; x *= k; y *= k; p[j * (N + 1) + i] = m + new V3(x, y, Math.Sqrt(Math.Max(0, 1 - x * x - y * y))) * r; } c.Patch(p, N, N, (double u, double v, ref Canvas.Dot o) => { o.r = red; o.g = green; o.b = blue; o.thin = thin; }); }
    /// <summary>Many petals in a spiral, tight in the middle: a rose seen from the front.</summary>
    static void Rose(Canvas c, uint seed, double open)
    {
        var d = new Dice(seed); int n = 30; var m = new V3(0, 0.5, 0); Ball(c, m + new V3(0, 0, 0.18), 0.05, 0.08, 0.08, 0.08); for (int i = 0; i < n; i++)
        {
            double f = (i + 0.6) / n, a = i * 2.39996 + d.Bell * 0.25, rIn = 0.004 + 0.186 * Math.Pow(f, 0.95), rOut = rIn + (0.035 + 0.24 * f * f) * open * d.In(0.85, 1.12), wide = 1.45 - 0.55 * f, high = 0.30 * (1 - Math.Pow(f, 1.3)), curl = 0.05 + 0.10 * f, tone = d.In(0.88, 1.08) * (0.72 + 0.34 * f), sd = d.D * 40, wave = d.D * 6; const int nu = 14, nv = 8; var p = new V3[(nu + 1) * (nv + 1)];
            for (int j = 0; j <= nv; j++) for (int q = 0; q <= nu; q++) { double v = (double)j / nv, x = q * 2.0 / nu - 1, t = a + x * wide * (0.72 + 0.28 * Math.Sin(v * 2.4)), r = rIn + (rOut - rIn) * Math.Pow(v, 1.4) * (1 - 0.13 * x * x * x * x) + 0.006 * Math.Sin(x * 5 + wave) * v, z = high + 0.10 * (1 - f) * v + 0.07 * v - curl * v * v * v + 0.012 * x * (1 - v * 0.3); p[j * (nu + 1) + q] = m + new V3(Math.Cos(t) * r, Math.Sin(t) * r, z); }
            c.Patch(p, nu, nv, (double u, double v, ref Canvas.Dot o) => { double x = u * 2 - 1; if (v > 1 - 0.10 * x * x) { o.cut = true; return; } double t = tone * (0.42 + 0.72 * Math.Pow(v, 0.7)) * (0.95 + 0.1 * Noise.At(u * 26 + sd, v * 3, 4)) * (v > 0.94 ? 1.1 : 1); o.Grey(G * 1.3 * t); o.thin = 0.8; });
        }
    }
    static void RoseSide(Canvas c, uint seed, double open)
    {
        var d = new Dice(seed); c.Stick(new V3(0, 0, 0), new V3(0, 0.24, 0), 0.03, 0.035, 0.10, 0.17, 0.05); for (int i = 0; i < 22; i++) { double f = i / 22.0, a = (d.D * 2 - 1) * 1.5, z = Math.Cos(a) * 0.2 * (0.4 + f); double tone = d.In(0.8, 1.12) * (0.75 + 0.3 * f), sd = d.D * 40; var k = new Blade { a = 0.5, b = 0.22, wide = 0.55 }; var at = new V3(Math.Sin(a) * 0.05, 0.25, z * 0.3); var dir = (new V3(Math.Sin(a) * (0.25 + f * open), 1, 0.3 * f)).Normalized; c.Leaf(at + new V3(0, 0, 0.1 * f), dir, new V3(-Math.Sin(a) * 0.6, 0.1, 1), 0.52 * d.In(0.85, 1.1) * (1.1 - 0.35 * f), 0.5, -0.35 * f * open, -0.3, 0.03, (double u, double v, ref Canvas.Dot o) => { double x = (u * 2 - 1) * 0.55; if (Math.Abs(x) > k.Half(v)) { o.cut = true; return; } double t = tone * (0.6 + 0.5 * v) * (0.95 + 0.1 * Noise.At(x * 40 + sd, v * 4, 4)); o.Grey(G * 1.25 * t); o.thin = 0.8; }, 10, 10); }
        for (int i = 0; i < 4; i++) Sepal(c, ref d, new V3(0, 0.23, 0.2), -1.2 + i * 0.8, 0.26);
    }
    static void Sepal(Canvas c, ref Dice d, V3 at, double a, double L) { var k = Lance; c.Leaf(at, Flat(a) + new V3(0, 0.2, 0.2), new V3(0, 0, 1), L, 0.16, 0.4, 0.2, 0, (double u, double v, ref Canvas.Dot o) => { double x = (u * 2 - 1) * 0.16; if (Math.Abs(x) > k.Half(v) * 1.2) { o.cut = true; return; } o.r = 0.09; o.g = 0.17; o.b = 0.045; o.thin = 0.5; }); }
    static readonly Canvas.Shade Tinted = (double u, double v, ref Canvas.Dot o) => o.Grey(G * 1.15 * (0.8 + 0.28 * v));

    // ---- grasses and wild flowers ----
    static void Straw(Canvas c, ref Dice d, V3 root, double lean, double height, double width, double r, double g, double b, bool own = true)
    {
        const int N = 14; var p = new V3[(N + 1) * 2]; double bend = d.In(0.1, 0.9) * Math.Sign(lean + 1e-4), a = lean; var q = root; double z = root.z, tone = d.In(0.65, 1.2), sd = d.D * 9; for (int i = 0; i <= N; i++) { double f = (double)i / N, w = width * (1 - Math.Pow(f, 2.2)) * (0.7 + 0.6 * Math.Min(1, f * 4)); var s = new V3(Math.Cos(a), -Math.Sin(a), 0.35); p[i * 2] = q - s * w; p[i * 2 + 1] = q + s * w; q += Flat(a) * (height / N); q.z = z += d.Bell * 0.002; a += bend / N * (0.3 + 1.6 * f); }
        c.Patch(p, 1, N, (double u, double v, ref Canvas.Dot o) => { double t = tone * (0.45 + 0.75 * v) * (0.9 + 0.2 * Noise.At(u * 7 + sd, v * 4, 2)) * (Math.Abs(u - 0.5) < 0.1 ? 1.2 : 1); if (own) { double dry = Noise.Step(0.75, 1.05, v + 0.25 * (sd / 9 - 0.5)); o.r = Js(r, 0.34, dry) * t; o.g = Js(g, 0.27, dry) * t; o.b = Js(b, 0.12, dry) * t; } else o.Grey(G * t); o.du = (u - 0.5) * 1.1; o.thin = 0.9; });
    }
    static double Js(double a, double b, double t) => a + (b - a) * t;
    static void Tuft(Canvas c, uint seed, int n, bool seeds)
    {
        var d = new Dice(seed); for (int i = 0; i < n; i++) { double f = d.D; Straw(c, ref d, new V3(d.Bell * 0.16, 0, d.In(-0.1, 0.1)), d.Bell * 0.55, d.In(0.35, 0.9), d.In(0.0035, 0.0065), Js(0.085, 0.13, f), Js(0.15, 0.17, f), 0.035); }
        if (seeds) for (int i = 0; i < 7; i++) Seed(c, ref d, new V3(d.Bell * 0.12, 0, d.In(0, 0.1)), d.Bell * 0.3, d.In(0.72, 0.97), 0.13, (int)(seed + i) % 3, 1);
    }
    /// <summary>A stalk with its seeds: 0 = loose, like meadow grass, 1 = tight spike, 2 = brome.</summary>
    static void Seed(Canvas c, ref Dice d, V3 root, double lean, double height, double head, int kind, double k)
    {
        var p = root; double a = lean * 0.5; int n = 16; double r = 0.30 * k, g = 0.25 * k, b = 0.12 * k; for (int i = 0; i < n; i++) { double f = (double)i / n; var q = p + Flat(a) * (height / n); c.Stick(p, q, 0.0032 * (1 - f * 0.6), 0.0032 * (1 - f * 0.6), Js(0.11, r, f), Js(0.17, g, f), Js(0.05, b, f), 0.4); p = q; a += lean * 0.8 / n * f * 2; }
        for (int i = 0; i < (kind == 0 ? 90 : 60); i++) { double f = d.D, s = d.D < 0.5 ? 1 : -1; var at = root + (p - root) * ((height - head * f) / height); at.x = p.x - Math.Sin(a) * head * f; at.y = p.y - Math.Cos(a) * head * f; double w = kind == 1 ? 0.010 : 0.035 * Math.Sin(Math.PI * Math.Min(1, f * 0.9 + 0.12)); var o = at + new V3(s * d.D * w, d.In(-0.3, 0.6) * w, d.In(0, 0.03)); if (kind == 0) c.Stick(at, o, 0.001, 0.001, r, g, b, 0.5); double t = d.In(0.7, 1.35); c.Stick(o, o + Flat(a + s * d.In(0.1, 0.5)) * d.In(0.012, 0.022), 0.0038, 0.0015, r * t, g * t, b * t, 0.6); }
    }
    /// <summary>A meadow flower with its stalk and leaves; bloom draws the flower at the given place.</summary>
    static void Wild(Canvas c, uint seed, int stalks, Blade k, double leaf, Action<Canvas, V3, double> bloom, double hi = 0.9, bool feather = false)
    {
        var d = new Dice(seed); for (int s = 0; s < stalks; s++)
        {
            double lean = stalks == 1 ? d.Bell * 0.1 : (s - (stalks - 1) / 2.0) * 0.22 + d.Bell * 0.05, height = hi * d.In(s == 0 ? 0.92 : 0.6, 1.0); var p = new V3((s - (stalks - 1) / 2.0) * 0.02, 0, 0); double a = lean; int n = 14; for (int i = 0; i < n; i++)
            {
                double f = (double)i / n; var q = p + Flat(a) * (height / n); c.Stick(p, q, 0.006 * (1 - f * 0.45), 0.006 * (1 - f * 0.45), 0.10, 0.17, 0.05, 0.3); p = q; a *= 0.94; if (i < n - 3 && d.D < 0.85 * (1 - f)) for (int e = -1; e <= 1; e += 2) { double L = leaf * d.In(0.6, 1.1) * (1 - 0.6 * f); if (Math.Abs(p.x) + L > 0.245) L = 0.245 - Math.Abs(p.x); if (L < 0.02) continue; if (feather) Feather(c, ref d, p, a + e * d.In(0.6, 1.1), L); else Leaf(c, ref d, k, p, Flat(a + e * d.In(0.5, 1.1)), Up(ref d, 0.6), L, d.In(0.7, 1.2), 0.095, 0.165, 0.045); }
            }
            bloom(c, p + new V3(0, 0, 0.05), a);
        }
    }
    static void Feather(Canvas c, ref Dice d, V3 p, double a, double L) { for (int i = 0; i < 9; i++) { double f = i / 9.0; var m = p + Flat(a) * (L * f); for (int s = -1; s <= 1; s += 2) c.Stick(m, m + Flat(a + s * 0.8) * (L * 0.32 * (1 - f * 0.7)), 0.0035, 0.0015, 0.09 * d.In(0.8, 1.2), 0.16, 0.045, 0.7); } c.Stick(p, p + Flat(a) * L, 0.0035, 0.002, 0.10, 0.17, 0.05, 0.5); }

    /// <summary>What to paint for each name and number.</summary>
    public static bool Paint(Canvas c, string name, int i)
    {
        uint s = (uint)(name.Length * 131 + name[0] * 17 + name[name.Length - 1] * 7 + i * 977 + 11); var d = new Dice(s); V3 mid = new V3(0, 0.5, 0);
        switch (name)
        {
            case "linden": Twig(c, s, Linden, 0.108, 7, 0.75, 0.88, 1, false, 0.74); break; case "oak": Twig(c, s, Oak, 0.128, 7, 0.7, 0.88, 1, false, 0.80); break; case "apple": Twig(c, s, Apple, 0.128, 6, 0.75, 0.88, 1, false, 0.76); break; case "blossom": Twig(c, s, Apple, 0.13, 5, 0.7, 0.86, 1, true); break;
            case "lindenBig": Twig(c, s, Linden, 0.082, 9, 0.9, 0.9, 1, false, 0.5); break; case "oakBig": Twig(c, s, Oak, 0.090, 9, 0.9, 0.9, 1, false, 0.6); break; case "appleBig": Twig(c, s, Apple, 0.084, 9, 0.9, 0.9, 1, false, 0.55); break;
            case "spruce": Spruce(c, s, 0.042, 0.95, false); break; case "spruceBig": Spruce(c, s, 0.03, 0.97, true); break; case "pine": Pine(c, s); break;
            case "bush": Twig(c, s, i == 3 ? Broad : Small, 0.125, 6, 0.8, 0.88, 0.8, false, 0.75); break; case "bedLeaf": Twig(c, s, i == 1 ? Broad : i == 2 ? Lance : RoseLeaf, i == 2 ? 0.26 : 0.19, 5, 0.6, 0.85, 0.7); break; case "ivy": Twig(c, s, Heart, 0.2, 3, 0.5, 0.9, 0.9); break; case "paprika": Twig(c, s, Small, 0.24, 5, 0.6, 0.85, 0.6); break; case "tomato": Compound(c, s, Broad, 0.21, 3); break; case "rose": Compound(c, s, RoseLeaf, 0.18, 3); break;
            case "palm": Palm(c, s); break; case "fern": Fern(c, s); break; case "ficus": Leaf(c, ref d, i == 0 ? Rubber : Heart, new V3(0, 0.02, 0), new V3(0, 1, 0), new V3(0.1, 0.1, 1), 0.95, 1.0); break; case "lettuce": Lettuce(c, s); break;
            case "carrot": for (int k = 0; k < 9; k++) Feather2(c, ref d, new V3(d.Bell * 0.04, 0, d.In(0, 0.1)), d.Bell * 0.75, d.In(0.7, 0.98)); break;
            case "tuft": Tuft(c, s, i == 3 ? 60 : 85, i != 0); break; case "seed": for (int k = 0; k < 3; k++) Seed(c, ref d, new V3(d.Bell * 0.03, 0, k * 0.02), d.Bell * 0.25, d.In(0.75, 0.97), i == 1 ? 0.16 : 0.24, i % 3, i == 3 ? 1.25 : 1); for (int k = 0; k < 9; k++) Straw(c, ref d, new V3(d.Bell * 0.05, 0, 0), d.Bell * 0.5, d.In(0.3, 0.62), 0.006, 0.10, 0.17, 0.04); break;
            case "stem": for (int k = 0; k < 11; k++) Straw(c, ref d, new V3(d.Bell * 0.05, 0, d.In(0, 0.1)), d.Bell * 0.6, d.In(0.5, 0.9), i == 0 ? 0.012 : 0.02, 0, 0, 0, false); break;
            case "poppyPlant": Wild(c, s, 2, Lance, 0.2, (e, p, a) => Poppy(e, p + new V3(0, 0.02, 0), 0.10, s, true), 0.86, true); break; case "cornPlant": Wild(c, s, 3, Lance, 0.24, (e, p, a) => Corn(e, p, 0.065, s), 0.9); break; case "daisyPlant": Wild(c, s, 3, Lance, 0.15, (e, p, a) => Daisy(e, p, 0.085, s, false, 0.35), 0.88); break;
            case "butterPlant": Wild(c, s, 3, Broad, 0.12, (e, p, a) => Butter(e, p, 0.05, s), 0.92); break; case "dandelionPlant": Wild(c, s, 1, Lance, 0.2, (e, p, a) => Dandelion(e, p, 0.11, s), 0.8); break; case "cloverPlant": Wild(c, s, 3, Heart, 0.15, (e, p, a) => Clover(e, p, 0.075, s), 0.85); break; case "yarrow": Wild(c, s, 2, Lance, 0.14, (e, p, a) => { var f = new Dice(s + 5); for (int k = 0; k < 45; k++) { double x = f.Bell * 0.13, y = -x * x * 2.5 + f.In(-0.01, 0.012); e.Stick(p + new V3(0, -0.06, -0.02), p + new V3(x, y, 0), 0.0015, 0.0015, 0.1, 0.16, 0.05); Petals(e, ref f, p + new V3(x, y, 0.02), 5, 0.013, 0.5, 0.2, f.D, (double u, double v, ref Canvas.Dot o) => { o.r = 0.8; o.g = 0.79; o.b = 0.72; }); } }, 0.88, true); break;
            case "sage": Wild(c, s, 3, Broad, 0.13, (e, p, a) => Spike(e, p, a, 0.34, s, 0.12, 0.07, 0.42), 0.94); break; case "lavender": Wild(c, s, 5, Lance, 0.12, (e, p, a) => Spike(e, p, a, 0.24, s, 0, 0, 0), 0.94); break;
            case "roseBloom": Rose(c, s, 0.8 + 0.12 * i); break; case "roseSide": RoseSide(c, s, 0.7 + 0.4 * i); break; case "roseBud": RoseSide(c, s, 0.05); break;
            case "daisy": Daisy(c, mid, 0.47, s, true, 0.12 + 0.3 * i); break; case "marigold": for (int k = 4; k >= 0; k--) Petals(c, ref d, mid + new V3(0, 0, 0.03 * (4 - k)), 9 + k * 2, 0.10 + 0.09 * k, 0.36, 1.4 - 0.32 * k, d.D * 3, Tinted, 0.7, 0.2, 0.12); break;
            case "petunia": Petals(c, ref d, mid, 5, 0.47, 0.56, 0.2 + 0.2 * i, d.D, (double u, double v, ref Canvas.Dot o) => o.Grey(G * (v < 0.3 ? 0.5 + 1.8 * v : 1.05 + 0.2 * v)), 0.6, 0.2); Heart_(c, ref d, mid, 0.05, 0.6, 0.55, 0.2, 0); break;
            case "tulip": for (int k = 0; k < 6; k++) { double a = (k % 3 - 1) * 0.35; Petals1(c, ref d, new V3(a * 0.25, 0.16, k < 3 ? 0 : 0.12), a * 0.55, 0.7, 0.36, k < 3 ? 0.85 : 1.08); } c.Stick(new V3(0, 0, 0), new V3(0, 0.2, 0.1), 0.03, 0.035, 0.10, 0.18, 0.05); break;
            case "poppy": Poppy(c, mid, 0.46, s, false); break; case "cornflower": Corn(c, mid, 0.45, s); break; case "buttercup": Butter(c, mid, 0.44, s); break; case "cloverBloom": Clover(c, mid, 0.42, s); break; case "dandelion": Dandelion(c, mid, 0.45, s); break;
            case "cloverLeaf": Petals(c, ref d, mid, i == 0 ? 3 : 3, 0.44, 0.44, 0.15, d.D, (double u, double v, ref Canvas.Dot o) => { double x = Math.Abs(u - 0.5), m = Math.Exp(-Math.Pow((v - 0.55 - x * 0.35) / 0.07, 2)); double t = 0.9 + 0.8 * m; o.r = 0.085 * t; o.g = 0.165 * t; o.b = 0.05 * t; }, 0.7, 0.35, 0.12); break;
            case "plantain": for (int k = 0; k < 8; k++) Leaf(c, ref d, Broad, mid, Flat(k * 0.785 + d.Bell * 0.2) + new V3(0, 0, 0.3), new V3(0, 0, 1), 0.43, d.In(0.8, 1.1), 0.09, 0.17, 0.045); break;
            case "fruit": { var f0 = new Dice(77); var spots = new List<V3>(); for (int k = 0; k < 90; k++) spots.Add(new V3(f0.In(-0.5, 0.5), f0.D, 0)); c.Patch(new[] { new V3(-0.5, 0, 0), new V3(0.5, 0, 0), new V3(-0.5, 1, 0), new V3(0.5, 1, 0) }, 1, 1, (double u, double v, ref Canvas.Dot o) => { double dot = 0; foreach (var q in spots) { double x = u - 0.5 - q.x, y = v - q.y; dot = Math.Max(dot, 1 - (x * x + y * y) / 0.00012); } double streak = 0.85 + 0.3 * Noise.Fbm(u * 30, v * 3, 7, 3), top = Noise.Step(0.86, 1, v), pale = Noise.Step(0.35, 0.75, Noise.Fbm(u * 3 + 4, v * 2, 9, 3)) * 0.6; double t = G * 1.1 * streak * (1 + 0.35 * Math.Max(0, dot)); o.r = Js(t, 0.16, top) ; o.g = Js(t, 0.13, top); o.b = Js(t, 0.04, top); o.r += pale * 0.07; o.g += pale * 0.05; o.thin = 0; }); } break;
            case "litter": Litter(c, s); break; default: return false;
        }
        return true;
    }
    static void Petals1(Canvas c, ref Dice d, V3 at, double a, double L, double wide, double tone) { var k = new Blade { a = 0.5, b = 0.42, wide = wide }; double sd = d.D * 20; c.Leaf(at, Flat(a), new V3(-a, 0, 1), L * d.In(0.92, 1.06), wide, -0.15, -0.35, 0.01, (double u, double v, ref Canvas.Dot o) => { double x = (u * 2 - 1) * wide; if (Math.Abs(x) > k.Half(v)) { o.cut = true; return; } o.Grey(G * tone * (0.75 + 0.35 * v) * (0.94 + 0.14 * Noise.At(x * 50 + sd, v * 3, 4))); o.thin = 0.9; }); }
    static void Daisy(Canvas c, V3 p, double r, uint s, bool tinted, double cup) { var d = new Dice(s + 3); Canvas.Shade white = (double u, double v, ref Canvas.Dot o) => { o.r = 0.84; o.g = 0.84; o.b = 0.80; }; Petals(c, ref d, p, 21, r, 0.11, cup, d.D, tinted ? Tinted : white, 0.4, 0.2); Petals(c, ref d, p + new V3(0, 0, r * 0.05), 17, r * 0.9, 0.11, cup + 0.2, d.D, tinted ? Tinted : white, 0.4, 0.2); Heart_(c, ref d, p, r * 0.3, 0.72, 0.42, 0.03, 0); }
    static void Poppy(Canvas c, V3 p, double r, uint s, bool side) { var d = new Dice(s + 4); Canvas.Shade red = (double u, double v, ref Canvas.Dot o) => { double k = v < 0.22 ? 0.15 : 1; o.r = 0.62 * k; o.g = 0.030 * k; o.b = 0.014 * k; }; double t0 = d.D * 3; Petals(c, ref d, p, 3, r, 0.62, side ? 0.6 : 0.35, t0, red, 0.62, 0.34); Petals(c, ref d, p + new V3(0, 0, r * 0.1), 3, r * 0.86, 0.58, side ? 0.9 : 0.5, t0 + 1, red, 0.62, 0.34); Ball(c, p + new V3(0, 0, r * 0.35), r * 0.13, 0.05, 0.075, 0.03); for (int i = 0; i < 26; i++) { double a = d.D * 6.28; Ball(c, p + Flat(a) * (r * d.In(0.16, 0.27)) + new V3(0, 0, r * 0.3), r * 0.022, 0.02, 0.015, 0.02); } }
    static void Corn(Canvas c, V3 p, double r, uint s) { var d = new Dice(s + 5); for (int i = 0; i < 11; i++) { double a = i * 0.5712 + d.Bell * 0.1; for (int k = -1; k <= 1; k++) c.Leaf(p + Flat(a) * (r * 0.4) + new V3(0, 0, r * 0.1), Flat(a + k * 0.32) + new V3(0, 0, 0.35), new V3(0, 0, 1), r * 0.6, 0.18, 0.2, 0.2, 0, (double u, double v, ref Canvas.Dot o) => { if (Math.Abs(u - 0.5) > 0.12 + 0.4 * v * (1 - v * v * v)) { o.cut = true; return; } o.r = 0.055 + 0.05 * v; o.g = 0.10 + 0.05 * v; o.b = 0.62; }, 4, 4); c.Stick(p, p + Flat(a) * (r * 0.45), r * 0.03, r * 0.05, 0.10, 0.10, 0.5); } for (int i = 0; i < 24; i++) c.Stick(p + new V3(0, 0, r * 0.1), p + Flat(d.D * 6.28) * (r * d.In(0.1, 0.34)) + new V3(0, 0, r * 0.5), r * 0.025, r * 0.02, 0.18, 0.04, 0.35); }
    static void Butter(Canvas c, V3 p, double r, uint s) { var d = new Dice(s + 6); Petals(c, ref d, p, 5, r, 0.48, 0.35, d.D, (double u, double v, ref Canvas.Dot o) => { o.r = 0.80; o.g = 0.56 + 0.05 * v; o.b = 0.02; }, 0.6, 0.18); Heart_(c, ref d, p, r * 0.24, 0.6, 0.5, 0.04, 0); }
    static void Clover(Canvas c, V3 p, double r, uint s) { var d = new Dice(s + 7); for (int i = 0; i < 130; i++) { double f = i / 130.0, z = 1 - 1.3 * f, a = i * 2.39996, q = Math.Sqrt(Math.Max(0, 1 - z * z)); var o3 = new V3(q * Math.Cos(a), q * Math.Sin(a), z); if (o3.z < -0.2) continue; double t = d.In(0.75, 1.15); c.Stick(p + o3 * (r * 0.45), p + (o3 + new V3(0, 0.12, 0)) * (r * d.In(0.85, 1.0)), r * 0.05, r * 0.03, 0.62 * t, Js(0.52, 0.28, f) * t, Js(0.52, 0.42, f) * t, 0.7); } }
    static void Dandelion(Canvas c, V3 p, double r, uint s) { var d = new Dice(s + 8); for (int k = 5; k >= 0; k--) Petals(c, ref d, p + new V3(0, 0, r * 0.06 * (5 - k)), 14 + k * 4, r * (0.25 + 0.15 * k), 0.10, 1.6 - 0.3 * k, d.D * 3, (double u, double v, ref Canvas.Dot o) => { o.r = 0.82; o.g = 0.52; o.b = 0.015; }, 0.3, 0.1); }
    static void Spike(Canvas c, V3 p, double a, double L, uint s, double r, double g, double b) { var d = new Dice(s + 9); bool tint = b <= 0; for (int i = 0; i < 70; i++) { double f = i / 70.0, w = 0.05 * (1 - 0.75 * f) * (tint ? 0.6 : 1); var at = p + Flat(a) * (L * (f - 0.85)); double side = d.D * 6.28, t = d.In(0.7, 1.25); var q = at + new V3(Math.Cos(side) * w, 0.012, Math.Sin(side) * w * 0.8 + 0.02); if (tint) c.Stick(at, q, 0.006, 0.011, G * t, G * t, G * t, 0.7); else c.Stick(at, q, 0.005, 0.010, r * t, g * t, b * t, 0.7); } }
    /// <summary>A twig whose leaves are made of several leaflets (rose, tomato).</summary>
    static void Compound(Canvas c, uint seed, Blade k, double leaf, int pairs)
    {
        var d = new Dice(seed); void One(V3 a, double ang, double L, ref Dice e) { double z = a.z + e.In(-0.03, 0.06); var end = a + Flat(ang) * L; end.z = z; c.Stick(a, end, 0.005, 0.003, 0.12, 0.13, 0.05, 0.2); for (int i = 0; i <= pairs; i++) { double f = 0.35 + 0.65 * i / pairs; var p = a + (end - a) * f; double sz = leaf * (0.7 + 0.35 * f) * e.In(0.85, 1.1), tone = e.In(0.78, 1.2); if (i == pairs) Leaf(c, ref e, k, p, Flat(ang), Up(ref e, 0.5), sz * 1.1, tone); else for (int s = -1; s <= 1; s += 2) { var q = p + Flat(ang + s * 1.05) * sz; if (Math.Abs(q.x) > 0.49 || q.y > 0.99 || q.y < 0) continue; Leaf(c, ref e, k, p, Flat(ang + s * e.In(0.85, 1.2)), Up(ref e, 0.5), sz, tone * e.In(0.92, 1.08)); } } }
        var m = new V3(0, 0, 0); double an = d.In(-0.1, 0.1); for (int i = 0; i < 6; i++) { var q = m + Flat(an) * 0.1; c.Stick(m, q, 0.011 - i * 0.001, 0.01 - i * 0.001, 0.08, 0.10, 0.04); m = q; an += d.Bell * 0.15; One(m, an + (i % 2 == 0 ? 1 : -1) * d.In(0.6, 1.0), d.In(0.27, 0.36), ref d); } One(m, an, 0.32, ref d);
    }
    static void Palm(Canvas c, uint seed) { var d = new Dice(seed); var p = new V3(0, 0, 0); double a = 0.0; for (int i = 0; i < 46; i++) { double f = i / 46.0; var q = p + Flat(a) * 0.0208; c.Stick(p, q, 0.009 * (1 - f * 0.8), 0.009 * (1 - f * 0.8), 0.14, 0.2, 0.06, 0.2); p = q; if (i < 4) continue; for (int s = -1; s <= 1; s += 2) { double L = 0.42 * Math.Sin(Math.PI * Math.Min(1, 0.22 + f * 0.8)) * d.In(0.9, 1.08), an = a + s * (1.15 - 0.75 * f) + d.Bell * 0.05; L = Math.Min(L, (0.49 - Math.Abs(p.x)) / Math.Max(0.1, Math.Abs(Math.Sin(an)))); if (p.y + Math.Cos(an) * L > 0.99) L = (0.99 - p.y) / Math.Max(0.1, Math.Cos(an)); if (L < 0.02) continue; Leaf(c, ref d, Needle, p, Flat(an) + new V3(0, 0, d.In(-0.1, 0.25)), Up(ref d, 0.4, 0), L, d.In(0.8, 1.15)); } } }
    static readonly Blade Needle = new Blade { a = 0.3, b = 0.5, wide = 0.045, veins = 2, veinAngle = 4 };
    static void Fern(Canvas c, uint seed) { var d = new Dice(seed); var p = new V3(0, 0, 0); for (int i = 0; i < 40; i++) { double f = i / 40.0; var q = p + new V3(0.0, 0.0245, 0); c.Stick(p, q, 0.006, 0.005, 0.12, 0.14, 0.05, 0.2); p = q; for (int s = -1; s <= 1; s += 2) { double L = 0.30 * Math.Sin(Math.PI * Math.Min(1, 0.15 + f * 0.85)); if (L > 0.015) Leaf(c, ref d, Small, p, Flat(s * 1.3), Up(ref d, 0.3, 0), L, d.In(0.85, 1.15)); } } }
    static void Feather2(Canvas c, ref Dice d, V3 p, double a, double L) { for (int i = 3; i < 16; i++) { double f = i / 16.0; var m = p + Flat(a) * (L * f); for (int s = -1; s <= 1; s += 2) { double l = L * 0.26 * (1.1 - f), a1 = a + s * 0.85; if (Math.Abs(m.x + Math.Sin(a1) * l) > 0.48 || m.y + Math.Cos(a1) * l > 0.98) continue; for (int k = 1; k < 7; k++) { var q = m + Flat(a1) * (l * k / 7.0); double g0 = G * d.In(0.75, 1.2); for (int t = -1; t <= 1; t += 2) c.Stick(q, q + Flat(a1 + t * 0.8) * (l * 0.3), 0.005, 0.003, g0, g0, g0, 0.7); } c.Stick(m, m + Flat(a1) * l, 0.003, 0.002, G, G, G, 0.5); } } c.Stick(p, p + Flat(a) * L, 0.006, 0.003, G, G, G, 0.3); }
    static void Lettuce(Canvas c, uint seed) { var d = new Dice(seed); double sd = d.D * 9; c.Leaf(new V3(0, 0.02, 0), new V3(0, 1, 0), new V3(0, 0, 1), 0.94, 0.5, 0.3, 0.2, 0.03, (double u, double v, ref Canvas.Dot o) => { double x = (u * 2 - 1) * 0.5, a = 0.18 + 0.33 * Math.Sin(Math.PI * Math.Pow(v, 0.75) * 0.93) + 0.03 * Math.Sin(v * 40) + 0.03 * Noise.At(v * 14, x > 0 ? 1 : 2, 3); if (Math.Abs(x) > a || v > 0.97 - 0.03 * Math.Sin(x * 40)) { o.cut = true; return; } double mid1 = Math.Exp(-Math.Pow(x / (0.05 * (1.2 - v)), 2)), cr = Noise.Fbm(x * 12 + sd, v * 12, 5, 3); o.Grey(G * (0.8 + 0.5 * cr) * (1 + 0.6 * mid1)); o.du = (Noise.Fbm(x * 12 + sd + 0.02, v * 12, 5, 3) - cr) * 14; o.dv = (Noise.Fbm(x * 12 + sd, v * 12 + 0.02, 5, 3) - cr) * 14; o.thin = 0.8; }, 14, 14); }
    /// <summary>Fallen leaves and bits of bark on the ground.</summary>
    static void Litter(Canvas c, uint seed) { var d = new Dice(seed); for (int i = 0; i < 26; i++) { double f = d.D; Leaf(c, ref d, i % 3 == 0 ? Oak : Linden, new V3(d.In(-0.4, 0.4), d.In(0.1, 0.9), d.D * 0.05), Flat(d.D * 6.28), Up(ref d, 0.5), 0.11, d.In(0.7, 1.2), Js(0.16, 0.30, f), Js(0.09, 0.19, f), 0.04); } }
}
