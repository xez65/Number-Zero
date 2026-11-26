using System.Collections.Generic;
using NeonTeahouse.Content;
using NeonTeahouse.Flow;
using NeonTeahouse.UI;
using NUnit.Framework;
using UnityEngine;

namespace NeonTeahouse.Tests
{
    public sealed class DialogueReadHistoryTests
    {
        private DialogueReadHistory history;
        private Day1Content content;
        private Day1Snapshot state;
        private CinematicCatalog media;
        [SetUp] public void SetUp()
        {
            history = new DialogueReadHistory();
            content = new Day1Content { narrative = new FourDayNarrativeContent { sequences = new[] {
                new NarrativeSequence { id = "day1.opening", nodes = new[] {
                    new NarrativeNode {id="first",kind="line"}, new NarrativeNode{id="second",kind="line"}, new NarrativeNode{id="after",kind="line"} } }
            } } };
            state = new Day1Snapshot { campaignId = "campaign-a", readNarrativeNodes = new List<string> {"first", "second", "after"} };
            media = ScriptableObject.CreateInstance<CinematicCatalog>();
            media.cues = new[] { new CinematicCue {id="prologue",sequenceId="day1.opening",startNodeId="first",endNodeId="second",boundaryMode="replace"} };
        }
        [TearDown] public void TearDown() { Object.DestroyImmediate(media); }

        [Test] public void ImportsExistingCommittedReadsWithoutMutatingTheSnapshot()
        {
            history.Import(state, content, media);
            Assert.That(history.Contains("first"), Is.True);
            Assert.That(history.Contains("future"), Is.False);
            Assert.That(state.readNarrativeNodes, Is.EqualTo(new[]{"first","second","after"}));
        }

        [Test] public void SkippedReplacementProseIsNotTreatedAsActuallyRead()
        {
            state.skippedCinematics.Add("prologue");
            history.Import(state, content, media);
            Assert.That(history.Contains("first"), Is.False);
            Assert.That(history.Contains("second"), Is.False);
            Assert.That(history.Contains("after"), Is.True);
        }

        [Test] public void LateMediaCatalogRemovesEarlierUnprovenImports()
        {
            history.Import(state, content, media);
            state.skippedCinematics.Add("prologue");
            history.Import(state, content, media);
            Assert.That(history.Contains("first"), Is.False);
        }

        [Test] public void MissingSkippedMovieMetadataDoesNotUnlockPrologue()
        {
            state.skippedCinematics.Add("removed-prologue-id");
            history.Import(state, content, null);
            Assert.That(history.Contains("first"), Is.False);
            Assert.That(history.Contains("after"), Is.False);
        }

        [Test] public void ActualTextReadingCanSupersedeTheConservativeMovieExclusion()
        {
            state.skippedCinematics.Add("prologue");
            history.Import(state, content, media);
            history.ObserveComplete(state.CampaignId, "first");
            history.Import(state, content, media);
            Assert.That(history.Contains("first"), Is.True);
            Assert.That(history.Contains("second"), Is.False);
        }

        [Test] public void SameCampaignRollbackKeepsPreviouslyReadTextButAnotherCampaignDoesNot()
        {
            history.Import(state, content, media);
            var earlier = new Day1Snapshot {campaignId=state.CampaignId};
            history.Import(earlier, content, media);
            Assert.That(history.Contains("first"), Is.True);
            earlier.campaignId="campaign-b";
            history.Import(earlier, content, media);
            Assert.That(history.Contains("first"), Is.False);
            history.ObserveComplete("campaign-a", "first");
            Assert.That(history.Contains("first"), Is.False);
        }

        [Test] public void MissingCampaignIdentityFailsClosed()
        {
            state.campaignId=null;
            history.Import(state, content, media);
            history.ObserveComplete(null,"first");
            Assert.That(history.Contains("first"), Is.False);
        }
    }
}
