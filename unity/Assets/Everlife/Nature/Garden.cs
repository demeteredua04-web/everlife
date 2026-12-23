using System;
using System.Collections.Generic;
using Everlife.Geometry;

namespace Everlife.Nature
{
    /// <summary>
    /// The plants of the garden by the game's own names (fa, gyumolcsfa, fenyo, bokor, rozsabokor, viragagyas, agyas_*, palma, szobanoveny, futonoveny). Every kind has several individuals.
    /// Make gives one individual at all its levels of detail, finest first. Can run on any thread. Space: as in the game, foot at 0, metres.
    /// </summary>
    public static class Garden
    {
        /// <summary>How many different individuals there are.</summary>
        public static int Variants(string kind) { switch (kind) { case "fa": return 4; case "fenyo": case "gyumolcsfa": case "bokor": case "rozsabokor": return 3; case "viragagyas": return 4; case "palma": case "szobanoveny": case "futonoveny": return 1; default: return kind.StartsWith("agyas_", StringComparison.Ordinal) ? 1 : 0; } }
        public static PlantMesh[] Make(string kind, int variant)
        {
            uint seed = (uint)(kind.Length * 7919 + kind[0] * 131 + variant * 104729 + 17); switch (kind)
            {
                case "fa": return Broad(variant % 2 == 0 ? Linden : Oak, seed); case "gyumolcsfa": return Broad(Apple, seed); case "fenyo": return Spruce(seed); case "bokor": return Shrub(seed, variant); case "rozsabokor": return Roses(seed); case "viragagyas": return Bed(seed, variant);
                case "palma": return Palm(seed); case "szobanoveny": return Pot(seed); case "futonoveny": return Trailing(seed); default: return Vegetables(seed, int.Parse(kind.Substring(6), System.Globalization.CultureInfo.InvariantCulture));
            }
        }

        // ---- broad-leaved trees ----
        sealed class Crown { public string leaf, big; public double height, fork, wide, foot, card, lift = 0.12, shell = 0.25, flat = 1; public int lobes, lights, cards, fruits; }
        static readonly Crown Linden = new Crown { leaf = "linden", big = "lindenBig", height = 4.9, fork = 1.35, wide = 1.62, foot = 0.135, card = 0.50, lobes = 10, lights = 1050, cards = 950 }, Oak = new Crown { leaf = "oak", big = "oakBig", height = 4.5, fork = 1.2, wide = 1.78, foot = 0.155, card = 0.52, lobes = 9, lights = 950, cards = 900, lift = 0.02, shell = 0.35, flat = 0.85 }, Apple = new Crown { leaf = "apple", big = "appleBig", height = 2.95, fork = 0.75, wide = 1.12, foot = 0.075, card = 0.36, lobes = 8, lights = 620, cards = 780, lift = 0.02, flat = 0.9, fruits = 52 };

        static PlantMesh[] Broad(Crown k, uint seed)
        {
            var d = new Dice(seed); var s = new Skeleton(); double size = d.In(0.94, 1.06), H = k.height * size, W = (k.wide - k.card * 0.42) * d.In(0.94, 1.05), top = H - k.card * 0.55; var lean = new V3(d.Bell * 0.10, 1, d.Bell * 0.10).Normalized; var p = V3.Zero; int last = -1; double bow = d.D * 6.28;
            for (double y = 0; y < k.fork; y += 0.11) { last = s.Add(p, last); p = p + lean * 0.11 + new V3(Math.Cos(bow + y * 2.4), 0, Math.Sin(bow + y * 2.4)) * 0.007; } last = s.Add(p, last); int trunk = s.at.Count; double low = k.fork * 0.92, mid = (low + top) / 2; var axis = new V3(p.x, 0, p.z);
            s.lobes = new List<Skeleton.Lobe> { new Skeleton.Lobe(axis + new V3(0, mid + 0.05 * H, 0), new V3(W * 0.62, (top - low) * 0.44, W * 0.62)) }; for (int i = 0; i < k.lobes; i++) { double f = (i + d.In(0.2, 0.8)) / k.lobes, a = i * 2.39996 + d.Bell * 0.5, r = W * (0.40 + 0.24 * Math.Sin(Math.PI * Math.Pow(1 - f, 0.8))) * d.In(0.85, 1.12), q = W * d.In(0.36, 0.52) * (1 - 0.25 * f); s.lobes.Add(new Skeleton.Lobe(axis + new V3(Math.Cos(a) * r, low + q * 0.75 + (top - low - q * 1.6) * f, Math.Sin(a) * r), new V3(q, q * 0.80 * k.flat, q))); }
            s.Grow(ref d, k.lights, 0.125, 0.19, k.lift, k.shell); s.Smooth(2, trunk); s.Measure(0.0035, k.foot * size, trunk); var middle = axis + new V3(0, mid - 0.2, 0); var ends = new List<int>(); for (int i = trunk; i < s.at.Count; i++) if (s.twigs[i] <= 3) ends.Add(i); int own = ends.Count, times = Math.Max(1, (int)Math.Ceiling(k.cards / (double)own)); double share = Math.Min(1, k.cards / (double)(own * times)); for (int j = own; j < own * times; j++) ends.Add(ends[j - own]); var l = new PlantMesh[3];
            for (int n = 0; n < 3; n++)
            {
                var e = new Dice(seed + 5); var g = new Grower { tall = H }; Wood(g, s, n, seed); var small = Sprites.Of(k.leaf); var big = Sprites.Of(k.big); double every = n == 0 ? share : n == 1 ? share * 0.80 : share * 0.32, scale = n == 0 ? 1 : n == 1 ? 1.17 : 1.75; for (int j = 0; j < ends.Count; j++)
                {
                    int i = ends[j];
                    double take = e.D, r1 = e.D; var b1 = e.Ball; var b2 = e.Dir; double z = e.In(0.78, 1.2), bend = e.In(0.1, 0.9); g.chance = e.D; if (take > every) continue; var at = s.at[i]; if (j >= own) at = at + (s.at[s.from[i]] - at) * (r1 * 1.6) + e.Ball * (k.card * 0.16); var way = (at - s.at[s.from[i]]).Normalized; var outw = s.Outward(at, middle); var up = (way * 0.45 + outw * 0.75 + b1 * 0.75 + new V3(0, -0.10, 0)).Normalized; var face = (outw * 0.5 + new V3(0, 0.55, 0) + b2 * 0.95).Normalized; g.phase = s.limb[i] * 1.7 + r1; g.swing = 0.02 + 0.022 * s.along[i];
                    double c = k.card * z * scale; var sp = n == 2 ? big[(int)(r1 * 97) % big.Length] : small[(int)(r1 * 97) % small.Length]; double o0 = s.Open(at), o1 = s.Open(at + up * c * 0.8); g.Card(sp, at - up * (n == 0 ? 0.02 : c * 0.2), up, face, c, bend * (n == 0 ? 0.8 : 0.4), n == 0 ? 2 : 1, o0, 1, Grower.Leaf, outw, o1, n == 0 ? (r1 < 0.5 ? 0.42 : -0.42) : 0);
                }
                if (k.fruits > 0 && n < 2) { var f = new Dice(seed + 9); var sp = Sprites.Of("fruit")[0]; for (int j = 0; j < k.fruits; j++) { int i = ends[f.To(ends.Count)]; double r = f.In(0.031, 0.040); g.chance = f.D; if (n == 1 && j % 2 == 1) continue; g.phase = s.limb[i] * 1.7; g.swing = 0.02 + 0.022 * s.along[i]; var outw = s.Outward(s.at[i], middle); var at = s.at[i] + outw * f.In(0.02, 0.13) - new V3(0, f.In(0.04, 0.12), 0); g.Fruit(sp, at, r, Grower.First, Math.Max(0.4, s.Open(at)), n == 0 ? 9 : 5, n == 0 ? 6 : 3); } }
                l[n] = g.Done();
            }
            return l;
        }
        static void Wood(Grower g, Skeleton s, int level, uint seed)
        {
            double thin = level == 0 ? 0.0055 : level == 1 ? 0.016 : 0.035; foreach (var c in s.Chains(thin))
            {
                var p = new List<V3>(); var r = new List<double>(); var o = new List<double>(); var w = new List<double>(); var h = new List<double>(); bool trunk = s.from[c[0]] < 0; for (int i = 0; i < c.Count; i++) { if (level > 0 && i > 0 && i < c.Count - 1 && (i & 1) == 1) continue; int k = c[i]; double q = s.thick[k]; if (i == 0 && !trunk) q = Math.Min(q, s.thick[c[1]] * 1.25); p.Add(s.at[k]); r.Add(q); o.Add(Math.Max(0.25, s.Open(s.at[k]))); w.Add(s.along[k] > 0 ? 0.02 + 0.022 * s.along[k] : 0); h.Add(s.limb[k] * 1.7); }
                double m = r[Math.Min(1, r.Count - 1)]; int sides = m > 0.06 ? 12 : m > 0.025 ? 8 : m > 0.011 ? 5 : 3; if (level > 0) sides = Math.Max(3, sides * (level == 1 ? 2 : 1) / 3 + 1); if (trunk) { p.Insert(0, p[0] - new V3(0, 0.06, 0)); r.Insert(0, r[0]); o.Insert(0, 0.5); w.Insert(0, 0); h.Insert(0, 0); } g.Limb(p, r, o, sides, trunk ? 0.75 : 0, seed, w, h);
            }
        }

        // ---- spruce ----
        static PlantMesh[] Spruce(uint seed)
        {
            var l = new PlantMesh[3]; for (int n = 0; n < 3; n++)
            {
                var d = new Dice(seed); double H = 4.75 * d.In(0.94, 1.08), R = 1.12 * d.In(0.93, 1.07), foot = 0.085; var g = new Grower { tall = H }; var a = new List<V3>(); var r = new List<double>(); var o = new List<double>(); double bx = d.Bell * 0.05, bz = d.Bell * 0.05; V3 Axis(double y) => new V3(bx * Math.Sin(y * 0.9), y, bz * Math.Sin(y * 0.8)); int seg = n == 0 ? 18 : 7; for (int i = 0; i <= seg; i++) { double y = -0.06 + (H * 0.985 + 0.06) * i / seg; a.Add(Axis(y)); r.Add(Math.Max(0.004, foot * Math.Pow(1 - Math.Max(0, y) / H, 0.85))); o.Add(0.3 + 0.4 * i / seg); } g.Limb(a, r, o, n == 0 ? 10 : n == 1 ? 6 : 4, 0.6, seed);
                var sprig = Sprites.Of("spruce"); var big = Sprites.Of("spruceBig"); double y0 = 0.34, turn = d.D * 6; int whorl = 0; while (y0 < H - 0.15)
                {
                    double f = (y0 - 0.34) / (H - 0.34), reach = R * Math.Pow(1 - f, 0.82) * d.In(0.86, 1.08) + 0.10; int m = f > 0.85 ? 4 : 6; turn += 0.9; for (int i = 0; i < m; i++)
                    {
                        double an = turn + i * Math.PI * 2 / m + d.Bell * 0.25, L = reach * d.In(0.80, 1.12), y = y0 + d.Bell * 0.06, rise = Mix(-0.24, 0.75, Math.Pow(f, 1.4)) + d.Bell * 0.08, sag = 0.28 * (1 - f); double c1 = d.D, c2 = d.D; var dir = new V3(Math.Cos(an), 0, Math.Sin(an)); var foot3 = Axis(y); V3 Spot(double t) => foot3 + dir * (L * t) + new V3(0, L * (rise * t - sag * t * t + 0.24 * (1 - f * 0.5) * t * t * t), 0); g.phase = whorl * 1.3 + i * 0.9; g.chance = c1;
                        if (n == 0 && L > 0.25) { var bp = new List<V3>(); var br = new List<double>(); var bo = new List<double>(); for (int q = 0; q <= 4; q++) { double t = q / 4.0 * 0.92; bp.Add(Spot(t)); br.Add(0.012 * (1 - t) * (0.6 + 0.4 * L) + 0.002); bo.Add(0.3 + 0.5 * t); } g.swing = 0; g.Limb(bp, br, bo, 4); }
                        double step = n == 0 ? 0.20 : n == 1 ? 0.34 : 2; int parts = Math.Max(1, (int)Math.Ceiling(L * 0.82 / step)); if (n == 2) { var at = Spot(0.02); var up = (Spot(0.95) - at).Normalized; Put(big[(int)(c1 * 9) % 2], at, up, L * 1.18, 0.95, c2, 1); continue; }
                        for (int q = 0; q < parts; q++)
                        {
                            double t = 0.12 + 0.70 * q / Math.Max(1, parts - 0.999), size = (n == 0 ? 0.40 : 0.56) * d.In(0.85, 1.15) * (0.72 + 0.28 * (1 - f)) * Math.Min(1, 0.5 + L); var at = Spot(t); var fwd = (Spot(Math.Min(1, t + 0.1)) - at).Normalized; var side = fwd.Cross(V3.Up).Normalized; double e1 = d.D, e2 = d.D, e3 = d.D; if (q == parts - 1) Put(sprig[(int)(e1 * 16) % 4], Spot(0.80), (Spot(1) - Spot(0.8)).Normalized, size * 0.95, 1, e2, n == 0 ? 2 : 1);
                            for (int z = -1; z <= 1; z += 2) { if (n == 1 && (z > 0) == ((q & 1) == 1)) continue; Put(sprig[(int)(e1 * 16 + z) & 3], at, (fwd * (0.75 + 0.3 * e3) + side * (z * (0.85 - 0.25 * t)) + new V3(0, -0.12 - 0.18 * e2, 0)).Normalized, size, t, e2, n == 0 ? 2 : 1); }
                        }
                        void Put(Sprites.Sprite sp, V3 at, V3 up, double size, double t, double e, int rows) { double open = Math.Max(0.26, Math.Pow(Math.Min(1, t * 1.02), 1.25) * (0.60 + 0.40 * f)), tip = Math.Min(1, open + 0.42); var outw = (dir * 0.8 + new V3(0, 0.55 + 0.4 * f, 0)).Normalized; g.swing = 0.012 + 0.02 * L * t; var face = (V3.Up + dir * 0.15 + new V3(e - 0.5, 0, 0.5 - e) * 0.7).Normalized; g.Card(sp, at, up, face, size, 0.35 + 0.4 * e, rows, open, 0.45, Grower.Leaf, outw, tip); }
                    }
                    y0 += (n == 2 ? 0.24 : 0.185) * (1 - 0.35 * f); whorl++;
                }
                for (int i = 0; i < 3; i++) { g.phase = i; g.swing = 0.02; double an = i * 1.05; g.Card(sprig[i], Axis(H - 0.36), V3.Up, new V3(Math.Cos(an), 0.1, Math.Sin(an)), 0.42, 0, 1, 0.9, 0.4, Grower.Leaf, null, 1); } l[n] = g.Done();
            }
            return l;
        }
        static double Mix(double a, double b, double t) => a + (b - a) * t;

        // ---- bushes ----
        static Skeleton Bush(ref Dice d, double wide, double high, double deep, int stems, int lights, int lobes)
        {
            var s = new Skeleton(); for (int i = 0; i < stems; i++) { double a = i * 2.4 + d.Bell, r = d.In(0.02, 0.10); var p = new V3(Math.Cos(a) * r, -0.02, Math.Sin(a) * r); int k = s.Add(p, -1); s.Add(p + new V3(Math.Cos(a) * 0.03, 0.09, Math.Sin(a) * 0.03), k); }
            s.lobes = new List<Skeleton.Lobe> { new Skeleton.Lobe(new V3(0, high * 0.52, 0), new V3(wide * 0.78, high * 0.44, deep * 0.78)) }; for (int i = 0; i < lobes; i++) { double a = i * 2.4 + d.Bell * 0.4, q = d.In(0.34, 0.46), f = d.D; s.lobes.Add(new Skeleton.Lobe(new V3(Math.Cos(a) * wide * (1 - q) * 0.92, high * (0.34 + 0.36 * f), Math.Sin(a) * deep * (1 - q) * 0.92), new V3(wide * q, high * q * 0.85, deep * q))); } s.Grow(ref d, lights, 0.055, 0.085, 0.10, 0.3); s.Smooth(1, stems * 2); s.Measure(0.0022, 0.013, 0); return s;
        }
        static PlantMesh[] Shrub(uint seed, int variant)
        {
            var d = new Dice(seed); const double card = 0.20; double W = 0.535 - card * 0.35; var s = Bush(ref d, W, 0.80, W * 0.9, 7, 460, 7); var l = new PlantMesh[3]; var sp = Sprites.Of("bush")[variant % 3 == 2 ? 3 : variant % 3]; var sp2 = Sprites.Of("bush")[variant % 3 == 2 ? 3 : 2]; for (int n = 0; n < 3; n++) { var e = new Dice(seed + 3); var g = new Grower { tall = 1.6 }; if (n < 2) Wood(g, s, n, seed); Foliage(g, s, ref e, n, 900, card, sp, sp2, new V3(0, 0.25, 0), 0); l[n] = g.Done(); } return l;
        }
        static void Foliage(Grower g, Skeleton s, ref Dice e, int n, int cards, double card, Sprites.Sprite one, Sprites.Sprite two, V3 middle, double hang)
        {
            var ends = new List<int>(); for (int i = 0; i < s.at.Count; i++) if (s.from[i] >= 0 && s.twigs[i] <= 3) ends.Add(i); double share = cards / (double)ends.Count * (n == 0 ? 1 : n == 1 ? 0.62 : 0.26), scale = n == 0 ? 1 : n == 1 ? 1.2 : 1.75; foreach (int i in ends) for (double left = share + e.D * 0.999; left >= 1; left--)
                { double r = e.D; var b1 = e.Ball; var b2 = e.Dir; double z = e.In(0.75, 1.2); g.chance = e.D; var at = s.at[i]; var way = (at - s.at[s.from[i]]).Normalized; var outw = s.Outward(at, middle); var up = (way * 0.4 + outw * 0.7 + b1 * 0.8 + new V3(0, 0.1 - hang, 0)).Normalized; g.phase = i * 0.37; g.swing = 0.004 + 0.012 * Math.Max(0, at.y); double c = card * z * scale; g.Card(r < 0.5 ? one : two, at - up * (c * (n == 0 ? 0.05 : 0.25)), up, (outw * 0.5 + new V3(0, 0.5, 0) + b2).Normalized, c, e.In(0.1, 0.7), n == 0 ? 2 : 1, s.Open(at) * Math.Min(1, 0.45 + at.y * 1.6), 1, Grower.Leaf, outw, Math.Min(1, s.Open(at + up * c * 0.8) * Math.Min(1, 0.5 + (at.y + up.y * c) * 1.6)), n == 0 ? (r < 0.5 ? 0.4 : -0.4) : 0); }
        }
        static PlantMesh[] Roses(uint seed)
        {
            var d = new Dice(seed); var s = Bush(ref d, 0.36, 0.80, 0.36, 6, 240, 5); var l = new PlantMesh[3]; var sp = Sprites.Of("rose"); var tops = new List<int>(); for (int i = 0; i < s.at.Count; i++) if (s.kids[i] == 0 && s.at[i].y > 0.26) tops.Add(i); tops.Sort((a, b) => (s.at[b].y * 1.3 + s.lobes[0].Out(s.at[b])).CompareTo(s.at[a].y * 1.3 + s.lobes[0].Out(s.at[a])));
            for (int n = 0; n < 3; n++)
            {
                var e = new Dice(seed + 3); var g = new Grower { tall = 1.6 }; if (n < 2) Wood(g, s, n, seed); Foliage(g, s, ref e, n, 400, 0.215, sp[0], sp[1 + (int)(seed % 2)], new V3(0, 0.25, 0), 0); var front = Sprites.Of("roseBloom"); var side = Sprites.Of("roseSide"); var bud = Sprites.Of("roseBud"); var used = new List<V3>(); foreach (int i in tops)
                {
                    var outw = s.Outward(s.at[i], new V3(0, 0.2, 0)); var look = (outw * 0.7 + new V3(0, 0.55, 0) + e.Ball * 0.35).Normalized; var at = s.at[i] + (outw + new V3(0, 0.6, 0)).Normalized * 0.155; double size = e.In(0.082, 0.112), t = e.D * 6; g.chance = e.D; bool near = false; foreach (var u in used) near |= (u - at).LengthSq < 0.0105; if (near || used.Count >= 27) continue; used.Add(at); g.phase = i * 0.37; g.swing = 0.004 + 0.012 * at.y; bool small = used.Count % 5 == 4;
                    if (small) { for (int q = 0; q < 2; q++) g.Card(bud[q], at - look * 0.05, look, new V3(Math.Cos(q * 1.57 + t), 0, Math.Sin(q * 1.57 + t)), 0.062, 0, 1, 0.9, 0.1, Grower.First); continue; }
                    g.Bloom(front[used.Count % 4], at, look, size, -0.52, t, 1, Grower.First, n == 0 ? 4 : 2); if (n == 0) { var x = look.Cross(V3.Up).Normalized; for (int q = 0; q < 3; q++) { double b = q * 1.047 + t; g.Card(side[q % 2], at - look * (size * 0.88), look, x * Math.Cos(b) + look.Cross(x) * Math.Sin(b), size * 0.86, 0, 1, 0.75, 0.1, Grower.First); } }
                }
                l[n] = g.Done();
            }
            return l;
        }

        // ---- flower bed ----
        static PlantMesh[] Bed(uint seed, int variant)
        {
            var l = new PlantMesh[2]; for (int n = 0; n < 2; n++)
            {
                var d = new Dice(seed); var g = new Grower { tall = 1.8 }; g.Mound(0.47, 0.075, seed); var used = new List<V3>(); string[] kinds = variant == 0 ? new[] { "marigold", "petunia", "daisy" } : variant == 1 ? new[] { "tulip", "petunia", "marigold" } : variant == 2 ? new[] { "daisy", "lavender", "petunia" } : new[] { "petunia", "marigold", "lavender" }; int tries = 0; while (used.Count < 46 && tries++ < 900)
                {
                    double a = d.D * 6.283, r = 0.42 * Math.Sqrt(d.D); var at = new V3(Math.Cos(a) * r, 0, Math.Sin(a) * r); bool near = false; foreach (var u in used) near |= (u - at).LengthSq < 0.0036; if (near) continue; used.Add(at); at.y = 0.072 * (1 - Math.Pow(r / 0.47, 3)); double zone = Noise.At(at.x * 4 + 9 + variant * 5, at.z * 4 + 9, 7) + (0.42 - r) * 0.5; int k = r < 0.17 ? 0 : zone > 0.52 ? 1 : 2; string kind = kinds[k]; bool first = k != 1; double colour = first ? (k == 2 && d.D < 0.35 ? Grower.Second : Grower.First) : Grower.Second, tall = (k == 0 ? 0.31 : k == 1 ? 0.21 : 0.17) * d.In(0.85, 1.15); g.phase = a * 3 + r * 9; g.swing = 0.006; g.chance = d.D; Plant(g, ref d, kind, at, tall, colour, n, r / 0.42);
                }
                l[n] = g.Done();
            }
            return l;
        }
        /// <summary>One small garden plant: a tuft of leaves with blossoms above.</summary>
        static void Plant(Grower g, ref Dice d, string kind, V3 at, double tall, double colour, int n, double rim)
        {
            var away = new V3(at.x, 0, at.z).Normalized; double turn = d.D * 6.28, dark = 0.38 + 0.3 * rim; var leaf = Sprites.Of(kind == "tulip" ? "stem" : kind == "lavender" ? "lavender" : "bedLeaf"); int cards = n == 0 ? 5 : 3; for (int i = 0; i < cards; i++) { double a = turn + i * 6.283 / cards; var side = new V3(Math.Cos(a), 0, Math.Sin(a)); var up = (V3.Up * (kind == "lavender" || kind == "tulip" ? 1.7 : 0.85) + side * 0.6 + away * (0.35 * rim)).Normalized; g.Card(leaf[(kind == "tulip" ? 1 : kind == "daisy" ? 2 : kind == "petunia" ? 1 : kind == "marigold" ? 0 : i) % leaf.Length], at - up * 0.012, up, (side + V3.Up * 0.4).Normalized, tall * d.In(0.75, 1.0), 0.5, n == 0 ? 2 : 1, dark, 0.6, kind == "lavender" ? colour : Grower.Leaf, (V3.Up + side * 0.7).Normalized, 1); }
            if (kind == "lavender") return; var bloom = Sprites.Of(kind); int m = kind == "tulip" ? 1 : d.To(3) + (kind == "daisy" ? 2 : 3); for (int i = 0; i < m; i++)
            {
                double a = turn + i * 2.4 + 0.5, s = kind == "tulip" ? 0 : tall * d.In(0.15, 0.55); var side = new V3(Math.Cos(a), 0, Math.Sin(a)); var top = at + side * s + new V3(0, tall * d.In(0.9, 1.12), 0) + away * (0.03 * rim); g.chance = d.D; if (kind == "tulip") { for (int q = 0; q < 3; q++) { double b = turn + q * 2.094; var f = new V3(Math.Cos(b), 0, Math.Sin(b)); g.Card(bloom[q % 2], top - new V3(0, 0.035, 0) + f * 0.017, (V3.Up + side * 0.15).Normalized, f, 0.082, 0.35, 2, 0.95, 0.2, colour, null, 1, -0.75); } /* three curved petals in a ring */ } else { double size = (kind == "marigold" ? 0.052 : kind == "daisy" ? 0.058 : 0.062) * d.In(0.85, 1.15); g.Bloom(bloom[i % bloom.Length], top, (V3.Up * 0.9 + side * 0.55 + away * 0.45).Normalized, size, kind == "marigold" ? -0.45 : 0.22, a, 1, colour, n == 0 ? 2 : 1); }
                if (n == 0 && kind != "tulip") Stalk(g, at + side * (s * 0.3), top, 0.0022, 0.45);
            }
        }
        /// <summary>A green stalk: two narrow strips of a stem picture.</summary>
        static void Stalk(Grower g, V3 a, V3 b, double r, double open) { var s = Sprites.Of("fruit")[0]; var up = b - a; double L = up.Length; for (int i = 0; i < 2; i++) { var q = s; q.w = 1; q.h = 1; g.Strip(q, a, up.Normalized, i == 0 ? new V3(1, 0, 0.2) : new V3(0.2, 0, 1), L, r, open); } }

        // ---- vegetables: the box with its earth stays the old model ----
        static PlantMesh[] Vegetables(uint seed, int grown)
        {
            var l = new PlantMesh[2]; double k = 0.22 + 0.78 * grown / 100.0; for (int n = 0; n < 2; n++)
            {
                var d = new Dice(seed); var g = new Grower { tall = 2 }; for (int row = 0; row < 3; row++) for (int i = 0; i < 9; i++)
                    {
                        var at = new V3(-0.80 + i * 0.2 + d.Bell * 0.025, 0.215, -0.27 + row * 0.27 + d.Bell * 0.02); double turn = d.D * 6.28; g.phase = i + row * 3; g.swing = 0.006 * k; g.chance = d.D; string kind = row == 0 ? "tomato" : row == 1 ? "lettuce" : "carrot"; if (row == 0 && (i & 1) == 1 && grown >= 50) continue; double tall = (row == 0 ? 0.44 : row == 1 ? 0.17 : 0.26) * k * d.In(0.85, 1.12); var sp = Sprites.Of(kind)[0];
                        int m = row == 0 ? (n == 0 ? 9 : 4) : row == 1 ? (n == 0 ? 11 : 6) : (n == 0 ? 6 : 3); for (int c = 0; c < m; c++)
                        {
                            double a = turn + c * 2.4, f = (double)c / m; var side = new V3(Math.Cos(a), 0, Math.Sin(a)); if (row == 1) g.Card(sp, at, (V3.Up * (0.35 + 1.5 * f) + side).Normalized, (V3.Up * 0.9 - side * (0.3 + f)).Normalized, tall * (1 - 0.35 * f), 0.5 - f, n == 0 ? 2 : 1, 0.5, 0.3, Grower.Leaf, (V3.Up + side * (0.8 - 0.6 * f)).Normalized, 1, 0.25);
                            else if (row == 2) g.Card(sp, at, (V3.Up * 1.6 + side * 0.7).Normalized, side, tall, 0.5, 2, 0.45, 0.8, Grower.Leaf, (V3.Up + side * 0.6).Normalized, 1); else g.Card(sp, at + new V3(0, tall * 0.75 * f, 0), (V3.Up * 0.5 + side).Normalized, (V3.Up + side * 0.2).Normalized, tall * 0.55, 0.7, n == 0 ? 2 : 1, 0.45 + 0.4 * f, 0.6, Grower.Leaf, (V3.Up * 0.8 + side).Normalized, 1);
                        }
                        if (row == 0) { g.Strip(Sprites.Of("fruit")[0], at, V3.Up, new V3(1, 0, 0), tall * 1.05, 0.005, 0.5); g.Strip(Sprites.Of("fruit")[0], at, V3.Up, new V3(0, 0, 1), tall * 1.05, 0.005, 0.5); if (grown >= 75) for (int c = 0; c < (grown >= 100 ? 6 : 3); c++) { double a = turn + c * 1.9, f = 0.3 + 0.1 * c; g.chance = d.D; g.Fruit(Sprites.Of("fruit")[0], at + new V3(Math.Cos(a) * 0.065, tall * f, Math.Sin(a) * 0.065), grown >= 100 ? 0.029 : 0.02, c % 4 == 3 || grown < 100 ? Grower.Second : Grower.First, 0.85, n == 0 ? 8 : 5, n == 0 ? 5 : 3); } }
                    }
                l[n] = g.Done();
            }
            return l;
        }

        // ---- indoor plants: the pots stay the old models ----
        static PlantMesh[] Palm(uint seed)
        {
            var l = new PlantMesh[2]; for (int n = 0; n < 2; n++)
            {
                var d = new Dice(seed); var g = new Grower { tall = 6 }; var sp = Sprites.Of("palm")[0]; for (int s = 0; s < 3; s++)
                {
                    double a0 = s * 2.1, high = s == 0 ? 0.78 : s == 1 ? 0.58 : 0.42; var foot = new V3(Math.Cos(a0) * 0.045, 0.27, Math.Sin(a0) * 0.045); var top = foot + new V3(Math.Cos(a0) * 0.05, high - 0.2, Math.Sin(a0) * 0.05); g.Limb(new[] { foot, foot + (top - foot) * 0.5 + new V3(0.008, 0, 0), top }, new[] { 0.021, 0.017, 0.013 }, new[] { 0.5, 0.7, 0.6 }, n == 0 ? 8 : 5); int m = s == 0 ? 11 : 8; for (int i = 0; i < m; i++)
                    { double f = (double)i / m, a = i * 2.4 + a0; var side = new V3(Math.Cos(a), 0, Math.Sin(a)); g.chance = d.D; g.phase = i; g.swing = 0.004; double size = d.In(0.42, 0.56) * (s == 0 ? 1 : 0.88); var up = (V3.Up * (0.5 + 2.0 * f) + side).Normalized; g.Card(sp, top + V3.Up * (0.03 * f), up, (V3.Up - side * (0.5 + 1.4 * f)).Normalized, size, 1.35 - 0.7 * f, n == 0 ? 6 : 3, 0.6, 0.25, Grower.Leaf, null, 1, 0.22); }
                }
                l[n] = g.Done();
            }
            return l;
        }
        static PlantMesh[] Pot(uint seed)
        {
            var l = new PlantMesh[2]; for (int n = 0; n < 2; n++) { var d = new Dice(seed); var g = new Grower { tall = 6 }; var sp = Sprites.Of("ficus"); for (int i = 0; i < 22; i++) { double f = i / 22.0, a = i * 2.39996; var side = new V3(Math.Cos(a), 0, Math.Sin(a)); double size = d.In(0.15, 0.205) * (1.1 - 0.35 * f), y = 0.18 + 0.20 * f; g.chance = d.D; g.phase = i; g.swing = 0.002; var up = (V3.Up * (0.35 + 1.6 * f) + side).Normalized; var foot = new V3(0, y - 0.03, 0) + side * 0.012; var at = foot + up * d.In(0.04, 0.09); Stalk(g, foot, at, 0.003, 0.5); g.Card(sp[0], at, up, (V3.Up - side * (0.2 + f)).Normalized, size, 0.9 - 0.5 * f, n == 0 ? 5 : 2, 0.55 + 0.3 * f, 0.15, Grower.Leaf, null, 1, 0.12); } Stalk(g, new V3(0, 0.15, 0), new V3(0, 0.38, 0), 0.007, 0.4); l[n] = g.Done(); } return l;
        }
        static PlantMesh[] Trailing(uint seed)
        {
            var l = new PlantMesh[2]; for (int n = 0; n < 2; n++)
            {
                var d = new Dice(seed); var g = new Grower { tall = 9 }; var sp = Sprites.Of("ivy")[0]; var one = Sprites.Of("ficus")[1]; for (int v = 0; v < 13; v++)
                {
                    double a = 0.1 + v * 0.47 + d.Bell * 0.2; var side = new V3(Math.Cos(a), 0, Math.Abs(Math.Sin(a)) * 0.7 + 0.05).Normalized; double L = d.In(0.25, 0.72) * (v % 3 == 0 ? 1 : 0.7); var p = new V3(0, 1.915, -0.32) + side * 0.05; int m = (int)(L / 0.055); var vel = (side + V3.Up * 0.8).Normalized; g.phase = v; for (int i = 0; i < m; i++) { vel = (vel + new V3(0, -0.42, 0) + d.Ball * 0.18).Normalized; if (Math.Abs(p.x) > 0.23) vel.x *= 0.3; if (p.z < -0.44) vel.z = Math.Abs(vel.z); var q = p + vel * 0.05; if (n == 0) Stalk(g, p, q, 0.0018, 0.6); g.chance = d.D; g.swing = 0.003 * i / m; double s = (i & 1) == 0 ? 1 : -1; var o = (vel.Cross(side) * s + side * 0.6 + new V3(0, -0.35, 0)).Normalized; g.Card(one, q, o, (side + V3.Up * 0.5).Normalized, d.In(0.055, 0.085), 0.5, n == 0 ? 2 : 1, 0.75, 0.2, Grower.Leaf, null, 1, 0.15); p = q; }
                }
                for (int i = 0; i < 9; i++) { double a = i * 0.7; var side = new V3(Math.Cos(a), 0, Math.Sin(a) * 0.8); g.chance = d.D; g.swing = 0; g.Card(sp, new V3(0, 1.89, -0.32), (V3.Up * 1.1 + side).Normalized, (V3.Up + side * 0.3).Normalized, 0.17, 0.6, 2, 0.5, 0.2, Grower.Leaf, (V3.Up + side * 0.5).Normalized, 1); } l[n] = g.Done();
            }
            return l;
        }
    }
}
