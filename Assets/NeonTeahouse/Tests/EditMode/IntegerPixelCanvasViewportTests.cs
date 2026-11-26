using NeonTeahouse.UI.Production;
using NUnit.Framework;
using UnityEngine;

namespace NeonTeahouse.Tests
{
    public sealed class IntegerPixelCanvasViewportTests
    {
        private GameObject owner, cameraOwner;
        private IntegerPixelCanvas pixels;
        private Camera camera;
        private Rect originalCameraRect;

        [SetUp]
        public void SetUp()
        {
            owner = new GameObject("Integer viewport test", typeof(RectTransform), typeof(Canvas));
            owner.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var content = new GameObject("Content", typeof(RectTransform));
            content.transform.SetParent(owner.transform, false);
            cameraOwner = new GameObject("Explicit world camera", typeof(Camera));
            camera = cameraOwner.GetComponent<Camera>(); camera.orthographic = true;
            originalCameraRect = camera.rect = new Rect(.05f, .1f, .9f, .8f);
            pixels = owner.AddComponent<IntegerPixelCanvas>();
            pixels.contentRoot = (RectTransform)content.transform;
            pixels.unitsPerLogicalPixel = 3;
        }

        [TearDown]
        public void TearDown()
        {
            if (owner != null) Object.DestroyImmediate(owner);
            if (cameraOwner != null) Object.DestroyImmediate(cameraOwner);
        }

        [TestCase(1280, 720, 0, 0, 1280, 720, 2)]
        [TestCase(1366, 768, 43, 24, 1280, 720, 2)]
        [TestCase(1920, 1080, 0, 0, 1920, 1080, 3)]
        [TestCase(2560, 1080, 320, 0, 1920, 1080, 3)]
        [TestCase(3440, 1440, 440, 0, 2560, 1440, 4)]
        public void WindowSizesKeepTheFullLogicalComposition(int width, int height, int left, int bottom, int contentWidth, int contentHeight, int expectedScale)
        {
            var rect = IntegerPixelCanvas.CalculateContentPixels(width, height, new Vector2Int(640, 360), out var scale);
            Assert.That(rect, Is.EqualTo(new Rect(left, bottom, contentWidth, contentHeight)));
            Assert.That(scale, Is.EqualTo(expectedScale));
            Assert.That(rect.width / rect.height, Is.EqualTo(16f / 9f).Within(.0001));
        }

        [Test]
        public void WorldCameraUsesTheSameContentViewportAndRestoresItWhenDisabled()
        {
            pixels.worldCamera = camera; pixels.Refresh(true);
            var rect = pixels.ContentPixels;
            Assert.That(camera.rect.x, Is.EqualTo(rect.x / Screen.width).Within(.00001));
            Assert.That(camera.rect.y, Is.EqualTo(rect.y / Screen.height).Within(.00001));
            Assert.That(camera.rect.width, Is.EqualTo(rect.width / Screen.width).Within(.00001));
            Assert.That(camera.rect.height, Is.EqualTo(rect.height / Screen.height).Within(.00001));
            Assert.That(camera.aspect, Is.EqualTo(16f / 9f).Within(.001), "Background FitCamera must see the content aspect.");
            pixels.enabled = false;
            Assert.That(camera.rect, Is.EqualTo(originalCameraRect));
            Assert.That(pixels.LetterboxRoot.gameObject.activeSelf, Is.False);
        }

        [Test]
        public void UguiOnlyConfigurationDoesNotChangeAnUnassignedWorldCamera()
        {
            pixels.Refresh(true);
            Assert.That(pixels.worldCamera, Is.Null);
            Assert.That(camera.rect, Is.EqualTo(originalCameraRect));
        }

        [Test]
        public void AllFourBlackBordersAreOpaqueAndDoNotInterceptInput()
        {
            pixels.worldCamera = camera; pixels.Refresh(true);
            var root = pixels.LetterboxRoot;
            Assert.That(root, Is.Not.Null);
            var group = root.GetComponent<CanvasGroup>();
            Assert.That(group.blocksRaycasts, Is.False);
            Assert.That(group.interactable, Is.False);
            Assert.That(group.alpha, Is.EqualTo(1));
            var images = root.GetComponentsInChildren<UnityEngine.UI.Image>(true);
            Assert.That(images.Length, Is.EqualTo(4));
            foreach (var image in images)
            {
                Assert.That(image.color, Is.EqualTo(Color.black));
                Assert.That(image.raycastTarget, Is.False);
            }
        }
    }
}
