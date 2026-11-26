#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using NeonTeahouse.Content;
using NeonTeahouse.Flow;
using NeonTeahouse.UI;
using NeonTeahouse.UI.Production;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object=UnityEngine.Object;

namespace NeonTeahouse.ReleaseReadiness.Tests
{
    public sealed class TomoriSakikoBustIntegrationTests
    {
        private GameObject canvas,stageRoot;
        private Day1View view;
        private CharacterStagePresenter stage;
        private Day1Content content;
        private FourDayNarrativeContent story;
        private Day1Snapshot state;

        [UnitySetUp]public IEnumerator SetUp()
        {
            canvas=new GameObject("Tomori Sakiko bust integration",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
            canvas.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;
            var scaler=canvas.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1920,1080);
            view=Day1View.Create(canvas.transform);view.CloseMenu();
            var service=Resources.Load<FormalServicePage>(FormalServicePage.ResourcePath);Assert.That(service,Is.Not.Null);
            Object.Instantiate(service,view.transform,false);
            story=FourDayNarrativeContent.Load(File.ReadAllText("Assets/NeonTeahouse/Data/four-day-narrative.json"));
            stageRoot=new GameObject("Existing production character stage");stage=stageRoot.AddComponent<CharacterStagePresenter>();
            var registry=AssetDatabase.LoadAssetAtPath<CharacterModelRegistry>("Assets/NeonTeahouse/Characters/CharacterModelRegistry.asset");
            Assert.That(registry,Is.Not.Null);
            Assert.That(registry.FindCharacter("tomori","casual").pixelPortraitOutfit,Is.EqualTo("tomori-bust-candidate"),"Run the identity-checked Editor installer first.");
            Assert.That(registry.FindCharacter("sakiko","casual").pixelPortraitOutfit,Is.EqualTo("sakiko-bust-candidate"));
            stage.Configure(registry);stage.EnableNativePixelCharacters(true);yield return null;
        }
        [UnityTearDown]public IEnumerator TearDown()
        {
            if(stageRoot!=null)Object.Destroy(stageRoot);if(canvas!=null)Object.Destroy(canvas);yield return null;
        }
        private Day1Snapshot Snapshot(int day,string sequence,string node,string grade="A",string choice=null,string option=null)
        {
            if(content==null||content.narrativeDay!=day)
            {
                content=Day1ContentLoader.Load(File.ReadAllText("Assets/NeonTeahouse/Data/day"+day+".json"),DayContentShape.ForDay(day));story.Attach(content,day);
            }
            var result=new Day1Snapshot{campaignId="tomori-sakiko-integration",day=day,phase=Day1Phase.Narrative,narrativeRevision=story.revision,
                grade=sequence.EndsWith("post-tea")?grade:null,observed=true,conversationResolved=true,brewed=sequence.EndsWith("post-tea"),
                narrativeCursor=new NarrativeCursor{sequenceId=sequence,nodeId=node,returnPhase=sequence.EndsWith("post-tea")?Day1Phase.Departure:sequence.EndsWith("pre-brew")?Day1Phase.Brewing:Day1Phase.Ready}};
            if(choice!=null)result.narrativeChoices.Add(new NarrativeChoiceRecord{nodeId=choice,optionId=option});
            NarrativeSequencePlayer.Validate(content,result);
            Assert.That(NarrativeSequencePlayer.Current(content,result),Is.Not.Null,"Use an actually visible authored node.");return result;
        }
        private IEnumerator Present(Day1Snapshot next)
        {
            state=next;view.Render(state,content);var timeout=Time.realtimeSinceStartup+3;
            while(view.ScreenTransitionBlocked&&Time.realtimeSinceStartup<timeout)yield return null;
            Assert.That(view.ScreenTransitionBlocked,Is.False);stage.Refresh(state,content,view,null);yield return null;yield return null;
        }
        private PixelCharacterPortrait Actor(string id)
        {
            var result=view.GetComponentsInChildren<PixelCharacterPortrait>(true).Single(x=>x.CharacterId==id&&x.gameObject.activeInHierarchy);
            Assert.That(result.Outfit,Is.EqualTo(id+"-bust-candidate"));
            CollectionAssert.AreEquivalent(new[]{id},stage.VisibleCharacterIds,"Only the actual customer is shown on this formal service page.");return result;
        }
        private IEnumerator NarratedActionProgresses(PixelCharacterPortrait actor,string action,string nextAction,float timeout)
        {
            Assert.That(view.CurrentDialogueLine.speakerId,Is.Null.Or.Empty);
            Assert.That(actor.CurrentAction,Is.EqualTo(action));Assert.That(actor.MouthOpen,Is.False);
            yield return new WaitForSecondsRealtime(.2f);var frame=actor.CurrentFrame;Assert.That(frame,Is.GreaterThan(0));
            stage.Refresh(state,content,view,null);yield return null;
            Assert.That(actor.CurrentAction,Is.EqualTo(action));Assert.That(actor.CurrentFrame,Is.GreaterThanOrEqualTo(frame),"Refreshing the same node must not restart its motion.");
            var holdsLastFrame=string.IsNullOrEmpty(nextAction);
            var descriptor=ReadCurrentClip(actor);
            if(holdsLastFrame)
            {
                Assert.That(descriptor.nextAction,Is.Null.Or.Empty);Assert.That(descriptor.loop,Is.False);
                Assert.That(descriptor.preserveAcrossDialogue,Is.True);
            }
            var expectedAction=holdsLastFrame?action:nextAction;
            var deadline=Time.realtimeSinceStartup+timeout;
            while(Time.realtimeSinceStartup<deadline && (holdsLastFrame?actor.CurrentFrame<descriptor.frames.Length-1:actor.CurrentAction!=nextAction))yield return null;
            Assert.That(actor.CurrentAction,Is.EqualTo(expectedAction));Assert.That(actor.MouthOpen,Is.False);
            if(holdsLastFrame)Assert.That(actor.CurrentFrame,Is.EqualTo(descriptor.frames.Length-1),"The authored non-looping clip must naturally reach its final pose.");
            stage.Refresh(state,content,view,null);yield return null;
            Assert.That(actor.CurrentAction,Is.EqualTo(expectedAction),"The completed action must retain its authored successor or final pose.");
            if(holdsLastFrame)Assert.That(actor.CurrentFrame,Is.EqualTo(descriptor.frames.Length-1),"A refresh must not restart a completed hold.");
        }
        private static PixelCharacterClip ReadCurrentClip(PixelCharacterPortrait actor)
        {
            var asset=Resources.Load<TextAsset>("PixelCharacters/"+actor.Outfit+"/front/"+actor.CurrentAction+"/clip");
            Assert.That(asset,Is.Not.Null);return JsonUtility.FromJson<PixelCharacterClip>(asset.text);
        }
        private static void AssertContext(PixelCharacterPortrait actor,string context)
        {
            var clip=ReadCurrentClip(actor);Assert.That(clip.motionContext,Is.EqualTo(context));
            Assert.That(clip.preserveAcrossDialogue,Is.True);
        }
        private IEnumerator SpeechClosesOnCompletion(PixelCharacterPortrait actor)
        {
            Assert.That(view.CurrentDialogueLine.speakerId,Is.EqualTo(actor.CharacterId));
            var mouthWasOpen=actor.MouthOpen;var completionObserved=false;var closedInCompletionEvent=false;
            Action<DialogueRevealState> observe=reveal=>
            {
                if(reveal.SpeakerId!=actor.CharacterId)return;
                mouthWasOpen|=actor.MouthOpen;
                if(reveal.IsComplete){completionObserved=true;closedInCompletionEvent=!actor.MouthOpen;}
            };
            view.DialogueRevealChanged+=observe;
            try
            {
                var deadline=Time.realtimeSinceStartup+8;
                while(!view.DialogueRevealState.IsComplete&&Time.realtimeSinceStartup<deadline)yield return null;
                Assert.That(mouthWasOpen,Is.True,"This real spoken line must visibly start speaking.");
                Assert.That(view.DialogueRevealState.IsComplete,Is.True);Assert.That(completionObserved,Is.True);
                Assert.That(closedInCompletionEvent,Is.True,"The existing stage listener must close the mouth in the final-glyph update.");
                Assert.That(actor.MouthOpen,Is.False);yield return null;yield return null;Assert.That(actor.MouthOpen,Is.False);
            }
            finally{view.DialogueRevealChanged-=observe;}
        }

        [UnityTest]public IEnumerator TomoriGradeAPaperActionSettlesAndSurvivesTheNextVisibleParagraph()
        {
            var next=Snapshot(3,"day3.post-tea","day3.post-tea.30324accc531.1");
            var wrong=JsonUtility.FromJson<Day1Snapshot>(JsonUtility.ToJson(next));wrong.grade="B";
            Assert.That(NarrativeSequencePlayer.Current(content,wrong),Is.Null,"The paper action is authored only for grade A.");
            yield return Present(next);var actor=Actor("tomori");
            yield return NarratedActionProgresses(actor,"Script_hand_tremble","PaperTableIdle",5);
            next.narrativeCursor.nodeId="day3.post-tea.7bf36215a9f2.1";NarrativeSequencePlayer.Validate(content,next);
            yield return Present(next);Assert.That(Actor("tomori"),Is.SameAs(actor));Assert.That(actor.CurrentAction,Is.EqualTo("PaperTableIdle"));
            Assert.That(actor.Play("Behavior_think"),Is.True);Assert.That(actor.CurrentAction,Is.EqualTo("Behavior_think_PaperTable"));
        }
        [UnityTest]public IEnumerator SakikoRaisedPalmsStayRaisedThroughTheAuthoredShallowBreath()
        {
            yield return Present(Snapshot(4,"day4.opening","day4.opening.c9e26c208729.1"));var actor=Actor("sakiko");
            yield return NarratedActionProgresses(actor,"Contact_raise_hands","RaisedHandsIdle",3);
            state.narrativeCursor.nodeId="day4.opening.4695417c76ca.1";NarrativeSequencePlayer.Validate(content,state);
            yield return Present(state);Assert.That(Actor("sakiko"),Is.SameAs(actor));
            // This delivered breath clip holds its last raised-hands frame; it has no nextAction.
            yield return NarratedActionProgresses(actor,"Script_breath_catch_RaisedHands",null,4);
            AssertContext(actor,"RaisedHands");
            state.narrativeCursor.nodeId="day4.opening.93b3573ed2fe.1";yield return Present(state);
            yield return NarratedActionProgresses(actor,"Script_hand_tremble","RaisedHandsIdle",5);
        }
        [UnityTest]public IEnumerator SakikoFailedCupLiftKeepsCupOnTableDuringTheFollowingSpokenLine()
        {
            yield return Present(Snapshot(4,"day4.pre-brew","day4.pre-brew.e95f179a5fff.1"));var actor=Actor("sakiko");
            yield return NarratedActionProgresses(actor,"Script_cup_tremble","CupTableIdle",4);
            state.narrativeCursor.nodeId="day4.pre-brew.c604255d2d6d.1";NarrativeSequencePlayer.Validate(content,state);
            yield return Present(state);Assert.That(Actor("sakiko"),Is.SameAs(actor));
            Assert.That(NarrativeSequencePlayer.Current(content,state).behavior.tag,Is.EqualTo("hesitate"));
            Assert.That(actor.CurrentAction,Is.EqualTo("Behavior_hesitate_TableCup"));AssertContext(actor,"TableCup");
            yield return SpeechClosesOnCompletion(actor);
            Assert.That(actor.CurrentAction,Is.EqualTo("Behavior_hesitate_TableCup"));AssertContext(actor,"TableCup");
            Assert.That(actor.Play("Behavior_listen"),Is.True);Assert.That(actor.CurrentAction,Is.EqualTo("Behavior_listen_TableCup"));
        }
        [UnityTest]public IEnumerator TomoriSpokenLineUsesActualReadingEventsAndFinishesWithClosedMouth()
        {
            yield return Present(Snapshot(3,"day3.post-tea","day3.post-tea.8796759b1301.1"));var actor=Actor("tomori");
            yield return SpeechClosesOnCompletion(actor);
        }
        [UnityTest]public IEnumerator SakikoDrinkingClipRequiresTheExistingForgivenessChoiceAndSettlesToHoldCup()
        {
            var next=Snapshot(4,"day4.post-tea","day4.post-tea.b355e15b4837.1","A","day4.post-tea.choice-7","try_to_forgive");
            var wrong=JsonUtility.FromJson<Day1Snapshot>(JsonUtility.ToJson(next));wrong.narrativeChoices.Clear();
            Assert.That(NarrativeSequencePlayer.Current(content,wrong),Is.Null,"The portrait must not make a conditional branch unconditional.");
            yield return Present(next);var actor=Actor("sakiko");
            yield return NarratedActionProgresses(actor,"Script_guilt","HoldCup",6);
            Assert.That(actor.Play("Behavior_listen"),Is.True);Assert.That(actor.CurrentAction,Is.EqualTo("Behavior_listen_HoldCup"));
            // This validates Sakiko's available drinking component only; sitting and Taki's kettle hand are separate unimplemented staging.
        }
    }
}
#endif
