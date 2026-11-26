using System;
using System.Collections.Generic;
using NeonTeahouse.Content;
using NeonTeahouse.Editor;
using NeonTeahouse.Flow;
using NeonTeahouse.Tea;
using NeonTeahouse.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace NeonTeahouse.Tests
{
    /// <summary>
    /// Task 21's whole claim in one sentence: the builder stops spelling art paths and starts reading
    /// them from day1.json through DayArtPaths, and the only acceptable result is the same set of
    /// files it pointed at before. The four expected strings below are the literals
    /// Day1SceneBuilder carried up to this change, written out rather than imported, so deleting them
    /// from the builder cannot quietly move the goalposts.
    ///
    /// Rows 2 and 3 read the scene file, which means they pass against the scene the OLD builder
    /// baked as well - that is deliberate. They run once before the re-bake (the baseline) and once
    /// after it (the proof); the reference multiset diff in the plan's step 5 is what ties the two
    /// runs to each other.
    /// </summary>
    public sealed class Day1SceneArtSourceTests
    {
        private const string ScenePath = "Assets/NeonTeahouse/Scenes/Day1VerticalSlice.unity";
        private const string TeaJsonPath = "Assets/NeonTeahouse/Data/tea.json";

        private const string Background =
            "Assets/NeonTeahouse/Art/Day1/background/day1-ciensi-memory.png";
        private const string Evidence =
            "Assets/NeonTeahouse/Art/Day1/evidence/day1-evidence.png";
        private const string Journal =
            "Assets/NeonTeahouse/Art/Day1/journal/day1.png";
        private const string Transition =
            "Assets/NeonTeahouse/Art/Day1/transition/day1.png";

        [Test]
        public void EveryArtKeyTheSceneConsumes_ResolvesToTheFileItAlreadyLoaded()
        {
            var content = Day1ContentLoader.Load(
                TestFiles.Read(Day1Fixtures.CanonicalContentPath));

            Assert.That(
                Day1SceneBuilder.ArtAssetPath(content.art.background, "art.background"),
                Is.EqualTo(Background));
            Assert.That(
                Day1SceneBuilder.ArtAssetPath(content.art.evidence, "art.evidence"),
                Is.EqualTo(Evidence));
            Assert.That(
                Day1SceneBuilder.ArtAssetPath(content.art.journal, "art.journal"),
                Is.EqualTo(Journal));

            // The fourth key still has no node to draw it - the transition figure has gone uncited
            // since the art drop. It maps, and it maps into the folder its three siblings came from,
            // so what Stage 13 inherits is a missing node rather than a missing rule.
            Assert.That(
                Day1SceneBuilder.ArtAssetPath(content.art.transition, "art.transition"),
                Is.EqualTo(Transition));
        }

        [Test]
        public void TheBuiltScene_StillLoadsThoseFilesAndNotTheirNeighbours()
        {
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            var background = FindNamedSprite("Day1Background");
            Assert.That(
                background,
                Is.Not.Null,
                "the opened scene has no Day1Background SpriteRenderer, so this row is reading "
                + "nothing and would pass on an empty string");
            Assert.That(AssetDatabase.GetAssetPath(background), Is.EqualTo(Background));

            var view = Object.FindAnyObjectByType<Day1View>();
            Assert.That(view, Is.Not.Null);
            var serialized = new SerializedObject(view);
            Assert.That(
                AssetDatabase.GetAssetPath(
                    serialized.FindProperty("evidenceSprite").objectReferenceValue as Sprite),
                Is.EqualTo(Evidence));
            Assert.That(
                AssetDatabase.GetAssetPath(
                    serialized.FindProperty("journalArtSprite").objectReferenceValue as Sprite),
                Is.EqualTo(Journal));
        }

        [Test]
        public void TheCabinetArtTable_StillRoundTripsThroughTheSharedRule()
        {
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var view = Object.FindAnyObjectByType<Day1View>();
            Assert.That(view, Is.Not.Null);
            var serialized = new SerializedObject(view);

            var paths = serialized.FindProperty("cabinetArtPaths");
            var sprites = serialized.FindProperty("cabinetArtSprites");
            var expected = DistinctImagePaths();

            Assert.That(
                paths.arraySize,
                Is.EqualTo(expected.Count),
                "the table's size is content's distinct image count (measured "
                + "2026-09-25: 13 for the shipped tea.json), not a list the builder maintains");
            Assert.That(sprites.arraySize, Is.EqualTo(paths.arraySize));

            var formalTeaArtInstalled = Object.FindAnyObjectByType<NeonTeahouse.UI.Production.FormalServicePage>(FindObjectsInactive.Include) != null;

            for (var index = 0; index < paths.arraySize; index++)
            {
                var webPath = paths.GetArrayElementAtIndex(index).stringValue;
                var sprite = sprites.GetArrayElementAtIndex(index).objectReferenceValue as Sprite;
                Assert.That(sprite, Is.Not.Null, webPath + " has no sprite in the built scene");

                string mapped;
                Assert.That(
                    DayArtPaths.TryMapWebPath(Day1Nights.FirstNight, webPath, out mapped),
                    Is.True,
                    "the scene holds a key the shared rule refuses: " + webPath);
                var expectedPath = formalTeaArtInstalled
                    ? ProductionTeaArtImporter.Destination + "/" + System.IO.Path.GetFileName(mapped)
                    : mapped;
                Assert.That(
                    AssetDatabase.GetAssetPath(sprite),
                    Is.EqualTo(expectedPath),
                    webPath + " is wired to a different file than the rule names");
                Assert.That(
                    mapped,
                    Does.StartWith(DayArtPaths.SharedTeaRoot),
                    "tea art is the shop's furniture; a cabinet row that left the shared folder "
                    + "means the day number leaked into it");
            }
        }

        [Test]
        public void ContentNamingASlotTheRuleDoesNotKnow_FailsTheBuildByName()
        {
            // customer.portrait names assets/character/suyo.png, and character is deliberately not a
            // mapped slot: the static fallback portrait is presenter furniture this builder still
            // chooses for itself (StaticSuyoPath), and what a second customer's portrait folder means
            // is the extraction leg's decision to make, not one this rule guesses. This row is the
            // fence: if someone later points the builder at content.customer.portrait, it has to fail
            // here with a message, not reroute the presenter through a half-decided rule.
            var exception = Assert.Throws<InvalidOperationException>(
                () => Day1SceneBuilder.ArtAssetPath(
                    "assets/character/suyo.png", "customer.portrait"));

            Assert.That(exception.Message, Does.Contain("customer.portrait"));
            Assert.That(exception.Message, Does.Contain("assets/character/suyo.png"));
        }

        private static List<string> DistinctImagePaths()
        {
            var catalog = TeaCatalog.Load(TestFiles.Read(TeaJsonPath));
            var images = new List<string>();
            AddImages(images, catalog);
            return images;
        }

        private static void AddImages(List<string> images, TeaCatalog catalog)
        {
            foreach (var entry in catalog.Bases)
            {
                AddImage(images, entry.ImagePath);
            }

            foreach (var entry in catalog.Addons)
            {
                AddImage(images, entry.ImagePath);
            }

            foreach (var entry in catalog.Recipes)
            {
                AddImage(images, entry.ImagePath);
            }
        }

        private static void AddImage(List<string> images, string imagePath)
        {
            if (!string.IsNullOrEmpty(imagePath) && !images.Contains(imagePath))
            {
                images.Add(imagePath);
            }
        }

        private static Sprite FindNamedSprite(string gameObjectName)
        {
            foreach (var renderer in Object.FindObjectsByType<SpriteRenderer>())
            {
                if (renderer.gameObject.name == gameObjectName)
                {
                    return renderer.sprite;
                }
            }

            return null;
        }
    }
}
