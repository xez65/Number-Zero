using System.IO;
using System.Linq;
using NeonTeahouse.Content;
using NeonTeahouse.Flow;
using NeonTeahouse.UI;
using NUnit.Framework;
using UnityEngine;

namespace NeonTeahouse.Tests
{
    public sealed class NarrativeBackgroundTests
    {
        [Test]
        public void EveryAuthoredContextResolvesToAnImportedDeliveredBackground()
        {
            var story = FourDayNarrativeContent.Load(File.ReadAllText("Assets/NeonTeahouse/Data/four-day-narrative.json"));
            foreach (var sequence in story.sequences)
            foreach (var context in sequence.nodes.Select(n => n.context).Distinct())
            {
                var id = NarrativeBackgroundPresenter.ResolveId(context, sequence.id);
                Assert.That(id, Is.Not.Null, context);
                Assert.That(id, Is.Not.EqualTo("original"), "Story fallbacks must not display the original temple.");
                var sprite = Resources.Load<Sprite>("NarrativeBackgrounds/" + id);
                Assert.That(sprite, Is.Not.Null, id);
                Assert.That(sprite.texture.width, Is.EqualTo(640), id);
                Assert.That(sprite.texture.height, Is.EqualTo(360), id);
                Assert.That(sprite.texture.filterMode, Is.EqualTo(FilterMode.Point), id);
            }
        }

        [Test]
        public void UpdatingBackgroundChangesTheOpaqueMaterialTextureWithoutChangingTheSharedAsset()
        {
            var host = new GameObject("Background texture regression");
            var material = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            var original = Resources.Load<Sprite>("NarrativeBackgrounds/bg-teahouse-current");
            material.SetTexture("_BaseMap", original.texture);
            try
            {
                var renderer = host.AddComponent<SpriteRenderer>(); renderer.sharedMaterial = material; renderer.sprite = original;
                var presenter = host.AddComponent<NarrativeBackgroundPresenter>(); presenter.Configure(renderer);
                Assert.That(presenter.DisplayMaterial, Is.SameAs(Resources.Load<Material>("NarrativeBackgroundMaterial")));
                Assert.That(presenter.DisplayMaterial.shader.name, Is.EqualTo("NeonTeahouse/NarrativeBackground"));
                Assert.That(presenter.DisplayMaterial.renderQueue, Is.LessThan(2500), "Background must draw before Cubism and transparent characters.");
                var content = Day1ContentLoader.Load(File.ReadAllText("Assets/NeonTeahouse/Data/day1.json"));
                var story = FourDayNarrativeContent.Load(File.ReadAllText("Assets/NeonTeahouse/Data/four-day-narrative.json"));
                story.Attach(content, 1);
                var node = story.Find("day3.conversation").nodes.First(n => n.context == "过去 · 茶馆门前与灶间");
                var state = new NeonTeahouse.Flow.Day1Snapshot { phase = NeonTeahouse.Flow.Day1Phase.Narrative,
                    narrativeCursor = new NarrativeCursor { sequenceId = "day3.conversation", nodeId = node.id } };
                presenter.Refresh(content, state);
                var properties = new MaterialPropertyBlock(); renderer.GetPropertyBlock(properties);
                Assert.That(properties.GetTexture("_BaseMap"), Is.SameAs(renderer.sprite.texture));
                Assert.That(renderer.sprite, Is.Not.SameAs(original));
                Assert.That(material.GetTexture("_BaseMap"), Is.SameAs(original.texture));
                // EditMode does not run runtime lifecycle callbacks for an unstarted component.
                typeof(NarrativeBackgroundPresenter).GetMethod("OnDestroy",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(presenter, null);
                Object.DestroyImmediate(presenter);
                Assert.That(renderer.sprite, Is.SameAs(original));
                Assert.That(renderer.sharedMaterial, Is.SameAs(material));
            }
            finally { Object.DestroyImmediate(host); Object.DestroyImmediate(material); }
        }

        [Test]
        public void MissingOriginalSpriteStillLoadsDeliveredSceneArt()
        {
            var host = new GameObject("Missing original background regression");
            try
            {
                var renderer = host.AddComponent<SpriteRenderer>();
                var presenter = host.AddComponent<NarrativeBackgroundPresenter>();
                presenter.Configure(renderer);
                var content = Day1ContentLoader.Load(File.ReadAllText("Assets/NeonTeahouse/Data/day1.json"));
                FourDayNarrativeContent.Load(File.ReadAllText("Assets/NeonTeahouse/Data/four-day-narrative.json")).Attach(content, 1);
                presenter.Refresh(content, new Day1Snapshot());
                Assert.That(presenter.DisplayedSprite, Is.Not.Null);
                Assert.That(presenter.CurrentBackgroundId, Is.EqualTo("bg-teahouse-current"));
            }
            finally { Object.DestroyImmediate(host); }
        }
    }
}

