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
    public sealed class FormalTeaArtPlayModeTests
    {
        private static readonly string[] Ids = { "white", "longjing", "oolong", "black" };
        private GameObject canvas;
        private Day1View view;
        private Day1Content content;
        private PageArtCatalog largeCatalog;
        private Day1Snapshot state;
        private TeaPreparationSession preparation;

        [UnitySetUp] public IEnumerator SetUp()
        {
            canvas = new GameObject("Formal tea art test", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvas.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920,1080);
            view = Day1View.Create(canvas.transform); view.CloseMenu();
            var original = AssetDatabase.LoadAssetAtPath<PageArtCatalog>(ProductionCatalogPath);
            Assert.That(original, Is.Not.Null);
            largeCatalog = Object.Instantiate(original);
            largeCatalog.entries = original.entries.Select(x => new PageArtCatalog.Entry { page=x.page, name=x.name, sprite=x.sprite }).ToArray();
            foreach (var id in Ids)
            {
                var large = Resources.Load<Sprite>("UI/Production/TeaArt/base-" + id);
                Assert.That(large, Is.Not.Null); Assert.That(large.texture.width, Is.EqualTo(64));
                largeCatalog.entries.Single(x => x.page == "operating" && x.name == "base-" + id).sprite = large;
            }
            largeCatalog.InvalidateLookup(); view.ConfigurePageArt(largeCatalog);
            content = Day1ContentLoader.Load(File.ReadAllText("Assets/NeonTeahouse/Data/day1.json"));
            preparation = new TeaPreparationSession(TeaCatalog.Load(File.ReadAllText("Assets/NeonTeahouse/Data/tea.json")));
            state = new Day1Snapshot { phase=Day1Phase.Brewing, observed=true, conversationResolved=true, teaPreparation=preparation.Capture() };
            yield return Settle();
        }
        private const string ProductionCatalogPath = "Assets/NeonTeahouse/PageArt/PageArtCatalog.asset";

        [UnityTearDown] public IEnumerator TearDown()
        {
            Object.Destroy(canvas); Object.Destroy(largeCatalog); yield return null;
        }

        [UnityTest] public IEnumerator RenderKeepsAuthoredNativeLeafSpritesDespiteLargeCatalog() => VerifyFormal(false);
        [UnityTest] public IEnumerator RenderReplacesOldLargeLeafSpritesWithNativeResources() => VerifyFormal(true);

        private IEnumerator VerifyFormal(bool startWithLargeIcons)
        {
            var prefab = Resources.Load<FormalServicePage>(FormalServicePage.ResourcePath);
            Assert.That(prefab, Is.Not.Null);
            var page = Object.Instantiate(prefab, view.transform, false);
            var native = Ids.Select(id => Resources.Load<Sprite>("UI/Production/TeaArt/base-" + id + "-small")).ToArray();
            for (var i=0; i<Ids.Length; i++)
            {
                Assert.That(native[i], Is.Not.Null);
                page.leafIcons[i].sprite = startWithLargeIcons ? largeCatalog.Find("operating", "base-" + Ids[i]) : native[i];
                if (startWithLargeIcons) page.leafIcons[i].overrideSprite = page.leafIcons[i].sprite;
            }
            view.Render(state, content); yield return Settle();
            Assert.That(view.FormalServiceActive, Is.True);
            for (var i=0; i<Ids.Length; i++) AssertNative(page.leafIcons[i], native[i]);
            var accepted = 0;
            view.CommandRequested += command => {
                if (command.Type != Day1CommandType.PrepareTea || command.TeaAction != "base") return;
                Assert.That(preparation.PlaceBase(command.ChoiceId), Is.True);
                accepted++; state.teaPreparation=preparation.Capture(); view.Render(state,content);
            };
            for (var i=0; i<Ids.Length; i++)
            {
                var point = RectTransformUtility.WorldToScreenPoint(null, view.PreparationCup.TransformPoint(view.PreparationCup.rect.center));
                Assert.That(view.DropTeaIntoCup("base", Ids[i], point), Is.True);
                yield return Settle();
                Assert.That(accepted, Is.EqualTo(i+1));
                AssertNative(page.leafIcons[i],native[i]); AssertNative(page.leavesInCup,native[i]);
                Assert.That(page.leavesInCup.sprite, Is.SameAs(page.leafIcons[i].sprite));
            }
            Assert.That(preparation.PourWater(), Is.True); state.teaPreparation=preparation.Capture();
            view.Render(state,content); yield return Settle(); AssertNative(page.leavesInCup,native[3]);
        }

        [UnityTest] public IEnumerator UninstalledLegacyViewStillUsesItsOwnCatalogForTheLeafAndCup()
        {
            preparation.PlaceBase("white"); state.teaPreparation=preparation.Capture();
            view.Render(state,content); yield return Settle();
            Assert.That(view.FormalServiceActive, Is.False);
            Assert.That(view.GetComponentInChildren<FormalServicePage>(true), Is.Null);
            var cup = view.TeaWorkspacePanel.GetComponentsInChildren<Image>(true).Single(x => x.name == "LeavesInCup");
            var leaf = view.TeaWorkspacePanel.GetComponentsInChildren<Button>(true).Single(x => x.name == "TeaLeaf:white").transform.Find("Ingredient").GetComponent<Image>();
            Assert.That(cup.sprite, Is.SameAs(largeCatalog.Find("operating","base-white")));
            Assert.That(leaf.sprite, Is.SameAs(cup.sprite)); Assert.That(cup.sprite.texture.width, Is.EqualTo(64));
        }

        private static void AssertNative(Image image, Sprite expected)
        {
            Assert.That(image.sprite, Is.SameAs(expected)); Assert.That(image.overrideSprite, Is.SameAs(expected));
            Assert.That(image.sprite.texture.width, Is.EqualTo(16)); Assert.That(image.sprite.texture.height, Is.EqualTo(16));
            Assert.That(image.sprite.rect.size, Is.EqualTo(new Vector2(16,16)));
        }
        private IEnumerator Settle()
        {
            for (var i=0;i<90 && view!=null && view.ScreenTransitionBlocked;i++) yield return null;
            yield return null; Assert.That(view.ScreenTransitionBlocked, Is.False);
        }
    }
}
#endif
