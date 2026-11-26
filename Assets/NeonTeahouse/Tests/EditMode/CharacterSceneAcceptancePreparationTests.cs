#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using NeonTeahouse.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace NeonTeahouse.Tests
{
    // Draft for NeonTeahouse.Tests.EditMode; run alone before the PlayMode draft.
    [Ignore("Requires local DAY1_EVIDENCE_DIR manual acceptance preparation; excluded from default portable EditMode run.")]
    public sealed class CharacterSceneAcceptancePreparationTests
    {
        private const string Original = "Assets/NeonTeahouse/Scenes/Day1VerticalSlice.unity";
        private const string Copy = "Assets/NeonTeahouse/Tests/PlayMode/CharacterSceneAcceptance.unity";
        private const string MetadataName = "character-scene-preparation.json";
        private const string Scope = "formal saved scene copy, inactive bootstrap with injected memory store; no disk Awake/boot verification";

        [Test]
        public void ReferenceInventory_AcceptsUnassignedCameraTarget()
        {
            var scene = EditorSceneManager.NewPreviewScene();
            try
            {
                var cameraObject = new GameObject("Reference inventory camera");
                SceneManager.MoveGameObjectToScene(cameraObject, scene);
                var camera = cameraObject.AddComponent<Camera>();
                using (var serialized = new SerializedObject(camera))
                {
                    var target = serialized.FindProperty("m_TargetTexture");
                    TestContext.Out.WriteLine("Unassigned target: id=" + target.objectReferenceEntityIdValue +
                        "; None=" + EntityId.None + "; equalsNone=" +
                        (target.objectReferenceEntityIdValue == EntityId.None) + "; equalsDefault=" +
                        (target.objectReferenceEntityIdValue == default(EntityId)));
                    Assert.That(target.objectReferenceValue, Is.Null);
                    Assert.That(target.objectReferenceEntityIdValue, Is.EqualTo(EntityId.None));
                }
                Assert.That(ReferenceInventory(scene), Is.Not.Empty);
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        [Test, Explicit("Manual evidence preparation: requires a fresh DAY1_EVIDENCE_DIR and creates a persistent PlayMode scene copy.")]
        [Category("ManualPreparation"), Timeout(600000)]
        public void SaveFormalSceneCopy_WithOnlyBootstrapDeactivated_ThenLeaveEmptyScene()
        {
            Assert.That(EditorApplication.isPlayingOrWillChangePlaymode, Is.False);
            var destination = Environment.GetEnvironmentVariable("DAY1_EVIDENCE_DIR");
            Assert.That(!string.IsNullOrWhiteSpace(destination) && Path.IsPathFullyQualified(destination) &&
                Directory.Exists(destination), Is.True, "DAY1_EVIDENCE_DIR must be an existing absolute directory.");
            for (var i = 0; i < SceneManager.sceneCount; i++)
                Assert.That(SceneManager.GetSceneAt(i).isDirty, Is.False, "Refuse to discard an unsaved editor scene.");

            var originalPath = Absolute(Original);
            var copyPath = Absolute(Copy);
            var metadataPath = Path.Combine(Path.GetFullPath(destination), MetadataName);
            Assert.That(File.Exists(originalPath), Is.True, originalPath);
            Assert.That(Directory.Exists(Path.GetDirectoryName(copyPath)), Is.True, "Use the existing PlayMode parent directory.");
            Assert.That(File.Exists(copyPath), Is.False, "Parent must handle any prior acceptance copy; this test never overwrites or deletes it.");
            Assert.That(File.Exists(copyPath + ".meta"), Is.False, "A prior scene meta also requires parent attention.");
            Assert.That(AssetDatabase.LoadAssetAtPath<SceneAsset>(Copy), Is.Null);
            Assert.That(File.Exists(metadataPath), Is.False, "Use a fresh evidence directory; preparation metadata is never overwritten.");
            var originalBytes = File.ReadAllBytes(originalPath);
            var originalHash = Hash(originalBytes);
            var opened = false;
            try
            {
                var scene = EditorSceneManager.OpenScene(Original, OpenSceneMode.Single);
                opened = true;
                var bootstrap = Components<Day1Bootstrap>(scene).Single();
                Assert.That(bootstrap.gameObject.activeSelf, Is.True, "The formal scene must retain its production Bootstrap state.");
                Assert.That(bootstrap.gameObject.activeInHierarchy, Is.True);
                Assert.That(bootstrap.Flow, Is.Null, "EditMode opening must not construct an application session.");
                Assert.That(bootstrap.IsSaveStoreBound, Is.False);
                Assert.That(bootstrap.AmbienceSource, Is.Null);
                var serialized = new SerializedObject(bootstrap);
                var registry = Required<CharacterModelRegistry>(serialized, "characterRegistry");
                Assert.That(registry.Validate(), Is.Empty);
                var stage = Required<CharacterStagePresenter>(serialized, "characterStage");
                Assert.That(stage, Is.SameAs(bootstrap.CharacterStage));
                Assert.That(stage.gameObject.scene, Is.EqualTo(scene));
                Assert.That(stage.transform.IsChildOf(bootstrap.transform), Is.False, "Deactivating Bootstrap must leave the saved world stage active.");
                Assert.That(Required<Day1View>(serialized, "view"), Is.SameAs(bootstrap.View));
                Required<TextAsset>(serialized, "day1Json");
                Required<TextAsset>(serialized, "teaJson");
                Assert.That(bootstrap.StaticPresenter, Is.Null, "The saved scene still uses the legacy static route; parent must review the formal scene.");
                Assert.That(bootstrap.CubismPresenter, Is.Null, "The saved scene still uses the legacy Cubism route; parent must review the formal scene.");
                Assert.That(Components<CharacterStagePresenter>(scene).Count(), Is.EqualTo(1));
                Assert.That(Components<Day1View>(scene).Count(), Is.EqualTo(1));
                Assert.That(Components<Camera>(scene).Count(c => c.CompareTag("MainCamera")), Is.EqualTo(1));

                var references = ReferenceInventory(scene);
                var bootstrapJson = EditorJsonUtility.ToJson(bootstrap);
                var viewJson = EditorJsonUtility.ToJson(bootstrap.View);
                var stageJson = EditorJsonUtility.ToJson(stage);
                var bootstrapHierarchy = Hierarchy(bootstrap.transform);
                var bootstrapFileId = GlobalObjectId.GetGlobalObjectIdSlow(bootstrap.gameObject)
                    .targetObjectId.ToString(CultureInfo.InvariantCulture);
                var activeStates = ActiveStates(scene);
                bootstrap.gameObject.SetActive(false);
                Assert.That(stage.isActiveAndEnabled, Is.True);
                Assert.That(EditorJsonUtility.ToJson(bootstrap), Is.EqualTo(bootstrapJson));
                Assert.That(EditorJsonUtility.ToJson(bootstrap.View), Is.EqualTo(viewJson));
                Assert.That(EditorJsonUtility.ToJson(stage), Is.EqualTo(stageJson));
                Assert.That(ReferenceInventory(scene), Is.EqualTo(references));
                var expectedStates = (string[])activeStates.Clone();
                var activeEntry = bootstrapHierarchy + "=True";
                var index = Array.IndexOf(expectedStates, activeEntry);
                Assert.That(index, Is.GreaterThanOrEqualTo(0));
                expectedStates[index] = bootstrapHierarchy + "=False";
                Array.Sort(expectedStates, StringComparer.Ordinal);
                Assert.That(ActiveStates(scene), Is.EqualTo(expectedStates));
                Assert.That(File.Exists(copyPath), Is.False);
                Assert.That(EditorSceneManager.SaveScene(scene, Copy, true), Is.True, "Save AS COPY only; never save the formal scene.");
                Assert.That(scene.path, Is.EqualTo(Original));
                Assert.That(File.ReadAllBytes(originalPath), Is.EqualTo(originalBytes), "Formal scene bytes must not change.");

                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                var copyScene = EditorSceneManager.OpenScene(Copy, OpenSceneMode.Single);
                var copiedBootstrap = Components<Day1Bootstrap>(copyScene).Single();
                Assert.That(copiedBootstrap.gameObject.activeSelf, Is.False, "The saved copy, not merely the open editor object, must be inactive.");
                Assert.That(copiedBootstrap.gameObject.activeInHierarchy, Is.False);
                Assert.That(copiedBootstrap.Flow, Is.Null);
                Assert.That(copiedBootstrap.IsSaveStoreBound, Is.False);
                Assert.That(copiedBootstrap.CharacterStage.isActiveAndEnabled, Is.True);
                Assert.That(ReferenceInventory(copyScene), Is.EqualTo(references), "All scene and asset references must survive Save AS COPY and reopen.");
                Assert.That(ActiveStates(copyScene), Is.EqualTo(expectedStates));
                Assert.That(File.ReadAllBytes(originalPath), Is.EqualTo(originalBytes));

                var metadata = new Preparation
                {
                    formatVersion = 1,
                    preparedUtc = DateTime.UtcNow.ToString("o"),
                    unityVersion = Application.unityVersion,
                    platform = Application.platform.ToString(),
                    operatingSystem = SystemInfo.operatingSystem,
                    originalAssetPath = Original,
                    originalAbsolutePath = originalPath,
                    originalSha256Before = originalHash,
                    originalSha256After = Hash(File.ReadAllBytes(originalPath)),
                    copyAssetPath = Copy,
                    copyAbsolutePath = copyPath,
                    copySha256 = Hash(File.ReadAllBytes(copyPath)),
                    bootstrapHierarchy = bootstrapHierarchy,
                    bootstrapGameObjectFileId = bootstrapFileId,
                    bootstrapInactive = true,
                    referenceCount = references.Length,
                    referenceInventorySha256 = Hash(Encoding.UTF8.GetBytes(string.Join("\n", references))),
                    references = references,
                    disclosedDifference = "Only intentional scene edit: Day1Bootstrap GameObject activeSelf true -> false; all serialized scene/asset references and other active states preserved.",
                    scope = Scope,
                    limitations = "EditMode preparation only; not PlayMode acceptance, scene boot, disk save, audio or four-night route evidence. SaveScene may normalize Unity serialization."
                };
                using (var stream = new FileStream(metadataPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                using (var writer = new StreamWriter(stream, new UTF8Encoding(false)))
                    writer.Write(JsonUtility.ToJson(metadata, true));
                var written = JsonUtility.FromJson<Preparation>(File.ReadAllText(metadataPath));
                Assert.That(written.copySha256, Is.EqualTo(metadata.copySha256));
                Assert.That(written.originalSha256Before, Is.EqualTo(written.originalSha256After));
                TestContext.Out.WriteLine("Prepared copy: " + copyPath + "; metadata: " + metadataPath);
            }
            finally
            {
                if (opened) EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                Assert.That(File.ReadAllBytes(originalPath), Is.EqualTo(originalBytes), "The formal scene must remain byte-for-byte unchanged, including on failure.");
                if (opened)
                {
                    Assert.That(SceneManager.GetActiveScene().GetRootGameObjects(), Is.Empty);
                    Assert.That(SceneManager.GetActiveScene().path, Is.Empty);
                }
            }
        }

        private static T Required<T>(SerializedObject source, string field) where T : Object
        {
            var property = source.FindProperty(field);
            Assert.That(property, Is.Not.Null, field);
            var value = property.objectReferenceValue as T;
            Assert.That(value, Is.Not.Null, "Formal saved scene lacks " + field + "; do not rebuild or patch it inside this test.");
            return value;
        }

        private static IEnumerable<T> Components<T>(Scene scene) where T : Component =>
            scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<T>(true));

        private static string Hierarchy(Transform value) => value.parent == null
            ? value.GetSiblingIndex() + ":" + value.name
            : Hierarchy(value.parent) + "/" + value.GetSiblingIndex() + ":" + value.name;

        private static string Identity(Object value)
        {
            if (value == null) return "null";
            if (EditorUtility.IsPersistent(value))
            {
                Assert.That(AssetDatabase.TryGetGUIDAndLocalFileIdentifier(value, out string guid, out long localId), Is.True);
                return "asset:" + guid + ":" + localId;
            }
            if (value is GameObject go) return "scene:" + Hierarchy(go.transform);
            if (value is Component component)
            {
                var peers = component.GetComponents<Component>();
                return "scene:" + Hierarchy(component.transform) + ":component:" + Array.IndexOf(peers, component) + ":" + component.GetType().FullName;
            }
            Assert.Fail("Unexpected nonpersistent serialized reference: " + value.name + " (" + value.GetType().FullName + ")");
            return null;
        }

        private static string[] ReferenceInventory(Scene scene)
        {
            var entries = new List<string>();
            foreach (var transform in Components<Transform>(scene))
            {
                foreach (var component in transform.GetComponents<Component>())
                {
                    Assert.That(component, Is.Not.Null, "Missing script in formal saved hierarchy: " + Hierarchy(transform));
                    var iterator = new SerializedObject(component).GetIterator();
                    while (iterator.Next(true))
                    {
                        if (iterator.propertyType != SerializedPropertyType.ObjectReference) continue;
                        Assert.That(iterator.objectReferenceValue != null ||
                            iterator.objectReferenceEntityIdValue == EntityId.None,
                            Is.True, "Missing serialized object: " + iterator.propertyPath);
                        entries.Add(Identity(component) + "|" + iterator.propertyPath + "=" + Identity(iterator.objectReferenceValue));
                    }
                }
            }
            return entries.OrderBy(s => s, StringComparer.Ordinal).ToArray();
        }

        private static string[] ActiveStates(Scene scene) => Components<Transform>(scene)
            .Select(t => Hierarchy(t) + "=" + t.gameObject.activeSelf).OrderBy(s => s, StringComparer.Ordinal).ToArray();

        private static string Absolute(string assetPath) => Path.GetFullPath(Path.Combine(Application.dataPath, "..", assetPath));
        private static string Hash(byte[] bytes)
        {
            using (var sha = SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "").ToLowerInvariant();
        }

        [Serializable]
        private sealed class Preparation
        {
            public int formatVersion, referenceCount;
            public string preparedUtc, unityVersion, platform, operatingSystem;
            public string originalAssetPath, originalAbsolutePath, originalSha256Before, originalSha256After;
            public string copyAssetPath, copyAbsolutePath, copySha256, bootstrapHierarchy, bootstrapGameObjectFileId;
            public string referenceInventorySha256, disclosedDifference, scope, limitations;
            public bool bootstrapInactive;
            public string[] references;
        }
    }
}
#endif
