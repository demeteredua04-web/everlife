using Everlife.Core;
using Everlife.Game;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Everlife.Unity
{
    /// <summary>
    /// The realistic look for strong PCs (quality level "Valodi", see Editor/Setup.cs): a sun and a sky in natural proportions, light that bounces from surface to surface (ray traced on the graphics card),
    /// reflections, haze that catches the sunlight, soft contact shadows, lamps that throw shadows. The browser's look stays as it is on the levels "PC" and "Telefon".
    /// </summary>
    public sealed class RealLook
    {
        public const string Level = "Valodi";
        /// <summary>Can this computer do it? Needs ray tracing on the graphics card and about 6 GB of its memory.</summary>
        public static bool Able => !Application.isMobilePlatform && SystemInfo.supportsInlineRayTracing && SystemInfo.graphicsMemorySize > 5000;
        /// <summary>Is it switched on?</summary>
        public static bool On => QualitySettings.names[QualitySettings.GetQualityLevel()] == Level;
        /// <summary>UNFINISHED work: folds in clothes (Tools/folds.mjs) and hair made of single hairs (People/Hair.Real.cs). Off unless the variable EVERLIFE_TRIAL is set.</summary>
        public static bool Trial => On && System.Environment.GetEnvironmentVariable("EVERLIFE_TRIAL") != null;
        /// <summary>Things that shine by themselves are on this layer: they neither block the light of the lamp inside them nor send light twice.</summary>
        public const uint Shining = 2; static readonly bool Tell = System.Environment.GetEnvironmentVariable("EVERLIFE_LIGHT") != null;

        readonly UniversalAdditionalCameraData extra; readonly Material sky, reflect; readonly RenderTexture mirror; readonly ColorAdjustments grade; const int Side = 128, Levels = 7; double shown = -1;
        static readonly int Sun = Shader.PropertyToID("_SkySun"), Top = Shader.PropertyToID("_SkyTop"), Rim = Shader.PropertyToID("_SkyRim"), Ground = Shader.PropertyToID("_SkyGround"), Shine = Shader.PropertyToID("_SkyShine"), Cover = Shader.PropertyToID("_SkyClouds");

#if VOLUMETRIC_FOG // unfinished part of Unity 6.7: only there when this word is set in the player settings
        readonly FogVolumeComponent haze;
#endif
        public RealLook(Camera camera, Light sun, VolumeProfile p, ColorAdjustments grade, Bloom bloom)
        {
            this.grade = grade; extra = camera.GetUniversalAdditionalCameraData(); eye = camera; RenderPipelineManager.beginCameraRendering += Wake; camera.clearFlags = CameraClearFlags.Skybox; extra.antialiasing = AntialiasingMode.TemporalAntiAliasing; extra.antialiasingQuality = AntialiasingQuality.High; Shader.EnableKeyword("_EVERLIFE_REAL");
            sky = new Material(Resources.Load<Shader>("Shaders/Sky")); reflect = new Material(Resources.Load<Shader>("Shaders/SkyMirror")); mirror = new RenderTexture(Side, Side, 0, RenderTextureFormat.ARGBHalf) { name = "Sky mirror", dimension = TextureDimension.Cube, useMipMap = true, autoGenerateMips = false, filterMode = FilterMode.Trilinear }; mirror.Create();
            sun.GetUniversalAdditionalLightData().softShadowQuality = UnityEngine.Rendering.Universal.SoftShadowQuality.High;
            bloom.active = true; bloom.threshold.Override(1.2f); bloom.intensity.Override(0.12f); bloom.scatter.Override(0.72f); bloom.highQualityFiltering.Override(true);
            grade.contrast.Override(0); grade.saturation.Override(4); var v = p.Add<Vignette>(true); v.intensity.Override(0.16f); v.smoothness.Override(0.6f);
            var ao = p.Add<ScreenSpaceAmbientOcclusionVolumeOverride>(true); ao.mode = ScreenSpaceAmbientOcclusionMode.GTAO; ao.quality = ScreenSpaceAmbientOcclusionQuality.High; ao.intensity = 1.1f; ao.radius = 0.45f; ao.directLightingStrength = 0; ao.falloffDistance = 80;
            var gi = p.Add<SurfaceCacheGIVolumeOverride>(true); gi.ApplyPreset(SurfaceCacheGIVolumeOverride.PresetQuality.High); gi.intensity.Override(1); gi.volumeSize.Override(64); gi.lightTransportRenderingLayerMask.Override(~Shining);
            var r = p.Add<ScreenSpaceReflectionVolumeSettings>(true); r.mode.Override(ScreenSpaceReflectionVolumeSettings.ReflectionMode.OpaquesOnly); r.maxRayLength.Override(5); r.rayLengthFade.Override(2); /* only things nearby: longer rays took the lawn far behind for a reflection */ r.minimumSmoothness.Override(0.25f); r.smoothnessFadeStart.Override(0.4f); r.temporalFiltering.Override(true); r.clampReflectedColor.Override(true); r.maxColorValue.Override(6);
#if VOLUMETRIC_FOG
            haze = p.Add<FogVolumeComponent>(true); haze.analyticFogEnabled.Override(false); haze.volumetricFogEnabled.Override(true); haze.volumetricFogAlbedo.Override(Color.white); haze.anisotropy.Override(0.6f); haze.volumetricFogBaseHeight.Override(0); haze.volumetricFogMaximumHeight.Override(9); haze.cutoffDistance.Override(70);
#endif
        }
        /// <summary>In a finished game Unity stops telling the bounced light about changes once it has not been drawn for a few frames (character editor open, window minimised), and from then on every picture would fail. So after such a pause it is started afresh.</summary>
        void Wake(ScriptableRenderContext _, Camera c)
        {
            if (c != eye || !mine) return; int now = Time.frameCount; bool slept = now - drawn > 2; drawn = now; if (!slept || !(GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset a)) return;
            foreach (var f in a.rendererDataList[0].rendererFeatures) if (f is SurfaceCacheGIRendererFeature) f.Create();
        }
        readonly Camera eye; int drawn; bool mine = true;
        /// <summary>false: character editor or small pictures; those use the plain way of drawing (second entry in the list of renderers).</summary>
        public void Hand(bool mine) { this.mine = mine; extra.SetRenderer(mine ? 0 : 1); extra.GetComponent<Camera>().clearFlags = mine ? CameraClearFlags.Skybox : CameraClearFlags.SolidColor; if (!mine) grade.postExposure.Override(-0.1f); /* the editor looks the same at any time of day */ }

        static Color C(Rgb c, double k) => new Color((float)(c.r * k), (float)(c.g * k), (float)(c.b * k));
        static Color Mix(Color a, Color b, double t) => Color.LerpUnclamped(a, b, (float)t);
        /// <summary>Sun, sky and lamps for the present time of day.</summary>
        public void Light(Daylight day, Light sun, Light[] lamps)
        {
            double night = day.Night, power = Js.Lerp(day.SunPower * 1.05, 0.36, night); var dir = (Convert.V(day.SunPos) - Convert.V(day.SunTarget)).normalized; if (dir == Vector3.zero) return; /* start screen: no day yet */ float low = 1 - Mathf.Clamp01(dir.y * 1.8f); /* 1 = the sun is at the horizon */ var beam = C(day.Sun, 1); float white = beam.grayscale; beam = Color.Lerp(beam, new Color(white, white, white), 0.38f * low * (float)(1 - night)); var shine = beam * (float)power;
            // the table's sky colour is the haze at the horizon; higher up it gets deeper and bluer
            float fill = Mathf.Lerp(1.5f, 1.12f, Mathf.Clamp01(dir.y * 1.3f)); /* a low sun leaves more to the sky */ var rim = Mix(C(day.Sky, 0.95 * fill), new Color(0.048f, 0.070f, 0.135f), night); float bright = rim.grayscale; var top = Mix(Color.Lerp(new Color(rim.r * 0.24f, rim.g * 0.42f, rim.b * 0.80f), new Color(0.26f, 0.42f, 0.78f) * bright, 0.45f + 0.4f * low), new Color(0.016f, 0.030f, 0.078f), night); /* blue overhead even when the horizon glows */ var ground = new Color(0.085f, 0.11f, 0.04f) * (float)(power * Mathf.Max(0.25f, dir.y) + 0.35 * rim.g);
            double now = power * 7 + night * 3 + day.Sky.r + day.Sky.b * 5 + dir.x;
            if (System.Math.Abs(now - shown) > 0.004)
            {
                shown = now; sky.SetVector(Sun, dir); sky.SetVector(Top, top); sky.SetVector(Rim, rim); sky.SetVector(Ground, ground); sky.SetVector(Shine, shine); sky.SetFloat(Cover, 0.45f); var was = RenderTexture.active;
                foreach (int k in new[] { Sun, Top, Rim, Ground, Shine }) reflect.SetVector(k, sky.GetVector(k)); reflect.SetFloat(Cover, sky.GetFloat(Cover)); float g = ground.grayscale; reflect.SetVector(Ground, Color.Lerp(ground, new Color(g, g, g), 0.75f)); // indoors the meadow must not turn metal green
                for (int m = 0; m < Levels; m++) for (int f = 0; f < 6; f++) { reflect.SetFloat("_Face", f); reflect.SetFloat("_Side", Side >> m); float t = (float)m / (Levels - 1); reflect.SetFloat("_Rough", t); Graphics.SetRenderTarget(mirror, m, (CubemapFace)f); reflect.SetPass(0); Graphics.DrawProceduralNow(MeshTopology.Triangles, 3); } RenderTexture.active = was;
            }
            RoomLight.Set(new Rgb((rim.r + top.r) / 2, (rim.g + top.g) / 2, (rim.b + top.b) / 2), new Rgb(ground.r, ground.g, ground.b), System.Math.PI, 0); var soft = RenderSettings.ambientProbe;
            if (RenderSettings.skybox != sky) RenderSettings.skybox = sky; RenderSettings.ambientMode = AmbientMode.Skybox; RenderSettings.ambientIntensity = 1; RenderSettings.ambientProbe = soft; RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom; RenderSettings.customReflectionTexture = mirror; RenderSettings.reflectionIntensity = 0.55f; RenderSettings.fogColor = rim.gamma;
            sun.useColorTemperature = false; sun.color = beam.gamma; sun.intensity = (float)power; sun.transform.SetPositionAndRotation(Convert.V(day.SunPos), Quaternion.LookRotation(-dir));
            for (int i = 0; i < lamps.Length; i++) { var s = day.Lamps[i]; var l = lamps[i]; bool on = s.on && s.intensity > 0.08; if (l.enabled != on) l.enabled = on; if (!on) continue; l.transform.position = Convert.V(s.pos); l.color = Convert.Hex(s.color); l.intensity = (float)s.intensity * 0.36f; l.shadows = LightShadows.Soft; l.shadowNearPlane = 0.12f; }
            float light = (float)power * Mathf.Max(0.12f, dir.y) * white + 0.5f * (rim.grayscale + top.grayscale), eye = Mathf.Clamp(Mathf.Pow(1.9f / Mathf.Max(0.05f, light), 0.55f), 0.95f, 1.9f); /* like an eye getting used to the dusk */ grade.postExposure.Override(Mathf.Log(Mathf.Lerp(0.66f * eye, 1.25f, (float)night), 2)); if (Tell) Debug.Log("LIGHT hour light " + light + " eye " + eye + " power " + power + " height " + dir.y + " rim " + rim + " top " + top + " ground " + ground);
#if VOLUMETRIC_FOG
            haze.volumetricFogDensity.Override(Mathf.Lerp(0.0035f, 0.006f, (float)night) + (dir.y < 0.62f ? 0.004f : 0));
#endif
        }
    }
}
