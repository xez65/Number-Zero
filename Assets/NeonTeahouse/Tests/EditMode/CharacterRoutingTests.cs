using System;
using Live2D.Cubism.Framework.Expression;
using NeonTeahouse.Content;
using NeonTeahouse.Flow;
using NeonTeahouse.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace NeonTeahouse.Tests
{
    public sealed class CharacterRoutingTests
    {
        [Test]
        public void ViewExposesTheExactVisibleConditionalLineAndClearsItForReady()
        {
            var canvas = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            try
            {
                var view = Day1View.Create(canvas.transform);
                var content = Day1ContentLoader.Load(TestFiles.Read("Assets/NeonTeahouse/Data/day2.json"), DayContentShape.ForDay(2));
                var snapshot = new Day1Snapshot { day = 2, phase = Day1Phase.Intro };
                snapshot.flags.Set("day1_preservation", "consent");
                view.Render(snapshot, content);
                var property = typeof(Day1View).GetProperty("CurrentDialogueLine");
                Assert.That(property, Is.Not.Null, "CurrentDialogueLine is missing");
                var line = (DialogueLine)property.GetValue(view);
                Assert.That(line.speaker, Is.EqualTo(content.supportingBeatLines[1].speaker));
                Assert.That(line.text, Is.EqualTo(content.supportingBeatLines[1].text));
                Assert.That(view.DialogueText.text, Is.EqualTo(line.speaker + "\n" + line.text));
                Assert.That(view.CurrentDialogueLineKey, Is.EqualTo("2.supportingBeat.1"));
                snapshot.openingLineIndex = 2;
                view.Render(snapshot, content);
                Assert.That(property.GetValue(view), Is.SameAs(content.introLines[0]));
                Assert.That(view.CurrentDialogueLineKey, Is.EqualTo("2.intro.0"));
                snapshot.phase = Day1Phase.Ready;
                view.Render(snapshot, content);
                Assert.That(property.GetValue(view), Is.Null);
            }
            finally { UnityEngine.Object.DestroyImmediate(canvas); }
        }

        [Test]
        public void StageShowsOneCustomerForReadyAndTwoCharactersForDialogue()
        {
            var type = typeof(CubismCharacterPresenter).Assembly.GetType("NeonTeahouse.UI.CharacterStagePresenter");
            Assert.That(type, Is.Not.Null, "CharacterStagePresenter is missing");
            var canvas = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var host = new GameObject("Character stage");
            var registry = ScriptableObject.CreateInstance<CharacterModelRegistry>();
            var taki = ScriptableObject.CreateInstance<CharacterModelProfile>();
            var eri = ScriptableObject.CreateInstance<CharacterModelProfile>();
            var texture = new Texture2D(2, 2);
            var sprite = Sprite.Create(texture, new Rect(0, 0, 2, 2), Vector2.zero);
            try
            {
                taki.characterId = "taki"; taki.speaker = "椎名立希"; taki.fallbackSprite = sprite;
                eri.characterId = "eri"; eri.speaker = "绘里"; eri.customerId = "eri"; eri.fallbackSprite = sprite;
                registry.characters = new[] { taki, eri };
                var stage = host.AddComponent(type);
                type.GetMethod("Configure").Invoke(stage, new object[] { registry });
                var view = Day1View.Create(canvas.transform);
                view.CloseMenu();
                Assert.That(view.MenuVisible, Is.False);
                var content = Day1ContentLoader.Load(TestFiles.Read("Assets/NeonTeahouse/Data/day2.json"), DayContentShape.ForDay(2));
                var snapshot = new Day1Snapshot { day = 2, phase = Day1Phase.Ready };
                snapshot.settings = new Day1Settings { presenterMode = PresenterMode.StaticOnly };
                view.Render(snapshot, content);
                var refresh = type.GetMethod("Refresh");
                refresh.Invoke(stage, new object[] { snapshot, content, view, null, false });
                var visible = type.GetProperty("VisibleCharacterIds");
                Assert.That(visible.GetValue(stage), Is.EquivalentTo(new[] { "eri" }));
                snapshot.phase = Day1Phase.Intro;
                view.Render(snapshot, content);
                refresh.Invoke(stage, new object[] { snapshot, content, view, null, false });
                Assert.That(visible.GetValue(stage), Is.EquivalentTo(new[] { "taki", "eri" }));
                type.GetMethod("Suspend").Invoke(stage, null);
                Assert.That(visible.GetValue(stage), Is.Empty);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(host);
                UnityEngine.Object.DestroyImmediate(canvas);
                UnityEngine.Object.DestroyImmediate(registry);
                UnityEngine.Object.DestroyImmediate(taki);
                UnityEngine.Object.DestroyImmediate(eri);
                UnityEngine.Object.DestroyImmediate(sprite);
                UnityEngine.Object.DestroyImmediate(texture);
            }
        }

        [Test]
        public void MappedExpressionDoesNotAdvertiseSupportWithoutAReadyModel()
        {
            var root = new GameObject("Uninitialized model");
            root.SetActive(false);
            var profile = ScriptableObject.CreateInstance<CharacterModelProfile>();
            var expression = ScriptableObject.CreateInstance<CubismExpressionData>();
            try
            {
                expression.Parameters = Array.Empty<CubismExpressionData.SerializableExpressionParameter>();
                profile.expressions = new[] { new CharacterExpressionBinding { tag = "smile", expression = expression } };
                root.AddComponent<CubismExpressionController>();
                var presenter = root.AddComponent<CubismCharacterPresenter>();
                presenter.Bind(profile, root);
                Assert.That(presenter.CanPlayExpression("smile"), Is.True);
                Assert.That(presenter.IsReady, Is.False);
                Assert.That(presenter.CanServe("smile"), Is.False);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
                UnityEngine.Object.DestroyImmediate(profile);
                UnityEngine.Object.DestroyImmediate(expression);
            }
        }
    }
}
