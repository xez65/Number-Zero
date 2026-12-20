#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NeonTeahouse.Audio;
using NeonTeahouse.Content;
using NeonTeahouse.Editor;
using NeonTeahouse.Flow;
using NeonTeahouse.Save;
using NeonTeahouse.UI;
using NeonTeahouse.UI.Production;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace NeonTeahouse.Tests
{
    public sealed class FormalExtrasTests
    {
        [Test]
        public void CoolingTunnelAmbienceIsInstalledInAudioCatalog()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<AudioCueCatalog>(ProductionAudioBuilder.CatalogPath);
            Assert.That(catalog, Is.Not.Null);
            var cue = catalog.Find("ambience.cooling-tunnel");
            Assert.That(cue, Is.Not.Null, "ambience.cooling-tunnel must be installed in ProductionAudioCueCatalog.");
            Assert.That(cue.loop, Is.True);
            Assert.That(cue.clip, Is.Not.Null);
            Assert.That(cue.clip.frequency, Is.EqualTo(48000));
            Assert.That(cue.clip.channels, Is.EqualTo(2));
            Assert.That(cue.clip.length, Is.InRange(15.9f, 16.1f));
        }

        [Test]
        public void All154EpilogueAndDecisionNodesCarryFineGrainedLive2DBehaviorsAndAlignedOutfits()
        {
            var registry = AssetDatabase.LoadAssetAtPath<CharacterModelRegistry>("Assets/NeonTeahouse/Characters/CharacterModelRegistry.asset");
            Assert.That(registry, Is.Not.Null);
            Assert.That(registry.productionDirections, Is.Not.Null);

            var presentation = JsonUtility.FromJson<ProductionCharacterDirections>(registry.productionDirections.text);
            var byId = presentation.nodes.ToDictionary(x => x.nodeId, StringComparer.Ordinal);
            var narrative = FourDayNarrativeContent.Load(File.ReadAllText("Assets/NeonTeahouse/Data/four-day-narrative.json"));

            var targetSequences = new[]
            {
                "epilogue.fire", "epilogue.partner", "epilogue.sheltered", "epilogue.fox", "epilogue.ashes",
                "decision.keep-light", "decision.old-aroma", "decision.quiet-light",
            };

            var totalChecked = 0;
            var distinctTags = new HashSet<string>(StringComparer.Ordinal);

            foreach (var sid in targetSequences)
            {
                var seq = narrative.Find(sid);
                Assert.That(seq, Is.Not.Null, sid);
                var openTears = new HashSet<string>(StringComparer.Ordinal);
                var openFocus = new HashSet<string>(StringComparer.Ordinal);

                foreach (var node in seq.nodes)
                {
                    if (node.kind != "line") continue;
                    totalChecked++;
                    Assert.That(byId.TryGetValue(node.id, out var dir), Is.True, node.id);
                    Assert.That(dir.behavior, Is.Not.Null, node.id);
                    Assert.That(dir.behavior.tag, Is.Not.Null.And.Not.Empty, node.id);
                    Assert.That(CharacterBehaviorCue.IsKnownTag(dir.behavior.tag), Is.True, node.id + ":" + dir.behavior.tag);
                    distinctTags.Add(dir.behavior.tag);

                    var profile = registry.FindCharacter(dir.behavior.targetId, dir.behavior.targetId == "taki" ? dir.takiOutfit : null);
                    Assert.That(profile, Is.Not.Null, node.id);
                    Assert.That(profile.TryGetBehavior(dir.behavior.tag, out _), Is.True, node.id);

                    // Enforce living-Tomori isolation on fox and post-death ashes nodes
                    if (sid == "epilogue.fox")
                        Assert.That(dir.behavior.targetId, Is.Not.EqualTo("tomori"), node.id);
                    if (sid == "epilogue.ashes")
                    {
                        var idx = int.Parse(node.id.Substring(node.id.LastIndexOf('.') + 1));
                        if (idx >= 9) Assert.That(dir.behavior.targetId, Is.Not.EqualTo("tomori"), node.id);
                    }

                    // Enforce partner armor-crumble outfit boundary after fight CG (001-005 armored, 006-035 casual)
                    if (sid == "epilogue.partner")
                    {
                        var idx = int.Parse(node.id.Substring(node.id.LastIndexOf('.') + 1));
                        Assert.That(dir.takiOutfit, Is.EqualTo(idx <= 5 ? "armored" : "casual"), node.id);
                    }

                    if (dir.behavior.tag == "tears_fall") openTears.Add(dir.behavior.targetId);
                    else if (dir.behavior.tag == "recover_tears") openTears.Remove(dir.behavior.targetId);
                    if (dir.behavior.tag == "focus_lost") openFocus.Add(dir.behavior.targetId);
                    else if (dir.behavior.tag == "focus_return") openFocus.Remove(dir.behavior.targetId);
                }

                Assert.That(openTears, Is.Empty, "Unclosed tears_fall in " + sid);
                Assert.That(openFocus, Is.Empty, "Unclosed focus_lost in " + sid);
            }

            Assert.That(totalChecked, Is.EqualTo(154));
            Assert.That(distinctTags.Count, Is.GreaterThanOrEqualTo(18));
        }

        [Test]
        public void StaffRollGalleryAndAmbientPrefabsPassValidationAndContainExactUserCredits()
        {
            var staffPrefab = Resources.Load<FormalStaffRollPage>(FormalStaffRollPage.ResourcePath);
            Assert.That(staffPrefab, Is.Not.Null);
            Assert.That(staffPrefab.Validate(out var staffErr), Is.True, staffErr);
            var allStaffText = string.Join("\n", staffPrefab.GetComponentsInChildren<Text>(true).Select(t => t.text));
            foreach (var required in new[]
            {
                "演职人员表",
                "总制作人：无影手爱音，Kirarin，Gemini4 Neon",
                "创意指导：sioo，Kirarin，哈吉拉克上的岸古",
                "技术指导：Kirarin",
                "配音素材：北风的猫",
                "意见指导：八十八幡海铃铃，Kirarin，奈绪绪 Sama 等若干位群友",
                "谢谢你游玩我的游戏，愿意给我宝贵的时间",
                "Thanks for playing!",
            })
            {
                Assert.That(allStaffText, Does.Contain(required), "Missing credit text: " + required);
            }

            var galleryPrefab = Resources.Load<FormalGalleryPage>(FormalGalleryPage.ResourcePath);
            Assert.That(galleryPrefab, Is.Not.Null);
            Assert.That(galleryPrefab.Validate(out var galleryErr), Is.True, galleryErr);

            var summaryPrefab = Resources.Load<FormalFinalUiPage>("UI/Production/FormalCampaignSummary");
            Assert.That(summaryPrefab, Is.Not.Null);
            Assert.That(summaryPrefab.Validate(out var sumErr), Is.True, sumErr);
            Assert.That(summaryPrefab.gallery, Is.Not.Null);
            Assert.That(summaryPrefab.credits, Is.Not.Null);

            var menuPrefab = Resources.Load<FormalUtilityPage>("UI/Production/FormalMainMenuPage");
            Assert.That(menuPrefab, Is.Not.Null);
            Assert.That(menuPrefab.Find("gallery"), Is.Not.Null);

            var narrativePrefab = Resources.Load<FormalNarrativePage>(FormalNarrativePage.ResourcePath);
            Assert.That(narrativePrefab, Is.Not.Null);
            Assert.That(narrativePrefab.GetComponent<FormalQujiangAmbientLoop>(), Is.Not.Null);
        }

        [Test]
        public void GalleryUnlockStorePersistsAcrossSessionsAndNeverMutatesSnapshot()
        {
            var tempDir = Path.Combine(Path.GetTempPath(), "neon-gallery-test-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempDir);
            try
            {
                var store = new GalleryUnlockStore(tempDir);
                Assert.That(store.Load(), Is.Empty);
                Assert.That(store.RecordOne("film-01"), Is.True);
                Assert.That(store.RecordOne("film-01"), Is.False);
                Assert.That(store.RecordMany(new[] { "cg-01-A", "film-epilogue-partner" }), Is.True);

                var reloaded = new GalleryUnlockStore(tempDir);
                var snapshot = new Day1Snapshot
                {
                    unlockedCinematics = new List<string> { "cg-02-A" },
                    completedCinematics = new List<string> { "film-02-A" },
                };
                var before = JsonUtility.ToJson(snapshot);
                var merged = reloaded.MergeWith(snapshot);
                Assert.That(merged, Is.EquivalentTo(new[] { "film-01", "cg-01-A", "film-epilogue-partner", "cg-02-A", "film-02-A" }));
                Assert.That(JsonUtility.ToJson(snapshot), Is.EqualTo(before));

                // Corrupt JSON tolerance
                File.WriteAllText(store.FilePath, "{broken-json");
                var tolerant = new GalleryUnlockStore(tempDir);
                Assert.That(tolerant.Load(), Is.Empty);
            }
            finally
            {
                if (Directory.Exists(tempDir)) Directory.Delete(tempDir, true);
            }
        }
    }
}
#endif
