using System; using System.Collections.Generic; using System.Globalization; using System.Linq; using Everlife.Core;

/// <summary>Counts comparisons of one group and remembers the first differences.</summary>
sealed class Group
{
    public readonly string Name; public int N, Bad; public double Worst; readonly List<string> first = new List<string>();
    public static readonly List<Group> All = new List<Group>();
    public Group(string name) { Name = name; All.Add(this); }
    public void Same(object a, object b, Func<string> what) { N++; if (!Equals(a, b)) Fail(what() + ": original " + Tree.Show(a) + ", C# " + Tree.Show(b)); }
    public void Num(double? a, double? b, Func<string> what, double tol = 1e-9) { N++; if (a.HasValue != b.HasValue) { Fail(what() + ": original " + Tree.Show(a) + ", C# " + Tree.Show(b)); return; } if (!a.HasValue) return; double d = Math.Abs(a.Value - b.Value); if (d > Worst && d <= tol) Worst = d; if (!(d <= tol)) Fail(what() + ": original " + Tree.Show(a) + ", C# " + Tree.Show(b)); }
    public void Fail(string s) { Bad++; if (first.Count < 4) first.Add(s); }
    /// <summary>Runs one test; an exception counts as a failure instead of ending everything.</summary>
    public void Try(Func<string> what, Action a) { try { a(); } catch (Exception e) { N++; Fail(what() + ": " + e.GetType().Name + " " + e.Message + " " + e.StackTrace.Split('\n')[0].Trim()); } }
    public static bool Report(string title, bool brief = false)
    {
        Console.WriteLine("== " + title); if (brief && All.All(g => g.Bad == 0)) { Console.WriteLine("  ok    " + All.Count + " kinds of test, " + All.Sum(g => g.N) + " comparisons"); All.Clear(); return true; } foreach (var g in All) { Console.WriteLine((g.Bad == 0 ? "  ok    " : "  DIFF  ") + g.Name + ": " + g.N + " compared" + (g.Bad > 0 ? ", " + g.Bad + " different" : "") + (g.Worst > 0 ? ", largest rounding " + g.Worst.ToString("0.0e0", CultureInfo.InvariantCulture) : "")); foreach (var s in g.first) Console.WriteLine("          " + (s.Length > 900 ? s.Substring(0, 900) + "…" : s)); }
        bool ok = All.All(g => g.Bad == 0); All.Clear(); return ok;
    }
}

/// <summary>JSON trees: reading helpers and a comparison in which a missing field equals its empty value (0, false, "", null, []).</summary>
static class Tree
{
    public static Map<object> M(object o) => (Map<object>)o; public static List<object> L(object o) => (List<object>)o; public static double D(object o) => (double)o; public static int I(object o) => (int)(double)o; public static string S(object o) => (string)o; public static bool B(object o) => o is bool b ? b : o != null && (double)o != 0;
    public static double? DN(object o) => o == null ? (double?)null : (double)o; public static Cell C(object o) { var l = L(o); return new Cell(I(l[0]), I(l[1])); }
    public static object Of(object x) => Json.Parse(Json.Write(x));
    public static string Show(object o) { if (o == null) return "nothing"; if (o is double d) return d.ToString("R", CultureInfo.InvariantCulture); if (o is string s) return "\"" + s + "\""; if (o is bool b) return b ? "true" : "false"; if (o is Map<object> || o is List<object>) { var t = Json.Write(o); return t.Length > 300 ? t.Substring(0, 300) + "…" : t; } return Convert.ToString(o, CultureInfo.InvariantCulture); }
    static bool Empty(object o) => o == null || (o is double d && d == 0) || (o is bool b && !b) || (o is string s && s == "") || (o is List<object> l && l.Count == 0) || (o is Map<object> m && m.Values.All(Empty));
    /// <summary>First difference, or null. Path parts in skip are not looked at. ordered: maps whose key order matters.</summary>
    public static string Diff(object a, object b, string path, double tol, Func<string, bool> skip = null, Func<string, bool> ordered = null)
    {
        if (skip != null && skip(path)) return null;
        if (a == null || b == null) return Empty(a) && Empty(b) ? null : path + ": original " + Show(a) + ", C# " + Show(b);
        if (a is double x && b is double y) return Math.Abs(x - y) <= tol * Math.Max(1, Math.Abs(x) * 1e-3) ? null : path + ": original " + Show(a) + ", C# " + Show(b);
        if (a is Map<object> m && b is Map<object> n)
        {
            if (ordered != null && ordered(path)) { var p = m.Keys; var q = n.Keys; for (int i = 0; i < Math.Max(p.Length, q.Length); i++) { string u = i < p.Length ? p[i] : null, v = i < q.Length ? q[i] : null; if (u != v) return path + " key number " + i + " of " + p.Length + "/" + q.Length + ": original " + Show(u) + ", C# " + Show(v); } }
            foreach (var p in m) { var r = Diff(p.Value, n[p.Key], path + "." + p.Key, tol, skip, ordered); if (r != null) return r; }
            foreach (var p in n) if (!m.Has(p.Key)) { var r = Diff(null, p.Value, path + "." + p.Key, tol, skip, ordered); if (r != null) return r; } return null;
        }
        if (a is List<object> k && b is List<object> l) { for (int i = 0; i < Math.Min(k.Count, l.Count); i++) { var r = Diff(k[i], l[i], path + "[" + i + "]", tol, skip, ordered); if (r != null) return r; } return k.Count == l.Count ? null : path + " length: original " + k.Count + ", C# " + l.Count + (k.Count > l.Count ? "; missing " + Show(k[l.Count]) : "; extra " + Show(l[k.Count])); }
        if (a is bool || b is bool) return B(a) == B(b) ? null : path + ": original " + Show(a) + ", C# " + Show(b);
        return Equals(a, b) ? null : path + ": original " + Show(a) + ", C# " + Show(b);
    }
}
