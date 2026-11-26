#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using NeonTeahouse.Editor;
using NeonTeahouse.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace NeonTeahouse.Tests
{
    [Ignore("Requires local DAY1_EVIDENCE_DIR manual acceptance preparation; excluded from default portable EditMode run.")]
    public sealed class InteractionBPreparationTests
    {
        private const string Formal = "Assets/NeonTeahouse/Scenes/Day1VerticalSlice.unity";
        private const string Copy = "Assets/NeonTeahouse/Tests/PlayMode/InteractionBScene.unity";
        private const string Scope = "Injected saved Interaction B scene; permanently inactive Bootstrap; memory store only; production Awake, disk persistence and audio output not tested.";

        [Test, Explicit("Manual evidence preparation: requires a fresh DAY1_EVIDENCE_DIR and creates persistent test assets.")]
        [Category("ManualPreparation"), Timeout(600000)]
        public void BakeIsolatedScene_SaveInactiveCopy_LeaveEmptyScene()
        {
            Assert.That(EditorApplication.isPlayingOrWillChangePlaymode, Is.False);
            for (var i = 0; i < SceneManager.sceneCount; i++)
                Assert.That(SceneManager.GetSceneAt(i).isDirty, Is.False,
                    "Refuse to discard any pre-existing dirty scene before the authorized builder runs.");
            var directory = Environment.GetEnvironmentVariable("DAY1_EVIDENCE_DIR");
            Assert.That(!string.IsNullOrWhiteSpace(directory) && Path.IsPathFullyQualified(directory) && Directory.Exists(directory), Is.True);
            directory = Path.GetFullPath(directory);
            Assert.That(Directory.GetFileSystemEntries(directory), Is.Empty, "Preparation requires a fresh evidence directory.");
            var receipt = Path.Combine(directory, "interaction-b-preparation.json");
            var formalPath = Absolute(Formal); var copyPath = Absolute(Copy);
            Assert.That(Directory.Exists(Path.GetDirectoryName(copyPath)), Is.True);
            Assert.That(File.Exists(copyPath) || File.Exists(copyPath + ".meta") || File.Exists(receipt), Is.False,
                "Exclusive create guard: never overwrite a scene, scene meta or receipt from another run.");
            Assert.That(AssetDatabase.LoadAssetAtPath<SceneAsset>(Copy), Is.Null);
            var persistent = FingerprintPersistent();
            Scene owned = default;
            var formalBytes = File.ReadAllBytes(formalPath);
            var buildSettings = EditorBuildSettings.scenes.Select(entry => entry.path + "|" + entry.enabled + "|" + entry.guid).ToArray();
            var bakedPath = "Assets/NeonTeahouse/Tests/Generated/InteractionB-" + Guid.NewGuid().ToString("N") + "/Day1.unity";
            try
            {
                // Keep the generated source and its material: the persistent copy references them.
                owned = Day1SceneBuilder.BuildIsolated(bakedPath);
                SceneManager.SetActiveScene(owned);
                Assert.That(owned.path, Is.EqualTo(bakedPath));
                Assert.That(owned.isDirty, Is.False);
                var bootstrap = Components<Day1Bootstrap>(owned).Single();
                Assert.That(bootstrap.gameObject.activeInHierarchy, Is.True);
                Assert.That(bootstrap.Flow, Is.Null); Assert.That(bootstrap.IsSaveStoreBound, Is.False);
                Assert.That(bootstrap.AmbienceSource, Is.Null);
                var stage = bootstrap.CharacterStage; var view = bootstrap.View;
                Assert.That(stage, Is.Not.Null); Assert.That(view, Is.Not.Null);
                Assert.That(stage.transform.IsChildOf(bootstrap.transform), Is.False);
                Assert.That(view.transform.IsChildOf(bootstrap.transform), Is.False);
                using (var source = new SerializedObject(bootstrap))
                {
                    var registry = source.FindProperty("characterRegistry").objectReferenceValue as CharacterModelRegistry;
                    Assert.That(registry, Is.Not.Null); Assert.That(registry.Validate(), Is.Empty);
                    var nights = source.FindProperty("nightJson");
                    Assert.That(nights.arraySize, Is.GreaterThanOrEqualTo(3));
                    for (var i = 0; i < 3; i++) Assert.That(nights.GetArrayElementAtIndex(i).objectReferenceValue, Is.Not.Null);
                }
                var references = References(owned); var active = ActiveStates(owned);
                var serialized = Components<Component>(owned).ToDictionary(Identity, c => EditorJsonUtility.ToJson(c));
                var scalarProperties = ScalarProperties(owned);
                var host = Hierarchy(bootstrap.transform);
                var hostId = GlobalObjectId.GetGlobalObjectIdSlow(bootstrap.gameObject).targetObjectId.ToString(CultureInfo.InvariantCulture);
                bootstrap.gameObject.SetActive(false);
                Assert.That(stage.isActiveAndEnabled && view.isActiveAndEnabled, Is.True);
                CollectionAssert.AreEqual(references, References(owned));
                foreach (var component in Components<Component>(owned))
                    Assert.That(EditorJsonUtility.ToJson(component), Is.EqualTo(serialized[Identity(component)]), Identity(component));
                var index = Array.IndexOf(active, host + "=True"); Assert.That(index, Is.GreaterThanOrEqualTo(0));
                active[index] = host + "=False"; Array.Sort(active, StringComparer.Ordinal);
                CollectionAssert.AreEqual(active, ActiveStates(owned));
                Assert.That(File.Exists(copyPath) || File.Exists(copyPath + ".meta") || File.Exists(receipt), Is.False);
                Assert.That(EditorSceneManager.SaveScene(owned, Copy, saveAsCopy: true), Is.True);
                Assert.That(owned.path, Is.EqualTo(bakedPath));
                CollectionAssert.AreEqual(formalBytes, File.ReadAllBytes(formalPath));
                // Only the builder's newly created scene is intentionally discarded here.
                owned = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                owned = EditorSceneManager.OpenScene(Copy, OpenSceneMode.Single);
                var copied = Components<Day1Bootstrap>(owned).Single();
                Assert.That(copied.gameObject.activeSelf, Is.False);
                Assert.That(copied.Flow, Is.Null); Assert.That(copied.IsSaveStoreBound, Is.False);
                CollectionAssert.AreEqual(references, References(owned));
                CollectionAssert.AreEqual(scalarProperties, ScalarProperties(owned));
                var copiedHostId = GlobalObjectId.GetGlobalObjectIdSlow(copied.gameObject).targetObjectId.ToString(CultureInfo.InvariantCulture);
                Assert.That(copiedHostId, Is.EqualTo(hostId), "Bootstrap GameObject fileID changed across SaveScene(saveAsCopy:true).");
                CollectionAssert.AreEqual(active, ActiveStates(owned));
                Assert.That(owned.isDirty, Is.False);
                var metadata = new Receipt
                {
                    formatVersion = 1, preparedUtc = DateTime.UtcNow.ToString("o"), unityVersion = Application.unityVersion,
                    environment = SystemInfo.operatingSystem, scope = Scope,
                    formalAssetPath = Formal, copyAssetPath = Copy, formalAbsolutePath = formalPath, copyAbsolutePath = copyPath,
                    generatedSourceAssetPath = bakedPath,
                    formalSha256 = Hash(formalBytes), copySha256 = Hash(File.ReadAllBytes(copyPath)),
                    formalMetaSha256 = Hash(File.ReadAllBytes(formalPath + ".meta")), copyMetaSha256 = Hash(File.ReadAllBytes(copyPath + ".meta")),
                    bootstrapGameObjectFileId = hostId, bootstrapInactive = true, references = references,
                    referenceSha256 = Hash(Encoding.UTF8.GetBytes(string.Join("\n", references))),
                    difference = "Day1SceneBuilder.BuildIsolated generated test assets without rewriting the formal scene or build settings. SaveScene(saveAsCopy:true) changes only the generated Bootstrap host activeSelf to false; serialized component data, references and other active flags match the isolated source. Keep the generated source folder while using this copy.",
                    command = Environment.GetEnvironmentVariable("DAY1_ACCEPTANCE_COMMAND") ?? "Command not supplied; record coordinator command alongside NUnit results."
                };
                using (var stream = new FileStream(receipt, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                using (var writer = new StreamWriter(stream, new UTF8Encoding(false))) writer.Write(JsonUtility.ToJson(metadata, true));
                Assert.That(JsonUtility.FromJson<Receipt>(File.ReadAllText(receipt)).copySha256, Is.EqualTo(metadata.copySha256));
                TestContext.Out.WriteLine(receipt);
            }
            finally
            {
                // Do not discard an unexpected dirty scene on failure.
                if (owned.IsValid() && owned.isLoaded && SceneManager.GetActiveScene() == owned &&
                    (owned.path == bakedPath || !owned.isDirty))
                    EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                CollectionAssert.AreEqual(formalBytes, File.ReadAllBytes(formalPath));
                CollectionAssert.AreEqual(buildSettings,
                    EditorBuildSettings.scenes.Select(entry => entry.path + "|" + entry.enabled + "|" + entry.guid).ToArray());
                CollectionAssert.AreEqual(persistent, FingerprintPersistent());
            }
            Assert.That(SceneManager.GetActiveScene().GetRootGameObjects(), Is.Empty);
        }

        private static IEnumerable<T> Components<T>(Scene scene) where T : Component =>
            scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<T>(true));
        private static string Hierarchy(Transform t) => (t.parent == null ? "" : Hierarchy(t.parent) + "/") + t.GetSiblingIndex() + ":" + t.name;
        private static string Identity(Object value)
        {
            if (value == null) return "null";
            if (EditorUtility.IsPersistent(value))
            {
                Assert.That(AssetDatabase.TryGetGUIDAndLocalFileIdentifier(value, out string guid, out long id), Is.True);
                return "asset:" + guid + ":" + id;
            }
            if (value is GameObject go) return Hierarchy(go.transform);
            if (value is Component c) return Hierarchy(c.transform) + ":" + Array.IndexOf(c.GetComponents<Component>(), c) + ":" + c.GetType().FullName;
            throw new InvalidOperationException("Unknown serialized reference type: " + value.GetType().FullName);
        }
        private static IEnumerable<Object> SerializedTargets(Scene scene)
        {
            foreach (var transform in scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true)))
            {
                yield return transform.gameObject;
                foreach (var component in transform.GetComponents<Component>()) if (component != null) yield return component;
            }
        }
        private static string[] ScalarProperties(Scene scene)
        {
            var entries = new List<string>();
            foreach (var target in SerializedTargets(scene))
            using (var source = new SerializedObject(target))
            {
                var iterator = source.GetIterator();
                while (iterator.Next(true))
                {
                    if (iterator.propertyType == SerializedPropertyType.ObjectReference ||
                        iterator.propertyType == SerializedPropertyType.ExposedReference ||
                        IsSceneSpecificId(iterator.propertyPath) ||
                        (target is GameObject && iterator.propertyPath == "m_IsActive")) continue;
                    entries.Add(Identity(target) + "|" + iterator.propertyPath + "|" + iterator.propertyType + "=" + ScalarValue(iterator));
                }
            }
            return entries.OrderBy(s => s, StringComparer.Ordinal).ToArray();
        }
        private static bool IsSceneSpecificId(string propertyPath) =>
            propertyPath.EndsWith("m_LocalIdentfierInFile", StringComparison.Ordinal) ||
            propertyPath.EndsWith("m_LocalIdentifierInFile", StringComparison.Ordinal);
        private static string ScalarValue(SerializedProperty property)
        {
            switch (property.propertyType)
            {
                case SerializedPropertyType.Integer: return property.longValue.ToString(CultureInfo.InvariantCulture);
                case SerializedPropertyType.Boolean: return property.boolValue ? "true" : "false";
                case SerializedPropertyType.Float: return property.doubleValue.ToString("R", CultureInfo.InvariantCulture);
                case SerializedPropertyType.String: return property.stringValue ?? "";
                case SerializedPropertyType.Enum: return property.enumValueIndex.ToString(CultureInfo.InvariantCulture) + ":" + string.Join(",", property.enumDisplayNames);
                case SerializedPropertyType.Color: return property.colorValue.r.ToString("R", CultureInfo.InvariantCulture) + "," + property.colorValue.g.ToString("R", CultureInfo.InvariantCulture) + "," + property.colorValue.b.ToString("R", CultureInfo.InvariantCulture) + "," + property.colorValue.a.ToString("R", CultureInfo.InvariantCulture);
                case SerializedPropertyType.Vector2: return property.vector2Value.x.ToString("R", CultureInfo.InvariantCulture) + "," + property.vector2Value.y.ToString("R", CultureInfo.InvariantCulture);
                case SerializedPropertyType.Vector3: return property.vector3Value.x.ToString("R", CultureInfo.InvariantCulture) + "," + property.vector3Value.y.ToString("R", CultureInfo.InvariantCulture) + "," + property.vector3Value.z.ToString("R", CultureInfo.InvariantCulture);
                case SerializedPropertyType.Vector4: return property.vector4Value.x.ToString("R", CultureInfo.InvariantCulture) + "," + property.vector4Value.y.ToString("R", CultureInfo.InvariantCulture) + "," + property.vector4Value.z.ToString("R", CultureInfo.InvariantCulture) + "," + property.vector4Value.w.ToString("R", CultureInfo.InvariantCulture);
                case SerializedPropertyType.Quaternion: return property.quaternionValue.x.ToString("R", CultureInfo.InvariantCulture) + "," + property.quaternionValue.y.ToString("R", CultureInfo.InvariantCulture) + "," + property.quaternionValue.z.ToString("R", CultureInfo.InvariantCulture) + "," + property.quaternionValue.w.ToString("R", CultureInfo.InvariantCulture);
                case SerializedPropertyType.Rect: return property.rectValue.ToString();
                case SerializedPropertyType.Bounds: return property.boundsValue.ToString();
                case SerializedPropertyType.Vector2Int: return property.vector2IntValue.x + "," + property.vector2IntValue.y;
                case SerializedPropertyType.Vector3Int: return property.vector3IntValue.x + "," + property.vector3IntValue.y + "," + property.vector3IntValue.z;
                case SerializedPropertyType.RectInt: return property.rectIntValue.ToString();
                case SerializedPropertyType.BoundsInt: return property.boundsIntValue.ToString();
                case SerializedPropertyType.Character: return property.intValue.ToString(CultureInfo.InvariantCulture);
                case SerializedPropertyType.LayerMask: return property.intValue.ToString(CultureInfo.InvariantCulture);
                case SerializedPropertyType.AnimationCurve: return property.animationCurveValue == null ? "null" : JsonUtility.ToJson(property.animationCurveValue);
                case SerializedPropertyType.Hash128: return property.hash128Value.ToString();
                case SerializedPropertyType.ManagedReference: return property.managedReferenceFullTypename + ":" + property.managedReferenceId.ToString(CultureInfo.InvariantCulture);
                default:
                    return property.type + ":" + (property.hasChildren ? "children" : "scalar");
            }
        }
        private static string[] References(Scene scene)
        {
            var entries = new List<string>();
            foreach (var c in Components<Component>(scene))
            {
                Assert.That(c, Is.Not.Null, "Missing scene script");
                using (var source = new SerializedObject(c))
                {
                    var it = source.GetIterator();
                    while (it.Next(true)) if (it.propertyType == SerializedPropertyType.ObjectReference)
                    {
                        Assert.That(it.objectReferenceValue != null || it.objectReferenceEntityIdValue == EntityId.None, Is.True, it.propertyPath);
                        entries.Add(Identity(c) + "|" + it.propertyPath + "=" + Identity(it.objectReferenceValue));
                    }
                }
            }
            return entries.OrderBy(s => s, StringComparer.Ordinal).ToArray();
        }
        private static string[] ActiveStates(Scene scene) => Components<Transform>(scene)
            .Select(t => Hierarchy(t) + "=" + t.gameObject.activeSelf).OrderBy(s => s, StringComparer.Ordinal).ToArray();
        private static string[] FingerprintPersistent() => !Directory.Exists(Application.persistentDataPath) ? Array.Empty<string>() :
            Directory.GetFiles(Application.persistentDataPath, "*", SearchOption.AllDirectories)
            .Select(p => Path.GetRelativePath(Application.persistentDataPath, p) + "=" + Hash(File.ReadAllBytes(p)))
            .OrderBy(p => p, StringComparer.Ordinal).ToArray();
        private static string Absolute(string asset) => Path.GetFullPath(Path.Combine(Application.dataPath, "..", asset));
        private static string Hash(byte[] bytes) { using (var h = SHA256.Create()) return BitConverter.ToString(h.ComputeHash(bytes)).Replace("-", "").ToLowerInvariant(); }
        [Serializable] private sealed class Receipt
        {
            public int formatVersion;
            public string preparedUtc, unityVersion, environment, command, scope, difference, formalAssetPath, copyAssetPath;
            public string generatedSourceAssetPath;
            public string formalAbsolutePath, copyAbsolutePath, formalSha256, copySha256, formalMetaSha256, copyMetaSha256;
            public string bootstrapGameObjectFileId, referenceSha256;
            public bool bootstrapInactive;
            public string[] references;
        }
    }
}
#endif
