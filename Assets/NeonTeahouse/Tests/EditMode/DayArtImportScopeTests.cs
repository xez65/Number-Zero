using System;
using System.Collections.Generic;
using System.IO;
using NeonTeahouse.Content;
using NeonTeahouse.Editor;
using NeonTeahouse.Flow;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace NeonTeahouse.Tests
{
    /// <summary>
    /// Spec 3.6: which folders the Day-art import settings apply to. Five rows describe the scope as
    /// a pure function; the sixth makes Unity run the importer on a unique file in the shipped Day 3
    /// folder, because a scope nobody's postprocessor consults would pass all five of the others.
    /// </summary>
    public sealed class DayArtImportScopeTests
    {
        private const string ProbeDirectory = "Assets/NeonTeahouse/Art/Day3";

        private string probeAsset;
        private bool probeCreated;

        [TearDown]
        public void RemoveProbeAssets()
        {
            // Day 3 contains shipped art. Only this fixture's unique file and its own .meta are owned.
            // The flag registers ownership before copying bytes so a partial copy is cleaned up too.
            if (!probeCreated)
            {
                return;
            }

            probeCreated = false;

            if (File.Exists(probeAsset))
            {
                File.Delete(probeAsset);
            }

            if (File.Exists(probeAsset + ".meta"))
            {
                File.Delete(probeAsset + ".meta");
            }

            AssetDatabase.Refresh();
        }

        [Test]
        public void TheScope_CoversExactlyTheNightsTheCampaignCanReach()
        {
            var expected = new List<string>();
            for (var day = Day1Nights.FirstNight; day <= Day1Nights.LastNight; day++)
            {
                expected.Add(DayArtPaths.NightRoot(day));
            }

            Assert.That(DayArtImportScope.Roots, Is.EqualTo(expected),
                "one prefix per night, in night order, spelled by DayArtPaths rather than copied");
        }

        [Test]
        public void EveryDayOneFileThatGotTheseSettings_StillMatches()
        {
            foreach (var path in new[]
            {
                "Assets/NeonTeahouse/Art/Day1/background/day1-ciensi-memory.png",
                "Assets/NeonTeahouse/Art/Day1/evidence/day1-evidence.png",
                "Assets/NeonTeahouse/Art/Day1/journal/day1.png",
                "Assets/NeonTeahouse/Art/Day1/transition/day1.png",
                "Assets/NeonTeahouse/Art/Day1/character/suyo.png",
                "Assets/NeonTeahouse/Art/Day1/ui/action-button-normal.png",
                "Assets/NeonTeahouse/Art/Day1/icons/actions/talk.png",
                "Assets/NeonTeahouse/Art/Day1/tea/base-longjing.png"
            })
            {
                Assert.That(File.Exists(path), Is.True,
                    "this list is the day-one regression set; if a file moved, the list is stale and "
                    + "says nothing about the scope: " + path);
                Assert.That(DayArtImportScope.IsDayArt(path), Is.True, path);
            }
        }

        [Test]
        public void ANightAssetThatDoesNotExistYet_StillMatches()
        {
            Assert.That(
                DayArtImportScope.IsDayArt(
                    "Assets/NeonTeahouse/Art/Day3/background/day3-room.png"),
                Is.True,
                "new art under a campaign night's root receives sprite settings without editing code");
        }

        [Test]
        public void NothingOutsideTheNightFolders_Matches()
        {
            foreach (var path in new[]
            {
                null, "", "Assets/NeonTeahouse/Art/x.png",
                "Assets/NeonTeahouse/Art/Day1x/ui/a.png",
                "Assets/NeonTeahouse/Art/Day5/background/x.png",
                "Assets/NeonTeahouse/Data/day1.json",
                "Assets/Live2D/Models/FengChuanXiang/Textures/feng.2048/texture_00.png",
                "Assets/NeonTeahouse/Fonts/SourceHanSansSC-Regular.otf",
                "E:/art-export/Day1/background/x.png"
            })
            {
                Assert.That(DayArtImportScope.IsDayArt(path), Is.False, path);
            }
        }

        [Test]
        public void TheMatch_IsStillCaseInsensitive()
        {
            // Day1AssetPostprocessor used OrdinalIgnoreCase before this refactor. Keeping it is not
            // an oversight: a differently-cased path can reach an importer through a drag-drop or a
            // tool, and silently losing the sprite settings there is the bug class 3.6 exists to
            // remove. Tightening it would be a behaviour change with no gate behind it.
            Assert.That(
                DayArtImportScope.IsDayArt(
                    "Assets/neonteahouse/art/day1/UI/Action-Button-Normal.png"),
                Is.True,
                "every letter of this path exists on disk; only the case differs, which is exactly "
                + "what OrdinalIgnoreCase was for");
        }

        [Test]
        public void ADayThreeFileDroppedIntoTheScope_GetsTheSameImportSettingsAsDayOne()
        {
            var source = "Assets/NeonTeahouse/Art/Day1/transition/day1.png";
            Assert.That(File.Exists(source), Is.True);
            Assert.That(Directory.Exists(ProbeDirectory), Is.True,
                "the probe belongs inside the existing shipped Day 3 scope");
            probeAsset = ProbeDirectory + "/_stage12_import_probe_" + Guid.NewGuid().ToString("N") + ".png";
            Assert.That(File.Exists(probeAsset), Is.False);
            Assert.That(File.Exists(probeAsset + ".meta"), Is.False);

            using (var input = File.OpenRead(source))
            using (var output = new FileStream(probeAsset, FileMode.CreateNew, FileAccess.Write))
            {
                probeCreated = true;
                input.CopyTo(output);
            }
            AssetDatabase.ImportAsset(probeAsset, ImportAssetOptions.ForceSynchronousImport);

            var importer = AssetImporter.GetAtPath(probeAsset) as TextureImporter;
            Assert.That(importer, Is.Not.Null, probeAsset + " did not import as a texture");

            Assert.That(importer.textureType, Is.EqualTo(TextureImporterType.Sprite));
            Assert.That(importer.spriteImportMode, Is.EqualTo(SpriteImportMode.Single));
            Assert.That(importer.mipmapEnabled, Is.False);
            Assert.That(importer.filterMode, Is.EqualTo(FilterMode.Bilinear));
            Assert.That(importer.maxTextureSize, Is.EqualTo(4096));

            var standalone = importer.GetPlatformTextureSettings("Standalone");
            Assert.That(standalone.overridden, Is.True);
            Assert.That(standalone.format, Is.EqualTo(TextureImporterFormat.RGBA32));

            // The border rule is per-file and lives in the postprocessor, not in the scope, so the
            // refactor could have swallowed it silently. Prove it did not: the probe is not a ui path
            // and keeps a zero border, while the shipped ui texture still carries the 40px nine-slice
            // border its .meta records (measured: spriteBorder {x: 40, y: 40, z: 40, w: 40}).
            Assert.That(importer.spriteBorder, Is.EqualTo(Vector4.zero));

            var uiImporter = AssetImporter.GetAtPath(
                "Assets/NeonTeahouse/Art/Day1/ui/action-button-normal.png") as TextureImporter;
            Assert.That(uiImporter, Is.Not.Null);
            Assert.That(
                uiImporter.spriteBorder,
                Is.EqualTo(new Vector4(40f, 40f, 40f, 40f)),
                "if this reads zero the border block was deleted along with the old prefix constant");
        }
    }
}
