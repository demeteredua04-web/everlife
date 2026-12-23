using System;
using System.Collections.Generic;
using System.Globalization;
using Everlife.Core;
using UnityEngine;

namespace Everlife.Unity
{
    /// <summary>
    /// Turns the game's description of a surface (Art.Finish, or a building material name from Building/Parts.cs) into a Unity material.
    /// Each different surface exists once. The templates in Resources/Materials are made by the project setup, so builds contain the right shader versions.
    /// </summary>
    public sealed class Finishes
    {
        public readonly Art art; readonly Dictionary<string, Material> made = new Dictionary<string, Material>(StringComparer.Ordinal), named = new Dictionary<string, Material>(StringComparer.Ordinal); readonly Dictionary<string, RenderTexture> tinted = new Dictionary<string, RenderTexture>(StringComparer.Ordinal);
        readonly Dictionary<string, Material> templates = new Dictionary<string, Material>(); readonly Material painter; struct Glow { public Material m; public Color c; public float day, night; } readonly List<Glow> glows = new List<Glow>(); double dark = -1;
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor"), Emission = Shader.PropertyToID("_EmissionColor"), Tint = Shader.PropertyToID("_Tint");
        public Finishes(Art art) { this.art = art; painter = new Material(Resources.Load<Shader>("Shaders/Tint")); }
        Material Template(string n) { if (!templates.TryGetValue(n, out var m)) templates[n] = m = Resources.Load<Material>("Materials/" + n); return m; }

        /// <summary>A building material by its name, e.g. "wall|tegla|#b0664a".</summary>
        public Material Named(string name)
        {
            if (named.TryGetValue(name, out var m)) return m; var f = name.Split('|'); Art.Finish x; int k = 2; Vector2 rep = new Vector2(1, 1);
            switch (f[0])
            {
                case "floor": x = art.SurfaceOf(f[1], f[2], true); k = 3; break; case "wall": x = art.SurfaceOf(f[1], f[2], false); k = 3; break; case "roof": x = art.RoofOf(f[1], f[2]); k = 3; break;
                case "stained": x = art.FinishOf("uvegablak", f[1]); break; default: x = art.FinishOf(f[0], f[1]); break;
            }
            for (; k < f.Length; k++)
            {
                if (f[k] == "2s") x.twoSided = true; else if (f[k].StartsWith("rough=", StringComparison.Ordinal)) x.rough = Num(f[k].Substring(6));
                else if (f[k].StartsWith("rep=", StringComparison.Ordinal)) { var p = f[k].Substring(4).Split(','); rep = new Vector2((float)Num(p[0]), (float)Num(p[1])); }
            }
            bool laid = f[0] == "floor" || f[0] == "wall" || f[0] == "roof"; return named[name] = RealFinishes.Of(x, f[0], laid, rep, laid && x.texture != null ? (float)(art.textures[x.texture]?.metres ?? 1) : 1, Tinted) ?? Of(x, rep.x, rep.y);
        }
        /// <summary>A piece of furniture: look = its kind of material (wood, fabric, metal …).</summary>
        public Material For(string look, in Art.Finish f)
        {
            if (!RealLook.On) return Of(f); string key = "@" + look + "|" + f.color + "|" + f.tint + "|" + f.texture + "|" + T(f.rough) + "|" + T(f.metal) + "|" + T(f.opacity) + "|" + f.emission + (f.twoSided ? "|2" : ""); if (!named.TryGetValue(key, out var m)) named[key] = m = RealFinishes.Of(f, look, false, Vector2.one, 1, Tinted) ?? Of(f); return m;
        }
        static double Num(string s) => double.Parse(s, CultureInfo.InvariantCulture);
        static string T(double v) => v.ToString("R", CultureInfo.InvariantCulture);

        public Material Of(in Art.Finish f, float repX = 1, float repY = 1)
        {
            string key = string.Join("|", f.color, f.texture, f.tint, T(f.rough), T(f.metal), T(f.opacity), f.twoSided ? "2" : "1", f.writeDepth ? "z" : "", f.emission, T(f.glow), f.bump, repX.ToString(CultureInfo.InvariantCulture), repY.ToString(CultureInfo.InvariantCulture));
            if (made.TryGetValue(key, out var m)) return m;
            m = new Material(Template(f.Transparent ? "Glass" : f.emission != null ? "Glow" : f.bump != null ? "Cloth" : "Solid")) { name = key, enableInstancing = true };
            if (RealLook.On && !f.Transparent && f.bump == null) m.shader = RealFinishes.Shader; // lights both sides of leaves, lamp shades and curtains
            m.SetColor(BaseColor, Convert.Hex(f.color, (float)f.opacity)); m.SetFloat("_Smoothness", 1 - (float)f.rough); m.SetFloat("_Metallic", (float)f.metal); m.SetFloat("_Cull", f.twoSided ? 0 : 2); m.doubleSidedGI = f.twoSided; if (f.Transparent) m.SetFloat("_ZWrite", f.writeDepth ? 1 : 0);
            Texture t = f.texture == null ? null : f.tint != null ? Tinted(f.texture, f.tint) : (Texture)Files.Picture(f.texture); if (t != null) { m.SetTexture("_BaseMap", t); m.SetTextureScale("_BaseMap", new Vector2(repX, repY)); }
            if (f.bump != null && !f.Transparent && f.emission == null) { var n = art.textures[f.bump]?.normal; if (n != null) { m.SetTexture("_BumpMap", Files.Picture(System.IO.Path.ChangeExtension(n, null))); m.SetFloat("_BumpScale", (float)f.bumpScale); m.EnableKeyword("_NORMALMAP"); } }
            if (f.emission != null && !f.Transparent)
            {
                m.EnableKeyword("_EMISSION"); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeDirectEmission; bool own = f.emission == "texture"; if (own && t != null) m.SetTexture("_EmissionMap", t); var g = new Glow { m = m, c = own ? Color.white : Convert.Hex(f.emission).linear, day = (float)f.glow, night = (float)f.glowNight }; glows.Add(g); Light(g);
            }
            return made[key] = m;
        }
        void Light(in Glow g) => g.m.SetColor(Emission, g.c * Mathf.Lerp(g.day, g.night, (float)Math.Max(0, dark)));
        /// <summary>How dark it is (0 to 1): lamp shades light up. Cheap to call every frame.</summary>
        public void Dark(double d) { if (Math.Abs(d - dark) < 0.004) return; dark = d; foreach (var g in glows) Light(g); }

        /// <summary>A pattern in the player's colour, painted once by the graphics card (formula at the top of Core/Art.cs).</summary>
        Texture Tinted(string texture, string color)
        {
            string k = texture + color; if (tinted.TryGetValue(k, out var r) && r != null) { if (!r.IsCreated()) Paint(r, texture, color); return r; }
            var s = Files.Picture(texture); if (s == null) return null; r = new RenderTexture(s.width, s.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { name = k, useMipMap = true, autoGenerateMips = false, wrapMode = TextureWrapMode.Repeat, anisoLevel = 4, filterMode = FilterMode.Trilinear }; Paint(r, texture, color); return tinted[k] = r;
        }
        void Paint(RenderTexture r, string texture, string color) { Js.HexToRgb(color, out int a, out int b, out int c); painter.SetVector(Tint, new Vector4(a / 255f, b / 255f, c / 255f, 1)); var was = RenderTexture.active; Graphics.Blit(Files.Picture(texture), r, painter); r.GenerateMips(); RenderTexture.active = was; }
        /// <summary>Phones may throw painted textures away while the game is in the background; call this when it comes back.</summary>
        public void Restore() { foreach (var p in tinted) if (p.Value != null && !p.Value.IsCreated()) { int i = p.Key.LastIndexOf('#'); Paint(p.Value, p.Key.Substring(0, i), p.Key.Substring(i)); } }
    }
}
