using UnityEditor;
using UnityEngine;

namespace Imagine.EditorTools
{
    /// <summary>
    /// Les images du skin d'interface (Resources/UI/Skin) s'importent en qualité « interface » :
    /// pas de mipmaps, pas de redimensionnement en puissance de 2, pas de compression qui baverait sur les bords dorés.
    /// </summary>
    public class UISkinImporter : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            if (!assetPath.Replace('\\', '/').Contains("/Resources/UI/Skin/")) return;
            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Default;
            importer.mipmapEnabled = false;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.maxTextureSize = 4096;
        }
    }
}
