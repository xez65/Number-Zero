using System;
using System.Collections;
using System.IO;
using System.Reflection;
using System.Linq;
using NeonTeahouse.Content;
using NeonTeahouse.Flow;
using NeonTeahouse.Save;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace NeonTeahouse.Tests
{
    public sealed class FourNightCampaignPlayModeTests
    {
        private const string ScenePath = "Assets/NeonTeahouse/Scenes/Day1VerticalSlice.unity";
        private Day1Bootstrap bootstrap;
        private string ownLegacy;
        private string ownCampaign;
        private string sharedLegacy;
        private byte[] openingSave;
        private string shots;
        private bool previousRunInBackground;
        private bool capturedMemory;

        [SetUp]
        public void SetUp()
        {
            previousRunInBackground = Application.runInBackground;
            capturedMemory = false;
            Application.runInBackground = true;
            var saveDirectory = Day1SaveSlots.ResolveDirectory(Application.persistentDataPath, Environment.GetCommandLineArgs());
            var isolated = !string.Equals(
                Path.GetFullPath(saveDirectory),
                Path.GetFullPath(Application.persistentDataPath),
                StringComparison.OrdinalIgnoreCase);
            sharedLegacy = Path.Combine(saveDirectory, Day1SaveSlots.LegacyFileName);
            var campaign = Path.Combine(saveDirectory, Day1SaveSlots.CampaignFileName);
            if (isolated)
            {
                foreach (var pattern in new[]
                {
                    "neon-teahouse-day1-save*.json*",
                    "neon-teahouse-changan-save*.json*",
                    "neon-teahouse-audio-preferences*.json*"
                })
                {
                    foreach (var path in Directory.GetFiles(saveDirectory, pattern))
                    {
                        File.Delete(path);
                    }
                }
            }
            if (File.Exists(sharedLegacy) || File.Exists(campaign) ||
                File.Exists(sharedLegacy + ".tmp") || File.Exists(campaign + ".tmp"))
                Assert.Ignore("An existing player save must remain untouched.");
            var id = Guid.NewGuid().ToString("N");
            ownLegacy = Path.Combine(saveDirectory, "four-night-test-" + id + ".json");
            ownCampaign = Path.Combine(saveDirectory, "four-night-test-" + id + "-campaign.json");
            shots = Path.GetFullPath(Path.Combine(Application.dataPath,
                "../Work/NarrativeIntegration20261019/shots-" + id));
        }

        [TearDown]
        public void TearDown()
        {
            Application.runInBackground = previousRunInBackground;
            if (ownLegacy != null && File.Exists(ownLegacy)) File.Delete(ownLegacy);
            if (ownCampaign != null && File.Exists(ownCampaign)) File.Delete(ownCampaign);
            if (openingSave != null && File.Exists(sharedLegacy) &&
                Convert.ToBase64String(File.ReadAllBytes(sharedLegacy)) == Convert.ToBase64String(openingSave))
                File.Delete(sharedLegacy);
            var saveDirectory = Day1SaveSlots.ResolveDirectory(Application.persistentDataPath, Environment.GetCommandLineArgs());
            if (!string.Equals(
                Path.GetFullPath(saveDirectory),
                Path.GetFullPath(Application.persistentDataPath),
                StringComparison.OrdinalIgnoreCase))
            {
                foreach (var pattern in new[]
                {
                    "neon-teahouse-day1-save*.json*",
                    "neon-teahouse-changan-save*.json*",
                    "neon-teahouse-audio-preferences*.json*"
                })
                {
                    foreach (var path in Directory.GetFiles(saveDirectory, pattern))
                    {
                        File.Delete(path);
                    }
                }
            }
        }

        [UnityTest]
        public IEnumerator FirstChoices_CompleteFourNightsThroughShippedButtons()
        {
            yield return Campaign(0);
        }

        [UnityTest]
        public IEnumerator SecondChoices_CompleteFourNightsThroughShippedButtons()
        {
            yield return Campaign(1);
        }

        private IEnumerator Campaign(int choice)
        {
            yield return SceneManager.LoadSceneAsync(ScenePath, LoadSceneMode.Single);
            yield return null;
            bootstrap = Object.FindAnyObjectByType<Day1Bootstrap>();
            Assert.That(bootstrap, Is.Not.Null);
            if (File.Exists(sharedLegacy)) openingSave = File.ReadAllBytes(sharedLegacy);
            SetField("saveFileName", Path.GetFileName(ownLegacy));
            SetField("legacySavePath", ownLegacy);
            SetField("campaignSavePath", ownCampaign);
            SetField("saveStore", new JsonDay1SaveStore(ownLegacy,
                bootstrap.Content.saveSchemaVersion, ownCampaign));
            var view = bootstrap.View;
            view.NewGameButton.onClick.Invoke();
            yield return null;
            if (bootstrap.Content.narrative != null)
            {
                yield return NarrativeCampaign(choice);
                yield break;
            }
            var customers = new[] { "suyo", "eri", "tomori", "sakiko" };
            var firstIds = new[] { "preserve_variants", "keep_without_signing", "separate_fact_inference", "triangulate_evidence" };
            var secondIds = new[] { "ask_witnesses", "wait_under_lamp", "ask_for_consent", "harm_before_control" };
            for (var day = 1; day <= 4; day++)
            {
                Assert.That(bootstrap.Flow.Snapshot.Day, Is.EqualTo(day));
                Assert.That(bootstrap.Content.customer.id, Is.EqualTo(customers[day - 1]));
                yield return Capture("day" + day + "-opening");
                AdvanceWhile("Intro", 30);
                AssertPhase("Ready");
                view.ObserveButton.onClick.Invoke();
                AssertPhase("Observation");
                Assert.That(view.EvidenceArt.GetComponent<Image>().sprite, Is.Not.Null);
                yield return Capture("day" + day + "-evidence");
                view.AdvanceButton.onClick.Invoke();
                view.ConversationButton.onClick.Invoke();
                var guard = 0;
                while (!view.ChoicesPanel.activeSelf)
                {
                    Assert.That(++guard, Is.LessThan(15));
                    view.AdvanceButton.onClick.Invoke();
                }
                view.ChoiceButtons[choice].onClick.Invoke();
                AssertPhase("Ready");
                Assert.That(bootstrap.Flow.Snapshot.ConversationChoiceId,
                    Is.EqualTo((choice == 0 ? firstIds : secondIds)[day - 1]));
                view.BrewButton.onClick.Invoke();
                Click("BrewConfirm");
                AssertPhase("Feedback");
                yield return Capture("day" + day + "-feedback");
                Click("ContinueButton");
                if (day == 4)
                {
                    AssertPhase("PostTeaChoice");
                    Assert.That(view.ChoicesPanel.activeSelf, Is.True);
                    yield return Capture("day4-post-tea-choice");
                    view.ChoiceButtons[choice].onClick.Invoke();
                    AssertPhase("IdentityReveal");
                    Assert.That(bootstrap.Flow.Snapshot.Flags.sakiko_stance,
                        Is.EqualTo(choice == 0 ? "not_yet" : "trying"));
                    yield return Capture("day4-identity-response");
                    var beats = AdvanceWhile("IdentityReveal", 10);
                    Assert.That(beats, Is.EqualTo(4));
                }
                AssertPhase("Departure");
                var departures = AdvanceWhile("Departure", 15);
                if (day == 4) Assert.That(departures, Is.EqualTo(5));
                AssertPhase("DayComplete");
                view.AdvanceButton.onClick.Invoke();
                AssertPhase("Backroom");
                view.JournalInput.text = "第" + day + "夜的选择已记录。";
                view.SaveJournalButton.onClick.Invoke();
                AssertPhase("SliceComplete");
                yield return Capture("day" + day + "-complete");
                if (day < 4)
                {
                    Assert.That(view.GateRowObject.activeSelf, Is.True);
                    Assert.That(view.GateButton.interactable, Is.True);
                    view.GateButton.onClick.Invoke();
                    yield return null;
                    Assert.That(bootstrap.Flow.Snapshot.CompletedNights.Count, Is.EqualTo(day));
                    AssertPhase("Intro");
                    Assert.That(File.Exists(ownCampaign), Is.True);
                }
            }
            Assert.That(bootstrap.Flow.Snapshot.Flags.letter_status,
                Is.EqualTo(choice == 0 ? "kept" : "waiting"));
            Assert.That(bootstrap.Flow.Snapshot.CompletedNights.Count, Is.EqualTo(3));
            Assert.That(view.GateRowObject.activeSelf, Is.False);
            var text = string.Join("\n", Array.ConvertAll(view.GetComponentsInChildren<Text>(), item => item.text));
            Assert.That(text, Does.Contain("这一夜的记录到这里。"));
            Debug.Log("FourNightCampaign evidence: " + shots + " | choices=" + choice);
        }

        private IEnumerator NarrativeCampaign(int choice)
        {
            var view = bootstrap.View;
            yield return Day1Walkthrough.WaitSettled(view);
            for (var day = 1; day <= 4; day++)
            {
                Assert.That(bootstrap.Flow.Snapshot.Day, Is.EqualTo(day));
                yield return ReadNarrative(choice);
                AssertPhase("Ready");
                yield return Day1Walkthrough.WaitSettled(view);
                view.ObserveButton.onClick.Invoke(); yield return ReadNarrative(choice);
                yield return Day1Walkthrough.WaitSettled(view);
                view.ConversationButton.onClick.Invoke(); yield return ReadNarrative(choice);
                yield return Day1Walkthrough.WaitSettled(view);
                view.BrewButton.onClick.Invoke(); yield return ReadNarrative(choice);
                AssertPhase("Brewing");
                if (view.TeaWorkspacePanel != null &&
                    view.TeaWorkspacePanel.activeInHierarchy &&
                    view.PreparationCup != null)
                {
                    yield return Day1Walkthrough.To(view, bootstrap, Day1Phase.Feedback, new System.Collections.Generic.List<string>());
                }
                else
                {
                    Click("BrewConfirm");
                    var reviewConfirm = view.transform.Find("BrewReviewPanel/ConfirmButton");
                    if (reviewConfirm != null && reviewConfirm.gameObject.activeInHierarchy)
                    {
                        reviewConfirm.GetComponent<Button>().onClick.Invoke();
                    }
                }
                AssertPhase("Feedback");
                yield return Day1Walkthrough.WaitSettled(view);
                var continueButton = Day1Walkthrough.FeedbackContinueButton(view);
                if (continueButton != null) continueButton.onClick.Invoke();
                else Click("ContinueButton");
                yield return ReadNarrative(choice);
                AssertPhase("DayComplete");
                yield return Day1Walkthrough.WaitSettled(view);
                view.AdvanceButton.onClick.Invoke(); yield return ReadNarrative(choice);
                AssertPhase("Backroom");
                yield return Day1Walkthrough.ConcludeNightFromBackroom(view, bootstrap, "第" + day + "日的已读记录。");
                AssertPhase("SliceComplete");
                if (day < 4)
                {
                    yield return Day1Walkthrough.WaitSettled(view);
                    if (UnityEngine.EventSystems.EventSystem.current != null)
                        UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(null);
                    view.BackroomNextButton.onClick.Invoke(); yield return Day1Walkthrough.WaitSettled(view);
                    Assert.That(bootstrap.Flow.Snapshot.CompletedNights.Count, Is.EqualTo(day));
                    Assert.That(File.Exists(ownCampaign), Is.True);
                }
            }
            var expectedEnding = CampaignFinale.ResolveEnding(bootstrap.Flow.Snapshot);
            var expectedOutcome = CampaignFinale.Outcome(bootstrap.Flow.Snapshot);
            yield return Day1Walkthrough.WaitSettled(view);
            if (UnityEngine.EventSystems.EventSystem.current != null)
                UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(null);
            view.BackroomNextButton.onClick.Invoke(); AssertPhase("Narrative");
            Assert.That(bootstrap.Flow.Snapshot.narrativeCursor.sequenceId, Is.EqualTo(CampaignFinale.CommonSequence(bootstrap.Flow.Snapshot)));
            Assert.That(bootstrap.Flow.Snapshot.endingChoice, Is.Null.Or.Empty);
            yield return Capture("epilogue-before-direction");
            yield return ReadNarrative(choice);
            AssertPhase("CampaignComplete");
            Assert.That(bootstrap.Flow.Snapshot.epilogueCompleted, Is.True);
            Assert.That(bootstrap.Flow.Snapshot.endingChoice, Is.EqualTo(expectedEnding));
            Assert.That(bootstrap.Flow.Snapshot.tomoriOutcome, Is.EqualTo(expectedOutcome));
            Assert.That(bootstrap.Flow.Snapshot.Flags.letter_status, Is.EqualTo(choice == 0 ? "kept" : "waiting"));
            Assert.That(bootstrap.Flow.Snapshot.Flags.sakiko_stance, Is.EqualTo(choice == 0 ? "not_yet" : "trying"));
            yield return Capture("campaign-complete");
            var json = File.ReadAllText(ownCampaign);
            Assert.That(JsonUtility.FromJson<Day1Snapshot>(json).Phase, Is.EqualTo(Day1Phase.CampaignComplete));
        }

        private IEnumerator ReadNarrative(int choice)
        {
            var count = 0;
            while (bootstrap.Flow.Snapshot.Phase == Day1Phase.Narrative)
            {
                Assert.That(++count, Is.LessThan(1500));
                yield return Day1Walkthrough.WaitSettled(bootstrap.View);
                if (bootstrap.Flow.Snapshot.Phase != Day1Phase.Narrative) yield break;
                if (bootstrap.Cinematics != null && bootstrap.Cinematics.IsBlocking)
                {
                    Click(bootstrap.Cinematics.IsPlayingVideo ? "CinematicSkip" : "CinematicContinue");
                    continue;
                }
                var node = NarrativeSequencePlayer.Current(bootstrap.Content, bootstrap.Flow.Snapshot);
                Assert.That(node, Is.Not.Null);
                if (!capturedMemory && node.speakerId == "anon" && bootstrap.Flow.Snapshot.Day == 1)
                {
                    capturedMemory = true;
                    var required = bootstrap.Content.narrative.sequences.SelectMany(x => x.nodes)
                        .SelectMany(x => x.text).Where(x => x >= 0x4e00 && x <= 0x9fff).Distinct().ToArray();
                    var font = bootstrap.View.DialogueText.font;
                    Assert.That(required.Where(c => !font.HasCharacter(c)).ToArray(), Is.Empty,
                        "The deployed dialogue font must cover the new screenplay's Chinese characters.");
                    yield return Capture("first-day-anon-memory");
                }
                if (node.kind == "choice") bootstrap.View.ChoiceButtons[choice].onClick.Invoke();
                else bootstrap.View.AdvanceButton.onClick.Invoke();
                if (count % 15 == 0) yield return null;
            }
        }

        private int AdvanceWhile(string phase, int limit)
        {
            var count = 0;
            while (bootstrap.Flow.Snapshot.Phase.ToString() == phase)
            {
                Assert.That(++count, Is.LessThan(limit), phase + " did not advance");
                bootstrap.View.AdvanceButton.onClick.Invoke();
            }
            return count;
        }

        private void AssertPhase(string expected)
        {
            Assert.That(bootstrap.Flow.Snapshot.Phase.ToString(), Is.EqualTo(expected));
        }

        private static void Click(string name)
        {
            var target = GameObject.Find(name);
            Assert.That(target, Is.Not.Null, name);
            var button = target.GetComponent<Button>();
            Assert.That(button.interactable, Is.True, name);
            button.onClick.Invoke();
        }

        private void SetField(string name, object value)
        {
            var field = typeof(Day1Bootstrap).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, name);
            field.SetValue(bootstrap, value);
        }

        private IEnumerator Capture(string name)
        {
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null)
            {
                Debug.Log("FourNightCampaign: image capture is unavailable with -nographics; state and button assertions still run.");
                yield break;
            }
            yield return null;
            var camera = Camera.main;
            var canvas = bootstrap.View.GetComponentInParent<Canvas>();
            Assert.That(camera, Is.Not.Null);
            var previousMode = canvas.renderMode;
            var previousCamera = canvas.worldCamera;
            var previousPlane = canvas.planeDistance;
            var previousOrder = canvas.sortingOrder;
            var previousTarget = camera.targetTexture;
            var previousActive = RenderTexture.active;
            var target = new RenderTexture(1920, 1080, 24);
            var pixels = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
            try
            {
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                canvas.planeDistance = 5;
                canvas.sortingOrder = short.MaxValue;
                using (Day1CaptureFidelity.Pin(canvas))
                {
                    Canvas.ForceUpdateCanvases();
                    camera.targetTexture = target;
                    camera.Render();
                    RenderTexture.active = target;
                    pixels.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
                    pixels.Apply();
                    Directory.CreateDirectory(shots);
                    var path = Path.Combine(shots, name + ".png");
                    Assert.That(File.Exists(path), Is.False);
                    File.WriteAllBytes(path, pixels.EncodeToPNG());
                    Debug.Log("FourNightCampaign capture " + path + " | 1920x1080 | " +
                        bootstrap.Flow.Snapshot.Phase);
                }
            }
            finally
            {
                camera.targetTexture = previousTarget;
                RenderTexture.active = previousActive;
                canvas.renderMode = previousMode;
                canvas.worldCamera = previousCamera;
                canvas.planeDistance = previousPlane;
                canvas.sortingOrder = previousOrder;
                Object.Destroy(target);
                Object.Destroy(pixels);
            }
        }
    }
}
