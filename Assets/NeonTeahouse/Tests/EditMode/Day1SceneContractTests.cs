using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NeonTeahouse.Editor;
using NeonTeahouse.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace NeonTeahouse.Tests
{
    public sealed class Day1SceneContractTests
    {
        private const string ScenePath = "Assets/NeonTeahouse/Scenes/Day1VerticalSlice.unity";

        private string ownedFolder;
        private string ownedPath;
        private Scene ownedScene;
        private Scene previousScene;
        private Dictionary<string, byte[]> protectedFiles;
        private string[] buildSettings;

        [SetUp]
        public void SetUpOwnedScene()
        {
            previousScene = SceneManager.GetActiveScene();
            buildSettings = BuildSettingsSnapshot();
            protectedFiles = new[]
            {
                ScenePath, ScenePath + ".meta",
                "Assets/NeonTeahouse/Art/Day1/background/day1-background-opaque.mat",
                "Assets/NeonTeahouse/Art/Day1/background/day1-background-opaque.mat.meta",
                "Assets/NeonTeahouse/Audio/ambience_zhujian.mp3.meta",
                "Assets/NeonTeahouse/Fonts/fusion-pixel-12px-mono-zh_hans.ttf.meta"
            }.ToDictionary(path => path, File.ReadAllBytes);
            const string generated = "Assets/NeonTeahouse/Tests/Generated";
            if (!AssetDatabase.IsValidFolder(generated))
                AssetDatabase.CreateFolder("Assets/NeonTeahouse/Tests", "Generated");
            ownedFolder = generated + "/SceneContract-" + Guid.NewGuid().ToString("N");
            AssetDatabase.CreateFolder(generated, Path.GetFileName(ownedFolder));
            ownedPath = ownedFolder + "/Day1.unity";
            Assert.That(AssetDatabase.CopyAsset(ScenePath, ownedPath), Is.True);
        }

        [TearDown]
        public void ReleaseOwnedSceneAndCheckProductionUnchanged()
        {
            if (ownedScene.IsValid() && ownedScene.isLoaded)
                EditorSceneManager.CloseScene(ownedScene, true);
            if (previousScene.IsValid() && previousScene.isLoaded)
                SceneManager.SetActiveScene(previousScene);
            if (!string.IsNullOrEmpty(ownedFolder)) AssetDatabase.DeleteAsset(ownedFolder);
            if (protectedFiles != null)
                foreach (var entry in protectedFiles)
                    CollectionAssert.AreEqual(entry.Value, File.ReadAllBytes(entry.Key),
                        "A scene contract test changed the formal asset: " + entry.Key);
            if (buildSettings != null)
                CollectionAssert.AreEqual(buildSettings, BuildSettingsSnapshot(),
                    "Isolated scene builds must not register or reorder build scenes.");
        }

        private static string[] BuildSettingsSnapshot() => EditorBuildSettings.scenes
            .Select(entry => entry.path + "|" + entry.enabled + "|" + entry.guid).ToArray();

        private Scene OpenOwnedScene()
        {
            if (!ownedScene.IsValid() || !ownedScene.isLoaded)
                ownedScene = EditorSceneManager.OpenScene(ownedPath, OpenSceneMode.Additive);
            return ownedScene;
        }

        private void BuildOwnedScene()
        {
            ownedScene = Day1SceneBuilder.BuildIsolated(ownedPath);
        }

        private T FindOwned<T>() where T : Component => OpenOwnedScene().GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<T>(true)).SingleOrDefault();

        [TestCase("Assets/NeonTeahouse/Scenes/Day1VerticalSlice.unity")]
        [TestCase("Assets/NeonTeahouse/Tests/Generated/../outside.unity")]
        [TestCase("Assets/NeonTeahouse/Tests/Generated/example.asset")]
        public void IsolatedBuild_RejectsNonOwnedPaths(string path)
        {
            Assert.Throws<ArgumentException>(() => Day1SceneBuilder.BuildIsolated(path));
        }

        [Test]
        public void IsolatedBuild_PreservesUnrelatedDirtyScene()
        {
            var unrelated = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            Assert.That(EditorSceneManager.SaveScene(unrelated, ownedFolder + "/UserEdit.unity"), Is.True);
            SceneManager.SetActiveScene(unrelated);
            var sentinel = new GameObject("Unsaved user edit");
            EditorSceneManager.MarkSceneDirty(unrelated);
            try
            {
                BuildOwnedScene();
                Assert.That(unrelated.isLoaded && unrelated.isDirty, Is.True);
                Assert.That(sentinel, Is.Not.Null);
                Assert.That(sentinel.scene, Is.EqualTo(unrelated));
                Assert.That(SceneManager.GetActiveScene(), Is.EqualTo(unrelated));
                var material = FindOwned<SpriteRenderer>().sharedMaterial;
                StringAssert.StartsWith(ownedFolder + "/", AssetDatabase.GetAssetPath(material));
            }
            finally
            {
                EditorSceneManager.CloseScene(unrelated, true);
                if (previousScene.IsValid() && previousScene.isLoaded) SceneManager.SetActiveScene(previousScene);
            }
        }


        [Test]
        public void IsolatedBuild_RefusesUntitledDirtySceneWithoutDiscardingEdits()
        {
            var unrelated = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(unrelated);
            var sentinel = new GameObject("Untitled unsaved edit");
            EditorSceneManager.MarkSceneDirty(unrelated);
            try
            {
                // Unity forbids additive scene creation beside a dirty untitled scene.
                // The safe behaviour is to report this restriction and preserve the edit.
                var error = Assert.Throws<InvalidOperationException>(() => BuildOwnedScene());
                StringAssert.Contains("untitled", error.Message);
                Assert.That(unrelated.isLoaded && unrelated.isDirty, Is.True);
                Assert.That(sentinel, Is.Not.Null);
                Assert.That(sentinel.scene, Is.EqualTo(unrelated));
                Assert.That(SceneManager.GetActiveScene(), Is.EqualTo(unrelated));
            }
            finally
            {
                EditorSceneManager.CloseScene(unrelated, true);
                if (previousScene.IsValid() && previousScene.isLoaded) SceneManager.SetActiveScene(previousScene);
            }
        }

        [Test]
        public void Scene_ContainsRequiredHierarchy()
        {
            var scene = OpenOwnedScene();
            var roots = scene.GetRootGameObjects();

            Assert.That(FindRoot(roots, "Main Camera"), Is.Not.Null);
            var world = FindRoot(roots, "World");
            Assert.That(world, Is.Not.Null);
            Assert.That(FindDescendant(world.transform, "Day1Background"), Is.Not.Null);
            Assert.That(FindDescendant(world.transform, "CharacterSlot"), Is.Not.Null);
            Assert.That(FindRoot(roots, "Canvas"), Is.Not.Null);
            Assert.That(FindRoot(roots, "EventSystem"), Is.Not.Null);

            var systems = FindRoot(roots, "Systems");
            Assert.That(systems, Is.Not.Null);
            Assert.That(FindDescendant(systems.transform, "Day1Bootstrap"), Is.Not.Null);
        }

        [Test]
        public void Bootstrap_WiresAllRequiredReferences()
        {
            var scene = OpenOwnedScene();
            var bootstrap = FindOwned<Day1Bootstrap>();
            Assert.That(bootstrap, Is.Not.Null);

            var serialized = new SerializedObject(bootstrap);
            Assert.That(serialized.FindProperty("day1Json").objectReferenceValue, Is.Not.Null);
            Assert.That(serialized.FindProperty("teaJson").objectReferenceValue, Is.Not.Null);
            Assert.That(serialized.FindProperty("view").objectReferenceValue, Is.Not.Null);

            var registry = AssetDatabase.LoadAssetAtPath<CharacterModelRegistry>(
                CharacterModelImporter.RegistryPath);
            Assert.That(registry, Is.Not.Null);
            Assert.That(registry.characters, Has.Length.EqualTo(6));
            Assert.That(registry.Validate(), Is.Empty);
            Assert.That(serialized.FindProperty("characterRegistry").objectReferenceValue,
                Is.SameAs(registry));

            var roots = scene.GetRootGameObjects();
            var world = FindRoot(roots, "World");
            Assert.That(world, Is.Not.Null);
            var slot = FindDescendant(world.transform, "CharacterSlot");
            Assert.That(slot, Is.Not.Null);
            Assert.That(slot.transform.parent, Is.SameAs(world.transform));
            var stage = slot.GetComponent<CharacterStagePresenter>();
            Assert.That(stage, Is.Not.Null);
            Assert.That(serialized.FindProperty("characterStage").objectReferenceValue,
                Is.SameAs(stage));
            Assert.That(bootstrap.CharacterStage, Is.SameAs(stage));

            var systems = FindRoot(roots, "Systems");
            Assert.That(systems, Is.Not.Null);
            Assert.That(bootstrap.transform.parent, Is.SameAs(systems.transform));
            Assert.That(serialized.FindProperty("staticPresenter").objectReferenceValue, Is.Null);
            Assert.That(serialized.FindProperty("cubismPresenter").objectReferenceValue, Is.Null);
        }

        [Test]
        public void Build_WiresOptionalCueTablesAtTheirOriginalNightSlots()
        {
            BuildOwnedScene();
            OpenOwnedScene();
            var bootstrap = FindOwned<Day1Bootstrap>();
            Assert.That(bootstrap, Is.Not.Null);
            var cues = new SerializedObject(bootstrap).FindProperty("nightCueJson");
            Assert.That(cues, Is.Not.Null);
            Assert.That(cues.arraySize, Is.EqualTo(4));
            for (var index = 0; index < cues.arraySize; index++)
            {
                var cuePath = "Assets/NeonTeahouse/Data/day" + (index + 1) + ".cues.json";
                var expectedCue = AssetDatabase.LoadAssetAtPath<TextAsset>(cuePath);
                Assert.That(expectedCue, Is.Not.Null, cuePath + " must be imported.");
                Assert.That(cues.GetArrayElementAtIndex(index).objectReferenceValue,
                    Is.SameAs(expectedCue),
                    "nightCueJson[" + index + "] must reference " + cuePath + ".");
            }
        }

        [Test]
        public void Build_Twice_ProducesSingleObjectsAndSingleBuildSetting()
        {
            Assert.That(File.Exists(ScenePath), Is.True,
                "Build the scene with Neon Teahouse/Build Day 1 Vertical Slice first.");

            BuildOwnedScene();
            BuildOwnedScene();
            var scene = OpenOwnedScene();
            var roots = scene.GetRootGameObjects();

            Assert.That(roots.Count(item => item.name == "Main Camera"), Is.EqualTo(1));
            Assert.That(roots.Count(item => item.name == "World"), Is.EqualTo(1));
            Assert.That(roots.Count(item => item.name == "Canvas"), Is.EqualTo(1));
            Assert.That(roots.Count(item => item.name == "EventSystem"), Is.EqualTo(1));
            Assert.That(roots.Count(item => item.name == "Systems"), Is.EqualTo(1));

            var world = FindRoot(roots, "World");
            Assert.That(FindDescendant(world.transform, "Day1Background"), Is.Not.Null);
            Assert.That(FindDescendant(world.transform, "CharacterSlot"), Is.Not.Null);
            var slot = FindDescendant(world.transform, "CharacterSlot");
            Assert.That(slot.GetComponents<CharacterStagePresenter>(), Has.Length.EqualTo(1));
            Assert.That(slot.transform.childCount, Is.EqualTo(0),
                "CharacterSlot must have no baked children; the stage instantiates models at runtime.");

            CollectionAssert.AreEqual(buildSettings, BuildSettingsSnapshot());
            Assert.That(EditorBuildSettings.scenes.Any(item => item.path == ownedPath), Is.False);
        }

        [Test]
        public void Scene_WiresNarrativePanelsAndEveryTeaIcon()
        {
            OpenOwnedScene();
            var view = FindOwned<Day1View>();
            Assert.That(view, Is.Not.Null);

            var serialized = new SerializedObject(view);
            Assert.That(
                serialized.FindProperty("sceneHeaderPanel").objectReferenceValue,
                Is.Not.Null);
            Assert.That(
                serialized.FindProperty("contextPanel").objectReferenceValue,
                Is.Not.Null);
            Assert.That(
                serialized.FindProperty("dialogueProgressText").objectReferenceValue,
                Is.Not.Null);
            Assert.That(
                serialized.FindProperty("anchorFactTexts").arraySize,
                Is.EqualTo(3));
            foreach (var propertyName in new[]
            {
                "sceneTitleText",
                "sceneSubtitleText",
                "sceneMetaText",
                "sceneDescriptionText",
                "moodText",
                "clueText",
                "anchorTitleText",
                "anchorBoundaryText"
            })
            {
                Assert.That(
                    serialized.FindProperty(propertyName).objectReferenceValue,
                    Is.Not.Null,
                    propertyName + " must be wired in the built scene.");
            }

            foreach (var propertyName in new[] { "baseSprites", "addonSprites" })
            {
                var array = serialized.FindProperty(propertyName);
                Assert.That(array.arraySize, Is.EqualTo(4));
                for (var index = 0; index < array.arraySize; index++)
                {
                    Assert.That(
                        array.GetArrayElementAtIndex(index).objectReferenceValue,
                        Is.Not.Null,
                        propertyName + "[" + index + "] failed to load; " +
                        "the 2026-09-20 audit found the 陈皮 slot empty.");
                }
            }
        }

        [Test]
        public void Scene_WiresStage3NoticeAndStepperNodes()
        {
            OpenOwnedScene();
            var view = FindOwned<Day1View>();
            Assert.That(view, Is.Not.Null);

            var serialized = new SerializedObject(view);
            foreach (var propertyName in new[]
            {
                "noticePanel",
                "noticeText",
                "temperatureLowerButton",
                "temperatureRaiseButton",
                "temperatureValueText",
                "steepLowerButton",
                "steepRaiseButton",
                "steepValueText"
            })
            {
                Assert.That(
                    serialized.FindProperty(propertyName).objectReferenceValue,
                    Is.Not.Null,
                    propertyName + " is missing from the built scene, so the saved " +
                    "hierarchy was not rebuilt after stage 3.");
            }

            Assert.That(
                serialized.FindProperty("noticePanel").objectReferenceValue,
                Is.SameAs(view.NoticePanel),
                "the serialized reference and the live node must be the same object");
            Assert.That(
                view.transform.GetChild(view.transform.childCount - 1).gameObject,
                Is.SameAs(view.NoticePanel),
                "the notice has to stay the topmost sibling in the built scene too");
        }

        /// <summary>
        /// The D8 nodes are created by <c>Day1View.Build()</c>, so the hierarchy saved
        /// before this stage cannot carry them and the PlayMode round would find a null
        /// settings button. This test rebuilds on purpose rather than trusting the
        /// scene on disk: whichever order the suite runs in, the contract is that a
        /// build of the current code produces a playable settings surface.
        /// </summary>
        [Test]
        public void Scene_WiresStage4cSettingsNodes()
        {
            BuildOwnedScene();
            OpenOwnedScene();
            var view = FindOwned<Day1View>();
            Assert.That(view, Is.Not.Null);

            var serialized = new SerializedObject(view);
            foreach (var propertyName in new[]
            {
                "settingsPanel",
                "settingsButton",
                "settingsCloseButton",
                "autoSaveToggle",
                "tipsToggle",
                "volumeSlider",
                "volumeValueText",
                "saveStateText",
                "tipActionLabel",
                "tipHiddenLabel",
                "tipStatusNote"
            })
            {
                Assert.That(
                    serialized.FindProperty(propertyName).objectReferenceValue,
                    Is.Not.Null,
                    propertyName + " is missing from the built scene, so the settings " +
                    "surface added in stage 4 batch 3 was never rebuilt.");
            }

            Assert.That(
                serialized.FindProperty("settingsPanel").objectReferenceValue,
                Is.SameAs(view.SettingsPanel));
            Assert.That(
                view.SettingsPanel.activeSelf,
                Is.False,
                "the panel is an overlay; the saved scene must start with it closed.");
            AssertSettingsModalOrdering(view);
            Assert.That(
                view.SaveStateText.text,
                Is.EqualTo(Day1View.SaveStateLabel(Day1SaveState.Unsaved)),
                "a scene that has written nothing yet must not claim to be saved.");
        }

        /// <summary>
        /// The defect stage 4 batch 3 registered and left open: this suite rebuilds and
        /// re-saves the scene on purpose, and until batch 4 nothing in the builder assigned
        /// <c>ambienceClip</c>, so every rebuild silently dropped the bed back to null while
        /// every other reference survived. Rebuilding here is the whole point of the test -
        /// it asserts the contract the next batch's PlayMode run depends on.
        /// </summary>
        [Test]
        public void Scene_WiresStage4dAmbienceClipAcrossARebuild()
        {
            BuildOwnedScene();
            OpenOwnedScene();
            var bootstrap = FindOwned<Day1Bootstrap>();
            Assert.That(bootstrap, Is.Not.Null);

            var clip = new SerializedObject(bootstrap)
                .FindProperty("ambienceClip").objectReferenceValue as AudioClip;
            Assert.That(
                clip,
                Is.Not.Null,
                "the built scene must carry the ambience bed; a null is the stage 4 batch 3 " +
                "defect coming back, and the PlayMode gain test would then drive silence.");
            Assert.That(
                clip.name,
                Is.EqualTo("ambience_zhujian"),
                "the reference has to be the clip this batch imported, not an empty slot " +
                "that happens to hold another asset.");
            Assert.That(
                clip.loadType,
                Is.EqualTo(AudioClipLoadType.DecompressOnLoad),
                "the sample-level evidence reads decoded PCM through GetData, which a " +
                "streaming or compressed-in-memory import cannot serve.");
            Assert.That(
                clip.length,
                Is.GreaterThan(30f),
                "a bed that loops every few seconds is a stutter, not ambience.");

            // A clip on a source is only half of an output path. This was found by the
            // batch's first PlayMode run, which logged "There are no audio listeners in the
            // scene" thousands of times: AddComponent<Camera> does not give the scene a
            // listener, and before this batch nothing ever played, so the gap was latent.
            var listeners = OpenOwnedScene().GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<AudioListener>(true)).ToArray();
            Assert.That(
                listeners.Length,
                Is.EqualTo(1),
                "the built scene needs exactly one AudioListener - zero mixes the bed into " +
                "nothing, and a rebuild that appends a second one doubles the output.");
            Assert.That(
                listeners[0].gameObject.name,
                Is.EqualTo("Main Camera"),
                "the listener belongs to the camera that carries the scene.");
        }

        /// <summary>
        /// 字体维度（A1）的接线契约。断两件事，因为它们是两种独立的失败：
        /// <c>uiFont</c> 槽位在重建后为 null，是 ambienceClip 那一版缺陷的重演；槽位有值但
        /// 场景里的 Text 仍指向 <c>Font.CreateDynamicFontFromOSFont</c> 造出来的运行期字体，
        /// 则是 Day1View.Create 在建层级时就调过 LoadFont 的必然结果——序列化字段赋值发生在
        /// 层级建好之后，没有 ApplyUIFont 这一步，存进场景的仍是系统字体。
        /// </summary>
        [Test]
        public void Scene_WiresProjectUiFontAcrossARebuild()
        {
            const string UIFontPath =
                "Assets/NeonTeahouse/Fonts/fusion-pixel-12px-mono-zh_hans.ttf";
            Assert.That(
                File.Exists(UIFontPath),
                Is.True,
                "工程内没有字体资产；字体是从本地 zip 解包进来的，缺文件说明解包步骤没跑。");

            BuildOwnedScene();
            OpenOwnedScene();
            var view = FindOwned<Day1View>();
            Assert.That(view, Is.Not.Null);

            var projectFont = AssetDatabase.LoadAssetAtPath<Font>(UIFontPath);
            Assert.That(
                projectFont,
                Is.Not.Null,
                "字体文件在但没有导入成 Font 资产——检查它的 .meta 是否被误标成非字体类型。");

            var slot = new SerializedObject(view).FindProperty("uiFont").objectReferenceValue
                as Font;
            Assert.That(
                slot,
                Is.Not.Null,
                "built scene lost uiFont on the last rebuild");
            Assert.That(
                slot,
                Is.SameAs(projectFont),
                "uiFont must be the project asset, not a same-named stand-in.");

            var texts = view.GetComponentsInChildren<Text>(true);
            Assert.That(
                texts.Length,
                Is.GreaterThan(40),
                "the view carries far more Text than this; a small count means the " +
                "hierarchy was not built and the loop below would pass on nothing.");
            foreach (var text in texts)
            {
                Assert.That(
                    text.font,
                    Is.SameAs(projectFont),
                    text.name + " still renders with " +
                    (text.font == null ? "no font" : "'" + text.font.name + "'") +
                    " - uiFont was assigned after the hierarchy was created.");
            }
        }

        /// <summary>
        /// Row D7 is a control, and controls created by <c>Day1View.Build()</c> are not in
        /// the saved hierarchy until the builder runs - the same contract stage 4 batch 3
        /// had to write down for the settings panel. Rebuilt here on purpose so the PlayMode
        /// round cannot pass on a scene that happens to carry a stale tree.
        /// </summary>
        [Test]
        public void Scene_WiresStage4eClearSaveNodes()
        {
            BuildOwnedScene();
            OpenOwnedScene();
            var view = FindOwned<Day1View>();
            Assert.That(view, Is.Not.Null);

            var serialized = new SerializedObject(view);
            foreach (var propertyName in new[]
            {
                "clearSaveButton",
                "dangerHeadingText"
            })
            {
                Assert.That(
                    serialized.FindProperty(propertyName).objectReferenceValue,
                    Is.Not.Null,
                    propertyName + " is missing from the built scene, so the danger row added " +
                    "for row D7 was never rebuilt into the hierarchy the player loads.");
            }

            var button = serialized.FindProperty("clearSaveButton").objectReferenceValue
                as Button;
            Assert.That(
                button.GetComponentInChildren<Text>().text,
                Is.EqualTo(Day1View.ClearSaveLabel),
                "the stored scene must open on the question, not on the answer: an armed " +
                "button would clear the save on the first click after a boot.");
            Assert.That(
                view.ClearSaveArmed,
                Is.False,
                "arming is session state and has nothing to persist.");
            Assert.That(
                button.transform.parent,
                Is.SameAs(view.SettingsPanel.transform),
                "the row belongs inside the settings panel, where the web keeps it " +
                "(index.html:122).");
        }

        [Test]
        public void Scene_WiresStage5NarrativeArt()
        {
            BuildOwnedScene();
            OpenOwnedScene();
            var view = FindOwned<Day1View>();
            Assert.That(view, Is.Not.Null);

            // The 2026-09-20 tea-icon audit traced an empty slot to a silent
            // LoadAssetAtPath<Sprite> returning null, so a reference that exists is
            // not enough: it has to be the file the artist delivered.
            var serialized = new SerializedObject(view);
            foreach (var pair in new[]
            {
                new[]
                {
                    "evidenceSprite",
                    "Assets/NeonTeahouse/Art/Day1/evidence/day1-evidence.png"
                },
                new[]
                {
                    "journalArtSprite",
                    "Assets/NeonTeahouse/Art/Day1/journal/day1.png"
                }
            })
            {
                var sprite = serialized.FindProperty(pair[0]).objectReferenceValue as Sprite;
                Assert.That(
                    sprite,
                    Is.Not.Null,
                    pair[0] + " is empty in the built scene, so the player loads a view " +
                    "with no " + pair[1] + " on screen at all.");
                Assert.That(
                    AssetDatabase.GetAssetPath(sprite),
                    Is.EqualTo(pair[1]),
                    "the wrong asset ended up wired into " + pair[0] + ".");
            }

            Assert.That(view.EvidenceArt, Is.Not.Null);
            Assert.That(view.JournalArt, Is.Not.Null);
            Assert.That(
                view.EvidenceArt.GetComponent<Image>().sprite,
                Is.Not.Null,
                "ApplyArt never reached the baked hierarchy: the node exists but holds no " +
                "sprite, which is the same blank frame the player would notice.");
            Assert.That(
                view.JournalArt.transform.parent,
                Is.SameAs(view.BackroomPanel.transform),
                "the journal page art has to travel with the panel it belongs to.");
        }

        /// <summary>
        /// Rows G1/G5. Same reason as the settings case above: the plate and the three
        /// topbar buttons are built inside <c>Day1View.Build()</c>, so a scene saved
        /// before this stage carries none of them and the PlayMode round would boot into
        /// a day with no door. Rebuilding here is the contract.
        /// </summary>
        [Test]
        public void Scene_WiresStage6MenuAndTopbarNodes()
        {
            BuildOwnedScene();
            OpenOwnedScene();
            var view = FindOwned<Day1View>();
            Assert.That(view, Is.Not.Null);

            var serialized = new SerializedObject(view);
            foreach (var propertyName in new[]
            {
                "menuPanel",
                "newGameButton",
                "menuContinueButton",
                "menuSaveHintText",
                "menuSettingsButton",
                "topMenuButton",
                "topSaveButton",
                "topResetButton"
            })
            {
                Assert.That(
                    serialized.FindProperty(propertyName).objectReferenceValue,
                    Is.Not.Null,
                    propertyName + " is missing from the built scene, so the front door " +
                    "and top bar added for rows G1/G5 were never rebuilt into the " +
                    "hierarchy the player loads.");
            }

            // The web boots into showMainMenu() (main_extended.js:1283-1291), so the door
            // being up in the saved scene is not a runtime accident to be corrected by
            // Awake: it is the state the player is handed.
            Assert.That(
                view.MenuPanel.activeSelf,
                Is.True,
                "the built scene must open behind the door, the way the web opens on it.");
            Assert.That(
                serialized.FindProperty("menuPanel").objectReferenceValue,
                Is.SameAs(view.MenuPanel));

            var menuIndex = view.MenuPanel.transform.GetSiblingIndex();
            Assert.That(
                menuIndex,
                Is.LessThan(view.SettingsPanel.transform.GetSiblingIndex()),
                "the settings page has to draw over the door it is reached from.");
            Assert.That(
                menuIndex,
                Is.LessThan(view.NoticePanel.transform.GetSiblingIndex()),
                "the toast has to stay readable over the door.");
            Assert.That(
                view.transform.GetChild(view.transform.childCount - 1).gameObject,
                Is.SameAs(view.NoticePanel),
                "the notice bar keeps the topmost slot; the plate slides in below it.");
            AssertSettingsModalOrdering(view);
        }

        private static void AssertSettingsModalOrdering(Day1View view)
        {
            var blocker = FindDescendant(view.transform, "ModalBlocker");
            Assert.That(blocker, Is.Not.Null);
            Assert.That(blocker.activeSelf, Is.False);
            view.OpenSettings();
            Assert.That(view.SettingsPanel.activeSelf && blocker.activeSelf, Is.True);
            Assert.That(blocker.GetComponent<Image>().raycastTarget, Is.True);
            Assert.That(blocker.transform.GetSiblingIndex(),
                Is.LessThan(view.SettingsPanel.transform.GetSiblingIndex()));
            Assert.That(view.MenuPanel.transform.GetSiblingIndex(),
                Is.LessThan(blocker.transform.GetSiblingIndex()));
            Assert.That(view.SettingsPanel.transform.GetSiblingIndex(),
                Is.LessThan(view.NoticePanel.transform.GetSiblingIndex()));
            var background = view.MenuPanel.GetComponent<CanvasGroup>();
            Assert.That(background, Is.Not.Null);
            Assert.That(background.interactable || background.blocksRaycasts, Is.False);
            view.CloseSettings();
            Assert.That(view.SettingsPanel.activeSelf, Is.False);
            Assert.That(view.MenuPanel.activeSelf, Is.True);
            // The built scene opens on the main menu, itself a modal. Returning from
            // settings must keep gameplay blocked while making the menu usable again.
            Assert.That(blocker.activeSelf, Is.True);
            Assert.That(blocker.transform.GetSiblingIndex(), Is.LessThan(view.MenuPanel.transform.GetSiblingIndex()));
            Assert.That(view.MenuPanel.transform.GetSiblingIndex(), Is.LessThan(view.NoticePanel.transform.GetSiblingIndex()));
            Assert.That(background.interactable && background.blocksRaycasts, Is.True);
        }

        private static GameObject FindRoot(GameObject[] roots, string name)
        {
            return roots.FirstOrDefault(item => item.name == name);
        }

        private static GameObject FindDescendant(Transform parent, string name)
        {
            foreach (Transform child in parent)
            {
                if (child.name == name)
                {
                    return child.gameObject;
                }

                var nested = FindDescendant(child, name);
                if (nested != null)
                {
                    return nested;
                }
            }

            return null;
        }
    }
}