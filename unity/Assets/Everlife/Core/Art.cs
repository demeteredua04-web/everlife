// THE TINT FORMULA (paint "tint", Texture.tint)
//   T  = the texture file's raw numbers, 0..1. Import it as data: sRGB off, "alpha is transparency" off.
//        RGB = the part of the pattern that does not depend on the colour, A = how much of the colour shows there.
//   c  = the tint colour's sRGB numbers, 0..1, straight from the hex text (#ff8000 -> 1, 0.502, 0). NOT converted to linear.
//   s  = clamp01(T.rgb + T.a * c)      the finished pixel, in sRGB numbers, the same T.a for all three channels
//   albedo = sRGBToLinear(s)           per channel: s <= 0.04045 ? s / 12.92 : pow((s + 0.055) / 1.055, 2.4)
//   Nothing else is multiplied in, and T.a is never opacity.
// In Unity's linear colour space a Color property is converted on its way to the shader: pass c with SetVector, or mark it so
// that it is not converted. The formula holds pixel by pixel. The browser smooths and shrinks the finished picture in linear
// light, so for the same look from afar draw s once into an sRGB render texture with mip maps (output albedo; the target
// converts back) and use that as an ordinary texture. Using the formula directly after filtering T is cheaper, but patterns
// with strong contrast come out a little darker in the distance.
//
// THE OTHER PAINTS
//   "color"   : albedo = sRGBToLinear(color) * (texture ? sRGBToLinear(texture.rgb) : 1)       (wood is the only such texture)
//   "emission": albedo = sRGBToLinear(look.color); the paint's colour is the own light
//   none      : albedo = sRGBToLinear(texture.rgb)
//   own light = sRGBToLinear(emission colour) * glow, or albedo * glow when emission is "texture"
//   glow at darkness d (0 day .. 1 night) = glow + (glowNight - glow) * d
//   bump      : height picture; three.js bends the light by the height difference between neighbouring screen pixels, scaled with
//               bumpScale. Texture.normal is a normal map close to that for a surface seen from near; there is no exact one.
using System;
using System.Collections.Generic;

namespace Everlife.Core
{
    /// <summary>
    /// The list of all static art (Models/art.json, written by Tools/export-art): which model file an object shows in its
    /// present state, and what every piece of its surface looks like in the colours the player chose.
    ///
    /// A model file has one node per <see cref="Look"/>, named after it. Inside a node the paints follow each other: the first
    /// paint owns the first <c>verts</c> vertices and <c>tris</c> triangles, the next one the following ones, and so on.
    /// So a node can be drawn in one go with vertex colours, or be split.
    /// </summary>
    public sealed class Art
    {
        /// <summary>How a surface behaves, without its colour.</summary>
        public sealed class Look
        {
            public double rough, metal, opacity = 1, bumpScale;
            /// <summary>Strength of the own light by day and in the dark; the game fades between the two with the daylight.</summary>
            public double glow; public double? glowNight;
            public bool twoSided, writeDepth = true;
            /// <summary>Names in <see cref="textures"/>. Coordinates are in the model.</summary>
            public string texture, bump;
            /// <summary>What the paint's colour does: "color", "tint", "emission" or null (nothing). See the top of the file.</summary>
            public string paint;
            /// <summary>Fixed base colour (white if null).</summary>
            public string color;
            /// <summary>Colour of the own light, or "texture": lights with its own picture.</summary>
            public string emission;
        }
        /// <summary>The colour of a run of triangles: a colour slot of the object, lightened or darkened step by step, or a fixed colour.</summary>
        public sealed class Paint { public int? slot; public double[] shade; public string color; public int verts, tris; }
        public sealed class Part { public string look; public List<Paint> paints; }
        public sealed class Model
        {
            /// <summary>File below Models/.</summary>
            public string file; public int bytes, tris, verts;
            /// <summary>min x y z, max x y z in metres.</summary>
            public double[] box; public bool noShadow; public List<Part> parts;
        }
        public sealed class Texture
        {
            /// <summary>File below Textures/. A height picture has a normal map made from it as well.</summary>
            public string file, normal; public int w, h;
            /// <summary>srgb: an ordinary picture. Otherwise it is data and must be imported without sRGB conversion.</summary>
            public bool tint, srgb, repeat, height;
            /// <summary>Surfaces: one picture covers this many metres.</summary>
            public double metres;
        }
        public sealed class Switch { public int slot; public string color, model; }
        public sealed class Obj
        {
            public int slots; public string model; public List<string> steps; public List<Switch> switches;
            /// <summary>For old saves with fewer colours: slot -> the slot used instead.</summary>
            public Map<int> missing;
        }
        public sealed class Food { public List<string> steps; public string plate, mould; }
        public sealed class Church { public string outer, inner, floor; }
        public sealed class Surface { public string texture; public double floorRough, wallRough, roofRough, roofMetal; }
        public sealed class Pattern { public string id, name, color; }

        public Map<Look> looks; public Map<Surface> surfaces; public Map<Texture> textures; public Map<Obj> objects; public Map<Food> foods; public Map<Church> churches; public Map<Model> models;
        public List<Pattern> floors, walls, roofs;
        public static Art Load(string json) => Json.Read<Art>(json);

        // ---- answers ----
        /// <summary>Everything a shader needs to know about one material. Colours are sRGB hex.</summary>
        public struct Finish
        {
            /// <summary>Base colour; multiplies the texture unless that is a tint texture.</summary>
            public string color;
            /// <summary>Name in <see cref="textures"/> or null.</summary>
            public string texture;
            /// <summary>Colour for the tint texture, or null when the texture is an ordinary picture.</summary>
            public string tint;
            public double rough, metal, opacity; public bool twoSided, writeDepth;
            /// <summary>Own light: a colour, "texture" (its own finished picture) or null; and its strength by day and at night.</summary>
            public string emission; public double glow, glowNight;
            /// <summary>Height picture (name in textures) or null, and its strength.</summary>
            public string bump; public double bumpScale;
            public bool Transparent => opacity < 1;
        }
        /// <summary>A run of triangles of a model file in one finish: node <see cref="look"/>, counted from the start of that node.</summary>
        public struct Piece { public string look; public int firstVert, verts, firstTri, tris; public Finish finish; }
        /// <summary>One small brush stroke of the picture on the easel: a box w*h*d at x y z, turned by rx and rz (three.js XYZ order), look "matt".</summary>
        public struct Dab { public string color; public double w, h, d, x, y, z, rx, rz; }

        /// <summary>Low versions of columns and pillars for the cut-away view of churches.</summary>
        public static string Low(string defId) => defId == "oszlop" || defId == "piller" ? defId + "_t" : defId;

        /// <summary>Name of the model an object shows (key in <see cref="models"/>). The easel's picture and the mould on food come on top: <see cref="Painting"/>, <see cref="Extra"/>.</summary>
        public string ModelOf(string defId, IList<string> colors, ObjState state)
        {
            if (defId == "etel") { var l = Dish(state).steps; return l[Math.Max(1, Math.Min(state?.portions ?? 6, l.Count)) - 1]; }
            var o = objects[defId]; if (o == null) return null;
            if (o.switches != null && colors != null) foreach (var s in o.switches) if (s.slot < colors.Count && colors[s.slot] == s.color) return s.model;
            if (state != null) switch (defId)
                {
                    case "agyas": if (state.stage != 0) return o.steps[Math.Max(0, Math.Min(o.steps.Count - 1, Js.Floor(state.growth / 25)))]; break;
                    case "gyertyatarto": return o.steps[Math.Max(0, state.art) % o.steps.Count];
                    case "postalada": if (state.art != 0) return o.steps[1]; break;
                }
            return o.model;
        }
        Food Dish(ObjState s) => foods[s?.food ?? "porkolt"] ?? foods["porkolt"];
        /// <summary>A second model drawn at the same place (mould on spoilt food), or null.</summary>
        public string Extra(string defId, ObjState state) => defId == "etel" && state != null && state.bad ? Dish(state).mould : null;
        /// <summary>The bite-sized helping people eat from.</summary>
        public string Plate(string food) => (foods[food] ?? foods["porkolt"]).plate;

        static readonly string[] DabColors = { "#6d8fb0", "#e09a4a", "#8aa58c", "#c9745a", "#e6c34a", "#8a62a8", "#dd8fa8" };
        /// <summary>The nine strokes of the easel's picture; every finished painting (state.art) looks different.</summary>
        public static Dab[] Painting(ObjState state)
        {
            int art = state == null || state.art == 0 ? 1 : state.art; var r = Js.Rng((uint)(20 + art * 7)); var l = new Dab[9];
            for (int i = 0; i < 9; i++) { var d = new Dab { color = DabColors[Js.Floor(r() * 7)] }; d.w = 0.12 + r() * 0.3; d.h = 0.05 + r() * 0.16; d.d = 0.004; d.x = (r() - 0.5) * 0.26; d.y = 1.22 + (r() - 0.5) * 0.5; d.z = 0.037 - (r() - 0.5) * 0.004; d.rx = -0.1; d.rz = (r() - 0.5) * 0.5; l[i] = d; }
            return l;
        }

        /// <summary>All pieces of a model in the given colours, node by node in file order. defId may be null (churches, food).</summary>
        public List<Piece> Pieces(string model, string defId, IList<string> colors)
        {
            var r = new List<Piece>(); foreach (var p in models[model].parts) { int v = 0, t = 0; foreach (var q in p.paints) { r.Add(new Piece { look = p.look, firstVert = v, verts = q.verts, firstTri = t, tris = q.tris, finish = FinishOf(p.look, ColorOf(q, defId, colors)) }); v += q.verts; t += q.tris; } }
            return r;
        }
        /// <summary>The colour of a paint on an object with these colours; null if the surface has no colour of its own.</summary>
        public string ColorOf(Paint p, string defId, IList<string> colors)
        {
            if (p.slot == null) return p.color; string c = SlotColor(defId, p.slot.Value, colors);
            if (p.shade != null) foreach (double k in p.shade) c = Js.Shade(c, k); return c;
        }
        string SlotColor(string defId, int slot, IList<string> colors)
        {
            if (colors != null && slot < colors.Count) return colors[slot]; var m = defId == null ? null : objects[defId]?.missing; string k = slot.ToString();
            return colors != null && m != null && m.Has(k) ? SlotColor(defId, m[k], colors) : "#ffffff"; // three.js shows a missing colour as white
        }
        public Finish FinishOf(string look, string color)
        {
            var l = looks[look]; var f = new Finish { color = l.color ?? "#ffffff", rough = l.rough, metal = l.metal, opacity = l.opacity, twoSided = l.twoSided, writeDepth = l.writeDepth, texture = l.texture, bump = l.bump, bumpScale = l.bumpScale, emission = l.emission, glow = l.glow, glowNight = l.glowNight ?? l.glow };
            if (l.paint == "color") f.color = color; else if (l.paint == "tint") f.tint = color; else if (l.paint == "emission") f.emission = color; return f;
        }

        /// <summary>Floor and wall covering. Tiles and parquet are shinier on the floor.</summary>
        public Finish SurfaceOf(string pattern, string color, bool floor) { var s = surfaces[pattern] ?? surfaces["sima"]; return new Finish { color = "#ffffff", tint = color, texture = s.texture, rough = floor ? s.floorRough : s.wallRough, opacity = 1, writeDepth = true }; }
        public Finish RoofOf(string pattern, string color) { var s = surfaces[pattern] ?? surfaces["sima"]; return new Finish { color = "#ffffff", tint = color, texture = s.texture, rough = s.roofRough, metal = s.roofMetal, opacity = 1, twoSided = true, writeDepth = true }; }
    }
}
