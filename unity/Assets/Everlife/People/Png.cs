using System;
using System.IO;
using System.IO.Compression;

namespace Everlife.People
{
    /// <summary>Reads PNG pictures without any engine, so that it can happen on a worker thread: 8 bits per channel, grey, RGB or RGBA, not interlaced (that is all the game has).</summary>
    public static class Png
    {
        static int I(byte[] b, int o) => b[o] << 24 | b[o + 1] << 16 | b[o + 2] << 8 | b[o + 3];
        /// <summary>Four bytes per pixel, top row first.</summary>
        public static Picture Read(byte[] f)
        {
            if (f.Length < 33 || f[0] != 0x89 || f[1] != 'P') throw new InvalidDataException("not a PNG"); int w = 0, h = 0, n = 0; var z = new MemoryStream();
            for (int o = 8; o + 8 <= f.Length;)
            {
                int len = I(f, o); string kind = "" + (char)f[o + 4] + (char)f[o + 5] + (char)f[o + 6] + (char)f[o + 7]; int d = o + 8;
                if (kind == "IHDR") { w = I(f, d); h = I(f, d + 4); int c = f[d + 9]; n = c == 0 ? 1 : c == 2 ? 3 : c == 6 ? 4 : 0; if (f[d + 8] != 8 || n == 0 || f[d + 12] != 0) throw new InvalidDataException("this kind of PNG is not used in the game"); } else if (kind == "IDAT") z.Write(f, d, len); else if (kind == "IEND") break; o = d + len + 4;
            }
            z.Position = 2; int row = w * n; var a = new byte[row + 1]; var up = new byte[row]; var cur = new byte[row]; var p = new Picture { w = w, h = h, rgba = new byte[w * h * 4] };
            using (var s = new DeflateStream(z, CompressionMode.Decompress)) for (int y = 0, t = 0; y < h; y++)
                {
                    for (int g = 0, r; g < a.Length; g += r) if ((r = s.Read(a, g, a.Length - g)) <= 0) throw new InvalidDataException("PNG ends too early"); int k = a[0];
                    for (int x = 0; x < row; x++)
                    {
                        int l = x >= n ? cur[x - n] : 0, u = up[x], q = x >= n ? up[x - n] : 0, v = a[x + 1]; if (k == 1) v += l; else if (k == 2) v += u; else if (k == 3) v += (l + u) >> 1; else if (k == 4) { int e = l + u - q, i = Math.Abs(e - l), j = Math.Abs(e - u), m = Math.Abs(e - q); v += i <= j && i <= m ? l : j <= m ? u : q; } cur[x] = (byte)v;
                    }
                    var c = p.rgba; for (int x = 0; x < w; x++, t += 4) { int i = x * n; if (n == 1) { c[t] = c[t + 1] = c[t + 2] = cur[i]; c[t + 3] = 255; } else { c[t] = cur[i]; c[t + 1] = cur[i + 1]; c[t + 2] = cur[i + 2]; c[t + 3] = n == 4 ? cur[i + 3] : (byte)255; } } var q2 = up; up = cur; cur = q2;
                }
            return p;
        }
    }
}
