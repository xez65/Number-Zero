using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using Live2D.Cubism.Core;
using Live2D.Cubism.Framework;
using Live2D.Cubism.Framework.Expression;
using Live2D.Cubism.Framework.Json;
using Live2D.Cubism.Framework.Motion;
using Live2D.Cubism.Framework.MotionFade;
using Live2D.Cubism.Rendering;
using NeonTeahouse.UI;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace NeonTeahouse.Editor
{
    /// <summary>
    /// Explicitly repairs package-local Cubism resources. No SDK import callbacks are invoked.
    /// Batch entry: -executeMethod NeonTeahouse.Editor.CharacterModelImporter.ImportConfiguredCharacters.
    /// </summary>
    public static partial class CharacterModelImporter
    {
        public const string ManifestPath = "tmp/moc3-character-20261012/resource-manifest.json";
        public const string ResultPath = "tmp/moc3-character-20261012/character-import-result.json";
        public const string RegistryPath = "Assets/NeonTeahouse/Characters/CharacterModelRegistry.asset";
        private const string DesignPath = "Locus/knowledge/design/neon-teahouse-worldbuilding.md";
        private const string CharactersRoot = "Assets/NeonTeahouse/Characters/";
        private const string GeneratedDirectory = "/Generated/CharacterModelImporter";

        private sealed class MotionSource
        {
            public string Tag;
            public string Path;
            public float FadeIn = -1;
            public float FadeOut = -1;
            public CubismMotion3Json Json;
        }

        private sealed class ExpressionSource
        {
            public string Tag;
            public string Path;
            public CubismExp3Json Json;
        }

        private sealed class CharacterSource
        {
            public string Id;
            public string Speaker;
            public string Customer;
            public string Root;
            public string ModelPath;
            public string Generated => Root + GeneratedDirectory;
            public string[] Defaults;
            public List<MotionSource> Motions = new List<MotionSource>();
            public List<ExpressionSource> Expressions = new List<ExpressionSource>();
            public JObject Report;
        }

        // These are approved tags, not a rule for deriving a speaker from a filename or prefix.
        private static readonly Dictionary<string, string[]> DefaultTags = new Dictionary<string, string[]>(StringComparer.Ordinal)
        {
            { "taki", new[] { "idle01", "thinking01", "angry01", "bye01", "sad01", "smile01", "default" } },
            { "suyo", new[] { "soyo/idle01", "soyo/thinking01", "soyo/odoodo01", "soyo/bye01", "soyo/sad01", "soyo/smile01", "soyo/default" } },
            { "eri", new[] { "anon/idle01", "anon/thinking01", "anon/thinking01", "anon/idle01", "anon/thinking01", "anon/smile01", "anon/default" } },
            { "tomori", new[] { "mtn_idle01_C", "mtn_thinking01_C", "mtn_angry01_C", "mtn_bye01_C", "exp_sad01", "exp_smile01", "" } },
            { "sakiko", new[] { "sakiko_idle01", "sakiko_thinking01", "sakiko_angry01", "sakiko_bye01", "sakiko_sad01", "sakiko_smile01", "sakiko_default" } },
            { "anon", new[] { "anon_idle01", "anon_thinking01", "anon_angry01", "anon_bye01", "anon_sad01", "anon_smile01", "anon_default" } }
        };

        public static void ImportConfiguredCharacters()
        {
            var projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            var reports = new JArray();
            var result = new JObject
            {
                ["schemaVersion"] = 1,
                ["timestampUtc"] = DateTime.UtcNow.ToString("o"),
                ["unityVersion"] = Application.unityVersion,
                ["manifest"] = ManifestPath,
                ["registry"] = RegistryPath,
                ["success"] = false,
                ["characters"] = reports,
                ["errors"] = new JArray()
            };
            try
            {
                if (Application.isPlaying) throw new InvalidOperationException("Import requires EditMode.");
                var sources = ReadConfiguration(projectRoot, reports);
                // Validate every character before writing any Unity asset.
                foreach (var source in sources)
                {
                    if (((JArray)source.Report["errors"]).Count != 0) continue;
                    try { ValidateSources(projectRoot, source); }
                    catch (Exception error) { ((JArray)source.Report["errors"]).Add(error.Message); }
                }
                if (sources.Any(s => ((JArray)s.Report["errors"]).Count != 0))
                    throw new InvalidDataException("Character resource validation failed; see per-character errors.");

                var instanceIds = BuildMotionInstanceIds(sources.SelectMany(s => s.Motions).Select(m => m.Path));
                var profiles = new List<CharacterModelProfile>();
                foreach (var source in sources)
                {
                    try
                    {
                        profiles.Add(ImportCharacter(source, instanceIds));
                        source.Report["success"] = true;
                    }
                    catch (Exception error)
                    {
                        ((JArray)source.Report["errors"]).Add(error.ToString());
                        throw new InvalidOperationException("Import failed for " + source.Id, error);
                    }
                }
                var registry = LoadOrCreate<CharacterModelRegistry>(RegistryPath);
                registry.characters = profiles.ToArray();
                ThrowErrors(registry.Validate(), "Registry");
                EditorUtility.SetDirty(registry);
                AssetDatabase.SaveAssets();
                result["success"] = true;
            }
            catch (Exception error)
            {
                ((JArray)result["errors"]).Add(error.ToString());
                throw;
            }
            finally
            {
                // The parent receives a machine-readable report even if Unity exits on an exception.
                var output = Path.Combine(projectRoot, ResultPath);
                Directory.CreateDirectory(Path.GetDirectoryName(output));
                var json = result.ToString();
                File.WriteAllText(output, json, new UTF8Encoding(false));
                Debug.Log("CharacterModelImporter result: " + json);
            }
        }

        private static List<CharacterSource> ReadConfiguration(string projectRoot, JArray reports)
        {
            var manifest = JObject.Parse(File.ReadAllText(Path.Combine(projectRoot, ManifestPath)));
            if ((int?)manifest["schemaVersion"] != 1) throw new InvalidDataException("Unsupported manifest schema.");
            var characters = manifest["characters"] as JArray;
            if (characters == null || characters.Count != 6) throw new InvalidDataException("Manifest must contain six characters.");
            var design = File.ReadAllText(Path.Combine(projectRoot, DesignPath));
            var days = Enumerable.Range(1, 4).Select(day => JObject.Parse(File.ReadAllText(
                Path.Combine(projectRoot, "Assets/NeonTeahouse/Data/day" + day + ".json")))).ToArray();
            var customers = days.Select(day => day["customer"]).ToArray();
            var formalSpeakers = new HashSet<string>(days.SelectMany(day => day.Descendants().OfType<JProperty>()
                .Where(p => p.Name == "speaker").Select(p => (string)p.Value)), StringComparer.Ordinal);
            var sources = new List<CharacterSource>();
            var ids = new HashSet<string>(StringComparer.Ordinal);
            var speakers = new HashSet<string>(StringComparer.Ordinal);
            var customerIds = new HashSet<string>(StringComparer.Ordinal);
            foreach (var entry in characters.OfType<JObject>())
            {
                var source = new CharacterSource
                {
                    Id = RequiredString(entry, "id"),
                    Speaker = RequiredString(entry, "speaker"),
                    Customer = (string)entry["customer"] ?? throw new InvalidDataException("Missing customer field."),
                    Root = RequiredString(entry, "assetRoot"),
                    ModelPath = RequiredString(entry, "model3AssetPath")
                };
                source.Report = new JObject
                {
                    ["id"] = source.Id, ["speaker"] = source.Speaker, ["customer"] = source.Customer,
                    ["model3AssetPath"] = source.ModelPath, ["success"] = false,
                    ["errors"] = new JArray(), ["assets"] = new JObject()
                };
                reports.Add(source.Report);
                sources.Add(source);
                if (!ids.Add(source.Id) || !DefaultTags.TryGetValue(source.Id, out source.Defaults))
                    throw new InvalidDataException("Unknown or duplicate manifest identity: " + source.Id);
                if (!speakers.Add(source.Speaker)) throw new InvalidDataException("Duplicate speaker: " + source.Speaker);
                if (source.Root != CharactersRoot + source.Id) throw new InvalidDataException("Invalid character assetRoot: " + source.Root);
                RequireAssetPath(projectRoot, source.Root, source.ModelPath);
                if (!source.ModelPath.EndsWith(".model3.json", StringComparison.Ordinal))
                    throw new InvalidDataException("Invalid full model3 path: " + source.ModelPath);
                if (!design.Contains("### " + source.Speaker))
                    throw new InvalidDataException("Speaker is absent from formal design: " + source.Speaker);
                var customer = customers.SingleOrDefault(c => (string)c["id"] == source.Customer);
                if (source.Customer.Length != 0)
                {
                    if (!customerIds.Add(source.Customer) || customer == null || (string)customer["name"] != source.Speaker)
                        throw new InvalidDataException("Manifest customer disagrees with formal day JSON: " + source.Id);
                }
                else if (customers.Any(c => (string)c["name"] == source.Speaker))
                    throw new InvalidDataException("Customer identity was omitted: " + source.Speaker);
                // Anon is named in the formal JSON text but has no speaking row in the four-day story.
                if (!formalSpeakers.Contains(source.Speaker) && !days.Any(day => day.ToString().Contains(source.Speaker)))
                    throw new InvalidDataException("Speaker is absent from formal day JSON: " + source.Speaker);
                try
                {
                    ReadResourceMappings(projectRoot, entry, source);
                    ValidateSharedMotionOverrides(source);
                }
                catch (Exception error)
                {
                    ((JArray)source.Report["errors"]).Add(error.Message);
                }
                source.Report["defaults"] = new JObject
                {
                    ["idle"] = source.Defaults[0], ["listen"] = source.Defaults[1],
                    ["pressure"] = source.Defaults[2], ["resolve"] = source.Defaults[3],
                    ["concerned"] = source.Defaults[4], ["relieved"] = source.Defaults[5],
                    ["neutralSourceTag"] = source.Defaults[6]
                };
            }
            if (sources.Count != 6 || !ids.SetEquals(DefaultTags.Keys)) throw new InvalidDataException("Incomplete manifest identities.");
            return sources.OrderBy(s => s.Id, StringComparer.Ordinal).ToList();
        }

        private static void ReadResourceMappings(string projectRoot, JObject entry, CharacterSource source)
        {
            var model = JObject.Parse(File.ReadAllText(Path.Combine(projectRoot, source.ModelPath)));
            var references = model["FileReferences"] as JObject ?? throw new InvalidDataException("Missing FileReferences.");
            var manifestMotions = entry["motions"] as JObject ?? throw new InvalidDataException("Missing manifest motions.");
            var modelMotions = references["Motions"] as JObject ?? throw new InvalidDataException("Missing model3 motions.");
            if (!new HashSet<string>(manifestMotions.Properties().Select(p => p.Name), StringComparer.Ordinal)
                .SetEquals(modelMotions.Properties().Select(p => p.Name)))
                throw new InvalidDataException("Manifest/model3 motion tags differ: " + source.Id);
            foreach (var group in manifestMotions.Properties().OrderBy(p => p.Name, StringComparer.Ordinal))
            {
                var entries = group.Value as JArray;
                var originals = modelMotions[group.Name] as JArray;
                RequireSingleMotion(group.Name, entries?.Count ?? 0);
                RequireSingleMotion(group.Name, originals?.Count ?? 0);
                var item = (JObject)entries[0];
                var original = (JObject)originals[0];
                var path = RequiredString(item, "assetPath");
                if ((string)item["file"] != (string)original["File"] ||
                    ResolveReference(projectRoot, source, (string)original["File"]) != path)
                    throw new InvalidDataException("Manifest/model3 motion path differs: " + group.Name);
                var fadeIn = ReadFadeTime(original, "FadeInTime");
                var fadeOut = ReadFadeTime(original, "FadeOutTime");
                if (ReadFadeTime(item, "fadeInTime") != fadeIn || ReadFadeTime(item, "fadeOutTime") != fadeOut)
                    throw new InvalidDataException("Manifest/model3 fade override differs: " + path);
                source.Motions.Add(new MotionSource { Tag = group.Name, Path = path, FadeIn = fadeIn, FadeOut = fadeOut });
            }
            var expressions = entry["expressions"] as JArray ?? throw new InvalidDataException("Missing manifest expressions.");
            var originalsExpressions = references["Expressions"] as JArray ?? throw new InvalidDataException("Missing model3 expressions.");
            if (expressions.Any(e => !(e is JObject)) || originalsExpressions.Any(e => !(e is JObject)))
                throw new InvalidDataException("Expression entries must be objects: " + source.Id);
            var originalByTag = new Dictionary<string, JObject>(StringComparer.Ordinal);
            foreach (var item in originalsExpressions.OfType<JObject>())
            {
                var tag = RequiredString(item, "Name");
                if (originalByTag.ContainsKey(tag)) throw new InvalidDataException("Duplicate model3 expression: " + tag);
                originalByTag.Add(tag, item);
            }
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var item in expressions.OfType<JObject>())
            {
                var tag = RequiredString(item, "name");
                var path = RequiredString(item, "assetPath");
                if (!seen.Add(tag) || !originalByTag.TryGetValue(tag, out var original) ||
                    (string)item["file"] != (string)original["File"] || ResolveReference(projectRoot, source, (string)original["File"]) != path)
                    throw new InvalidDataException("Duplicate or mismatched expression mapping: " + tag);
                source.Expressions.Add(new ExpressionSource { Tag = tag, Path = path });
            }
            if (!seen.SetEquals(originalByTag.Keys)) throw new InvalidDataException("Incomplete expression mappings: " + source.Id);
            var resources = entry["resources"] as JObject ?? throw new InvalidDataException("Missing manifest resources.");
            foreach (var field in references.Properties().Where(p => p.Name != "Motions" && p.Name != "Expressions"))
            {
                var values = field.Value is JArray array ? array.Select(v => (string)v).ToArray() : new[] { (string)field.Value };
                var resolved = values.Where(v => !string.IsNullOrEmpty(v)).Select(v => ResolveReference(projectRoot, source, v)).ToArray();
                var declared = resources[field.Name] as JArray;
                if (declared == null || !resolved.SequenceEqual(declared.Select(v => (string)v)))
                    throw new InvalidDataException("Manifest/model3 resource differs: " + field.Name);
            }
            // Hashes bind the identity to this exact approved package, including its model3 and textures.
            var files = entry["files"] as JArray ?? throw new InvalidDataException("Missing manifest file records.");
            var filePaths = new HashSet<string>(StringComparer.Ordinal);
            using (var sha = SHA256.Create())
            {
                foreach (var file in files.OfType<JObject>())
                {
                    var path = RequiredString(file, "assetPath");
                    RequireAssetPath(projectRoot, source.Root, path);
                    if (!filePaths.Add(path)) throw new InvalidDataException("Duplicate manifest file: " + path);
                    using (var stream = File.OpenRead(Path.Combine(projectRoot, path)))
                    {
                        if (stream.Length != (long?)file["sizeBytes"] || Hex(sha.ComputeHash(stream)) != (string)file["sha256"])
                            throw new InvalidDataException("Approved resource hash/size mismatch: " + path);
                    }
                }
            }
            var closure = new[] { source.ModelPath }.Concat(source.Motions.Select(m => m.Path))
                .Concat(source.Expressions.Select(e => e.Path)).Concat(resources.Properties().SelectMany(p => ((JArray)p.Value).Select(v => (string)v)));
            if (!filePaths.SetEquals(closure)) throw new InvalidDataException("Manifest file closure differs from model3 resources: " + source.Id);
        }

        private static void ValidateSources(string projectRoot, CharacterSource source)
        {
            ValidateSharedMotionOverrides(source);
            foreach (var motion in source.Motions)
            {
                motion.Json = CubismMotion3Json.LoadFrom(File.ReadAllText(Path.Combine(projectRoot, motion.Path)));
                if (motion.Json == null || motion.Json.Curves == null || motion.Json.Curves.Length == 0 ||
                    !Finite(motion.Json.Meta.Duration) || motion.Json.Meta.Duration <= 0)
                    throw new InvalidDataException("Invalid motion JSON: " + motion.Path);
                foreach (var curve in motion.Json.Curves)
                {
                    if (string.IsNullOrEmpty(curve.Id) || curve.Segments == null || curve.Segments.Length < 2 ||
                        !new[] { "Parameter", "PartOpacity", "Model" }.Contains(curve.Target))
                        throw new InvalidDataException("Invalid motion curve: " + motion.Path);
                }
            }
            foreach (var expression in source.Expressions)
            {
                expression.Json = CubismExp3Json.LoadFrom(File.ReadAllText(Path.Combine(projectRoot, expression.Path)));
                if (expression.Json?.Parameters == null) throw new InvalidDataException("Invalid expression JSON: " + expression.Path);
            }
            for (var i = 0; i < 4; i++)
                if (!source.Motions.Any(m => m.Tag == source.Defaults[i]))
                    throw new InvalidDataException("Missing approved default motion: " + source.Defaults[i]);
            for (var i = 4; i < 6; i++)
                if (!source.Expressions.Any(e => e.Tag == source.Defaults[i]))
                    throw new InvalidDataException("Missing approved default expression: " + source.Defaults[i]);
            var neutralTag = source.Defaults[6];
            if (neutralTag.Length != 0 && !source.Expressions.Any(e => e.Tag == neutralTag && e.Json.Parameters.Length == 0))
                throw new InvalidDataException("Approved neutral source must be empty: " + neutralTag);
            source.Report["sourceCounts"] = new JObject
            {
                ["motions"] = source.Motions.Count, ["motionFiles"] = source.Motions.Select(m => m.Path).Distinct().Count(),
                ["expressions"] = source.Expressions.Count, ["expressionFiles"] = source.Expressions.Select(e => e.Path).Distinct().Count()
            };
        }

        private static CharacterModelProfile ImportCharacter(CharacterSource source, Dictionary<string, int> instanceIds)
        {
            EnsureFolder(source.Generated);
            var assets = (JObject)source.Report["assets"];
            var motionBindings = new List<CharacterMotionBinding>();
            // Multiple tags may intentionally share a file only when their fade overrides also agree.
            var resources = new Dictionary<string, CharacterMotionBinding>(StringComparer.Ordinal);
            foreach (var motion in source.Motions.OrderBy(m => m.Path, StringComparer.Ordinal).ThenBy(m => m.Tag, StringComparer.Ordinal))
            {
                if (!resources.TryGetValue(motion.Path, out var binding))
                {
                    var clipPath = ExistingOrCanonical<AnimationClip>(motion.Path.Replace(".motion3.json", ".anim"),
                        source.Generated + "/motion_" + PathKey(motion.Path) + ".anim");
                    var previous = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
                    var previousEvents = previous == null ? Array.Empty<AnimationEvent>() : AnimationUtility.GetAnimationEvents(previous);
                    // Calling from the model path retains PartOpacity in both clip and fade data.
                    var clip = motion.Json.ToAnimationClip(true, true, true, null);
                    if (clip == null) throw new InvalidDataException("Could not convert motion: " + motion.Path);
                    clip.name = motion.Path;
                    SetMotionEvents(clip, previousEvents, instanceIds[motion.Path]);
                    clip = SaveGenerated(clip, clipPath);
                    var fadePath = ExistingOrCanonical<CubismFadeMotionData>(motion.Path.Replace(".motion3.json", ".fade.asset"),
                        source.Generated + "/fade_" + PathKey(motion.Path) + ".asset");
                    // Create fresh first, then copy into the old asset: no stale ModelFade values survive.
                    var fade = CreateFade(motion.Json, motion.Path, clip.length, motion.FadeIn, motion.FadeOut);
                    fade = SaveGenerated(fade, fadePath);
                    VerifyMotion(motion, clip, fade, instanceIds[motion.Path]);
                    binding = new CharacterMotionBinding { clip = clip, fade = fade };
                    resources.Add(motion.Path, binding);
                }
                motionBindings.Add(new CharacterMotionBinding { tag = motion.Tag, clip = binding.clip, fade = binding.fade });
            }
            var orderedResources = resources.OrderBy(p => p.Key, StringComparer.Ordinal).ToArray();
            var fadeList = LoadOrCreate<CubismFadeMotionList>(source.Generated + "/MotionFadeList.asset");
            fadeList.MotionInstanceIds = orderedResources.Select(p => instanceIds[p.Key]).ToArray();
            fadeList.CubismFadeMotionObjects = orderedResources.Select(p => p.Value.fade).ToArray();
            EditorUtility.SetDirty(fadeList);

            var expressionBindings = new List<CharacterExpressionBinding>();
            var expressionResources = new Dictionary<string, CubismExpressionData>(StringComparer.Ordinal);
            foreach (var expression in source.Expressions.OrderBy(e => e.Tag, StringComparer.Ordinal))
            {
                if (!expressionResources.TryGetValue(expression.Path, out var data))
                {
                    var path = ExistingOrCanonical<CubismExpressionData>(expression.Path.Replace(".exp3.json", ".exp3.asset"),
                        source.Generated + "/expression_" + PathKey(expression.Path) + ".asset");
                    data = CubismExpressionData.CreateInstance(expression.Json);
                    data.name = expression.Path;
                    data = SaveGenerated(data, path);
                    expressionResources.Add(expression.Path, data);
                }
                expressionBindings.Add(new CharacterExpressionBinding { tag = expression.Tag, expression = data });
            }
            var neutral = source.Defaults[6].Length == 0
                ? SaveGenerated(CubismExpressionData.CreateInstance(new CubismExp3Json
                {
                    Type = "Live2D Expression", FadeInTime = 0.5f, FadeOutTime = 0.5f,
                    Parameters = Array.Empty<CubismExp3Json.SerializableExpressionParameter>()
                }), source.Generated + "/NeutralExpression.asset")
                : expressionBindings.Single(e => e.tag == source.Defaults[6]).expression;
            var expressionList = LoadOrCreate<CubismExpressionList>(source.Generated + "/ExpressionList.asset");
            expressionList.CubismExpressionObjects = expressionBindings.Select(e => e.expression).Distinct()
                .Concat(new[] { neutral }).Distinct().ToArray();
            EditorUtility.SetDirty(expressionList);

            var profile = LoadOrCreate<CharacterModelProfile>(source.Root + "/CharacterModelProfile.asset");
            profile.characterId = source.Id;
            profile.speaker = source.Speaker;
            profile.customerId = source.Customer;
            profile.model3Json = AssetDatabase.LoadAssetAtPath<TextAsset>(source.ModelPath);
            if (profile.model3Json == null) throw new InvalidDataException("model3 TextAsset is not available: " + source.ModelPath);
            profile.motions = motionBindings.OrderBy(m => m.tag, StringComparer.Ordinal).ToArray();
            profile.expressions = expressionBindings.ToArray();
            profile.idleTag = source.Defaults[0];
            profile.listenTag = source.Defaults[1];
            profile.pressureTag = source.Defaults[2];
            profile.resolveTag = source.Defaults[3];
            profile.concernedTag = source.Defaults[4];
            profile.relievedTag = source.Defaults[5];
            profile.neutralExpression = neutral;
            profile.expressionHoldSeconds = 2f;
            profile.modelPrefab = ConfigurePrefab(source, profile, fadeList, expressionList);
            ThrowErrors(profile.Validate(), source.Id);
            EditorUtility.SetDirty(profile);
            assets["profile"] = AssetDatabase.GetAssetPath(profile);
            assets["prefab"] = AssetDatabase.GetAssetPath(profile.modelPrefab);
            assets["moc"] = AssetDatabase.GetAssetPath(profile.modelPrefab.GetComponent<CubismModel>().Moc);
            assets["fadeList"] = AssetDatabase.GetAssetPath(fadeList);
            assets["expressionList"] = AssetDatabase.GetAssetPath(expressionList);
            assets["neutralExpression"] = AssetDatabase.GetAssetPath(neutral);
            source.Report["assetCounts"] = new JObject
            {
                ["clips"] = resources.Count, ["fades"] = resources.Count, ["motionBindings"] = profile.motions.Length,
                ["expressions"] = expressionResources.Count + (source.Defaults[6].Length == 0 ? 1 : 0),
                ["expressionBindings"] = profile.expressions.Length, ["fadeLists"] = 1, ["expressionLists"] = 1,
                ["profiles"] = 1, ["prefabs"] = 1, ["mocs"] = 1
            };
            source.Report["placement"] = new JObject
            {
                ["cameraOrthoSize"] = 5.4f, ["targetHeight"] = 8f, ["bottom"] = -5.4f,
                ["scale"] = profile.modelScale.x,
                ["businessPosition"] = JArray.FromObject(new[] { profile.businessPosition.x, profile.businessPosition.y, profile.businessPosition.z }),
                ["dialoguePosition"] = JArray.FromObject(new[] { profile.dialoguePosition.x, profile.dialoguePosition.y, profile.dialoguePosition.z })
            };
            return profile;
        }

        private static GameObject ConfigurePrefab(CharacterSource source, CharacterModelProfile profile,
            CubismFadeMotionList fadeList, CubismExpressionList expressionList)
        {
            var prefabPath = ExistingOrCanonical<GameObject>(source.ModelPath.Replace(".model3.json", ".prefab"), source.Generated + "/Model.prefab");
            var mocPath = ExistingOrCanonical<CubismMoc>(source.ModelPath.Replace(".model3.json", ".asset"), source.Generated + "/ModelMoc.asset");
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            var moc = AssetDatabase.LoadAssetAtPath<CubismMoc>(mocPath);
            var existingModel = prefab == null ? null : prefab.GetComponent<CubismModel>();
            var reuse = existingModel != null && moc != null && existingModel.Moc == moc;
            GameObject root = null;
            var loadedContents = false;
            try
            {
                if (reuse)
                {
                    root = PrefabUtility.LoadPrefabContents(prefabPath);
                    loadedContents = true;
                }
                else
                {
                    var json = CubismModel3Json.LoadAtPath(source.ModelPath);
                    var model = json?.ToModel(true);
                    if (model == null) throw new InvalidDataException("Could not build model: " + source.ModelPath);
                    root = model.gameObject;
                    var generatedMoc = model.Moc;
                    if (moc == null) { AssetDatabase.CreateAsset(generatedMoc, mocPath); moc = generatedMoc; }
                    else
                    {
                        EditorUtility.CopySerialized(generatedMoc, moc);
                        CubismMoc.ResetUnmanagedMoc(moc);
                        EditorUtility.SetDirty(moc);
                    }
                    CubismModel.ResetMocReference(model, moc);
                    CubismModel.ResetNonSerializedFields(model);
                    if (generatedMoc != moc) Object.DestroyImmediate(generatedMoc);
                }
                root.transform.localPosition = Vector3.zero;
                root.transform.localRotation = Quaternion.identity;
                root.transform.localScale = Vector3.one;
                root.SetActive(true);
                var animator = GetOrAdd<Animator>(root);
                animator.runtimeAnimatorController = null;
                animator.enabled = true;
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                var fadeController = GetOrAdd<CubismFadeController>(root);
                fadeController.CubismFadeMotionList = fadeList;
                fadeController.enabled = true;
                var expressionController = GetOrAdd<CubismExpressionController>(root);
                expressionController.ExpressionsList = expressionList;
                expressionController.CurrentExpressionIndex = -1;
                expressionController.enabled = true;
                var motionController = GetOrAdd<CubismMotionController>(root);
                motionController.LayerCount = 1;
                motionController.enabled = true;
                var parameterStore = GetOrAdd<CubismParameterStore>(root);
                parameterStore.enabled = true;
                parameterStore.Refresh();
                GetOrAdd<CubismRenderController>(root).enabled = true;
                var updateController = GetOrAdd<CubismUpdateController>(root);
                updateController.enabled = true;
                updateController.Refresh();
                fadeController.Refresh();
                var cubismModel = root.GetComponent<CubismModel>();
                cubismModel.enabled = true;
                cubismModel.ForceUpdateNow();
                ApplyPlacement(profile, MeasureBounds(cubismModel), source.Id == "taki");
                source.Report["reusedSdkModel"] = reuse;
                var saved = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                if (saved == null) throw new InvalidOperationException("Could not save prefab: " + prefabPath);
                CubismModel.ResetNonSerializedFields(saved.GetComponent<CubismModel>());
                return saved;
            }
            finally
            {
                if (root != null)
                {
                    if (loadedContents) PrefabUtility.UnloadPrefabContents(root);
                    else Object.DestroyImmediate(root);
                }
            }
        }

        private static Bounds MeasureBounds(CubismModel model)
        {
            var found = false;
            var bounds = new Bounds();
            foreach (var drawable in model.Drawables)
                foreach (var vertex in drawable.VertexPositions)
                {
                    var local = model.transform.InverseTransformPoint(drawable.transform.TransformPoint(vertex));
                    if (!Finite(local.x) || !Finite(local.y)) throw new InvalidDataException("Nonfinite model bounds.");
                    if (!found) { bounds = new Bounds(local, Vector3.zero); found = true; }
                    else bounds.Encapsulate(local);
                }
            if (!found || bounds.size.y <= 0 || bounds.size.x <= 0) throw new InvalidDataException("Empty model geometry bounds.");
            return bounds;
        }

        private static void ApplyPlacement(CharacterModelProfile profile, Bounds bounds, bool protagonist)
        {
            if (!Finite(bounds.size.y) || !Finite(bounds.size.x) || bounds.size.y <= 0 || bounds.size.x <= 0)
                throw new InvalidDataException("Cannot fit invalid model bounds.");
            // 16:9 camera at orthoSize 5.4 spans 19.2 units. Each dialogue slot fits 8.8 units.
            var scale = Mathf.Min(8f / bounds.size.y, 8.8f / bounds.size.x);
            profile.modelScale = Vector3.one * scale;
            var centerOffset = -bounds.center.x * scale;
            var bottomOffset = -5.4f - bounds.min.y * scale;
            profile.businessPosition = new Vector3(centerOffset, bottomOffset, 0);
            profile.dialoguePosition = new Vector3(centerOffset + (protagonist ? -4.6f : 4.6f), bottomOffset, 0);
        }

        private static Dictionary<string, int> BuildMotionInstanceIds(IEnumerable<string> fullPaths)
        {
            var ids = new Dictionary<string, int>(StringComparer.Ordinal);
            var used = new HashSet<int>();
            foreach (var path in fullPaths.Distinct(StringComparer.Ordinal).OrderBy(p => p, StringComparer.Ordinal))
            {
                var bytes = PathHash(path);
                var id = (bytes[0] | bytes[1] << 8 | bytes[2] << 16 | bytes[3] << 24) & int.MaxValue;
                if (id == 0) id = 1;
                // Deterministic collision resolution in full-path order, never Unity GetInstanceID/GetHashCode.
                while (!used.Add(id)) id = id == int.MaxValue ? 1 : id + 1;
                ids.Add(path, id);
            }
            return ids;
        }

        private static void SetMotionEvents(AnimationClip clip, AnimationEvent[] previous, int instanceId)
        {
            var events = (previous ?? Array.Empty<AnimationEvent>()).ToList();
            foreach (var generated in AnimationUtility.GetAnimationEvents(clip))
                if (generated.functionName != "InstanceId" && !events.Any(e => SameEvent(e, generated))) events.Add(generated);
            var idEvents = events.Where(e => e.functionName == "InstanceId").ToArray();
            if (idEvents.Length == 0)
            {
                var idEvent = new AnimationEvent { functionName = "InstanceId" };
                events.Add(idEvent);
                idEvents = new[] { idEvent };
            }
            // SDK playback takes the last matching event. Normalize all of them to the same explicit ID.
            foreach (var idEvent in idEvents)
            {
                idEvent.time = 0;
                idEvent.intParameter = instanceId;
                idEvent.messageOptions = SendMessageOptions.DontRequireReceiver;
            }
            AnimationUtility.SetAnimationEvents(clip, events.ToArray());
        }

        private static bool SameEvent(AnimationEvent a, AnimationEvent b) => a.time == b.time &&
            a.functionName == b.functionName && a.intParameter == b.intParameter && a.floatParameter == b.floatParameter &&
            a.stringParameter == b.stringParameter && a.objectReferenceParameter == b.objectReferenceParameter && a.messageOptions == b.messageOptions;

        private static CubismFadeMotionData CreateFade(CubismMotion3Json json, string path, float length, float fadeIn, float fadeOut)
        {
            var fade = CubismFadeMotionData.CreateInstance(json, path, length, true, true, null);
            fade.ModelFadeInTime = fadeIn >= 0 ? fadeIn : -1f;
            fade.ModelFadeOutTime = fadeOut >= 0 ? fadeOut : -1f;
            fade.FadeInTime = fadeIn >= 0 ? fadeIn : (json.Meta.FadeInTime >= 0 ? json.Meta.FadeInTime : 1f);
            fade.FadeOutTime = fadeOut >= 0 ? fadeOut : (json.Meta.FadeOutTime >= 0 ? json.Meta.FadeOutTime : 1f);
            return fade;
        }

        private static void VerifyMotion(MotionSource source, AnimationClip clip, CubismFadeMotionData fade, int id)
        {
            var events = AnimationUtility.GetAnimationEvents(clip).Where(e => e.functionName == "InstanceId").ToArray();
            if (events.Length == 0 || events.Last().intParameter != id || events.Any(e => e.intParameter != id))
                throw new InvalidDataException("Clip InstanceId differs from explicit fade list: " + source.Path);
            if (fade.MotionName != source.Path || fade.ParameterIds.Length != source.Json.Curves.Length ||
                fade.ParameterCurves.Length != source.Json.Curves.Length)
                throw new InvalidDataException("Incomplete fade curves: " + source.Path);
            var bindings = AnimationUtility.GetCurveBindings(clip);
            for (var i = 0; i < source.Json.Curves.Length; i++)
            {
                var curve = source.Json.Curves[i];
                if (fade.ParameterIds[i] != curve.Id || fade.ParameterCurves[i] == null || fade.ParameterCurves[i].length == 0)
                    throw new InvalidDataException("Lost fade curve: " + source.Path + " / " + curve.Id);
                if (curve.Target == "PartOpacity" && !bindings.Any(b => b.path == "Parts/" + curve.Id &&
                    b.type == typeof(CubismPart) && b.propertyName == "Opacity"))
                    throw new InvalidDataException("Lost PartOpacity clip curve: " + source.Path + " / " + curve.Id);
            }
        }

        private static void RequireSingleMotion(string tag, int count)
        {
            if (string.IsNullOrWhiteSpace(tag) || count != 1)
                throw new InvalidDataException("Motion group must have exactly one entry; ambiguous group '" + tag + "' has " + count + ".");
        }

        private static float ReadFadeTime(JObject item, string key)
        {
            var value = item[key] == null ? -1f : (float)item[key];
            if (!Finite(value) || value < -1f) throw new InvalidDataException("Invalid " + key + ".");
            return value;
        }

        private static string ResolveReference(string projectRoot, CharacterSource source, string reference)
        {
            if (string.IsNullOrWhiteSpace(reference) || Path.IsPathRooted(reference)) throw new InvalidDataException("Invalid model3 reference.");
            var combined = Path.GetFullPath(Path.Combine(projectRoot, Path.GetDirectoryName(source.ModelPath), reference));
            var prefix = Path.GetFullPath(projectRoot).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
            if (!combined.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException("Reference escapes project.");
            var path = combined.Substring(prefix.Length).Replace('\\', '/');
            RequireAssetPath(projectRoot, source.Root, path);
            return path;
        }

        private static void RequireAssetPath(string projectRoot, string root, string path)
        {
            if (string.IsNullOrWhiteSpace(path) || path.Contains('\\') || !path.StartsWith(root + "/", StringComparison.Ordinal) ||
                path.Split('/').Any(part => part == ".." || part == "." || part.Length == 0))
                throw new InvalidDataException("Resource must belong to the declared character package: " + path);
            if (!File.Exists(Path.Combine(projectRoot, path))) throw new FileNotFoundException("Missing declared resource.", path);
        }

        private static T GetOrAdd<T>(GameObject root) where T : Component => root.GetComponent<T>() ?? root.AddComponent<T>();

        private static string ExistingOrCanonical<T>(string sdkPath, string canonicalPath) where T : Object
        {
            // Prefer our existing canonical asset on subsequent runs; otherwise update the exact SDK path.
            if (AssetDatabase.LoadAssetAtPath<T>(canonicalPath) != null) return canonicalPath;
            if (AssetDatabase.LoadAssetAtPath<T>(sdkPath) != null) return sdkPath;
            if (AssetDatabase.LoadMainAssetAtPath(canonicalPath) != null || File.Exists(canonicalPath))
                throw new InvalidDataException("Canonical asset has an incompatible type: " + canonicalPath);
            return canonicalPath;
        }

        private static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            if (AssetDatabase.LoadMainAssetAtPath(path) != null || File.Exists(path)) throw new InvalidDataException("Incompatible asset: " + path);
            EnsureFolder(Path.GetDirectoryName(path).Replace('\\', '/'));
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        private static T SaveGenerated<T>(T generated, string path) where T : Object
        {
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing == null)
            {
                if (AssetDatabase.LoadMainAssetAtPath(path) != null || File.Exists(path)) throw new InvalidDataException("Incompatible generated asset: " + path);
                EnsureFolder(Path.GetDirectoryName(path).Replace('\\', '/'));
                AssetDatabase.CreateAsset(generated, path);
                return generated;
            }
            EditorUtility.CopySerialized(generated, existing);
            EditorUtility.SetDirty(existing);
            Object.DestroyImmediate(generated);
            return existing;
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            var parent = Path.GetDirectoryName(path).Replace('\\', '/');
            if (parent == path || string.IsNullOrEmpty(parent)) throw new InvalidDataException("Invalid asset folder: " + path);
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        private static string RequiredString(JObject json, string key)
        {
            var value = (string)json[key];
            if (string.IsNullOrWhiteSpace(value)) throw new InvalidDataException("Missing " + key + ".");
            return value;
        }

        private static void ThrowErrors(IReadOnlyList<string> errors, string context)
        {
            if (errors.Count != 0) throw new InvalidDataException(context + ": " + string.Join("; ", errors));
        }

        private static void ValidateSharedMotionOverrides(CharacterSource source)
        {
            foreach (var group in source.Motions.GroupBy(m => m.Path, StringComparer.Ordinal))
                if (group.Select(m => new { m.FadeIn, m.FadeOut }).Distinct().Count() != 1)
                    throw new InvalidDataException("Shared motion file has conflicting per-entry fade overrides: " + group.Key);
        }

        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
        private static byte[] PathHash(string path) { using (var sha = SHA256.Create()) return sha.ComputeHash(Encoding.UTF8.GetBytes(path)); }
        private static string PathKey(string path) => Hex(PathHash(path));
        private static string Hex(byte[] bytes) => BitConverter.ToString(bytes).Replace("-", "").ToLowerInvariant();
    }
}
