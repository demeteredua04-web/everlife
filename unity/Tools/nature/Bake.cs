using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using Everlife.Nature;

/// <summary>
/// Paints the plant and ground pictures of the realistic look and shapes the mountains. All of it is our own work, made by the code in this folder.
///   Tools/nature/bake.sh - [leaves] [bark] [turf] [hills] [name of one sprite]      writes to Assets/Everlife/Resources/Nature
/// </summary>
public static class Bake
{
    public static int Main(string[] a)
    {
        string to = a[0]; Directory.CreateDirectory(to); var want = new List<string>(a); want.RemoveAt(0); bool All = want.Count == 0; var t = Stopwatch.StartNew(); System.Threading.Thread.CurrentThread.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
        try { System.Diagnostics.Process.GetCurrentProcess().PriorityClass = ProcessPriorityClass.BelowNormal; } catch { }
        if (All || want.Contains("leaves")) Leaves(to, 256); if (All || want.Contains("bark")) Ground.Bark(to); if (All || want.Contains("turf")) Ground.Turf(to); if (All || want.Contains("noise")) Ground.Grain(to); if (All || want.Contains("hills")) Mountains.Make(to);
        Show(to, want); Console.WriteLine("done in " + t.ElapsedMilliseconds + " ms"); return 0;
    }
    static void Leaves(string to, int cell)
    {
        int side = cell * Sprites.Grid; var c = new byte[side * side * 4]; var n = new byte[side * side * 4]; for (int i = 0; i < side * side; i++) { n[i * 4] = n[i * 4 + 1] = 128; n[i * 4 + 3] = 255; }
        var jobs = new List<(string, int, Sprites.Sprite)>(); foreach (var s in Sprites.All) for (int i = 0; i < s.Value.Length; i++) jobs.Add((s.Key, i, s.Value[i]));
        Parallel.ForEach(jobs, new ParallelOptions { MaxDegreeOfParallelism = 6 }, j =>
        {
            var (name, i, s) = j; int w = s.w * cell, h = s.h * cell; var v = new Canvas(w, h, s.h > 1 ? 2 : 3); Plants.Paint(v, name, i); v.Finish(name.Contains("loom") || s.h == 1 ? 0.12 : 0.06, 0.85, out var a, out var b);
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) { int o = (y * w + x) * 4, p = ((s.y * cell + y) * side + s.x * cell + x) * 4; for (int k = 0; k < 3; k++) c[p + k] = Out.Srgb(a[o + k]); c[p + 3] = Out.B(a[o + 3]); n[p] = Out.B(b[o] * 0.5 + 0.5); n[p + 1] = Out.B(b[o + 1] * 0.5 + 0.5); n[p + 2] = Out.B(b[o + 2]); n[p + 3] = Out.B(b[o + 3]); }
        });
        Out.Png(Path.Combine(to, "leaves_c.png"), side, side, 4, c); Out.Png(Path.Combine(to, "leaves_n.png"), side, side, 4, n);
    }
    /// <summary>The named pictures with simple light on a grey background, for looking at: show.png.</summary>
    static void Show(string to, List<string> want)
    {
        const int cell = 256, W = 1536; var o = new byte[W * 3072 * 3]; for (int i = 0; i < o.Length; i++) o[i] = 160; int px = 0, py = 0, row = 0; var jobs = new List<(string, int, int, int, int, int)>(); foreach (var name in want) { bool known = false; foreach (var s in Sprites.All) known |= s.Key == name; if (!known) continue; var l = Sprites.Of(name); for (int i = 0; i < l.Length; i++) { int w = l[i].w * cell / (l[i].h > 1 ? 2 : 1), h = l[i].h * cell / (l[i].h > 1 ? 2 : 1); if (px + w > W) { px = 0; py += row; row = 0; } if (py + h > 3072) break; jobs.Add((name, i, px, py, w, h)); px += w; row = Math.Max(row, h); } } if (jobs.Count == 0) return;
        Parallel.ForEach(jobs, new ParallelOptions { MaxDegreeOfParallelism = 6 }, j =>
        {
            var (name, i, x0, y0, w, h) = j; var v = new Canvas(w, h, 3); Plants.Paint(v, name, i); v.Finish(Sprites.Of(name)[0].h == 1 ? 0.12 : 0.06, 0.85, out var a, out var b); for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) { int q = (y * w + x) * 4; double k = (0.35 + 0.9 * Math.Max(0, b[q] * 0.4 + b[q + 1] * 0.5 + 0.75 * Math.Sqrt(Math.Max(0, 1 - b[q] * b[q] - b[q + 1] * b[q + 1])))) * b[q + 3], al = a[q + 3]; bool grey = Math.Abs(a[q] - a[q + 1]) < 0.01 && Math.Abs(a[q] - a[q + 2]) < 0.01; double[] tint = grey ? (Sprites.Of(name)[0].h == 1 ? new[] { 2.4, 0.35, 0.5 } : new[] { 0.42, 0.72, 0.17 }) : new[] { 1.0, 1, 1 }; for (int c = 0; c < 3; c++) o[((3071 - y0 - (h - 1 - y)) * W + x0 + x) * 3 + c] = Out.Srgb(a[q + c] * tint[c] * k * al + 0.35 * (1 - al)); }
        });
        int H = Math.Min(3072, py + row); var r = new byte[W * H * 3]; Buffer.BlockCopy(o, W * (3072 - H) * 3, r, 0, r.Length); Out.Png(Path.Combine(to, "show.png"), W, H, 3, r);
    }
}
