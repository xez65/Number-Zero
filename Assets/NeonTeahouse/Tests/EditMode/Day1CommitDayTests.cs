using System.IO;
using NeonTeahouse.Content;
using NeonTeahouse.Flow;
using NeonTeahouse.Save;
using NeonTeahouse.Tea;
using NUnit.Framework;

namespace NeonTeahouse.Tests
{
    /// <summary>
    /// The night-ending command (spec 3.2). Nothing on Day 1 can reach it - the 经营 row is not
    /// built without a gate - so these cases drive the flow directly, which is also the only
    /// honest way to state what this batch delivers: the mechanism exists, the play does not
    /// reach it yet.
    /// </summary>
    public sealed class Day1CommitDayTests
    {
        // The slot the round-trip leg writes into. Built the same way Day1SaveSlotsTests builds
        // its own (a fresh random name under Path.GetTempPath(), made in SetUp and deleted in
        // TearDown) rather than through Application.persistentDataPath: a case that commits a
        // night has to leave the developer's real campaign file alone, and a temp slot is the
        // only place where "the file is on disk" is a claim the case can make and then take back.
        private string directory;

        [SetUp]
        public void SetUp()
        {
            directory = Path.Combine(Path.GetTempPath(), "commit-day-" + Path.GetRandomFileName());
            Directory.CreateDirectory(directory);
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(directory))
            {
                Directory.Delete(directory, true);
            }
        }

        private static Day1Content ContentWithGate()
        {
            var content = Day1ContentLoader.Load(
                TestFiles.Read("Assets/NeonTeahouse/Data/day1.json"));
            content.gate = new GateContent
            {
                title = "第二夜",
                description = "d",
                next = "经营"
            };
            return content;
        }

        private static Day1Flow PlayedToSliceEnd(out Day1Content content)
        {
            content = ContentWithGate();
            var flow = new Day1Flow(content, Day1Fixtures.CreateCatalog());
            PlayToJournal(flow);
            return flow;
        }

        // PlayToJournal / PlayJournalAndCommit are named on Day1Fixtures in the plan's block but
        // do not exist on disk (Day1Fixtures has CreateBackroomFlow / CreateCompleteDay, and both
        // build and return a fresh flow from the canonical content). Neither can drive the flow
        // these cases build through ContentWithGate, nor re-walk a single flow across a night
        // boundary, which is exactly what TheFourthNight needs. Plan :3936 authorises filling the
        // gap in PlayToBrew's own style (Feedback -> 继续 -> 送客走完 -> OpenBackroom), so they
        // live here as private helpers that advance a caller-supplied flow rather than as public
        // members of the shared fixture. PlayToJournal brews day1.json's ideal cup (white +
        // osmanthus at 80/45) so the committed night carries grade "A"; the fixture's GradeA is a
        // honey cup that does not hit the ideal and grades B/C (Day1Fixtures.cs:145-163), so it
        // cannot be reused for a case that asserts the letter.
        private static void PlayToJournal(Day1Flow flow)
        {
            // Idempotent on purpose: TheFourthNight parks the flow in the backroom through
            // PlayedToSliceEnd and then re-walks the same flow once per night, so the first
            // re-entry is already where the journal is written and must not be walked again.
            if (flow.Snapshot.Phase == Day1Phase.Backroom)
            {
                return;
            }

            Day1Fixtures.PlayToBrew(flow, new TeaSelection("white", "osmanthus", 80, 45));
            Assert.That(
                flow.Dispatch(Day1Command.ContinueFeedback()).Accepted,
                Is.True,
                "the walk to the journal could not leave feedback");
            Day1Fixtures.AdvanceUntilRejected(flow, () => Day1Command.AdvanceDeparture());
            Assert.That(
                flow.Dispatch(Day1Command.OpenBackroom()).Accepted,
                Is.True,
                "the walk to the journal could not reach the backroom");
            Assert.That(
                flow.Snapshot.Phase,
                Is.EqualTo(Day1Phase.Backroom),
                "the walk left the flow out of the backroom");
        }

        private static void PlayJournalAndCommit(Day1Flow flow)
        {
            PlayToJournal(flow);
            Assert.That(
                flow.Dispatch(Day1Command.SaveJournal("一句")).Accepted,
                Is.True,
                "the journal would not save on the way to a commit");
            Assert.That(
                flow.Dispatch(Day1Command.CommitDayAndAdvance()).Accepted,
                Is.True,
                "the night would not commit");
        }

        [Test]
        public void BeforeTheJournalIsWritten_ItRefuses_TheWebSaysTheSameThing()
        {
            var content = ContentWithGate();
            var flow = new Day1Flow(content, Day1Fixtures.CreateCatalog());
            Day1Fixtures.PlayToBrew(flow, Day1Fixtures.GradeA);
            flow.Dispatch(Day1Command.ContinueFeedback());
            Day1Fixtures.AdvanceUntilRejected(flow, () => Day1Command.AdvanceDeparture());
            flow.Dispatch(Day1Command.OpenBackroom());

            // The guard this case exercises is an ||, and both of its limbs render the same string,
            // so the walk's endpoint has to be pinned or "the journal is not written yet" is not a
            // claim this case can make - OpenBackroom's result is dropped above. Which limb fires
            // here is also not the journal one: SaveJournal raises journalSaved and SliceComplete
            // in the same breath (Day1Flow.cs:473-475), so no walk can stand at the slice end with
            // the journal still unwritten, and the phase limb refuses first.
            Assert.That(
                flow.Snapshot.Phase,
                Is.EqualTo(Day1Phase.Backroom),
                "the walk stopped short of the backroom, so this refusal is not about the journal");
            Assert.That(
                flow.Snapshot.JournalSaved,
                Is.False,
                "the journal is already written, so the premise this case is named for is gone");

            var result = flow.Dispatch(Day1Command.CommitDayAndAdvance());

            Assert.That(
                result.Accepted,
                Is.False,
                "main_extended.js:1120-1123 refuses until hasDayJournal()");
            // The expected string is the flow's own existing default wording, the same one
            // TheFourthNight asserts further down, i.e. what Reject(null) renders to. Reading the
            // message is what makes this case discriminating: without the handler the command
            // would fall through to Dispatch's default branch and refuse with a different string.
            Assert.That(
                result.Message,
                Is.EqualTo("当前操作不被允许。"),
                "refused by the handler entry guard, not by the unknown-command default branch");
            Assert.That(flow.Snapshot.Day, Is.EqualTo(1));
        }

        [Test]
        public void CommittedNight_CarriesGradeJournalTitleAndRecipeAndTheSaveBecomesACampaign()
        {
            var flow = PlayedToSliceEnd(out var content);
            Assert.That(
                flow.Dispatch(Day1Command.SaveJournal("灯下写完的那一句")).Accepted,
                Is.True);

            Assert.That(flow.Dispatch(Day1Command.CommitDayAndAdvance()).Accepted, Is.True);

            var snapshot = flow.Snapshot;
            Assert.That(snapshot.Day, Is.EqualTo(2));
            Assert.That(snapshot.CampaignSchema, Is.EqualTo(1));
            Assert.That(snapshot.CompletedNights.Count, Is.EqualTo(1));
            var night = snapshot.CompletedNights[0];
            Assert.That(night.Day, Is.EqualTo(1));
            Assert.That(night.Grade, Is.EqualTo("A"));
            Assert.That(night.JournalText, Is.EqualTo("灯下写完的那一句"));
            Assert.That(night.Title, Is.EqualTo("第一夜 · 慈恩寺的异稿"));
            Assert.That(night.UnlockedRecipe, Is.EqualTo("osmanthus_white"));

            // The leg the case name has been promising since it was written. Everything above is
            // a read of the object the flow is still holding, which cannot tell a campaign file
            // from a flow that merely means to make one: it says the night was committed, not
            // that the disk agrees. So the snapshot goes through the same three-argument store
            // the boot builds, over the fixture's temp slot, and comes back off the file into a
            // rebuilt flow. What this asserts is the far side of that round trip.
            var legacy = Path.Combine(directory, Day1SaveSlots.LegacyFileName);
            var campaign = Path.Combine(directory, Day1SaveSlots.CampaignFileName);
            var store = new JsonDay1SaveStore(legacy, content.saveSchemaVersion, campaign);

            store.Save(snapshot);

            Assert.That(File.Exists(campaign), Is.True,
                "the case is named for the save becoming a campaign, and no campaign slot "
                + "appeared");
            Day1Snapshot restored;
            string loadError;
            Assert.That(
                store.TryLoad(out restored, out loadError),
                Is.True,
                "the campaign save this case just wrote refused to load: " + loadError);

            var replayed = new Day1Flow(content, Day1Fixtures.CreateCatalog(), restored).Snapshot;
            Assert.That(
                replayed.Day,
                Is.EqualTo(2),
                "the night survived in memory but not on disk, so the second night would not "
                + "resume from a save");
            Assert.That(
                replayed.CompletedNights.Count,
                Is.EqualTo(1),
                "the finished night did not come back off the file, so the recap and the "
                + "four-night card would have nothing to show");
            Assert.That(
                replayed.CampaignSchema,
                Is.EqualTo(1),
                "the bytes on disk do not carry the campaign marker, so a later build could not "
                + "tell this file from a single-night save");

            // And the campaign slot read back as itself. The store above was handed the legacy
            // path, so TryLoad answered for that file: everything above pins the primary slot.
            // A second store in its two-argument form - path *is* the campaign file - is the only
            // way to ask whether the copy leg's bytes load, rather than merely exist.
            var campaignStore = new JsonDay1SaveStore(campaign, content.saveSchemaVersion);
            Day1Snapshot campaignRestored;
            string campaignLoadError;
            Assert.That(
                campaignStore.TryLoad(out campaignRestored, out campaignLoadError),
                Is.True,
                "the campaign slot appeared but refuses to load on its own: " + campaignLoadError);
            Assert.That(
                campaignRestored.Day,
                Is.EqualTo(2),
                "the campaign copy does not carry the night the flow moved on to, so it is not "
                + "the file a second night could resume from");
            Assert.That(
                campaignRestored.CompletedNights.Count,
                Is.EqualTo(1),
                "the campaign copy loaded without the finished night, so the copy leg wrote "
                + "bytes that disagree with the primary slot");
            Assert.That(
                campaignRestored.CampaignSchema,
                Is.EqualTo(1),
                "the campaign copy loaded without the campaign marker, so nothing downstream "
                + "could tell it apart from a single-night save");
        }

        [Test]
        public void TheNewNight_ResetsTheDayInternalStateAndNothingElse()
        {
            var flow = PlayedToSliceEnd(out var content);
            flow.Dispatch(Day1Command.SaveJournal("一句"));
            var beforeCommit = flow.Snapshot;

            flow.Dispatch(Day1Command.CommitDayAndAdvance());

            var after = flow.Snapshot;
            Assert.That(after.Phase, Is.EqualTo(Day1Phase.Intro));
            Assert.That(after.OpeningLineIndex, Is.EqualTo(0));
            Assert.That(after.DepartureLineIndex, Is.EqualTo(0));
            Assert.That(after.ConversationLineIndex, Is.EqualTo(0));
            Assert.That(after.Observed, Is.False);
            Assert.That(after.ConversationResolved, Is.False);
            Assert.That(after.Brewed, Is.False);
            Assert.That(after.JournalSaved, Is.False);
            Assert.That(after.JournalText, Is.Null);
            Assert.That(after.Grade, Is.Null);
            Assert.That(after.TodayRecipe, Is.Null);

            // The tea selection is four members, not one, so the reset is read one by one.
            // A deviation worth naming: the web's resetDayInteraction puts a default cup back
            // in those slots (oolong/honey/80/60, main_extended.js:412-415) while ours clears
            // them (Day1Flow.cs:552-555), so a new night starts unselected, not pre-brewed.
            // Each slot gets a beforeCommit pin: on a flow that never selected anything the
            // far-side reads would pass for free. Only the Feedback render draws them
            // (Day1View.cs:3451-3456, :3467-3468, gated by phase == Feedback at :3441), the
            // next brew overwrites them (Day1Flow.cs:359-362), and a miss shows on no surface
            // today - though the save path carries them and two other suites read them back.
            Assert.That(
                beforeCommit.SelectedBaseId,
                Is.EqualTo("white"),
                "setup: the walk to the journal must have selected a base");
            Assert.That(
                beforeCommit.SelectedAddonId,
                Is.EqualTo("osmanthus"),
                "setup: the walk to the journal must have selected an addon");
            Assert.That(
                beforeCommit.Temperature,
                Is.EqualTo(80),
                "setup: the walk to the journal must have set the temperature dial");
            Assert.That(
                beforeCommit.SteepSeconds,
                Is.EqualTo(45),
                "setup: the walk to the journal must have set the steep dial");
            Assert.That(
                after.SelectedBaseId,
                Is.Null,
                "the base survived the boundary; ResetNightInteraction:552 should have cleared it");
            Assert.That(
                after.SelectedAddonId,
                Is.Null,
                "the addon survived the boundary; ResetNightInteraction:553 should "
                + "have cleared it");
            Assert.That(
                after.Temperature,
                Is.EqualTo(0),
                "the temperature survived the boundary; ResetNightInteraction:554 should have "
                + "cleared it");
            Assert.That(
                after.SteepSeconds,
                Is.EqualTo(0),
                "the steep seconds survived the boundary; ResetNightInteraction:555 should have "
                + "cleared it");
            Assert.That(after.ConversationChoiceId, Is.Null);

            // The four initial stats come from the content's own customer, which is spec 3.2's
            // reset rule read the only way this batch can read it: Day 1's initial is 18/82/58,
            // so the reset is observable without a Day 2 file.
            var initial = content.customer.initial;
            Assert.That(after.Trust, Is.EqualTo(initial.trust));
            Assert.That(after.Stress, Is.EqualTo(initial.stress));
            Assert.That(after.Nostalgia, Is.EqualTo(initial.nostalgia));

            // Carried, not reset: the flags, the unlocked facts, and what the player understands.
            Assert.That(
                after.Flags.Get("day1_preservation"),
                Is.EqualTo(beforeCommit.Flags.Get("day1_preservation")));
            Assert.That(after.facts.Count, Is.EqualTo(beforeCommit.facts.Count));
            Assert.That(after.Understanding, Is.EqualTo(beforeCommit.Understanding));
            Assert.That(after.MemoryProgress, Is.EqualTo(beforeCommit.MemoryProgress));
            Assert.That(after.Settings.SameAs(beforeCommit.Settings), Is.True);

            // The night is not merely reset, it is playable. AdvanceOpening's guard recomputes
            // the opening length through DayLineSequences, which drops the prologue once day > 1
            // (DayLineSequences.cs:44-47), so the second night's opening is a different sequence
            // and this is the only place that proves its door still opens. The read goes back
            // through flow.Snapshot because that property hands out a clone (Day1Flow.cs:78): the
            // `after` above is frozen at the commit and cannot see this dispatch.
            Assert.That(
                flow.Dispatch(Day1Command.AdvanceOpening()).Accepted,
                Is.True,
                "the second night's opening refused to advance across the night boundary");
            Assert.That(
                flow.Snapshot.OpeningLineIndex,
                Is.EqualTo(1),
                "the advance was accepted but the index did not move, so the guard and the counter "
                + "disagree about the second night's opening");
        }

        [Test]
        public void CommittedTwice_AddsNothing_AndTheFourthNightRefuses()
        {
            var flow = PlayedToSliceEnd(out _);
            flow.Dispatch(Day1Command.SaveJournal("一句"));
            Assert.That(flow.Dispatch(Day1Command.CommitDayAndAdvance()).Accepted, Is.True);

            // The second click would land on Intro, where SaveJournal refuses, so the guard that
            // matters is the phase one - and it must refuse, not quietly re-record night 2.
            Assert.That(
                flow.Dispatch(Day1Command.CommitDayAndAdvance()).Accepted,
                Is.False);
            Assert.That(flow.Snapshot.CompletedNights.Count, Is.EqualTo(1));
            Assert.That(flow.Snapshot.Day, Is.EqualTo(2));
        }

        [Test]
        public void TheFourthNight_HasNoNext_TheReviewCardOwnsTheExit()
        {
            var flow = PlayedToSliceEnd(out var content);
            for (var night = 1; night <= 3; night++)
            {
                PlayJournalAndCommit(flow);
                Assert.That(flow.Snapshot.Day, Is.EqualTo(night + 1));
            }

            PlayToJournal(flow);
            // The pin deferred item 3 names: without it the case only proves a refusal happened,
            // and the refusal it would be proving could just as well be the journal one. The
            // argument stays the existing 第四夜 literal - a new Chinese string here would move
            // the 585-codepoint glyph pin for wording no player sees.
            var journal = flow.Dispatch(Day1Command.SaveJournal("第四夜"));
            Assert.That(
                journal.Accepted,
                Is.True,
                "the fourth night's journal would not save, so the refusal below is not the "
                + "no-next-night one this case is named for");
            var result = flow.Dispatch(Day1Command.CommitDayAndAdvance());

            // spec 3.4: Day 4's 经营 row is replaced by the four-night review card, so there is
            // nothing to advance to. Reject with the flow's own default wording rather than a new
            // sentence - a new Chinese literal here would move the 585 pin for a message no
            // player can currently see.
            Assert.That(result.Accepted, Is.False);
            Assert.That(result.Message, Is.EqualTo("当前操作不被允许。"));
            Assert.That(flow.Snapshot.Day, Is.EqualTo(4));
            Assert.That(flow.Snapshot.CompletedNights.Count, Is.EqualTo(3));
        }

        [Test]
        public void TheAliasFieldTracksTheContainerAcrossTheNightBoundary()
        {
            var flow = PlayedToSliceEnd(out _);
            flow.Dispatch(Day1Command.SaveJournal("一句"));
            Assert.That(flow.Snapshot.PreservationFlag, Is.EqualTo("variants"));

            var commit = flow.Dispatch(Day1Command.CommitDayAndAdvance());
            Assert.That(
                commit.Accepted,
                Is.True,
                "without a real overnight commit there is no night boundary to cross here");

            Assert.That(
                flow.Snapshot.Flags.Get("day1_preservation"),
                Is.EqualTo("variants"),
                "the flag survived but its alias did not: D3/D6 read the alias");
            // The alias read-port is re-pointed at the container after ResetNightInteraction
            // (Day1Flow.cs:525, plan :4050's ruling). Nothing else in this case reads the alias on
            // the far side of the boundary, so this is the assertion that goes red if that line
            // rolls back to the plan's draft of clearing it.
            Assert.That(
                flow.Snapshot.PreservationFlag,
                Is.EqualTo("variants"),
                "the alias must follow its container across the night boundary");
        }
    }
}
