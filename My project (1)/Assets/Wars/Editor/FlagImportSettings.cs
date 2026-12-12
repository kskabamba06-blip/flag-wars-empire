using UnityEditor;
using UnityEngine;

namespace Wars.EditorTools
{
    /// <summary>Imports flags and the satellite photo so they keep their shape and size, and stay smooth when small.</summary>
    public class FlagImportSettings : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            bool earth = assetPath.Contains("/Resources/Earth/");
            if (!earth && !assetPath.Contains("/Resources/Flags/")) return;
            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Default;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.mipmapEnabled = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            if (earth)
            {
                importer.maxTextureSize = 8192;
                importer.wrapModeU = TextureWrapMode.Repeat;
                importer.filterMode = FilterMode.Trilinear;
                importer.anisoLevel = 4;
            }
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
        }
    }
}
