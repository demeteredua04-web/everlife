using System;
using System.Collections.Generic;
using Everlife.Core;
using Everlife.Geometry;

namespace Everlife.People
{
    // Materials (Part.material and Mesh.Material), all opaque; "units" is the depth offset that keeps thin pieces above the clothes
    // (three.js polygonOffsetFactor 0, polygonOffsetUnits as given; in Unity: Nearer() in Resources/Shaders/HairLit.hlsl, not ShaderLab's Offset, which counts differently on 32 bit float depth):
    //   ekszer-fem|#rrggbb      necklace, earring, bracelet metal: roughness 0.26, metalness 0.72, units -1000
    //   ekszer-gyongy|#f6efe4   pearl, watch face: roughness 0.22, clearcoat 0.6, sheen 0.6, units -1000
    //   ekszer-ko|#141416       black stone: roughness 0.18, clearcoat 0.7, units -1010
    //   gyuru-fem|#rrggbb       ring metal: roughness 0.25, metalness 0.72, no offset
    //   gyuru-ko|#141416        signet stone: roughness 0.12, clearcoat 0.8, no offset
    //   gyuru-kristaly|#eaf2f6  crystal: as gyuru-ko, but flat shaded (one normal per triangle)
    //   stola                   priest's stole: colours in Extra "color" (3, linear), roughness 0.6, both sides visible, units -850
    // Rings are mirrored by the original's own transform: their triangles are wound inwards while the normals point outwards. Draw them with culling off.
    // Meshes are not indexed. UVs are there except on rings and the stole. Rings move with the body points Part.near (also when the hand grips).
    public static partial class Jewels
    {
        const double TAU = 6.28318; const string Pearl = "ekszer-gyongy|#f6efe4", Stone = "ekszer-ko|#141416";

        /// <summary>Collects pieces into one mesh without shared vertices.</summary>
        sealed class Bag
        {
            float[] p = new float[4096 * 3], n = new float[4096 * 3], t; int v; public Bag(bool uv = true) { if (uv) t = new float[4096 * 2]; }
            public bool Any => v > 0;
            public void Add(MeshData g) => Add(g, M4.Identity);
            /// <summary>Adds a moved or turned (not stretched) copy.</summary>
            public void Add(MeshData g, M4 m)
            {
                int c = g.I != null ? g.I.Length : g.VertexCount; if ((v + c) * 3 > p.Length) { int s = Math.Max(v + c, p.Length / 3 * 2); Array.Resize(ref p, s * 3); Array.Resize(ref n, s * 3); if (t != null) Array.Resize(ref t, s * 2); }
                for (int i = 0; i < c; i++, v++) { int k = g.I != null ? g.I[i] : i; V3 a = m.Point(g.Pos(k)), b = m.Direction(g.Nor(k)).Normalized; p[v * 3] = (float)a.x; p[v * 3 + 1] = (float)a.y; p[v * 3 + 2] = (float)a.z; n[v * 3] = (float)b.x; n[v * 3 + 1] = (float)b.y; n[v * 3 + 2] = (float)b.z; if (t != null) { t[v * 2] = g.UV[k * 2]; t[v * 2 + 1] = g.UV[k * 2 + 1]; } }
            }
            public MeshData Mesh(string material) { Array.Resize(ref p, v * 3); Array.Resize(ref n, v * 3); if (t != null) Array.Resize(ref t, v * 2); return new MeshData { P = p, N = n, UV = t, Material = material }; }
        }
        static M4 Move(V3 p) { var m = M4.Identity; m.m03 = p.x; m.m13 = p.y; m.m23 = p.z; return m; }
        static M4 Turn(Quat q, V3 p) => M4.Compose(p, q, V3.One);
        static V3 At(double[] j) => new V3(j[0], j[1], j[2]);
        static Part Skinned(MeshData g, Func<double, int> bone) { int n = g.VertexCount; float[] si = new float[n * 4], sw = new float[n * 4]; for (int i = 0; i < n; i++) { si[i * 4] = bone(g.P[i * 3 + 1]); sw[i * 4] = 1; } g.Set("si", si, 4); g.Set("sw", sw, 4); return new Part { mesh = g, material = g.Material }; }
        /// <summary>A flattened link for curb chains; turn it with its x axis along the chain.</summary>
        static MeshData Link(double r, double U) => Prim.Torus(r * U, r * 0.36 * U, 5, 10).Scale(1.45, 0.95, 1).Rotate(0.55, 0, 0);

        // ---- rings ----
        struct RingOf { public char side; public int finger; public string kind; public RingOf(char s, int f, string k) { side = s; finger = f; kind = k; } }
        static RingOf[] RingsOf(string style)
        {
            switch (style)
            {
                case "karika": return new[] { new RingOf('R', 2, "sima") }; case "pecset": return new[] { new RingOf('R', 3, "ko") }; case "mintas": return new[] { new RingOf('L', 1, "minta") }; case "koves": return new[] { new RingOf('R', 2, "kristaly") };
                case "tobb": return new[] { new RingOf('L', 0, "ko"), new RingOf('L', 2, "minta"), new RingOf('R', 2, "sima"), new RingOf('R', 1, "minta") }; default: return new RingOf[0];
            }
        }
        public static List<Part> Rings(string style, string color, BodyShape S) => Rings(style, color, S, Fingers.RingAt);
        /// <summary>spot: where a ring sits (Fingers.RingAt); tests pass recorded places.</summary>
        public static List<Part> Rings(string style, string color, BodyShape S, Func<BodyShape, char, int, double, RingSpot> spot)
        {
            var o = new List<Part>(); double U = S.height / 1.72;
            foreach (var x in RingsOf(style))
            {
                string kind = x.kind; var q = spot(S, x.side, x.finger, kind == "ko" ? 0.27 : 0.3); if (q == null) continue; V3 d = At(q.d), up = new V3(x.side == 'L' ? 0.8 : -0.8, 0.55, 0), top = (up + d * -d.Dot(up)).Normalized, side = d.Cross(top); double r = q.r * 1.02, w = (kind == "sima" ? 0.0016 : 0.0026) * U; Bag G = new Bag(false), K = new Bag(false);
                void Hoop(double z, double t) => G.Add(Prim.Torus(r, t, 8, 36).Scale(1, 1, 1.5), Move(new V3(0, 0, z)));
                if (kind == "sima" || kind == "kristaly") Hoop(0, w * 0.62);
                else
                {
                    Hoop(-w * 0.8, w * 0.3); Hoop(w * 0.8, w * 0.3); Hoop(0, w * 0.45);
                    if (kind == "minta") { var b = Prim.Sphere(w * 0.42, 6, 5); for (int i = 0; i < 18; i++) { double a = i / 18.0 * TAU; G.Add(b, Move(new V3(Math.Cos(a) * (r + w * 0.42), Math.Sin(a) * (r + w * 0.42), 0))); } }
                }
                if (kind == "ko") { G.Add(Prim.Box(r * 1.25, r * 0.3, r * 1.4), Move(new V3(0, r * 1.12, 0))); K.Add(Prim.Box(r * 0.95, r * 0.32, r * 1.08), Move(new V3(0, r * 1.16, 0))); }
                if (kind == "kristaly") K.Add(Prim.Octahedron(r * 0.42, 1), Move(new V3(0, r * 1.3, 0)));
                var M = new M4 { m00 = side.x, m10 = side.y, m20 = side.z, m01 = top.x, m11 = top.y, m21 = top.z, m02 = d.x, m12 = d.y, m22 = d.z, m03 = q.c[0], m13 = q.c[1], m23 = q.c[2] }; int hand = x.side == 'L' ? 9 : 12;
                void Give(Bag b, string material) { if (!b.Any) return; var p = Skinned(b.Mesh(material).Apply(M), _ => hand); p.near = q.near; o.Add(p); }
                Give(G, "gyuru-fem|" + color); Give(K, kind == "ko" ? "gyuru-ko|#141416" : "gyuru-kristaly|#eaf2f6");
            }
            return o;
        }

        // ---- necklace, earrings, bracelets, stole ----
        /// <summary>
        /// geos: body first, then the clothes worn, with "si"; J: joints; U: height / 1.72; chest, hips: bone numbers; stole: its colour (#rrggbb) or null;
        /// Q: the body, for earrings; more: earring and bracelet styles; si: bone numbers of the body points (bracelets are only made when it is given).
        /// </summary>
        public static List<Part> Jewel(string style, string color, IList<MeshData> geos, Dictionary<string, double[]> J, double U, int chest, int hips, string stole = null, BodyShape Q = null, Everlife.Core.Jewel more = null, byte[] si = null)
        {
            var o = new List<Part>(); string metal = "ekszer-fem|" + color;
            if (style != "nincs") Necklace(o, style, metal, geos, J, U, chest);
            if (Q != null && !string.IsNullOrEmpty(more?.ear) && more.ear != "nincs") Earrings(o, more.ear, metal, Q);
            if (Q != null && si != null && !string.IsNullOrEmpty(more?.wrist) && more.wrist != "nincs") Bracelets(o, more.wrist, metal, geos, J, U);
            if (!string.IsNullOrEmpty(stole)) Stole(o, stole, geos, J, U, chest, hips);
            return o;
        }

        static void Necklace(List<Part> o, string style, string metal, IList<MeshData> geos, Dictionary<string, double[]> J, double U, int chest)
        {
            double ny = J["neck"][1], nz = J["neck"][2] + 0.02 * U; var S = Front(geos, ny - 0.34 * U, ny + 0.05 * U, U, 1); Bag L = new Bag(), P = new Bag(), K = new Bag();
            // from both sides of the neck down to the chest
            Catmull Line(double drop, double wide, double lift)
            {
                double cy = ny - drop * U; var pts = new V3[33]; for (int i = -16; i <= 16; i++) { double t = i / 16.0, a = Math.Abs(t), x = Math.Sign(t) * wide * U * Math.Pow(a, 0.8), y = cy + (ny + 0.012 * U - cy) * Math.Pow(a, drop < 0.06 ? 1.7 : 1.25), s = S(x, y); pts[i + 16] = new V3(x, y, a > 0.93 ? Math.Min(s, nz) : s + lift * U); } return new Catmull(pts);
            }
            double Chain(double drop, double r, double wide = 0.066, int links = 0, int beads = 0)
            { // returns its lowest height
                var c = Line(drop, wide, r + 0.0012); if (beads == 0) L.Add(Prim.Tube(c, 90, r * U, 6, false)); if (beads > 0) { var s = Prim.Sphere(r * U * 1.9, 8, 6); foreach (var p in c.SampleAt(beads)) P.Add(s, Move(p)); } if (links > 0) { var s = Prim.Sphere(r * U * 1.7, 6, 5); foreach (var p in c.SampleAt(links)) L.Add(s, Move(p)); } return ny - drop * U;
            }
            void Place(MeshData g, double y, double h, Bag to) => to.Add(g, Turn(Quat.Euler(-Math.Atan2(S(0, y - h * 0.4) - S(0, y + h * 0.4), h * 0.8), 0, 0), new V3(0, y, S(0, y) + 0.0045 * U)));
            void Cross(double drop, double h, bool orth, double r)
            {
                double cy = Chain(drop, r) - h * 0.45, w = h * 0.17; void Bar(double bw, double hh, double y, double rz = 0) { var b = Prim.Box(bw, hh, h * 0.12); if (rz != 0) b.Rotate(0, 0, rz); Place(b.Translate(0, y, 0), cy, h, L); }
                Bar(w, h, 0); Bar(h * 0.62, w, h * 0.16); if (orth) { Bar(h * 0.32, w * 0.8, h * 0.36); Bar(h * 0.38, w * 0.8, -h * 0.24, -0.35); }
            }
            void Disc(double drop, double r) { double y = Chain(drop, 0.0011) - r * U * 0.9; Place(Prim.Cylinder(r * U, r * U, 0.0022 * U, 28).Rotate(Math.PI / 2, 0, 0), y, r * 2 * U, L); Place(Prim.Torus(r * U * 0.92, 0.0011 * U, 6, 28).Translate(0, 0, 0.0012 * U), y, r * 2 * U, L); }
            // curb chain: flat links turned into each other
            void Curb(double drop, double r, int n) { var c = Line(drop, 0.066, r * 0.6 + 0.0012); var g = Link(r, U); for (int i = 0; i < n; i++) { double t = (i + 0.5) / n; var d = c.TangentAt(t); L.Add(g, Turn(Quat.Euler(0, 0, Math.Atan2(d.y, d.x)), c.PointAt(t))); } }
            void Plate(double drop) { double y = Chain(drop, 0.0011) - 0.013 * U; Place(Prim.Box(0.0125 * U, 0.02 * U, 0.0026 * U), y, 0.02 * U, L); Place(Prim.Box(0.0095 * U, 0.017 * U, 0.0034 * U), y, 0.02 * U, K); }
            switch (style)
            {
                case "pancel": Curb(0.075, 0.0032, 74); break; case "komedal": Plate(0.12); break; case "dupla": Curb(0.05, 0.0024, 88); Plate(0.13); break; case "lanc": Chain(0.075, 0.0012, 0.066, 60); break; case "medal": Disc(0.105, 0.0095); break;
                case "sziv":
                    {
                        double y = Chain(0.095, 0.0011) - 0.007 * U, q = 0.0085 * U; var l = new List<double[]>(21); void Curve(double x1, double y1, double x2, double y2, double x3, double y3) { double x0 = l.Count > 0 ? l[l.Count - 1][0] : 0, y0 = l.Count > 0 ? l[l.Count - 1][1] : -q; for (int i = l.Count > 0 ? 1 : 0; i <= 10; i++) { double t = i / 10.0, k = 1 - t; l.Add(new[] { k * k * k * x0 + 3 * k * k * t * x1 + 3 * k * t * t * x2 + t * t * t * x3, k * k * k * y0 + 3 * k * k * t * y1 + 3 * k * t * t * y2 + t * t * t * y3 }); } }
                        Curve(-q * 1.5, 0, -q * 0.9, q * 1.1, 0, q * 0.45); Curve(q * 0.9, q * 1.1, q * 1.5, 0, 0, -q); Place(Prim.Extrude(l, null, 0.002 * U), y, 0.016 * U, L); break;
                    }
                case "retegzett": Chain(0.045, 0.0017, 0.064, 44); Chain(0.085, 0.0011); Disc(0.13, 0.0085); break; case "gyongy": Chain(0.052, 0.0022, 0.064, 0, 46); break; case "karika": Chain(0.04, 0.0028, 0.064); break;
                case "nagykereszt": Cross(0.17, 0.085 * U, true, 0.0022); break; default: Cross(0.1, 0.034 * U, style == "ortodox", 0.0013); break;
            }
            Func<double, int> bone = _ => chest; if (L.Any) o.Add(Skinned(L.Mesh(metal), bone)); if (P.Any) o.Add(Skinned(P.Mesh(Pearl), bone)); if (K.Any) o.Add(Skinned(K.Mesh(Stone), bone));
        }

        static readonly object earGate = new object(); static volatile int[] lobes;
        /// <summary>The lowest point of each ear on the base body (right, left).</summary>
        static int[] Lobes()
        {
            if (lobes != null) return lobes; lock (earGate) { if (lobes != null) return lobes; var B = PeopleData.I16("base"); var r = new[] { -1, -1 }; for (int s = 0; s < 2; s++) { int m = int.MaxValue; for (int i = 0; i < HeadMap.N; i++) { int x = B[i * 3] * (s * 2 - 1), y = B[i * 3 + 1], z = B[i * 3 + 2]; if (x > 740 && y > 6600 && y < 7600 && z < 600 && y < m) { m = y; r[s] = i; } } } return lobes = r; }
        }
        static void Earrings(List<Part> o, string e, string metal, BodyShape Q)
        {
            Bag G = new Bag(), P = new Bag(); double k = Q.head / 0.235; var ears = Lobes();
            for (int n = 0; n < 2; n++)
            {
                int v = ears[n], s = n * 2 - 1; if (v < 0) continue; double x = Q.P[v * 3], y = Q.P[v * 3 + 1], z = Q.P[v * 3 + 2];
                void Hoop(double R, double r, double sq = 1) => G.Add(Prim.Torus(R * k, r * k, 10, 30).Scale(1, 1, sq), Turn(Quat.Euler(0, Math.PI / 2 - s * 0.25, 0), new V3(x + s * 0.0015 * k, y - R * k + 0.004 * k, z + 0.001 * k)));
                void Ball(double dy, double r, Bag to, double h = 1) => to.Add(Prim.Sphere(r * k, 12, 9).Scale(1, h, 1), Move(new V3(x + s * 0.003 * k, y + dy * k, z + 0.002 * k)));
                if (e == "karika") Hoop(0.0125, 0.0008); else if (e == "vastag") Hoop(0.0095, 0.0026, 1.35); else if (e == "gyongy") Ball(0.003, 0.0036, P); else { Ball(0.003, 0.0018, G); G.Add(Prim.Cylinder(0.0005 * k, 0.0005 * k, 0.022 * k, 5), Move(new V3(x + s * 0.003 * k, y - 0.009 * k, z + 0.002 * k))); Ball(-0.022, 0.0033, G, 1.6); }
            }
            Func<double, int> head = _ => 4; if (G.Any) o.Add(Skinned(G.Mesh(metal), head)); if (P.Any) o.Add(Skinned(P.Mesh(Pearl), head));
        }

        /// <summary>Outline of a wrist, sleeves included, at a distance from the hand joint.</summary>
        sealed class Wrist
        {
            const int N = 28; readonly float[] R = new float[N]; readonly double U; readonly V3 c; public readonly V3 d, u, v;
            public Wrist(IList<MeshData> geos, Dictionary<string, double[]> J, double U, char s, double back)
            {
                this.U = U; V3 h = At(J["hand" + s]); d = (At(J["fore" + s]) - h).Normalized; c = h + d * (back * U); u = d.Cross(new V3(0, 0, 1)).Normalized; v = d.Cross(u); int b0 = s == 'L' ? 8 : 11;
                foreach (var g in geos)
                {
                    var b = g.Get("si"); if (b == null) continue; var p = g.P; for (int i = 0, m = g.VertexCount; i < m; i++) { int w = (int)b[i * 4]; if (w != b0 && w != b0 + 1) continue; double x = p[i * 3] - c.x, y = p[i * 3 + 1] - c.y, z = p[i * 3 + 2] - c.z; if (Math.Abs(x * d.x + y * d.y + z * d.z) > 0.012 * U) continue; double a = x * u.x + y * u.y + z * u.z, e = x * v.x + y * v.y + z * v.z; int k = (int)Js.Round((Math.Atan2(e, a) / TAU + 1) * N) % N; R[k] = (float)Math.Max(R[k], Math.Min(0.055 * U, Js.Hypot(a, e))); }
                }
                for (int z = 0; z < 5; z++) { var o = (float[])R.Clone(); for (int i = 0; i < N; i++) R[i] = (float)Math.Max(R[i], ((double)o[(i + 1) % N] + o[(i + N - 1) % N]) / 2); }
            }
            /// <summary>Point around the wrist; wob: the band hangs a little unevenly (0 = level).</summary>
            public V3 Pt(double a, double off, double wob) { double i = (a / TAU + 1) % 1 * N; int k = (int)i; double r = R[k % N] * (1 - i + k) + R[(k + 1) % N] * (i - k) + off; return c + u * (Math.Cos(a) * r) + v * (Math.Sin(a) * r) + d * (wob != 0 ? Math.Sin(a + wob) * 0.004 * U : 0); }
        }
        static readonly double[] Edge = { 0 }, Band4 = { -1, -0.33, 0.33, 1 };
        static void Bracelets(List<Part> o, string w, string metal, IList<MeshData> geos, Dictionary<string, double[]> J, double U)
        {
            Bag G = new Bag(), D = new Bag(), K = new Bag();
            Wrist Band(char s, double back, double r, double wide, double wob = 0) { var a = new Wrist(geos, J, U, s, back); var pts = new V3[32]; for (int i = 0; i < 32; i++) pts[i] = a.Pt(i / 32.0 * TAU, (r + 0.0012) * U, wob); var g = Prim.Tube(new Catmull(pts, true), 64, r * U, 6, true); foreach (double e in wide != 0 ? Band4 : Edge) G.Add(g, Move(a.d * (e * wide * U))); return a; }
            void Beads(char s, double back, double r, int n, Bag to, bool oval = false)
            {
                var a = new Wrist(geos, J, U, s, back); var g = oval ? Link(r, U) : Prim.Sphere(r * U, 10, 8); double off = (r + 0.0012) * U;
                for (int i = 0; i < n; i++) { double t = (double)i / n * TAU; V3 p = a.Pt(t, off, 1); to.Add(g, oval ? Turn(Quat.Between(new V3(1, 0, 0), (a.Pt(t + 0.05, off, 1) - p).Normalized), p) : Move(p)); }
            }
            switch (w)
            {
                case "pancel": Beads('R', 0.012, 0.0034, 30, G, true); break; case "golyos": Beads('R', 0.014, 0.0042, 24, K); break; case "lanc": Band('R', 0.012, 0.0013, 0, 1); break; case "karperec": Band('R', 0.018, 0.0022, 0.0035); break;
                case "tobb": Band('R', 0.008, 0.0011, 0, 1); Band('R', 0.018, 0.002, 0); Band('R', 0.027, 0.0014, 0, 2.4); Band('L', 0.012, 0.0013, 0, 1); break;
                default:
                    { // watch
                        if (w == "oraslanc") { Beads('R', 0.012, 0.0032, 32, G, true); Beads('R', 0.026, 0.0038, 26, K); }
                        var a = Band('L', 0.02, 0.0016, 0.0042); double best = 0, by = -9; for (int i = 0; i < 32; i++) { double t = i / 32.0 * TAU, x = a.u.x * Math.Cos(t) + a.v.x * Math.Sin(t), y = a.u.y * Math.Cos(t) + a.v.y * Math.Sin(t); if (x * 0.8 + y * 0.6 > by) { by = x * 0.8 + y * 0.6; best = t; } }
                        V3 c = a.Pt(best, 0.0035 * U, 0); var q = Quat.Between(V3.Up, a.u * Math.Cos(best) + a.v * Math.Sin(best)); void Dial(double r, double h, double up, Bag to) => to.Add(Prim.Cylinder(r * U, r * U, h * U, 28).Translate(0, up * U, 0), Turn(q, c)); Dial(0.0135, 0.006, 0, G); Dial(0.0118, 0.0012, 0.0034, D); break;
                    }
            }
            void Give(Bag b, string material) { if (!b.Any) return; var g = b.Mesh(material); int n = g.VertexCount; float[] si = new float[n * 4], sw = new float[n * 4]; for (int i = 0; i < n; i++) { int f = g.P[i * 3] > 0 ? 8 : 11; si[i * 4] = f; si[i * 4 + 1] = f + 1; sw[i * 4] = 178 / 255f; sw[i * 4 + 1] = 77 / 255f; } g.Set("si", si, 4); g.Set("sw", sw, 4); o.Add(new Part { mesh = g, material = material }); }
            Give(K, Stone); Give(G, metal); Give(D, Pearl);
        }

        static readonly double[] StoleEdge = { -1, -0.8, 0.8, 1 };
        static void Stole(List<Part> o, string color, IList<MeshData> geos, Dictionary<string, double[]> J, double U, int chest, int hips)
        {
            double ny = J["neck"][1], top = ny - 0.012 * U, bot = ny - 0.9 * U, w0 = 0.042 * U, line = J["hips"][1] + 0.1 * U; const int R = 56; var V = Front(geos, ny - 0.95 * U, ny + 0.05 * U, U, 4); V3 C = HairMaker.Lin(color), G = HairMaker.Lin("#d9b45a"); int n = 2 * R * 18, at = 0; float[] pos = new float[n * 3], nor = new float[n * 3], col = new float[n * 3];
            void Row(int s, double t, out double y, out double cx, out double z) { y = top + (bot - top) * t; cx = s * (0.092 - 0.03 * Math.Min(1, t * 4)) * U; z = Math.Max(0, Math.Max(V(cx - w0, y), Math.Max(V(cx, y), V(cx + w0, y)))) + 0.004 * U; }
            void Vert(double cx, double y, double z, double u, V3 c) { pos[at] = (float)(cx + u * w0); pos[at + 1] = (float)y; pos[at + 2] = (float)z; nor[at] = (float)(u * 0.25); nor[at + 2] = 1; col[at] = (float)c.x; col[at + 1] = (float)c.y; col[at + 2] = (float)c.z; at += 3; }
            for (int s = -1; s <= 1; s += 2) for (int j = 0; j < R; j++)
                {
                    Row(s, (double)j / R, out double ay, out double ax, out double az); Row(s, (double)(j + 1) / R, out double by, out double bx, out double bz); bool gold = j > R - 4 || (j > R - 16 && j < R - 13);
                    for (int k = 0; k < 3; k++) { double u0 = StoleEdge[k], u1 = StoleEdge[k + 1]; V3 c = k != 1 || gold ? G : C; Vert(ax, ay, az, u0, c); Vert(bx, by, bz, u0, c); Vert(bx, by, bz, u1, c); Vert(ax, ay, az, u0, c); Vert(bx, by, bz, u1, c); Vert(ax, ay, az, u1, c); }
                }
            var g = new MeshData { P = pos, N = nor, Material = "stola" }; g.Set("color", col, 3); o.Add(Skinned(g, y => y > line ? chest : hips));
        }
    }
}
