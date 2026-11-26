#if UNITY_EDITOR
using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

namespace NeonTeahouse.PixelGui.Tests
{
    public sealed class PixelGuiChoicesReviewBuildTests
    {
        const string Root = "Assets/NeonTeahouse/PixelGuiChoicesReview";

        private Scene ownedScene;

        [TearDown]
        public void CloseOwnedScene()
        {
            if (ownedScene.IsValid() && ownedScene.isLoaded)
                EditorSceneManager.ClosePreviewScene(ownedScene);
        }

        [Test]
        public void SavedApprovedChoicesPageHasEditableControlsAndNativeActors()
        {
            var builder = AppDomain.CurrentDomain.GetAssemblies()
                .Select(assembly => assembly.GetType("NeonTeahouse.PixelGui.PixelGuiChoicesReviewBuilder"))
                .FirstOrDefault(type => type != null);
            Assert.That(builder, Is.Not.Null, "The approved choices page has no Unity builder yet.");
            var build = builder.GetMethod("Build", BindingFlags.Public | BindingFlags.Static);
            Assert.That(build, Is.Not.Null, "The choices builder must expose its page generation entry point.");
            // The authoring command writes a versioned review package. Ordinary regression
            // reads its saved output and must never regenerate an already approved package.
            var scene = EditorSceneManager.OpenPreviewScene(Root + "/Scenes/PixelGuiChoicesReview.unity");
            ownedScene = scene;
            Assert.That(scene.path, Is.EqualTo(Root + "/Scenes/PixelGuiChoicesReview.unity"));
            Assert.That(scene.isDirty, Is.False, "The builder must save its generated scene.");
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/Prefabs/PixelGuiChoices_choices.prefab");
            Assert.That(prefab, Is.Not.Null, "Generation must persist an editable choices Prefab.");
            var nodes = prefab.GetComponentsInChildren<MonoBehaviour>(true)
                .Where(component => component && component.GetType().FullName == "NeonTeahouse.PixelGui.PixelGuiReviewNode")
                .ToArray();
            Assert.That(nodes.Length, Is.EqualTo(14));
            var ids = nodes.Select(component => (string)component.GetType().GetField("nodeId").GetValue(component)).ToArray();
            CollectionAssert.AreEquivalent(new[] {
                "choices.background", "choices.sceneShade", "choices.actorTaki", "choices.actorSoyo",
                "choices.conversation", "choices.section", "choices.speakerPlate", "choices.speaker",
                "choices.questionPanel", "choices.question", "choices.responseLabel", "choices.options",
                "choices.hint", "choices.back"
            }, ids);
            Assert.That(ids.Distinct().Count(), Is.EqualTo(ids.Length));
            Assert.That(ids.Any(id => id == "choices.record" || id == "choices.recordBody"), Is.False);
            var optionList = nodes.Single(component => (string)component.GetType().GetField("nodeId").GetValue(component) == "choices.options");
            var scroll = optionList.GetComponents<Component>().SingleOrDefault(component => component && component.GetType().Name == "ScrollRect");
            Assert.That(scroll, Is.Not.Null, "Responses must use the generated scrolling control.");
            Assert.That((bool)scroll.GetType().GetProperty("horizontal").GetValue(scroll), Is.False);
            Assert.That((bool)scroll.GetType().GetProperty("vertical").GetValue(scroll), Is.True);
            var responseButtons = optionList.GetComponentsInChildren<Component>(true)
                .Where(component => component && component.GetType().Name == "Button").ToArray();
            Assert.That(responseButtons.Length, Is.EqualTo(2), "The default saved preview must show both approved responses.");
            var responseTexts = responseButtons.SelectMany(button => button.GetComponentsInChildren<MonoBehaviour>(true))
                .Where(component => component && component.GetType().FullName == "TMPro.TextMeshProUGUI")
                .Select(component => (string)component.GetType().GetProperty("text").GetValue(component)).ToArray();
            CollectionAssert.Contains(responseTexts, "保留这份差异，让它成为一份见证。");
            CollectionAssert.Contains(responseTexts, "去问问其他见证者，也许有人记得。");

            var components = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<MonoBehaviour>(true)).Where(component => component).ToArray();
            var pageRoots = components.Where(component => component.GetType().FullName == "AIToUGUI.Lite.AIToUGUILitePageRoot").ToArray();
            CollectionAssert.AreEquivalent(new[] { "menu", "dialogue", "choices", "brewing", "feedback", "backroom", "journal", "cabinet", "backlog", "settings" },
                pageRoots.Select(component => (string)component.GetType().GetField("pageId").GetValue(component)).ToArray());
            Assert.That(PrefabUtility.GetCorrespondingObjectFromSource(pageRoots.Single(component => (string)component.GetType().GetField("pageId").GetValue(component) == "choices").gameObject), Is.EqualTo(prefab));
            var models = components.Where(component => component.GetType().FullName == "Live2D.Cubism.Core.CubismModel").ToArray();
            Assert.That(models.Length, Is.EqualTo(2), "The saved scene must contain both real native models.");
            foreach (var model in models)
            {
                var parameters = (Array)model.GetType().GetProperty("Parameters").GetValue(model);
                Assert.That(parameters.Length, Is.GreaterThan(0));
            }
            var dependencies = AssetDatabase.GetDependencies(scene.path, true);
            CollectionAssert.Contains(dependencies, Root + "/Models/taki/motions/0003.anim");
            CollectionAssert.Contains(dependencies, Root + "/Models/soyo/motions/0378.anim");
            Assert.That(dependencies.Any(path => path.StartsWith("Assets/NeonTeahouse/Characters/", StringComparison.Ordinal)), Is.False);
            VerifySavedControllerAndRepeatedSamples(prefab, components);
        }

        static Component NamedComponent(GameObject root, string name) => root.GetComponents<MonoBehaviour>()
            .Single(component => component && component.GetType().FullName == "NeonTeahouse.PixelGui." + name);
        static object Field(object target, string name) => target.GetType().GetField(name).GetValue(target);
        static object Property(object target, string name) => target.GetType().GetProperty(name).GetValue(target);

        static void VerifySavedControllerAndRepeatedSamples(GameObject prefab, MonoBehaviour[] sceneComponents)
        {
            var saved = NamedComponent(prefab, "PixelGuiChoicesReviewController");
            Assert.That(saved.gameObject, Is.EqualTo(prefab), "The saved page must own its controller.");
            var initialize = saved.GetType().GetMethod("Initialize", BindingFlags.Public | BindingFlags.Instance);
            Assert.That(initialize, Is.Not.Null, "A saved page must expose its external navigation binding.");
            Assert.That(initialize.GetParameters().Select(parameter => parameter.ParameterType.FullName), Is.EqualTo(new[] {
                "NeonTeahouse.PixelGui.PixelGuiNextReviewController", "TMPro.TMP_Text"
            }));
            foreach (var name in new[] { "player", "options", "speaker", "question", "sampleToolbar" })
            {
                var reference = Field(saved, name) as UnityEngine.Object;
                Assert.That(reference, Is.Not.Null, "Saved local reference missing: " + name);
                var transform = reference is GameObject obj ? obj.transform : ((Component)reference).transform;
                Assert.That(transform.IsChildOf(prefab.transform), Is.True, "Reference must stay in the saved page: " + name);
            }
            foreach (var name in new[] { "font", "sampleData", "normal", "hover", "pressed", "selected", "disabled" })
                Assert.That(AssetDatabase.Contains((UnityEngine.Object)Field(saved, name)), Is.True, "Saved asset reference missing: " + name);
            Assert.That(Field(saved, "navigation"), Is.Null, "External navigation must be supplied explicitly.");
            Assert.That(Field(saved, "receptionBody"), Is.Null, "The dialogue label belongs to the scene binding.");
            var toolbar = (GameObject)Field(saved, "sampleToolbar");
            var toolbarButtons = toolbar.GetComponentsInChildren<Component>(true).Where(component => component && component.GetType().Name == "Button").ToArray();
            Assert.That(toolbarButtons.Length, Is.EqualTo(4));
            foreach (var button in toolbarButtons)
            {
                var click = (UnityEventBase)Property(button, "onClick");
                Assert.That(click.GetPersistentEventCount(), Is.EqualTo(1));
                Assert.That(click.GetPersistentTarget(0), Is.EqualTo(saved));
                Assert.That(click.GetPersistentMethodName(0), Is.EqualTo("ApplySample"));
            }
            var host = sceneComponents.Single(component => component.GetType().FullName == "NeonTeahouse.PixelGui.PixelGuiChoicesReviewHost");
            var navigation = (Component)Field(host, "navigation");
            var sceneController = (Component)Field(host, "choices");
            var responseLabel = (Component)Field(host, "receptionBody");
            Assert.That(navigation && sceneController && responseLabel, Is.True, "The saved scene must persist all external bindings.");
            Assert.That(PrefabUtility.GetCorrespondingObjectFromSource(sceneController), Is.EqualTo(saved));
            var guestBody = (GameObject)Field(navigation, "guestBody");
            Assert.That(responseLabel.transform.IsChildOf(guestBody.transform), Is.False, "Brewed tea must not hide the response label.");

            var previewScene = EditorSceneManager.NewPreviewScene();
            GameObject instance = null;
            var oldPages = (GameObject[])Field(navigation, "pages");
            var oldPage = (string)Property(navigation, "CurrentPage");
            try
            {
                instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, previewScene);
                var controller = NamedComponent(instance, "PixelGuiChoicesReviewController");
                var scroll = Field(controller, "options");
                var content = (RectTransform)Property(scroll, "content");
                Assert.That(content.childCount, Is.EqualTo(2), "The isolated saved Prefab must start with exactly two responses.");
                var apply = controller.GetType().GetMethod("ApplySample", BindingFlags.Public | BindingFlags.Instance);
                Assert.That(apply, Is.Not.Null);
                foreach (var id in new[] { "multiple", "long", "two", "multiple", "long", "two" })
                {
                    var previous = content.Cast<Transform>().Select(child => child.gameObject).ToArray();
                    apply.Invoke(controller, new object[] { id });
                    var expectedCount = id == "multiple" ? 5 : id == "long" ? 6 : 2;
                    var responses = ((Array)Field(controller, "responses")).Cast<Component>().ToArray();
                    Assert.That(content.childCount, Is.EqualTo(expectedCount), "No stale content children after " + id);
                    Assert.That(responses.Length, Is.EqualTo(expectedCount));
                    Assert.That(content.GetComponentsInChildren<Component>(true).Count(component => component && component.GetType().Name == "Button"), Is.EqualTo(expectedCount));
                    Assert.That(previous.All(child => !child), Is.True, "EditMode replacement must destroy every previous child.");
                    CollectionAssert.AreEquivalent(responses.Select(button => button.gameObject), content.Cast<Transform>().Select(child => child.gameObject));
                    Assert.That(content.Cast<Transform>().All(child => child.gameObject.activeSelf), Is.True);
                    var samples = (Array)Field(Property(controller, "Samples"), "samples");
                    var sample = samples.Cast<object>().Single(item => (string)Field(item, "id") == id);
                    var options = ((Array)Field(sample, "options")).Cast<object>().ToArray();
                    CollectionAssert.AreEqual(options.Select(option => "Response_" + (string)Field(option, "id")), content.Cast<Transform>().Select(child => child.name));
                    Assert.That(Property(controller, "CurrentSample"), Is.EqualTo(id));
                }
                // Exercise the interface and actual rebuilt Button callback on the saved instance.
                initialize.Invoke(controller, new object[] { navigation, responseLabel });
                Assert.That(Field(controller, "navigation"), Is.SameAs(navigation));
                Assert.That(Field(controller, "receptionBody"), Is.SameAs(responseLabel));
                var pages = (GameObject[])oldPages.Clone();
                var index = Array.IndexOf((string[])Field(navigation, "pageIds"), "choices");
                pages[index].SetActive(false);
                pages[index] = instance;
                navigation.GetType().GetField("pages").SetValue(navigation, pages);
                navigation.GetType().GetMethod("ShowPage").Invoke(navigation, new object[] { "choices" });
                var first = ((Array)Field(controller, "responses")).Cast<Component>().First();
                ((UnityEvent)Property(first, "onClick")).Invoke();
                Assert.That(Property(navigation, "CurrentPage"), Is.EqualTo("dialogue"));
                Assert.That(Property(controller, "LastResponse"), Is.EqualTo("保留这份差异，让它成为一份见证。"));
                Assert.That(responseLabel.gameObject.activeInHierarchy, Is.True);
                Assert.That(((GameObject)Field(controller, "sampleToolbar")).activeSelf, Is.False);
                var back = instance.GetComponentsInChildren<MonoBehaviour>(true).Single(component => component && component.GetType().FullName == "NeonTeahouse.PixelGui.PixelGuiReviewNode" && (string)Field(component, "nodeId") == "choices.back");
                var backButton = back.GetComponents<Component>().Single(component => component && component.GetType().Name == "Button");
                foreach (var teaReady in new[] { true, false })
                {
                    navigation.GetType().GetMethod("SetTeaReady").Invoke(navigation, new object[] { teaReady });
                    navigation.GetType().GetMethod("ShowPage").Invoke(navigation, new object[] { "choices" });
                    ((UnityEvent)Property(backButton, "onClick")).Invoke();
                    Assert.That(Property(navigation, "CurrentPage"), Is.EqualTo("dialogue"), "An initialized independent Prefab must bind Back.");
                    Assert.That(Field(navigation, "teaReady"), Is.EqualTo(teaReady));
                }
            }
            finally
            {
                navigation.GetType().GetField("pages").SetValue(navigation, oldPages);
                navigation.GetType().GetMethod("ShowPage").Invoke(navigation, new object[] { oldPage });
                if (instance) UnityEngine.Object.DestroyImmediate(instance);
                EditorSceneManager.ClosePreviewScene(previewScene);
            }
        }
    }
}
#endif
