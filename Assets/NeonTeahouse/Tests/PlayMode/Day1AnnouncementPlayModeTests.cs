// Matrix row F3 (屏幕阅读器播报) - the assertion suite, Stage 8.
//
// What the demo ships for this row is one visually-hidden live region and two writes into it:
// index.html:135 declares <div id="dialogueAnnouncer" aria-live="polite">, and
// main_extended.js:539 puts `${speaker}：${text}` into it on every setDialogue() while :942 puts
// `${feedback.title}。${renderedFeedbackText}` in it when the verdict lands. Those are the only
// two write points in the repository (stage8-facts.md §3), which is what makes the row decidable:
// an announcement channel either carries the same two sentences at the same two moments, or it
// does not.
//
// The web's own claim is narrower than "accessible" too, and this suite keeps that honesty in
// frame: :152 attaches an aria-label to a div that carries no role, and the live region has no
// styling of its anywhere in the CSS, so whether a given screen reader announces it at all is
// untested on either side. What Stage 8 can implement and assert is the content channel - the
// node exists, holds the sentence, is updated at the two moments, and paints nothing. The matrix
// row says "播报内容通道已就位，无障碍朗读语义未接入" for exactly that reason.
//
// Four assertions, in the order a player would meet them: the channel exists and is invisible, a
// spoken line is announced as one sentence rather than the screen's two-run layout
// ("speaker\nline", built in Day1View's RenderDialogue - a read-aloud of that string runs the
// speaker into the line with no pause), the announcement follows an advance instead of lagging it,
// and the verdict arrives as the single sentence the web's :942 builds.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using NeonTeahouse.Flow;
using NeonTeahouse.Save;
using NeonTeahouse.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace NeonTeahouse.Tests
{
    public sealed class Day1AnnouncementPlayModeTests
    {
        private const string ScenePath =
            "Assets/NeonTeahouse/Scenes/Day1VerticalSlice.unity";

        // The demo's two separators: "：" for a spoken line (main_extended.js:539) and "。"
        // between a verdict's title and its body (:942).
        private const string SpeakerSeparator = "：";
        private const string TitleSeparator = "。";

        private static readonly string ReportDir = Day1EvidencePaths.Dir(
            "announcement",
            "C:/Users/Administrator/My project (2)/tmp/day1-stage8-accessibility-20260923");

        // No fixed report name: Write() names each file after the case that produced it,
        // because the red round overwrote one shared file from four cases.

        private readonly List<string> reportLines = new List<string>();

        private Day1Bootstrap bootstrap;
        private Day1View view;

        [SetUp]
        public void SetUp()
        {
            reportLines.Clear();
            DeleteSlotAndBadCopies();
        }

        [TearDown]
        public void TearDown()
        {
            Write();
            DeleteSlotAndBadCopies();
        }

        /// <summary>
        /// The channel itself. It has to be a live node that paints nothing: a
        /// SetActive(false) Text would be the honest uGUI equivalent of the web's hidden region,
        /// but then no canvas rebuild ever touches it and the seam cannot be observed while the
        /// player reads the screen, so this build keeps it active with zero-alpha ink and no
        /// raycast target - the same invisible-ink posture Day1View's row B4 evidence node takes.
        /// </summary>
        [UnityTest]
        public IEnumerator TheAnnouncementChannelExistsAndPaintsNothing()
        {
            yield return LoadSceneAndWait();

            var announcer = view.AnnouncerText;
            Assert.That(
                announcer,
                Is.Not.Null,
                "there is no announcement node on the view, so nothing a screen reader could be " +
                "handed exists at either of the two moments the demo announces at.");

            reportLines.Add("node " + announcer.gameObject.name +
                " active=" + announcer.gameObject.activeInHierarchy +
                " color=" + Describe(announcer.color) +
                " raycast=" + announcer.raycastTarget);

            Assert.That(announcer.gameObject.activeInHierarchy, Is.True,
                "a deactivated Text never rebuilds, so the seam could not be read while running");
            Assert.That(announcer.color.a, Is.EqualTo(0f),
                "the announcement channel is visible ink, which the demo's live region is not");
            Assert.That(announcer.raycastTarget, Is.False,
                "the channel must not be able to swallow a press");
            Assert.That(
                announcer.GetComponent<Selectable>(),
                Is.Null,
                "the channel is not a control on either side");
        }

        /// <summary>
        /// The first of the web's two write points. The screen shows speaker and line as two runs
        /// (:2524); the announcement has to be the single sentence "speaker：line" (:539), because
        /// that is what tells a listener who is talking before the words arrive.
        /// </summary>
        [UnityTest]
        public IEnumerator ASpokenLine_IsAnnouncedAsOneSentence()
        {
            yield return LoadSceneAndWait();
            view.NewGameButton.onClick.Invoke();
            yield return AdvancePastBlockingCinematics();

            var announcer = view.AnnouncerText;
            Assert.That(announcer, Is.Not.Null, "no announcement channel exists yet");
            var shown = view.DialogueText.text;
            var expected = ExpectedSpokenSentence(view, SpeakerSeparator);
            reportLines.Add("dialogue shown=\"" + shown + "\" expected=\"" + expected + "\" announced=\"" + announcer.text + "\"");

            Assert.That(
                announcer.text,
                Is.EqualTo(expected),
                "the line on screen was not announced as the speaker-first sentence the demo builds");
        }

        /// <summary>
        /// The same channel has to follow the player rather than remember the previous line: the
        /// web writes it inside setDialogue (:539), which every advance routes through.
        /// </summary>
        [UnityTest]
        public IEnumerator AdvancingALine_ReplacesTheAnnouncementWithTheNewOne()
        {
            yield return LoadSceneAndWait();
            view.NewGameButton.onClick.Invoke();
            yield return AdvancePastBlockingCinematics();

            var announcer = view.AnnouncerText;
            Assert.That(announcer, Is.Not.Null, "no announcement channel exists yet");
            var before = announcer.text;

            var guard = 0;
            while (guard++ < 30)
            {
                if (view.ChoicesPanel != null && view.ChoicesPanel.activeSelf &&
                    view.ChoiceButtons != null && view.ChoiceButtons.Count > 0)
                {
                    view.ChoiceButtons[0].onClick.Invoke();
                }
                else
                {
                    view.AdvanceButton.onClick.Invoke();
                }
                yield return AdvancePastBlockingCinematics();
                if (!string.Equals(announcer.text, before, StringComparison.Ordinal))
                {
                    break;
                }
            }

            var shown = view.DialogueText.text;
            var expected = ExpectedSpokenSentence(view, SpeakerSeparator);
            reportLines.Add("advance before=\"" + before + "\" after=\"" + announcer.text +
                "\" expected=\"" + expected + "\" shown=\"" + shown + "\"");

            Assert.That(announcer.text, Is.Not.EqualTo(before),
                "the announcement survived an advance, so it is not tracking the line");
            Assert.That(
                announcer.text,
                Is.EqualTo(expected),
                "after the advance the announcement is not the sentence the player is now reading");
        }

        /// <summary>
        /// The second write point, and the one with a different shape: the web announces the
        /// verdict as "title。body" (:942), joining what the screen splits across two Text nodes
        /// (the two Day1View's RenderFeedback fills) into one thing to hear.
        /// </summary>
        [UnityTest]
        public IEnumerator TheVerdictLandsAsOneAnnouncement()
        {
            yield return LoadSceneAndWait();
            yield return Day1Walkthrough.To(view, bootstrap, Day1Phase.Feedback, reportLines);
            yield return Day1Walkthrough.WaitSettled(view);

            var announcer = view.AnnouncerText;
            Assert.That(
                announcer,
                Is.Not.Null,
                "the verdict reaches two Text nodes and no announcement channel to join them");
            var title = view.FeedbackTitleText.text;
            var body = view.FeedbackBodyText.text;
            reportLines.Add("feedback title=\"" + title + "\" body=" + body.Length +
                " chars announced=\"" + announcer.text + "\"");

            Assert.That(title, Is.Not.Empty, "precondition: the verdict has a title on screen");
            Assert.That(body, Is.Not.Empty, "precondition: the verdict has a body on screen");
            Assert.That(
                announcer.text,
                Is.EqualTo(title + TitleSeparator + body),
                "the verdict reaches the screen in two nodes and nothing joins them for a listener");
        }

        private IEnumerator AdvancePastBlockingCinematics()
        {
            yield return Day1Walkthrough.WaitSettled(view);
            var guard = 0;
            while (bootstrap.Cinematics != null && bootstrap.Cinematics.IsBlocking && guard++ < 60)
            {
                var cinObj = GameObject.Find(bootstrap.Cinematics.IsPlayingVideo ? "CinematicSkip" : "CinematicContinue")
                    ?? GameObject.Find("CinematicSkip") ?? GameObject.Find("CinematicContinue");
                var cinButton = cinObj != null ? cinObj.GetComponent<Button>() : null;
                if (cinButton != null && cinButton.IsInteractable())
                {
                    cinButton.onClick.Invoke();
                }

                yield return Day1Walkthrough.WaitSettled(view);
            }
        }

        private static string ExpectedSpokenSentence(Day1View view, string separator)
        {
            var body = view.DialogueText == null ? string.Empty : view.DialogueText.text;
            if (body.IndexOf('\n') < 0)
            {
                string speaker = null;
                if (view.FormalServiceActive && view.FormalServicePage != null && view.FormalServicePage.speaker != null)
                {
                    speaker = view.FormalServicePage.speaker.text;
                }
                else if (view.FormalNarrativeActive && view.FormalNarrativePage != null)
                {
                    speaker = view.FormalNarrativePage.Find("speaker")?.rect?.GetComponentInChildren<Text>(true)?.text;
                }

                if (speaker != null && (view.FormalServiceActive || view.FormalNarrativeActive))
                {
                    return speaker + separator + body;
                }
            }

            return AsSentence(body, separator);
        }

        /// <summary>
        /// "speaker\nline" as spoken, i.e. the same sentence main_extended.js:539 builds. The
        /// split is on the first newline only, because a line is allowed to contain its own.
        /// </summary>
        private static string AsSentence(string shown, string separator)
        {
            var index = shown.IndexOf('\n');
            return index < 0
                ? shown
                : shown.Substring(0, index) + separator + shown.Substring(index + 1);
        }

        private IEnumerator LoadSceneAndWait()
        {
            yield return SceneManager.LoadSceneAsync(ScenePath, LoadSceneMode.Single);
            yield return null;
            yield return null;

            bootstrap = Object.FindAnyObjectByType<Day1Bootstrap>();
            Assert.That(bootstrap, Is.Not.Null);
            view = bootstrap.View;
            Assert.That(view, Is.Not.Null);
        }

        private void Write()
        {
            if (reportLines.Count == 0)
            {
                return;
            }

            var report = new StringBuilder();
            report.AppendLine("Stage 8 row F3 - announcement channel readings");
            report.AppendLine("generated " + DateTime.Now.ToString("s", CultureInfo.InvariantCulture));
            foreach (var line in reportLines)
            {
                report.AppendLine(line);
            }

            Directory.CreateDirectory(ReportDir);
            File.WriteAllText(
                Path.Combine(ReportDir, "announcement-playmode-" + CaseName() + ".txt"),
                report.ToString(),
                new UTF8Encoding(false));
        }

        /// <summary>
        /// One file per case: the red round's four cases shared a fixed name, so only the last
        /// teardown's readings were left on disk.
        /// </summary>
        private static string CaseName()
        {
            var raw = TestContext.CurrentContext.Test.Name;
            if (string.IsNullOrEmpty(raw))
            {
                return "unknown";
            }

            var name = new StringBuilder(raw.Length);
            foreach (var character in raw)
            {
                name.Append(char.IsLetterOrDigit(character) ? character : '-');
            }

            return name.ToString();
        }

        private static string Describe(Color color)
        {
            return "(" + color.r.ToString("0.###", CultureInfo.InvariantCulture) + ", " +
                color.g.ToString("0.###", CultureInfo.InvariantCulture) + ", " +
                color.b.ToString("0.###", CultureInfo.InvariantCulture) + ", " +
                color.a.ToString("0.###", CultureInfo.InvariantCulture) + ")";
        }

        private static string SaveDir()
        {
            return Day1SaveSlots.ResolveDirectory(
                Application.persistentDataPath,
                Environment.GetCommandLineArgs());
        }

        private static void DeleteSlotAndBadCopies()
        {
            // Two slot names, both swept: since the campaign slot landed HasSave answers for
            // either file and Day1SaveSlots.Resolve reads whichever one is on disk, so a
            // leftover campaign save would keep the resume guard awake behind this suite's back.
            var saveDir = SaveDir();
            var slotFiles = new List<string>();
            slotFiles.AddRange(Directory.GetFiles(
                saveDir,
                "neon-teahouse-day1-save*.json"));
            slotFiles.AddRange(Directory.GetFiles(
                saveDir,
                "neon-teahouse-changan-save*.json"));

            foreach (var path in slotFiles)
            {
                try
                {
                    File.SetAttributes(path, FileAttributes.Normal);
                    File.Delete(path);
                }
                catch (Exception exception)
                {
                    Debug.LogWarning("Day1AnnouncementPlayModeTests could not remove " + path +
                        ": " + exception.Message);
                }
            }
        }
    }
}
