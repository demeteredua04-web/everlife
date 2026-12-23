using System;
using System.Collections.Generic;
using System.Linq;

namespace Everlife.Core
{
    /// <summary>Food and mail.</summary>
    public static class Home
    {
        // ================= food =================
        public static bool HasGoodDish(Engine e) { foreach (var o in e.Lot.objects.Values) if (o.defId == "etel" && !o.state.bad) return true; return false; }
        public static List<Dish> Fridge(Engine e) => e.House.fridge ?? (e.House.fridge = new List<Dish>());
        public static bool HasFridge(Engine e) => e.HomeLot.objects.Values.Any(o => Db.KindOf(o.defId) == "huto");
        public static int Leftovers(Engine e) => Fridge(e).Sum(d => d.bad ? 0 : d.portions);
        static string Low(Recipe x) => x?.name.ToLowerInvariant() ?? "";

        /// <summary>Puts a dish on the nearest table or counter.</summary>
        public static PlacedObject Serve(Engine e, Sim s, Dish d)
        {
            int room = e.RoomAt(s.position.x, s.position.z); var hosts = new List<KeyValuePair<PlacedObject, double>>();
            foreach (var o in e.Lot.objects.Values) { var od = Db.Obj[o.defId]; if (Db.T.TOPS[o.defId] == null || !(od.table || od.cat == "Konyha")) continue; var c = Lots.Center(o); double q = Js.Hypot(c.x - s.position.x, c.z - s.position.z) + (od.table && od.h > 0.6 ? 0 : 14) + (e.RoomAt(c.x, c.z) == room ? 0 : 3); if (q < 40) hosts.Add(new KeyValuePair<PlacedObject, double>(o, q)); }
            Js.Sort(hosts, (a, b) => a.Value - b.Value); var f = Lots.TopSpot(e.Lot, "etel", hosts.Select(q => q.Key)); if (f == null) return null;
            f.id = "etel" + e.st.nextId++; f.colors = new List<string>(); f.state = new ObjState { food = d.food, portions = d.portions, quality = d.quality, born = d.born }; e.Lot.objects[f.id] = f; e.OnChange(); return f;
        }
        public static void Store(Engine e, Dish d) { var f = Fridge(e); var same = f.Find(x => x.food == d.food && !x.bad && Math.Abs(x.born - d.born) < 720); if (same != null) { same.portions += d.portions; same.quality = Math.Min(same.quality, d.quality); } else f.Add(d.Clone()); }
        public static void DirtyDish(Household h) => h.dishes = Math.Min(30, h.dishes + 1);
        public static void TakeDish(Engine e, PlacedObject o) { int n = (o.state.portions ?? 1) - 1; o.state.portions = n; if (n <= 0) { e.Lot.objects.Remove(o.id); DirtyDish(e.House); } e.OnChange(); }

        /// <summary>The meal is ready.</summary>
        public static void Cooked(Engine e, Sim s, QueuedAction q, Action<double, double, string> eat)
        {
            var x = Db.Recipes[q.recipe] ?? Db.Recipes["zoldsegleves"]; int n = Math.Max(1, q.portions ?? Db.PortionsOf("csalad", e.Members.Count)); var h = e.House; int lvl = s.skills["fozes"].level, veg = h.veggies > 0 ? 1 : 0; if (veg != 0) h.veggies--;
            double quality = Math.Max(0, Math.Min(12, Js.Round(x.good * 0.6 + lvl - x.lvl * 0.5 + veg * 2 + Js.Random() * 1.5))); s.stats["fozott"] += 1; DirtyDish(h); var d = new Dish { food = x.id, portions = n, quality = quality, born = e.Now };
            if (n == 1) { e.Note("Elkészült: " + Low(x) + ".", "jo", s.id); eat(x.food, quality, x.id); return; }
            var o = Serve(e, s, d);
            if (o == null) { d.portions--; if (HasFridge(e)) { Store(e, d); e.Note("Kész: " + Low(x) + ". Nincs hely az asztalon, ezért " + d.portions + " adag a hűtőbe került.", "jo", s.id); } else e.Note("Kész: " + Low(x) + ", de nincs asztal, ahová tálalni lehetne.", "rossz", s.id); eat(x.food, quality, x.id); return; }
            e.Note("Kész az étel: " + Low(x) + ", " + n + " adag az asztalon. Jó étvágyat!", "jo", s.id); var t = e.Make("szed", q.auto); t.targetObjectId = o.id; s.queue.Insert(0, t); CallAll(e, s, o, 82);
        }
        /// <summary>Calls everyone to the table who is free and hungry.</summary>
        public static void CallAll(Engine e, Sim s, PlacedObject o, double below)
        {
            int left = (o.state.portions ?? 0) - 1; var l = e.Present.Where(p => p != s && p.stage != "ujszulott" && !p.asleep && p.needs.ehseg < below && e.Available(p, Db.Action["szed"], o).ok && !p.queue.Any(q => q.actionId == "szed" || q.actionId == "eves")).ToList();
            foreach (var p in Js.Sort(l, (a, b) => a.needs.ehseg - b.needs.ehseg)) { if (left-- <= 0) break; bool busy = p.Now != null && !p.Now.auto; var t = e.Make("szed", true); t.targetObjectId = o.id; if (busy) p.queue.Add(t); else { p.queue = new List<QueuedAction> { t }; p.path = new List<Cell>(); } }
        }
        /// <summary>What to cook when they decide themselves.</summary>
        public static bool OwnChoice(Engine e, Sim s, string action, out string recipe, out int portions)
        {
            int n = e.Members.Count(m => m.stage != "ujszulott" && m.location == "home"), p = Db.PortionsOf(n > 1 ? "csalad" : "egy", e.Members.Count); recipe = null; portions = p;
            var all = Db.RecipesFor(action).Where(x => x.lvl <= s.skills["fozes"].level && x.id != "csokitorta" && Db.CookCost(x, p) <= e.st.money * 0.5).ToList(); var fav = all.Where(x => e.Members.Any(m => m.favorites.food == x.fav)).ToList(); if (all.Count == 0) return false;
            recipe = Js.Pick(fav.Count > 0 && Js.Random() < 0.45 ? fav : all).id; return true;
        }
        /// <summary>Every hour: food left out too long goes bad.</summary>
        public static void Spoil(Engine e)
        {
            bool ch = false; foreach (var o in e.HomeLot.objects.Values) if (o.defId == "etel" && !o.state.bad) { var x = Db.Recipes[o.state.food]; if (e.Now - (o.state.born ?? 0) > Db.KeepOut * (x?.cold == true ? 1.5 : 1)) { o.state.bad = true; ch = true; e.Note("Megromlott az asztalon hagyott étel: " + Low(x) + ". A maradékot a hűtőbe érdemes tenni.", "rossz"); } }
            foreach (var d in Fridge(e)) if (!d.bad && e.Now - d.born > Db.KeepCold) { d.bad = true; e.Note("Megromlott a hűtőben: " + Low(Db.Recipes[d.food]) + ".", "rossz"); } if (ch) e.OnChange();
        }
        public static double CostOf(QueuedAction q, double b) { var x = Db.Recipes[q.recipe]; return x != null && (q.actionId == "fozes" || q.actionId == "grillezes") ? Db.CookCost(x, q.portions ?? 1) : b; }

        // ================= mail =================
        public static PlacedObject Mailbox(Engine e) => e.HomeLot.objects.Values.FirstOrDefault(o => Db.KindOf(o.defId) == "postalada");
        public static List<Mail> Waiting(Engine e) => (e.st.mail ?? new List<Mail>()).Where(m => !m.read).ToList();
        public static void Put(Engine e, Mail m)
        {
            var l = e.st.mail ?? (e.st.mail = new List<Mail>()); m.id = "m" + e.st.nextId++; m.day = e.st.time.day; l.Insert(0, m);
            while (l.Count > 40) { int i = l.FindLastIndex(x => x.read && (x.kind != "szamla" || x.done)); l.RemoveAt(i < 0 ? l.Count - 1 : i); } Flag(e);
        }
        /// <summary>The flag of the mailbox shows if there is something in it.</summary>
        public static void Flag(Engine e) { var b = Mailbox(e); int n = Waiting(e).Count > 0 ? 1 : 0; if (b != null && b.state.art != n) { b.state.art = n; e.OnChange(); } }
        static readonly string[][] Letters = {
            new[] { "Köszönet", "Köszönöm a múltkori kedvességeteket! Nagyon jól éreztem magam nálatok. Remélem, hamarosan újra találkozunk." }, new[] { "Hogy vagytok?", "Rég beszéltünk, gondoltam, írok pár sort. Nálunk minden rendben, a kert idén különösen szép. Írjatok ti is!" },
            new[] { "Egy jó recept", "Kipróbáltam egy új süteményt, és ti jutottatok eszembe róla. Ha átjöttök, megkínállak benneteket." }, new[] { "Meghívás beszélgetésre", "Szívesen átmennék hozzátok egy kávéra. Hívjatok fel, ha ráértek!" },
            new[] { "Szívből gratulálok", "Hallottam, milyen szépen gyarapodik a család. Sok boldogságot kívánok mindannyiótoknak!" } };
        static readonly string[][] Cards = { new[] { "Üdvözlet a Balatonról", "Napsütés, lángos, meleg víz. Gondolunk rátok!" }, new[] { "Üdvözlet a hegyekből", "Gyönyörű a kilátás, tegnap őzeket láttunk. Hamarosan jövünk!" }, new[] { "Üdvözlet a tengerpartról", "Kagylót is gyűjtöttünk nektek. Puszi mindenkinek!" }, new[] { "Áldott ünnepeket", "Békés, örömteli napokat kívánunk az egész családnak!" } };
        /// <summary>The postman comes at nine in the morning.</summary>
        public static void Postman(Engine e)
        {
            if (Mailbox(e) == null) return; var folk = e.st.sims.Values.Where(s => !e.IsMember(s) && s.stage != "ujszulott" && !Rules.IsPriest(s) && !e.st.memorial.Any(m => m.name == s.FullName)).ToList();
            var known = folk.Where(s => e.Members.Any(m => Rules.Rel(e.st, m.id, s.id).friendship > 15)).ToList(); var who = known.Count > 0 ? Js.Pick(known) : folk.Count > 0 ? Js.Pick(folk) : null; string from = who != null ? who.FullName : "Egy régi ismerős"; double q = Js.Random(); bool came = false; int due = e.st.time.day + 4;
            if (Rules.IsBillDay(e.st.time.day) && e.st.settings.bills)
            {
                double all = Rules.WeeklyBill(Lots.LotValue(e.HomeLot)); if (all > 0)
                {
                    double a = Js.Round(all * 0.6); Put(e, new Mail { kind = "szamla", from = "Városi Művek", title = "Áram- és fűtésszámla", text = "Kérjük, a számlát négy napon belül fizesse be. Ha elfelejtik, a határidő után magától levonjuk, kis pótdíjjal.", amount = a, due = due });
                    Put(e, new Mail { kind = "szamla", from = "Forrás Vízmű", title = "Vízszámla", text = "Az elmúlt heti vízfogyasztás díja.", amount = all - a, due = due }); came = true;
                }
            }
            if (q < 0.3) { var l = Js.Pick(Letters); Put(e, new Mail { kind = "level", from = from, title = l[0], text = l[1] }); came = true; }
            else if (q < 0.42) { var l = Js.Pick(Cards); Put(e, new Mail { kind = "kepeslap", from = from, title = l[0], text = l[1] }); came = true; }
            else if (q < 0.5) { double n = 20 + Js.Floor(Js.Random() * 9) * 10; Put(e, new Mail { kind = "ajandek", from = from, title = "Egy kis meglepetés", text = "Fogadjátok szeretettel! Vegyetek belőle valami finomat.", amount = n }); came = true; }
            if (came) e.Note("Megjött a posta! Nézzétek meg a postaládát.");
        }
        public static bool PayBill(Engine e, Mail m) { if (m.done || (m.amount ?? 0) == 0 || e.st.money < m.amount) return false; e.st.money -= m.amount.Value; m.done = true; e.OnChange(); return true; }
        public static void TakeGift(Engine e, Mail m) { if (m.done || (m.amount ?? 0) == 0) return; Rules.Earn(e.st, m.amount.Value); m.done = true; e.OnChange(); }
        /// <summary>At midnight overdue bills are taken with a small surcharge.</summary>
        public static void Overdue(Engine e)
        {
            foreach (var m in e.st.mail ?? new List<Mail>()) if (m.kind == "szamla" && !m.done && (m.due ?? 0) < e.st.time.day) { double n = Math.Min(e.st.money, Js.Round((m.amount ?? 0) * 1.1)); e.st.money -= n; m.done = true; m.read = true; e.Note("Lejárt számla (" + m.title.ToLowerInvariant() + "), pótdíjjal levonva: −" + Js.Fmt(n) + " krajcár.", "rossz"); } Flag(e);
        }
    }
}
