using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using NeonTeahouse.Content;
using NeonTeahouse.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace NeonTeahouse.Tests
{
    /// <summary>
    /// Generic declaration-ledger tests compare the legacy bake index and model3.json vocabulary.
    /// Production coverage separately pins all four nights' authored cue keys, resolves original
    /// content positions and checks each tag against the exact speaker's imported profile and
    /// presenter mapping capabilities, including conditional branches hidden in one playthrough.
    /// Bootstrap loading and presenter dispatch are exercised by DayNightBootstrapTests.
    /// </summary>
    [Ignore("Retired pre-Scheme-B external 849 MiB FengChuanXiang _bake/out frame library excluded from portable repository.")]
    public sealed class Day1CueCoverageTests
    {
        private const string Model3RelativePath =
            "Live2D/Models/FengChuanXiang/FengChuanXiang.model3.json";

        /// <summary>
        /// Day 1's four-motion/two-expression subset, not the bake's total vocabulary.
        /// The current full bake has 10 motions and 5 expressions; these arrays scope only
        /// the generic declaration-ledger tests, not production speaker-profile coverage.
        /// </summary>
        private static readonly string[] BakeMotionTags =
        {
            "soyo_idle01", "soyo_thinking01", "soyo_odoodo01", "soyo_bye01"
        };

        private static readonly string[] BakeExpressionTags =
        {
            "soyo_odoodo01", "soyo_smile01"
        };

        private IFengFrameTagIndex bake;
        private CubismTagTable model3;

        [SetUp]
        public void ReadBothBackends()
        {
            FengFrameBakeTagIndex index;
            string bakeError;
            Assert.That(
                FengFrameBakeTagIndex.TryCreate(out index, out bakeError),
                Is.True,
                "without the bake index this suite can only describe one side: " + bakeError);
            bake = index;

            var path = Path.Combine(Application.dataPath, Model3RelativePath);
            Assert.That(File.Exists(path), Is.True, "model3.json not found at " + path);

            CubismTagTable table;
            string model3Error;
            Assert.That(
                CubismTagTable.TryBuild(File.ReadAllText(path), out table, out model3Error),
                Is.True,
                "the shipped model3.json has to parse for the model side to answer at all: " +
                model3Error);
            model3 = table;
        }

        [Test]
        public void TheShippedModel3_DeclaresTheMeasuredTagCounts()
        {
            // The paper quotes "397 motions / 218 expressions" as the size of the model side, so the
            // number it leans on is pinned against the file on disk rather than a fixture string.
            Assert.That(model3.MotionTagCount, Is.EqualTo(397));
            Assert.That(model3.ExpressionTagCount, Is.EqualTo(218));
        }

        [Test]
        public void EveryMotionTagTheBakePlays_IsAlsoNamedOnTheModel()
        {
            foreach (var tag in BakeMotionTags)
            {
                Assert.That(bake.HasMotion(tag), Is.True, tag + " is in the bake by measurement");
                Assert.That(
                    Classify(bake, model3, tag, false),
                    Is.EqualTo("BOTH"),
                    tag + " asked for as a gesture is declared under the same name by both "
                    + "backends, so Stage 13 can write one tag into a cue table and let the router "
                    + "pick either backend without inventing a second vocabulary");
            }
        }

        [Test]
        public void EveryExpressionTagTheBakePlays_ResolvesThroughTheModelNamingRule()
        {
            foreach (var tag in BakeExpressionTags)
            {
                Assert.That(bake.HasExpression(tag), Is.True);

                var slug = bake.ResolveExpressionSlug(tag);
                Assert.That(slug, Is.EqualTo("exp_" + tag),
                    "the bake's playable key is its own directory name, measured as exp_ plus the "
                    + "tag; a presenter that rebuilt that string would be a second copy of a rule "
                    + "this index already owns");

                Assert.That(
                    Classify(bake, model3, tag, true),
                    Is.EqualTo("BOTH"),
                    "the model side spells the same expression without the prefix, so HasExpression "
                    + "has to bridge the two spellings rather than report a gap");
            }
        }

        [Test]
        public void ATagNeitherBackendHas_IsClassifiedAsAGapAndNotThrown()
        {
            Assert.That(Classify(bake, model3, "nobody_owns_this01", false), Is.EqualTo("NEITHER"));
            Assert.That(Classify(bake, model3, "nobody_owns_this01", true), Is.EqualTo("NEITHER"),
                "a tag undeclared on both sides is a row in the report; throwing here would turn "
                + "the coverage suite into a build blocker instead of a measurement");
        }

        [Test]
        public void AllFourLabels_AreReachable()
        {
            // The shipped pair can produce MODEL3_ONLY: the model declares tags the bake lacks.
            // FRAME_ONLY is unreachable today: every bake tag is also declared on the model.
            // A label the code can never return is hard to recognise in a report, so a stub walks
            // the missing arm.
            Assert.That(Classify(bake, model3, "soyo_idle01", false), Is.EqualTo("BOTH"));

            var empty = new StubTagIndex();
            Assert.That(Classify(empty, model3, "soyo_idle01", false), Is.EqualTo("MODEL3_ONLY"),
                "soyo_idle01 is declared by the model; this empty bake stub makes MODEL3_ONLY "
                + "reachable for that same tag");

            Assert.That(model3.HasMotion("only_the_bake_has_this"), Is.False,
                "the label this arm is supposed to reach means the model does not declare the tag, "
                + "so the arm is only a test if that is measured rather than assumed");
            var frameOnly = new StubTagIndex(motionTags: new[] { "only_the_bake_has_this" });
            Assert.That(
                Classify(frameOnly, model3, "only_the_bake_has_this", false),
                Is.EqualTo("FRAME_ONLY"));

            Assert.That(
                Classify(empty, model3, "nobody_owns_this01", false),
                Is.EqualTo("NEITHER"));
        }

        [Test]
        public void ACueTable_IsClassifiedOneLinePerTag()
        {
            var table = Day1CueTable.Load("day2.cues",
                "{\"schemaVersion\":1,\"day\":2,\"cues\":["
                + "{\"lineKey\":\"2.intro.0\",\"gestureTag\":\"soyo_idle01\","
                + "\"expressionTag\":\"soyo_smile01\"},"
                + "{\"lineKey\":\"2.intro.1\",\"gestureTag\":\"soyo_idle01\"},"
                + "{\"lineKey\":\"2.departure.0\",\"expressionTag\":\"nobody_owns_this01\"}]}");

            Assert.That(table.Entries, Has.Count.EqualTo(3));

            var ledger = BuildLedger(table);
            StringAssert.Contains("2.intro.0 gesture soyo_idle01 BOTH", ledger);
            StringAssert.Contains("2.intro.0 expression soyo_smile01 BOTH", ledger);
            StringAssert.Contains("2.intro.1 gesture soyo_idle01 BOTH", ledger);
            StringAssert.Contains("2.departure.0 expression nobody_owns_this01 NEITHER", ledger);
            Assert.That(LedgerLineCount(ledger), Is.EqualTo(4),
                "one line per tag, so intro.0's two tags are two lines and intro.1's single tag is "
                + "one; a row with no tag of one kind must not invent a line for it");

            WriteLedger(ledger, "synthetic-cue-coverage-ledger.txt");
        }

        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        [TestCase(4)]
        public void ShippedNightCueTable_CoversAuthoredKeysAndMapsTagsForTheExactSpeaker(int night)
        {
            var dataDir = Path.Combine(Application.dataPath, "NeonTeahouse/Data");
            var assetName = "day" + night + ".cues";
            var table = Day1CueTable.Load(assetName,
                File.ReadAllText(Path.Combine(dataDir, assetName + ".json")));
            var content = Day1ContentLoader.Load(
                File.ReadAllText(Path.Combine(dataDir, "day" + night + ".json")),
                DayContentShape.ForDay(night));
            // Match Bootstrap's formal content binding, including the Day 2 display-name migration.
            FourDayNarrativeContent.Load(File.ReadAllText(Path.Combine(dataDir,
                "four-day-narrative.json"))).Attach(content, night);
            Assert.That(table.Day, Is.EqualTo(night));
            Assert.That(table.ValidateAgainst(content), Is.Empty,
                "every cue must address an original position in the formal night content");

            // Authored keys are pinned independently of both the table and content enumeration.
            // Conditional rows retain their original block and variant indices, without filtering.
            var authoredKeys = new[]
            {
                new[] { "1.intro.2", "1.intro.3", "1.departure.0" },
                new[]
                {
                    "2.supportingBeat.0", "2.supportingBeat.1", "2.intro.2", "2.intro.4",
                    "2.departureVariant.0.0", "2.departureVariant.0.1",
                    "2.departureVariant.1.0", "2.departureVariant.1.1",
                    "2.departure.0", "2.departure.1"
                },
                new[]
                {
                    "3.supportingBeat.0", "3.supportingBeat.1", "3.intro.2", "3.intro.4",
                    "3.postConversation.0", "3.postConversation.1", "3.departure.1"
                },
                new[]
                {
                    "4.supportingBeat.2", "4.intro.3", "4.intro.4",
                    "4.postConversation.0", "4.postConversation.1",
                    "4.departureVariant.2.0", "4.departureVariant.3.0",
                    "4.identityReveal.1", "4.identityReveal.2"
                }
            };
            Assert.That(table.Entries.Select(entry => entry.lineKey).ToArray(),
                Is.EquivalentTo(authoredKeys[night - 1]), "no missing authored keys or extra cue rows");

            var registry = AssetDatabase.LoadAssetAtPath<CharacterModelRegistry>(
                "Assets/NeonTeahouse/Characters/CharacterModelRegistry.asset");
            Assert.That(registry, Is.Not.Null, "Coordinator must import configured characters first.");
            var host = new GameObject("Inactive production cue capability queries");
            host.SetActive(false);
            var presenters = new Dictionary<CharacterModelProfile, CubismCharacterPresenter>();
            try
            {
                foreach (var entry in table.Entries)
                {
                    Assert.That(Day1CueTable.TryParseLineKey(entry.lineKey, out var day,
                        out var block, out var variant, out var index), Is.True, entry.lineKey);
                    Assert.That(day, Is.EqualTo(night), entry.lineKey);
                    string speaker;
                    switch (block)
                    {
                        case "intro": speaker = content.introLines[index].speaker; break;
                        case "supportingBeat": speaker = content.supportingBeatLines[index].speaker; break;
                        case "departure": speaker = content.departureLines[index].speaker; break;
                        case "departureVariant":
                            speaker = content.departureVariants[variant].lines[index].speaker; break;
                        case "postConversation": speaker = content.postConversationLines[index].speaker; break;
                        case "identityReveal": speaker = content.identityRevealLines[index].speaker; break;
                        default: throw new AssertionException("Unresolved cue block: " + entry.lineKey);
                    }

                    Assert.That(speaker, Is.Not.EqualTo("旁白"), entry.lineKey + " must exclude narration");
                    var profile = registry.FindSpeaker(speaker);
                    Assert.That(profile, Is.Not.Null, entry.lineKey + " has an unregistered speaker: " + speaker);
                    if (speaker == "乐奈")
                    {
                        // The registry explicitly accepts the narrative's short display name.
                        Assert.That(profile.characterId, Is.EqualTo("eri"), entry.lineKey);
                        Assert.That(profile.customerId, Is.EqualTo("eri"), entry.lineKey);
                        Assert.That(profile.speaker, Is.EqualTo("要乐奈"), entry.lineKey);
                    }
                    else
                        Assert.That(profile.speaker, Is.EqualTo(speaker), entry.lineKey + " must use the exact speaker");
                    if (!presenters.TryGetValue(profile, out var presenter))
                    {
                        Assert.That(profile.modelPrefab, Is.Not.Null, profile.characterId);
                        var root = UnityEngine.Object.Instantiate(profile.modelPrefab, host.transform);
                        root.SetActive(false);
                        presenter = root.AddComponent<CubismCharacterPresenter>();
                        presenters.Add(profile, presenter);
                        presenter.Bind(profile, root);
                    }

                    // Public mapping/capability queries do not require live EditMode SDK behaviour.
                    // Generated clip events and fade contents are verified by importer tests.
                    if (entry.HasGesture)
                    {
                        Assert.That(profile.TryGetMotion(entry.gestureTag, out var motion), Is.True,
                            entry.lineKey + " motion must belong to " + profile.characterId);
                        Assert.That(motion.clip, Is.Not.Null, entry.lineKey);
                        Assert.That(motion.fade, Is.Not.Null, entry.lineKey);
                        Assert.That(presenter.CanPlayMotion(entry.gestureTag), Is.True, entry.lineKey);
                    }
                    if (entry.HasExpression)
                    {
                        Assert.That(profile.TryGetExpression(entry.expressionTag, out var expression), Is.True,
                            entry.lineKey + " expression must belong to " + profile.characterId);
                        Assert.That(expression.expression, Is.Not.Null, entry.lineKey);
                        Assert.That(expression.expression.Parameters, Is.Not.Null, entry.lineKey);
                        Assert.That(presenter.CanPlayExpression(entry.expressionTag), Is.True, entry.lineKey);
                    }
                }
            }
            finally
            {
                // Release owned expression lists explicitly even when an inactive component never ran Awake.
                foreach (var presenter in presenters.Values) presenter.Bind(null, null);
                UnityEngine.Object.DestroyImmediate(host);
            }
        }

        [Test]
        public void Bootstrap_DeclaresSerializedNightCueTextAssets()
        {
            // This pins the serialization contract only. DayNightBootstrapTests.
            // LineCue_LoadsSidecarAndPlaysOnlyTheVisibleOriginalKey exercises Day 2 loading and
            // presenter dispatch separately; a field alone proves neither wiring nor playback.
            var field = typeof(Day1Bootstrap).GetField("nightCueJson",
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.That(field, Is.Not.Null, "bootstrap must expose the night cue serialization slot");
            Assert.That(field.FieldType, Is.EqualTo(typeof(TextAsset[])));
            Assert.That(field.IsDefined(typeof(SerializeField), false), Is.True,
                "nightCueJson must be a serialized TextAsset array");
        }

        /// <summary>
        /// The one judgement this suite makes: which backend declares this tag. Four labels, ASCII,
        /// so the same string can go into a report and into an assertion without translation.
        /// </summary>
        private static string Classify(
            IFengFrameTagIndex bake,
            CubismTagTable model3,
            string tag,
            bool isExpression)
        {
            var onFrame = isExpression ? bake.HasExpression(tag) : bake.HasMotion(tag);
            var onModel = model3 != null &&
                (isExpression ? model3.HasExpression(tag) : model3.HasMotion(tag));

            if (onFrame && onModel)
            {
                return "BOTH";
            }

            if (onFrame)
            {
                return "FRAME_ONLY";
            }

            return onModel ? "MODEL3_ONLY" : "NEITHER";
        }

        private string BuildLedger(Day1CueTable table)
        {
            var lines = new List<string>
            {
                "day " + table.Day + " cue coverage, read from " + table.AssetName,
                "Day 1 bake subset (not total vocabulary): " + BakeMotionTags.Length + " motions, " +
                    BakeExpressionTags.Length + " expressions",
                "model vocabulary: " + model3.MotionTagCount + " motions, " +
                    model3.ExpressionTagCount + " expressions",
                "BOTH measures bake membership and model declarations; Cubism arbitrary tag playback is unavailable"
            };

            // Entries enumerates every written row, including conditional branches hidden at runtime.
            foreach (var entry in table.Entries)
            {
                if (entry.HasGesture)
                {
                    lines.Add(entry.lineKey + " gesture " + entry.gestureTag + " " +
                        Classify(bake, model3, entry.gestureTag, false));
                }

                if (entry.HasExpression)
                {
                    lines.Add(entry.lineKey + " expression " + entry.expressionTag + " " +
                        Classify(bake, model3, entry.expressionTag, true));
                }
            }

            return string.Join("\n", lines.ToArray());
        }

        /// <summary>
        /// " gesture " / " expression " with both spaces is what only a per-tag line carries:
        /// the headers describe vocabulary and the declaration-only boundary without those tokens,
        /// so they cannot be counted as judgements about one tag. That distinction is why
        /// "one line per tag" is a claim about coverage rather than the file's total length.
        /// </summary>
        private static int LedgerLineCount(string ledger)
        {
            var count = 0;
            foreach (var line in ledger.Split('\n'))
            {
                if (line.Contains(" gesture ") || line.Contains(" expression "))
                {
                    count++;
                }
            }

            return count;
        }

        /// <summary>
        /// Evidence only, never a fact an assertion depends on: with DAY1_EVIDENCE_DIR unset the run
        /// is already mis-configured (see the batch's own rule) and the in-memory ledger above still
        /// carries the suite. Each caller supplies a separate filename for synthetic or real evidence.
        /// </summary>
        private static void WriteLedger(string ledger, string filename)
        {
            var root = Environment.GetEnvironmentVariable("DAY1_EVIDENCE_DIR");
            if (string.IsNullOrEmpty(root))
            {
                Debug.LogWarning("Day1CueCoverageTests: DAY1_EVIDENCE_DIR is not set, so the "
                    + "coverage ledger was not written.");
                return;
            }

            var dir = Path.Combine(root, "cue-coverage");
            Directory.CreateDirectory(dir);
            var path = Path.Combine(dir, filename);
            File.WriteAllText(path, ledger);
            Debug.Log("Day1CueCoverageTests wrote " + path);
        }

        private sealed class StubTagIndex : IFengFrameTagIndex
        {
            private readonly HashSet<string> motionTags;
            private readonly HashSet<string> expressionTags;

            public StubTagIndex(
                string[] motionTags = null,
                string[] expressionTags = null)
            {
                this.motionTags = new HashSet<string>(
                    motionTags ?? new string[0], StringComparer.Ordinal);
                this.expressionTags = new HashSet<string>(
                    expressionTags ?? new string[0], StringComparer.Ordinal);
            }

            public bool HasMotion(string tag)
            {
                return motionTags.Contains(tag);
            }

            public bool HasExpression(string tag)
            {
                return expressionTags.Contains(tag);
            }

            public string ResolveExpressionSlug(string tag)
            {
                return HasExpression(tag) ? "exp_" + tag : null;
            }

            public string BuildReport
            {
                get { return "<stub>"; }
            }
        }
    }
}
