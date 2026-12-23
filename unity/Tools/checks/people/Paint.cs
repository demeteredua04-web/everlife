using System; using System.Collections.Generic; using System.Globalization; using System.IO; using System.Linq; using Everlife.Core; using Everlife.People;
// Compares SkinPaint and Lashes with paint.mjs. Arguments: everlife-data.json people.bin paint.bin [folder for sample pictures]
public sealed class Skin0 { public string name, stage; public Appearance a; } public sealed class Person0 { public string name, stage; public Appearance a; public double preg; }
sealed class Fake : IPictures { public int Size; public Picture Get(string name) => Make(name, Size, Size); public static Picture Make(string name, int w, int h) { int k = 0; foreach (char c in name) k = (k * 31 + c) & 0xffff; var d = new byte[w * h * 4]; for (int y = 0, i = 0; y < h; y++) for (int x = 0; x < w; x++, i += 4) { d[i] = (byte)(90 + ((x * 7 + y * 13 + k) & 127)); d[i + 1] = (byte)(80 + ((x * 5 + y * 3 + k * 3) & 127)); d[i + 2] = (byte)(70 + ((x * 11 + y * 17 + k * 7) & 127)); d[i + 3] = 255; } return new Picture { w = w, h = h, rgba = d }; } }
static class Program
{
    static double[] Rgb(byte[] b) { var o = new double[b.Length / 4 * 3]; for (int i = 0, j = 0; j < o.Length; i += 4, j += 3) { o[j] = b[i]; o[j + 1] = b[i + 1]; o[j + 2] = b[i + 2]; } return o; }
    static int Main(string[] args)
    {
        System.Threading.Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture; Db.Load(File.ReadAllText(args[0])); PeopleData.Load(File.ReadAllBytes(args[1])); var D = new Diff(args[2]); var list = Json.Read<List<Skin0>>(D.Text("list")); const int Z = 256; var pics = new Fake { Size = Z };
        var lid = Lashes.LidLine(); D.Num("eyelid lines", "lidUp", lid.up.SelectMany(q => q).ToArray(), 1e-9); D.Num("eyelid lines", "lidLow", lid.low.SelectMany(q => q).ToArray(), 1e-9); long off = 0, all = 0;
        foreach (var p in list) { D.Str("skin tone", p.name + "/hex", SkinPaint.SkinHex(p.a)); D.Num("skin colour", p.name + "/color", SkinPaint.SkinColor(SkinPaint.SkinHex(p.a)), 1e-9); var got = Rgb(SkinPaint.Paint(p.a, p.stage, Z, pics)); D.Num("skin picture (0-255)", p.name + "/skin", got, 1); var o = D.Doubles(p.name + "/skin"); for (int i = 0; i < o.Length; i++) { all++; if (o[i] != got[i]) off++; } }
        Console.WriteLine("skin pictures: " + off + " of " + all + " values differ (by at most the amount below)");
        var E = new[] { new[] { ("x_blink", 1.0) }, new[] { ("x_smile", 0.8), ("x_slit", 0.3), ("x_part", 0.12) }, new[] { ("x_sad", 0.75), ("x_browUp", 0.8) }, new[] { ("x_open", 0.42) } };
        foreach (var p in list) foreach (var key in D.Keys.Where(x => x.StartsWith(p.name + "/lash/", StringComparison.Ordinal) && x.Count(c => c == '/') == 2).ToList())
            {
                var a = p.a; a.makeup.lash = key.Substring(p.name.Length + 6); double preg = 0; if (p.name[0] == 'v') { int i = int.Parse(p.name.Substring(1)); preg = a.baseBody == "female" && (p.stage == "felnott" || p.stage == "ifjuFelnott") && i % 4 == 0 ? 0.85 : 0; } var s = Shaping.Shape(a, p.stage, preg); double k = s.head / 0.235;
                var g = Lashes.Build(a, s.P, E.Select(m => Shaping.Expression(m.Select(x => new KeyValuePair<string, double>(x.Item1, x.Item2)).ToArray(), k)).ToArray(), k, p.stage == "ovodas" || p.stage == "kisiskolas", out var mo); D.Num("lashes there", key, new double[] { g != null ? 1 : 0 }, 0); if (g == null) continue;
                D.Num("lashes (m)", key + "/P", g.P, 1e-6); D.Num("lash normals", key + "/N", g.N, 1e-6); D.Num("lash triangles", key + "/I", g.I.Select(x => (double)x).ToArray(), 0); for (int i = 0; i < 4; i++) D.Num("lash movement (m)", key + "/M" + i, mo[i], 1e-6);
            }
        foreach (var c in new[] { "#5a7a9a", "#3a2618", "#6f8f4a" }) D.Num("iris picture (0-255)", "iris/" + c, SkinPaint.Iris(Fake.Make("szem", 200, 200), c).rgba.Select(x => (double)x).ToArray(), 0);
        if (args.Length > 3) foreach (var p in list.Where(x => x.name.StartsWith("arny-csillam") || x.name.StartsWith("szakall-") || x.name.StartsWith("tus-"))) { var b = SkinPaint.Paint(p.a, p.stage, 1024, null); using (var f = File.Create(Path.Combine(args[3], p.name.Replace("#", "") + ".rgba"))) f.Write(b, 0, b.Length); }
        D.Report(); return D.Bad == 0 ? 0 : 1;
    }
}
