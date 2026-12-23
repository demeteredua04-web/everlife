using System;
using System.Collections.Generic;
using System.Linq;

namespace Everlife.Core
{
    // Definitions of everything in the game. The values come from Resources/everlife-data.json,
    // which tools/export-data.mjs writes from the browser game's source.

    public sealed class MoodDef { public string id; public double value, hours; public string reason; }
    public sealed class IncomeDef { public double @base, perLevel; public string what; }
    public sealed class ActionDef
    {
        public string id, label, verb; public double dur; public string until; public Map<double> gains, advert; public string skill; public double xp;
        public string anim, @base, outfit; public double cost; public List<string> stages; public int minSkill; public MoodDef mood; public IncomeDef income; public string special;
        /// <summary>How attractive it is for free will; empty = never done on their own.</summary>
        public double? auto; public bool seatNear;
    }
    public sealed class SocialDef
    {
        public string id, label, verb, group; public double dur; public string anim, other; public double friend, romance, social, fun, minF, minR; public double? auto;
        public bool romantic, partnerOnly, notPartner, familyOnly, priestOnly, grown, kidOnly, babyOnly; public string special; public List<string> likes; public MoodDef mood; public List<string> talks, no;
        /// <summary>Talking is enough for it, no touching.</summary>
        public bool Verbal => anim == "beszel" && !babyOnly;
    }
    public sealed class Slot { public double x, y, z; public int rot; }
    public sealed class LightDef { public double y; public string color; public double power; }
    public sealed class ObjDef
    {
        public string id, name, cat; public double price; public int w, d; public double h; public List<string> colors, parts, actions; public string use; public List<Slot> slots; public Slot lie; public string layer = "normal";
        public double beauty; public LightDef light; public bool seat, table, outdoor, stairs, small, hidden; public string like;
    }
    public sealed class CareerDef { public string id, name; public double start, end; public List<int> days; public double wage; public string skill; public List<string> titles, stages; }
    public sealed class SchoolDef { public double start, end; public string name; }
    public sealed class StageInfo { public string name; public int days; public string desc; }
    public sealed class NeedInfo { public string name; public double decay, weight; public string icon, low; }
    public sealed class TraitDef { public string id, name, desc; public Map<double> decay, skill; public double? social, romance, mood, work; public List<string> likes; }
    public sealed class AspirationDef { public string id, name, desc; public double target, reward; }
    public sealed class Recipe { public string id, name, group; public int lvl; public double dur, cost, food, good; public string shape; public List<string> c; public bool cold; public string fav, tip; }
    public sealed class Opening { public string id, name, color, color2; public List<string> parts; public double g, y0, y1, rise; public bool round; }
    public sealed class PresetDef { public string id, name; public Map<double> m; }
    public sealed class PartDef { public string id, name; public List<List<string>> sliders; public List<PresetDef> presets; }
    public sealed class HairTie { public string kind; public double th; public double? az; public bool two; public double? r, y, up; }
    public sealed class HairShape { public HairTie tie; }
    public sealed class HairDef { public string id, name, group; public double f, m; public HairShape s; }
    public sealed class ClothDef { public string id, name, sex; public bool kid; public string pat, slot; public List<string> parts, colors; public bool shiny, pap; }
    public sealed class LookDef { public string name; public Makeup m; }
    public sealed class SewCut { public double? leg, sleeve; }
    public sealed class SewPart { public string kind; public double hem; public SewCut cut; }
    public sealed class SewDef { public List<SewPart> parts; }
    public sealed class HouseDef { public string id, name, desc; public double price; public Map<object> lot; public Lot Make() => Json.To<Lot>(lot); }
    public sealed class ChurchDef { public string id, name, @short, desc, service; public Cell priest; public string at; public Map<object> lot; public Lot Make() => Json.To<Lot>(lot); }
    public sealed class FavDef { public List<List<string>> color; public List<string> food, music, hobby, dislike; }

    public sealed class Tables
    {
        public Map<ActionDef> ACTION; public Map<SocialDef> SOCIAL; public List<string> TOGETHER;
        public List<CareerDef> CAREERS; public Map<SchoolDef> SCHOOL;
        public Map<StageInfo> STAGE_INFO; public Map<double> STAGE_PRESETS; public Map<NeedInfo> NEED_INFO; public List<TraitDef> TRAITS; public List<AspirationDef> ASPIRATIONS; public FavDef FAV; public Map<string> SKILLS; public Map<List<string>> NAMES;
        public List<PartDef> PARTS; public List<string> SKIN_TONES; public List<List<string>> EYE_COLORS; public List<string> HAIR_COLORS; public List<HairDef> HAIRS; public List<List<string>> BANGS, STRANDS, BEARDS, GLASSES; public Map<string> RENAMED, YOUNG; public List<string> OLD_BANGS, PATTERNED; public List<LookDef> LOOKS; public List<ClothDef> CLOTHES; public Map<string> OUTFIT_NAMES;
        public List<string> CATS, FURNITURE_COLORS; public List<ObjDef> OBJECTS;
        public List<Opening> DOORS, WINDOWS; public List<Recipe> RECIPES; public Map<double[]> SIZE; public Map<List<double[]>> TOPS; public Map<SewDef> SEWING;
        public List<HouseDef> HOUSES; public List<ChurchDef> CHURCHES; public double START_MONEY;
    }

    public static class Db
    {
        public static Tables T; public static Map<ActionDef> Action; public static Map<SocialDef> Social; public static HashSet<string> Together; public static Map<CareerDef> Career; public static Map<TraitDef> Trait;
        public static Map<ObjDef> Obj; public static Map<Opening> Door, Window; public static Map<Recipe> Recipes; public static Map<ClothDef> Cloth; public static Map<HairDef> Hair; public static Map<ChurchDef> Church;
        static Map<V> By<V>(IEnumerable<V> l, Func<V, string> id) { var m = new Map<V>(); foreach (var x in l) m[id(x)] = x; return m; }
        public static bool Ready => T != null;
        static string source;
        /// <summary>For tables that only one part of the game needs: a class whose fields are named like tables in everlife-data.json.</summary>
        public static X More<X>() => Json.Read<X>(source);
        public static void Load(string json)
        {
            source = json; T = Json.Read<Tables>(json); Action = T.ACTION; Social = T.SOCIAL; Together = new HashSet<string>(T.TOGETHER); Career = By(T.CAREERS, x => x.id); Trait = By(T.TRAITS, x => x.id); Obj = By(T.OBJECTS, x => x.id);
            Door = By(T.DOORS, x => x.id); Window = By(T.WINDOWS, x => x.id); Recipes = By(T.RECIPES, x => x.id); Cloth = By(T.CLOTHES, x => x.id); Hair = By(T.HAIRS, x => x.id); Church = By(T.CHURCHES, x => x.id);
        }

        /// <summary>The basic furniture this one is a variant of.</summary>
        public static string KindOf(string id) => Obj[id]?.like ?? id;

        public static Settings DefaultSettings() { var s = new Settings(); foreach (var p in T.STAGE_INFO) s.stageDays[p.Key] = p.Value.days; return s; }

        // ---- food ----
        public const double KeepOut = 8 * 60, KeepCold = 4 * 1440;
        public static List<Recipe> RecipesFor(string action) => T.RECIPES.Where(x => (x.group == "Grillételek") == (action == "grillezes")).ToList();
        public static int PortionsOf(string size, int family) => size == "egy" ? 1 : size == "csalad" ? Math.Max(4, family) : Math.Max(12, family + 6);
        /// <summary>A bigger meal takes longer, but not proportionally.</summary>
        public static double CookTime(Recipe x, int n) => Js.Round(x.dur * (n == 1 ? 0.75 : 1 + Math.Max(0, n - 4) * 0.05));
        public static double CookCost(Recipe x, int n) => Js.Round(x.cost * n * (n > 3 ? 0.85 : 1));

        // ---- conversation ----
        static readonly string[] No = { "Ne haragudj, most nincs kedvem beszélgetni.", "Majd később, jó?", "Hm… hagyjuk ezt most." };
        /// <summary>Sentences of a conversation, said in turns; seed picks the version.</summary>
        public static List<string> Lines(string id, int seed, string name, bool bad = false)
        {
            var d = Social[id]; if (d?.talks == null) return new List<string>(); var l = d.talks[seed % d.talks.Count].Split('|').ToList();
            if (bad) { IList<string> n = d.no != null ? (IList<string>)d.no : No; if (l.Count > 1) l.RemoveRange(1, Math.Min(9, l.Count - 1)); l.Add(n[seed * 7 % n.Count]); }
            return l.Select(x => x.Replace("{n}", name)).ToList();
        }

        // ---- church dress code ----
        static readonly HashSet<string> Bare = new HashSet<string> { "polo", "zsebespolo", "betortpolo", "galleros", "triko", "sportfelso", "pantosfelso", "korset", "nyakpantos", "mintasfelso", "sima_trikofelso", "bo_polo", "vallfedetlen", "vallfedetlen_rovid", "cipzaros_sport", "kapucnis", "galleros_kotott", "ferfi_ujjatlan", "ferfi_triko", "fodros_bluz" };
        static readonly HashSet<string> Short = new HashSet<string> { "terdnadrag", "rovidnadrag", "szoknya", "fodros", "lepcsos", "ceruza", "leggings", "leggings_magas", "trapez_leggings", "melegito", "bo_melegito", "passzes_melegito", "sinadrag", "ruha", "fodrosruha", "egyszeruruha", "miniruha", "pantosruha", "midiruha", "valltalan", "lepcsosruha", "tunika", "estelyi", "overall", "kontos", "pizsama", "furdoruha", "furdosort", "kosztum", "csikos_pizsama", "bordas_pizsama", "kantaros_nadrag" };
        /// <summary>Why someone may not enter the church in their church outfit (empty: they may).</summary>
        public static string ChurchWear(Sim s)
        {
            var items = s.appearance.outfits["templom"]?.items ?? new List<OutfitItem>(); string Of(string id) => Cloth[id]?.slot;
            bool coat = items.Any(i => Of(i.id) == "kabat" && (T.SEWING[i.id]?.parts[0].cut?.sleeve ?? 0) > 1), body = false, low = false;
            foreach (var it in items)
            {
                string id = it.id, k = Of(id); if (k != "felso" && k != "also" && k != "egybe") continue; if (k != "also") body = true; if (k != "felso") low = true;
                if (Short.Contains(id)) return k == "also" ? "túl rövid vagy túl sportos az alsó" : "ez a ruha nem templomba való"; if (Bare.Contains(id) && !coat) return "pólóban, ujjatlanban nem lehet bemenni";
                foreach (var p in T.SEWING[id]?.parts ?? new List<SewPart>())
                {
                    if (p.kind == "szoknya") { if (p.hem > 0.42) return "rövid a szoknya"; continue; }
                    if (p.cut.leg > -6) return "rövid a nadrág"; if (k != "also" && p.cut.sleeve < 0.5 && !coat) return "szabadon van a váll";
                }
            }
            return body && low ? "" : "hiányos az öltözék";
        }
    }
}
