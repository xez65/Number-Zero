using System;
using NeonTeahouse.Flow;
using UnityEngine;
using UnityEngine.EventSystems;

namespace NeonTeahouse.UI
{
    public sealed partial class Day1View
    {
        private GameScreenRouter screenRouter;
        private StageBlackout stageBlackout;
        private GameObject transitionInputShield, phoneTransitionRoot;
        private UnityEngine.UI.Image cinematicExitVeil;
        private float cinematicExitAlpha;
        private bool cinematicExitFading;
        private NarrativeBackgroundPresenter transitionBackground;
        private GameObject focusAfterTransition;
        private bool transitionWasBlocking;
        public bool ScreenTransitionBlocked => Application.isPlaying &&
            (screenRouter != null && screenRouter.IsAnimating || stageBlackout != null && stageBlackout.IsAnimating);
        public bool StageTransitionAwaitingBlack => stageBlackout != null && stageBlackout.AwaitingBlack;

        public bool DeferStagePresentation(Action present)
        {
            if (stageBlackout == null) return false;
            return stageBlackout.DeferPresentation(() => {
                present();
                // The visual commit may swap formal and legacy viewports. Include the new
                // one in this same black frame, before Unity can draw the incoming actor.
                stageBlackout.IncludePortrait(characterViewport);
            });
        }

        private bool PageVisible(GameObject panel) => GameScreenRouter.IsRequestedVisible(panel);

        private void SetPageVisible(GameObject panel, bool visible, float seconds = .18f, Action hidden = null)
        {
            if (panel == null) return;
            if (!Application.isPlaying || !wired)
            { panel.SetActive(visible); if (!visible) hidden?.Invoke(); return; }
            EnsureScreenTransitions();
            screenRouter.SetVisible(panel, visible, seconds, hidden);
            RefreshTransitionInteraction();
        }

        private void EnsureScreenTransitions()
        {
            if (screenRouter != null) return;
            screenRouter = gameObject.GetComponent<GameScreenRouter>();
            if (screenRouter == null) screenRouter = gameObject.AddComponent<GameScreenRouter>();
            var shield = new GameObject("TransitionInputShield", typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(CanvasGroup));
            shield.transform.SetParent(transform, false);
            Stretch((RectTransform)shield.transform, 0, 0, 0, 0);
            var image = shield.GetComponent<UnityEngine.UI.Image>(); image.color = Color.clear; image.raycastTarget = true;
            var group = shield.GetComponent<CanvasGroup>(); group.ignoreParentGroups = true;
            group.interactable = false; group.blocksRaycasts = true;
            transitionInputShield = shield; shield.SetActive(false);
        }

        public void BindBackgroundTransitions(NarrativeBackgroundPresenter background)
        {
            if (transitionBackground == background) return;
            if (transitionBackground != null)
            {
                transitionBackground.TransitionRequested -= OnStageTransitionRequested;
                transitionBackground.BackgroundCommitted -= OnNarrativeBackgroundCommitted;
            }
            transitionBackground = background;
            if (background != null)
            {
                background.TransitionRequested += OnStageTransitionRequested;
                background.BackgroundCommitted += OnNarrativeBackgroundCommitted;
                OnNarrativeBackgroundCommitted(background.CurrentBackgroundId);
            }
        }

        private void OnNarrativeBackgroundCommitted(string backgroundId)
        {
            SyncFormalQujiangAmbient(backgroundId);
        }

        private void OnStageTransitionRequested(NarrativeBackgroundTransitionRequest request)
        {
            if (!Application.isPlaying || !isActiveAndEnabled || CinematicInputBlocked)
            { request.ApplyAtBlack(); return; }
            EnsureScreenTransitions();
            if (stageBlackout == null)
            {
                var mask = new GameObject("NarrativeWorldBlackout", typeof(RectTransform), typeof(UnityEngine.UI.Image));
                mask.transform.SetParent(transform, false); mask.transform.SetAsFirstSibling();
                Stretch((RectTransform)mask.transform, 0, 0, 0, 0);
                var image = mask.GetComponent<UnityEngine.UI.Image>(); image.color = Color.clear; image.raycastTarget = false;
                stageBlackout = gameObject.AddComponent<StageBlackout>(); stageBlackout.Configure(image);
            }
            stageBlackout.Request(request.ApplyAtBlack);
            stageBlackout.IncludePortrait(characterViewport);
            RefreshTransitionInteraction();
        }

        internal void PlayCinematicExitFade()
        {
            if (!Application.isPlaying || !isActiveAndEnabled) return;
            if (cinematicExitVeil == null)
            {
                var node = new GameObject("CinematicExitVeil", typeof(RectTransform), typeof(UnityEngine.UI.Image));
                node.transform.SetParent(transform, false);
                Stretch((RectTransform)node.transform, 0, 0, 0, 0);
                cinematicExitVeil = node.GetComponent<UnityEngine.UI.Image>();
                cinematicExitVeil.raycastTarget = false;
                cinematicExitVeil.color = Color.clear;
                node.SetActive(false);
            }
            cinematicExitAlpha = 1f;
            cinematicExitFading = true;
            cinematicExitVeil.color = new Color(0f, 0f, 0f, cinematicExitAlpha);
            cinematicExitVeil.gameObject.SetActive(true);
            cinematicExitVeil.transform.SetAsLastSibling();
            if (noticePanel != null) noticePanel.transform.SetAsLastSibling();
            if (transitionInputShield != null) transitionInputShield.transform.SetAsLastSibling();
        }

        private void TickScreenTransitions()
        {
            if (cinematicExitFading && cinematicExitVeil != null)
            {
                var duration = GuiMotionPreferences.ReducedMotion ? 0.08f : 0.30f;
                cinematicExitAlpha = Mathf.Max(0f, cinematicExitAlpha - Time.unscaledDeltaTime / duration);
                cinematicExitVeil.color = new Color(0f, 0f, 0f, cinematicExitAlpha);
                if (cinematicExitAlpha <= 0f)
                {
                    cinematicExitFading = false;
                    cinematicExitVeil.gameObject.SetActive(false);
                }
            }
            if (stageBlackout != null && stageBlackout.IsAnimating)
            {
                // A formal/legacy page change may install another viewport during the same
                // blackout. Both viewports share the mask, while dialogue stays independently readable.
                stageBlackout.IncludePortrait(characterViewport);
                stageBlackout.Tick(Time.unscaledDeltaTime);
            }
            RefreshTransitionInteraction();
        }

        private void RefreshTransitionInteraction()
        {
            var blocked = ScreenTransitionBlocked;
            if (transitionInputShield != null)
            {
                transitionInputShield.SetActive(blocked);
                if (blocked) transitionInputShield.transform.SetAsLastSibling();
            }
            if (blocked)
            {
                if (!transitionWasBlocking && focusAfterTransition == null)
                    focusAfterTransition = EventSystem.current?.currentSelectedGameObject;
                EventSystem.current?.SetSelectedGameObject(null);
                readingSession.Stop();
                if (revealDialogue) dialogueReveal.SetPaused(true);
            }
            else if (transitionWasBlocking)
            {
                transitionWasBlocking = false;
                RefreshModalInteraction();
                var desired = focusAfterTransition;
                focusAfterTransition = null;
                var selectable = desired != null ? desired.GetComponent<UnityEngine.UI.Selectable>() : null;
                if (selectable != null && desired.activeInHierarchy && selectable.IsInteractable() && CanInteract(desired.transform))
                    EventSystem.current?.SetSelectedGameObject(desired);
                else { focusAnchorPhase = null; ApplyStoryFocus(); }
            }
            transitionWasBlocking = blocked;
        }

        private bool DeferFocusDuringTransition(GameObject preferred = null)
        {
            if (!ScreenTransitionBlocked) return false;
            if (preferred != null) focusAfterTransition = preferred;
            RefreshTransitionInteraction();
            return true;
        }

        private void ResetScreenTransitions()
        {
            if (screenRouter != null) screenRouter.FinishImmediately();
            if (stageBlackout != null) stageBlackout.FinishImmediately(false);
            cinematicExitFading = false;
            cinematicExitAlpha = 0f;
            if (cinematicExitVeil != null) cinematicExitVeil.gameObject.SetActive(false);
            transitionWasBlocking = false; focusAfterTransition = null;
            if (transitionInputShield != null) transitionInputShield.SetActive(false);
        }

        private void ReleaseScreenTransitions()
        {
            if (transitionBackground != null)
            {
                transitionBackground.TransitionRequested -= OnStageTransitionRequested;
                transitionBackground.BackgroundCommitted -= OnNarrativeBackgroundCommitted;
            }
            transitionBackground = null;
        }

        private void EnsurePhoneTransitionRoot()
        {
            if (phoneTransitionRoot != null || backroomHubPanel == null) return;
            phoneTransitionRoot = new GameObject("PhoneTransitionRoot", typeof(RectTransform));
            phoneTransitionRoot.transform.SetParent(backroomHubPanel.transform, false);
            Stretch((RectTransform)phoneTransitionRoot.transform, 0, 0, 0, 0);
            foreach (var entry in backroomNodes)
            {
                if (!entry.Key.StartsWith("phone", StringComparison.Ordinal) || entry.Key == "phoneEntry" ||
                    entry.Key == "phoneRest" || entry.Key == "phoneOpenHint") continue;
                entry.Value.SetParent(phoneTransitionRoot.transform, true);
            }
            if (forumComposer != null) forumComposer.transform.SetParent(phoneTransitionRoot.transform, true);
            phoneTransitionRoot.SetActive(false);
        }

        private void ClosePhoneWithTransition()
        {
            if (phoneTransitionRoot == null) return;
            SetPageVisible(phoneTransitionRoot, false, .18f, () => {
                if (!phoneOpen && backroomNodes.TryGetValue("phoneRest", out var rest)) rest.gameObject.SetActive(true);
            });
        }
    }
}
