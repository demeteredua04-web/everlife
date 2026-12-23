using Everlife.Core;
using Everlife.Game;
using UnityEngine;
using UnityEngine.Rendering;

namespace Everlife.Unity
{
    /// <summary>
    /// The soft light from all sides, and what shiny things reflect. The browser game takes both from a small invisible room; Tools/bake-room.mjs measured that room once.
    /// Set mixes it with the light of the sky (from above) and of the ground (from below), exactly as the browser adds them up.
    /// </summary>
    public static class RoomLight
    {
        static readonly float[] room = new float[27]; static Cubemap mirror; const int Size = 64, Levels = 7;
        static void Load()
        {
            if (mirror != null) return; var b = Files.Bytes("Env/room"); System.Buffer.BlockCopy(b, 0, room, 0, 108); mirror = new Cubemap(Size, TextureFormat.RGBAHalf, true) { name = "Room", filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp };
            int at = 108; for (int f = 0; f < 6; f++) for (int m = 0; m < Levels; m++) { int n = (Size >> m) * (Size >> m) * 8; var p = new byte[n]; System.Buffer.BlockCopy(b, at, p, 0, n); mirror.SetPixelData(p, m, (CubemapFace)f); at += n; } mirror.Apply(false, true);
        }
        /// <summary>above, below: linear colours of the light from the sky and the ground; power as in the browser; amount: how strongly the room counts.</summary>
        public static void Set(Rgb above, Rgb below, double power, double amount)
        {
            Load(); if (RenderSettings.customReflectionTexture != mirror) { RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom; RenderSettings.customReflectionTexture = mirror; } RenderSettings.ambientMode = AmbientMode.Custom; RenderSettings.reflectionIntensity = Mathf.Clamp01((float)amount);
            var s = new SphericalHarmonicsL2(); double k = power / System.Math.PI / 2;
            for (int c = 0; c < 3; c++)
            {
                double a = c == 0 ? above.r : c == 1 ? above.g : above.b, u = c == 0 ? below.r : c == 1 ? below.g : below.b; float R(int i) => room[i * 3 + c] * (float)amount;
                // Unity reads: [0] - [6] + [3] x + [1] y + [2] z + [4] xy + [5] yz + 3 [6] zz + [7] xz + [8] (xx - yy)
                s[c, 6] = R(6) / 3; s[c, 0] = R(0) + (float)((a + u) * k) + s[c, 6]; s[c, 3] = R(1); s[c, 1] = R(2) + (float)((a - u) * k); s[c, 2] = R(3); s[c, 4] = R(4); s[c, 5] = R(5); s[c, 7] = R(7); s[c, 8] = R(8);
            }
            RenderSettings.ambientProbe = s;
        }
        /// <summary>No room, only light from above and below; what shines reflects nothing. For the small pictures in the menus.</summary>
        public static void Plain(Rgb above, Rgb below, double power) => Set(above, below, power, 0);
        /// <summary>The colour of a hex number in linear light.</summary>
        public static Rgb Linear(string hex) { var c = Convert.Hex(hex).linear; return new Rgb(c.r, c.g, c.b); }
    }
}
