using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Everlife.Core;

namespace Everlife.People
{
    // Skin (src/render/people/skin.ts): the base picture for the age, and on it blush, freckles, make-up, stubble, scalp.
    // The skin tone itself is the colour of the material, so the tone slider acts at once.
    //   Skin.cs         what is painted, in the original's order and with its random numbers
    //   Skin.Canvas.cs  the small drawing surface, and the pixel work on the other pictures (hair, clothes, eyes)

    /// <summary>A decoded picture: RGBA, 8 bits, sRGB, top row first.</summary>
    public sealed class Picture { public int w, h; public byte[] rgba; }
    /// <summary>Where the pictures of src/assets/people come from ("bor_nf", "szem", "farmer_f0"…). Must be callable from any thread. Null = missing.</summary>
    public interface IPictures { Picture Get(string name); }

    /// <summary>A painted skin: RGBA, sRGB, top row first (v = 1). Shared by everyone with the same key; do not change it.</summary>
    public sealed class SkinTexture { public string key; public int size; public byte[] rgba; }

    public static partial class SkinPaint
    {
        // ---- colours ----
        static double ToLinear(double c) => c < 0.04045 ? c * 0.0773993808 : Math.Pow(c * 0.9478672986 + 0.0521327014, 2.4);
        static double ToSrgb(double c) => c < 0.0031308 ? c * 12.92 : 1.055 * Math.Pow(c, 0.41666) - 0.055;
        /// <summary>#rrggbb as linear r, g, b (0 … 1).</summary>
        public static double[] Linear(string hex) { Js.HexToRgb(hex, out int r, out int g, out int b); return new[] { ToLinear(r / 255.0), ToLinear(g / 255.0), ToLinear(b / 255.0) }; }
        /// <summary>Skin tone with warmth and lightness.</summary>
        public static string SkinHex(Appearance a) { string c = a.skin.tone; if (a.skin.warmth != 0) c = Js.MixHex(c, a.skin.warmth > 0 ? "#e0954f" : "#d9a3a6", Math.Abs(a.skin.warmth) * 0.3); if (a.skin.lightness != 0) c = Js.MixHex(c, a.skin.lightness > 0 ? "#ffe9da" : "#2c1a12", Math.Abs(a.skin.lightness) * 0.4); return c; }
        /// <summary>Colour of the skin material, linear; the pictures have a mean level of 190, which is divided out here. May exceed 1.</summary>
        public static double[] SkinColor(string hex) { var c = Linear(hex); double k = 0.9 / Math.Pow(190 / 255.0, 2.2); return new[] { c[0] * k, c[1] * k, c[2] * k }; }
        static double Lum(string h) { var c = Linear(h); return c[0] * 0.3 + c[1] * 0.59 + c[2] * 0.11; }

        // where the face is on the picture: the head lies on its side, up is towards smaller u
        const double MID = 0.5172, MouthU = 0.9095, EyeU = 0.8385, EyeV = 0.0362, CheekU = 0.872, CheekV = 0.058;
        static double Old(string stage) => stage == "felnott" ? 0.18 : stage == "idos" ? 0.85 : 0;
        static double Sm(double x, double y, double t) => Num.Sm(x, y, t);

        static readonly Once<List<double[]>> Scalps = new Once<List<double[]>>();
        /// <summary>Points of the hairy scalp on the picture with their strength; low: how much further down the hairline.</summary>
        internal static List<double[]> Scalp(double low = 0) => Scalps.Get(low.ToString("R", CultureInfo.InvariantCulture), () =>
        {
            var rv = PeopleData.U16("b.rv"); var uv = PeopleData.I16("b.uv"); var B = PeopleData.I16("base"); var l = new List<double[]>();
            for (int i = 0; i < rv.Length; i++) { int v = rv[i] * 3; double x = Math.Abs(B[v] / 1000.0), y = B[v + 1] / 1000.0, z = B[v + 2] / 1000.0; if (y < 6.5 || x > 0.95) continue; double line = z > 0.9 ? 8.02 : z > 0.35 ? 7.5 + (z - 0.35) / 0.55 * 0.52 : z > -0.15 ? 7.35 + (z + 0.15) / 0.5 * 0.15 : 6.75 + Math.Max(0, (z + 0.9) / 0.75) * 0.6, w = Js.Clamp((y - line + low) / 0.22 + 0.35); if (w > 0.03 && !(x > 0.72 && y < 7.75 && z > -0.35)) l.Add(new[] { uv[i * 2] / 8192.0, 1 - uv[i * 2 + 1] / 8192.0, w }); }
            return l;
        });

        // ---- what decides the picture ----
        sealed class Plan
        {
            public Appearance a; public string stage, hex, @base, beard, old; public bool child, dark, haired; public double age, stub; public int size;
            public Plan(Appearance a, string stage, int size)
            {
                this.a = a; this.stage = stage; this.size = size; string g = a.baseBody == "female" ? "f" : "m"; child = Looks.IsKid(stage); hex = SkinHex(a); dark = Lum(hex) < 0.22; @base = "bor_" + (dark ? "s" : "n") + (child ? "f" : g); old = "bor_o" + g;
                age = Js.Clamp(Old(stage) + a.skin.wrinkles * 0.6, 0, 1); beard = child ? "nincs" : a.facialHair.style; stub = beard == "borosta" ? 0.62 : beard == "korszakall" ? 1 : beard == "bajusz" ? 0.14 : beard != "nincs" ? 0.5 : 0; haired = a.hair.style != "kopasz";
            }
            public string Key()
            {
                var S = a.skin; var M = a.makeup; string N(double? v) => v.HasValue ? v.Value.ToString("R", CultureInfo.InvariantCulture) : "-"; string h = a.hair.style;
                return string.Join("|", @base, Js.Fixed(age, 2), N(S.freckles), N(S.moles), N(S.blush), N(M.lips), M.lips != 0 ? M.lipColor : "", N(M.eyes), M.lipStyle, M.shadow, M.shadowStyle, M.liner, M.linerColor, N(M.blush), M.blushColor, M.blushStyle, N(M.contour), N(M.glow), N(M.@base), N(stub), beard,
                    stub != 0 || beard == "kecske" ? a.facialHair.color : "", haired ? a.hair.color : "", h == "nullas" ? "1" : Looks.Sides(h) < 0.05 ? "2" : Looks.Tied(h) ? "3" : haired ? "0" : "k", hex, size.ToString(CultureInfo.InvariantCulture), child ? "1" : "0");
            }
        }
        /// <summary>Everyone with the same key has the same skin picture.</summary>
        public static string Key(Appearance a, string stage, int size) => new Plan(a, stage, size).Key();

        sealed class Entry { public int n; public readonly object gate = new object(); public SkinTexture tex; }
        static readonly Dictionary<string, Entry> Pool = new Dictionary<string, Entry>(StringComparer.Ordinal);
        /// <summary>
        /// The skin picture for this person; painted once and shared. Call Release with its key when the person is gone. Any thread; a second caller waits for the first.
        /// Without base pictures the skin is painted on an even grey.
        /// </summary>
        public static SkinTexture Take(Appearance a, string stage, int size, IPictures pictures)
        {
            var p = new Plan(a, stage, size); string key = p.Key(); Entry e; lock (Pool) { if (!Pool.TryGetValue(key, out e)) Pool[key] = e = new Entry(); e.n++; }
            try { lock (e.gate) return e.tex ?? (e.tex = new SkinTexture { key = key, size = size, rgba = Paint(p, pictures) }); } catch { Release(key); throw; }
        }
        public static void Release(string key) { lock (Pool) if (key != null && Pool.TryGetValue(key, out var e) && --e.n <= 0) Pool.Remove(key); }
        /// <summary>Paints without the pool (for tests and tools).</summary>
        public static byte[] Paint(Appearance a, string stage, int size, IPictures pictures) => Paint(new Plan(a, stage, size), pictures);

        // ---- painting ----
        static byte[] Paint(Plan p, IPictures pictures)
        {
            var G = new Canvas(p.size); G.Clear(190, 190, 190); var b = pictures?.Get(p.@base); if (b != null) G.Draw(b, 1); if (p.age > 0.02) { var o = pictures?.Get(p.old); if (o != null) G.Draw(o, p.age); } new Painter(p, G).All(); return G.Bytes();
        }
        sealed class Painter
        {
            readonly Plan p; readonly Canvas G; readonly double Z; readonly Appearance a; readonly bool dark, child; readonly Func<double> R = Js.Rng(77); readonly double tr, tg, tb;
            public Painter(Plan p, Canvas g) { this.p = p; G = g; Z = p.size; a = p.a; dark = p.dark; child = p.child; var t = Linear(p.hex); tr = ToSrgb(t[0]); tg = ToSrgb(t[1]); tb = ToSrgb(t[2]); }
            static Rgb C(double r, double g, double b) => new Rgb(r, g, b);
            /// <summary>The colour that gives this one after it is multiplied by the skin tone.</summary>
            Rgb Rel(string h) { var q = Linear(h); double F(double x, double y) => Js.Round(Js.Clamp(x / Math.Max(0.02, y) * 190, 0, 255)); return new Rgb(F(ToSrgb(q[0]), tr), F(ToSrgb(q[1]), tg), F(ToSrgb(q[2]), tb)); }
            /// <summary>A soft oval spot. al: strength in the middle; inner: share of the radius with full strength.</summary>
            void Blob(double u, double v, double ru, double rv, Rgb c, double al, double inner = 0, double turn = 0) => G.Blob(u * Z, v * Z, ru * Z, rv * Z, c, al, inner, turn);

            public void All()
            {
                var S = a.skin; bool f = a.baseBody == "female"; if (!dark) G.Wash(192, 190, 190, child ? 0.24 : 0.03); // a slightly more even skin
                for (int s = -1; s <= 1; s += 2) Blob(CheekU, MID + s * CheekV, 0.021, 0.026, dark ? C(215, 150, 140) : C(232, 158, 150), Js.Clamp(S.blush + (child ? 0.2 : 0)) * 0.42);
                Blob(0.8745, MID, 0.012, 0.012, C(225, 165, 155), Js.Clamp(S.blush) * 0.22);
                // living skin: warmer around eyes, nose and ears, natural colour of the lips
                var w = dark ? C(170, 110, 95) : C(214, 150, 134);
                for (int s = -1; s <= 1; s += 2) { Blob(EyeU + 0.0075, MID + s * EyeV, 0.008, 0.021, w, 0.2); Blob(EyeU - 0.007, MID + s * EyeV, 0.009, 0.022, w, 0.2); Blob(EyeU + 0.001, MID + s * 0.0165, 0.006, 0.006, w, 0.28); Blob(0.8795, MID + s * 0.0125, 0.006, 0.006, w, 0.3); }
                Blob(0.93, MID, 0.012, 0.02, w, 0.18); Lips(child ? 0.12 : f ? 0.3 : 0.18, dark ? C(160, 104, 100) : C(186, 124, 124));
                if (!child) MakeUp();
                if (S.freckles > 0.02) { double n = 260 * S.freckles; for (int i = 0; i < n; i++) { double u = 0.858 + (R() + R() - 1) * 0.026, v = MID + (R() + R() + R() - 1.5) * 0.1; if (Math.Abs(u - MouthU) < 0.017 && Math.Abs(v - MID) < 0.025) continue; double r1 = 0.0011 + R() * 0.0012, r2 = 0.0011 + R() * 0.0012; Blob(u, v, r1, r2, dark ? C(90, 60, 50) : C(158, 104, 78), 0.35 + R() * 0.35, 0.3); } }
                if (S.moles > 0.02) { double n = Js.Round(2 + S.moles * 9); for (int i = 0; i < n; i++) { double u = 0.85 + R() * 0.09, v = MID + (R() - 0.5) * 0.17; Blob(u, v, 0.0016, 0.0016, C(88, 52, 42), 0.85, 0.5); } }
                Beard();
            }

            // ---- lips ----
            static double[][] lipLine;
            static double[][] LipLine()
            {
                if (lipLine != null) return lipLine; var T = Regions.LipTop; var L = Regions.LipLow; var l = new List<double[]>(); void Add(double[] q, int s) => l.Add(new[] { q[0], MID + s * q[1] });
                foreach (var q in T) Add(q, -1); for (int i = T.Length - 2; i >= 0; i--) Add(T[i], 1); for (int i = 1; i < L.Length; i++) Add(L[i], 1); for (int i = L.Length - 2; i >= 1; i--) Add(L[i], -1); return lipLine = l.ToArray();
            }
            void LipPath()
            {
                var P = LipLine(); int n = P.Length; bool Corner(int i) => i == 0 || i == (Regions.LipTop.Length - 1) * 2; G.Begin(); G.Move(P[0][0] * Z, P[0][1] * Z);
                for (int i = 0; i < n; i++) { double[] q = P[Corner(i) ? i : (i + n - 1) % n], b = P[i], c = P[(i + 1) % n], e = P[Corner((i + 1) % n) ? (i + 1) % n : (i + 2) % n]; G.Bezier((b[0] + (c[0] - q[0]) / 6) * Z, (b[1] + (c[1] - q[1]) / 6) * Z, (c[0] - (e[0] - b[0]) / 6) * Z, (c[1] - (e[1] - b[1]) / 6) * Z, c[0] * Z, c[1] * Z); }
                G.Close();
            }
            void Lips(double al, Rgb c) { LipPath(); G.Fill(c, al, Z / 900); }

            // ---- make-up, from the bottom up: foundation, contour, blush, eyes, mouth ----
            void MakeUp()
            {
                var M = a.makeup; double b0 = M.@base ?? 0; if (b0 > 0.02) Blob(0.876, MID, 0.05, 0.088, C(196, 190, 188), b0 * 0.5, 0.55);
                double con = M.contour ?? 0, glow = M.glow ?? 0;
                for (int s = -1; s <= 1; s += 2)
                {
                    if (con > 0.02) { Blob(0.8875, MID + s * 0.071, 0.0085, 0.03, dark ? C(70, 40, 30) : C(128, 88, 70), con * 0.55, 0, s * -0.75); Blob(0.867, MID + s * 0.0125, 0.017, 0.0045, dark ? C(80, 45, 35) : C(140, 98, 80), con * 0.4); }
                    if (glow > 0.02) { Blob(0.8605, MID + s * 0.0635, 0.0075, 0.017, C(255, 244, 232), glow * 0.6); Blob(0.8255, MID + s * 0.03, 0.004, 0.016, C(255, 242, 230), glow * 0.4); }
                }
                if (glow > 0.02) { Blob(0.865, MID, 0.021, 0.0032, C(255, 245, 235), glow * 0.5); Blob(0.8935, MID, 0.0028, 0.006, C(255, 245, 235), glow * 0.5); }
                double bl = M.blush ?? 0; if (bl > 0.02)
                {
                    var c = Rel(M.blushColor ?? "#d9797a"); string y = M.blushStyle;
                    for (int s = -1; s <= 1; s += 2) { if (y == "ferde") Blob(0.87, MID + s * 0.064, 0.012, 0.033, c, bl * 0.7, 0, s * -0.55); else if (y == "kerek") Blob(CheekU + 0.002, MID + s * 0.052, 0.0165, 0.018, c, bl * 0.75); else Blob(CheekU, MID + s * CheekV, 0.021, 0.028, c, bl * 0.6); }
                    if (y == "napos") Blob(0.872, MID, 0.012, 0.05, c, bl * 0.45);
                }
                for (int s = -1; s <= 1; s += 2) { Shadow(s, MID + s * EyeV); Liner(s); }
                if (M.lips > 0.02)
                {
                    string y = M.lipStyle ?? "teljes"; var c = Rel(M.lipColor); double al = Js.Clamp(M.lips); if (y == "halvany") { Lips(al * 0.32, c); Blob(MouthU, MID, 0.0085, 0.0165, c, al * 0.75); return; }
                    Lips(al * (y == "matt" ? 0.92 : 0.78), c); if (y == "kontur") { LipPath(); G.Stroke(Rel(Js.MixHex(M.lipColor, "#2a0f10", 0.45)), al * 0.75, Z * 0.0016, Z / 1800); }
                    if (y == "feny") { Blob(MouthU + 0.0078, MID, 0.0026, 0.0105, C(255, 250, 248), al * 0.85); Blob(MouthU - 0.0068, MID + 0.0045, 0.0014, 0.0045, C(255, 250, 248), al * 0.6); Blob(MouthU - 0.0068, MID - 0.0045, 0.0014, 0.0045, C(255, 250, 248), al * 0.6); }
                }
            }
            void Shadow(int s, double v)
            {
                var M = a.makeup; double E = M.eyes; if (!(E > 0.02)) return; var c = Rel(M.shadow ?? (dark ? "#2b1713" : "#7a5346"));
                switch (M.shadowStyle ?? "lagy")
                {
                    case "fustos": Blob(EyeU - 0.0075, v + s * 0.003, 0.0125, 0.0235, c, E * 0.62); Blob(EyeU - 0.0055, v + s * 0.013, 0.0095, 0.013, Rel("#241a1a"), E * 0.4); Blob(EyeU + 0.0075, v + s * 0.005, 0.0045, 0.017, c, E * 0.35); break;
                    case "csillam": Blob(EyeU - 0.008, v + s * 0.002, 0.0125, 0.022, c, E * 0.85); for (int i = 0; i < 150 * E; i++) { double x = EyeU - 0.0085 + (R() + R() - 1) * 0.0085, y = v + (R() + R() - 1) * 0.019; Blob(x, y, 0.0005, 0.0005, C(255, 250, 235), 0.95, 0.4); } break;
                    case "szeles": Blob(EyeU - 0.0125, v + s * 0.005, 0.0185, 0.029, c, E * 0.8, 0.2); break;
                    case "kulso": Blob(EyeU - 0.006, v + s * 0.0145, 0.0125, 0.016, c, E * 0.95); Blob(EyeU - 0.007, v - s * 0.009, 0.009, 0.012, C(250, 236, 224), E * 0.45); break;
                    default: Blob(EyeU - 0.008, v + s * 0.004, 0.0135, 0.023, c, E * 0.7); break;
                }
            }
            /// <summary>Eyeliner exactly on the edge of the lid.</summary>
            void Liner(int s)
            {
                string ln = a.makeup.liner ?? "nincs"; if (ln == "nincs") return; var c = Rel(a.makeup.linerColor ?? "#17100f"); double blur = ln == "fustos" ? Z / 520 : Z / 2600, w = ln == "vekony" ? 0.0014 : ln == "vastag" ? 0.0028 : ln == "cicas" ? 0.0021 : ln == "dupla" ? 0.0018 : ln == "alul" ? 0.0015 : ln == "fustos" ? 0.0024 : 0.0016;
                var lid = Lashes.LidLine(); var up = lid.up; double Y(double d) => (MID + s * d) * Z;
                void Trail(double[][] l, double off, Func<double, double> wd, double from)
                {
                    const int n = 40; var B = new double[(n + 1) * 2]; G.Begin();
                    for (int i = 0; i <= n; i++)
                    {
                        double t = Js.Lerp(from, 1, (double)i / n), x = t * (l.Length - 1); int j = Math.Min(l.Length - 2, Js.Floor(x)); double k = x - j; double[] a0 = l[Math.Max(0, j - 1)], b = l[j], c1 = l[j + 1], e = l[Math.Min(l.Length - 1, j + 2)];
                        double H(int q) => 0.5 * (2 * b[q] + (c1[q] - a0[q]) * k + (2 * a0[q] - 5 * b[q] + 4 * c1[q] - e[q]) * k * k + (3 * b[q] - a0[q] - 3 * c1[q] + e[q]) * k * k * k);
                        double u = H(0), d = H(1); if (i == 0) G.Move((u + off * 0.0004) * Z, Y(d)); else G.Line((u + off * 0.0004) * Z, Y(d)); B[i * 2] = (u + off * wd(t)) * Z; B[i * 2 + 1] = Y(d);
                    }
                    for (int i = n; i >= 0; i--) G.Line(B[i * 2], B[i * 2 + 1]); G.Close(); G.Fill(c, 1, blur);
                }
                if (ln != "alul") Trail(up, -1, t => w * (0.35 + 0.95 * Math.Min(1, t * 1.3)), 0); if (ln == "alul" || ln == "dupla" || ln == "fustos") Trail(lid.low, 1, t => w * 0.8 * (0.2 + t), 0.25);
                // the cat's-eye line runs out from the outer corner, continuing the upper lid
                if (ln == "cicas" || ln == "dupla") { double[] e = up[up.Length - 1], b = up[up.Length - 3]; G.Begin(); G.Move((b[0] - w) * Z, Y(b[1])); G.Quad((e[0] - w * 0.9) * Z, Y(e[1]), (e[0] - 0.0062) * Z, Y(e[1] + 0.0092)); G.Quad((e[0] - 0.0006) * Z, Y(e[1] + 0.0035), (e[0] + 0.0004) * Z, Y(e[1] - 0.0004)); G.Close(); G.Fill(c, 1, blur); }
            }

            // ---- stubble, and the scalp under the hair ----
            void Fuzz(string hexc, Func<double, double, double> test, double u0, double u1, double v0, double v1, int cnt, double al, double base2)
            {
                var q = Rel(hexc); const int under = 34; for (int i = 0; i < under * under; i++) { double u = u0 + (i % under + 0.5) / under * (u1 - u0), v = v0 + (i / under + 0.5) / under * (v1 - v0), t = test(u, v); if (t > 0.02) Blob(u, v, (u1 - u0) / under * 1.9, (v1 - v0) / under * 1.9, q, base2 * t); }
                double w = Math.Max(0.6, Z * 0.00045); for (int i = 0; i < cnt; i++) { double u = u0 + R() * (u1 - u0), v = v0 + R() * (v1 - v0), t = test(u, v); if (R() > t) continue; double g = al * (0.4 + R() * 0.6), x = u + 0.0012 + R() * 0.0014, y = v + (v > MID ? 1 : -1) * R() * 0.001; G.Hair(u * Z, v * Z, x * Z, y * Z, w, q, g); }
            }
            void Beard()
            {
                string beard = p.beard, col = a.facialHair.color; double Lip(double u, double v) => Js.Hypot((u - MouthU) / 0.0165, (v - MID) / 0.0235);
                if (beard == "kecske") Fuzz(col, (u, v) => { double d = Math.Abs(v - MID); return (1 - Sm(0.017, 0.026, d)) * Sm(0.93, 1.1, Lip(u, v)) * Sm(0.886, 0.895, u) * (1 - Sm(0.955, 0.972, u)) * (u < MouthU ? 0.8 * Sm(0.002, 0.005, d) : 1); }, 0.87, 0.98, MID - 0.04, MID + 0.04, 4200, 0.85, 0.42);
                if (p.haired)
                {
                    var q = Rel(a.hair.color); bool fade = Looks.Sides(a.hair.style) < 0.05, tied = Looks.Tied(a.hair.style), cut0 = a.hair.style == "nullas" || fade; double al = fade ? 0.24 : tied ? 0.62 : cut0 ? 0.2 : 0.15, r = tied ? 0.009 : 0.0115; foreach (var s in Scalp(tied ? 0.24 : 0)) Blob(s[0], s[1], r, r, q, al * (tied ? 0.9 : 0.55) * s[2]);
                    if (cut0) { double w = Math.Max(0.6, Z * 0.0005); foreach (var s in Scalp()) for (int i = 0; i < 9; i++) { if (R() > s[2]) continue; double x = s[0] + (R() - 0.5) * 0.009, y = s[1] + (R() - 0.5) * 0.009, g = 0.35 + R() * 0.3; G.Hair(x * Z, y * Z, (x + 0.001) * Z, (y + (R() - 0.5) * 0.001) * Z, w, q, g); } }
                }
                if (p.stub != 0)
                {
                    bool round = beard == "korszakall"; double Jaw(double u, double v)
                    {
                        double d = Math.Abs(v - MID), side = 0.879 + 0.012 * Sm(0.03, 0.06, d) - 0.05 * Sm(0.07, 0.13, d), low = 0.957 - 0.02 * Sm(0.05, 0.13, d), t = Sm(side, side + 0.012, u) * (1 - Sm(low, low + 0.018, u)) * Sm(0.92, 1.12, Lip(u, v)) * (1 - Sm(0.125, 0.145, d));
                        if (round) t *= 1 - Sm(0.031, 0.04, d); if (d < 0.004 && u < 0.892) t *= 0.4; return t;
                    }
                    Fuzz(col, Jaw, 0.82, 0.98, MID - 0.15, MID + 0.15, round ? 9000 : 6500, round ? 0.75 : 0.42, p.stub * 0.26);
                }
            }
        }
    }
}
