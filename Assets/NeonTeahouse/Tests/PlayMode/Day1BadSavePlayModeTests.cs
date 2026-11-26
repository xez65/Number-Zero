// Matrix row D6, end to end: a save this build refuses must still be on disk after
// the new day starts, and the player must be told about it.
//
// EditMode (Day1BadSaveTests) pins the store and the decision table. These two cover
// the part only a real boot can show: the scene's Day1Bootstrap.Awake -> Start chain
// actually renames the file, actually writes the opening snapshot, and actually puts
// the Stage 3 notice bar on screen.
using System;
using System.Collections;
using System.IO;
using NeonTeahouse.Flow;
using NeonTeahouse.Save;
using NeonTeahouse.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace NeonTeahouse.Tests
{
    public sealed class Day1BadSavePlayModeTests
    {
        private const string ScenePath =
            "Assets/NeonTeahouse/Scenes/Day1VerticalSlice.unity";

        /// <summary>
        /// Byte-level evidence for this stage, same convention as the D4 tests.
        /// </summary>
        private static readonly string BadSaveEvidenceDir = Day1EvidencePaths.Dir(
            "saves",
            "C:/Users/Administrator/My project (2)/tmp/day1-stage4b-bad-save-20260920/saves");

        private readonly System.Collections.Generic.List<LogType> unexpectedLogs =
            new System.Collections.Generic.List<LogType>();

        private Day1Bootstrap bootstrap;
        private Day1View view;

        [SetUp]
        public void SetUp()
        {
            unexpectedLogs.Clear();
            Application.logMessageReceived += OnLogMessageReceived;
            DeleteSlotAndBadCopy();
        }

        [TearDown]
        public void TearDown()
        {
            Application.logMessageReceived -= OnLogMessageReceived;
            DeleteSlotAndBadCopy();
        }

        /// <summary>
        /// The regression this stage closes: since the D4 opening write, a retired
        /// save was overwritten in silence. After the change the rejected bytes live
        /// on in the bad copy, the slot carries a fresh opening snapshot, and the
        /// notice bar says so.
        /// </summary>
        [UnityTest]
        public IEnumerator ARejectedSaveIsKeptBesideTheOpeningWriteAndAnnounced()
        {
            var slotPath = SlotPath();
            File.WriteAllText(slotPath, Day1VerticalSliceTests.LegacySchemaSaveJson);
            var rejectedBytes = File.ReadAllBytes(slotPath);
            StringAssert.Contains(
                "\"schema\":1",
                Day1VerticalSliceTests.LegacySchemaSaveJson.Replace(" ", string.Empty),
                "precondition: the seeded save carries the retired version 1.");

            yield return LoadSceneAndWait();

            Assert.That(
                bootstrap.Flow.Snapshot.Schema,
                Is.Not.EqualTo(1),
                "precondition: the content this build loads declares a different version, " +
                "which is why the seeded save was refused.");
            Assert.That(
                bootstrap.Flow.Snapshot.Phase,
                Is.EqualTo(Day1Phase.Narrative),
                "a refused save still falls back to a new day.");

            var badCopyPath = new JsonDay1SaveStore(
                slotPath, bootstrap.Flow.Snapshot.Schema).BadCopyPath;
            Assert.That(
                Path.GetFileName(badCopyPath),
                Is.EqualTo("neon-teahouse-day1-save.bad.json"));
            Assert.That(File.Exists(badCopyPath), Is.True,
                "the rejected save must survive as a copy, not only in the log.");
            Assert.That(
                File.ReadAllBytes(badCopyPath),
                Is.EqualTo(rejectedBytes),
                "the copy must hold the rejected bytes verbatim.");
            Assert.That(
                Directory.GetFiles(
                    SaveDir(),
                    "neon-teahouse-day1-save*.bad.json").Length,
                Is.EqualTo(1),
                "exactly one bad copy may exist after a quarantine.");

            var opening = JsonUtility.FromJson<Day1Snapshot>(
                File.ReadAllText(slotPath));
            Assert.That(opening.Phase, Is.EqualTo(Day1Phase.Narrative));
            Assert.That(
                opening.Schema,
                Is.EqualTo(bootstrap.Flow.Snapshot.Schema),
                "the replacement write has to carry the version the content declares.");

            Assert.That(
                view.NoticeVisible,
                Is.True,
                "the fallback must be visible on screen, not only in the editor log.");
            Assert.That(
                view.NoticeText.text,
                Is.EqualTo(Day1BadSavePolicy.NoticeText));

            ArchiveEvidence(slotPath, badCopyPath);
        }

        /// <summary>
        /// The other half of the trigger set: file-not-found is not a bad save. A
        /// first boot stays silent and leaves no ".bad" file behind.
        /// </summary>
        [UnityTest]
        public IEnumerator AFirstBootQuarantinesNothingAndStaysSilent()
        {
            Assert.That(File.Exists(SlotPath()), Is.False);

            yield return LoadSceneAndWait();

            Assert.That(
                Directory.GetFiles(
                    SaveDir(),
                    "neon-teahouse-day1-save*.bad.json"),
                Is.Empty,
                "a boot that found no save must not create a corruption copy.");
            Assert.That(
                view.NoticeVisible,
                Is.False,
                "nothing was lost, so nothing may be announced as preserved.");
            Assert.That(
                File.Exists(SlotPath()),
                Is.True,
                "the D4 opening write must stay in place on a first boot.");
            Assert.That(
                JsonUtility.FromJson<Day1Snapshot>(File.ReadAllText(SlotPath())).Phase,
                Is.EqualTo(Day1Phase.Narrative));
        }

        private IEnumerator LoadSceneAndWait()
        {
            yield return SceneManager.LoadSceneAsync(ScenePath, LoadSceneMode.Single);
            yield return null;
            yield return null;

            bootstrap = UnityEngine.Object.FindAnyObjectByType<Day1Bootstrap>();
            Assert.That(bootstrap, Is.Not.Null);
            view = bootstrap.View;
            Assert.That(view, Is.Not.Null);
        }

        private void OnLogMessageReceived(
            string condition,
            string stackTrace,
            LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception)
            {
                unexpectedLogs.Add(type);
            }
        }

        private void AssertNoUnexpectedErrors()
        {
            Assert.That(
                unexpectedLogs,
                Is.Empty,
                "unexpected Unity error or exception was logged during the test.");
        }

        private static string SaveDir()
        {
            return Day1SaveSlots.ResolveDirectory(
                Application.persistentDataPath,
                System.Environment.GetCommandLineArgs());
        }

        private static string SlotPath()
        {
            return Path.Combine(
                SaveDir(),
                "neon-teahouse-day1-save.json");
        }

        private static void DeleteSlotAndBadCopy()
        {
            var dir = SaveDir();
            foreach (var pattern in new[] { "neon-teahouse-day1-save*.json", "neon-teahouse-changan-save*.json" })
            {
                foreach (var path in Directory.GetFiles(dir, pattern))
                {
                    File.Delete(path);
                }
            }
        }

        private static void ArchiveEvidence(string slotPath, string badCopyPath)
        {
            Directory.CreateDirectory(BadSaveEvidenceDir);
            File.Copy(
                slotPath,
                Path.Combine(BadSaveEvidenceDir, "01-opening-write-after-quarantine.json"),
                true);
            File.Copy(
                badCopyPath,
                Path.Combine(BadSaveEvidenceDir, "02-rejected-save.bad.json"),
                true);
            Debug.Log("Day1BadSavePlayModeTests archived to " + BadSaveEvidenceDir);
        }
    }
}
