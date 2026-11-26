using System;
using System.Collections.Generic;
using System.Linq;
using Live2D.Cubism.Framework.Expression;
using NeonTeahouse.Editor;
using System.Text.RegularExpressions;
using NeonTeahouse.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace NeonTeahouse.Tests
{
    // Production profiles provide tagged resources; live SDK playback is covered in PlayMode.
    // These EditMode checks inspect wiring and safe inactive behaviour without starting the SDK.
    public sealed class Day1CubismTagServingTests
    {
        private const string ScenePath =
            "Assets/NeonTeahouse/Scenes/Day1VerticalSlice.unity";
        private const string WarningPrefix = "CubismCharacterPresenter missing mapping: ";
        private const string UnknownTag = "stage12_nonexistent_tag";
        private const string MissingJsonError = "no model3.json is wired on this presenter.";
        private const string SyntheticJson =
            "{\"Version\":3,\"FileReferences\":{\"Moc\":\"synthetic.moc3\"," +
            "\"Motions\":{\"Synthetic\":[{\"Id\":\"motion_only\"," +
            "\"File\":\"motions/motion_only.motion3.json\"}]}," +
            "\"Expressions\":[{\"Name\":\"expression_only\"," +
            "\"File\":\"expressions/expression_only.exp3.json\"}]}}";

        [Test]
        public void CubismPresenter_ImplementsTheTagSurface()
        {
            Assert.That(
                typeof(ITaggableCharacterPresenter)
                    .IsAssignableFrom(typeof(CubismCharacterPresenter)),
                Is.True,
                "The router must be able to ask the Cubism backend about tag support.");
        }

        [Test]
        public void SceneWiresProductionRegistryAndRuntimeCharacterStage()
        {
            var previous = SceneManager.GetActiveScene();
            var scene = SceneManager.GetSceneByPath(ScenePath);
            var opened = !scene.IsValid() || !scene.isLoaded;
            if (opened) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            try
            {
                var bootstrap = scene.GetRootGameObjects()
                    .SelectMany(root => root.GetComponentsInChildren<Day1Bootstrap>(true)).Single();
                var serialized = new SerializedObject(bootstrap);
                var registry = ProductionRegistry();
                Assert.That(serialized.FindProperty("characterRegistry").objectReferenceValue, Is.SameAs(registry));
                Assert.That(bootstrap.CharacterStage, Is.Not.Null);
                Assert.That(serialized.FindProperty("characterStage").objectReferenceValue, Is.SameAs(bootstrap.CharacterStage));
                Assert.That(serialized.FindProperty("cubismPresenter").objectReferenceValue, Is.Null,
                    "Production models are instantiated from the selected profile by the stage.");
            }
            finally
            {
                if (opened) EditorSceneManager.CloseScene(scene, true);
                if (previous.IsValid() && previous.isLoaded) SceneManager.SetActiveScene(previous);
            }
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void ProductionTagsExposeModelDeclarationsAndMappedResourceCounts()
        {
            WithProductionPresenter(presenter =>
            {
                Assert.That(CubismTagTable.TryBuild(presenter.Profile.model3Json.text,
                    out var expected, out var error), Is.True, error);
                var tags = presenter.Tags;
                Assert.That(tags, Is.Not.Null);
                Assert.That(tags.MotionTagCount, Is.EqualTo(expected.MotionTagCount));
                Assert.That(tags.ExpressionTagCount, Is.EqualTo(expected.ExpressionTagCount));
                foreach (var motion in presenter.Profile.motions) Assert.That(tags.HasMotion(motion.tag), Is.True, motion.tag);
                foreach (var expression in presenter.Profile.expressions) Assert.That(tags.HasExpression(expression.tag), Is.True, expression.tag);
                StringAssert.Contains("playable through this presenter: 39 motions, 16 expressions", presenter.TagSupportReport);
                Assert.That(presenter.Tags, Is.SameAs(tags), "Declaration parsing must remain cached.");
            });
        }

        [Test]
        public void ProductionMappingsAreAvailableButInactiveModelsCannotServePlayback()
        {
            WithProductionPresenter(presenter =>
            {
                foreach (var motion in presenter.Profile.motions)
                {
                    Assert.That(presenter.CanPlayMotion(motion.tag), Is.True, motion.tag);
                    AssertCannotServe(presenter, motion.tag);
                }
                foreach (var expression in presenter.Profile.expressions)
                {
                    Assert.That(presenter.CanPlayExpression(expression.tag), Is.True, expression.tag);
                    AssertCannotServe(presenter, expression.tag);
                }
                foreach (var tag in new[] { UnknownTag, "", null })
                {
                    Assert.That(presenter.CanPlayMotion(tag), Is.False);
                    Assert.That(presenter.CanPlayExpression(tag), Is.False);
                    AssertCannotServe(presenter, tag);
                }
                Assert.That(presenter.CanPlayMotion("smile"), Is.False, "Expression names are not motion mappings.");
                Assert.That(presenter.CanPlayExpression("Idle"), Is.False, "Motion names are not expression mappings.");
            });
        }

        [Test]
        public void InactiveProductionRequestsAreSafeAndWarnOnlyOncePerKindAndTag()
        {
            WithProductionPresenter(presenter =>
            {
                var controller = presenter.GetComponent<CubismExpressionController>();
                var expressionIndex = controller.CurrentExpressionIndex;
                var motionVersion = presenter.MotionRequestVersion;
                var expressionVersion = presenter.ExpressionRequestVersion;
                var report = presenter.TagSupportReport;
                var tagged = (ITaggableCharacterPresenter)presenter;
                foreach (var tag in new[] { "Idle", "smile", UnknownTag, "", null })
                {
                    // Null and empty normalize to the same diagnostic key.
                    if (tag == null) continue;
                    foreach (var kind in new[] { "motion", "expression" })
                        LogAssert.Expect(LogType.Warning, new Regex("^CubismCharacterPresenter category=" + kind +
                            " profile=suyo tag=" + Regex.Escape(tag) + " LineKey=.*: playback not initialized and active$"));
                    Assert.DoesNotThrow(() => presenter.PlayTaggedMotion(tag, true));
                    Assert.DoesNotThrow(() => tagged.PlayTaggedMotion(tag, false));
                    Assert.DoesNotThrow(() => presenter.PlayTaggedExpression(tag));
                    Assert.DoesNotThrow(() => tagged.PlayTaggedExpression(tag));
                }
                Assert.DoesNotThrow(() => tagged.PlayTaggedMotion(null, false));
                Assert.DoesNotThrow(() => tagged.PlayTaggedExpression(null));
                Assert.That(controller.CurrentExpressionIndex, Is.EqualTo(expressionIndex));
                Assert.That(presenter.MotionRequestVersion, Is.EqualTo(motionVersion));
                Assert.That(presenter.ExpressionRequestVersion, Is.EqualTo(expressionVersion));
                Assert.That(presenter.gameObject.activeSelf, Is.False);
                Assert.That(presenter.TagSupportReport, Is.EqualTo(report));
                LogAssert.NoUnexpectedReceived();
            });
        }

        [Test]
        public void UnboundOrMalformedDeclarationsRefuseTagsSafely()
        {
            AssertUnavailablePresenter(null);
            AssertUnavailablePresenter("{");
            AssertKindSpecificRefusals();
            LogAssert.NoUnexpectedReceived();
        }

        private static CharacterModelRegistry ProductionRegistry()
        {
            var registry = AssetDatabase.LoadAssetAtPath<CharacterModelRegistry>(CharacterModelImporter.RegistryPath);
            Assert.That(registry, Is.Not.Null);
            Assert.That(registry.Validate(), Is.Empty);
            return registry;
        }

        private static void WithProductionPresenter(Action<CubismCharacterPresenter> check)
        {
            var profile = ProductionRegistry().characters.Single(item => item.characterId == "suyo");
            var root = Object.Instantiate(profile.modelPrefab);
            root.SetActive(false);
            var presenter = root.AddComponent<CubismCharacterPresenter>();
            try
            {
                presenter.Bind(profile, root);
                check(presenter);
                LogAssert.NoUnexpectedReceived();
            }
            finally
            {
                presenter.Bind(null, null);
                Object.DestroyImmediate(root);
            }
        }

        private static void AssertCannotServe(CubismCharacterPresenter presenter, string tag)
        {
            var label = tag == null ? "<null>" : "\"" + tag + "\"";
            Assert.That(presenter.CanServe(tag), Is.False,
                "An inactive or unbound presenter must safely refuse the tag request " + label + ".");
            var tagged = (ITaggableCharacterPresenter)(object)presenter;
            Assert.That(tagged.CanServe(tag), Is.False,
                "Interface dispatch must also refuse the tag request " + label + ".");
        }

        private static void AssertSafeRefusals(
            CubismCharacterPresenter presenter, string[] inputs)
        {
            var tags = presenter.Tags;
            var report = presenter.TagSupportReport;
            var motionCount = tags == null ? 0 : tags.MotionTagCount;
            var expressionCount = tags == null ? 0 : tags.ExpressionTagCount;
            var expectedKeys = new HashSet<string>();
            var tagged = (ITaggableCharacterPresenter)(object)presenter;
            foreach (var tag in inputs)
            {
                AssertCannotServe(presenter, tag);
                var motionKnown = tags != null && tags.HasMotion(tag);
                var expressionKnown = tags != null && tags.HasExpression(tag);
                ExpectRefusalOnce(expectedKeys, "motion", tag, motionKnown, report);
                Assert.DoesNotThrow(() => presenter.PlayTaggedMotion(tag, true),
                    "A refused motion request must not throw, including null and empty tags.");
                Assert.DoesNotThrow(() => tagged.PlayTaggedMotion(tag, false),
                    "Repeated interface motion requests must remain safe for either loop value.");
                ExpectRefusalOnce(expectedKeys, "expression", tag, expressionKnown, report);
                Assert.DoesNotThrow(() => presenter.PlayTaggedExpression(tag),
                    "A refused expression request must not throw, including invalid tags.");
                Assert.DoesNotThrow(() => tagged.PlayTaggedExpression(tag),
                    "Repeated interface expression requests must remain safe.");
                LogAssert.NoUnexpectedReceived();
            }

            Assert.That(presenter.Tags, Is.SameAs(tags),
                "Refused requests must preserve the cached table or cached failure.");
            Assert.That(presenter.TagSupportReport, Is.EqualTo(report),
                "The full support report must remain stable across refused requests.");
            if (tags != null)
            {
                Assert.That(tags.MotionTagCount, Is.EqualTo(motionCount),
                    "Refused requests must not change the motion declaration count.");
                Assert.That(tags.ExpressionTagCount, Is.EqualTo(expressionCount),
                    "Refused requests must not change the expression declaration count.");
            }
        }

        private static void ExpectRefusalOnce(
            HashSet<string> keys, string kind, string tag, bool known, string report)
        {
            var key = "tag:" + kind + ":" + tag;
            if (!keys.Add(key))
            {
                return;
            }

            // Accept the reviewed state-in-key or known-in-detail diagnostic forms.
            var state = known
                ? @"(?=.*(?:\bdeclared\b|\bknown\s*[:=]\s*[Tt]rue\b))"
                : @"(?=.*(?:\bunknown\b|\bknown\s*[:=]\s*[Ff]alse\b))";
            var pattern = "^" + Regex.Escape(WarningPrefix + key) + @"(?=[:\s]|$)" +
                state + ".*" + Regex.Escape(report) + ".*$";
            LogAssert.Expect(LogType.Warning, new Regex(pattern));
        }

        private static void AssertUnavailablePresenter(string json)
        {
            GameObject owner = null;
            TextAsset asset = null;
            try
            {
                owner = new GameObject("Task16UnavailablePresenter");
                var presenter = owner.AddComponent<CubismCharacterPresenter>();
                var expectedError = MissingJsonError;
                if (json != null)
                {
                    asset = new TextAsset(json);
                    WireJson(presenter, asset);
                    CubismTagTable ignored;
                    Assert.That(CubismTagTable.TryBuild(json, out ignored, out expectedError),
                        Is.False, "Precondition: the malformed JSON is rejected by the parser.");
                    Assert.That(expectedError, Is.Not.Null.And.Not.Empty,
                        "Precondition: parser rejection supplies an actual error.");
                }

                Assert.That(presenter.Tags, Is.Null,
                    "An unwired or malformed declaration must not expose a usable tag table.");
                Assert.That(presenter.TagSupportReport,
                    Is.EqualTo("Cubism tags unavailable: " + expectedError),
                    "Unavailable declarations must report the missing wire or actual parse error.");
                AssertSafeRefusals(presenter,
                    new[] { "soyo_idle01", "soyo_smile01", UnknownTag, "", null });
                LogAssert.NoUnexpectedReceived();
            }
            finally
            {
                if (owner != null) Object.DestroyImmediate(owner);
                if (asset != null) Object.DestroyImmediate(asset);
            }
        }

        private static void AssertKindSpecificRefusals()
        {
            GameObject owner = null;
            TextAsset asset = null;
            try
            {
                owner = new GameObject("Task16KindSpecificPresenter");
                var presenter = owner.AddComponent<CubismCharacterPresenter>();
                asset = new TextAsset(SyntheticJson);
                WireJson(presenter, asset);
                var tags = presenter.Tags;
                Assert.That(tags, Is.Not.Null,
                    "Precondition: the small synthetic model declaration parses successfully.");
                Assert.That(tags.MotionTagCount, Is.EqualTo(1),
                    "Precondition: the synthetic declaration has exactly one motion tag.");
                Assert.That(tags.ExpressionTagCount, Is.EqualTo(1),
                    "Precondition: the synthetic declaration has exactly one expression tag.");
                Assert.That(tags.HasMotion("motion_only"), Is.True,
                    "Precondition: motion_only is declared in the motion namespace.");
                Assert.That(tags.HasExpression("motion_only"), Is.False,
                    "Precondition: motion_only is absent from the expression namespace.");
                Assert.That(tags.HasExpression("expression_only"), Is.True,
                    "Precondition: expression_only is declared in the expression namespace.");
                Assert.That(tags.HasMotion("expression_only"), Is.False,
                    "Precondition: expression_only is absent from the motion namespace.");
                AssertSafeRefusals(presenter,
                    new[] { "motion_only", "expression_only", UnknownTag, "", null });
                LogAssert.NoUnexpectedReceived();
            }
            finally
            {
                if (owner != null) Object.DestroyImmediate(owner);
                if (asset != null) Object.DestroyImmediate(asset);
            }
        }

        private static void WireJson(CubismCharacterPresenter presenter, TextAsset asset)
        {
            var serialized = new SerializedObject(presenter);
            var property = serialized.FindProperty("model3Json");
            Assert.That(property, Is.Not.Null,
                "Precondition: a fresh presenter exposes the serialized model3Json field.");
            property.objectReferenceValue = asset;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
