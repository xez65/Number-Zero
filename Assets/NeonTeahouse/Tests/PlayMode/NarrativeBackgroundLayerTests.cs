using System.Collections;
using System.IO;
using System.Linq;
using NeonTeahouse.Content;
using NeonTeahouse.Flow;
using NeonTeahouse.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace NeonTeahouse.Tests
{
    public sealed class NarrativeBackgroundLayerTests
    {
        [UnityTest]
        public IEnumerator LampAndCropUseExactGeometryAndReleaseOnlyOwnedObjects()
        {
            var host = new GameObject("Owned background layer test");
            var content = Day1ContentLoader.Load(File.ReadAllText("Assets/NeonTeahouse/Data/day4.json"), DayContentShape.ForDay(4));
            var story = FourDayNarrativeContent.Load(File.ReadAllText("Assets/NeonTeahouse/Data/four-day-narrative.json")); story.Attach(content, 4);
            var original = Resources.Load<Sprite>("NarrativeBackgrounds/bg-teahouse-current");
            Sprite cropped = null;
            try
            {
                var renderer = host.AddComponent<SpriteRenderer>(); renderer.sprite = original;
                var presenter = host.AddComponent<NarrativeBackgroundPresenter>(); presenter.Configure(renderer);
                var state = new Day1Snapshot { day = 4, phase = Day1Phase.Narrative, grade = "A", finaleFlowVersion = 3,
                    narrativeCursor = new NarrativeCursor { sequenceId = "day4.post-tea", nodeId = "day4.post-tea.a823b2394bb0.1" } };
                presenter.Refresh(content, state); yield return null;
                Assert.That(presenter.EntryOverlay, Is.Not.Null);
                Assert.That(presenter.EntryOverlay.enabled, Is.True);
                Assert.That(presenter.EntryOverlay.sprite.rect.size, Is.EqualTo(new Vector2(7, 13)));
                Assert.That(presenter.EntryOverlay.transform.localPosition.x, Is.EqualTo(1.235f).Within(.0001));
                Assert.That(presenter.EntryOverlay.transform.localPosition.y, Is.EqualTo(.285f).Within(.0001));
                var c = story.Find("day4.post-tea").nodes.First(n => n.grades == "C" && n.context == "过去 · 丹凤门外层");
                state.grade = "C"; state.narrativeCursor.nodeId = c.id;
                presenter.Refresh(content, state); yield return null;
                Assert.That(presenter.EntryOverlay.enabled, Is.False);
                state.tomoriOutcome = "ashes"; state.narrativeCursor.sequenceId = "epilogue.ashes";
                state.narrativeCursor.nodeId = "epilogue.ashes.033";
                presenter.Refresh(content, state); yield return null;
                cropped = presenter.DisplayedSprite;
                Assert.That(cropped.rect, Is.EqualTo(new Rect(112, 78, 128, 72)));
                Assert.That(cropped.texture, Is.SameAs(Resources.Load<Sprite>("NarrativeBackgrounds/bg-refuge-dawn-tea").texture));
                state.narrativeCursor.nodeId = "epilogue.ashes.035";
                presenter.Refresh(content, state); yield return null;
                Assert.That(presenter.DisplayedSprite, Is.SameAs(original));
                Object.Destroy(presenter); yield return null; yield return null;
                Assert.That(cropped == null, Is.True, "Only the runtime crop is released.");
                Assert.That(renderer.sprite, Is.SameAs(original));
                Assert.That(host.GetComponentsInChildren<SpriteRenderer>(), Has.Length.EqualTo(1));
            }
            finally { Object.Destroy(host); }
            yield return null;
        }
    }
}
