using System;
using System.IO;
using NeonTeahouse.Flow;
using NeonTeahouse.UI;
using NeonTeahouse.UI.Production;
using NUnit.Framework;
using UnityEngine;

namespace NeonTeahouse.Tests
{
    public sealed class Stage12DisplayAndNarrativeTests
    {
        [Test]
        public void NarrativePresentationTitle_AddsPrologueAndDayOnePrefixes()
        {
            Assert.That(NarrativePresentation.Title("第一场 灯下没有人"), Is.EqualTo("序章 第一场 灯下没有人"));
            Assert.That(NarrativePresentation.Title("共同演出 第二场 多盛的一杯水"), Is.EqualTo("序章 第二场 多盛的一杯水"));
            Assert.That(NarrativePresentation.Title("第三场 空柜与第一声敲门"), Is.EqualTo("序章 第三场 空柜与第一声敲门"));
            Assert.That(NarrativePresentation.Title("第一场 她点的总是那种茶"), Is.EqualTo("第一日 第一场 她点的总是那种茶"));
            Assert.That(NarrativePresentation.Title("第二场 不同的笔迹"), Is.EqualTo("第二场 不同的笔迹"));
        }

        [Test]
        public void DisplayPreferencesService_PersistsAndRecoversRoundTrip()
        {
            var tempDir = Path.Combine(Path.GetTempPath(), "neon-display-pref-" + Guid.NewGuid().ToString("N"));
            try
            {
                var service = new DisplayPreferencesService(new JsonDisplayPreferencesStore(tempDir));
                var initial = service.Initialize();
                Assert.That(initial.fullScreen, Is.False);
                Assert.That(initial.WindowMode, Is.EqualTo(DisplayWindowMode.Windowed));
                Assert.That(initial.fillScreen, Is.False);
                Assert.That(initial.Preset, Is.EqualTo(TextSpeedPreset.Normal));

                var requested = new DisplayPreferences
                {
                    WindowMode = DisplayWindowMode.ExclusiveFullScreen,
                    fillScreen = true,
                    Preset = TextSpeedPreset.Instant
                };
                Assert.That(service.TryApply(requested, out var error), Is.True, error);
                Assert.That(File.Exists(Path.Combine(tempDir, JsonDisplayPreferencesStore.FileName)), Is.True);

                var reloaded = new DisplayPreferencesService(new JsonDisplayPreferencesStore(tempDir)).Initialize();
                Assert.That(reloaded.fullScreen, Is.True);
                Assert.That(reloaded.WindowMode, Is.EqualTo(DisplayWindowMode.ExclusiveFullScreen));
                Assert.That(reloaded.fillScreen, Is.True);
                Assert.That(reloaded.Preset, Is.EqualTo(TextSpeedPreset.Instant));

                // Verify backward compatibility with legacy JSON lacking windowMode.
                File.WriteAllText(Path.Combine(tempDir, JsonDisplayPreferencesStore.FileName),
                    "{\"fullScreen\":true,\"fillScreen\":false,\"textSpeed\":2}");
                var legacy = new DisplayPreferencesService(new JsonDisplayPreferencesStore(tempDir)).Initialize();
                Assert.That(legacy.WindowMode, Is.EqualTo(DisplayWindowMode.FullScreenWindow));
                Assert.That(legacy.fillScreen, Is.False);
                Assert.That(legacy.Preset, Is.EqualTo(TextSpeedPreset.Fast));
            }
            finally
            {
                if (Directory.Exists(tempDir)) Directory.Delete(tempDir, true);
            }
        }

        [Test]
        public void IntegerPixelCanvas_FillScreenScalesFractionalAspectCleanly()
        {
            var size = new Vector2Int(640, 360);
            var integerRect = IntegerPixelCanvas.CalculateFittedContentPixels(1366, 768, size, false, out var integerScale);
            Assert.That(integerScale, Is.EqualTo(2f));
            Assert.That(integerRect, Is.EqualTo(new Rect(43, 24, 1280, 720)));

            var filledRect = IntegerPixelCanvas.CalculateFittedContentPixels(1366, 768, size, true, out var filledScale);
            Assert.That(filledScale, Is.EqualTo(768f / 360f).Within(0.001f));
            Assert.That(filledRect.height, Is.EqualTo(768f));
            Assert.That(filledRect.width, Is.EqualTo(1365f).Within(1f));
        }

        [Test]
        public void Day1Snapshot_PlayerStartedFlagSerializesCleanly()
        {
            var snapshot = new Day1Snapshot { phase = Day1Phase.Narrative, playerStarted = true };
            var json = JsonUtility.ToJson(snapshot);
            var restored = JsonUtility.FromJson<Day1Snapshot>(json);
            Assert.That(restored.playerStarted, Is.True);
        }
    }
}
