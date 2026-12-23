using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Everlife.Core;
using Everlife.Game;
using Everlife.Geometry;

/// <summary>Replays build.mjs on GameSession and compares lot, money, messages, sounds, helper shapes and ghost after every step.</summary>
static class BuildCheck
{
    sealed class Op { public string n; public List<string> a; }
    sealed class Out { public double money, lot; public string msgs, sounds, heard, marks, ghost, brush, people, see; }
    sealed class Run_ { public string start, end; public double seed, uid; public List<Op> ops; public List<Out> @out; }
    static string F(double v) => ((long)Js.Round(v * 1e6)).ToString(CultureInfo.InvariantCulture); static string B(bool b) => b ? "true" : "false"; static string P(V3 p) => F(p.x) + "," + F(p.y) + "," + F(p.z);
    public static string LotText(Lot l)
    {
        string roof = l.roof == null ? "" : string.Join(",", l.roof.kind, l.roof.pattern, l.roof.color, F(l.roof.pitch), B(l.roof.turn));
        return string.Join("\n", Lots.Levels(l).ToString(), roof, string.Join(",", l.tiles.Select(t => t == null ? "-" : t.pattern + t.color)), string.Join(";", l.walls.Select(p => string.Join(",", p.Key, p.Value.kind, p.Value.variant, p.Value.colorA, p.Value.colorB, p.Value.patternA, p.Value.patternB, p.Value.color, p.Value.color2))),
            string.Join(";", l.objects.Select(p => { var o = p.Value; return string.Join(",", p.Key, o.id, o.defId, F(o.x), F(o.z), o.rot, string.Join("+", o.colors), o.on, F(o.y)); })));
    }
    static string Ghost(GameSession g)
    {
        var G = g.Ghost; if (G == null) return ""; var v = g.GhostView; return string.Join("|", G.defId, F(G.x), F(G.z), G.rot, string.Join("+", G.colors), G.moving, G.on, F(G.y), B(G.ok), G.why, F(v.pos.x), F(v.pos.y), F(v.pos.z), F(v.rotY), v.color.Substring(1), F(v.plate.x), F(v.plate.y), F(v.plate.z), F(v.plateW), F(v.plateH), v.parts.Count + (v.arrow ? 1 : 0));
    }
    public static int Run(string file)
    {
        var runs = Json.Read<List<Run_>>(File.ReadAllText(file)); var g = new GameSession(); g.Camera.Resize(1280, 720); var msgs = new List<string>(); var heard = new List<string>(); var sounds = new List<string>(); int bad = 0, steps = 0, messages = 0;
        g.OnMsg = msgs.Add; g.OnSound = sounds.Add; g.OnTapObject = (o, x, y) => heard.Add("targy " + o.id); g.OnTapGround = (x, z, a, b) => heard.Add("fold " + Js.Round(x * 1e4) + " " + Js.Round(z * 1e4)); g.OnTapSim = (s, h) => heard.Add("ember " + s.id + " " + B(h)); g.OnLevel = () => heard.Add("szint"); g.OnChange = () => heard.Add("valtozas"); g.OnKey = k => heard.Add("gomb " + k);
        long now = 1750000000000; Js.NowMs = () => now; int no = 0;
        foreach (var run in runs)
        {
            Js.ResetUid(); Js.Random = () => 0; for (int i = 0; i <= run.uid; i++) Js.Uid(); g.Load(Json.Read<GameState>(run.start), "r" + no); Js.Random = () => 0.37; msgs.Clear(); heard.Clear(); sounds.Clear(); int wrong = 0;
            for (int i = 0; i < run.ops.Count; i++)
            {
                var op = run.ops[i]; var a = op.a; string S(int k) => k < a.Count && a[k] != "null" ? a[k] : null; double N(int k) => S(k) == null ? 0 : double.Parse(a[k], NumberStyles.Float, CultureInfo.InvariantCulture); bool T(int k) => S(k) == "true"; int Id(int k) => S(k) == null ? 1 : (int)N(k);
                switch (op.n)
                {
                    case "mode": g.SetMode(S(0)); break; case "tool": g.SetTool(S(0)); break; case "level": g.SetLevel((int)N(0), T(1)); break; case "walls": g.SetWalls(S(0)); break; case "floor": g.Brush.floor = new TileSurface { pattern = S(0), color = S(1) }; break; case "wall": g.Brush.wall = new TileSurface { pattern = S(0), color = S(1) }; break; case "room": g.Brush.room = T(0); break;
                    case "opening": { var o = g.Brush.Opening(S(0)); o.variant = S(1); o.color = S(2); o.color2 = S(3); break; }
                    case "down": g.PointerDown(Id(5), N(0), N(1), (int)N(2), !T(3), false, T(4)); break; case "move": g.PointerMove(Id(3), N(0), N(1), !T(2)); break; case "up": g.PointerUp(Id(3)); break; case "lost": g.PointerUp(Id(0), true); break; case "leave": g.PointerLeave(); break; case "wheel": g.Wheel(0, N(0), false, T(1), 0); break;
                    case "key": g.KeyDown(S(0), T(1), T(2)); break; case "keyup": g.KeyUp(S(0)); break; case "focus": g.Camera.Focus(N(0), N(1), N(2), N(3)); g.Camera.Snap(); break; case "yaw": g.Camera.Turn(N(0)); break; case "tick": g.Tick(N(0) / 1000); break;
                    case "ghost": g.StartGhost(S(0)); break; case "cancel": g.CancelGhost(); break; case "recolor": g.RecolorGhost((int)N(0), S(1)); break; case "paintThing": g.Recolor(g.Lot.objects[S(0)], (int)N(1), S(2)); break; case "sell": g.Sell(g.Lot.objects[S(0)]); break; case "take": { var o = g.Lot.objects[S(0)]; g.StartGhost(o.defId, o.colors.ToList(), o); break; }
                    case "addLevel": g.AddLevel(T(0)); break; case "dropLevel": g.DropLevel(); break; case "roof": g.SetRoof(r => { r.kind = S(0); r.pattern = S(1); r.color = S(2); r.pitch = N(3); r.turn = T(4); }); break; case "undo": g.Undo(); break; case "redo": g.Redo(); break; case "money": g.State.money = N(0); break; default: throw new Exception(op.n);
                }
                var w = run.@out[i]; steps++; if (Environment.GetEnvironmentVariable("FULL") == no + ":" + i) File.WriteAllText(file + ".lot.cs.txt", LotText(g.Lot)); if (w.msgs != "") messages += w.msgs.Split('\n').Length; var br = g.Brush; string first = null;
                void Same(string what, string mine, string theirs) { if (mine == theirs) return; if (first == null) first = what; if (wrong < 3) Console.WriteLine("run " + no + " step " + i + " " + op.n + "(" + string.Join(", ", a) + ") " + what + "\n   C#       " + Cut(mine) + "\n   original " + Cut(theirs)); }
                Same("money", F(g.State.money), ((long)w.money).ToString()); Same("lot", Js.HashStr(LotText(g.Lot)).ToString(), ((long)w.lot).ToString()); Same("messages", string.Join("\n", msgs), w.msgs); Same("sounds", string.Join(",", sounds), w.sounds); Same("events", string.Join("\n", heard), w.heard);
                Same("marks", string.Join(";", g.Marks.Select(m => string.Join(",", m.kind, P(m.pos), P(m.size), m.color == "#fff" ? "ffffff" : m.color.Substring(1).ToLowerInvariant(), F(m.opacity), m.order))), w.marks); Same("ghost", Ghost(g), w.ghost);
                Same("brush", string.Join("|", br.floor.pattern, br.floor.color, br.wall.pattern, br.wall.color, B(br.room), br.door.variant, br.door.color, br.door.color2, br.window.variant, br.window.color, br.window.color2, string.Join("+", g.Clip)), w.brush); Same("people", string.Join(";", g.Engine.Members.Select(s => F(s.position.x) + "," + F(s.position.z) + "," + s.queue.Count)), w.people);
                Same("state", string.Join("|", g.Mode, g.Tool, g.Level, B(g.Outside), g.Picked, B(g.Sampler != null), g.UndoCount, g.RedoCount, F(g.Camera.Target.x), F(g.Camera.Dist), g.State.settings.quality, g.Cursor), w.see);
                msgs.Clear(); heard.Clear(); sounds.Clear(); if (first != null) { bad++; wrong++; }
            }
            if (LotText(g.Lot) != run.end) Console.WriteLine("run " + no + ": the final lot differs"); no++;
        }
        Console.WriteLine("building: " + runs.Count + " runs, " + steps + " steps, " + messages + " messages, " + bad + " steps differ"); return bad;
    }
    static string Cut(string s) => s.Length > 400 ? s.Substring(0, 400) + "…" : s;
}
