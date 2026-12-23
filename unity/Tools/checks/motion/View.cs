// The crowd: replays the stories of view.mjs with the C# engine and compares every person in every frame (view), or measures time and memory (perf).
using System; using System.Collections.Generic; using System.Diagnostics; using System.IO; using System.Linq; using Everlife.Core; using Everlife.Geometry; using Everlife.People;

sealed class LookRec { public int frame; public string sim, stage; public Map<double[]> J; public double height, head, ab; public Girth girth; }
sealed class StoryRec { public string name; public double seed; public int uid0, frames; public string start; public List<object> ops; public List<LookRec> bodies; public List<string> strings, poses; }

/// <summary>One story: the engine, the crowd and the recording.</summary>
sealed class Story
{
    public readonly StoryRec R; public readonly Engine E; public readonly Actors A; public int Frame; readonly BinaryReader f; readonly Func<double> engine, view; public int Calls, Drawn, LookCalls, Missing; int op; readonly Dictionary<string, List<LookRec>> looks = new Dictionary<string, List<LookRec>>(); readonly Dictionary<string, int> used = new Dictionary<string, int>();
    public double Dt, De; public int Speed; public Eyes Cam;
    public Story(string file)
    {
        R = Json.Read<StoryRec>(File.ReadAllText(file)); f = new BinaryReader(new BufferedStream(File.OpenRead(Path.ChangeExtension(file, ".bin")), 1 << 20)); foreach (var b in R.bodies) { if (!looks.TryGetValue(b.sim, out var l)) looks[b.sim] = l = new List<LookRec>(); l.Add(b); }
        Js.ResetUid(); Js.Random = () => 0; Js.NowMs = () => 1750000000000L; for (int i = 0; i < R.uid0; i++) Js.Uid(); var g = Js.Rng((uint)R.seed); engine = () => { Drawn++; return g(); }; var v = Js.Rng((uint)(R.seed * 13 + 1)); view = () => { Calls++; return v(); }; Js.Random = engine; E = new Engine(Json.Read<GameState>(R.start)); E.OnEvent = x => { }; A = new Actors(E) { OnLook = Look };
    }
    void Look(Actor a)
    {
        LookCalls++; used.TryGetValue(a.Id, out int k); if (!looks.TryGetValue(a.Id, out var l)) { Missing++; return; } int n = k; while (n < l.Count && l[n].frame <= Frame) n++; if (n == k && k == 0) { Missing++; return; } used[a.Id] = n; var b = l[Math.Max(0, n - 1)]; var J = new Dictionary<string, double[]>(); foreach (var p in b.J) J[p.Key] = p.Value; a.Rig.Fit(J, b.height, b.head, b.ab, b.stage == "ujszulott"); a.Girth = b.girth;
    }
    /// <summary>Bodies the original rebuilt up to now that the C# side was not told about.</summary>
    public int Late() { int n = 0; foreach (var p in looks) { used.TryGetValue(p.Key, out int k); if (k < p.Value.Count && p.Value[k].frame <= Frame) n++; } return n; }
    public double D() => f.ReadDouble(); public bool B() => f.ReadDouble() != 0; public string S() { int i = (int)f.ReadDouble(); return i < 0 ? null : R.strings[i]; } public V3 V() { double x = D(), y = D(), z = D(); return new V3(x, y, z); } public bool End => f.BaseStream.Position == f.BaseStream.Length; public void Close() => f.Dispose();
    public bool Next()
    {
        if (Frame >= R.frames) return false; for (; op < R.ops.Count; op++) { var o = (List<object>)R.ops[op]; if ((double)o[0] > Frame) break; Act((Map<object>)o[1]); }
        De = D(); Dt = D(); Speed = (int)D(); A.View = (int)D(); A.Outside = B(); A.Selected = S(); Cam.pos = V(); Cam.yaw = D(); Cam.fov = D(); if (De > 0) E.Step(De); Js.Random = view; Calls = 0; A.Update(Dt, Speed, Cam); Js.Random = engine; return true;
    }
    static List<object> L(object o) => (List<object>)o; static string T(object o) => (string)o; static bool Y(object o) => o is bool b ? b : o != null && (double)o != 0;
    void Act(Map<object> o)
    {
        var e = E; var st = e.st; var s = o["s"] != null ? st.sims[T(o["s"])] : null; var l = e.Lot; Mail Letter() => (st.mail ?? new List<Mail>()).Find(m => m.id == T(o["id"]));
        switch (T(o["op"]))
        {
            case "cmd": e.Command(s, T(o["a"]), o["t"] == null ? null : Json.To<QueuedAction>(o["t"])); break; case "cancel": e.Cancel(s, T(o["q"])); break; case "clear": e.ClearQueue(s); break; case "goOut": e.GoOut(T(o["c"]), L(o["ids"]).Select(T).ToList()); break; case "goHome": e.GoHome(); break; case "invite": e.Invite(T(o["id"])); break; case "career": e.SetCareer(s, T(o["c"])); break;
            case "grow": Rules.GrowUp(s); e.Birthday(s); break; case "birth": e.Birth(s); break; case "add": e.AddMember(Json.To<Sim>(o["sim"]), s); break; case "remove": e.RemoveMember(T(o["s"])); break; case "pay": Home.PayBill(e, Letter()); break; case "gift": Home.TakeGift(e, Letter()); break; case "refresh": e.RefreshLot(); break; case "skip": e.skipping = Y(o["v"]); break;
            case "put": { var p = Json.To<PlacedObject>(o["o"]); l.objects[p.id] = p; e.RefreshLot(); break; } case "take": l.objects.Remove(T(o["id"])); e.RefreshLot(); break; case "move": { var p = l.objects[T(o["id"])]; p.x = (double)o["x"]; p.z = (double)o["z"]; p.rot = (int)(double)o["rot"]; e.RefreshLot(); break; }
            case "wall": if (o["w"] == null) l.walls.Remove(T(o["k"])); else l.walls[T(o["k"])] = Json.To<Wall>(o["w"]); e.RefreshLot(); break;
            case "storey": Storey.Add(l, Y(o["empty"])); if (!Y(o["empty"])) { var p = Storey.StairSpot(l, Lots.Levels(l) - 2); if (p != null) { p.id = T(o["id"]); p.defId = "lepcso"; p.colors = Db.Obj["lepcso"].colors.ToList(); p.state = new ObjState(); l.objects[p.id] = p; } } e.RefreshLot(); break;
            case "drop": foreach (var i in Storey.Drop(l)) l.objects.Remove(i); e.RefreshLot(); break;
            case "set": { var path = L(o["path"]).Select(T).ToArray(); object x = st; for (int i = 0; i < path.Length; i++) { bool last = i == path.Length - 1; string k = path[i]; if (x is IMap m) { if (last) { m.SetRaw(k, Json.To(m.ValueType, o["v"])); break; } x = m.Raw().First(p => p.Key == k).Value; continue; } var g = x.GetType().GetField(k) ?? throw new Exception("no field " + k); if (last) { g.SetValue(x, Json.To(g.FieldType, o["v"])); break; } x = g.GetValue(x); } if (path.Contains("appearance")) A.Find(path[1])?.Touch(); break; }
            default: throw new Exception("unknown order " + T(o["op"]));
        }
    }
}

static partial class Program
{
    static string[] Stories() => Directory.GetFiles(dir, "*.json").OrderBy(x => x, StringComparer.Ordinal).ToArray();
    static bool View()
    {
        bool ok = true; var all = new Worst(); long people = 0; foreach (var file in Stories()) { var s = new Story(file); var w = new Worst(); long n = 0; string stop = null; try { stop = Compare(s, w, all, ref n); } catch (Exception x) when (!(x is OutOfMemoryException)) { stop = x.GetType().Name + " " + x.Message + "\n" + string.Join("\n", x.StackTrace.Split('\n').Take(6)); }
            people += n; Console.WriteLine($"{s.R.name}: {s.Frame}/{s.R.frames} frames, {n} people, {s.R.bodies.Count} bodies in the original, {s.LookCalls} asked for here{(s.Missing > 0 ? ", " + s.Missing + " NOT RECORDED" : "")}"); if (stop != null) { ok = false; Console.WriteLine("  STOPPED at frame " + s.Frame + ": " + stop); } if (!w.Fine) { ok = false; w.Print(); } s.Close(); if (sums != null) { w.Save(Path.Combine(sums, s.R.name + ".sum")); File.WriteAllLines(Path.Combine(sums, s.R.name + ".seen"), new[] { s.Frame + " " + n + " " + (stop == null && s.Frame == s.R.frames ? 1 : 0) }.Concat(s.R.poses)); } }
        return ok && people > 0;
    }
    /// <summary>Adds up what the single stories wrote down.</summary>
    static bool Total(string folder)
    {
        var all = new Worst(); var seen = new HashSet<string>(); long frames = 0, people = 0; int n = 0, whole = 0; foreach (var f in Directory.GetFiles(folder, "*.sum")) all.Load(f); foreach (var f in Directory.GetFiles(folder, "*.seen")) { var l = File.ReadAllLines(f); var c = l[0].Split(' '); frames += long.Parse(c[0]); people += long.Parse(c[1]); whole += int.Parse(c[2]); n++; foreach (var p in l.Skip(1)) seen.Add(p); }
        Console.WriteLine($"{n} stories, {whole} compared to the end, {frames} frames, {people} people, {seen.Count} different situations: {string.Join(" ", seen.OrderBy(x => x, StringComparer.Ordinal))}"); return all.Print() & n > 0 & whole == n;
    }
    /// <summary>Returns why it had to stop, or null.</summary>
    static string Compare(Story s, Worst own, Worst all, ref long people)
    {
        var A = s.A; string who = ""; bool loose = false; int ties = 0, skipped = 0; var was = new Dictionary<string, double>(); var otherWay = new HashSet<string>(); double Norm(double x) => Math.Atan2(Math.Sin(x), Math.Cos(x));
        // Someone who has to turn by exactly half a circle may go left or right: the last binary digit decides. Only then is the turn itself (a few frames) not compared, and later the heading up to whole circles.
        double Heading(Actor a, double js) { double d = Math.Abs(a.Turned - js); if (d > 1e-6 && was.TryGetValue(a.Id, out double b) && Math.PI - Math.Abs(Norm(Norm(a.Sim.position.rotY - b) + a.turn)) < 1e-9) { otherWay.Add(a.Id); ties++; } was[a.Id] = a.Turned; if (!otherWay.Contains(a.Id)) return js; d = Norm(a.Turned - js); if (Math.Abs(d) > 1e-6) { loose = true; skipped++; } return a.Turned - d; } string at() => $"{s.R.name} frame {s.Frame} {who}"; void N(string k, double c, double js) { if (loose) return; double d = Math.Abs(c - js); own.Add(k, d, at); all.Add(k, d, at); } void P(string k, V3 c, V3 js) { if (loose) return; double d = Diff(c, js); own.Add(k, d, at); all.Add(k, d, at); } void X(string k, bool c, bool js) => N(k, c ? 1 : 0, js ? 1 : 0); string note = null; void T(string k, string c, string js) { bool same = c == js; if (!same && note == null) note = $"{k}: original {js ?? "nothing"}, C# {c ?? "nothing"}"; own.Add(k, same ? 0 : 1, () => at() + $": original {js ?? "nothing"}, C# {c ?? "nothing"}"); all.Add(k, same ? 0 : 1, () => at() + $": original {js ?? "nothing"}, C# {c ?? "nothing"}"); }
        var drops = new float[Actor.Drops * 6]; var walkers = new List<P2>();
        while (s.Next())
        {
            who = ""; int calls = (int)s.D(), drawn = (int)s.D(), n = (int)s.D(); N("random numbers", s.Calls, calls); N("(engine) random", s.Drawn, drawn); N("people", A.All.Count, n); if (n != A.All.Count) return "other number of people"; N("missed rebuilds", s.Late(), 0);
            for (int i = 0; i < n; i++, people++)
            {
                var a = A.All[i]; string id = s.S(); who = id + " " + a.Anim.pose + "/" + a.Stance; if (id != a.Id) return $"person {i}: original {id}, C# {a.Id}"; var p = a.Sim.position; double ex = s.D(), ez = s.D(), er = s.D(), eh = s.D(); double off = Math.Max(Math.Max(Math.Abs(p.x - ex), Math.Abs(p.z - ez)), Math.Max(Math.Abs(p.rotY - er), Math.Abs((p.h ?? 0) - eh))); N("(engine) place", off, 0); if (off > 1e-6) return $"the two engines differ: {id} at {p.x:0.###} {p.z:0.###}, original {ex:0.###} {ez:0.###}";
                var S = a.Anim; s.D(); T("stance", S.stance, s.S()); T("pose", S.pose, s.S()); N("surface", S.surface, s.D()); X("asleep", S.asleep, s.B()); N("mood", S.mood, s.D()); X("talking", S.talking, s.B()); N("walked", S.walked, s.D()); T("blanket", S.blanket, s.S()); X("crying", S.crying, s.B()); X("still", S.still, s.B()); X("table", S.table, s.B()); X("run", S.run, s.B()); T("talk", S.talk, s.S());
                X("touch", S.touch.HasValue, s.B()); P("touch place", S.touch ?? V3.Zero, s.V()); X("pot", S.pot, s.B()); T("food", S.food, s.S()); X("look", S.look.HasValue, s.B()); N("look angle", S.look ?? 0, s.D()); X("mate", S.mate != null, s.B()); var m = S.mate ?? new Mate { side = 0 }; N("mate sizes", m.d, s.D()); N("mate sizes", m.back, s.D()); N("mate sizes", m.sh, s.D()); N("mate side", m.side, s.D()); X("mate aim", m.aim.HasValue, s.B()); P("mate aim place", m.aim ?? V3.Zero, s.V()); X("mate drop", m.drop.HasValue, s.B()); N("mate drop size", m.drop ?? 0, s.D());
                P("figure place", a.Place, s.V()); N("figure turn", a.Turned, Heading(a, s.D())); P("person place", a.Pos, s.V()); X("waits", a.Waits, s.B()); T("stance kept", a.Stance, s.S()); P("heart place", a.Heart, s.V()); N("heart turn", a.HeartTurn, s.D()); N("heart size", a.HeartSize, s.D()); T("heart colour", a.HeartColor.ToLowerInvariant(), s.S()); X("on a visible floor", !a.Hidden, s.B()); X("visible", a.Visible, s.B()); string need = s.S(); T("need sign", a.Need, need); var np = s.V(); double ns = s.D(); if (need != null) { P("need place", a.NeedAt, np); N("need size", a.NeedSize, ns); }
                P("pick place", a.Pick, s.V()); N("pick size", a.PickSize, s.D()); double qx = s.D(), qy = s.D(), qz = s.D(), qw = s.D(); double qd = Diff(a.PickTurn, new Quat(qx, qy, qz, qw)); own.Add("pick turn", qd, at); all.Add("pick turn", qd, at); double fine = s.D(); if (fine >= 0) X("fine details", a.Fine, fine != 0);
                bool sh = s.B(); X("shower", a.Shower, sh); double sy = s.D(); if (sh) { a.Spray(drops, A.Time); N("shower height", a.ShowerAt.y, sy); for (int k = 0; k < 12; k++) N("drops", drops[k < 6 ? k : drops.Length - 12 + k], s.D()); } else for (int k = 0; k < 12; k++) s.D();
                X("bubble", A.BubbleAt(id, out var bp), s.B()); var bj = s.V(); if (!a.Hidden) P("bubble place", bp, bj); T("sentence", a.Says, s.S()); double cs = Math.Cos(a.Turned), sn = Math.Sin(a.Turned); for (int k = 0; k < 4; k++) { a.Rig.Bone(Ends[k], out var b, out _); P(k < 2 ? "hands" : "feet", new V3(a.Place.x + b.x * cs + b.z * sn, a.Place.y + b.y, a.Place.z - b.x * sn + b.z * cs), s.V()); }
                loose = false;
            }
            who = ""; bool ring = s.B(); X("ring", A.RingVisible, ring); var rp = s.V(); double rs = s.D(); if (ring) { P("ring place", A.Ring, rp); N("ring size", A.RingSize, rs); } int c = (int)s.D(); N("chairs", A.Chairs.Count, c); for (int k = 0; k < c; k++) { string id = s.S(); double x = s.D(), z = s.D(); bool has = A.Chairs.TryGetValue(id, out var q); X("chair", has, true); if (has) { N("chair place", q.x, x); N("chair place", q.z, z); } }
            A.Walkers(walkers); int l = (int)s.D(); N("walkers", walkers.Count, l); for (int k = 0; k < l; k++) { double x = s.D(), z = s.D(); if (k < walkers.Count) { N("walker place", walkers[k].x, x); N("walker place", walkers[k].z, z); } } s.Frame++;
        }
        if (ties > 0) Console.WriteLine($"  ({ties} times someone turned by exactly half a circle and went the other way round: {skipped} person-frames of turning not compared)"); return s.End ? null : "the recording is longer than read";
    }

    // ================= time and memory =================
    static long Bytes() => AppDomain.CurrentDomain.MonitoringTotalAllocatedMemorySize;
    static bool Perf()
    {
        AppDomain.MonitoringIsEnabled = true; bool ok = true; double us(Stopwatch w, long n) => w.Elapsed.TotalMilliseconds * 1000 / n;
        // the skeleton alone: every recorded pose, 400 frames each
        {
            var rigs = recs.bodies.Select(b => { var r = new Rig(); b.Fit(r); return r; }).ToArray(); for (int pass = 0; pass < 2; pass++) { long n = 0; var w = new Stopwatch(); long b0 = Bytes(); w.Start(); foreach (var c in recs.cases) { var r = rigs[c.body]; for (int i = 0; i < 400; i++, n++) r.Update(0.016, c.state); } w.Stop(); long b1 = Bytes(); if (pass == 1) { Console.WriteLine($"Rig.Update: {n} updates over all poses, {us(w, n):0.00} microseconds each, {b1 - b0} bytes allocated"); ok &= b1 - b0 < 20000; } }
            var one = new Rig(); recs.bodies[8].Fit(one); var m = new M4[Bn.Count + 2]; one.Skin(m); { var w = Stopwatch.StartNew(); long b0 = Bytes(); for (int i = 0; i < 1000000; i++) one.Skin(m); Console.WriteLine($"Rig.Skin (21 matrices): {us(w, 1000000):0.00} microseconds, {Bytes() - b0} bytes in a million calls"); }
        }
        return ok;
    }
    /// <summary>The whole crowd, with the state of the game standing still in between.</summary>
    static bool CrowdPerf()
    {
        AppDomain.MonitoringIsEnabled = true; bool ok = true; double us(Stopwatch w, long n) => w.Elapsed.TotalMilliseconds * 1000 / n;
        foreach (var file in Stories())
        {
            var s = new Story(file); var w = new Stopwatch(); long n = 0, bytes = 0, frames = 0; int most = 0; try { while (s.Next()) { Skip(s); s.Frame++; if (s.Frame % 1500 != 700) continue; var keep = Js.Random; Js.Random = Js.Rng(5); for (int i = 0; i < 50; i++) s.A.Update(0.016, 2, s.Cam); long b0 = Bytes(); w.Start(); for (int i = 0; i < 1000; i++) s.A.Update(0.016, 2, s.Cam); w.Stop(); bytes += Bytes() - b0; n += 1000 * s.A.All.Count; frames += 1000; most = Math.Max(most, s.A.All.Count); Js.Random = keep; } } catch (Exception x) { Console.WriteLine(s.R.name + " stopped at " + s.Frame + ": " + x.Message); }
            s.Close(); if (n == 0) continue; ok &= bytes < 20000; Console.WriteLine($"{s.R.name}: {us(w, n):0.00} microseconds per person and frame ({n / (double)frames:0.0} people on average, {most} at most; {us(w, frames):0.0} per frame), {bytes} bytes in {frames} frames");
        }
        return ok;
    }
    static void Skip(Story s) { s.D(); s.D(); int n = (int)s.D(); for (int i = 0; i < n * PerPerson + 5; i++) s.D(); int c = (int)s.D(); for (int i = 0; i < c * 3; i++) s.D(); int l = (int)s.D(); for (int i = 0; i < l * 2; i++) s.D(); }
    const int PerPerson = 5 + 33 + 4 + 3 + 2 + 5 + 1 + 2 + 1 + 4 + 9 + 14 + 4 + 1 + 12;
}
