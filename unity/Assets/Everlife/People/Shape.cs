using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Everlife.Core;

namespace Everlife.People
{
    /// <summary>
    /// Values that are worked out once and then only read. Safe from several threads; the work itself runs outside the lock,
    /// so at worst two threads do it at the same time and the first result stays.
    /// </summary>
    internal sealed class Once<T> where T : class
    {
        readonly Dictionary<string, T> d = new Dictionary<string, T>(StringComparer.Ordinal);
        public T Get(string k, Func<T> make)
        {
            lock (d) if (d.TryGetValue(k, out var v)) return v;
            var n = make(); lock (d) { if (d.TryGetValue(k, out var v)) return v; d[k] = n; return n; }
        }
        public void Clear() { lock (d) d.Clear(); }
    }

    /// <summary>Math.hypot with three numbers, step by step as the browser does it.</summary>
    internal static class Num
    {
        public static double Hypot(double x, double y, double z)
        {
            x = Math.Abs(x); y = Math.Abs(y); z = Math.Abs(z); double max = Math.Max(x, Math.Max(y, z)); if (max == 0) return 0; double sum = 0, comp = 0;
            double n = x / max, s = n * n - comp, p = sum + s; comp = p - sum - s; sum = p; n = y / max; s = n * n - comp; p = sum + s; comp = p - sum - s; sum = p; n = z / max; s = n * n - comp; p = sum + s; sum = p;
            return Math.Sqrt(sum) * max;
        }
        /// <summary>The soft step used by the clothes and regions (may run backwards).</summary>
        public static double Sm(double a, double b, double t) { double k = Js.Clamp((t - a) / (b - a)); return k * k * (3 - 2 * k); }
    }

    /// <summary>
    /// Body form (src/render/people/shape.ts): summing the morph targets, fitting garments to the body, normals. Metres.
    /// Vertices 0 … 13379 are the visible body, the rest is a helper surface that carries clothes, eyes, teeth and brows.
    /// </summary>
    public static class Shaping
    {
        public const int Body = 13380;
        // baby, child, young, weight of old, size
        static readonly Dictionary<string, double[]> Age = new Dictionary<string, double[]>
        {
            { "ujszulott", new[] { 1, 0, 0, 0, 0.74 } }, { "ovodas", new[] { 0.5, 0.5, 0, 0, 0.98 } }, { "kisiskolas", new[] { 0.14, 0.86, 0, 0, 0.98 } }, { "kamasz", new[] { 0, 0.38, 0.62, 0, 1 } },
            { "ifjuFelnott", new[] { 0, 0, 1.0, 0, 1 } }, { "felnott", new[] { 0, 0, 0.86, 0.14, 1 } }, { "idos", new[] { 0, 0, 0.3, 0.7, 1 } }
        };
        static readonly string[] AgeName = { "baby", "child", "young", "old" };

        struct Pair { public string k; public double plus, minus; public Pair(string k, double p, double m) { this.k = k; plus = p; minus = m; } }
        static Pair G(string k, double p, double m) => new Pair(k, p, m);
        /// <summary>Strength of the sliders in both directions: the two ends must be clearly different.</summary>
        static readonly Pair[] Gain =
        {
            G("faceWidth", 0.75, 0.75), G("cheek", 1.1, 1.8), G("cheekFat", 1.1, 1.2), G("jaw", 0.9, 1.3), G("chin", 1, 1.6), G("chinLen", 0.7, 1.1), G("chinOut", 0.9, 1.1), G("forehead", 0.4, 0.6), G("doubleChin", 1, 0.6),
            G("eyeDist", 1.2, 1.4), G("eyeTilt", 2, 2), G("eyeOpen", 1.7, 2), G("eyeY", 0.9, 1.7), G("eyeFold", 2.6, 1), G("epicanthus", 1.6, 0.8), G("eyeBag", 1.4, 1.2), G("eyeSize", 1.7, 1.5),
            G("noseLen", 1.7, 1.2), G("noseWidth", 2.4, 1.7), G("noseTip", 4, 2.6), G("noseBridge", 1.9, 2.2), G("noseTurn", 2, 0.75), G("noseOut", 1.2, 0.9), G("nostril", 2.1, 2.2), G("noseCurve", 1.6, 1.8),
            G("mouthWidth", 1.4, 1.3), G("lipTop", 1.6, 1.3), G("lipBottom", 1.1, 1.2), G("mouthY", 0.9, 0.7), G("mouthCurve", 1.3, 1.5), G("cupid", 2, 2), G("earSize", 1, 0.9), G("earOut", 1.1, 1), G("earLobe", 1.2, 1.1), G("browTilt", 1, 0.9), G("browY", 1, 0.8)
        };
        /// <summary>The belly target is the other way round: its "plus" is the flat belly.</summary>
        static readonly Pair[] BodyGain = { G("shoulders", 1.2, 1.5), G("waist", 0.9, 0.7), G("hips", 0.8, 0.6), G("butt", 1, 0.9), G("neckW", 0.9, 0.9), G("arms", 1.1, 1.2), G("legs", 1, 1.1) };
        static readonly string[] HeadForms = { "hRound", "hSquare", "hOval", "hRect", "hTri", "hInv", "hDiamond", "earPoint" };

        /// <summary>Which morph targets with what strength. Hand-shaped spots are keys "S0|vertex|radius|mirrored|region" (0 … 2 = x, y, z).</summary>
        public static Map<double> Recipe(Appearance a, string stage, double preg = 0)
        {
            var m = Looks.FinalMorph(a); double belly = m("belly"); string g = a.baseBody; bool female = g == "female", male = g == "male"; var W = Age[stage]; double c = W[1], y = W[2], o = W[3]; var R = new Map<double>();
            void Add(string k, double w) { if (Math.Abs(w) > 0.004) R[k] = R[k] + w; }
            double fat = Js.Clamp(m("fat") * 0.85 + (stage == "felnott" ? 0.08 : stage == "idos" ? 0.1 : 0) + (female ? -0.34 : -0.28), -1, 1), mus = Js.Clamp(m("muscle") * 0.9 + (male ? -0.08 : 0.04), -1, 1), ex = Math.Max(1, Math.Abs(fat) + Math.Abs(mus));
            for (int i = 0; i < 4; i++)
            {
                double w = W[i]; if (w == 0) continue; string n = AgeName[i]; Add("caucasian_" + g + "_" + n, w); double F = Math.Abs(fat) / ex, M = Math.Abs(mus) / ex;
                Add(g + "_" + n + "_average_" + (fat > 0 ? "max" : "min"), w * F); Add(g + "_" + n + "_" + (mus > 0 ? "max" : "min") + "_average", w * M); Add(g + "_" + n + "_average_average", w * Math.Max(0, 1 - F - M));
            }
            double adult = y + o, young = 1 - adult;
            void Pm(string k, double v, double lim = 1.2) { v = Js.Clamp(v, -lim, lim); if (v > 0) Add(k + "+", v); else if (PeopleData.Has("T." + k + "-")) Add(k + "-", -v); }
            if (y != 0) Add("ideal_" + g + "+", y * (female ? 0.6 : 0.4));
            if (female) { double v = m("chest") * 0.8 + 0.06, w = c * 0.5 * adult; if (w != 0) Pm("cup_child", v * w); if (y != 0) Pm("cup_young", v * y); if (o != 0) Pm("cup_old", v * o); }
            else Pm("chestM", (m("chest") + Math.Max(0, m("muscle")) * 0.3) * adult);
            double f = 0.6 + 0.4 * adult; // finer differences on a child's face
            // the ready-made types count only partly, the sliders fully
            foreach (var q in Gain) { double own = a.morphs[q.k], v = own + (m(q.k) - own) * (female && (q.k == "jaw" || q.k == "chin" || q.k == "faceWidth") ? 0.22 : 0.45); if (v != 0) Pm(q.k, v * (v > 0 ? q.plus : q.minus) * f, 6); }
            Pm("eyeSize", (female ? 0.34 : 0.1) * f); Pm("mouthCurve", 0.15); Pm("eyeOpen", (Looks.IsKid(stage) ? 0.3 : 0.12) * f); Pm("browY", 0.3 * f); Pm("browTilt", (male ? 0.75 : 0.45) * f);
            foreach (var k in HeadForms) { double v = Js.Clamp(m(k), 0, 1) * f; if (v != 0) Add(k + "+", v); }
            if (female && y != 0) { Pm("jaw", -0.95 * y); Pm("chin", -0.55 * y); Pm("faceWidth", -0.38 * y); Pm("noseWidth", -0.12 * y); Pm("noseLen", -0.12 * y); Pm("browY", 0.2 * y); Pm("neckW", -0.45 * y); Pm("cheek", 0.15 * y); Pm("lipTop", 0.25 * y); Pm("lipBottom", 0.2 * y); }
            Pm("headAge", a.skin.wrinkles * 0.35 * adult);
            double bf = 0.35 + 0.65 * adult; Pm("shoulders", (male ? -0.45 : -0.95) * adult); Pm("waist", (female ? -0.3 : -0.12) * adult); Pm("arms", (female ? -0.25 : -0.2) * adult);
            foreach (var q in BodyGain) { double v = m(q.k); if (v != 0) Pm(q.k, v * (v > 0 ? q.plus : q.minus) * bf, 3); }
            if (belly != 0) Pm("belly", belly > 0 ? -belly * 0.8 * bf : -belly * 1.5 * bf, 3); if (preg != 0) Add("pregnant+", preg); Add("curl", 1 - young * 0.45);
            // parts shaped by hand
            if (a.sculpt != null) foreach (var q in a.sculpt) { string k = q.v + "|" + q.r.ToString("R", CultureInfo.InvariantCulture) + "|" + (q.m ? 1 : 0) + "|" + q.z; for (int i = 0; i < q.d.Length; i++) if (q.d[i] != 0) { string id = "S" + i + "|" + k; R[id] = R[id] + q.d[i] * (0.45 + 0.55 * adult); } }
            return R;
        }

        // ---- shaping by hand ----
        sealed class Zone { public int[] i; public float[] w, mi; }
        static readonly Once<Zone> Zones = new Once<Zone>(); static readonly Once<bool[]> Rigid = new Once<bool[]>();
        /// <summary>Eyeballs and teeth never move with a grabbed spot.</summary>
        static bool[] RigidPoints() => Rigid.Get("", () =>
        {
            var M = PeopleData.Meta; var r = new bool[M.N]; foreach (var k in new[] { "szem", "fog" }) foreach (ushort q in PeopleData.U16(M.extra[k].k + ".r")) if (q >= Body) r[q] = true;
            foreach (var k in new[] { "eyeL", "eyeR", "head", "headTop", "neck" }) foreach (int q in M.joints[k]) if (q >= Body) r[q] = true; return r;
        });
        /// <summary>Surroundings of a grabbed point: which vertices move, and how much (mi: the mirrored side).</summary>
        static Zone ZoneOf(string key) => Zones.Get(key, () =>
        {
            var pt = key.Split('|'); int v = int.Parse(pt[0], CultureInfo.InvariantCulture); double r = double.Parse(pt[1], CultureInfo.InvariantCulture); bool mir = pt[2] == "1"; var mask = pt.Length > 3 && pt[3] != "" ? Regions.Weights(pt[3]) : null;
            var B = PeopleData.I16("base"); double R = r * 1000, c0 = B[v * 3], c1 = B[v * 3 + 1], c2 = B[v * 3 + 2]; var rigid = RigidPoints(); var I = new List<int>(); var W = new List<float>(); var MI = new List<float>();
            double Fall(double d) { if (d >= 1) return 0; double q = 1 - d * d; return q * q; }
            for (int i = 0; i < PeopleData.Meta.N; i++)
            {
                if (rigid[i] || (mask != null && mask[i] < 0.004)) continue; double x = B[i * 3], y = (B[i * 3 + 1] - c1) / R, z = (B[i * 3 + 2] - c2) / R; if (Math.Abs(y) > 1 || Math.Abs(z) > 1) continue;
                double a = Fall(Num.Hypot((x - c0) / R, y, z)), b = mir ? Fall(Num.Hypot((x + c0) / R, y, z)) : 0; if (a + b < 0.002) continue; double n = Math.Max(1, a + b), q = mask != null ? mask[i] : 1; I.Add(i); W.Add((float)(a / n * q)); MI.Add((float)(b / n * q));
            }
            return new Zone { i = I.ToArray(), w = W.ToArray(), mi = MI.ToArray() };
        });

        // ---- finishing touches ----
        static double[] Mean(float[] P, int[] l) { double x = 0, y = 0, z = 0; foreach (int v in l) { x += (double)P[v * 3] / l.Length; y += (double)P[v * 3 + 1] / l.Length; z += (double)P[v * 3 + 2] / l.Length; } return new[] { x, y, z }; }
        /// <summary>Forearm, wrist, calf and ankle a little fuller, so limbs do not taper off.</summary>
        static void Limbs(Appearance a, float[] P, double adult)
        {
            var si = PeopleData.U8("si"); var sw = PeopleData.U8("sw"); var M = PeopleData.Meta; double[] At(string k) => Mean(P, M.joints[k]); bool f = a.baseBody == "female"; var m = Looks.FinalMorph(a);
            double g = 0.35 + 0.65 * adult, fa = Js.Clamp(m("forearm"), -1, 1) * 0.2, ca = Js.Clamp(m("calf"), -1, 1) * 0.2, up = Js.Clamp(m("muscle"), 0, 1) * 0.05;
            Func<double, double> arm = t => ((f ? 0.13 : 0.17) + up) * Math.Sin(Math.PI * Js.Clamp(t * 0.85 + 0.12)) + (f ? 0.08 : 0.12) * Js.Clamp(t) + fa, leg = t => ((f ? 0.035 : 0.07) + up) * Math.Sin(Math.PI * Js.Clamp(t * 0.8 + 0.14)) + (f ? 0.05 : 0.07) * Js.Clamp(t) + ca;
            var bone = new List<int>(); var A = new List<double[]>(); var B = new List<double[]>(); var K = new List<Func<double, double>>();
            for (int s = 0; s < 2; s++) { string e = s == 0 ? "L" : "R"; bone.Add(8 + s * 3); A.Add(At("fore" + e)); B.Add(At("hand" + e)); K.Add(arm); bone.Add(14 + s * 3); A.Add(At("shin" + e)); B.Add(At("foot" + e)); K.Add(leg); }
            for (int j = 0; j < 4; j++)
            {
                int b = bone[j]; var p = A[j]; double d0 = B[j][0] - p[0], d1 = B[j][1] - p[1], d2 = B[j][2] - p[2], L = d0 * d0 + d1 * d1 + d2 * d2;
                for (int v = 0; v < M.N; v++)
                {
                    double w = 0; for (int q = 0; q < 4; q++) if (si[v * 4 + q] == b) w += sw[v * 4 + q] / 255.0; if (w < 0.01) continue; int i = v * 3;
                    double t = ((P[i] - p[0]) * d0 + (P[i + 1] - p[1]) * d1 + (P[i + 2] - p[2]) * d2) / L, z = K[j](t) * w * g;
                    P[i] = (float)(P[i] + (P[i] - (p[0] + d0 * t)) * z); P[i + 1] = (float)(P[i + 1] + (P[i + 1] - (p[1] + d1 * t)) * z); P[i + 2] = (float)(P[i + 2] + (P[i + 2] - (p[2] + d2 * t)) * z);
                }
            }
        }
        sealed class Chest { public int[] v; public int[][] n; public double[] w; }
        static readonly Once<Chest> Chests = new Once<Chest>();
        static Chest ChestPoints() => Chests.Get("", () =>
        {
            var B = PeopleData.I16("base"); var rv = PeopleData.U16("b.rv"); var ix = PeopleData.U16("b.idx"); var T = PeopleData.Has("T.cup_young+") ? PeopleData.I16("T.cup_young+") : null; var I = PeopleData.Has("Ti.cup_young+") ? PeopleData.U16("Ti.cup_young+") : null;
            double c0 = 0, c1 = 0, c2 = 0; int m = 0; if (T != null) for (int i = 0; i < T.Length / 3; i++) { int v = I != null ? I[i] : i; if (v < Body && B[v * 3] > 0 && T[i * 3 + 2] > m) { m = T[i * 3 + 2]; c0 = B[v * 3]; c1 = B[v * 3 + 1]; c2 = B[v * 3 + 2]; } }
            double Near(int v) => Num.Hypot(Math.Abs((double)B[v * 3]) - c0, B[v * 3 + 1] - c1, B[v * 3 + 2] - c2);
            var keys = new List<int>(); var nb = new Dictionary<int, List<int>>(); var t = new int[3];
            if (m != 0) for (int i = 0; i < ix.Length; i += 3) { t[0] = rv[ix[i]]; t[1] = rv[ix[i + 1]]; t[2] = rv[ix[i + 2]]; foreach (int p in t) if (Near(p) < 480) { if (!nb.TryGetValue(p, out var s)) { nb[p] = s = new List<int>(); keys.Add(p); } foreach (int q in t) if (q != p && !s.Contains(q)) s.Add(q); } }
            return new Chest { v = keys.ToArray(), n = keys.Select(k => nb[k].ToArray()).ToArray(), w = keys.Select(k => Js.Clamp((480 - Near(k)) / 200)).ToArray() };
        });
        /// <summary>The surface of the chest is always smooth: nothing shows, not even under clothes. Must never be left out.</summary>
        static void Calm(float[] P)
        {
            var C = ChestPoints(); var o = new float[C.v.Length * 3];
            for (int r = 0; r < 9; r++)
            {
                for (int i = 0; i < C.v.Length; i++) { int q = C.v[i] * 3; var n = C.n[i]; for (int d = 0; d < 3; d++) { double s = 0, p = P[q + d]; foreach (int k in n) s += P[k * 3 + d]; o[i * 3 + d] = (float)(p + (s / n.Length - p) * C.w[i] * 0.8); } }
                for (int i = 0; i < C.v.Length; i++) { int q = C.v[i] * 3; P[q] = o[i * 3]; P[q + 1] = o[i * 3 + 1]; P[q + 2] = o[i * 3 + 2]; }
            }
        }

        public static BodyShape Shape(Appearance a, string stage, double preg = 0)
        {
            var M = PeopleData.Meta; int N = M.N; var b = PeopleData.I16("base"); var P = new float[N * 3]; for (int i = 0; i < P.Length; i++) P[i] = b[i]; var own = new List<KeyValuePair<string, float[]>>();
            foreach (var e in Recipe(a, stage, preg))
            {
                string k = e.Key; double w = e.Value;
                if (k[0] == 'S')
                {
                    int d = k[1] - '0'; double mir = d == 0 ? -1 : 1; var z = ZoneOf(k.Substring(3)); string id = k.Split('|')[4]; var O = P;
                    if (id != "") { O = null; foreach (var q in own) if (q.Key == id) O = q.Value; if (O == null) own.Add(new KeyValuePair<string, float[]>(id, O = new float[N * 3])); }
                    for (int j = 0; j < z.i.Length; j++) { int v = z.i[j] * 3 + d; O[v] = (float)(O[v] + w * (z.w[j] + z.mi[j] * mir)); } continue;
                }
                if (!PeopleData.Has("T." + k)) continue; var T = PeopleData.I16("T." + k);
                if (PeopleData.Has("Ti." + k)) { var I = PeopleData.U16("Ti." + k); for (int i = 0, j = 0; i < I.Length; i++, j += 3) { int v = I[i] * 3; P[v] = (float)(P[v] + T[j] * w); P[v + 1] = (float)(P[v + 1] + T[j + 1] * w); P[v + 2] = (float)(P[v + 2] + T[j + 2] * w); } }
                else for (int i = 0; i < P.Length; i++) P[i] = (float)(P[i] + T[i] * w);
            }
            // a part cannot be pulled beyond its limit, however many times it is grabbed
            foreach (var q in own) { double lim = Regions.Find(q.Key)?.lim ?? 60; var O = q.Value; for (int i = 0; i < P.Length; i += 3) { double l = Num.Hypot(O[i], O[i + 1], O[i + 2]); if (l < 0.01) continue; double f = lim * Math.Tanh(l / lim) / l; for (int d = 0; d < 3; d++) P[i + d] = (float)(P[i + d] + O[i + d] * f); } }
            var A = Age[stage]; Limbs(a, P, A[2] + A[3]); Calm(P);
            double s = 0.0001 * A[4] * a.height, lo = 1e9, hi = -1e9; for (int i = 0; i < P.Length; i++) P[i] = (float)(P[i] * s); for (int i = 1; i < Body * 3; i += 3) { if (P[i] < lo) lo = P[i]; if (P[i] > hi) hi = P[i]; } for (int i = 1; i < P.Length; i += 3) P[i] = (float)(P[i] - lo);
            var J = new Dictionary<string, double[]>(StringComparer.Ordinal); foreach (var j in M.joints) J[j.Key] = Mean(P, j.Value); J["hips"] = new[] { (J["thighL"][0] + J["thighR"][0]) / 2, (J["thighL"][1] + J["thighR"][1]) / 2, (J["thighL"][2] + J["thighR"][2]) / 2 };
            return new BodyShape { P = P, J = J, unit = s * (0.45 + 0.55 * (A[2] + A[3])), height = hi - lo, ground = 0, head = hi - lo - J["head"][1] };
        }

        // ---- fitting ----
        static readonly Once<float[]> Bases = new Once<float[]>();
        /// <summary>The base body as decimal numbers (0.1 mm units). Read only.</summary>
        public static float[] BaseBody() => Bases.Get("", () => { var b = PeopleData.I16("base"); var r = new float[b.Length]; for (int i = 0; i < r.Length; i++) r[i] = b[i]; return r; });
        /// <summary>Fits a garment, eye, beard… to the body: every point hangs on three body points plus an offset scaled with the body.</summary>
        public static float[] Fit(PieceRef p, float[] P)
        {
            var r = PeopleData.U16(p.k + ".r"); var w = PeopleData.I16(p.k + ".w"); var o = PeopleData.I16(p.k + ".o"); int n = r.Length / 3; var res = new float[n * 3]; var S = new double[3];
            for (int d = 0; d < 3; d++) { var s = p.sc[d]; S[d] = (s != null ? Math.Abs((double)P[(int)s[0] * 3 + d] - P[(int)s[1] * 3 + d]) / s[2] : 0.1) / 1000; }
            for (int j = 0; j < res.Length; j += 3) { int a = r[j] * 3, b = r[j + 1] * 3, c = r[j + 2] * 3; double x = w[j] / 1024.0, y = w[j + 1] / 1024.0, z = w[j + 2] / 1024.0; for (int d = 0; d < 3; d++) res[j + d] = (float)(P[a + d] * x + P[b + d] * y + P[c + d] * z + o[j + d] * S[d]); }
            return res;
        }
        /// <summary>How the points of a fitted piece move when the body points move by D.</summary>
        public static float[] FitDelta(PieceRef p, float[] D)
        {
            var r = PeopleData.U16(p.k + ".r"); var w = PeopleData.I16(p.k + ".w"); var o = new float[r.Length];
            for (int i = 0; i < o.Length; i += 3) for (int k = 0; k < 3; k++) { int v = r[i + k] * 3; double x = w[i + k] / 1024.0; o[i] = (float)(o[i] + D[v] * x); o[i + 1] = (float)(o[i + 1] + D[v + 1] * x); o[i + 2] = (float)(o[i + 2] + D[v + 2] * x); }
            return o;
        }
        public static float[] Normals(float[] P, ushort[] idx, ushort[] rv) { var N = new float[P.Length]; for (int i = 0; i + 2 < idx.Length; i += 3) Face(P, N, rv[idx[i]] * 3, rv[idx[i + 1]] * 3, rv[idx[i + 2]] * 3); return Unit(N); }
        public static float[] Normals(float[] P, int[] idx, ushort[] rv) { var N = new float[P.Length]; for (int i = 0; i + 2 < idx.Length; i += 3) Face(P, N, rv[idx[i]] * 3, rv[idx[i + 1]] * 3, rv[idx[i + 2]] * 3); return Unit(N); }
        static void Face(float[] P, float[] N, int a, int b, int c)
        {
            double ax = P[a], ay = P[a + 1], az = P[a + 2], x1 = P[b] - ax, y1 = P[b + 1] - ay, z1 = P[b + 2] - az, x2 = P[c] - ax, y2 = P[c + 1] - ay, z2 = P[c + 2] - az, nx = y1 * z2 - z1 * y2, ny = z1 * x2 - x1 * z2, nz = x1 * y2 - y1 * x2;
            Put(N, a, nx, ny, nz); Put(N, b, nx, ny, nz); Put(N, c, nx, ny, nz);
        }
        static void Put(float[] N, int v, double x, double y, double z) { N[v] = (float)(N[v] + x); N[v + 1] = (float)(N[v + 1] + y); N[v + 2] = (float)(N[v + 2] + z); }
        static float[] Unit(float[] N) { for (int i = 0; i < N.Length; i += 3) { double l = Num.Hypot(N[i], N[i + 1], N[i + 2]); if (l == 0) l = 1; N[i] = (float)(N[i] / l); N[i + 1] = (float)(N[i + 1] / l); N[i + 2] = (float)(N[i + 2] / l); } return N; }
        /// <summary>From body points to mesh vertices (a point on a texture seam appears more than once).</summary>
        public static float[] Expand(float[] P, ushort[] rv) { var o = new float[rv.Length * 3]; for (int i = 0; i < rv.Length; i++) { int v = rv[i] * 3; o[i * 3] = P[v]; o[i * 3 + 1] = P[v + 1]; o[i * 3 + 2] = P[v + 2]; } return o; }
        /// <summary>Movement of the body points for a facial expression, in metres.</summary>
        public static float[] Expression(IList<KeyValuePair<string, double>> mix, double scale)
        {
            var D = new float[PeopleData.Meta.N * 3];
            foreach (var m in mix) { var I = PeopleData.U16("Ti." + m.Key); var T = PeopleData.I16("T." + m.Key); double w = m.Value; for (int i = 0; i < I.Length; i++) for (int d = 0; d < 3; d++) { int v = I[i] * 3 + d; D[v] = (float)(D[v] + T[i * 3 + d] * w * scale * 0.0001); } }
            return D;
        }
    }
}
