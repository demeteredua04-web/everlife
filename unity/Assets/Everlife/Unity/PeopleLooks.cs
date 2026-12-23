using System.Collections.Generic;
using Everlife.Core;
using Everlife.Geometry;
using Everlife.People;
using UnityEngine;

namespace Everlife.Unity
{
    /// <summary>A part of the people's materials (hair, skin, clothes…). Each looks only after the names it knows.</summary>
    public interface ILook
    {
        /// <summary>Worker thread, before Of: slow work such as decoding or painting pictures. Unknown names are ignored. Must not touch Unity objects.</summary>
        void Prepare(Person p, Appearance a, string stage);
        /// <summary>Main thread. Null if the name belongs to another look. Must never wait for a worker.</summary>
        Material Of(Person p, PersonPart part);
        /// <summary>The person (or this look of theirs) is gone.</summary>
        void Release(Person p);
        /// <summary>Simpler materials for phones.</summary>
        bool Lite { get; set; }
    }

    /// <summary>
    /// Finds the material of every piece of a person. Rules for all shaders of people:
    ///   vertex colour COLOR = "color" or "aTint" (linear light, not to be converted) · TEXCOORD0 = uv · TEXCOORD1 = aTwo (3) · TEXCOORD2 = aCut (4) · TEXCOORD3 = aF (4) · TEXCOORD4 = aRib (1) · TEXCOORD5 = aFold (4, only for the realistic look)
    /// </summary>
    public sealed class PeopleLooks : IPeopleLooks
    {
        static readonly Dictionary<string, int> Map = new Dictionary<string, int> { ["aTwo"] = 1, ["aCut"] = 2, ["aF"] = 3, ["aRib"] = 4, ["aFold"] = 5 };
        public readonly List<ILook> looks = new List<ILook>(); readonly HairLook hair; readonly PlainLooks plain; readonly Pictures pictures;
        public PeopleLooks(Pictures pictures, Finishes finishes, bool lite) { this.pictures = pictures; hair = new HairLook(pictures) { Lite = lite }; plain = new PlainLooks(finishes); looks.Add(new ClothLook()); looks.Add(new SkinLook(pictures)); foreach (var l in looks) l.Lite = lite; }
        public IReadOnlyDictionary<string, int> Channels => Map;
        public object Prepare(Person p, Appearance a, string stage) { foreach (var x in p.parts) hair.Prepare(x.material); foreach (var l in looks) l.Prepare(p, a, stage); return p; }
        public Material Of(Person p, PersonPart part, object prepared) { var m = hair.Of(part.material); if (m != null) return m; foreach (var l in looks) if ((m = l.Of(p, part)) != null) return m; return plain.Of(p, part, prepared); }
        public void Release(object prepared) { foreach (var l in looks) l.Release((Person)prepared); }
        public void Frame() => pictures.Serve();
        /// <summary>The same mesh (shared arrays) with the tint under the name of the vertex colour.</summary>
        public MeshData Shape(MeshData d)
        {
            if (d.Extra == null || d.Extra.ContainsKey("color") || !d.Extra.TryGetValue("aTint", out var tint)) return d; var x = new Dictionary<string, MeshData.Attr>(d.Extra) { ["color"] = tint }; x.Remove("aTint"); return new MeshData { P = d.P, N = d.N, UV = d.UV, I = d.I, Material = d.Material, Extra = x };
        }
    }
}
