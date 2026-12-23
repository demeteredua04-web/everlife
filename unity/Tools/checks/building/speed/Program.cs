// Times rebuilding, counts meshes, and checks that the per-frame update makes no garbage:  speed.exe <everlife-data.json>
using System; using System.Collections.Generic; using System.Diagnostics; using System.IO; using System.Linq; using Everlife.Building; using Everlife.Core; using Everlife.Geometry;
static class Program
{
    static void Time(string what, int n, Action f) { f(); f(); var w = Stopwatch.StartNew(); for (int i = 0; i < n; i++) f(); Console.WriteLine($"  {what,-14} {w.Elapsed.TotalMilliseconds / n:0.00} ms"); }
    static string Size(IEnumerable<Piece> l) { var p = l.ToList(); return p.Count + " meshes, " + p.Sum(x => x.mesh.VertexCount) + " vertices, " + p.Sum(x => x.mesh.TriangleCount) + " triangles"; }
    static void Main(string[] a)
    {
        Db.Load(File.ReadAllText(a[0])); AppDomain.MonitoringIsEnabled = true;
        foreach (var l in Db.T.HOUSES.Select(h => h.Make()).Concat(Db.T.CHURCHES.Select(c => c.Make())))
        {
            var v = new LotView(l); Console.WriteLine(l.name + " (" + l.walls.Count + " wall pieces, " + v.doors.Count + " doors): walls " + Size(v.walls.SelectMany(x => x.pieces)) + "; doors " + Size(v.doors.SelectMany(d => d.leaves).SelectMany(f => f.pieces)) + "; floors " + Size(v.floors.SelectMany(x => x.pieces)) + "; roofs " + Size(v.roofs.SelectMany(x => x.pieces)) + "; grass " + v.grass.count);
            Time("ground", 20, () => LotMesh.Ground(l)); Time("grass", 20, () => LotMesh.Grass(l, v.rooms, 1)); Time("floors", 50, () => LotMesh.Floors(l, v.rooms)); Time("walls", 50, () => LotMesh.Walls(l, v.rooms, v.Walling)); Time("doors", 50, () => LotMesh.Doors(l, v.rooms, v.Walling)); Time("roofs", 20, () => LotMesh.Roofs(l, v.rooms));
            var people = new List<P2> { new P2(5, 5), new P2(9.5, 8), new P2(12, 7) }; var shift = new Dictionary<string, P2>(); for (int i = 0; i < 100; i++) { v.Update(0.016, 0.5, people); v.Nudge(shift); }
            long b0 = AppDomain.CurrentDomain.MonitoringTotalAllocatedMemorySize; for (int i = 0; i < 200000; i++) { people[0] = new P2(5 + i % 9, 5); v.Update(0.016, 0.5, people); v.Nudge(shift); } Console.WriteLine("  200000 frames without a turn: " + (AppDomain.CurrentDomain.MonitoringTotalAllocatedMemorySize - b0) + " bytes of garbage");
        }
    }
}
