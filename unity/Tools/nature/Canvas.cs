using System;
using System.IO;
using System.IO.Compression;
using Everlife.Geometry;
using Everlife.Nature;

/// <summary>
/// A small picture drawn from real little shapes (leaves, needles, petals) seen straight from the front, with a depth for every point, so that near leaves cover far ones and shade them.
/// Space: x to the right, y up, z towards the viewer; the picture shows x -0.5*aspect..0.5*aspect, y 0..1.
/// </summary>
public sealed class Canvas
{
    public readonly int W, H, S; readonly int w, h; readonly float[] z, c, n, t; readonly double unit;
    public struct Dot { public double r, g, b, du, dv, thin; public bool cut; public void Grey(double v) { r = g = b = v; } }
    public delegate void Shade(double u, double v, ref Dot d);
    public Canvas(int width, int height, int fine) { W = width; H = height; S = fine; w = W * S; h = H * S; unit = h; z = new float[w * h]; c = new float[w * h * 3]; n = new float[w * h * 3]; t = new float[w * h]; for (int i = 0; i < z.Length; i++) z[i] = -1e9f; }

    /// <summary>A bent patch of (nu+1)*(nv+1) points; shade gets its own coordinates 0..1 and says colour, relief (slopes along u and v) or a hole.</summary>
    public void Patch(V3[] p, int nu, int nv, Shade shade)
    {
        for (int j = 0; j < nv; j++) for (int i = 0; i < nu; i++)
            { int a = j * (nu + 1) + i, b = a + 1, d = a + nu + 1, e = d + 1; double u0 = (double)i / nu, u1 = (double)(i + 1) / nu, v0 = (double)j / nv, v1 = (double)(j + 1) / nv; Tri(p, nu, nv, a, b, e, u0, v0, u1, v0, u1, v1, shade); Tri(p, nu, nv, a, e, d, u0, v0, u1, v1, u0, v1, shade); }
    }
    static V3 Along(V3[] p, int i, int nu, int nv, bool v) { int s = nu + 1, x = i % s, y = i / s; int a, b; if (v) { a = y > 0 ? i - s : i; b = y < nv ? i + s : i; } else { a = x > 0 ? i - 1 : i; b = x < nu ? i + 1 : i; } return (p[b] - p[a]).Normalized; }
    void Tri(V3[] p, int nu, int nv, int a, int b, int d, double ua, double va, double ub, double vb, double ud, double vd, Shade shade)
    {
        V3 A = p[a], B = p[b], D = p[d]; double ax = A.x * unit + w * 0.5, ay = A.y * unit, bx = B.x * unit + w * 0.5, by = B.y * unit, dx = D.x * unit + w * 0.5, dy = D.y * unit, area = (bx - ax) * (dy - ay) - (by - ay) * (dx - ax); if (Math.Abs(area) < 1e-9) return;
        int x0 = Math.Max(0, (int)Math.Floor(Math.Min(ax, Math.Min(bx, dx)))), x1 = Math.Min(w - 1, (int)Math.Ceiling(Math.Max(ax, Math.Max(bx, dx)))), y0 = Math.Max(0, (int)Math.Floor(Math.Min(ay, Math.Min(by, dy)))), y1 = Math.Min(h - 1, (int)Math.Ceiling(Math.Max(ay, Math.Max(by, dy)))); if (x0 > x1 || y0 > y1) return;
        V3 ta = Along(p, a, nu, nv, false), tb = Along(p, b, nu, nv, false), td = Along(p, d, nu, nv, false), sa = Along(p, a, nu, nv, true), sb = Along(p, b, nu, nv, true), sd = Along(p, d, nu, nv, true); double k = 1 / area; var dot = new Dot();
        for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++)
            {
                double px = x + 0.5, py = y + 0.5, wb = ((px - ax) * (dy - ay) - (py - ay) * (dx - ax)) * k, wd = ((bx - ax) * (py - ay) - (by - ay) * (px - ax)) * k, wa = 1 - wb - wd; if (wa < -1e-6 || wb < -1e-6 || wd < -1e-6) continue;
                double Z = A.z * wa + B.z * wb + D.z * wd; int i = y * w + x; if (Z <= z[i]) continue; dot.cut = false; dot.du = dot.dv = 0; dot.thin = 1; shade(ua * wa + ub * wb + ud * wd, va * wa + vb * wb + vd * wd, ref dot); if (dot.cut) continue;
                V3 U = ta * wa + tb * wb + td * wd, V = sa * wa + sb * wb + sd * wd, m = U.Cross(V).Normalized; if (m.z < 0) m = -m; m = (m - U * dot.du - V * dot.dv).Normalized; if (m.z < 0.05) { m.z = 0.05; m = m.Normalized; }
                z[i] = (float)Z; int q = i * 3; c[q] = (float)dot.r; c[q + 1] = (float)dot.g; c[q + 2] = (float)dot.b; n[q] = (float)m.x; n[q + 1] = (float)m.y; n[q + 2] = (float)m.z; t[i] = (float)dot.thin;
            }
    }

    // ---- simple shapes ----
    /// <summary>A round stick.</summary>
    public void Stick(V3 a, V3 b, double r0, double r1, double red, double green, double blue, double thin = 0)
    {
        var d = b - a; var s = new V3(-d.y, d.x, 0).Normalized; if (s.LengthSq == 0) s = new V3(1, 0, 0); const int nu = 4; var p = new V3[(nu + 1) * 2]; for (int j = 0; j < 2; j++) for (int i = 0; i <= nu; i++) { double x = i * 2.0 / nu - 1, r = j == 0 ? r0 : r1; p[j * (nu + 1) + i] = (j == 0 ? a : b) + s * (x * r) + new V3(0, 0, Math.Sqrt(Math.Max(0, 1 - x * x)) * r); }
        Patch(p, nu, 1, (double u, double v, ref Dot o) => { double k = 0.8 + 0.25 * Noise.At(u * 5 + a.x * 90, v * 14 + a.y * 90, 5); o.r = red * k; o.g = green * k; o.b = blue * k; o.thin = thin; });
    }
    /// <summary>A leaf or petal: "along" its length, "face" its upper side. shape(v) = half width; bend lowers the tip, fold lifts the sides, roll waves the edge.</summary>
    public void Leaf(V3 at, V3 along, V3 face, double length, double widest, double bend, double fold, double roll, Shade shade, int nu = 8, int nv = 12)
    {
        along = along.Normalized; var side = along.Cross(face).Normalized; if (side.LengthSq == 0) side = new V3(1, 0, 0); face = side.Cross(along).Normalized; var p = new V3[(nu + 1) * (nv + 1)]; double wave = at.x * 37 + at.y * 53;
        for (int j = 0; j <= nv; j++) for (int i = 0; i <= nu; i++)
            { double v = (double)j / nv, x = i * 2.0 / nu - 1, ang = bend * v, s = Math.Abs(bend) < 1e-3 ? v : Math.Sin(ang) / bend, q = Math.Abs(bend) < 1e-3 ? 0 : (1 - Math.Cos(ang)) / bend; p[j * (nu + 1) + i] = at + along * (length * s) - face * (length * q) + side * (x * widest * length) + face * (Math.Abs(x) * widest * length * fold + roll * length * Math.Sin(v * 9 + wave + (x > 0 ? 2 : 0)) * x * x); }
        Patch(p, nu, nv, shade);
    }

    // ---- result ----
    /// <summary>Shrinks to the final size: colour (linear), alpha, direction, translucency, openness; the colour also spreads under the see-through part.</summary>
    public void Finish(double shadeSize, double shadeDepth, out float[] rgba, out float[] nts)
    {
        rgba = new float[W * H * 4]; nts = new float[W * H * 4]; var low = new float[W * H]; int N = S * S;
        for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
            {
                double r = 0, g = 0, b = 0, nx = 0, ny = 0, nz = 0, th = 0, zz = 0; int k = 0; for (int j = 0; j < S; j++) for (int i = 0; i < S; i++) { int q = (y * S + j) * w + x * S + i; if (z[q] < -1e8f) continue; k++; r += c[q * 3]; g += c[q * 3 + 1]; b += c[q * 3 + 2]; nx += n[q * 3]; ny += n[q * 3 + 1]; nz += n[q * 3 + 2]; th += t[q]; zz += z[q]; }
                int o = (y * W + x) * 4; low[y * W + x] = k > 0 ? (float)(zz / k) : -1e9f; if (k == 0) continue; double m = 1.0 / k; rgba[o] = (float)(r * m); rgba[o + 1] = (float)(g * m); rgba[o + 2] = (float)(b * m); rgba[o + 3] = (float)k / N; double l = Math.Sqrt(nx * nx + ny * ny + nz * nz); nts[o] = (float)(nx / l); nts[o + 1] = (float)(ny / l); nts[o + 2] = (float)(th * m);
            }
        // how much neighbours stand above each point
        const int rays = 12; int R = Math.Max(2, (int)(shadeSize * H)); for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
            {
                int i = y * W + x; if (low[i] < -1e8f) { nts[i * 4 + 3] = 1; continue; } double sum = 0; for (int a = 0; a < rays; a++) { double A = (a + Noise.Hash(x, y, 3)) * Math.PI * 2 / rays, best = 0; for (int s = 1; s <= 5; s++) { double d = R * s / 5.0; int xx = x + (int)(Math.Cos(A) * d), yy = y + (int)(Math.Sin(A) * d); if (xx < 0 || yy < 0 || xx >= W || yy >= H) break; double up = (low[yy * W + xx] - low[i]) * H / d; if (up > best && up < 1e6) best = up; } sum += best / Math.Sqrt(1 + best * best); }
                double open = 1 - shadeDepth * sum / rays; nts[i * 4 + 3] = (float)Math.Max(0.15, Math.Min(1, open));
            }
        Spread(rgba, nts);
    }
    void Spread(float[] a, float[] b)
    {
        var full = new bool[W * H]; double mr = 0, mg = 0, mb = 0, m = 0; for (int i = 0; i < full.Length; i++) if (a[i * 4 + 3] > 0) { full[i] = true; mr += a[i * 4]; mg += a[i * 4 + 1]; mb += a[i * 4 + 2]; m++; } if (m == 0) return; mr /= m; mg /= m; mb /= m;
        for (int pass = 0; pass < 10; pass++)
        {
            var next = (bool[])full.Clone(); for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) { int i = y * W + x; if (full[i]) continue; int k = 0; double r = 0, g = 0, bl = 0, n0 = 0, n1 = 0, th = 0; for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++) { int xx = x + dx, yy = y + dy; if (xx < 0 || yy < 0 || xx >= W || yy >= H) continue; int q = yy * W + xx; if (!full[q]) continue; k++; r += a[q * 4]; g += a[q * 4 + 1]; bl += a[q * 4 + 2]; n0 += b[q * 4]; n1 += b[q * 4 + 1]; th += b[q * 4 + 2]; } if (k == 0) continue; next[i] = true; a[i * 4] = (float)(r / k); a[i * 4 + 1] = (float)(g / k); a[i * 4 + 2] = (float)(bl / k); b[i * 4] = (float)(n0 / k); b[i * 4 + 1] = (float)(n1 / k); b[i * 4 + 2] = (float)(th / k); } full = next;
        }
        for (int i = 0; i < full.Length; i++) if (!full[i]) { a[i * 4] = (float)mr; a[i * 4 + 1] = (float)mg; a[i * 4 + 2] = (float)mb; b[i * 4 + 2] = 0.8f; }
    }
}

/// <summary>Writes pictures: rows from the bottom up, as textures count them.</summary>
public static class Out
{
    public static byte B(double v) => (byte)Math.Max(0, Math.Min(255, v * 255 + 0.5));
    public static byte Srgb(double c) => B(c <= 0.0031308 ? c * 12.92 : 1.055 * Math.Pow(c, 1 / 2.4) - 0.055);
    public static double Lin(double s) => s <= 0.04045 ? s / 12.92 : Math.Pow((s + 0.055) / 1.055, 2.4);
    public static void Png(string file, int w, int h, int channels, byte[] d)
    {
        using (var f = File.Create(file))
        {
            void Chunk(string kind, byte[] b, int len) { var x = new byte[len + 12]; x[0] = (byte)(len >> 24); x[1] = (byte)(len >> 16); x[2] = (byte)(len >> 8); x[3] = (byte)len; for (int i = 0; i < 4; i++) x[4 + i] = (byte)kind[i]; Buffer.BlockCopy(b, 0, x, 8, len); uint c = 0xffffffff; for (int i = 4; i < len + 8; i++) { c ^= x[i]; for (int k = 0; k < 8; k++) c = (c & 1) != 0 ? c >> 1 ^ 0xedb88320 : c >> 1; } c = ~c; for (int i = 0; i < 4; i++) x[len + 8 + i] = (byte)(c >> (24 - i * 8)); f.Write(x, 0, x.Length); }
            f.Write(new byte[] { 0x89, 80, 78, 71, 13, 10, 26, 10 }, 0, 8); Chunk("IHDR", new byte[] { (byte)(w >> 24), (byte)(w >> 16), (byte)(w >> 8), (byte)w, (byte)(h >> 24), (byte)(h >> 16), (byte)(h >> 8), (byte)h, 8, (byte)(channels == 1 ? 0 : channels == 3 ? 2 : 6), 0, 0, 0 }, 13);
            var m = new MemoryStream(); m.WriteByte(0x78); m.WriteByte(0x9c); uint a1 = 1, a2 = 0; int row = w * channels; var line = new byte[row + 1];
            using (var z = new DeflateStream(m, CompressionLevel.Optimal, true)) for (int y = 0; y < h; y++) { int o = (h - 1 - y) * row, p = o + row; line[0] = y > 0 ? (byte)2 : (byte)0; for (int i = 0; i < row; i++) line[i + 1] = (byte)(d[o + i] - (y > 0 ? d[p + i] : 0)); z.Write(line, 0, line.Length); foreach (byte b in line) { a1 += b; if (a1 >= 65521) a1 -= 65521; a2 += a1; a2 %= 65521; } }
            m.WriteByte((byte)(a2 >> 8)); m.WriteByte((byte)a2); m.WriteByte((byte)(a1 >> 8)); m.WriteByte((byte)a1); Chunk("IDAT", m.GetBuffer(), (int)m.Length); Chunk("IEND", new byte[0], 0);
        }
    }
}
