#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NeonTeahouse.Content;
using NeonTeahouse.Flow;
using NeonTeahouse.UI;
using NeonTeahouse.UI.Production;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace NeonTeahouse.Tests
{
    public sealed class ProductionEpilogueCGPlaybackTests
    {
        private GameObject canvas,events;private EventSystem previousEvents;private GameObject previousSelection;
        private Day1View view;private CinematicPlayer player;private CinematicCatalog media;private Day1Content content;
        [UnitySetUp]public IEnumerator Setup()
        {
            previousEvents=EventSystem.current;previousSelection=previousEvents!=null?previousEvents.currentSelectedGameObject:null;
            events=new GameObject("New epilogue CG events",typeof(EventSystem));EventSystem.current=events.GetComponent<EventSystem>();
            canvas=new GameObject("New epilogue CG canvas",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
            canvas.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;canvas.GetComponent<Canvas>().sortingOrder=2000;
            var scaler=canvas.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1920,1080);
            view=Day1View.Create(canvas.transform);view.CloseMenu();
            view.ConfigurePageArt(AssetDatabase.LoadAssetAtPath<PageArtCatalog>("Assets/NeonTeahouse/PageArt/PageArtCatalog.asset"));
            var formal=Resources.Load<FormalCinematicControls>(FormalCinematicControls.ResourcePath);Assert.That(formal,Is.Not.Null);Object.Instantiate(formal,view.transform,false);
            media=AssetDatabase.LoadAssetAtPath<CinematicCatalog>("Assets/NeonTeahouse/Cinematics/CinematicCatalog.asset");
            content=Day1ContentLoader.Load(File.ReadAllText("Assets/NeonTeahouse/Data/day4.json"),DayContentShape.ForDay(4));
            FourDayNarrativeContent.Load(File.ReadAllText("Assets/NeonTeahouse/Data/four-day-narrative.json")).Attach(content,4);
            var owner=new GameObject("Existing epilogue player");owner.transform.SetParent(canvas.transform,false);player=owner.AddComponent<CinematicPlayer>();player.Configure(view,media);
            yield return new WaitForSecondsRealtime(.3f);yield return null;
        }
        [UnityTearDown]public IEnumerator Cleanup()
        {
            Object.Destroy(canvas);Object.Destroy(events);yield return null;
            if(previousEvents!=null&&previousEvents.isActiveAndEnabled){EventSystem.current=previousEvents;previousEvents.SetSelectedGameObject(previousSelection);}
        }
        [UnityTest]public IEnumerator PartnerReturnStillKeepsTheDoorOpeningParagraph()=>Check("partner","cg-epilogue-partner-return","epilogue.partner.026");
        [UnityTest]public IEnumerator ShelteredCarryStillKeepsTheFootstepParagraph()=>Check("sheltered","cg-epilogue-sheltered-carry","epilogue.sheltered.017");
        [UnityTest]public IEnumerator FoxStillKeepsTheCradleParagraph()=>Check("fox","cg-epilogue-fox","epilogue.fox.013");
        [UnityTest]public IEnumerator AshesStillKeepsTheStretcherClothParagraph()=>Check("ashes","cg-epilogue-ashes","epilogue.ashes.015");
        private IEnumerator Check(string outcome,string cueId,string nodeId)
        {
            var state=new Day1Snapshot{campaignId="new-epilogue-cg",day=4,phase=Day1Phase.Narrative,narrativeRevision=content.narrative.revision,
                finaleFlowVersion=3,protagonistStatsVersion=1,tomoriOutcome=outcome,memoryProgress=(outcome=="partner"||outcome=="fox")?80:79,empathy=(outcome=="partner"||outcome=="sheltered")?50:49,obsession=40,
                journalFlowVersion=1,nightClosure=NightClosureState.Complete,journalSaved=true,nightSummary="四日记录",observed=true,conversationResolved=true,brewed=true,grade="A",
                completedNights=new List<Day1CompletedNight>{new Day1CompletedNight{day=1},new Day1CompletedNight{day=2},new Day1CompletedNight{day=3}},
                narrativeCursor=new NarrativeCursor{sequenceId="epilogue."+outcome,nodeId=nodeId,returnPhase=Day1Phase.CampaignComplete}};
            NarrativeSequencePlayer.Validate(content,state);
            var cue=media.cues.Single(x=>x.id==cueId);var node=NarrativeSequencePlayer.Current(content,state);Assert.That(node,Is.Not.Null);
            var initial=JsonUtility.ToJson(state);var advances=0;var transitions=0;
            player.AdvanceRequested+=id=>advances++;player.VideoFinished+=(id,skipped,failed)=>{Assert.That(id,Is.EqualTo(cueId));Assert.That(failed,Is.False);transitions++;};
            player.RefreshRequested+=()=>player.Sync(content,state);
            view.Render(state,content);var deadline=Time.realtimeSinceStartup+3;
            while(view.ScreenTransitionBlocked&&Time.realtimeSinceStartup<deadline)yield return null;
            player.Sync(content,state);yield return null;yield return null;
            Assert.That(player.IsBlocking,Is.True);Assert.That(player.CurrentCueId,Is.EqualTo(cueId));
            var image=view.GetComponentsInChildren<Image>(true).Single(x=>x.name=="CinematicIllustration");
            Assert.That(image.sprite,Is.SameAs(cue.illustration));Assert.That(image.preserveAspect,Is.True);
            var cgDialogue=view.GetComponentsInChildren<Transform>(true).Single(x=>x.name=="CinematicDialogue");
            Assert.That(cgDialogue.gameObject.activeInHierarchy,Is.False,"The full still stays visible without a dialogue box covering the legs and carried body.");
            var button=view.GetComponentsInChildren<Button>(true).Single(x=>x.name=="CinematicContinue");Click(button);yield return null;
            Assert.That(transitions,Is.EqualTo(1));Assert.That(advances,Is.Zero);Assert.That(player.IsBlocking,Is.False);
            Assert.That(state.narrativeCursor.nodeId,Is.EqualTo(nodeId));Assert.That(view.CurrentDialogueLineKey,Is.EqualTo(nodeId));
            Assert.That(view.DialogueText.text,Does.Contain(NarrativePresentation.Body(node.speaker,node.text)));
            Assert.That(JsonUtility.ToJson(state),Is.EqualTo(initial),"Displaying and dismissing the still must not alter story rewards, choices or progress.");
            player.Sync(content,state);Assert.That(player.IsBlocking,Is.False,"Repainting must not reopen the dismissed still.");
            var sequence=content.narrative.Find(cue.sequenceId);var after=sequence.nodes.SkipWhile(x=>x.id!=nodeId).Skip(1).First();
            state.narrativeCursor.nodeId=after.id;view.Render(state,content);player.Sync(content,state);Assert.That(player.CurrentCueId,Is.Not.EqualTo(cueId));
            state.narrativeCursor.nodeId=sequence.nodes[0].id;
            if(outcome=="partner")
            {
                Assert.That(media.Find(content,state),Is.Null,"Partner backroom opening no longer shows a duplicate placeholder boundary.");
                state.narrativeCursor.nodeId="epilogue.partner.006";
            }
            Assert.That(media.Find(content,state)?.id,Is.EqualTo("film-epilogue-"+outcome),"The branch movie anchors at its exact narrative trigger without revealing the result early.");
        }
        private static void Click(Button button)
        {
            Canvas.ForceUpdateCanvases();Assert.That(button.gameObject.activeInHierarchy&&button.IsInteractable(),Is.True);
            var rect=(RectTransform)button.transform;var point=RectTransformUtility.WorldToScreenPoint(null,rect.TransformPoint(rect.rect.center));
            var data=new PointerEventData(EventSystem.current){position=point,button=PointerEventData.InputButton.Left};var hits=new List<RaycastResult>();
            EventSystem.current.RaycastAll(data,hits);Assert.That(hits,Is.Not.Empty);
            Assert.That(hits[0].gameObject==button.gameObject||hits[0].gameObject.transform.IsChildOf(button.transform),Is.True,"CG continue is covered by "+hits[0].gameObject.name);
            ExecuteEvents.ExecuteHierarchy(hits[0].gameObject,data,ExecuteEvents.pointerClickHandler);
        }
    }
}
#endif
