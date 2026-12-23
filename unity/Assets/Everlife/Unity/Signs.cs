using System;
using System.Collections.Generic;
using UnityEngine;

namespace Everlife.Unity
{
    /// <summary>The little round signs for urgent needs (own drawings, needIcon in the browser game), painted once at the first use.</summary>
    public static class Signs
    {
        const int N = 96; static readonly Dictionary<string, Texture2D> made = new Dictionary<string, Texture2D>(); static readonly Color Paper = Hex("#fffaf0"), Edge = Hex("#c9553d"), Ink = Hex("#7a3a2a"); static Mesh square;
        static Color Hex(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c; }
        /// <summary>A square of one metre around its middle, facing the viewer when turned like the camera.</summary>
        public static Mesh Square { get { if (square != null) return square; square = new Mesh { name = "sign", vertices = new[] { new Vector3(-0.5f, -0.5f), new Vector3(0.5f, -0.5f), new Vector3(-0.5f, 0.5f), new Vector3(0.5f, 0.5f) }, uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) }, triangles = new[] { 0, 2, 1, 1, 2, 3 } }; square.RecalculateBounds(); return square; } }

        public static Texture2D Of(string need)
        {
            if (made.TryGetValue(need, out var t) && t != null) return t; var px = new Color32[N * N]; var ink = new List<Func<Vector2, float>>(); // each: distance to the shape in pixels, below 0 = inside
            void L(float w, params float[] p) { var q = new Vector2[p.Length / 2]; for (int i = 0; i < q.Length; i++) q[i] = new Vector2(p[2 * i], p[2 * i + 1]); ink.Add(v => { float d = 1e9f; for (int i = 1; i < q.Length; i++) { Vector2 a = v - q[i - 1], b = q[i] - q[i - 1]; d = Mathf.Min(d, (a - b * Mathf.Clamp01(Vector2.Dot(a, b) / b.sqrMagnitude)).magnitude); } return d - w / 2; }); }
            void Dot(float x, float y, float r) => ink.Add(v => (v - new Vector2(x, y)).magnitude - r);
            switch (need)
            {
                case "ehseg": L(6, 34, 24, 34, 72); L(6, 26, 24, 26, 38, 42, 38, 42, 24); L(6, 62, 72, 62, 24, 54, 44, 62, 48); break; // fork and knife
                case "energia": L(5.5f, 29, 43, 43, 43, 29, 60, 43, 60); L(4, 56, 31, 66, 31, 56, 43, 66, 43); break; // z z
                case "higienia": ink.Add(Drop()); break;
                case "mosdo": L(6, 30, 26, 30, 48, 68, 48); L(6, 34, 48, 40, 64, 58, 64, 66, 48); L(6, 44, 64, 44, 74, 58, 74); break;
                case "szorakozas": L(6, 28, 60, 40, 44, 56, 44, 68, 60); Dot(36, 32, 4); Dot(60, 32, 4); break;
                default: L(6, 26, 32, 70, 32, 70, 58, 48, 58, 38, 70, 38, 58, 26, 58, 26, 32); break; // speech bubble
            }
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
            {
                var v = new Vector2(x + 0.5f, y + 0.5f); float r = (v - new Vector2(48, 48)).magnitude, d = 1e9f; foreach (var f in ink) d = Mathf.Min(d, f(v)); var c = Color.Lerp(Paper, Edge, Mathf.Clamp01(r - 39 + 0.5f)); c = Color.Lerp(c, Ink, Mathf.Clamp01(0.5f - d)); c.a = Mathf.Clamp01(45.5f - r); px[(N - 1 - y) * N + x] = c;
            }
            t = new Texture2D(N, N, TextureFormat.RGBA32, true) { name = "sign " + need, wrapMode = TextureWrapMode.Clamp, anisoLevel = 1 }; t.SetPixels32(px); t.Apply(true, true); return made[need] = t;
        }
        /// <summary>A drop between two curves, as the distance to its outline.</summary>
        static Func<Vector2, float> Drop()
        {
            var o = new List<Vector2>(); void Curve(Vector2 a, Vector2 b, Vector2 c, Vector2 d) { for (int i = 0; i < 16; i++) { float t = i / 16f, u = 1 - t; o.Add(u * u * u * a + 3 * u * u * t * b + 3 * u * t * t * c + t * t * t * d); } }
            Curve(new Vector2(48, 20), new Vector2(70, 48), new Vector2(68, 74), new Vector2(48, 74)); Curve(new Vector2(48, 74), new Vector2(28, 74), new Vector2(26, 48), new Vector2(48, 20));
            return v => { float d = 1e9f; bool inside = false; for (int i = 0, j = o.Count - 1; i < o.Count; j = i++) { Vector2 a = v - o[j], b = o[i] - o[j]; d = Mathf.Min(d, (a - b * Mathf.Clamp01(Vector2.Dot(a, b) / Mathf.Max(1e-6f, b.sqrMagnitude))).magnitude); if (o[i].y > v.y != o[j].y > v.y && v.x < (o[j].x - o[i].x) * (v.y - o[i].y) / (o[j].y - o[i].y) + o[i].x) inside = !inside; } return inside ? -d : d; };
        }
    }
}
