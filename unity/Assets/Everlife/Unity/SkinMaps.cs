using System;
using System.Threading.Tasks;
using UnityEngine;

namespace Everlife.Unity
{
    /// <summary>
    /// Four small pictures for the realistic people, made by calculation at the start (no files): how light spreads inside skin, the fine relief of skin, creases of cloth. Set for all shaders at once:
    ///   _SkinScatter   across: direction of the light (-1 … 1), up: curvature; colour = light that arrives
    ///   _SkinRelief    RG = slope, B = 1 on the surface and less in grooves and pores, A = slow variation
    ///   _ClothFolds    RG = slope, B = height
    ///   _SkinStubble   short hairs of beards, see SkinBeard.cs
    /// </summary>
    sealed class SkinMaps
    {
        public const int ScatterW = 128, ScatterH = 32, Relief = 512, Folds = 256; /// <summary>Curvature (1/m) at the top edge of _SkinScatter; rows follow its square root.</summary>
        public const float MostCurved = 150;
        ushort[] scatter; byte[] relief, folds, hairs; Task work; bool set;
        /// <summary>Starts the calculation on a worker, once.</summary>
        public void Begin() { if (work == null) lock (this) if (work == null) work = Task.Run(() => { scatter = Spread(); relief = Skin(); folds = Cloth(); hairs = SkinBeard.Hairs(); }); }
        /// <summary>Main thread. Hands the pictures to the graphics card as soon as they are ready; never waits.</summary>
        public void Serve()
        {
            if (set || work == null || !work.IsCompleted) return; set = true; if (work.IsFaulted) { Debug.LogException(work.Exception.InnerException ?? work.Exception); return; }
            var s = new Texture2D(ScatterW, ScatterH, TextureFormat.RGBAHalf, false, true) { name = "SkinScatter", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear }; s.SetPixelData(scatter, 0); s.Apply(false, true); Shader.SetGlobalTexture("_SkinScatter", s);
            Texture2D Tile(string name, byte[] px, int n) { var t = new Texture2D(n, n, TextureFormat.RGBA32, true, true) { name = name, wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 8 }; t.SetPixelData(px, 0); t.Apply(true, true); return t; }
            Shader.SetGlobalTexture("_SkinRelief", Tile("SkinRelief", relief, Relief)); Shader.SetGlobalTexture("_ClothFolds", Tile("ClothFolds", folds, Folds)); Shader.SetGlobalTexture("_SkinStubble", Tile("SkinStubble", hairs, SkinBeard.Tile)); scatter = null; relief = folds = hairs = null;
        }

        // ---- light inside skin ----
        /// <summary>Spreading of light in skin as a sum of six bell curves (d'Eon and Luebke 2007): variance in mm², strength in red, green, blue.</summary>
        static readonly double[][] Bells = { new[] { 0.0064, 0.233, 0.455, 0.649 }, new[] { 0.0484, 0.100, 0.336, 0.344 }, new[] { 0.187, 0.118, 0.198, 0 }, new[] { 0.567, 0.113, 0.007, 0.007 }, new[] { 1.99, 0.358, 0.004, 0 }, new[] { 7.41, 0.078, 0, 0 } };
        /// <summary>Light on a ball of this radius, after it has wandered under the skin (Penner's pre-integrated scattering).</summary>
        static ushort[] Spread()
        {
            var o = new ushort[ScatterW * ScatterH * 4]; const int Steps = 400; var R = new double[Steps, 3]; var c = new double[3]; var sum = new double[3];
            for (int y = 0; y < ScatterH; y++)
            {
                double k = (y + 0.5) / ScatterH, r = 1000 / (MostCurved * k * k); /* mm */ double reach = Math.Min(Math.PI, 14 / r); sum[0] = sum[1] = sum[2] = 0;
                for (int i = 0; i < Steps; i++) { double x = ((i + 0.5) / Steps * 2 - 1); x = reach * x * x * x; /* finer in the middle */ double w = 3 * Math.Pow(Math.Abs((i + 0.5) / Steps * 2 - 1), 2), d = 2 * r * Math.Sin(Math.Abs(x) / 2); for (int e = 0; e < 3; e++) { double v = 0; foreach (var b in Bells) v += b[e + 1] / (2 * Math.PI * b[0]) * Math.Exp(-d * d / (2 * b[0])); R[i, e] = v * w; sum[e] += v * w; } }
                for (int x = 0; x < ScatterW; x++)
                {
                    double t = Math.Acos(Math.Max(-1, Math.Min(1, (x + 0.5) / ScatterW * 2 - 1))); c[0] = c[1] = c[2] = 0; for (int i = 0; i < Steps; i++) { double a = ((i + 0.5) / Steps * 2 - 1); double l = Math.Max(0, Math.Cos(t + reach * a * a * a)); if (l > 0) for (int e = 0; e < 3; e++) c[e] += l * R[i, e]; }
                    int q = (y * ScatterW + x) * 4; for (int e = 0; e < 3; e++) o[q + e] = Mathf.FloatToHalf((float)(c[e] / sum[e])); o[q + 3] = Mathf.FloatToHalf(1);
                }
            }
            return o;
        }

        // ---- reliefs that repeat without a seam ----
        static float Hash(int x, int y, int s) { unchecked { uint h = (uint)(x * 374761393 + y * 668265263 + s * 1274126177); h = (h ^ (h >> 13)) * 1274126177; h ^= h >> 16; return (h & 0xffffff) / 16777216f; } }
        static int Wrap(int a, int n) { a %= n; return a < 0 ? a + n : a; }
        static float Noise(float x, float y, int nx, int ny, int s) { int ix = (int)Math.Floor(x), iy = (int)Math.Floor(y); float fx = x - ix, fy = y - iy; fx = fx * fx * fx * (fx * (fx * 6 - 15) + 10); fy = fy * fy * fy * (fy * (fy * 6 - 15) + 10); float a = Hash(Wrap(ix, nx), Wrap(iy, ny), s), b = Hash(Wrap(ix + 1, nx), Wrap(iy, ny), s), c = Hash(Wrap(ix, nx), Wrap(iy + 1, ny), s), d = Hash(Wrap(ix + 1, nx), Wrap(iy + 1, ny), s); return a + (b - a) * fx + (c - a + (a - b - c + d) * fx) * fy; }
        static float Step(float a, float b, float t) { t = Math.Max(0, Math.Min(1, (t - a) / (b - a))); return t * t * (3 - 2 * t); }
        /// <summary>Many little fields with grooves between them, and pores where grooves meet. One tile is about 4 cm of skin with 40 fields across.</summary>
        static byte[] Skin()
        {
            const int N = Relief, C = 40; var h = new float[N * N]; var pore = new float[N * N]; var slow = new float[N * N];
            Parallel.For(0, N, y =>
            {
                for (int x = 0; x < N; x++)
                {
                    float u = (x + 0.5f) / N, v = (y + 0.5f) / N, X = u * C + 0.5f * Noise(u * 12, v * 12, 12, 12, 5), Y = v * C + 0.5f * Noise(u * 12, v * 12, 12, 12, 6); int ix = (int)Math.Floor(X), iy = (int)Math.Floor(Y); float f1 = 9, f2 = 9, hole = 0;
                    for (int j = -1; j <= 1; j++) for (int i = -1; i <= 1; i++) { int a = Wrap(ix + i, C), b = Wrap(iy + j, C); float px = ix + i + 0.12f + 0.76f * Hash(a, b, 1) - X, py = iy + j + 0.12f + 0.76f * Hash(a, b, 2) - Y, d = (float)Math.Sqrt(px * px + py * py); if (d < f1) { f2 = f1; f1 = d; } else if (d < f2) f2 = d; if (Hash(a, b, 3) < 0.42f) { float qx = ix + i + Hash(a, b, 7) - X, qy = iy + j + Hash(a, b, 8) - Y, r = 0.17f + 0.16f * Hash(a, b, 9); hole = Math.Max(hole, 1 - Step(r * 0.25f, r, (float)Math.Sqrt(qx * qx + qy * qy))); } }
                    float groove = 1 - Step(0, 0.32f, f2 - f1); slow[y * N + x] = 0.6f * Noise(u * 6, v * 6, 6, 6, 11) + 0.4f * Noise(u * 15, v * 15, 15, 15, 12); h[y * N + x] = -0.45f * groove - 0.95f * hole + 0.35f * Noise(u * 100, v * 100, 100, 100, 13) + 0.5f * slow[y * N + x]; pore[y * N + x] = 1 - Math.Min(1, 0.35f * groove + 0.9f * hole);
                }
            });
            return Pack(h, N, 1.3f, (i, q) => { q[2] = pore[i]; q[3] = slow[i]; });
        }
        /// <summary>Soft creases that run up in the picture (across the limb), thin crests and wide valleys, in patches with smooth cloth between them.</summary>
        static byte[] Cloth()
        {
            const int N = Folds; var h = new float[N * N]; Parallel.For(0, N, y => { for (int x = 0; x < N; x++) { float u = (x + 0.5f) / N, v = (y + 0.5f) / N, bend = 0.5f * (Noise(u * 3, v * 4, 3, 4, 21) - 0.5f) + 0.10f * (Noise(u * 7, v * 9, 7, 9, 22) - 0.5f), s = 0, amp = 0.8f; int f = 4; for (int o = 0; o < 3; o++) { float n = Noise((u + bend) * f, v * Math.Max(1, f / 3), f, Math.Max(1, f / 3), 30 + o); n = 1 - Math.Abs(2 * n - 1); s += n * n * amp; amp *= 0.34f; f *= 2; } h[y * N + x] = s * Step(0.30f, 0.72f, Noise(u * 4 + 0.5f, v * 3, 4, 3, 40)); } }); return Pack(h, N, 6, (i, q) => { q[2] = Math.Min(1, h[i] / 1.2f); q[3] = 1; });
        }
        static byte[] Pack(float[] h, int n, float gain, Action<int, float[]> rest)
        {
            var o = new byte[n * n * 4]; Parallel.For(0, n, y => { var q = new float[4]; for (int x = 0; x < n; x++) { int i = y * n + x; q[0] = 0.5f + (h[y * n + (x + 1) % n] - h[y * n + (x + n - 1) % n]) * gain * 0.5f; q[1] = 0.5f + (h[(y + 1) % n * n + x] - h[(y + n - 1) % n * n + x]) * gain * 0.5f; rest(i, q); for (int e = 0; e < 4; e++) o[i * 4 + e] = (byte)Math.Max(0, Math.Min(255, (int)(q[e] * 255 + 0.5f))); } }); return o;
        }
    }
}
