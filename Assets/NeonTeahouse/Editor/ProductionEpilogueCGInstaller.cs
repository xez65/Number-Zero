using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using NeonTeahouse.Content;
using UnityEditor;
using UnityEngine;

namespace NeonTeahouse.Editor
{
    /// <summary>Append two reviewed pixel stills. Existing illustrations, videos, fallback metadata and voices keep their objects and values.</summary>
    public static class ProductionEpilogueCGInstaller
    {
        public const string ManifestPath="Assets/NeonTeahouse/Cinematics/ProductionCG20261117/import-manifest.json";
        private const string Destination="Assets/NeonTeahouse/Cinematics/ProductionCG20261117/";
        [Serializable]private sealed class Manifest{public string narrativeRevision;public int expectedCueCountBefore,expectedCueCountAfter;public string[] preservedCueIds;public Item[] items;}
        [Serializable]private sealed class Item{public string id,sourcePath,assetPath,sha256,expectedText;public int width,height;public CinematicCue cue;}
        [Serializable]private sealed class BindingManifest{public string narrativeRevision;public CinematicCue[] cues;}
        [Serializable]private sealed class Report{public int previousCues,newCues,retainedCues,voiceSlots;public bool existingCuesUnchanged;public string[] imagePaths,sha256;}

        [MenuItem("Neon Teahouse/Cinematics/Install Reviewed Epilogue CG 20261117")]
        public static void Install()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("请先退出播放模式。");
            var manifest=JsonUtility.FromJson<Manifest>(File.ReadAllText(ManifestPath));
            if(manifest==null||manifest.items==null||manifest.items.Length!=4||manifest.preservedCueIds==null||manifest.preservedCueIds.Length!=34||
                manifest.items.Select(x=>x.id).Distinct().Count()!=4||manifest.expectedCueCountBefore!=34||manifest.expectedCueCountAfter!=38)
                throw new InvalidOperationException("Expected exactly four reviewed images and 34 retained cue identities.");
            var media=AssetDatabase.LoadAssetAtPath<CinematicCatalog>(CinematicCatalogInstaller.CatalogPath);
            if(media==null||media.narrativeRevision!=manifest.narrativeRevision)throw new InvalidOperationException("The existing formal cinematic catalog is missing or has a different narrative revision.");
            var newIds=manifest.items.Select(x=>x.id).ToArray();
            var retained=media.cues.Where(x=>!newIds.Contains(x.id)).ToArray();
            if(!retained.Select(x=>x.id).SequenceEqual(manifest.preservedCueIds))throw new InvalidOperationException("Existing cue order or identities changed; review before installing.");
            var before=retained.Select(x=>JsonUtility.ToJson(x)).ToArray();var voicesBefore=media.voices.Select(x=>JsonUtility.ToJson(x)).ToArray();
            var narrative=FourDayNarrativeContent.Load(File.ReadAllText("Assets/NeonTeahouse/Data/four-day-narrative.json"));
            var bindings=JsonUtility.FromJson<BindingManifest>(File.ReadAllText(CinematicCatalogInstaller.ManifestPath));
            if(bindings.narrativeRevision!=manifest.narrativeRevision||bindings.cues.Length!=38)throw new InvalidOperationException("Apply the synchronized 38-cue source manifest first.");
            foreach(var item in manifest.items)
            {
                var node=narrative.Find(item.cue.sequenceId)?.nodes.SingleOrDefault(x=>x.id==item.cue.startNodeId);
                if(node==null||node.text!=item.expectedText||item.id!=item.cue.id||item.cue.startNodeId!=item.cue.endNodeId||!item.cue.transitionBeforeDialogue||item.cue.IsBoundary)
                    throw new InvalidOperationException("The reviewed still no longer agrees with its exact paragraph: "+item.id);
                var authored=bindings.cues.SingleOrDefault(x=>x.id==item.id);
                if(authored==null||JsonUtility.ToJson(authored)!=JsonUtility.ToJson(item.cue))throw new InvalidOperationException("Source cue definitions disagree: "+item.id);
                ValidatePathsAndHash(item);
            }
            var additions=new CinematicCue[manifest.items.Length];
            for(var i=0;i<manifest.items.Length;i++)
            {
                var item=manifest.items[i];Directory.CreateDirectory(Path.GetDirectoryName(item.assetPath));
                if(!File.Exists(item.assetPath))File.Copy(item.sourcePath,item.assetPath,false);
                AssetDatabase.ImportAsset(item.assetPath,ImportAssetOptions.ForceSynchronousImport);
                var importer=AssetImporter.GetAtPath(item.assetPath) as TextureImporter;
                if(importer==null)throw new InvalidOperationException("Image importer unavailable: "+item.id);
                importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;
                importer.filterMode=FilterMode.Bilinear;importer.textureCompression=TextureImporterCompression.Uncompressed;
                importer.mipmapEnabled=false;importer.npotScale=TextureImporterNPOTScale.None;importer.maxTextureSize=2048;
                importer.sRGBTexture=true;importer.alphaIsTransparency=true;importer.wrapMode=TextureWrapMode.Clamp;importer.isReadable=false;
                importer.SaveAndReimport();
                var sprite=AssetDatabase.LoadAssetAtPath<Sprite>(item.assetPath);
                if(sprite==null||sprite.rect.size!=new Vector2(item.width,item.height)||item.width!=1920||item.height!=1080)
                    throw new InvalidOperationException("The epilogue CG must remain exactly 1920 x 1080: "+item.id);
                var added=JsonUtility.FromJson<CinematicCue>(JsonUtility.ToJson(item.cue));added.illustration=sprite;additions[i]=added;
            }
            var prepared=UnityEngine.Object.Instantiate(media);
            try
            {
                prepared.cues=retained.Concat(additions).ToArray();var errors=prepared.Validate(narrative);
                if(errors.Length!=0)throw new InvalidOperationException(string.Join("; ",errors));
                if(!before.SequenceEqual(retained.Select(x=>JsonUtility.ToJson(x)))||!voicesBefore.SequenceEqual(media.voices.Select(x=>JsonUtility.ToJson(x))))
                    throw new InvalidOperationException("An existing cinematic or voice changed during preparation.");
                var pages=AssetDatabase.LoadAssetAtPath<NeonTeahouse.UI.PageArtCatalog>(PageArtInstaller.CatalogPath);
                if(pages==null||pages.cinematics!=media)throw new InvalidOperationException("The formal PageArtCatalog no longer references this catalog.");
                var previousCount=media.cues.Length;
                Undo.RecordObject(media,"Append reviewed epilogue pixel CG");media.cues=prepared.cues;
                EditorUtility.SetDirty(media);AssetDatabase.SaveAssets();
                var directory="Work/ReleaseReadiness20261113/epilogue-cg-20261117/integration";Directory.CreateDirectory(directory);
                File.WriteAllText(Path.Combine(directory,"import-result.json"),JsonUtility.ToJson(new Report{
                    previousCues=previousCount,newCues=media.cues.Length,retainedCues=retained.Length,voiceSlots=media.voices.Length,existingCuesUnchanged=true,
                    imagePaths=manifest.items.Select(x=>x.assetPath).ToArray(),sha256=manifest.items.Select(x=>Hash(x.assetPath)).ToArray()},true));
            }
            finally{UnityEngine.Object.DestroyImmediate(prepared);}
        }
        private static void ValidatePathsAndHash(Item item)
        {
            if(!item.assetPath.StartsWith(Destination,StringComparison.Ordinal)||item.assetPath.Contains("..")||!item.assetPath.EndsWith(".png",StringComparison.Ordinal))
                throw new InvalidOperationException("Invalid new-CG destination.");
            var source=Path.GetFullPath(item.sourcePath);var work=Path.GetFullPath("Work")+Path.DirectorySeparatorChar;
            if(!source.StartsWith(work,StringComparison.OrdinalIgnoreCase))throw new InvalidOperationException("The reviewed source must stay inside Work.");
            if(File.Exists(source)&&Hash(source)!=item.sha256)throw new InvalidOperationException("Reviewed source checksum changed: "+item.id);
            if(File.Exists(item.assetPath)&&Hash(item.assetPath)!=item.sha256)throw new InvalidOperationException("An existing CG will not be overwritten: "+item.id);
            if(!File.Exists(source)&&!File.Exists(item.assetPath))throw new FileNotFoundException("Reviewed CG source unavailable.",source);
        }
        private static string Hash(string path)
        {using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(path))).Replace("-","").ToLowerInvariant();}
    }
}
