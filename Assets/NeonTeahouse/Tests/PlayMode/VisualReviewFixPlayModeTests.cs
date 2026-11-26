#if UNITY_EDITOR
using System.Collections;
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
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace NeonTeahouse.Tests
{
    public sealed class VisualReviewFixPlayModeTests
    {
        private GameObject owner, events;
        private EventSystem priorEvents;
        private Day1View view;
        private Day1Content content;
        private TeaCatalog catalog;
        private FormalServicePage page;
        private TeaPreparationSession preparation;
        private Day1Snapshot state;

        [UnitySetUp] public IEnumerator SetUp()
        {
            priorEvents = EventSystem.current;
            events = new GameObject("Visual fix events", typeof(EventSystem)); EventSystem.current = events.GetComponent<EventSystem>();
            owner = new GameObject("Visual fixes", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            owner.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            owner.GetComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            owner.GetComponent<CanvasScaler>().referenceResolution = new Vector2(1920,1080);
            view = Day1View.Create(owner.transform); view.CloseMenu();
            view.ConfigurePageArt(AssetDatabase.LoadAssetAtPath<PageArtCatalog>("Assets/NeonTeahouse/PageArt/PageArtCatalog.asset"));
            content = Day1ContentLoader.Load(File.ReadAllText("Assets/NeonTeahouse/Data/day1.json"));
            catalog = TeaCatalog.Load(File.ReadAllText("Assets/NeonTeahouse/Data/tea.json"));
            view.ConfigureTeaGuidance(catalog);
            page = Object.Instantiate(Resources.Load<FormalServicePage>(FormalServicePage.ResourcePath), view.transform, false);
            preparation = new TeaPreparationSession(catalog);
            state = new Day1Snapshot { phase=Day1Phase.Brewing, observed=true, conversationResolved=true };
            yield return Settle();
        }

        [UnityTearDown] public IEnumerator TearDown()
        {
            Object.Destroy(owner); Object.Destroy(events); yield return null;
            if (priorEvents != null && priorEvents.isActiveAndEnabled) EventSystem.current = priorEvents;
        }

        [UnityTest] public IEnumerator DefaultAddonIsVisibleBeforeAnyTeaInputAndNeverChangesTheSelection()
        {
            Assert.That(state.teaPreparation, Is.Null);
            var before = JsonUtility.ToJson(state);
            view.Render(state,content); yield return Settle();
            Assert.That(preparation.AddonId, Is.EqualTo("osmanthus"));
            Assert.That(page.addons[0].GetComponentInChildren<FormalPixelBorder>().marked, Is.True);
            Assert.That(page.addons[0].GetComponentInChildren<FormalPixelBorder>().color, Is.EqualTo(page.theme.gold));
            Assert.That(page.leaves.All(x => !x.GetComponentInChildren<FormalPixelBorder>().marked), Is.True);
            Assert.That(JsonUtility.ToJson(state), Is.EqualTo(before));
            preparation.SelectAddon("honey"); state.teaPreparation=preparation.Capture();
            before=JsonUtility.ToJson(state); view.Render(state,content); yield return Settle();
            Assert.That(page.addons[0].GetComponentInChildren<FormalPixelBorder>().marked, Is.False);
            Assert.That(page.addons[1].GetComponentInChildren<FormalPixelBorder>().marked, Is.True);
            Assert.That(JsonUtility.ToJson(state), Is.EqualTo(before));
        }

        [UnityTest] public IEnumerator AuthoredLidCoversTheBowlOnlyWhileClosedAndSteeping()
        {
            Assert.That(Resources.Load<Sprite>(FormalTeaLidArt.ResourcePath), Is.Not.Null, "Run ProductionVisualFixInstaller.ApplyToLoadedScene first.");
            preparation.PlaceBase("white");
            yield return RenderPreparation(); Assert.That(page.lid.gameObject.activeSelf, Is.False);
            Assert.That(preparation.PourWater(), Is.True);
            yield return RenderPreparation(); Assert.That(page.lid.gameObject.activeSelf, Is.False);
            Assert.That(preparation.CloseLid(), Is.True);
            yield return RenderPreparation(); AssertCovered();
            Assert.That(preparation.BeginSteeping(), Is.True); preparation.Advance(.75f);
            yield return RenderPreparation(); AssertCovered();
            Assert.That(preparation.StopSteeping(), Is.True);
            yield return RenderPreparation();
            Assert.That(page.lid.gameObject.activeSelf, Is.False, "Decanting reopens the bowl before serving.");
            Assert.That(page.leavesInCup.enabled, Is.True);
            Assert.That(page.preparationAction.GetComponentInChildren<Text>().text, Is.EqualTo("奉茶"));
        }

        [UnityTest] public IEnumerator GuidanceHasAVisibleScrollbarAndReachesTheFinalInstructionWithoutCoveringText()
        {
            var guide = Object.Instantiate(Resources.Load<TeaGuidancePanel>("UI/Production/TeaGuidancePanel"), view.transform.Find("InfoPanel"), false);
            view.Render(state,content); view.OpenTeaGuidance(); yield return Settle();
            Assert.That(guide.scrollbar, Is.Not.Null); Assert.That(guide.scrollbar.gameObject.activeInHierarchy, Is.True);
            Assert.That(guide.scrollHint.gameObject.activeInHierarchy, Is.True);
            Assert.That(guide.scrollHint.text, Is.EqualTo("向下滚动查看更多"));
            Assert.That(Bounds(guide.scrollHint.rectTransform).yMax, Is.LessThanOrEqualTo(Bounds(guide.scroll.viewport).yMin));
            Assert.That(guide.body.text, Does.Contain("五、奉茶").And.Contain("回车不会出汤"));
            var original = guide.body.text;
            guide.scrollbar.value=0; yield return null; Canvas.ForceUpdateCanvases();
            Assert.That(guide.scroll.verticalNormalizedPosition, Is.EqualTo(0).Within(.01f));
            Assert.That(guide.scrollHint.text, Is.EqualTo("已到末尾，可向上回看"));
            Assert.That(guide.body.text, Is.EqualTo(original));
            var children=guide.GetComponentsInChildren<Scrollbar>(true).Length;
            var height=guide.scroll.viewport.rect.height;
            for(var i=0;i<3;i++) guide.Present(TeaGuidancePage.CurrentStep,original,false);
            Assert.That(guide.GetComponentsInChildren<Scrollbar>(true).Length, Is.EqualTo(children));
            Assert.That(guide.scroll.viewport.rect.height, Is.EqualTo(height));
        }

        [UnityTest] public IEnumerator JournalPromptKeepsItsOriginalWordsWithoutAQuestionMarkOnlyLine()
        {
            var journal=Object.Instantiate(Resources.Load<FormalArchivePage>("UI/Production/FormalJournalPage"),view.BackroomPanel.transform,false);
            view.RefreshFormalArchivePages();
            state=new Day1Snapshot {phase=Day1Phase.Backroom};
            view.Render(state,content); yield return Settle();
            view.BackroomJournalButton.onClick.Invoke(); yield return Settle();
            var prompt=journal.notesContent.GetComponentsInChildren<Text>(true).Single(x=>x.text==content.backroom.journalPrompt);
            var notes=journal.notesContent.GetComponentInParent<ScrollRect>();
            Assert.That(notes.verticalScrollbarVisibility, Is.EqualTo(ScrollRect.ScrollbarVisibility.AutoHideAndExpandViewport));
            Canvas.ForceUpdateCanvases(); LayoutRebuilder.ForceRebuildLayoutImmediate(journal.notesContent); yield return null;
            var generator=new TextGenerator(); var settings=prompt.GetGenerationSettings(new Vector2(prompt.rectTransform.rect.width,1000));
            generator.Populate(prompt.text,settings);
            foreach(var line in generator.lines)
            {
                var next=generator.lines.FirstOrDefault(x=>x.startCharIdx>line.startCharIdx).startCharIdx;
                var text=prompt.text.Substring(line.startCharIdx,(next==0?prompt.text.Length:next)-line.startCharIdx).Trim();
                Assert.That(text, Is.Not.EqualTo("？"));
            }
            Assert.That(prompt.text, Is.EqualTo(content.backroom.journalPrompt));
        }

        private IEnumerator RenderPreparation()
        { state.teaPreparation=preparation.Capture();var before=JsonUtility.ToJson(state);view.Render(state,content);yield return Settle();Assert.That(JsonUtility.ToJson(state),Is.EqualTo(before)); }
        private void AssertCovered()
        {
            Assert.That(page.lid.gameObject.activeInHierarchy && page.lid.enabled,Is.True);
            Assert.That(page.lid.sprite.rect,Is.EqualTo(new Rect(0,0,60,50))); Assert.That(page.lid.color,Is.EqualTo(Color.white));
            Assert.That(page.lid.rectTransform.anchoredPosition,Is.EqualTo(page.cupArt.rectTransform.anchoredPosition));
            Assert.That(page.lid.rectTransform.rect.size,Is.EqualTo(page.cupArt.rectTransform.rect.size));
            Assert.That(page.lid.preserveAspect,Is.True); Assert.That(page.lid.raycastTarget,Is.False);
            Assert.That(page.leavesInCup.enabled,Is.False,"Leaves cannot render through a closed lid.");
        }
        private IEnumerator Settle()
        { yield return null;var until=Time.realtimeSinceStartup+2;while(view.ScreenTransitionBlocked&&Time.realtimeSinceStartup<until)yield return null;yield return null;Canvas.ForceUpdateCanvases(); }
        private static Rect Bounds(RectTransform rect)
        { var points=new Vector3[4];rect.GetWorldCorners(points);return Rect.MinMaxRect(points.Min(x=>x.x),points.Min(x=>x.y),points.Max(x=>x.x),points.Max(x=>x.y)); }
    }
}
#endif
