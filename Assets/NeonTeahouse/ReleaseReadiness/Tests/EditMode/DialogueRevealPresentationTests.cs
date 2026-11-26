using NeonTeahouse.UI;
using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace NeonTeahouse.ReleaseReadiness.Tests
{
    public sealed class DialogueRevealPresentationTests
    {
        private GameObject owner;
        private Text text;
        private StableDialogueRevealText reveal;

        [SetUp]
        public void SetUp()
        {
            owner = new GameObject("RevealContractCanvas", typeof(RectTransform), typeof(Canvas));
            owner.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var child = new GameObject("Body", typeof(RectTransform), typeof(Text));
            child.transform.SetParent(owner.transform, false);
            text = child.GetComponent<Text>();
            text.font = AssetDatabase.LoadAssetAtPath<Font>("Assets/NeonTeahouse/Fonts/fusion-pixel-12px-mono-zh_hans.ttf");
            text.fontSize = 12;
            text.lineSpacing = 1.3f;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.rectTransform.sizeDelta = new Vector2(180, 120);
            reveal = child.AddComponent<StableDialogueRevealText>();
        }

        [TearDown]
        public void TearDown() { UnityEngine.Object.DestroyImmediate(owner); }

        [Test]
        public void RevealingCharactersChangesOnlyAlphaNotTheCompleteLayout()
        {
            const string authorText = "先把这句话完整排好，再逐字显示。下一行的位置也要保持。";
            reveal.SetText(authorText, authorText);
            reveal.SetVisibleSourceLength(authorText.Length);
            using (var full = GeneratedVertices())
            {
                var original = Vertices(full);
                var preferredHeight = text.preferredHeight;
                reveal.SetVisibleSourceLength(3);
                reveal.ModifyMesh(full);
                var partial = Vertices(full);
                Assert.That(text.text, Is.EqualTo(authorText));
                Assert.That(text.preferredHeight, Is.EqualTo(preferredHeight));
                Assert.That(partial.Select(x => x.position), Is.EqualTo(original.Select(x => x.position)));
                Assert.That(partial.Any(x => x.color.a == 0), Is.True);
                Assert.That(partial.Any(x => x.color.a > 0), Is.True);
            }
        }

        [Test]
        public void ExplicitNewlineDoesNotConsumeTheFollowingVisibleGlyph()
        {
            reveal.SetText("甲\n乙", "甲\n乙");
            reveal.SetVisibleSourceLength(1);
            int before;
            using (var vertices = GeneratedVertices()) { reveal.ModifyMesh(vertices); before = VisibleQuads(vertices); }
            reveal.SetVisibleSourceLength(2);
            using (var vertices = GeneratedVertices())
            {
                reveal.ModifyMesh(vertices);
                Assert.That(VisibleQuads(vertices), Is.EqualTo(before));
            }
            reveal.SetVisibleSourceLength(3);
            using (var vertices = GeneratedVertices())
            {
                reveal.ModifyMesh(vertices);
                Assert.That(VisibleQuads(vertices), Is.EqualTo(before + 1));
            }
        }

        [Test]
        public void LayoutOnlyNewlinesPreserveAuthorOffsetsAndLiteralMarkup()
        {
            reveal.SetText("甲乙<b>丙", "甲\n乙<b>丙");
            Assert.That(reveal.LayoutOffsetForSourceLength(1), Is.EqualTo(1));
            Assert.That(reveal.LayoutOffsetForSourceLength(2), Is.EqualTo(3));
            Assert.That(reveal.LayoutOffsetForSourceLength(6), Is.EqualTo(7));
            Assert.That(text.supportRichText, Is.False);
            Assert.That(text.text, Is.EqualTo("甲\n乙<b>丙"));
        }

        [Test]
        public void FullCompletionRestoresEveryOriginalVertexAlpha()
        {
            reveal.SetText("甲乙丙", "甲乙丙");
            reveal.SetVisibleSourceLength(3);
            using (var vertices = GeneratedVertices())
            {
                var original = Vertices(vertices);
                reveal.ModifyMesh(vertices);
                Assert.That(Vertices(vertices).Select(x => x.color), Is.EqualTo(original.Select(x => x.color)));
            }
        }

        [Test]
        public void LayoutRejectsAFormattedStringThatDropsAuthoringText()
        {
            Assert.Throws<ArgumentException>(() => reveal.SetText("甲乙丙", "甲丙"));
        }

        [TestCase("e\u0301")]
        [TestCase("👩🏽‍💻")]
        public void ChineseLineBreakingKeepsAWholeUnicodeClusterBeforeClosingPunctuation(string cluster)
        {
            // Text layout is valid in EditMode; bootstrapping a MonoBehaviour via
            // SendMessage("Start") is not. This test owns only the formatter and its Text.
            var sampleObject = new GameObject("InactiveLayoutHost");
            sampleObject.SetActive(false);
            var sample = sampleObject.AddComponent<ServiceComparisonSample>();
            sample.bodyText = text;
            try
            {
                var source = "甲乙丙丁" + cluster + "。”";
                var generator = new TextGenerator();
                try
                {
                    var criticalWidth = -1;
                    // Use the actual project font and generator to find the reported
                    // boundary: the closing quote wraps alone after the Unicode cluster.
                    for (var width = 12; width <= 480; width++)
                    {
                        var settings = sample.bodyText.GetGenerationSettings(new Vector2(width, 120));
                        settings.verticalOverflow = VerticalWrapMode.Overflow;
                        generator.Populate(source, settings);
                        if (generator.lines.Count == 2 && generator.lines[1].startCharIdx == source.Length - 1)
                        { criticalWidth = width; break; }
                    }
                    Assert.That(criticalWidth, Is.GreaterThan(0), "The actual font must reproduce the punctuation-wrap boundary.");
                    sample.bodyText.rectTransform.sizeDelta = new Vector2(criticalWidth, 120);
                    var flags = BindingFlags.Instance | BindingFlags.NonPublic;
                    typeof(ServiceComparisonSample).GetField("bodySourceText", flags).SetValue(sample, source);
                    typeof(ServiceComparisonSample).GetField("bodyLayoutWidth", flags).SetValue(sample, -1f);
                    typeof(ServiceComparisonSample).GetMethod("RefreshBodyLineBreaks", flags).Invoke(sample, null);
                    var laidOut = sample.bodyText.text;
                    Assert.That(laidOut, Does.Contain("\n"));
                    Assert.That(laidOut, Does.Contain(cluster), "A layout newline must never split the authored text element.");
                    Assert.That(laidOut.Replace("\n", ""), Is.EqualTo(source));
                    var finalSettings = sample.bodyText.GetGenerationSettings(new Vector2(criticalWidth, 120));
                    finalSettings.verticalOverflow = VerticalWrapMode.Overflow;
                    generator.Populate(laidOut, finalSettings);
                    foreach (var line in generator.lines.Skip(1))
                    {
                        var first = line.startCharIdx;
                        while (first < laidOut.Length && (laidOut[first] == '\n' || laidOut[first] == '\r')) first++;
                        if (first < laidOut.Length)
                            Assert.That("，。！？）”".IndexOf(laidOut[first]), Is.EqualTo(-1));
                    }
                }
                finally { ((IDisposable)generator).Dispose(); }
            }
            finally { UnityEngine.Object.DestroyImmediate(sampleObject); }
        }

        [Test]
        public void MouthProgressNeverChangesThePortraitRectAndClosesSynchronously()
        {
            var portraitObject = new GameObject("Portrait");
            portraitObject.transform.SetParent(owner.transform, false);
            var imageObject = new GameObject("PixelImage", typeof(RectTransform), typeof(Image));
            imageObject.transform.SetParent(owner.transform, false);
            var image = imageObject.GetComponent<Image>();
            image.rectTransform.anchoredPosition = new Vector2(31, -57);
            image.rectTransform.sizeDelta = new Vector2(256, 224);
            var texture = new Texture2D(2, 2);
            var closed = Sprite.Create(texture, new Rect(0, 0, 2, 2), Vector2.zero);
            var open = Sprite.Create(texture, new Rect(0, 0, 2, 2), Vector2.zero);
            try
            {
                var portrait = portraitObject.AddComponent<SoyoPixelComparisonPortrait>();
                portrait.pixelImage = image; portrait.neutral = closed; portrait.talk = open;
                portrait.SelectCandidate(PortraitCandidate.PixelAtlas);
                var clock = new DialogueRevealSession();
                clock.Changed += portrait.ApplyDialogueState;
                clock.Begin("line", "suyo", "甲乙丙丁", 10);
                clock.SetVisibleProgress(1, .5);
                Assert.That(image.sprite, Is.SameAs(open));
                Assert.That(image.rectTransform.anchoredPosition, Is.EqualTo(new Vector2(31, -57)));
                Assert.That(image.rectTransform.sizeDelta, Is.EqualTo(new Vector2(256, 224)));
                clock.Complete();
                Assert.That(image.sprite, Is.SameAs(closed));
                clock.Begin("other", "taki", "甲乙", 10);
                clock.SetVisibleProgress(1, .5);
                Assert.That(image.sprite, Is.SameAs(closed));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(open);
                UnityEngine.Object.DestroyImmediate(closed);
                UnityEngine.Object.DestroyImmediate(texture);
            }
        }

        private VertexHelper GeneratedVertices()
        {
            var generator = text.cachedTextGenerator;
            generator.Populate(text.text, text.GetGenerationSettings(text.rectTransform.rect.size));
            var vertices = generator.verts;
            var output = new VertexHelper();
            for (var i = 0; i + 3 < vertices.Count; i += 4)
                output.AddUIVertexQuad(new[] { vertices[i], vertices[i + 1], vertices[i + 2], vertices[i + 3] });
            Assert.That(output.currentVertCount, Is.GreaterThan(0));
            return output;
        }

        private static UIVertex[] Vertices(VertexHelper helper)
        {
            var result = new UIVertex[helper.currentVertCount];
            for (var i = 0; i < result.Length; i++) helper.PopulateUIVertex(ref result[i], i);
            return result;
        }

        private static int VisibleQuads(VertexHelper helper)
        {
            var vertices = Vertices(helper);
            var count = 0;
            for (var i = 0; i + 3 < vertices.Length; i += 4)
                if (vertices[i].color.a > 0 && Vector3.Cross(vertices[i + 1].position - vertices[i].position,
                    vertices[i + 3].position - vertices[i].position).sqrMagnitude > .0001f) count++;
            return count;
        }
    }
}
