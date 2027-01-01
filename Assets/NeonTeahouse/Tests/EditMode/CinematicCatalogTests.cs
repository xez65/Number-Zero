using System.IO;
using System.Linq;
using NeonTeahouse.Content;
using NeonTeahouse.Editor;
using NeonTeahouse.Flow;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace NeonTeahouse.Tests
{
    public sealed class CinematicCatalogTests
    {
        private CinematicCatalog media;
        private FourDayNarrativeContent narrative;
        [SetUp] public void Setup()
        {
            media = Object.Instantiate(AssetDatabase.LoadAssetAtPath<CinematicCatalog>(CinematicCatalogInstaller.CatalogPath));
            narrative = FourDayNarrativeContent.Load(File.ReadAllText("Assets/NeonTeahouse/Data/four-day-narrative.json"));
        }
        [TearDown] public void Cleanup() { if (media != null) Object.DestroyImmediate(media); }

        [Test] public void ShippedBindingsAreValidAndPartOfTheSceneCatalog()
        {
            Assert.That(media.Validate(narrative), Is.Empty);
            Assert.That(media.cues.Length, Is.EqualTo(38));
            Assert.That(media.voices.Length, Is.EqualTo(225));
            Assert.That(media.voices.All(v => v != null && v.audio != null), Is.True, "All 225 bound voice cues must carry an AudioClip.");
            var pages = AssetDatabase.LoadAssetAtPath<UI.PageArtCatalog>(PageArtInstaller.CatalogPath);
            Assert.That(pages.cinematics, Is.Not.Null);
            Assert.That(AssetDatabase.GetAssetPath(pages.cinematics), Is.EqualTo(CinematicCatalogInstaller.CatalogPath));
        }

        [TestCase("A")] [TestCase("B")] [TestCase("C")]
        public void MemoryGradesSelectOnlyTheirOwnVariant(string grade)
        {
            foreach (var prefix in new[] { "cg-01-", "cg-02-", "film-02-", "film-03-", "cg-04-" })
            {
                var cue = media.cues.Single(x => x.id == prefix + grade);
                var day = int.Parse(cue.sequenceId.Substring(3, 1));
                var content = Day1ContentLoader.Load(File.ReadAllText("Assets/NeonTeahouse/Data/day" + day + ".json"), DayContentShape.ForDay(day));
                narrative.Attach(content, day);
                var state = new Day1Snapshot { day = day, phase = Day1Phase.Narrative, grade = grade,
                    narrativeCursor = new NarrativeCursor { sequenceId = cue.sequenceId, nodeId = cue.startNodeId } };
                Assert.That(media.Find(content, state)?.id, Is.EqualTo(cue.id));
                state.grade = grade == "A" ? "C" : "A";
                Assert.That(cue.Matches(content, state), Is.False);
            }
        }

        [TestCase("rescued")] [TestCase("missing")]
        public void TomoriIllustrationUsesTheRecordedOutcome(string outcome)
        {
            var cue = media.cues.Single(x => x.id == "cg-05-" + outcome);
            var content = Day1ContentLoader.Load(File.ReadAllText("Assets/NeonTeahouse/Data/day4.json"), DayContentShape.ForDay(4));
            narrative.Attach(content, 4);
            var state = new Day1Snapshot { day = 4, phase = Day1Phase.Narrative, tomoriOutcome = outcome,
                narrativeCursor = new NarrativeCursor { sequenceId = cue.sequenceId, nodeId = cue.startNodeId } };
            Assert.That(media.Find(content, state)?.id, Is.EqualTo(cue.id));
            state.tomoriOutcome = outcome == "rescued" ? "missing" : "rescued";
            Assert.That(cue.Matches(content, state), Is.False);
        }

        [Test] public void ChangedTextAndWrongContentRevisionRefuseBindings()
        {
            media.voices[0].expectedText = "过期配音";
            Assert.That(media.Validate(narrative).Any(x => x.Contains("voice text")), Is.True);
            media.narrativeRevision = "wrong";
            Assert.That(media.Validate(narrative).Any(x => x.Contains("revision")), Is.True);
        }

        [Test] public void UnknownRangesDuplicateIdsAndOverlapsAreRejected()
        {
            var first = media.cues[0]; first.endNodeId = "absent";
            Assert.That(media.Validate(narrative).Any(x => x.Contains("range")), Is.True);
            first.endNodeId = first.startNodeId;
            media.cues[1] = new CinematicCue { id = "overlap", sequenceId = first.sequenceId, startNodeId = first.startNodeId, endNodeId = first.endNodeId };
            Assert.That(media.Validate(narrative).Any(x => x.Contains("overlaps")), Is.True);
            media.cues[1].id = first.id;
            Assert.That(media.Validate(narrative).Any(x => x.Contains("duplicate")), Is.True);
        }

        [Test] public void AChoiceCannotBeCoveredByAMovieOrIllustrationRange()
        {
            var seq = narrative.sequences.First(x => x.nodes.Any(n => n.kind == "choice"));
            var choice = seq.nodes.First(x => x.kind == "choice");
            media.cues[0] = new CinematicCue { id = "choice-test", sequenceId = seq.id, startNodeId = choice.id, endNodeId = choice.id };
            Assert.That(media.Validate(narrative).Any(x => x.Contains("choice")), Is.True);
        }

        [TestCase("kept", "cg-ending-old-aroma")]
        [TestCase("waiting", "cg-ending-old-aroma")]
        public void LetterSelectionAndJsonRestoreChooseTheCorrectProductionImage(string flag, string imageName)
        {
            var state = new Day1Snapshot(); state.flags.letter_status = flag;
            state = JsonUtility.FromJson<Day1Snapshot>(JsonUtility.ToJson(state));
            var cue = media.cues.Single(x => x.id == "cg-ending-old-aroma");
            Assert.That(cue.ResolveIllustration(state)?.name, Is.EqualTo(imageName));
        }

        [Test] public void ProductionImagesCoverAllStaticCuesAndCorrectRescueTiming()
        {
            Assert.That(media.cues.Count(x => x.id.StartsWith("cg-") && x.illustration != null), Is.EqualTo(19));
            Assert.That(media.cues.Sum(x => x.illustrationVariants?.Count(v => v.illustration != null) ?? 0), Is.EqualTo(0));
            var rescue = media.cues.Single(x => x.id == "cg-05-rescued");
            Assert.That(rescue.transitionBeforeDialogue, Is.True);
            Assert.That(rescue.startNodeId, Is.EqualTo(rescue.endNodeId));
            Assert.That(narrative.Find(rescue.sequenceId).nodes.Single(x => x.id == rescue.startNodeId).text, Does.StartWith("到接应处"));
            foreach (var cue in media.cues.Where(x => x.illustration != null))
            {
                var path = AssetDatabase.GetAssetPath(cue.illustration);
                var isPixelBackground = path.StartsWith("Assets/NeonTeahouse/Resources/NarrativeBackgrounds/", System.StringComparison.Ordinal);
                Assert.That(cue.illustration.rect.size, Is.EqualTo(isPixelBackground ? new Vector2(640, 360) : new Vector2(1920, 1080)), cue.id);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                if (isPixelBackground) Assert.That(importer.filterMode, Is.EqualTo(FilterMode.Point), cue.id);
                Assert.That(importer.mipmapEnabled, Is.False);
                Assert.That(importer.textureCompression, Is.EqualTo(TextureImporterCompression.Uncompressed));
            }
        }

        [Test] public void InvalidOrAmbiguousIllustrationConditionsAreRejected()
        {
            var cue = media.cues[0];
            cue.illustrationVariants = new[] { new CinematicIllustrationVariant { flag = "unknown", equals = "kept" } };
            Assert.That(media.Validate(narrative).Any(x => x.Contains("invalid illustration condition")), Is.True);
            cue.illustrationVariants = new[] {
                new CinematicIllustrationVariant { flag = "letter_status", equals = "kept" },
                new CinematicIllustrationVariant { flag = "letter_status", equals = "kept" }
            };
            Assert.That(media.Validate(narrative).Any(x => x.Contains("ambiguous")), Is.True);
            cue.illustrationVariants = System.Array.Empty<CinematicIllustrationVariant>();
            cue.transitionBeforeDialogue = true;
            Assert.That(media.Validate(narrative).Any(x => x.Contains("still transition")), Is.True);
        }
    }
}
