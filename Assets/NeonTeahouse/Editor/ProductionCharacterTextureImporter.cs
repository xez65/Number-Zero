using UnityEditor;
using UnityEngine;

namespace NeonTeahouse.Editor
{
    public sealed class ProductionCharacterTextureImporter : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith("Assets/NeonTeahouse/ProductionCharacters/")) return;
            var texture = (TextureImporter)assetImporter;
            var portrait = assetPath.EndsWith("/fallback.png");
            texture.textureType = portrait ? TextureImporterType.Sprite : TextureImporterType.Default;
            texture.spriteImportMode = portrait ? SpriteImportMode.Single : SpriteImportMode.None;
            texture.alphaIsTransparency = true;
            texture.mipmapEnabled = false;
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;
            texture.maxTextureSize = 4096;
            texture.textureCompression = TextureImporterCompression.Uncompressed;
            var standalone = texture.GetPlatformTextureSettings("Standalone");
            standalone.overridden = true;
            standalone.maxTextureSize = 4096;
            standalone.format = TextureImporterFormat.RGBA32;
            texture.SetPlatformTextureSettings(standalone);
        }
    }
}
