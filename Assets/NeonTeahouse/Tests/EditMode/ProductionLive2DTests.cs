#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using Live2D.Cubism.Core;
using Live2D.Cubism.Rendering;
using NeonTeahouse.Content;
using NeonTeahouse.UI;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace NeonTeahouse.Tests
{
    public sealed class ProductionLive2DTests
    {
        private const string RegistryPath = "Assets/NeonTeahouse/Characters/CharacterModelRegistry.asset";
        private const string ManifestPath = "Work/SevenLive2DIntegration20261027/asset-manifest.json";
        private static CharacterModelRegistry Registry()
        {
            var value = AssetDatabase.LoadAssetAtPath<CharacterModelRegistry>(RegistryPath);
            Assert.That(value, Is.Not.Null);
            return value;
        }

        [Test]
        public void SevenApprovedPackagesRetainSixStoryIdentitiesAndExactMocBytes()
        {
            var registry = Registry();
            Assert.That(registry.Validate(), Is.Empty);
            Assert.That(registry.characters.Length, Is.EqualTo(6));
            Assert.That(registry.outfits.Length, Is.EqualTo(1));
            Assert.That(registry.characters.Select(x => x.characterId),
                Is.EquivalentTo(new[] { "taki", "anon", "suyo", "eri", "tomori", "sakiko" }));
            Assert.That(registry.FindSpeaker("乐奈"), Is.SameAs(registry.FindCustomer("eri")));
            Assert.That(registry.FindCharacter("taki", "casual"), Is.Not.SameAs(registry.FindCharacter("taki", "armored")));
            var manifest = JObject.Parse(File.ReadAllText(ManifestPath));
            foreach (var profile in registry.characters.Concat(registry.outfits))
            {
                var label = profile.characterId + "/" + profile.outfitId;
                var record = manifest["characters"].Single(x => (string)x["id"] == profile.characterId &&
                    (string)x["outfitId"] == profile.outfitId);
                Assert.That(profile.motionControlsExpression, Is.True, label);
                Assert.That(profile.model3Json, Is.Not.Null, label);
                Assert.That(AssetDatabase.GetAssetPath(profile.model3Json), Is.EqualTo((string)record["model3AssetPath"]));
                var model = profile.modelPrefab.GetComponent<CubismModel>();
                Assert.That(model, Is.Not.Null, label);
                Assert.That(model.Moc, Is.Not.Null, label);
                var textures = model.GetComponentsInChildren<CubismRenderer>().Select(x => x.MainTexture).Where(x => x != null).Distinct().ToArray();
                Assert.That(textures.Length, Is.EqualTo(1), label + " production atlas");
                Assert.That(textures[0].width, Is.EqualTo(4096), label + " retain approved atlas resolution");
                Assert.That(textures[0].height, Is.EqualTo(4096), label);
                Assert.That(model.Parameters.Length, Is.EqualTo((int)record["parameters"]), label);
                Assert.That(model.Parameters.Length, Is.EqualTo(profile.outfitId == "armored" ? 44 : 42), label);
                var mocFile = record["files"].Single(x => ((string)x["assetPath"]).EndsWith(".moc3", StringComparison.Ordinal));
                var expected = (string)mocFile["sha256"];
                Assert.That(Hash(File.ReadAllBytes((string)mocFile["assetPath"])), Is.EqualTo(expected), label + " raw MOC3");
                var bytes = (byte[])typeof(CubismMoc).GetField("_bytes", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(model.Moc);
                Assert.That(Hash(bytes), Is.EqualTo(expected), label + " imported CubismMoc");
            }
        }

        [Test]
        public void EveryProductionBehaviorUsesRealModelParametersAndFadeMappings()
        {
            foreach (var profile in Registry().characters.Concat(Registry().outfits))
            {
                var label = profile.characterId + "/" + profile.outfitId;
                Assert.That(profile.behaviors.Length, Is.EqualTo(27), label);
                Assert.That(profile.behaviors.Select(x => x.tag).Distinct().Count(), Is.EqualTo(27), label);
                var model = profile.modelPrefab.GetComponent<CubismModel>();
                var ids = model.Parameters.Select(x => x.Id).ToArray();
                foreach (var behavior in profile.behaviors)
                {
                    Assert.That(CharacterBehaviorCue.IsKnownTag(behavior.tag), Is.True, label + "/" + behavior.tag);
                    Assert.That(profile.TryGetMotion(behavior.motionTag, out var motion), Is.True, label + "/" + behavior.tag);
                    Assert.That(motion.clip, Is.Not.Null);
                    Assert.That(motion.fade, Is.Not.Null);
                    Assert.That(motion.clip.events.Any(x => x.functionName == "InstanceId"), Is.True, label + "/" + behavior.tag);
                    foreach (var id in motion.fade.ParameterIds)
                        Assert.That(ids, Does.Contain(id), label + "/" + behavior.tag + " references absent parameter " + id);
                }
                Assert.That(ids, Does.Contain("ParamEyeHighlight"), label);
                Assert.That(ids, Does.Contain("ParamTongue"), label);
            }
        }

        [Test]
        public void PresentationDirectionsReferenceAuthoredNodesAndPreserveOutfitBoundaries()
        {
            var registry = Registry();
            Assert.That(registry.productionDirections, Is.Not.Null);
            var presentation = JsonUtility.FromJson<ProductionCharacterDirections>(registry.productionDirections.text);
            var directions = presentation.nodes;
            var narrative = FourDayNarrativeContent.Load(File.ReadAllText("Assets/NeonTeahouse/Data/four-day-narrative.json"));
            Assert.That(presentation.schemaVersion, Is.EqualTo(1));
            Assert.That(presentation.sourceRevision, Is.EqualTo(narrative.revision));
            var nodes = narrative.sequences.SelectMany(x => x.nodes).Select(x => x.id).ToArray();
            Assert.That(directions.Select(x => x.nodeId).Distinct().Count(), Is.EqualTo(directions.Length));
            Assert.That(directions.Select(x => x.nodeId), Is.EquivalentTo(nodes));
            foreach (var row in directions)
            {
                Assert.That(nodes, Does.Contain(row.nodeId));
                Assert.That(row.takiOutfit == "casual" || row.takiOutfit == "armored", Is.True, row.nodeId);
                if (row.behavior == null || string.IsNullOrEmpty(row.behavior.tag)) continue;
                row.behavior.Validate();
                var profile = registry.FindCharacter(row.behavior.targetId, row.behavior.targetId == "taki" ? row.takiOutfit : null);
                Assert.That(profile, Is.Not.Null, row.nodeId);
                Assert.That(profile.TryGetBehavior(row.behavior.tag, out _), Is.True, row.nodeId);
            }
            foreach (var id in new[] { "day1.opening.3bfd5318e4ce.1", "day2.post-tea.ca8055f8b505.1",
                "day3.post-tea.ce5716f1b359.1", "day4.post-tea.64b06d297136.1", "epilogue.rescued.dd079b3ed905.1" })
                Assert.That(directions.Single(x => x.nodeId == id).takiOutfit, Is.EqualTo("armored"), id);
            foreach (var id in new[] { "day1.opening.61273a7d19f2.1", "day1.post-tea.3ccd62ed8058.1",
                "day3.conversation.dcfb1f06b913.1", "epilogue.missing.30c196d2c257.1" })
                Assert.That(directions.Single(x => x.nodeId == id).takiOutfit, Is.EqualTo("casual"), id);
        }

        private static string Hash(byte[] bytes)
        {
            using (var hash = SHA256.Create()) return BitConverter.ToString(hash.ComputeHash(bytes)).Replace("-", "").ToLowerInvariant();
        }
    }
}
#endif
