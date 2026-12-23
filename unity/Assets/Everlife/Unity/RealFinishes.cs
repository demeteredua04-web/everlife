using System;
using System.Collections.Generic;
using Everlife.Core;
using UnityEngine;

namespace Everlife.Unity
{
    /// <summary>
    /// Which photographed material stands for which surface of the game in the realistic look, and how it is laid on. The player's colour always stays.
    /// The pictures are below Resources/Photo (Tools/get-photos.mjs): name_c colour, name_n relief, name_r roughness. Without them the surfaces keep their plain look.
    /// </summary>
    public static class RealFinishes
    {
        struct Way { public string photo; public float metres, relief, tone, range, groove, rough, contrast; public bool own, turn; }
        /// <summary>metres: what the photo covers in reality. own: the game's pattern stays and the photo only adds grain. groove: how deep its joints are (m). tone: how much of the photo's own colours comes through. rough: other roughness than the game's. contrast: how strong light and dark spots are. turn: grain along the boards.</summary>
        static Way W(string photo, double metres, bool own = false, double relief = 1, double tone = 0, double range = 1, double groove = 0, double rough = -1, double contrast = 1, bool turn = false) => new Way { photo = photo, metres = (float)metres, own = own, relief = (float)relief, tone = (float)tone, range = (float)range, groove = (float)groove, rough = (float)rough, contrast = (float)contrast, turn = turn };
        static Way Boards(double groove = 0.0012) => W("wood", 1.83, true, 0.8, 0.15, 1, groove, 0.42, 0.8, true);
        static Way Tiles(double rough = 0.2) => W("paint", 1.5, true, 0.25, 0, 0.5, 0.002, rough);
        static Way Paper() => W("paint", 1.5, true, 0.5, 0, 0.4);
        static Way Masonry(double groove = 0.006) => W("concrete", 1.2, true, 1, 0.1, 0.6, groove, -1, 0.35);
        /// <summary>By the game's own pattern.</summary>
        static readonly Dictionary<string, Way> patterns = new Dictionary<string, Way>
        {
            ["parketta"] = Boards(), ["kockaparketta"] = Boards(), ["deszka"] = Boards(), ["sugaras"] = Boards(), ["fonott"] = Boards(), ["fesupadlo"] = Boards(), ["szelesdeszka"] = W("planks", 1.2, false, 0.9, 0.2, 1, 0, 0.45), ["halszalka"] = W("herringbone", 3.4, false, 0.9, 0.2, 1, 0, 0.42),
            ["fa"] = Boards(), ["lamberia"] = Boards(0.003), ["gerenda"] = Boards(0.005), ["kazettasfa"] = Boards(0.003), ["lecfal"] = Boards(0.004), ["wood"] = W("wood", 1.83, false, 0.8, 0.15, 1, 0, 0.45),
            ["csempe"] = Tiles(), ["nagylap"] = Tiles(0.28), ["sakktabla"] = Tiles(), ["hatszog"] = Tiles(), ["mozaik"] = Tiles(), ["mintascsempe"] = Tiles(), ["halpikkely"] = Tiles(), ["csillagcsempe"] = Tiles(), ["metro"] = Tiles(0.14), ["terrazzo"] = W("paint", 1.5, true, 0.1, 0, 0.6, 0, 0.22), ["marvany"] = W("paint", 1.5, true, 0.08, 0, 0.6, 0, 0.14),
            ["szonyegpadlo"] = W("carpet", 0.5, false, 1.4), ["beton"] = W("concrete", 2, false, 0.7, 0.1, 0.6, 0, -1, 0.35), ["kavics"] = W("gravel", 2.25, false, 1.4, 0.4), ["tegla"] = W("bricks", 3, false, 1.2, 0.25, 1, 0, -1, 0.6), ["meszelttegla"] = Masonry(), ["padlotegla"] = Masonry(0.004), ["termesko"] = Masonry(0.01), ["terko"] = Masonry(0.004), ["kotomb"] = Masonry(0.008),
            ["cserep"] = W("rooftiles", 2.5, false, 1.3, 0.3, 1, 0, -1, 0.5), ["hodfarku"] = Masonry(0.01), ["pala"] = Masonry(0.008), ["zsindely"] = Boards(0.008), ["nad"] = W("carpet", 0.8, true, 1.5, 0, 1, 0.01), ["zoldteto"] = W("lawn", 2, false, 1.5, 0.5), ["vakolat"] = W("plaster", 2, false, 0.8, 0.1), ["sima"] = W("paint", 1.5, false, 0.6, 0, 0.5),
            ["szelescsik"] = Paper(), ["csikos"] = Paper(), ["mintas"] = Paper(), ["viragos"] = Paper(), ["damaszt"] = Paper(), ["indas"] = Paper(), ["csillagos"] = Paper(), ["mertani"] = Paper(), ["rozsas"] = Paper(), ["madaras"] = Paper(), ["nepi"] = Paper(), ["felhos"] = Paper(), ["akvarell"] = Paper(), ["kockas"] = Paper(), ["pottyos"] = Paper(),
        };
        /// <summary>By kind of finish, for furniture without a pattern.</summary>
        static readonly Dictionary<string, Way> kinds = new Dictionary<string, Way> { ["szovet"] = W("fabric", 0.27, false, 1), ["matt"] = W("paint", 1.5, false, 0.3, 0, 0.5), ["bor"] = W("leather", 0.4, false, 1, 0, 1, 0, 0.42) };
        static readonly int Photo = Shader.PropertyToID("_Photo"), PhotoN = Shader.PropertyToID("_PhotoN"), PhotoR = Shader.PropertyToID("_PhotoR"), BaseColor = Shader.PropertyToID("_BaseColor");
        static readonly Dictionary<string, Texture> files = new Dictionary<string, Texture>(StringComparer.Ordinal); static Shader shader; public static Shader Shader => shader != null ? shader : shader = Resources.Load<Shader>("Shaders/Real");
        static Texture File(string n) { if (!files.TryGetValue(n, out var t)) files[n] = t = Resources.Load<Texture2D>("Photo/" + n); return t; }
        const string Lawn = "#7d9f56";

        /// <summary>A little greyer: under a low orange sun the pure red of roof tiles would glow.</summary>
        static Color Weathered(Color c, float how) { float g = c.grayscale; return Color.Lerp(c, new Color(g, g, g, c.a), how); }
        /// <summary>The realistic material, or null if this surface has none. kind: the first word of its name. laid: it has coordinates of its own (floor, wall, roof), one repeat being metres long. own: paints the game's pattern in the player's colour.</summary>
        public static Material Of(in Art.Finish f, string kind, bool laid, Vector2 rep, float metres, Func<string, string, Texture> own)
        {
            if (!RealLook.On || f.Transparent || f.emission != null) return null; Way w;
            if (f.texture != null) { if (!f.texture.StartsWith("surface/", StringComparison.Ordinal) || !patterns.TryGetValue(f.texture.Substring(8), out w)) return null; } else if (!kinds.TryGetValue(kind ?? "", out w)) return null;
            if (laid && f.tint == Lawn) w = W("lawn", 2, false, 1.4, 0.35, 0.5); if (w.own && (!laid || f.tint == null)) return null;
            var c = File(w.photo + "_c"); if (c == null) return null; var m = new Material(Shader) { name = "real " + kind + " " + f.texture + " " + (f.tint ?? f.color), enableInstancing = true, doubleSidedGI = f.twoSided };
            m.SetTexture(Photo, c); m.SetTexture(PhotoN, File(w.photo + "_n")); m.SetTexture(PhotoR, File(w.photo + "_r")); if (w.own) m.SetTexture("_BaseMap", own(f.texture, f.tint)); m.SetColor(BaseColor, w.own ? Color.white : Weathered(Convert.Hex(f.tint ?? f.color), f.texture == "cserep" ? 0.3f : 0)); m.SetFloat("_Smoothness", 1 - (w.rough >= 0 ? w.rough : (float)f.rough)); m.SetFloat("_Metallic", (float)f.metal);
            m.SetFloat("_Relief", w.relief); m.SetFloat("_Tone", w.tone); m.SetFloat("_Range", w.range); m.SetFloat("_Contrast", w.contrast); m.SetFloat("_Turn", w.turn ? 1 : 0); m.SetFloat("_Cull", f.twoSided ? 0 : 2); m.SetFloat("_Way", laid ? 1 : 2); m.SetFloat("_Scale", (laid ? metres : 1) / w.metres); m.SetFloat("_Groove", w.own ? w.groove : 0); m.SetFloat("_Metres", metres); if (laid) m.SetTextureScale("_BaseMap", rep); return m;
        }
    }
}
