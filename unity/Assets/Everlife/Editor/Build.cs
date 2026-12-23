using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Everlife.EditorTools
{
    /// <summary>
    /// Makes the finished game: menu Everlife / Make the Windows game, Make the Android app; or from the command line:
    ///   Unity.exe -batchmode -quit -projectPath … -buildTarget Win64|Android -executeMethod Everlife.EditorTools.Build.Run -to "folder"
    /// The Android app is signed with Unity's test key: fine for trying it on your own phone, not for Google Play.
    /// </summary>
    public static class Build
    {
        [MenuItem("Everlife/Make the Windows game")] static void Windows() { var d = EditorUtility.SaveFolderPanel("Where should the game go?", "", "Everlife"); if (d != "") Make(BuildTarget.StandaloneWindows64, d); }
        [MenuItem("Everlife/Make the Android app")] static void Android() { var d = EditorUtility.SaveFolderPanel("Where should the app go?", "", "Everlife"); if (d != "") Make(BuildTarget.Android, d); }
        public static void Run()
        {
            var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, "-to"); if (!File.Exists("Assets/Everlife/Everlife.unity")) Setup.Run(); bool ok = false; try { ok = Make(EditorUserBuildSettings.activeBuildTarget, a[i + 1]); } catch (Exception e) { Debug.LogException(e); } EditorApplication.Exit(ok ? 0 : 4);
        }
        /// <summary>Leaves out every look but the realistic one, or puts them back.</summary>
        static void Only(bool one) { for (int i = 0; i < QualitySettings.names.Length; i++) if (QualitySettings.names[i] != Unity.RealLook.Level && !(one ? QualitySettings.TryExcludePlatformAt("Standalone", i, out var e) : QualitySettings.TryIncludePlatformAt("Standalone", i, out e))) Debug.Log("Look " + i + ": " + e.Message); }
        static bool Make(BuildTarget target, string folder)
        {
            bool phone = target == BuildTarget.Android; Directory.CreateDirectory(folder); if (!phone) PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x); else { PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "hu.everlife.jatek"); PlayerSettings.SetIl2CppCodeGeneration(NamedBuildTarget.Android, Il2CppCodeGeneration.OptimizeSize); EditorUserBuildSettings.buildAppBundle = false; }
            PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneWindows64, Array.IndexOf(Environment.GetCommandLineArgs(), "-all") >= 0 ? new[] { UnityEngine.Rendering.GraphicsDeviceType.Direct3D12, UnityEngine.Rendering.GraphicsDeviceType.Direct3D11 } : new[] { UnityEngine.Rendering.GraphicsDeviceType.Direct3D12 }); // -all: for older PCs and with all looks; test versions do without, they are made much faster
            bool one = !phone && Array.IndexOf(Environment.GetCommandLineArgs(), "-all") < 0; var usual = UnityEngine.Rendering.GraphicsSettings.defaultRenderPipeline; if (!phone) Only(one); if (one) UnityEngine.Rendering.GraphicsSettings.defaultRenderPipeline = QualitySettings.GetRenderPipelineAssetAt(Array.IndexOf(QualitySettings.names, Unity.RealLook.Level));
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow; PlayerSettings.runInBackground = false; PlayerSettings.SplashScreen.show = false;
            var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { "Assets/Everlife/Everlife.unity" }, target = target, locationPathName = Path.Combine(folder, phone ? "Everlife.apk" : "Everlife.exe"), options = BuildOptions.CompressWithLz4HC }).summary;
            if (one) { UnityEngine.Rendering.GraphicsSettings.defaultRenderPipeline = usual; Only(false); }
            Debug.Log("BUILD " + r.result + " " + target + ", " + (r.totalSize / 1048576) + " MB, " + r.totalErrors + " errors, " + r.totalTime.TotalSeconds.ToString("0") + " s"); return r.result == BuildResult.Succeeded;
        }
    }
}
