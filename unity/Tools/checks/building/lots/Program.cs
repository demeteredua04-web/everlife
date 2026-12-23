// Compares Building/*.cs with the meshes written by dump.mjs:  lots.exe <everlife-data.json> <out folder>
using System; using System.Collections.Generic; using System.IO; using System.Linq; using Everlife.Building; using Everlife.Core; using Everlife.Geometry;
static class Program
{
    static float[] data; static readonly Dictionary<string, double[]> Stat = new Dictionary<string, double[]>(); static readonly Dictionary<string, int> Errors = new Dictionary<string, int>(); static int bad, checks; static string where = "";
    static List<object> L(object o) => (List<object>)o; static Map<object> O(object o) => (Map<object>)o; static double D(object o) => (double)o; static bool B(object o) => (bool)o;
    static void Err(string what, string detail) { bad++; Errors.TryGetValue(what, out int n); Errors[what] = n + 1; if (n < 6) Console.WriteLine("DIFF " + what + " [" + where + "] " + detail); }
    static void Check(string what, bool ok, Func<string> detail) { checks++; if (!ok) Err(what, detail()); }
    static double[] St(string k) { if (!Stat.TryGetValue(k, out var s)) Stat[k] = s = new double[6]; return s; }

    sealed class Soup { public List<float> v = new List<float>(); }
    static void Add(Dictionary<string, Soup> g, MeshData m, bool cast, bool recv)
    {
        string k = m.Material + (cast ? " c" : " -") + (recv ? "r" : "-"); if (!g.TryGetValue(k, out var s)) g[k] = s = new Soup(); int n = m.I != null ? m.I.Length : m.VertexCount;
        for (int i = 0; i < n; i++) { int q = m.I != null ? m.I[i] : i; for (int c = 0; c < 3; c++) s.v.Add(m.P[q * 3 + c]); for (int c = 0; c < 3; c++) s.v.Add(m.N[q * 3 + c]); s.v.Add(m.UV[q * 2]); s.v.Add(m.UV[q * 2 + 1]); }
    }
    static Dictionary<string, Soup> Of(IEnumerable<Piece> l) { var g = new Dictionary<string, Soup>(); foreach (var p in l) Add(g, p.mesh, p.cast, p.receive); return g; }
    static void Compare(string what, Dictionary<string, Soup> mine, object theirs)
    {
        var st = St(what); var seen = new HashSet<string>(); st[0]++;
        foreach (var e in L(theirs).Select(L))
        {
            string k = (string)e[0]; int off = (int)D(e[1]), len = (int)D(e[2]); seen.Add(k); checks++; if (!mine.TryGetValue(k, out var s)) { Err(what, "missing material " + k); continue; } if (s.v.Count != len) { Err(what, k + ": corners " + s.v.Count / 8 + " instead of " + len / 8); continue; }
            double dp = 0, dn = 0, du = 0; int worst = 0; for (int i = 0; i < len; i++) { double d = Math.Abs(s.v[i] - data[off + i]); int c = i % 8; if (double.IsNaN(d)) d = 1e9; if (c < 3) { if (d > dp) { dp = d; worst = i / 8; } } else if (c < 6) dn = Math.Max(dn, d); else du = Math.Max(du, d); }
            st[1]++; st[2] += len / 8; st[3] = Math.Max(st[3], dp); st[4] = Math.Max(st[4], dn); st[5] = Math.Max(st[5], du); if (dp > 1e-4 || dn > 1e-3 || du > 1e-4) Err(what, k + ": position " + dp + " (corner " + worst + "), normal " + dn + ", uv " + du);
        }
        foreach (var k in mine.Keys) if (!seen.Contains(k)) Err(what, "extra material " + k);
    }
    static void CompareInst(string what, Instances m, object theirs)
    {
        var t = O(theirs); var g = new Dictionary<string, Soup>(); Add(g, m.mesh, true, true); // the base mesh was written with the flags of a plain mesh
        var plain = new Dictionary<string, Soup>(); foreach (var p in g) plain[p.Key.Substring(0, p.Key.Length - 2) + "--"] = p.Value; Compare(what + " mesh", plain, t["base"]); int n = (int)D(t["n"]), off = (int)D(L(t["at"])[0]);
        Check(what, n == m.at.Length && m.cast == B(t["cast"]) && m.receive == B(t["recv"]), () => "count " + m.at.Length + " instead of " + n); if (n != m.at.Length) return; double d = 0; for (int i = 0; i < n; i++) d = Math.Max(d, Dist(m.at[i], off + i * 16)); var st = St(what); st[0]++; st[1]++; st[2] += n; st[3] = Math.Max(st[3], d); Check(what, d < 1e-4, () => "matrices " + d);
    }
    static double Dist(M4 a, int o) { double d = 0; void C(double x, int i) => d = Math.Max(d, Math.Abs(x - data[o + i])); C(a.m00, 0); C(a.m10, 1); C(a.m20, 2); C(a.m01, 4); C(a.m11, 5); C(a.m21, 6); C(a.m02, 8); C(a.m12, 9); C(a.m22, 10); C(a.m03, 12); C(a.m13, 13); C(a.m23, 14); return d; }
    static bool Same(V3 v, object o, double eps = 1e-9) { var l = L(o); return Math.Abs(v.x - D(l[0])) < eps && Math.Abs(v.y - D(l[1])) < eps && Math.Abs(v.z - D(l[2])) < eps; }
    static void Levels(string what, List<LevelMesh> mine, object theirs, Func<int, bool> visible)
    {
        var l = L(theirs); if (l.Count == 0 && mine.Count == 0) return; Check(what, l.Count == mine.Count, () => "storeys " + mine.Count + " instead of " + l.Count); if (l.Count != mine.Count) return;
        for (int n = 0; n < l.Count; n++)
        {
            var t = O(l[n]); int k = n; Compare(what, Of(mine[n].pieces), t["soup"]); Check(what + " place", Same(mine[n].offset, t["off"]), () => mine[k].offset.ToString()); if (visible != null) Check(what + " visible", visible(n) == B(t["vis"]), () => "storey " + k);
            var ins = L(t["inst"]); Check(what + " instances", ins.Count == mine[n].instances.Count, () => mine[k].instances.Count + " instead of " + ins.Count); for (int i = 0; i < Math.Min(ins.Count, mine[n].instances.Count); i++) CompareInst(what + " railing", mine[n].instances[i], ins[i]);
        }
    }

    static int Main(string[] argv)
    {
        Db.Load(File.ReadAllText(argv[0])); var raw = File.ReadAllBytes(Path.Combine(argv[1], "data.bin")); data = new float[raw.Length / 4]; Copy(raw, data);
        var cases = L(Json.Parse(File.ReadAllText(Path.Combine(argv[1], "index.json"))));
        foreach (Map<object> c in cases)
        {
            string name = (string)c["name"]; where = name; var lot = Json.To<Lot>(c["lot"]); var v = new LotView(lot, 0.5); Check("rooms", L(c["rooms"]).Select(D).SequenceEqual(v.rooms.ids.Select(x => (double)x)), () => "");
            if (c.Has("ground"))
            {
                var g = O(c["ground"]); Compare("ground", Of(v.ground.pieces), g["soup"]); CompareInst("fence", v.ground.posts, L(g["inst"])[0]); var T = L(g["trees"]).Select(O).ToList(); Check("trees", T.Count == v.ground.trees.Count, () => v.ground.trees.Count + " instead of " + T.Count); var sizes = new Dictionary<string, double>();
                for (int i = 0; i < Math.Min(T.Count, v.ground.trees.Count); i++) { var t = T[i]; var m = v.ground.trees[i]; string mats = string.Join(",", L(t["mats"])); if (!sizes.ContainsKey(m.defId)) sizes[m.defId] = D(t["n"]); Check("trees", Same(m.pos, t["pos"]) && Math.Abs(m.scale - D(t["s"])) < 1e-9 && Math.Abs(m.rotY - D(t["r"])) < 1e-9 && m.colors.All(q => mats.Contains(q)) && sizes[m.defId] == D(t["n"]), () => m.defId + " " + m.pos + " " + mats); St("trees")[0]++; } Check("trees", sizes.Values.Distinct().Count() == sizes.Count, () => "kinds");
            }
            if (c.Has("grass")) foreach (var q in L(c["grass"]).Select(O))
                {
                    var g = LotMesh.Grass(lot, v.rooms, D(q["d"])); var t = O(q["inst"]); int n = (int)D(t["n"]), off = (int)D(L(t["at"])[0]), co = (int)D(L(t["col"])[0]); Check("grass", n == g.count, () => g.count + " instead of " + n); if (n != g.count) continue; double d = 0, dc = 0;
                    for (int i = 0; i < n; i++) { d = Math.Max(d, Dist(g.At(i), off + i * 16)); for (int k = 0; k < 3; k++) dc = Math.Max(dc, Math.Abs(g.data[i * 8 + 4 + k] - data[co + i * 3 + k])); } var st = St("grass"); st[0]++; st[1]++; st[2] += n; st[3] = Math.Max(st[3], d); st[4] = Math.Max(st[4], dc); Check("grass", d < 1e-4 && dc < 1e-5, () => "matrices " + d + ", colours " + dc);
                    var bl = new Dictionary<string, Soup>(); Add(bl, g.blade, false, false); var bs = L(L(t["base"])[0]); var bv = bl.Values.First().v; double db = 0; for (int i = 0; i < bv.Count; i++) db = Math.Max(db, Math.Abs(bv[i] - data[(int)D(bs[1]) + i])); Check("grass blade", bv.Count == (int)D(bs[2]) && db < 1e-6, () => "" + db);
                }
            if (c.Has("floors")) Levels("floors", v.floors, c["floors"], null); Levels("roofs", v.roofs, c["roofs"], null);
            if (c.Has("piece")) { Levels("wall pictures", LotMesh.WallPiece(lot, out var pd), c["piece"], null); var t = L(c["pieceDoors"]).Select(O).ToList(); var my = pd.SelectMany(x => x.leaves).ToList(); Check("wall pictures", t.Count == my.Count, () => my.Count + " leaves instead of " + t.Count); for (int i = 0; i < Math.Min(t.Count, my.Count); i++) Compare("wall pictures", Of(my[i].pieces), t[i]["soup"]); }
            foreach (var q in L(c["views"]).Select(O))
            {
                string mode = (string)q["mode"]; int n = (int)D(q["n"]); bool outs = B(q["outside"]), eye = B(q["eye"]), ceil = B(q["ceil"]); where = name + ": " + mode + " " + D(q["yaw"]) + " storey " + n + (outs ? " outside" : "") + (eye ? " eye" : "");
                v.Yaw = D(q["yaw"]); if (v.showCeiling != ceil) v.SetShowCeiling(ceil); v.SetWallMode(LotMesh.ModeOf(mode)); v.SetView(n, outs, eye); v.SetWallMode(LotMesh.ModeOf(mode)); if (q.Has("objects")) { int at = L(c["views"]).IndexOf(q); v.hidden.Clear(); for (int i = 0; i < lot.objects.Count; i++) if (i % 7 == at % 7) v.hidden.Add(lot.objects.Keys[i]); v.SyncObjects(); } int S = Lots.Levels(lot);
                Check("roof visible", L(q["roofVis"]).Select((x, i) => B(x) == v.RoofVisible(i)).All(x => x), () => ""); Check("floor visible", L(q["floorVis"]).Select((x, i) => B(x) == v.FloorVisible(i)).All(x => x), () => ""); Check("wall heights", L(q["heights"]).Select((x, i) => D(x) == v.ShownHeight(lot.walls.Keys[i])).All(x => x), () => "");
                if (q.Has("walls"))
                {
                    bool root = B(q["wallsRoot"]); Levels("walls", v.walls, q["walls"], i => outs ? v.FloorVisible(i) : v.WallVisible(i)); Check("walls shown", root == !(v.church && outs), () => ""); var ds = L(q["doors"]).Select(O).ToList(); Check("doors", ds.Count == v.doors.Count, () => v.doors.Count + " instead of " + ds.Count); if (ds.Count != v.doors.Count) continue;
                    for (int i = 0; i < ds.Count; i++) { var a = v.doors[i]; var t = ds[i]; var ps = L(t["parts"]).Select(O).ToList(); Check("doors", a.x == D(t["x"]) && a.z == D(t["z"]) && ps.Count == a.leaves.Length, () => a.key); for (int k = 0; k < Math.Min(ps.Count, a.leaves.Length); k++) Compare("door leaves", Of(a.leaves[k].pieces), ps[k]["soup"]); }
                    if (q.Has("swing")) foreach (var w in L(q["swing"]).Select(O))
                        {
                            var people = L(w["people"]).Select(p => new P2(D(O(p)["x"]), D(O(p)["z"]))).ToList(); DoorSwing.Update(v.doors, D(w["dt"]), people); var e = L(w["d"]).Select(D).ToList(); int k = 0; double d = 0; foreach (var a in v.doors) { d = Math.Max(d, Math.Abs(a.open - e[k++])); foreach (var f in a.leaves) { d = Math.Max(d, Math.Max(Math.Abs(f.Pos.x - e[k]), Math.Max(Math.Abs(f.Pos.y - e[k + 1]), Math.Abs(f.Pos.z - e[k + 2])))); d = Math.Max(d, Math.Max(Math.Abs(Math.Cos(f.Yaw) - e[k + 3]), Math.Abs(-Math.Sin(f.Yaw) - e[k + 4]))); k += 5; } }
                            var st = St("door motion"); st[0]++; st[3] = Math.Max(st[3], d); Check("door motion", d < 1e-9, () => "" + d);
                        }
                }
                if (q.Has("objects"))
                {
                    foreach (var t in L(q["objects"]).Select(O)) { var e = v.objects[(string)t["id"]]; St("objects")[0]++; Check("objects", e.level == (int)D(t["lv"]) && Same(e.pos, t["p"]) && Math.Abs(e.rotY - D(t["r"])) < 1e-9 && e.visible == B(t["vis"]) && e.model.EndsWith("_t") == B(t["low"]), () => e.o.id + " " + e.model + " visible " + e.visible + " storey " + e.level); }
                    if (q.Has("pick")) { var a = L(q["pick"]).Select(x => (string)x).OrderBy(x => x, StringComparer.Ordinal).ToList(); var b = v.objects.Values.Where(v.Pickable).Select(e => e.o.id).OrderBy(x => x, StringComparer.Ordinal).ToList(); St("clickable")[0] += a.Count; Check("clickable", a.SequenceEqual(b), () => b.Count + " instead of " + a.Count); St("grass/church shown")[0]++; Check("grass/church shown", B(q["grassVis"]) == v.GrassVisible && B(L(q["church"])[0]) == v.ChurchOuter && B(L(q["church"])[1]) == v.ChurchInner, () => "grass " + v.GrassVisible); }
                    var lm = L(q["lamps"]).Select(O).ToList(); Check("lamps", lm.Count == v.lamps.Count, () => v.lamps.Count + " instead of " + lm.Count); for (int i = 0; i < Math.Min(lm.Count, v.lamps.Count); i++) { St("lamps")[0]++; int k = i; Check("lamps", Same(v.lamps[i].pos, lm[i]["p"]) && v.lamps[i].color == (string)lm[i]["c"] && v.lamps[i].power == D(lm[i]["w"]), () => "lamp " + k); }
                }
            }
            if (c.Has("boxes")) { int i = 0; foreach (var b in L(c["boxes"]).Select(L)) { var id = lot.objects.Keys[i++]; LotView.PickBox(lot.objects[id].defId, out var m, out var z); St("click boxes")[0]++; Check("click boxes", Same(m, b) && Same(z, b.GetRange(3, 3)), () => lot.objects[id].defId); } }
            where = name; if (c.Has("nudge")) foreach (var q in L(c["nudge"]).Select(O)) { var m = new Dictionary<string, P2>(); foreach (var e in L(q["m"]).Select(L)) m[(string)e[0]] = new P2(D(L(e[1])[0]), D(L(e[1])[1])); v.Nudge(m); int k = 0; foreach (var at in L(q["at"])) { var e = v.objects[lot.objects.Keys[k++]]; St("nudge")[0]++; Check("nudge", Same(e.pos, at), () => e.o.id + " " + e.pos); } }
        }
        foreach (var s in Stat) Console.WriteLine($"{s.Key,-20} {s.Value[0],7} compared, {s.Value[1],7} meshes, {s.Value[2],9} corners/instances; largest difference: position {s.Value[3]:0.0e0}, normal {s.Value[4]:0.0e0}, uv {s.Value[5]:0.0e0}");
        Console.WriteLine(cases.Count + " lots, " + checks + " checks, " + bad + " differences" + (bad > 0 ? ": " + string.Join(", ", Errors.Select(e => e.Key + " " + e.Value)) : "")); return bad == 0 ? 0 : 1;
    }
    static void Copy(byte[] raw, float[] to) { using (var r = new BinaryReader(new MemoryStream(raw))) for (int i = 0; i < to.Length; i++) to[i] = r.ReadSingle(); }
}
