using System;
using System.Collections.Generic;
using UnityEngine;

namespace Everlife.Unity
{
    /// <summary>For testing: started with -speed, the game writes every 5 seconds into its log how long a picture takes (middle value, slowest 1 in 100, and the longest). -speed also lifts the limit to the screen's rate.</summary>
    public sealed class Speed : MonoBehaviour
    {
        readonly List<float> all = new List<float>(4096); float since;
        public static bool Wanted => Array.IndexOf(Environment.GetCommandLineArgs(), "-speed") >= 0;
        void Start() { QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1; Application.runInBackground = true; Debug.Log($"SPEED on {SystemInfo.graphicsDeviceName}, {SystemInfo.processorType}, {Screen.width}x{Screen.height}, {QualitySettings.names[QualitySettings.GetQualityLevel()]}"); }
        void Update()
        {
            all.Add(Time.unscaledDeltaTime * 1000); if ((since += Time.unscaledDeltaTime) < 5) return; all.Sort(); int n = all.Count; Debug.Log($"SPEED {n / since:0} per second, middle {all[n / 2]:0.0} ms, slow {all[n * 99 / 100]:0.0} ms, longest {all[n - 1]:0} ms, memory {GC.GetTotalMemory(false) >> 20} MB"); all.Clear(); since = 0;
        }
    }
}
