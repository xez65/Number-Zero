#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using NeonTeahouse.Content;
using NeonTeahouse.Flow;
using NeonTeahouse.Save;
using NeonTeahouse.Tea;
using NeonTeahouse.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace NeonTeahouse.Tests
{
    // Graphics-required acceptance of the shipped scene. Evidence belongs outside Assets.
    [Timeout(600000)] // Cold scene restoration plus hundreds of GPU captures can exceed Unity's 3-minute default.
    public sealed class FourDayVisualAcceptanceTests
    {
        [Serializable] private sealed class Shot
        {
            public string file, grade, phase, sequence, node, title, context, guest, reason, background;
            public string[] visible;
            public int day, width = 1920, height = 1080;
        }
        [Serializable] private sealed class Ledger
        {
            public string graphics, device, grade;
            public int checkedNodes;
            public string[] issues;
            public Shot[] shots;
        }
        private Day1Bootstrap bootstrap;
        private string directory, grade;
        private TeaCatalog catalog;
        private readonly List<Shot> shots = new List<Shot>();
        private readonly List<string> issues = new List<string>();
        private readonly HashSet<string> scenes = new HashSet<string>();
        private int checkedNodes;
        private static readonly BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        private Day1View View => bootstrap.View;
        private Day1Snapshot State => bootstrap.Flow.Snapshot;

        [UnityTest] public IEnumerator A_FourDaysAndAutomaticEnding() => Campaign("A", 0);
        [UnityTest] public IEnumerator B_FourDaysAndAutomaticEnding() => Campaign("B", 0);
        [UnityTest] public IEnumerator C_FourDaysAndOtherChoices() => Campaign("C", 1);

        [UnityTearDown] public IEnumerator TearDown()
        {
            if (directory != null)
                File.WriteAllText(Path.Combine(directory, "ledger.json"), JsonUtility.ToJson(new Ledger {
                    grade = grade, graphics = SystemInfo.graphicsDeviceType.ToString(), device = SystemInfo.graphicsDeviceName,
                    checkedNodes = checkedNodes, issues = issues.ToArray(), shots = shots.ToArray() }, true));
            if (bootstrap != null)
            {
                var scene = bootstrap.gameObject.scene;
                if (scene.IsValid() && scene.isLoaded) yield return SceneManager.UnloadSceneAsync(scene);
            }
            bootstrap = null;
        }

        private IEnumerator Campaign(string requestedGrade, int choice)
        {
            Assert.That(SystemInfo.graphicsDeviceType, Is.Not.EqualTo(UnityEngine.Rendering.GraphicsDeviceType.Null),
                "Visual acceptance requires graphics; do not use -nographics.");
            var evidence = Environment.GetEnvironmentVariable("DAY1_EVIDENCE_DIR");
            Assert.That(Path.IsPathRooted(evidence ?? "") && Directory.Exists(evidence), Is.True);
            var saveDirectory = Day1SaveSlots.ResolveDirectory(Application.persistentDataPath, Environment.GetCommandLineArgs());
            Assert.That(Path.GetFullPath(saveDirectory).StartsWith(Path.GetFullPath(evidence) + Path.DirectorySeparatorChar,
                StringComparison.OrdinalIgnoreCase), Is.True, "Use an isolated save directory inside the evidence directory.");
            grade = requestedGrade; shots.Clear(); issues.Clear(); scenes.Clear(); checkedNodes = 0;
            directory = Path.Combine(evidence, "grade-" + grade);
            Directory.CreateDirectory(directory);
            Application.runInBackground = true;
            catalog = TeaCatalog.Load(File.ReadAllText("Assets/NeonTeahouse/Data/tea.json"));
            yield return SceneManager.LoadSceneAsync("Assets/NeonTeahouse/Scenes/Day1VerticalSlice.unity");
            yield return null;
            bootstrap = Object.FindAnyObjectByType<Day1Bootstrap>();
            Assert.That(bootstrap, Is.Not.Null);
            yield return Capture("startup-menu");
            View.NewGameButton.onClick.Invoke();
            yield return WaitForTransitions();
            Send(Day1Command.UpdateSettings(false, true, .7f, PresenterMode.CubismPrimary));
            for (var day = 1; day <= 4; day++)
            {
                Assert.That(State.Day, Is.EqualTo(day));
                yield return Read(choice);
                yield return WaitForTransitions();
                View.ObserveButton.onClick.Invoke(); yield return Read(choice);
                yield return WaitForTransitions();
                View.ConversationButton.onClick.Invoke(); yield return Read(choice);
                yield return WaitForTransitions();
                View.BrewButton.onClick.Invoke(); yield return Read(choice);
                yield return WaitForTransitions();
                Assert.That(State.Phase, Is.EqualTo(Day1Phase.Brewing));
                yield return Capture("brewing");
                Send(Day1Command.Brew(SelectTea()));
                Assert.That(State.Grade, Is.EqualTo(grade));
                yield return Capture("tea-feedback");
                yield return WaitForTransitions();
                var feedbackContinue = View.FormalServicePage != null &&
                    View.FormalServicePage.feedbackContinue != null &&
                    View.FormalServicePage.feedbackContinue.gameObject.activeInHierarchy
                    ? View.FormalServicePage.feedbackContinue
                    : GameObject.Find("ContinueButton")?.GetComponent<Button>();
                Assert.That(feedbackContinue != null && feedbackContinue.interactable, Is.True, "ContinueButton");
                feedbackContinue.onClick.Invoke();
                yield return Read(choice);
                yield return WaitForTransitions();
                Assert.That(State.Phase, Is.EqualTo(Day1Phase.DayComplete));
                View.AdvanceButton.onClick.Invoke(); yield return Read(choice);
                yield return WaitForTransitions();
                Assert.That(State.Phase, Is.EqualTo(Day1Phase.Backroom));
                Assert.That(View.BackroomHubVisible, Is.True);
                yield return Capture("backroom");
                View.BackroomJournalButton.onClick.Invoke(); yield return null;
                yield return WaitForTransitions();
                yield return Capture("journal");
                var journalLine = "图形验收，第" + day + "日，评级" + grade + "。";
                if (day < 4)
                {
                    yield return Day1Walkthrough.ConcludeNightFromBackroom(View, bootstrap, journalLine);
                    yield return WaitForTransitions();
                    Assert.That(State.Phase, Is.EqualTo(Day1Phase.SliceComplete));
                    Assert.That(View.BackroomNextButton != null && View.BackroomNextButton.interactable, Is.True, "BackroomNextButton");
                    View.BackroomNextButton.onClick.Invoke();
                    yield return null;
                    yield return WaitForTransitions();
                }
                else
                {
                    yield return Day1Walkthrough.ConcludeNightFromBackroom(View, bootstrap, journalLine);
                    yield return WaitForTransitions();
                    Assert.That(State.Phase, Is.EqualTo(Day1Phase.SliceComplete));
                    var endChoice = CampaignFinale.ResolveEnding(State);
                    var endOutcome = CampaignFinale.Outcome(State);
                    Assert.That(View.BackroomNextButton != null && View.BackroomNextButton.interactable, Is.True, "BackroomNextButton");
                    View.BackroomNextButton.onClick.Invoke();
                    yield return null;
                    yield return WaitForTransitions();
                    Assert.That(State.Phase, Is.EqualTo(Day1Phase.Narrative));
                    Assert.That(State.narrativeCursor.sequenceId, Is.EqualTo(CampaignFinale.CommonSequence(State)));
                    Assert.That(State.endingChoice, Is.Null.Or.Empty);
                    yield return Capture("epilogue-before-direction");
                    yield return Read(choice);
                    Assert.That(State.Phase, Is.EqualTo(Day1Phase.CampaignComplete));
                    Assert.That(State.epilogueCompleted, Is.True);
                    Assert.That(State.endingChoice, Is.EqualTo(endChoice));
                    Assert.That(State.tomoriOutcome, Is.EqualTo(endOutcome));
                    yield return Capture("complete-" + State.endingChoice);
                }
            }
            Assert.That(issues, Is.Empty, string.Join("\n", issues));
        }

        private IEnumerator WaitForTransitions()
        {
            var deadline = Time.realtimeSinceStartup + 10f;
            while (View != null && (View.ScreenTransitionBlocked || View.StageTransitionAwaitingBlack) &&
                Time.realtimeSinceStartup < deadline)
                yield return null;
        }

        private IEnumerator Read(int choice)
        {
            var count = 0;
            string lastVisitedNodeId = null;
            while (State.Phase == Day1Phase.Narrative)
            {
                Assert.That(++count, Is.LessThan(5000));
                yield return null;
                if (bootstrap.Cinematics != null && bootstrap.Cinematics.IsBlocking)
                {
                    Click(bootstrap.Cinematics.IsPlayingVideo ? "CinematicSkip" : "CinematicContinue");
                    continue;
                }
                if (View.ScreenTransitionBlocked || View.StageTransitionAwaitingBlack)
                {
                    yield return WaitForTransitions();
                    continue;
                }
                var node = NarrativeSequencePlayer.Current(bootstrap.Content, State);
                Assert.That(node, Is.Not.Null);
                if (lastVisitedNodeId != node.id)
                {
                    // Drain typewriter reveal on this node before verifying its settled background and captures.
                    var revealGuard = 0;
                    while (State.Phase == Day1Phase.Narrative &&
                        NarrativeSequencePlayer.Current(bootstrap.Content, State)?.id == node.id &&
                        node.kind != "choice" &&
                        View.DialogueText.text != NarrativePresentation.Body(node.speaker, node.text) &&
                        ++revealGuard < 40)
                    {
                        if (View.AdvanceButton.gameObject.activeInHierarchy && View.AdvanceButton.interactable)
                            View.AdvanceButton.onClick.Invoke();
                        yield return null;
                    }
                    yield return WaitForTransitions();
                    yield return null; // Observe the real UI after its settled frame update.
                    node = NarrativeSequencePlayer.Current(bootstrap.Content, State);
                    if (node == null || State.Phase != Day1Phase.Narrative) break;
                    lastVisitedNodeId = node.id;
                    checkedNodes++;
                    var activeDialogueText = View.FormalServiceActive && node.kind == "choice" &&
                        View.FormalServicePage?.choicePrompt != null
                        ? View.FormalServicePage.choicePrompt
                        : View.DialogueText;
                    activeDialogueText.GetComponentInParent<NeonTeahouse.UI.Production.FormalScrollableText>()?.Refresh();
                    Canvas.ForceUpdateCanvases();
                    var dialogueScroll = activeDialogueText.GetComponentInParent<ScrollRect>();
                    var availableDialogueHeight = dialogueScroll != null
                        ? dialogueScroll.content.rect.height
                        : activeDialogueText.rectTransform.rect.height;
                    if (activeDialogueText.preferredHeight > availableDialogueHeight + 2)
                        issues.Add("Clipped dialogue: " + node.id + " preferred=" + activeDialogueText.preferredHeight +
                            " available=" + availableDialogueHeight);
                    if (View.DialogueProgressText != null && View.DialogueProgressText.gameObject.activeInHierarchy &&
                        View.DialogueProgressText.preferredWidth > View.DialogueProgressText.rectTransform.rect.width + 2)
                        issues.Add("Clipped dialogue status: " + node.id);
                    var background = Object.FindAnyObjectByType<NarrativeBackgroundPresenter>();
                    Assert.That(background, Is.Not.Null);
                    var resolved = NarrativeBackgroundPresenter.ResolveId(node.context, State.narrativeCursor.sequenceId);
                    if (!string.IsNullOrEmpty(resolved) && node.text != null)
                        Assert.That(background.CurrentBackgroundId, Is.Not.Null.And.Not.Empty, node.id);
                    var key = State.narrativeCursor.sequenceId + "|" + node.title + "|" + node.context + "|" + node.guestId + "|" + node.grades;
                    bool longest = node.kind == "line" && node == bootstrap.Content.narrative.Find(State.narrativeCursor.sequenceId).nodes
                        .Where(n => n.kind == "line" && n.title == node.title && n.context == node.context &&
                            n.guestId == node.guestId && n.grades == node.grades && NarrativeSequencePlayer.IsVisible(n, State))
                        .OrderByDescending(n => n.text.Length).FirstOrDefault();
                    if (scenes.Add(key) || longest || node.kind == "choice") yield return Capture(node.kind == "choice" ? "choice" : "scene");
                }
                if (node.kind == "choice")
                {
                    View.ChoiceButtons[choice].onClick.Invoke();
                    yield return new WaitForSeconds(.18f);
                    yield return Capture("choice-reaction");
                }
                else if (View.AdvanceButton.gameObject.activeInHierarchy && View.AdvanceButton.interactable)
                {
                    View.AdvanceButton.onClick.Invoke();
                }
            }
        }

        private TeaSelection SelectTea()
        {
            var profile = bootstrap.Content.teaProfile;
            var ideal = profile.ideal;
            if (grade == "A") return new TeaSelection(ideal.@base, ideal.addon, ideal.temperature[0], ideal.steep[0]);
            foreach (var b in new[] { "white", "black", "oolong", "longjing" })
            foreach (var a in new[] { "osmanthus", "honey", "aged_peel", "mint" })
            foreach (var temperature in new[] { 70, 75, 80, 85, 90, 95 })
            foreach (var seconds in new[] { 30, 45, 60, 75, 90 })
            {
                var tea = new TeaSelection(b, a, temperature, seconds);
                if (TeaEvaluator.Evaluate(catalog, profile, tea).Grade == grade) return tea;
            }
            throw new Exception("No tea for grade " + grade);
        }

        private void Send(Day1Command command) => typeof(Day1Bootstrap).GetMethod("OnCommandRequested", Private)
            .Invoke(bootstrap, new object[] { command });

        private static void Click(string name)
        {
            var button = GameObject.Find(name)?.GetComponent<Button>();
            Assert.That(button != null && button.interactable, Is.True, name);
            button.onClick.Invoke();
        }

        private IEnumerator Capture(string reason)
        {
            if (!View.MenuVisible && State.Phase == Day1Phase.Narrative)
            {
                var node = NarrativeSequencePlayer.Current(bootstrap.Content, State);
                var hideTakiInService = bootstrap.CharacterStage.NativePixelCharacters &&
                    View.ServiceWorkspaceVisible &&
                    !string.IsNullOrWhiteSpace(bootstrap.Content.customer?.id);
                string[] expected;
                if (hideTakiInService)
                {
                    expected = string.IsNullOrEmpty(node?.guestId)
                        ? Array.Empty<string>()
                        : new[] { node.guestId };
                }
                else
                {
                    expected = string.IsNullOrEmpty(node?.guestId) ? new[] { "taki" } : new[] { "taki", node.guestId };
                }
                var deadline = Time.realtimeSinceStartup + 8;
                while (!bootstrap.CharacterStage.VisibleCharacterIds.OrderBy(x => x).SequenceEqual(expected.OrderBy(x => x)) &&
                    Time.realtimeSinceStartup < deadline) yield return null;
                if (!bootstrap.CharacterStage.VisibleCharacterIds.OrderBy(x => x).SequenceEqual(expected.OrderBy(x => x)))
                    issues.Add("Wrong visible characters: " + node?.id + " expected " + string.Join(",", expected) +
                        " actual " + string.Join(",", bootstrap.CharacterStage.VisibleCharacterIds));
            }
            yield return new WaitForSeconds(.12f);
            var camera = Camera.main;
            var canvas = View.GetComponentInParent<Canvas>();
            Assert.That(camera, Is.Not.Null);
            var mode = canvas.renderMode; var cam = canvas.worldCamera; var plane = canvas.planeDistance;
            var oldTarget = camera.targetTexture; var oldActive = RenderTexture.active;
            var target = new RenderTexture(1920, 1080, 24);
            var texture = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
            try
            {
                canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = camera; canvas.planeDistance = 5;
                using (Day1CaptureFidelity.Pin(canvas))
                {
                    camera.targetTexture = target; Canvas.ForceUpdateCanvases(); camera.Render();
                    RenderTexture.active = target; texture.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0); texture.Apply();
                    var node = NarrativeSequencePlayer.Current(bootstrap.Content, State);
                    var filename = shots.Count.ToString("D4") + "-" + reason + ".png";
                    File.WriteAllBytes(Path.Combine(directory, filename), texture.EncodeToPNG());
                    shots.Add(new Shot { file = filename, grade = grade, day = State.Day, phase = State.Phase.ToString(),
                        sequence = State.narrativeCursor?.sequenceId, node = node?.id, title = node?.title,
                        context = node?.context, guest = node?.guestId, reason = reason,
                        background = Object.FindAnyObjectByType<NarrativeBackgroundPresenter>()?.CurrentBackgroundId,
                        visible = bootstrap.CharacterStage.VisibleCharacterIds.ToArray() });
                }
            }
            finally
            {
                camera.targetTexture = oldTarget; RenderTexture.active = oldActive;
                canvas.renderMode = mode; canvas.worldCamera = cam; canvas.planeDistance = plane;
                target.Release(); Object.Destroy(target); Object.Destroy(texture);
            }
        }
    }
}
#endif
