using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Everlife.Core;
using Everlife.Geometry;

namespace Everlife.People
{
    // Port of src/render/people/sewn.ts: clothes cut from the body's own surface.
    //   Sewing.cs        garment descriptions, cutting lines, body cross-sections, mesh builder
    //   Sewing.Sew.cs    widening the body mesh into a garment (Sew, Unseam, SmoothNormals)
    //   Sewing.Skirt.cs  skirts, belts, shoe soles
    // Everything here is a pure function of its arguments and may run on background threads.
    // Vertex data in MeshData.Extra: aTint(3), aTwo(3), aCut(4), aF(4), aRib(1) as in the browser game, and the
    // skin as "si"/"sw" (4 each), the names Contracts.cs prescribes (three.js calls them skinIndex/skinWeight).

    /// <summary>Cutting lines on the base body's drawing, in decimetres (crotch -1, waist 1.8, bust 3.5, shoulders 5.2, neck 5.9).</summary>
    public sealed class Cut
    {
        public double? top, hem, curve, leg, legSide, sleeve, side, open, openTop, openLow;
        /// <summary>garbo, magasnyak, kerek, bo, hajo, v, negyzet, pant, szelespant, valltalan, nyakpant</summary>
        public string neck;
        /// <summary>Only a band along the neckline: gallér, kihajto, kapucni</summary>
        public string band;
        /// <summary>mokaszin, hegyes, szandal, papucs, belelt, pantos</summary>
        public string shoe;
        public Cut Clone() => (Cut)MemberwiseClone();
    }
    /// <summary>One piece of a sewn garment; kind "szoknya" is a SkirtPart, anything else a SewnPart.</summary>
    public abstract class GarmentPart { public string kind, fab; public double? ease; public int col; public double trim; public bool IsSkirt => this is SkirtPart; }
    public sealed class SewnPart : GarmentPart
    {
        public Cut cut; public double rank; public double loose, rib, cuff, legCuff, puffer, crease, flare, waist, @long, droop; public double? drop, ribTight, wrinkle;
        /// <summary>Shoe sole thickness; empty means 0.01.</summary>
        public double? sole; public double[] sleeve, leg;
        public SewnPart Clone() => (SewnPart)MemberwiseClone();
    }
    /// <summary>Heights are fractions: 1 = waist, 0 = sole.</summary>
    public sealed class SkirtPart : GarmentPart { public double top, hem, flare, folds, tight, tiers, slit, open, mermaid; public double? depth, rank; public bool sharp; }
    public sealed class SewingDef : IJsonFix
    {
        public List<string> extra; public List<GarmentPart> Parts { get; private set; } = new List<GarmentPart>();
        void IJsonFix.Fix(Map<object> raw)
        {
            foreach (var o in (List<object>)raw["parts"]) Parts.Add((o as Map<object>)?["kind"] as string == "szoknya" ? (GarmentPart)Json.To<SkirtPart>(o) : Json.To<SewnPart>(o));
        }
    }
    /// <summary>The SEWING and UNDER tables in full (Db.T.SEWING only has what the dress code needs).</summary>
    public static class Wardrobe
    {
        sealed class Tables { public Map<SewingDef> SEWING; public Map<SewnPart> UNDER; }
        static readonly object gate = new object(); static volatile Tables t;
        static Tables T { get { if (t == null) lock (gate) if (t == null) t = Db.More<Tables>(); return t; } }
        public static Map<SewingDef> Sewing => T.SEWING; public static Map<SewnPart> Under => T.UNDER;
    }

    public static partial class Sewing
    {
        /// <summary>Names of the skin attributes in MeshData.Extra.</summary>
        public const string SkinIndex = "si", SkinWeight = "sw";
        /// <summary>Skin indices of a mesh; also accepts the three.js name.</summary>
        internal static float[] Bones4(MeshData g) => g.Get(SkinIndex) ?? g.Get("skinIndex");
        public const int BodyVerts = 13380;
        const double Tau = Math.PI * 2;

        [MethodImpl(MethodImplOptions.AggressiveInlining)] internal static double Cl(double v, double a = 0, double b = 1) => v < a ? a : v > b ? b : v;
        [MethodImpl(MethodImplOptions.AggressiveInlining)] internal static double Lp(double a, double b, double t) => a + (b - a) * t;
        /// <summary>Smooth step; a may be larger than b.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)] internal static double Sm(double a, double b, double t) { double k = Cl((t - a) / (b - a)); return k * k * (3 - 2 * k); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)] internal static double Hyp(double x, double y) => Math.Sqrt(x * x + y * y);
        [MethodImpl(MethodImplOptions.AggressiveInlining)] internal static double Hyp(double x, double y, double z) => Math.Sqrt(x * x + y * y + z * z);

        // ---- cutting lines ----
        /// <summary>Where a point is along the arm (0 shoulder, 1 elbow, 2 wrist) and how far from the arm's axis.</summary>
        public static (double t, double d) ArmAt(double x, double y, double z)
        {
            double a = Math.Abs(x), bt = 0, bd = 99;
            Seg(0, 1.68, 5.25, 0.15, 3.13, 3.49, 0.13, a, y, z, ref bt, ref bd); Seg(1, 3.13, 3.49, 0.13, 4.31, 2.45, 1.76, a, y, z, ref bt, ref bd); return (bt, bd);
        }
        static void Seg(int k, double px, double py, double pz, double qx, double qy, double qz, double a, double y, double z, ref double bt, ref double bd)
        {
            double dx = qx - px, dy = qy - py, dz = qz - pz, L = dx * dx + dy * dy + dz * dz, t = ((a - px) * dx + (y - py) * dy + (z - pz) * dz) / L;
            t = k != 0 ? Math.Max(0, Math.Min(1.5, t)) : Cl(t); double d = Hyp(a - px - dx * t, y - py - dy * t, z - pz - dz * t); if (d < bd) { bd = d; bt = k + t; }
        }
        static bool IsArm(double a, double y, double d) => a > 1.62 + 0.16 * Sm(4.9, 3.4, y) && d < 0.95 && y > 0.9;

        /// <summary>Cutting lines on the base body (decimetres): positive where there is cloth.</summary>
        public static Func<double, double, double, double> CutFn(Cut c)
        {
            // read once, so that changing the description later cannot disturb a thread that is cutting
            double? top = c.top, hem = c.hem, leg = c.leg, sleeve = c.sleeve, side = c.side, open = c.open; double curve = c.curve ?? 0, legSide = c.legSide ?? 0, openTop = c.openTop ?? 0, openLow = c.openLow ?? 0; string n = c.neck, band = c.band, shoe = c.shoe;
            return (x, y, z) =>
            {
                double a = Math.Abs(x), v = 9;
                if (top.HasValue) v = Math.Min(v, top.Value - y);
                if (hem.HasValue) v = Math.Min(v, y - (hem.Value + curve * Sm(0.2, 1.7, a)));
                if (leg.HasValue && y < 0.6) v = Math.Min(v, y - (leg.Value + legSide * Sm(0.25, 1.85, a)));
                if (sleeve.HasValue) { var (t, d) = ArmAt(x, y, z); if (IsArm(a, y, d)) v = sleeve.Value < 0.02 ? Math.Min(v, 1.62 - a) : Math.Min(v, (sleeve.Value - t) * 2.28); }
                if (side.HasValue) v = Math.Min(v, y < 3.2 ? 2.35 - a : side.Value - 0.3 * Sm(3.4, 5.2, y) - a);
                bool f = z > 0.12;
                switch (n)
                {
                    case "garbo": v = Math.Min(v, 6.28 + (f ? 0.02 : 0.2) - y); break;
                    case "kerek": v = Math.Min(v, 5.42 + 0.34 * Sm(0.45, -0.35, z) + 0.8 * Sm(0.3, 0.85, a) + 4 * Sm(0.9, 1.25, a) - y); break;
                    case "bo": v = Math.Min(v, 5.1 + 0.5 * Sm(0.3, -0.35, z) + 1.0 * Sm(0.5, 1.15, a) + 4 * Sm(1.1, 1.4, a) - y); break;
                    case "hajo": v = Math.Min(v, 5.36 + 0.2 * Sm(0.3, -0.3, z) + 0.16 * Sm(0.2, 1.2, a) + 4 * Sm(1.12, 1.35, a) - y); break;
                    case "v": v = Math.Min(v, (f ? 4.35 + 1.42 * Math.Min(1, a / 0.82) : 5.5) + 4 * Sm(0.82, 1.2, a) - y); break;
                    case "negyzet": v = Math.Min(v, Math.Max(4.52 + 0.06 * Math.Cos(a * 2) - y, Math.Min(a - 0.92, 1.0)) + (f ? 0 : 0.35)); break;
                    case "pant": v = Math.Min(v, Math.Max((f ? 4.42 : 3.85) + 0.18 * Sm(0.35, 0.9, a) - 0.12 * Sm(1.1, 1.6, a) - y, 0.085 - Math.Abs(a - 0.98))); break;
                    case "szelespant": v = Math.Min(v, Math.Max((f ? 4.42 : 4.2) + 0.1 * Sm(0.4, 0.9, a) - y, 0.24 - Math.Abs(a - 0.98))); break;
                    case "valltalan": v = Math.Min(v, 4.52 - 0.14 * Sm(1, 2.4, a) - y); break;
                    case "nyakpant":
                        {
                            double e = Math.Max(Math.Max((f ? 3.95 : 3.4) - y, f || y > 5.3 ? 0.62 - 0.32 * Sm(4.1, 5.5, y) - Math.Abs(a - (0.72 - 0.42 * Sm(4.4, 5.6, y))) : -1), 0); if (e == 0 || double.IsNaN(e)) e = (f ? 3.95 : 3.4) - y;
                            v = Math.Min(Math.Min(v, e), y > 5.98 ? 5.98 - y : 9); break;
                        }
                    case "magasnyak": v = Math.Min(v, 5.95 - y); break;
                }
                if (open.HasValue && z > 0.05 && y < 6.6) v = Math.Min(v, a - (open.Value + openTop * Sm(3.4, 5.7, y) + openLow * Sm(2.6, -1, y)));
                if (!string.IsNullOrEmpty(band))
                {
                    bool lapel = band == "kihajto";
                    double w = band == "gallér" ? (n == "v" && f ? 1.15 * Sm(4.75, 5.05, y) : f ? 0.72 : 0.62) : lapel ? (f ? 0.95 * Sm(2.3, 4.3, y) * (1 - 0.35 * Sm(4.4, 4.6, y) * (1 - Sm(4.6, 4.85, y))) + 0.05 : 0.7) : (f ? 0.75 : 1.25);
                    v = Math.Min(v, w - v); if (y < (lapel ? 2.35 : 4.2)) v = -1;
                }
                if (!string.IsNullOrEmpty(shoe))
                {
                    double up = y < -5 ? 9 : -9;
                    switch (shoe)
                    {
                        case "mokaszin": v = Math.Min(-7.25 - y, Math.Max(-7.55 - y - 0.1 * Sm(0.2, 0.9, z), (z - 0.75) * 1.1)); break;
                        case "hegyes": v = Math.Max(Math.Max(-8.0 - y, (z - 1.25) * 1.1), Math.Min(0.055 - Math.Abs(y + 7.72 + 0.12 * z), 0.35 - z)); break;
                        case "pantos": v = Math.Max(Math.Max(-7.92 - y + 0.2 * Sm(0, -0.5, z), (z - 1.2) * 1.1), 0.09 - Math.Abs(z - 0.72)); break;
                        case "szandal": v = Math.Max(Math.Max(0.17 - Math.Abs(z - 1.4), Math.Min(0.07 - Math.Abs(y + 7.45), 1.2 - z)), Math.Min(0.06 - Math.Abs(z - 0.45 - (y + 8) * 0.2), 9)); break;
                        case "papucs": v = z - 0.45; break;
                        default: v = -6.35 - y; break;
                    }
                    v = Math.Min(v, up); if (shoe == "papucs") v = Math.Min(v, -7.2 - y);
                }
                return v;
            };
        }

        // ---- cross-sections of the body ----
        const int AN = 40, YN = 56;
        /// <summary>Outline of the trunk (R) and of trunk plus legs (L) per height, in AN directions.</summary>
        public sealed class Body { public double y0, dy; public float[] cz, R, L; }
        static int Zone(byte b) => b < 7 && b != 4 ? 1 : b >= 13 ? 2 : 0;
        /// <summary>si: the body's skin indices (PeopleData.U8("si")).</summary>
        public static Body Sections(BodyShape S, byte[] si)
        {
            var J = S.J; double y0 = J["footL"][1] - 0.02 * S.unit, top = J["neck"][1] + 0.05, dy = (top - y0) / (YN - 1), hipZ = J["hips"][2], legTop = J["thighL"][1] - 0.1 * S.unit; float[] P = S.P, cz = new float[YN], R = new float[YN * AN], L = new float[YN * AN], mn = new float[YN], mx = new float[YN];
            for (int j = 0; j < YN; j++) { mn[j] = 9; mx[j] = -9; }
            for (int i = 0; i < BodyVerts; i++) { if (Zone(si[i * 4]) == 0) continue; int j = (int)Math.Floor((P[i * 3 + 1] - y0) / dy + 0.5); if (j < 0 || j >= YN) continue; float z = P[i * 3 + 2]; if (z < mn[j]) mn[j] = z; if (z > mx[j]) mx[j] = z; }
            for (int j = 0; j < YN; j++) cz[j] = mx[j] > -9 ? (float)(((double)mn[j] + mx[j]) / 2) : j > 0 ? cz[j - 1] : (float)hipZ;
            for (int k = 0; k < 6; k++) for (int j = 1; j < YN - 1; j++) cz[j] = (float)((cz[j - 1] + cz[j] * 2.0 + cz[j + 1]) / 4);
            for (int i = 0; i < BodyVerts; i++)
            {
                int c = Zone(si[i * 4]); if (c == 0) continue; double f = (P[i * 3 + 1] - y0) / dy, x = P[i * 3]; bool trunk = c == 1 || f * dy + y0 > legTop; int j0 = (int)Math.Floor(f), j1 = (int)Math.Ceiling(f);
                for (int j = j0; j <= j1; j++)
                {
                    if (j < 0 || j >= YN) continue; double z = (double)P[i * 3 + 2] - cz[j], r = Hyp(x, z), a = ((Math.Atan2(x, z) / Tau + 1) % 1) * AN; int k0 = (int)Math.Floor(a); float rf = (float)r;
                    for (int k = k0; k <= k0 + 1; k++) { int q = j * AN + (k % AN); if (trunk && rf > R[q]) R[q] = rf; if (rf > L[q]) L[q] = rf; }
                }
            }
            Fill(R); Fill(L); return new Body { y0 = y0, dy = dy, cz = cz, R = R, L = L };
        }
        /// <summary>Directions no vertex fell into take the nearest neighbours' mean.</summary>
        static void Fill(float[] T)
        {
            for (int j = 0; j < YN; j++) for (int k = 0; k < AN; k++)
                {
                    if (T[j * AN + k] != 0) continue; double s = 0; int n = 0;
                    for (int e = 1; e < 6 && n == 0; e++) { double u = T[j * AN + (k - e + AN) % AN]; if (u != 0) { s += u; n++; } u = T[j * AN + (k + e) % AN]; if (u != 0) { s += u; n++; } }
                    T[j * AN + k] = n > 0 ? (float)(s / n) : j > 0 ? T[(j - 1) * AN + k] : 0.08f;
                }
        }
        internal static double At(float[] T, Body B, double a, double y)
        {
            double f = Cl((y - B.y0) / B.dy, 0, YN - 1.001); int j = (int)f; double v = f - j, g = ((a / Tau + 2) % 1) * AN; int k = (int)g; double u = g - k; int k1 = j * AN + k % AN, k2 = j * AN + (k + 1) % AN;
            return Lp(Lp(T[k1], T[k2], u), Lp(T[k1 + AN], T[k2 + AN], u), v);
        }
        /// <summary>Depth of the trunk's middle at a height.</summary>
        public static double ZAt(Body B, double y) { double f = Cl((y - B.y0) / B.dy, 0, YN - 1.001); int j = (int)f; return Lp(B.cz[j], B.cz[j + 1], f - j); }
        /// <summary>Distance of the trunk's surface from its middle in direction a (0 = front).</summary>
        public static double BodyAt(Body B, double a, double y) => At(B.R, B, a, y);
        /// <summary>The way cloth falls from the widest point downwards.</summary>
        static float[] Hang(float[] T, Body B, double from, double drop)
        {
            var H = (float[])T.Clone(); int j1 = Math.Min(YN - 1, (int)Math.Floor((from - B.y0) / B.dy + 0.5)); double k0 = drop * B.dy;
            for (int j = j1 - 1; j >= 0; j--) for (int k = 0; k < AN; k++) { int q = j * AN + k; H[q] = (float)Math.Max(H[q], H[q + AN] - k0); }
            var o = new float[H.Length];
            for (int r = 0; r < 3; r++) { Array.Copy(H, o, H.Length); for (int j = 0; j < YN; j++) for (int k = 0; k < AN; k++) { int q = j * AN + k; H[q] = (float)Math.Max(T[q], (o[q] * 2.0 + o[j * AN + (k + 1) % AN] + o[j * AN + (k + AN - 1) % AN]) / 4); } }
            return H;
        }

        /// <summary>three.js computeVertexNormals, also rounding to single precision at the same points.</summary>
        internal static float[] VertexNormals(float[] P, int[] I)
        {
            var N = new float[P.Length];
            for (int i = 0; i + 2 < I.Length; i += 3)
            {
                int a = I[i] * 3, b = I[i + 1] * 3, c = I[i + 2] * 3; double bx = P[b], by = P[b + 1], bz = P[b + 2], ux = P[c] - bx, uy = P[c + 1] - by, uz = P[c + 2] - bz, vx = P[a] - bx, vy = P[a + 1] - by, vz = P[a + 2] - bz, x = uy * vz - uz * vy, y = uz * vx - ux * vz, z = ux * vy - uy * vx;
                N[a] = (float)(N[a] + x); N[a + 1] = (float)(N[a + 1] + y); N[a + 2] = (float)(N[a + 2] + z); N[b] = (float)(N[b] + x); N[b + 1] = (float)(N[b + 1] + y); N[b + 2] = (float)(N[b + 2] + z); N[c] = (float)(N[c] + x); N[c + 1] = (float)(N[c + 1] + y); N[c + 2] = (float)(N[c + 2] + z);
            }
            for (int i = 0; i < N.Length; i += 3) { double l = Hyp(N[i], N[i + 1], N[i + 2]); l = l == 0 ? 1 : 1 / l; N[i] = (float)(N[i] * l); N[i + 1] = (float)(N[i + 1] * l); N[i + 2] = (float)(N[i + 2] * l); }
            return N;
        }

        /// <summary>
        /// Builds a mesh for the fabric material: colour, seam, place on the garment, bones. Name a vertex's bones with Bone() first,
        /// then call V(); at most eight bones, the four strongest are kept.
        /// </summary>
        public sealed class Mesher
        {
            const int F = 20; // floats per vertex: p3 n3 f4 cut rib si4 sw4
            float[] d = new float[F * 64]; int[] ix = new int[384]; int nv, ni; readonly int[] bi = new int[8]; readonly double[] bw = new double[8]; int nb;
            /// <summary>Number of vertices so far.</summary>
            public int Count => nv;
            public Mesher() { }
            public Mesher(int verts, int indices) { d = new float[F * Math.Max(1, verts)]; ix = new int[Math.Max(3, indices)]; }
            /// <summary>Adds a bone to the next vertex (kept sorted by weight; equal weights keep their order).</summary>
            public Mesher Bone(int b, double w) { int k = nb++; while (k > 0 && bw[k - 1] < w) { bi[k] = bi[k - 1]; bw[k] = bw[k - 1]; k--; } bi[k] = b; bw[k] = w; return this; }
            public int V(double x, double y, double z, double nx, double ny, double nz, double f0, double f1, double f2, double f3, double cut, double rib = 0)
            {
                if ((nv + 1) * F > d.Length) Array.Resize(ref d, d.Length * 2); int o = nv * F; var q = d;
                q[o] = (float)x; q[o + 1] = (float)y; q[o + 2] = (float)z; q[o + 3] = (float)nx; q[o + 4] = (float)ny; q[o + 5] = (float)nz; q[o + 6] = (float)f0; q[o + 7] = (float)f1; q[o + 8] = (float)f2; q[o + 9] = (float)f3; q[o + 10] = (float)cut; q[o + 11] = (float)rib;
                int m = Math.Min(4, nb); double t = 0; for (int k = 0; k < m; k++) t += bw[k]; if (t == 0) t = 1; for (int k = 0; k < 4; k++) { q[o + 12 + k] = k < m ? bi[k] : 0; q[o + 16 + k] = k < m ? (float)(bw[k] / t) : 0; }
                nb = 0; return nv++;
            }
            public void Tri(int a, int b, int c) { if (ni + 3 > ix.Length) Array.Resize(ref ix, ix.Length * 2); ix[ni++] = a; ix[ni++] = b; ix[ni++] = c; }
            /// <summary>R rows of C vertices from vertex "at".</summary>
            public void Grid(int R, int C, int at, bool wrap = true) { int w = C - (wrap ? 0 : 1); for (int i = 0; i < R - 1; i++) for (int j = 0; j < w; j++) { int a = at + i * C + j, b = at + i * C + (j + 1) % C, c = a + C, e = b + C; Tri(a, c, b); Tri(b, c, e); } }
            float[] Take(int at, int n) { var o = new float[nv * n]; for (int i = 0; i < nv; i++) for (int k = 0; k < n; k++) o[i * n + k] = d[i * F + at + k]; return o; }
            /// <summary>c0: colour, c1: pattern colour, c2: seam colour (c1 if left out); linear RGB.</summary>
            public MeshData Done(double[] c0, double[] c1, double[] c2 = null, bool normals = true)
            {
                var g = Bare(normals); c2 = c2 ?? c1; float[] t = new float[nv * 3], w = new float[nv * 3], c = new float[nv * 4];
                for (int i = 0; i < nv; i++) { for (int k = 0; k < 3; k++) { t[i * 3 + k] = (float)c0[k]; w[i * 3 + k] = (float)c1[k]; c[i * 4 + 1 + k] = (float)c2[k]; } c[i * 4] = d[i * F + 10]; }
                g.Set("aTint", t, 3); g.Set("aTwo", w, 3); g.Set("aCut", c, 4); g.Set("aF", Take(6, 4), 4); g.Set("aRib", Take(11, 1), 1); return g;
            }
            /// <summary>The first two F values as texture coordinates (vestments).</summary>
            internal float[] F01() => Take(6, 2);
            /// <summary>Only positions, normals, triangles and skin, for parts with a plain material.</summary>
            public MeshData Bare(bool normals = true)
            {
                var g = new MeshData { P = Take(0, 3), I = new int[ni] }; Array.Copy(ix, g.I, ni); g.N = normals ? VertexNormals(g.P, g.I) : Take(3, 3); g.Set(SkinIndex, Take(12, 4), 4); g.Set(SkinWeight, Take(16, 4), 4); return g;
            }
        }

        /// <summary>'#rrggbb' as linear RGB, like THREE.Color.</summary>
        public static double[] Linear(string hex)
        {
            Js.HexToRgb(hex, out int r, out int g, out int b); double L(int v) { double c = v / 255.0; return c < 0.04045 ? c * 0.0773993808 : Math.Pow(c * 0.9478672986 + 0.0521327014, 2.4); }
            return new[] { L(r), L(g), L(b) };
        }
    }
}
