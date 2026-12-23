using System; using System.IO; using System.Linq; using Everlife.Core;
/// <summary>static DIR | run DIR [name,name] | saves DIR — first argument is always the game data. Exit code 0 = everything the same.</summary>
static class Program
{
    static int Main(string[] a)
    {
        Console.OutputEncoding = new System.Text.UTF8Encoding(false); System.Threading.Thread.CurrentThread.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture; Db.Load(File.ReadAllText(a[0]));
        switch (a[1])
        {
            case "static": return Static.Run(a[2]) ? 0 : 1;
            case "saves": return SaveTest.Run(a[2]) ? 0 : 1;
            case "run":
                { int bad = 0, n = 0; var only = a.Length > 3 ? a[3].Split(',') : null; foreach (var f in Directory.GetFiles(a[2], "*.json.gz").OrderBy(File.GetCreationTimeUtc).ThenBy(x => x, StringComparer.Ordinal)) { string name = Replay.NameOf(f); if (only != null ? !only.Contains(name) : name.EndsWith(".trace")) continue; n++; if (!Replay.Run(f, out int at)) { bad++; Console.WriteLine("@ " + name + " " + at); } } Console.WriteLine(n + " stories, " + bad + " different"); return bad == 0 && n > 0 ? 0 : 1; }
        }
        return 2;
    }
}
