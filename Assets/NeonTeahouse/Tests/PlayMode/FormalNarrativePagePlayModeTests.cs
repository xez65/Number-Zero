#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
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
    public sealed class FormalNarrativePagePlayModeTests
    {
        private GameObject canvas,events;
        private EventSystem previousEvents;
        private GameObject previousSelection;
        private Day1View view;
        private FormalNarrativePage narrative;
        private FormalServicePage service;
        private Day1Content content;
        private FourDayNarrativeContent story;
        private Text originalBody;
        private GameObject originalDialogue;
        private Transform originalToolbarParent;
        private Button originalAdvance;
        [UnitySetUp]public IEnumerator SetUp()
        {
            previousEvents=EventSystem.current;previousSelection=previousEvents!=null?previousEvents.currentSelectedGameObject:null;
            events=new GameObject("Narrative UI events",typeof(EventSystem));EventSystem.current=events.GetComponent<EventSystem>();
            canvas=new GameObject("Narrative UI canvas",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
            canvas.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;canvas.GetComponent<Canvas>().sortingOrder=2000;
            var scaler=canvas.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1920,1080);scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
            view=Day1View.Create(canvas.transform);view.CloseMenu();
            view.ConfigurePageArt(AssetDatabase.LoadAssetAtPath<PageArtCatalog>("Assets/NeonTeahouse/PageArt/PageArtCatalog.asset"));
            content=Day1ContentLoader.Load(File.ReadAllText("Assets/NeonTeahouse/Data/day1.json"));
            story=FourDayNarrativeContent.Load(File.ReadAllText("Assets/NeonTeahouse/Data/four-day-narrative.json"));story.Attach(content,1);
            originalBody=view.DialogueText;originalDialogue=view.DialoguePanel;originalAdvance=view.AdvanceButton;originalToolbarParent=view.TopMenuButton.transform.parent;
            yield return null;
        }
        [UnityTearDown]public IEnumerator TearDown()
        {
            Object.Destroy(canvas);Object.Destroy(events);yield return null;
            if(previousEvents!=null&&previousEvents.isActiveAndEnabled){EventSystem.current=previousEvents;previousEvents.SetSelectedGameObject(previousSelection);}
        }
        private void Install(bool withService=true)
        {
            if(withService)service=Object.Instantiate(Resources.Load<FormalServicePage>(FormalServicePage.ResourcePath),view.transform,false);
            var prefab=Resources.Load<FormalNarrativePage>(FormalNarrativePage.ResourcePath);
            Assert.That(prefab,Is.Not.Null,"Build the explicitly installable narrative prefab before this suite.");
            narrative=Object.Instantiate(prefab,view.transform,false);
        }
        private Day1Snapshot Memory(bool choice=false)
        {
            var state=new Day1Snapshot{day=1,phase=Day1Phase.Narrative,narrativeRevision=story.revision};
            if(choice)
                state.narrativeCursor=new NarrativeCursor{sequenceId="day1.opening",nodeId="day1.opening.choice-1",returnPhase=Day1Phase.Ready};
            else
            {
                // This authored memory follows an A-grade tea. A cursor without its grade
                // is correctly invisible to the runner and is not a playable UI fixture.
                state.grade="A";state.observed=true;state.conversationResolved=true;state.brewed=true;
                var sequence=story.Find("day1.post-tea");
                var node=sequence.nodes.First(n=>n.kind=="line"&&(n.context??"").StartsWith("过去")&&NarrativeSequencePlayer.IsVisible(n,state));
                state.narrativeCursor=new NarrativeCursor{sequenceId=sequence.id,nodeId=node.id,returnPhase=Day1Phase.Departure};
            }
            NarrativeSequencePlayer.Validate(content,state);
            Assert.That(NarrativeSequencePlayer.Current(content,state),Is.Not.Null,"The fixture must point to a visible authored node before testing its UI.");
            return state;
        }
        [UnityTest]public IEnumerator ResourcesAndIncompleteInstallationDoNotMigrateLegacyWidgets()
        {
            view.Render(Memory(),content);yield return Settle();
            Assert.That(view.FormalNarrativePage,Is.Null);Assert.That(view.DialogueText,Is.SameAs(originalBody));
            var parent=originalBody.transform.parent;Install(false);
            view.Render(Memory(),content);yield return Settle();
            Assert.That(view.FormalNarrativeActive,Is.False);Assert.That(narrative.gameObject.activeInHierarchy,Is.False);
            Assert.That(originalBody.transform.parent,Is.SameAs(parent));Assert.That(view.DialogueText,Is.SameAs(originalBody));
        }
        [UnityTest]public IEnumerator ServiceMemoryRoundTripsKeepOriginalObjectsAndOneCommandListener()
        {
            Install();var commands=new List<Day1Command>();view.CommandRequested+=commands.Add;
            for(var repeat=0;repeat<3;repeat++)
            {
                view.Render(new Day1Snapshot{phase=Day1Phase.Ready},content);yield return Settle();
                Assert.That(view.DialogueText,Is.SameAs(service.body));Assert.That(view.TopMenuButton.transform.parent,Is.SameAs(service.toolbarBounds));
                view.Render(Memory(),content);yield return Settle();
                Assert.That(view.FormalNarrativeActive,Is.True);Assert.That(view.FormalServiceActive,Is.False);
                Assert.That(view.DialogueText,Is.SameAs(originalBody));Assert.That(view.DialoguePanel,Is.SameAs(originalDialogue));Assert.That(view.AdvanceButton,Is.SameAs(originalAdvance));
                Assert.That(view.DialogueText.fontSize,Is.EqualTo(12));Assert.That(view.DialogueText.lineSpacing,Is.EqualTo(1.3f));
                Assert.That(view.TopMenuButton.transform.parent,Is.SameAs(narrative.toolbarBounds));
            }
            Click(view.AdvanceButton);yield return null;
            Assert.That(commands.Count(c=>c.Type==Day1CommandType.AdvanceNarrative),Is.EqualTo(1));
            Assert.That(view.GetComponentsInChildren<FormalNarrativePage>(true).Length,Is.EqualTo(1));
            Assert.That(view.GetComponentsInChildren<Text>(true).Count(x=>ReferenceEquals(x,originalBody)),Is.EqualTo(1));
            view.Render(new Day1Snapshot{phase=Day1Phase.Backroom},content);yield return Settle();
            Assert.That(view.TopMenuButton.transform.parent,Is.SameAs(originalToolbarParent),"Toolbar must restore the one original snapshot after both formal hosts.");
        }
        [UnityTest]public IEnumerator ChoicePromptScrollAndLineReadingReuseTheSameBodyAndReadingBar()
        {
            Install();var line=Memory();view.Render(line,content);yield return Settle();
            var bar=view.ReadingControls;Assert.That(bar,Is.Not.Null);
            Assert.That(originalBody.transform.IsChildOf(narrative.normalReading.scroll.content),Is.True);
            var choice=Memory(true);var node=NarrativeSequencePlayer.Current(content,choice);
            // A test-only content copy exercises longest text without changing shipped story IDs or files.
            node.text=string.Concat(Enumerable.Repeat("（窗外的雨还没有停，立希把杯口转回自己面前。）",12));
            node.options[0].label=string.Concat(Enumerable.Repeat("先把她的话听完，再询问那封信的去向。",5));
            var received=new List<Day1Command>();view.CommandRequested+=received.Add;
            view.Render(choice,content);yield return Settle();
            Assert.That(view.DialogueText,Is.SameAs(originalBody));Assert.That(originalBody.transform.IsChildOf(narrative.promptReading.scroll.content),Is.True);
            var actual=(ScrollRect)typeof(Day1View).GetMethod("ReadingScroll",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(view,null);
            Assert.That(actual,Is.SameAs(narrative.promptReading.scroll));
            Assert.That(actual.content.rect.height,Is.GreaterThan(actual.viewport.rect.height));
            Assert.That(view.ChoiceButtons[0].GetComponent<LayoutElement>().preferredHeight,Is.GreaterThan(28));
            Click(view.ChoiceButtons[0]);yield return null;
            Assert.That(received.Count(c=>c.Type==Day1CommandType.ChooseNarrative&&c.ChoiceId==node.options[0].id),Is.EqualTo(1));
            view.Render(line,content);yield return Settle();
            Assert.That(view.ReadingControls,Is.SameAs(bar));Assert.That(bar.transform.IsChildOf(originalDialogue.transform),Is.True);
            Assert.That(bar.transform.localScale,Is.EqualTo(Vector3.one));
            actual=(ScrollRect)typeof(Day1View).GetMethod("ReadingScroll",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(view,null);
            Assert.That(actual,Is.SameAs(narrative.normalReading.scroll));
            Assert.That(originalDialogue.GetComponentsInChildren<DialogueReadingControlsBar>(true).Length,Is.EqualTo(1));
        }
        [UnityTest]public IEnumerator NativeGeometrySurvivesPageArtSettingsAndServiceHostChanges()
        {
            Install();view.Render(Memory(),content);yield return Settle();
            // Native geometry is supplied by mode groups, not regenerated from screen size.
            var normal=(RectTransform)narrative.normalGroup.transform;normal.anchoredPosition+=new Vector2(0,-2);
            var position=normal.anchoredPosition;var size=normal.sizeDelta;var menus=0;view.MenuOpenRequested+=()=>menus++;
            view.ApplyImportedPageArt();view.OpenSettings();view.Render(Memory(),content);yield return Settle();
            view.CloseSettings();yield return Settle();
            Click(view.TopMenuButton);yield return null;Assert.That(menus,Is.EqualTo(1));
            view.Render(new Day1Snapshot{phase=Day1Phase.Ready},content);yield return Settle();view.Render(Memory(),content);yield return Settle();
            Assert.That(normal.anchoredPosition,Is.EqualTo(position));Assert.That(normal.sizeDelta,Is.EqualTo(size));
            Assert.That(view.DialogueText.fontSize,Is.EqualTo(12));Assert.That(view.AdvanceButton.GetComponent<Image>().overrideSprite,Is.Null);
            Assert.That(view.AdvanceButton.transition,Is.EqualTo(Selectable.Transition.ColorTint));
            Assert.That(((RectTransform)view.AdvanceButton.transform).rect.height,Is.EqualTo(24));
        }
        private static IEnumerator Settle(){yield return null;yield return new WaitForSecondsRealtime(.28f);Canvas.ForceUpdateCanvases();yield return null;}
        private static void Click(Button button)
        {
            Canvas.ForceUpdateCanvases();Assert.That(button.gameObject.activeInHierarchy&&button.IsInteractable(),Is.True,button.name);
            var rect=(RectTransform)button.transform;var point=RectTransformUtility.WorldToScreenPoint(null,rect.TransformPoint(rect.rect.center));
            var data=new PointerEventData(EventSystem.current){position=point,button=PointerEventData.InputButton.Left};var hits=new List<RaycastResult>();
            EventSystem.current.RaycastAll(data,hits);Assert.That(hits,Is.Not.Empty,button.name);
            Assert.That(hits[0].gameObject==button.gameObject||hits[0].gameObject.transform.IsChildOf(button.transform),Is.True,button.name+" is covered by "+hits[0].gameObject.name);
            ExecuteEvents.ExecuteHierarchy(hits[0].gameObject,data,ExecuteEvents.pointerClickHandler);
        }
    }
}
#endif
