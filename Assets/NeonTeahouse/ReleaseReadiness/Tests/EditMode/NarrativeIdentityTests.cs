using System.IO;
using System.Linq;
using NeonTeahouse.Content;
using NeonTeahouse.Flow;
using NeonTeahouse.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace NeonTeahouse.ReleaseReadiness.Tests
{
    public sealed class NarrativeIdentityTests
    {
        private GameObject owner;
        private Day1View view;
        private Day1Content content;

        [SetUp]
        public void SetUp()
        {
            content = Day1ContentLoader.Load(File.ReadAllText("Assets/NeonTeahouse/Data/day1.json"));
            FourDayNarrativeContent.Load(File.ReadAllText("Assets/NeonTeahouse/Data/four-day-narrative.json")).Attach(content, 1);
            owner = new GameObject("Identity display test", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            view = Day1View.Create(owner.transform);
            view.CloseMenu();
        }

        [TearDown] public void TearDown() { Object.DestroyImmediate(owner); }

        [TestCase("day1.post-tea.b66d95d4ed19.2", "B", "记忆中的声音")]
        [TestCase("day1.post-tea.89b6eca2f41d.2", "B", "记忆中的声音")]
        [TestCase("day1.post-tea.b66d95d4ed19.1", "A", "千早爱音")]
        public void NameplateRespectsTheMemoryInformationBoundary(string nodeId, string grade, string label)
        {
            var state = Snapshot(nodeId, grade);
            view.Render(state, content);
            var speaker = view.GetComponentsInChildren<Text>(true).FirstOrDefault(x => x.name == "DialogueSpeaker");
            var displayedName = speaker != null ? speaker.text : view.DialogueText.text.Split('\n')[0];
            Assert.That(displayedName, Is.EqualTo(label));
            Assert.That(view.CurrentDialogueLine.speakerId, Is.EqualTo("anon"));
            Assert.That(view.CurrentDialogueLine.speaker, Is.EqualTo("千早爱音"), "Canonical voice/behavior identity must remain unchanged.");
        }

        [Test]
        public void ReadbackDoesNotRevealTheIdentityBeforeTheActualNameLine()
        {
            var state = Snapshot("day1.post-tea.b66d95d4ed19.2", "B");
            state.readNarrativeNodes.Add(state.narrativeCursor.nodeId);
            var body = Day1StoryRecap.Rows(content, state)[0].Body;
            Assert.That(body, Does.Contain("记忆中的声音"));
            Assert.That(body, Does.Not.Contain("千早爱音"));
        }

        private static Day1Snapshot Snapshot(string nodeId, string grade) => new Day1Snapshot
        {
            day = 1, phase = Day1Phase.Narrative, grade = grade,
            narrativeCursor = new NarrativeCursor { sequenceId = "day1.post-tea", nodeId = nodeId, returnPhase = Day1Phase.Ready }
        };
    }
}
