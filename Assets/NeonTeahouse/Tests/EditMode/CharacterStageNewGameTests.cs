using System;
using System.Collections.Generic;
using System.Reflection;
using NeonTeahouse.Content;
using NeonTeahouse.Flow;
using NeonTeahouse.Save;
using NeonTeahouse.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace NeonTeahouse.Tests
{
    public sealed class CharacterStageNewGameTests
    {
        private const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
        private const string ProtagonistId = "taki";
        private const string ProtagonistSpeaker = "椎名立希";
        private const string CustomerId = "suyo";
        private const string CustomerSpeaker = "长崎素世";
        private const string SyntheticGuestId = "anon";
        private const string SyntheticGuestSpeaker = "千早爱音";
        private const string NarratorSpeaker = "旁白";
        private const string DeleteDenied = "CHARACTER-STAGE-TEST-DELETE-DENIED";

        private GameObject bootstrapHost;
        private GameObject stageHost;
        private GameObject canvas;
        private Day1Bootstrap bootstrap;
        private Day1View view;
        private Day1Content firstNight;
        private CharacterModelRegistry registry;
        private Texture2D texture;
        private Sprite sprite;
        private MemoryStore store;
        private readonly List<CharacterModelProfile> profiles = new List<CharacterModelProfile>();

        [SetUp]
        public void SetUp()
        {
            // A fresh loader result is a private clone of the authored first-night data.
            // 千早爱音 is a synthetic routing stimulus here, not an authored Day 1 occurrence.
            firstNight = Day1Fixtures.Content();
            Assert.That(firstNight.customer.id, Is.EqualTo(CustomerId));
            Assert.That(firstNight.customer.name, Is.EqualTo(CustomerSpeaker));
            firstNight.prologue = Array.Empty<DialogueLine>();
            firstNight.supportingBeatLines = Array.Empty<ConditionalDialogueLine>();
            firstNight.introLines = new[]
            {
                new DialogueLine { speaker = NarratorSpeaker, text = "测试开场旁白" },
                new DialogueLine { speaker = SyntheticGuestSpeaker, text = "测试合成来客台词" },
                new DialogueLine { speaker = ProtagonistSpeaker, text = "测试主角台词" },
                new DialogueLine { speaker = NarratorSpeaker, text = "测试后续旁白" }
            };

            canvas = new GameObject("NewGameTestCanvas", typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            view = Day1View.Create(canvas.transform);
            stageHost = new GameObject("NewGameTestStage");
            var stage = stageHost.AddComponent<CharacterStagePresenter>();
            texture = new Texture2D(2, 2);
            sprite = Sprite.Create(texture, new Rect(0, 0, 2, 2), Vector2.zero);
            registry = ScriptableObject.CreateInstance<CharacterModelRegistry>();
            registry.characters = new[]
            {
                Profile(ProtagonistId, ProtagonistSpeaker, null),
                Profile(CustomerId, CustomerSpeaker, CustomerId),
                Profile(SyntheticGuestId, SyntheticGuestSpeaker, null)
            };
            // No modelPrefab is assigned. StaticOnly exercises identity without Cubism/SDK work.
            stage.Configure(registry);

            bootstrapHost = new GameObject("NewGameTestInactiveBootstrap");
            bootstrapHost.SetActive(false);
            bootstrap = bootstrapHost.AddComponent<Day1Bootstrap>();
            Assert.That(bootstrap.Flow, Is.Null, "inactive AddComponent must not run Awake");
            var catalog = Day1Fixtures.CreateCatalog();
            var flow = new Day1Flow(firstNight, catalog);
            Assert.That(flow.Dispatch(Day1Command.UpdateSettings(false, true,
                Day1Settings.DefaultVolume, PresenterMode.StaticOnly)).Accepted, Is.True);
            store = new MemoryStore();
            Set("view", view);
            Set("flow", flow);
            Set("content", firstNight);
            Set("firstNightContent", firstNight);
            Set("sessionSaveSchemaVersion", firstNight.saveSchemaVersion);
            Set("catalog", catalog);
            Set("saveStore", store);
            Set("characterRegistry", registry);
            Set("characterStage", stage);
            Set("resumableSaveAvailable", true);
            // Paths stay null, as they are before Awake. Never point at a shared save.
            Assert.That(Get<string>("legacySavePath"), Is.Null);
            Assert.That(Get<string>("campaignSavePath"), Is.Null);

            // Reproduce Awake's existing subscriptions using the existing private handlers.
            // Reflection creates delegates only; actions enter through the public buttons.
            view.NewGameRequested += Handler<Action>("OnNewGameRequested");
            view.ContinueRequested += Handler<Action>("OnContinueRequested");
            view.MenuOpenRequested += Handler<Action>("OnMenuOpenRequested");
            view.CommandRequested += Handler<Action<Day1Command>>("OnCommandRequested");
            view.ApplySettings(flow.Snapshot.Settings);
            view.CloseMenu();
            view.Render(flow.Snapshot, firstNight);
            bootstrap.CharacterStage.Refresh(flow.Snapshot, firstNight, view, null);
        }

        [Test]
        public void NewGameButton_FirstNarratorOpeningShowsDefaultCustomer()
        {
            AssertRow(0, NarratorSpeaker);
            AssertVisible(ProtagonistId, CustomerId);
            OpenMenu();

            StartNewGame();

            AssertFreshOpening();
            AssertVisible(ProtagonistId, CustomerId);
            LogAssert.NoUnexpectedReceived();
        }

        [TestCase(2, ProtagonistSpeaker)]
        [TestCase(3, NarratorSpeaker)]
        public void NewGameButton_SameNightDialogueResetsRememberedGuest(int row, string speaker)
        {
            SelectSyntheticGuestAndAdvanceTo(row, speaker);
            var outgoing = bootstrap.Flow;
            OpenMenu();

            StartNewGame();

            Assert.That(bootstrap.Flow, Is.Not.SameAs(outgoing));
            // Critical: the online and cached content references are the SAME clone.
            // A second clone would trigger pageChanged and conceal the missing reset.
            Assert.That(bootstrap.Content, Is.SameAs(firstNight));
            AssertFreshOpening();
            AssertVisible(ProtagonistId, CustomerId);
            Assert.That(bootstrap.CharacterStage.VisibleCharacterIds,
                Does.Not.Contain(SyntheticGuestId),
                "new game must discard the guest remembered by the previous Intro page");
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void NewGameButton_DeleteFailureKeepsOldStageContextForContinue()
        {
            SelectSyntheticGuestAndAdvanceTo(3, NarratorSpeaker);
            var outgoing = bootstrap.Flow;
            var snapshot = JsonUtility.ToJson(outgoing.Snapshot);
            view.JournalInput.text = "保留测试草稿";
            OpenMenu();
            store.DeleteError = new UnauthorizedAccessException(DeleteDenied);
            LogAssert.Expect(LogType.Warning,
                "Day1Bootstrap could not remove the previous save before starting a new day: " + DeleteDenied);

            view.NewGameButton.onClick.Invoke();

            Assert.That(bootstrap.Flow, Is.SameAs(outgoing));
            Assert.That(bootstrap.Content, Is.SameAs(firstNight));
            Assert.That(JsonUtility.ToJson(outgoing.Snapshot), Is.EqualTo(snapshot));
            Assert.That(view.JournalInput.text, Is.EqualTo("保留测试草稿"));
            Assert.That(view.MenuVisible, Is.True);
            Assert.That(view.NoticeText.text, Is.EqualTo(Day1Bootstrap.ClearFailedNoticeText));
            Assert.That(store.DeleteCalls, Is.EqualTo(1));
            Assert.That(store.Saved, Is.Empty);
            Assert.That(bootstrap.CharacterStage.VisibleCharacterIds, Is.Empty);

            // Hidden stage must retain its prior guest, not silently reset before deletion succeeds.
            view.ContinueButton.onClick.Invoke();

            Assert.That(view.MenuVisible, Is.False);
            AssertRow(3, NarratorSpeaker);
            AssertVisible(ProtagonistId, SyntheticGuestId);
            Assert.That(JsonUtility.ToJson(outgoing.Snapshot), Is.EqualTo(snapshot));
            Assert.That(store.Saved, Is.Empty);
            Assert.That(bootstrapHost.activeInHierarchy, Is.False);
            LogAssert.NoUnexpectedReceived();
        }

        private void SelectSyntheticGuestAndAdvanceTo(int row, string speaker)
        {
            for (var index = 1; index <= row; index++)
            {
                view.AdvanceButton.onClick.Invoke();
                AssertRow(index, firstNight.introLines[index].speaker);
                AssertVisible(ProtagonistId, SyntheticGuestId);
            }
            AssertRow(row, speaker);
            Assert.That(store.Saved, Is.Empty, "old session autosave is off");
        }

        private void OpenMenu()
        {
            view.TopMenuButton.onClick.Invoke();
            Assert.That(view.MenuVisible, Is.True);
            Assert.That(view.NewGameButton.interactable, Is.True);
            Assert.That(bootstrap.CharacterStage.VisibleCharacterIds, Is.Empty);
        }

        private void StartNewGame()
        {
            LogAssert.Expect(LogType.Log, "Day1Bootstrap saved at phase Intro");
            view.NewGameButton.onClick.Invoke();
            Assert.That(store.DeleteCalls, Is.EqualTo(1));
            Assert.That(store.Saved, Has.Count.EqualTo(1));
            Assert.That(store.Saved[0].Day, Is.EqualTo(1));
            Assert.That(store.Saved[0].OpeningLineIndex, Is.Zero);
            Assert.That(bootstrapHost.activeInHierarchy, Is.False);
        }

        private void AssertFreshOpening()
        {
            Assert.That(view.MenuVisible, Is.False);
            AssertRow(0, NarratorSpeaker);
            Assert.That(bootstrap.Flow.Snapshot.Settings.SameAs(new Day1Settings()), Is.True);
            Assert.That(view.CurrentSettings.SameAs(new Day1Settings()), Is.True);
        }

        private void AssertRow(int row, string speaker)
        {
            Assert.That(bootstrap.Flow.Snapshot.Day, Is.EqualTo(1));
            Assert.That(bootstrap.Flow.Snapshot.Phase, Is.EqualTo(Day1Phase.Intro));
            Assert.That(bootstrap.Flow.Snapshot.OpeningLineIndex, Is.EqualTo(row));
            Assert.That(view.CurrentDialogueLine, Is.SameAs(firstNight.introLines[row]));
            Assert.That(view.CurrentDialogueLine.speaker, Is.EqualTo(speaker));
        }

        private void AssertVisible(params string[] ids)
        {
            Assert.That(bootstrap.CharacterStage.VisibleCharacterIds, Is.EquivalentTo(ids));
        }

        private CharacterModelProfile Profile(string id, string speaker, string customerId)
        {
            var profile = ScriptableObject.CreateInstance<CharacterModelProfile>();
            profiles.Add(profile);
            profile.characterId = id;
            profile.speaker = speaker;
            profile.customerId = customerId;
            profile.fallbackSprite = sprite;
            return profile;
        }

        private T Handler<T>(string name) where T : class
        {
            var method = typeof(Day1Bootstrap).GetMethod(name, PrivateInstance);
            Assert.That(method, Is.Not.Null, "existing bootstrap handler: " + name);
            return (T)(object)Delegate.CreateDelegate(typeof(T), bootstrap, method);
        }

        private void Set(string name, object value)
        {
            var field = typeof(Day1Bootstrap).GetField(name, PrivateInstance);
            Assert.That(field, Is.Not.Null, "existing bootstrap field: " + name);
            field.SetValue(bootstrap, value);
        }

        private T Get<T>(string name)
        {
            var field = typeof(Day1Bootstrap).GetField(name, PrivateInstance);
            Assert.That(field, Is.Not.Null, "existing bootstrap field: " + name);
            return (T)field.GetValue(bootstrap);
        }

        [TearDown]
        public void TearDown()
        {
            if (bootstrapHost != null) Object.DestroyImmediate(bootstrapHost);
            if (stageHost != null) Object.DestroyImmediate(stageHost);
            if (canvas != null) Object.DestroyImmediate(canvas);
            if (registry != null) Object.DestroyImmediate(registry);
            foreach (var profile in profiles) Object.DestroyImmediate(profile);
            profiles.Clear();
            if (sprite != null) Object.DestroyImmediate(sprite);
            if (texture != null) Object.DestroyImmediate(texture);
        }

        private sealed class MemoryStore : IDay1SaveStore
        {
            public readonly List<Day1Snapshot> Saved = new List<Day1Snapshot>();
            public int DeleteCalls;
            public Exception DeleteError;
            public bool HasSave => true;
            public void Save(Day1Snapshot snapshot) => Saved.Add(snapshot.Clone());
            public void Delete()
            {
                DeleteCalls++;
                if (DeleteError != null) throw DeleteError;
            }
            public bool TryLoad(out Day1Snapshot snapshot, out string error)
            {
                snapshot = null;
                error = "memory fixture does not load";
                return false;
            }
            public BadSaveDisposition QuarantineRejectedSave(out string badCopyPath, out string error)
            {
                badCopyPath = null;
                error = null;
                return BadSaveDisposition.NothingToQuarantine;
            }
        }
    }
}
