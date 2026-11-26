using System.IO;
using System.Linq;
using NeonTeahouse.Content;
using NeonTeahouse.Flow;
using NeonTeahouse.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace NeonTeahouse.Tests
{
    public sealed class CharacterBehaviorTests
    {
        private FourDayNarrativeContent Load() => FourDayNarrativeContent.Load(
            File.ReadAllText("Assets/NeonTeahouse/Data/four-day-narrative.json"));

        [Test]
        public void AllAuthoredDirectionsResolveToRealResourcesOnTheTargetProfile()
        {
            var registry = AssetDatabase.LoadAssetAtPath<CharacterModelRegistry>(
                "Assets/NeonTeahouse/Characters/CharacterModelRegistry.asset");
            var nodes = Load().sequences.SelectMany(x => x.nodes).ToArray();
            Assert.That(nodes.Where(x => !string.IsNullOrEmpty(x.speakerId)).All(x => x.behavior != null), Is.True);
            var directions = nodes.Select(x => x.behavior).Concat(nodes.Where(x => x.kind == "choice")
                .SelectMany(x => x.options.Select(o => o.behavior))).Where(x => x != null);
            foreach (var cue in directions)
            {
                cue.Validate();
                var profile = registry.FindCharacter(cue.targetId);
                Assert.That(profile, Is.Not.Null, cue.targetId);
                Assert.That(profile.TryGetBehavior(cue.tag, out var binding), Is.True, cue.targetId + "/" + cue.tag);
                Assert.That(profile.TryGetMotion(binding.motionTag, out var motion), Is.True);
                Assert.That(motion.clip, Is.Not.Null);
                Assert.That(motion.fade, Is.Not.Null);
                if (string.IsNullOrEmpty(binding.expressionTag)) continue;
                Assert.That(profile.TryGetExpression(binding.expressionTag, out var expression), Is.True);
                Assert.That(expression.expression.Parameters, Is.Not.Null);
            }
            foreach (var profile in registry.characters.Concat(registry.outfits))
            {
                Assert.That(profile.Validate(), Is.Empty, profile.characterId);
                Assert.That(profile.behaviors.Length, Is.EqualTo(27), profile.characterId);
            }
        }

        [TestCase("A", "warm")]
        [TestCase("B", "think")]
        [TestCase("C", "hesitate")]
        public void TeaFeedbackUsesTheActualGradeWithoutMutatingProgress(string grade, string expected)
        {
            var content = Day1ContentLoader.Load(File.ReadAllText(Day1Fixtures.CanonicalContentPath));
            var before = new Day1Snapshot { phase = Day1Phase.Brewing, memoryProgress = 33 };
            var after = new Day1Snapshot { phase = Day1Phase.Feedback, brewed = true, grade = grade, memoryProgress = 33 };
            var json = JsonUtility.ToJson(after);
            var cue = CharacterBehaviorFeedback.ForAcceptedCommand(Day1Command.Brew(default), before, after, content);
            Assert.That(cue.targetId, Is.EqualTo(content.customer.id));
            Assert.That(cue.tag, Is.EqualTo(expected));
            Assert.That(JsonUtility.ToJson(after), Is.EqualTo(json));
        }

        [Test]
        public void ChoiceFeedbackUsesTheOptionBeforeTheCursorAdvances()
        {
            var content = Day1ContentLoader.Load(File.ReadAllText(Day1Fixtures.CanonicalContentPath));
            Load().Attach(content, 1);
            var before = new Day1Snapshot { phase = Day1Phase.Narrative,
                narrativeCursor = new NarrativeCursor { sequenceId = "day1.conversation", nodeId = "day1.conversation.choice-3" } };
            var cue = CharacterBehaviorFeedback.ForAcceptedCommand(Day1Command.ChooseNarrative("ask_witnesses"),
                before, new Day1Snapshot { phase = Day1Phase.Narrative }, content);
            Assert.That(cue.targetId, Is.EqualTo("suyo"));
            Assert.That(cue.tag, Is.EqualTo("listen"));
            Assert.That(CharacterBehaviorFeedback.ForAcceptedCommand(Day1Command.ChooseNarrative("absent"),
                before, before, content), Is.Null);
        }

        [Test]
        public void SettingsAndAdvancingDialogueDoNotCreatePlayerResultReactions()
        {
            var state = new Day1Snapshot();
            var content = Day1ContentLoader.Load(File.ReadAllText(Day1Fixtures.CanonicalContentPath));
            Assert.That(CharacterBehaviorFeedback.ForAcceptedCommand(Day1Command.AdvanceNarrative(), state, state, content), Is.Null);
            Assert.That(CharacterBehaviorFeedback.ForAcceptedCommand(Day1Command.UpdateSettings(true, true, 1), state, state, content), Is.Null);
        }

        [Test]
        public void AbsentDirectionsStayAbsentAfterUnityJsonRoundTrip()
        {
            var narrative = Load();
            var node = narrative.sequences[0].nodes.First(x => x.behavior == null);
            var reloaded = FourDayNarrativeContent.Load(JsonUtility.ToJson(narrative));
            Assert.That(reloaded.sequences.SelectMany(x => x.nodes).First(x => x.id == node.id).behavior, Is.Null);
            Assert.Throws<ContentValidationException>(() => CharacterBehaviorCue.Normalize(
                new CharacterBehaviorCue { targetId = "taki" }));
        }

        [Test]
        public void ChoiceResultKeepsTheFeedbackTargetPresentForEachBranch()
        {
            foreach (var sequence in Load().sequences)
            foreach (var node in sequence.nodes.Where(x => x.kind == "choice"))
            foreach (var option in node.options)
            {
                var result = sequence.nodes.First(x => x.whenChoice == node.id && x.whenOption == option.id);
                Assert.That(option.behavior.targetId == "taki" || result.guestId == option.behavior.targetId,
                    Is.True, node.id + "/" + option.id);
            }
        }

        [Test]
        public void UnknownBehaviorIsRejectedInsteadOfSilentlyInterpreted()
        {
            var narrative = Load();
            narrative.sequences[0].nodes[0].behavior = new CharacterBehaviorCue { targetId = "anon", tag = "invented" };
            Assert.Throws<ContentValidationException>(() => FourDayNarrativeContent.Load(JsonUtility.ToJson(narrative)));
            Assert.Throws<ContentValidationException>(() => new CharacterBehaviorCue { targetId = "hidden", tag = "warm" }.Validate());
        }

        [Test]
        public void PresentationTagsKeepExistingStoryIdsAndRevision()
        {
            var narrative = Load();
            Assert.That(narrative.revision, Is.EqualTo("rana-four-days-20261019-v1"));
            Assert.That(narrative.sequences.Sum(x => x.nodes.Length), Is.EqualTo(1268));
            Assert.That(narrative.sequences.SelectMany(x => x.nodes).Any(x => x.id == "prologue.cup"), Is.True);
        }
    }
}
