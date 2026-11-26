#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using NeonTeahouse.Content;
using NeonTeahouse.Flow;
using NeonTeahouse.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace NeonTeahouse.Tests
{
    public sealed class FrameworkPresentationTests
    {
        [UnityTest, Timeout(180000)]
        public IEnumerator RealNarratorCloseupsAndHiddenStateUseFormalView()
        {
            yield return SceneManager.LoadSceneAsync("Assets/NeonTeahouse/Scenes/Day1VerticalSlice.unity");
            yield return null;
            var boot = Object.FindAnyObjectByType<Day1Bootstrap>();
            boot.View.NewGameButton.onClick.Invoke(); yield return null;
            while (boot.View.ScreenTransitionBlocked || boot.Cinematics != null && boot.Cinematics.IsBlocking)
            {
                if (boot.Cinematics != null && boot.Cinematics.IsBlocking)
                    boot.View.GetComponentsInChildren<Button>(true).Single(x => x.name == (boot.Cinematics.IsPlayingVideo ? "CinematicSkip" : "CinematicContinue")).onClick.Invoke();
                yield return null;
            }
            var actual = boot.Flow.Snapshot;
            var longest = boot.Content.narrative.sequences.SelectMany(x => x.nodes)
                .Where(x => x.speaker == "旁白" && x.kind == "line").OrderByDescending(x => x.text.Length).First();
            var longestSequence = boot.Content.narrative.sequences.First(s => s.nodes.Contains(longest));
            var state = actual.Clone(); state.narrativeCursor.sequenceId = longestSequence.id;
            state.narrativeCursor.nodeId = longest.id;
            boot.View.Render(state, boot.Content); yield return null;
            while (boot.View.ScreenTransitionBlocked) yield return null;
            Assert.That(boot.View.DialogueText.text, Is.EqualTo("（" + longest.text + "）"));
            var dialogueScroll = boot.View.DialogueText.GetComponentInParent<ScrollRect>();
            if (dialogueScroll != null)
            {
                Canvas.ForceUpdateCanvases();
                Assert.That(boot.View.DialogueText.preferredHeight, Is.LessThanOrEqualTo(dialogueScroll.content.rect.height + 1));
            }
            else
                Assert.That(boot.View.DialogueText.preferredHeight, Is.LessThanOrEqualTo(boot.View.DialogueText.rectTransform.rect.height + 1));
            foreach (var nodeId in new[] { "day1.observation.e23da32a3f4c.1", "day2.observation.a7aa732c6003.1",
                "day3.observation.f0f409dbb406.1", "day4.observation.55e08ff5cdd0.1" })
            {
                var day = int.Parse(nodeId.Substring(3, 1));
                var content = Day1ContentLoader.Load(File.ReadAllText("Assets/NeonTeahouse/Data/day" + day + ".json"), DayContentShape.ForDay(day));
                boot.Content.narrative.Attach(content, day);
                state.day = day; state.phase = Day1Phase.Narrative;
                state.narrativeCursor = new NarrativeCursor { sequenceId = "day" + day + ".observation", nodeId = nodeId };
                boot.View.EvidenceArt.GetComponent<Image>().sprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(
                    "Assets/NeonTeahouse/Art/Day" + day + "/evidence/day" + day + "-evidence.png");
                boot.View.Render(state, content); yield return null;
                while (boot.View.ScreenTransitionBlocked) yield return null;
                Assert.That(boot.View.ObservationCloseupVisible, Is.True, nodeId);
                Assert.That(boot.View.ObservationObject.sprite.rect.width,
                    Is.LessThan(boot.View.EvidenceArt.GetComponent<Image>().sprite.rect.width), "Show the object, not its full atlas.");
                Assert.That(boot.View.AdvanceButton.interactable, Is.True);
                var visible = boot.View.GetComponentsInChildren<Text>().Where(x => x.enabled && x.color.a > 0).ToArray();
                Assert.That(visible.Any(x => x.text.Contains("回忆度 ") || x.text.Contains("共情度 ") || x.text.Contains("执念值 ")), Is.False);
                yield return Capture(boot.View, "observation-day" + day);
                boot.View.TopMenuButton.onClick.Invoke(); yield return null;
                Assert.That(boot.View.MenuVisible, Is.True);
                while (boot.View.ScreenTransitionBlocked) yield return null;
                boot.View.ContinueButton.onClick.Invoke(); yield return null;
                while (boot.View.ScreenTransitionBlocked) yield return null;
                // Use the actual flow again after restoring from the synthetic visual state.
            }
            state = actual.Clone(); state.phase = Day1Phase.Ready; state.narrativeCursor = null;
            boot.View.Render(state, boot.Content); yield return null;
            while (boot.View.ScreenTransitionBlocked) yield return null;
            Assert.That(boot.View.ObservationCloseupVisible, Is.False);
            Assert.That(boot.Flow.Snapshot.memoryProgress, Is.EqualTo(actual.memoryProgress), "Rendering cannot award state.");
            state.phase = Day1Phase.CampaignComplete; state.endingChoice = "keep-light"; state.tomoriOutcome = "partner";
            state.empathy = 54; state.obsession = 48;
            boot.View.Render(state, boot.Content); yield return null;
            if (boot.View.FormalSummaryPage != null && boot.View.FormalSummaryPage.gameObject.activeInHierarchy)
            {
                Assert.That(boot.View.FormalSummaryPage.memory.text, Does.Contain("/ 100"));
                Assert.That(boot.View.FormalSummaryPage.empathy.text, Does.Contain("54"));
                Assert.That(boot.View.FormalSummaryPage.obsession.text, Does.Contain("48"));
            }
            else
                Assert.That(boot.View.DialogueText.text, Does.Contain("回忆度 ").And.Contain("共情度 54").And.Contain("执念值 48"));
            Assert.That(boot.View.ChoiceButtons.Any(x => x.gameObject.activeInHierarchy), Is.False);
            yield return Capture(boot.View, "complete-disposition");
        }

        internal static IEnumerator Capture(Day1View view, string name)
        {
            yield return null;
            var evidence = Environment.GetEnvironmentVariable("DAY1_EVIDENCE_DIR");
            Directory.CreateDirectory(evidence);
            var camera = Camera.main; var canvas = view.GetComponentInParent<Canvas>();
            var mode = canvas.renderMode; var world = canvas.worldCamera; var distance = canvas.planeDistance;
            var target = camera.targetTexture; var active = RenderTexture.active;
            var image = new RenderTexture(1920, 1080, 24); var pixels = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
            try
            {
                canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = camera; canvas.planeDistance = 5;
                using (Day1CaptureFidelity.Pin(canvas))
                {
                    camera.targetTexture = image; Canvas.ForceUpdateCanvases(); camera.Render(); RenderTexture.active = image;
                    pixels.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0); pixels.Apply();
                    File.WriteAllBytes(Path.Combine(evidence, name + ".png"), pixels.EncodeToPNG());
                }
            }
            finally
            {
                camera.targetTexture = target; RenderTexture.active = active; canvas.renderMode = mode;
                canvas.worldCamera = world; canvas.planeDistance = distance; image.Release(); Object.Destroy(image); Object.Destroy(pixels);
            }
        }
    }
}
#endif
