using System;
using System.IO;
using NeonTeahouse.Editor;
using NUnit.Framework;
using UnityEngine;

namespace NeonTeahouse.Tests
{
    public sealed class TeaArtMigrationTests
    {
        [TestCase(0, 1)] [TestCase(.5f, .5f)] [TestCase(1, 0)]
        public void LeafResizePreservesManualCenterAnchorsScaleAndRotation(float pivotX, float pivotY)
        {
            var parent = new GameObject("Authored tea layout", typeof(RectTransform));
            var child = new GameObject("Authored leaf", typeof(RectTransform)); child.transform.SetParent(parent.transform, false);
            try
            {
                var rect = (RectTransform)child.transform;
                rect.pivot = new Vector2(pivotX, pivotY); rect.anchorMin = rect.anchorMax = new Vector2(.2f, .8f);
                rect.sizeDelta = new Vector2(18, 16); rect.anchoredPosition = new Vector2(43, -21);
                rect.localScale = new Vector3(1.25f, 1.5f, 1); rect.localRotation = Quaternion.Euler(0, 0, 12);
                var center = rect.TransformPoint(rect.rect.center); var anchors = rect.anchorMin;
                var scale = rect.localScale; var rotation = rect.localRotation;
                ProductionTeaArtImporter.ResizeLeafPreservingCenter(rect);
                Assert.That(Vector3.Distance(center, rect.TransformPoint(rect.rect.center)), Is.LessThan(.001f));
                Assert.That(rect.rect.size, Is.EqualTo(new Vector2(16, 16)));
                Assert.That(rect.anchorMin, Is.EqualTo(anchors)); Assert.That(rect.anchorMax, Is.EqualTo(anchors));
                Assert.That(rect.pivot, Is.EqualTo(new Vector2(pivotX, pivotY)));
                Assert.That(rect.localScale, Is.EqualTo(scale)); Assert.That(rect.localRotation, Is.EqualTo(rotation));
                var stable = rect.anchoredPosition3D;
                ProductionTeaArtImporter.ResizeLeafPreservingCenter(rect);
                Assert.That(Vector3.Distance(stable, rect.anchoredPosition3D), Is.LessThan(.001f));
            }
            finally { UnityEngine.Object.DestroyImmediate(parent); }
        }

        [TestCase("../outside.png")]
        [TestCase("sprites/../../outside.png")]
        [TestCase("C:/outside.png")]
        public void MigrationRejectsPathsOutsideTheReviewedDirectory(string relative)
        {
            var root = Path.Combine(Path.GetFullPath("."), "Work", "ReleaseReadiness20261113", "tea-art");
            Assert.Throws<InvalidOperationException>(() => ProductionTeaArtImporter.ResolveUnder(root, relative));
        }
    }
}
