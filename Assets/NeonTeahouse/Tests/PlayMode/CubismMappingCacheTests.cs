#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Live2D.Cubism.Core;
using Live2D.Cubism.Framework.Motion;
using Live2D.Cubism.Framework.MotionFade;
using NeonTeahouse.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace NeonTeahouse.Tests
{
    public sealed class CubismMappingCacheTests
    {
        private readonly List<Object> owned = new List<Object>();
        private GameObject host;
        private GameObject root;
        private CharacterModelProfile profile;
        private CubismCharacterPresenter presenter;
        private CubismMotionController controller;
        private CubismFadeController fadeController;
        private CharacterMotionBinding idle;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            var imported = AssetDatabase.LoadAssetAtPath<CharacterModelProfile>(
                "Assets/NeonTeahouse/Characters/taki/CharacterModelProfile.asset");
            Assert.That(imported, Is.Not.Null);
            profile = Object.Instantiate(imported);
            owned.Add(profile);
            profile.motions = Array.ConvertAll(imported.motions, value => value == null ? null :
                new CharacterMotionBinding { tag = value.tag, clip = value.clip, fade = value.fade });
            root = Object.Instantiate(profile.modelPrefab);
            root.SetActive(true);
            controller = root.GetComponentInChildren<CubismMotionController>(true);
            fadeController = root.GetComponentInChildren<CubismFadeController>(true);
            host = new GameObject("Cubism mapping cache regression");
            presenter = host.AddComponent<CubismCharacterPresenter>();
            presenter.Bind(profile, root);
            presenter.Show();
            var deadline = Time.realtimeSinceStartup + 5f;
            while (!root.GetComponentInChildren<CubismModel>().IsRevived || !presenter.CanServe(profile.idleTag))
            {
                Assert.That(Time.realtimeSinceStartup, Is.LessThan(deadline));
                yield return null;
            }
            Assert.That(profile.TryGetMotion(profile.idleTag, out idle), Is.True);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (host != null) Object.Destroy(host);
            yield return null;
            if (root != null) Object.Destroy(root);
            foreach (var value in owned) if (value != null) Object.Destroy(value);
            owned.Clear();
            yield return null;
        }

        [Test]
        public void RepeatedReadyAndServingQueriesDoNotAllocateEventArrays()
        {
            Query(32); // Warm managed/JIT paths before measuring this thread, with no intervening frame.
            var before = GC.GetAllocatedBytesForCurrentThread();
            var accepted = Query(256);
            var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
            Assert.That(accepted, Is.EqualTo(256 * 3));
            TestContext.Progress.WriteLine("256 ready/serve/motion query groups allocated " + allocated + " bytes.");
            Assert.That(allocated, Is.LessThan(8192),
                "Steady readiness queries must reuse mapping validation instead of copying AnimationClip.events.");
        }

        [Test]
        public void RepeatedQueriesReuseTheValidatedMapping()
        {
            Query(1);
            var reads = Counter("MotionEventReadCount");
            var validations = Counter("MotionMappingValidationCount");
            Query(256);
            Assert.That(Counter("MotionEventReadCount"), Is.EqualTo(reads));
            Assert.That(Counter("MotionMappingValidationCount"), Is.EqualTo(validations));
        }

        [Test]
        public void ReplacingFadeListOrArraysInvalidatesBothSuccessAndFailure()
        {
            var source = fadeController.CubismFadeMotionList;
            var replacement = Object.Instantiate(source);
            owned.Add(replacement);
            replacement.MotionInstanceIds = Array.Empty<int>();
            replacement.CubismFadeMotionObjects = Array.Empty<CubismFadeMotionData>();
            fadeController.CubismFadeMotionList = replacement;
            Assert.That(presenter.CanPlayMotion(idle.tag), Is.False);
            replacement.MotionInstanceIds = (int[])source.MotionInstanceIds.Clone();
            replacement.CubismFadeMotionObjects = (CubismFadeMotionData[])source.CubismFadeMotionObjects.Clone();
            Assert.That(presenter.CanPlayMotion(idle.tag), Is.True);
            var validated = Counter("MotionMappingValidationCount");
            Query(16);
            Assert.That(Counter("MotionMappingValidationCount"), Is.EqualTo(validated));
        }

        [Test]
        public void ReplacingFadeListRequiresNewSdkLayersBeforePlayback()
        {
            var replacement = Object.Instantiate(fadeController.CubismFadeMotionList);
            owned.Add(replacement);
            fadeController.CubismFadeMotionList = replacement;
            Assert.That(presenter.CanPlayMotion(idle.tag), Is.True, "The new configured mapping itself is valid.");
            Assert.That(presenter.CanServe(idle.tag), Is.False,
                "An existing SDK layer still owns the old list and must not receive requests for a replacement list.");
            var version = presenter.MotionRequestVersion;
            presenter.PlayIdle();
            Assert.That(presenter.MotionRequestVersion, Is.EqualTo(version));
            presenter.Bind(profile, root);
            presenter.Show();
            Assert.That(presenter.CanServe(idle.tag), Is.False,
                "Rebinding the same active controller does not replace its old SDK layers or their list.");
            controller.enabled = false;
            controller.enabled = true;
            fadeController.Refresh();
            Assert.That(presenter.CanServe(idle.tag), Is.True);
            presenter.PlayIdle();
            Assert.That(presenter.MotionRequestVersion, Is.EqualTo(version + 1));
        }

        [UnityTest]
        public IEnumerator FirstBindAfterListReplacementRejectsOldLayerAndThenPlaysTheNewFade()
        {
            Object.Destroy(presenter);
            yield return null; // Release the old presenter without rebuilding the model's SDK layers.
            var oldLayer = controller.GetFadeStates()[0];
            var alternateFade = ReplaceIdleFadeList();
            presenter = host.AddComponent<CubismCharacterPresenter>();
            presenter.Bind(profile, root);
            presenter.Show();
            Assert.That(controller.GetFadeStates()[0], Is.SameAs(oldLayer));
            AssertStaleLayerRejectsRequests();
            RestartAndAssertAlternateFade(alternateFade);
        }

        [Test]
        public void LayerRestartBeforeUnobservedListReplacementRejectsOldSourceAndThenPlaysTheNewFade()
        {
            controller.enabled = false;
            controller.enabled = true; // This new layer captured A; do not query the presenter yet.
            var unobservedLayer = controller.GetFadeStates()[0];
            var alternateFade = ReplaceIdleFadeList();
            AssertStaleLayerRejectsRequests();
            Assert.That(controller.GetFadeStates()[0], Is.SameAs(unobservedLayer));
            RestartAndAssertAlternateFade(alternateFade);
        }

        private CubismFadeMotionData ReplaceIdleFadeList()
        {
            var oldFade = idle.fade;
            var alternateFade = Object.Instantiate(oldFade);
            owned.Add(alternateFade);
            var alternateList = Object.Instantiate(fadeController.CubismFadeMotionList);
            owned.Add(alternateList);
            alternateList.MotionInstanceIds = (int[])alternateList.MotionInstanceIds.Clone();
            alternateList.CubismFadeMotionObjects = (CubismFadeMotionData[])alternateList.CubismFadeMotionObjects.Clone();
            var replaced = 0;
            for (var index = 0; index < alternateList.CubismFadeMotionObjects.Length; index++)
                if (alternateList.CubismFadeMotionObjects[index] == oldFade)
                {
                    alternateList.CubismFadeMotionObjects[index] = alternateFade;
                    replaced++;
                }
            Assert.That(replaced, Is.GreaterThan(0));
            // Same clip and InstanceId, different valid fade: SDK records distinguish A from B.
            idle.fade = alternateFade;
            fadeController.CubismFadeMotionList = alternateList;
            return alternateFade;
        }

        private void AssertStaleLayerRejectsRequests()
        {
            Assert.That(presenter.CanPlayMotion(idle.tag), Is.True);
            Assert.That(presenter.IsReady, Is.False);
            Assert.That(presenter.CanServe(idle.tag), Is.False);
            var version = presenter.MotionRequestVersion;
            var records = controller.GetFadeStates()[0].GetPlayingMotions();
            var previousCount = records.Count;
            var begins = 0;
            Action<int> onBegin = id => begins++;
            controller.AnimationBeginHandler += onBegin;
            try { for (var index = 0; index < 8; index++) presenter.PlayIdle(); }
            finally { controller.AnimationBeginHandler -= onBegin; }
            Assert.That(begins, Is.Zero, "Reject before entering SDK playback against the wrong source list.");
            Assert.That(records.Count, Is.EqualTo(previousCount));
            Assert.That(presenter.MotionRequestVersion, Is.EqualTo(version));
        }

        private void RestartAndAssertAlternateFade(CubismFadeMotionData alternateFade)
        {
            controller.enabled = false;
            controller.enabled = true;
            fadeController.Refresh();
            Assert.That(presenter.CanServe(idle.tag), Is.True);
            var version = presenter.MotionRequestVersion;
            presenter.PlayIdle();
            Assert.That(presenter.MotionRequestVersion, Is.EqualTo(version + 1));
            var records = controller.GetFadeStates()[0].GetPlayingMotions();
            Assert.That(records, Is.Not.Empty);
            Assert.That(records[records.Count - 1].Motion, Is.SameAs(alternateFade),
                "Require the new list B's actual fade, even though A and B share the InstanceId.");
        }

        [Test]
        public void ExplicitRefreshRevalidatesClipEventsAndRepairsCachedFailure()
        {
            var clip = Object.Instantiate(idle.clip);
            owned.Add(clip);
            var events = clip.events;
            clip.events = Array.Empty<AnimationEvent>();
            idle.clip = clip;
            Assert.That(presenter.CanPlayMotion(idle.tag), Is.False);
            var reads = Counter("MotionEventReadCount");
            for (var index = 0; index < 32; index++) Assert.That(presenter.CanPlayMotion(idle.tag), Is.False);
            Assert.That(Counter("MotionEventReadCount"), Is.EqualTo(reads), "Invalid resources must not be retried every query.");
            clip.events = events;
            RefreshMappings();
            Assert.That(presenter.CanPlayMotion(idle.tag), Is.True);
            presenter.PlayIdle();
            Assert.That(presenter.CurrentMotionTag, Is.EqualTo(idle.tag));
            Assert.That(controller.GetFadeStates()[0].GetPlayingMotions(), Is.Not.Empty);
        }

        [Test]
        public void ExplicitRefreshDetectsInPlaceFadeListMutation()
        {
            var list = Object.Instantiate(fadeController.CubismFadeMotionList);
            owned.Add(list);
            list.MotionInstanceIds = (int[])list.MotionInstanceIds.Clone();
            list.CubismFadeMotionObjects = (CubismFadeMotionData[])list.CubismFadeMotionObjects.Clone();
            fadeController.CubismFadeMotionList = list;
            Assert.That(presenter.CanPlayMotion(idle.tag), Is.True);
            var eventId = 0;
            foreach (var entry in idle.clip.events) if (entry.functionName == "InstanceId") eventId = entry.intParameter;
            var index = Array.IndexOf(list.MotionInstanceIds, eventId);
            Assert.That(index, Is.GreaterThanOrEqualTo(0));
            list.CubismFadeMotionObjects[index] = null;
            RefreshMappings();
            Assert.That(presenter.CanPlayMotion(idle.tag), Is.False);
            list.CubismFadeMotionObjects[index] = idle.fade;
            RefreshMappings();
            Assert.That(presenter.CanPlayMotion(idle.tag), Is.True);
        }

        [Test]
        public void ReplacingFadeCurveArraysRevalidatesInvalidDataWithoutReadingEventsEveryQuery()
        {
            var fade = Object.Instantiate(idle.fade);
            owned.Add(fade);
            var list = Object.Instantiate(fadeController.CubismFadeMotionList);
            owned.Add(list);
            list.CubismFadeMotionObjects = (CubismFadeMotionData[])list.CubismFadeMotionObjects.Clone();
            for (var index = 0; index < list.CubismFadeMotionObjects.Length; index++)
                if (list.CubismFadeMotionObjects[index] == idle.fade) list.CubismFadeMotionObjects[index] = fade;
            idle.fade = fade;
            fadeController.CubismFadeMotionList = list;
            Assert.That(presenter.CanPlayMotion(idle.tag), Is.True);
            var curves = fade.ParameterCurves;
            fade.ParameterCurves = Array.Empty<AnimationCurve>();
            Assert.That(presenter.CanPlayMotion(idle.tag), Is.False);
            var reads = Counter("MotionEventReadCount");
            for (var index = 0; index < 32; index++) Assert.That(presenter.CanPlayMotion(idle.tag), Is.False);
            Assert.That(Counter("MotionEventReadCount"), Is.EqualTo(reads));
            fade.ParameterCurves = curves;
            Assert.That(presenter.CanPlayMotion(idle.tag), Is.True);
        }

        [Test]
        public void RejectedSdkRequestStopsRetriesUntilExplicitRefresh()
        {
            var version = presenter.MotionRequestVersion;
            var layers = controller.LayerCount;
            try
            {
                // The public layer exists but the SDK rejects a layer outside LayerCount.
                // This exercises a real public PlayAnimation rejection without a mock controller.
                controller.LayerCount = 0;
                presenter.PlayIdle();
                Assert.That(presenter.MotionRequestVersion, Is.EqualTo(version));
                Assert.That(presenter.CanPlayMotion(idle.tag), Is.False);
                Assert.That(presenter.IsReady, Is.False, "The stage can now select its same-identity static fallback.");
                var reads = Counter("MotionEventReadCount");
                var rejectedSdkCalls = 0;
                Application.LogCallback count = (message, stack, kind) =>
                {
                    if (message == "can't start motion.") rejectedSdkCalls++;
                };
                Application.logMessageReceived += count;
                try { for (var index = 0; index < 32; index++) presenter.PlayIdle(); }
                finally { Application.logMessageReceived -= count; }
                Assert.That(rejectedSdkCalls, Is.Zero, "A rejected mapping must not re-enter the SDK every stage Tick.");
                Assert.That(Counter("MotionEventReadCount"), Is.EqualTo(reads));
            }
            finally { controller.LayerCount = layers; }
            RefreshMappings();
            Assert.That(presenter.IsReady, Is.True);
            presenter.PlayIdle();
            Assert.That(presenter.MotionRequestVersion, Is.EqualTo(version + 1));
        }

        [UnityTest]
        public IEnumerator RestartedLayerAndSameRootRebindRevalidateAndAcceptPlayback()
        {
            var reads = Counter("MotionEventReadCount");
            var oldLayer = controller.GetFadeStates()[0];
            controller.enabled = false;
            Assert.That(presenter.CanServe(idle.tag), Is.False);
            controller.enabled = true;
            fadeController.Refresh();
            Assert.That(controller.GetFadeStates()[0], Is.Not.SameAs(oldLayer));
            Assert.That(presenter.CanServe(idle.tag), Is.True);
            Assert.That(Counter("MotionEventReadCount"), Is.GreaterThan(reads));
            presenter.PlayIdle();
            Assert.That(controller.GetFadeStates()[0].GetPlayingMotions(), Is.Not.Empty);
            reads = Counter("MotionEventReadCount");
            presenter.Bind(profile, root);
            presenter.Show();
            Assert.That(presenter.CanServe(idle.tag), Is.True);
            Assert.That(Counter("MotionEventReadCount"), Is.GreaterThan(reads));
            presenter.PlayIdle();
            Assert.That(presenter.CurrentMotionTag, Is.EqualTo(idle.tag));
            yield return null;
        }

        [UnityTest]
        public IEnumerator HiddenModelRecoversAfterShowWithoutCachingInactiveStateAsMappingFailure()
        {
            presenter.Hide();
            Assert.That(presenter.CanPlayMotion(idle.tag), Is.True);
            Assert.That(presenter.CanServe(idle.tag), Is.False);
            presenter.Show();
            yield return null;
            Assert.That(presenter.CanServe(idle.tag), Is.True);
            presenter.PlayIdle();
            Assert.That(presenter.CurrentMotionTag, Is.EqualTo(idle.tag));
        }

        [UnityTest]
        public IEnumerator UnrevivedModelCanPrepareMappingsAndRecoverAfterShow()
        {
            presenter.Hide();
            var model = root.GetComponentInChildren<CubismModel>(true);
            CubismModel.ResetNonSerializedFields(model);
            Assert.That(model.IsRevived, Is.False);
            profile.motionControlsExpression = false; // Do not revive via persistent-parameter Configure.
            presenter.Bind(profile, root);
            Assert.That(model.IsRevived, Is.False);
            Assert.That(presenter.CanServe(idle.tag), Is.False);
            Assert.That(presenter.CanPlayMotion(idle.tag), Is.True);
            var reads = Counter("MotionEventReadCount");
            presenter.Show();
            yield return null;
            Assert.That(model.IsRevived, Is.True);
            Assert.That(presenter.CanServe(idle.tag), Is.True);
            Assert.That(Counter("MotionEventReadCount"), Is.GreaterThan(reads));
            presenter.PlayIdle();
            Assert.That(presenter.CurrentMotionTag, Is.EqualTo(idle.tag));
        }

        [UnityTest]
        public IEnumerator DestroyedClipInvalidatesCachedSuccessWithoutRetryingEventReads()
        {
            var clip = Object.Instantiate(idle.clip);
            owned.Add(clip);
            idle.clip = clip;
            Assert.That(presenter.CanPlayMotion(idle.tag), Is.True);
            var reads = Counter("MotionEventReadCount");
            Object.Destroy(clip);
            yield return null;
            Assert.That(presenter.CanPlayMotion(idle.tag), Is.False);
            Assert.That(presenter.IsReady, Is.False);
            Assert.That(presenter.CanServe(idle.tag), Is.False);
            Query(32);
            Assert.That(Counter("MotionEventReadCount"), Is.EqualTo(reads));
        }

        [UnityTest]
        public IEnumerator RebindingDifferentProfileAndRootUsesTheNewControllerAndConfiguredIdle()
        {
            var registry = AssetDatabase.LoadAssetAtPath<CharacterModelRegistry>(
                "Assets/NeonTeahouse/Characters/CharacterModelRegistry.asset");
            var imported = registry.FindSpeaker("长崎素世");
            Assert.That(imported, Is.Not.Null);
            var next = Object.Instantiate(imported);
            owned.Add(next);
            owned.Add(root);
            root = Object.Instantiate(next.modelPrefab);
            var reads = Counter("MotionEventReadCount");
            presenter.Bind(next, root);
            presenter.Show();
            yield return null;
            Assert.That(presenter.Profile, Is.SameAs(next));
            Assert.That(presenter.CanServe(next.idleTag), Is.True);
            Assert.That(Counter("MotionEventReadCount"), Is.GreaterThan(reads));
            presenter.PlayIdle();
            next.TryGetMotion(next.idleTag, out var nextIdle);
            var records = root.GetComponentInChildren<CubismMotionController>().GetFadeStates()[0].GetPlayingMotions();
            Assert.That(records, Is.Not.Empty);
            Assert.That(records[records.Count - 1].Motion, Is.SameAs(nextIdle.fade));
        }

        private int Query(int count)
        {
            var accepted = 0;
            for (var index = 0; index < count; index++)
            {
                if (presenter.IsReady) accepted++;
                if (presenter.CanServe(idle.tag)) accepted++;
                if (presenter.CanPlayMotion(idle.tag)) accepted++;
            }
            return accepted;
        }

        private int Counter(string name)
        {
            var property = typeof(CubismCharacterPresenter).GetProperty(name, BindingFlags.Public | BindingFlags.Instance);
            Assert.That(property, Is.Not.Null, "Expose actual validation/event-read counts to verify cache reuse.");
            return (int)property.GetValue(presenter);
        }

        private void RefreshMappings()
        {
            var method = typeof(CubismCharacterPresenter).GetMethod("RefreshMotionMappings", BindingFlags.Public | BindingFlags.Instance);
            Assert.That(method, Is.Not.Null, "In-place resource edits require an explicit refresh boundary.");
            method.Invoke(presenter, null);
        }
    }
}
#endif
