using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Everlife.Core;
using Everlife.Game;
using Everlife.Geometry;

/// <summary>Repeats the taps recorded by ui.mjs and compares the screen, the state of the game, the sounds and the number of random numbers after every step.</summary>
static class UiCheck
{
#pragma warning disable 649
    public sealed class Op { public string n; public List<string> a; }
    public sealed class Out { public double ui, st; public string info, sounds, kids; public int calls, hits; }
    public sealed class Run1 { public List<List<string>> slots; public double clock, uid, seed, w, h; public List<Op> ops; public List<Out> @out; }
    public sealed class Doc { public List<Run1> l; }
#pragma warning restore 649

    /// <summary>Like the drawn figures: a person can be found from the frame after they appeared until the frame after they left. Bubbles are a hair higher (on both sides), so that no place falls exactly on half a pixel.</summary>
    sealed class Seen : BoxWorld
    {
        readonly HashSet<string> ids = new HashSet<string>(); GameSession own; public override void Open(GameSession g) { base.Open(g); own = g; ids.Clear(); } public override void Update(double dt, double speed) { ids.Clear(); foreach (var s in g.Engine.Present) ids.Add(s.id); }
        public override bool PersonAt(string id, out V3 feet) { feet = default; var s = ids.Contains(id) ? own.State.sims[id] : null; if (s == null) return false; Lots.Lift(own.Lot, s.position.z, out double y, out double z, out _); feet = new V3(s.position.x, y + (s.position.h ?? 0), z); return true; } public override bool BubbleAt(string id, out V3 p) { bool ok = base.PersonAt(id, out p); p.y += 1.95001; return ok; }
    }
    static string Num(double v) { double r = Js.Round(v * 1000) / 1000; return r == 0 ? "0" : r.ToString("R", CultureInfo.InvariantCulture); }
    static string Hidden(CameraRig c, string n) => Num((double)typeof(CameraRig).GetField(n, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(c));
    static string B(bool v) => v ? "true" : "false";
    static string Svg(PlanDrawing p)
    {
        string C(double v) => Kit.N(v); var s = new StringBuilder("<svg viewBox=\"0 0 " + C(p.w) + " " + C(p.d) + "\" aria-hidden=\"true\"><rect width=\"" + C(p.w) + "\" height=\"" + C(p.d) + "\" fill=\"" + p.ground + "\"/>");
        foreach (var r in p.rects) if (r.r * 2 == r.w) s.Append("<circle cx=\"" + C(r.x + r.r) + "\" cy=\"" + C(r.y + r.r) + "\" r=\"" + C(r.r) + "\" fill=\"" + r.color + "\"/>"); else if (r.edge) s.Append("<rect x=\"" + C(r.x) + "\" y=\"" + C(r.y) + "\" width=\"0.8\" height=\"0.8\" rx=\".15\" fill=\"" + r.color + "\" stroke=\"#0003\" stroke-width=\".05\"/>"); else s.Append("<rect x=\"" + C(r.x) + "\" y=\"" + C(r.y) + "\" width=\"1.02\" height=\"1.02\" fill=\"" + r.color + "\"/>");
        foreach (var l in p.lines) s.Append("<line x1=\"" + C(l.x1) + "\" y1=\"" + C(l.y1) + "\" x2=\"" + C(l.x2) + "\" y2=\"" + C(l.y2) + "\" stroke=\"" + l.color + "\" stroke-width=\"" + C(l.width) + "\" stroke-linecap=\"round\"/>"); return s.Append("</svg>").ToString();
    }
    static string PicKey(Picture p) => p.Kind == Picture.Object ? p.Kind + ":" + p.Id : p.Key;
    static void Text(Ui u, List<string> o, List<Ui> hits)
    {
        if (u.Kind == UiKind.Text) { if (u.Text != "") o.Add("\"" + u.Text + "\""); return; } if (u.Hidden) { o.Add("x " + u.Tag); return; } string label = u.Label ?? "";
        switch (u.Kind)
        {
            case UiKind.Icon: o.Add("ic " + u.Icon + " " + u.Size); if (!Icons.Shape.Has(u.Icon)) throw new Exception("no icon " + u.Icon); return; case UiKind.Badge: o.Add("badge " + u.Icon + " " + u.Size + " " + u.Color); return; case UiKind.Plan: o.Add("plan " + Svg(u.Plan)); return; case UiKind.Picture: o.Add("img " + PicKey(u.Picture)); return;
            case UiKind.Bar: o.Add("bar " + Num(u.Number) + " " + u.Color); return; case UiKind.Slider: hits.Add(u); o.Add(string.Join("|", "slider", label, Num(u.Number), Kit.N(u.Min), Kit.N(u.Max), Kit.N(u.Step), u.ValueText)); return; case UiKind.Toggle: hits.Add(u); o.Add(string.Join("|", "toggle", label, u.Note ?? "", B(u.On))); return;
            case UiKind.AnyColor: hits.Add(u); o.Add(string.Join("|", "any", u.Value, u.Title, label)); return; case UiKind.Input: hits.Add(u); o.Add(string.Join("|", "input", u.Value, u.MaxLength, u.Placeholder, label)); return; case UiKind.Area: if (!u.ReadOnly) hits.Add(u); o.Add(string.Join("|", "area", u.ReadOnly ? B(u.Value != "") : u.Value, u.Rows, B(u.ReadOnly), u.Placeholder, label)); return;
            case UiKind.Select: hits.Add(u); o.Add(string.Join("|", new[] { "select", u.Value }.Concat(u.Options.Select(x => x.value + "=" + x.name)))); return;
        }
        bool b = u.Kind == UiKind.Button; if ((b && !u.Off && u.Click != null) || (!b && u.Click != null)) hits.Add(u); string at = u.Style == "pop" ? Num(u.X) + "," + Num(u.Y) : u.Style == "bubble" ? Num(u.X) + "," + Num(u.Y) + "," + Num(u.Number) : "";
        o.Add((b ? "[" : "<") + u.Tag + "." + string.Join(" ", u.Style.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries).Where(c => c != "on")) + "|" + (u.On || u.Style.EndsWith(" on") ? "on" : "") + "|" + (u.Off ? "off" : "") + "|" + label + "|" + (u.Title ?? "") + "|" + (u.Color ?? "") + "|" + (u.Note ?? "") + "|" + at); foreach (var k in u.Kids) Text(k, o, hits); o.Add(b ? "]" : ">");
    }
    /// <summary>The whole saved state with sorted keys and without empty values.</summary>
    static string Plain(object v)
    {
        switch (v)
        {
            case null: return ""; case bool b: return b ? "T" : ""; case string s: return s; case double d: { double r = Js.Round(d * 1e5); return r == 0 ? "" : r.ToString("F0", CultureInfo.InvariantCulture); }
            case Map<object> m: return "{" + string.Join(",", m.Where(q => q.Key != "fineSet").OrderBy(q => q.Key, StringComparer.Ordinal).Select(q => new { q.Key, t = Plain(q.Value) }).Where(q => q.t != "" && q.t != "{}" && q.t != "[]").Select(q => q.Key + ":" + q.t)) + "}"; case System.Collections.IEnumerable l: return "[" + string.Join(",", l.Cast<object>().Select(Plain)) + "]"; default: return Plain(Convert.ToDouble(v, CultureInfo.InvariantCulture));
        }
    }
    public static int Run(string file)
    {
        var runs = Json.Read<Doc>("{\"l\":" + File.ReadAllText(file) + "}").l; int bad = 0, steps = 0, menus = 0; var full = (Environment.GetEnvironmentVariable("FULL") ?? "-1:-1").Split(':').Select(int.Parse).ToArray(); long numbers = 0;
        for (int run = 0; run < runs.Count; run++)
        {
            var R = runs[run]; if (R == null) continue; Js.NowMs = () => (long)R.clock; Js.ResetUid(); Js.Random = () => 0; for (int i = 0; i < R.uid + 1; i++) Js.Uid(); var rnd = Js.Rng((uint)R.seed); int calls = 0; Js.Random = () => { calls++; return rnd(); };
            var store = new MemoryStore(); foreach (var s in R.slots) store.Write(s[0], s[1]); var g = new GameSession(new Seen(), store); var sounds = new List<string>(); g.OnSound = sounds.Add; var app = new App(g) { Measure = u => (300, 200) }; app.Resize(R.w, R.h, false); var hits = new List<Ui>(); int left = 12;
            for (int n = 0; n < R.ops.Count && left > 0; n++)
            {
                var op = R.ops[n]; var a = op.a; double D(int i) => double.Parse(a[i], CultureInfo.InvariantCulture); string err = null;
                try
                {
                    switch (op.n)
                    {
                        case "": break; case "tap": hits[(int)D(0)].Tap(); break;
                        case "set": { var u = hits[(int)D(0)]; if (u.Kind == UiKind.Slider) u.Slide(D(1)); else if (u.Kind == UiKind.Toggle) u.Switch(a[1] == "true"); else u.Enter(a[1]); break; }
                        case "object": g.OnTapObject(g.Lot.objects[a[0]], D(1), D(2)); break; case "sim": g.OnTapSim(g.State.sims[a[0]], a[1] == "true"); break; case "ground": g.OnTapGround(D(0), D(1), D(2), D(3)); break; case "key": g.OnKey(a[0]); break; case "tick": app.Tick(D(0) / 1000); break;
                        case "run": for (int i = 0; i < D(0) * 4; i++) g.Engine.Step(0.25); break; case "sampler": g.Sampler(new Sample { color = a[0], from = "x" }); break; case "baby": g.Engine.OnBaby(g.State.sims[a[0]]); break; case "church": g.Engine.OnChurch(g.State.sims[a[0]], g.State.sims[a[1]]); break; case "mail": g.OnMail(); break;
                        case "put": g.Lot.objects[a[0]] = new PlacedObject { id = a[0], defId = a[1], x = D(2), z = D(3), rot = 0, colors = new List<string>(Db.Obj[a[1]].colors) }; break; case "needs": { var q = g.State.sims[a[0]].needs; foreach (var F in q.GetType().GetFields()) if (F.FieldType == typeof(double)) F.SetValue(q, D(1)); break; }
                        case "money": g.State.money = D(0); break; case "walls": app.CycleWalls(); break; case "hud": g.OnHud(); break; case "change": g.OnChange(); break; case "mode": app.SetMode(a[0]); break; default: throw new Exception("step " + op.n);
                    }
                }
                catch (Exception e) { err = e.ToString(); }
                var o = new List<string>(); hits.Clear(); foreach (var k in app.Root.Kids) Text(k, o, hits); var st = g.Studio; var want = R.@out[n]; string T = string.Join("\n", o), state = ""; if (g.Engine != null) { double t = g.State.lastRealTime; g.State.lastRealTime = 0; state = Plain(Json.Parse(Json.Write(g.State))); g.State.lastRealTime = t; }
                string info = string.Join("|", g.Mode, g.Tool ?? "", g.Selected ?? "", B(g.Paused), B(g.Following), B(g.Boost), B(g.InStudio), g.WallMode, g.Level, B(g.Outside), B(g.Eye), g.LevelCount, g.UndoCount, g.RedoCount, B(g.Ghost != null), B(g.Sampler != null), string.Join("+", g.Clip), Num(g.Camera.Lift), Num(g.Camera.Side), Num(st.InsetLeft), Num(st.InsetBottom), Num(st.Yaw), B(st.ViewUnder), B(st.ViewBald), B(st.ForceUnder), B(st.SculptOn), st.Part, B(g.SoundOn), Num(g.Camera.Target.x), Num(g.Camera.Target.y), Num(g.Camera.Target.z), Num(g.Camera.Yaw), Num(g.Camera.Pitch), Num(g.Camera.Dist), Hidden(g.Camera, "liftNow"), Hidden(g.Camera, "sideNow")), snd = string.Join(",", sounds); sounds.Clear();
                if (full[0] == run && full[1] == n) File.WriteAllText(file + ".full.cs.txt", T + "\n" + info + "\n" + snd + "\n" + calls + "\n" + state.Replace(",", "\n"));
                var diff = new List<string>(); if (err != null) diff.Add("error " + err); if (Js.HashStr(T) != want.ui) diff.Add("screen (" + string.Join(",", app.Root.Kids.Select(k => k.Style)) + ")"); if (info != want.info) diff.Add("info\n   C#       " + info + "\n   original " + want.info); if (Js.HashStr(state) != want.st && g.Engine != null) diff.Add("state"); if (snd != want.sounds) diff.Add("sounds " + snd + " / " + want.sounds); if (calls != want.calls) diff.Add("random numbers " + calls + " / " + want.calls); if (hits.Count != want.hits) diff.Add("things to tap " + hits.Count + " / " + want.hits);
                steps++; numbers = Math.Max(numbers, calls); if (o.Any(l => l.StartsWith("<div.pop"))) menus++; if (diff.Count > 0) { bad++; left--; Console.WriteLine("run " + run + " step " + n + " " + op.n + "(" + string.Join(", ", a.Select(x => x.Length > 40 ? x.Substring(0, 40) : x)) + "): " + string.Join("; ", diff)); if (hits.Count != want.hits) { Console.WriteLine("   run stopped"); break; } }
            }
        }
        Console.WriteLine("interface: " + runs.Count + " runs, " + steps + " steps, " + menus + " with a small menu open, " + bad + " steps differ"); return bad;
    }
}
