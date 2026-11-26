using System.Linq;
using NeonTeahouse.Content;
using NeonTeahouse.Flow;
using NeonTeahouse.Save;
using NeonTeahouse.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace NeonTeahouse.Tests
{
    public sealed class JournalDraftViewTests
    {
        private GameObject owner;
        private Day1View view;
        private Day1Flow flow;
        private Day1Content content;
        private MemoryJournalDraftStore store;
        [SetUp]
        public void SetUp()
        {
            content = JournalFlowPath.Content(1);
            flow = new Day1Flow(content, Day1Fixtures.CreateCatalog());
            JournalFlowPath.ServeToBackroom(flow, content);
            JournalFlowPath.Accept(flow, Day1Command.UpdateSettings(false, true, 1f));
            owner = new GameObject("Journal test canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            view = Day1View.Create(owner.transform); view.CloseMenu();
            store = new MemoryJournalDraftStore();
            view.BindJournalDraftSession(new JournalDraftSession(store));
            view.CommandRequested += command =>
            {
                JournalFlowPath.Accept(flow, command);
                Render();
            };
            Render();
        }
        private void Render() { view.Render(flow.Snapshot, content); view.SetJournalDraftContext(flow.Snapshot); }
        [TearDown] public void TearDown() { if (owner != null) Object.DestroyImmediate(owner); }

        [Test]
        public void SaveDraftButtonWritesTextWithoutEndingTheNight()
        {
            view.JournalInput.text = "我还想再看看。";
            view.SaveJournalButton.onClick.Invoke();
            Assert.That(store.Writes, Is.EqualTo(1));
            Assert.That(view.JournalDraftStatusText, Is.EqualTo("草稿已保存"));
            Assert.That(flow.Snapshot.Phase, Is.EqualTo(Day1Phase.Backroom));
            Assert.That(flow.Snapshot.JournalSaved, Is.False);
            Assert.That(flow.Snapshot.NightClosed, Is.False);
        }

        [Test]
        public void EndNightButtonAcceptsBlankAndWaitsForTheClosureLines()
        {
            Assert.That(view.JournalInput.text, Is.Empty);
            Assert.That(view.EndNightButton.interactable, Is.True);
            view.EndNightButton.onClick.Invoke();
            Assert.That(flow.Snapshot.narrativeCursor.sequenceId, Is.EqualTo("day1.after-journal"));
            Assert.That(flow.Snapshot.NightClosed, Is.False);
            Assert.That(store.Writes, Is.Zero);
            JournalFlowPath.Read(flow, content); Render();
            Assert.That(flow.Snapshot.NightClosed, Is.True);
        }

        [Test]
        public void FailedSaveInExitPromptRetainsTextUntilExplicitDiscard()
        {
            view.JournalInput.text = "不能丢的草稿"; store.Fail = true;
            var continued = 0;
            Assert.That(view.CanLeaveJournalNow(() => continued++), Is.False);
            var buttons = view.GetComponentsInChildren<Button>(true);
            buttons.Single(button => button.name == "SaveAndLeave").onClick.Invoke();
            Assert.That(continued, Is.Zero);
            Assert.That(view.CurrentJournalDraftText, Is.EqualTo("不能丢的草稿"));
            Assert.That(view.HasUnsavedJournalDrafts, Is.True);
            buttons.Single(button => button.name == "DiscardAndLeave").onClick.Invoke();
            Assert.That(continued, Is.EqualTo(1));
            Assert.That(view.HasUnsavedJournalDrafts, Is.False);
        }
    }
}
