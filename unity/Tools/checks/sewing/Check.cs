// Compares Sewing, Trims and Vestments with the numbers written by record.mjs.
// Usage: check.exe <everlife-data.json> <people.bin> <data folder> cut|person|paint [full]
using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Text; using System.Threading.Tasks; using Everlife.Core; using Everlife.Geometry; using Everlife.People;
static class Check
{
    sealed class Data
    {
        readonly Dictionary<string, (char t, int n, long at)> d = new Dictionary<string, (char, int, long)>(); readonly byte[] b;
        public Data(string f) { b = File.ReadAllBytes(f); int p = 0; while (p < b.Length) { int l = BitConverter.ToInt32(b, p); string k = Encoding.UTF8.GetString(b, p + 4, l); char t = (char)b[p + 4 + l]; int n = BitConverter.ToInt32(b, p + 5 + l); p += 9 + l; d[k] = (t, n, p); p += n * (t == 's' ? 1 : t == 'd' ? 8 : 4); } }
        public bool Has(string k) => d.ContainsKey(k);
        T[] A<T>(string k, char t, int s) { if (!d.TryGetValue(k, out var e)) return null; if (e.t != t) throw new Exception(k + " is " + e.t); var o = new T[e.n]; Buffer.BlockCopy(b, (int)e.at, o, 0, e.n * s); return o; }
        public float[] F(string k) => A<float>(k, 'f', 4); public double[] D(string k) => A<double>(k, 'd', 8); public int[] I(string k) => A<int>(k, 'i', 4); public string S(string k) { var e = d[k]; return Encoding.UTF8.GetString(b, (int)e.at, e.n); }
    }
    // ---- comparison: worst difference per group and attribute; anything over the limit is listed ----
    sealed class Stat { public double max; public long n, over; public string where; }
    static readonly SortedDictionary<string, Stat> stats = new SortedDictionary<string, Stat>(StringComparer.Ordinal); static readonly List<string> bad = new List<string>(); static int meshes;
    static void Fail(string s) { lock (bad) bad.Add(s); }
    static void Cmp(string group, string attr, string name, float[] a, float[] b, double tol = 1e-4)
    {
        if (a == null || b == null) { if (a != b) Fail($"{name} {attr}: {(a == null ? "missing here" : "not in the original")}"); return; } if (a.Length != b.Length) { Fail($"{name} {attr}: length {a.Length}, original {b.Length}"); return; }
        double m = 0; int at = -1, over = 0; for (int i = 0; i < a.Length; i++) { double q = Math.Abs((double)a[i] - b[i]); if (double.IsNaN(a[i]) != double.IsNaN(b[i])) q = 9; if (q > tol) over++; if (q > m) { m = q; at = i; } }
        lock (stats) { if (!stats.TryGetValue(group + " " + attr, out var s)) stats[group + " " + attr] = s = new Stat(); s.n += a.Length; s.over += over; if (m > s.max) { s.max = m; s.where = name + " @" + at + "/" + a.Length; } } if (over > 0) Fail($"{name} {attr}: {over} of {a.Length} over {tol}, worst {m:g4} at {at} ({a[at]} / {b[at]})");
    }
    static void Ints(string name, int[] a, int[] b) { if (a == null || b == null) { if (a != b) Fail(name + " triangles: missing on one side"); return; } if (a.Length != b.Length) { Fail($"{name} triangles: {a.Length / 3}, original {b.Length / 3}"); return; } int c = 0; for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) c++; if (c > 0) Fail($"{name} triangles: {c} indices differ"); }
    static void Mesh(string group, string k, MeshData g, Data D)
    {
        System.Threading.Interlocked.Increment(ref meshes); if (g == null) { Fail(k + ": missing here"); return; } if (!D.Has(k + "/P")) { Fail(k + ": not in the original"); return; } Cmp(group, "position", k, g.P, D.F(k + "/P")); Cmp(group, "normal", k, g.N, D.F(k + "/N"), 1e-3); Cmp(group, "uv", k, g.UV, D.F(k + "/UV")); Ints(k, g.I, D.I(k + "/I"));
        foreach (string n in new[] { "aTint", "aTwo", "aCut", "aF", "aRib", "skinIndex", "skinWeight" }) Cmp(group, n, k, g.Get(n == "skinIndex" ? "si" : n == "skinWeight" ? "sw" : n), D.F(k + "/" + n)); int ex = g.Extra?.Count ?? 0, or = new[] { "aTint", "aTwo", "aCut", "aF", "aRib", "skinIndex", "skinWeight" }.Count(n => D.Has(k + "/" + n)); if (ex != or) Fail($"{k}: {ex} attributes, original {or}");
    }
    static MeshData Load(Data D, string k) { var g = new MeshData { P = D.F(k + "/P"), I = D.I(k + "/I") }; g.Set("si", D.F(k + "/skinIndex"), 4); g.Set("sw", D.F(k + "/skinWeight"), 4); return g; }
    static Dictionary<string, Fine> Fines(Data D)
    {
        var o = new Dictionary<string, Fine>(); byte[] B(int[] a) => a.Select(x => (byte)x).ToArray(); ushort[] U(int[] a) => a.Select(x => (ushort)x).ToArray();
        foreach (string id in D.S("ids").Split(',')) { var n = D.I(id + "/n"); o[id] = new Fine { n0 = n[0], n = n[1], pa = U(D.I(id + "/pa")), pb = U(D.I(id + "/pb")), idx = D.I(id + "/idx"), cut = D.F(id + "/cut"), pos = D.F(id + "/pos"), uv = D.F(id + "/uv"), si = B(D.I(id + "/si")), sw = B(D.I(id + "/sw")) }; } return o;
    }
    static SewnPart Part(string id, Dictionary<string, SewnPart> given) { int h = id.IndexOf('#'); string own = id.Substring(0, h), n = id.Substring(h + 1); if (own.StartsWith("u_")) return Wardrobe.Under[own.Substring(2)]; return int.TryParse(n, out int i) ? (SewnPart)Wardrobe.Sewing[own].Parts[i] : given[id]; }
    static List<string> Strs(object o) => ((List<object>)o).Select(x => (string)x).ToList();

    static int Main(string[] a)
    {
        Db.Load(File.ReadAllText(a[0])); PeopleData.Load(File.ReadAllBytes(a[1])); var sw = System.Diagnostics.Stopwatch.StartNew(); string dir = a[2], who = "cut"; if (a[3] == "paint") { Paint(new Data(Path.Combine(dir, "paint.bin")), dir); return Report("paint", sw, a.Length > 4); }
        var FD = new Data(Path.Combine(dir, "fine.bin")); var parts = Json.Read<List<SewnPart>>(FD.S("parts")); var ids = FD.S("ids").Split(','); var given = new Dictionary<string, SewnPart>(); for (int i = 0; i < ids.Length; i++) given[ids[i]] = parts[i];
        if (a[3] == "cut") Cuts(new Data(Path.Combine(dir, "cut.bin")), FD, ids, given); else who = Person(new Data(Path.Combine(dir, "person.bin")), Fines(FD), ids, given);
        return Report(who, sw, a.Length > 4);
    }
    static int Report(string who, System.Diagnostics.Stopwatch sw, bool full)
    {
        Console.WriteLine($"== {who}: {meshes} meshes, {bad.Count} problems, {sw.ElapsedMilliseconds} ms"); if (full) foreach (var s in stats) Console.WriteLine($"  {s.Key,-24} worst {s.Value.max,10:g3} of {s.Value.n,10} numbers, over limit {s.Value.over}  {s.Value.where}"); else Console.WriteLine("  worst: " + string.Join(", ", stats.GroupBy(s => s.Key.Substring(s.Key.LastIndexOf(' ') + 1)).Select(g => g.Key + " " + g.Max(x => x.Value.max).ToString("g2")))); foreach (string s in bad.Take(40)) Console.WriteLine("  ! " + s); return bad.Count > 0 ? 1 : 0;
    }

    // ---- pictures: edges are drawn slightly differently by every engine, so mean difference and the share of clearly different pixels count ----
    static void Paint(Data D, string dir)
    {
        foreach (var p in Json.Read<List<Map<object>>>(D.S("pics")))
        {
            string name = (string)p["name"]; int w = (int)(double)p["w"], h = (int)(double)p["h"]; var b = Convert.FromBase64String(D.S("pic/" + name)); var t = System.Diagnostics.Stopwatch.StartNew(); var im = Vestments.Paint("papi|" + name); long ms = t.ElapsedMilliseconds; if (im == null || im.w != w || im.h != h) { Fail(name + ": size"); continue; }
            double sum = 0; int far = 0, worst = 0; for (int i = 0; i < w * h; i++) { int m = 0; for (int k = 0; k < 3; k++) { int q = Math.Abs(im.rgba[i * 4 + k] - b[i * 3 + k]); sum += q; m = Math.Max(m, q); } if (m > 24) far++; worst = Math.Max(worst, m); if (im.rgba[i * 4 + 3] != 255) Fail(name + ": not opaque"); } double mean = sum / (w * h * 3), share = far * 100.0 / (w * h);
            Console.WriteLine($"  {name,-20} {w} x {h}  mean difference {mean:0.00} of 255, pixels off by more than 24: {share:0.00} %, worst {worst}, {ms} ms"); if (mean > 1 || share > 0.15) Fail(name + " looks different"); Save(im.rgba, w, h, 4, Path.Combine(dir, name.Replace('|', '-') + "-cs.png")); Save(b, w, h, 3, Path.Combine(dir, name.Replace('|', '-') + "-js.png"));
        }
        if (string.Join(",", Fabrics.PatternIds) != D.S("patterns")) Fail("PatternIds"); var cl = D.D("colours"); double[] tint = cl.Take(3).ToArray(), two = cl.Skip(3).Take(3).ToArray(), seam = cl.Skip(6).ToArray(); int W = D.I("size")[0], H = D.I("size")[1], n = 0; double wc = 0, wh = 0; string cw = "", hw = "";
        foreach (var s in Json.Read<List<Map<object>>>(D.S("shots")))
        {
            var g = D.F("glsl/" + n); string name = $"{s["fab"]} {s["pat"]} part {s["part"]}{((bool)s["trim"] ? " trim" : "")}{((bool)s["rib"] ? " rib" : "")}"; n++; if (g == null) { Fail(name + ": no image from the browser"); continue; } double N(string k) => (double)s[k]; var m = Fabrics.Parse(Fabrics.FabricMat((string)s["fab"], (string)s["pat"], 3, (bool)s["trim"], (bool)s["rib"], N("cover"))); var o = new float[4]; float px = (float)N("px"); double sc = 0, sh = 0, top = 1e-9; int far = 0;
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
                {
                    double a = ((x + 0.5) / W - 0.5) * Math.PI * 2; var p = new Fabrics.Spot(Math.Sin(a), Math.Cos(a), N("z0") + N("len") * (y + 0.5) / H, N("part")); Fabrics.Colour(m, Fabrics.PatternNo(m.pat), p, px, (float)N("cut"), tint, two, seam, (float)N("ndv"), o); int i = (y * W + x) * 5; double q = 0; for (int k = 0; k < 4; k++) { double e = Math.Abs(o[k] - g[i + k]); q = Math.Max(q, e); sc += e / 4; } if (q > 0.002) far++;
                    float ht = Fabrics.Height(m.fab, p, px, m.rib ? (float)N("edge") : 0); sh += Math.Abs(ht - g[i + 4]); top = Math.Max(top, Math.Abs(g[i + 4]));
                }
            sc /= W * H; sh /= W * H * top; double share = far * 100.0 / (W * H); if (share > wc) { wc = share; cw = name; } if (sh > wh) { wh = sh; hw = name; } if (share > 0.1 || sh > 0.0005) Fail($"{name}: colour off at {share:0.00} % of the pixels (mean {sc:0.0000}), height off by {sh * 100:0.00} % of its range");
        }
        Console.WriteLine($"  fabric shader: {n} images of {W} x {H}; colour off by more than 0.002 at most at {wc:0.00} % of the pixels ({cw}); mean height error at most {wh * 100:0.000} % of the relief ({hw})");
        // baked cloth, to look at
        int e2 = 0; foreach (var (fab, pat) in new[] { ("pamut", "pottyos"), ("gyapju", "skot"), ("pamut", "aprovirag"), ("csavart", "sima"), ("farmer", "sima"), ("csipke", "sima"), ("pamut", "cseresznye"), ("pamut", "viragos") }) { var m = Fabrics.Parse(Fabrics.FabricMat(fab, pat, 3)); Save(Fabrics.Paint(m, 0, "#c9745a", "#f4f0e8", 0.5, 0.5, 512, 256).rgba, 512, 256, 4, Path.Combine(dir, "cloth-" + e2 + ".png")); Save(Fabrics.Relief(m, 0, 0.5, 0.1, 512, 256).rgba, 512, 256, 4, Path.Combine(dir, "relief-" + e2++ + ".png")); }
    }
    static void Save(byte[] b, int w, int h, int s, string file) { using (var bmp = new System.Drawing.Bitmap(w, h, System.Drawing.Imaging.PixelFormat.Format24bppRgb)) { var d = bmp.LockBits(new System.Drawing.Rectangle(0, 0, w, h), System.Drawing.Imaging.ImageLockMode.WriteOnly, bmp.PixelFormat); var row = new byte[d.Stride]; for (int y = 0; y < h; y++) { for (int x = 0; x < w; x++) { int i = (y * w + x) * s; double al = s == 4 && !file.Contains("relief") ? b[i + 3] / 255.0 : 1; for (int k = 0; k < 3; k++) row[x * 3 + 2 - k] = (byte)(b[i + k] * al + 90 * (1 - al)); } System.Runtime.InteropServices.Marshal.Copy(row, 0, d.Scan0 + y * d.Stride, d.Stride); } bmp.UnlockBits(d); bmp.Save(file); } }

    /// <summary>Vertices of a refined mesh in double precision, as the original had them when it cut: the lines have steps, single precision may fall on the other side.</summary>
    static double[] Exact(Data FD, string id)
    {
        var B = PeopleData.I16("base"); var rv = PeopleData.U16("t.rv"); int[] n = FD.I(id + "/n"), pa = FD.I(id + "/pa"), pb = FD.I(id + "/pb"); var o = new double[n[1] * 3]; for (int i = 0; i < n[0] * 3; i++) o[i] = B[rv[i / 3] * 3 + i % 3] / 1000.0; for (int q = 0; q < pa.Length; q++) for (int d = 0; d < 3; d++) o[(n[0] + q) * 3 + d] = (o[pa[q] * 3 + d] + o[pb[q] * 3 + d]) / 2; return o;
    }
    static void Cuts(Data D, Data FD, string[] ids, Dictionary<string, SewnPart> given)
    {
        var p = D.D("points"); var cuts = Json.Read<List<Cut>>(D.S("cuts")); double worst = 0; int sign = 0, n = 0;
        Parallel.For(0, cuts.Count, i => { var f = Sewing.CutFn(cuts[i]); var v = D.D("cut/" + i); double w = 0; int s = 0; for (int k = 0; k < v.Length; k++) { double q = f(p[k * 3], p[k * 3 + 1], p[k * 3 + 2]); w = Math.Max(w, Math.Abs(q - v[k])); if (q > 0 != v[k] > 0) s++; } lock (D) { worst = Math.Max(worst, w); sign += s; n += v.Length; } if (w > 1e-9) Fail($"cut {i} {Json.Write(cuts[i])}: {w:g3}"); });
        var arm = D.D("arm"); for (int k = 0; k < arm.Length / 2; k++) { var (t, d) = Sewing.ArmAt(p[k * 3], p[k * 3 + 1], p[k * 3 + 2]); double q = Math.Max(Math.Abs(t - arm[k * 2]), Math.Abs(d - arm[k * 2 + 1])); if (q > 1e-9) Fail("arm " + k + ": " + q); }
        Console.WriteLine($"  CutFn: {cuts.Count} cuts, {n} points, worst {worst:g3}, sign differs {sign}"); long m = 0;
        foreach (string id in ids) { var f = Sewing.CutFn(Part(id, given).cut); var pos = Exact(FD, id); var cut = FD.F(id + "/cut"); var o = new float[cut.Length]; for (int i = 0; i < o.Length; i++) o[i] = (float)f(pos[i * 3], pos[i * 3 + 1], pos[i * 3 + 2]); m += o.Length; Cmp("cut", "value", id, o, cut, 1e-5); } Console.WriteLine($"  on the refined meshes: {ids.Length} pieces, {m} vertices");
        // the tables read from everlife-data.json must be the original's
        for (int i = 0; i < ids.Length; i++) if (Json.Write(Part(ids[i], given)) != Json.Write(given[ids[i]])) Fail("table differs: " + ids[i]);
    }

    static string Person(Data D, Dictionary<string, Fine> fines, string[] all, Dictionary<string, SewnPart> given)
    {
        var J = D.D("J"); var Jn = D.S("Jn").Split(','); var z = D.D("size"); var S = new BodyShape { P = D.F("P"), J = new Dictionary<string, double[]>(), height = z[0], ground = z[1], head = z[2], unit = z[3] }; for (int i = 0; i < Jn.Length; i++) S.J[Jn[i]] = new[] { J[i * 3], J[i * 3 + 1], J[i * 3 + 2] };
        var si = PeopleData.U8("si"); var B = Sewing.Sections(S, si); Cmp("sections", "cz", "sections", B.cz, D.F("B/cz")); Cmp("sections", "R", "sections", B.R, D.F("B/R")); Cmp("sections", "L", "sections", B.L, D.F("B/L")); var bs = D.D("B/s"); if (Math.Abs(B.y0 - bs[0]) + Math.Abs(B.dy - bs[1]) > 1e-12) Fail("sections y0, dy");
        double[] c0 = Sewing.Linear("#c9745a"), c1 = Sewing.Linear("#2f6f7e"), c2 = Sewing.Linear("#e6c34a"); var body = Load(D, "body"); var own = new Dictionary<string, List<MeshData>>(); void Own(string id, MeshData g) { if (!own.TryGetValue(id, out var l)) own[id] = l = new List<MeshData>(); l.Add(g); }

        // sewn pieces
        var tr = PeopleData.U16("t.rv"); var P0 = Shaping.Expand(S.P, tr); var N0 = Shaping.Expand(Shaping.Normals(S.P, PeopleData.U16("t.idx"), tr), tr); var ids = D.S("sew").Split(','); if (string.Join(",", all) != string.Join(",", ids)) Fail("list of pieces");
        Parallel.ForEach(ids, id =>
        {
            var F = fines[id]; float[] p = new float[F.n * 3], n = new float[F.n * 3]; P0.CopyTo(p, 0); N0.CopyTo(n, 0); for (int q = 0; q < F.pa.Length; q++) for (int d = 0; d < 3; d++) { int o = (F.n0 + q) * 3 + d, u = F.pa[q] * 3 + d, v = F.pb[q] * 3 + d; p[o] = (float)(((double)p[u] + p[v]) / 2); n[o] = (float)(((double)n[u] + n[v]) / 2); }
            var part = Part(id, given); var r = Sewing.Sew(part, F, p, n, S, B); string k = "sew/" + id; Cmp("sew", "position", k, r.p, D.F(k + "/P")); Cmp("sew", "aF", k, r.aF, D.F(k + "/aF")); Cmp("sew", "aRib", k, r.rib, D.F(k + "/aRib")); Cmp("sew", "alt", k, r.alt, D.F(k + "/alt")); var N = Sewing.SmoothNormals(F, p, F.idx); Cmp("sew", "normal", k, N, D.F(k + "/N"), 1e-3); System.Threading.Interlocked.Increment(ref meshes);
            float[] S4(byte[] x, float q) => x.Select(y => y / q).ToArray(); if (r.alt != null) { var g = new MeshData { P = p, N = N, UV = F.uv, I = F.idx }; g.Set("aF", r.aF, 4); g.Set("si", S4(F.si, 1), 4); g.Set("sw", S4(F.sw, 255), 4); Sewing.Unseam(g, r.alt); Mesh("unseam", "unseam/" + id, g, D); }
        });
        foreach (string id in ids) { var g = new MeshData { P = D.F("sew/" + id + "/P"), I = fines[id].idx }; g.Set("si", fines[id].si.Select(x => (float)x).ToArray(), 4); string o = id.Substring(0, id.IndexOf('#')); Own(o, g); }

        // skirts, belts, soles
        foreach (List<object> s in Json.Read<List<object>>(D.S("skirts"))) { string id = (string)s[0]; var part = id[0] == 'x' ? Json.To<SkirtPart>(s[1]) : (SkirtPart)Wardrobe.Sewing[id.Substring(0, id.IndexOf('#'))].Parts[int.Parse(id.Substring(id.IndexOf('#') + 1))]; Mesh("skirt", "skirt/" + id, Sewing.Skirt(part, S, B, c0, c1, c2), D); if (id[0] != 'x') Own(id.Substring(0, id.IndexOf('#')), Load(D, "skirt/" + id)); }
        var bl = D.D("belts"); for (int i = 0; i < bl.Length / 5; i++) { var l = Sewing.Belt(S, B, bl[i * 5], bl[i * 5 + 1], bl[i * 5 + 2], c0, bl[i * 5 + 3] != 0 ? c2 : null, bl[i * 5 + 4] != 0 ? t => 0.16 + 0.02 * Math.Sin(t * 3) : (Func<double, double>)null); for (int j = 0; j < 2; j++) if (j < l.Count || D.Has($"belt/{i}/{j}/P")) Mesh("belt", $"belt/{i}/{j}", j < l.Count ? l[j] : null, D); }
        var so = D.D("soles"); for (int i = 0; i < so.Length / 2; i++) Mesh("sole", "sole/" + i, Sewing.Sole(S, si, so[i * 2], so[i * 2 + 1] != 0, c0), D);

        // small parts
        var ex = Json.Read<List<Map<object>>>(D.S("extras")); Parallel.For(0, ex.Count, i =>
        {
            var e = ex[i]; var geos = new List<MeshData> { body }; geos.AddRange(own[(string)e["own"]]); var l = Trims.Extras(Strs(e["kinds"]), Strs(e["colors"]), (string)e["id"], geos, S, B, (string)e["slot"], (double)e["open"], (double)e["hem"]); string k = $"extra/{i}"; var want = Json.Read<List<List<string>>>(D.S(k + "/list")); if (want.Count != l.Count) { Fail($"{k}: {l.Count} pieces, original {want.Count}"); return; }
            for (int j = 0; j < l.Count; j++) { if (string.Join("|", want[j]) != l[j].c + "|" + l[j].kind + "|" + l[j].cloth) Fail($"{k}/{j}: {l[j].c}|{l[j].kind}|{l[j].cloth}, original {string.Join("|", want[j])}"); Mesh("extra", $"{k}/{j}", l[j].g, D); }
        });
        var bw = D.D("bows"); for (int i = 0; i < bw.Length / 6; i++) Mesh("bow", "bow/" + i, Trims.Torso(Trims.Bow(bw[i * 6], bw[i * 6 + 1], bw[i * 6 + 2], bw[i * 6 + 3], bw[i * 6 + 4], bw[i * 6 + 5] != 0 ? (x, y) => 0.11 + x * 0.3 - y * 0.02 : (Surf)null), S), D);

        if (D.Has("hats"))
        {
            var H = new HeadMap(S); var hd = D.D("head"); var pr = D.D("probe"); double w = Math.Max(Math.Max(Math.Abs(H.C.x - hd[0]), Math.Abs(H.C.y - hd[1])), Math.Max(Math.Abs(H.C.z - hd[2]), Math.Abs(H.Top - hd[4]))); int q = 0; var nk = S.J["neck"]; for (int i = 0; i < 40; i++) for (int j = 0; j < 40; j++) { var v = H.At(i * 0.07, j * 0.17, 0.01); for (int d = 0; d < 3; d++) w = Math.Max(w, Math.Abs(v[d] - pr[q++])); } for (int j = 0; j < 60; j++) { w = Math.Max(w, Math.Abs(H.Hairline(j * 0.11) - pr[q++])); w = Math.Max(w, Math.Abs(H.Dist(new V3(nk[0] + Math.Sin(j) * 0.2, nk[1] + (j - 30) * 0.008, nk[2] + Math.Cos(j) * 0.2)).d - pr[q++])); } if (w > 1e-5) Fail("HeadMap (not mine) differs by " + w);
            if (!Trims.HeadwearIds.SetEquals(D.S("hats").Split(','))) Fail("HeadwearIds"); if (!Trims.FlatHair.SetEquals(D.S("flathair").Split(','))) Fail("FlatHair");
            string[] kinds = D.S("wornOf").Split(','); Parallel.ForEach(D.S("hats").Split(','), id => { foreach (string k in kinds) { var geos = new List<MeshData> { body }; if (own.TryGetValue(k, out var g)) geos.AddRange(g); var l = Trims.Headwear(id, S, H, geos, c0, c1); var want = Json.Read<List<List<object>>>(D.S($"hat/{id}/{k}/list")); if (want.Count != l.Count) { Fail($"hat {id} {k}: {l.Count} pieces"); continue; } for (int j = 0; j < l.Count; j++) { if ((string)want[j][0] != l[j].fab || (double)want[j][1] != (l[j].rib ? 1 : 0)) Fail($"hat {id}: fabric"); Mesh("headwear", $"hat/{id}/{k}/{j}", l[j].g, D); } } });
            Mesh("hairbow", "hairbow", Trims.HairBow(S, H), D); foreach (string id in D.S("hats").Split(',').Append("fejkendo,kotott_sapka")) { var g = new MeshData { P = (float[])D.F("hair").Clone() }; Trims.Flatten(g, H, S, id.Split(',')); Cmp("flatten", "position", "flat/" + id, g.P, D.F("flat/" + id)); }
            var defs = Json.Read<Map<Vestments.Def>>(D.S("vestDef")); if (string.Join(",", Vestments.Ids) != D.S("vests")) Fail("Vestments.Ids"); foreach (var d in defs) if (Json.Write(d.Value) != Json.Write(Vestments.Of(d.Key))) Fail("vestment table " + d.Key);
            Parallel.ForEach(Vestments.Ids, id => { foreach (string k in new[] { "alba", "sticharion", "reverenda", "semmi" }) { var geos = new List<MeshData> { body }; if (own.TryGetValue(k, out var g)) geos.AddRange(g); var l = Vestments.Make(id, geos, S, H); int n = D.I($"vest/{id}/{k}/n")[0]; if (l.Count != n) Fail($"vestment {id} {k}: {l.Count} meshes, original {n}"); for (int j = 0; j < Math.Min(n, l.Count); j++) Mesh("vestment", $"vest/{id}/{k}/{j}", l[j].mesh, D); } });
        }
        return D.S("info");
    }
}
