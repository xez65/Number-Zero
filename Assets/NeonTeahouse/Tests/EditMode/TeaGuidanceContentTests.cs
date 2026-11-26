using System.IO;
using System.Linq;
using NeonTeahouse.Content;
using NeonTeahouse.Flow;
using NeonTeahouse.Tea;
using NeonTeahouse.UI;
using NUnit.Framework;
using UnityEngine;

namespace NeonTeahouse.Tests
{
    public sealed class TeaGuidanceContentTests
    {
        private TeaCatalog catalog;
        private Day1Content content;
        [SetUp] public void SetUp()
        {
            catalog = TeaCatalog.Load(File.ReadAllText("Assets/NeonTeahouse/Data/tea.json"));
            content = Day1ContentLoader.Load(File.ReadAllText("Assets/NeonTeahouse/Data/day3.json"), DayContentShape.ForDay(3));
            FourDayNarrativeContent.Load(File.ReadAllText("Assets/NeonTeahouse/Data/four-day-narrative.json")).Attach(content, 3);
        }
        private string Notes(Day1Snapshot state) => TeaGuidanceContent.Build(TeaGuidancePage.TodayNotes, state, content, catalog);

        [Test] public void UnreadDayThreeDoesNotRevealEvidenceOrQuestionOptions()
        {
            var text = Notes(new Day1Snapshot { day = 3 });
            Assert.That(text, Does.Not.Contain("签字").And.Not.Contain("空茶盒").And.Not.Contain("拒绝"));
        }

        [Test] public void ReadEvidenceAndChosenAnswerAreQuotedWithoutMutatingState()
        {
            var state = new Day1Snapshot { day = 3, memoryProgress = 83, empathy = 67, obsession = 92 };
            state.readNarrativeNodes.AddRange(new[] { "day3.observation.07684b6eacb9.1", "day3.observation.f0f409dbb406.1", "day3.conversation.47973677e613.1" });
            state.narrativeChoices.Add(new NarrativeChoiceRecord { nodeId = "day3.conversation.choice-5", optionId = "separate_fact_inference" });
            var original = JsonUtility.ToJson(state);
            var text = Notes(state);
            foreach (var id in state.readNarrativeNodes)
                Assert.That(text, Does.Contain(content.narrative.sequences.SelectMany(x => x.nodes).Single(x => x.id == id).text));
            var unchosen = content.narrative.sequences.SelectMany(x => x.nodes).Single(x => x.id == "day3.conversation.129ea19b30d9.1");
            Assert.That(text, Does.Not.Contain(unchosen.text));
            Assert.That(text, Does.Contain("先看你签过的决定（这次的回应）").And.Contain("先看她拒绝了什么"));
            Assert.That(text, Does.Not.Contain("矿物").And.Not.Contain("手疤").And.Not.Contain("83").And.Not.Contain("67").And.Not.Contain("92"));
            Assert.That(JsonUtility.ToJson(state), Is.EqualTo(original));
        }

        [Test] public void PartialNarrativeDoesNotRequireAQuestionNode()
        {
            content.narrative.sequences = new[] { new NarrativeSequence { id = "day3.observation", nodes = new NarrativeNode[0] } };
            Assert.DoesNotThrow(() => Notes(new Day1Snapshot { day = 3 }));
        }

        [TestCase(TeaPreparationStage.Preparing, "注水前")]
        [TestCase(TeaPreparationStage.WaterAdded, "不能再改")]
        [TestCase(TeaPreparationStage.Steeping, "出汤")]
        [TestCase(TeaPreparationStage.Ready, "奉茶")]
        public void CurrentActionReflectsAcceptedStage(TeaPreparationStage stage, string phrase)
        {
            var state = new Day1Snapshot { phase = Day1Phase.Brewing, teaPreparation = new TeaPreparationData { stage = stage } };
            Assert.That(TeaGuidanceContent.ShortStep(state), Does.Contain(phrase));
        }

        [Test] public void FeedbackDoesNotExposeGradeBeforeServing()
        {
            var state = new Day1Snapshot { day = 3, selectedBaseId = "white", selectedAddonId = "aged_peel", temperature = 90, steepSeconds = 90 };
            Assert.That(TeaGuidanceContent.Feedback(state, content, catalog), Is.EqualTo("奉茶后再记她的回应。"));
        }

        [TestCase(82, 70, "A", false)]
        [TestCase(81, 70, "B", true)]
        [TestCase(82, 69, "B", true)]
        public void DayThreeIdealBoundaryAndMatchedRuleStayConsistent(int temperature, int steep, string grade, bool rule)
        {
            var result = TeaEvaluator.Evaluate(catalog, content.teaProfile, new TeaSelection("white", "aged_peel", temperature, steep));
            Assert.That(result.Grade, Is.EqualTo(grade));
            Assert.That(result.MatchedRule != null, Is.EqualTo(rule));
            if (rule) Assert.That(result.MatchedRule, Is.SameAs(content.teaProfile.grading.bRules[0]));
        }

        [Test] public void FirstRealCRuleDeterminesFeedbackBeforeBAndDoesNotChangeAttributes()
        {
            var selection = new TeaSelection("white", "honey", 90, 90);
            var result = TeaEvaluator.Evaluate(catalog, content.teaProfile, selection);
            Assert.That(result.Grade, Is.EqualTo("C"));
            Assert.That(result.MatchedRule, Is.SameAs(content.teaProfile.grading.cRules[0]));
            var state = new Day1Snapshot { day = 3, brewed = true, selectedBaseId = "white", selectedAddonId = "honey", temperature = 90, steepSeconds = 90 };
            Assert.That(TeaGuidanceContent.Feedback(state, content, catalog), Does.Contain("蜂蜜带来的风味"));
            var expected = catalog.Accumulate("white", "honey", 90, 90);
            foreach (var attribute in expected.KeyOrder) Assert.That(result.Attributes.Get(attribute), Is.EqualTo(expected.Get(attribute)));
        }
    }
}
