using System; using System.IO; using System.Text; using Everlife.People;
/// <summary>Compares HairTexture with the original's own bytes (see texture.mjs).</summary>
static class CheckTexture
{
    static int bad;
    static void Same(string what, byte[] o, byte[] c, int step, int cstep) { long n = 0, diff = 0; int most = 0; for (int i = 0, k = 0; i < o.Length; i += step, k += cstep) for (int q = 0; q < step; q++) { n++; int d = Math.Abs(o[i + q] - c[k + q]); if (d > 0) { diff++; most = Math.Max(most, d); } } Console.WriteLine($"{what,-22}{n,10} bytes, {diff} differ, largest difference {most}"); if (diff > 0) bad++; }
    static int Main()
    {
        using var f = new BinaryReader(new BufferedStream(Console.OpenStandardInput(), 1 << 20)); int w = f.ReadInt32(), h = f.ReadInt32(); if (w != HairTexture.Width || h != HairTexture.Height) { Console.WriteLine("size differs"); return 1; }
        var t0 = System.Diagnostics.Stopwatch.StartNew(); var t = HairTexture.Paint(); long ms = t0.ElapsedMilliseconds; Same("hair colour, alpha", f.ReadBytes(w * h * 4), t.color, 4, 4); Same("hair normals", f.ReadBytes(w * h * 4), t.normal, 4, 4);
        for (int n = f.ReadInt32(); n > 0; n--) { string name = Encoding.UTF8.GetString(f.ReadBytes(f.ReadInt32())); int W = f.ReadInt32(), H = f.ReadInt32(), gw = f.ReadInt32(), gh = f.ReadInt32(); var src = f.ReadBytes(W * H * 4); var o = f.ReadBytes(gw * gh * 2); if (gw != W / 2 || gh != H) { Console.WriteLine(name + ": size differs"); return 1; } Same(name, o, HairTexture.Unpack(src, W, H), 2, 4); }
        Console.WriteLine($"painted in {ms} ms; {bad} pictures differ"); return bad > 0 ? 1 : 0;
    }
}
