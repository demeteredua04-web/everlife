using System;
using System.Collections.Generic;

namespace Everlife.Geometry
{
    // Basic shapes with exactly the vertex order, indices, UVs and normals of the three.js 0.188 classes of the same name.
    // SIGNATURES ARE A CONTRACT: several files depend on them. Checked by Tools/checks/building/prim.
    public static class Prim
    {
        // ---- small helpers ----
        const double Eps = 2.220446049250313e-16;
        static int Sign(double v) => v > 0 ? 1 : v < 0 ? -1 : 0;
        static double Clamp(double v, double lo, double hi) => Math.Max(lo, Math.Min(hi, v));
        static V3 Norm(V3 v) { double l = Math.Sqrt(v.x * v.x + v.y * v.y + v.z * v.z); return v * (1 / (l == 0 ? 1 : l)); }

        /// <summary>Collects vertices; positions, normals and UVs become floats as in a Float32BufferAttribute.</summary>
        sealed class Out
        {
            readonly List<float> p = new List<float>(), n = new List<float>(), t = new List<float>(); readonly List<int> ix = new List<int>();
            public int Count => p.Count / 3;
            public void V(double x, double y, double z, double nx, double ny, double nz, double u, double v) { p.Add((float)x); p.Add((float)y); p.Add((float)z); n.Add((float)nx); n.Add((float)ny); n.Add((float)nz); t.Add((float)u); t.Add((float)v); }
            public void F(int a, int b, int c) { ix.Add(a); ix.Add(b); ix.Add(c); }
            public MeshData Done() => new MeshData { P = p.ToArray(), N = n.ToArray(), UV = t.ToArray(), I = ix.ToArray() };
        }

        // ---- box ----
        public static MeshData Box(double w, double h, double d) => Box(w, h, d, 1, 1, 1);
        public static MeshData Box(double w, double h, double d, int sw, int sh, int sd)
        {
            var o = new Out();
            BoxSide(o, 2, 1, 0, -1, -1, d, h, w, sd, sh); BoxSide(o, 2, 1, 0, 1, -1, d, h, -w, sd, sh); BoxSide(o, 0, 2, 1, 1, 1, w, d, h, sw, sd);
            BoxSide(o, 0, 2, 1, 1, -1, w, d, -h, sw, sd); BoxSide(o, 0, 1, 2, 1, -1, w, h, d, sw, sh); BoxSide(o, 0, 1, 2, -1, -1, w, h, -d, sw, sh); return o.Done();
        }
        static void BoxSide(Out o, int u, int v, int w, int udir, int vdir, double width, double height, double depth, int gx, int gy)
        {
            double sw = width / gx, sh = height / gy, wh = width / 2, hh = height / 2; int first = o.Count, gx1 = gx + 1; var p = new V3(); var n = new V3(); n[w] = depth > 0 ? 1 : -1; p[w] = depth / 2;
            for (int iy = 0; iy <= gy; iy++) { double y = iy * sh - hh; for (int ix = 0; ix < gx1; ix++) { double x = ix * sw - wh; p[u] = x * udir; p[v] = y * vdir; o.V(p.x, p.y, p.z, n.x, n.y, n.z, (double)ix / gx, 1 - (double)iy / gy); } }
            for (int iy = 0; iy < gy; iy++) for (int ix = 0; ix < gx; ix++) { int a = first + ix + gx1 * iy, b = first + ix + gx1 * (iy + 1), c = b + 1, e = a + 1; o.F(a, b, e); o.F(b, c, e); }
        }

        /// <summary>three/examples RoundedBoxGeometry (non-indexed).</summary>
        public static MeshData RoundedBox(double w, double h, double d, int segments = 2, double radius = 0.1)
        {
            int total = segments * 2 + 1; radius = Math.Min(Math.Min(w / 2, h / 2), Math.Min(d / 2, radius)); var g = Box(1, 1, 1, total, total, total); if (total == 1) return g; // three.js leaves a unit box here
            g = g.ToNonIndexed(); double bx = w / 2 - radius, by = h / 2 - radius, bz = d / 2 - radius, half = 0.5 / total; int face = g.P.Length / 6;
            for (int i = 0, j = 0; i < g.P.Length; i += 3, j += 2)
            {
                var p = g.Pos(i / 3); var n = Norm(new V3(p.x - Sign(p.x) * half, p.y - Sign(p.y) * half, p.z - Sign(p.z) * half));
                g.P[i] = (float)(bx * Sign(p.x) + n.x * radius); g.P[i + 1] = (float)(by * Sign(p.y) + n.y * radius); g.P[i + 2] = (float)(bz * Sign(p.z) + n.z * radius); g.N[i] = (float)n.x; g.N[i + 1] = (float)n.y; g.N[i + 2] = (float)n.z;
                double u, v;
                switch (i / face)
                {
                    case 0: { var f = new V3(1, 0, 0); u = RbUv(f, n, 2, 1, radius, d); v = 1 - RbUv(f, n, 1, 2, radius, h); break; }
                    case 1: { var f = new V3(-1, 0, 0); u = 1 - RbUv(f, n, 2, 1, radius, d); v = 1 - RbUv(f, n, 1, 2, radius, h); break; }
                    case 2: { var f = new V3(0, 1, 0); u = 1 - RbUv(f, n, 0, 2, radius, w); v = RbUv(f, n, 2, 0, radius, d); break; }
                    case 3: { var f = new V3(0, -1, 0); u = 1 - RbUv(f, n, 0, 2, radius, w); v = 1 - RbUv(f, n, 2, 0, radius, d); break; }
                    case 4: { var f = new V3(0, 0, 1); u = 1 - RbUv(f, n, 0, 1, radius, w); v = 1 - RbUv(f, n, 1, 0, radius, h); break; }
                    default: { var f = new V3(0, 0, -1); u = RbUv(f, n, 0, 1, radius, w); v = 1 - RbUv(f, n, 1, 0, radius, h); break; }
                }
                g.UV[j] = (float)u; g.UV[j + 1] = (float)v;
            }
            return g;
        }
        static double RbUv(V3 face, V3 normal, int uvAxis, int projAxis, double radius, double side)
        {
            double arc = 2 * Math.PI * radius / 4, center = Math.Max(side - 2 * radius, 0); var t = normal; t[projAxis] = 0; t = Norm(t);
            double ratio = 0.5 * arc / (arc + center), den = Math.Sqrt(t.LengthSq * face.LengthSq), angle = den == 0 ? Math.PI / 2 : Math.Acos(Clamp(t.Dot(face) / den, -1, 1)), k = 1.0 - angle / (Math.PI / 4);
            return t[uvAxis] > 0 ? k * ratio : center / (arc + center) + ratio + ratio * (1.0 - k);
        }

        // ---- round things ----
        public static MeshData Cylinder(double rTop, double rBottom, double h, int radial = 32, int rows = 1, bool open = false, double start = 0, double length = Math.PI * 2)
        {
            var o = new Out(); double half = h / 2, slope = (rBottom - rTop) / h; int row = radial + 1;
            for (int y = 0; y <= rows; y++)
            {
                double v = (double)y / rows, r = v * (rBottom - rTop) + rTop;
                for (int x = 0; x <= radial; x++) { double u = (double)x / radial, th = u * length + start, s = Math.Sin(th), c = Math.Cos(th); var n = Norm(new V3(s, slope, c)); o.V(r * s, -v * h + half, r * c, n.x, n.y, n.z, u, 1 - v); }
            }
            for (int x = 0; x < radial; x++) for (int y = 0; y < rows; y++)
                {
                    int a = y * row + x, b = (y + 1) * row + x, c = b + 1, d = a + 1;
                    if (rTop > 0 || y != 0) o.F(a, b, d); if (rBottom > 0 || y != rows - 1) o.F(b, c, d);
                }
            if (!open) { if (rTop > 0) Cap(o, true, rTop, half, radial, start, length); if (rBottom > 0) Cap(o, false, rBottom, half, radial, start, length); }
            return o.Done();
        }
        static void Cap(Out o, bool top, double r, double half, int radial, double start, double length)
        {
            int c0 = o.Count, sign = top ? 1 : -1; for (int x = 1; x <= radial; x++) o.V(0, half * sign, 0, 0, sign, 0, 0.5, 0.5); int c1 = o.Count;
            for (int x = 0; x <= radial; x++) { double th = (double)x / radial * length + start, c = Math.Cos(th), s = Math.Sin(th); o.V(r * s, half * sign, r * c, 0, sign, 0, c * 0.5 + 0.5, s * 0.5 * sign + 0.5); }
            for (int x = 0; x < radial; x++) { int c = c0 + x, i = c1 + x; if (top) o.F(i, i + 1, c); else o.F(i + 1, i, c); }
        }
        public static MeshData Cone(double r, double h, int radial = 32, int rows = 1, bool open = false) => Cylinder(0, r, h, radial, rows, open);
        public static MeshData Cone(double r, double h, int radial, int rows, bool open, double start, double length = Math.PI * 2) => Cylinder(0, r, h, radial, rows, open, start, length);

        public static MeshData Sphere(double r, int w = 32, int h = 16, double phi0 = 0, double phiLen = Math.PI * 2, double theta0 = 0, double thetaLen = Math.PI)
        {
            w = Math.Max(3, w); h = Math.Max(2, h); double end = Math.Min(theta0 + thetaLen, Math.PI); var o = new Out(); int row = w + 1;
            for (int iy = 0; iy <= h; iy++)
            {
                double v = (double)iy / h, y = r * Math.Cos(theta0 + v * thetaLen), ring = Math.Sqrt(r * r - y * y), off = iy == 0 && theta0 == 0 ? 0.5 / w : iy == h && end == Math.PI ? -0.5 / w : 0;
                for (int ix = 0; ix <= w; ix++) { double u = (double)ix / w, phi = phi0 + u * phiLen; var p = new V3(-ring * Math.Cos(phi), y, ring * Math.Sin(phi)); var n = Norm(p); o.V(p.x, p.y, p.z, n.x, n.y, n.z, u + off, 1 - v); }
            }
            for (int iy = 0; iy < h; iy++) for (int ix = 0; ix < w; ix++)
                {
                    int b = iy * row + ix, a = b + 1, c = b + row, d = c + 1; if (iy != 0 || theta0 > 0) o.F(a, b, d); if (iy != h - 1 || end < Math.PI) o.F(b, c, d);
                }
            return o.Done();
        }

        public static MeshData Torus(double r, double tube, int radial = 12, int tubular = 48, double arc = Math.PI * 2)
        {
            var o = new Out(); int row = tubular + 1;
            for (int j = 0; j <= radial; j++)
            {
                double v = (double)j / radial * (Math.PI * 2);
                for (int i = 0; i <= tubular; i++)
                {
                    double u = (double)i / tubular * arc; var p = new V3((r + tube * Math.Cos(v)) * Math.Cos(u), (r + tube * Math.Cos(v)) * Math.Sin(u), tube * Math.Sin(v));
                    var n = Norm(p - new V3(r * Math.Cos(u), r * Math.Sin(u), 0)); o.V(p.x, p.y, p.z, n.x, n.y, n.z, (double)i / tubular, (double)j / radial);
                }
            }
            for (int j = 1; j <= radial; j++) for (int i = 1; i <= tubular; i++) { int a = row * j + i - 1, b = row * (j - 1) + i - 1, c = b + 1, d = a + 1; o.F(a, b, d); o.F(b, c, d); }
            return o.Done();
        }

        /// <summary>Capsule along y; height is that of the straight part.</summary>
        public static MeshData Capsule(double r, double height, int cap = 4, int radial = 8, int rows = 1)
        {
            height = Math.Max(0, height); cap = Math.Max(1, cap); radial = Math.Max(3, radial); rows = Math.Max(1, rows);
            var o = new Out(); double half = height / 2, capArc = Math.PI / 2 * r, total = 2 * capArc + height; int nv = cap * 2 + rows, row = radial + 1;
            for (int iy = 0; iy <= nv; iy++)
            {
                double arc, py, pr, ny;
                if (iy <= cap) { double s = (double)iy / cap, a = s * Math.PI / 2; py = -half - r * Math.Cos(a); pr = r * Math.Sin(a); ny = -r * Math.Cos(a); arc = s * capArc; }
                else if (iy <= cap + rows) { double s = (double)(iy - cap) / rows; py = -half + s * height; pr = r; ny = 0; arc = capArc + s * height; }
                else { double s = (double)(iy - cap - rows) / cap, a = s * Math.PI / 2; py = half + r * Math.Sin(a); pr = r * Math.Cos(a); ny = r * Math.Sin(a); arc = capArc + height + s * capArc; }
                double v = Math.Max(0, Math.Min(1, arc / total)), off = iy == 0 ? -0.5 / radial : iy == nv ? 0.5 / radial : 0;
                for (int ix = 0; ix <= radial; ix++) { double u = (double)ix / radial, th = u * Math.PI * 2, s = Math.Sin(th), c = Math.Cos(th); var n = Norm(new V3(-pr * c, ny, pr * s)); o.V(-pr * c, py, pr * s, n.x, n.y, n.z, u + off, v); }
                if (iy > 0) for (int ix = 0; ix < radial; ix++) { int i1 = (iy - 1) * row + ix, i2 = i1 + 1, i3 = iy * row + ix, i4 = i3 + 1; o.F(i1, i2, i3); o.F(i2, i4, i3); }
            }
            return o.Done();
        }

        // ---- flat things ----
        public static MeshData Plane(double w, double h, int sw = 1, int sh = 1)
        {
            var o = new Out(); double dx = w / sw, dy = h / sh; int row = sw + 1;
            for (int iy = 0; iy <= sh; iy++) { double y = iy * dy - h / 2; for (int ix = 0; ix <= sw; ix++) o.V(ix * dx - w / 2, -y, 0, 0, 0, 1, (double)ix / sw, 1 - (double)iy / sh); }
            for (int iy = 0; iy < sh; iy++) for (int ix = 0; ix < sw; ix++) { int a = ix + row * iy, b = ix + row * (iy + 1), c = b + 1, d = a + 1; o.F(a, b, d); o.F(b, c, d); }
            return o.Done();
        }

        public static MeshData Circle(double r, int segments = 32, double start = 0, double length = Math.PI * 2)
        {
            segments = Math.Max(3, segments); var o = new Out(); o.V(0, 0, 0, 0, 0, 1, 0.5, 0.5);
            for (int s = 0; s <= segments; s++) { double a = start + (double)s / segments * length, x = r * Math.Cos(a), y = r * Math.Sin(a); o.V(x, y, 0, 0, 0, 1, (x / r + 1) / 2, (y / r + 1) / 2); }
            for (int i = 1; i <= segments; i++) o.F(i, i + 1, 0); return o.Done();
        }

        public static MeshData Ring(double inner, double outer, int theta = 32, int phi = 1, double start = 0, double length = Math.PI * 2)
        {
            theta = Math.Max(3, theta); phi = Math.Max(1, phi); var o = new Out(); double r = inner, step = (outer - inner) / phi;
            for (int j = 0; j <= phi; j++) { for (int i = 0; i <= theta; i++) { double a = start + (double)i / theta * length, x = r * Math.Cos(a), y = r * Math.Sin(a); o.V(x, y, 0, 0, 0, 1, (x / outer + 1) / 2, (y / outer + 1) / 2); } r += step; }
            for (int j = 0; j < phi; j++) for (int i = 0; i < theta; i++) { int a = i + j * (theta + 1), b = a + theta + 1, c = b + 1, d = a + 1; o.F(a, b, d); o.F(b, c, d); }
            return o.Done();
        }

        // ---- lathe and tube ----
        /// <summary>pts: x,y pairs.</summary>
        public static MeshData Lathe(IList<double[]> pts, int segments = 12, double phi0 = 0, double phiLen = Math.PI * 2)
        {
            phiLen = Clamp(phiLen, 0, Math.PI * 2); int m = pts.Count; var nor = new V3[m]; var prev = new V3();
            for (int j = 0; j < m; j++)
            {
                if (j == 0) { var n = new V3(pts[1][1] - pts[0][1], -(pts[1][0] - pts[0][0]), 0); prev = n; nor[0] = Norm(n); }
                else if (j == m - 1) nor[j] = Norm(prev);
                else { var n = new V3(pts[j + 1][1] - pts[j][1], -(pts[j + 1][0] - pts[j][0]), 0); nor[j] = Norm(n + prev); prev = n; }
            }
            var o = new Out(); double inv = 1.0 / segments;
            for (int i = 0; i <= segments; i++)
            {
                double phi = phi0 + i * inv * phiLen, s = Math.Sin(phi), c = Math.Cos(phi);
                for (int j = 0; j < m; j++) o.V(pts[j][0] * s, pts[j][1], pts[j][0] * c, nor[j].x * s, nor[j].y, nor[j].x * c, (double)i / segments, (double)j / (m - 1));
            }
            for (int i = 0; i < segments; i++) for (int j = 0; j < m - 1; j++) { int a = j + i * m, b = a + m, c = b + 1, d = a + 1; o.F(a, b, d); o.F(c, d, b); }
            return o.Done();
        }

        /// <summary>Tube along a centripetal CatmullRomCurve3 through the points.</summary>
        public static MeshData Tube(IList<V3> pts, int tubular = 64, double r = 1, int radial = 8, bool closed = false) => Tube(new Catmull(pts, closed), tubular, r, radial, closed);
        /// <summary>In three.js the curve and the tube are closed separately; this one keeps them apart.</summary>
        public static MeshData Tube(Catmull path, int tubular, double r, int radial, bool closed)
        {
            path.Frames(tubular, closed, out _, out var N, out var B); var o = new Out(); int row = radial + 1;
            for (int s = 0; s <= tubular; s++)
            {
                int i = s == tubular && closed ? 0 : s; var P = path.PointAt((double)i / tubular); V3 n0 = N[i], b0 = B[i];
                for (int j = 0; j <= radial; j++)
                {
                    double v = (double)j / radial * Math.PI * 2, sn = Math.Sin(v), cs = -Math.Cos(v); var n = Norm(new V3(cs * n0.x + sn * b0.x, cs * n0.y + sn * b0.y, cs * n0.z + sn * b0.z));
                    o.V(P.x + r * n.x, P.y + r * n.y, P.z + r * n.z, n.x, n.y, n.z, (double)s / tubular, (double)j / radial);
                }
            }
            for (int j = 1; j <= tubular; j++) for (int i = 1; i <= radial; i++) { int a = row * (j - 1) + i - 1, b = row * j + i - 1, c = b + 1, d = a + 1; o.F(a, b, d); o.F(b, c, d); }
            return o.Done();
        }

        // ---- polyhedra ----
        static readonly double T = (1 + Math.Sqrt(5)) / 2;
        static readonly double[] IcoV = { -1, T, 0, 1, T, 0, -1, -T, 0, 1, -T, 0, 0, -1, T, 0, 1, T, 0, -1, -T, 0, 1, -T, T, 0, -1, T, 0, 1, -T, 0, -1, -T, 0, 1 };
        static readonly int[] IcoI = { 0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8, 3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1 };
        static readonly double[] OctV = { 1, 0, 0, -1, 0, 0, 0, 1, 0, 0, -1, 0, 0, 0, 1, 0, 0, -1 };
        static readonly int[] OctI = { 0, 2, 4, 0, 4, 3, 0, 3, 5, 0, 5, 2, 1, 2, 5, 1, 5, 3, 1, 3, 4, 1, 4, 2 };
        public static MeshData Icosahedron(double r, int detail = 0) => Polyhedron(IcoV, IcoI, r, detail);
        public static MeshData Octahedron(double r, int detail = 0) => Polyhedron(OctV, OctI, r, detail);

        static MeshData Polyhedron(double[] verts, int[] idx, double radius, int detail)
        {
            var l = new List<V3>(); int cols = detail + 1; V3 At(int i) => new V3(verts[i * 3], verts[i * 3 + 1], verts[i * 3 + 2]);
            for (int f = 0; f < idx.Length; f += 3)
            {
                V3 a = At(idx[f]), b = At(idx[f + 1]), c = At(idx[f + 2]); var v = new V3[cols + 1][];
                for (int i = 0; i <= cols; i++)
                {
                    var aj = V3.Lerp(a, c, (double)i / cols); var bj = V3.Lerp(b, c, (double)i / cols); int rows = cols - i; v[i] = new V3[rows + 1];
                    for (int j = 0; j <= rows; j++) v[i][j] = j == 0 && i == cols ? aj : V3.Lerp(aj, bj, (double)j / rows);
                }
                for (int i = 0; i < cols; i++) for (int j = 0; j < 2 * (cols - i) - 1; j++)
                    {
                        int k = j / 2; if (j % 2 == 0) { l.Add(v[i][k + 1]); l.Add(v[i + 1][k]); l.Add(v[i][k]); } else { l.Add(v[i][k + 1]); l.Add(v[i + 1][k + 1]); l.Add(v[i + 1][k]); }
                    }
            }
            int n = l.Count; var uv = new double[n * 2]; for (int i = 0; i < n; i++) l[i] = Norm(l[i]) * radius;
            for (int i = 0; i < n; i++) { var p = l[i]; uv[i * 2] = Azimuth(p) / 2 / Math.PI + 0.5; uv[i * 2 + 1] = 1 - (Math.Atan2(-p.y, Math.Sqrt(p.x * p.x + p.z * p.z)) / Math.PI + 0.5); }
            for (int i = 0; i < n; i += 3)
            {
                double azi = Azimuth((l[i] + l[i + 1] + l[i + 2]) * (1.0 / 3));
                for (int k = i; k < i + 3; k++) { double u = uv[k * 2]; if (azi < 0 && u == 1) uv[k * 2] = u - 1; if (l[k].x == 0 && l[k].z == 0) uv[k * 2] = azi / 2 / Math.PI + 0.5; }
            }
            for (int i = 0; i < n * 2; i += 6)
            {
                double x0 = uv[i], x1 = uv[i + 2], x2 = uv[i + 4]; if (Math.Max(x0, Math.Max(x1, x2)) > 0.9 && Math.Min(x0, Math.Min(x1, x2)) < 0.1) { if (x0 < 0.2) uv[i] += 1; if (x1 < 0.2) uv[i + 2] += 1; if (x2 < 0.2) uv[i + 4] += 1; }
            }
            var m = new MeshData { P = new float[n * 3], UV = new float[n * 2] }; for (int i = 0; i < n; i++) { m.P[i * 3] = (float)l[i].x; m.P[i * 3 + 1] = (float)l[i].y; m.P[i * 3 + 2] = (float)l[i].z; m.UV[i * 2] = (float)uv[i * 2]; m.UV[i * 2 + 1] = (float)uv[i * 2 + 1]; }
            if (detail == 0) return m.ComputeNormals(); m.N = new float[n * 3]; for (int i = 0; i < n; i++) { var q = Norm(m.Pos(i)); m.N[i * 3] = (float)q.x; m.N[i * 3 + 1] = (float)q.y; m.N[i * 3 + 2] = (float)q.z; } return m;
        }
        static double Azimuth(V3 v) => Math.Atan2(v.z, -v.x);

        // ---- polygons ----
        /// <summary>Flat polygon with holes; each list is x,y pairs of an already sampled outline.</summary>
        public static MeshData Shape(IList<double[]> outline, IList<List<double[]>> holes = null)
        {
            var c = Ring2(outline, true); var hs = new List<List<double[]>>(); if (holes != null) foreach (var h in holes) hs.Add(Ring2(h, false));
            var faces = Triangulate(c, hs); var all = new List<double[]>(c); foreach (var h in hs) all.AddRange(h); var o = new Out(); foreach (var p in all) o.V(p[0], p[1], 0, 0, 0, 1, p[0], p[1]);
            for (int i = 0; i < faces.Count; i += 3) o.F(faces[i], faces[i + 1], faces[i + 2]); return o.Done();
        }

        public static MeshData Extrude(IList<double[]> outline, IList<List<double[]>> holes, double depth, bool bevel = false, double bevelThickness = 0.2, double bevelSize = 0.1, int bevelSegments = 3)
        {
            const int steps = 1; if (!bevel) { bevelSegments = 0; bevelThickness = 0; bevelSize = 0; }
            var contour = Ring2(outline, true); var hs = new List<List<double[]>>(); if (holes != null) foreach (var h in holes) hs.Add(Ring2(h, false)); MergeClose(contour); foreach (var h in hs) MergeClose(h);
            var verts = new List<double[]>(contour); foreach (var h in hs) verts.AddRange(h); int vlen = verts.Count; var moves = new List<double[]>(vlen); Moves(contour, moves); foreach (var h in hs) Moves(h, moves);
            var ph = new List<V3>(); List<int> faces; double[] Moved(int i, double s) => new[] { verts[i][0] + moves[i][0] * s, verts[i][1] + moves[i][1] * s };
            if (bevelSegments == 0) faces = Triangulate(contour, hs);
            else
            {
                List<double[]> c2 = new List<double[]>(); var h2 = new List<List<double[]>>();
                for (int b = 0; b < bevelSegments; b++)
                {
                    double t = (double)b / bevelSegments, z = bevelThickness * Math.Cos(t * Math.PI / 2), bs = bevelSize * Math.Sin(t * Math.PI / 2); int k = 0;
                    for (int i = 0; i < contour.Count; i++, k++) { var p = Moved(k, bs); ph.Add(new V3(p[0], p[1], -z)); if (t == 0) c2.Add(p); }
                    foreach (var h in hs) { var one = new List<double[]>(); for (int i = 0; i < h.Count; i++, k++) { var p = Moved(k, bs); ph.Add(new V3(p[0], p[1], -z)); if (t == 0) one.Add(p); } if (t == 0) h2.Add(one); }
                }
                faces = Triangulate(c2, h2);
            }
            for (int s = 0; s <= steps; s++) for (int i = 0; i < vlen; i++) { var p = bevel ? Moved(i, bevelSize) : verts[i]; ph.Add(new V3(p[0], p[1], s == 0 ? 0 : depth / steps * s)); }
            for (int b = bevelSegments - 1; b >= 0; b--) { double t = (double)b / bevelSegments, z = bevelThickness * Math.Cos(t * Math.PI / 2), bs = bevelSize * Math.Sin(t * Math.PI / 2); for (int i = 0; i < vlen; i++) { var p = Moved(i, bs); ph.Add(new V3(p[0], p[1], depth + z)); } }

            var pos = new List<float>(); var uv = new List<float>(); void Put(V3 v, double u, double w) { pos.Add((float)v.x); pos.Add((float)v.y); pos.Add((float)v.z); uv.Add((float)u); uv.Add((float)w); }
            int top = vlen * (steps + bevelSegments * 2), nf = faces.Count;
            for (int i = 0; i < nf; i += 3) for (int k = 2; k >= 0; k--) { var v = ph[faces[i + k]]; Put(v, v.x, v.y); }
            for (int i = 0; i < nf; i += 3) for (int k = 0; k < 3; k++) { var v = ph[faces[i + k] + top]; Put(v, v.x, v.y); }
            void Side(int count, int off)
            {
                for (int i = count - 1; i >= 0; i--)
                {
                    int k = i - 1; if (k < 0) k = count - 1;
                    for (int s = 0; s < steps + bevelSegments * 2; s++)
                    {
                        V3 a = ph[off + i + vlen * s], b = ph[off + k + vlen * s], c = ph[off + k + vlen * (s + 1)], d = ph[off + i + vlen * (s + 1)]; bool ax = Math.Abs(a.y - b.y) < Math.Abs(a.x - b.x);
                        double U(V3 v) => ax ? v.x : v.y; Put(a, U(a), 1 - a.z); Put(b, U(b), 1 - b.z); Put(d, U(d), 1 - d.z); Put(b, U(b), 1 - b.z); Put(c, U(c), 1 - c.z); Put(d, U(d), 1 - d.z);
                    }
                }
            }
            Side(contour.Count, 0); int layer = contour.Count; foreach (var h in hs) { Side(h.Count, layer); layer += h.Count; }
            return new MeshData { P = pos.ToArray(), UV = uv.ToArray() }.ComputeNormals();
        }

        /// <summary>Copy without repeated points (as Path.getPoints), turned clockwise-negative (outline) or the other way (hole) as three.js wants it.</summary>
        static List<double[]> Ring2(IList<double[]> src, bool outer)
        {
            var l = new List<double[]>(src.Count); foreach (var p in src) { if (l.Count > 0 && l[l.Count - 1][0] == p[0] && l[l.Count - 1][1] == p[1]) continue; l.Add(p); }
            double a = 0; for (int p = l.Count - 1, q = 0; q < l.Count; p = q++) a += l[p][0] * l[q][1] - l[q][0] * l[p][1]; bool cw = a * 0.5 < 0; if (outer ? !cw : cw) l.Reverse(); return l;
        }
        static void MergeClose(List<double[]> l)
        {
            var prev = l[0];
            for (int i = 1; i <= l.Count; i++)
            {
                int k = i % l.Count; var c = l[k]; double dx = c[0] - prev[0], dy = c[1] - prev[1], s = Math.Max(Math.Max(Math.Abs(c[0]), Math.Abs(c[1])), Math.Max(Math.Abs(prev[0]), Math.Abs(prev[1])));
                if (dx * dx + dy * dy <= 1e-10 * 1e-10 * s * s) { l.RemoveAt(k); i--; continue; } prev = c;
            }
        }
        static void Moves(List<double[]> l, List<double[]> to) { int n = l.Count; for (int i = 0; i < n; i++) to.Add(BevelVec(l[i], l[(i + n - 1) % n], l[(i + 1) % n])); }
        static double[] BevelVec(double[] p, double[] prev, double[] next)
        {
            double tx, ty, shrink, px = p[0] - prev[0], py = p[1] - prev[1], nx = next[0] - p[0], ny = next[1] - p[1], plen2 = px * px + py * py, col = px * ny - py * nx;
            if (Math.Abs(col) > Eps)
            {
                double pl = Math.Sqrt(plen2), nl = Math.Sqrt(nx * nx + ny * ny), psx = prev[0] - py / pl, psy = prev[1] + px / pl, nsx = next[0] - ny / nl, nsy = next[1] + nx / nl;
                double sf = ((nsx - psx) * ny - (nsy - psy) * nx) / (px * ny - py * nx); tx = psx + px * sf - p[0]; ty = psy + py * sf - p[1]; double l2 = tx * tx + ty * ty; if (l2 <= 2) return new[] { tx, ty }; shrink = Math.Sqrt(l2 / 2);
            }
            else
            {
                bool same = px > Eps ? nx > Eps : px < -Eps ? nx < -Eps : Sign(py) == Sign(ny);
                if (same) { tx = -py; ty = px; shrink = Math.Sqrt(plen2); } else { tx = px; ty = py; shrink = Math.Sqrt(plen2 / 2); }
            }
            return new[] { tx / shrink, ty / shrink };
        }

        /// <summary>ShapeUtils.triangulateShape: vertex numbers, three per triangle. Drops a repeated end point from the lists.</summary>
        static List<int> Triangulate(List<double[]> contour, List<List<double[]>> holes)
        {
            Dedup(contour); foreach (var h in holes) Dedup(h); var data = new List<double>(); void Add(List<double[]> l) { foreach (var p in l) { data.Add(p[0]); data.Add(p[1]); } }
            Add(contour); var hi = new int[holes.Count]; int n = contour.Count; for (int i = 0; i < hi.Length; i++) { hi[i] = n; n += holes[i].Count; Add(holes[i]); } return Earcut.Run(data.ToArray(), hi);
        }
        static void Dedup(List<double[]> l) { int n = l.Count; if (n > 2 && l[n - 1][0] == l[0][0] && l[n - 1][1] == l[0][1]) l.RemoveAt(n - 1); }
    }

    /// <summary>mapbox earcut, the version inside three.js 0.188 (2 numbers per point).</summary>
    public static class Earcut
    {
        sealed class Node { public int i, z; public double x, y; public Node prev, next, prevZ, nextZ; public bool steiner; }

        public static List<int> Run(double[] data, int[] holes)
        {
            bool has = holes != null && holes.Length > 0; int outer = has ? holes[0] * 2 : data.Length; var node = Linked(data, 0, outer, true); var tri = new List<int>(); if (node == null || node.next == node.prev) return tri;
            double minX = 0, minY = 0, inv = 0; if (has) node = EliminateHoles(data, holes, node);
            if (data.Length > 160)
            {
                minX = data[0]; minY = data[1]; double maxX = minX, maxY = minY; for (int i = 2; i < outer; i += 2) { double x = data[i], y = data[i + 1]; if (x < minX) minX = x; if (y < minY) minY = y; if (x > maxX) maxX = x; if (y > maxY) maxY = y; }
                inv = Math.Max(maxX - minX, maxY - minY); inv = inv != 0 ? 32767 / inv : 0;
            }
            Cut(node, tri, minX, minY, inv, 0); return tri;
        }

        static Node Linked(double[] d, int start, int end, bool clockwise)
        {
            Node last = null; double sum = 0; for (int i = start, j = end - 2; i < end; i += 2) { sum += (d[j] - d[i]) * (d[i + 1] + d[j + 1]); j = i; }
            if (clockwise == sum > 0) for (int i = start; i < end; i += 2) last = Insert(i / 2, d[i], d[i + 1], last); else for (int i = end - 2; i >= start; i -= 2) last = Insert(i / 2, d[i], d[i + 1], last);
            if (last != null && Same(last, last.next)) { Remove(last); last = last.next; } return last;
        }

        static Node Filter(Node start, Node end = null)
        {
            if (start == null) return start; if (end == null) end = start; var p = start; bool again;
            do { again = false; if (!p.steiner && (Same(p, p.next) || Area(p.prev, p, p.next) == 0)) { Remove(p); p = end = p.prev; if (p == p.next) break; again = true; } else p = p.next; } while (again || p != end);
            return end;
        }

        static void Cut(Node ear, List<int> tri, double minX, double minY, double inv, int pass)
        {
            if (ear == null) return; if (pass == 0 && inv != 0) Index(ear, minX, minY, inv); var stop = ear;
            while (ear.prev != ear.next)
            {
                Node prev = ear.prev, next = ear.next;
                if (inv != 0 ? IsEarHashed(ear, minX, minY, inv) : IsEar(ear)) { tri.Add(prev.i); tri.Add(ear.i); tri.Add(next.i); Remove(ear); ear = next.next; stop = next.next; continue; }
                ear = next;
                if (ear == stop) { if (pass == 0) Cut(Filter(ear), tri, minX, minY, inv, 1); else if (pass == 1) { ear = Cure(Filter(ear), tri); Cut(ear, tri, minX, minY, inv, 2); } else if (pass == 2) Split(ear, tri, minX, minY, inv); break; }
            }
        }

        static bool IsEar(Node ear)
        {
            Node a = ear.prev, b = ear, c = ear.next; if (Area(a, b, c) >= 0) return false;
            double x0 = Math.Min(a.x, Math.Min(b.x, c.x)), y0 = Math.Min(a.y, Math.Min(b.y, c.y)), x1 = Math.Max(a.x, Math.Max(b.x, c.x)), y1 = Math.Max(a.y, Math.Max(b.y, c.y)); var p = c.next;
            while (p != a) { if (p.x >= x0 && p.x <= x1 && p.y >= y0 && p.y <= y1 && InTriNotFirst(a.x, a.y, b.x, b.y, c.x, c.y, p.x, p.y) && Area(p.prev, p, p.next) >= 0) return false; p = p.next; }
            return true;
        }

        static bool IsEarHashed(Node ear, double minX, double minY, double inv)
        {
            Node a = ear.prev, b = ear, c = ear.next; if (Area(a, b, c) >= 0) return false;
            double x0 = Math.Min(a.x, Math.Min(b.x, c.x)), y0 = Math.Min(a.y, Math.Min(b.y, c.y)), x1 = Math.Max(a.x, Math.Max(b.x, c.x)), y1 = Math.Max(a.y, Math.Max(b.y, c.y));
            int minZ = ZOrder(x0, y0, minX, minY, inv), maxZ = ZOrder(x1, y1, minX, minY, inv); Node p = ear.prevZ, n = ear.nextZ;
            bool Hit(Node q) => q.x >= x0 && q.x <= x1 && q.y >= y0 && q.y <= y1 && q != a && q != c && InTriNotFirst(a.x, a.y, b.x, b.y, c.x, c.y, q.x, q.y) && Area(q.prev, q, q.next) >= 0;
            while (p != null && p.z >= minZ && n != null && n.z <= maxZ) { if (Hit(p)) return false; p = p.prevZ; if (Hit(n)) return false; n = n.nextZ; }
            while (p != null && p.z >= minZ) { if (Hit(p)) return false; p = p.prevZ; }
            while (n != null && n.z <= maxZ) { if (Hit(n)) return false; n = n.nextZ; }
            return true;
        }

        static Node Cure(Node start, List<int> tri)
        {
            var p = start;
            do { Node a = p.prev, b = p.next.next; if (!Same(a, b) && Intersects(a, p, p.next, b) && LocallyInside(a, b) && LocallyInside(b, a)) { tri.Add(a.i); tri.Add(p.i); tri.Add(b.i); Remove(p); Remove(p.next); p = start = b; } p = p.next; } while (p != start);
            return Filter(p);
        }

        static void Split(Node start, List<int> tri, double minX, double minY, double inv)
        {
            var a = start;
            do
            {
                var b = a.next.next;
                while (b != a.prev) { if (a.i != b.i && ValidDiagonal(a, b)) { var c = SplitPolygon(a, b); a = Filter(a, a.next); c = Filter(c, c.next); Cut(a, tri, minX, minY, inv, 0); Cut(c, tri, minX, minY, inv, 0); return; } b = b.next; }
                a = a.next;
            } while (a != start);
        }

        static Node EliminateHoles(double[] data, int[] holes, Node outer)
        {
            var q = new List<Node>();
            for (int i = 0; i < holes.Length; i++) { int s = holes[i] * 2, e = i < holes.Length - 1 ? holes[i + 1] * 2 : data.Length; var l = Linked(data, s, e, false); if (l == l.next) l.steiner = true; q.Add(Leftmost(l)); }
            for (int i = 1; i < q.Count; i++) { var x = q[i]; int j = i - 1; while (j >= 0 && CompareXY(q[j], x) > 0) { q[j + 1] = q[j]; j--; } q[j + 1] = x; } // stable, as JS sort
            foreach (var h in q) outer = EliminateHole(h, outer); return outer;
        }
        static double CompareXY(Node a, Node b) { double r = a.x - b.x; if (r == 0) { r = a.y - b.y; if (r == 0) r = (a.next.y - a.y) / (a.next.x - a.x) - (b.next.y - b.y) / (b.next.x - b.x); } return r; }
        static Node EliminateHole(Node hole, Node outer) { var bridge = Bridge(hole, outer); if (bridge == null) return outer; var rev = SplitPolygon(bridge, hole); Filter(rev, rev.next); return Filter(bridge, bridge.next); }

        static Node Bridge(Node hole, Node outer)
        {
            var p = outer; double hx = hole.x, hy = hole.y, qx = double.NegativeInfinity; Node m = null; if (Same(hole, p)) return p;
            do
            {
                if (Same(hole, p.next)) return p.next;
                if (hy <= p.y && hy >= p.next.y && p.next.y != p.y) { double x = p.x + (hy - p.y) * (p.next.x - p.x) / (p.next.y - p.y); if (x <= hx && x > qx) { qx = x; m = p.x < p.next.x ? p : p.next; if (x == hx) return m; } }
                p = p.next;
            } while (p != outer);
            if (m == null) return null; var stop = m; double mx = m.x, my = m.y, tanMin = double.PositiveInfinity; p = m;
            do
            {
                if (hx >= p.x && p.x >= mx && hx != p.x && InTri(hy < my ? hx : qx, hy, mx, my, hy < my ? qx : hx, hy, p.x, p.y))
                {
                    double tan = Math.Abs(hy - p.y) / (hx - p.x); if (LocallyInside(p, hole) && (tan < tanMin || (tan == tanMin && (p.x > m.x || (p.x == m.x && Area(m.prev, m, p.prev) < 0 && Area(p.next, m, m.next) < 0))))) { m = p; tanMin = tan; }
                }
                p = p.next;
            } while (p != stop);
            return m;
        }

        static void Index(Node start, double minX, double minY, double inv)
        {
            var p = start; do { if (p.z == 0) p.z = ZOrder(p.x, p.y, minX, minY, inv); p.prevZ = p.prev; p.nextZ = p.next; p = p.next; } while (p != start);
            p.prevZ.nextZ = null; p.prevZ = null; SortZ(p);
        }
        static void SortZ(Node list)
        {
            int merges, size = 1;
            do
            {
                Node p = list, e, tail = null; list = null; merges = 0;
                while (p != null)
                {
                    merges++; var q = p; int ps = 0; for (int i = 0; i < size; i++) { ps++; q = q.nextZ; if (q == null) break; } int qs = size;
                    while (ps > 0 || (qs > 0 && q != null)) { if (ps != 0 && (qs == 0 || q == null || p.z <= q.z)) { e = p; p = p.nextZ; ps--; } else { e = q; q = q.nextZ; qs--; } if (tail != null) tail.nextZ = e; else list = e; e.prevZ = tail; tail = e; }
                    p = q;
                }
                tail.nextZ = null; size *= 2;
            } while (merges > 1);
        }
        static int ZOrder(double x0, double y0, double minX, double minY, double inv)
        {
            int x = (int)((x0 - minX) * inv), y = (int)((y0 - minY) * inv);
            x = (x | (x << 8)) & 0x00FF00FF; x = (x | (x << 4)) & 0x0F0F0F0F; x = (x | (x << 2)) & 0x33333333; x = (x | (x << 1)) & 0x55555555;
            y = (y | (y << 8)) & 0x00FF00FF; y = (y | (y << 4)) & 0x0F0F0F0F; y = (y | (y << 2)) & 0x33333333; y = (y | (y << 1)) & 0x55555555; return x | (y << 1);
        }

        static Node Leftmost(Node s) { Node p = s, l = s; do { if (p.x < l.x || (p.x == l.x && p.y < l.y)) l = p; p = p.next; } while (p != s); return l; }
        static bool InTri(double ax, double ay, double bx, double by, double cx, double cy, double px, double py) => (cx - px) * (ay - py) >= (ax - px) * (cy - py) && (ax - px) * (by - py) >= (bx - px) * (ay - py) && (bx - px) * (cy - py) >= (cx - px) * (by - py);
        static bool InTriNotFirst(double ax, double ay, double bx, double by, double cx, double cy, double px, double py) => !(ax == px && ay == py) && InTri(ax, ay, bx, by, cx, cy, px, py);
        static bool ValidDiagonal(Node a, Node b) => a.next.i != b.i && a.prev.i != b.i && !IntersectsPolygon(a, b) && ((LocallyInside(a, b) && LocallyInside(b, a) && MiddleInside(a, b) && (Area(a.prev, a, b.prev) != 0 || Area(a, b.prev, b) != 0)) || (Same(a, b) && Area(a.prev, a, a.next) > 0 && Area(b.prev, b, b.next) > 0));
        static double Area(Node p, Node q, Node r) => (q.y - p.y) * (r.x - q.x) - (q.x - p.x) * (r.y - q.y);
        static bool Same(Node a, Node b) => a.x == b.x && a.y == b.y;
        static int Sg(double v) => v > 0 ? 1 : v < 0 ? -1 : 0;
        static bool Intersects(Node p1, Node q1, Node p2, Node q2)
        {
            int o1 = Sg(Area(p1, q1, p2)), o2 = Sg(Area(p1, q1, q2)), o3 = Sg(Area(p2, q2, p1)), o4 = Sg(Area(p2, q2, q1)); if (o1 != o2 && o3 != o4) return true;
            return (o1 == 0 && OnSeg(p1, p2, q1)) || (o2 == 0 && OnSeg(p1, q2, q1)) || (o3 == 0 && OnSeg(p2, p1, q2)) || (o4 == 0 && OnSeg(p2, q1, q2));
        }
        static bool OnSeg(Node p, Node q, Node r) => q.x <= Math.Max(p.x, r.x) && q.x >= Math.Min(p.x, r.x) && q.y <= Math.Max(p.y, r.y) && q.y >= Math.Min(p.y, r.y);
        static bool IntersectsPolygon(Node a, Node b) { var p = a; do { if (p.i != a.i && p.next.i != a.i && p.i != b.i && p.next.i != b.i && Intersects(p, p.next, a, b)) return true; p = p.next; } while (p != a); return false; }
        static bool LocallyInside(Node a, Node b) => Area(a.prev, a, a.next) < 0 ? Area(a, b, a.next) >= 0 && Area(a, a.prev, b) >= 0 : Area(a, b, a.prev) < 0 || Area(a, a.next, b) < 0;
        static bool MiddleInside(Node a, Node b) { var p = a; bool ins = false; double px = (a.x + b.x) / 2, py = (a.y + b.y) / 2; do { if (((p.y > py) != (p.next.y > py)) && p.next.y != p.y && (px < (p.next.x - p.x) * (py - p.y) / (p.next.y - p.y) + p.x)) ins = !ins; p = p.next; } while (p != a); return ins; }
        static Node SplitPolygon(Node a, Node b)
        {
            Node a2 = new Node { i = a.i, x = a.x, y = a.y }, b2 = new Node { i = b.i, x = b.x, y = b.y }, an = a.next, bp = b.prev; a.next = b; b.prev = a; a2.next = an; an.prev = a2; b2.next = a2; a2.prev = b2; bp.next = b2; b2.prev = bp; return b2;
        }
        static Node Insert(int i, double x, double y, Node last) { var p = new Node { i = i, x = x, y = y }; if (last == null) { p.prev = p; p.next = p; } else { p.next = last.next; p.prev = last; last.next.prev = p; last.next = p; } return p; }
        static void Remove(Node p) { p.next.prev = p.prev; p.prev.next = p.next; if (p.prevZ != null) p.prevZ.nextZ = p.nextZ; if (p.nextZ != null) p.nextZ.prevZ = p.prevZ; }
    }

    /// <summary>three.js CatmullRomCurve3 (centripetal unless told otherwise).</summary>
    public sealed class Catmull
    {
        public readonly IList<V3> Points; public readonly bool Closed; double[] arc; // arc length table; the points must not change after the first PointAt
        public Catmull(IList<V3> points, bool closed = false) { Points = points; Closed = closed; }

        static double DistSq(V3 a, V3 b) => (a - b).LengthSq;
        static double Poly(double x0, double x1, double x2, double x3, double d0, double d1, double d2, double t)
        {
            double t1 = ((x1 - x0) / d0 - (x2 - x0) / (d0 + d1) + (x2 - x1) / d1) * d1, t2 = ((x2 - x1) / d1 - (x3 - x1) / (d1 + d2) + (x3 - x2) / d2) * d1;
            double c2 = -3 * x1 + 3 * x2 - 2 * t1 - t2, c3 = 2 * x1 - 2 * x2 + t1 + t2, q = t * t; return x1 + t1 * t + c2 * q + c3 * (q * t);
        }

        public V3 Point(double t)
        {
            int l = Points.Count; double p = (l - (Closed ? 0 : 1)) * t; int i = (int)Math.Floor(p); double w = p - i;
            if (Closed) i += i > 0 ? 0 : (Math.Abs(i) / l + 1) * l; else if (w == 0 && i == l - 1) { i = l - 2; w = 1; }
            V3 p0 = Closed || i > 0 ? Points[(i - 1) % l] : Points[0] - Points[1] + Points[0], p1 = Points[i % l], p2 = Points[(i + 1) % l], p3 = Closed || i + 2 < l ? Points[(i + 2) % l] : Points[l - 1] - Points[l - 2] + Points[l - 1];
            double d0 = Math.Pow(DistSq(p0, p1), 0.25), d1 = Math.Pow(DistSq(p1, p2), 0.25), d2 = Math.Pow(DistSq(p2, p3), 0.25); if (d1 < 1e-4) d1 = 1; if (d0 < 1e-4) d0 = d1; if (d2 < 1e-4) d2 = d1;
            return new V3(Poly(p0.x, p1.x, p2.x, p3.x, d0, d1, d2, w), Poly(p0.y, p1.y, p2.y, p3.y, d0, d1, d2, w), Poly(p0.z, p1.z, p2.z, p3.z, d0, d1, d2, w));
        }

        void Measure() { if (arc != null) return; var a = new double[201]; var last = Point(0); double sum = 0; for (int p = 1; p <= 200; p++) { var c = Point(p / 200.0); sum += Math.Sqrt(DistSq(c, last)); a[p] = sum; last = c; } arc = a; }
        public double Length { get { Measure(); return arc[200]; } }
        double ToT(double u)
        {
            Measure(); double target = u * arc[200]; int lo = 0, hi = 200, i; while (lo <= hi) { i = lo + (hi - lo) / 2; double c = arc[i] - target; if (c < 0) lo = i + 1; else if (c > 0) hi = i - 1; else { hi = i; break; } }
            i = hi; if (i < 0) return 0; if (arc[i] == target || i == 200) return i / 200.0; return (i + (target - arc[i]) / (arc[i + 1] - arc[i])) / 200;
        }

        /// <summary>By arc length, like getPointAt.</summary>
        public V3 PointAt(double u) => Point(ToT(u));
        public V3 Tangent(double t) { double a = t - 0.0001, b = t + 0.0001; if (a < 0) a = 0; if (b > 1) b = 1; var d = Point(b) - Point(a); double l = d.Length; return d * (1 / (l == 0 ? 1 : l)); }
        public V3 TangentAt(double u) => Tangent(ToT(u));
        public List<V3> Sample(int divisions) { var l = new List<V3>(); for (int i = 0; i <= divisions; i++) l.Add(Point((double)i / divisions)); return l; }
        /// <summary>Evenly spaced, like getSpacedPoints.</summary>
        public List<V3> SampleAt(int divisions) { var l = new List<V3>(); for (int i = 0; i <= divisions; i++) l.Add(PointAt((double)i / divisions)); return l; }

        /// <summary>computeFrenetFrames: tangents, normals and binormals at segments + 1 evenly spaced points.</summary>
        public void Frames(int segments, bool closed, out V3[] T, out V3[] N, out V3[] B)
        {
            int n = segments + 1; T = new V3[n]; N = new V3[n]; B = new V3[n]; for (int i = 0; i < n; i++) T[i] = TangentAt((double)i / segments);
            double tx = Math.Abs(T[0].x), ty = Math.Abs(T[0].y), tz = Math.Abs(T[0].z), min = double.MaxValue; var nor = new V3(); if (tx <= min) { min = tx; nor = new V3(1, 0, 0); } if (ty <= min) { min = ty; nor = new V3(0, 1, 0); } if (tz <= min) nor = new V3(0, 0, 1);
            var v = T[0].Cross(nor); double l = v.Length; v = v * (1 / (l == 0 ? 1 : l)); N[0] = T[0].Cross(v); B[0] = T[0].Cross(N[0]);
            for (int i = 1; i < n; i++) { N[i] = N[i - 1]; v = T[i - 1].Cross(T[i]); l = v.Length; if (l > 2.220446049250313e-16) N[i] = Turn(N[i], v * (1 / l), Math.Acos(Math.Max(-1, Math.Min(1, T[i - 1].Dot(T[i]))))); B[i] = T[i].Cross(N[i]); }
            if (!closed) return; double th = Math.Acos(Math.Max(-1, Math.Min(1, N[0].Dot(N[segments])))) / segments; if (T[0].Dot(N[0].Cross(N[segments])) > 0) th = -th;
            for (int i = 1; i < n; i++) { N[i] = Turn(N[i], T[i], th * i); B[i] = T[i].Cross(N[i]); }
        }
        static V3 Turn(V3 v, V3 a, double angle)
        {
            double c = Math.Cos(angle), s = Math.Sin(angle), t = 1 - c, x = a.x, y = a.y, z = a.z, tx = t * x, ty = t * y;
            return new V3((tx * x + c) * v.x + (tx * y - s * z) * v.y + (tx * z + s * y) * v.z, (tx * y + s * z) * v.x + (ty * y + c) * v.y + (ty * z - s * x) * v.z, (tx * z - s * y) * v.x + (ty * z + s * x) * v.y + (t * z * z + c) * v.z);
        }
    }
}
