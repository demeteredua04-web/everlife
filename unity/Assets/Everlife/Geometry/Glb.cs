using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Everlife.Core;

namespace Everlife.Geometry
{
    /// <summary>
    /// Reads the model files made by Tools/export-art (.glb without pictures, whole or quantised numbers).
    /// Everything comes out in the model's own space, one MeshData per material; Material is the material's name.
    /// UVs stay as in the browser game (v upwards), which is also Unity's way.
    /// </summary>
    public static class Glb
    {
        public static List<MeshData> Read(byte[] file)
        {
            if (file.Length < 20 || BitConverter.ToUInt32(file, 0) != 0x46546C67) throw new InvalidDataException("not a glb file");
            int n = BitConverter.ToInt32(file, 12); var j = Json.Parse(Encoding.UTF8.GetString(file, 20, n)) as Map<object>; int bin = 20 + n + 8; var r = new List<MeshData>();
            var scene = Obj(Arr(j, "scenes")[(int)Num(j, "scene", 0)]); foreach (var i in Arr(scene, "nodes")) Node(j, file, bin, (int)(double)i, M4.Identity, r); return r;
        }
        static Map<object> Obj(object o) => (Map<object>)o; static List<object> Arr(Map<object> m, string k) => m[k] as List<object> ?? new List<object>();
        static double Num(Map<object> m, string k, double d) => m[k] is double v ? v : d;
        static void Node(Map<object> j, byte[] f, int bin, int at, M4 parent, List<MeshData> r)
        {
            var n = Obj(Arr(j, "nodes")[at]); V3 Vec(string k, V3 d) { var a = Arr(n, k); return a.Count == 3 ? new V3((double)a[0], (double)a[1], (double)a[2]) : d; } var q = Arr(n, "rotation");
            var m = parent * M4.Compose(Vec("translation", V3.Zero), q.Count == 4 ? new Quat((double)q[0], (double)q[1], (double)q[2], (double)q[3]) : Quat.Identity, Vec("scale", V3.One));
            if (n.Has("mesh")) foreach (var x in Arr(Obj(Arr(j, "meshes")[(int)(double)n["mesh"]]), "primitives"))
                {
                    var p = Obj(x); var a = Obj(p["attributes"]); var d = new MeshData { P = Floats(j, f, bin, a["POSITION"]), N = Floats(j, f, bin, a["NORMAL"]), UV = Floats(j, f, bin, a["TEXCOORD_0"]) }; if (d.P == null) continue;
                    if (a["COLOR_0"] != null) { var c = Floats(j, f, bin, a["COLOR_0"]); d.Set("color", c, c.Length / d.VertexCount); }
                    if (p["indices"] != null) { var g = Floats(j, f, bin, p["indices"]); d.I = new int[g.Length]; for (int i = 0; i < g.Length; i++) d.I[i] = (int)g[i]; }
                    if (p["material"] != null) d.Material = Obj(Arr(j, "materials")[(int)(double)p["material"]])["name"] as string; r.Add(d.Apply(m));
                }
            foreach (var c in Arr(n, "children")) Node(j, f, bin, (int)(double)c, m, r);
        }
        static float[] Floats(Map<object> j, byte[] f, int bin, object accessor)
        {
            if (accessor == null) return null; var a = Obj(Arr(j, "accessors")[(int)(double)accessor]); var v = Obj(Arr(j, "bufferViews")[(int)Num(a, "bufferView", 0)]); int count = (int)Num(a, "count", 0), type = (int)Num(a, "componentType", 0); bool norm = a["normalized"] is bool b && b;
            int size; switch (a["type"] as string) { case "SCALAR": size = 1; break; case "VEC2": size = 2; break; case "VEC3": size = 3; break; case "VEC4": size = 4; break; default: throw new InvalidDataException("glb accessor " + a["type"]); }
            int bytes = type == 5120 || type == 5121 ? 1 : type == 5122 || type == 5123 ? 2 : 4, stride = (int)Num(v, "byteStride", 0), at = bin + (int)Num(v, "byteOffset", 0) + (int)Num(a, "byteOffset", 0); if (stride == 0) stride = bytes * size;
            var r = new float[count * size];
            for (int i = 0; i < count; i++) for (int k = 0; k < size; k++)
                {
                    int o = at + i * stride + k * bytes;
                    switch (type)
                    {
                        case 5126: r[i * size + k] = BitConverter.ToSingle(f, o); break;
                        case 5125: r[i * size + k] = BitConverter.ToUInt32(f, o); break;
                        case 5123: { float x = BitConverter.ToUInt16(f, o); r[i * size + k] = norm ? x / 65535f : x; break; }
                        case 5122: { float x = BitConverter.ToInt16(f, o); r[i * size + k] = norm ? Math.Max(x / 32767f, -1f) : x; break; }
                        case 5121: { float x = f[o]; r[i * size + k] = norm ? x / 255f : x; break; }
                        case 5120: { float x = (sbyte)f[o]; r[i * size + k] = norm ? Math.Max(x / 127f, -1f) : x; break; }
                    }
                }
            return r;
        }
    }
}
