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
    public sealed class FormalCinematicControlsPlayModeTests
    {
        private GameObject canvas,events;
        private EventSystem previousEvents;private GameObject previousSelection;
        private Day1View view;private CinematicPlayer player;private CinematicCatalog media;
        private Day1Content content;private Day1Snapshot state;private FormalCinematicControls controls;
        private IntegerPixelCanvas pixels;
        [UnitySetUp]public IEnumerator SetUp()
        {
            previousEvents=EventSystem.current;previousSelection=previousEvents!=null?previousEvents.currentSelectedGameObject:null;
            events=new GameObject("Formal cinematic events",typeof(EventSystem));EventSystem.current=events.GetComponent<EventSystem>();
            canvas=new GameObject("Formal cinematic canvas",typeof(RectTransform),typeof(Canvas),typeof(GraphicRaycaster));
            canvas.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;canvas.GetComponent<Canvas>().sortingOrder=2000;
            view=Day1View.Create(canvas.transform);view.CloseMenu();
            pixels=canvas.AddComponent<IntegerPixelCanvas>();pixels.contentRoot=(RectTransform)view.transform;pixels.unitsPerLogicalPixel=3;pixels.Refresh(true);
            view.ConfigurePageArt(AssetDatabase.LoadAssetAtPath<PageArtCatalog>("Assets/NeonTeahouse/PageArt/PageArtCatalog.asset"));
            content=Day1ContentLoader.Load(File.ReadAllText("Assets/NeonTeahouse/Data/day2.json"),DayContentShape.ForDay(2));
            var story=FourDayNarrativeContent.Load(File.ReadAllText("Assets/NeonTeahouse/Data/four-day-narrative.json"));story.Attach(content,2);
            var node=story.Find("day2.opening").nodes.First(n=>n.kind=="line");
            state=new Day1Snapshot{day=2,phase=Day1Phase.Narrative,settings=new Day1Settings{autosave=false},narrativeCursor=new NarrativeCursor{sequenceId="day2.opening",nodeId=node.id}};
            view.Render(state,content);media=ScriptableObject.CreateInstance<CinematicCatalog>();
            media.cues=new[]{new CinematicCue{id="formal-ui-boundary",title="雨停之前",sequenceId="day2.opening",startNodeId=node.id,endNodeId=node.id,boundaryMode="transition",
                fallbackCaptions=new[]{string.Concat(Enumerable.Repeat("门外的雨还没有停，茶馆的灯照着门槛。",20)),"她把门重新推开。"}}};
            yield return Settle();
        }
        [UnityTearDown]public IEnumerator TearDown()
        {
            Object.Destroy(canvas);Object.Destroy(events);Object.Destroy(media);yield return null;
            if(previousEvents!=null&&previousEvents.isActiveAndEnabled){EventSystem.current=previousEvents;previousEvents.SetSelectedGameObject(previousSelection);}
        }
        private void StartPlayer(bool install)
        {
            if(install)
            {
                var prefab=Resources.Load<FormalCinematicControls>(FormalCinematicControls.ResourcePath);Assert.That(prefab,Is.Not.Null,"Build the cinematic controls prefab before this suite.");
                controls=Object.Instantiate(prefab,view.transform,false);
            }
            var owner=new GameObject("Existing cinematic player");owner.transform.SetParent(canvas.transform,false);
            player=owner.AddComponent<CinematicPlayer>();player.Configure(view,media);player.Sync(content,state);
        }
        [UnityTest]public IEnumerator NativeControlsMatchIntegerViewportAndKeepOriginalCanvasIdentity()
        {
            StartPlayer(true);yield return Settle();
            var overlay=view.GetComponentsInChildren<Canvas>(true).Single(c=>c.name=="CinematicCanvas");
            Assert.That(overlay.overrideSorting,Is.True);Assert.That(controls.IsBound,Is.True);
            Assert.That(controls.transform.parent.name,Is.EqualTo("CinematicOverlay"));
            Assert.That(Bounds((RectTransform)controls.transform).width,Is.EqualTo(640*pixels.Scale).Within(1));
            Assert.That(Bounds((RectTransform)controls.transform).height,Is.EqualTo(360*pixels.Scale).Within(1));
            var body=Find<Text>("CinematicText");Assert.That(body.fontSize,Is.EqualTo(12));Assert.That(body.lineSpacing,Is.EqualTo(1.3f));
            Assert.That(body.pixelsPerUnit,Is.EqualTo(canvas.GetComponent<Canvas>().scaleFactor).Within(.01f));
            Assert.That(Find<Image>("CinematicIllustration").preserveAspect,Is.True);
            Assert.That(Find<RawImage>("CinematicVideo").GetComponent<AspectRatioFitter>().aspectMode,Is.EqualTo(AspectRatioFitter.AspectMode.FitInParent));
            var scroll=Find<ScrollRect>("CinematicTextViewport");Assert.That(scroll.content.rect.height,Is.GreaterThan(scroll.viewport.rect.height));
            var buttons=new[]{"CinematicContinue","CinematicSkip","CinematicPause","CinematicSave"}.Select(Find<Button>).ToArray();
            foreach(var button in buttons){AssertReachable(button);Assert.That(button.GetComponentInChildren<Text>().fontSize,Is.EqualTo(12));}
            for(var a=0;a<buttons.Length;a++)for(var b=a+1;b<buttons.Length;b++)Assert.That(Bounds((RectTransform)buttons[a].transform).Overlaps(Bounds((RectTransform)buttons[b].transform)),Is.False);
            var before=JsonUtility.ToJson(state);var ended=0;player.BoundaryFinished+=(cue,skip)=>ended++;
            Click(Find<Button>("CinematicSkip"));yield return null;Assert.That(ended,Is.EqualTo(1));Assert.That(JsonUtility.ToJson(state),Is.EqualTo(before));
        }
        [UnityTest]public IEnumerator PauseSaveAndModalRoundTripsKeepExistingCallbacksAndRaycasts()
        {
            StartPlayer(true);yield return Settle();var cinematic=view.GetComponentsInChildren<Canvas>(true).Single(c=>c.name=="CinematicCanvas");
            var saves=0;player.SaveRequested+=()=>{saves++;return true;};var ends=0;player.BoundaryFinished+=(cue,skip)=>ends++;
            Click(Find<Button>("CinematicPause"));yield return null;Assert.That(Find<Button>("CinematicPause").GetComponentInChildren<Text>().text,Is.EqualTo("继续播放"));
            Click(Find<Button>("CinematicSave"));yield return null;Assert.That(saves,Is.EqualTo(1));Assert.That(Find<Text>("CinematicStatus").text,Is.EqualTo("进度已保存。"));
            view.OpenSettings();player.Sync(content,state);yield return Settle();
            Assert.That(cinematic.overrideSorting,Is.True);Assert.That(cinematic.sortingOrder,Is.LessThan(canvas.GetComponent<Canvas>().sortingOrder));
            view.CloseSettings();yield return Settle();player.Sync(content,state);yield return null;
            Assert.That(view.GetComponentsInChildren<Canvas>(true).Single(c=>c.name=="CinematicCanvas"),Is.SameAs(cinematic));
            Assert.That(cinematic.overrideSorting,Is.True);Assert.That(cinematic.sortingOrder,Is.GreaterThan(canvas.GetComponent<Canvas>().sortingOrder));
            AssertReachable(Find<Button>("CinematicPause"));Click(Find<Button>("CinematicContinue"));yield return null;
            Assert.That(ends,Is.Zero);Click(Find<Button>("CinematicContinue"));yield return null;Assert.That(ends,Is.EqualTo(1));
        }
        [UnityTest]public IEnumerator ResourcesAloneKeepLegacyLayoutAndInstalledTemplateIsNotStolenBySecondPlayer()
        {
            StartPlayer(false);yield return Settle();Assert.That(view.GetComponentInChildren<FormalCinematicControls>(true),Is.Null);
            Assert.That(Find<Text>("CinematicText").fontSize,Is.EqualTo(28));
            player.ResetSession();Object.Destroy(player.gameObject);
            var oldCanvas=view.GetComponentsInChildren<Canvas>(true).Single(c=>c.name=="CinematicCanvas");Object.Destroy(oldCanvas.gameObject);yield return null;
            StartPlayer(true);yield return Settle();var originalParent=controls.transform.parent;
            var second=new GameObject("Second test player");second.transform.SetParent(canvas.transform,false);second.AddComponent<CinematicPlayer>().Configure(view,media);
            Assert.That(controls.transform.parent,Is.SameAs(originalParent));Assert.That(view.GetComponentsInChildren<FormalCinematicControls>(true).Length,Is.EqualTo(1));
        }
        [UnityTest]public IEnumerator CgTransitionPreservesNodeAndOrdinaryCgForwardsOneAdvance()
        {
            var cue=media.cues[0];cue.boundaryMode="";cue.transitionBeforeDialogue=true;
            cue.illustration=Resources.Load<Sprite>("NarrativeBackgrounds/bg-teahouse-current");Assert.That(cue.illustration,Is.Not.Null);
            StartPlayer(true);yield return Settle();var advances=0;var transitions=0;
            player.AdvanceRequested+=node=>{Assert.That(node,Is.EqualTo(state.narrativeCursor.nodeId));advances++;};
            player.VideoFinished+=(id,skipped,failed)=>transitions++;
            player.RefreshRequested+=()=>player.Sync(content,state);
            var original=JsonUtility.ToJson(state);Click(Find<Button>("CinematicContinue"));yield return null;
            Assert.That(transitions,Is.EqualTo(1));Assert.That(advances,Is.Zero);Assert.That(player.IsBlocking,Is.False);
            player.Sync(content,state);Assert.That(player.IsBlocking,Is.False);
            player.ResetSession();cue.transitionBeforeDialogue=false;player.Sync(content,state);yield return Settle();
            Assert.That(Find<Text>("CinematicText").text,Is.EqualTo(NarrativePresentation.Body(view.CurrentDialogueLine.speaker,view.CurrentDialogueLine.text)));
            Click(Find<Button>("CinematicContinue"));yield return null;Assert.That(advances,Is.EqualTo(1));
            Assert.That(JsonUtility.ToJson(state),Is.EqualTo(original));
        }
        private T Find<T>(string name)where T:Component=>view.GetComponentsInChildren<T>(true).Single(x=>x.name==name);
        private static IEnumerator Settle(){yield return null;yield return new WaitForSecondsRealtime(.28f);Canvas.ForceUpdateCanvases();yield return null;}
        private static Rect Bounds(RectTransform rect)
        {var c=new Vector3[4];rect.GetWorldCorners(c);var points=c.Select(v=>RectTransformUtility.WorldToScreenPoint(null,v)).ToArray();return Rect.MinMaxRect(points.Min(v=>v.x),points.Min(v=>v.y),points.Max(v=>v.x),points.Max(v=>v.y));}
        private static RaycastResult AssertReachable(Button button)
        {
            Canvas.ForceUpdateCanvases();Assert.That(button.gameObject.activeInHierarchy&&button.IsInteractable(),Is.True,button.name);
            var rect=(RectTransform)button.transform;var point=RectTransformUtility.WorldToScreenPoint(null,rect.TransformPoint(rect.rect.center));
            var data=new PointerEventData(EventSystem.current){position=point,button=PointerEventData.InputButton.Left};var hits=new List<RaycastResult>();
            EventSystem.current.RaycastAll(data,hits);Assert.That(hits,Is.Not.Empty,button.name);
            Assert.That(hits[0].gameObject==button.gameObject||hits[0].gameObject.transform.IsChildOf(button.transform),Is.True,button.name+" is covered by "+hits[0].gameObject.name);return hits[0];
        }
        private static void Click(Button button)
        {var hit=AssertReachable(button);ExecuteEvents.ExecuteHierarchy(hit.gameObject,new PointerEventData(EventSystem.current){button=PointerEventData.InputButton.Left},ExecuteEvents.pointerClickHandler);}
    }
}
#endif
