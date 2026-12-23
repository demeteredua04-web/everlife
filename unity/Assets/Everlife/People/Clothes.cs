using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Everlife.Core;

namespace Everlife.People
{
    // Which pieces belong to which garment, which layer is on top, and what each layer hides (src/render/people/clothes.ts).
    // Nobody is ever shown undressed: Dress always adds underwear or a bottom layer, whatever is in the outfit.

    /// <summary>Something worn. A larger rank is further out.</summary>
    public abstract class Worn { public string id; public string[] colors; public double rank; /// <summary>Name for the shared tables; female: which body it is for.</summary>
        internal abstract string Key(bool female); public string Color(int i) => i < colors.Length ? colors[i] : null; }
    /// <summary>A ready-made garment fitted to the body.</summary>
    public sealed class Wear : Worn { public PieceRef piece; public int order; public double puff; public bool shoe; internal override string Key(bool female) => piece.k; }
    /// <summary>A garment made from the body's own helper surface with a cutting line; sew: sewn from a description.</summary>
    public sealed class Tight : Worn
    {
        /// <summary>Positive where there is cloth; base body, decimetres.</summary>
        public Func<double, double, double, double> cut; public double puff, sheer; public string tex, pat; public SewnPart sew; public bool trim; internal override string Key(bool female) => id + (female ? "true" : "false");
    }
    public sealed class SkirtWear : Worn { public SkirtPart part; public string pat; internal override string Key(bool female) => id; }
    /// <summary>Buttons, belts, collars… of a sewn garment.</summary>
    public sealed class TrimWear { public string id, pat; public string[] colors; public List<string> kinds; }
    public sealed class Dressed { public List<Wear> wears = new List<Wear>(); public List<Tight> tights = new List<Tight>(), trims = new List<Tight>(); public List<SkirtWear> skirts = new List<SkirtWear>(); public List<TrimWear> extras = new List<TrimWear>(); }
    /// <summary>hide: covered for certain, left out; tuck: 1 near, 2 under an outer layer; inner: over an inner layer.</summary>
    public sealed class Mask { public byte[] hide, tuck, inner; }

    public static class Clothes
    {
        static double Sm(double a, double b, double t) => Num.Sm(a, b, t);
        // places are on the drawing of the base body, in decimetres (y: sole -8.3 … top of the head 8.4)
        static double Leg(double rise, double x, double y) => y - (-0.95 + rise * Sm(0.25, 1.75, Math.Abs(x)));
        static double Side(double a, double y, double w) => y < 3.1 ? 2.35 - a : w - 0.3 * Sm(3.4, 5.2, y) - a;
        static Tight Sock(double top) => new Tight { cut = (x, y, z) => top - y, puff = 0.0016, tex = "pulover_x0" };
        /// <summary>The simple tight garments; null if this is not one.</summary>
        static Tight Simple(string id, bool f)
        {
            switch (id)
            {
                case "alul": return new Tight { cut = (x, y, z) => Math.Min(Leg(0.55, x, y), 0.95 - y), puff = 0.0012 };
                case "mellresz": return new Tight { cut = (x, y, z) => { double a = Math.Abs(x); return Math.Min(Math.Min(y - 2.3, (z > 0.1 ? 4.42 : 4.0) + 0.25 * Sm(0.4, 1.1, a) - y), Side(a, y, 1.7)); }, puff = 0.0012 };
                case "furdoruha":
                    if (f) return new Tight { cut = (x, y, z) => { double a = Math.Abs(x), neck = z > 0.1 ? 4.35 + 1.4 * Sm(0.5, 0.95, a) : 3.6 + 2.2 * Sm(0.45, 0.95, a); return Math.Min(Math.Min(Leg(0.8, x, y), neck - y), Side(a, y, 1.5)); }, puff = 0.0025 };
                    return new Tight { cut = (x, y, z) => Math.Min(y + 2.35, 1.35 - y), puff = 0.006 };
                case "triko": return new Tight { cut = (x, y, z) => { double a = Math.Abs(x), neck = z > 0.1 ? 4.5 + 1.5 * Math.Pow(Math.Min(1.1, a / 1.02), 2.2) : 4.95 + 1.0 * Math.Pow(Math.Min(1.1, a / 1.02), 2.2); return Math.Min(Math.Min(y - 0.1, neck - y), Side(a, y, 1.62)); }, puff = 0.004, tex = "betortpolo_x0" };
                case "testhezallo": return new Tight { cut = (x, y, z) => { double a = Math.Abs(x), neck = 5.45 + 0.3 * Sm(0.45, -0.35, z) + 0.8 * Sm(0.3, 0.85, a) - y; return Math.Min(Math.Min(a > 2.3 && y > -1 ? 9 : y - 0.05, neck + 4 * Sm(0.9, 1.25, a)), 5.35 - a); }, puff = 0.0018, tex = "betortpolo_x0" };
                case "bokazokni": return Sock(-7.05);
                case "zokni": return Sock(-6.1);
                case "terdzokni": return Sock(-3.75);
                case "derek": return new Tight { cut = (x, y, z) => Math.Min(Math.Min(y - 0.05, 2.6 - y), 2.2 - Math.Abs(x)), puff = 0.0008, tex = "betortpolo_x0" };
                case "harisnya": return new Tight { cut = (x, y, z) => 0.95 - y, puff = 0.0014 };
            }
            return null;
        }
        static Tight Simple(string id, bool f, string[] colors, double rank, string part = null) { var t = Simple(part ?? id, f); if (t != null) { t.id = id; t.colors = colors; t.rank = rank; } return t; }
        static double RankOf(string slot) => slot == "egybe" ? 5 : slot == "felso" ? 6 : slot == "cipo" ? 3 : 4;
        static readonly HashSet<string>
            /// Tops tucked into trousers or skirts.
            Tuck = new HashSet<string> { "betortpolo", "testhezallo", "triko", "pantosfelso", "korset" }, Coat = new HashSet<string> { "zako", "ketsoros", "szmoking", "kabat" },
            /// High footwear: tight trousers go inside these.
            Boots = new HashSet<string> { "csizma", "gumicsizma", "bokacsizma", "bakancs" }, Wide = new HashSet<string> { "buggyos", "szovet", "melegito", "pizsama" },
            FittedSkirts = new HashSet<string> { "szoknya", "fodros", "lepcsos", "ceruza", "hosszuszoknya", "lepcsoshosszu", "ruha", "fodrosruha", "miniruha", "lepcsosruha", "pantosruha", "midiruha", "egyszeruruha", "valltalan", "tunika", "estelyi", "kontos", "kosztum" };
        /// <summary>Does this garment have a skirt (arms are held further away)?</summary>
        public static bool HasSkirt(string id) { if (FittedSkirts.Contains(id)) return true; var s = Wardrobe.Sewing[id]; return s != null && s.Parts.Any(p => p.IsSkirt); }

        static readonly Once<Func<double, double, double, double>> Cuts = new Once<Func<double, double, double, double>>();
        static Tight Sewn(string id, SewnPart p, string[] colors, string pat = null, bool trim = false) => new Tight { id = id, colors = colors, rank = p.rank, cut = Cuts.Get(id, () => Sewing.CutFn(p.cut)), sew = p, pat = pat, trim = trim };

        /// <summary>Everything that has to be drawn for an outfit. skin: colour of see-through tights.</summary>
        public static Dressed Dress(Appearance a, Outfit o0, string stage, Func<string, string> slotOf = null, string skin = "#d9a98a")
        {
            slotOf = slotOf ?? Looks.Slot; var res = new Dressed(); var S = Wardrobe.Sewing; bool f = a.baseBody == "female", kid = Looks.IsYoung(stage); var given = o0?.items ?? new List<OutfitItem>(); var items = given;
            if (kid) items = given.Select(i => { var y = Db.T.YOUNG[i.id]; return y != null ? new OutfitItem { id = y, colors = i.colors, pat = i.pat } : i; }).ToList();
            bool wide = items.Any(i => Wide.Contains(i.id) || (slotOf(i.id) != "cipo" && S[i.id] != null && S[i.id].Parts.Any(p => p is SewnPart q && q.leg != null && q.cut.leg < -6))), @long = items.Any(i => i.id == "hosszuszoknya" || i.id == "lepcsoshosszu");
            string First(string s1, string s2) { foreach (var i in items) { string s = slotOf(i.id); if (s == s1 || s == s2) return i.colors != null && i.colors.Count > 0 ? i.colors[0] : null; } return null; }
            string main = First("egybe", "felso") ?? "#e9e4dc", low = First("also", "egybe") ?? main; bool low0 = items.Any(i => slotOf(i.id) == "also" && S[i.id] != null && S[i.id].Parts.Any(p => p.IsSkirt));
            foreach (var it in items)
            {
                string id = it.id, pat = it.pat, s = slotOf(id); var colors = it.colors != null ? it.colors.ToArray() : new string[0]; string C(int i) => i < colors.Length ? colors[i] : null; var sew = S[id];
                if (sew != null)
                {
                    for (int i = 0; i < sew.Parts.Count; i++)
                    {
                        var g0 = sew.Parts[i]; var cs = g0.col > 0 ? new[] { C(g0.col) ?? C(0), C(0) } : new[] { C(0), C(1) ?? C(0) };
                        if (g0 is SkirtPart sk) { res.skirts.Add(new SkirtWear { id = id + "#" + i, colors = cs, rank = sk.rank ?? 4, part = sk, pat = pat }); continue; }
                        var p = (SewnPart)g0; if (low0 && s == "felso" && p.rank > 5 && (p.cut.hem ?? 9) < 0.3 && (p.ease ?? 0) < 0.01) { p = p.Clone(); p.rank = 2.2; }
                        res.tights.Add(Sewn(id + "#" + i, p, cs, p.col > 0 ? null : pat));
                    }
                    bool over = s == "also" && items.Any(i => { if (slotOf(i.id) != "felso") return false; var d = S[i.id]; return d != null ? d.Parts[0] is SewnPart q && q.rank > 4 && (q.cut.hem ?? 0) < 1.5 : !Tuck.Contains(i.id); });
                    var ex = sew.extra != null ? new List<string>(sew.extra) : new List<string>(); if (s == "also" && sew.Parts.Any(p => p.IsSkirt) && !ex.Contains("ov")) ex.Add("derekpant"); if (ex.Count == 0) continue;
                    res.extras.Add(new TrimWear { id = id, colors = colors, pat = pat, kinds = over ? ex.Where(e => e == "zsebek").ToList() : ex });
                    foreach (var e in ex) if ((e == "kihajto" || e == "kapucni") && sew.Parts[0] is SewnPart b)
                        {
                            bool hood = e == "kapucni"; var p = b.Clone(); p.cut = new Cut { neck = b.cut.neck, open = b.cut.open, openTop = b.cut.openTop, openLow = b.cut.openLow, band = e }; if (id == "baranygalleros") p.fab = "barany"; p.ease = (b.ease ?? 0.004) + (hood ? 0.016 : 0.0045); p.puffer = 0; p.rib = 0; p.cuff = 0; p.wrinkle = hood ? 0.004 : 0; p.rank = b.rank + 0.3;
                            res.trims.Add(Sewn(id + "#" + e, p, !hood && (id == "baranybunda" || id == "baranygalleros") ? new[] { C(1) ?? C(0) } : colors, pat, true));
                        }
                    continue;
                }
                if (id == "borharisnya" || id == "finomharisnya") { var t = Simple(id, f, new[] { id == "borharisnya" ? skin : C(0) }, 1, "harisnya"); t.sheer = id == "borharisnya" ? 0.3 : 0.42; res.tights.Add(t); continue; }
                { var t = Simple(id, f, colors, s == "zokni" ? 1 : Tuck.Contains(id) ? 2 : 5); if (t != null) { res.tights.Add(t); continue; } }
                var g = PeopleData.Meta.garments[id]; var v = g == null ? null : g["x"] ?? (f ? g["f"] : g["m"]); if (v == null) continue; bool tk = Tuck.Contains(id) || (@long && s == "felso" && !Coat.Contains(id)), boot = Boots.Contains(id) && !wide, many = v.Count > 1;
                for (int i = 0; i < v.Count; i++) res.wears.Add(new Wear
                {
                    id = id, piece = v[i], colors = many ? new[] { C(Math.Min(i, colors.Length - 1)) } : colors, order = tk ? 0 : many ? 2 - i : boot ? 2 : s == "felso" || s == "egybe" ? 2 : 1, rank = boot ? 4.5 : tk ? 2 : RankOf(s) + (many ? 0.2 - i * 0.1 : 0),
                    puff = s == "cipo" ? (boot ? 0.002 : 0) : tk ? 0.0015 : s == "felso" ? 0.004 : many ? 0.004 * (1 - i) + 0.001 : 0.0015, shoe = s == "cipo"
                });
            }
            // under short, tucked tops the waist is covered too
            var sh = items.FirstOrDefault(i => i.id == "betortpolo" || i.id == "pantosfelso"); if (sh != null) res.tights.Add(Simple("derek", f, new[] { sh.colors != null && sh.colors.Count > 0 ? sh.colors[0] : null }, 1.5));
            // nothing on: the chosen underwear; on children and teenagers always the full vest and shorts
            if (given.Count == 0)
            {
                var u = a.under; string t = kid ? "triko" : u?.top ?? "triko", l = kid ? "short" : u?.bottom ?? "short"; var c = u?.colors ?? new List<string> { "#f1ece2", "#f1ece2" }; string c0 = c.Count > 0 ? c[0] : null, c1 = c.Count > 1 ? c[1] : null;
                res.tights.Add(Sewn("u_" + l, Wardrobe.Under[l] ?? Wardrobe.Under["short"], new[] { c1 ?? c0 })); if (f || kid) res.tights.Add(Sewn("u_" + t, Wardrobe.Under[t] ?? Wardrobe.Under["triko"], new[] { c0 })); return res;
            }
            // bottom layer: always there, so no cut-out ever shows bare skin where it must not
            if (!items.Any(i => i.id == "furdoruha")) { res.tights.Add(Simple("alul", f, new[] { low }, 0)); if (f) res.tights.Add(Simple("mellresz", f, new[] { main }, 0)); }
            return res;
        }

        // ---- fitting layers to each other ----
        const int N = Shaping.Body;
        static readonly Once<int[][]> Nb = new Once<int[][]>();
        static int[][] Neighbours() => Nb.Get("", () =>
        {
            var rv = PeopleData.U16("b.rv"); var ix = PeopleData.U16("b.idx"); var s = new List<int>[N]; for (int i = 0; i < N; i++) s[i] = new List<int>(8);
            void Join(int a, int b) { if (a != b && !s[a].Contains(b)) s[a].Add(b); }
            for (int i = 0; i < ix.Length; i += 3) { int a = rv[ix[i]], b = rv[ix[i + 1]], c = rv[ix[i + 2]]; Join(a, b); Join(a, c); Join(b, a); Join(b, c); Join(c, a); Join(c, b); } return s.Select(x => x.ToArray()).ToArray();
        });
        static byte[] Grow(byte[] d) { var o = (byte[])d.Clone(); var n = Neighbours(); for (int i = 0; i < N; i++) if (d[i] != 0) foreach (int j in n[i]) o[j] = 1; return o; }
        static byte[] Shrink(byte[] d) { var o = (byte[])d.Clone(); var n = Neighbours(); for (int i = 0; i < N; i++) if (d[i] != 0) foreach (int j in n[i]) if (d[j] == 0) { o[i] = 0; break; } return o; }

        const double G = 300; static int Gk(int x, int y, int z) => (x + 64) * 65536 + (y + 64) * 256 + z + 64; static int Fl(double a) => (int)Math.Floor(a / G);
        static readonly Once<Dictionary<int, List<int>>> Grid = new Once<Dictionary<int, List<int>>>(); static readonly Once<int[]> Near = new Once<int[]>();
        /// <summary>For every point the nearest body point (on the base body), -1 if none is within 7 cm.</summary>
        static int[] Nearest(string key, Func<float[]> pts) => Near.Get(key, () =>
        {
            var B = PeopleData.I16("base"); var grid = Grid.Get("", () => { var m = new Dictionary<int, List<int>>(); for (int i = 0; i < N; i++) { int k = Gk(Fl(B[i * 3]), Fl(B[i * 3 + 1]), Fl(B[i * 3 + 2])); if (!m.TryGetValue(k, out var l)) m[k] = l = new List<int>(); l.Add(i); } return m; });
            var p = pts(); var r = new int[p.Length / 3];
            for (int i = 0; i < r.Length; i++)
            {
                r[i] = -1; double x = p[i * 3], y = p[i * 3 + 1], z = p[i * 3 + 2], bd = 700 * 700; int cx = Fl(x), cy = Fl(y), cz = Fl(z);
                for (int R = 0; R <= 3; R++)
                {
                    if (R > 0 && bd <= (R - 1) * G * ((R - 1) * G)) break;
                    for (int a = -R; a <= R; a++) for (int b = -R; b <= R; b++) for (int c = -R; c <= R; c++)
                            {
                                if (Math.Max(Math.Abs(a), Math.Max(Math.Abs(b), Math.Abs(c))) != R || !grid.TryGetValue(Gk(cx + a, cy + b, cz + c), out var l)) continue;
                                foreach (int v in l) { double e0 = B[v * 3] - x, e1 = B[v * 3 + 1] - y, e2 = B[v * 3 + 2] - z, d = e0 * e0 + e1 * e1 + e2 * e2; if (d < bd) { bd = d; r[i] = v; } }
                            }
                }
            }
            return r;
        });
        public static int[] NearWear(PieceRef p) => Nearest(p.k, () => Shaping.Fit(p, Shaping.BaseBody()));
        public static int[] NearTight() => Nearest("t", () => Shaping.Expand(Shaping.BaseBody(), PeopleData.U16("t.rv")));

        static readonly Once<byte[]> Covers = new Once<byte[]>(), Insides = new Once<byte[]>(), Looses = new Once<byte[]>(); static readonly Once<Mask> Masks = new Once<Mask>();
        static byte[] Where(Tight t, double over) { var B = PeopleData.I16("base"); var d = new byte[N]; for (int v = 0; v < N; v++) if (t.cut(B[v * 3] / 1000.0, B[v * 3 + 1] / 1000.0, B[v * 3 + 2] / 1000.0) > over) d[v] = 1; return d; }
        /// <summary>Body points covered by the piece. female: which body. Read only.</summary>
        public static byte[] CoverOf(Worn w, bool female) => Covers.Get((w is Wear ? "" : "t.") + w.Key(female), () =>
        {
            if (w is Tight t) return t.sheer > 0 ? new byte[N] : Where(t, 0.16);
            var x = (Wear)w; string k = x.piece.k; var B = PeopleData.I16("base"); var d = new byte[N]; double top = 99;
            if (x.shoe && PeopleData.Has(k + ".p") && x.colors.Length < 2) { var p = PeopleData.U8(k + ".p"); var n = NearWear(x.piece); top = -99; for (int i = 0; i < p.Length; i++) if (p[i] == 0 && n[i] >= 0) top = Math.Max(top, B[n[i] * 3 + 1] / 1000.0); top -= 0.2; }
            foreach (ushort v in PeopleData.U16(k + ".d")) if (v < N && B[v * 3 + 1] / 1000.0 < top) d[v] = 1; return d;
        });
        /// <summary>The body part further in from the edge, covered for certain.</summary>
        public static byte[] Inside(Worn w, bool female) => Insides.Get(w.Key(female), () => Shrink(CoverOf(w, female)));
        /// <summary>The whole extent of the piece, edge included.</summary>
        static byte[] Loose(Worn w, bool female) => Looses.Get(w.Key(female), () => w is Tight t ? Where(t, -0.12) : Grow(CoverOf(w, female)));
        /// <summary>What the layers above this one cover: what lies deep under them is left out, at the edge it presses to the body.</summary>
        public static Mask MaskFor(Worn w, IList<Worn> all, bool female)
        {
            string Name(Worn x) => x.Key(female) + x.rank.ToString("R", CultureInfo.InvariantCulture); var up = all.Where(x => x.rank > w.rank).ToList(); var dn = all.Where(x => x.rank < w.rank).ToList();
            return Masks.Get(Name(w) + ">" + string.Join(",", up.Select(Name)) + "<" + string.Join(",", dn.Select(Name)), () =>
            {
                byte[] Join(List<Worn> l) { var d = new byte[N]; foreach (var x in l) { if (x is Tight t && (t.sheer > 0 || t.trim)) continue; var c = Loose(x, female); for (int i = 0; i < N; i++) if (c[i] != 0) d[i] = 1; } return d; }
                var u = Join(up); var h = new byte[N]; foreach (var x in up) { var c = Inside(x, female); for (int i = 0; i < N; i++) if (c[i] != 0) h[i] = 1; }
                var tk = Grow(u); for (int i = 0; i < N; i++) if (u[i] != 0) tk[i] = 2; return new Mask { hide = h, tuck = tk, inner = Join(dn) };
            });
        }
        /// <summary>Does the piece have separately coloured parts?</summary>
        public static bool HasPart(PieceRef p) => PeopleData.Has(p.k + ".p");

        static readonly Once<Fine> Fines = new Once<Fine>();
        /// <summary>
        /// A tight garment with a denser mesh at its edge, so the cut is curved and smooth. pa, pb: the new point is halfway between these two.
        /// rounds: how often triangles at the edge are divided (3 in the original; fewer = lighter mesh). Shared, read only.
        /// </summary>
        public static Fine FineTight(Tight w, bool female, int rounds = 3) => Fines.Get(w.Key(female) + (rounds == 3 ? "" : "|" + rounds), () => new Refiner(w).Run(rounds));
        sealed class Refiner
        {
            readonly Tight w; readonly List<double> pos = new List<double>(), uv = new List<double>(), cut = new List<double>(); readonly List<int> si = new List<int>(), sw = new List<int>(), pa = new List<int>(), pb = new List<int>(), nr = new List<int>(); readonly Dictionary<long, int> mid = new Dictionary<long, int>();
            public Refiner(Tight w) { this.w = w; }
            double Val(int i) => w.cut(pos[i * 3], pos[i * 3 + 1], pos[i * 3 + 2]);
            static long Edge(int a, int b) => Math.Min(a, b) * 65536L + Math.Max(a, b);
            int Mid(int a, int b)
            {
                long k = Edge(a, b); if (mid.TryGetValue(k, out int m)) return m; m = pos.Count / 3; for (int d = 0; d < 3; d++) pos.Add((pos[a * 3 + d] + pos[b * 3 + d]) / 2); for (int d = 0; d < 2; d++) uv.Add((uv[a * 2 + d] + uv[b * 2 + d]) / 2);
                var bone = new int[8]; var wt = new double[8]; int n = 0; for (int e = 0; e < 2; e++) { int v = e == 0 ? a : b; for (int j = 0; j < 4; j++) { int x = sw[v * 4 + j]; if (x == 0) continue; int q = 0; while (q < n && bone[q] != si[v * 4 + j]) q++; if (q == n) { bone[n] = si[v * 4 + j]; wt[n++] = 0; } wt[q] += x / 2.0; } }
                for (int i = 1; i < n; i++) { int bi = bone[i]; double x = wt[i]; int j = i; while (j > 0 && wt[j - 1] < x) { bone[j] = bone[j - 1]; wt[j] = wt[j - 1]; j--; } bone[j] = bi; wt[j] = x; }
                n = Math.Min(4, n); double t = 0; for (int j = 0; j < n; j++) t += wt[j]; if (t == 0) t = 1; var W = new int[4]; for (int j = 0; j < n; j++) W[j] = (int)Js.Round(wt[j] / t * 255); W[0] += 255 - W[0] - W[1] - W[2] - W[3];
                for (int j = 0; j < 4; j++) { si.Add(j < n ? bone[j] : 0); sw.Add(W[j]); } pa.Add(a); pb.Add(b); nr.Add(nr[a]); cut.Add(Val(m)); mid[k] = m; return m;
            }
            public Fine Run(int rounds)
            {
                var B = PeopleData.I16("base"); var rv = PeopleData.U16("t.rv"); var ix = PeopleData.U16("t.idx"); var u0 = PeopleData.I16("t.uv"); var s0 = PeopleData.U8("si"); var w0 = PeopleData.U8("sw"); int n0 = rv.Length; var nt = NearTight();
                for (int i = 0; i < n0; i++) { int v = rv[i]; pos.Add(B[v * 3] / 1000.0); pos.Add(B[v * 3 + 1] / 1000.0); pos.Add(B[v * 3 + 2] / 1000.0); uv.Add(u0[i * 2] / 8192.0); uv.Add(u0[i * 2 + 1] / 8192.0); for (int k = 0; k < 4; k++) { si.Add(s0[v * 4 + k]); sw.Add(w0[v * 4 + k]); } nr.Add(nt[i]); cut.Add(Val(i)); }
                var T = new List<int>(ix.Length); foreach (ushort i in ix) T.Add(i); var res = new List<int>();
                for (int lv = 0; lv < rounds; lv++)
                {
                    var next = new List<int>();
                    for (int i = 0; i < T.Count; i += 3)
                    {
                        int a = T[i], b = T[i + 1], c = T[i + 2]; double lo = Math.Min(cut[a], Math.Min(cut[b], cut[c])), hi = Math.Max(cut[a], Math.Max(cut[b], cut[c])); if (hi < -0.35) continue; double e = Num.Hypot(pos[a * 3] - pos[b * 3], pos[a * 3 + 1] - pos[b * 3 + 1], pos[a * 3 + 2] - pos[b * 3 + 2]);
                        if (lo > 0.12 || hi < -0.2 || e < 0.05 || pos.Count > 180000) { if (hi > 0) { res.Add(a); res.Add(b); res.Add(c); } continue; }
                        int ab = Mid(a, b), bc = Mid(b, c), ca = Mid(c, a); Split(next, a, b, c, ab, bc, ca);
                    }
                    T = next;
                }
                for (int i = 0; i < T.Count; i += 3) if (Math.Max(cut[T[i]], Math.Max(cut[T[i + 1]], cut[T[i + 2]])) > 0) { res.Add(T[i]); res.Add(T[i + 1]); res.Add(T[i + 2]); }
                // shared edges of the dense and the coarse part meet, no gaps
                if (w.sew != null) for (int r = 0; r < 6; r++) { bool ch = false; var o = new List<int>(res.Count); for (int i = 0; i < res.Count; i += 3) ch |= Close(o, res[i], res[i + 1], res[i + 2]); res = o; if (!ch) break; }
                return new Fine { pa = pa.Select(x => (ushort)x).ToArray(), pb = pb.Select(x => (ushort)x).ToArray(), idx = res.ToArray(), cut = Floats(cut), pos = Floats(pos), n0 = n0, n = pos.Count / 3, uv = Floats(uv), si = si.Select(x => (byte)x).ToArray(), sw = sw.Select(x => (byte)x).ToArray(), near = nr.ToArray() };
            }
            static float[] Floats(List<double> l) { var o = new float[l.Count]; for (int i = 0; i < o.Length; i++) o[i] = (float)l[i]; return o; }
            static void Split(List<int> l, int a, int b, int c, int ab, int bc, int ca) { l.Add(a); l.Add(ab); l.Add(ca); l.Add(ab); l.Add(b); l.Add(bc); l.Add(ca); l.Add(bc); l.Add(c); l.Add(ab); l.Add(bc); l.Add(ca); }
            int Has(int a, int b) => mid.TryGetValue(Edge(a, b), out int m) ? m : -1;
            bool Close(List<int> o, int a, int b, int c)
            {
                int ab = Has(a, b), bc = Has(b, c), ca = Has(c, a), n = (ab >= 0 ? 1 : 0) + (bc >= 0 ? 1 : 0) + (ca >= 0 ? 1 : 0); if (n == 0) { o.Add(a); o.Add(b); o.Add(c); return false; } if (n == 3) { Split(o, a, b, c, ab, bc, ca); return true; }
                while (n == 1 ? ab < 0 : ca >= 0) { int t = a; a = b; b = c; c = t; t = ab; ab = bc; bc = ca; ca = t; }
                if (n == 1) { o.Add(a); o.Add(ab); o.Add(c); o.Add(ab); o.Add(b); o.Add(c); } else { o.Add(ab); o.Add(b); o.Add(bc); o.Add(a); o.Add(ab); o.Add(bc); o.Add(a); o.Add(bc); o.Add(c); } return true;
            }
        }
    }
}
