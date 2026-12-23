using System; using System.Collections.Generic; using System.Diagnostics; using System.Globalization; using System.IO; using System.Linq; using System.Threading; using Everlife.Core; using Everlife.Geometry; using Everlife.People;
// Compares whole people and held things with person.mjs, then checks clothing, reuse and building on several threads. Arguments: everlife-data.json people.bin person.bin
public sealed class One { public string name, stage, outfit; public Appearance a; public bool preg; public double tex; } public sealed class PropCase { public string pose, food; public bool table, pot; public int n; }
static class Program
{
    static Diff D; static string data; static int bad; static void Must(bool ok, string s) { if (ok) return; if (bad++ < 30) Console.WriteLine("WRONG " + s); }
    static readonly Dictionary<string, double> Tol = new Dictionary<string, double> { ["P"] = 1e-4, ["N"] = 2e-3, ["UV"] = 1e-5, ["I"] = 0, ["si"] = 0, ["sw"] = 1e-6 };
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<object, string> done = new System.Runtime.CompilerServices.ConditionalWeakTable<object, string>(); // shared arrays are compared once
    static void Arr(string part, string key, string attr, object v)
    {
        string id = D.Text(key); if (done.TryGetValue(v, out var o) && o == id) return; done.Remove(v); done.Add(v, id); string kind = attr[0] == 'm' && attr.Length == 2 ? "movement" : attr; double tol = Tol.TryGetValue(kind, out var t) ? t : 1e-4;
        var q = v is float[] f ? Array.ConvertAll(f, x => (double)x) : Array.ConvertAll((int[])v, x => (double)x); int before = D.Bad; D.Num(kind, id, q, tol); if (D.Bad > before) Console.WriteLine("   ^ " + key);
    }
    static void Mesh(string part, string k, MeshData g, float[][] morphs)
    {
        var l = new List<string> { "P" }; Arr(part, k + "P", "P", g.P); if (g.N != null) { l.Add("N"); Arr(part, k + "N", "N", g.N); } if (g.UV != null) { l.Add("UV"); if (D.Has(k + "UV")) Arr(part, k + "UV", "UV", g.UV); } if (g.I != null) { l.Add("I"); if (D.Has(k + "I")) Arr(part, k + "I", "I", g.I); }
        if (g.Extra != null) foreach (var e in g.Extra) { l.Add(e.Key); if (D.Has(k + e.Key)) Arr(part, k + e.Key, e.Key, e.Value.data); }
        for (int i = 0; morphs != null && i < morphs.Length; i++) { l.Add("m" + i); if (D.Has(k + "m" + i)) Arr(part, k + "m" + i, "m" + i, morphs[i]); } l.Sort(string.CompareOrdinal); D.Str("which arrays", k + "has", string.Join(",", l));
    }
    static readonly HashSet<string> Own = new HashSet<string> { "test", "szem", "fog", "pilla", "szemoldok", "haj", "szakall", "bajusz", "szemuveg", "papi", "ekszer", "gyuru" };
    static string Part(string n) => n.IndexOf('/') > 0 ? "buttons, soles, belts" : Own.Contains(n) ? n : Trims.HeadwearIds.Contains(n) ? "headwear" : n.IndexOf('#') > 0 ? "sewn clothes" : "ready-made and tight clothes";
    static uint Hash(Person p) { uint h = 2166136261; void F(float[] v) { if (v == null) return; var b = new byte[v.Length * 4]; Buffer.BlockCopy(v, 0, b, 0, b.Length); foreach (byte x in b) h = unchecked((h ^ x) * 16777619); } foreach (var q in p.parts) { foreach (char c in q.name + q.material) h = unchecked((h ^ c) * 16777619); F(q.mesh.P); F(q.mesh.N); F(q.mesh.UV); if (q.mesh.I != null) foreach (int x in q.mesh.I) h = unchecked((h ^ (uint)x) * 16777619); if (q.mesh.Extra != null) foreach (var e in q.mesh.Extra) F(e.Value.data); if (q.morphs != null) foreach (var m in q.morphs) F(m); } return h; }
    static Person Make(One c, Person before = null) => Person.Build(c.a, c.stage, c.outfit, c.preg, 1, c.tex >= 2048 ? 1 : 0.68, before);

    static int Main(string[] args)
    {
        CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture; Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture;
        Db.Load(File.ReadAllText(args[0])); PeopleData.Load(File.ReadAllBytes(args[1])); data = args[1]; D = new Diff(args[2]); var cases = Json.Read<List<One>>(D.Text("cases"));
        if (args.Length > 3 && args[3] == "cold") { Cold(cases); return bad == 0 ? 0 : 1; }
        if (args.Length > 3 && args[3] == "clothes")
        {
            foreach (double d in new[] { 1, 0.7, 0.4 }) { rays = skinDrawn = gaps = peopleSeen = 0; gapPeople.Clear(); int b0 = bad; foreach (var c in cases) Dressed(c, Person.Build(c.a, c.stage, c.outfit, c.preg, d)); Console.WriteLine($"clothing at detail {d}: {peopleSeen} people, {bad - b0} with bare skin; {rays} rays, skin drawn (under cloth) at {skinDrawn}; no skin and no cloth within 2.5 cm at {gaps} points of {gapPeople.Count} people"); }
            return bad == 0 ? 0 : 1;
        }
        var hashes = new uint[cases.Count]; var total = Stopwatch.StartNew(); double tb = 0, tc = 0, td = 0; long tris = 0; int most = 0; string mostName = ""; var times = new List<double>(); var clock = new Stopwatch();
        for (int i = 0; i < cases.Count; i++)
        {
            var c = cases[i]; string k = c.name + "/"; clock.Restart(); var p = Make(c); times.Add(clock.Elapsed.TotalMilliseconds); tb += clock.Elapsed.TotalSeconds; hashes[i] = Hash(p); tris += p.Triangles; if (p.Triangles > most) { most = p.Triangles; mostName = c.name; }
            var rig = new Rig(); var g = p.Fit(rig); D.Num("measures (m)", k + "size", new[] { p.height, p.scale, p.ab, g.front, g.back, g.sh, g.my, g.mz, rig.LegY }, 1e-6); var names = D.Text(k + "parts").Split('\n'); Must(names.Length == p.parts.Count, c.name + ": " + p.parts.Count + " parts instead of " + names.Length + ": " + string.Join(" ", p.parts.Select(x => x.name)) + "  |  " + string.Join("  ", names));
            if (names.Length != p.parts.Count) continue; for (int j = 0; j < names.Length; j++) { var q = p.parts[j]; string want = names[j], got = q.material + (q.shadow ? "+" : "-") + (q.fine ? "f" : ""); if (want[0] == '?' || want[0] == '=') { want = want.Substring(want.Length - (q.fine ? 2 : 1)); got = got.Substring(got.Length - want.Length); } Must(want == got, k + j + " " + q.name + ": material " + got + " instead of " + want); Must(q.mesh.Material == q.material, k + j + " mesh material name"); Mesh(Part(q.name), k + j + "/", q.mesh, q.morphs); }
            tc = total.Elapsed.TotalSeconds - tb - td; var t0 = total.Elapsed.TotalSeconds; Dressed(c, p); td += total.Elapsed.TotalSeconds - t0;
        }
        var props = Json.Read<List<PropCase>>(D.Text("props")); for (int i = 0; i < props.Count; i++)
        {
            var c = props[i]; string k = "prop" + i + "/"; var l = Props.Of(c.pose, c.table, c.pot, c.food); Must(l.Count == c.n, k + c.pose + ": " + l.Count + " things instead of " + c.n); if (l.Count != c.n) continue;
            for (int j = 0; j < l.Count; j++) { string h = l[j].holder == Holder.HandL ? "handL" : l[j].holder == Holder.HandR ? "handR" : l[j].holder == Holder.Chest ? "chest" : "munka"; D.Str("held things: place, material", k + j, h + "\n" + string.Join("\n", l[j].meshes.Select(m => m.Material))); for (int q = 0; q < l[j].meshes.Count; q++) if (D.Has(k + j + "/" + q + "/has")) Mesh("held thing", k + j + "/" + q + "/", l[j].meshes[q], null); }
        }
        D.Report(); times.Sort(); Console.WriteLine($"{cases.Count} people, {props.Count} held things. Triangles: mean {tris / cases.Count}, most {most} ({mostName}). Building one: median {times[times.Count / 2]:0} ms, slowest {times.Last():0} ms");
        Console.WriteLine("most triangles, " + mostName + ": " + string.Join(", ", Make(cases.First(c => c.name == mostName)).parts.GroupBy(x => Part(x.name)).Select(x => (x.Key, x.Sum(y => y.mesh.TriangleCount))).OrderByDescending(x => x.Item2).Select(x => x.Key + " " + x.Item2)));
        Console.WriteLine($"clothing: {rays} rays from {peopleSeen} people, skin drawn (under cloth) at {skinDrawn} of the points; no skin and no cloth within 2.5 cm at {gaps} points of {gapPeople.Count} people"); Threads(cases, hashes); Reuse(cases, hashes); Detail(cases); Console.WriteLine(bad == 0 ? "OTHER CHECKS FINE" : bad + " OTHER CHECKS WRONG"); return D.Bad + bad == 0 ? 0 : 1;
    }

    // ---- nobody without clothes, measured on the finished meshes ----
    static readonly Dictionary<string, int[]> places = new Dictionary<string, int[]>(); static long rays, skinDrawn, gaps; static readonly HashSet<string> gapPeople = new HashSet<string>(); static int peopleSeen;
    /// <summary>Points of the body that must always be covered (found on the adult default body; the numbering is the same for everyone): around the crotch, the buttocks, the front of the breasts.</summary>
    static int[] Places(string body, string what)
    {
        if (places.TryGetValue(body + what, out var r)) return r; var a = Json.Read<Map<Appearance>>(D.Text("base"))[body]; var S = Shaping.Shape(a, "felnott"); var P = S.P; var si = PeopleData.U8("si"); var c = new List<double[]>(); double[] At(int i) => new[] { (double)P[i * 3], P[i * 3 + 1], P[i * 3 + 2] }; double H = S.height, cz = S.J["hips"][2]; bool Trunk(int i) => si[i * 4] < 5 || si[i * 4] == 13 || si[i * 4] == 16;
        int Best(Func<int, bool> ok, Func<int, double> f) { int b = -1; for (int i = 0; i < Shaping.Body; i++) if (Trunk(i) && ok(i) && (b < 0 || f(i) > f(b))) b = i; return b; }
        if (what == "crotch") c.Add(At(Best(i => Math.Abs(P[i * 3]) < 0.006 && P[i * 3 + 1] > 0.4 * H && P[i * 3 + 1] < 0.6 * H, i => -P[i * 3 + 1])));
        else for (int s = -1; s <= 1; s += 2) { int g = s; c.Add(what == "seat" ? At(Best(i => P[i * 3] * g > 0.02 && P[i * 3 + 1] > 0.45 * H && P[i * 3 + 1] < 0.58 * H, i => -P[i * 3 + 2])) : At(Best(i => P[i * 3] * g > 0.05 && P[i * 3] * g < 0.14 && P[i * 3 + 1] > 0.68 * H && P[i * 3 + 1] < 0.77 * H, i => P[i * 3 + 2]))); }
        const double R = 0.03; var l = new List<int>(); for (int i = 0; i < Shaping.Body; i++) if (Trunk(i)) foreach (var q in c) if (Num0(P, i, q) < R * R) { l.Add(i); break; } return places[body + what] = l.ToArray();
    }
    static double Num0(float[] P, int i, double[] q) { double x = P[i * 3] - q[0], y = P[i * 3 + 1] - q[1], z = P[i * 3 + 2] - q[2]; return x * x + y * y + z * z; }
    /// <summary>Where skin is drawn at such a point, a ray outwards must meet a garment that is neither sheer nor cut away there. Where the skin is left out of the mesh nothing can show; it is only counted how often no cloth is near either (looking up into a skirt or a loose crotch: the original has the same gap).</summary>
    static void Dressed(One c, Person p)
    {
        var worn = Clothes.Dress(c.a, c.a.outfits[c.outfit], c.stage); var ids = new HashSet<string>(worn.wears.Select(w => w.id).Concat(worn.tights.Select(w => w.id)).Concat(worn.skirts.Select(w => w.id))); foreach (string id in ids) Must(p.parts.Any(x => x.name == id) || p.baby, c.name + ": " + id + " is worn but has no mesh"); peopleSeen++;
        var cloth = p.parts.Where(x => ids.Contains(x.name) && !x.material.StartsWith("szovet|harisnya")).Select(x => x.mesh).ToList(); Must(cloth.Count > 0, c.name + ": no clothes"); var S = p.shape; var N = Shaping.Normals(S.P, PeopleData.U16("b.idx"), PeopleData.U16("b.rv")); string b = c.a.baseBody; var rv = PeopleData.U16("b.rv"); var drawn = new HashSet<int>(p.parts[0].mesh.I.Select(i => (int)rv[i])); var items = c.a.outfits[c.outfit].items; bool young = Looks.IsYoung(c.stage) && (items.Count == 0 || items.Any(i => Db.Cloth[i.id].slot == "felso" || Db.Cloth[i.id].slot == "egybe")); // boys: chest only if a top is worn (the editor always adds one)
        foreach (string what in b == "female" || young ? new[] { "crotch", "seat", "chest" } : new[] { "crotch", "seat" })
        {
            var all = Places(b, what); int step = Math.Max(1, all.Length / 24), open = 0, n = 0; for (int k = peopleSeen % step; k < all.Length; k += step) { int i = all[k] * 3; n++; rays++; bool seen = drawn.Contains(all[k]); if (seen) skinDrawn++; double In = seen ? 0.004 : 0.05, ex = N[i], ey = N[i + 1], ez = N[i + 2]; if (!Hit(cloth, S.P[i] - ex * In, S.P[i + 1] - ey * In, S.P[i + 2] - ez * In, ex, ey, ez, 0.35) ) { if (seen) open++; else if (!Near(cloth, S.P, i, 0.025 * S.height / 1.72)) { gaps++; gapPeople.Add(c.name); } } }
            Must(open == 0, c.name + ": " + open + " of " + n + " points show bare skin (" + what + "), wears " + string.Join(" ", ids));
        }
    }
    static bool Near(List<MeshData> l, float[] Q, int i, double r) { foreach (var g in l) { var cut = g.Get("aCut"); foreach (int v in g.I) { double x = g.P[v * 3] - Q[i], y = g.P[v * 3 + 1] - Q[i + 1], z = g.P[v * 3 + 2] - Q[i + 2]; if (x * x + y * y + z * z < r * r && (cut == null || cut[v * 4] >= 0)) return true; } } return false; }
    static bool Hit(List<MeshData> l, double ox, double oy, double oz, double dx, double dy, double dz, double far)
    {
        foreach (var g in l)
        {
            var P = g.P; var I = g.I; var cut = g.Get("aCut"); for (int t = 0; t < I.Length; t += 3)
            {
                int a = I[t] * 3, b = I[t + 1] * 3, c = I[t + 2] * 3; double ax = P[a] - ox, ay = P[a + 1] - oy, az = P[a + 2] - oz; if (ax * ax + ay * ay + az * az > 0.25) continue; double e1x = P[b] - P[a], e1y = P[b + 1] - P[a + 1], e1z = P[b + 2] - P[a + 2], e2x = P[c] - P[a], e2y = P[c + 1] - P[a + 1], e2z = P[c + 2] - P[a + 2];
                double hx = dy * e2z - dz * e2y, hy = dz * e2x - dx * e2z, hz = dx * e2y - dy * e2x, det = e1x * hx + e1y * hy + e1z * hz; if (Math.Abs(det) < 1e-14) continue; double f = 1 / det, u = -f * (ax * hx + ay * hy + az * hz); if (u < -1e-3 || u > 1.001) continue; double qx = -(ay * e1z - az * e1y), qy = -(az * e1x - ax * e1z), qz = -(ax * e1y - ay * e1x), v = f * (dx * qx + dy * qy + dz * qz); if (v < -1e-3 || u + v > 1.002) continue; double s = f * (e2x * qx + e2y * qy + e2z * qz); if (s < 0 || s > far) continue;
                if (cut != null && cut[a / 3 * 4] * (1 - u - v) + cut[b / 3 * 4] * u + cut[c / 3 * 4] * v < 0) continue; return true;
            }
        }
        return false;
    }

    static void Threads(List<One> cases, uint[] want)
    {
        int next = -1, wrong = 0, many = Math.Min(cases.Count, 160); PeopleData.Load(File.ReadAllBytes(data)); var clock = Stopwatch.StartNew(); // loading again empties the tables, so all threads start cold
        var l = Enumerable.Range(0, 8).Select(_ => new Thread(() => { int i; while ((i = Interlocked.Increment(ref next)) < many) { int k = i * 7 % cases.Count; try { if (Hash(Make(cases[k])) != want[k]) Interlocked.Increment(ref wrong); } catch (Exception e) { Interlocked.Increment(ref wrong); Console.WriteLine(e); } } }, 16 << 20)).ToList(); l.ForEach(t => t.Start()); l.ForEach(t => t.Join()); Must(wrong == 0, wrong + " people differ when built on 8 threads"); Console.WriteLine($"8 threads: {many} people in {clock.Elapsed.TotalSeconds:0.0} s, {wrong} different");
    }
    /// <summary>In a fresh process: the very first people are built on 8 threads at once, then again one after the other.</summary>
    static void Cold(List<One> cases)
    {
        const int many = 96; var h = new uint[many]; int next = -1, wrong = 0; var start = new ManualResetEvent(false); var l = Enumerable.Range(0, 8).Select(_ => new Thread(() => { start.WaitOne(); int i; while ((i = Interlocked.Increment(ref next)) < many) try { h[i] = Hash(Make(cases[i % cases.Count])); } catch (Exception e) { Interlocked.Increment(ref wrong); Console.WriteLine(e); } }, 16 << 20)).ToList(); l.ForEach(t => t.Start()); start.Set(); l.ForEach(t => t.Join());
        for (int i = 0; i < many; i++) if (Hash(Make(cases[i % cases.Count])) != h[i]) wrong++; Must(wrong == 0, wrong + " people wrong after a cold start"); Console.WriteLine($"cold start on 8 threads: {many} people, {wrong} wrong");
    }
    /// <summary>Changing clothes on the same person must give the same as building anew, and must not touch the earlier person.</summary>
    static void Reuse(List<One> cases, uint[] want)
    {
        Person before = null; int kept = 0, n = 0; uint h0 = 0; for (int i = 0; i < cases.Count; i += 3) { var p = Make(cases[i], before); Must(Hash(p) == want[i], cases[i].name + ": differs when built from the one before"); if (before != null) { Must(Hash(before) == h0, cases[i].name + ": changed the person before"); if (before.shape == p.shape) kept++; } before = p; h0 = want[i]; n++; Must(ReferenceEquals(Make(cases[i], p), p), "same look, new object"); } Console.WriteLine($"changing clothes: {n} changes, body kept {kept} times");
    }
    static void Detail(List<One> cases) { foreach (double d in new[] { 1, 0.7, 0.4 }) { long t = 0; int n = 0; var by = new SortedDictionary<string, long>(); foreach (var c in cases.Where(c => c.name.StartsWith("alap-") || c.name.StartsWith("v"))) { var p = Person.Build(c.a, c.stage, c.outfit, c.preg, d); t += p.Triangles; n++; foreach (var q in p.parts) { string k = Part(q.name); by[k] = (by.TryGetValue(k, out var o) ? o : 0) + q.mesh.TriangleCount; } } if (n > 0) Console.WriteLine($"detail {d}: {t / n} triangles on average over {n} people: " + string.Join(", ", by.OrderByDescending(x => x.Value).Take(8).Select(x => x.Key + " " + x.Value / n))); } }
}
