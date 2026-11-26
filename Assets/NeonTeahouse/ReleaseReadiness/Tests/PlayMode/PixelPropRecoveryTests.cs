#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using NeonTeahouse.Content;
using NeonTeahouse.Flow;
using NeonTeahouse.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace NeonTeahouse.ReleaseReadiness.Tests
{
    public sealed class PixelPropRecoveryTests
    {
        private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        private GameObject canvas, stageRoot, bootstrapRoot;
        private Day1View view;
        private CharacterStagePresenter stage;
        private Day1Content content;
        private Day1Snapshot state;
        private const string BoxNode = "day2.opening.b37f7d0a66e6.1";
        private const string CupNode = "day1.post-tea.e54aca1bcd19.1";
        private const string CupListen = "day1.post-tea.4064d9bc536a.1";

        [UnityTearDown] public IEnumerator TearDown()
        {
            if (bootstrapRoot != null) Object.Destroy(bootstrapRoot);
            if (stageRoot != null) Object.Destroy(stageRoot);
            if (canvas != null) Object.Destroy(canvas);
            yield return null;
        }

        [UnityTest] public IEnumerator MenuReturnKeepsCupListenProgressAndDoesNotGrowTextureLeases()
        {
            yield return Setup(1, "day1.post-tea", CupListen, CupNode);
            var actor = Actor("suyo");
            Assert.That(actor.CurrentAction, Is.EqualTo("Behavior_listen_HoldCup"));
            yield return new WaitForSecondsRealtime(.23f);
            var leaseCount = PixelCharacterPortrait.LoadedTextureCount;
            for (var i = 0; i < 2; i++)
            {
                var elapsed = Elapsed(actor);
                OpenMenuThroughBootstrap();
                Assert.That(actor.Ready, Is.False);
                yield return new WaitForSecondsRealtime(.15f);
                view.CloseMenu(); view.Render(state, content);
                stage.Refresh(state, content, view, null);
                Assert.That(actor.MouthOpen, Is.False);
                Assert.That(actor.CurrentAction, Is.EqualTo("Behavior_listen_HoldCup"));
                Assert.That(Elapsed(actor), Is.EqualTo(elapsed).Within(.05f));
                yield return null;
                Assert.That(PixelCharacterPortrait.LoadedTextureCount, Is.EqualTo(leaseCount));
            }
        }

        [UnityTest] public IEnumerator MenuDuringBoxContactResumesInsteadOfRestartingOrFinishingDuringCover()
        {
            yield return Setup(2, "day2.opening", BoxNode);
            var actor = Actor("eri");
            Assert.That(actor.CurrentAction, Is.EqualTo("Contact_box_hold"));
            yield return new WaitForSecondsRealtime(.3f);
            var before = Elapsed(actor);
            OpenMenuThroughBootstrap();
            yield return new WaitForSecondsRealtime(.2f);
            view.CloseMenu(); view.Render(state, content); stage.Refresh(state, content, view, null);
            Assert.That(actor.CurrentAction, Is.EqualTo("Contact_box_hold"));
            Assert.That(Elapsed(actor), Is.EqualTo(before).Within(.05f));
            // Bootstrap's continue handler forces an expression refresh after restoring the view.
            stage.Refresh(state, content, view, null, true);
            yield return null;
            Assert.That(actor.CurrentAction, Is.EqualTo("Contact_box_hold"));
            Assert.That(Elapsed(actor), Is.LessThan(before + .15f));
        }

        [UnityTest] public IEnumerator ColdReadyUsesTheReadNativeBoxDirectiveWithoutChangingTheSave()
        {
            yield return Setup(2, null, null, BoxNode);
            var before = JsonUtility.ToJson(state);
            var actor = Actor("eri");
            Assert.That(actor.CurrentAction, Is.EqualTo("BoxIdle"));
            for (var i = 0; i < 3; i++) { stage.Refresh(state, content, view, null); yield return null; }
            Assert.That(actor.CurrentAction, Is.EqualTo("BoxIdle"));
            Assert.That(JsonUtility.ToJson(state), Is.EqualTo(before));
            Assert.That(actor.MouthOpen, Is.False);
        }

        [UnityTest] public IEnumerator UnreadBoxDirectiveDoesNotCreateABoxInReady()
        {
            yield return Setup(2, null, null);
            Assert.That(Actor("eri").CurrentAction, Is.EqualTo("Idle"));
        }

        [UnityTest] public IEnumerator NewCampaignAtTheSameNodeDoesNotBorrowTheCoveredCup()
        {
            yield return Setup(1, "day1.post-tea", CupListen, CupNode);
            Assert.That(Actor("suyo").CurrentAction, Is.EqualTo("Behavior_listen_HoldCup"));
            Actor("suyo").SetTearsWet(true); Actor("suyo").SetFocusLost(true);
            OpenMenuThroughBootstrap();
            state = state.Clone(); state.campaignId = "new-campaign"; state.readNarrativeNodes.Clear();
            view.CloseMenu(); view.Render(state, content); stage.Refresh(state, content, view, null);
            yield return null;
            Assert.That(Actor("suyo").CurrentAction, Is.EqualTo("Behavior_listen"));
            Assert.That(Actor("suyo").TearsWet, Is.False);
            Assert.That(Actor("suyo").FocusLost, Is.False);
        }

        [UnityTest] public IEnumerator SettingsWithoutDisplayModeChangeKeepsTheSameActionClock()
        {
            yield return Setup(2, "day2.opening", BoxNode);
            var actor = Actor("eri");
            yield return new WaitForSecondsRealtime(.2f);
            view.OpenSettings(); stage.Refresh(state, content, view, null);
            yield return null;
            var before = Elapsed(actor);
            yield return new WaitForSecondsRealtime(.15f);
            Assert.That(Elapsed(actor), Is.EqualTo(before).Within(.02f));
            Assert.That(actor.MouthOpen, Is.False);
            view.CloseSettings(); stage.Refresh(state, content, view, null);
            Assert.That(Actor("eri"), Is.SameAs(actor));
            Assert.That(actor.CurrentAction, Is.EqualTo("Contact_box_hold"));
            Assert.That(Elapsed(actor), Is.EqualTo(before).Within(.02f));
        }

        [UnityTest] public IEnumerator DisplayModeChangeUsesStaticIdleThenProjectsTheReadBox()
        {
            yield return Setup(2, null, null, BoxNode);
            Assert.That(Actor("eri").CurrentAction, Is.EqualTo("BoxIdle"));
            state.settings.presenterMode = PresenterMode.StaticOnly;
            view.Render(state, content); stage.Refresh(state, content, view, null);
            yield return null;
            Assert.That(Actor("eri").AnimationEnabled, Is.False);
            Assert.That(Actor("eri").CurrentAction, Is.EqualTo("Idle"));
            state.settings.presenterMode = PresenterMode.FramePrimary;
            view.Render(state, content); stage.Refresh(state, content, view, null);
            yield return null;
            Assert.That(Actor("eri").AnimationEnabled, Is.True);
            Assert.That(Actor("eri").CurrentAction, Is.EqualTo("BoxIdle"));
        }

        [UnityTest] public IEnumerator AReadFlashbackBoundaryPreventsPreviousPresentDayCupProjection()
        {
            yield return Setup(1, "day1.post-tea", "day1.post-tea.4f811533295a.1",
                CupNode, "day1.post-tea.3ccd62ed8058.1");
            Assert.That(Actor("suyo").CurrentAction, Is.EqualTo("Idle"));
        }

        [UnityTest] public IEnumerator ColdLetterHistoryResolvesTheContextVariantWithoutOpeningTheLetterAgain()
        {
            yield return Setup(2, "day2.post-tea", "day2.post-tea.e06135ef8cab.1",
                "day2.post-tea.e70a43b37b4e.1");
            Assert.That(Actor("eri").CurrentAction, Is.EqualTo("Behavior_listen_Letter"));
        }

        private IEnumerator Setup(int day, string sequence, string node, params string[] read)
        {
            canvas = new GameObject("Prop recovery canvas", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
            canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            view = Day1View.Create(canvas.transform); view.CloseMenu();
            content = Day1ContentLoader.Load(File.ReadAllText("Assets/NeonTeahouse/Data/day" + day + ".json"), DayContentShape.ForDay(day));
            FourDayNarrativeContent.Load(File.ReadAllText("Assets/NeonTeahouse/Data/four-day-narrative.json")).Attach(content, day);
            state = new Day1Snapshot { campaignId = "pixel-prop-recovery", day = day, grade = "A",
                phase = node == null ? Day1Phase.Ready : Day1Phase.Narrative,
                narrativeCursor = node == null ? null : new NarrativeCursor { sequenceId = sequence, nodeId = node } };
            state.readNarrativeNodes.AddRange(read);
            view.Render(state, content);
            var deadline = Time.realtimeSinceStartup + 2;
            while (view.ScreenTransitionBlocked && Time.realtimeSinceStartup < deadline) yield return null;
            stageRoot = new GameObject("Prop recovery stage"); stage = stageRoot.AddComponent<CharacterStagePresenter>();
            var registry = AssetDatabase.LoadAssetAtPath<CharacterModelRegistry>("Assets/NeonTeahouse/Characters/CharacterModelRegistry.asset");
            Assert.That(registry, Is.Not.Null); stage.Configure(registry); stage.EnableNativePixelCharacters(true);
            stage.Refresh(state, content, view, null);
            yield return null; yield return null;
            // The menu tests intentionally use completed text so restoration must start closed.
            typeof(Day1View).GetMethod("CompleteRevealingDialogue", Private).Invoke(view, null);
        }

        private PixelCharacterPortrait Actor(string id) => view.GetComponentsInChildren<PixelCharacterPortrait>(true)
            .Single(x => x.CharacterId == id && x.gameObject.activeInHierarchy);
        private static float Elapsed(PixelCharacterPortrait actor) =>
            (float)typeof(PixelCharacterPortrait).GetField("elapsed", Private).GetValue(actor);

        private void OpenMenuThroughBootstrap()
        {
            if (bootstrapRoot == null) { bootstrapRoot = new GameObject("Inactive menu owner"); bootstrapRoot.SetActive(false); }
            var bootstrap = bootstrapRoot.GetComponent<Day1Bootstrap>() ?? bootstrapRoot.AddComponent<Day1Bootstrap>();
            typeof(Day1Bootstrap).GetField("view", Private).SetValue(bootstrap, view);
            typeof(Day1Bootstrap).GetField("characterStage", Private).SetValue(bootstrap, stage);
            typeof(Day1Bootstrap).GetMethod("OnMenuOpenRequested", Private).Invoke(bootstrap, null);
        }
    }
}
#endif
