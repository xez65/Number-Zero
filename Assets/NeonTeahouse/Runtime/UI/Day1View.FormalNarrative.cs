using NeonTeahouse.Content;
using NeonTeahouse.Flow;
using NeonTeahouse.UI.Production;
using UnityEngine;

namespace NeonTeahouse.UI
{
    public sealed partial class Day1View
    {
        [SerializeField]private FormalNarrativePage formalNarrativePage;
        private FormalQujiangAmbientLoop formalQujiangAmbient;
        private bool formalNarrativeBound,formalNarrativeActive;
        public bool FormalNarrativeActive=>formalNarrativeActive&&formalNarrativePage!=null;
        public FormalNarrativePage FormalNarrativePage=>formalNarrativePage;
        public FormalQujiangAmbientLoop FormalQujiangAmbient=>formalQujiangAmbient;
        private static bool IsFormalNarrativeTransform(Transform target)=>target!=null&&target.GetComponentInParent<FormalNarrativePage>(true)!=null;

        private void PrepareFormalNarrativeBindings()
        {
            if(formalNarrativeBound)return;
            if(formalNarrativePage==null)formalNarrativePage=GetComponentInChildren<FormalNarrativePage>(true);
            if(formalNarrativePage==null)return;
            // This migration requires the already installed business page to own business phases.
            // Resources alone, or an incomplete older scene, never move its original widgets.
            if(formalServicePage==null){formalNarrativePage.gameObject.SetActive(false);return;}
            if(!formalNarrativePage.Validate(out var reason))throw new System.InvalidOperationException(reason);
            if(pageArt!=null&&!pageArtBuilt)ApplyImportedPageArt();
            EnsureWorkspaceNameplate();ResetDialogueTypography();
            if(legacyServiceBindings==null)legacyServiceBindings=new ServicePageBindings(this);
            var rect=(RectTransform)formalNarrativePage.transform;
            rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(0,1);rect.anchoredPosition=Vector2.zero;
            rect.sizeDelta=new Vector2(640,360);rect.localScale=Vector3.one*3;
            if(menuPanel!=null)rect.SetSiblingIndex(menuPanel.transform.GetSiblingIndex());
            legacyServiceBindings.AdoptForNarrative(formalNarrativePage);
            formalQujiangAmbient=FormalQujiangAmbientLoop.AttachToNarrativePage(formalNarrativePage);
            if(transitionBackground!=null)SyncFormalQujiangAmbient(transitionBackground.CurrentBackgroundId);
            formalNarrativePage.gameObject.SetActive(false);formalNarrativeBound=true;
        }

        private void SyncFormalQujiangAmbient(string backgroundId)
        {
            if(formalQujiangAmbient==null && formalNarrativePage!=null)
                formalQujiangAmbient=formalNarrativePage.GetComponent<FormalQujiangAmbientLoop>();
            if(formalQujiangAmbient!=null)formalQujiangAmbient.SetBackgroundId(backgroundId);
        }

        private void RefreshFormalNarrativeAvailability(Day1Snapshot state,bool serviceRequested)
        {
            if(!formalNarrativeBound)return;
            var summaryInstalled=formalSummary!=null;
            if(state.Phase==Day1Phase.CampaignComplete&&!summaryInstalled)
                foreach(var page in GetComponentsInChildren<FormalFinalUiPage>(true))
                    if(page.kind==FormalFinalUiKind.CampaignSummary){summaryInstalled=true;break;}
            formalNarrativeActive=!serviceRequested && (state.Phase==Day1Phase.Narrative || state.Phase==Day1Phase.Intro ||
                state.Phase==Day1Phase.DayComplete || state.Phase==Day1Phase.FinalChoice || state.Phase==Day1Phase.CampaignComplete&&!summaryInstalled);
            SetPageVisible(formalNarrativePage.gameObject,formalNarrativeActive,.2f);
            SetFormalToolbarActive(serviceRequested); // The existing toolbar owner also handles this incoming page.
        }

        private void ApplyFormalNarrativePresentation()
        {
            if(!FormalNarrativeActive || backroomSnapshot==null)return;
            actionPanel.SetActive(false);
            contextPanel?.SetActive(false);servicePanel?.SetActive(false);
            if(CurrentDialogueLine!=null)
            {
                dialogueText.text=NarrativePresentation.Body(CurrentDialogueLine.speaker,CurrentDialogueLine.text);
                dialogueSpeakerText.text=NarrativePresentation.Speaker(CurrentDialogueLine.speaker,CurrentDialogueLine.speakerId,CurrentDialogueLineKey);
            }
            else
            {
                dialogueSpeakerText.text="";
                if(lastPhase==Day1Phase.DayComplete && lastContent?.backroom!=null)
                    dialogueText.text=NarrativePresentation.Body("旁白",lastContent.backroom.recap);
            }
            var hasChoices=choicesPanel.activeSelf;
            var key=CurrentDialogueLineKey ?? (backroomSnapshot.Day+":"+lastPhase+":"+backroomSnapshot.OpeningLineIndex);
            formalNarrativePage.Present(hasChoices,lastPhase==Day1Phase.FinalChoice,key);
            RefreshFormalToolbarLayout();
        }
    }
}
