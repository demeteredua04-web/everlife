using System;
using System.Collections.Generic;
using System.Linq;

namespace Everlife.Core
{
    /// <summary>Pure rules: needs, mood, skills, money, ageing, relationships.</summary>
    public static class Rules
    {
        public static bool IsAdult(Sim s) => s.stage == "ifjuFelnott" || s.stage == "felnott" || s.stage == "idos";
        public static bool CanCare(Sim s) => IsAdult(s) || s.stage == "kamasz";
        public static bool IsPriest(Sim s) => s.id.StartsWith("atya_", StringComparison.Ordinal);

        // ---- needs ----
        static double StageDecay(string stage, string n)
        {
            switch (stage)
            {
                case "ujszulott": switch (n) { case "ehseg": return 2.2; case "mosdo": return 1.4; case "energia": return 2; case "higienia": return 0.6; case "tarsasag": return 1.6; } return 1;
                case "ovodas": return n == "ehseg" ? 1.1 : n == "energia" ? 1.15 : 1;
                case "kamasz": return n == "ehseg" ? 1.15 : 1;
                case "idos": return n == "energia" || n == "mosdo" ? 1.1 : 1;
            }
            return 1;
        }
        public static double DecayPerHour(Sim s, string n)
        {
            double d = Db.T.NEED_INFO[n].decay * StageDecay(s.stage, n); foreach (var t in s.traits) { var m = Db.Trait[t]?.decay; if (m != null) d *= m.Get(n, 1); }
            if (s.pregnancy != null && (n == "mosdo" || n == "ehseg")) d *= 1.25; if (s.asleep) d *= n == "energia" ? 0 : n == "mosdo" ? 0.35 : n == "ehseg" ? 0.5 : 0.25; return d;
        }
        public static void DecayNeeds(Sim s, double dt) { foreach (var n in Names.Needs) s.needs[n] = Js.Clamp(s.needs[n] - DecayPerHour(s, n) * dt / 60, 0, 100); }

        // ---- mood ----
        public struct Reason { public string text; public double value; }
        public static List<Reason> MoodReasons(Sim s, double now)
        {
            var r = new List<Reason>(); foreach (var n in Names.Needs) { double v = s.needs[n]; if (v < 12) r.Add(new Reason { text = Db.T.NEED_INFO[n].low + " (nagyon)", value = -16 }); else if (v < 30) r.Add(new Reason { text = Db.T.NEED_INFO[n].low, value = -7 }); }
            foreach (var t in s.traits) { var d = Db.Trait[t]; if ((d?.mood ?? 0) != 0) r.Add(new Reason { text = d.name + " természet", value = d.mood.Value }); }
            foreach (var m in s.moodlets) if (m.expiresAtMinute > now) r.Add(new Reason { text = m.reason, value = m.value }); return Js.Sort(r, (a, b) => Math.Abs(b.value) - Math.Abs(a.value));
        }
        public static double Mood(Sim s, double now)
        {
            double w = 0, t = 0; foreach (var n in Names.Needs) { double k = Db.T.NEED_INFO[n].weight; t += s.needs[n] * k; w += k; } double m = t / w; foreach (var x in MoodReasons(s, now)) m += x.value;
            // when a need is dangerously low, no other joy can hide it
            double low = s.needs.Lowest; if (low < 15) m = Math.Min(m, 36 + low * 1.8); return Js.Clamp(m, 0, 100);
        }
        public static string MoodColor(double m) => m >= 62 ? "zold" : m >= 42 ? "sarga" : m >= 22 ? "narancs" : "piros";
        public static string MoodHex(string c) => c == "zold" ? "#58b368" : c == "sarga" ? "#ecc443" : c == "narancs" ? "#ee8a3c" : "#d8433b";
        public static string MoodName(string c) => c == "zold" ? "Jókedvű" : c == "sarga" ? "Elvan" : c == "narancs" ? "Feszült" : "Rosszkedvű";
        public static void AddMoodlet(Sim s, double now, string id, double value, double hours, string reason) { s.moodlets = s.moodlets.Where(m => m.id != id && m.expiresAtMinute > now).ToList(); s.moodlets.Add(new Moodlet { id = id, value = value, expiresAtMinute = now + hours * 60, reason = reason }); }
        public static void AddMoodlet(Sim s, double now, MoodDef m, string reason = null) => AddMoodlet(s, now, m.id, m.value, m.hours, reason ?? m.reason);

        // ---- skills ----
        public static double XpForLevel(int lvl) => 100 + lvl * 80;
        /// <summary>Returns how many levels were gained.</summary>
        public static int AddXp(Sim s, string skill, double xp)
        {
            var k = s.skills[skill]; if (k == null) s.skills[skill] = k = new Skill(); if (k.level >= 10) return 0; double m = s.favorites.hobby == skill ? 1.25 : 1; foreach (var t in s.traits) { var q = Db.Trait[t]?.skill; if (q != null) m *= q.Get(skill, 1); }
            if (s.stage == "kisiskolas" || s.stage == "ovodas") m *= 0.8; k.xp += xp * m; int up = 0; while (k.level < 10 && k.xp >= XpForLevel(k.level)) { k.xp -= XpForLevel(k.level); k.level++; up++; } return up;
        }

        // ---- money ----
        public static double Earn(GameState st, double b) { double v = Js.Round(b * st.settings.moneyMult); st.money += v; return v; }
        public static double WagePerHour(string career, int level) => Db.Career[career].wage * Math.Pow(1.25, level - 1);
        public static bool IsBillDay(int day) => (day - 1) % 7 == 0 && day > 1;
        public static double WeeklyBill(double value) => Js.Round(value * 0.01);
        public static double SellPrice(double price) => Js.Round(price * 0.8);
        /// <summary>End of a working day; true = promoted.</summary>
        public static bool WorkDay(Sim s, double mood)
        {
            var c = s.career; var def = Db.Career[c.careerId]; double k = 1; foreach (var t in s.traits) k *= Db.Trait[t]?.work ?? 1; int skill = s.skills[def.skill]?.level ?? 0;
            double gain = ((mood - 35) * 0.45 + (skill - (c.level - 1)) * 5 + 14) * k; c.performance = Js.Clamp(c.performance + Js.Clamp(gain, -15, 50), 0, 100);
            if (c.performance >= 100 && c.level < def.titles.Count) { c.level++; c.performance = 10; return true; } return false;
        }

        // ---- ageing ----
        public static string NextStage(string st) { int i = Array.IndexOf(Names.Stages, st) + 1; return i < Names.Stages.Length ? Names.Stages[i] : null; }
        public enum Aged { Nothing, GrewUp, Farewell }
        public static Aged AgeOneDay(Sim s, Settings set)
        {
            if (!set.aging || !s.agingEnabled) return Aged.Nothing; s.daysInStage++; if (s.daysInStage < set.stageDays[s.stage]) return Aged.Nothing; if (s.stage == "idos") return set.endOfLife == "bucsu" ? Aged.Farewell : Aged.Nothing; GrowUp(s); return Aged.GrewUp;
        }
        public static void GrowUp(Sim s) { var n = NextStage(s.stage); if (n != null) SetStage(s, n); }
        public static void SetStage(Sim s, string stage)
        {
            string was = s.stage; s.stage = stage; s.daysInStage = 0; Create.FixStage(s); if (s.career != null && !Db.Career[s.career.careerId].stages.Contains(stage)) s.career = null;
            if (was == "ujszulott") { s.asleep = false; s.queue = new List<QueuedAction>(); s.seat = null; }
        }

        // ---- relationships ----
        public static string RelKey(string a, string b) => string.CompareOrdinal(a, b) < 0 ? a + "|" + b : b + "|" + a;
        static readonly Relationship Strangers = new Relationship();
        public static Relationship Rel(GameState st, string a, string b) => st.relationships[RelKey(a, b)] ?? Strangers;
        public static Relationship ChangeRel(GameState st, string a, string b, double f, double r = 0) { string k = RelKey(a, b); var x = st.relationships[k]; if (x == null) st.relationships[k] = x = new Relationship(); x.friendship = Js.Clamp(x.friendship + f, -100, 100); x.romance = Js.Clamp(x.romance + r, 0, 100); return x; }
        /// <summary>What is "b" to "a"?</summary>
        public static string Kinship(GameState st, string a, string b)
        {
            Sim A = st.sims[a], B = st.sims[b]; if (A == null || B == null) return null; if (A.partnerId == b) return "Pár"; if (A.parentIds.Contains(b)) return "Szülő"; if (B.parentIds.Contains(a)) return "Gyermek"; if (A.parentIds.Any(p => B.parentIds.Contains(p))) return "Testvér";
            if (A.parentIds.Any(p => st.sims[p]?.parentIds.Contains(b) == true)) return "Nagyszülő"; if (B.parentIds.Any(p => st.sims[p]?.parentIds.Contains(a) == true)) return "Unoka"; return null;
        }
        public static bool BloodRelated(GameState st, string a, string b) { var k = Kinship(st, a, b); return k != null && k != "Pár"; }
        public static bool CanRomance(GameState st, string a, string b) => IsAdult(st.sims[a]) && IsAdult(st.sims[b]) && !BloodRelated(st, a, b) && a != b;
        static bool Fertile(Sim x) => x.stage == "ifjuFelnott" || x.stage == "felnott";
        public static bool CanBiologicalChild(Sim a, Sim b) => a.appearance.baseBody != b.appearance.baseBody && Fertile(a) && Fertile(b);
    }
}
