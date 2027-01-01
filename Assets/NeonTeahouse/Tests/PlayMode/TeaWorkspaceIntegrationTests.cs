#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NeonTeahouse.Content;
using NeonTeahouse.Flow;
using NeonTeahouse.Tea;
using NeonTeahouse.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace NeonTeahouse.Tests
{
    /// <summary>
    /// Acceptance checks for the Reconstruction-inspired service workspace. These tests deliberately
    /// exercise the formal Day1Flow and Day1View; the standalone Reconstruction sample remains a
    /// reference component and is not treated as a second campaign owner.
    /// </summary>
    public sealed class TeaWorkspaceIntegrationTests
    {
        private Day1Bootstrap boot;
        private string evidence;

        [UnityTest, Timeout(180000)]
        public IEnumerator ServiceWorkspace_UsesDragAndLocksAfterWater()
        {
            yield return LoadToReady();
            Assert.That(boot.View.TeaWorkspacePanel, Is.Not.Null);
            Assert.That(boot.View.TeaWorkspacePanel.activeInHierarchy, Is.True);
            Assert.That(boot.View.ServiceWorkspaceVisible, Is.True);

            boot.View.ObserveButton.onClick.Invoke();
            yield return ReadUntilReady();
            boot.View.ConversationButton.onClick.Invoke();
            yield return ReadConversationUntilReady();
            boot.View.BrewButton.onClick.Invoke();
            yield return ReadUntilBrewing();

            var ideal = boot.Content.teaProfile.ideal;
            Button leaf;
            Button addon;
            if (boot.View.FormalServiceActive)
            {
                var baseIdx = Array.IndexOf(new[] { "white", "black", "oolong", "longjing" }, ideal.@base);
                var addonIdx = Array.IndexOf(new[] { "osmanthus", "honey", "aged_peel", "mint" }, ideal.addon);
                leaf = boot.View.FormalServicePage.leaves[baseIdx];
                addon = boot.View.FormalServicePage.addons[addonIdx];
            }
            else
            {
                leaf = boot.View.GetComponentsInChildren<Button>(true).Single(x => x.name == "TeaLeaf:" + ideal.@base);
                addon = boot.View.GetComponentsInChildren<Button>(true).Single(x => x.name == "TeaAddon:" + ideal.addon);
            }
            var cup = boot.View.PreparationCup;
            Assert.That(leaf.gameObject.activeInHierarchy && leaf.interactable, Is.True, "Tea leaf must be draggable.");
            Assert.That(cup, Is.Not.Null);

            // A drop outside the cup must leave the preparation state untouched.
            Drag(leaf, ScreenPoint(leaf.GetComponent<RectTransform>()), ScreenPoint(cup) + new Vector2(900, 0));
            var invalidDropSelection = boot.Flow.Snapshot.teaPreparation?.baseId;
            Assert.That(invalidDropSelection, Is.Not.EqualTo(ideal.@base), "An invalid drop must not select a leaf.");

            Drag(leaf, ScreenPoint(leaf.GetComponent<RectTransform>()), ScreenPoint(cup));
            Assert.That(boot.Flow.Snapshot.teaPreparation.baseId, Is.EqualTo(ideal.@base));
            Assert.That(addon.interactable, Is.True);
            Press(addon);
            boot.View.PreparationTemperatureSlider.value = ideal.temperature[0];
            Assert.That(boot.Flow.Snapshot.teaPreparation.temperature, Is.EqualTo((int)ideal.temperature[0]));

            Press(boot.View.PreparationActionButton); // pour
            Assert.That(boot.Flow.Snapshot.teaPreparation.stage, Is.EqualTo(TeaPreparationStage.WaterAdded));
            Assert.That(boot.View.PreparationTemperatureSlider.interactable, Is.False);
            Assert.That(boot.View.PreparationResetButton.interactable, Is.False);
            var locked = JsonUtility.ToJson(boot.Flow.Snapshot.teaPreparation);
            addon.onClick.Invoke();
            Assert.That(JsonUtility.ToJson(boot.Flow.Snapshot.teaPreparation), Is.EqualTo(locked));

            Press(boot.View.PreparationActionButton); // lid
            Press(boot.View.PreparationActionButton); // start infusion
            Assert.That(boot.Flow.Snapshot.teaPreparation.stage, Is.EqualTo(TeaPreparationStage.Steeping));
            Assert.That(boot.View.InfusionProgress.gameObject.activeInHierarchy, Is.True);
            yield return null;
            Assert.That(boot.View.StopTeaInfusion(), Is.True, "The test uses the explicit UI stop hook; OS Enter is tested by the player input layer.");
            Assert.That(boot.Flow.Snapshot.teaPreparation.stage, Is.EqualTo(TeaPreparationStage.Ready));
            Press(boot.View.PreparationActionButton); // serve
            Assert.That(boot.Flow.Snapshot.Brewed, Is.True);
            Assert.That(boot.Flow.Snapshot.Grade, Is.Not.Null.And.Not.Empty);
            Assert.That(boot.Flow.Snapshot.teaPreparation.stage, Is.EqualTo(TeaPreparationStage.Served));
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator ServiceWorkspace_StaysInRightColumnAcrossViewports()
        {
            evidence = Environment.GetEnvironmentVariable("DAY1_EVIDENCE_DIR");
            Assert.That(Path.IsPathRooted(evidence ?? string.Empty), Is.True);
            Directory.CreateDirectory(evidence);
            yield return LoadToReady();
            boot.View.ObserveButton.onClick.Invoke();
            yield return ReadUntilReady();
            boot.View.ConversationButton.onClick.Invoke();
            yield return ReadConversationUntilReady();

            var narrativeText = boot.View.DialogueText;
            Assert.That(narrativeText, Is.Not.Null);
            Assert.That(boot.View.TeaWorkspacePanel.activeInHierarchy, Is.True);
            Assert.That(boot.View.TeaWorkspacePanel.GetComponent<RectTransform>().sizeDelta,
                Is.EqualTo(boot.View.FormalServiceActive ? new Vector2(196, 300) : new Vector2(800, 650)));
            Assert.That(boot.View.PreparationCup, Is.Not.Null);
            Assert.That(narrativeText.resizeTextForBestFit, Is.False);

            foreach (var viewport in new[] { new Vector2Int(1920, 1080), new Vector2Int(1280, 720), new Vector2Int(1280, 800) })
            {
                yield return CaptureViewport("tea-workspace-" + viewport.x + "x" + viewport.y, viewport.x, viewport.y);
                Assert.That(boot.View.TeaWorkspacePanel.activeInHierarchy, Is.True);
                var dialogueScroll = boot.View.DialogueText.GetComponentInParent<ScrollRect>();
                if (dialogueScroll != null)
                {
                    Canvas.ForceUpdateCanvases();
                    Assert.That(boot.View.DialogueText.preferredHeight,
                        Is.LessThanOrEqualTo(dialogueScroll.content.rect.height + 1f),
                        "Dialogue must remain readable at " + viewport);
                }
                else
                {
                    Assert.That(boot.View.DialogueText.preferredHeight,
                        Is.LessThanOrEqualTo(boot.View.DialogueText.rectTransform.rect.height + 1f),
                        "Dialogue must remain readable at " + viewport);
                }
            }

            // A memory node uses the established full-width narrative presentation and must hide
            // the service workspace rather than carrying the tea controls into a flashback.
            var memory = boot.Content.narrative.sequences.SelectMany(x => x.nodes)
                .FirstOrDefault(x => x.context != null && x.context.Contains("回忆"));
            if (memory != null)
            {
                var memoryState = boot.Flow.Snapshot;
                memoryState.phase = Day1Phase.Narrative;
                memoryState.narrativeCursor = new NarrativeCursor { sequenceId = boot.Content.narrative.sequences.First(x => x.nodes.Contains(memory)).id, nodeId = memory.id };
                boot.View.Render(memoryState, boot.Content);
                while (boot.View.ScreenTransitionBlocked) yield return null;
                yield return null;
                Assert.That(boot.View.TeaWorkspacePanel.activeInHierarchy, Is.False);
            }
        }

        private IEnumerator LoadToReady()
        {
            yield return SceneManager.LoadSceneAsync("Assets/NeonTeahouse/Scenes/Day1VerticalSlice.unity");
            yield return null;
            boot = Object.FindAnyObjectByType<Day1Bootstrap>();
            Assert.That(boot, Is.Not.Null);
            boot.View.NewGameButton.onClick.Invoke();
            yield return null;
            if (boot.View.OpeningRitualActive) boot.View.OpeningRitual.Skip();
            yield return ReadUntilReady();
        }

        private IEnumerator WaitForTransitions()
        {
            while (boot.View != null && (boot.View.ScreenTransitionBlocked || boot.View.StageTransitionAwaitingBlack))
                yield return null;
        }

        private IEnumerator ReadUntilReady()
        {
            var guard = 0;
            while (boot.Flow.Snapshot.Phase == Day1Phase.Narrative || boot.Flow.Snapshot.Phase == Day1Phase.Intro)
            {
                Assert.That(++guard, Is.LessThan(1200));
                if (boot.Cinematics != null && boot.Cinematics.IsBlocking)
                {
                    var buttonName = boot.Cinematics.IsPlayingVideo ? "CinematicSkip" : "CinematicContinue";
                    var button = boot.View.GetComponentsInChildren<Button>(true).FirstOrDefault(x => x.name == buttonName);
                    if (button != null && button.gameObject.activeInHierarchy) button.onClick.Invoke();
                }
                else if (!boot.View.ScreenTransitionBlocked)
                {
                    var node = NarrativeSequencePlayer.Current(boot.Content, boot.Flow.Snapshot);
                    if (node != null && node.kind == "choice") boot.View.ChoiceButtons.First(x => x.gameObject.activeInHierarchy).onClick.Invoke();
                    else if (boot.View.AdvanceButton.gameObject.activeInHierarchy && boot.View.AdvanceButton.interactable) boot.View.AdvanceButton.onClick.Invoke();
                }
                yield return null;
            }
            yield return WaitForTransitions();
            yield return null;
            Assert.That(boot.Flow.Snapshot.Phase, Is.EqualTo(Day1Phase.Ready));
        }

        private IEnumerator ReadConversationUntilReady()
        {
            var guard = 0;
            while (boot.Flow.Snapshot.Phase == Day1Phase.Conversation || boot.Flow.Snapshot.Phase == Day1Phase.Narrative)
            {
                Assert.That(++guard, Is.LessThan(1500));
                if (boot.Flow.Snapshot.Phase == Day1Phase.Narrative)
                {
                    yield return ReadNarrativeOnly();
                    continue;
                }
                if (!boot.View.ScreenTransitionBlocked)
                {
                    var activeChoice = boot.View.ChoiceButtons.FirstOrDefault(x => x.gameObject.activeInHierarchy && x.interactable);
                    if (activeChoice != null) activeChoice.onClick.Invoke();
                    else if (boot.View.AdvanceButton.gameObject.activeInHierarchy && boot.View.AdvanceButton.interactable) boot.View.AdvanceButton.onClick.Invoke();
                }
                yield return null;
            }
            yield return WaitForTransitions();
            Assert.That(boot.Flow.Snapshot.Phase, Is.EqualTo(Day1Phase.Ready));
        }

        private IEnumerator ReadNarrativeOnly()
        {
            var guard = 0;
            while (boot.Flow.Snapshot.Phase == Day1Phase.Narrative)
            {
                Assert.That(++guard, Is.LessThan(1500));
                if (boot.Cinematics != null && boot.Cinematics.IsBlocking)
                {
                    var buttonName = boot.Cinematics.IsPlayingVideo ? "CinematicSkip" : "CinematicContinue";
                    var button = boot.View.GetComponentsInChildren<Button>(true).FirstOrDefault(x => x.name == buttonName);
                    if (button != null && button.gameObject.activeInHierarchy) button.onClick.Invoke();
                }
                else if (!boot.View.ScreenTransitionBlocked)
                {
                    var node = NarrativeSequencePlayer.Current(boot.Content, boot.Flow.Snapshot);
                    if (node?.kind == "choice") boot.View.ChoiceButtons.First(x => x.gameObject.activeInHierarchy).onClick.Invoke();
                    else if (boot.View.AdvanceButton.gameObject.activeInHierarchy && boot.View.AdvanceButton.interactable) boot.View.AdvanceButton.onClick.Invoke();
                }
                yield return null;
            }
        }

        private IEnumerator ReadUntilBrewing()
        {
            var guard = 0;
            while (boot.Flow.Snapshot.Phase == Day1Phase.Narrative)
            {
                Assert.That(++guard, Is.LessThan(300));
                var node = NarrativeSequencePlayer.Current(boot.Content, boot.Flow.Snapshot);
                if (boot.Cinematics != null && boot.Cinematics.IsBlocking)
                {
                    var buttonName = boot.Cinematics.IsPlayingVideo ? "CinematicSkip" : "CinematicContinue";
                    boot.View.GetComponentsInChildren<Button>(true).First(x => x.name == buttonName).onClick.Invoke();
                }
                else if (!boot.View.ScreenTransitionBlocked)
                {
                    if (node?.kind == "choice") boot.View.ChoiceButtons.First(x => x.gameObject.activeInHierarchy).onClick.Invoke();
                    else if (boot.View.AdvanceButton.gameObject.activeInHierarchy && boot.View.AdvanceButton.interactable) boot.View.AdvanceButton.onClick.Invoke();
                }
                yield return null;
            }
            yield return WaitForTransitions();
            Assert.That(boot.Flow.Snapshot.Phase, Is.EqualTo(Day1Phase.Brewing));
        }

        private static void Press(Button button)
        {
            Assert.That(button, Is.Not.Null);
            Assert.That(button.gameObject.activeInHierarchy && button.interactable, Is.True, button.name);
            button.onClick.Invoke();
        }

        private static Vector2 ScreenPoint(RectTransform rect)
        {
            return RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center));
        }

        private static void Drag(Button source, Vector2 start, Vector2 end)
        {
            var data = new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left, position = start, pressPosition = start };
            ExecuteEvents.Execute(source.gameObject, data, ExecuteEvents.beginDragHandler);
            data.position = end;
            ExecuteEvents.Execute(source.gameObject, data, ExecuteEvents.dragHandler);
            ExecuteEvents.Execute(source.gameObject, data, ExecuteEvents.endDragHandler);
        }

        private IEnumerator CaptureViewport(string name, int width, int height)
        {
            var camera = Camera.main;
            var canvas = boot.View.GetComponentInParent<Canvas>();
            var scaler = canvas.GetComponent<CanvasScaler>();
            var pixelCanvas = canvas.GetComponent<NeonTeahouse.UI.Production.IntegerPixelCanvas>();
            var oldPixelEnabled = pixelCanvas != null && pixelCanvas.enabled;
            var oldTarget = camera.targetTexture;
            var oldAspect = camera.aspect;
            var target = new RenderTexture(width, height, 24);
            var texture = new Texture2D(width, height, TextureFormat.RGB24, false);
            try
            {
                if (pixelCanvas != null) pixelCanvas.enabled = false;
                camera.targetTexture = target;
                camera.aspect = (float)width / height;
                using (Day1CaptureFidelity.Pin(canvas))
                {
                    if (scaler != null) scaler.enabled = false;
                    canvas.scaleFactor = Mathf.Min(width / 1920f, height / 1080f);
                    Canvas.ForceUpdateCanvases();
                    yield return null;
                    camera.Render();
                    RenderTexture.active = target;
                    texture.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                    texture.Apply();
                    File.WriteAllBytes(Path.Combine(evidence, name + ".png"), texture.EncodeToPNG());
                }
            }
            finally
            {
                camera.targetTexture = oldTarget;
                camera.aspect = oldAspect;
                if (scaler != null && pixelCanvas == null) scaler.enabled = true;
                if (pixelCanvas != null) pixelCanvas.enabled = oldPixelEnabled;
                RenderTexture.active = null;
                target.Release();
                Object.Destroy(target);
                Object.Destroy(texture);
            }
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            if (boot != null)
            {
                var scene = boot.gameObject.scene;
                SceneManager.SetActiveScene(SceneManager.CreateScene("TeaWorkspaceCleanup"));
                yield return SceneManager.UnloadSceneAsync(scene);
            }
        }
    }
}
#endif

