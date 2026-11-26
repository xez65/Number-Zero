using System.Reflection;
using NeonTeahouse.Flow;
using NeonTeahouse.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace NeonTeahouse.Tests
{
    public sealed class DayNightArtBindingTests
    {
        private GameObject host;
        private GameObject canvas;
        private Day1Bootstrap bootstrap;
        private Day1View view;
        private Texture2D texture;
        private Sprite[] sprites;
        private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;

        [SetUp]
        public void SetUp()
        {
            canvas = new GameObject("DailyArtCanvas", typeof(Canvas));
            view = Day1View.Create(canvas.transform);
            host = new GameObject("InactiveDailyArtBootstrap");
            host.SetActive(false);
            bootstrap = host.AddComponent<Day1Bootstrap>();
            Set("view", view);
            texture = new Texture2D(4, 4);
            sprites = new Sprite[4];
            for (var index = 0; index < sprites.Length; index++)
                sprites[index] = Sprite.Create(texture, new Rect(0, 0, 4, 4), Vector2.zero);
            view.EvidenceArt.GetComponent<Image>().sprite = sprites[0];
            view.JournalArt.GetComponent<Image>().sprite = sprites[0];
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(host);
            Object.DestroyImmediate(canvas);
            foreach (var sprite in sprites) Object.DestroyImmediate(sprite);
            Object.DestroyImmediate(texture);
        }

        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        [TestCase(4)]
        public void FirstRenderAndReturnFromMissingArtSelectTheCurrentNight(int day)
        {
            Set("nightEvidenceSprites", sprites);
            Set("nightJournalSprites", new[] { sprites[3], sprites[2], sprites[1], sprites[0] });
            Render(day, true, Day1Phase.Ready);
            AssertArt(sprites[day - 1], sprites[4 - day], true);
            Set("nightEvidenceSprites", new Sprite[4]);
            Set("nightJournalSprites", new Sprite[4]);
            Render(day, true, Day1Phase.Ready);
            AssertArt(null, null, false);
            Set("nightEvidenceSprites", sprites);
            Set("nightJournalSprites", sprites);
            Render(day, true, Day1Phase.Ready);
            AssertArt(sprites[day - 1], sprites[day - 1], true);
            Render(day, false, Day1Phase.Ready);
            Assert.That(view.EvidenceArt.activeSelf, Is.False);
            Render(day, true, Day1Phase.Backroom);
            Assert.That(view.EvidenceArt.activeSelf, Is.False);
            Assert.That(view.JournalArtVisible, Is.True);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void LegacyArraysPreserveDayOneAndNeverLeakIntoLaterDays(bool nullArrays)
        {
            if (nullArrays)
            {
                Set("nightEvidenceSprites", null);
                Set("nightJournalSprites", null);
            }
            Render(1, true, Day1Phase.Ready);
            AssertArt(sprites[0], sprites[0], true);
            Render(2, true, Day1Phase.Ready);
            AssertArt(null, null, false);
            Render(1, true, Day1Phase.Ready);
            AssertArt(sprites[0], sprites[0], true);
        }

        [Test]
        public void ShortArraysClearMissingNightAndRestoreDayOneOnTheFirstRender()
        {
            Set("nightEvidenceSprites", new[] { sprites[0] });
            Set("nightJournalSprites", new[] { sprites[0] });
            Render(4, true, Day1Phase.Ready);
            AssertArt(null, null, false);
            Render(1, true, Day1Phase.Ready);
            AssertArt(sprites[0], sprites[0], true);
        }

        private void Render(int day, bool observed, Day1Phase phase)
        {
            var snapshot = new Day1Snapshot { day = day, observed = observed, phase = phase };
            view.Render(snapshot, Day1Fixtures.Content());
            typeof(Day1Bootstrap).GetMethod("BindNightArt", Private)
                .Invoke(bootstrap, new object[] { snapshot });
        }

        private void AssertArt(Sprite evidence, Sprite journal, bool evidenceVisible)
        {
            Assert.That(view.EvidenceArt.GetComponent<Image>().sprite, Is.SameAs(evidence));
            Assert.That(view.JournalArt.GetComponent<Image>().sprite, Is.SameAs(journal));
            Assert.That(view.EvidenceArt.activeSelf, Is.EqualTo(evidenceVisible));
            Assert.That(view.JournalArt.activeSelf, Is.EqualTo(journal != null));
        }

        private void Set(string name, object value)
        {
            typeof(Day1Bootstrap).GetField(name, Private).SetValue(bootstrap, value);
        }
    }
}
