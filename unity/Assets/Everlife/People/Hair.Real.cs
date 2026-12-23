using System;
using System.Threading.Tasks;
using Everlife.Core;
using Everlife.Geometry;

namespace Everlife.People
{
    // Hair of the realistic look. The styles (Hair.cs, Hair.Updo.cs) decide as ever where locks grow and how they fall; here every lock is made of many fine sheets of hair instead of a few broad ones:
    // a dense one at the bottom, narrower ones over it that each go their own way, thin ends, single stray hairs. Curls are spirals that turn around their own middle. Nothing here runs in the looks "PC" and "Telefon".
    // Extra data of the mesh (Shaders/HairReal.hlsl reads it):
    //   tangent (4)  direction of the hairs
    //   aTwo (3)     number of the sheet (0..1) · width / length of the sheet, negative if its picture is turned over · metres from the root
    //   aF (4)       how much light comes through the rest of the hair and past the head: average over all directions, and how it changes along the hair, outwards and sideways (see Openness)
    // Very short hair (Stubble) has uv.x = -1 - layer, uv.y = how thickly it grows, aTwo = place on the head.
    public static partial class HairMaker
    {
        /// <summary>Set once, before the first person is built, by the side that draws (Unity/HairLook.cs).</summary>
        public static bool Real;

        sealed partial class Builder
        {
            bool real; float[] T, E; Rand q; double fine; /* share of the full number of sheets and points */ Grow curls; Path grown;
            /// <summary>Pieces of hair for the light calculation: place and size (4 numbers each).</summary>
            float[] D; int nd;
            void StartReal(double detail) { real = true; fine = detail >= 0.9 ? 1 : Math.Max(0.35, detail * 0.8); if (T == null) { T = new float[W.Length * 4]; E = new float[W.Length * 3]; D = new float[1 << 16]; } q = new Rand(4711); nd = 0; grown = null; }
            void RealRoom() { if (T.Length < W.Length * 4) { Array.Resize(ref T, W.Length * 4); Array.Resize(ref E, W.Length * 3); } }
            void Extra(in V3 t, double a, double b, double c) { int i = nv - 1; T[i * 4] = (float)t.x; T[i * 4 + 1] = (float)t.y; T[i * 4 + 2] = (float)t.z; T[i * 4 + 3] = 1; E[i * 3] = (float)a; E[i * 3 + 1] = (float)b; E[i * 3 + 2] = (float)c; }
            void Mass(in V3 p, double area) { if (nd + 4 > D.Length) Array.Resize(ref D, D.Length * 2); D[nd] = (float)p.x; D[nd + 1] = (float)p.y; D[nd + 2] = (float)p.z; D[nd + 3] = (float)area; nd += 4; }
            double Q(double a, double b) => a + (b - a) * q.Next();
            double Q0(double v) => (q.Next() - 0.5) * 2 * v;
            /// <summary>How many: the part behind the comma decides by chance.</summary>
            int Some(double n) { int i = (int)n; return i + (q.Next() < n - i ? 1 : 0); }
            /// <summary>Natural hair gets darker and stronger in colour together, as if there were more of the dye in it.</summary>
            static V3 Toned(in V3 c, double t) => new V3(Math.Pow(Math.Max(1e-4, c.x), 1 + t), Math.Pow(Math.Max(1e-4, c.y), 1 + t), Math.Pow(Math.Max(1e-4, c.z), 1 + t));

            struct Sheet
            {
                /// <summary>Sideways and outwards from the path of the lock; sway: wanders off its way towards the tip; roll: turned about itself; cut: share of the length; tone: darker (+) or lighter (-).</summary>
                public double w, side, up, sway, roll, cut, tone, shade, root, tip, bulge, from, to, turn, size; public HairSheet.Kind kind; public int cols; public bool hi, atOnce;
            }
            static Sheet New(HairSheet.Kind k, double w) => new Sheet { kind = k, w = w, cut = 1, shade = 1, root = 0.7, tip = 0.8, to = 1, size = 1, cols = 2 };

            /// <summary>A smooth curve through the points of a path.</summary>
            static V3 Curve(V3[] p, int n, int i, double t)
            {
                V3 b = p[i], c = p[i + 1], a = i > 0 ? p[i - 1] : b + (b - c), d = i + 2 < n ? p[i + 2] : c + (c - b); double t2 = t * t, t3 = t2 * t, w0 = -0.5 * t3 + t2 - 0.5 * t, w1 = 1.5 * t3 - 2.5 * t2 + 1, w2 = -1.5 * t3 + 2 * t2 + 0.5 * t, w3 = 0.5 * t3 - 0.5 * t2;
                return new V3(a.x * w0 + b.x * w1 + c.x * w2 + d.x * w3, a.y * w0 + b.y * w1 + c.y * w2 + d.y * w3, a.z * w0 + b.z * w1 + c.z * w2 + d.z * w3);
            }
            V3[] sp = new V3[128], sn = new V3[128]; double[] sl = new double[128];
            static readonly double[] Cover = { 0.95, 0.72, 0.5, 0.3, 0.15, 1 };

            /// <summary>One sheet of hair along the path.</summary>
            void Lay(Path path, in LockO o, in Sheet s, in Grow c)
            {
                int m = path.n; if (m < 2) return; var p = path.p; double L = 0; if (len.Length < m) len = new double[Math.Max(m, len.Length * 2)]; len[0] = 0; for (int i = 1; i < m; i++) len[i] = L += Dist(p[i], p[i - 1]); L *= s.cut; if (L < 0.0015 * k) return;
                bool curl = c.Curl != 0, wave = c.WaveLen != 0; double radius = c.Curl * k * s.size, pitch = c.Curl * 6.2 * k * (0.55 + 0.45 * s.size), ds = curl ? pitch / (fine > 0.9 ? 9 : 6.5) : wave ? Math.Min(c.WaveLen * k / (fine > 0.9 ? 10 : 7), 0.016 * k) : Math.Max(0.007 * k, Math.Min(0.02 * k, L / 9)) / Math.Max(0.6, fine);
                int n = (int)Math.Max(3, Math.Min(120, Math.Round(L / ds) + 1)), at = 0; if (sp.Length < n) { sp = new V3[n]; sn = new V3[n]; sl = new double[n]; }
                double p1 = q.Next() * 6.28, p2 = q.Next() * 6.28, p3 = q.Next() * 6.28, f1 = Q(38, 62) / k, f2 = Q(30, 70) / k; V3 last = default;
                for (int i = 0; i < n; i++)
                {
                    double a = (double)i / (n - 1), d = L * a; while (at < m - 2 && len[at + 1] < d) at++; double u = Js.Clamp((d - len[at]) / Math.Max(1e-6, len[at + 1] - len[at])); V3 x = Curve(p, m, at, u), t = Nor(Curve(p, m, at, Math.Min(1, u + 0.05)) - Curve(p, m, at, Math.Max(0, u - 0.05))), e; if (t.x == 0 && t.y == 0 && t.z == 0) t = Nor(p[at + 1] - p[at]);
                    if (o.hasOut) e = o.dir; else M.Out(x, out e); e = Across(e, t); if (i > 0) { e = Nor(Mad(e, last, 1.2)); e = Across(e, t); } last = e; V3 b = Nor(Crs(t, e)), y = e; double away = s.sway * Math.Pow(a, 1.4);
                    double lat = s.side * (s.atOnce ? 1 : Lerp(0.7, 1.2, a)) + away * Math.Sin(d * f1 + p1), up = s.up * (s.atOnce ? 1 : Smooth(0, 0.3, a)) + away * 0.6 * Math.Sin(d * f2 + p2);
                    if (wave) { double am = c.Wave * k * Smooth(0.03 * k, 0.12 * k, d) * s.size, w = d / (c.WaveLen * k) * 6.2832 + c.Ph + s.turn; lat += Math.Sin(w) * am; up += (Math.Cos(w) + 0.6) * am * 0.55; }
                    if (curl) { double am = radius * Smooth(0, 0.05 * k, d) * (1 + 0.22 * Math.Sin(d * 27 / k + p3)), w = d / pitch * 6.2832 + c.Ph + s.turn + 0.5 * Math.Sin(d * 19 / k + p3); double S = Math.Sin(w), C = Math.Cos(w); lat += S * am; up += (C + 1) * am; y = Nor(Mad(e * (C + 0.35), b, S)); }
                    x = Mad(Mad(x, b, lat), e, up); if (!o.hasOut) { double ed = M.Dist(x, out V3 en), lim = 0.0011 * k * Smooth(0, 0.01 * k, d) + 0.0004 * k + 0.0105 * Smooth(cy - 0.12 * k, cy - 0.2 * k, x.y); if (ed < lim) x = Mad(x, en, lim - ed); } sp[i] = x; sn[i] = y; sl[i] = a;
                }
                HairSheet.Column(s.kind, q.Next(), out double u0, out double u1); bool flip = q.Next() < 0.5; int st0 = nv, cols = s.cols; Room(n * cols, (n - 1) * (cols - 1) * 6); RealRoom(); double id = q.Next(), cr = Math.Cos(s.roll), sr = Math.Sin(s.roll), ratio = s.w / L * (flip ? -1 : 1) / Math.Max(0.05, s.to - s.from), cover = Cover[(int)s.kind];
                for (int i = 0; i < n; i++)
                {
                    double a = sl[i]; V3 x = sp[i], t = Nor(sp[i < n - 1 ? i + 1 : i] - sp[i > 0 ? i - 1 : 0]), y = Across(sn[i], t), b = Nor(Crs(t, y)); if (s.roll != 0) { V3 z = y * cr + b * sr; b = b * cr - y * sr; y = z; }
                    double ww = s.w * Lerp(s.root, 1, Smooth(0, 0.16, a)) * Lerp(1, s.tip, Smooth(0.5, 1, a)), d = L * a, dark = o.shade * s.shade * Lerp(0.72, 1, Smooth(0, 0.045 * k, d)) * Lerp(1, 1.06, Smooth(0.6, 1, a)); V3 col = Toned(Col(x.y, a, s.hi), s.tone);
                    for (int j = 0; j < cols; j++) { double u = (double)j / (cols - 1) * 2 - 1, h = cols > 2 ? ((1 - u * u) - 0.45) * ww * s.bulge : 0; Vert(Mad(Mad(x, b, u * ww * 0.5), y, h), Nor(Mad(y, b, u * 0.65)), Lerp(u0, u1, (flip ? -u : u) * 0.5 + 0.5), Lerp(s.from, s.to, a), col, dark); Extra(t, id, ratio, d / k); }
                    if (i > 0) { double piece = ww * Dist(x, sp[i - 1]) * cover; V3 half = V3.Lerp(x, sp[i - 1], 0.5); if (cols > 2) { Mass(Mad(half, b, ww * 0.28), piece / 2); Mass(Mad(half, b, -ww * 0.28), piece / 2); } else Mass(half, piece); }
                }
                for (int i = 0; i < n - 1; i++) for (int j = 0; j < cols - 1; j++) { int a = st0 + i * cols + j, b = a + cols; Tri(a, a + 1, b); Tri(a + 1, b + 1, b); }
            }

            /// <summary>A lock: as many sheets as its width asks for. air: how loosely they lie; cover: 0 = without the dense sheet.</summary>
            void Bundle(Path path, double w, in LockO o, double air, double cover = 1)
            {
                Grow c = ReferenceEquals(path, grown) ? curls : default; if (path.n < 2) return; double tone = Q0(0.14), mm = w / (0.001 * k), few = fine; bool glow = o.hi; bool Bright() => melir && q.Next() < (glow ? 0.7 : 0.12);
                if (c.Curl != 0)
                { // a ringlet: ribbons of hair wound around the same middle, a looser one outside, a stray hair
                    int bands = few > 0.9 ? 3 : 2; double turn = q.Next() * 6.28, wide = c.Curl * k * (few > 0.9 ? 1.55 : 2.0); for (int i = 0; i < bands; i++) { var s = New(i == 0 ? HairSheet.Kind.Medium : q.Next() < 0.6 ? HairSheet.Kind.Medium : HairSheet.Kind.Thin, wide * Q(0.8, 1.15)); s.turn = turn + i * 6.28 / bands + Q0(0.4); s.size = Q(0.62, 0.95); s.side = Q0(w * 0.12); s.sway = 0.004 * k; s.cut = Q(0.86, 1.04 - i * 0.04); s.tone = tone + Q0(0.1); s.shade = 0.96 + 0.1 * q.Next(); s.root = 0.55; s.tip = 0.55; s.hi = Bright(); Lay(path, o, s, c); }
                    for (int i = Some(1.1 * few * air); i > 0; i--) { var s = New(HairSheet.Kind.Wisp, Q(0.004, 0.0065) * k); s.turn = q.Next() * 6.28; s.size = Q(0.8, 1.25); s.side = Q0(w * 0.35); s.sway = 0.007 * k; s.cut = Q(0.75, 1.05); s.tone = tone + Q0(0.12); s.root = 0.8; s.hi = Bright(); Lay(path, o, s, c); }
                    for (int i = Some(0.7 * few * air); i > 0; i--) { var s = New(HairSheet.Kind.Stray, Q(0.0018, 0.0026) * k); s.turn = q.Next() * 6.28; s.size = Q(0.9, 1.7); s.side = Q0(w * 0.5); s.sway = 0.012 * k; s.cut = Q(0.7, 1.05); s.tone = tone + Q0(0.15); s.root = 1; s.tip = 1; Lay(path, o, s, c); }
                    return;
                }
                if (cover > 0) { var s = New(HairSheet.Kind.Dense, w * 0.94); s.cols = mm > 14 && few > 0.9 ? 4 : 3; s.bulge = Math.Min(o.bulge, 0.22); s.root = o.root; s.tip = Lerp(o.tip, 1, 0.35); s.tone = tone + 0.05; s.shade = 0.94; s.cut = Q(0.9, 0.98); s.turn = Q0(0.1); Lay(path, o, s, c); }
                double reach = w * 0.5; int full = Some(Math.Max(1, mm / 9.5) * Lerp(0.55, 1, few));
                for (int i = 0; i < full; i++) { var s = New(HairSheet.Kind.Medium, Math.Min(w, Q(0.0095, 0.0145) * k)); double u = full == 1 ? Q0(0.2) : ((i + 0.5) / full * 2 - 1) * 0.8 + Q0(0.18); s.cols = few > 0.9 && mm > 9 ? 3 : 2; s.bulge = 0.16; s.side = u * reach; s.up = Q(0.0004, 0.0024) * k * air + (1 - u * u) * w * 0.05; s.roll = u * 0.35 + Q0(0.22); s.sway = Q(0.001, 0.0035) * k * air; s.cut = Q(0.8, 1.03); s.tone = tone + Q0(0.1); s.shade = 0.95 + 0.1 * q.Next(); s.root = o.root; s.tip = Lerp(o.tip, 0.8, 0.4); s.turn = Q0(0.28); s.hi = Bright(); Lay(path, o, s, c); }
                for (int i = Some(mm / 15 * Math.Min(1.5, air) * few); i > 0; i--) { var s = New(q.Next() < 0.5 ? HairSheet.Kind.Thin : HairSheet.Kind.Wisp, Q(0.0045, 0.008) * k); s.side = Q0(reach * 1.15); s.up = Q(0.0012, 0.0045) * k * air; s.roll = Q0(0.6); s.sway = Q(0.002, 0.007) * k * air; s.cut = Q(0.7, 1.07); s.tone = tone + Q0(0.14); s.root = 0.8; s.tip = 0.6; s.turn = Q0(0.5); s.hi = Bright(); Lay(path, o, s, c); }
                for (int i = Some(mm / 42 * air * few); i > 0; i--) { var s = New(HairSheet.Kind.Stray, Q(0.0017, 0.0025) * k); s.side = Q0(reach * 1.3); s.up = Q(0.002, 0.008) * k * air; s.sway = Q(0.004, 0.014) * k * Math.Min(1.4, air); s.cut = Q(0.6, 1.08); s.tone = tone + Q0(0.15); s.root = 1; s.tip = 1; s.turn = Q0(0.8); Lay(path, o, s, c); }
            }
            /// <summary>What Lock does in the browser look: one strand of the given kind.</summary>
            void RealLock(Path path, double w, in LockO o)
            {
                if (o.kind == Kind.Tomott) { Bundle(path, w, o, 0.8); return; } if (path.n < 2) return; Grow c = ReferenceEquals(path, grown) ? curls : default; bool few = o.kind == Kind.Szal; double mm = w / (0.001 * k); int n = Some((few ? 1.4 : o.kind == Kind.Ritkas ? Math.Max(1.2, mm / 9) : Math.Max(1, mm / 9)) * Lerp(0.6, 1, fine));
                for (int i = 0; i < n; i++) { var s = New(few ? q.Next() < 0.5 ? HairSheet.Kind.Stray : HairSheet.Kind.Wisp : o.kind == Kind.Ritkas ? q.Next() < 0.6 ? HairSheet.Kind.Wisp : HairSheet.Kind.Thin : HairSheet.Kind.Medium, 0); s.w = k * (s.kind == HairSheet.Kind.Stray ? 0.0021 : s.kind == HairSheet.Kind.Wisp ? Q(0.003, 0.006) : Q(0.006, 0.011)); s.side = Q0(w * 0.5); s.up = Q(0, 0.0015) * k; s.roll = Q0(0.4); s.sway = Q(0.0005, 0.003) * k; s.cut = Q(0.7, 1.05); s.tone = Q0(0.16); s.root = 0.9; s.tip = Lerp(o.tip, 0.8, 0.5); s.turn = Q0(0.4); s.hi = melir && (o.hi ? q.Next() < 0.7 : false); Lay(path, o, s, c); }
            }

            // ---- closed shapes ----
            /// <summary>Round strand for braids, the inside of buns and ties. flat: how much flatter it is towards the head. wrap: number of fine sheets laid around it, which break up its outline.</summary>
            void RealTube(Path path, Func<double, double> radius, double shade, bool hi, V3? color, double flat = 1, double wrap = 0, double lean = 0)
            {
                int m = path.n, st0 = nv, ring = fine > 0.9 ? 14 : 10; var p = path.p; if (m < 2) return; Room(m * (ring + 1), (m - 1) * ring * 6); RealRoom(); V3 dir = new V3(0.2, 0.1, 1); double L = 0, id = q.Next(), tone = Q0(0.08); HairSheet.Column(HairSheet.Kind.Base, 0, out double u0, out double u1);
                for (int i = 0; i < m; i++)
                {
                    double s = (double)i / (m - 1), rr = radius(s); if (i > 0) L += Dist(p[i], p[i - 1]); double v = 0.04 + 0.5 * Math.Abs(L / (0.16 * k) % 2 - 1); V3 t = Nor(p[i < m - 1 ? i + 1 : i] - p[i > 0 ? i - 1 : 0]), n; if (flat != 1) { M.Out(p[i], out n); n = Across(n, t); } else n = Across(dir, t); V3 b = Crs(t, n), cc = color ?? Toned(Col(p[i].y, s, hi), tone); dir = n;
                    for (int j = 0; j <= ring; j++) { double a = (double)j / ring * 6.283185, ca = Math.Cos(a), sa = Math.Sin(a); V3 d = Mad(n * (ca * flat), b, sa), nn = Nor(Mad(n * (ca / flat), b, sa)), tt = lean == 0 ? t : Nor(Mad(t, Crs(nn, t), lean)); Vert(Mad(p[i], d, rr), nn, Lerp(u0, u1, 0.04 + 0.92 * Math.Abs((double)j / ring * 4 % 2 - 1)), v, cc, shade); Extra(tt, id, 0.02, 0.1); }
                    if (i > 0) Mass(V3.Lerp(p[i], p[i - 1], 0.5), 4 * rr * Dist(p[i], p[i - 1]));
                }
                for (int i = 0; i < m - 1; i++) for (int j = 0; j < ring; j++) { int a = st0 + i * (ring + 1) + j, b = a + ring + 1; Tri(a, a + 1, b); Tri(a + 1, b + 1, b); }
                if (wrap <= 0) return; var o = LockO.Std; o.shade = shade * 1.06; o.hi = hi; double mid2 = radius(0.5);
                for (int i = Some(wrap * Lerp(0.5, 1, fine)); i > 0; i--) { bool stray = q.Next() < 0.3; double a = Q0(1.9), rr = mid2 * Q(0.92, 1.05); var s = New(stray ? HairSheet.Kind.Stray : q.Next() < 0.5 ? HairSheet.Kind.Thin : HairSheet.Kind.Wisp, stray ? 0.002 * k : mid2 * Q(0.7, 1.1)); s.side = -Math.Sin(a) * rr; s.up = Math.Cos(a) * rr * flat; s.roll = -a; s.atOnce = true; s.sway = stray ? mid2 * Q(0.3, 0.9) : mid2 * 0.12; s.cut = Q(0.7, 1); s.tone = tone + Q0(0.12); s.root = s.tip = 0.9; s.hi = hi; Lay(path, o, s, default); }
            }

            /// <summary>The skin of the head under the hair, in layers of short single hairs: 0 = on the skin. tall = height of the uppermost, cover = how thickly they grow at (angle, share of the way to the hairline).</summary>
            void Stubble(int layers, double tall, Func<double, double, double> cover, double reach, double shade, Func<double, double, double> lift = null)
            {
                const int A = 72, R = 26; for (int l = 0; l < layers; l++)
                {
                    int st0 = nv; Room((A + 1) * (R + 1), A * R * 6); RealRoom(); for (int i = 0; i <= R; i++) for (int j = 0; j <= A; j++)
                        {
                            double az = (double)j / A * Math.PI * 2, u = (double)i / R, th = Math.Max(0.001, u * (M.Hairline(az) + reach)), h = 0.0006 * k + 0.004 * k * Smooth(1.7, 2.3, th) + (lift != null ? lift(az, u) : 0), up = layers > 1 ? tall * l / (layers - 1) : 0; V3 at = M.At(th, az, h), p = M.At(th, az, h + up), dn = Nor(M.At(th + 0.05, az, h) - at), n = Nor(p - mid), t = st == null ? Nor(Mad(dn, n, 0.6)) : Nor(Mad(Across(StyleComb(at, at), n), n, 0.35)); p = Mad(p, Across(t, n), up * 0.7);
                            Vert(p, Across(n, t), -1 - l, cover(az, u), Col(p.y, 0.05, false), shade * Lerp(0.8, 1.1, layers > 1 ? (double)l / (layers - 1) : 0.5)); Extra(t, (at.x - mid.x) / k, (at.y - mid.y) / k, (at.z - mid.z) / k);
                        }
                    for (int i = 0; i < R; i++) for (int j = 0; j < A; j++) { int a = st0 + i * (A + 1) + j, b = a + A + 1; Tri(a, b, a + 1); Tri(a + 1, b, b + 1); }
                }
            }

            /// <summary>How far a place belongs to the clipped sides and back of a style with a longer top.</summary>
            double Side(double az, double th) => Math.Max(Smooth(0.78, 0.95, th) * Smooth(0.36, 0.5, Math.Abs(Math.Sin(az))), Smooth(1.15, 1.3, th));
            void RealCap(double off, double front, double edge)
            {
                bool cut = st.sides != 0 && st.sides < 0.03; double Th(double az, double u) => u * (M.Hairline(az) + edge); double Up(double az, double u) { double ca = Math.Cos(az), f = ca > 0.2 ? Lerp(1, front, Smooth(0.2, 0.9, ca) * Smooth(0.3, 0.9, u)) : 1; return (0.0012 * k + off * f) * (1 - Smooth(0.55, 1, u)) * (cut ? 1 - Side(az, Th(az, u)) : 1); }
                Stubble(1, 0, (az, u) => Smooth(1, 0.88, u) * (cut ? 1 - 0.55 * Side(az, Th(az, u)) : 1), edge, 0.72, Up); if (cut) Stubble(fine > 0.9 ? 7 : 4, Math.Min(0.007, st.sides * 0.42) * k * (1 + lenK * 0.35), (az, u) => Smooth(1, 0.88, u) * Side(az, Th(az, u)), edge, 0.95, Up);
            }
            /// <summary>Fine short hairs along the hairline, fewer and fewer towards the skin: without them hair looks like a cap.</summary>
            void Downy()
            {
                bool half = st.half != null, parted = st.flow == "valaszt" || st.flow == "oldalra"; double halfY = st.half ?? 0; int n = (int)(900 * fine); for (int i = 0; i < n; i++)
                {
                    double az = (i + Q0(0.5)) / n * Math.PI * 2, ca = Math.Cos(az), x = 1 - Math.Sqrt(1 - q.Next()); V3 root = M.At(M.Hairline(az) * (0.92 + 0.115 * x), az, 0.0003); bool up = tied && !(half && root.y < cy + halfY * k), fix = parted && ca > 0.3 && !up, shaved = st.sides != 0 && ca < 0.55; if (shaved && st.sides < 0.03) continue;
                    var g = Grow.New(up ? Comb.TieShaky : fix ? Comb.Fixed : Comb.Style, Q(0.0008, 0.0035) * k); if (up) g.Dir = Near(root); else if (fix) g.Dir = Nor((root.x >= px ? 1 : -1) * Q(0.5, 1), Q(-0.1, 0.35), -1); g.Long(Q(0.012, 0.036) * k * (1 - 0.45 * x) * (shaved ? 0.5 : 1)); g.G = Q(0.05, 0.3); g.Face = true; g.Step = 0.004; g.Stiff = 0.5;
                    var p = Growing(root, g); bool one = q.Next() < 0.25 + 0.6 * x; var s = New(one ? HairSheet.Kind.Stray : HairSheet.Kind.Wisp, one ? 0.0019 * k : Q(0.0025, 0.0045) * k); s.sway = Q(0.0005, 0.003) * k; s.roll = Q0(0.5); s.tone = Q0(0.14) - 0.04; s.root = 0.9; s.tip = 0.7; s.shade = 1.12; Lay(p, LockO.Std, s, default);
                }
            }

            /// <summary>Clipped head ("nullas"): the browser look only paints a shadow on the skin.</summary>
            public MeshData Clipped(Hair h, BodyShape S, double detail, HeadMap map)
            {
                st = null; tied = two = false; Begin(map, S, false); StartReal(detail); R = new Rand(5); melir = false; lenK = h.length; c1 = Lin(h.color); paint = Paint.Plain; crown = M.At(0.42, Math.PI); double tall = (0.0032 + 0.0018 * Js.Clamp(h.length, -1, 1)) * k;
                Stubble(fine > 0.9 ? 7 : 4, tall, (az, u) => Smooth(1, 0.86, u), 0.0, 0.95); var m = FinishReal(); M = null; return m;
            }

            // ---- light inside the hair ----
            /// <summary>Directions and weights of a sphere (Lebedev, 14 points).</summary>
            static readonly double[] Way = Ways(); static double[] Ways() { var o = new double[14 * 4]; int n = 0; void Add(double x, double y, double z, double w) { o[n++] = x; o[n++] = y; o[n++] = z; o[n++] = w; } for (int s = -1; s <= 1; s += 2) { Add(s, 0, 0, 1 / 15.0); Add(0, s, 0, 1 / 15.0); Add(0, 0, s, 1 / 15.0); } double c = 1 / Math.Sqrt(3); for (int i = 0; i < 8; i++) Add((i & 1) != 0 ? c : -c, (i & 2) != 0 ? c : -c, (i & 4) != 0 ? c : -c, 0.075); return o; }
            /// <summary>
            /// How much light reaches every point of the hair from every side. The hair is spread into little cubes (9 mm); from 14 directions light runs through them and gets weaker with the hair it meets, as in smoke; head and neck stop it.
            /// Kept as average + direction of most light, which is enough: hair in the depth is dark, hair at the edge glows when the sun stands behind it, and no shadow has a hard edge.
            /// </summary>
            float[] Openness()
            {
                var o = new float[nv * 4]; if (nv == 0) return o; double g = 0.009 * k, x0 = 1e9, y0 = 1e9, z0 = 1e9, X = -1e9, Y = -1e9, Z = -1e9; for (int i = 0; i < nv * 3; i += 3) { x0 = Math.Min(x0, P[i]); X = Math.Max(X, P[i]); y0 = Math.Min(y0, P[i + 1]); Y = Math.Max(Y, P[i + 1]); z0 = Math.Min(z0, P[i + 2]); Z = Math.Max(Z, P[i + 2]); }
                x0 -= g * 1.5; y0 -= g * 1.5; z0 -= g * 1.5; int nx = (int)((X - x0) / g) + 3, ny = (int)((Y - y0) / g) + 3, nz = (int)((Z - z0) / g) + 3, N3 = nx * ny * nz; var f = new float[N3]; double unit = 0.55 / (g * g * g);
                for (int i = 0; i < nd; i += 4)
                {
                    double x = (D[i] - x0) / g - 0.5, y = (D[i + 1] - y0) / g - 0.5, z = (D[i + 2] - z0) / g - 0.5; int a = (int)Math.Floor(x), b = (int)Math.Floor(y), c = (int)Math.Floor(z); if (a < 0 || b < 0 || c < 0 || a > nx - 2 || b > ny - 2 || c > nz - 2) continue; float fx = (float)(x - a), fy = (float)(y - b), fz = (float)(z - c), w = (float)(D[i + 3] * unit); int n = (c * ny + b) * nx + a, up = nx, far = nx * ny;
                    f[n] += w * (1 - fx) * (1 - fy) * (1 - fz); f[n + 1] += w * fx * (1 - fy) * (1 - fz); f[n + up] += w * (1 - fx) * fy * (1 - fz); f[n + up + 1] += w * fx * fy * (1 - fz); f[n + far] += w * (1 - fx) * (1 - fy) * fz; f[n + far + 1] += w * fx * (1 - fy) * fz; f[n + far + up] += w * (1 - fx) * fy * fz; f[n + far + up + 1] += w * fx * fy * fz;
                }
                var map = M; double wall = 2.2 / g; Parallel.For(0, nz, c => { for (int b = 0; b < ny; b++) for (int a = 0; a < nx; a++) { double d = map.Dist(new V3(x0 + (a + 0.5) * g, y0 + (b + 0.5) * g, z0 + (c + 0.5) * g), out _); if (d < 0) f[(c * ny + b) * nx + a] += (float)(wall * Math.Min(1, -d / (g * 0.8))); } });
                float[][] part = new float[14][]; Parallel.For(0, 14, w => part[w] = Through(f, nx, ny, nz, Way[w * 4], Way[w * 4 + 1], Way[w * 4 + 2], g)); var s0 = new float[N3 * 4]; for (int w = 0; w < 14; w++) { var t = part[w]; float ww = (float)Way[w * 4 + 3], ax = (float)(Way[w * 4] * 3), ay = (float)(Way[w * 4 + 1] * 3), az = (float)(Way[w * 4 + 2] * 3); for (int i = 0; i < N3; i++) { float v = t[i] * ww; int e = i * 4; s0[e] += v; s0[e + 1] += v * ax; s0[e + 2] += v * ay; s0[e + 3] += v * az; } }
                for (int i = 0; i < nv; i++)
                {
                    int i3 = i * 3, i4 = i * 4; double x = (P[i3] + N[i3] * 0.002 - x0) / g - 0.5, y = (P[i3 + 1] + N[i3 + 1] * 0.002 - y0) / g - 0.5, z = (P[i3 + 2] + N[i3 + 2] * 0.002 - z0) / g - 0.5; int a = Math.Max(0, Math.Min(nx - 2, (int)Math.Floor(x))), b = Math.Max(0, Math.Min(ny - 2, (int)Math.Floor(y))), c = Math.Max(0, Math.Min(nz - 2, (int)Math.Floor(z))); float fx = (float)Js.Clamp(x - a), fy = (float)Js.Clamp(y - b), fz = (float)Js.Clamp(z - c); float v0 = 0, v1 = 0, v2 = 0, v3 = 0;
                    for (int e = 0; e < 8; e++) { int n = (((c + (e >> 2)) * ny + b + ((e >> 1) & 1)) * nx + a + (e & 1)) * 4; float w = ((e & 1) != 0 ? fx : 1 - fx) * ((e & 2) != 0 ? fy : 1 - fy) * ((e & 4) != 0 ? fz : 1 - fz); v0 += s0[n] * w; v1 += s0[n + 1] * w; v2 += s0[n + 2] * w; v3 += s0[n + 3] * w; }
                    V3 t = new V3(T[i4], T[i4 + 1], T[i4 + 2]), nn = new V3(N[i3], N[i3 + 1], N[i3 + 2]), s = Crs(t, nn); o[i4] = v0; o[i4 + 1] = (float)(v1 * t.x + v2 * t.y + v3 * t.z); o[i4 + 2] = (float)(v1 * nn.x + v2 * nn.y + v3 * nn.z); o[i4 + 3] = (float)(v1 * s.x + v2 * s.y + v3 * s.z);
                }
                return o;
            }
            /// <summary>Light coming from direction (x, y, z) through the cubes f, slice by slice; 1 = all of it arrives.</summary>
            static float[] Through(float[] f, int nx, int ny, int nz, double x, double y, double z, double g)
            {
                double ax = Math.Abs(x), ay = Math.Abs(y), az = Math.Abs(z); int nu, nv, nw, su, sv, sw; double u, v, w; // w = the axis it runs along most
                if (az >= ax && az >= ay) { nu = nx; nv = ny; nw = nz; su = 1; sv = nx; sw = nx * ny; u = x; v = y; w = z; } else if (ay >= ax) { nu = nx; nv = nz; nw = ny; su = 1; sv = nx * ny; sw = nx; u = x; v = z; w = y; } else { nu = ny; nv = nz; nw = nx; su = nx; sv = nx * ny; sw = 1; u = y; v = z; w = x; }
                float du = (float)(u / Math.Abs(w)), dv = (float)(v / Math.Abs(w)), step = (float)(g / Math.Abs(w) * 0.5); var sum = new float[f.Length]; int from = w > 0 ? nw - 1 : 0, dir = w > 0 ? -1 : 1;
                for (int s = 0; s < nw; s++)
                {
                    int c = from + dir * s, at = c * sw, prev = at - dir * sw; for (int b = 0; b < nv; b++) for (int a = 0; a < nu; a++)
                        {
                            int i = at + b * sv + a * su; float t = f[i] * step; if (s > 0) { float p = a + du, q = b + dv; if (p > 0 && q > 0 && p < nu - 1 && q < nv - 1) { int pi = (int)p, qi = (int)q; float fp = p - pi, fq = q - qi; int n = prev + qi * sv + pi * su; t += ((sum[n] + f[n] * step) * (1 - fp) + (sum[n + su] + f[n + su] * step) * fp) * (1 - fq) + ((sum[n + sv] + f[n + sv] * step) * (1 - fp) + (sum[n + sv + su] + f[n + sv + su] * step) * fp) * fq; } } sum[i] = t;
                        }
                }
                for (int i = 0; i < sum.Length; i++) sum[i] = (float)Math.Exp(-sum[i]); return sum;
            }
            MeshData FinishReal()
            {
                var m = Finish(); var t = new float[nv * 4]; var e = new float[nv * 3]; Array.Copy(T, t, t.Length); Array.Copy(E, e, e.Length); m.Set("tangent", t, 4); m.Set("aTwo", e, 3); m.Set("aF", Openness(), 4); real = false; grown = null; return m;
            }
        }
    }
}
