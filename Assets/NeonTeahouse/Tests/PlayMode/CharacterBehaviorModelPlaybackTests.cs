#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using Live2D.Cubism.Framework.Motion;
using NeonTeahouse.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace NeonTeahouse.Tests
{
    public sealed class CharacterBehaviorModelPlaybackTests
    {
        private GameObject host;
        private GameObject root;

        [UnityTearDown] public IEnumerator TearDown()
        {
            if (host != null) Object.Destroy(host);
            yield return null;
            if (root != null) Object.Destroy(root);
            yield return null;
        }

        [UnityTest]
        public IEnumerator AllSevenModelsAcceptEveryConfiguredBehaviorThroughTheSdk()
        {
            var registry = AssetDatabase.LoadAssetAtPath<CharacterModelRegistry>(
                "Assets/NeonTeahouse/Characters/CharacterModelRegistry.asset");
            Assert.That(registry.characters.Length, Is.EqualTo(6));
            Assert.That(registry.outfits.Length, Is.EqualTo(1));
            foreach (var profile in registry.characters.Concat(registry.outfits))
            {
                root = Object.Instantiate(profile.modelPrefab);
                host = new GameObject("Behavior resource playback " + profile.characterId);
                var presenter = host.AddComponent<CubismCharacterPresenter>();
                presenter.Bind(profile, root);
                presenter.Show();
                var deadline = Time.realtimeSinceStartup + 5;
                while (!presenter.IsReady && Time.realtimeSinceStartup < deadline) yield return null;
                Assert.That(presenter.IsReady, Is.True, profile.characterId);
                Assert.That(profile.behaviors.Length, Is.EqualTo(27));
                foreach (var behavior in profile.behaviors)
                {
                    var label = profile.characterId + "/" + behavior.tag;
                    Assert.That(presenter.CanPlayMotion(behavior.motionTag), Is.True, label);
                    var version = presenter.MotionRequestVersion;
                    presenter.PlayTaggedMotion(behavior.motionTag, behavior.motionTag == profile.idleTag);
                    Assert.That(presenter.MotionRequestVersion, Is.EqualTo(version + 1), label);
                    var records = root.GetComponentInChildren<CubismMotionController>().GetFadeStates()[0].GetPlayingMotions();
                    profile.TryGetMotion(behavior.motionTag, out var binding);
                    Assert.That(records[records.Count - 1].Motion, Is.SameAs(binding.fade), label);
                    if (!string.IsNullOrEmpty(behavior.expressionTag))
                    {
                        Assert.That(presenter.CanPlayExpression(behavior.expressionTag), Is.True, label);
                        var expressions = presenter.ExpressionRequestVersion;
                        presenter.PlayTaggedExpression(behavior.expressionTag);
                        for (var frame = 0; frame < 7; frame++) yield return null;
                        Assert.That(presenter.ExpressionRequestVersion, Is.EqualTo(expressions + 1), label);
                    }
                    presenter.StopAndReset();
                    yield return null;
                }
                Object.Destroy(host);
                yield return null;
                Object.Destroy(root);
                yield return null;
                host = root = null;
            }
        }
    }
}
#endif
