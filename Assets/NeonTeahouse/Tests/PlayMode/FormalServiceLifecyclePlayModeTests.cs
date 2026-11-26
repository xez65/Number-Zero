using System.Collections;
using System.IO;
using NeonTeahouse.Content;
using NeonTeahouse.Flow;
using NeonTeahouse.UI;
using NeonTeahouse.UI.Production;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace NeonTeahouse.Tests
{
    public sealed class FormalServiceLifecyclePlayModeTests
    {
        private GameObject canvas;
        private Day1View view;
        private Day1Content content;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            Assert.That(Application.isPlaying, Is.True, "This contract must run through the real PlayMode lifecycle.");
            Assert.That(Resources.Load<FormalServicePage>(FormalServicePage.ResourcePath), Is.Not.Null,
                "The shipped Resources prefab must exist to prove that its presence does not auto-enable it.");
            canvas = new GameObject("Formal UI lifecycle test", typeof(RectTransform), typeof(Canvas), typeof(UnityEngine.UI.GraphicRaycaster));
            canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            view = Day1View.Create(canvas.transform);
            view.CloseMenu();
            content = Day1ContentLoader.Load(File.ReadAllText(Path.Combine(Application.dataPath, "NeonTeahouse/Data/day1.json")));
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (canvas != null) Object.Destroy(canvas);
            yield return null;
        }

        [UnityTest]
        public IEnumerator UnboundViewDoesNotInstallResourcesPrefabDuringAwakeRenderOrEnable()
        {
            var legacyDialogue = view.DialogueText;
            var legacyViewport = view.CharacterViewport;
            view.Render(new Day1Snapshot { phase = Day1Phase.Ready }, content);
            yield return null;
            view.enabled = false;
            yield return null;
            view.enabled = true;
            view.Render(new Day1Snapshot { phase = Day1Phase.Ready }, content);
            yield return null;
            Assert.That(view.GetComponentInChildren<FormalServicePage>(true), Is.Null);
            Assert.That(view.FormalServicePage, Is.Null);
            Assert.That(view.FormalServiceActive, Is.False);
            Assert.That(view.DialogueText, Is.SameAs(legacyDialogue));
            Assert.That(view.CharacterViewport, Is.SameAs(legacyViewport));
        }

        [UnityTest]
        public IEnumerator ExplicitSceneChildEnablesFormalViewWithoutCreatingAnotherCopy()
        {
            var installed = Object.Instantiate(Resources.Load<FormalServicePage>(FormalServicePage.ResourcePath), view.transform, false);
            view.Render(new Day1Snapshot { phase = Day1Phase.Ready }, content);
            yield return null;
            view.Render(new Day1Snapshot { phase = Day1Phase.Observation }, content);
            yield return null;
            Assert.That(view.FormalServiceActive, Is.True);
            Assert.That(view.FormalServicePage, Is.SameAs(installed));
            Assert.That(view.DialogueText, Is.SameAs(installed.body));
            Assert.That(view.GetComponentsInChildren<FormalServicePage>(true).Length, Is.EqualTo(1));
        }
    }
}
