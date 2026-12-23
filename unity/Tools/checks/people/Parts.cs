using System; using System.Collections.Generic; using System.Globalization; using System.IO; using System.Linq; using Everlife.Core; using Everlife.People;
// Compares Shape, Regions, Fingers and Clothes with parts.mjs. Arguments: everlife-data.json people.bin parts.bin
public sealed class Person0 { public string name, stage; public Appearance a; public double preg; } public sealed class Case0 { public string body, stage, who; public Outfit o; }
static class Program
{
    static string N6(double v) => v.ToString("F6", CultureInfo.InvariantCulture); static string J(IEnumerable<string> s, string x = "+") => string.Join(x, s);
    static string Show(Dressed o)
    {
        string W(Worn x) { var w = x as Wear; var t = x as Tight; var s = t?.sew; return J(new[] { x.id, w?.piece.k ?? "", J(x.colors), N6(x.rank), N6(w?.puff ?? t.puff), t?.tex ?? "", t?.pat ?? "", N6(t?.sheer ?? 0), w != null ? w.order.ToString() : "", w != null && w.shoe ? "1" : "0", t != null && t.trim ? "1" : "0", s != null ? J(new[] { s.fab, N6(s.ease ?? 0), N6(s.puffer), N6(s.wrinkle ?? 0), s.cut.band ?? "" }, "/") : "" }, "|"); }
        return "wears:" + J(o.wears.Select(W), ";") + "\ntights:" + J(o.tights.Select(W), ";") + "\ntrims:" + J(o.trims.Select(W), ";") + "\nskirts:" + J(o.skirts.Select(x => J(new[] { x.id, J(x.colors), N6(x.rank), x.pat ?? "" }, "|")), ";") + "\nextras:" + J(o.extras.Select(x => J(new[] { x.id, J(x.colors), x.pat ?? "", J(x.kinds) }, "|")), ";");
    }
    static int Main(string[] args)
    {
        CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture; System.Threading.Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture;
        Db.Load(File.ReadAllText(args[0])); PeopleData.Load(File.ReadAllBytes(args[1])); var D = new Diff(args[2]); var M = PeopleData.Meta; var P = Json.Read<List<Person0>>(D.Text("people")); var cases = Json.Read<List<Case0>>(D.Text("cases"));
        foreach (var r in Regions.All) D.Num("region weights", "region/" + r.id, Regions.Weights(r.id), 1e-5); D.Str("region of a point", "regionOf", string.Join(",", Enumerable.Range(0, 13380).Select(Regions.Of)));
        var rv = PeopleData.U16("b.rv"); var idx = PeopleData.U16("b.idx"); var pieces = M.extra.Values.Concat(M.hair.Values).Concat(M.garments.Values.SelectMany(g => g.Values.SelectMany(x => x))).ToDictionary(x => x.k, x => x, StringComparer.Ordinal);
        { var p = P.First(x => x.name == "alap-female-ifjuFelnott"); var s = Shaping.Shape(p.a, p.stage); Fingers.Of(s, 'L'); Fingers.Of(s, 'R'); }
        foreach (var p in P)
        {
            string k = p.name + "/"; var rec = Shaping.Recipe(p.a, p.stage, p.preg); D.Str("recipe names", k + "recipe", J(rec.Keys, ",")); D.Num("recipe weights", k + "recipeW", rec.Values.ToList(), 1e-9); var s = Shaping.Shape(p.a, p.stage, p.preg); D.Num("body points (m)", k + "P", s.P, 1e-5);
            D.Num("joints (m)", k + "J", M.joints.Keys.Concat(new[] { "hips" }).SelectMany(j => s.J[j]).ToList(), 1e-5); D.Num("height, unit", k + "size", new[] { s.height, s.ground, s.head, s.unit }, 1e-5); D.Num("body normals", k + "N", Shaping.Expand(Shaping.Normals(s.P, idx, rv), rv), 1e-4);
            foreach (char side in "LR") for (int f = 0; f < 4; f++) { var q = Fingers.RingAt(s, side, f); D.Num("ring place (m)", k + "ring" + side + f, q == null ? new double[0] : q.c.Concat(q.d).Concat(new[] { q.r }).ToArray(), 1e-4); D.Num("ring points", k + "near" + side + f, q == null ? new double[0] : q.near.Select(x => (double)x).ToArray(), 0); }
            var e = Shaping.Expression(new[] { new KeyValuePair<string, double>("x_smile", 0.8), new KeyValuePair<string, double>("x_slit", 0.3), new KeyValuePair<string, double>("x_part", 0.12) }, s.head / 0.235); D.Num("expression (m)", k + "expr", e, 1e-5); D.Num("fitted pieces (m)", k + "eye", Shaping.Fit(M.extra["szem"], s.P), 1e-5); D.Num("fitted movement (m)", k + "fog", Shaping.FitDelta(M.extra["fog"], e), 1e-5);
            foreach (var key in D.Keys.Where(x => x.StartsWith(k + "fit/", StringComparison.Ordinal)).ToList()) D.Num("fitted pieces (m)", key, Shaping.Fit(pieces[key.Substring(k.Length + 4)], s.P), 1e-5);
        }
        foreach (var q in pieces.Values) D.Same("nearest body points", "nearWear/" + q.k, Clothes.NearWear(q)); D.Same("nearest body points", "nearTight", Clothes.NearTight());
        var fb = P.First(p => p.name == "alap-female-felnott").a; var mb = P.First(p => p.name == "alap-male-felnott").a; var fines = new HashSet<string>();
        for (int i = 0; i < cases.Count; i++)
        {
            var c = cases[i]; bool f = c.body == "female"; var d = Clothes.Dress(c.who != null ? P.First(p => p.name == c.who).a : f ? fb : mb, c.o, c.stage); string k = "case" + i + "/"; D.Str("what is worn", k + "dress", Show(d)); var layers = d.wears.Cast<Worn>().Concat(d.tights).ToList();
            for (int j = 0; j < layers.Count; j++) { var x = layers[j]; D.Same("covered points", k + j + "/cover", Clothes.CoverOf(x, f)); D.Same("covered points", k + j + "/inside", Clothes.Inside(x, f)); var m = Clothes.MaskFor(x, layers, f); D.Same("masks", k + j + "/hide", m.hide); D.Same("masks", k + j + "/tuck", m.tuck); D.Same("masks", k + j + "/inner", m.inner); }
            foreach (var x in d.tights.Concat(d.trims)) { string id = x.id + "|" + f; if (!fines.Add(id)) continue; var q = Clothes.FineTight(x, f); string g = k + "fine/" + x.id; D.Num("tight mesh size", g, new double[] { q.n0, q.n }, 0); D.Same("tight mesh", g + "/idx", q.idx); D.Same("tight mesh", g + "/pos", q.pos); D.Same("tight mesh", g + "/uv", q.uv); D.Same("tight mesh", g + "/pa", q.pa); D.Same("tight mesh", g + "/pb", q.pb); D.Same("tight mesh", g + "/si", q.si); D.Same("tight mesh", g + "/sw", q.sw); D.Same("tight mesh", g + "/near", q.near); D.Num("cutting lines", g + "/cut", q.cut, 1e-5); }
        }
        D.Report(); return D.Bad == 0 ? 0 : 1;
    }
}
