using System.Collections.Generic;
using NeonTeahouse.Content;
using NeonTeahouse.Flow;
using NeonTeahouse.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace NeonTeahouse.Tests
{
    /// <summary>
    /// The two faces of the gate row, which is the only new node this batch puts on screen: with
    /// day1.json (no gate key) it must be invisible and silent, and with a gate it must print the
    /// content's own three strings. The first half is the acceptance gate's "截图与 Stage 10 一致";
    /// the second half is what Stage 13 will actually click.
    /// </summary>
    public sealed class Day1GateRowViewTests
    {
        private GameObject canvasObject;
        private Day1View view;
        private Day1Content content;

        [SetUp]
        public void SetUp()
        {
            content = Day1ContentLoader.Load(
                TestFiles.Read("Assets/NeonTeahouse/Data/day1.json"));
            canvasObject = new GameObject(
                "Canvas",
                typeof(Canvas),
                typeof(CanvasScaler),
                typeof(GraphicRaycaster));
            view = Day1View.Create(canvasObject.transform);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(canvasObject);
        }

        private Day1Snapshot BackroomSnapshot()
        {
            // The state a player actually reaches, not a hand-built one: Day1Fixtures walks
            // observe -> talk -> brew -> send off -> backroom and asserts the phase itself, so a
            // flow-side regression that stops the night from closing shows up here as a red
            // assert in the fixture rather than a green render of a screen nobody can stand on.
            return Day1Fixtures.CreateBackroomFlow().Snapshot;
        }

        [Test]
        public void CanonicalContent_HidesTheGateRowAndLeavesItsLabelEmpty()
        {
            view.Render(BackroomSnapshot(), content);

            Assert.That(view.GateRowObject.activeSelf, Is.False,
                "day1.json declares no gate, so nothing may offer a next night");
            Assert.That(view.GateRowSecondObject.activeSelf, Is.False);
            Assert.That(view.GateButton.gameObject.activeSelf, Is.False);
            Assert.That(view.GateButtonText.text, Is.Empty);
        }

        [Test]
        public void DeclaredGate_ShowsTheRowAndPrintsTheContentsOwnThreeStrings()
        {
            content.gate = new GateContent
            {
                title = "第二夜标题",
                description = "第二夜说明",
                next = "进入下一夜"
            };

            view.Render(BackroomSnapshot(), content);

            Assert.That(view.GateRowObject.activeSelf, Is.True);
            Assert.That(view.GateRowSecondObject.activeSelf, Is.True);
            Assert.That(view.GateButton.gameObject.activeSelf, Is.True);
            Assert.That(view.GateButtonText.text, Is.EqualTo("进入下一夜"));
            Assert.That(view.GateTitleText.text, Is.EqualTo("第二夜标题"));
            Assert.That(view.GateDescriptionText.text, Is.EqualTo("第二夜说明"));
        }

        [Test]
        public void GateRow_FiresItsReportOnceWhenClickedAndStaysSilentOtherwise()
        {
            content.gate = new GateContent { title = "t", description = "d", next = "经营" };
            view.Render(BackroomSnapshot(), content);

            var fired = 0;
            view.GateAdvanceRequested += () => fired++;
            Assert.That(view.MenuVisible, Is.True, "A newly built view starts on the menu.");
            view.GateButton.onClick.Invoke();
            Assert.That(fired, Is.Zero, "The menu must block a programmatic click on the gate behind it.");
            view.CloseMenu();
            Assert.That(view.MenuVisible, Is.False);
            view.GateButton.onClick.Invoke();

            // What the report is worth - which command, on which slot - belongs to the bootstrap
            // and lands with 21b; the view's own claim is only "the door was pressed", once.
            Assert.That(fired, Is.EqualTo(1));
            Assert.That(
                view.GateRowObject.activeSelf, Is.True, "the row that was clicked is shown");

            // The same button pressed on a night with no gate must not reach the flow at all:
            // a hidden uGUI button still answers onClick programmatically, so the view guards it.
            content.gate = null;
            view.Render(BackroomSnapshot(), content);
            fired = 0;
            view.GateButton.onClick.Invoke();
            Assert.That(fired, Is.EqualTo(0));
            Assert.That(
                view.GateRowObject.activeSelf, Is.False, "and the row itself is switched off");
        }

        [Test]
        public void OpeningLines_ComeFromTheDerivedSequenceSoBeatsAppearInOrder()
        {
            content.supportingBeatLines = new[]
            {
                new ConditionalDialogueLine { speaker = "旁白", text = "BEAT-A" },
                new ConditionalDialogueLine
                {
                    speaker = "旁白",
                    text = "BEAT-B",
                    whenFlag = "day1_preservation",
                    whenEquals = "variants"
                }
            };
            var snapshot = new Day1Snapshot { phase = Day1Phase.Intro, openingLineIndex = 4 };

            view.Render(snapshot, content);

            // Index 4 is the fifth step: prologue has four (0-3), so the first beat lands here.
            StringAssert.Contains("BEAT-A", view.DialogueText.text);
        }

        [Test]
        public void SendOffLines_ComeFromTheDerivedSequence()
        {
            content.departureVariants = new[]
            {
                new DepartureVariant
                {
                    lines = new[] { new DialogueLine { speaker = "绘里", text = "VARIANT-1" } }
                }
            };
            var snapshot = new Day1Snapshot
            {
                phase = Day1Phase.Departure,
                departureLineIndex = 0,
                observed = true,
                conversationResolved = true,
                brewed = true,
                grade = "B"
            };

            view.Render(snapshot, content);

            StringAssert.Contains("VARIANT-1", view.DialogueText.text);
        }

        [Test]
        public void CanonicalDay1_OpeningRendersTheContentsOwnNineLinesInOrder()
        {
            // Nine steps on day1.json: the text the view prints at each step must be the file's own
            // prologue then introLines - the same nine screens Stage 10 photographed. The walk in
            // Day1ViewTests.cs:71 covers these nine steps too, but it pins each line's *speaker*;
            // this one pins the text, which is exactly what task 8's derivation put at risk.
            var flow = Day1Fixtures.CreateFlow();
            var seen = new List<string>();
            for (var index = 0; index < 9; index++)
            {
                view.Render(flow.Snapshot, content);
                seen.Add(view.DialogueText.text);
                Assert.That(flow.Dispatch(Day1Command.AdvanceOpening()).Accepted, Is.True);
            }

            Assert.That(flow.Snapshot.Phase, Is.EqualTo(Day1Phase.Ready));
            Assert.That(seen.Count, Is.EqualTo(9));
            for (var index = 0; index < 9; index++)
            {
                StringAssert.Contains(ExpectedLine(content, index), seen[index],
                    "opening line " + index + " must render the file's own text.");
            }
        }

        /// <summary>
        /// The canonical day's own opening, read straight out of the parsed content file: four
        /// prologue rows then the intro lines. Deliberately not DayLineSequences.Opening - a test
        /// that derives its expectation from the same call the view uses proves nothing.
        /// </summary>
        private static string ExpectedLine(Day1Content content, int index)
        {
            var prologue = content.prologue;
            return index < prologue.Length ? prologue[index].text :
                content.introLines[index - prologue.Length].text;
        }
    }
}
