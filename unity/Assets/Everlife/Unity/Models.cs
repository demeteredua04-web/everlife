using System.Collections.Generic;
using Everlife.Core;
using Everlife.Geometry;
using UnityEngine;
using UnityEngine.Rendering;

namespace Everlife.Unity
{
    /// <summary>Furniture, food, trees and churches from the exported model files. Meshes are read once and shared; colours are only a matter of materials.</summary>
    public sealed class Models
    {
        public readonly Finishes finishes; readonly Dictionary<string, Mesh[]> meshes = new Dictionary<string, Mesh[]>(); Mesh cube; Art Art => finishes.art;
        public Models(Finishes f) { finishes = f; if (RealLook.On) Countryside.Prepare(); /* realistic look: plants start growing while the rest loads */ }

        /// <summary>The bare geometry of a model, for clicking on it.</summary>
        public MeshData[] Shape(string model) => Glb.Read(Files.Bytes("Models/" + System.IO.Path.ChangeExtension(Art.models[model].file, null))).ToArray();
        /// <summary>One mesh per coloured piece of the model, in the order of Art.Pieces.</summary>
        Mesh[] Of(string model)
        {
            if (meshes.TryGetValue(model, out var r)) return r; var info = Art.models[model]; var nodes = new Dictionary<string, MeshData>(); foreach (var d in Glb.Read(Files.Bytes("Models/" + System.IO.Path.ChangeExtension(info.file, null)))) nodes[d.Material] = d;
            var l = new List<Mesh>(); foreach (var p in Art.Pieces(model, null, null)) l.Add(Convert.ToMesh(Cut(nodes[p.look], p), model + "/" + p.look)); foreach (var m in l) m.UploadMeshData(true); return meshes[model] = l.ToArray();
        }
        static MeshData Cut(MeshData d, Art.Piece p)
        {
            if (p.firstVert == 0 && p.verts == d.VertexCount) return d; float[] Part(float[] a, int s) { if (a == null) return null; var o = new float[p.verts * s]; System.Array.Copy(a, p.firstVert * s, o, 0, o.Length); return o; }
            var m = new MeshData { P = Part(d.P, 3), N = Part(d.N, 3), UV = Part(d.UV, 2), I = new int[p.tris * 3], Material = d.Material }; for (int i = 0; i < m.I.Length; i++) m.I[i] = d.I[p.firstTri * 3 + i] - p.firstVert; return m;
        }

        public GameObject Make(string model, string defId, IList<string> colors, string name = null)
        {
            if (RealLook.On && Greenery.Make(model, colors, name, (to, keep) => { var q = Art.Pieces(model, defId, colors); var w = Of(model); for (int i = 0; i < q.Count; i++) if (keep(q[i], i)) Add(to, w[i], finishes.For(q[i].look, q[i].finish), true); }) is GameObject plant) return plant; // realistic look: real plants
            var g = new GameObject(name ?? model); var ps = Art.Pieces(model, defId, colors); bool shadow = !Art.models[model].noShadow; var fine = RealModels.Of(model); if (fine != null) { for (int i = 0; i < fine.meshes.Length; i++) Add(g.transform, fine.meshes[i], RealModels.Look(fine, i, ps, finishes), shadow); return g; }
            var ms = Of(model); for (int i = 0; i < ps.Count; i++) Add(g.transform, ms[i], finishes.For(ps[i].look, ps[i].finish), shadow && !ps[i].finish.Transparent); return g;
        }
        /// <summary>An object of the game as it looks now: colours, growth, food left, a painting in progress.</summary>
        public GameObject Make(PlacedObject o, string modelId = null)
        {
            string id = modelId ?? o.defId; var g = Make(Art.ModelOf(id, o.colors, o.state), id, o.colors, o.id); string x = Art.Extra(o.defId, o.state); if (x != null) Make(x, null, null).transform.SetParent(g.transform, false);
            if (o.defId == "festoallvany") foreach (var d in Art.Painting(o.state)) { var t = Add(g.transform, Cube(), finishes.Of(Art.FinishOf("matt", d.color)), false); t.localPosition = Convert.V(d.x, d.y, d.z); t.localRotation = Convert.Q(Quat.Euler(d.rx, 0, d.rz)); t.localScale = new Vector3((float)d.w, (float)d.h, (float)d.d); }
            return g;
        }
        Mesh Cube() => cube != null ? cube : cube = Convert.ToMesh(Prim.Box(1, 1, 1), "cube");
        public static Transform Add(Transform parent, Mesh mesh, Material mat, bool cast, bool receive = true)
        {
            var g = new GameObject(mesh.name); g.transform.SetParent(parent, false); g.AddComponent<MeshFilter>().sharedMesh = mesh; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = cast ? ShadowCastingMode.On : ShadowCastingMode.Off; r.receiveShadows = receive; if (RealLook.On && mat != null && mat.globalIlluminationFlags == MaterialGlobalIlluminationFlags.RealtimeDirectEmission) { r.shadowCastingMode = ShadowCastingMode.Off; r.renderingLayerMask = RealLook.Shining; } return g.transform;
        }
    }
}
