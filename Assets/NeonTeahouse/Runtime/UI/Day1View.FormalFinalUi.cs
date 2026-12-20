using System;
using NeonTeahouse.Content;
using NeonTeahouse.Flow;
using NeonTeahouse.UI.Production;
using UnityEngine;
using UnityEngine.UI;

namespace NeonTeahouse.UI
{
    public sealed partial class Day1View
    {
        [SerializeField] private FormalFinalUiPage formalSummary,formalJournalDeparture,formalNotice;
        private bool formalSummaryBound,formalDepartureBound,formalNoticeBound,storyOpenedFromSummary;
        public FormalFinalUiPage FormalSummaryPage=>formalSummary;
        public FormalFinalUiPage FormalJournalDeparturePage=>formalJournalDeparture;
        public FormalFinalUiPage FormalNoticePage=>formalNotice;
        private bool FormalSummaryVisible=>formalSummaryBound && lastPhase==Day1Phase.CampaignComplete && formalSummary.gameObject.activeInHierarchy;
        internal bool FormalSummaryOwnsNavigation=>formalSummaryBound && formalSummary!=null && formalSummary.gameObject.activeInHierarchy;
        private bool HasFormalNotice=>formalNoticeBound && formalNotice!=null;

        private bool IsFormalFinalUiTransform(Transform target)=>target!=null &&
            (target.GetComponentInParent<FormalFinalUiPage>(true)!=null || HasFormalNotice && target==noticePanel.transform);

        public void RefreshFormalFinalUiPages(Day1Snapshot state=null)
        {
            foreach(var page in GetComponentsInChildren<FormalFinalUiPage>(true))
            {
                if(page.kind==FormalFinalUiKind.CampaignSummary)formalSummary=page;
                else if(page.kind==FormalFinalUiKind.JournalDeparture)formalJournalDeparture=page;
                else if(page.kind==FormalFinalUiKind.Notice)formalNotice=page;
            }
            if(formalSummary!=null && !formalSummaryBound)
            {
                RequireFinalPage(formalSummary);
                formalSummary.menu.onClick.AddListener(()=>RunControl(formalSummary.menu,()=>MenuOpenRequested?.Invoke()));
                formalSummary.recap.onClick.AddListener(()=>RunControl(formalSummary.recap,()=>StoryOpenRequested?.Invoke()));
                if(formalSummary.gallery!=null)
                    formalSummary.gallery.onClick.AddListener(()=>RunControl(formalSummary.gallery,()=>GalleryOpenRequested?.Invoke()));
                if(formalSummary.credits!=null)
                    formalSummary.credits.onClick.AddListener(()=>RunControl(formalSummary.credits,()=>OpenFormalStaffRoll()));
                formalSummaryBound=true;
            }
            if(state!=null && state.Phase!=Day1Phase.CampaignComplete && formalSummaryBound)
                formalSummary.PresentSummary(state,"","");
            PrepareFormalJournalDeparture();PrepareFormalNotice();
        }

        private bool TryRenderFormalSummary(Day1Snapshot state,Day1Content content)
        {
            RefreshFormalFinalUiPages(state);
            if(!formalSummaryBound || state.Phase!=Day1Phase.CampaignComplete)return false;
            // A presentation of the existing CampaignComplete phase, independent of the dialogue binding pair.
            // No gameplay route, choice, or second parent-restoration cache is introduced.
            if(formalSummary.transform.parent!=transform)throw new InvalidOperationException("完成汇总必须显式安装在 Day1View 内。");
            formalSummary.PresentSummary(state,EndingDescription(state.endingChoice),CampaignFinale.OutcomeSummary(state.tomoriOutcome));
            formalSummary.gameObject.SetActive(true);PlaceSummaryBelowOverlays();dialoguePanel.SetActive(false);
            actionPanel.SetActive(false);choicesPanel.SetActive(false);teaPanel.SetActive(false);feedbackPanel.SetActive(false);
            sceneHeaderPanel?.SetActive(false);contextPanel?.SetActive(false);servicePanel?.SetActive(false);
            advanceButton.gameObject.SetActive(false);SetPageVisible(backroomPanel,false,.2f);RefreshBackroomHub();
            CurrentDialogueLine=null;CurrentDialogueLineKey=null;CurrentNarrativeGuestId=null;
            RefreshDialogueReveal();RefreshReadingControls(true);
            CloseCabinetIfItsEntryLeft();CloseStoryRecapIfTheMenuLeft();
            RefreshModalInteraction();RefreshFormalToolbarVisibility();
            ApplyStoryFocus();
            RenderAnnouncement();
            return true;
        }

        private void PlaceSummaryBelowOverlays()
        {
            var summary=formalSummary.transform;
            var before=transform.childCount;
            foreach(var overlay in new[]{menuPanel,settingsPanel,infoPanel,brewReviewPanel,cabinetPanel,storyPanel,
                formalStaffRollPage!=null?formalStaffRollPage.gameObject:null,
                formalGalleryPage!=null?formalGalleryPage.gameObject:null,
                unsavedJournalPanel,modalBlocker,noticePanel,transitionInputShield})
                if(overlay!=null && overlay.transform.parent==transform)
                    before=Mathf.Min(before,overlay.transform.GetSiblingIndex());
            // SetSiblingIndex removes the current child first, shifting later siblings left.
            if(summary.GetSiblingIndex()<before)before--;
            summary.SetSiblingIndex(Mathf.Max(0,before));
        }

        private void PrepareFormalJournalDeparture()
        {
            if(formalDepartureBound || formalJournalDeparture==null || unsavedJournalPanel==null)return;
            RequireFinalPage(formalJournalDeparture);
            var save=unsavedJournalPanel.transform.Find("SaveAndLeave");
            var discard=unsavedJournalPanel.transform.Find("DiscardAndLeave");
            var stay=unsavedJournalPanel.transform.Find("Stay");
            if(save==null || discard==null || stay==null || unsavedJournalMessage==null)throw new InvalidOperationException("原手账退出确认控件不完整。");
            formalJournalDeparture.transform.SetParent(unsavedJournalPanel.transform,false);
            formalJournalDeparture.Adopt("message",unsavedJournalMessage);formalJournalDeparture.Adopt("save",save);
            formalJournalDeparture.Adopt("discard",discard);formalJournalDeparture.Adopt("stay",stay);
            CenterFormalTransient(unsavedJournalPanel,formalJournalDeparture);formalDepartureBound=true;
        }

        private void PrepareFormalNotice()
        {
            if(formalNoticeBound || formalNotice==null || noticePanel==null || noticeText==null)return;
            RequireFinalPage(formalNotice);formalNotice.transform.SetParent(noticePanel.transform,false);
            formalNotice.Adopt("message",noticeText);PlainFinalRoot(noticePanel);
            var rect=(RectTransform)noticePanel.transform;
            rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(.5f,0);
            rect.anchoredPosition=formalNotice.noticeOffset*3;
            var page=(RectTransform)formalNotice.transform;
            page.anchorMin=page.anchorMax=page.pivot=new Vector2(0,1);page.anchoredPosition=Vector2.zero;page.localScale=Vector3.one*3;
            rect.sizeDelta=page.sizeDelta*3;formalNotice.gameObject.SetActive(true);
            foreach(var graphic in noticePanel.GetComponentsInChildren<Graphic>(true))graphic.raycastTarget=false;
            var group=noticePanel.GetComponent<CanvasGroup>();
            if(group==null)group=noticePanel.AddComponent<CanvasGroup>();
            group.blocksRaycasts=false;group.interactable=false;
            formalNoticeBound=true;
        }

        private void FitFormalNotice()
        {
            RefreshFormalFinalUiPages();
            if(!HasFormalNotice)return;
            var height=formalNotice.FitNotice(noticeText);
            ((RectTransform)noticePanel.transform).sizeDelta=new Vector2(((RectTransform)formalNotice.transform).rect.width*3,height*3);
        }

        private static void RequireFinalPage(FormalFinalUiPage page)
        {if(!page.Validate(out var error))throw new InvalidOperationException(error);}
        private static void PlainFinalRoot(GameObject root)
        {
            var image=root.GetComponent<Image>();if(image==null)return;
            image.sprite=null;image.overrideSprite=null;image.color=Color.clear;
        }
        private static void CenterFormalTransient(GameObject owner,FormalFinalUiPage page)
        {
            var rect=(RectTransform)owner.transform;var child=(RectTransform)page.transform;
            rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(.5f,.5f);rect.anchoredPosition=Vector2.zero;rect.sizeDelta=child.sizeDelta*3;
            child.anchorMin=child.anchorMax=child.pivot=new Vector2(0,1);child.anchoredPosition=Vector2.zero;child.localScale=Vector3.one*3;
            page.gameObject.SetActive(true);PlainFinalRoot(owner);
        }
    }
}
