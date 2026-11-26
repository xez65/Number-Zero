// Shared PlayMode walkthrough driver, introduced in Stage 8 because two of its three suites
// (row F2's focus-on-every-phase and row F3's announcement-on-feedback) need the same trip from
// the boot menu to a mid-day phase, and a third copy of Day1VisualVerificationTests' inline
// sequence would be a fourth place for the walkthrough to drift out of date.
//
// The press order is the one Day1VisualVerificationTests.cs:159-244 proved reaches every phase of
// this build: 开始新游戏, then 继续 through the opening beats, 观察, 交谈, the first choice to lock
// a response, 泡茶, a steep anchor, 确认泡茶.
//
// Rewritten once after the Stage 8 red round (playmode-redr2-2.xml), which exposed two real defects
// in the first version. Both are recorded here because they are facts about this build, not about
// the driver's author:
//
//   * 泡茶 was gated on `phase == Conversation`. That state is unreachable: Day1View.Render sets
//     actionPanel active only while the phase is Ready, so BrewButton is never in the hierarchy at
//     Conversation, and the flow comes back to Ready after the locked response. The driver therefore
//     had no branch that could leave Ready once 观察/交谈 were spent, and stalled.
//   * The phase now read after a press was the phase before it. Day1Bootstrap applies the command
//     and renders later in the same frame, so `Snapshot.Phase` read immediately after
//     `onClick.Invoke()` lags one frame behind. The trail this produced - nine "Intro -> Intro"
//     entries for nine one-line presses - looked like every other press was being dropped. It is not
//     (Day1Flow.cs:128-147 is a plain counter with no timing gate); the reading was just stale, so
//     the trail is now appended after the yield instead of before it.
//
// Both guards and the branch order follow the view's own truth: Day1View.Render (observeButton/conversationButton/brewButton interactable guards) already encodes
// which action is legal in which phase (观察 needs !Observed, 交谈 needs !ConversationResolved, 泡茶
// needs both flags set), so the driver asks `IsInteractable()` instead of keeping its own model.
//
// Two rules this driver keeps, both learned the hard way in earlier stages:
//
//   * it yields a frame after every press, because the render that follows a press is what makes
//     the view's state (interactable flags, which panel is up) correct;
//   * it cannot spin: the step cap turns an unreachable phase into a failure that carries the
//     phase trail, rather than a batchmode run that hangs and has to be killed from outside.
using System.Collections;
using System.Collections.Generic;
using NeonTeahouse.Flow;
using NeonTeahouse.Tea;
using NeonTeahouse.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace NeonTeahouse.Tests
{
    internal static class Day1Walkthrough
    {
        internal static Button FeedbackContinueButton(Day1View view)
        {
            if (view != null && view.FormalServiceActive && view.FormalServicePage != null && view.FormalServicePage.feedbackContinue != null)
            {
                return view.FormalServicePage.feedbackContinue;
            }

            var found = GameObject.Find("ContinueButton");
            return found != null ? found.GetComponent<Button>() : null;
        }

        internal static IEnumerator SkipBlockingCinematics(Day1View view, Day1Bootstrap bootstrap)
        {
            yield return WaitSettled(view);
            var guard = 0;
            while (bootstrap != null && bootstrap.Cinematics != null && bootstrap.Cinematics.IsBlocking && guard++ < 60)
            {
                var cinName = bootstrap.Cinematics.IsPlayingVideo ? "CinematicSkip" : "CinematicContinue";
                var cinObj = GameObject.Find(cinName) ?? GameObject.Find("CinematicSkip") ?? GameObject.Find("CinematicContinue");
                var cinButton = cinObj != null ? cinObj.GetComponent<Button>() : null;
                if (cinButton != null && cinButton.IsInteractable())
                {
                    cinButton.onClick.Invoke();
                }

                yield return WaitSettled(view);
            }
        }

        internal static IEnumerator ConcludeNightFromBackroom(
            Day1View view,
            Day1Bootstrap bootstrap,
            string journalLine)
        {
            yield return WaitSettled(view);
            if (view.BackroomHubVisible && view.BackroomJournalButton != null)
            {
                view.BackroomJournalButton.onClick.Invoke();
                yield return WaitSettled(view);
            }

            if (view.JournalInput != null)
            {
                view.JournalInput.text = journalLine;
            }

            if (view.HasJournalDraftSession)
            {
                if (view.SaveJournalButton != null && view.SaveJournalButton.IsInteractable())
                {
                    view.SaveJournalButton.onClick.Invoke();
                    yield return WaitSettled(view);
                }

                var ret = GameObject.Find("ReturnToBackroom")?.GetComponent<Button>();
                if (ret != null && ret.gameObject.activeInHierarchy && ret.IsInteractable())
                {
                    ret.onClick.Invoke();
                    yield return WaitSettled(view);
                }

                if (EventSystem.current != null)
                {
                    EventSystem.current.SetSelectedGameObject(null);
                }

                if (view.BackroomNextButton != null && view.BackroomNextButton.IsInteractable())
                {
                    view.BackroomNextButton.onClick.Invoke();
                    yield return WaitSettled(view);
                }
            }
            else if (view.SaveJournalButton != null)
            {
                view.SaveJournalButton.onClick.Invoke();
                yield return WaitSettled(view);
            }

            yield return To(view, bootstrap, Day1Phase.SliceComplete, new List<string>());
            yield return WaitSettled(view);
        }

        internal static IEnumerator WaitSettled(Day1View view, float maxSeconds = 5f)
        {
            yield return null;
            if (view == null)
            {
                yield break;
            }

            var deadline = Time.realtimeSinceStartup + maxSeconds;
            while (view != null &&
                   (view.ScreenTransitionBlocked || view.StageTransitionAwaitingBlack) &&
                   Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }
        }

        /// <summary>
        /// Presses forward until the flow reaches or passes <paramref name="target"/>, appending
        /// each transition it lands in to <paramref name="trail"/> so a caller's report file shows
        /// the route the reading came from.
        /// </summary>
        internal static IEnumerator To(
            Day1View view,
            Day1Bootstrap bootstrap,
            Day1Phase target,
            IList<string> trail)
        {
            if (view.MenuVisible)
            {
                yield return WaitSettled(view);
                view.NewGameButton.onClick.Invoke();
                yield return WaitSettled(view);
            }

            var from = bootstrap.Flow.Snapshot.Phase;
            trail.Add("menu -> " + from);

            var steps = 0;
            while (from != target && (from == Day1Phase.Narrative || from < target))
            {
                Assert.That(
                    ++steps,
                    Is.LessThan(800),
                    "the walkthrough could not reach " + target + "; trail: " +
                    string.Join(" -> ", trail));

                yield return WaitSettled(view);
                from = bootstrap.Flow.Snapshot.Phase;
                if (from == target || (from != Day1Phase.Narrative && from >= target))
                {
                    break;
                }

                var acted = false;

                if (bootstrap.Cinematics != null && bootstrap.Cinematics.IsBlocking)
                {
                    var cinName = bootstrap.Cinematics.IsPlayingVideo ? "CinematicSkip" : "CinematicContinue";
                    var cinObj = GameObject.Find(cinName) ?? GameObject.Find("CinematicSkip") ?? GameObject.Find("CinematicContinue");
                    if (cinObj != null)
                    {
                        var cinButton = cinObj.GetComponent<Button>();
                        if (cinButton != null && cinButton.IsInteractable())
                        {
                            cinButton.onClick.Invoke();
                            acted = true;
                        }
                    }

                    if (!acted)
                    {
                        yield return null;
                        from = bootstrap.Flow.Snapshot.Phase;
                        continue;
                    }
                }
                else if ((from == Day1Phase.Narrative || from == Day1Phase.Conversation) &&
                    view.ChoicesPanel != null &&
                    view.ChoicesPanel.activeSelf)
                {
                    Button chosen = null;
                    if (view.ChoiceButtons != null)
                    {
                        foreach (var btn in view.ChoiceButtons)
                        {
                            if (btn != null && btn.gameObject.activeInHierarchy && btn.IsInteractable())
                            {
                                chosen = btn;
                                break;
                            }
                        }
                    }

                    if (chosen != null)
                    {
                        chosen.onClick.Invoke();
                        acted = true;
                    }
                }
                else if (from == Day1Phase.Brewing)
                {
                    if (view.TeaWorkspacePanel != null &&
                        view.TeaWorkspacePanel.activeInHierarchy &&
                        view.PreparationCup != null &&
                        view.PreparationActionButton != null)
                    {
                        var prep = bootstrap.Flow.Snapshot.teaPreparation;
                        if (prep == null || (prep.stage == TeaPreparationStage.Preparing && string.IsNullOrEmpty(prep.baseId)))
                        {
                            var canvas = view.PreparationCup.GetComponentInParent<Canvas>();
                            var cam = canvas != null && canvas.rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay
                                ? canvas.rootCanvas.worldCamera
                                : null;
                            var cupScreen = RectTransformUtility.WorldToScreenPoint(
                                cam,
                                view.PreparationCup.TransformPoint(view.PreparationCup.rect.center));
                            view.DropTeaIntoCup("base", "white", cupScreen, cam);
                            acted = true;
                        }
                        else if (prep.stage == TeaPreparationStage.Steeping && view.StopTeaInfusion())
                        {
                            acted = true;
                        }
                        else if (view.PreparationActionButton.IsInteractable())
                        {
                            view.PreparationActionButton.onClick.Invoke();
                            acted = true;
                        }
                    }
                    else
                    {
                        var steep = GameObject.Find("Steep:30");
                        if (steep != null)
                        {
                            steep.GetComponent<Button>().onClick.Invoke();
                        }

                        var confirm = GameObject.Find("BrewConfirm");
                        if (confirm != null && confirm.GetComponent<Button>().IsInteractable())
                        {
                            confirm.GetComponent<Button>().onClick.Invoke();
                            acted = true;
                        }
                        else
                        {
                            var reviewConfirm = view.transform.Find("BrewReviewPanel/ConfirmButton");
                            if (reviewConfirm != null && reviewConfirm.gameObject.activeInHierarchy)
                            {
                                reviewConfirm.GetComponent<Button>().onClick.Invoke();
                                acted = true;
                            }
                        }
                    }
                }
                else if (from == Day1Phase.Feedback)
                {
                    var feedbackContinue = FeedbackContinueButton(view);
                    if (feedbackContinue != null &&
                        feedbackContinue.gameObject.activeInHierarchy &&
                        feedbackContinue.IsInteractable())
                    {
                        feedbackContinue.onClick.Invoke();
                        acted = true;
                    }
                }
                else if (from != Day1Phase.Ready &&
                    view.AdvanceButton.IsInteractable() &&
                    view.AdvanceButton.gameObject.activeInHierarchy)
                {
                    view.AdvanceButton.onClick.Invoke();
                    acted = true;
                }
                else if (from == Day1Phase.Ready &&
                    target >= Day1Phase.Brewing &&
                    view.BrewButton.IsInteractable() &&
                    view.BrewButton.gameObject.activeInHierarchy)
                {
                    view.BrewButton.onClick.Invoke();
                    acted = true;
                }
                else if (from == Day1Phase.Ready &&
                    target >= Day1Phase.Observation &&
                    view.ObserveButton.IsInteractable())
                {
                    view.ObserveButton.onClick.Invoke();
                    acted = true;
                }
                else if (from == Day1Phase.Ready &&
                    target > Day1Phase.Ready &&
                    view.ConversationButton.IsInteractable())
                {
                    view.ConversationButton.onClick.Invoke();
                    acted = true;
                }

                Assert.That(
                    acted,
                    Is.True,
                    "the walkthrough stalled at " + from + " on the way to " + target +
                    "; trail: " + string.Join(" -> ", trail));

                yield return null;

                var now = bootstrap.Flow.Snapshot.Phase;
                trail.Add(from + " -> " + now);
                from = now;
            }
        }
    }
}
