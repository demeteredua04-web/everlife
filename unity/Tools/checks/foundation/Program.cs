using System; using System.IO; using System.Linq; using Everlife.Core; using Everlife.People; using Everlife.Geometry;
static class Program { static void Main(string[] a) {
  Db.Load(File.ReadAllText(a[0])); Console.WriteLine("actions " + Db.Action.Count + ", objects " + Db.Obj.Count + ", houses " + Db.T.HOUSES.Count);
  foreach (var h in Db.T.HOUSES) { var l = h.Make(); var r = Lots.FindRooms(l); var n = new Nav(l); Console.WriteLine(h.id + ": " + l.objects.Count + " objects, " + r.count + " rooms, reachable " + Nav.Usable(l).Count + ", value " + Lots.LotValue(l)); }
  PeopleData.Load(File.ReadAllBytes(a[1])); var m = PeopleData.Meta; Console.WriteLine("people: N " + m.N + ", arrays " + m.arr.Count + ", joints " + m.joints.Count + " (" + string.Join(",", m.joints["head"].Take(3)) + "), garments " + m.garments.Count + ", extra " + m.extra.Count + ", base[0..2] " + string.Join(",", PeopleData.I16("base").Take(3)));
  var g = m.garments.First().Value.First().Value[0]; Console.WriteLine(g.k + " " + g.tex + " " + string.Join("|", g.sc.Select(x => x == null ? "null" : string.Join(",", x))));
  var s = Create.NewSim("female", "felnott"); Console.WriteLine(s.FullName + " " + s.appearance.hair.style + " outfits " + s.appearance.outfits.Count);
} }
