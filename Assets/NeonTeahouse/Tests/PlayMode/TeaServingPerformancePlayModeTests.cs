#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NeonTeahouse.Content;
using NeonTeahouse.Flow;
using NeonTeahouse.Tea;
using NeonTeahouse.UI;
using NeonTeahouse.UI.Production;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace NeonTeahouse.Tests
{
    public sealed class TeaServingPerformancePlayModeTests
    {
        private GameObject canvas,stageOwner;
        private Day1View view;private CharacterStagePresenter stage;private CharacterModelRegistry registry;
        private TeaCatalog tea;private Day1Content content;private Day1Flow flow;private Day1Snapshot beforeServe,afterServe;
        [UnitySetUp]public IEnumerator Setup()
        {
            canvas=new GameObject("Actual serving performance",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
            canvas.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;
            var scaler=canvas.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1920,1080);
            view=Day1View.Create(canvas.transform);view.CloseMenu();
            Object.Instantiate(Resources.Load<FormalServicePage>(FormalServicePage.ResourcePath),view.transform,false);
            registry=AssetDatabase.LoadAssetAtPath<CharacterModelRegistry>("Assets/NeonTeahouse/Characters/CharacterModelRegistry.asset");
            tea=TeaCatalog.Load(File.ReadAllText("Assets/NeonTeahouse/Data/tea.json"));CreateStage();yield return new WaitForSecondsRealtime(.3f);
        }
        [UnityTearDown]public IEnumerator Cleanup(){if(stageOwner!=null)Object.Destroy(stageOwner);if(canvas!=null)Object.Destroy(canvas);yield return null;}
        private void CreateStage(){stageOwner=new GameObject("Existing stage for serving");stage=stageOwner.AddComponent<CharacterStagePresenter>();stage.Configure(registry);stage.EnableNativePixelCharacters(true);}
        private void Prepare(int day,string grade)
        {
            content=Day1ContentLoader.Load(File.ReadAllText("Assets/NeonTeahouse/Data/day"+day+".json"),DayContentShape.ForDay(day));
            FourDayNarrativeContent.Load(File.ReadAllText("Assets/NeonTeahouse/Data/four-day-narrative.json")).Attach(content,day);
            var completed=new List<Day1CompletedNight>();for(var i=1;i<day;i++)completed.Add(new Day1CompletedNight{day=i});
            flow=new Day1Flow(content,tea,new Day1Snapshot{schema=content.saveSchemaVersion,campaignId="serve-performance-"+day+grade,day=day,phase=Day1Phase.Brewing,
                observed=true,conversationResolved=true,narrativeRevision=content.narrative.revision,completedNights=completed});
            string baseId,addon;int temperature;float elapsed;
            if(grade=="C"){baseId="longjing";addon="mint";temperature=90;elapsed=4;}
            else if(grade=="A")
            {
                baseId=day==2?"black":day==4?"oolong":"white";addon=day==2?"honey":day==3?"aged_peel":"osmanthus";
                temperature=day==3?90:80;elapsed=day==1?1:day==3?4:2;
            }
            else
            {
                baseId=day==1?"black":"white";addon=day==2?"honey":day==3?"aged_peel":"osmanthus";temperature=80;elapsed=day==3?2:1;
            }
            foreach(var command in new[]{Day1Command.PrepareTea("base",baseId),Day1Command.PrepareTea("addon",addon),Day1Command.PrepareTea("temperature",value:temperature),
                Day1Command.PrepareTea("pour"),Day1Command.PrepareTea("lid"),Day1Command.PrepareTea("steep"),Day1Command.PrepareTea("tick",value:elapsed),Day1Command.PrepareTea("stop")})
                Assert.That(flow.Dispatch(command).Accepted,Is.True,command.TeaAction);
            beforeServe=flow.Snapshot;Assert.That(beforeServe.teaPreparation.stage,Is.EqualTo(TeaPreparationStage.Ready));
        }
        private IEnumerator Serve()
        {
            view.Render(beforeServe,content);yield return Settle();stage.Refresh(beforeServe,content,view,null);yield return null;
            Assert.That(flow.Dispatch(Day1Command.PrepareTea("serve")).Accepted,Is.True);afterServe=flow.Snapshot;
            Assert.That(afterServe.Phase,Is.EqualTo(Day1Phase.Feedback));view.Render(afterServe,content);stage.Refresh(afterServe,content,view,null);
            Assert.That(stage.ReactToAcceptedCommand(Day1Command.PrepareTea("serve"),beforeServe,afterServe,content),Is.True);yield return null;yield return null;
        }
        private PixelCharacterPortrait Actor()=>view.GetComponentsInChildren<PixelCharacterPortrait>(true).Single(x=>x.CharacterId==content.customer.id&&x.gameObject.activeInHierarchy);
        private static PixelCharacterClip Clip(PixelCharacterPortrait actor)=>JsonUtility.FromJson<PixelCharacterClip>(Resources.Load<TextAsset>("PixelCharacters/"+actor.Outfit+"/front/"+actor.CurrentAction+"/clip").text);
        private static IEnumerator Settle(){yield return null;yield return new WaitForSecondsRealtime(.3f);yield return null;}

        [UnityTest]public IEnumerator AllFourDaysAndGradesUseRealStepwiseServingAndRetainTheirCup()
        {
            for(var day=1;day<=4;day++)foreach(var grade in new[]{"A","B","C"})
            {
                Prepare(day,grade);yield return Serve();Assert.That(afterServe.Grade,Is.EqualTo(grade));var actor=Actor();
                var expected=day==1?(grade=="A"?"Script_cup_hold":grade=="B"?"Script_inhale_aroma":"Script_cup_tremble"):
                    day==2?"Script_cup_hold":day==3?(grade=="C"?"PutCup":"PickCup"):"CupTableIdle";
                Assert.That(actor.CurrentAction,Is.EqualTo(expected));Assert.That(actor.CurrentExpressionTag,Is.EqualTo(grade=="A"?"warm":grade=="B"?"think":"hesitate"));
                Assert.That(Clip(actor).motionContext,Is.Not.Null.And.Not.Empty);Assert.That(actor.MouthOpen,Is.False);
                var unchanged=JsonUtility.ToJson(flow.Snapshot);yield return new WaitForSecondsRealtime(.2f);var frame=actor.CurrentFrame;Assert.That(frame,Is.GreaterThan(0));
                view.Render(flow.Snapshot,content);stage.Refresh(flow.Snapshot,content,view,null);
                Assert.That(stage.ReactToAcceptedCommand(Day1Command.PrepareTea("serve"),beforeServe,afterServe,content),Is.True);
                Assert.That(actor.CurrentFrame,Is.GreaterThanOrEqualTo(frame),"Duplicate presentation requests must not restart the same cup.");
                Assert.That(flow.Dispatch(Day1Command.PrepareTea("serve")).Accepted,Is.False);
                Assert.That(JsonUtility.ToJson(flow.Snapshot),Is.EqualTo(unchanged));
            }
        }
        [UnityTest]public IEnumerator BadSoyoTeaPausesRecoversAndNeverReplaysOnColdFeedbackOrFollowingText()
        {
            Prepare(1,"C");yield return Serve();var actor=Actor();yield return new WaitForSecondsRealtime(.4f);
            Assert.That(actor.CurrentFrame,Is.GreaterThan(0));view.OpenSettings();yield return Settle();var paused=actor.CurrentFrame;
            yield return new WaitForSecondsRealtime(.25f);Assert.That(actor.CurrentFrame,Is.EqualTo(paused));Assert.That(actor.MouthOpen,Is.False);
            view.CloseSettings();yield return Settle();Assert.That(actor.CurrentFrame,Is.GreaterThan(paused));
            var beforeMenu=actor.CurrentFrame;view.ShowMenu(true);stage.Refresh(afterServe,content,view,null);yield return Settle();
            view.CloseMenu();yield return Settle();stage.Refresh(afterServe,content,view,null);yield return null;
            actor=Actor();Assert.That(actor.CurrentAction,Is.EqualTo("Script_cup_tremble"));Assert.That(actor.CurrentFrame,Is.GreaterThanOrEqualTo(beforeMenu));
            var deadline=Time.realtimeSinceStartup+5;while(actor.CurrentAction!="HoldCup"&&Time.realtimeSinceStartup<deadline)yield return null;
            Assert.That(actor.CurrentAction,Is.EqualTo("HoldCup"));Assert.That(actor.CurrentExpressionTag,Is.EqualTo("hesitate"));
            var saved=JsonUtility.ToJson(flow.Snapshot);Object.Destroy(stageOwner);yield return null;CreateStage();
            flow=new Day1Flow(content,tea,JsonUtility.FromJson<Day1Snapshot>(saved));view.Render(flow.Snapshot,content);stage.Refresh(flow.Snapshot,content,view,null);yield return null;
            actor=Actor();Assert.That(actor.CurrentAction,Is.EqualTo("HoldCup"),"Reload restores the final pose, not the tasting action.");Assert.That(actor.CurrentExpressionTag,Is.EqualTo("hesitate"));
            Assert.That(JsonUtility.ToJson(flow.Snapshot),Is.EqualTo(saved));
            Assert.That(flow.Dispatch(Day1Command.ContinueFeedback()).Accepted,Is.True);view.Render(flow.Snapshot,content);stage.Refresh(flow.Snapshot,content,view,null);yield return Settle();
            Assert.That(actor.CurrentAction,Is.Not.EqualTo("Script_cup_tremble"),"The prose takes ownership after feedback; serving must not replay.");
            Assert.That(view.CurrentDialogueLineKey,Is.EqualTo("day1.post-tea.28d5556715bf.1"));
            Assert.That(actor.CurrentAction,Is.EqualTo("HoldCup"));Assert.That(actor.CurrentExpressionTag,Is.EqualTo("hesitate"));
            // A direct cold read of the still-unread narrative paragraph has no Feedback handoff.
            // It must continue to perform its own explicit direction, rather than globally muting this tag.
            var unread=flow.Snapshot;Object.Destroy(stageOwner);yield return null;CreateStage();
            view.Render(unread,content);stage.Refresh(unread,content,view,null);yield return null;yield return null;
            Assert.That(Actor().CurrentAction,Is.EqualTo("Script_cup_tremble"));
        }
    }
}
#endif
