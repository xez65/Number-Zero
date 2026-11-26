using System;
using System.Linq;
using System.Reflection;
using NeonTeahouse.Content;
using NeonTeahouse.Flow;
using NeonTeahouse.Save;
using NeonTeahouse.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace NeonTeahouse.Tests
{
    // Intended destination: Assets/NeonTeahouse/Tests/EditMode/.
    // Uses real View button wiring and authored four-day content. Both stores are
    // in memory; inactive Bootstrap prevents Awake from resolving any disk path.
    public sealed class JournalPublicWiringRegressionTests
    {
        private const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
        private GameObject canvas, bootstrapHost;
        private Day1View view;
        private Day1Bootstrap bootstrap;
        private Day1Flow flow;
        private Day1Content content;
        private MemoryJournalDraftStore drafts;
        private JournalDraftSession session;
        private CountingProgressStore progress;
        private int reloadRequests;

        [SetUp]
        public void SetUp()
        {
            reloadRequests = 0;
            progress = null;
            content = JournalFlowPath.Content(1);
            flow = new Day1Flow(content, Day1Fixtures.CreateCatalog());
            JournalFlowPath.ServeToBackroom(flow, content);
            JournalFlowPath.Accept(flow, Day1Command.UpdateSettings(false, true, 1f));
            drafts = new MemoryJournalDraftStore();
        }

        [TearDown]
        public void TearDown()
        {
            if (bootstrapHost != null) Object.DestroyImmediate(bootstrapHost);
            if (canvas != null) Object.DestroyImmediate(canvas);
        }

        private void CreateView(bool importedPages)
        {
            canvas = new GameObject("Journal public wiring canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            view = Day1View.Create(canvas.transform);
            view.CloseMenu();
            if (importedPages)
            {
                var art = AssetDatabase.LoadAssetAtPath<PageArtCatalog>("Assets/NeonTeahouse/PageArt/PageArtCatalog.asset");
                Assert.That(art, Is.Not.Null, "This test exercises the installed phone page, not a stand-in notes method.");
                view.ConfigurePageArt(art);
            }
            session = new JournalDraftSession(drafts);
            view.BindJournalDraftSession(session);
            view.CommandRequested += command =>
            {
                JournalFlowPath.Accept(flow, command);
                Render();
            };
            view.GateAdvanceRequested += () =>
            {
                JournalFlowPath.Accept(flow, Day1Command.CommitDayAndAdvance());
                content = JournalFlowPath.Content(flow.Snapshot.Day);
                flow = new Day1Flow(content, Day1Fixtures.CreateCatalog(), flow.Snapshot);
                Render();
            };
            view.ApplySettings(flow.Snapshot.Settings);
            Render();
        }

        private void Render()
        {
            // Bootstrap supplies the incoming night's gate before every normal Render.
            view.SetNextNightGate(flow.Snapshot.Day < 4 ? JournalFlowPath.Content(flow.Snapshot.Day + 1).gate : null);
            view.Render(flow.Snapshot, content);
        }

        private Button ButtonNamed(string name) => view.GetComponentsInChildren<Button>(true).Single(x => x.name == name);

        private void Click(string name)
        {
            var button = ButtonNamed(name);
            Assert.That(button.gameObject.activeInHierarchy, Is.True, name + " must be reachable");
            Assert.That(button.IsInteractable(), Is.True, name + " must be enabled");
            button.onClick.Invoke();
        }

        private string OpenFirstHistoricalPhoneNote()
        {
            Assert.That(view.BackroomHubVisible, Is.True);
            if (!view.BackroomPhoneOpen) Click("phoneEntry");
            Click("phoneNotes");
            Click("PhoneRecord:0");
            var body = view.GetComponentsInChildren<Text>(true).Single(x => x.name == "PhoneRecordBody");
            Assert.That(body.gameObject.activeInHierarchy, Is.True);
            return body.text;
        }

        [Test]
        public void SavedPostClosureWritingAppearsInNextDayPhoneBeforeAndAfterSessionRecreation()
        {
            CreateView(importedPages: true);
            Assert.That(view.JournalInput.text, Is.Empty);
            view.BackroomJournalButton.onClick.Invoke();
            view.EndNightButton.onClick.Invoke();
            Assert.That(flow.Snapshot.NightClosed, Is.False);
            JournalFlowPath.Read(flow, content); Render();
            Assert.That(flow.Snapshot.NightClosed, Is.True);
            Assert.That(flow.Snapshot.JournalText, Is.Empty);

            const string saved = "夜晚收束后补写的 B。杯底仍留着暖意。";
            view.BackroomJournalButton.onClick.Invoke();
            view.JournalInput.text = saved;
            view.SaveJournalButton.onClick.Invoke();
            Assert.That(view.JournalDraftStatusText, Is.EqualTo("草稿已保存"));
            Assert.That(drafts.Writes, Is.EqualTo(1));
            // Saving a draft must not rewrite the already-closed story or its scores.
            Assert.That(flow.Snapshot.JournalText, Is.Empty);
            Assert.That(view.EndNightButton.IsInteractable(), Is.True);
            view.EndNightButton.onClick.Invoke();
            Assert.That(flow.Snapshot.Day, Is.EqualTo(2));
            JournalFlowPath.ServeToBackroom(flow, content); Render();
            Assert.That(OpenFirstHistoricalPhoneNote(), Does.Contain(saved));
            Assert.That(session.Key.Day, Is.EqualTo(2), "Reading Day 1 must not switch the Day 2 editor.");

            // A new Flow/View/Session has no previous day's Entry cache. The phone
            // must recover from the persisted IJournalDraftStore record itself.
            var snapshot = JsonUtility.FromJson<Day1Snapshot>(JsonUtility.ToJson(flow.Snapshot));
            Object.DestroyImmediate(canvas); canvas = null;
            flow = new Day1Flow(content, Day1Fixtures.CreateCatalog(), snapshot);
            CreateView(importedPages: true);
            var writesBeforeRead = drafts.Writes;
            Assert.That(OpenFirstHistoricalPhoneNote(), Does.Contain(saved));
            Assert.That(session.Key.Day, Is.EqualTo(2));
            Assert.That(view.CurrentJournalDraftText, Is.Empty);
            Assert.That(drafts.Writes, Is.EqualTo(writesBeforeRead), "Reading history must not save either day.");
        }

        [Test]
        public void ExplicitlySavedBlankHistoricalDraftDoesNotResurrectOlderWriting()
        {
            CreateView(importedPages: true);
            view.BackroomJournalButton.onClick.Invoke();
            view.JournalInput.text = "结束夜晚前的旧 A";
            view.EndNightButton.onClick.Invoke();
            JournalFlowPath.Read(flow, content); Render();
            view.BackroomJournalButton.onClick.Invoke();
            view.JournalInput.text = string.Empty;
            view.SaveJournalButton.onClick.Invoke();
            view.EndNightButton.onClick.Invoke();
            JournalFlowPath.ServeToBackroom(flow, content); Render();
            var text = OpenFirstHistoricalPhoneNote();
            Assert.That(text, Does.Not.Contain("结束夜晚前的旧 A"));
            Assert.That(text, Does.Contain(flow.Snapshot.CompletedNights[0].nightSummary));
        }

        private void BindBootstrapClearHandler()
        {
            bootstrapHost = new GameObject("Inactive journal Bootstrap regression");
            bootstrapHost.SetActive(false);
            bootstrap = bootstrapHost.AddComponent<Day1Bootstrap>();
            Assert.That(bootstrap.Flow, Is.Null);
            progress = new CountingProgressStore();
            Set("view", view); Set("flow", flow); Set("content", content); Set("saveStore", progress);
            Set("reloadSessionOverride", (Action)(() => reloadRequests++));
            Assert.That(Get<string>("legacySavePath"), Is.Null);
            Assert.That(Get<string>("campaignSavePath"), Is.Null);
            var method = typeof(Day1Bootstrap).GetMethod("OnClearSaveRequested", PrivateInstance);
            Assert.That(method, Is.Not.Null);
            view.ClearSaveRequested += (Action)Delegate.CreateDelegate(typeof(Action), bootstrap, method);
        }

        private void BeginConfirmedClearWithDirtyDraft()
        {
            view.JournalInput.text = "尚未保存，等待明确决定。";
            view.OpenSettings();
            view.ClearSaveButton.onClick.Invoke();
            Assert.That(view.ClearSaveArmed, Is.True);
            view.ClearSaveButton.onClick.Invoke();
            Assert.That(ButtonNamed("SaveAndLeave").gameObject.activeInHierarchy, Is.True);
            Assert.That(view.ClearSaveArmed, Is.False, "The ordinary overlay path consumed the settings arm flag.");
            Assert.That(progress.DeleteCalls, Is.Zero);
        }

        [TestCase("SaveAndLeave", 1)]
        [TestCase("DiscardAndLeave", 0)]
        public void ConfirmedClearResumesExactlyOneDeleteAndReloadAfterDraftDecision(string decision, int draftWrites)
        {
            CreateView(importedPages: false); BindBootstrapClearHandler();
            BeginConfirmedClearWithDirtyDraft();
            var button = ButtonNamed(decision);
            Click(decision);
            Assert.That(progress.DeleteCalls, Is.EqualTo(1));
            Assert.That(progress.HasSave, Is.False, "The in-memory progress was actually deleted.");
            Assert.That(reloadRequests, Is.EqualTo(1));
            Assert.That(drafts.Writes, Is.EqualTo(draftWrites));
            Assert.That(view.HasUnsavedJournalDrafts, Is.False);
            button.onClick.Invoke(); // Hidden stale callbacks must not submit again.
            Assert.That(progress.DeleteCalls, Is.EqualTo(1));
            Assert.That(reloadRequests, Is.EqualTo(1));
        }

        [Test]
        public void FailedDraftSaveAndStayNeverClearTheProgress()
        {
            CreateView(importedPages: false); BindBootstrapClearHandler();
            BeginConfirmedClearWithDirtyDraft(); drafts.Fail = true;
            Click("SaveAndLeave");
            Assert.That(progress.DeleteCalls, Is.Zero);
            Assert.That(reloadRequests, Is.Zero);
            Assert.That(view.CurrentJournalDraftText, Is.EqualTo("尚未保存，等待明确决定。"));
            Assert.That(view.HasUnsavedJournalDrafts, Is.True);
            Click("Stay");
            Assert.That(progress.HasSave, Is.True);
            Assert.That(progress.DeleteCalls, Is.Zero);
            Assert.That(reloadRequests, Is.Zero);
        }

        [Test]
        public void FallbackEndNightAndSaveStayInsideThe576By886Panel()
        {
            CreateView(importedPages: false);
            Assert.That(view.ImportedPageArt, Is.Null);
            Canvas.ForceUpdateCanvases();
            var panel = (RectTransform)view.BackroomPanel.transform;
            Assert.That(panel.rect.width, Is.EqualTo(576).Within(.01f));
            Assert.That(panel.rect.height, Is.EqualTo(886).Within(.01f));
            var saveBounds = BoundsIn(panel, view.SaveJournalButton.transform as RectTransform);
            var endBounds = BoundsIn(panel, view.EndNightButton.transform as RectTransform);
            foreach (var bounds in new[] { saveBounds, endBounds })
            {
                Assert.That(bounds.xMin, Is.GreaterThanOrEqualTo(panel.rect.xMin - .01f));
                Assert.That(bounds.xMax, Is.LessThanOrEqualTo(panel.rect.xMax + .01f));
                Assert.That(bounds.yMin, Is.GreaterThanOrEqualTo(panel.rect.yMin - .01f));
                Assert.That(bounds.yMax, Is.LessThanOrEqualTo(panel.rect.yMax + .01f));
            }
            Assert.That(saveBounds.Overlaps(endBounds), Is.False);
            Assert.That(view.EndNightButton.IsInteractable(), Is.True);
            view.EndNightButton.onClick.Invoke();
            Assert.That(flow.Snapshot.narrativeCursor.sequenceId, Is.EqualTo("day1.after-journal"));
        }

        private static Rect BoundsIn(RectTransform parent, RectTransform child)
        {
            var corners = new Vector3[4]; child.GetWorldCorners(corners);
            var min = new Vector2(float.PositiveInfinity, float.PositiveInfinity);
            var max = new Vector2(float.NegativeInfinity, float.NegativeInfinity);
            foreach (var corner in corners)
            {
                var p = parent.InverseTransformPoint(corner);
                min = Vector2.Min(min, p); max = Vector2.Max(max, p);
            }
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        private void Set(string name, object value)
        {
            var field = typeof(Day1Bootstrap).GetField(name, PrivateInstance);
            Assert.That(field, Is.Not.Null, name); field.SetValue(bootstrap, value);
        }
        private T Get<T>(string name) => (T)typeof(Day1Bootstrap).GetField(name, PrivateInstance).GetValue(bootstrap);

        private sealed class CountingProgressStore : IDay1SaveStore
        {
            public int DeleteCalls;
            public bool HasSave { get; private set; } = true;
            public void Save(Day1Snapshot state) { HasSave = true; }
            public void Delete() { DeleteCalls++; HasSave = false; }
            public bool TryLoad(out Day1Snapshot state, out string error) { state = null; error = null; return false; }
            public BadSaveDisposition QuarantineRejectedSave(out string path, out string error)
            { path = null; error = null; return BadSaveDisposition.NothingToQuarantine; }
        }
    }
}
