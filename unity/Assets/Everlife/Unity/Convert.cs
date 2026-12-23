using System.Collections.Generic;
using Everlife.Geometry;
using UnityEngine;
using UnityEngine.Rendering;

namespace Everlife.Unity
{
    /// <summary>
    /// The only place where the game's space (right-handed, as in the browser) meets Unity's (left-handed): x changes sign,
    /// triangles are turned round. That is also what Unity's glTF importer does, so imported models can be mixed in later.
    /// </summary>
    public static class Convert
    {
        public static Vector3 V(V3 v) => new Vector3(-(float)v.x, (float)v.y, (float)v.z);
        public static Vector3 V(double x, double y, double z) => new Vector3(-(float)x, (float)y, (float)z);
        public static V3 Back(Vector3 v) => new V3(-v.x, v.y, v.z);
        public static Quaternion Q(Quat q) => new Quaternion((float)q.x, -(float)q.y, -(float)q.z, (float)q.w);
        /// <summary>Turning around the upright axis, in radians as the game counts them.</summary>
        public static Quaternion Yaw(double r) => new Quaternion(0, -Mathf.Sin((float)r / 2), 0, Mathf.Cos((float)r / 2));
        /// <summary>A colour given as linear light, as Unity's colour properties expect it.</summary>
        public static Color Linear(double r, double g, double b, double a = 1) => new Color(Mathf.LinearToGammaSpace((float)r), Mathf.LinearToGammaSpace((float)g), Mathf.LinearToGammaSpace((float)b), (float)a);
        public static Color Hex(string h, float a = 1) { Core.Js.HexToRgb(h, out int r, out int g, out int b); return new Color(r / 255f, g / 255f, b / 255f, a); }

        /// <summary>Extra per-vertex numbers go to the texture channels named here (1 to 7).</summary>
        public static Mesh ToMesh(MeshData d, string name = null, IReadOnlyDictionary<string, int> channels = null, bool dynamic = false)
        {
            var m = new Mesh { name = name ?? d.Material ?? "mesh" }; if (dynamic) m.MarkDynamic(); if (RealLook.On) { m.vertexBufferTarget |= GraphicsBuffer.Target.Raw; m.indexBufferTarget |= GraphicsBuffer.Target.Raw; } Fill(m, d, channels); return m; // Raw: the ray tracing of the realistic look reads the shapes
        }
        /// <summary>Puts new geometry into an existing mesh.</summary>
        public static void Fill(Mesh m, MeshData d, IReadOnlyDictionary<string, int> channels = null)
        {
            m.Clear(); int n = d.VertexCount; m.indexFormat = n > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            m.SetVertices(Flip(d.P)); if (d.N != null) m.SetNormals(Flip(d.N)); if (d.UV != null) { var uv = new Vector2[n]; for (int i = 0; i < n; i++) uv[i] = new Vector2(d.UV[i * 2], d.UV[i * 2 + 1]); m.SetUVs(0, uv); }
            if (d.Extra != null)
            {
                if (channels != null) foreach (var c in channels) if (d.Extra.TryGetValue(c.Key, out var a)) { var v = new Vector4[n]; for (int i = 0; i < n; i++) v[i] = new Vector4(a.data[i * a.size], a.size > 1 ? a.data[i * a.size + 1] : 0, a.size > 2 ? a.data[i * a.size + 2] : 0, a.size > 3 ? a.data[i * a.size + 3] : 0); m.SetUVs(c.Value, v); }
                if (d.Extra.TryGetValue("tangent", out var tan)) { var v = new Vector4[n]; for (int i = 0; i < n; i++) v[i] = new Vector4(-tan.data[i * 4], tan.data[i * 4 + 1], tan.data[i * 4 + 2], tan.data[i * 4 + 3]); m.tangents = v; }
                if (d.Extra.TryGetValue("color", out var col)) { var v = new Color[n]; for (int i = 0; i < n; i++) v[i] = new Color(col.data[i * col.size], col.data[i * col.size + 1], col.data[i * col.size + 2], col.size > 3 ? col.data[i * col.size + 3] : 1); m.SetColors(v); }
                var si = d.Get("si"); var sw = d.Get("sw");
                if (si != null && sw != null) m.boneWeights = Bones(si, sw, n);
            }
            int t = d.TriangleCount; var ix = new int[t * 3]; for (int i = 0; i < t; i++) { int k = i * 3; ix[k] = d.I != null ? d.I[k] : k; ix[k + 1] = d.I != null ? d.I[k + 2] : k + 2; ix[k + 2] = d.I != null ? d.I[k + 1] : k + 1; }
            m.SetTriangles(ix, 0); if (d.N == null) m.RecalculateNormals(); m.RecalculateBounds();
        }
        /// <summary>Unity wants the strongest bone first (it leaves out the last ones when it simplifies).</summary>
        static BoneWeight[] Bones(float[] si, float[] sw, int n)
        {
            var w = new BoneWeight[n]; for (int i = 0; i < n; i++)
            {
                int k = i * 4; int b0 = (int)si[k], b1 = (int)si[k + 1], b2 = (int)si[k + 2], b3 = (int)si[k + 3]; float w0 = sw[k], w1 = sw[k + 1], w2 = sw[k + 2], w3 = sw[k + 3]; void Order(ref int a, ref int b, ref float x, ref float y) { if (x < y) { (a, b) = (b, a); (x, y) = (y, x); } }
                Order(ref b0, ref b1, ref w0, ref w1); Order(ref b2, ref b3, ref w2, ref w3); Order(ref b0, ref b2, ref w0, ref w2); Order(ref b1, ref b3, ref w1, ref w3); Order(ref b1, ref b2, ref w1, ref w2); float s = w0 + w1 + w2 + w3; if (s <= 0) { w0 = 1; s = 1; }
                w[i] = new BoneWeight { boneIndex0 = b0, boneIndex1 = b1, boneIndex2 = b2, boneIndex3 = b3, weight0 = w0 / s, weight1 = w1 / s, weight2 = w2 / s, weight3 = w3 / s };
            }
            return w;
        }
        public static Vector3[] Flip(float[] p) { var v = new Vector3[p.Length / 3]; for (int i = 0; i < v.Length; i++) v[i] = new Vector3(-p[i * 3], p[i * 3 + 1], p[i * 3 + 2]); return v; }
    }
}
