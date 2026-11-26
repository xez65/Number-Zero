#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NeonTeahouse.Content;
using NeonTeahouse.Flow;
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
    public sealed class ProductionCGPlaybackTests
    {
        private Day1Bootstrap boot;
        private GameObject playerHost;
        private CinematicPlayer player;
        private Day1Content content;
        private Day1Snapshot state;
        private string evidence;
        private int advances;

        [UnityTest, Timeout(300000)]
        public IEnumerator EveryProductionCGBranchRendersAndRescueTransitionPreservesOriginalDialogue()
        {
            evidence = Path.Combine(Environment.GetEnvironmentVariable("DAY1_EVIDENCE_DIR"), "production-cg");
            Directory.CreateDirectory(evidence);
            yield return SceneManager.LoadSceneAsync("Assets/NeonTeahouse/Scenes/Day1VerticalSlice.unity"); yield return null;
            boot = Object.FindAnyObjectByType<Day1Bootstrap>();
            if (boot.Cinematics != null)
            {
                boot.Cinematics.ResetSession();
                var emptyMedia = ScriptableObject.CreateInstance<CinematicCatalog>();
                boot.ConfigureCinematics(emptyMedia);
                Object.Destroy(emptyMedia);
                boot.Cinematics.enabled = false;
                var existingOverlay = boot.View.GetComponentsInChildren<Image>(true)
                    .FirstOrDefault(x => x.name == "CinematicIllustration");
                if (existingOverlay != null)
                {
                    var overlayRoot = existingOverlay.GetComponentInParent<Canvas>();
                    if (overlayRoot != null && overlayRoot.gameObject != boot.View.GetComponentInParent<Canvas>().gameObject)
                        Object.Destroy(overlayRoot.gameObject);
                    else
                        existingOverlay.gameObject.SetActive(false);
                }
            }
            boot.View.CloseMenu();
            for (var deadline = Time.realtimeSinceStartup + 2f; boot.View.ScreenTransitionBlocked && Time.realtimeSinceStartup < deadline;) yield return null;
            yield return null;
            var catalog = boot.View.ImportedPageArt.cinematics;
            var narrative = FourDayNarrativeContent.Load(File.ReadAllText("Assets/NeonTeahouse/Data/four-day-narrative.json"));
            playerHost = new GameObject("Production CG verification"); player = playerHost.AddComponent<CinematicPlayer>();
            player.Configure(boot.View, catalog);
            player.RefreshRequested += () => player.Sync(content, state);
            player.AdvanceRequested += id => { Assert.That(id, Is.EqualTo(state.narrativeCursor.nodeId)); advances++; };
            var captured = 0;
            foreach (var cue in catalog.cues.Where(x => x.id.StartsWith("cg-")))
            foreach (var letter in cue.id == "cg-ending-old-aroma" ? new[] { "waiting", "kept" } : new[] { "waiting" })
            {
                player.ResetSession(); advances = 0;
                var day = cue.sequenceId.StartsWith("day") ? int.Parse(cue.sequenceId.Substring(3, 1)) : 4;
                content = Day1ContentLoader.Load(File.ReadAllText("Assets/NeonTeahouse/Data/day" + day + ".json"), DayContentShape.ForDay(day));
                narrative.Attach(content, day);
                state = new Day1Snapshot { campaignId = "productioncgtest", day = day, phase = Day1Phase.Narrative, grade = string.IsNullOrEmpty(cue.grade) ? "A" : cue.grade,
                    tomoriOutcome = string.IsNullOrEmpty(cue.outcome) ? "rescued" : cue.outcome,
                    narrativeCursor = new NarrativeCursor { sequenceId = cue.sequenceId, nodeId = cue.startNodeId } };
                state.flags.letter_status = letter;
                state = JsonUtility.FromJson<Day1Snapshot>(JsonUtility.ToJson(state));
                var before = JsonUtility.ToJson(state);
                boot.View.Render(state, content);
                for (var deadline = Time.realtimeSinceStartup + 3f; boot.View.ScreenTransitionBlocked && Time.realtimeSinceStartup < deadline;) yield return null;
                player.Sync(content, state); yield return null; yield return null;
                Assert.That(player.IsBlocking, Is.True, cue.id);
                var image = boot.View.GetComponentsInChildren<Image>(true).Single(x => x.name == "CinematicIllustration" && x.gameObject.activeInHierarchy);
                Assert.That(image.sprite, Is.SameAs(cue.ResolveIllustration(state)));
                var expectedName = cue.id == "cg-ending-old-aroma" || cue.id == "cg-ending-quiet-light"
                    ? "bg-teahouse-dawn-shared" : cue.id;
                Assert.That(image.sprite.name, Is.EqualTo(expectedName));
                yield return Capture(expectedName); captured++;
                Press(); yield return null;
                if (cue.transitionBeforeDialogue)
                {
                    Assert.That(advances, Is.Zero, "Closing the still must not consume original dialogue.");
                    Assert.That(player.IsBlocking, Is.False);
                    Assert.That(boot.View.DialogueText.text, Does.Contain(NarrativeSequencePlayer.Current(content, state).text));
                    player.Sync(content, state); Assert.That(player.IsBlocking, Is.False, "Repaint cannot reopen a dismissed transition.");
                    yield return Capture("rescued-after-transition");
                    player.ResetSession(); player.Sync(content, state); yield return null;
                    Assert.That(player.IsBlocking, Is.True, "Reload/new session retains the same original node and may show the still again.");
                    Press(); yield return null;
                }
                else Assert.That(advances, Is.EqualTo(1), "The CG forwards one ordinary dialogue command.");
                Assert.That(JsonUtility.ToJson(state), Is.EqualTo(before), "Presentation must not change story choices, rewards, or read records.");
                var seq = narrative.Find(cue.sequenceId);
                var last = Array.FindIndex(seq.nodes, x => x.id == cue.endNodeId);
                var after = seq.nodes.Skip(last + 1).FirstOrDefault(x => NarrativeSequencePlayer.IsVisible(x, state));
                if (after != null)
                {
                    state.narrativeCursor.nodeId = after.id; player.Sync(content, state);
                    Assert.That(player.CurrentCueId, Is.Not.EqualTo(cue.id), "The old image must leave when its scene ends.");
                }
            }
            Assert.That(captured, Is.EqualTo(18));
            File.WriteAllText(Path.Combine(evidence, "result.json"), "{\"productionImagesRendered\":18,\"rescueTransitionPreservesNode\":true,\"letterVariants\":true,\"rangeExitChecked\":true,\"viewport\":\"1920x1080\"}");
        }

        private void Press()
        {
            var button = boot.View.GetComponentsInChildren<Button>(true).Single(x => x.name == "CinematicContinue" && x.gameObject.activeInHierarchy);
            Canvas.ForceUpdateCanvases();
            var rect = button.GetComponent<RectTransform>();
            var point = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center));
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = point }, hits);
            Assert.That(hits.Count, Is.GreaterThan(0));
            Assert.That(hits[0].gameObject == button.gameObject || hits[0].gameObject.transform.IsChildOf(button.transform), Is.True);
            button.onClick.Invoke();
        }

        private IEnumerator Capture(string name)
        {
            yield return null;
            var camera = Camera.main;
            var canvases = boot.View.GetComponentsInChildren<Canvas>(true).Concat(new[] { boot.View.GetComponentInParent<Canvas>() }).Distinct().ToArray();
            var modes = canvases.Select(x => x.renderMode).ToArray(); var cameras = canvases.Select(x => x.worldCamera).ToArray(); var distances = canvases.Select(x => x.planeDistance).ToArray();
            var target = new RenderTexture(1920, 1080, 24); var texture = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
            var previousTarget = camera.targetTexture; var previousActive = RenderTexture.active;
            try
            {
                foreach (var canvas in canvases) { canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = camera; canvas.planeDistance = 5; }
                camera.targetTexture = target; Canvas.ForceUpdateCanvases(); camera.Render(); RenderTexture.active = target;
                texture.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0); texture.Apply();
                File.WriteAllBytes(Path.Combine(evidence, name + ".png"), texture.EncodeToPNG());
            }
            finally
            {
                camera.targetTexture = previousTarget; RenderTexture.active = previousActive;
                for (var i = 0; i < canvases.Length; i++) { canvases[i].renderMode = modes[i]; canvases[i].worldCamera = cameras[i]; canvases[i].planeDistance = distances[i]; }
                target.Release(); Object.Destroy(target); Object.Destroy(texture);
            }
        }

        [UnityTearDown] public IEnumerator Cleanup()
        {
            if (playerHost != null) Object.Destroy(playerHost); yield return null;
            if (boot != null) {
                var scene = boot.gameObject.scene;
                SceneManager.SetActiveScene(SceneManager.CreateScene("ProductionCGCleanup")); yield return SceneManager.UnloadSceneAsync(scene);
            }
            boot = null;
        }
    }
}
#endif
