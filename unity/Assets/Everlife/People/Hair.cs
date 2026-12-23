using System;
using System.Collections.Generic;
using Everlife.Core;
using Everlife.Geometry;

namespace Everlife.People
{
    /// <summary>
    /// The game's own hairdos (hair.ts): a base that lies on the scalp and many soft, overlapping locks that follow the shape of the head,
    /// so they never come off it; length only stretches the hanging ends.
    ///
    /// Material: always "haj" (see SHADERS-hair.md; one shared material for all hair and moustaches).
    /// UV: x picks a column of the hair picture (eight columns), y runs from root (0) to tip (1).
    /// Extra: "color" (3) linear vertex colour (hair colour, highlights and shading are all in it), "si"/"sw" (4) bone numbers and weights (0..1).
    ///
    /// Files: Hair.cs (styles), Hair.Real.cs (the finer hair of the realistic look; everything behind "if (real)"), Hair.Strands.cs (locks), Hair.Updo.cs (buns, braids, fringes, moustache), Hair.HeadMap.cs (surface of the head).
    /// Safe to call from any thread after People/Db data are loaded; call Prepare() once on the main thread first, because Db and PeopleData themselves have no locks.
    /// </summary>
    public static partial class HairMaker
    {
        public const string Material = "haj";

        /// <summary>One row of HAIRS (looks.ts "HairShape").</summary>
        sealed class Cut
        {
            public string flow, band; public double part, dens, w, vol, l, sides, slope, layer, curl, end, lift, mess, loose, air; public int rows; public double? y, bulge, tip, g, half; public double[] wave, frame; public bool sync, sweep; public HairTie tie;
        }
        sealed class Row { public string id; public Cut s; }
        sealed class Tables { public List<Row> HAIRS; }
        static readonly object gate = new object(); static volatile Dictionary<string, Cut> cuts; static readonly Stack<Builder> idle = new Stack<Builder>();

        static Dictionary<string, Cut> Cuts()
        {
            var c = cuts; if (c != null) return c; lock (gate) { if (cuts != null) return cuts; c = new Dictionary<string, Cut>(StringComparer.Ordinal); foreach (var r in Db.More<Tables>().HAIRS) c[r.id] = r.s; return cuts = c; }
        }
        static Cut CutOf(string style) => style != null && Cuts().TryGetValue(style, out var c) ? c : null;
        /// <summary>Loads the shared tables (styles, where the head is sampled). Optional; the first hairdo does it otherwise.</summary>
        public static void Prepare() { Cuts(); HeadMap.Rays.Get(); }
        static Builder Take() { lock (idle) if (idle.Count > 0) return idle.Pop(); return new Builder(); }
        /// <summary>Two builders keep their arrays for the next person; more are left to the garbage collector.</summary>
        static void Give(Builder b) { lock (idle) if (idle.Count < 2) idle.Push(b); }
        /// <summary>Frees the working memory kept between hairdos (2 MB each at first, up to about 18 MB after the thickest styles).</summary>
        public static void Release() { lock (idle) idle.Clear(); }

        /// <summary>The whole hairdo in one mesh; null for bald and clipped heads. detail: 1 = full, the browser game uses 0.68 for distant people.</summary>
        public static MeshData Build(Appearance a, BodyShape S, double detail = 1, HeadMap map = null)
        {
            var st = CutOf(a.hair.style); if (st == null && !(Real && a.hair.style == "nullas")) return null; var b = Take(); try { return st == null ? b.Clipped(a.hair, S, detail, map ?? new HeadMap(S)) : b.Hairdo(a.hair, st, S, detail, map ?? new HeadMap(S)); } finally { Give(b); }
        }
        /// <summary>A moustache of soft locks. Q: the points that mark its place on the shaped face (the fitted "szakall_bajusz" piece).</summary>
        public static MeshData Moustache(BodyShape S, float[] Q, string color) { var b = Take(); try { return b.Moustache(S, Q, color, new HeadMap(S)); } finally { Give(b); } }

        sealed partial class Builder
        {
            Cut st; Rand R; bool melir; double px, O, lenK; V3 crown; bool tied, two; V3 tie0, tie1;
            double J0(double v) => (R.Next() - 0.5) * 2 * v;
            bool Hi() => melir && R.Next() < 0.55;
            V3 Near(in V3 p) => two && !(p.x >= 0) ? tie1 : tie0;

            V3 Flow(in Grow o, in V3 p, in V3 root)
            {
                switch (o.Comb)
                {
                    case Comb.Fixed: return o.Dir;
                    case Comb.Style: return StyleComb(p, root);
                    case Comb.Mess: return Nor(StyleComb(p, root) + o.Dir);
                    case Comb.Tie: return Nor(o.Dir - p);
                    case Comb.TieShaky: { V3 d = Nor(o.Dir - p); d.x += J0(0.05); return Nor(d); }
                    case Comb.Parting: { double s = o.A, u = o.B, w = Math.Abs(p.x - mid.x) / (0.075 * k); return Nor(s * Lerp(1, 0.55, Smooth(0.6, 1, u)), 0.25 * (1 - w), Lerp(0.12, -0.9, u) - (u < 0.45 ? Smooth(0.5, 1, w) * 0.8 : 0)); }
                    case Comb.Frame: { double w = Smooth(0.35, 1, Math.Abs(p.x - mid.x) / o.B); return Nor(o.A * Lerp(1.1, 0.12, w), Lerp(0.1, -1, w), Lerp(0.55, -0.12, w)); }
                    case Comb.SideBang: return Nor(o.A, -0.12 - Smooth(0.02, 0.07, Math.Abs(p.x)) * 0.9, 0.42);
                    case Comb.Curtain: return Nor(o.A * Lerp(0.75, 1.5, Smooth(o.B + 0.05 * k, o.B, p.y)), 0, 0.75);
                    default: return Nor(o.A, 0, 0.75 - 2 * Math.Max(0, p.z - cz - 0.075 * k));
                }
            }
            V3 FromCrown(in V3 p) => Nor(p.x - crown.x, p.y - crown.y - 0.05, p.z - crown.z);
            /// <summary>The combing direction of the style at p, for a lock that starts at r.</summary>
            V3 StyleComb(in V3 p, in V3 r)
            {
                switch (st.flow)
                {
                    case "valaszt":
                        {
                            if (r.z > cz - 0.015 * k) { double s = r.x >= px ? 1 : -1, wx = Js.Clamp(Math.Abs(p.x - mid.x - px) / (0.07 * k)); return Nor(s * Lerp(1, 0.25, wx), Lerp(0.12, -1, wx * wx), Lerp(st.sweep ? 0.35 : 0.05, -0.28, wx)); }
                            return Nor(p.x - crown.x - (p.x - mid.x) * 0.55 * Smooth(0, -0.05 * k, p.z - cz), p.y - crown.y, p.z - crown.z);
                        }
                    case "hatra": return new V3(0, -0.05, -1);
                    case "fel": return r.z > cz ? new V3(0.1, 0.35, -1) : new V3(0, -0.4, -1);
                    case "elore": return r.z > crown.z + 0.012 * k && r.y > cy + 0.05 * k ? Nor(p.x * 3, 0, 1) : r.z > cz ? new V3(0, -0.8, 0.35) : FromCrown(p);
                    case "oldalra": { double s = st.part >= 0 ? -1 : 1; return r.y > cy + 0.045 * k && r.z > crown.z ? new V3(r.x * s < px * s ? -s * 0.9 : s, 0, 0.12) : FromCrown(p); }
                    default: return Nor(p - mid); // korben
                }
            }

            public MeshData Hairdo(Hair h, Cut cut, BodyShape S, double detail, HeadMap map)
            {
                st = cut; tied = st.tie != null; two = tied && st.tie.two; Begin(map, S, tied); if (Real) StartReal(detail); R = new Rand(Js.HashStr(h.style)); lenK = h.length; double vol = Js.Clamp(h.volume, -1, 1); c1 = Lin(h.color); melir = h.mode == "melir"; bool hang = st.y != null, crop = !tied && !hang && st.flow != "korben";
                if (melir || h.mode == "ombre") { c2 = Lin(h.color2); paint = melir ? Paint.Melir : Paint.Ombre; byLength = tied || !hang; omTop = M.Top - 0.1 * k; omLow = Math.Max(cy - 0.45 * k, cy - 0.16 * k - 0.1); }
                double air = 1 + st.air; O = (0.0065 + st.vol * 0.001) * (1 + (vol > 0 ? vol * 1.9 : vol * 0.62)) * k; crown = M.At(0.42, Math.PI); px = st.part * 0.045 * k; bool half = st.half != null; double halfY = st.half ?? 0, sy = st.y ?? 0;
                Cap(O * (tied ? 0.45 : !hang ? 0.5 : 0.62), st.flow == "hatra" || st.flow == "fel" ? 0.8 : 0.4, crop ? 0.84 : 0.74, crop ? 0.02 : tied ? -0.06 : 0.005);
                if (tied) { double az = st.tie.az ?? Math.PI; tie0 = M.At(st.tie.th, az, 0.012 * k); if (two) tie1 = M.At(st.tie.th, -az, 0.012 * k); }
                var std = LockO.Std; std.bulge = st.bulge ?? 0.2; std.tip = st.tip ?? 0.5; double wave = 0, waveLen = 0; if (st.wave != null) { wave = st.wave[0]; waveLen = st.wave[1]; }
                double shorter = lenK * (lenK > 0 ? 0.26 : 0.55 * Math.Max(0.02, sy - 0.06)) * k;

                // roots on the scalp, row by row
                int rows = (int)Js.Round(st.rows * (crop ? 1.45 : 1)); double dens = st.dens * detail * (crop ? 1.12 : 1), last = Math.Max(1, rows - 1);
                for (int r = 0; r < rows; r++)
                {
                    double u = rows == 1 ? 0.8 : Lerp(tied ? 0.985 : 0.9, 0.1, (double)r / (rows - 1)); int cnt = (int)Math.Max(5, Js.Round(Math.Sin(u * 1.7 + 0.12) * dens * (tied && r == 0 ? 1.7 : 1)));
                    for (int q = 0; q < cnt; q++)
                    {
                        double az = (q + 0.5 + J0(0.32) + r % 2 * 0.5) / cnt * Math.PI * 2, line = M.Hairline(az), th = Js.Clamp(u + J0(tied ? (r > 0 ? 0.05 : 0.02) : 0.035), 0.05, tied ? 1.01 : 0.97) * line, front = Math.Cos(az); V3 root = M.At(th, az, 0.0006); bool side = th > 0.95 && Math.Abs(Math.Sin(az)) > 0.45 || th > 1.35;
                        double ph = R.Next() * 6.28 * (st.sync ? 0.12 : 1), off = O * Lerp(0.75, 1.5, r / last) * (0.9 + R.Next() * 0.25), wd = st.w * k * (0.85 + R.Next() * 0.35), shade = Lerp(0.8, 1, r / last) * (0.93 + R.Next() * 0.1); var opt = std; opt.shade = shade; opt.hi = Hi(); R.Next();
                        if (tied && !(half && root.y < cy + (halfY + R.Next() * 0.022 + (Math.Cos(az) < -0.2 ? R.Next() * 0.04 : 0)) * k))
                        { // gathered into the tie
                            V3 T = Near(root); double D = Dist(T, root); var g = Grow.New(Comb.Tie, off * 0.8); g.Dir = T; g.Long(D * 1.45); g.G = st.loose * 0.12; g.Face = true; g.Stiff = 0.35; g.Step = Math.Max(0.012, D / 11 / k); var P = Growing(root, g);
                            int e = 1; while (e < P.n && Dist(P.p[e], T) > 0.018 * k) e++; P.n = Math.Min(P.n, e + 1); if (P.n < 3) continue; bool edge = th > 0.8 * line;
                            if (edge) for (int i = 0; i < P.n; i++) { double s = (double)i / (P.n - 1), d = M.Dist(P.p[i], out V3 n); P.p[i] = Mad(P.p[i], n, (0.0012 * k - d) * (1 - Smooth(0, 0.3, s))); }
                            P.Reverse(); opt.tip = edge ? 0.6 : 0.85; opt.root = 0.6; Tuft(P, wd, opt, 0.6); continue;
                        }
                        if (side && st.sides != 0)
                        {
                            if (st.sides < 0.03) continue; double uu = th / (line + 0.035), bs = O * 0.55 * (1 - Smooth(0.72, 1, uu)) + 0.0014 * k; var g = Grow.New(Comb.Fixed, 0.0042 * k * Lerp(1.1, 0.7, Smooth(0.62, 1, uu))); g.Base = bs; g.Long(st.sides * k * (1 + lenK * 0.35) * 1.15); g.Dir = new V3(0, -1, -0.35); g.G = 0.4; g.Step = 0.007; g.Face = true;
                            var P = Growing(M.At(th, az, bs), g); double mx = 0.02 + 0.05 * R.Next() + 0.08 * Smooth(0.035, 0.06, st.sides * (1 + lenK * 0.35)); while (P.n > 3 && Under(P.p[P.n - 1]) > mx) P.n--;
                            opt.tip = 0.6; opt.bulge = 0.1; opt.root = 0.7; opt.kind = Kind.Tomott; Lock(P, wd * 0.9, opt); continue;
                        }
                        if (hang)
                        { // hanging hair: reaches a common lower line
                            double hem = cy - sy * k + st.slope * front * k + (st.layer != 0 ? st.layer * k * ((double)r / rows) : 0), Y = Math.Min(cy - 0.03 * k, hem - shorter) + J0(0.007) * k; var g = Grow.New(Comb.Style, off); g.Down(Y); g.Grav(0.015 * k, 0.1 * k, 0.94); g.Wave = wave; g.WaveLen = waveLen; g.Curl = st.curl; g.End = st.end; g.Ph = ph;
                            if (half && front > 0) opt.root = 0.12; Tuft(Growing(root, g), wd, opt, air); continue;
                        }
                        {
                            double topL = Lerp(st.l * (crop ? 0.9 : 0.75), st.l, Smooth(-0.3, 0.8, front)) * k * (1 + lenK * 0.55) * (st.flow == "korben" ? Lerp(1, 0.5, Smooth(1.25, 1.95, th)) : 1); var g = Grow.New(Comb.Style, crop ? Math.Max(off, O * 0.95 + 0.0022 * k) : off); g.Long(topL); g.Lift = st.lift * k * Smooth(-0.1, 0.7, front) * (1 + vol * 0.4);
                            if (st.mess != 0) { g.Comb = Comb.Mess; g.Dir = new V3(Math.Sin(ph) * st.mess, Math.Cos(ph * 1.7) * st.mess * 0.6, Math.Sin(ph * 2.3) * st.mess); }
                            g.G = st.g ?? 0.12; g.Wave = wave; g.WaveLen = waveLen; g.Curl = st.curl; g.Ph = ph; g.Face = true; g.Step = 0.0105; g.Stiff = 0.6; Tuft(Growing(root, g), wd, opt, air);
                        }
                    }
                }
                // upper locks along the parting: they make the line clean
                if (st.flow == "valaszt" && !tied && (!half || halfY == 0) && hang) for (int s = -1; s <= 1; s += 2)
                    {
                        int n = (int)Js.Round(11 * detail) + 1; for (int i = 0; i < n; i++)
                        {
                            double u = (i + (i > 0 ? 0.3 + J0(0.2) : 0.42)) / n, zz = Lerp(0.95, -0.36, u), th = Math.Abs(zz) * (zz > 0 ? M.Hairline(0) : 1); V3 q0 = M.At(th, zz > 0 ? 0 : Math.PI); q0.x += px * Math.Min(1, th / 0.35) + s * 0.0015 * k; double d = M.Dist(q0, out V3 nn); V3 root = Mad(q0, nn, O * 0.6 * Smooth(0, 0.35, u) + 0.002 * k - d);
                            double Y = Math.Min(cy - 0.03 * k, cy - sy * k + st.slope * Lerp(1, -1, u) * k + st.layer * k * R.Next() - shorter) + J0(0.008) * k; var g = Grow.New(Comb.Parting, O * Lerp(1.05, 1.75, Smooth(0, 0.3, u))); g.Down(Y); g.A = s; g.B = u; g.Grav(0.05 * k, 0.13 * k, 0.94); g.Wave = wave; g.WaveLen = waveLen; g.Curl = st.curl; g.End = st.end; g.Ph = st.sync ? i * 0.25 : R.Next() * 6.28;
                            var P = Growing(root, g); var o = std; o.root = i < 2 ? 0.15 : 0.4; o.hi = Hi(); Tuft(P, st.w * 0.95 * k, o, air);
                        }
                    }
                if (real) Downy();
                // clipped sides
                if (st.sides != 0 && st.sides < 0.03)
                {
                    int n = (int)Js.Round(620 * detail); const double gold = 2.39996; for (int i = 0; i < n; i++)
                    {
                        double az = i * gold + J0(0.05), u = 0.5 + 0.5 * Math.Sqrt((i + 0.5) / n), th = u * M.Hairline(az); if (!(th > 0.82 && Math.Abs(Math.Sin(az)) > 0.42 || th > 1.2)) continue; V3 root = M.At(th, az, 0.0004);
                        double up = 1 - Smooth(0.8, 2.1, th); var g = Grow.New(Comb.Fixed, Lerp(0.0012, O / k * 0.75, up * up) * k); g.Long(Lerp(st.sides * 0.45, st.sides * 1.3, up) * k * (1 + lenK * 0.35)); g.Dir = Nor(0, -1, Math.Abs(az % 6.283 - 3.14) < 1.4 ? -0.2 : -0.55); g.G = 0.2; g.Step = 0.0045; g.Face = true;
                        var P = Growing(root, g); LockO o = default; o.kind = i % 3 != 0 ? Kind.Kozepes : Kind.Tomott; o.bulge = 0.05; o.tip = 0.8; o.root = 0.9; o.v1 = 1; o.shade = 0.74 + R.Next() * 0.16; o.hi = Hi(); Lock(P, 0.0135 * k, o);
                    }
                }
                // soft hairline. Combed-back hair: many thin hairs on the forehead line, sparser and sparser, so it has no sharp edge
                if (tied)
                {
                    int n = (int)Js.Round(330 * detail); for (int i = 0; i < n; i++)
                    {
                        double az = (i + J0(0.5)) / n * Math.PI * 2; V3 root = M.At(M.Hairline(az) * (1.03 - 0.13 * Math.Pow(R.Next(), 0.62)), az, 0.0009); if (half && root.y < cy + halfY * k) continue; var g = Grow.New(Comb.TieShaky, 0.0028 * k); g.Dir = Near(root); g.Long((0.045 + R.Next() * 0.035) * k); g.Face = true; g.Step = 0.006; g.Stiff = 0.3;
                        var P = Growing(root, g); P.Reverse(); LockO o = default; double w = (0.007 + R.Next() * 0.006) * k; o.kind = R.Next() < 0.7 ? Kind.Szal : Kind.Ritkas; o.bulge = 0.05; o.tip = 0.45; o.root = 0.8; o.shade = 1.02; o.v1 = 1; o.hi = Hi(); Lock(P, w, o);
                    }
                }
                if (st.flow != "korben")
                { // short, thin hairs along forehead, temples and nape
                    int n = (int)Js.Round(120 * detail); bool parted = st.flow == "valaszt" || st.flow == "oldalra"; for (int i = 0; i < n; i++)
                    {
                        double az = (i + J0(0.4)) / n * Math.PI * 2, ca = Math.Cos(az); V3 root = M.At(M.Hairline(az) * (0.975 + J0(0.045)), az, 0.0004); if (tied && !(half && root.y < cy + halfY * k)) continue; bool fix = parted && ca > 0.3;
                        var g = Grow.New(fix ? Comb.Fixed : Comb.Style, 0.0035 * k); if (fix) g.Dir = Nor((root.x >= px ? 1 : -1) * 0.75, 0.25, -1); g.Long((0.03 + R.Next() * 0.025) * k * (st.sides != 0 && ca < 0.55 ? 0.35 : 1)); g.G = 0.15; g.Face = true; g.Step = 0.006; g.Stiff = 0.4;
                        var P = Growing(root, g); LockO o = default; o.kind = st.flow == "elore" ? Kind.Kozepes : R.Next() < 0.75 ? Kind.Ritkas : Kind.Szal; o.bulge = 0.08; o.tip = 0.7; o.root = 0.9; o.shade = 0.9; o.v1 = 1; o.hi = Hi(); Lock(P, 0.017 * k, o);
                    }
                }
                if (st.frame != null) for (int s = -1; s <= 1; s += 2) Framing(st.frame[0], st.frame[1], (int)st.frame[2], st.frame[3], O, px, lenK, s);
                if (st.band != null)
                {
                    work.Clear(); for (int i = 0; i <= 28; i++) { double t = i / 28.0 * 2 - 1, th = Math.Abs(t) * 1.55, z = 0.32 * (1 - Math.Abs(t) * Math.Abs(t)); work.Add(M.At(Math.Max(0.02, Js.Hypot(th, z)), Math.Atan2(Math.Sin((t < 0 ? -1 : 1) * Math.PI / 2) * th, z), O * 1.6 + 0.004 * k)); }
                    double r = 0.0065 * k; Tube(work, _ => r, 1, false, Lin(st.band));
                }
                if (tied) { TieUp(tie0, detail, vol, two ? Math.Sign(tie0.x) : 0, wave, waveLen); if (two) TieUp(tie1, detail, vol, Math.Sign(tie1.x), wave, waveLen); }
                Bangs(h); var mesh = real ? FinishReal() : Finish(); M = null; st = null; return mesh;
            }
            /// <summary>How far below the hairline a point is.</summary>
            double Under(in V3 p) { V3 d = p - mid; return Math.Acos(Js.Clamp(d.y / d.Length, -1, 1)) - M.Hairline(Math.Atan2(d.x, d.z)); }
        }
    }
}
