using System; using System.Collections.Generic; using System.Diagnostics; using System.Linq; using Everlife.Core; using Everlife.Geometry; using Everlife.People;
static partial class Check
{
    static List<Part> made; static int partNo; static string partId; static readonly Dictionary<string, List<MeshData>> worn = new Dictionary<string, List<MeshData>>(); static readonly SortedDictionary<string, double[]> pieces = new SortedDictionary<string, double[]>(StringComparer.Ordinal); static double frontMs; static int fronts;
    static partial void Other(string t, Map<object> h, Dictionary<string, Array> arr)
    {
        if (t == "geos") { var si = ((byte[])arr["si"]).Select(x => (float)x).ToArray(); var ix = ((uint[])arr["I"]).Select(x => (int)x).ToArray(); var l = new List<MeshData>(); foreach (var k in new[] { "P0", "P1" }) { var m = new MeshData { P = (float[])arr[k], I = ix }; m.Set("si", si, 4); l.Add(m); } worn[Str(h["shape"])] = l; return; }
        var id = Str(h.Has("shape") ? h["shape"] : null);
        if (t == "front") { cases++; var w = Stopwatch.StartNew(); var f = Jewels.Front(worn[id].Take((int)Num(h["n"])).ToList(), Num(h["y0"]), Num(h["y1"]), Num(h["U"]), Num(h["soft"])); frontMs += w.Elapsed.TotalMilliseconds; fronts++; foreach (List<object> p in (List<object>)h["pr"]) { double a = f(Num(p[0]), Num(p[1])), b = Num(p[2]); Near("front soft " + h["soft"], a, b); if (Math.Abs(a - b) > 1e-4) Note($"front {id} soft {h["soft"]}: {a} / {b}"); } return; }
        if (t == "jewels")
        {
            cases++; var S = shapes[id]; string style = Str(h["style"]); var w = Stopwatch.StartNew();
            if (Str(h["kind"]) == "ring") { var spots = (Map<object>)h["spots"]; made = Jewels.Rings(style, Str(h["color"]), S, (s, side, n, at) => { var q = (Map<object>)spots[side.ToString() + n + at.ToString(System.Globalization.CultureInfo.InvariantCulture)]; return q == null ? null : new RingSpot { c = Json.To<double[]>(q["c"]), d = Json.To<double[]>(q["d"]), r = Num(q["r"]), near = Json.To<int[]>(q["near"]) }; }); partId = "ring " + style; w.Stop(); Live(style, h, S); }
            else { made = Jewels.Jewel(style, Str(h["color"]), worn[id].Take((int)Num(h["n"])).ToList(), S.J, Num(h["U"]), 2, 0, Str(h["stole"]), S, new Everlife.Core.Jewel { ear = Str(h["ear"]), wrist = Str(h["wrist"]) }, PeopleData.U8("si")); partId = string.Join(" ", new[] { "neck " + style, "ear " + h["ear"], "wrist " + h["wrist"], h["stole"] != null ? "stole" : "" }.Where(x => x != "" && !x.EndsWith("nincs"))); }
            double ms = w.Elapsed.TotalMilliseconds; partNo = 0; if (made.Count != (int)Num(h["count"])) Note($"{partId} {id}: {h["count"]} parts / {made.Count}"); if (made.Count > 0) { if (!pieces.TryGetValue(partId, out var x)) pieces[partId] = x = new double[4]; x[0] = made.Sum(p => p.mesh.TriangleCount); x[1] += ms; x[2]++; x[3] += h.Has("ms") ? Num(h["ms"]) : 0; } partId += " " + id; return;
        }
        if (t == "part")
        {
            if (partNo >= made.Count) { Note(partId + ": extra part"); return; } var p = made[partNo++]; string kind = p.material.Split('|')[0], color = p.material.Contains("|") ? p.material.Split('|')[1] : "#ffffff"; Same(kind, partId, arr, p.mesh); var m = (Map<object>)h["m"]; double[] want; // roughness, metalness, clearcoat, sheen, offset units
            switch (kind) { case "ekszer-fem": want = new[] { .26, .72, 0, 0, -1000 }; break; case "ekszer-gyongy": want = new[] { .22, 0, .6, .6, -1000 }; break; case "ekszer-ko": want = new[] { .18, 0, .7, 0, -1010 }; break; case "gyuru-fem": want = new[] { .25, .72, 0, 0, 0 }; break; case "stola": want = new[] { .6, 0, 0, 0, -850.0 }; break; default: want = new[] { .12, 0, .8, 0, 0 }; break; }
            var got = new[] { Num(m["rough"]), Num(m["metal"]), Num(m["coat"]), Num(m["sheen"]), Num(m["units"]) }; if (!want.SequenceEqual(got) || Str(m["color"]) != color || (bool)m["flat"] != (kind == "gyuru-kristaly") || (bool)m["vc"] != (kind == "stola") || (bool)m["two"] != (kind == "stola")) Note(partId + ": material " + p.material + " does not match the original");
            if (h["near"] != null && !Json.To<int[]>(h["near"]).SequenceEqual(p.near)) Note(partId + ": near differs"); if (kind.StartsWith("gyuru") || kind == "ekszer-fem") Winding(kind, p.mesh);
        }
    }
    /// <summary>With the ring places found by the C# Fingers instead of the recorded ones.</summary>
    static void Live(string style, Map<object> h, BodyShape S) { var b = Jewels.Rings(style, Str(h["color"]), S); if (b.Count != made.Count) { Note($"ring {style}: Fingers gives {b.Count} parts, recorded places {made.Count}"); return; } for (int i = 0; i < b.Count; i++) for (int k = 0; k < Math.Min(b[i].mesh.P.Length, made[i].mesh.P.Length); k++) Near("ring via C# Fingers", b[i].mesh.P[k], made[i].mesh.P[k]); }
    static readonly Dictionary<string, long[]> wind = new Dictionary<string, long[]>();
    static void Winding(string kind, MeshData m) { if (!wind.TryGetValue(kind, out var w)) wind[kind] = w = new long[2]; for (int i = 0; i + 2 < m.VertexCount; i += 3) { var n = (m.Pos(i + 1) - m.Pos(i)).Cross(m.Pos(i + 2) - m.Pos(i)); double d = n.Dot(m.Nor(i) + m.Nor(i + 1) + m.Nor(i + 2)); if (d > 0) w[0]++; else if (d < 0) w[1]++; } }
    static partial void JewelReport()
    {
        if (pieces.Count == 0) return; Console.WriteLine($"\nfront: {frontMs / fronts:0.00} ms on average ({fronts} maps)\npiece                              triangles   ms C#   ms browser code"); foreach (var p in pieces) Console.WriteLine($"{p.Key,-36} {p.Value[0],7} {p.Value[1] / p.Value[2],7:0.00} {p.Value[3] / p.Value[2],9:0.00}"); foreach (var w in wind) Console.WriteLine($"{w.Key}: triangles facing with their normals {w.Value[0]}, against {w.Value[1]}");
    }
}
