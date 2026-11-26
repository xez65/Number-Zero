#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Linq;
using NeonTeahouse.Content;
using NeonTeahouse.Flow;
using NeonTeahouse.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace NeonTeahouse.ReleaseReadiness.Tests
{
    public sealed class PixelBustStageIntegrationTests
    {
        private GameObject canvas, stageRoot;
        [UnityTearDown] public IEnumerator TearDown()
        {
            if (stageRoot != null) Object.Destroy(stageRoot);
            if (canvas != null) Object.Destroy(canvas);
            yield return null;
        }

        [UnityTest] public IEnumerator NarratedBoxContactUsesTheConfiguredRanaBustWithoutRestartingEachFrame()
        {
            canvas = new GameObject("Bust integration canvas", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
            canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var view = Day1View.Create(canvas.transform); view.CloseMenu();
            var content = Day1ContentLoader.Load(File.ReadAllText("Assets/NeonTeahouse/Data/day2.json"), DayContentShape.ForDay(2));
            FourDayNarrativeContent.Load(File.ReadAllText("Assets/NeonTeahouse/Data/four-day-narrative.json")).Attach(content, 2);
            var state = new Day1Snapshot { campaignId = "native-bust-stage", day = 2, phase = Day1Phase.Narrative,
                narrativeCursor = new NarrativeCursor { sequenceId = "day2.opening", nodeId = "day2.opening.b37f7d0a66e6.1" } };
            view.Render(state, content);
            var deadline = Time.realtimeSinceStartup + 2;
            while (view.ScreenTransitionBlocked && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(view.ScreenTransitionBlocked, Is.False);
            stageRoot = new GameObject("Native bust stage");
            var stage = stageRoot.AddComponent<CharacterStagePresenter>();
            var registry = AssetDatabase.LoadAssetAtPath<CharacterModelRegistry>("Assets/NeonTeahouse/Characters/CharacterModelRegistry.asset");
            Assert.That(registry, Is.Not.Null);
            stage.Configure(registry); stage.EnableNativePixelCharacters(true);
            stage.Refresh(state, content, view, null);
            yield return null; yield return null;
            var actor = view.GetComponentsInChildren<PixelCharacterPortrait>(true).Single(x => x.CharacterId == "eri");
            Assert.That(actor.Outfit, Is.EqualTo("rana-bust-candidate"));
            Assert.That(actor.CurrentAction, Is.EqualTo("Contact_box_hold"));
            Assert.That(actor.MouthOpen, Is.False, "The narrator does not move Rana's mouth.");
            yield return new WaitForSecondsRealtime(.3f);
            var frame = actor.CurrentFrame;
            Assert.That(frame, Is.GreaterThan(0));
            stage.Refresh(state, content, view, null); yield return null;
            Assert.That(actor.CurrentAction, Is.EqualTo("Contact_box_hold"));
            Assert.That(actor.CurrentFrame, Is.GreaterThanOrEqualTo(frame));
        }
    }
}
#endif
