using System;
using System.Collections.Generic;
using Everlife.Core;

namespace Everlife.People
{
    // Counterpart of the helpers in src/data/looks.ts and src/data/wardrobe.ts: the final face and body values,
    // and what may not be seen on the young. The clothes cut from the body itself (SEWING, UNDER) are read by Wardrobe in Sewing.cs.

    public static class Looks
    {
        sealed class HairLine { public string id; public HairCut s; }
        sealed class HairCut { public double? sides; public HairTie tie; }
        sealed class Extra { public List<HairLine> HAIRS; }
        sealed class Loaded { public Extra x; public object of; public Map<HairCut> hair = new Map<HairCut>(); public Map<PartDef> part = new Map<PartDef>(); public HashSet<string> patterned; }
        static Loaded last; static readonly object Gate = new object();
        static Loaded D
        {
            get
            {
                var l = last; if (l != null && ReferenceEquals(l.of, Db.T)) return l;
                lock (Gate)
                {
                    if (last != null && ReferenceEquals(last.of, Db.T)) return last; l = new Loaded { x = Db.More<Extra>(), of = Db.T, patterned = new HashSet<string>(Db.T.PATTERNED) };
                    foreach (var h in l.x.HAIRS) l.hair[h.id] = h.s; foreach (var p in Db.T.PARTS) l.part[p.id] = p; return last = l;
                }
            }
        }
        /// <summary>The PARTS entry of this name (face, eyes, nose, mouth, ears, brows, body).</summary>
        public static PartDef PartOf(string id) => D.part[id];
        /// <summary>Older pieces whose pattern shows only on request.</summary>
        public static bool Patterned(string id) => D.patterned.Contains(id);
        /// <summary>Length of the hair on the sides, 1 when the style does not say.</summary>
        public static double Sides(string hair) => D.hair[hair]?.sides ?? 1;
        public static bool Tied(string hair) => D.hair[hair]?.tie != null;
        /// <summary>felso, also, egybe, cipo, zokni, kabat, fej; empty for unknown pieces.</summary>
        public static string Slot(string id) => Db.Cloth[id]?.slot ?? "";

        static readonly HashSet<string> YoungStages = new HashSet<string> { "ujszulott", "ovodas", "kisiskolas", "kamasz" };
        /// <summary>Children and teenagers: some clothes are replaced on them (Db.T.YOUNG), underwear is always the full set.</summary>
        public static bool IsYoung(string stage) => YoungStages.Contains(stage);
        public static bool IsKid(string stage) => stage == "ujszulott" || stage == "ovodas" || stage == "kisiskolas";

        /// <summary>The final value of a slider: chosen basic type + own adjustment.</summary>
        public static Func<string, double> FinalMorph(Appearance a)
        {
            var b = new Dictionary<string, double>(StringComparer.Ordinal);
            foreach (var part in Db.T.PARTS) { var p = Preset(part, a.presets[part.id]); if (p?.m != null) foreach (var x in p.m) b[x.Key] = x.Value; }
            var own = a.morphs; return k => (b.TryGetValue(k, out double v) ? v : 0) + own[k];
        }
        static PresetDef Preset(PartDef p, string id) { foreach (var x in p.presets) if (x.id == id) return x; return null; }
        /// <summary>What the chosen basic type of a part adds to one slider.</summary>
        public static double PresetMorph(Appearance a, string part, string k) => Preset(PartOf(part), a.presets[part])?.m?[k] ?? 0;
    }
}
