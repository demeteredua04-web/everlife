// Compares the C# movements with the recordings of the original (poses.mjs, view.mjs).
//   x.exe poses|runs|blanket|view|perf|crowdperf|total <data folder> <everlife-data.json> <people.bin> [folder for the sums]
using System; using System.Collections.Generic; using System.Diagnostics; using System.IO; using System.Linq; using Everlife.Core; using Everlife.Geometry; using Everlife.People;

sealed class BodyRec
{
    public string stage, sex; public Map<double[]> J; public double height, head, ab, legY; public Girth girth; public bool skirt, preg; public RigBody rig; public double[] grips; Dictionary<string, double[]> d;
    public Dictionary<string, double[]> Joints { get { if (d == null) { d = new Dictionary<string, double[]>(); foreach (var p in J) d[p.Key] = p.Value; } return d; } }
    public void Fit(Rig r) => r.Fit(Joints, height, head, ab, stage == "ujszulott");
}
sealed class CaseRec { public int body, n; public AnimState state; }
sealed class StepRec { public int body, n; public AnimState state; public double speed; }
sealed class RunRec { public double rng; public bool baby; public List<StepRec> steps; }
sealed class MeshRec { public int n, i; }
sealed class SleepRec { public int body, verts, tris; public double rng; public List<MeshRec> meshes; }
sealed class Recs { public List<BodyRec> bodies; public List<CaseRec> cases; public List<RunRec> runs; public List<SleepRec> sleep; public List<string> props; }

/// <summary>Biggest difference per kind of value, and where it was.</summary>
sealed class Worst
{
    readonly SortedDictionary<string, double> max = new SortedDictionary<string, double>(); readonly Dictionary<string, string> at = new Dictionary<string, string>(), begin = new Dictionary<string, string>(); readonly Dictionary<string, long> bad = new Dictionary<string, long>(), count = new Dictionary<string, long>();
    public double Limit = 1e-6;
    public void Add(string k, double d, Func<string> where) { if (double.IsNaN(d)) d = 1e9; count.TryGetValue(k, out long c); count[k] = c + 1; if (d > Limit) { bad.TryGetValue(k, out long b); if (b == 0) begin[k] = where(); bad[k] = b + 1; } if (!max.TryGetValue(k, out double m) || d > m) { max[k] = d; at[k] = where(); } }
    public bool Fine => bad.Count == 0;
    public void Save(string file) => File.WriteAllLines(file, max.Select(p => { bad.TryGetValue(p.Key, out long b); return p.Key + "\t" + count[p.Key] + "\t" + b + "\t" + p.Value.ToString("R") + "\t" + at[p.Key].Replace("\n", " ").Replace("\t", " "); }));
    public void Load(string file) { foreach (var l in File.ReadAllLines(file)) { var c = l.Split('\t'); count.TryGetValue(c[0], out long n); count[c[0]] = n + long.Parse(c[1]); if (c[2] != "0") { bad.TryGetValue(c[0], out long b); bad[c[0]] = b + long.Parse(c[2]); } double d = double.Parse(c[3]); if (!max.TryGetValue(c[0], out double m) || d > m) { max[c[0]] = d; at[c[0]] = c[4]; } } }
    public bool Print() { foreach (var p in max) { bad.TryGetValue(p.Key, out long b); Console.WriteLine($"  {p.Key,-16} {count[p.Key],10} values, biggest difference {p.Value:0.0e+0}{(p.Value > Limit ? $"   OVER THE LIMIT {b}x, worst: {at[p.Key]}{(begin.TryGetValue(p.Key, out var f) ? "; first: " + f : "")}" : "")}"); } return bad.Count == 0; }
}

static partial class Program
{
    static Recs recs; static string dir, sums;
    static int Main(string[] a)
    {
        System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture; dir = a[1]; sums = a.Length > 4 ? a[4] : null; Db.Load(File.ReadAllText(a[2])); PeopleData.Load(File.ReadAllBytes(a[3])); bool ok;
        switch (a[0]) { case "poses": Load(); ok = Bodies() & Poses(); break; case "runs": Load(); ok = Runs(); break; case "blanket": Load(); ok = Blankets(); break; case "view": ok = View(); break; case "perf": Load(); ok = Perf(); break; case "crowdperf": ok = CrowdPerf(); break; case "total": ok = Total(dir); break; default: return 2; }
        Console.WriteLine(ok ? "OK" : "DIFFERENT"); return ok ? 0 : 1;
    }
    static void Load() => recs = Json.Read<Recs>(File.ReadAllText(Path.Combine(dir, "cases.json")));
    static BinaryReader Open(string n) => new BinaryReader(new BufferedStream(File.OpenRead(Path.Combine(dir, n)), 1 << 20));
    static double Diff(V3 a, V3 b) => Math.Max(Math.Abs(a.x - b.x), Math.Max(Math.Abs(a.y - b.y), Math.Abs(a.z - b.z)));
    static double Diff(Quat a, Quat b) { double s = a.Dot(b) < 0 ? -1 : 1; return Math.Max(Math.Max(Math.Abs(a.x - s * b.x), Math.Abs(a.y - s * b.y)), Math.Max(Math.Abs(a.z - s * b.z), Math.Abs(a.w - s * b.w))); }
    static V3 RV(BinaryReader r) { double x = r.ReadDouble(), y = r.ReadDouble(), z = r.ReadDouble(); return new V3(x, y, z); }
    static Quat RQ(BinaryReader r) { double x = r.ReadDouble(), y = r.ReadDouble(), z = r.ReadDouble(), w = r.ReadDouble(); return new Quat(x, y, z, w); }
    static readonly int[] Ends = { Bn.HandL, Bn.HandR, Bn.FootL, Bn.FootR, Bn.Head }; static readonly string[] EndNames = { "hands", "hands", "feet", "feet", "head" };

    static void Frame(BinaryReader f, Rig r, Worst w, Func<string> at)
    {
        for (int b = 0; b < Bn.Count; b++) w.Add("bone rotations", Diff(r.Rot[b], RQ(f)), () => Skeleton.Bones[b] + " " + at()); w.Add("hip", Diff(r.Hip, RV(f)), at); w.Add("tilt", Diff(r.Tilt, RQ(f)), at); w.Add("shift", Diff(r.Shift, RV(f)), at); w.Add("eyes", Diff(r.Eye, RQ(f)), at);
        for (int i = 0; i < 6; i++) w.Add(i < 4 ? "expression" : "grip", Math.Abs(r.Face[i] - f.ReadDouble()), () => i + " " + at()); for (int i = 0; i < 5; i++) { r.Bone(Ends[i], out var p, out _); w.Add(EndNames[i], Diff(p, RV(f)), at); }
        w.Add("top of head", Diff(r.HeadTop(V3.Zero, 0), RV(f)), at); w.Add("work place", Diff(r.Work, RV(f)), at); string held = recs.props[(int)f.ReadDouble()]; w.Add("held thing", held == r.Prop + (r.PropTable ? "+" : "") + (r.PropPot ? "#" : "") + r.PropFood ? 0 : 1, () => at() + ": original " + held + ", C# " + r.Prop + " " + r.PropTable + " " + r.PropPot + " " + r.PropFood);
    }
    static BodyShape ShapeOf(int i) { var b = recs.bodies[i]; var p = new float[13380 * 3]; using (var f = Open("points.bin")) { f.BaseStream.Seek((long)i * p.Length * 4, SeekOrigin.Begin); for (int k = 0; k < p.Length; k++) p[k] = f.ReadSingle(); } return new BodyShape { P = p, J = b.Joints, height = b.height, head = b.head }; }

    static bool Bodies()
    {
        var w = new Worst(); for (int i = 0; i < recs.bodies.Count; i++)
        {
            var b = recs.bodies[i]; var S = ShapeOf(i); var r = new Rig(); b.Fit(r); string at() => "body " + i; w.Add("leg height", Math.Abs(r.LegY - b.legY), at); w.Add("arm gap", Math.Abs(Rig.ArmGap(S, b.skirt) - b.ab), at); var g = r.Measure(S);
            foreach (double d in new[] { g.front - b.girth.front, g.back - b.girth.back, g.sh - b.girth.sh, g.my - b.girth.my, g.mz - b.girth.mz }) w.Add("girth", Math.Abs(d), at);
            foreach (double d in new[] { r.Body.ab - b.rig.ab, r.Body.ank - b.rig.ank, r.Body.legL - b.rig.legL, r.Body.thigh - b.rig.thigh, r.Body.U - b.rig.U, r.Body.hipX - b.rig.hipX }) w.Add("rig body", Math.Abs(d), at);
            for (int k = 0; k < 2; k++) { r.Hang(k == 0 ? Holder.HandL : Holder.HandR, out _, out var p, out var q, out _); var o = b.grips; int j = k * 7; w.Add("grips", Math.Max(Diff(p, new V3(o[j], o[j + 1], o[j + 2])), Diff(q, new Quat(o[j + 3], o[j + 4], o[j + 5], o[j + 6]))), at); }
        }
        Console.WriteLine(recs.bodies.Count + " bodies"); return w.Print();
    }
    static bool Poses()
    {
        var w = new Worst(); long n = 0; var seen = new HashSet<string>(); var rigs = new Dictionary<int, Rig>();
        using (var f = Open("poses.bin")) for (int c = 0; c < recs.cases.Count; c++)
            {
                var k = recs.cases[c]; if (!rigs.TryGetValue(k.body, out var r)) recs.bodies[k.body].Fit(rigs[k.body] = r = new Rig()); recs.bodies[k.body].Fit(r); r.lookX = r.lookY = 0; Js.Random = Js.Rng((uint)c + 1000); var s = k.state; seen.Add(s.pose + "/" + s.stance + (s.touch.HasValue ? "+touch" : "") + (s.mate != null ? "+mate" : ""));
                for (int i = 0; i < k.n; i++, n++) { r.t = f.ReadDouble(); r.seed = f.ReadDouble(); r.phase = f.ReadDouble(); r.blink = f.ReadDouble(); r.first = true; Array.Clear(r.Face, 0, 6); r.Update(1, s); Frame(f, r, w, () => $"case {c}, moment {i}: {s.pose} {s.stance} {recs.bodies[k.body].stage} {recs.bodies[k.body].sex}{(s.touch.HasValue ? " touch" : "")}{(s.mate != null ? " mate" : "")}"); }
                if (c == recs.cases.Count - 1 && f.BaseStream.Position != f.BaseStream.Length) throw new Exception("poses.bin: length");
            }
        Console.WriteLine($"{n} moments, {recs.cases.Count} cases, {seen.Count} different situations"); return w.Print();
    }
    static bool Runs()
    {
        var w = new Worst(); long n = 0; using (var f = Open("runs.bin")) for (int k = 0; k < recs.runs.Count; k++)
            {
                var q = recs.runs[k]; Js.Random = Js.Rng((uint)q.rng); var r = new Rig(); int body = -1, j = 0; foreach (var s in q.steps)
                {
                    if (s.body != body) recs.bodies[body = s.body].Fit(r); for (int i = 0; i < s.n; i++, n++)
                    {
                        double dt = f.ReadDouble(); s.state.walked = f.ReadDouble(); double t = f.ReadDouble(), ph = f.ReadDouble(), cover = f.ReadDouble(), cy = f.ReadDouble(); r.Update(dt, s.state); string at() => $"sequence {k}, step {j}, frame {i}: {s.state.pose} {s.state.stance}";
                        w.Add("clock, steps", Math.Max(Math.Abs(r.t - t), Math.Abs(r.phase - ph)), at); w.Add("blanket", (r.Cover != null ? 1 : 0) != cover ? 1 : r.Cover != null ? Math.Abs(r.CoverY - cy) : 0, at); Frame(f, r, w, at);
                    }
                    j++;
                }
            }
        Console.WriteLine($"{n} frames in {recs.runs.Count} sequences"); return w.Print();
    }
    static bool Blankets()
    {
        var w = new Worst { Limit = 1e-4 }; using (var f = Open("blanket.bin")) foreach (var s in recs.sleep)
            {
                Js.Random = Js.Rng((uint)s.rng); var r = new Rig(); recs.bodies[s.body].Fit(r); r.Update(0.016, new AnimState { stance = "lie", surface = 0.5, asleep = true, mood = 60 }); var parts = new List<Part>();
                foreach (var m in s.meshes) { var g = new MeshData { P = new float[m.n * 3], I = new int[m.i] }; float[] si = new float[m.n * 4], sw = new float[m.n * 4]; for (int i = 0; i < g.P.Length; i++) g.P[i] = (float)f.ReadDouble(); for (int i = 0; i < m.n; i++) { for (int k = 0; k < 4; k++) si[i * 4 + k] = (float)f.ReadDouble(); for (int k = 0; k < 4; k++) sw[i * 4 + k] = (float)f.ReadDouble(); } for (int i = 0; i < m.i; i++) g.I[i] = (int)f.ReadDouble(); g.Set("si", si, 4); g.Set("sw", sw, 4); parts.Add(new Part { mesh = g }); }
                var watch = Stopwatch.StartNew(); var b = Blanket.Drape(r, ShapeOf(s.body), parts, 0.485, "#88aacc"); Console.WriteLine($"blanket on {recs.bodies[s.body].stage}: {parts.Count} meshes, {b.VertexCount} points, {b.TriangleCount} triangles, {watch.Elapsed.TotalMilliseconds:0.0} ms"); string at() => "body " + s.body; if (b.VertexCount != s.verts || b.TriangleCount != s.tris) w.Add("counts", 1, at);
                for (int i = 0; i < s.verts * 3; i++) w.Add("points", Math.Abs(b.P[i] - f.ReadDouble()), at); for (int i = 0; i < s.verts * 3; i++) w.Add("normals", Math.Abs(b.N[i] - f.ReadDouble()), at); for (int i = 0; i < s.verts * 2; i++) w.Add("uv", Math.Abs(b.UV[i] - f.ReadDouble()), at); for (int i = 0; i < s.tris * 3; i++) w.Add("triangles", Math.Abs(b.I[i] - f.ReadDouble()), at);
            }
        return w.Print();
    }
}
