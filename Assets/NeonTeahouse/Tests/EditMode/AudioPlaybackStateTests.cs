using System.Collections.Generic;
using NeonTeahouse.Audio;
using NeonTeahouse.Flow;
using NeonTeahouse.Content;
using NUnit.Framework;

namespace NeonTeahouse.Tests
{
    public sealed class AudioPlaybackStateTests
    {
        [Test]
        public void SameContextAndMenusDoNotRestartMusic()
        {
            var starts = new List<string>(); var fade = new MusicCrossfadeState((slot, id) => starts.Add(id), slot => { });
            fade.Seed("warm", true);
            for (var i = 0; i < 30; i++) { fade.Request("warm", 1); fade.Tick(.1f); }
            Assert.That(starts, Is.Empty); Assert.That(fade.GainAt(0), Is.EqualTo(1));
            fade.Request("memory", 1); fade.Tick(.5f);
            Assert.That(fade.GainAt(0), Is.EqualTo(.5f).Within(.001)); Assert.That(fade.GainAt(1), Is.EqualTo(.5f).Within(.001));
            fade.Tick(.5f); Assert.That(fade.TargetId, Is.EqualTo("memory")); Assert.That(starts, Is.EqualTo(new[] { "memory" }));
        }
        [Test]
        public void InterruptedCrossfadeKeepsGainsContinuousAndOnlyLatestRequestSurvives()
        {
            var starts = new List<string>(); var stopped = new List<int>();
            var fade = new MusicCrossfadeState((slot, id) => starts.Add(id), slot => stopped.Add(slot)); fade.Seed("warm", true);
            fade.Request("memory", 1); fade.Tick(.25f); var a = fade.GainAt(0); var b = fade.GainAt(1);
            fade.Request("fire", 1); fade.Request("aftermath", 1);
            Assert.That(fade.GainAt(0), Is.EqualTo(a)); Assert.That(fade.GainAt(1), Is.EqualTo(b));
            fade.Tick(.18f); fade.Tick(1);
            Assert.That(fade.TargetId, Is.EqualTo("aftermath")); Assert.That(starts, Is.EqualTo(new[] { "memory", "aftermath" }));
            Assert.That(fade.IsFading, Is.False); Assert.That(fade.GainAt(0) + fade.GainAt(1), Is.EqualTo(1).Within(.001));
        }
        [Test]
        public void SfxBudgetBoundsSameCueAndTotalVoicesAndRecoversAfterPlayback()
        {
            var budget = new SfxVoiceBudget(4);
            Assert.That(budget.TryReserve("cup", 0, 1, 2, .09, out _), Is.True);
            Assert.That(budget.TryReserve("cup", .05, 1, 2, .09, out _), Is.False);
            Assert.That(budget.TryReserve("cup", .1, 1, 2, .09, out _), Is.True);
            Assert.That(budget.TryReserve("cup", .2, 1, 2, .09, out _), Is.False);
            Assert.That(budget.TryReserve("paper", .2, 1, 2, 0, out _), Is.True);
            Assert.That(budget.TryReserve("door", .2, 1, 2, 0, out _), Is.True);
            Assert.That(budget.TryReserve("phone", .2, 1, 2, 0, out _), Is.False);
            Assert.That(budget.TryReserve("cup", 1.3, 1, 2, .09, out _), Is.True);
        }
        [Test]
        public void VoiceAndMovieDuckingRestoreAfterStopSkipOrReset()
        {
            var duck = new AudioDuckingState(); duck.SetVoice(true); duck.Tick(.2f);
            Assert.That(duck.MusicDb, Is.EqualTo(-10));
            duck.SetMovie(true); duck.Tick(.2f); Assert.That(duck.MusicDb, Is.EqualTo(-18));
            duck.SetMovie(false); duck.Tick(.5f); Assert.That(duck.MusicDb, Is.EqualTo(-10));
            duck.Reset(); duck.Tick(1); Assert.That(duck.MusicDb, Is.Zero); Assert.That(duck.AmbienceDb, Is.Zero);
        }
        [Test]
        public void RejectedTeaAndAnimationTicksDoNotProduceActionSounds()
        {
            Assert.That(AudioContextPolicy.AcceptedCommandCue(Day1Command.PrepareTea("pour"), false), Is.Null);
            Assert.That(AudioContextPolicy.AcceptedCommandCue(Day1Command.PrepareTea("tick", value: .1f), true), Is.Null);
            Assert.That(AudioContextPolicy.AcceptedCommandCue(Day1Command.PrepareTea("temperature", value: 80), true), Is.Null);
            Assert.That(AudioContextPolicy.AcceptedCommandCue(Day1Command.PrepareTea("pour"), true), Is.EqualTo("sfx.pour-water"));
            Assert.That(AudioContextPolicy.AcceptedCommandCue(Day1Command.PrepareTea("serve"), true), Is.EqualTo("sfx.cup-set"));
        }
        [TestCase("epilogue.fire", "002", "partner", "music.fire", "ambience.room")]
        [TestCase("epilogue.fire", "001", "partner", "music.fire", "ambience.rain")]
        [TestCase("epilogue.fire", "007", "partner", "music.fire", "ambience.room")]
        [TestCase("epilogue.fire", "008", "partner", "music.fire", "ambience.fire")]
        [TestCase("epilogue.partner", "001", "partner", "music.fire", "ambience.room")]
        [TestCase("epilogue.partner", "005", "partner", "music.fire", "ambience.room")]
        [TestCase("epilogue.partner", "006", "partner", "music.fire", "ambience.cooling-tunnel")]
        [TestCase("epilogue.partner", "021", "partner", "music.fire", "ambience.cooling-tunnel")]
        [TestCase("epilogue.partner", "022", "partner", "music.aftermath", "ambience.rain")]
        [TestCase("epilogue.partner", "024", "partner", "music.aftermath", "ambience.room")]
        [TestCase("epilogue.sheltered", "001", "sheltered", "music.fire", "ambience.room")]
        [TestCase("epilogue.sheltered", "002", "sheltered", "music.fire", "ambience.rain")]
        [TestCase("epilogue.sheltered", "004", "sheltered", "music.fire", "ambience.rain")]
        [TestCase("epilogue.sheltered", "005", "sheltered", "music.fire", "ambience.cooling-tunnel")]
        [TestCase("epilogue.sheltered", "017", "sheltered", "music.fire", "ambience.cooling-tunnel")]
        [TestCase("epilogue.sheltered", "018", "sheltered", "music.fire", "ambience.rain")]
        [TestCase("epilogue.sheltered", "019", "sheltered", "music.aftermath-sheltered", "ambience.rain")]
        [TestCase("epilogue.sheltered", "022", "sheltered", "music.aftermath-sheltered", "ambience.room")]
        [TestCase("epilogue.fox", "003", "fox", "music.fire", "ambience.room")]
        [TestCase("epilogue.fox", "004", "fox", "music.fire", "ambience.rain")]
        [TestCase("epilogue.fox", "005", "fox", "music.fire", "ambience.cooling-tunnel")]
        [TestCase("epilogue.fox", "014", "fox", "music.fire", "ambience.cooling-tunnel")]
        [TestCase("epilogue.fox", "017", "fox", "music.fire", "ambience.cooling-tunnel")]
        [TestCase("epilogue.fox", "018", "fox", "music.aftermath-fox", "ambience.rain")]
        [TestCase("epilogue.fox", "021", "fox", "music.aftermath-fox", "ambience.room")]
        [TestCase("epilogue.ashes", "001", "ashes", "music.fire", "ambience.room")]
        [TestCase("epilogue.ashes", "002", "ashes", "music.fire", "ambience.rain")]
        [TestCase("epilogue.ashes", "004", "ashes", "music.fire", "ambience.rain")]
        [TestCase("epilogue.ashes", "005", "ashes", "music.fire", "ambience.cooling-tunnel")]
        [TestCase("epilogue.ashes", "006", "ashes", "music.fire", "ambience.cooling-tunnel")]
        [TestCase("epilogue.ashes", "007", "ashes", "music.fire", "ambience.fire")]
        [TestCase("epilogue.ashes", "011", "ashes", "music.fire", "ambience.fire")]
        [TestCase("epilogue.ashes", "012", "ashes", "music.aftermath-ashes", "ambience.cooling-tunnel")]
        [TestCase("epilogue.ashes", "019", "ashes", "music.aftermath-ashes", "ambience.cooling-tunnel")]
        [TestCase("epilogue.ashes", "020", "ashes", "music.aftermath-ashes", "ambience.room")]
        public void MusicFollowsTheCrisisButFireAmbienceStaysAtTheActualFireLocation(
            string sequence, string nodeSuffix, string outcome, string music, string ambience)
        {
            var content = Day1ContentLoader.Load(TestFiles.Read("Assets/NeonTeahouse/Data/day4.json"), DayContentShape.ForDay(4));
            FourDayNarrativeContent.Load(TestFiles.Read("Assets/NeonTeahouse/Data/four-day-narrative.json")).Attach(content, 4);
            var state = new Day1Snapshot { day = 4, phase = Day1Phase.Narrative, finaleFlowVersion = 3, tomoriOutcome = outcome,
                narrativeCursor = new NarrativeCursor { sequenceId = sequence, nodeId = sequence + "." + nodeSuffix } };
            Assert.That(NarrativeSequencePlayer.Current(content, state), Is.Not.Null);
            var cue = AudioContextPolicy.Select(content, state);
            Assert.That(cue.Music, Is.EqualTo(music)); Assert.That(cue.Ambience, Is.EqualTo(ambience));
        }

        [TestCase("ca8055f8b505.1")]
        [TestCase("b3e0e3c27db4.1")]
        public void AuthoredRainyEscortMemoriesKeepRainInsteadOfTeahouseAmbience(string nodeSuffix)
        {
            var content = Day1ContentLoader.Load(TestFiles.Read("Assets/NeonTeahouse/Data/day2.json"), DayContentShape.ForDay(2));
            FourDayNarrativeContent.Load(TestFiles.Read("Assets/NeonTeahouse/Data/four-day-narrative.json")).Attach(content, 2);
            var state = new Day1Snapshot { day = 2, phase = Day1Phase.Narrative, grade = "A",
                narrativeCursor = new NarrativeCursor { sequenceId = "day2.post-tea", nodeId = "day2.post-tea." + nodeSuffix } };
            Assert.That(NarrativeSequencePlayer.Current(content, state), Is.Not.Null);
            var cue = AudioContextPolicy.Select(content, state);
            Assert.That(cue.Music, Is.EqualTo("music.memory"));
            Assert.That(cue.Ambience, Is.EqualTo("ambience.rain"));
        }

        [Test]
        public void EpilogueAftermathDoesNotTurnFoxIntoADeathCue()
        {
            Assert.That(AudioContextPolicy.Aftermath("fox"), Is.EqualTo("music.aftermath-fox"));
            Assert.That(AudioContextPolicy.Aftermath("ashes"), Is.EqualTo("music.aftermath-ashes"));
            Assert.That(AudioContextPolicy.Aftermath("sheltered"), Is.EqualTo("music.aftermath-sheltered"));
            Assert.That(AudioContextPolicy.Aftermath("partner"), Is.EqualTo("music.aftermath"));
        }

        [Test]
        public void TitleScreenBrewingDay2MistAndEndingSelectDedicatedTracks()
        {
            var day1State = new Day1Snapshot { day = 1, phase = Day1Phase.Conversation };
            var titleCue = AudioContextPolicy.Select(null, day1State, menuVisible: true);
            Assert.That(titleCue.Music, Is.EqualTo("music.title"));
            Assert.That(titleCue.Ambience, Is.EqualTo("ambience.rain"));

            foreach (var day in new[] { 1, 2, 3, 4 })
            {
                var brewing = AudioContextPolicy.Select(null, new Day1Snapshot { day = day, phase = Day1Phase.Brewing });
                Assert.That(brewing.Music, Is.EqualTo("music.brewing"));
                Assert.That(brewing.Ambience, Is.EqualTo("ambience.room"));
            }

            var day1InGame = AudioContextPolicy.Select(null, day1State);
            Assert.That(day1InGame.Music, Is.EqualTo("music.warm"));

            var day2InGame = AudioContextPolicy.Select(null, new Day1Snapshot { day = 2, phase = Day1Phase.Conversation });
            Assert.That(day2InGame.Music, Is.EqualTo("music.day2-mist"));
            Assert.That(day2InGame.Ambience, Is.EqualTo("ambience.room"));

            var day4Content = Day1ContentLoader.Load(TestFiles.Read("Assets/NeonTeahouse/Data/day4.json"), DayContentShape.ForDay(4));
            FourDayNarrativeContent.Load(TestFiles.Read("Assets/NeonTeahouse/Data/four-day-narrative.json")).Attach(day4Content, 4);
            foreach (var seq in new[] { "ending.keep-light", "ending.old-aroma", "ending.quiet-light" })
            {
                var nodeId = day4Content.narrative.Find(seq).nodes[0].id;
                var endCue = AudioContextPolicy.Select(day4Content, new Day1Snapshot
                {
                    day = 4,
                    phase = Day1Phase.Narrative,
                    finaleFlowVersion = 3,
                    tomoriOutcome = "partner",
                    narrativeCursor = new NarrativeCursor { sequenceId = seq, nodeId = nodeId }
                });
                Assert.That(endCue.Music, Is.EqualTo("music.ending"));
                Assert.That(endCue.Ambience, Is.EqualTo("ambience.room"));
            }

            var completeCue = AudioContextPolicy.Select(day4Content, new Day1Snapshot { day = 4, phase = Day1Phase.CampaignComplete, tomoriOutcome = "partner" });
            Assert.That(completeCue.Music, Is.EqualTo("music.ending"));
            Assert.That(completeCue.Ambience, Is.EqualTo("ambience.room"));
        }
    }
}
