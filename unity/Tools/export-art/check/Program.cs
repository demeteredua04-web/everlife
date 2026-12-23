// Compares Core/Art.cs and the exported model files with what the original code shows (reference.mjs).
//   Program.exe <reference folder> <Assets/Everlife>
using System; using System.Collections.Generic; using System.Globalization; using System.IO; using System.Linq; using System.Text; using Everlife.Core; using Everlife.Geometry;
static class Program
{
    static readonly CultureInfo Inv = CultureInfo.InvariantCulture; static string N(double v) => v.ToString("R", Inv);
    static string Key(Art.Finish f, bool shadow) => string.Join("|", f.tint == null ? f.color : "#ffffff", f.texture ?? "", f.tint ?? "", f.emission ?? "", N(f.glow), N(f.rough), N(f.metal), N(f.opacity), f.twoSided ? "1" : "0", f.writeDepth ? "1" : "0", f.bump ?? "", N(f.bump == null ? 0 : f.bumpScale), shadow ? "1" : "0");
    sealed class File3 { public Dictionary<string, MeshData> nodes = new Dictionary<string, MeshData>(); public double[] mid; public double size; }
    static readonly Dictionary<string, File3> Files = new Dictionary<string, File3>(); static Art art; static string root;
    static File3 Open(string model)
    {
        if (Files.TryGetValue(model, out var f)) return f; f = new File3(); var info = art.models[model]; var b = File.ReadAllBytes(Path.Combine(root, "Models", info.file)); if (b.Length != info.bytes) throw new Exception("size of " + model);
        var j = (Map<object>)Json.Parse(Encoding.UTF8.GetString(b, 20, BitConverter.ToInt32(b, 12))); var last = (Map<object>)((List<object>)j["nodes"]).Last(); f.mid = ((List<object>)last["translation"]).Select(x => (double)x).ToArray(); f.size = (double)((List<object>)last["scale"])[0];
        foreach (var m in Glb.Read(b)) f.nodes.Add(m.Material, m); if (f.nodes.Values.Sum(m => m.TriangleCount) != info.tris || f.nodes.Values.Sum(m => m.VertexCount) != info.verts) throw new Exception("counts of " + model);
        if (!f.nodes.Keys.SequenceEqual(info.parts.Select(p => p.look))) throw new Exception("nodes of " + model);
        var lo = new double[] { 1e9, 1e9, 1e9 }; var hi = new double[] { -1e9, -1e9, -1e9 }; foreach (var m in f.nodes.Values) for (int i = 0; i < m.P.Length; i++) { lo[i % 3] = Math.Min(lo[i % 3], m.P[i]); hi[i % 3] = Math.Max(hi[i % 3], m.P[i]); }
        for (int a = 0; a < 3; a++) boxErr = Math.Max(boxErr, Math.Max(Math.Abs(lo[a] - info.box[a]), Math.Abs(hi[a] - info.box[a + 3]))); return Files[model] = f;
    }
    static double boxErr, posErr, norErr, uvErr, dropArea; static long triSeen, triDropped, extra, missing; static int problems;
    static void Bad(string s) { if (problems++ < 25) Console.WriteLine("DIFFERENT " + s); }
    static long H(long[] v, int s) { ulong h = 14695981039346656037UL; for (int c = 0; c < 3; c++) for (int a = 0; a < 3; a++) { h ^= (ulong)(v[(s + c) % 3 * 3 + a] + 40000); h *= 1099511628211UL; h ^= h >> 29; } return (long)h; }
    static int Start(long[] v) { int best = 0; for (int s = 1; s < 3; s++) for (int a = 0; a < 3; a++) { long d = v[s * 3 + a] - v[best * 3 + a]; if (d < 0) { best = s; break; } if (d > 0) break; } return best; }
    static int Main(string[] arg)
    {
        root = arg[1]; art = Art.Load(File.ReadAllText(Path.Combine(root, "Models/art.json"))); int cases = 0, mats = 0, geo = 0, painted = 0; var used = new HashSet<string>(); var objects = new HashSet<string>();
        using (var bin = new BinaryReader(new BufferedStream(File.OpenRead(Path.Combine(arg[0], "geo.bin")), 1 << 20)))
            foreach (var line in File.ReadLines(Path.Combine(arg[0], "cases.txt")))
            {
                var t = line.Split('\t'); string what = t[0], id = t[1], name = what + " " + id + " " + t[2] + " " + t[3]; var colors = t[2] == "" ? new List<string>() : t[2].Split(',').ToList(); bool g = t[4] == "1"; cases++; if (g) geo++;
                var orig = t.Skip(5).Select(x => { var q = x.Split('|'); foreach (int i in new[] { 4, 5, 6, 7, 11 }) q[i] = N(double.Parse(q[i], Inv)); return (key: string.Join("|", q.Take(12)) + "|" + q[13], tris: int.Parse(q[12]), raw: q); }).ToList(); mats += orig.Count;
                if (what == "floor" || what == "wall" || what == "roof") { var f = what == "roof" ? art.RoofOf(id, colors[0]) : art.SurfaceOf(id, colors[0], what == "floor"); string k = Key(f, orig[0].raw[13] == "1"); if (k != orig[0].key) Bad(name + "\n  mine " + k + "\n  orig " + orig[0].key); if (!art.textures.Has(f.texture)) Bad(name + " has no texture file"); continue; }
                var state = Json.Read<ObjState>(t[3]); var models = new List<string>(); string def = null;
                if (what == "obj") { def = id; objects.Add(id); models.Add(art.ModelOf(id, colors, state)); var x = art.Extra(id, state); if (x != null) models.Add(x); } else if (what == "plate") models.Add(art.Plate(id)); else { var p = id.Split(':'); var c = art.churches[p[0]]; models.Add(p[1] == "outer" ? c.outer : p[1] == "inner" ? c.inner : c.floor); }
                var mine = new Dictionary<string, List<(string model, Art.Piece piece)>>(); foreach (var m in models) { used.Add(m); foreach (var p in art.Pieces(m, def, colors)) { string k = Key(p.finish, !art.models[m].noShadow && p.finish.opacity >= 1); if (!mine.TryGetValue(k, out var l)) mine[k] = l = new List<(string, Art.Piece)>(); l.Add((m, p)); if (p.finish.texture != null && !art.textures.Has(p.finish.texture)) Bad(name + " no texture " + p.finish.texture); } }
                var dabs = id == "festoallvany" ? Art.Painting(state).ToLookup(d => Key(art.FinishOf("matt", d.color), true)) : null; var seen = new HashSet<string>();
                foreach (var o in orig)
                {
                    seen.Add(o.key); if (dabs != null && dabs.Contains(o.key))
                    {
                        if (o.tris != dabs[o.key].Count() * 12) Bad(name + " strokes"); if (!g) continue; var want = dabs[o.key].Select(d => Prim.Box(d.w, d.h, d.d).Rotate(d.rx, 0, d.rz).Translate(d.x, d.y, d.z).ToNonIndexed()).ToList(); painted += want.Count;
                        for (int b = 0; b < want.Count; b++) for (int i = 0; i < 36; i++) { for (int a = 0; a < 3; a++) posDab = Math.Max(posDab, Math.Abs(bin.ReadSingle() - want[b].P[i * 3 + a])); for (int a = 0; a < 3; a++) posDab = Math.Max(posDab, Math.Abs(bin.ReadSingle() - want[b].N[i * 3 + a])); bin.ReadSingle(); bin.ReadSingle(); } continue;
                    }
                    int sum = mine.TryGetValue(o.key, out var list) ? list.Sum(p => p.piece.tris) : 0; if (list == null && !g) { Bad(name + "\n  not in mine: " + o.key); continue; } if (sum > o.tris) Bad(name + " more triangles than the original: " + sum + " " + o.tris); if (!g) continue;
                    // ---- triangles ----
                    var data = new float[o.tris * 24]; Buffer.BlockCopy(bin.ReadBytes(data.Length * 4), 0, data, 0, data.Length * 4); var pool = new Dictionary<long, List<(MeshData m, int t, int s, File3 f)>>(); var v = new long[9]; File3 first = null; bool uv = false;
                    if (list != null) foreach (var (model, p) in list)
                        {
                            var f = Open(model); first = first ?? f; var m = f.nodes[p.look]; uv = p.finish.texture != null || p.finish.bump != null; if (uv && m.UV == null) Bad(name + " has no texture coordinates"); if (p.firstTri + p.tris > m.TriangleCount) Bad(name + " range");
                            for (int i = p.firstTri; i < p.firstTri + p.tris; i++) { for (int c = 0; c < 3; c++) { int q = m.I[i * 3 + c]; if (q < p.firstVert || q >= p.firstVert + p.verts) Bad(name + " triangle reaches into another paint"); for (int a = 0; a < 3; a++) v[c * 3 + a] = (long)Math.Floor((m.P[q * 3 + a] - f.mid[a]) / f.size * 32767 + 0.5); } int s = Start(v); long h = H(v, s); if (!pool.TryGetValue(h, out var l)) pool[h] = l = new List<(MeshData, int, int, File3)>(1); l.Add((m, i, s, f)); }
                        }
                    // spoilt food comes from two files with their own grids; the strokes above aside, every other case has one
                    var grids = models.Select(Open).ToList();
                    for (int i = 0; i < o.tris; i++)
                    {
                        triSeen++; bool found = false, flat = false; foreach (var f in grids)
                        {
                            for (int c = 0; c < 3; c++) for (int a = 0; a < 3; a++) v[c * 3 + a] = (long)Math.Floor((data[(i * 3 + c) * 8 + a] - f.mid[a]) / f.size * 32767 + 0.5);
                            bool Same(int x, int y) => v[x * 3] == v[y * 3] && v[x * 3 + 1] == v[y * 3 + 1] && v[x * 3 + 2] == v[y * 3 + 2]; if (Same(0, 1) || Same(1, 2) || Same(0, 2)) { flat = true; continue; }
                            int s = Start(v); if (!pool.TryGetValue(H(v, s), out var l)) continue; int best = -1; double bn = 9, bu = 9, bp = 9;
                            for (int q = 0; q < l.Count; q++) { if (l[q].f != f) continue; var (m, tri, ms, _) = l[q]; double en = 0, eu = 0, ep = 0; for (int c = 0; c < 3; c++) { int x = m.I[tri * 3 + (ms + c) % 3], y = (i * 3 + (s + c) % 3) * 8; double dn = 0, len = 0; for (int a = 0; a < 3; a++) len += data[y + 3 + a] * (double)data[y + 3 + a]; len = Math.Sqrt(len); if (len == 0) len = 1; for (int a = 0; a < 3; a++) { double d = m.N[x * 3 + a] - data[y + 3 + a] / len; dn += d * d; ep = Math.Max(ep, Math.Abs(m.P[x * 3 + a] - data[y + a])); } en = Math.Max(en, Math.Sqrt(dn)); if (uv) for (int a = 0; a < 2; a++) eu = Math.Max(eu, Math.Abs(m.UV[x * 2 + a] - data[y + 6 + a])); } if (en + eu < bn + bu) { best = q; bn = en; bu = eu; bp = ep; } }
                            if (best < 0) continue; l.RemoveAt(best); if (bn > norErr) { norErr = bn; norAt = name; } if (bu > uvErr) { uvErr = bu; uvAt = name; } posErr = Math.Max(posErr, bp / f.size); posAbs = Math.Max(posAbs, bp); found = true; break;
                        }
                        if (found) continue; if (!flat) { missing++; if (missing < 5) Bad(name + " triangle not in the file, " + o.key); continue; }
                        triDropped++; double[] e = new double[6]; for (int a = 0; a < 3; a++) { e[a] = data[(i * 3 + 1) * 8 + a] - data[i * 24 + a]; e[a + 3] = data[(i * 3 + 2) * 8 + a] - data[i * 24 + a]; } double cx = e[1] * e[5] - e[2] * e[4], cy = e[2] * e[3] - e[0] * e[5], cz = e[0] * e[4] - e[1] * e[3], ar = Math.Sqrt(cx * cx + cy * cy + cz * cz) / 2; if (ar > dropArea) { dropArea = ar; dropAt = name; }
                    }
                    int left = pool.Values.Sum(l => l.Count); if (left > 0) { extra += left; if (extra < 5) Bad(name + " triangles that the original has not: " + left); }
                }
                foreach (var k in mine.Keys) if (!seen.Contains(k)) Bad(name + "\n  only in mine: " + k);
                if (Files.Count > 60) Files.Clear();
            }
        Console.WriteLine($"{cases} cases ({objects.Count} objects), {mats} materials, {problems} differences"); Console.WriteLine($"{geo} cases compared triangle by triangle: {triSeen} triangles, {missing} missing, {extra} too many, {triDropped} of zero size left out (largest {dropArea * 1e6:0.000} mm2, {dropAt})");
        Console.WriteLine($"largest error: position {posAbs * 1000:0.000} mm ({posErr:0.0000000} of the model's half size), normal {norErr:0.000000} ({norAt}), texture coordinate {uvErr:0.0000000} ({uvAt}), box {boxErr * 1000:0.000} mm"); Console.WriteLine($"{painted} strokes of the easel's picture, largest error {posDab:0.0000000}"); Console.WriteLine($"{used.Count} of {art.models.Count} model files used" + (used.Count < art.models.Count ? ": not " + string.Join(", ", art.models.Keys.Where(k => !used.Contains(k)).Take(10)) : "")); return problems;
    }
    static double posDab, posAbs; static string norAt = "", uvAt = "", dropAt = "";
}
