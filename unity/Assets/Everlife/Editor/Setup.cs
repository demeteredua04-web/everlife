using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Rendering;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Everlife.EditorTools
{
    /// <summary>Sets the project up the first time it is opened: picture quality for phone and PC, player settings, start scene. Menu: Everlife / Set up again.</summary>
    public static class Setup
    {
        const string Dir = "Assets/Everlife/Settings", ScenePath = "Assets/Everlife/Everlife.unity";
        [InitializeOnLoadMethod] static void First() { EditorApplication.delayCall += () => { if (!File.Exists(ScenePath)) Run(); }; }

        [MenuItem("Everlife/Set up again")]
        public static void Run()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return; Directory.CreateDirectory(Dir); AssetDatabase.Refresh();
            var pc = Pipeline("PC", a => { a.shadowDistance = 70; a.shadowCascadeCount = 4; a.mainLightShadowmapResolution = 4096; a.msaaSampleCount = 4; a.maxAdditionalLightsCount = 8; a.renderScale = 1; a.supportsHDR = true; });
            var phone = Pipeline("Telefon", a => { a.shadowDistance = 35; a.shadowCascadeCount = 1; a.mainLightShadowmapResolution = 2048; a.msaaSampleCount = 2; a.maxAdditionalLightsCount = 4; a.renderScale = 0.85f; a.supportsHDR = true; });
            // the realistic look: sharp and calm edges come from TAA, so no MSAA; lamps throw shadows
            var real = Pipeline(Unity.RealLook.Level, a => { a.shadowDistance = 60; a.shadowCascadeCount = 4; a.mainLightShadowmapResolution = 4096; a.msaaSampleCount = 1; a.maxAdditionalLightsCount = 8; a.renderScale = 1; a.supportsHDR = true; a.supportsCameraDepthTexture = true; a.additionalLightsShadowmapResolution = 4096; });
            Real(real); GraphicsSettings.defaultRenderPipeline = pc; Levels(phone, pc, real); EditorGraphicsSettings.defaultMeshBufferTarget = DefaultMeshBufferTarget.Raw; PlayerSettings.SetStaticBatchingForPlatform(BuildTarget.StandaloneWindows64, false); PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64, false); PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneWindows64, new[] { GraphicsDeviceType.Direct3D12, GraphicsDeviceType.Direct3D11 }); Templates();
            PlayerSettings.productName = "Everlife"; PlayerSettings.companyName = "Everlife"; PlayerSettings.colorSpace = ColorSpace.Linear; PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation; PlayerSettings.allowedAutorotateToPortrait = PlayerSettings.allowedAutorotateToPortraitUpsideDown = false; PlayerSettings.allowedAutorotateToLandscapeLeft = PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP); PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            var s = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); new GameObject("Everlife").AddComponent<Unity.Boot>(); EditorSceneManager.SaveScene(s, ScenePath); EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets(); Debug.Log("Everlife is set up. Press Play.");
        }
        static UniversalRenderPipelineAsset Pipeline(string name, System.Action<UniversalRenderPipelineAsset> set)
        {
            string path = Dir + "/" + name + ".asset"; var a = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(path);
            if (a == null) { var r = ScriptableObject.CreateInstance<UniversalRendererData>(); r.postProcessData = Film(); AssetDatabase.CreateAsset(r, Dir + "/" + name + " renderer.asset"); a = UniversalRenderPipelineAsset.Create(r); AssetDatabase.CreateAsset(a, path); }
            a.colorGradingMode = ColorGradingMode.HighDynamicRange; a.colorGradingLutSize = 32; set(a); var o = new SerializedObject(a); o.FindProperty("m_AllowPostProcessAlphaOutput").boolValue = true; o.ApplyModifiedPropertiesWithoutUndo(); /* the small pictures have no background */ EditorUtility.SetDirty(a); return a;
        }
        /// <summary>Bounced light, reflections, contact shadows and haze. A second, plain way of drawing is kept for the small pictures and the character editor.</summary>
        static void Real(UniversalRenderPipelineAsset a)
        {
            var o = new SerializedObject(a); o.FindProperty("m_SoftShadowsSupported").boolValue = true; o.FindProperty("m_AdditionalLightShadowsSupported").boolValue = true; var list = o.FindProperty("m_RendererDataList"); string path = Dir + "/" + Unity.RealLook.Level; var full = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(path + " renderer.asset"); var plain = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(path + " plain.asset");
            if (plain == null) { plain = ScriptableObject.CreateInstance<UniversalRendererData>(); plain.postProcessData = Film(); plain.renderingMode = RenderingMode.ForwardPlus; AssetDatabase.CreateAsset(plain, path + " plain.asset"); } list.arraySize = 2; list.GetArrayElementAtIndex(0).objectReferenceValue = full; list.GetArrayElementAtIndex(1).objectReferenceValue = plain; o.ApplyModifiedPropertiesWithoutUndo(); full.renderingMode = RenderingMode.ForwardPlus;
            void Feature<T>(System.Action<SerializedObject> set = null) where T : ScriptableRendererFeature
            {
                if (full.rendererFeatures.Exists(f => f is T)) return; var x = ScriptableObject.CreateInstance<T>(); x.name = typeof(T).Name; AssetDatabase.AddObjectToAsset(x, full); if (set != null) { var y = new SerializedObject(x); set(y); y.ApplyModifiedPropertiesWithoutUndo(); }
                AssetDatabase.TryGetGUIDAndLocalFileIdentifier(x, out string _, out long id); var d = new SerializedObject(full); var fs = d.FindProperty("m_RendererFeatures"); var map = d.FindProperty("m_RendererFeatureMap"); fs.arraySize++; fs.GetArrayElementAtIndex(fs.arraySize - 1).objectReferenceValue = x; map.arraySize++; map.GetArrayElementAtIndex(map.arraySize - 1).longValue = id; d.ApplyModifiedPropertiesWithoutUndo();
            }
            Feature<ScreenSpaceAmbientOcclusion>(); Feature<SurfaceCacheGIRendererFeature>(); Feature<ScreenSpaceReflectionRendererFeature>();
#if VOLUMETRIC_FOG
            Feature<VolumetricFogRendererFeature>();
#endif
            full.SetDirty(); EditorUtility.SetDirty(full);
        }
        /// <summary>URP's own list of picture effects, with the browser game's film curve in place of Unity's.</summary>
        static PostProcessData Film()
        {
            string path = Dir + "/Film.asset"; var d = AssetDatabase.LoadAssetAtPath<PostProcessData>(path); if (d != null) return d; d = Object.Instantiate(AssetDatabase.LoadAssetAtPath<PostProcessData>("Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset"));
            d.shaders.lutBuilderHdrPS = Shader.Find("Hidden/Everlife/Film"); AssetDatabase.CreateAsset(d, path); return d;
        }
        /// <summary>The materials every surface of the game is copied from (Unity/Finishes.cs). Being real files, they also bring the right shader versions into builds.</summary>
        static void Templates()
        {
            const string to = "Assets/Everlife/Resources/Materials"; Directory.CreateDirectory(to); AssetDatabase.Refresh(); var lit = Shader.Find("Universal Render Pipeline/Lit");
            void Make(string name, System.Action<Material> set) { string f = to + "/" + name + ".mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(f); bool fresh = m == null; if (fresh) m = new Material(lit); m.enableInstancing = true; set(m); if (fresh) AssetDatabase.CreateAsset(m, f); else EditorUtility.SetDirty(m); }
            Make("Solid", m => { }); Make("Cloth", m => { var n = AssetDatabase.FindAssets("_normal t:Texture2D", new[] { "Assets/Everlife/Resources/Textures" }); if (n.Length > 0) m.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(AssetDatabase.GUIDToAssetPath(n[0]))); m.EnableKeyword("_NORMALMAP"); }); Make("Glow", m => { m.EnableKeyword("_EMISSION"); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeDirectEmission; m.SetColor("_EmissionColor", Color.white); });
            Make("Glass", m => { m.SetFloat("_Surface", 1); m.SetFloat("_Blend", 0); m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha); m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One); m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha); m.SetFloat("_ZWrite", 0); m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.SetOverrideTag("RenderType", "Transparent"); m.renderQueue = (int)RenderQueue.Transparent; });
        }
        /// <summary>Three quality levels, all kept in builds, so the game can switch; phones do not get the realistic one.</summary>
        static void Levels(RenderPipelineAsset phone, RenderPipelineAsset pc, RenderPipelineAsset real)
        {
            var o = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset")[0]); var l = o.FindProperty("m_QualitySettings"); l.arraySize = 3;
            void Level(int i, string name, RenderPipelineAsset a, float lod) { var e = l.GetArrayElementAtIndex(i); e.FindPropertyRelative("name").stringValue = name; e.FindPropertyRelative("customRenderPipeline").objectReferenceValue = a; e.FindPropertyRelative("lodBias").floatValue = lod; }
            Level(0, "Telefon", phone, 1); Level(1, "PC", pc, 2); Level(2, Unity.RealLook.Level, real, 2); var not = l.GetArrayElementAtIndex(2).FindPropertyRelative("excludedTargetPlatforms"); if (not != null) { not.arraySize = 2; not.GetArrayElementAtIndex(0).stringValue = "Android"; not.GetArrayElementAtIndex(1).stringValue = "iPhone"; } o.FindProperty("m_CurrentQuality").intValue = 1; o.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    /// <summary>Import settings for the game's textures: patterns that are coloured by the game are data, not pictures (see the list Models/art.json).</summary>
    public sealed class Textures : AssetPostprocessor
    {
        const string Root = "Assets/Everlife/Resources/Textures/"; static Core.Map<Core.Art.Texture> list;
        static Core.Art.Texture Of(string name) { if (list == null) list = Core.Art.Load(File.ReadAllText("Assets/Everlife/Resources/Models/art.json")).textures; return list[name]; }
        public override uint GetVersion() => 3;
        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Root)) return; var t = (TextureImporter)assetImporter; string name = Path.ChangeExtension(assetPath.Substring(Root.Length), null); var a = Of(name);
            t.anisoLevel = 4; t.mipmapEnabled = true; t.streamingMipmaps = false; t.npotScale = TextureImporterNPOTScale.None; t.maxTextureSize = 4096; t.alphaIsTransparency = false; t.textureCompression = TextureImporterCompression.CompressedHQ;
            if (name.EndsWith("_normal")) { t.textureType = TextureImporterType.NormalMap; t.wrapMode = TextureWrapMode.Repeat; return; } t.sRGBTexture = a == null || !(a.tint || a.height); t.wrapMode = a != null ? a.repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp : TextureWrapMode.Repeat;
        }
    }

    /// <summary>Photographed surfaces of the realistic look (Tools/get-photos.mjs): _c colour, _n relief, _r roughness.</summary>
    public sealed class Photos : AssetPostprocessor
    {
        public override uint GetVersion() => 1;
        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith("Assets/Everlife/Resources/Photo/")) return; var t = (TextureImporter)assetImporter; string n = Path.GetFileNameWithoutExtension(assetPath); if (n.EndsWith("_n")) t.textureType = TextureImporterType.NormalMap; else t.sRGBTexture = n.EndsWith("_c");
            t.anisoLevel = 8; t.mipmapEnabled = true; t.filterMode = FilterMode.Trilinear; t.wrapMode = TextureWrapMode.Repeat; t.maxTextureSize = 2048; t.textureCompression = TextureImporterCompression.CompressedHQ;
        }
    }
}
