#if UNITY_EDITOR
using System;
using System.IO;
using NeonTeahouse.Editor;
using NeonTeahouse.Save;
using NeonTeahouse.UI.Production;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace NeonTeahouse.Tests
{
    public sealed class MobileAdaptationTests
    {
        [TearDown]
        public void TearDown()
        {
            MobileLayoutRuntime.ClearTestSimulation();
        }

        [Test]
        public void SafeAreaFittedCanvasMaintains16By9InsideCutoutsAcrossPhoneAndTabletResolutions()
        {
            var logical = new Vector2Int(640, 360);
            var profiles = new[]
            {
                ("Phone-20:9-Notch", 2400, 1080, new Rect(88f, 40f, 2312f, 1040f)),
                ("Phone-19.5:9-Notch", 2340, 1080, new Rect(72f, 36f, 2268f, 1044f)),
                ("Phone-720p-Wide", 1600, 720, new Rect(56f, 0f, 1544f, 720f)),
                ("Tablet-16:10", 2560, 1600, new Rect(0f, 0f, 2560f, 1600f)),
                ("Phone-NonMultipleHeight", 2200, 1008, new Rect(64f, 32f, 2136f, 976f)),
            };

            foreach (var (name, w, h, safe) in profiles)
            {
                var content = IntegerPixelCanvas.CalculateFittedContentPixelsInSafeArea(w, h, safe, logical, out var scale);
                Assert.That(scale, Is.GreaterThanOrEqualTo(2.0f), name + " scale should stay readable (>=2x)");
                Assert.That(content.xMin, Is.GreaterThanOrEqualTo(safe.xMin - 1f), name + " must respect left safe area");
                Assert.That(content.xMax, Is.LessThanOrEqualTo(safe.xMax + 1f), name + " must respect right safe area");
                Assert.That(content.yMin, Is.GreaterThanOrEqualTo(safe.yMin - 1f), name + " must respect bottom gesture bar");
                Assert.That(content.yMax, Is.LessThanOrEqualTo(safe.yMax + 1f), name + " must respect top safe area");
                var aspect = content.width / content.height;
                Assert.That(aspect, Is.EqualTo(16f / 9f).Within(0.01f), name + " must preserve exact 16:9 logical proportion");
            }

            // 20:9 phone with left punch-hole must stay symmetrically centered horizontally (275px each side > 88px notch)
            var notched = IntegerPixelCanvas.CalculateFittedContentPixelsInSafeArea(2400, 1080, new Rect(88f, 40f, 2312f, 1040f), logical, out _);
            var leftMargin = notched.xMin;
            var rightMargin = 2400f - notched.xMax;
            Assert.That(Mathf.Abs(leftMargin - rightMargin), Is.LessThanOrEqualTo(2f), "20:9 notched phone should center symmetrically when safeArea permits.");
        }

        [Test]
        public void FormalUtilitySliderStyleZeroesFillSizeDeltaAndPreventsOverflow()
        {
            var host = new GameObject("Slider overflow check", typeof(RectTransform), typeof(Canvas));
            try
            {
                var view = NeonTeahouse.UI.Day1View.Create(host.transform);
                var prefab = Resources.Load<FormalUtilityPage>("UI/Production/FormalSettingsPage");
                Assert.That(prefab, Is.Not.Null);
                UnityEngine.Object.Instantiate(prefab, view.SettingsPanel.transform, false);
                view.RefreshFormalUtilityPages();

                var fill = view.VolumeSlider.fillRect;
                Assert.That(fill, Is.Not.Null);
                Assert.That(fill.sizeDelta.x, Is.EqualTo(0f).Within(0.01f), "Slider fill sizeDelta.x must be 0 so it never overflows into adjacent columns.");
                Assert.That(fill.sizeDelta.y, Is.EqualTo(0f).Within(0.01f));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(host);
            }
        }

        [Test]
        public void RecommendedDragThresholdScalesForHighDpiTouchAndPreservesDesktopDefault()
        {
            MobileLayoutRuntime.ClearTestSimulation();
            Assert.That(MobileLayoutRuntime.IsMobileLayout, Is.False);
            Assert.That(MobileLayoutRuntime.RecommendedPixelDragThreshold(), Is.EqualTo(10));

            MobileLayoutRuntime.SetTestSimulation(true, 2400, 1080, new Rect(0, 0, 2400, 1080), dpi: 440f);
            Assert.That(MobileLayoutRuntime.IsMobileLayout, Is.True);
            Assert.That(MobileLayoutRuntime.RecommendedPixelDragThreshold(), Is.InRange(30, 44));
        }

        [Test]
        public void LegacyWindowsSaveMigratorCopiesOldSaveOnceWithoutOverwritingExisting()
        {
            var root = Path.Combine(Path.GetTempPath(), "neon-save-migrate-" + Guid.NewGuid().ToString("N"));
            var legacyDir = Path.Combine(root, "DefaultCompany", "My project (2)");
            var targetDir = Path.Combine(root, "NeonTeahouse", "代号零 长安茶忆录");
            try
            {
                Directory.CreateDirectory(Path.Combine(legacyDir, "journal-drafts"));
                File.WriteAllText(Path.Combine(legacyDir, Day1SaveSlots.CampaignFileName), "{\"day\":3}");
                File.WriteAllText(Path.Combine(legacyDir, GalleryUnlockStore.FileName), "{\"unlockedIds\":[\"film-01\"]}");
                File.WriteAllText(Path.Combine(legacyDir, "journal-drafts", "day1.txt"), "旧手账草稿");

                var copied = LegacyWindowsSaveMigrator.TryMigrateDirectory(legacyDir, targetDir);
                Assert.That(copied, Is.EqualTo(3));
                Assert.That(File.ReadAllText(Path.Combine(targetDir, Day1SaveSlots.CampaignFileName)), Is.EqualTo("{\"day\":3}"));
                Assert.That(File.ReadAllText(Path.Combine(targetDir, GalleryUnlockStore.FileName)), Does.Contain("film-01"));
                Assert.That(File.ReadAllText(Path.Combine(targetDir, "journal-drafts", "day1.txt")), Is.EqualTo("旧手账草稿"));

                // Running again must not overwrite an existing target save
                File.WriteAllText(Path.Combine(targetDir, Day1SaveSlots.CampaignFileName), "{\"day\":4}");
                var second = LegacyWindowsSaveMigrator.TryMigrateDirectory(legacyDir, targetDir);
                Assert.That(second, Is.EqualTo(0));
                Assert.That(File.ReadAllText(Path.Combine(targetDir, Day1SaveSlots.CampaignFileName)), Is.EqualTo("{\"day\":4}"));
            }
            finally
            {
                if (Directory.Exists(root)) Directory.Delete(root, true);
            }
        }

        [Test]
        public void DualPlatformReleaseSettingsAndLive2DAndroidArm64LibraryAreConfigured()
        {
            Assert.That(PlayerSettings.bundleVersion, Is.EqualTo(ProductionMobileBuildTools.ReleaseVersion));
            Assert.That(PlayerSettings.productName, Is.EqualTo(ProductionMobileBuildTools.ProductName));
            Assert.That(PlayerSettings.companyName, Is.EqualTo(ProductionMobileBuildTools.CompanyName));
            Assert.That(PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android), Is.EqualTo(ProductionMobileBuildTools.PackageIdentifier));
            Assert.That(PlayerSettings.Android.bundleVersionCode, Is.GreaterThanOrEqualTo(ProductionMobileBuildTools.AndroidVersionCode));
            Assert.That(PlayerSettings.GetScriptingBackend(NamedBuildTarget.Android), Is.EqualTo(ScriptingImplementation.IL2CPP));
            Assert.That(PlayerSettings.Android.targetArchitectures, Is.EqualTo(AndroidArchitecture.ARM64));
            Assert.That(PlayerSettings.allowedAutorotateToPortrait, Is.False);
            Assert.That(PlayerSettings.allowedAutorotateToLandscapeLeft, Is.True);
            Assert.That(PlayerSettings.allowedAutorotateToLandscapeRight, Is.True);
            Assert.That(PlayerSettings.Android.maxAspectRatio, Is.GreaterThanOrEqualTo(2.4f));

            Assert.That(AssetDatabase.LoadAssetAtPath<Texture2D>(ProductionMobileBuildTools.IconFullPath), Is.Not.Null);
            Assert.That(AssetDatabase.LoadAssetAtPath<Texture2D>(ProductionMobileBuildTools.IconAndroidBgPath), Is.Not.Null);
            Assert.That(AssetDatabase.LoadAssetAtPath<Texture2D>(ProductionMobileBuildTools.IconAndroidFgPath), Is.Not.Null);
            Assert.That(File.Exists("Assets/Live2D/Cubism/Plugins/Android/arm64-v8a/libLive2DCubismCore.so"), Is.True,
                "Android ARM64 Live2D native core library must be present.");
        }
    }
}
#endif
