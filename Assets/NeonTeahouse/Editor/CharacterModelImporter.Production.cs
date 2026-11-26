using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using NeonTeahouse.UI;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace NeonTeahouse.Editor
{
    public static partial class CharacterModelImporter
    {
        public const string ProductionManifestPath = "Work/SevenLive2DIntegration20261027/asset-manifest.json";
        public const string ProductionResultPath = "Work/SevenLive2DIntegration20261027/import-result.json";
        private const string ProductionRoot = "Assets/NeonTeahouse/ProductionCharacters/";
        private static readonly string[] ProductionBehaviorTags =
            { "idle", "listen", "think", "hesitate", "tense", "resolve", "warm", "sad", "surprised", "farewell" };
        private static readonly string[] ProductionScriptTags =
        {
            "freeze", "breath_catch", "pain_restraint", "embarrassed", "wry_smile", "tired_smile",
            "hand_tremble", "tears_fall", "recover_tears", "inhale_aroma", "bitter_taste", "look_back",
            "guilt", "cup_hold", "cup_tremble", "focus_lost", "focus_return"
        };

        [MenuItem("Neon Teahouse/Import Approved Seven Live2D Models")]
        public static void ImportProductionCharacters()
        {
            var projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            var reports = new JArray();
            var result = new JObject
            {
                ["schemaVersion"] = 1, ["timestampUtc"] = DateTime.UtcNow.ToString("o"),
                ["unityVersion"] = Application.unityVersion, ["manifest"] = ProductionManifestPath,
                ["registry"] = RegistryPath, ["success"] = false, ["characters"] = reports,
                ["errors"] = new JArray()
            };
            try
            {
                if (Application.isPlaying) throw new InvalidOperationException("Production import requires EditMode.");
                var manifest = JObject.Parse(File.ReadAllText(Path.Combine(projectRoot, ProductionManifestPath)));
                if ((int?)manifest["schemaVersion"] != 1 || (int?)manifest["modelCount"] != 7)
                    throw new InvalidDataException("Unsupported seven-model manifest.");
                var entries = (manifest["characters"] as JArray)?.OfType<JObject>().ToArray();
                if (entries == null || entries.Length != 7)
                    throw new InvalidDataException("The approved production manifest must contain seven outfits.");
                var sources = new List<CharacterSource>();
                var keys = new HashSet<string>(StringComparer.Ordinal);
                foreach (var entry in entries)
                {
                    var key = RequiredString(entry, "key");
                    var root = RequiredString(entry, "assetRoot");
                    if (!keys.Add(key) || root != ProductionRoot + key)
                        throw new InvalidDataException("Invalid or duplicate production outfit root: " + key);
                    var source = new CharacterSource
                    {
                        Id = RequiredString(entry, "id"), Speaker = RequiredString(entry, "speaker"),
                        Customer = (string)entry["customer"] ?? "", Root = root,
                        ModelPath = RequiredString(entry, "model3AssetPath"),
                        Defaults = new[] { "Idle", "Behavior_listen", "Behavior_tense", "Behavior_resolve", "hurt", "smile", "" },
                        Report = new JObject
                        {
                            ["key"] = key, ["id"] = (string)entry["id"], ["outfitId"] = (string)entry["outfitId"],
                            ["model3AssetPath"] = (string)entry["model3AssetPath"], ["success"] = false,
                            ["errors"] = new JArray(), ["assets"] = new JObject()
                        }
                    };
                    reports.Add(source.Report);
                    ValidateProductionFiles(projectRoot, entry, source);
                    ReadProductionMappings(projectRoot, source);
                    ValidateSources(projectRoot, source);
                    sources.Add(source);
                }
                // All seven packages and motion JSON are validated before generating any Unity assets.
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                var instanceIds = BuildMotionInstanceIds(sources.SelectMany(s => s.Motions).Select(m => m.Path));
                var profiles = new List<CharacterModelProfile>();
                for (var index = 0; index < sources.Count; index++)
                {
                    var source = sources[index];
                    var entry = entries[index];
                    try
                    {
                        var fallbackPath = RequiredString(entry, "fallbackAssetPath");
                        ImportProductionPortrait(fallbackPath);
                        var profile = ImportCharacter(source, instanceIds);
                        profile.outfitId = RequiredString(entry, "outfitId");
                        profile.motionControlsExpression = true;
                        profile.fallbackSprite = AssetDatabase.LoadAssetAtPath<Sprite>(fallbackPath);
                        if (profile.fallbackSprite == null) throw new InvalidDataException("Missing production fallback sprite: " + fallbackPath);
                        profile.behaviors = ProductionBehaviorTags.Select(tag => new CharacterBehaviorBinding
                        {
                            tag = tag, motionTag = tag == "idle" ? "Idle" : "Behavior_" + tag,
                            // Approved reference performances contain the face curves already.
                            expressionTag = ""
                        }).Concat(ProductionScriptTags.Select(tag => new CharacterBehaviorBinding
                        {
                            tag = tag, motionTag = "Script_" + tag, expressionTag = ""
                        })).ToArray();
                        ThrowErrors(profile.Validate(), source.Id + "/" + profile.outfitId);
                        EditorUtility.SetDirty(profile);
                        profiles.Add(profile);
                        source.Report["success"] = true;
                        source.Report["behaviorCount"] = profile.behaviors.Length;
                        source.Report["fallbackSprite"] = fallbackPath;
                    }
                    catch (Exception error)
                    {
                        ((JArray)source.Report["errors"]).Add(error.ToString());
                        throw;
                    }
                }
                var registry = LoadOrCreate<CharacterModelRegistry>(RegistryPath);
                registry.characters = profiles.Where(profile => profile.outfitId == "casual").ToArray();
                registry.outfits = profiles.Where(profile => profile.outfitId != "casual").ToArray();
                registry.productionDirections = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/NeonTeahouse/Data/character-presentation.json");
                if (registry.productionDirections == null) throw new InvalidDataException("Missing production presentation directions.");
                if (registry.characters.Length != 6 || registry.outfits.Length != 1)
                    throw new InvalidDataException("Production registry must have six identities and the armored Taki outfit.");
                ThrowErrors(registry.Validate(), "Production registry");
                EditorUtility.SetDirty(registry);
                AssetDatabase.SaveAssets();
                RefitProductionCharacters();
                result["success"] = true;
                result["defaultCharacterCount"] = registry.characters.Length;
                result["additionalOutfitCount"] = registry.outfits.Length;
            }
            catch (Exception error)
            {
                ((JArray)result["errors"]).Add(error.ToString());
                throw;
            }
            finally
            {
                var output = Path.Combine(projectRoot, ProductionResultPath);
                Directory.CreateDirectory(Path.GetDirectoryName(output));
                File.WriteAllText(output, result.ToString(), new UTF8Encoding(false));
                Debug.Log("Approved seven Live2D import result: " + result);
            }
        }

        private static void ValidateProductionFiles(string projectRoot, JObject entry, CharacterSource source)
        {
            RequireAssetPath(projectRoot, source.Root, source.ModelPath);
            var files = entry["files"] as JArray ?? throw new InvalidDataException("Missing production file hashes.");
            var seen = new HashSet<string>(StringComparer.Ordinal);
            using (var sha = SHA256.Create())
                foreach (var file in files.OfType<JObject>())
                {
                    var path = RequiredString(file, "assetPath");
                    RequireAssetPath(projectRoot, source.Root, path);
                    if (!seen.Add(path)) throw new InvalidDataException("Duplicate production resource: " + path);
                    using (var stream = File.OpenRead(Path.Combine(projectRoot, path)))
                        if (stream.Length != (long?)file["sizeBytes"] || Hex(sha.ComputeHash(stream)) != (string)file["sha256"])
                            throw new InvalidDataException("Approved production hash/size mismatch: " + path);
                }
            var model = JObject.Parse(File.ReadAllText(Path.Combine(projectRoot, source.ModelPath)));
            var refs = model["FileReferences"] as JObject ?? throw new InvalidDataException("Missing production FileReferences.");
            var closure = new HashSet<string>(StringComparer.Ordinal) { source.ModelPath, RequiredString(entry, "fallbackAssetPath") };
            foreach (var property in refs.Properties())
            {
                if (property.Value.Type == Newtonsoft.Json.Linq.JTokenType.String)
                    closure.Add(ResolveReference(projectRoot, source, (string)property.Value));
                else if (property.Value is JArray array)
                    foreach (var value in array)
                        closure.Add(ResolveReference(projectRoot, source, value.Type == JTokenType.String ? (string)value : (string)value["File"]));
                else if (property.Value is JObject groups)
                    foreach (var value in groups.Properties().SelectMany(p => (JArray)p.Value))
                        closure.Add(ResolveReference(projectRoot, source, (string)value["File"]));
                else throw new InvalidDataException("Unsupported production reference: " + property.Name);
            }
            if (!seen.SetEquals(closure)) throw new InvalidDataException("Production runtime closure differs from model3: " + source.Root);
        }

        private static void ReadProductionMappings(string projectRoot, CharacterSource source)
        {
            var model = JObject.Parse(File.ReadAllText(Path.Combine(projectRoot, source.ModelPath)));
            var refs = (JObject)model["FileReferences"];
            foreach (var group in ((JObject)refs["Motions"]).Properties())
            {
                // English formal aliases are authoritative. Chinese archive aliases include a
                // stale focus-lost export; never select them merely by matching a display name.
                if (group.Name != "Idle" && !group.Name.StartsWith("Behavior_", StringComparison.Ordinal) &&
                    !group.Name.StartsWith("Gesture_", StringComparison.Ordinal) &&
                    !ProductionScriptTags.Any(tag => group.Name == "Script_" + tag)) continue;
                var entries = group.Value as JArray;
                if (entries == null || entries.Count != 1) throw new InvalidDataException("Ambiguous production motion: " + group.Name);
                var entry = (JObject)entries[0];
                source.Motions.Add(new MotionSource
                {
                    Tag = group.Name, Path = ResolveReference(projectRoot, source, (string)entry["File"]),
                    FadeIn = ReadFadeTime(entry, "FadeInTime"), FadeOut = ReadFadeTime(entry, "FadeOutTime")
                });
            }
            foreach (var entry in ((JArray)refs["Expressions"]).OfType<JObject>())
                source.Expressions.Add(new ExpressionSource
                {
                    Tag = RequiredString(entry, "Name"), Path = ResolveReference(projectRoot, source, RequiredString(entry, "File"))
                });
            foreach (var tag in ProductionScriptTags)
                if (!source.Motions.Any(m => m.Tag == "Script_" + tag))
                    throw new InvalidDataException("Missing formal script action: " + source.Root + "/" + tag);
        }

        private static void ImportProductionPortrait(string path)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) throw new InvalidDataException("Missing production portrait importer: " + path);
            if (importer.textureType == TextureImporterType.Sprite && importer.spriteImportMode == SpriteImportMode.Single &&
                importer.alphaIsTransparency && !importer.mipmapEnabled) return;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.maxTextureSize = 4096;
            importer.SaveAndReimport();
        }

        public static void RefitProductionCharacters()
        {
            var registry = AssetDatabase.LoadAssetAtPath<CharacterModelRegistry>(RegistryPath);
            var report = new JArray();
            foreach (var profile in registry.characters.Concat(registry.outfits))
            {
                var root = Object.Instantiate(profile.modelPrefab);
                try
                {
                    var model = root.GetComponent<Live2D.Cubism.Core.CubismModel>();
                    model.ForceUpdateNow();
                    var face = model.Drawables.Single(x => x.Id == "ArtMeshFace");
                    var bounds = new Bounds(face.VertexPositions[0], Vector3.zero);
                    foreach (var vertex in face.VertexPositions) bounds.Encapsulate(vertex);
                    if (bounds.size.y <= 0) throw new InvalidDataException("Empty production face: " + profile.characterId);
                    // Match readable face size, since the approved set mixes full-body and
                    // waist-up drawings. Lower bodies stay behind the existing dialogue frame.
                    var scale = 1.25f / bounds.size.y;
                    var center = new Vector3(-bounds.center.x * scale, 1.65f - bounds.center.y * scale, 0);
                    profile.modelScale = Vector3.one * scale;
                    profile.businessPosition = center;
                    profile.dialoguePosition = center + new Vector3(profile.characterId == "taki" ? -4.6f : 4.6f, 0, 0);
                    var canvas = model.CanvasInformation;
                    profile.fallbackScaleRatio = profile.fallbackSprite.pixelsPerUnit / canvas.PixelsPerUnit;
                    profile.fallbackOriginOffset = new Vector3((canvas.CanvasWidth / 2 - canvas.CanvasOriginX) / canvas.PixelsPerUnit,
                        (canvas.CanvasHeight / 2 - canvas.CanvasOriginY) / canvas.PixelsPerUnit, 0);
                    EditorUtility.SetDirty(profile);
                    report.Add(new JObject { ["character"] = profile.characterId, ["outfit"] = profile.outfitId,
                        ["faceHeightWorld"] = bounds.size.y * scale, ["scale"] = scale,
                        ["fallbackScaleRatio"] = profile.fallbackScaleRatio });
                }
                finally { Object.DestroyImmediate(root); }
            }
            AssetDatabase.SaveAssets();
            File.WriteAllText("Work/SevenLive2DIntegration20261027/framing-result.json", report.ToString());
        }
    }
}
