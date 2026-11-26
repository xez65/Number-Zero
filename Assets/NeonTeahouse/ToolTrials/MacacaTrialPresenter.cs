using System;
using System.Collections;
using MacacaGames.ViewSystem;
using UnityEngine;

namespace NeonTeahouse.ToolTrials
{
    /// <summary>
    /// Runs Macaca's real ViewElement lifecycle/alpha transitions for the two trial pages.
    /// It deliberately owns only this isolated presentation container, never game state.
    /// </summary>
    public sealed class MacacaTrialPresenter : ViewControllerBase
    {
        private readonly ViewElement[] elements = new ViewElement[2];
        private readonly CanvasGroup[] groups = new CanvasGroup[2];
        private Coroutine pageRoutine;
        private int desiredPage;
        private bool configured;

        public int CurrentPageIndex { get; private set; } = -1;
        public bool IsSwitching { get; private set; }
        public int BeforeShowCount { get; private set; }
        public int StartShowCount { get; private set; }
        public int BeforeLeaveCount { get; private set; }
        public int StartLeaveCount { get; private set; }
        public int CompletedTransitions { get; private set; }
        public int RecoveredTransitions { get; private set; }
        public string CurrentPageName => CurrentPageIndex == 1 ? "街巷论坛" : "茶舍对白";
        public event Action<int> PageReady;

        protected override void Awake()
        {
            base.Awake();
        }

        public override bool IsViewPageExsit(string viewPageName)
        {
            return configured && (viewPageName == "dialogue" || viewPageName == "forum");
        }

        /// <summary>Call after both page hierarchies have been completely constructed.</summary>
        public void Configure(GameObject dialoguePage, GameObject forumPage, bool showForum = false)
        {
            if (configured) throw new InvalidOperationException("The Macaca trial was already configured.");
            if (dialoguePage == null || forumPage == null || dialoguePage == forumPage)
                throw new ArgumentException("Two different trial page roots are required.");
            if (dialoguePage.GetComponent<RectTransform>() == null || forumPage.GetComponent<RectTransform>() == null)
                throw new ArgumentException("Macaca trial page roots must be RectTransforms.");

            ConfigureElement(dialoguePage, 0);
            ConfigureElement(forumPage, 1);
            configured = true;
            SelectPage(showForum ? 1 : 0);
        }

        private void ConfigureElement(GameObject page, int index)
        {
            // ViewElement's default transition is Animator. Configure while inactive so Awake
            // never tries to inspect an Animator that this CanvasGroup-only example doesn't use.
            page.SetActive(false);
            var group = page.GetComponent<CanvasGroup>();
            if (group == null) group = page.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.interactable = false;
            group.blocksRaycasts = false;
            var element = page.GetComponent<ViewElement>();
            if (element == null) element = page.AddComponent<ViewElement>();
            element.transition = ViewElement.TransitionType.CanvasGroupAlpha;
            element.canvasInTime = .22f;
            element.canvasOutTime = .18f;
            element.DestroyIfNoPool = false;
            // Complete Awake before registering the plain lifecycle observer: ViewElement.Setup
            // replaces its observer list in Awake. This initialization happens in the same frame,
            // before any frame can render, and all later visibility is owned by Macaca.
            page.SetActive(true);
            element.Setup();
            page.SetActive(false);
            // A plain observer avoids adding a second MonoBehaviour solely to count lifecycle.
            element.RegisterLifeCycleObject(new LifecycleProbe(this));
            elements[index] = element;
            groups[index] = group;
        }

        public void ShowDialogue() => SelectPage(0);
        public void ShowForum() => SelectPage(1);

        public void SelectPage(int pageIndex)
        {
            if (!configured) return;
            if (pageIndex < 0 || pageIndex > 1) throw new ArgumentOutOfRangeException(nameof(pageIndex));
            desiredPage = pageIndex;
            if (pageRoutine == null && (CurrentPageIndex != pageIndex || !elements[pageIndex].IsShowed))
                pageRoutine = StartCoroutine(ChangeTrialPage());
        }

        private IEnumerator ChangeTrialPage()
        {
            IsSwitching = true;
            while (CurrentPageIndex != desiredPage || !elements[desiredPage].IsShowed)
            {
                SetInput(-1);
                if (CurrentPageIndex >= 0)
                {
                    var leaving = elements[CurrentPageIndex];
                    leaving.OnLeave(NeedPool: false, ignoreTransition: false);
                    var deadline = Time.realtimeSinceStartup + 3f;
                    while (leaving.IsShowed && Time.realtimeSinceStartup < deadline) yield return null;
                    if (leaving.IsShowed)
                    {
                        // Never hide a stalled library transition behind a successful counter.
                        RecoveredTransitions++;
                        leaving.OnLeave(NeedPool: false, ignoreTransition: true);
                        yield return null;
                    }
                }

                CurrentPageIndex = desiredPage;
                var entering = elements[CurrentPageIndex];
                entering.OnShow(manual: true);
                var readyDeadline = Time.realtimeSinceStartup + 3f;
                while ((!entering.IsShowed || groups[CurrentPageIndex].alpha < .999f) &&
                    Time.realtimeSinceStartup < readyDeadline) yield return null;
                if (groups[CurrentPageIndex].alpha < .999f)
                {
                    RecoveredTransitions++;
                    Debug.LogError("Macaca trial alpha transition did not finish within three seconds.", this);
                    break;
                }
                CompletedTransitions++;
                // OnShow/OnLeave are the actual package entry points. All game actions stay
                // outside this adapter; completing an animation cannot award story progress.
                if (CurrentPageIndex == desiredPage)
                {
                    SetInput(CurrentPageIndex);
                    PageReady?.Invoke(CurrentPageIndex);
                }
            }
            IsSwitching = false;
            pageRoutine = null;
        }

        private void SetInput(int enabledPage)
        {
            for (var i = 0; i < groups.Length; i++)
            {
                if (groups[i] == null) continue;
                groups[i].interactable = i == enabledPage;
                groups[i].blocksRaycasts = i == enabledPage;
            }
        }

        private sealed class LifecycleProbe : IViewElementLifeCycle
        {
            private readonly MacacaTrialPresenter owner;
            public LifecycleProbe(MacacaTrialPresenter owner) { this.owner = owner; }
            public void OnBeforeShow() { owner.BeforeShowCount++; }
            public void OnStartShow() { owner.StartShowCount++; }
            public void OnBeforeLeave() { owner.BeforeLeaveCount++; }
            public void OnStartLeave() { owner.StartLeaveCount++; }
            public void OnChangePage(bool show) { }
            public void OnChangedPage() { }
            public void RefreshView() { }
        }
    }
}
