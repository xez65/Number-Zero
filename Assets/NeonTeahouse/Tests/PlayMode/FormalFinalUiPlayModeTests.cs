#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NeonTeahouse.Content;
using NeonTeahouse.Flow;
using NeonTeahouse.Save;
using NeonTeahouse.UI;
using NeonTeahouse.UI.Production;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object=UnityEngine.Object;

namespace NeonTeahouse.Tests
{
    public sealed class FormalFinalUiPlayModeTests
    {
        private GameObject canvas,events;
        private EventSystem previousEvents;private GameObject previousSelected;
        private Day1View view;private Day1Content content;
        private FormalFinalUiPage summary,departure,notice;
        private sealed class DraftStore:IJournalDraftStore
        {
            public bool Fail;public int Saves;public string Saved;
            public bool TryLoad(JournalDraftKey key,out JournalDraftRecord record,out string error){record=null;error=null;return false;}
            public void Save(JournalDraftKey key,string text){Saves++;if(Fail)throw new IOException("Test write failure");Saved=text;}
        }
        [UnitySetUp]public IEnumerator SetUp()
        {
            previousEvents=EventSystem.current;previousSelected=previousEvents!=null?previousEvents.currentSelectedGameObject:null;
            events=new GameObject("Final UI events",typeof(EventSystem));EventSystem.current=events.GetComponent<EventSystem>();
            canvas=new GameObject("Final UI canvas",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
            canvas.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;
            canvas.GetComponent<Canvas>().sortingOrder=2000;
            var scaler=canvas.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1920,1080);scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
            view=Day1View.Create(canvas.transform);view.CloseMenu();
            content=Day1ContentLoader.Load(File.ReadAllText("Assets/NeonTeahouse/Data/day4.json"),DayContentShape.ForDay(4));
            FourDayNarrativeContent.Load(File.ReadAllText("Assets/NeonTeahouse/Data/four-day-narrative.json")).Attach(content,4);
            yield return Settle();
        }
        [UnityTearDown]public IEnumerator TearDown()
        {
            Object.Destroy(canvas);Object.Destroy(events);yield return null;
            if(previousEvents!=null && previousEvents.isActiveAndEnabled){EventSystem.current=previousEvents;previousEvents.SetSelectedGameObject(previousSelected);}
        }
        private void Install()
        {
            summary=Install("FormalCampaignSummary",view.transform);
            departure=Install("FormalJournalDeparture",view.transform);
            notice=Install("FormalNotice",view.NoticePanel.transform);
            view.ConfigurePageArt(AssetDatabase.LoadAssetAtPath<PageArtCatalog>("Assets/NeonTeahouse/PageArt/PageArtCatalog.asset"));
        }
        private static FormalFinalUiPage Install(string name,Transform parent)
        {
            var prefab=Resources.Load<FormalFinalUiPage>("UI/Production/"+name);
            Assert.That(prefab,Is.Not.Null,"Run ProductionFinalUiBuilder.Build before the suite.");
            return Object.Instantiate(prefab,parent,false);
        }
        private static Day1Snapshot Completed(string outcome="fox",string ending="old-aroma")=>new Day1Snapshot
        {day=4,phase=Day1Phase.CampaignComplete,endingChoice=ending,tomoriOutcome=outcome,memoryProgress=88,empathy=57,obsession=76,finaleFlowVersion=3};

        [UnityTest]public IEnumerator SummaryUsesOnlyFinishedStateAndNeverAddsEndingChoices()
        {
            Install();var state=Completed();var original=JsonUtility.ToJson(state);
            foreach(var outcome in new[]{"partner","sheltered","fox","ashes"})
            {
                state.tomoriOutcome=outcome;view.Render(state,content);yield return Settle();
                Assert.That(summary.gameObject.activeInHierarchy,Is.True);
                Assert.That(summary.outcome.text,Is.EqualTo(CampaignFinale.OutcomeSummary(outcome)));
                Assert.That(summary.memory.text,Is.EqualTo("88 / 100"));Assert.That(summary.empathy.text,Is.EqualTo("57 / 100"));Assert.That(summary.obsession.text,Is.EqualTo("76 / 100"));
                Assert.That(view.ChoiceButtons.All(x=>!x.gameObject.activeInHierarchy),Is.True);
                Assert.That(view.AdvanceButton.gameObject.activeInHierarchy,Is.False);
                var buttons=summary.GetComponentsInChildren<Button>(true);
                Assert.That(buttons.Length,Is.EqualTo(4));
                var labels=buttons.Select(x=>x.GetComponentInChildren<Text>(true).text).ToArray();
                Assert.That(labels,Is.EquivalentTo(new[]{"回到主菜单","画廊鉴赏","演职员表","剧情回顾"}));
            }
            state.tomoriOutcome="fox";Assert.That(JsonUtility.ToJson(state),Is.EqualTo(original));
            foreach(var phase in new[]{Day1Phase.Narrative,Day1Phase.FinalChoice,Day1Phase.Ready})
            {
                var early=Completed();early.phase=phase;
                Assert.That(summary.PresentSummary(early,"不应显示","不应显示"),Is.False);
                Assert.That(summary.gameObject.activeSelf,Is.False);
                Assert.That(summary.memory.text+summary.empathy.text+summary.obsession.text,Is.Empty);
            }
            view.Render(new Day1Snapshot{phase=Day1Phase.Ready},content);yield return Settle();
            Assert.That(view.DialogueText.gameObject.activeInHierarchy,Is.True,"Original dialogue children survive summary/new-session handoff.");
        }

        [UnityTest]public IEnumerator SummaryNavigationUsesOriginalEventsAndRecapReturnsToSummary()
        {
            Install();var state=Completed();view.Render(state,content);yield return Settle();
            var menuEvents=0;var recapEvents=0;
            view.MenuOpenRequested+=()=>menuEvents++;
            view.StoryOpenRequested+=()=>{recapEvents++;view.OpenStoryRecap(Array.Empty<Day1StoryRow>());};
            Click(summary.recap);yield return Settle();view.Render(state,content);yield return Settle();
            Assert.That(recapEvents,Is.EqualTo(1));Assert.That(view.StoryVisible,Is.True);
            AssertOverlayAboveSummary(view.StoryPanel);
            Assert.That(view.StoryBackButton.GetComponentInChildren<Text>(true).text,Is.EqualTo("返回汇总"));
            Click(view.StoryBackButton);yield return Settle();Assert.That(view.StoryVisible,Is.False);
            Assert.That(summary.gameObject.activeInHierarchy,Is.True);
            view.OpenSettings();yield return Settle();view.Render(state,content);yield return Settle();
            Assert.That(view.SettingsVisible,Is.True);AssertOverlayAboveSummary(view.SettingsPanel);
            Click(view.SettingsCloseButton);yield return Settle();Assert.That(view.SettingsVisible,Is.False);
            Click(summary.menu);Assert.That(menuEvents,Is.EqualTo(1));
        }

        [UnityTest]public IEnumerator ConfirmationKeepsAllThreeOriginalActionsAndRetainsTextOnSaveFailure()
        {
            Install();var store=new DraftStore();var session=new JournalDraftSession(store);view.BindJournalDraftSession(session);
            var state=new Day1Snapshot{day=4,phase=Day1Phase.Backroom,campaignId="finaluitest",settings=new Day1Settings{autosave=false}};
            view.Render(state,content);yield return Settle();view.JournalInput.text="还有一句没有写完。";
            var continued=0;Assert.That(view.CanLeaveJournalNow(()=>continued++),Is.False);yield return Settle();
            var save=Button("SaveAndLeave");var discard=Button("DiscardAndLeave");var stay=Button("Stay");
            Assert.That(save.transform.IsChildOf(departure.transform),Is.True);
            Assert.That(discard.transform.IsChildOf(departure.transform),Is.True);Assert.That(stay.transform.IsChildOf(departure.transform),Is.True);
            Click(stay);yield return Settle();Assert.That(continued,Is.Zero);Assert.That(session.HasUnsavedChanges,Is.True);
            Assert.That(view.CanLeaveJournalNow(()=>continued++),Is.False);yield return Settle();Assert.That(Button("SaveAndLeave"),Is.SameAs(save));
            store.Fail=true;Click(save);yield return Settle();Assert.That(continued,Is.Zero);Assert.That(session.Text,Is.EqualTo("还有一句没有写完。"));
            var message=departure.Find("message").rect.GetComponentInChildren<Text>(true);
            Assert.That(message.text,Does.Contain("保存没有成功"));Assert.That(message.fontSize,Is.EqualTo(12));
            store.Fail=false;Click(save);yield return Settle();Assert.That(continued,Is.EqualTo(1));Assert.That(store.Saved,Is.EqualTo("还有一句没有写完。"));
            view.JournalInput.text="下一句暂时放下。";Assert.That(view.CanLeaveJournalNow(()=>continued++),Is.False);yield return Settle();
            var saves=store.Saves;Click(discard);yield return Settle();Assert.That(continued,Is.EqualTo(2));Assert.That(store.Saves,Is.EqualTo(saves));
        }

        [UnityTest]public IEnumerator LongNoticeFitsNativeTextAndDoesNotInterceptInput()
        {
            Install();view.Render(new Day1Snapshot{phase=Day1Phase.Ready},content);yield return Settle();
            var root=view.NoticePanel;var text=view.NoticeText;
            view.ShowNotice("茶叶还没入盏。请拖到茶盏中央，或选中茶叶后按回车放入。注水前仍可重新选择。");
            Canvas.ForceUpdateCanvases();
            Assert.That(view.NoticePanel,Is.SameAs(root));Assert.That(view.NoticeText,Is.SameAs(text));
            Assert.That(text.fontSize,Is.EqualTo(12));Assert.That(text.preferredHeight,Is.LessThanOrEqualTo(text.rectTransform.rect.height+.1f));
            Assert.That(root.GetComponentsInChildren<Graphic>(true).All(x=>!x.raycastTarget),Is.True);
            Assert.That(root.GetComponent<CanvasGroup>().blocksRaycasts,Is.False);
            Assert.That(view.NoticeDeadlineUnscaledTime-Time.unscaledTime,Is.InRange(2f,Day1View.NoticeDurationSeconds+.05f));
            view.ApplyImportedPageArt();Assert.That(text.color,Is.EqualTo(notice.theme.body));Assert.That(root.GetComponent<Image>().sprite,Is.Null);
        }

        [UnityTest]public IEnumerator ResourceFilesAloneDoNotInstallNewFinalPages()
        {
            Assert.That(Resources.Load<FormalFinalUiPage>("UI/Production/FormalCampaignSummary"),Is.Not.Null);
            view.Render(Completed(),content);yield return Settle();
            Assert.That(view.GetComponentsInChildren<FormalFinalUiPage>(true),Is.Empty);
            Assert.That(view.DialogueText.text,Does.Contain("回忆度 88"));
        }
        private Button Button(string name)=>view.GetComponentsInChildren<Button>(true).Single(x=>x.name==name);
        private void AssertOverlayAboveSummary(GameObject overlay)
        {
            Assert.That(overlay.transform.parent,Is.SameAs(summary.transform.parent));
            Assert.That(summary.transform.GetSiblingIndex(),Is.LessThan(overlay.transform.GetSiblingIndex()));
            var blocker=view.transform.Find("ModalBlocker");
            Assert.That(summary.transform.GetSiblingIndex(),Is.LessThan(blocker.GetSiblingIndex()));
        }
        private static void Click(Button button)
        {
            Assert.That(button.gameObject.activeInHierarchy&&button.IsInteractable(),Is.True,button.name);
            Canvas.ForceUpdateCanvases();var rect=(RectTransform)button.transform;
            var point=RectTransformUtility.WorldToScreenPoint(null,rect.TransformPoint(rect.rect.center));
            var pointer=new PointerEventData(EventSystem.current){position=point,button=PointerEventData.InputButton.Left};
            var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(pointer,hits);
            Assert.That(hits.Count,Is.GreaterThan(0),button.name);
            Assert.That(hits[0].gameObject==button.gameObject||hits[0].gameObject.transform.IsChildOf(button.transform),Is.True,
                button.name+" covered by "+hits[0].gameObject.name);
            ExecuteEvents.ExecuteHierarchy(hits[0].gameObject,pointer,ExecuteEvents.pointerClickHandler);
        }
        private IEnumerator Settle(){var deadline=Time.realtimeSinceStartup+2f;while(view!=null&&view.ScreenTransitionBlocked&&Time.realtimeSinceStartup<deadline)yield return null;yield return null;if(view!=null)Assert.That(view.ScreenTransitionBlocked,Is.False);}
    }
}
#endif
