using System;
using System.Collections.Generic;
using System.Linq;
using Everlife.Core;

namespace Everlife.Game
{
    /// <summary>A part of the face or body that can be shaped by itself (names and limits from src/render/people/regions.ts; the weights are in the people code).</summary>
    public sealed class BodyPart { public string id, name; public bool face; /// <summary>Longest movement, 0.1 mm.</summary>
        public double limit; }
    public static class BodyParts
    {
        static BodyPart P(string id, string name, bool face, double limit) => new BodyPart { id = id, name = name, face = face, limit = limit };
        public static readonly BodyPart[] All =
        {
            P("szem", "Szemhéj", true, 22), P("szemoldok", "Szemöldök", true, 48), P("felsoajak", "Felső ajak", true, 38), P("alsoajak", "Alsó ajak", true, 42), P("orrhegy", "Orrhegy, orrcimpa", true, 75), P("orrnyereg", "Orrnyereg", true, 60), P("ful", "Fül", true, 95), P("all", "Áll", true, 100), P("allkapocs", "Állkapocs", true, 95), P("arc", "Arccsont, orca", true, 80), P("homlok", "Homlok, halánték", true, 60), P("koponya", "Fejforma", true, 90),
            P("nyak", "Nyak", false, 150), P("vall", "Váll", false, 190), P("mellkas", "Mellkas", false, 240), P("hasresz", "Has, derék", false, 240), P("csipo", "Csípő, fenék", false, 240), P("felkar", "Felkar", false, 170), P("alkar", "Alkar", false, 130), P("kez", "Kézfej", false, 50), P("comb", "Comb", false, 220), P("vadli", "Lábszár", false, 160), P("labfej", "Lábfej", false, 60),
        };
        public static BodyPart Of(string id) => Array.Find(All, p => p.id == id); public static double LimitOf(string id) => Of(id)?.limit ?? 60;
    }

    /// <summary>A material for floors, walls or roofs, with its usual colour (names from src/render/materials.ts; the patterns themselves are drawn elsewhere).</summary>
    public sealed class Surface { public string id, name, group, color; }
    public static class Surfaces
    {
        static Surface[] S(string group, params string[] l) { var r = new Surface[l.Length / 3]; for (int i = 0; i < r.Length; i++) r[i] = new Surface { group = group, id = l[i * 3], name = l[i * 3 + 1], color = l[i * 3 + 2] }; return r; }
        static Surface[] All(params Surface[][] l) => l.SelectMany(x => x).ToArray();
        public static readonly Surface[] Floors = All(
            S("Fa", "parketta", "Parketta", "#c99f70",  "halszalka", "Halszálka parketta", "#b98a5e",  "kockaparketta", "Kockás parketta", "#a8794e",  "szelesdeszka", "Széles deszka", "#d8b98f",  "deszka", "Régi, rusztikus deszka", "#8a6a4b",  "sugaras", "Csillagparketta", "#b98a5e",  "fonott", "Fonott parketta", "#a9784f"),
            S("Csempe", "csempe", "Kis csempe", "#dfe6e6",  "nagylap", "Nagy járólap", "#cfc8ba",  "sakktabla", "Sakktábla", "#3b3f45",  "hatszog", "Hatszögű", "#e9e4da",  "mozaik", "Mozaik", "#6d8fb0",  "mintascsempe", "Mintás cementlap", "#44597a",  "halpikkely", "Halpikkely", "#5d8a72",  "csillagcsempe", "Csillagos cementlap", "#2f6f7e",  "terrazzo", "Terrazzo", "#e6dfd2"),
            S("Kő és tégla", "marvany", "Márvány", "#eceae6",  "beton", "Beton", "#b9b4aa",  "terko", "Térkő", "#c9beab",  "termesko", "Terméskő", "#b5aa98",  "tegla", "Tégla", "#b0664a",  "kavics", "Kavics", "#c4bba9",  "padlotegla", "Régi padlótégla", "#b5704f"),
            S("Szőnyeg", "szonyegpadlo", "Szőnyegpadló", "#c9b7a0",  "kockas", "Kockás", "#a9bccb",  "pottyos", "Pöttyös", "#dfd0d6",  "csikos", "Csíkos", "#b9c7d3",  "fesupadlo", "Halszálkás szövet", "#a3a9a0"));
        public static readonly Surface[] Walls = All(
            S("Festés, tapéta", "sima", "Sima festés", "#f3e6d2",  "vakolat", "Durva vakolat", "#efe4d2",  "csikos", "Csíkos", "#d5dfd6",  "szelescsik", "Széles csíkos", "#dbe3ec",  "mintas", "Kis leveles", "#c7d3c4",  "viragos", "Virágos", "#f2e3dc",  "damaszt", "Damaszt", "#d8c6a8",  "indas", "Nagy leveles", "#dfe6d6",  "pottyos", "Pöttyös", "#f2dfe3",  "kockas", "Kockás", "#e2e6ea",  "csillagos", "Csillagos", "#44597a",  "mertani", "Mértani", "#e8d8c4",  "rozsas", "Rózsás", "#f5ebe0",  "madaras", "Madaras", "#eef0e6",  "nepi", "Népi virágos", "#f6efe0",  "felhos", "Felhős", "#bcd3e2",  "akvarell", "Akvarell", "#c9d6cf",  "fesupadlo", "Halszálkás szövet", "#d9d2c4"),
            S("Fa", "fa", "Vízszintes deszka", "#dcc7a4",  "lamberia", "Függőleges lambéria", "#f0e9dc",  "deszka", "Rusztikus deszka", "#8a6a4b",  "gerenda", "Gerendafal", "#a9784f",  "kazettasfa", "Kazettás burkolat", "#e9e2d4",  "lecfal", "Keskeny léces", "#a8794e",  "halszalka", "Halszálka", "#b98a5e",  "fonott", "Fonott nád", "#d8b98f"),
            S("Csempe", "csempe", "Kis csempe", "#e7eef0",  "metro", "Metrócsempe", "#f3f3ef",  "nagylap", "Nagy lap", "#dfe3e2",  "hatszog", "Hatszögű", "#e9e4da",  "mozaik", "Mozaik", "#6d8fb0",  "mintascsempe", "Mintás cementlap", "#44597a",  "halpikkely", "Halpikkely", "#5d8a72",  "csillagcsempe", "Csillagos cementlap", "#2f6f7e",  "terrazzo", "Terrazzo", "#e6dfd2"),
            S("Tégla és kő", "tegla", "Tégla", "#c98f73",  "meszelttegla", "Meszelt tégla", "#ece6da",  "termesko", "Terméskő", "#b5aa98",  "kotomb", "Kőtömbök", "#d3c7b0",  "marvany", "Márvány", "#eceae6",  "beton", "Beton", "#b9b4aa"));
        public static readonly Surface[] Roofs = All(
            S("Tető", "cserep", "Hullámos cserép", "#a5583f",  "hodfarku", "Hódfarkú cserép", "#8f4a36",  "pala", "Pala", "#5b626b",  "zsindely", "Fazsindely", "#8a6a4b",  "lemez", "Fémlemez", "#5a6f6a",  "nad", "Nádtető", "#b39a68",  "zoldteto", "Zöldtető", "#6f8f4f"));
        /// <summary>Colours offered for floors and walls, and for roofs.</summary>
        public static readonly string[] Paints = { "#f5efe2", "#f3e6d2", "#ffffff", "#e8e4da", "#dfe6dc", "#c7d3c4", "#8aa58c", "#4f6f63", "#d5dfe6", "#a9bccb", "#5f7f9a", "#44597a", "#f2dfe3", "#e6d3cb", "#d9a58f", "#c98f73", "#b0664a", "#7a2f3d", "#e8c86a", "#d9a441", "#d8b98f", "#c99f70", "#a8794e", "#6b4a35", "#c3b7d6", "#8a8f94", "#5b626b", "#3b3f45" };
        public static readonly string[] RoofColors = { "#a5583f", "#8f4a36", "#b86f4c", "#7a3a2f", "#c98f5a", "#5b626b", "#3b3f45", "#7d858c", "#8a6a4b", "#5f4632", "#b39a68", "#5a6f6a", "#44597a", "#6f8f4f", "#ded3bd" };
    }

    /// <summary>Tables of the character editor that no other part needs.</summary>
    public sealed class LookTables
    {
        public List<List<string>> LASHES, LINERS, SHADOW_STYLES, LIP_STYLES, BLUSH_STYLES, JEWELS, EARS, WRISTS, RINGS, PATTERNS, UNDER_TOPS, UNDER_LOWS; public List<string> HAIR_GROUPS, LIP_COLORS, SHADOW_COLORS, CLOTH_COLORS, PATTERNED;
        public Map<string> OUTFIT_NAMES; public List<LookDef> LOOKS; public List<ClothDef> CLOTHES;
        static LookTables t; public static LookTables All => t ?? (t = Db.More<LookTables>());
    }
    public sealed class MealSize { public string name, note; }
    public sealed class MealTables { public Map<MealSize> SIZES; static MealTables t; public static MealTables All => t ?? (t = Db.More<MealTables>()); }

    public static class More
    {
        /// <summary>Doorways without a door: only the frame has a colour.</summary>
        public static bool NoLeaf(string variant) => variant == "atjaro" || variant == "ivesatjaro";
        /// <summary>Length of a working day in hours (shiftHours in src/sim/rules.ts).</summary>
        public static double ShiftHours(string career) => Db.Career[career].end - Db.Career[career].start;
        public static readonly (string id, string name, int size)[] EmptyLots = { ("kicsi", "Kis telek (20 × 20)", 20), ("kozepes", "Közepes telek (26 × 26)", 26), ("nagy", "Nagy telek (32 × 32)", 32) };
        /// <summary>Icons of the groups of conversation topics.</summary>
        public static readonly Map<string> GroupIcon = new Map<string> { { "Beszélgetés", "chat" }, { "Vicces", "star" }, { "Kedves", "gift" }, { "Hit", "church" }, { "Romantikus", "heart" }, { "Családi", "people" }, { "Vitás", "close" }, { "Baba", "heart" } };
        /// <summary>Why these clothes are not fit for church (empty: they are).</summary>
        public static string ChurchFault(IEnumerable<string> clothes)
        {
            var o = new Outfit(); foreach (var id in clothes) o.items.Add(new OutfitItem { id = id }); return Db.ChurchWear(new Sim { appearance = new Appearance { outfits = new Map<Outfit> { { "templom", o } } } });
        }
    }
}
