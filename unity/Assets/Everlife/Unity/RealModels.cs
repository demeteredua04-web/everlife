using System;
using System.Collections.Generic;
using Everlife.Core;
using Everlife.Geometry;
using UnityEngine;

namespace Everlife.Unity
{
    /// <summary>
    /// Detailed furniture of the realistic look (made from Poly Haven's free models by Tools/furniture/convert.html), in the size of the piece it stands for. The player's colours go on cushions and frame.
    /// Below Resources/Photo/furniture: name_shape.bytes, name_info.json (which of the game's materials gives the colours), name_part_c/_n/_r pictures.
    /// </summary>
    public static class RealModels
    {
        [Serializable] sealed class Info { public string[] looks, parts; }
        public sealed class Piece { public Mesh[] meshes; public string[] looks, parts; }
        static readonly Dictionary<string, Piece> all = new Dictionary<string, Piece>(StringComparer.Ordinal); static readonly Dictionary<string, Material> made = new Dictionary<string, Material>(StringComparer.Ordinal); const string Folder = "Photo/furniture/";

        /// <summary>The detailed version of a model such as "furniture/fotel", or null.</summary>
        public static Piece Of(string model)
        {
            if (!RealLook.On || !model.StartsWith("furniture/", StringComparison.Ordinal)) return null; if (all.TryGetValue(model, out var p)) return p; string id = model.Substring(10); var b = Shape(id); if (b == null) return all[model] = null;
            var info = JsonUtility.FromJson<Info>(Text(id)); int at = 0; int Int() { int v = BitConverter.ToInt32(b, at); at += 4; return v; } float[] Floats(int n) { var a = new float[n]; Buffer.BlockCopy(b, at, a, 0, n * 4); at += n * 4; return a; }
            var l = new Mesh[Int()]; for (int i = 0; i < l.Length; i++) { at += 64; Int(); int verts = Int(), tris = Int(); var m = new MeshData { P = Floats(verts * 3), N = Floats(verts * 3), UV = Floats(verts * 2), I = new int[tris * 3] }; for (int k = 1; k < m.UV.Length; k += 2) m.UV[k] = 1 - m.UV[k]; /* these files count downwards */ Buffer.BlockCopy(b, at, m.I, 0, tris * 12); at += tris * 12; l[i] = Convert.ToMesh(m, model + "/" + i); l[i].UploadMeshData(true); }
            return all[model] = new Piece { meshes = l, looks = info.looks, parts = info.parts };
        }
        static byte[] Shape(string id) => Resources.Load<TextAsset>(Folder + id + "_shape")?.bytes;
        static string Text(string id) => Resources.Load<TextAsset>(Folder + id + "_info").text;

        /// <summary>The material of one part, in the colours the player picked. pieces: the plain model's coloured pieces, which know those colours.</summary>
        public static Material Look(Piece p, int part, IList<Art.Piece> pieces, Finishes finishes)
        {
            string file = p.parts[part]; if (file == "glow") { foreach (var q in pieces) if (q.finish.emission != null) return finishes.Of(q.finish); }
            string a = Colour(p.looks[0], pieces), b = p.looks.Length > 1 ? Colour(p.looks[1], pieces) : a, key = file + a + b; if (made.TryGetValue(key, out var m) && m != null) return m; m = new Material(RealFinishes.Shader) { name = "real " + key, enableInstancing = true };
            m.SetTexture("_Photo", Resources.Load<Texture2D>(Folder + file + "_c")); var n = Resources.Load<Texture2D>(Folder + file + "_n"); if (n != null) m.SetTexture("_PhotoN", n); var r = Resources.Load<Texture2D>(Folder + file + "_r"); if (r != null) m.SetTexture("_PhotoR", r); m.SetColor("_BaseColor", Convert.Hex(a)); m.SetColor("_SecondColor", Convert.Hex(b)); m.SetFloat("_Way", 3); m.SetFloat("_Contrast", 0.55f); m.SetFloat("_Relief", 1); m.SetFloat("_Cull", 0); return made[key] = m;
        }
        static string Colour(string look, IList<Art.Piece> pieces) { foreach (var q in pieces) if (q.look == look) return q.finish.tint ?? q.finish.color; return pieces[0].finish.color; }
    }
}
