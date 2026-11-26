using UnityEditor;
using UnityEngine;

namespace NeonTeahouse.Editor
{
    public sealed class Day1AssetPostprocessor : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            if (!DayArtImportScope.IsDayArt(assetPath))
            {
                return;
            }

            var importer = assetImporter as TextureImporter;
            if (importer == null)
            {
                return;
            }

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Bilinear;
            importer.maxTextureSize = 4096;

            if (assetPath.IndexOf(
                    "/ui/",
                    System.StringComparison.OrdinalIgnoreCase) >= 0)
            {
                importer.spriteBorder = new Vector4(40f, 40f, 40f, 40f);
            }

            var standalone = importer.GetPlatformTextureSettings("Standalone");
            standalone.overridden = true;
            standalone.maxTextureSize = 4096;
            standalone.format = TextureImporterFormat.RGBA32;
            importer.SetPlatformTextureSettings(standalone);
        }
    }
}
