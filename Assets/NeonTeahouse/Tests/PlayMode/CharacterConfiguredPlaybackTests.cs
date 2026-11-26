#if UNITY_EDITOR
using System.Collections;
using Live2D.Cubism.Core;
using Live2D.Cubism.Framework;
using Live2D.Cubism.Framework.Expression;
using Live2D.Cubism.Framework.Motion;
using NeonTeahouse.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace NeonTeahouse.Tests
{
    [DefaultExecutionOrder(32000)]
    public sealed class CharacterParameterObservation : MonoBehaviour
    {
        public CubismParameter Parameter;
        public float Value { get; private set; }
        public int Frame { get; private set; } = -1;

        private void LateUpdate()
        {
            if (Parameter == null) return;
            Value = Parameter.Value;
            Frame = Time.frameCount;
        }
    }

    public sealed class CharacterConfiguredPlaybackTests
    {
        private const string RegistryPath = "Assets/NeonTeahouse/Characters/CharacterModelRegistry.asset";
        private const string ExpressionTag = "configured-playback-regression";
        private GameObject host;
        private GameObject root;
        private CharacterModelProfile profile;
        private CubismExpressionData expression;
        private CubismCharacterPresenter presenter;
        private CubismExpressionController controller;
        private CubismParameter parameter;
        private CharacterParameterObservation observation;
        private float baseline;
        private float firstTarget;
        private float replayTarget;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            var registry = AssetDatabase.LoadAssetAtPath<CharacterModelRegistry>(RegistryPath);
            Assert.That(registry, Is.Not.Null, "Import the configured character registry before running this suite.");
            var imported = registry.FindSpeaker("椎名立希");
            Assert.That(imported, Is.Not.Null);
            Assert.That(imported.modelPrefab, Is.Not.Null);
            profile = Object.Instantiate(imported);
            profile.expressionHoldSeconds = 10f;
            root = Object.Instantiate(profile.modelPrefab);
            root.SetActive(true);
            var model = root.GetComponentInChildren<CubismModel>(true);
            Assert.That(model, Is.Not.Null);
            yield return null;
            Assert.That(model.IsRevived, Is.True);
            foreach (var candidate in model.Parameters)
            {
                if (candidate.MaximumValue - candidate.MinimumValue <= 0.01f) continue;
                parameter = candidate;
                break;
            }
            Assert.That(parameter, Is.Not.Null, "The imported model needs an observable parameter.");
            var range = parameter.MaximumValue - parameter.MinimumValue;
            baseline = parameter.MinimumValue + range * 0.25f;
            firstTarget = parameter.MinimumValue + range * 0.75f;
            replayTarget = parameter.MinimumValue + range * 0.5f;
            parameter.Value = baseline;
            model.GetComponent<CubismParameterStore>().SaveParameters();
            expression = ScriptableObject.CreateInstance<CubismExpressionData>();
            expression.Type = "Live2D Expression";
            expression.FadeInTime = 0;
            expression.FadeOutTime = 0;
            SetTarget(firstTarget);
            profile.expressions = new[] {
                new CharacterExpressionBinding { tag = ExpressionTag, expression = expression }
            };
            host = new GameObject("Configured playback regression presenter");
            observation = host.AddComponent<CharacterParameterObservation>();
            observation.Parameter = parameter;
            presenter = host.AddComponent<CubismCharacterPresenter>();
            presenter.Bind(profile, root);
            presenter.Show();
            controller = root.GetComponentInChildren<CubismExpressionController>(true);
            yield return null;
            yield return null;
            Assert.That(presenter.IsReady, Is.True);
            Assert.That(presenter.CanPlayExpression(ExpressionTag), Is.True);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (host != null) Object.Destroy(host);
            yield return null; // Release the binding while its SDK controller still exists.
            if (root != null) Object.Destroy(root);
            if (profile != null) Object.Destroy(profile);
            if (expression != null) Object.Destroy(expression);
            yield return null;
        }

        [UnityTest]
        public IEnumerator MissingMotionRestoresTheConfiguredIdle()
        {
            CharacterMotionBinding gesture = null;
            foreach (var item in profile.motions)
                if (item != null && item.tag != profile.idleTag && presenter.CanPlayMotion(item.tag))
                { gesture = item; break; }
            Assert.That(gesture, Is.Not.Null, "This regression requires an imported non-idle motion.");
            presenter.PlayTaggedMotion(gesture.tag, false);
            Assert.That(presenter.CurrentMotionTag, Is.EqualTo(gesture.tag));
            presenter.PlayTaggedMotion("missing-regression-motion", false);
            Assert.That(presenter.CurrentMotionTag, Is.EqualTo(profile.idleTag));
            profile.TryGetMotion(profile.idleTag, out var idle);
            var records = root.GetComponentInChildren<CubismMotionController>().GetFadeStates()[0].GetPlayingMotions();
            Assert.That(records[records.Count - 1].Motion, Is.SameAs(idle.fade));
            yield return null;
        }

        [UnityTest]
        public IEnumerator MissingExpressionRestoresNeutralWithoutAcceptingTheMissingRequest()
        {
            presenter.PlayTaggedExpression(ExpressionTag);
            yield return WaitForValue(firstTarget);
            yield return WaitForVersion(1);
            var accepted = presenter.ExpressionRequestVersion;
            presenter.PlayTaggedExpression("missing-regression-expression");
            Assert.That(controller.CurrentExpressionIndex, Is.Zero);
            yield return WaitForValue(baseline);
            Assert.That(presenter.ExpressionRequestVersion, Is.EqualTo(accepted));
        }

        [UnityTest]
        public IEnumerator MissingExpressionCancelsAnEarlierRequestBeforeItCanApply()
        {
            presenter.PlayTaggedExpression(ExpressionTag);
            presenter.PlayTaggedExpression("missing-regression-expression");
            for (var frame = 0; frame < 8; frame++) yield return null;
            Assert.That(controller.CurrentExpressionIndex, Is.Zero);
            Assert.That(presenter.ExpressionRequestVersion, Is.Zero);
            Assert.That(parameter.Value, Is.EqualTo(baseline).Within(0.001f));
        }

        [UnityTest]
        public IEnumerator HideAndImmediateShowReplayTheExpressionThroughNaturalSdkUpdates()
        {
            presenter.PlayTaggedExpression(ExpressionTag);
            yield return WaitForValue(firstTarget);
            yield return WaitForVersion(1);
            presenter.Hide();
            SetTarget(replayTarget); // The previous SDK playback captured firstTarget.
            presenter.Show(); // No SDK update can observe neutral between Hide and Show.
            var accepted = presenter.ExpressionRequestVersion;
            presenter.PlayTaggedExpression(ExpressionTag);
            Assert.That(presenter.ExpressionRequestVersion, Is.EqualTo(accepted),
                "Changing an index must not acknowledge playback before natural SDK application.");
            yield return WaitForValue(replayTarget);
            yield return WaitForVersion(accepted + 1);
        }

        [UnityTest]
        public IEnumerator HideAfterObservedNeutralStillReplaysTheExpression()
        {
            presenter.PlayTaggedExpression(ExpressionTag);
            yield return WaitForValue(firstTarget);
            yield return WaitForVersion(1);
            presenter.SetExpression(CharacterExpression.Neutral);
            yield return WaitForValue(baseline);
            presenter.Hide();
            SetTarget(replayTarget);
            presenter.Show();
            var accepted = presenter.ExpressionRequestVersion;
            presenter.PlayTaggedExpression(ExpressionTag);
            yield return WaitForValue(replayTarget);
            yield return WaitForVersion(accepted + 1);
        }

        [UnityTest]
        public IEnumerator RebindToTheSameControllerReplaysAfterNeutralHasBeenObserved()
        {
            presenter.PlayTaggedExpression(ExpressionTag);
            yield return WaitForValue(firstTarget);
            yield return WaitForVersion(1);
            presenter.Bind(profile, root);
            presenter.Show();
            SetTarget(replayTarget);
            var accepted = presenter.ExpressionRequestVersion;
            presenter.PlayTaggedExpression(ExpressionTag);
            Assert.That(presenter.ExpressionRequestVersion, Is.EqualTo(accepted));
            yield return WaitForValue(replayTarget);
            yield return WaitForVersion(accepted + 1);
        }

        [UnityTest]
        public IEnumerator InactiveModelDoesNotAdvertiseOrAcceptPlayback()
        {
            presenter.Hide();
            var motionVersion = presenter.MotionRequestVersion;
            var expressionVersion = presenter.ExpressionRequestVersion;
            Assert.That(presenter.CanPlayExpression(ExpressionTag), Is.True,
                "A mapping remains configured while its model is hidden.");
            Assert.That(presenter.CanServe(ExpressionTag), Is.False);
            presenter.PlayTaggedMotion(profile.idleTag, true);
            presenter.PlayTaggedExpression(ExpressionTag);
            yield return null;
            Assert.That(presenter.MotionRequestVersion, Is.EqualTo(motionVersion));
            Assert.That(presenter.ExpressionRequestVersion, Is.EqualTo(expressionVersion));
        }

        [UnityTest]
        public IEnumerator MissingMotionWithInvalidIdleDoesNotRequestAnotherMotion()
        {
            profile.idleTag = "missing-regression-idle";
            var accepted = presenter.MotionRequestVersion;
            presenter.PlayTaggedMotion("missing-regression-motion", false);
            presenter.PlayIdle();
            Assert.That(presenter.MotionRequestVersion, Is.EqualTo(accepted));
            Assert.That(presenter.CurrentMotionTag, Is.Null);
            yield return null;
        }

        [UnityTest]
        public IEnumerator DisabledControllerDoesNotAdvertiseOrAcceptPlayback()
        {
            controller.enabled = false;
            Assert.That(presenter.CanPlayExpression(ExpressionTag), Is.True);
            Assert.That(presenter.CanServe(ExpressionTag), Is.False);
            presenter.PlayTaggedExpression(ExpressionTag);
            presenter.PlayTaggedExpression("missing-regression-expression");
            yield return null;
            Assert.That(presenter.ExpressionRequestVersion, Is.Zero);
            Assert.That(controller.CurrentExpressionIndex, Is.Zero);
        }

        [UnityTest]
        public IEnumerator HideAndImmediateShowPreserveTheBaselineAfterReplayEnds()
        {
            presenter.PlayTaggedExpression(ExpressionTag);
            yield return WaitForValue(firstTarget);
            yield return WaitForVersion(1);
            presenter.Hide();
            presenter.Show();
            profile.expressionHoldSeconds = 0.1f;
            SetTarget(replayTarget);
            presenter.PlayTaggedExpression(ExpressionTag);
            yield return WaitForValue(replayTarget);
            yield return WaitForValue(baseline);
        }

        [UnityTest]
        public IEnumerator AlreadyNeutralRequestIsConfirmedAfterNaturalSdkUpdates()
        {
            Assert.That(controller.CurrentExpressionIndex, Is.Zero);
            var accepted = presenter.ExpressionRequestVersion;
            presenter.SetExpression(CharacterExpression.Neutral);
            Assert.That(presenter.ExpressionRequestVersion, Is.EqualTo(accepted));
            yield return WaitForVersion(accepted + 1);
            yield return WaitForValue(baseline);
        }

        [UnityTest]
        public IEnumerator ExpressionExpiresWhileControllerIsDisabledAndReturnsNeutralOnEnable()
        {
            profile.expressionHoldSeconds = 0.1f;
            presenter.PlayTaggedExpression(ExpressionTag);
            yield return WaitForValue(firstTarget);
            yield return WaitForVersion(1);
            controller.enabled = false;
            yield return new WaitForSeconds(0.3f);
            controller.enabled = true;
            yield return WaitForValue(baseline);
            Assert.That(controller.CurrentExpressionIndex, Is.Zero);
        }

        private void SetTarget(float value)
        {
            expression.Parameters = new[] {
                new CubismExpressionData.SerializableExpressionParameter {
                    Id = parameter.Id, Blend = CubismParameterBlendMode.Override, Value = value
                }
            };
        }

        private IEnumerator WaitForValue(float expected)
        {
            var deadline = Time.realtimeSinceStartup + 3f;
            var startFrame = Time.frameCount;
            do
            {
                yield return null;
                if (observation.Frame >= startFrame && Mathf.Abs(observation.Value - expected) < 0.001f)
                    yield break;
            } while (Time.realtimeSinceStartup < deadline);
            Assert.That(observation.Frame, Is.GreaterThanOrEqualTo(startFrame));
            Assert.That(observation.Value, Is.EqualTo(expected).Within(0.001f),
                "The configured expression did not apply after natural LateUpdate to " + parameter.Id);
        }

        private IEnumerator WaitForVersion(int expected)
        {
            var deadline = Time.realtimeSinceStartup + 3f;
            while (presenter.ExpressionRequestVersion < expected && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.That(presenter.ExpressionRequestVersion, Is.EqualTo(expected));
        }
    }
}
#endif
