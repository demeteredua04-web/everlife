using System;
using System.Collections.Generic;
using System.Globalization;
using Everlife.Core;

namespace Everlife.People
{
    // Port of src/render/people/fabric.ts: fabrics and patterns are computed, not painted. In the browser a shader does this for every pixel
    // from the vertex data of the sewn pieces (aF, aCut, aRib, aTint, aTwo); SHADERS-clothes.md describes that shader completely.
    //   Fabrics.cs         the list of fabrics and patterns, material names
    //   Fabrics.Weave.cs   the same formulas in C#, and Paint/Relief, which bake a piece of cloth into an image (for phones, or menu pictures)
    // Material name: "szovet|fab|pattern|order|flags|cover": order = layer (depth offset -60 * order), flags = "t" (seam in the seam colour)
    // and/or "r" (ribbed edges) or "-", cover = opacity of sheer stockings seen straight on.
    public static partial class Fabrics
    {
        /// <summary>Surface of a fabric: roughness, sheen strength, strength of reflections (env: kept from the source, but three.js never used it, see SHADERS-clothes.md).</summary>
        public sealed class Look { public readonly double rough, sheen, env; public Look(double r, double s, double e) { rough = r; sheen = s; env = e; } }
        public static readonly IReadOnlyDictionary<string, Look> Looks = new Dictionary<string, Look>
        {
            ["pamut"] = new Look(0.9, 0, 0.9), ["bordas"] = new Look(0.92, 0.1, 0.8), ["kotott"] = new Look(0.96, 0.25, 0.7), ["csavart"] = new Look(0.96, 0.25, 0.7), ["farmer"] = new Look(0.9, 0, 0.9), ["szaten"] = new Look(0.34, 0.3, 1.2), ["bor"] = new Look(0.4, 0, 1.2), ["gyapju"] = new Look(0.98, 0.4, 0.6),
            ["pufi"] = new Look(0.5, 0, 1.1), ["szovet"] = new Look(0.86, 0.1, 0.9), ["sport"] = new Look(0.62, 0.1, 1), ["barany"] = new Look(1, 0.6, 0.6), ["csipke"] = new Look(0.85, 0.1, 0.9), ["harisnya"] = new Look(0.5, 0.2, 0.9), ["selyem"] = new Look(0.45, 0.2, 1.1)
        };
        /// <summary>All patterns; the place in the list is the pattern's number.</summary>
        public static readonly string[] PatternIds = { "sima", "pottyos", "csikos", "hajszal", "kockas", "skot", "viragos", "aprovirag", "cseresznye", "csillagos", "oldalcsik", "halszalka" };
        /// <summary>Number of a pattern; unknown ones are plain (0).</summary>
        public static int PatternNo(string pat) => Math.Max(0, Array.IndexOf(PatternIds, pat));

        /// <summary>What a fabric material is made of.</summary>
        public sealed class Spec
        {
            public string fab, pat; public int order; public bool trim, rib; public double cover = 0.35;
            public Look Look => Looks[fab];
            /// <summary>Lace is cut out (alpha test 0.5).</summary>
            public bool Lace => fab == "csipke";
            /// <summary>Sheer stockings are blended and do not write depth.</summary>
            public bool Sheer => fab == "harisnya"; public int DepthUnits => -order * 60;
        }
        /// <summary>Name of the material (fabricMat in the browser game).</summary>
        public static string FabricMat(string fab, string pat, int order, bool trim = false, bool rib = false, double cover = 0.35) => "szovet|" + fab + "|" + PatternIds[PatternNo(pat)] + "|" + order.ToString(CultureInfo.InvariantCulture) + "|" + (trim ? rib ? "tr" : "t" : rib ? "r" : "-") + "|" + cover.ToString("0.00", CultureInfo.InvariantCulture);
        /// <summary>The settings in a material name; null if it is not a fabric.</summary>
        public static Spec Parse(string material)
        {
            var p = material?.Split('|'); if (p == null || p.Length != 6 || p[0] != "szovet" || !Looks.ContainsKey(p[1])) return null; return new Spec { fab = p[1], pat = p[2], order = int.Parse(p[3], CultureInfo.InvariantCulture), trim = p[4].IndexOf('t') >= 0, rib = p[4].IndexOf('r') >= 0, cover = double.Parse(p[5], CultureInfo.InvariantCulture) };
        }
    }
}
