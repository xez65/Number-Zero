#if UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace NeonTeahouse.ReleaseReadiness.Tests
{
    public sealed class DialogueRevealSamplePlaybackTests
    {
        private GameObject instance;
        private ServiceComparisonSample sample;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/NeonTeahouse/ReleaseReadiness/Prefabs/SoyoServiceComparison.prefab");
            Assert.That(prefab, Is.Not.Null, "Build the existing sample prefab before running its integration tests.");
            instance = Object.Instantiate(prefab);
            sample = instance.GetComponent<ServiceComparisonSample>();
            sample.dialogueGraphemesPerSecond = 1;
            // Natural engine lifecycle only: Start/Update are never sent or reflected.
            for (var frame = 0; sample.Flow == null && frame < 30; frame++) yield return null;
            Assert.That(sample.Flow, Is.Not.Null);
            Assert.That(sample.Dialogue.State.Generation, Is.GreaterThan(0));
            sample.portrait.SelectCandidate(PortraitCandidate.PixelAtlas);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (instance != null) Object.Destroy(instance);
            yield return null;
            instance = null;
            sample = null;
        }

        [UnityTest]
        public IEnumerator SampleContinueButtonCompletesTextBeforeAdvancingTheRealFlow()
        {
            sample.SelectState(ServiceSampleState.Conversation);
            var before = sample.Flow.Snapshot.narrativeCursor.nodeId;
            Assert.That(sample.Dialogue.State.IsComplete, Is.False);
            sample.mainButton.onClick.Invoke();
            Assert.That(sample.Dialogue.State.IsComplete, Is.True);
            Assert.That(sample.portrait.MouthOpen, Is.False);
            Assert.That(sample.Flow.Snapshot.narrativeCursor.nodeId, Is.EqualTo(before));
            yield return null;
            Assert.That(sample.portrait.MouthOpen, Is.False, "A later natural frame must not restart the completed mouth loop.");
            sample.mainButton.onClick.Invoke();
            Assert.That(sample.Flow.Snapshot.narrativeCursor.nodeId, Is.Not.EqualTo(before));
        }

        [UnityTest]
        public IEnumerator OpeningTheSamplesReviewPanelPausesBothLettersAndMouth()
        {
            sample.SelectState(ServiceSampleState.Conversation);
            sample.Dialogue.SetVisibleProgress(2, .5);
            Assert.That(sample.portrait.MouthOpen, Is.True);
            var before = sample.Dialogue.State.NormalizedProgress;
            sample.SetReviewControlsVisible(true);
            Assert.That(sample.Dialogue.State.IsPaused, Is.True);
            Assert.That(sample.portrait.MouthOpen, Is.False);
            yield return null;
            yield return null;
            Assert.That(sample.Dialogue.State.NormalizedProgress, Is.EqualTo(before));
            Assert.That(sample.portrait.MouthOpen, Is.False);
            sample.SetReviewControlsVisible(false);
            Assert.That(sample.Dialogue.State.IsPaused, Is.False);
            Assert.That(sample.Dialogue.State.NormalizedProgress, Is.EqualTo(before));
            yield return null;
            Assert.That(sample.Dialogue.State.NormalizedProgress, Is.GreaterThan(before));
        }
    }
}
#endif
