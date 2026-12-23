using System.IO;
using UnityEditor;
using UnityEngine;

namespace Everlife.EditorTools
{
    /// <summary>Import settings for the plant, ground and land pictures made by Tools/nature: _c colour, _n relief with other numbers beside it (so no Unity normal map), grain = plain numbers.</summary>
    public sealed class NatureImport : AssetPostprocessor
    {
        public override uint GetVersion() => 4;
        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith("Assets/Everlife/Resources/Nature/")) return; var t = (TextureImporter)assetImporter; string n = Path.GetFileNameWithoutExtension(assetPath); bool leaves = n.StartsWith("leaves"), land = n.StartsWith("land");
            t.sRGBTexture = n.EndsWith("_c"); t.alphaSource = TextureImporterAlphaSource.FromInput; t.alphaIsTransparency = false; t.mipmapEnabled = true; t.streamingMipmaps = false; t.mipmapFilter = TextureImporterMipFilter.BoxFilter; t.mipMapsPreserveCoverage = n == "leaves_c"; t.alphaTestReferenceValue = 0.42f; t.filterMode = FilterMode.Trilinear; t.wrapMode = leaves || land ? TextureWrapMode.Clamp : TextureWrapMode.Repeat; t.anisoLevel = leaves ? 4 : 8; t.maxTextureSize = 4096; t.npotScale = TextureImporterNPOTScale.None; t.textureCompression = n == "grain" || n == "land_n" ? TextureImporterCompression.Uncompressed : TextureImporterCompression.CompressedHQ;
        }
    }
}
