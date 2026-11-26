using NeonTeahouse.Content;
using NeonTeahouse.UI;
using NUnit.Framework;
using UnityEngine;

namespace NeonTeahouse.Tests
{
    public sealed class CharacterModelContractTests
    {
        [Test]
        public void CharacterConfigurationExists()
        {
            var type = typeof(CubismCharacterPresenter).Assembly.GetType(
                "NeonTeahouse.UI.CharacterModelProfile");
            Assert.That(type, Is.Not.Null, "CharacterModelProfile is missing");
            Assert.That(typeof(ScriptableObject).IsAssignableFrom(type), Is.True);
        }

        [Test]
        public void RegistryUsesExactSpeakerAndCustomerQueries()
        {
            var type = typeof(CubismCharacterPresenter).Assembly.GetType(
                "NeonTeahouse.UI.CharacterModelRegistry");
            Assert.That(type, Is.Not.Null, "CharacterModelRegistry is missing");
            Assert.That(type.GetMethod("FindSpeaker", new[] { typeof(string) }), Is.Not.Null);
            Assert.That(type.GetMethod("FindCustomer", new[] { typeof(string) }), Is.Not.Null);
        }

        [Test]
        public void ViewExposesOriginalDialogueLine()
        {
            var property = typeof(Day1View).GetProperty("CurrentDialogueLine");
            Assert.That(property, Is.Not.Null, "CurrentDialogueLine is missing");
            Assert.That(property.PropertyType, Is.EqualTo(typeof(DialogueLine)));
        }

        [Test]
        public void PresenterSeparatesMotionAndExpressionCapabilities()
        {
            Assert.That(typeof(CubismCharacterPresenter).GetMethod("CanPlayMotion"), Is.Not.Null);
            Assert.That(typeof(CubismCharacterPresenter).GetMethod("CanPlayExpression"), Is.Not.Null);
        }

        [Test]
        public void BootstrapExposesTheConfiguredCharacterStage()
        {
            var property = typeof(Day1Bootstrap).GetProperty("CharacterStage");
            Assert.That(property, Is.Not.Null, "Bootstrap must expose its configured character stage.");
            Assert.That(property.PropertyType, Is.EqualTo(typeof(CharacterStagePresenter)));
        }

        [Test]
        public void StageCanSuspendItsOwnedPlayback()
        {
            var type = typeof(CubismCharacterPresenter).Assembly.GetType(
                "NeonTeahouse.UI.CharacterStagePresenter");
            Assert.That(type, Is.Not.Null, "CharacterStagePresenter is missing");
            Assert.That(type.GetMethod("Suspend"), Is.Not.Null);
        }
    }
}
