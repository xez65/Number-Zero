#if UNITY_EDITOR
using System.Collections;
using System.Linq;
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
    public sealed class FourOutcomePresentationTests
    {
        [UnityTest, Timeout(240000)]
        public IEnumerator FourEpiloguesHaveDistinctDialogueCastAndFinalSummaries()
        {
            yield return SceneManager.LoadSceneAsync("Assets/NeonTeahouse/Scenes/Day1VerticalSlice.unity"); yield return null;
            var boot = Object.FindAnyObjectByType<Day1Bootstrap>();
            boot.View.NewGameButton.onClick.Invoke(); yield return null;
            while (boot.View.ScreenTransitionBlocked || boot.Cinematics != null && boot.Cinematics.IsBlocking)
            {
                if (boot.Cinematics != null && boot.Cinematics.IsBlocking)
                    boot.View.GetComponentsInChildren<Button>(true).Single(x => x.name == (boot.Cinematics.IsPlayingVideo ? "CinematicSkip" : "CinematicContinue")).onClick.Invoke();
                yield return null;
            }
            boot.Cinematics.ResetSession();
            var stage = Object.FindAnyObjectByType<CharacterStagePresenter>();
            var backgrounds = Object.FindAnyObjectByType<NarrativeBackgroundPresenter>();
            var content = NeonTeahouse.Content.Day1ContentLoader.Load(System.IO.File.ReadAllText("Assets/NeonTeahouse/Data/day4.json"),
                NeonTeahouse.Content.DayContentShape.ForDay(4));
            boot.Content.narrative.Attach(content, 4);
            var selectors = new[] { new[] { "partner", "016" }, new[] { "sheltered", "029" },
                new[] { "fox", "027" }, new[] { "ashes", "013" } };
            foreach (var entry in selectors)
            {
                var outcome = entry[0];
                var state = boot.Flow.Snapshot;
                state.day = 4; state.finaleFlowVersion = 3;
                state.memoryProgress = outcome == "partner" || outcome == "fox" ? 97 : 41;
                state.empathy = outcome == "partner" || outcome == "sheltered" ? 85 : 20;
                state.obsession = 40; state.tomoriOutcome = CampaignFinale.Outcome(state);
                Assert.That(state.tomoriOutcome, Is.EqualTo(outcome));
                state.phase = Day1Phase.Narrative;
                state.narrativeCursor = new NarrativeCursor { sequenceId = "epilogue." + outcome,
                    nodeId = "epilogue." + outcome + "." + entry[1], returnPhase = Day1Phase.CampaignComplete };
                var node = NarrativeSequencePlayer.Current(content, state);
                Assert.That(node, Is.Not.Null);
                boot.View.Render(state, content); stage.Refresh(state, content, boot.View, null, true); backgrounds.Refresh(content, state);
                yield return new WaitForSeconds(.25f);
                Assert.That(boot.View.DialogueText.text, Is.EqualTo(NarrativePresentation.Body(node.speaker, node.text)));
                if (outcome == "fox" || outcome == "ashes")
                    Assert.That(stage.VisibleCharacterIds, Does.Not.Contain("tomori"), "Unreturned/dead Tomori cannot stand in the present-day scene.");
                var shown = boot.View.GetComponentsInChildren<Text>().Where(t => t.enabled && t.color.a > 0);
                Assert.That(shown.Any(t => t.text.Contains("回忆度 ") || t.text.Contains("共情度 ") || t.text.Contains("执念值 ")), Is.False);
                yield return FrameworkPresentationTests.Capture(boot.View, "epilogue-" + outcome);
                foreach (var obsession in new[] { 10, 40, 80 })
                {
                    state.obsession = obsession; state.phase = Day1Phase.CampaignComplete; state.narrativeCursor = null;
                    state.epilogueCompleted = true; state.endingChoice = CampaignFinale.ResolveEnding(state);
                    boot.View.Render(state, content); stage.Suspend(); backgrounds.Refresh(content, state); yield return null;
                    if (boot.View.FormalSummaryPage != null && boot.View.FormalSummaryPage.gameObject.activeInHierarchy)
                    {
                        Assert.That(boot.View.FormalSummaryPage.outcome.text, Does.Contain(CampaignFinale.OutcomeSummary(outcome)));
                        Assert.That(boot.View.FormalSummaryPage.obsession.text, Does.Contain(obsession + " / 100"));
                        Assert.That(boot.View.FormalSummaryPage.menu.gameObject.activeInHierarchy, Is.True);
                    }
                    else
                    {
                        Assert.That(boot.View.DialogueText.text, Does.Contain(CampaignFinale.OutcomeSummary(outcome)));
                        Assert.That(boot.View.DialogueText.text, Does.Contain("执念值 " + obsession));
                    }
                    Assert.That(boot.View.ChoiceButtons.Any(b => b.gameObject.activeInHierarchy), Is.False);
                    if (obsession == 40) yield return FrameworkPresentationTests.Capture(boot.View, "summary-" + outcome);
                }
            }
        }
    }
}
#endif
