using System; using System.Collections; using System.Collections.Generic; using System.Diagnostics; using System.IO; using System.IO.Compression; using System.Linq; using System.Reflection; using Everlife.Core; using static Tree;

/// <summary>Plays a recorded story again with the C# engine and stops at the first thing that is not the same.</summary>
sealed class Replay
{
    readonly Map<object> rec; readonly string name; Engine e; int n, cmp, renamed; readonly List<object[]> events = new List<object[]>(); readonly Map<object> cb = new Map<object>(); readonly double tol;
    public string Diff; public int At; public double Seconds; readonly List<string> past = new List<string>();
    public static string NameOf(string file) => Path.GetFileName(file).Replace(".json.gz", "");
    GameState St => e.st;
    Replay(string file, double tol) { this.tol = tol; name = NameOf(file); using var z = new StreamReader(new GZipStream(File.OpenRead(file), CompressionMode.Decompress)); rec = M(Json.Parse(z.ReadToEnd())); }

    /// <summary>Returns true when everything is the same.</summary>
    public static bool Run(string file, out int at, double tol = 1e-6, bool tell = true)
    {
        var r = new Replay(file, tol); var w = Stopwatch.StartNew(); try { r.All(); } catch (Exception x) { r.Diff = "C# stopped with " + x.GetType().Name + ": " + x.Message + "\n" + string.Join("\n", (x.StackTrace ?? "").Split('\n').Take(7)); r.At = r.n; } r.Seconds = w.Elapsed.TotalSeconds; at = r.At;
        if (tell)
        {
            var g = r.e?.st.time; if (r.Diff == null) Console.WriteLine("  ok    " + r.name + ": " + r.n + " steps, " + r.cmp + " snapshots, " + r.events.Count + " messages, " + Static.Calls + " random numbers, to day " + g.day + ", " + r.Seconds.ToString("0.0") + " s" + (r.renamed > 0 ? "; " + r.renamed + " clothes renamed only by the original on loading (intended)" : ""));
            else { Console.WriteLine("  DIFF  " + r.name + ": step " + r.At + (g != null ? ", day " + g.day + " " + Clock.Text(g.minute) + " (" + Show(g.minute) + ")" : "") + "\n          " + r.Diff.Replace("\n", "\n          ")); foreach (var p in r.past.Skip(Math.Max(0, r.past.Count - 6))) Console.WriteLine("            before: " + p); }
        }
        return r.Diff == null;
    }
    void Open(GameState st)
    {
        e = new Engine(st); void Count(string k) => cb[k] = (cb[k] is double d ? d : 0) + 1;
        e.OnEvent = v => events.Add(new object[] { n, v.text, v.kind, v.simId }); e.OnBaby = s => Count("baby"); e.OnChange = () => Count("change"); e.OnLights = () => Count("lights"); e.OnTravel = () => Count("travel"); e.OnMail = () => Count("mail"); e.OnChurch = (a, b) => Count("church");
    }
    bool Bad(string s) { if (s == null) return false; Diff = s; At = n; return true; }
    void All()
    {
        var want = L(rec["events"]); int seen = 0; Static.Seed((uint)D(rec["seed"]), I(rec["uid0"])); Open(Json.Read<GameState>(S(rec["start"])));
        bool Events()
        {
            for (; seen < events.Count || (seen < want.Count && I(L(want[seen])[0]) < n); seen++)
            {
                var a = seen < want.Count ? L(want[seen]) : null; var b = seen < events.Count ? events[seen] : null; string A = a == null ? "nothing" : "step " + Show(a[0]) + " " + S(a[1]) + " [" + S(a[2]) + " " + S(a[3]) + "]", B = b == null ? "nothing" : "step " + b[0] + " " + b[1] + " [" + b[2] + " " + b[3] + "]"; if (A != B && Bad("message " + seen + ": original " + A + ", C# " + B)) return true; past.Add(B);
            }
            return false;
        }
        foreach (var row in L(rec["line"]))
        {
            var q = L(row);
            switch (S(q[0]))
            {
                case "s":
                    { double dt = D(q[1]); foreach (var c in L(q[2])) { int c0 = Static.Calls; e.Step(dt); n++; if (Events()) return; if (Static.Calls - c0 != I(c) && Bad("random numbers used in this step: original " + I(c) + ", C# " + (Static.Calls - c0))) return; } break; }
                case "o":
                    { var o = M(q[1]); { var t = Json.Write(o); past.Add("step " + n + " order " + (t.Length > 300 ? t.Substring(0, 300) + "…" : t)); } var r = Act(o); if (Events()) return; if (Bad(Tree.Diff(o["r"], r, "result of " + S(o["op"]), tol, null, null)) || (Static.Calls < 0)) return; break; }
                case "c": { cmp++; var s = M(q[1]); if (Bad(Tree.Diff(s, Snapshot(s.Has("settings")), "state", tol, null, p => p == "state.rel" || p == "state.sims"))) return; break; }
            }
        }
        n++; Events(); n--;
    }
    static bool Truthy(object o) => !(o == null || (o is double d && d == 0) || (o is bool b && !b) || (o is string s && s == "") || (o is IList l && l.Count == 0) || (o is Map<object> m && !m.Values.Any(Truthy)));
    Map<object> Snapshot(bool full)
    {
        var st = St; var sims = new Map<object>(); var doing = new Map<object>();
        foreach (var s in st.sims.Values) if (full || e.IsMember(s) || s.location != "away") { var look = s.appearance; if (!full) s.appearance = null; sims[s.id] = Tree.Of(s); s.appearance = look; doing[s.id] = e.Describe(s); }
        var lots = new Map<object>(); foreach (var p in st.lots) { var ob = new Map<object>(); foreach (var o in p.Value.objects.Values) { var t = Tree.Of(o.state); if (Truthy(t)) ob[o.id] = t; } var m = new Map<object>(); m["order"] = string.Join(" ", p.Value.objects.Keys); m["state"] = ob; m["levels"] = (double)p.Value.levels; if (full) { m["objects"] = Tree.Of(p.Value.objects); m["walls"] = (double)p.Value.walls.Count; } lots[p.Key] = m; }
        var r = new Map<object>(); var time = new Map<object>(); time["minute"] = st.time.minute; time["day"] = (double)st.time.day; r["time"] = time; r["money"] = st.money; r["nextId"] = (double)st.nextId; r["calls"] = (double)Static.Calls; r["order"] = string.Join(" ", st.sims.Keys); r["house"] = Tree.Of(e.House); r["sims"] = sims; r["rel"] = Tree.Of(st.relationships); r["visitors"] = Tree.Of(st.visitors); r["memorial"] = Tree.Of(st.memorial); r["mail"] = Tree.Of(st.mail); r["outing"] = Tree.Of(st.outing); r["lots"] = lots; r["chats"] = Tree.Of(e.chats); r["say"] = Tree.Of(e.Speech()); r["doing"] = doing; r["cb"] = cb; r["asleep"] = new List<object> { e.AnyAsleep, e.AllAsleep }; if (full) r["settings"] = Tree.Of(st.settings); return r;
    }

    // ---- the player's orders ----
    object Act(Map<object> o)
    {
        var st = St; var s = o["s"] != null ? st.sims[S(o["s"])] : null; var l = e.Lot; Mail Letter() => (st.mail ?? new List<Mail>()).Find(m => m.id == S(o["id"]));
        switch (S(o["op"]))
        {
            case "cmd": return e.Command(s, S(o["a"]), o["t"] == null ? null : Json.To<QueuedAction>(o["t"]));
            case "cancel": e.Cancel(s, S(o["q"])); return null;
            case "clear": e.ClearQueue(s); return null;
            case "goOut": return e.GoOut(S(o["c"]), L(o["ids"]).Select(S).ToList());
            case "goHome": e.GoHome(); return null;
            case "invite": return e.Invite(S(o["id"]))?.id;
            case "speed": St.time.speed = I(o["v"]); return null;
            case "career": e.SetCareer(s, S(o["c"])); return null;
            case "grow": Rules.GrowUp(s); e.Birthday(s); return null;
            case "birth": e.Birth(s); return null;
            case "add": e.AddMember(Json.To<Sim>(o["sim"]), s); return null;
            case "remove": e.RemoveMember(S(o["s"])); return null;
            case "pay": return Home.PayBill(e, Letter());
            case "gift": Home.TakeGift(e, Letter()); return null;
            case "set": Set(L(o["path"]).Select(S).ToArray(), o["v"]); return null;
            case "refresh": e.RefreshLot(); return null;
            case "put": { var p = Json.To<PlacedObject>(o["o"]); l.objects[p.id] = p; e.RefreshLot(); return null; }
            case "take": l.objects.Remove(S(o["id"])); e.RefreshLot(); return null;
            case "move": { var p = l.objects[S(o["id"])]; p.x = D(o["x"]); p.z = D(o["z"]); p.rot = I(o["rot"]); e.RefreshLot(); return null; }
            case "wall": if (o["w"] == null) l.walls.Remove(S(o["k"])); else l.walls[S(o["k"])] = Json.To<Wall>(o["w"]); e.RefreshLot(); return null;
            case "storey": { Storey.Add(l, B(o["empty"])); bool ok = false; if (!B(o["empty"])) { var p = Storey.StairSpot(l, Lots.Levels(l) - 2); if (p != null) { p.id = S(o["id"]); p.defId = "lepcso"; p.colors = Db.Obj["lepcso"].colors.ToList(); p.state = new ObjState(); l.objects[p.id] = p; ok = true; } } e.RefreshLot(); return ok; }
            case "drop": { var g = Storey.Drop(l); foreach (var i in g) l.objects.Remove(i); e.RefreshLot(); return Tree.Of(g); }
            case "skip": e.skipping = B(o["v"]); return null;
            case "code": { var t = Saves.FromCode(Saves.ToCode(st)); foreach (var x in t.sims.Values) AsOriginal(x.appearance); Open(t); return null; }
            case "ask": return Ask();
        }
        throw new Exception("unknown order " + S(o["op"]));
    }
    /// <summary>The one intended difference: on loading, the original also renames clothes and hair that exist again. Done here so that the rest can be compared.</summary>
    void AsOriginal(Appearance a)
    {
        string New(string id) { var r = Db.T.RENAMED[id]; if (r != null) renamed++; return r ?? id; } a.hair.style = New(a.hair.style);
        foreach (var o in a.outfits.Values) foreach (var i in o.items) { string id = New(i.id); if (id == i.id) continue; i.id = id; i.colors = Db.Cloth[id].colors.Select((c, k) => k < i.colors.Count ? i.colors[k] : c).ToList(); }
    }
    /// <summary>Sets one value deep inside the saved state.</summary>
    void Set(string[] path, object v)
    {
        object x = St; for (int i = 0; i < path.Length; i++)
        {
            bool last = i == path.Length - 1; string k = path[i]; if (x is IMap m) { if (last) { m.SetRaw(k, Json.To(m.ValueType, v)); return; } x = m.Raw().First(p => p.Key == k).Value; continue; }
            var f = x.GetType().GetField(k) ?? throw new Exception("no field " + k); if (last) { f.SetValue(x, Json.To(f.FieldType, v)); return; } x = f.GetValue(x);
        }
    }
    Map<object> Ask()
    {
        var av = new List<object>(); var so = new List<object>(); var sp = new List<string>(); var all = e.Lot.objects.Values.ToList(); string W(Why r) => r.ok ? "" : r.why ?? "?";
        foreach (var s in e.Present)
        {
            if (s.stage == "ujszulott") continue; var seen = new HashSet<string>();
            foreach (var o in all) { var x = e.Spare(o, s); sp.Add(x == o.id ? "" : x); sp.Add(e.FreeSlot(o, s).ToString()); sp.Add(e.FreeSlot(o, s, true).ToString()); foreach (var a in Db.Obj[o.defId].actions) { if (!Truthy(Tree.Of(o.state)) && !seen.Add(a + o.defId)) continue; av.Add(s.id + " " + a + " " + o.id + " " + W(e.Available(s, Db.Action[a], o))); } }
        }
        foreach (var a in e.Present) foreach (var b in e.Present) if (a != b) so.Add(a.id + " " + b.id + " " + string.Join(",", Db.Social.Values.Select(d => W(e.SocialAllowed(a, b, d)))));
        object Slot(PlacedObject o, int i, bool lie) { var p = e.SlotPos(o.id, i, lie); if (p == null) return null; var m = new Map<object>(); m["x"] = p.Value.x; m["y"] = p.Value.y; m["z"] = p.Value.z; m["rot"] = p.Value.rot; return m; }
        var r = new Map<object>(); r["av"] = av; r["so"] = so; r["sp"] = string.Join(",", sp); r["prog"] = St.sims.Values.Select(s => (object)e.AspirationProgress(s)).ToList(); r["occ"] = string.Concat(all.Select(o => e.Occupied(o) ? "1" : "0")); r["bath"] = e.Present.Select(s => (object)e.IsBath(s.position.x, s.position.z)).ToList(); r["slots"] = all.Select(o => (object)new List<object> { Slot(o, 0, false), Slot(o, 1, false), Slot(o, 0, true) }).ToList(); return r;
    }
}
