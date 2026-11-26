using System.Collections.Generic;
using NeonTeahouse.Reconstruction;
using NUnit.Framework;

namespace NeonTeahouse.Tests
{
    public sealed class ReconstructionFrameworkTests
    {
        [Test]
        public void VideoLayout_ContainsAllObservedRegionsAtReferenceResolution()
        {
            var layout = ReconstructionReferenceLayout.CreateVideoLayout();
            Assert.That(layout.referenceWidth, Is.EqualTo(1920f));
            Assert.That(layout.referenceHeight, Is.EqualTo(1080f));
            Assert.That(layout.regions, Has.Count.EqualTo(9));
            ReconstructionRectSpec recipe;
            Assert.That(ReconstructionReferenceLayout.TryGet(layout, ReconstructionRegion.RecipeBook, out recipe), Is.True);
            Assert.That(recipe.width, Is.EqualTo(985f));
        }

        [Test]
        public void BusinessFlow_UsesBedroomPhoneBarMixDeliverySequence()
        {
            var flow = new ReconstructionBusinessFlow(new ReconstructionRecipe[0]);
            Assert.That(flow.TryEnter(ReconstructionPhase.Phone), Is.True);
            Assert.That(flow.TryEnter(ReconstructionPhase.Bar), Is.False);
            Assert.That(flow.TryEnter(ReconstructionPhase.Bedroom), Is.True);
            Assert.That(flow.TryEnter(ReconstructionPhase.Bar), Is.True);
            Assert.That(flow.TryEnter(ReconstructionPhase.Mixing), Is.True);
            Assert.That(flow.AddIngredient(ReconstructionIngredient.Adelhyde, 1), Is.True);
            Assert.That(flow.CompleteMix(), Is.True);
            Assert.That(flow.Phase, Is.EqualTo(ReconstructionPhase.Delivery));
        }

        [Test]
        public void RecipeMatch_RequiresIngredientsIceAndAging()
        {
            var recipe = new ReconstructionRecipe { id = "fringe-weaver", displayName = "Fringe Weaver", adelhyde = 1, karmotrine = 9, requiresAging = true };
            var order = new ReconstructionOrder { aged = true };
            order.Add(ReconstructionIngredient.Adelhyde);
            order.Add(ReconstructionIngredient.Karmotrine, 9);
            Assert.That(recipe.Matches(order), Is.True);
            order.ice = true;
            Assert.That(recipe.Matches(order), Is.False);
        }

        [Test]
        public void BusinessFlow_StopsAddingAfterTwentyUnits()
        {
            var flow = new ReconstructionBusinessFlow(new ReconstructionRecipe[0]);
            Assert.That(flow.TryEnter(ReconstructionPhase.Bar), Is.True);
            Assert.That(flow.TryEnter(ReconstructionPhase.Mixing), Is.True);
            for (var i = 0; i < 20; i++) Assert.That(flow.AddIngredient(ReconstructionIngredient.Adelhyde), Is.True);
            Assert.That(flow.AddIngredient(ReconstructionIngredient.Adelhyde), Is.False);
            Assert.That(flow.Order.TotalUnits, Is.EqualTo(20));
        }

        [Test]
        public void BusinessFlow_ClampsOneBulkAddToTheTwentyUnitLimit()
        {
            var flow = new ReconstructionBusinessFlow(new ReconstructionRecipe[0]);
            Assert.That(flow.TryEnter(ReconstructionPhase.Bar), Is.True);
            Assert.That(flow.TryEnter(ReconstructionPhase.Mixing), Is.True);
            Assert.That(flow.AddIngredient(ReconstructionIngredient.Adelhyde, 25), Is.True);
            Assert.That(flow.Order.TotalUnits, Is.EqualTo(20));
            Assert.That(flow.AddIngredient(ReconstructionIngredient.Adelhyde), Is.False);
        }

        [Test]
        public void PhoneState_OpensAppsSelectsEntryAndBacktracks()
        {
            var phone = new ReconstructionPhoneState();
            phone.SetEntries(new[] { new ReconstructionPhoneEntry { id = "m1", title = "Message", body = "Hello" } });
            phone.Open();
            phone.OpenApp(ReconstructionPhoneApp.Messages);
            Assert.That(phone.Select(0), Is.True);
            Assert.That(phone.SelectedIndex, Is.EqualTo(0));
            phone.Back();
            Assert.That(phone.SelectedIndex, Is.EqualTo(-1));
            phone.Back();
            Assert.That(phone.App, Is.EqualTo(ReconstructionPhoneApp.Home));
            phone.Close();
            Assert.That(phone.IsOpen, Is.False);
        }

        [Test]
        public void MusicSelection_UsesStableCueIds()
        {
            var cue = new ReconstructionMusicCue { id = "bar" };
            var cues = new List<ReconstructionMusicCue> { cue };
            Assert.That(ReconstructionMusicSelection.Find(cues, "bar"), Is.SameAs(cue));
            Assert.That(ReconstructionMusicSelection.Find(cues, "missing"), Is.Null);
        }

        [Test]
        public void MusicTimeline_ContainsMeasuredTransitionCandidates()
        {
            var candidates = ReconstructionMusicTimeline.CreateVideoCandidates();
            Assert.That(candidates.Count, Is.EqualTo(17));
            Assert.That(ReconstructionMusicTimeline.Nearest(151f).timeSeconds, Is.EqualTo(153f));
        }
    }
}
