#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Linq;
using NeonTeahouse.Content;
using NeonTeahouse.Flow;
using NeonTeahouse.Tea;
using NeonTeahouse.UI;
using NeonTeahouse.UI.Production;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace NeonTeahouse.Tests
{
    public sealed class TeaGuidancePresentationPlayModeTests
    {
        private GameObject canvas;
        [UnityTearDown] public IEnumerator TearDown() { if (canvas != null) Object.Destroy(canvas); yield return null; }

        [UnityTest] public IEnumerator RepeatedRenderKeepsNativeTabHeightPlainReturnAndReadableInstructionLines()
        {
            canvas = new GameObject("Tea guidance style test", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
            canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var view = Day1View.Create(canvas.transform); view.CloseMenu();
            var prefab = Resources.Load<TeaGuidancePanel>("UI/Production/TeaGuidancePanel"); Assert.That(prefab, Is.Not.Null);
            var info = view.transform.Find("InfoPanel"); var originalReturn = info.Find("CloseButton").GetComponent<Button>();
            var guide = Object.Instantiate(prefab, info, false);
            var stale = Resources.Load<Sprite>("UI/Production/TeaArt/base-white"); Assert.That(stale, Is.Not.Null);
            foreach (var button in guide.tabs.Concat(new[] { originalReturn }))
            {
                GuiButtonMotion.Attach(button);
                if (button.GetComponent<Day1FocusRing>() == null) button.gameObject.AddComponent<Day1FocusRing>();
                var outline = button.GetComponent<Outline>(); if (outline != null) outline.enabled = true;
                button.transition = Selectable.Transition.SpriteSwap; button.GetComponent<Image>().overrideSprite = stale;
            }
            view.ConfigurePageArt(AssetDatabase.LoadAssetAtPath<PageArtCatalog>("Assets/NeonTeahouse/PageArt/PageArtCatalog.asset"));
            view.ConfigureTeaGuidance(TeaCatalog.Load(File.ReadAllText("Assets/NeonTeahouse/Data/tea.json")));
            var content = Day1ContentLoader.Load(File.ReadAllText("Assets/NeonTeahouse/Data/day1.json"));
            var state = new Day1Snapshot { phase=Day1Phase.Brewing, observed=true, conversationResolved=true,
                teaPreparation=new TeaPreparationData { version=1, temperature=80, addonId="osmanthus", animationSeconds=4 } };
            view.Render(state,content); view.OpenTeaGuidance();
            for (var i=0;i<3;i++)
            {
                view.ApplyImportedPageArt(); view.Render(state,content);
                for (var frame=0;frame<90 && view.ScreenTransitionBlocked;frame++) yield return null;
                yield return null; Canvas.ForceUpdateCanvases();
                var viewport = Bounds(guide.scroll.viewport);
                foreach (var button in guide.tabs.Concat(new[] { originalReturn }))
                {
                    Assert.That(((RectTransform)button.transform).rect.height, Is.EqualTo(button==originalReturn?24:28).Within(.01f));
                    Assert.That(button.transition, Is.EqualTo(Selectable.Transition.ColorTint));
                    Assert.That(button.GetComponent<Image>().sprite, Is.Null); Assert.That(button.GetComponent<Image>().overrideSprite, Is.Null);
                    Assert.That(button.GetComponent<Image>().color, Is.EqualTo(Color.white));
                    Assert.That(button.colors.normalColor, Is.EqualTo(guide.theme.ink));
                    Assert.That(button.GetComponents<GuiButtonMotion>().All(x=>!x.enabled), Is.True);
                    Assert.That(button.GetComponents<Day1FocusRing>().All(x=>!x.enabled), Is.True);
                    Assert.That(button.GetComponentsInChildren<Outline>(true).All(x=>!x.enabled), Is.True);
                    Assert.That(button.GetComponentInChildren<Text>(true).fontSize, Is.EqualTo(12));
                    Assert.That(Bounds((RectTransform)button.transform).yMin, Is.GreaterThan(viewport.yMax));
                    Assert.That(button.GetComponentsInChildren<FormalPixelBorder>(true).Length, Is.EqualTo(1));
                }
            }
            Assert.That(originalReturn.transform.parent, Is.SameAs(guide.closeSlot));
            Assert.That(guide.body.fontSize, Is.EqualTo(12));
            Assert.That(guide.body.text, Does.Contain("30—90").And.Contain("注水前可以换料或清空").And.Contain("回车不会出汤"));
            var settings = guide.body.GetGenerationSettings(new Vector2(guide.body.rectTransform.rect.width,1000));
            var generator = new TextGenerator();
            foreach (var line in guide.body.text.Split('\n').Where(x=>!string.IsNullOrWhiteSpace(x)))
            {
                generator.Populate(line,settings);
                Assert.That(generator.lineCount, Is.EqualTo(1), "Explicit instruction line should not wrap an isolated number or punctuation: "+line);
            }
            Assert.That(guide.scroll.content.rect.height, Is.GreaterThan(guide.scroll.viewport.rect.height));
            guide.scroll.verticalNormalizedPosition=0; yield return null;
            Assert.That(guide.scroll.verticalNormalizedPosition, Is.EqualTo(0).Within(.01f));
        }
        private static Rect Bounds(RectTransform rect)
        { var p=new Vector3[4];rect.GetWorldCorners(p);return Rect.MinMaxRect(p.Min(x=>x.x),p.Min(x=>x.y),p.Max(x=>x.x),p.Max(x=>x.y)); }
    }
}
#endif
