using System; using System.Collections.Generic; using System.IO; using System.Linq; using Everlife.Core; using static Tree;

/// <summary>Reads save codes of the original (today's and older versions), compares, and writes them again for the original to open.</summary>
static class SaveTest
{
    public static bool Run(string dir)
    {
        var t = M(Json.Parse(File.ReadAllText(dir + "/saves.json"))); var ren = M(t["renamed"]); var g = new Group("today's saves"); var old = new Group("older saves"); var again = new Group("written and read again by C#"); var looks = new Group("names of clothes and hair"); int kept = 0; bool Order(string p) => p == "st.sims" || p.EndsWith(".objects") || p.EndsWith(".walls") || p.EndsWith(".relationships") || p.EndsWith(".morphs") || p.EndsWith(".outfits");
        foreach (var r in L(t["list"]))
        {
            var q = M(r); string name = S(q["name"]); var h = name.Contains("-v") ? old : g; h.Try(() => name, () =>
            {
                Static.Seed((uint)D(q["seed"]), I(q["uid0"])); var st = Saves.FromCode(S(q["code"])); h.Same(I(q["calls"]), Static.Calls, () => name + " random numbers"); var tree = M(Tree.Of(st)); var want = M(q["tree"]); int from = (int)((M(q["raw"])["saveVersion"] as double?) ?? 1);
                // the one intended difference: in a save of today's version, names that still exist are not changed
                foreach (var p in M(want["sims"]))
                {
                    var a = M(M(p.Value)["appearance"]); var b = M(M(M(tree["sims"])[p.Key])["appearance"]); var raw = M(M(M(M(q["raw"])["sims"])[p.Key])["appearance"]); bool priest = from < 6 && p.Key.StartsWith("atya_");
                    void Name(string where, Map<object> x, Map<object> y, string f, string was) { string u = S(x[f]), v = S(y[f]); if (u != v && !priest && from >= Create.SaveVersion && v == was && ren[was] != null && S(ren[was]) == u && (Db.Cloth[was] != null || Db.Hair[was] != null)) { kept++; y[f] = u; if (y.Has("colors")) { y["colors"] = x["colors"]; } } else looks.Same(u, v, () => name + " " + p.Key + " " + where); }
                    Name("hair", M(a["hair"]), M(b["hair"]), "style", S(M(raw["hair"])["style"])); foreach (var o in M(a["outfits"])) { var x = L(M(o.Value)["items"]); var y = L(M(M(b["outfits"])[o.Key])["items"]); var z = M(raw["outfits"])[o.Key] == null ? null : L(M(M(raw["outfits"])[o.Key])["items"]); looks.Same(x.Count, y.Count, () => name + " " + p.Key + " number of " + o.Key); for (int i = 0; i < Math.Min(x.Count, y.Count); i++) Name(o.Key + " " + i, M(x[i]), M(y[i]), "id", z != null && i < z.Count ? S(M(z[i])["id"]) : ""); }
                }
                h.Same(null, Tree.Diff(want, tree, "st", 1e-12, null, Order), () => name);
                string code = Saves.ToCode(st); File.WriteAllText(dir + "/" + name + ".cs.txt", code); st = Saves.FromCode(code); again.Same(null, Tree.Diff(Tree.Of(st), Tree.Of(Saves.FromCode(Saves.ToCode(st))), "st", 0, null, Order), () => name);
            });
        }
        g = new Group("broken codes are refused"); foreach (var r in L(t["bad"])) { var q = L(r); bool no = false; try { Saves.FromCode(S(q[0])); } catch (Exception) { no = true; } g.Same(q[1], no, () => "\"" + S(q[0]) + "\""); }
        bool ok = Group.Report("save codes made by the original, read by C#"); Console.WriteLine("  note  intended difference: " + kept + " clothes or hair names in today's saves kept by C#, renamed by the original (Saves.FixLooks)"); return ok;
    }
}
