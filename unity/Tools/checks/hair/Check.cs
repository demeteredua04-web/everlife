using System; using System.Collections.Generic; using System.Diagnostics; using System.IO; using System.Linq; using System.Text; using System.Threading; using Everlife.Core; using Everlife.Geometry; using Everlife.People;
/// <summary>Reads what record.mjs streams from the original game and compares it with the C# version, every vertex. Usage: ... | check.exe everlife-data.json people.bin</summary>
static partial class Check
{
    static BinaryReader In; static readonly Dictionary<string, BodyShape> shapes = new Dictionary<string, BodyShape>(); static readonly SortedDictionary<string, Stat> stats = new SortedDictionary<string, Stat>(StringComparer.Ordinal); static int cases, bad; static readonly List<string> notes = new List<string>();
    sealed class Stat { public double max, sum; public long n, over4, over5; }
    static void Note(string s) { bad++; if (notes.Count < 40) notes.Add(s); }
    static Map<object> Head(out Dictionary<string, Array> arr)
    {
        arr = new Dictionary<string, Array>(); int n = In.ReadInt32(); var h = (Map<object>)Json.Parse(Encoding.UTF8.GetString(In.ReadBytes(n)));
        foreach (List<object> a in (List<object>)h["a"]) { int c = (int)(double)a[2]; string t = (string)a[1]; int sz = t == "b" ? 1 : t == "w" ? 2 : 4; var raw = In.ReadBytes(c * sz); Array r = t == "f" ? new float[c] : t == "u" ? new uint[c] : t == "w" ? (Array)new ushort[c] : new byte[c]; Buffer.BlockCopy(raw, 0, r, 0, raw.Length); arr[(string)a[0]] = r; } return h;
    }
    static double Num(object o) => Convert.ToDouble(o); static string Str(object o) => o as string;
    static void Near(string what, double a, double b) { if (!stats.TryGetValue(what, out var s)) stats[what] = s = new Stat(); double d = Math.Abs(a - b); if (double.IsNaN(d)) { if (double.IsNaN(a) && double.IsNaN(b)) return; d = 1e9; } s.n++; s.sum += d; if (d > s.max) s.max = d; if (d > 1e-4) s.over4++; if (d > 1e-5) s.over5++; }
    static bool Floats(string what, string id, Array o, float[] c, double scale = 1)
    {
        if (o == null && c == null) return true; if (o == null || c == null || o.Length != c.Length) { Note($"{id}: {what} length {o?.Length} / {c?.Length}"); return false; } double worst = 0; if (!stats.TryGetValue(what, out var s)) stats[what] = s = new Stat(); var of = o as float[]; var ob = o as byte[];
        for (int i = 0; i < c.Length; i++) { double d = Math.Abs((of != null ? of[i] : ob[i] * scale) - c[i]); if (double.IsNaN(d)) d = 1e9; s.sum += d; if (d > worst) worst = d; if (d > 1e-4) s.over4++; if (d > 1e-5) s.over5++; } s.n += c.Length; if (worst > s.max) s.max = worst; if (worst > 1e-4) { Note($"{id}: {what} differs by {worst:0.######}"); return false; } return true;
    }
    static bool Same(string kind, string id, Dictionary<string, Array> a, MeshData m)
    {
        bool ok = Floats(kind + " position", id, a.TryGetValue("P", out var P) ? P : null, m.P) & Floats(kind + " normal", id, a.TryGetValue("N", out var N) ? N : null, m.N) & Floats(kind + " uv", id, a.TryGetValue("UV", out var uv) ? uv : null, m.UV) & Floats(kind + " colour", id, a.TryGetValue("color", out var col) ? col : null, m.Get("color")) & Floats(kind + " bone", id, a.TryGetValue("si", out var si) ? si : null, m.Get("si")) & Floats(kind + " weight", id, a.TryGetValue("sw", out var sw) ? sw : null, m.Get("sw"), 1 / 255.0);
        var ix = a.TryGetValue("I", out var I) ? (uint[])I : null; if ((ix?.Length ?? -1) != (m.I?.Length ?? -1)) { Note($"{id}: index count {ix?.Length} / {m.I?.Length}"); return false; } if (ix != null) for (int i = 0; i < ix.Length; i++) if (ix[i] != m.I[i]) { Note($"{id}: index {i} differs"); return false; } return ok;
    }
    sealed class Style { public double js, cs, js6, cs6; public int n, n6, tri, tMin = int.MaxValue, tMax; }
    static readonly Dictionary<string, Style> styles = new Dictionary<string, Style>(); static readonly List<string> order = new List<string>(); static readonly List<KeyValuePair<Map<object>, uint>> again = new List<KeyValuePair<Map<object>, uint>>();
    static MeshData Make(Map<object> h) { var S = shapes[Str(h["shape"])]; var a = new Appearance { hair = Json.To<Hair>(h["hair"]) }; return HairMaker.Build(a, S, Num(h["detail"])); }
    static uint Print(MeshData m) { unchecked { uint h = 2166136261; foreach (var a in new[] { m.P, m.N, m.UV, m.Get("color") }) { var b = new byte[a.Length * 4]; Buffer.BlockCopy(a, 0, b, 0, b.Length); foreach (byte x in b) h = (h ^ x) * 16777619; } return h; } }

    static int Main(string[] args)
    {
        In = new BinaryReader(new BufferedStream(Console.OpenStandardInput(), 1 << 20)); Db.Load(File.ReadAllText(args[0])); PeopleData.Load(File.ReadAllBytes(args[1])); var w = Stopwatch.StartNew(); HairMaker.Prepare(); Console.WriteLine($"shared tables and head sampling: {w.Elapsed.TotalMilliseconds:0} ms"); var total = Stopwatch.StartNew();
        for (bool go = true; go;)
        {
            var h = Head(out var arr); string t = Str(h["t"]);
            switch (t)
            {
                case "end": go = false; break;
                case "shape": { var J = new Dictionary<string, double[]>(); foreach (var p in (Map<object>)h["J"]) J[p.Key] = ((List<object>)p.Value).Select(Num).ToArray(); shapes[Str(h["id"])] = new BodyShape { P = (float[])arr["P"], J = J, height = Num(h["height"]), ground = Num(h["ground"]), head = Num(h["head"]), unit = Num(h["unit"]) }; break; }
                case "head": HeadCase(h); break;
                case "moustache": { cases++; var m = HairMaker.Moustache(shapes[Str(h["shape"])], (float[])arr["Q"], Str(h["color"])); Same("moustache", "moustache " + h["shape"], arr, m); if (!styles.ContainsKey("(moustache)")) { styles["(moustache)"] = new Style { tri = m.TriangleCount }; } break; }
                case "hair": HairCase(h, arr); break;
                default: Other(t, h, arr); break;
            }
        }
        Report(); JewelReport(); if (args.Length > 2 && args[2] == "table") Table(); Threads(); Console.WriteLine($"{cases} cases, {bad} problems, {total.Elapsed.TotalSeconds:0} s"); foreach (var n in notes) Console.WriteLine("  ! " + n); return bad > 0 ? 1 : 0;
    }
    static void HeadCase(Map<object> h)
    {
        cases++; var M = new HeadMap(shapes[Str(h["shape"])]); if (M.Sig() != Str(h["sig"])) Note("head " + h["shape"] + ": fingerprint differs"); var c = (List<object>)h["c"]; for (int i = 0; i < 3; i++) Near("head middle", M.C[i], Num(c[i])); Near("head size", M.K, Num(h["k"])); Near("head size", M.Top, Num(h["top"]));
        foreach (List<object> o in (List<object>)h["pr"]) { var p = o.Select(Num).ToArray(); Near("head Rad", M.Rad(p[0], p[1]), p[3]); Near("head Hairline", M.Hairline(p[1]), p[4]); var at = M.At(p[0], p[1], p[2]); for (int i = 0; i < 3; i++) Near("head At", at[i], p[5 + i]); var d = M.Dist(new V3(p[8], p[9], p[10])); Near("head Dist", d.d, p[11]); for (int i = 0; i < 3; i++) Near("head Dist n", d.n[i], p[12 + i]); }
    }
    static void HairCase(Map<object> h, Dictionary<string, Array> arr)
    {
        cases++; var H = (Map<object>)h["hair"]; string s = Str(H["style"]); double detail = Num(h["detail"]); var w = Stopwatch.StartNew(); var m = Make(h); double ms = w.Elapsed.TotalMilliseconds; bool none = (bool)h["none"];
        if (!styles.TryGetValue(s, out var st)) { styles[s] = st = new Style(); order.Add(s); } if (none != (m == null)) { Note(s + ": null mismatch"); return; } if (none) return; if (cases % 25 == 0) again.Add(new KeyValuePair<Map<object>, uint>(h, Print(m)));
        if (detail == 1) { st.js += Num(h["ms"]); st.cs += ms; st.n++; st.tMin = Math.Min(st.tMin, m.TriangleCount); st.tMax = Math.Max(st.tMax, m.TriangleCount); } else if (detail == 0.68) { st.js6 += Num(h["ms"]); st.cs6 += ms; st.n6++; } if (detail == 1 && Num(H["length"]) == 0 && Num(H["volume"]) == 0 && Str(H["bangs"]) == "nincs" && Str(H["strands"]) == "nincs" && Str(h["shape"]) == "female-felnott") plainJs[s] = Num(h["ms"]);
        Same("hair", $"{s} {h["shape"]} detail {detail} {H["mode"]} len {H["length"]} vol {H["volume"]} {H["bangs"]}/{H["strands"]}", arr, m);
    }
    static void Report()
    {
        Console.WriteLine("\nlargest differences            max          mean         values   >1e-5  >1e-4"); foreach (var p in stats) Console.WriteLine($"{p.Key,-22} {p.Value.max,12:0.00e+00} {p.Value.sum / Math.Max(1, p.Value.n),12:0.00e+00} {p.Value.n,14} {p.Value.over5,7} {p.Value.over4,6}");
        if (order.Count > 0) { double js = 0, cs = 0; foreach (var x in styles.Values) { js += x.js + x.js6; cs += x.cs + x.cs6; } Console.WriteLine($"\n{order.Count} styles; all of these hairdos together: C# {cs / 1000:0.0} s, browser code in Node {js / 1000:0.0} s; triangles at detail 1 from {styles.Values.Where(x => x.n > 0).Min(x => x.tMin)} to {styles.Values.Max(x => x.tMax)}"); }
    }
    /// <summary>Every style alone on one thread, adult woman, no fringe: size, and the middle one of nine timings.</summary>
    static void Table()
    {
        var S = shapes["female-felnott"]; var map = new HeadMap(S); double Ms(Action f) { var t = new List<double>(); for (int i = 0; i < 9; i++) { var w = Stopwatch.StartNew(); f(); t.Add(w.Elapsed.TotalMilliseconds); } t.Sort(); return t[4]; } double[] d = { 1, 0.68, 0.35 };
        Console.WriteLine($"\nhead map alone: {Ms(() => new HeadMap(S)):0.00} ms\nstyle            | triangles d=1 | d=0.68 | d=0.35 | vertices d=1 | ms d=1 | d=0.68 | d=0.35 | browser code ms d=1");
        foreach (var s in order) { var a = new Appearance { hair = new Hair { style = s, color = "#33231a", color2 = "#b58a4e", mode = "egyszinu" } }; var m = d.Select(x => HairMaker.Build(a, S, x, map)).ToArray(); if (m[0] == null) continue; var t = d.Select(x => Ms(() => HairMaker.Build(a, S, x, map))).ToArray(); Console.WriteLine($"{s,-16} | {m[0].TriangleCount,13} | {m[1].TriangleCount,6} | {m[2].TriangleCount,6} | {m[0].VertexCount,12} | {t[0],6:0.0} | {t[1],6:0.0} | {t[2],6:0.0} | {(plainJs.TryGetValue(s, out var j) ? j : 0),6:0.0}"); }
    }
    static readonly Dictionary<string, double> plainJs = new Dictionary<string, double>();
    /// <summary>The same hairdos again, on eight threads at once: must be bit for bit what one thread made.</summary>
    static void Threads()
    {
        if (again.Count == 0) return; int wrong = 0, next = -1; var th = Enumerable.Range(0, 8).Select(_ => new Thread(() => { int i; while ((i = Interlocked.Increment(ref next)) < again.Count * 2) { var c = again[i % again.Count]; if (Print(Make(c.Key)) != c.Value) Interlocked.Increment(ref wrong); } })).ToArray(); foreach (var x in th) x.Start(); foreach (var x in th) x.Join(); Console.WriteLine($"\neight threads at once: {again.Count * 2} hairdos, {wrong} different"); if (wrong > 0) Note("threads: different results");
        GC.Collect(); var big = again.OrderByDescending(c => Make(c.Key).VertexCount).First().Key; Make(big); long before = GC.CollectionCount(0); AppDomain.MonitoringIsEnabled = true; long a0 = AppDomain.CurrentDomain.MonitoringTotalAllocatedMemorySize; var m = Make(big); long used = AppDomain.CurrentDomain.MonitoringTotalAllocatedMemorySize - a0, result = m.VertexCount * (3 + 3 + 2 + 3 + 4 + 4) * 4L + m.I.Length * 4L; Console.WriteLine($"memory for one hairdo ({Str(((Map<object>)big["hair"])["style"])}): {used / 1024} KB allocated, of which {result / 1024} KB is the finished mesh");
    }
    static partial void Other(string t, Map<object> h, Dictionary<string, Array> arr); static partial void JewelReport();
}
