using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Everlife.Core
{
    /// <summary>One saved game with the facts shown in the list.</summary>
    public sealed class SaveSlot { public string slot, name; public int day, members; public double money, time; public GameState state; }

    /// <summary>Saves, including ones made by older versions and by the browser game. Where they are stored is up to the platform.</summary>
    public static class Saves
    {
        public const int MaxSlots = 5; const string Prefix = "EVERLIFE1:";
        public static SaveSlot Pack(string slot, GameState st) { var h = st.households[st.householdId]; st.lastRealTime = Js.NowMs(); return new SaveSlot { slot = slot, name = h.name, day = st.time.day, members = h.memberIds.Count, money = st.money, time = st.lastRealTime, state = st }; }
        public static string ToCode(GameState st) => Prefix + Convert.ToBase64String(Encoding.UTF8.GetBytes(Json.Write(st)));
        public static GameState FromCode(string code)
        {
            string c = (code ?? "").Trim(); if (!c.StartsWith(Prefix, StringComparison.Ordinal)) throw new FormatException("Ez nem Everlife-kód.");
            return Migrate(Json.Read<GameState>(Encoding.UTF8.GetString(Convert.FromBase64String(string.Concat(c.Substring(Prefix.Length).Where(x => !char.IsWhiteSpace(x)))))));
        }

        static readonly HashSet<string> SameScale = new HashSet<string> { "afro", "azsia", "earPoint", "browThick", "browArch" };
        /// <summary>Today's name for something from an old save. The browser game also renames things in new saves that exist again, which turned every hoodie ("kapucnis") into a coat on loading; that is fixed here on purpose.</summary>
        static string NewName(string id, int from) => from >= Create.SaveVersion && (Db.Cloth[id] != null || Db.Hair[id] != null) ? id : Db.T.RENAMED[id] ?? id;
        /// <summary>Hair and clothes that got new names or meanings since an older save.</summary>
        public static void FixLooks(Appearance a, int from = Create.SaveVersion)
        {
            if (from < 3)
            {   // the sliders are stronger since then, and the belly slider was turned round: the face and body stay the same this way
                foreach (var P in Db.T.PARTS) if (P.id != "body") foreach (var s in P.sliders) if (a.morphs[s[0]] != 0 && !SameScale.Contains(s[0])) a.morphs[s[0]] = Js.Fixed(a.morphs[s[0]] * 0.5, 3);
                if (a.morphs["belly"] != 0) a.morphs["belly"] = -a.morphs["belly"]; if (Db.T.OLD_BANGS.Contains(a.hair.style)) a.hair.bangs = "egyenes";
                foreach (var o in a.outfits.Values) { var sh = o.items.Find(i => Db.Cloth[NewName(i.id, from)]?.slot == "cipo" && i.colors.Count > 1 && i.id != "masnis"); if (sh != null && !o.items.Any(i => Db.Cloth[i.id]?.slot == "zokni")) o.items.Add(new OutfitItem { id = "bokazokni", colors = new List<string> { sh.colors[1] } }); }
            }
            a.morphs.Remove("afro"); a.morphs.Remove("azsia"); a.hair.style = NewName(a.hair.style, from); if (Db.Hair[a.hair.style] == null) a.hair.style = "klasszikus"; if (!Db.T.GLASSES.Any(g => g[0] == a.glasses.style)) a.glasses.style = "nincs";
            foreach (var o in a.outfits.Values) o.items = o.items.Select(i =>
            {
                string id = NewName(i.id, from); if (Db.Cloth[id] == null) id = "polo"; var pat = i.pat ?? (from < 4 && Db.T.PATTERNED.Contains(id) ? "mintas" : null);
                return new OutfitItem { id = id, colors = Db.Cloth[id].colors.Select((c, k) => k < i.colors.Count && i.colors[k] != null ? i.colors[k] : c).ToList(), pat = string.IsNullOrEmpty(pat) ? null : pat };
            }).ToList();
            if (a.outfits["templom"] == null) a.outfits["templom"] = Create.RandomOutfits(a.baseBody)["templom"];
        }

        /// <summary>Brings any older save up to date.</summary>
        public static GameState Migrate(GameState st)
        {
            if (st == null || st.sims == null || st.households == null || st.lots == null || st.time == null) throw new FormatException("Ez nem Everlife-mentés.");
            var d = Db.DefaultSettings(); if (st.settings == null) st.settings = d; else { var days = d.stageDays; if (st.settings.stageDays != null) foreach (var p in st.settings.stageDays) days[p.Key] = p.Value; st.settings.stageDays = days; }
            int from = st.saveVersion == 0 ? 1 : st.saveVersion; st.visitors = st.visitors ?? new List<Visitor>(); st.memorial = st.memorial ?? new List<Memorial>(); foreach (var s in st.sims.Values) if (s?.appearance != null) FixLooks(s.appearance, from);
            // things and actions that are no longer in the game are left out quietly
            foreach (var l in st.lots.Values) foreach (var p in l.objects) if (Db.Obj[p.Value.defId] == null) l.objects.Remove(p.Key);
            foreach (var s in st.sims.Values) { s.queue = (s.queue ?? new List<QueuedAction>()).Where(q => Db.Action[q.actionId] != null || Db.Social[q.actionId] != null).ToList(); if (s.seat != null && !st.lots.Values.Any(l => l.objects.Has(s.seat.objectId))) s.seat = null; }
            if (from < 5)
            {
                foreach (var h in st.households.Values) { if (h.fridge == null) { h.fridge = new List<Dish>(); if ((h.meals ?? 0) != 0) h.fridge.Add(new Dish { food = "gulyas", portions = h.meals.Value, quality = h.mealQuality ?? 3, born = Clock.AbsMinute(st.time) }); } h.meals = null; h.mealQuality = null; }
                var l = st.lots[st.households[st.householdId]?.lotId]; if (l != null && !l.objects.Values.Any(o => o.defId == "postalada")) { var f = Lots.FreeSpot(l, "postalada", Js.Floor(l.size.w * 0.4) + 1, l.size.d - 1, 6); if (f != null) { f.id = "posta1"; f.colors = Db.Obj["postalada"].colors.ToList(); f.state = new ObjState(); l.objects["posta1"] = f; } }
            }
            if (from < 6)
            {   // new churches and vestments: whoever was there carries on at home
                foreach (var s in st.sims.Values) if (Rules.IsPriest(s)) { s.appearance = Create.NewPriest(s.id, s.id == "atya_templom_ort").appearance; s.location = "away"; }
                if (st.outing != null)
                {
                    var h = st.households[st.householdId]; var l = st.lots[h.lotId]; st.lots.Remove(st.outing.lotId); st.outing = null; foreach (var v in st.visitors) if (st.sims[v.simId] != null) st.sims[v.simId].location = "away"; st.visitors = new List<Visitor>();
                    for (int i = 0; i < h.memberIds.Count; i++) { var s = st.sims[h.memberIds[i]]; if (s == null) continue; if (s.location == "away") s.location = "home"; s.queue = new List<QueuedAction>(); s.seat = null; s.path = new List<Cell>(); s.position = new Position { x = Js.Floor(l.size.w * 0.4) + 0.5 + i % 3, z = l.size.d - 1.5 - i / 3, rotY = Math.PI }; }
                }
            }
            st.saveVersion = Create.SaveVersion; return st;
        }
    }
}
