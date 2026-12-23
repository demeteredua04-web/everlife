using System;
using System.Collections.Generic;
using Everlife.Geometry;

namespace Everlife.Nature
{
    /// <summary>
    /// A plant as two meshes: wood (bark texture, joins every 0.5 m) and leaves (pictures from the leaf sheet, see Sprites). Extra numbers for every point:
    ///   "t" tangent (x y z, 1 = lit as part of a round crown, -1 = the back turns its own way)     "c" openness to the sky, chance number of the leaf, how much it flutters, which colour it takes: 0 leaves, 1/3 first and 2/3 second blossom colour, 1 its own
    ///   "w" wind: phase of the branch, how far the branch swings (metres), how far the whole plant leans here (0..1), size of the leaf (for phones and far away)
    /// </summary>
    public sealed class PlantMesh { public MeshData wood, leaves; public double height, width; }

    /// <summary>Collects points and triangles of one plant.</summary>
    public sealed class Grower
    {
        public const double Leaf = 0, First = 1 / 3.0, Second = 2 / 3.0, Own = 1;
        sealed class Part { public readonly List<float> p = new List<float>(), n = new List<float>(), t = new List<float>(), uv = new List<float>(), c = new List<float>(), w = new List<float>(); public readonly List<int> i = new List<int>(); public int Count => p.Count / 3; public MeshData Done(string name) { var m = new MeshData { P = p.ToArray(), N = n.ToArray(), UV = uv.ToArray(), I = i.ToArray(), Material = name }; m.Set("t", t.ToArray(), 4); m.Set("c", c.ToArray(), 4); m.Set("w", w.ToArray(), 4); return m; } }
        readonly Part wood = new Part(), leaves = new Part(); public double phase, swing, chance; public double tall = 1; double sides = 1;
        public int LeafTriangles => leaves.i.Count / 3; public int WoodTriangles => wood.i.Count / 3;
        double Lean(double y) { double k = Math.Max(0, y) / tall; return k * k; }
        int Point(Part a, V3 p, V3 n, V3 t, double u, double v, double open, double flutter, double colour, double size)
        {
            a.p.Add((float)p.x); a.p.Add((float)p.y); a.p.Add((float)p.z); a.n.Add((float)n.x); a.n.Add((float)n.y); a.n.Add((float)n.z); a.t.Add((float)t.x); a.t.Add((float)t.y); a.t.Add((float)t.z); a.t.Add((float)sides); a.uv.Add((float)u); a.uv.Add((float)v); a.c.Add((float)open); a.c.Add((float)chance); a.c.Add((float)flutter); a.c.Add((float)colour); a.w.Add((float)phase); a.w.Add((float)swing); a.w.Add((float)Lean(p.y)); a.w.Add((float)size); return a.Count - 1;
        }
        void Quad(Part a, int p, int q, int r, int s) { a.i.Add(p); a.i.Add(q); a.i.Add(r); a.i.Add(p); a.i.Add(r); a.i.Add(s); }

        /// <summary>A picture from the sheet on a bent card. at = lower middle, up = growing direction, face = its front; round = direction for the light (null: the card's own); bend lowers the tip (radians), rows = how finely it bends.</summary>
        public void Card(Sprites.Sprite s, V3 at, V3 up, V3 face, double size, double bend, int rows, double open, double flutter, double colour, V3? round = null, double openTip = -1, double cup = 0)
        {
            up = up.Normalized; var side = up.Cross(face).Normalized; if (side.LengthSq == 0) side = up.Cross(new V3(0.3, 0.2, 1)).Normalized; face = side.Cross(up).Normalized; double w = size * s.w / s.h * 0.5; int first = leaves.Count, cols = cup != 0 ? 2 : 1; if (openTip < 0) openTip = open; sides = round.HasValue ? 1 : -1;
            for (int r = 0; r <= rows; r++) for (int c = 0; c <= cols; c++)
                { double v = (double)r / rows, x = c * 2.0 / cols - 1, a = bend * v, along = Math.Abs(bend) < 1e-3 ? v : Math.Sin(a) / bend, down = Math.Abs(bend) < 1e-3 ? 0 : (1 - Math.Cos(a)) / bend; var n = (face * Math.Cos(a) + up * Math.Sin(a)).Normalized; var p = at + up * (size * along) - face * (size * down) + side * (x * w) + face * (cup * w * x * x); if (round.HasValue) { var o = round.Value; n = (o + n * (n.Dot(o) < 0 ? -0.25 : 0.25)).Normalized; } Point(leaves, p, n, side, s.U0 + (s.U1 - s.U0) * c / cols, s.V0 + (s.V1 - s.V0) * v, open + (openTip - open) * v, flutter * v, colour, size); }
            for (int r = 0; r < rows; r++) for (int c = 0; c < cols; c++) { int k = first + r * (cols + 1) + c; Quad(leaves, k, k + 1, k + cols + 2, k + cols + 1); } sides = 1;
        }
        /// <summary>A narrow strip in the colour of leaves, for stalks: takes a plain spot of the given picture.</summary>
        public void Strip(Sprites.Sprite s, V3 at, V3 up, V3 across, double length, double half, double open)
        {
            var x = (across - up * across.Dot(up)).Normalized; var n = x.Cross(up).Normalized; int k = leaves.Count; double u = (s.U0 + s.U1) / 2, v = s.V0 + (s.V1 - s.V0) * 0.2; for (int j = 0; j < 2; j++) for (int i = -1; i <= 1; i += 2) Point(leaves, at + up * (length * j) + x * (half * i), (n + x * (i * 0.8)).Normalized, x, u + i * 0.002, v + j * 0.02, open + (1 - open) * j, 0, Leaf, half); Quad(leaves, k, k + 1, k + 3, k + 2);
        }
        /// <summary>A blossom seen from the front, as a shallow bowl. face = where it looks, cup = depth of the bowl.</summary>
        public void Bloom(Sprites.Sprite s, V3 at, V3 face, double size, double cup, double turn, double open, double colour, int parts = 2)
        {
            face = face.Normalized; var a = Math.Abs(face.y) > 0.9 ? new V3(1, 0, 0) : V3.Up; var x = a.Cross(face).Normalized; var y = face.Cross(x); double co = Math.Cos(turn), si = Math.Sin(turn); (x, y) = (x * co + y * si, y * co - x * si); sides = -1; int first = leaves.Count; for (int j = 0; j <= parts; j++) for (int i = 0; i <= parts; i++)
                { double u = i * 2.0 / parts - 1, v = j * 2.0 / parts - 1, r2 = Math.Min(1, u * u + v * v); var n = (face - (x * u + y * v) * (cup * 1.6)).Normalized; Point(leaves, at + (x * u + y * v) * (size * 0.5) + face * (cup * size * 0.5 * r2), n, x, s.U0 + (s.U1 - s.U0) * (u + 1) / 2, s.V0 + (s.V1 - s.V0) * (v + 1) / 2, open, 0.15, colour, size); }
            for (int j = 0; j < parts; j++) for (int i = 0; i < parts; i++) { int k = first + j * (parts + 1) + i; Quad(leaves, k, k + 1, k + parts + 2, k + parts + 1); } sides = 1;
        }
        /// <summary>A round fruit.</summary>
        public void Fruit(Sprites.Sprite s, V3 at, double r, double colour, double open, int nu = 9, int nv = 6)
        {
            int first = leaves.Count; for (int j = 0; j <= nv; j++) for (int i = 0; i <= nu; i++) { double b = Math.PI * j / nv, a = Math.PI * 2 * i / nu, q = Math.Sin(b), y = Math.Cos(b), dip = 1 - 0.16 * Math.Exp(-q * q * 9); var n = new V3(q * Math.Cos(a), y, q * Math.Sin(a)); Point(leaves, at + n * (r * dip) - new V3(0, 0, 0), n, new V3(-Math.Sin(a), 0, Math.Cos(a)), s.U0 + (s.U1 - s.U0) * (0.1 + 0.8 * i / nu), s.V0 + (s.V1 - s.V0) * (0.95 - 0.9 * j / nv), open * (0.75 + 0.25 * y), 0, colour, r); }
            for (int j = 0; j < nv; j++) for (int i = 0; i < nu; i++) { int k = first + j * (nu + 1) + i; Quad(leaves, k, k + 1, k + nu + 2, k + nu + 1); }
        }
        /// <summary>A bent stick with bark: points, thickness at each, how open each place is. flare widens the foot into roots.</summary>
        public void Limb(IList<V3> p, IList<double> r, IList<double> open, int sides, double flare = 0, uint seed = 1, IList<double> swings = null, IList<double> phases = null)
        {
            int n = p.Count; if (n < 2) return; var d = (p[1] - p[0]).Normalized; var x = (Math.Abs(d.y) > 0.9 ? new V3(1, 0, 0) : V3.Up).Cross(d).Normalized; int first = wood.Count; double run = 0, around = Math.Max(1, Math.Round(2 * Math.PI * r[0] / 0.34)); double keepSwing = swing, keepPhase = phase;
            for (int k = 0; k < n; k++)
            {
                var e = k == 0 ? p[1] - p[0] : k == n - 1 ? p[n - 1] - p[n - 2] : p[k + 1] - p[k - 1]; e = e.Normalized; x = (x - e * x.Dot(e)).Normalized; var y = e.Cross(x); if (k > 0) run += (p[k] - p[k - 1]).Length; if (swings != null) swing = swings[k]; if (phases != null) phase = phases[k]; double f = flare > 0 ? Math.Exp(-(p[k].y - p[0].y) / 0.16) : 0;
                for (int i = 0; i <= sides; i++) { double a = Math.PI * 2 * i / sides, q = r[k] * (1 + f * flare * (0.55 + 0.45 * Math.Cos(a * 5 + seed) + 0.25 * Math.Cos(a * 3 + seed * 2.1)) + 0.05 * Math.Sin(a * 3 + run * 4 + seed)); var o = x * Math.Cos(a) + y * Math.Sin(a); Point(wood, p[k] + o * q, (o + e * (-0.6 * f)).Normalized, y * Math.Cos(a) - x * Math.Sin(a), around * i / sides, run * 2, open[k], 0, 0, r[k]); }
            }
            for (int k = 0; k < n - 1; k++) for (int i = 0; i < sides; i++) { int q = first + k * (sides + 1) + i; Quad(wood, q, q + 1, q + sides + 2, q + sides + 1); } swing = keepSwing; phase = keepPhase;
        }
        /// <summary>Earth of a flower bed: a low mound; its colour comes from the soil picture (wood part, own material).</summary>
        public void Mound(double radius, double high, uint seed)
        {
            const int R = 9, S = 40; int first = wood.Count; for (int j = 0; j <= R; j++) for (int i = 0; i <= S; i++) { double f = (double)j / R, a = Math.PI * 2 * i / S, rad = radius * f * (1 + 0.05 * f * (Noise.At(i % S * 0.4, 1, (int)seed) - 0.5)), y = high * (1 - Math.Pow(f, 3.2)) + 0.018 * (Noise.Fbm(rad * Math.Cos(a) * 9 + 50, rad * Math.Sin(a) * 9 + 50, (int)seed, 3) - 0.5) * (1 - f * f); double sl = high * 3.2 * Math.Pow(f, 2.2) / radius; Point(wood, new V3(rad * Math.Cos(a), j == R ? -0.01 : y, rad * Math.Sin(a)), new V3(Math.Cos(a) * sl, 1, Math.Sin(a) * sl).Normalized, new V3(1, 0, 0), rad * Math.Cos(a) * 1.7, rad * Math.Sin(a) * 1.7, 0.9, 0, 0, 1); }
            for (int j = 0; j < R; j++) for (int i = 0; i < S; i++) { int q = first + j * (S + 1) + i; Quad(wood, q, q + S + 1, q + S + 2, q + 1); }
        }
        public PlantMesh Done() { var m = new PlantMesh { wood = wood.Done("wood"), leaves = leaves.Done("leaves") }; double h = 0, w = 0; foreach (var a in new[] { m.wood.P, m.leaves.P }) for (int i = 0; i < a.Length; i += 3) { h = Math.Max(h, a[i + 1]); w = Math.Max(w, Math.Max(Math.Abs(a[i]), Math.Abs(a[i + 2]))); } m.height = h; m.width = w; return m; }
    }
}
