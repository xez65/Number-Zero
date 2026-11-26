using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Live2D.Cubism.Core;
using Live2D.Cubism.Framework;
using Live2D.Cubism.Framework.Expression;
using Live2D.Cubism.Framework.Json;
using Live2D.Cubism.Framework.Motion;
using Live2D.Cubism.Framework.MotionFade;
using Live2D.Cubism.Rendering;
using NeonTeahouse.Editor;
using NeonTeahouse.UI;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace NeonTeahouse.Tests
{
    public sealed class CharacterModelImporterTests
    {
        private static string ProjectRoot => Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
        private const BindingFlags PrivateStatic = BindingFlags.NonPublic | BindingFlags.Static;
        private const string TestMotion = "{\"Version\":3,\"Meta\":{\"Duration\":1,\"Fps\":30,\"Loop\":false,\"CurveCount\":2,\"TotalSegmentCount\":2,\"TotalPointCount\":4,\"AreBeziersRestricted\":true,\"FadeInTime\":0.2,\"FadeOutTime\":0.7},\"Curves\":[{\"Target\":\"Parameter\",\"Id\":\"ParamAngleX\",\"Segments\":[0,0,0,1,5]},{\"Target\":\"PartOpacity\",\"Id\":\"PartBody\",\"Segments\":[0,1,0,1,0.5]}]}";

        private static object Invoke(string method, params object[] args)
        {
            var target = typeof(CharacterModelImporter).GetMethod(method, PrivateStatic);
            Assert.That(target, Is.Not.Null, method);
            try { return target.Invoke(null, args); }
            catch (TargetInvocationException error) { throw error.InnerException ?? error; }
        }

        private static JObject ProductionManifest()
        {
            var manifest = JObject.Parse(File.ReadAllText(Path.Combine(ProjectRoot,
                CharacterModelImporter.ProductionManifestPath)));
            Assert.That((int)manifest["schemaVersion"], Is.EqualTo(1));
            Assert.That((int)manifest["modelCount"], Is.EqualTo(7));
            Assert.That(manifest["characters"].Count(), Is.EqualTo(7));
            return manifest;
        }

        private static T SourceField<T>(object source, string name) =>
            (T)source.GetType().GetField(name).GetValue(source);

        private static object ReadProductionSource(JObject entry, bool validateHashes)
        {
            var type = typeof(CharacterModelImporter).GetNestedType("CharacterSource", BindingFlags.NonPublic);
            var source = Activator.CreateInstance(type, true);
            foreach (var pair in new[]
            {
                new[] { "Id", "id" }, new[] { "Speaker", "speaker" }, new[] { "Customer", "customer" },
                new[] { "Root", "assetRoot" }, new[] { "ModelPath", "model3AssetPath" }
            }) type.GetField(pair[0]).SetValue(source, (string)entry[pair[1]]);
            type.GetField("Defaults").SetValue(source,
                new[] { "Idle", "Behavior_listen", "Behavior_tense", "Behavior_resolve", "hurt", "smile", "" });
            type.GetField("Report").SetValue(source,
                new JObject { ["errors"] = new JArray(), ["assets"] = new JObject() });
            if (validateHashes) Invoke("ValidateProductionFiles", ProjectRoot, entry, source);
            Invoke("ReadProductionMappings", ProjectRoot, source);
            return source;
        }

        [Test]
        public void ApprovedManifestMatchesFormalIdentitiesAndAllResourceHashes()
        {
            var entries = ProductionManifest()["characters"].OfType<JObject>().ToArray();
            Assert.That(entries.Select(entry => (string)entry["key"]), Is.EquivalentTo(new[]
            {
                "taki-armored", "taki-casual", "soyo-casual", "rana-casual", "tomori-casual",
                "sakiko-casual", "anon-casual"
            }));
            var identities = new Dictionary<string, string>
            {
                ["taki"] = "椎名立希", ["suyo"] = "长崎素世", ["eri"] = "要乐奈",
                ["tomori"] = "高松灯", ["sakiko"] = "丰川祥子", ["anon"] = "千早爱音"
            };
            foreach (var entry in entries)
            {
                Assert.That((string)entry["speaker"], Is.EqualTo(identities[(string)entry["id"]]));
                Assert.That((string)entry["assetRoot"],
                    Is.EqualTo("Assets/NeonTeahouse/ProductionCharacters/" + (string)entry["key"]));
                var source = ReadProductionSource(entry, true);
                Invoke("ValidateSources", ProjectRoot, source);
                var report = SourceField<JObject>(source, "Report");
                Assert.That((JArray)report["errors"], Is.Empty, (string)entry["key"]);
                Assert.That((int)report["sourceCounts"]["motions"], Is.EqualTo(39));
                Assert.That((int)report["sourceCounts"]["expressions"], Is.EqualTo(16));
            }
        }

        [TestCase(0)]
        [TestCase(2)]
        public void EmptyOrMultipleEntryMotionGroupsAreRejected(int count)
        {
            var error = Assert.Throws<InvalidDataException>(() => Invoke("RequireSingleMotion", "anon/idle01", count));
            StringAssert.Contains("exactly one entry", error.Message);
            Invoke("RequireSingleMotion", "anon/idle01", 1);
        }

        [Test]
        public void ResourceCannotEscapeItsManifestCharacterPackage()
        {
            const string root = "Assets/NeonTeahouse/Characters/eri";
            Assert.Throws<InvalidDataException>(() => Invoke("RequireAssetPath", ProjectRoot, root,
                "Assets/NeonTeahouse/Characters/anon/model/Aien-wired.model3.json"));
            Assert.Throws<InvalidDataException>(() => Invoke("RequireAssetPath", ProjectRoot, root,
                root + "/../anon/model/Aien-wired.model3.json"));
        }

        [Test]
        public void StableIdsUseFullPathsAndIgnoreEnumerationOrder()
        {
            var paths = new[]
            {
                "Assets/NeonTeahouse/Characters/eri/motions/0000.motion3.json",
                "Assets/NeonTeahouse/Characters/suyo/motions/0000.motion3.json",
                "Assets/NeonTeahouse/Characters/anon/model/Motions/anon/idle01.motion3.json"
            };
            var first = (Dictionary<string, int>)Invoke("BuildMotionInstanceIds", (object)paths);
            var second = (Dictionary<string, int>)Invoke("BuildMotionInstanceIds", (object)paths.Reverse().Concat(paths).ToArray());
            Assert.That(first.Count, Is.EqualTo(3));
            Assert.That(first.Values.Distinct().Count(), Is.EqualTo(3));
            Assert.That(first.Values.All(id => id > 0), Is.True);
            foreach (var path in paths) Assert.That(second[path], Is.EqualTo(first[path]));
        }

        [Test]
        public void InstanceIdRepairPreservesOtherEventsAndSourceUserData()
        {
            var clip = new AnimationClip();
            try
            {
                var custom = new AnimationEvent { time = 0.25f, functionName = "Custom", intParameter = 7,
                    floatParameter = 2.5f, stringParameter = "retain", messageOptions = SendMessageOptions.DontRequireReceiver };
                var source = new AnimationEvent { time = 0.75f, stringParameter = "source user data" };
                AnimationUtility.SetAnimationEvents(clip, new[] { source });
                var previous = new[] { new AnimationEvent { functionName = "InstanceId", intParameter = 11 }, custom,
                    new AnimationEvent { time = 0.5f, functionName = "InstanceId", intParameter = 22 } };
                Invoke("SetMotionEvents", clip, previous, 123456);
                var events = AnimationUtility.GetAnimationEvents(clip);
                Assert.That(events.Where(e => e.functionName == "InstanceId").All(e => e.intParameter == 123456), Is.True);
                Assert.That(events.Last(e => e.functionName == "InstanceId").intParameter, Is.EqualTo(123456));
                var kept = events.Single(e => e.functionName == "Custom");
                Assert.That(kept.time, Is.EqualTo(0.25f));
                Assert.That(kept.intParameter, Is.EqualTo(7));
                Assert.That(kept.floatParameter, Is.EqualTo(2.5f));
                Assert.That(kept.stringParameter, Is.EqualTo("retain"));
                Assert.That(events.Single(e => e.stringParameter == "source user data").time, Is.EqualTo(0.75f));
                Invoke("SetMotionEvents", clip, events, 123456);
                Assert.That(AnimationUtility.GetAnimationEvents(clip).Length, Is.EqualTo(events.Length));
            }
            finally { Object.DestroyImmediate(clip); }
        }

        [Test]
        public void ExplicitFadeOverridesRetainPartOpacityAndClearStaleModelTimesOnUpdate()
        {
            var json = CubismMotion3Json.LoadFrom(TestMotion);
            var clip = json.ToAnimationClip(true, true, true, null);
            var old = ScriptableObject.CreateInstance<CubismFadeMotionData>();
            CubismFadeMotionData generated = null;
            CubismFadeMotionData reset = null;
            try
            {
                generated = (CubismFadeMotionData)Invoke("CreateFade", json, "full/resource.motion3.json", clip.length, 0.4f, 0.9f);
                Assert.That(generated.ParameterIds, Is.EqualTo(new[] { "ParamAngleX", "PartBody" }));
                Assert.That(generated.ParameterCurves.All(curve => curve != null && curve.length == 2), Is.True);
                Assert.That(AnimationUtility.GetCurveBindings(clip).Any(b => b.path == "Parts/PartBody" &&
                    b.type == typeof(CubismPart) && b.propertyName == "Opacity"), Is.True);
                Assert.That(generated.FadeInTime, Is.EqualTo(0.4f));
                Assert.That(generated.FadeOutTime, Is.EqualTo(0.9f));
                old.ModelFadeInTime = 20;
                old.ModelFadeOutTime = 30;
                EditorUtility.CopySerialized(generated, old);
                Assert.That(old.ModelFadeInTime, Is.EqualTo(0.4f));
                Assert.That(old.ModelFadeOutTime, Is.EqualTo(0.9f));
                reset = (CubismFadeMotionData)Invoke("CreateFade", json, "full/resource.motion3.json", clip.length, -1f, -1f);
                EditorUtility.CopySerialized(reset, old);
                Assert.That(old.ModelFadeInTime, Is.EqualTo(-1f));
                Assert.That(old.ModelFadeOutTime, Is.EqualTo(-1f));
                Assert.That(old.FadeInTime, Is.EqualTo(0.2f));
                Assert.That(old.FadeOutTime, Is.EqualTo(0.7f));
                Assert.That(old.ParameterIds, Does.Contain("PartBody"));
            }
            finally
            {
                Object.DestroyImmediate(clip);
                Object.DestroyImmediate(old);
                if (generated != null) Object.DestroyImmediate(generated);
                if (reset != null) Object.DestroyImmediate(reset);
            }
        }

        [Test]
        public void SharedResourceWithConflictingFadeOverridesIsRejected()
        {
            var importer = typeof(CharacterModelImporter);
            var sourceType = importer.GetNestedType("CharacterSource", BindingFlags.NonPublic);
            var motionType = importer.GetNestedType("MotionSource", BindingFlags.NonPublic);
            var source = Activator.CreateInstance(sourceType, true);
            var motions = (IList)sourceType.GetField("Motions").GetValue(source);
            foreach (var fade in new[] { 0.1f, 0.8f })
            {
                var motion = Activator.CreateInstance(motionType, true);
                motionType.GetField("Path").SetValue(motion, "Assets/NeonTeahouse/Characters/eri/motions/0000.motion3.json");
                motionType.GetField("FadeIn").SetValue(motion, fade);
                motions.Add(motion);
            }
            Assert.Throws<InvalidDataException>(() => Invoke("ValidateSharedMotionOverrides", source));
        }

        [TestCase(true, -4.6f)]
        [TestCase(false, 4.6f)]
        public void PlacementFitsOwnBoundsAndAlignsCameraBottom(bool protagonist, float center)
        {
            var profile = ScriptableObject.CreateInstance<CharacterModelProfile>();
            var bounds = new Bounds(new Vector3(2, 3, 0), new Vector3(4, 10, 0));
            try
            {
                Invoke("ApplyPlacement", profile, bounds, protagonist);
                Assert.That(profile.modelScale.x * bounds.size.y, Is.EqualTo(8f).Within(0.0001f));
                Assert.That(profile.businessPosition.x + bounds.center.x * profile.modelScale.x, Is.EqualTo(0).Within(0.0001f));
                Assert.That(profile.dialoguePosition.x + bounds.center.x * profile.modelScale.x, Is.EqualTo(center).Within(0.0001f));
                Assert.That(profile.businessPosition.y + bounds.min.y * profile.modelScale.y, Is.EqualTo(-5.4f).Within(0.0001f));
                Invoke("ApplyPlacement", profile, new Bounds(Vector3.zero, new Vector3(30, 10, 0)), protagonist);
                Assert.That(profile.modelScale.x * 30f, Is.EqualTo(8.8f).Within(0.0001f));
                Assert.Throws<InvalidDataException>(() => Invoke("ApplyPlacement", profile, new Bounds(), protagonist));
            }
            finally { Object.DestroyImmediate(profile); }
        }

        // Read the same seven production packages as the importer. This never invokes an
        // import, generates assets or depends on the deleted archival resource manifest.
        [TestCase("taki", "casual")]
        [TestCase("taki", "armored")]
        [TestCase("suyo", "casual")]
        [TestCase("eri", "casual")]
        [TestCase("tomori", "casual")]
        [TestCase("sakiko", "casual")]
        [TestCase("anon", "casual")]
        public void ImportedCharacterBindsEveryManifestTagAndExplicitFadeResource(string id, string outfit)
        {
            var registry = AssetDatabase.LoadAssetAtPath<CharacterModelRegistry>(CharacterModelImporter.RegistryPath);
            Assert.That(registry, Is.Not.Null, "ImportApprovedProductionCharacters must populate the registry.");
            Assert.That(registry.Validate(), Is.Empty);
            Assert.That(registry.characters, Has.Length.EqualTo(6));
            Assert.That(registry.outfits, Has.Length.EqualTo(1));
            Assert.That(registry.productionDirections, Is.Not.Null);
            var entries = ProductionManifest()["characters"].OfType<JObject>().ToArray();
            var sources = entries.ToDictionary(entry => (string)entry["key"], entry => ReadProductionSource(entry, false));
            var entry = entries.Single(c => (string)c["id"] == id && (string)c["outfitId"] == outfit);
            var source = sources[(string)entry["key"]];
            var motions = SourceField<IList>(source, "Motions").Cast<object>().ToArray();
            var expressions = SourceField<IList>(source, "Expressions").Cast<object>().ToArray();
            var allPaths = sources.Values.SelectMany(value => SourceField<IList>(value, "Motions").Cast<object>())
                .Select(value => SourceField<string>(value, "Path")).ToArray();
            var stableIds = (Dictionary<string, int>)Invoke("BuildMotionInstanceIds", (object)allPaths);
            var profile = registry.characters.Concat(registry.outfits)
                .Single(value => value.characterId == id && value.outfitId == outfit);
            var root = (string)entry["assetRoot"] + "/";
            Assert.That(profile.speaker, Is.EqualTo((string)entry["speaker"]));
            Assert.That(profile.customerId, Is.EqualTo((string)entry["customer"]));
            Assert.That(profile.motionControlsExpression, Is.True);
            Assert.That(profile.behaviors, Has.Length.EqualTo(27));
            Assert.That(AssetDatabase.GetAssetPath(profile.model3Json), Is.EqualTo((string)entry["model3AssetPath"]));
            Assert.That(AssetDatabase.GetAssetPath(profile.fallbackSprite), Is.EqualTo((string)entry["fallbackAssetPath"]));
            var prefab = profile.modelPrefab;
            Assert.That(prefab, Is.Not.Null);
            Assert.That(prefab.GetComponent<CubismModel>().Moc, Is.Not.Null);
            Assert.That(prefab.GetComponent<Animator>().runtimeAnimatorController, Is.Null);
            Assert.That(prefab.GetComponent<CubismMotionController>().enabled, Is.True);
            Assert.That(prefab.GetComponent<CubismParameterStore>(), Is.Not.Null);
            Assert.That(prefab.GetComponent<CubismUpdateController>(), Is.Not.Null);
            Assert.That(prefab.GetComponent<CubismRenderController>().enabled, Is.True);
            var list = prefab.GetComponent<CubismFadeController>().CubismFadeMotionList;
            Assert.That(list.MotionInstanceIds.Length, Is.EqualTo(list.CubismFadeMotionObjects.Length));
            Assert.That(list.MotionInstanceIds.Distinct().Count(), Is.EqualTo(list.MotionInstanceIds.Length));
            var expressionList = prefab.GetComponent<CubismExpressionController>().ExpressionsList;
            Assert.That(expressionList, Is.Not.Null);
            Assert.That(profile.neutralExpression.Parameters, Is.Empty);
            Assert.That(expressionList.CubismExpressionObjects, Does.Contain(profile.neutralExpression));
            StringAssert.EndsWith("/Generated/CharacterModelImporter/NeutralExpression.asset",
                AssetDatabase.GetAssetPath(profile.neutralExpression));
            Assert.That(profile.motions.Select(m => m.tag),
                Is.EquivalentTo(motions.Select(m => SourceField<string>(m, "Tag"))));
            foreach (var motion in motions)
            {
                var tag = SourceField<string>(motion, "Tag");
                var path = SourceField<string>(motion, "Path");
                Assert.That(profile.TryGetMotion(tag, out var binding), Is.True, tag);
                StringAssert.StartsWith(root, AssetDatabase.GetAssetPath(binding.clip));
                StringAssert.StartsWith(root, AssetDatabase.GetAssetPath(binding.fade));
                Assert.That(binding.fade.MotionName, Is.EqualTo(path));
                var events = AnimationUtility.GetAnimationEvents(binding.clip).Where(e => e.functionName == "InstanceId").ToArray();
                Assert.That(events, Is.Not.Empty, path);
                Assert.That(events.All(e => e.intParameter == stableIds[path]), Is.True, path);
                var index = Array.IndexOf(list.MotionInstanceIds, events.Last().intParameter);
                Assert.That(index, Is.GreaterThanOrEqualTo(0), path);
                Assert.That(list.CubismFadeMotionObjects[index], Is.SameAs(binding.fade), path);
                var json = CubismMotion3Json.LoadFrom(File.ReadAllText(Path.Combine(ProjectRoot, path)));
                Assert.That(binding.fade.ParameterIds, Is.EqualTo(json.Curves.Select(c => c.Id)), path);
                Assert.That(binding.fade.ParameterCurves.All(c => c != null && c.length > 0), Is.True, path);
                var fadeIn = SourceField<float>(motion, "FadeIn");
                var fadeOut = SourceField<float>(motion, "FadeOut");
                Assert.That(binding.fade.ModelFadeInTime, Is.EqualTo(fadeIn), path);
                Assert.That(binding.fade.ModelFadeOutTime, Is.EqualTo(fadeOut), path);
                Assert.That(binding.fade.FadeInTime, Is.EqualTo(fadeIn >= 0 ? fadeIn : json.Meta.FadeInTime >= 0 ? json.Meta.FadeInTime : 1f), path);
                Assert.That(binding.fade.FadeOutTime, Is.EqualTo(fadeOut >= 0 ? fadeOut : json.Meta.FadeOutTime >= 0 ? json.Meta.FadeOutTime : 1f), path);
            }
            Assert.That(profile.expressions.Select(e => e.tag),
                Is.EquivalentTo(expressions.Select(e => SourceField<string>(e, "Tag"))));
            foreach (var expression in profile.expressions)
            {
                StringAssert.StartsWith(root, AssetDatabase.GetAssetPath(expression.expression));
                Assert.That(expressionList.CubismExpressionObjects, Does.Contain(expression.expression));
                var original = expressions.Single(e => SourceField<string>(e, "Tag") == expression.tag);
                var sourcePath = SourceField<string>(original, "Path");
                var canonicalPath = root + "Generated/CharacterModelImporter/expression_" +
                    (string)Invoke("PathKey", sourcePath) + ".asset";
                var expectedPath = AssetDatabase.LoadAssetAtPath<CubismExpressionData>(canonicalPath) != null
                    ? canonicalPath : sourcePath.Replace(".exp3.json", ".exp3.asset");
                Assert.That(AssetDatabase.GetAssetPath(expression.expression), Is.EqualTo(expectedPath), expression.tag);
                // Unity may name a newly created asset after its filename. Source identity is
                // the bound asset path and payload, not the mutable Object.name display label.
                var json = CubismExp3Json.LoadFrom(File.ReadAllText(Path.Combine(ProjectRoot, sourcePath)));
                Assert.That(expression.expression.Type, Is.EqualTo(json.Type), sourcePath);
                Assert.That(expression.expression.FadeInTime, Is.EqualTo(json.FadeInTime), sourcePath);
                Assert.That(expression.expression.FadeOutTime, Is.EqualTo(json.FadeOutTime), sourcePath);
                Assert.That(expression.expression.Parameters.Length, Is.EqualTo(json.Parameters.Length), sourcePath);
                for (var index = 0; index < json.Parameters.Length; index++)
                {
                    var expected = json.Parameters[index];
                    var actual = expression.expression.Parameters[index];
                    Assert.That(actual.Id, Is.EqualTo(expected.Id), sourcePath);
                    Assert.That(actual.Value, Is.EqualTo(expected.Value), sourcePath + ":" + expected.Id);
                    var blend = expected.Blend == "Multiply" ? CubismParameterBlendMode.Multiply :
                        expected.Blend == "Overwrite" ? CubismParameterBlendMode.Override : CubismParameterBlendMode.Additive;
                    Assert.That(actual.Blend, Is.EqualTo(blend), sourcePath + ":" + expected.Id);
                }
            }
            Assert.That(new[] { profile.idleTag, profile.listenTag, profile.pressureTag, profile.resolveTag,
                profile.concernedTag, profile.relievedTag },
                Is.EqualTo(new[] { "Idle", "Behavior_listen", "Behavior_tense", "Behavior_resolve", "hurt", "smile" }));
        }
    }
}
