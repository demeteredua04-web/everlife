using System;
using System.Collections.Generic;
using Everlife.Core;
using Everlife.Geometry;

namespace Everlife.Building
{
    /// <summary>Furniture used as scenery: draw the model of defId here.</summary>
    public sealed class Scenery { public string defId; public string[] colors; public V3 pos; public double scale, rotY; public bool cast; }
    /// <summary>Lawn, street, fence and the trees around the lot. Only changes when another lot is opened.</summary>
    public sealed class GroundMesh { public List<Piece> pieces = new List<Piece>(); public Instances posts; public List<Scenery> trees = new List<Scenery>(); }
    /// <summary>
    /// Blades of grass as instances. Blade i has 8 numbers in data: x, z, turn (radians), height, r, g, b (linear light), 0.
    /// Its place is x, -0.01, z; its scale 1.1, height, 1.1. Every cell in "cells" has "perCell" blades, one after the other.
    /// The browser version bends blades in the vertex shader (vH = height in the mesh 0..1, wp = the blade's place, uT = LotView.Wind):
    ///   sw = sin(uT*1.7 + wp.x*0.6 + wp.z*0.8)*0.035 + sin(uT*3.1 + wp.x*2.0)*0.012;  x += sw*vH*vH;  z += sw*0.6*vH*vH   (in the mesh's own space)
    /// and lights it with the upward normal, colour times mix(0.8, 1.15, vH); double sided, roughness 1, env 0.3.
    /// </summary>
    public sealed class GrassMesh
    {
        public const int Stride = 8; public MeshData blade; public float[] data; public int count, perCell; public List<Cell> cells = new List<Cell>();
        public M4 At(int i) => M4.Compose(new V3(data[i * Stride], -0.01, data[i * Stride + 1]), Quat.Axis(V3.Up, data[i * Stride + 2]), new V3(1.1, data[i * Stride + 3], 1.1));
    }

    public static partial class LotMesh
    {
        /// <summary>Where the storey n is drawn; its cells keep their stored z.</summary>
        public static V3 LevelOffset(Lot l, int n) => new V3(0, n * Lots.LevelH, -n * Lots.Stride(l));
        public static double WallHeight(Lot l) => l.wallH == 0 ? Lots.WallH : l.wallH;

        public static GroundMesh Ground(Lot l)
        {
            var o = new GroundMesh(); int w = l.size.w, d = l.size.d; var g = Batch.Rent();
            const string lawn = "floor|szonyegpadlo|#7d9f56|rep=70,70|rough=1|env=0.3", walk = "floor|beton|#cfc8ba|rep=60,1", road = "floor|beton|#6e6d6c|rep=50,3", line = "matt|#efe9da", post = "fa|#e8ddc8";
            g.Add(lawn, Prim.Plane(280, 280), M4.Compose(new V3(w / 2.0, -0.02, d / 2.0), Quat.Euler(-Math.PI / 2, 0, 0), V3.One));
            // pavement and street in front of the lot
            void Slab(double x, double z, double sx, double sz, double y, string m) => g.Box(m, sx, 0.08, sz, x, y - 0.04, z);
            Slab(w / 2.0, d + 1.1, 240, 1.8, 0.05, walk); Slab(w / 2.0, d + 5.4, 240, 6, 0.0, road); Slab(w / 2.0, d + 9.4, 240, 1.8, 0.05, walk); for (int i = -14; i < 15; i++) Slab(w / 2.0 + i * 4, d + 5.4, 1.7, 0.13, 0.012, line); g.Finish(o.pieces, false);
            // low picket fence, open at the gate
            int gate = Lots.GateX(l); var at = new List<M4>(); g = Batch.Rent();
            void Run(double ax, double az, double bx, double bz, bool skip = false)
            {
                double L = Js.Hypot(bx - ax, bz - az), a = Math.Atan2(-(bz - az), bx - ax); var q = Quat.Axis(V3.Up, a);
                for (double t = 0.1; t < L; t += 0.2) { double x = ax + (bx - ax) * t / L, z = az + (bz - az) * t / L; if (skip && x > gate - 1.6 && x < gate + 2.6) continue; at.Add(M4.Compose(new V3(x, 0.31, z), q, V3.One)); }
                for (int r = 0; r < 2; r++) for (int k = 0; k < (skip ? 2 : 1); k++)
                    {
                        double s = k == 0 ? ax : gate + 2.6, e = k == 0 ? gate - 1.6 : bx, len = skip ? e - s : L; if (len <= 0) continue;
                        g.Box(post, len, 0.05, 0.03, M4.Compose(new V3(skip ? (s + e) / 2 : (ax + bx) / 2, r == 0 ? 0.18 : 0.46, (az + bz) / 2), q, V3.One));
                    }
            }
            Run(-0.15, -0.15, w + 0.15, -0.15); Run(-0.15, d + 0.1, w + 0.15, d + 0.1, true); Run(-0.15, -0.15, -0.15, d + 0.1); Run(w + 0.15, -0.15, w + 0.15, d + 0.1); int rails = o.pieces.Count; g.Finish(o.pieces, true); for (int i = rails; i < o.pieces.Count; i++) o.pieces[i].receive = false;
            var pm = Prim.Box(0.09, 0.62, 0.025); pm.Material = post; o.posts = new Instances { mesh = pm, at = at.ToArray() };
            // trees in the distance
            var rnd = Js.Rng(77);
            for (int i = 0; i < 46; i++)
            {
                double a = rnd() * Math.PI * 2, R = Math.Max(w, d) * 0.75 + 6 + rnd() * 42, x = w / 2.0 + Math.Cos(a) * R, z = d / 2.0 + Math.Sin(a) * R; if ((x > -3 && x < w + 3 && z > -3 && z < d + 11) || (z > d - 1.5 && z < d + 12)) continue;
                string id = rnd() < 0.6 ? "fa" : "fenyo"; var c = rnd() < 0.5 ? new[] { "#6f5139", "#6a9649" } : new[] { "#5d4433", "#557f45" }; double sc = 0.9 + rnd() * 0.8; o.trees.Add(new Scenery { defId = id, colors = c, pos = new V3(x, 0, z), scale = sc, rotY = rnd() * 6 });
            }
            return o;
        }

        /// <summary>Grass on the free cells of the ground floor. Density: 0.25 low, 1 medium, 2 high quality; 0 gives null.</summary>
        public static GrassMesh Grass(Lot l, Rooms rooms, double density)
        {
            if (density <= 0) return null; int w = l.size.w, d = l.size.d, per = (int)Js.Round(46 * density); var occ = new HashSet<int>(); var r = Js.Rng(8);
            foreach (var o in l.objects.Values)
            {
                var f = Db.Obj[o.defId]; if (!((f.cat == "Kert" && (o.defId == "agyas" || o.defId == "medence")) || !f.outdoor) || f.layer == "wall" || f.layer == "ceiling" || o.on != null) continue;
                foreach (var c in Lots.Cells(o)) occ.Add(Lots.Idx(l, c));
            }
            var g = new GrassMesh { blade = Blade(), perCell = per };
            for (int z = 0; z < d; z++) for (int x = 0; x < w; x++) { int i = Lots.Idx(l, x, z); if (l.tiles[i] == null && !occ.Contains(i) && rooms.ids[i] <= 0) g.cells.Add(new Cell(x, z)); }
            g.count = g.cells.Count * per; var a = g.data = new float[g.count * GrassMesh.Stride]; int n = 0;
            foreach (var c in g.cells) for (int i = 0; i < per; i++, n += GrassMesh.Stride)
                {
                    double turn = r() * 6.28, px = c.x + r(), pz = c.z + r(), k = 0.8 + Math.Sin(px * 0.7) * Math.Sin(pz * 0.9) * 0.2, h = (0.07 + r() * 0.09) * k; a[n] = (float)px; a[n + 1] = (float)pz; a[n + 2] = (float)turn; a[n + 3] = (float)h;
                    double hue = 0.245 + (r() - 0.5) * 0.045, s = 0.36 + r() * 0.1, li = 0.27 + r() * 0.09, p = li <= 0.5 ? li * (1 + s) : li + s - li * s, q = 2 * li - p; a[n + 4] = (float)Hue(q, p, hue + 1.0 / 3); a[n + 5] = (float)Hue(q, p, hue); a[n + 6] = (float)Hue(q, p, hue - 1.0 / 3);
                }
            return g;
        }
        static double Hue(double p, double q, double t) { if (t < 0) t += 1; if (t > 1) t -= 1; return t < 1.0 / 6 ? p + (q - p) * 6 * t : t < 0.5 ? q : t < 2.0 / 3 ? p + (q - p) * 6 * (2.0 / 3 - t) : p; }
        static MeshData Blade()
        {
            var m = new MeshData { P = new float[27], N = new float[27], UV = new float[18], Material = "grass" }; int k = 0; void V(double x, double y, double z, double u, double v) { m.P[k * 3] = (float)x; m.P[k * 3 + 1] = (float)y; m.P[k * 3 + 2] = (float)z; m.N[k * 3 + 1] = 1; m.UV[k * 2] = (float)u; m.UV[k * 2 + 1] = (float)v; k++; }
            for (int b = 0; b < 3; b++) { double a = b * 2.1, dx = Math.Cos(a) * 0.016, dz = Math.Sin(a) * 0.016, ox = Math.Cos(a * 1.7) * 0.035, oz = Math.Sin(a * 1.7) * 0.035, lx = Math.Cos(a + 1) * 0.045, lz = Math.Sin(a + 1) * 0.045; V(ox - dx, 0, oz - dz, 0, 0); V(ox + dx, 0, oz + dz, 1, 0); V(ox + lx, 1, oz + lz, 0.5, 1); }
            return m;
        }

        // ---- floors ----
        static bool InHole(List<Rect3> H, int x, int z) { if (H != null) foreach (var h in H) if (x + 0.5 > h.x0 && x + 0.5 < h.x1 && z + 0.5 > h.z0 && z + 0.5 < h.z1) return true; return false; }
        /// <summary>All storeys: floor tiles, and for upper ones the slab with its edge, stair opening and railings.</summary>
        public static List<LevelMesh> Floors(Lot l, Rooms rooms) { var r = new List<LevelMesh>(); for (int n = 0; n < Lots.Levels(l); n++) r.Add(Floor(l, rooms, n)); return r; }
        /// <summary>One storey only, for when a single floor was painted.</summary>
        public static LevelMesh Floor(Lot l, Rooms rooms, int n)
        {
            var o = new LevelMesh { level = n, offset = LevelOffset(l, n) }; int S = Lots.Stride(l); var H = n > 0 ? Lots.HolesOn(l, n) : null; if (n > 0) Slab(l, n, H, o); var b = Batch.Rent();
            for (int z = n * S; z < n * S + l.size.d; z++) for (int x = 0; x < l.size.w; x++)
                {
                    int i = Lots.Idx(l, x, z); var t = l.tiles[i]; bool room = rooms.ids[i] > 0; if (n > 0 && (t == null || InHole(H, x, z))) continue; if (t == null && !room) continue; double y = room ? 0.004 : 0.002;
                    b.Quad(t != null ? Mats.Surface(t.pattern, t.color, true) : "floor|beton|#cbbfa9", new V3(x, y, z + 1), new V3(x + 1, y, z + 1), new V3(x + 1, y, z), new V3(x, y, z), V3.Up, x / 2.0, -(z + 1) / 2.0, (x + 1) / 2.0, -(z + 1) / 2.0, (x + 1) / 2.0, -z / 2.0, x / 2.0, -z / 2.0);
                }
            b.Finish(o.pieces, false); return o;
        }

        static void Slab(Lot l, int n, List<Rect3> H, LevelMesh o)
        {
            int S = Lots.Stride(l), z0 = n * S; var W = l.walls; const string under = "matt|#f4eee2", edge = "matt|#e2d8c6"; double t = Lots.LevelH - WallHeight(l); bool Tile(int x, int z) => Lots.In(l, x, z) && l.tiles[Lots.Idx(l, x, z)] != null;
            var high = new HashSet<Cell>(); foreach (var s in Lots.StairsOf(l)) if (Lots.LevelOf(l, Lots.Center(s).z) == n - 1) high.Add(Lots.StairPlan(l, s).high);
            var bars = new List<M4>(); var rails = new List<M4>(); M4 M(double x, double y, double z, double sx, double sy, double sz) => M4.Compose(new V3(x, y, z), Quat.Identity, new V3(sx, sy, sz)); var b = Batch.Rent();
            for (int z = z0; z < z0 + l.size.d; z++) for (int x = 0; x < l.size.w; x++)
                {
                    if (!Tile(x, z)) continue; bool isHole = InHole(H, x, z); if (!isHole) b.Quad(under, new V3(x, -t, z), new V3(x + 1, -t, z), new V3(x + 1, -t, z + 1), new V3(x, -t, z + 1), new V3(0, -1, 0), 0, 0, 1, 0, 1, 1, 0, 1);
                    for (int k = 0; k < 4; k++)
                    {
                        int dx = k == 0 ? 1 : k == 1 ? -1 : 0, dz = k == 2 ? 1 : k == 3 ? -1 : 0; bool gone = !Tile(x + dx, z + dz), rim = !isHole && InHole(H, x + dx, z + dz); if (!gone && !rim) continue;
                        bool v = dx != 0, B = dx + dz > 0; int line = v ? x + (dx > 0 ? 1 : 0) : z + (dz > 0 ? 1 : 0), a = v ? z : x; char c0 = v ? 'v' : 'h'; Wall w = W[Lots.WallKey(c0, v ? line : x, v ? z : line)], src = w ?? W[Lots.WallKey(c0, v ? line : x, (v ? z : line) - S)];
                        string mat = gone && src != null ? Mats.Surface(B ? src.patternB : src.patternA, B ? src.colorB : src.colorA, false) : edge; double off = line + (gone ? (dx + dz) * (Lots.WallT + (src != null ? 0.001 : 0)) : 0), e = gone ? Lots.WallT : 0;
                        V3 P(double u, double y) => v ? new V3(off, y, u) : new V3(u, y, off); b.Quad(mat, P(a - e, -t), P(a + 1 + e, -t), P(a + 1 + e, 0.004), P(a - e, 0.004), new V3(dx, 0, dz), a / 2.0, 0, (a + 1) / 2.0, 0, (a + 1) / 2.0, t / 2, a / 2.0, t / 2, v ? B : !B);
                        if (gone && w == null)
                        {
                            double lo = dx + dz > 0 ? line : off, hi = dx + dz > 0 ? off : line, u0 = a - e, u1 = a + 1 + e; V3 q0, q1, q2, q3; const double y = 0.003;
                            if (v) { q0 = new V3(lo, y, u1); q1 = new V3(hi, y, u1); q2 = new V3(hi, y, u0); q3 = new V3(lo, y, u0); } else { q0 = new V3(u0, y, hi); q1 = new V3(u1, y, hi); q2 = new V3(u1, y, lo); q3 = new V3(u0, y, lo); }
                            b.Quad(edge, q0, q1, q2, q3, V3.Up, a / 2.0, 0, (a + 1) / 2.0, 0, (a + 1) / 2.0, t / 2, a / 2.0, t / 2);
                        }
                        if (w != null || isHole || (rim && high.Contains(new Cell(x, z)))) continue; double r = line - (dx + dz) * 0.05, c = a + 0.5; // railing where there is no wall
                        rails.Add(v ? M(r, 0.97, c, 0.07, 0.05, 1.05) : M(c, 0.97, r, 1.05, 0.05, 0.07)); rails.Add(v ? M(r, 0.1, c, 0.045, 0.04, 1) : M(c, 0.1, r, 1, 0.04, 0.045));
                        for (int i = 0; i < 7; i++) { double u = a + (i + 0.5) / 7; bars.Add(v ? M(r, 0.53, u, 0.026, 0.86, 0.026) : M(u, 0.53, r, 0.026, 0.86, 0.026)); } for (int i = 0; i < 2; i++) bars.Add(v ? M(r, 0.5, a + i, 0.07, 1, 0.07) : M(a + i, 0.5, r, 0.07, 1, 0.07));
                    }
                }
            b.Finish(o.pieces, true); void Inst(List<M4> at, string mat) { if (at.Count == 0) return; var m = Prim.Box(1, 1, 1); m.Material = mat; o.instances.Add(new Instances { mesh = m, at = at.ToArray() }); } Inst(bars, "fa|#f3efe8"); Inst(rails, "fa|#a8794e");
        }
    }
}
