using System.IO;
using System.Linq;
using NeonTeahouse.Content;
using NeonTeahouse.UI;
using NUnit.Framework;
using UnityEngine;

namespace NeonTeahouse.Tests
{
    public sealed class NarrativeBackgroundProjectionTests
    {
        private FourDayNarrativeContent story;
        private NarrativeBackgroundMap map;
        [SetUp] public void SetUp()
        {
            story = FourDayNarrativeContent.Load(File.ReadAllText("Assets/NeonTeahouse/Data/four-day-narrative.json"));
            map = NarrativeBackgroundMap.Parse(File.ReadAllText("Assets/NeonTeahouse/Resources/NarrativeBackgroundMap.json"));
        }
        private NarrativeNode Node(string id) => story.sequences.SelectMany(s => s.nodes).Single(n => n.id == id);
        private NarrativeBackgroundFrame Frame(string id, int visible = 0, string outcome = null) =>
            NarrativeBackgroundSelection.Resolve(map, Node(id), null, outcome, visible);

        [Test] public void EveryFrozenNodeStillMatchesTheActualScriptAndEveryBaseIsPixelArt()
        {
            var nodes = story.sequences.SelectMany(s => s.nodes).ToArray();
            Assert.That(map.nodes.Length, Is.EqualTo(nodes.Length));
            Assert.That(map.backgroundIds, Has.Length.EqualTo(21));
            foreach (var node in nodes) Assert.That(map.TryFind(node, out _), Is.True, node.id);
            foreach (var id in map.backgroundIds)
            {
                var sprite = Resources.Load<Sprite>("NarrativeBackgrounds/" + id);
                Assert.That(sprite, Is.Not.Null, id);
                Assert.That(sprite.rect.size, Is.EqualTo(new Vector2(640, 360)), id);
                Assert.That(sprite.texture.filterMode, Is.EqualTo(FilterMode.Point), id);
            }
            Assert.That(map.nodes.Count(n => n.events.Length > 0), Is.EqualTo(10));
        }

        [TestCase("day2.post-tea.b24a8030508d.1", "bg-escort-narrow-eaves", "bg-rana-maintenance-route")]
        [TestCase("day3.after-journal.7e60a5972927.1", "bg-teahouse-past-daily", "teahouse-backroom-night")]
        [TestCase("day4.post-tea.84be29f4b701.1", "bg-capture-separation-door", "bg-rift-facility-edge")]
        [TestCase("day4.post-tea.b7e9dbfc7cd3.1", "bg-danfeng-outer-passage", "bg-teahouse-current")]
        [TestCase("epilogue.common.03a25b1d6a32.1", "bg-qujiang-cooling-corridor", "bg-qujiang-cooling-fire")]
        [TestCase("epilogue.sheltered.004", "bg-refuge-dawn-tea", "bg-qujiang-cooling-fire")]
        [TestCase("epilogue.fox.004", "bg-refuge-dawn-tea", "bg-qujiang-cooling-fire")]
        [TestCase("epilogue.ashes.004", "bg-refuge-dawn-tea", "bg-qujiang-cooling-fire")]
        public void LocationAndFireEventsWaitUntilTheirActualPhraseIsVisible(string id, string before, string after)
        {
            var node = Node(id); Assert.That(map.TryFind(node, out var data), Is.True);
            var edge = data.events[0].sourceUtf16EndExclusive;
            Assert.That(Frame(id, edge - 1).BackgroundId, Is.EqualTo(before));
            Assert.That(Frame(id, edge).BackgroundId, Is.EqualTo(after));
            Assert.That(Frame(id, node.text.Length).BackgroundId, Is.EqualTo(after));
            Assert.That(Frame(id, 0).BackgroundId, Is.EqualTo(before), "Revisiting reconstructs initial state.");
        }

        [Test] public void LampFollowsBothGradeSpecificTextEventsAndSkipEndsInTheFinalState()
        {
            const string a = "day4.post-tea.394f34f89a29.1", b = "day4.post-tea.79a3aca48983.1";
            Assert.That(Frame(a, 12).EntryPermitted, Is.False);
            Assert.That(Frame(a, 13).EntryPermitted, Is.True);
            Assert.That(Frame(b, 5).EntryPermitted, Is.False);
            Assert.That(Frame(b, 6).EntryPermitted, Is.True);
            Assert.That(Frame(b, 10).EntryPermitted, Is.True);
            Assert.That(Frame(b, 11).EntryPermitted, Is.False);
            Assert.That(Frame(b, Node(b).text.Length).EntryPermitted, Is.False, "Skip applies both events in order.");
        }

        [Test] public void JumpBackAndGradeChangeCannotInheritALampOrAcceptOldCallbacks()
        {
            var a = Node("day4.post-tea.394f34f89a29.1");
            var c = story.Find("day4.post-tea").nodes.First(n => n.grades == "C" && n.context == "过去 · 丹凤门外层");
            var session = new NarrativeBackgroundProjection(map);
            session.Begin(a, "day4.post-tea", null);
            Assert.That(session.Reveal(a.id, 10, a.text.Length), Is.True);
            Assert.That(session.Current.EntryPermitted, Is.True);
            session.Begin(c, "day4.post-tea", null);
            Assert.That(session.Current.EntryPermitted, Is.False);
            Assert.That(session.Reveal(a.id, 10, a.text.Length), Is.False);
            Assert.That(session.Reveal(c.id, 11, c.text.Length), Is.True);
            session.Begin(a, "day4.post-tea", null);
            Assert.That(session.Current.EntryPermitted, Is.False);
            Assert.That(session.Reveal(a.id, 10, a.text.Length), Is.False);
            Assert.That(session.Reveal(a.id, 12, 0), Is.True);
            Assert.That(session.Current.EntryPermitted, Is.False);
            Assert.That(session.Reveal(a.id, 12, 13), Is.True);
            Assert.That(session.Current.EntryPermitted, Is.True);
            Assert.That(session.Reveal(a.id, 13, 0), Is.True, "A new reveal generation can replay the same node.");
            Assert.That(session.Current.EntryPermitted, Is.False);
            Assert.That(session.Reveal(a.id, 12, a.text.Length), Is.False);
        }

        [Test] public void NarratorBracketsSpeakerHeadersAndSurrogatePairsDoNotMoveTheSourceEventBoundary()
        {
            var raw = Node("day4.post-tea.394f34f89a29.1").text;
            foreach (var prefix in new[] { "（", "旁白\n（", "" })
            {
                var displayed = prefix + raw + (prefix.Length == 0 ? "" : "）");
                Assert.That(NarrativeBackgroundSelection.VisibleSourceLength(raw, displayed, prefix.Length + 12), Is.EqualTo(12));
                Assert.That(NarrativeBackgroundSelection.VisibleSourceLength(raw, displayed, prefix.Length + 13), Is.EqualTo(13));
            }
            var session = new DialogueRevealSession(); session.Begin("unicode", null, "（先😀火警）", animateMouth: false);
            session.SetVisibleProgress(4); // Opening bracket, 先, one surrogate-pair emoji, 火.
            Assert.That(NarrativeBackgroundSelection.VisibleSourceLength("先😀火警", session.Text, session.State.VisibleUtf16Length), Is.EqualTo(4));
            session.Complete();
            Assert.That(NarrativeBackgroundSelection.VisibleSourceLength("先😀火警", session.Text, session.State.VisibleUtf16Length), Is.EqualTo(5));
        }

        [Test] public void ScriptChangesRejectStaleEventsAndKeepNeutralContextFallback()
        {
            var node = Node("day4.post-tea.394f34f89a29.1"); node.text = "这是改写后的句子。";
            var frame = NarrativeBackgroundSelection.Resolve(map, node, "day4.post-tea", null, int.MaxValue);
            Assert.That(frame.BackgroundId, Is.EqualTo("bg-danfeng-outer-passage"));
            Assert.That(frame.EntryPermitted, Is.False);
        }

        [Test] public void ExtinguishedRoomsAndTwoRegistrationCloseupsDoNotLeakIntoLaterTeaService()
        {
            for (var i = 12; i <= 19; i++) Assert.That(Frame("epilogue.ashes." + i.ToString("000")).BackgroundId, Is.EqualTo("bg-qujiang-cooling-aftermath"));
            foreach (var id in new[] { "epilogue.ashes.033", "epilogue.ashes.034" })
            {
                var frame = Frame(id);
                Assert.That(frame.BackgroundId, Is.EqualTo("bg-refuge-dawn-tea"));
                Assert.That(frame.Crop, Is.EqualTo(new Rect(112, 78, 128, 72)));
            }
            Assert.That(Frame("epilogue.ashes.035").HasCrop, Is.False);
            Assert.That(Frame("epilogue.ashes.035").BackgroundId, Is.EqualTo("bg-teahouse-current"));
        }

        [Test] public void SharedEndingParagraphUsesTheCurrentOutcomeWithoutChangingStoryState()
        {
            const string id = "decision.keep-light.b2d67dd451fa.1";
            Assert.That(Frame(id, outcome: "partner").BackgroundId, Is.EqualTo("bg-teahouse-dawn-shared"));
            Assert.That(Frame(id, outcome: "fox").BackgroundId, Is.EqualTo("bg-teahouse-current"));
            Assert.That(Frame(id, outcome: "ashes").EntryPermitted, Is.False);
        }
    }
}
