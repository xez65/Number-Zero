using System;
using NeonTeahouse.Content;
using NeonTeahouse.Flow;
using NeonTeahouse.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace NeonTeahouse.Tests
{
    public sealed class CharacterStageRoutingTests
    {
        private GameObject canvas;
        private GameObject host;
        private CharacterStagePresenter stage;
        private Day1View view;
        private Day1Content content;
        private Day1Snapshot snapshot;
        private CharacterModelRegistry registry;
        private CharacterModelProfile taki;
        private CharacterModelProfile eri;
        private CharacterModelProfile anon;
        private Texture2D texture;
        private Sprite sprite;

        [SetUp]
        public void SetUp()
        {
            canvas = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            host = new GameObject("Character stage");
            stage = host.AddComponent<CharacterStagePresenter>();
            view = Day1View.Create(canvas.transform);
            view.CloseMenu();
            Assert.That(view.MenuVisible, Is.False);
            content = Day1ContentLoader.Load(TestFiles.Read("Assets/NeonTeahouse/Data/day2.json"),
                DayContentShape.ForDay(2));
            content.prologue = Array.Empty<DialogueLine>();
            content.supportingBeatLines = Array.Empty<ConditionalDialogueLine>();
            content.introLines = new[]
            {
                new DialogueLine { speaker = "千早爱音", text = "来客台词" },
                new DialogueLine { speaker = "椎名立希", text = "主角台词" },
                new DialogueLine { speaker = "旁白", text = "旁白台词" }
            };
            texture = new Texture2D(2, 2);
            sprite = Sprite.Create(texture, new Rect(0, 0, 2, 2), Vector2.zero);
            taki = Profile("taki", "椎名立希", null);
            eri = Profile("eri", "绘里", "eri");
            anon = Profile("anon", "千早爱音", null);
            registry = ScriptableObject.CreateInstance<CharacterModelRegistry>();
            registry.characters = new[] { taki, eri, anon };
            stage.Configure(registry);
            snapshot = new Day1Snapshot
            {
                day = 2,
                phase = Day1Phase.Intro,
                settings = new Day1Settings { presenterMode = PresenterMode.StaticOnly }
            };
        }

        private CharacterModelProfile Profile(string id, string speaker, string customer)
        {
            var result = ScriptableObject.CreateInstance<CharacterModelProfile>();
            result.characterId = id;
            result.speaker = speaker;
            result.customerId = customer;
            result.fallbackSprite = sprite;
            return result;
        }

        private void Refresh(bool force = false)
        {
            view.Render(snapshot, content);
            stage.Refresh(snapshot, content, view, null, force);
        }

        [Test]
        public void RegisteredSpeakerReplacesGuestAndSurvivesProtagonistAndNarratorRows()
        {
            Refresh();
            Assert.That(view.CurrentDialogueLine, Is.SameAs(content.introLines[0]));
            Assert.That(stage.VisibleCharacterIds, Is.EquivalentTo(new[] { "taki", "anon" }));
            snapshot.openingLineIndex = 1;
            Refresh();
            Assert.That(stage.VisibleCharacterIds, Is.EquivalentTo(new[] { "taki", "anon" }));
            snapshot.openingLineIndex = 2;
            Refresh();
            Assert.That(stage.VisibleCharacterIds, Is.EquivalentTo(new[] { "taki", "anon" }));
            Assert.That(host.GetComponentsInChildren<StaticCharacterPresenter>(true), Has.Length.EqualTo(2));
            snapshot.day = 3;
            Refresh();
            Assert.That(stage.VisibleCharacterIds, Is.EquivalentTo(new[] { "taki", "eri" }));
        }

        [Test]
        public void MenuResumePreservesTheGuestForTheSameDialoguePosition()
        {
            Refresh();
            snapshot.openingLineIndex = 1;
            Refresh();
            var owned = host.GetComponentsInChildren<StaticCharacterPresenter>(true);
            Assert.That(stage.VisibleCharacterIds, Is.EquivalentTo(new[] { "taki", "anon" }));
            view.ShowMenu(false);
            stage.Refresh(snapshot, content, view, null);
            Assert.That(stage.VisibleCharacterIds, Is.Empty);
            view.CloseMenu();
            Refresh(true);
            Assert.That(stage.VisibleCharacterIds, Is.EquivalentTo(new[] { "taki", "anon" }));
            Assert.That(host.GetComponentsInChildren<StaticCharacterPresenter>(true), Is.EquivalentTo(owned));
            snapshot.openingLineIndex = 2;
            Refresh();
            Assert.That(stage.VisibleCharacterIds, Is.EquivalentTo(new[] { "taki", "anon" }));
            stage.Configure(registry);
            Refresh();
            Assert.That(stage.VisibleCharacterIds, Is.EquivalentTo(new[] { "taki", "eri" }));
        }

        [Test]
        public void ReadyUsesOneCustomerAndPageChangeRestoresDefaultGuest()
        {
            Refresh();
            snapshot.phase = Day1Phase.Ready;
            Refresh();
            Assert.That(view.DialoguePanel.activeSelf, Is.True);
            Assert.That(stage.VisibleCharacterIds, Is.EquivalentTo(new[] { "eri" }));
            snapshot.phase = Day1Phase.Intro;
            snapshot.openingLineIndex = 1;
            Refresh();
            Assert.That(stage.VisibleCharacterIds, Is.EquivalentTo(new[] { "taki", "eri" }));
            snapshot.phase = Day1Phase.Backroom;
            Refresh();
            Assert.That(stage.VisibleCharacterIds, Is.EquivalentTo(new[] { "taki" }));
            snapshot.phase = Day1Phase.SliceComplete;
            Refresh();
            Assert.That(stage.VisibleCharacterIds, Is.Empty);
        }

        [Test]
        public void MissingSameIdentitySpriteHidesSlotWithoutBorrowingAnotherRole()
        {
            eri.fallbackSprite = null;
            snapshot.phase = Day1Phase.Ready;
            Refresh();
            Assert.That(stage.VisibleCharacterIds, Is.Empty);
            snapshot.phase = Day1Phase.Intro;
            snapshot.openingLineIndex = 1;
            Refresh();
            Assert.That(stage.VisibleCharacterIds, Is.EquivalentTo(new[] { "taki" }));
            Assert.That(host.GetComponentsInChildren<CubismCharacterPresenter>(true), Is.Empty);
        }

        [Test]
        public void ForceReusesSpritesAndSuspendOnlyTouchesOwnedObjects()
        {
            taki.dialoguePosition = new Vector3(-2, 1, 0);
            taki.modelScale = new Vector3(0.5f, 0.5f, 1);
            snapshot.openingLineIndex = 1;
            Refresh();
            var owned = host.GetComponentsInChildren<StaticCharacterPresenter>(true);
            Assert.That(owned, Has.Length.EqualTo(2));
            Assert.That(owned[0].transform.localPosition, Is.EqualTo(taki.dialoguePosition));
            Assert.That(owned[0].transform.localScale, Is.EqualTo(taki.modelScale));
            Assert.That(owned[0].transform.parent.localPosition, Is.EqualTo(Vector3.zero));
            Assert.That(owned[0].transform.parent.localScale, Is.EqualTo(Vector3.one));
            var before = JsonUtility.ToJson(snapshot);
            Refresh(true);
            Assert.That(host.GetComponentsInChildren<StaticCharacterPresenter>(true), Is.EquivalentTo(owned));
            Assert.That(JsonUtility.ToJson(snapshot), Is.EqualTo(before));
            var unrelated = new GameObject("Unrelated sprite");
            unrelated.transform.SetParent(host.transform);
            var unrelatedRenderer = unrelated.AddComponent<SpriteRenderer>();
            unrelatedRenderer.sprite = sprite;
            view.ShowMenu(false);
            stage.Refresh(snapshot, content, view, null, false);
            Assert.That(stage.VisibleCharacterIds, Is.Empty);
            Assert.That(unrelatedRenderer.enabled, Is.True);
            Assert.That(unrelated.activeSelf, Is.True);
        }

        [Test]
        public void CustomerLayout_FitsReservedViewportWithoutChangingProfileOrRouting()
        {
            var cameraObject = new GameObject("Service layout camera", typeof(Camera));
            try
            {
                var camera = cameraObject.GetComponent<Camera>();
                cameraObject.tag = "MainCamera";
                camera.transform.position = new Vector3(0, 0, -10);
                camera.orthographic = true;
                camera.orthographicSize = 5.4f;
                canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
                snapshot.phase = Day1Phase.Ready;
                view.Render(snapshot, content);
                var viewport = view.transform.Find("CharacterViewport") as RectTransform;
                Assert.That(viewport, Is.Not.Null, "service layout reserves a character viewport");
                viewport.anchorMin = new Vector2(0.05f, 0.3f);
                viewport.anchorMax = new Vector2(0.55f, 0.8f);
                viewport.offsetMin = viewport.offsetMax = Vector2.zero;
                Canvas.ForceUpdateCanvases();
                eri.businessPosition = Vector3.zero;
                eri.modelScale = new Vector3(2, 2, 1);
                var before = JsonUtility.ToJson(eri);

                stage.Refresh(snapshot, content, view, null);

                var customer = host.GetComponentInChildren<StaticCharacterPresenter>();
                Assert.That(customer, Is.Not.Null);
                var position = camera.WorldToViewportPoint(customer.transform.position);
                Assert.That(position.x, Is.EqualTo(0.3f).Within(0.015f));
                Assert.That(position.y, Is.EqualTo(0.55f).Within(0.015f));
                Assert.That(customer.transform.localScale.x, Is.EqualTo(1f).Within(0.03f));
                Assert.That(customer.transform.localScale.y, Is.EqualTo(1f).Within(0.03f));
                Assert.That(JsonUtility.ToJson(eri), Is.EqualTo(before));
                Assert.That(stage.VisibleCharacterIds, Is.EquivalentTo(new[] { "eri" }));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(cameraObject);
            }
        }

        [Test]
        public void DialogueLayout_RepositionsExistingInstancesWhenViewportChanges()
        {
            var cameraObject = new GameObject("Dialogue layout camera", typeof(Camera));
            try
            {
                var camera = cameraObject.GetComponent<Camera>();
                cameraObject.tag = "MainCamera";
                camera.transform.position = new Vector3(0, 0, -10);
                camera.orthographic = true;
                camera.orthographicSize = 5.4f;
                canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
                snapshot.openingLineIndex = 1;
                view.Render(snapshot, content);
                var viewport = view.transform.Find("CharacterViewport") as RectTransform;
                Assert.That(viewport, Is.Not.Null, "service layout reserves a character viewport");
                taki.dialoguePosition = new Vector3(-4, 0, 0);
                eri.dialoguePosition = new Vector3(4, 0, 0);
                snapshot.openingLineIndex = 1;
                viewport.anchorMin = new Vector2(0.05f, 0.3f);
                viewport.anchorMax = new Vector2(0.55f, 0.8f);
                viewport.offsetMin = viewport.offsetMax = Vector2.zero;
                Canvas.ForceUpdateCanvases();
                stage.Refresh(snapshot, content, view, null);
                var instances = host.GetComponentsInChildren<StaticCharacterPresenter>();
                var firstPosition = instances[0].transform.position;
                var before = JsonUtility.ToJson(snapshot);
                viewport.anchorMin = new Vector2(0.15f, 0.3f);
                viewport.anchorMax = new Vector2(0.65f, 0.8f);
                Canvas.ForceUpdateCanvases();

                stage.Refresh(snapshot, content, view, null);

                Assert.That(host.GetComponentsInChildren<StaticCharacterPresenter>(), Is.EquivalentTo(instances));
                Assert.That(instances[0].transform.position.x, Is.GreaterThan(firstPosition.x));
                Assert.That(instances[0].transform.position.y, Is.EqualTo(firstPosition.y).Within(0.01f));
                Assert.That(instances[0].transform.position.x, Is.LessThan(instances[1].transform.position.x));
                Assert.That(JsonUtility.ToJson(snapshot), Is.EqualTo(before));
                Assert.That(stage.VisibleCharacterIds, Is.EquivalentTo(new[] { "taki", "eri" }));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(cameraObject);
            }
        }

        [TearDown]
        public void TearDown()
        {
            UnityEngine.Object.DestroyImmediate(host);
            UnityEngine.Object.DestroyImmediate(canvas);
            UnityEngine.Object.DestroyImmediate(registry);
            UnityEngine.Object.DestroyImmediate(taki);
            UnityEngine.Object.DestroyImmediate(eri);
            UnityEngine.Object.DestroyImmediate(anon);
            UnityEngine.Object.DestroyImmediate(sprite);
            UnityEngine.Object.DestroyImmediate(texture);
        }
    }
}
