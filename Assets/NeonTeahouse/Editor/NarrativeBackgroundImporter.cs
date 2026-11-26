using UnityEditor;
using UnityEngine;

namespace NeonTeahouse.Editor
{
    public sealed class NarrativeBackgroundImporter : AssetPostprocessor
    {
        public static void ReimportFrozenBackgrounds()
        {
            var text = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/NeonTeahouse/Resources/NarrativeBackgroundMap.json");
            if (text == null) throw new System.InvalidOperationException("Import the frozen background map before reimporting art.");
            var map = NeonTeahouse.UI.NarrativeBackgroundMap.Parse(text.text);
            foreach (var id in map.backgroundIds) AssetDatabase.ImportAsset(
                "Assets/NeonTeahouse/Resources/NarrativeBackgrounds/" + id + ".png", ImportAssetOptions.ForceUpdate);
            AssetDatabase.ImportAsset("Assets/NeonTeahouse/Resources/NarrativeBackgrounds/Events/danfeng-entry-permitted.png", ImportAssetOptions.ForceUpdate);
        }

        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith("Assets/NeonTeahouse/Resources/NarrativeBackgrounds/", System.StringComparison.Ordinal)) return;
            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 100;
            importer.spritePivot = new Vector2(.5f, .5f);
            importer.mipmapEnabled = false;
            importer.maxTextureSize = 1024;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.filterMode = FilterMode.Point;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.npotScale = TextureImporterNPOTScale.None;
        }
    }
}
