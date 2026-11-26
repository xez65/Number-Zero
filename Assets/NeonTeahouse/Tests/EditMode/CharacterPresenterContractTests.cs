using System.Collections.Generic;
using NeonTeahouse.UI;
using NUnit.Framework;

namespace NeonTeahouse.Tests
{
    public sealed class CharacterPresenterContractTests
    {
        [Test]
        public void UnavailablePrimary_RoutesAllCallsToFallback()
        {
            var primary = new FakePresenter { Ready = false };
            var fallback = new FakePresenter { Ready = true };
            var router = new CharacterPresenterRouter(primary, fallback);

            router.Show();
            router.PlayIdle();
            router.PlayGesture(CharacterGesture.Pressure);
            router.SetExpression(CharacterExpression.Relieved);
            router.SetSpeaking(true);
            router.StopAndReset();

            Assert.That(primary.Calls, Is.EqualTo(new[] { "Hide" }));
            Assert.That(fallback.Calls, Is.EqualTo(new[]
            {
                "Show", "PlayIdle", "PlayGesture:Pressure",
                "SetExpression:Relieved", "SetSpeaking:True", "StopAndReset"
            }));
        }

        [Test]
        public void AvailablePrimary_ReceivesAllCalls_AndFallbackStaysHidden()
        {
            var primary = new FakePresenter { Ready = true };
            var fallback = new FakePresenter { Ready = true };
            var router = new CharacterPresenterRouter(primary, fallback);

            router.Show();
            router.PlayIdle();
            router.PlayGesture(CharacterGesture.Listen);
            router.SetExpression(CharacterExpression.Concerned);
            router.SetSpeaking(false);
            router.StopAndReset();

            Assert.That(primary.Calls, Is.EqualTo(new[]
            {
                "Show", "PlayIdle", "PlayGesture:Listen",
                "SetExpression:Concerned", "SetSpeaking:False", "StopAndReset"
            }));
            Assert.That(fallback.Calls, Is.EqualTo(new[] { "Hide" }));
        }

        [Test]
        public void RouterReportsPrimaryReadiness()
        {
            Assert.That(
                new CharacterPresenterRouter(
                    new FakePresenter { Ready = false },
                    new FakePresenter()).IsReady,
                Is.False);
            Assert.That(
                new CharacterPresenterRouter(
                    new FakePresenter { Ready = true },
                    new FakePresenter()).IsReady,
                Is.True);
        }

        private sealed class FakePresenter : ICharacterPresenter
        {
            public bool Ready { get; set; } = true;

            public List<string> Calls { get; } = new List<string>();

            public bool IsReady => Ready;

            public void Show()
            {
                Calls.Add("Show");
            }

            public void Hide()
            {
                Calls.Add("Hide");
            }

            public void PlayIdle()
            {
                Calls.Add("PlayIdle");
            }

            public void PlayGesture(CharacterGesture gesture)
            {
                Calls.Add("PlayGesture:" + gesture);
            }

            public void SetExpression(CharacterExpression expression)
            {
                Calls.Add("SetExpression:" + expression);
            }

            public void SetSpeaking(bool speaking)
            {
                Calls.Add("SetSpeaking:" + speaking);
            }

            public void StopAndReset()
            {
                Calls.Add("StopAndReset");
            }
        }
    }
}