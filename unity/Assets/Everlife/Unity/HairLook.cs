using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;
using Everlife.People;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Everlife.Unity
{
    /// <summary>
    /// Materials for hair, beards, brows and jewellery, by the names used in People (HairMaker, Person, Jewels). Each exists once and is shared by everybody.
    /// Colours of hair, beards, brows and the stole are in the meshes (vertex colours, linear light; PeopleLooks.Shape renames aTint), so there are few materials.
    /// </summary>
    public sealed class HairLook
    {
        readonly Dictionary<string, Material> made = new Dictionary<string, Material>(StringComparer.Ordinal); readonly List<Material> own = new List<Material>(); readonly Dictionary<string, Texture2D> pictures = new Dictionary<string, Texture2D>(StringComparer.Ordinal);
        readonly Task<HairTexture> painting; readonly Task<HairSheet> fine; Shader hair, beard; Material solid; bool lite;
        sealed class Pixels { public byte[] rgba; public int w, h; } readonly IPictures files; readonly ConcurrentDictionary<string, Pixels> ready = new ConcurrentDictionary<string, Pixels>(); readonly ConcurrentDictionary<string, bool> used = new ConcurrentDictionary<string, bool>();

        /// <param name="files">Where the beard and brow pictures come from (Unity/Pictures.cs).</param>
        public HairLook(IPictures files) { this.files = files; HairMaker.Real = RealLook.Trial; if (!RealLook.Trial) { painting = Task.Run(HairTexture.Paint); return; } fine = Task.Run(HairSheet.Paint); RenderPipelineManager.beginCameraRendering += Grain; }
        static readonly int Step = Shader.PropertyToID("_HairStep");
        /// <summary>Realistic look: half covered pixels of hair are drawn in some pictures and left out in others, and TAA makes a soft edge of it. Where a camera has no TAA (small pictures), -1 = plain cut.</summary>
        static void Grain(ScriptableRenderContext _, Camera c) => Shader.SetGlobalFloat(Step, c.TryGetComponent<UniversalAdditionalCameraData>(out var x) && x.antialiasing == AntialiasingMode.TemporalAntiAliasing ? Time.frameCount % 64 : -1);

        /// <summary>Optional, on any thread, before Of: decodes the picture of a beard or brow material, so that the main thread does not have to. Other names are ignored.</summary>
        public void Prepare(string materialName) { if (IsBeard(materialName, out var f) && !used.ContainsKey(f[1]) && !ready.ContainsKey(f[1])) ready[f[1]] = Load(f[1]); }
        /// <summary>festett|picture|haj or szor|cut|order|plain</summary>
        static bool IsBeard(string name, out string[] f) { f = null; if (name == null || !name.StartsWith("festett|", StringComparison.Ordinal)) return false; f = name.Split('|'); return f.Length > 4 && (f[2] == "haj" || f[2] == "szor"); }

        /// <summary>The simpler hair for phones: no hair directions, no reflections, plain cut at the edges. May be switched at any time.</summary>
        public bool Lite { get => lite; set { if (lite == value) return; lite = value; foreach (var m in own) Detail(m); } }
        void Detail(Material m) { if (lite) m.EnableKeyword("_LITE"); else m.DisableKeyword("_LITE"); }

        /// <summary>Main thread. The material of that name, or null if the name belongs to something else (skin, clothes, …).</summary>
        public Material Of(string materialName)
        {
            if (materialName == null) return null; if (made.TryGetValue(materialName, out var m)) return m; var f = materialName.Split('|');
            switch (f[0])
            {
                case HairMaker.Material: m = Hair(); break;
                case "festett": m = IsBeard(materialName, out f) ? Beard(f[1], int.Parse(f[4], CultureInfo.InvariantCulture), f[2] == "szor") : null; break;
                case "stola": m = Stole(); break;
                case "ekszer-fem": m = Metal(f[1], 0.26f, 0.72f, false); break; case "ekszer-gyongy": m = Metal(f[1], 0.22f, 0, false); break; case "ekszer-ko": m = Metal(f[1], 0.18f, 0, false); break;
                case "gyuru-fem": m = Metal(f[1], 0.25f, 0.72f, true); break; case "gyuru-ko": case "gyuru-kristaly": m = Metal(f[1], 0.12f, 0, true); break;
            }
            if (m != null) { m.name = materialName; made[materialName] = m; } return m;
        }

        Material New(ref Shader s, string file) { if (s == null) s = Resources.Load<Shader>("Shaders/" + file); var m = new Material(s); own.Add(m); Detail(m); return m; }
        Material Hair()
        {
            if (fine != null) return FineHair(); var t = painting.Result; var m = New(ref hair, "Hair"); // waits only if the first person comes before the picture is painted
            m.SetTexture("_BaseMap", Make("haj", t.color, HairTexture.Width, HairTexture.Height, false, TextureWrapMode.Clamp, 8)); m.SetTexture("_BumpMap", Make("haj irány", t.normal, HairTexture.Width, HairTexture.Height, true, TextureWrapMode.Clamp, 8)); return m;
        }
        Material FineHair()
        {
            var p = fine.Result; var m = New(ref hair, "Hair"); var t = new Texture2D(HairSheet.Width, HairSheet.Height, TextureFormat.RGBA32, HairSheet.Levels, true) { name = "haj, valódi", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, anisoLevel = 8 }; for (int i = 0; i < p.levels.Length; i++) t.SetPixelData(p.levels[i], i); t.Apply(false, true); m.SetTexture("_BaseMap", t); m.SetFloat("_Hairs", 1); return m;
        }
        /// <summary>The priest's stole: vertex colours, both sides, no picture. (URP's own Lit shader knows no vertex colours.)</summary>
        Material Stole() { var m = New(ref hair, "Hair"); m.SetFloat("_Smoothness", 0.4f); m.SetFloat("_Lift", -1); m.SetFloat("_DepthUnits", -850); return m; }

        Material Beard(string picture, int order, bool brows)
        {
            var m = New(ref beard, "Beard"); var t = Unpacked(picture); if (t != null) m.SetTexture("_BaseMap", t); m.SetFloat("_DepthUnits", -60 * order); if (!brows) return m; // the shader's own values are those of beards
            m.EnableKeyword("_BROWS"); m.SetFloat("_BumpScale", 0.7f); m.SetFloat("_Smoothness", 0.48f); m.SetFloat("_SpecularIntensity", 0.55f); m.SetFloat("_Cutoff", 0.04f);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha); m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One); m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0); m.SetFloat("_AlphaToMask", 0); m.SetOverrideTag("RenderType", "Transparent"); m.renderQueue = (int)RenderQueue.Transparent; m.SetShaderPassEnabled("ShadowCaster", false); return m;
        }

        /// <summary>Jewellery: URP's Lit shader. Rings are drawn from both sides, because the original's mirror turns their triangles inside out. Not possible with Lit: clear coat, flat shading (crystal), depth offset.</summary>
        Material Metal(string color, float rough, float metal, bool ring)
        {
            if (solid == null) solid = Resources.Load<Material>("Materials/Solid"); var m = new Material(solid); m.SetColor("_BaseColor", Convert.Hex(color)); m.SetFloat("_Smoothness", 1 - rough); m.SetFloat("_Metallic", metal); m.SetFloat("_Cull", ring ? 0 : 2); return m;
        }

        // ---- pictures ----
        /// <summary>Mipmaps are plain averages of all four channels, so the colour beside the hairs stays right in the distance too.</summary>
        static Texture2D Make(string name, byte[] px, int w, int h, bool linear, TextureWrapMode wrap, int aniso)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, true, linear) { name = name, wrapMode = wrap, filterMode = FilterMode.Trilinear, anisoLevel = aniso }; t.SetPixelData(px, 0); t.Apply(true, true); return t;
        }
        Pixels Load(string picture) { var p = files.Get(picture); return p == null ? null : new Pixels { rgba = HairTexture.Unpack(p.rgba, p.w, p.h), w = p.w / 2, h = p.h }; }
        /// <summary>Main thread. Never waits for a worker: a worker may itself be waiting for the main thread to open a file. Null when the picture is missing (then the beard is invisible, not a grey sheet).</summary>
        Texture2D Unpacked(string picture)
        {
            if (pictures.TryGetValue(picture, out var t)) return t; if (!ready.TryRemove(picture, out var p) || p == null) p = Load(picture); used[picture] = true; ready.TryRemove(picture, out _); return pictures[picture] = p == null ? null : Make(picture, p.rgba, p.w, p.h, true, TextureWrapMode.Repeat, 4);
        }
    }
}
