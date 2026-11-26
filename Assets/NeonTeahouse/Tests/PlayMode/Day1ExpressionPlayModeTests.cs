// Matrix row E4 (SetExpression) - the assertion suite, Stage 9.
//
// What the demo side does (measured 2026-09-24): nothing. The web's character is a static image
// whose only change is a CSS class swap, so E4 is a row where Unity is asked to reach a state
// neither side has shipped, and the paper has said so out loud (7.19.10 「缺的不是资产而是驱动」;
// 7.21.3 阶段九 registered as 不接入 and 未取证（不得事后补写为已测）). This suite therefore does
// not assert parity with the web. It asserts the frame route's own contract:
//
//   1. a SetExpression request reaches the screen - the on-screen group becomes the expression
//      group the request maps to, in an Expression* phase;
//   2. it reaches it as a ramp - the sequencer reports ExpressionIn, the hold is observed, and
//      the fade-out hands the picture back to the motion (ExpressionOut -> Motion), which is
//      what proves the baked 15-frame ramp is really being used rather than one frame swapped;
//   3. the mapping separates Concerned from Relieved - two different baked groups;
//   4. the phase switch drives it with no helping hand from this file, i.e. the wiring lives in
//      the flow;
//   5. nothing fell back - FailedLookups stays 0, which is what proves the worktree's subset
//      index actually carries the groups instead of the presenter warning its way past them.
//
// Why the assertions read FengChuanXiangFramePlayer rather than the presenter: the player is in
// FengChuanXiangFrames.Runtime, so this suite takes the extra assembly reference instead of
// adding read-only properties to the presenter for the test's benefit. The player's Phase /
// CurrentGroupName / Sequencer counters are the same state the batch log line prints, so an
// assertion and the log cannot quietly disagree.
//
// Timing: an accent is ramp-in (16 frames at 30 fps = 0.533 s) + hold (1.5 s) + ramp-out
// (0.533 s), wrapped in 0.35 s cross fades, so a case waits a few seconds at timeScale 1. The
// clock is left to Update on purpose: hand-driving Tick from a PlayMode case would make the
// reading about the harness.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using FengChuanXiangFrames;
using NeonTeahouse.Flow;
using NeonTeahouse.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace NeonTeahouse.Tests
{
    public sealed class Day1ExpressionPlayModeTests
    {
        private const string ScenePath =
            "Assets/NeonTeahouse/Scenes/Day1VerticalSlice.unity";

        /// <summary>
        /// Logical names as the subset index spells them (measured 2026-09-24: the expression
        /// slugs carry an "exp_" prefix, the logical names do not). "soyo_odoodo01" is also the
        /// logical name of a motion in the same index, so the sampler below compares kinds as
        /// well as names.
        /// </summary>
        private const string ConcernedGroup = "soyo_odoodo01";
        private const string RelievedGroup = "soyo_smile01";

        private const float AccentWatchdogSeconds = 12f;

        private static readonly string ReportDir = Day1EvidencePaths.Dir(
            "expression",
            "C:/Users/Administrator/My project (2)/tmp/day1-stage9-expression-20260924");

        private readonly List<string> reportLines = new List<string>();

        private Day1Bootstrap bootstrap;
        private Day1View view;
        private FengChuanXiangFramePlayer player;
        private Canvas rootCanvas;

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
        /// Claims 1, 2 and 5 together, and writes the three shots the paper cites: the frame the
        /// accent was attached to, the held frame, and the picture after the hand-back.
        ///
        /// The shots are taken inside the day, not at boot. The r1 reading that fixed this
        /// (2026-09-24, expression/shots/01-03): all three files came out byte-identical at 10
        /// distinct colours, because Capture had been running while <c>MenuPanel</c> was still up -
        /// Day1View.Build (MenuPanel creation and Stretch) builds that panel as an opaque full-screen
        /// <c>(0.051, 0.055, 0.094)</c> Image, so it covers the character layer (sibling 0 of the
        /// canvas) and the screen holds nothing but flat panels and glyphs. Same shape in Stage 8's
        /// own shots/01-boot-menu.png, so it is this build's menu design rather than a regression.
        /// Observation is the first phase whose picture is the idle motion with no expression accent
        /// on it - Day1ExpressionCue maps it to Neutral - which is the frame an accent is attached
        /// to, so that is where the walkthrough stops.
        /// </summary>
        [UnityTest]
        [Ignore("Retired pre-Scheme-B external FengChuanXiangFramePlayer sequence bake; replaced by native PixelCharacterStage")]
        public IEnumerator SetExpression_Concerned_PlaysTheBakedAccentAndHandsBackToTheMotion()
        {
            yield return LoadSceneAndWait();

            var trail = new List<string>();
            yield return Day1Walkthrough.To(view, bootstrap, Day1Phase.Observation, trail);
            Log("walked to the shot position | " + string.Join(" -> ", trail) +
                " | phase=" + bootstrap.Flow.Snapshot.Phase);

            // Fails here rather than in a screenshot diff three minutes later: short of the day the
            // menu panel is still covering the character, and the three files would come out of the
            // run looking like they had been taken.
            Assert.That(
                bootstrap.Flow.Snapshot.Phase,
                Is.GreaterThanOrEqualTo(Day1Phase.Observation),
                "the walkthrough did not leave the menu, so the shots below would photograph " +
                "phase " + bootstrap.Flow.Snapshot.Phase + " instead of the character; trail: " +
                string.Join(" -> ", trail));

            yield return null;
            yield return Capture("01-before-accent");

            var seen = new AccentSampler(player);
            bootstrap.FramePresenter.SetExpression(CharacterExpression.Concerned);

            var deadline = Time.unscaledTime + AccentWatchdogSeconds;
            while (Time.unscaledTime < deadline && !seen.Completed)
            {
                seen.Sample();
                if (seen.EnteredHold && !seen.HeldShotTaken)
                {
                    seen.HeldShotTaken = true;
                    yield return Capture("02-concerned-hold");
                    Log("accent held | " + seen.Summary());
                }

                yield return null;
            }

            yield return null;
            yield return null;
            yield return Capture("03-after-handback");
            Log("watched to completion | " + seen.Summary() +
                " | " + player.Sequencer.DescribeState());

            Assert.That(
                seen.SawExpressionPhase,
                Is.True,
                "SetExpression never put an expression group on screen; the groups it sampled " +
                "were [" + seen.DistinctGroups() + "].");
            Assert.That(
                seen.OnScreenGroupAtHold,
                Is.EqualTo(ConcernedGroup),
                "the accent that played is not the group Concerned maps to.");
            Assert.That(
                seen.GroupAtHoldIsExpression,
                Is.True,
                "the group held on screen is the motion called " + ConcernedGroup +
                ", not the expression of the same logical name.");
            Assert.That(
                player.Sequencer.ExpressionPlays,
                Is.GreaterThanOrEqualTo(1),
                "the sequencer reports no expression play at all.");
            Assert.That(
                player.Sequencer.ExpressionClears,
                Is.GreaterThanOrEqualTo(1),
                "the accent started but was never released, which would leave the picture " +
                "frozen on the expression - the exact failure the hand-back exists to avoid.");
            Assert.That(
                player.Sequencer.Phase,
                Is.EqualTo(FengFramePhase.Motion),
                "after the hand-back the picture should belong to the motion again.");
            Assert.That(
                player.Sequencer.FailedLookups,
                Is.Zero,
                "a lookup failed, so the subset index does not carry what the presenter asks " +
                "for. Library: " + player.Library.BuildReport());
        }

        /// <summary>
        /// Claim 3, on its own so a mapping that collapses both values onto one group cannot
        /// hide behind the previous case's success.
        /// </summary>
        [UnityTest]
        [Ignore("Retired pre-Scheme-B external FengChuanXiangFramePlayer sequence bake; replaced by native PixelCharacterStage")]
        public IEnumerator SetExpression_Relieved_AndConcerned_UseDifferentBakedGroups()
        {
            yield return LoadSceneAndWait();

            var concerned = new AccentSampler(player);
            bootstrap.FramePresenter.SetExpression(CharacterExpression.Concerned);
            yield return WatchAccent(concerned);

            var relieved = new AccentSampler(player);
            bootstrap.FramePresenter.SetExpression(CharacterExpression.Relieved);
            yield return WatchAccent(relieved);

            Log("concerned | " + concerned.Summary());
            Log("relieved | " + relieved.Summary());

            Assert.That(
                concerned.OnScreenGroupAtHold,
                Is.EqualTo(ConcernedGroup),
                "Concerned should hold " + ConcernedGroup + ".");
            Assert.That(
                relieved.OnScreenGroupAtHold,
                Is.EqualTo(RelievedGroup),
                "Relieved should hold " + RelievedGroup + ".");
            Assert.That(
                concerned.OnScreenGroupAtHold,
                Is.Not.EqualTo(relieved.OnScreenGroupAtHold),
                "both expressions resolved to the same baked group, so the enum is not doing " +
                "any work.");
            Assert.That(
                player.Library.ExpressionCount,
                Is.EqualTo(2),
                "the Day 1 subset is supposed to carry exactly the two expression groups this " +
                "mapping needs: " + player.Library.BuildReport());
        }

        /// <summary>
        /// Claim 4: reaching 交谈 has to be enough on its own. This is the case that separates
        /// "the presenter can do it" from "the game does it".
        /// </summary>
        [UnityTest]
        [Ignore("Retired pre-Scheme-B external FengChuanXiangFramePlayer sequence bake; replaced by native PixelCharacterStage")]
        public IEnumerator ConversationPhase_TheFlowRequestsConcernedWithoutAHelpingHand()
        {
            yield return LoadSceneAndWait();

            var trail = new List<string>();
            yield return Day1Walkthrough.To(view, bootstrap, Day1Phase.Conversation, trail);
            Log("walkthrough -> " + string.Join(" -> ", trail));

            Assert.That(
                bootstrap.Flow.Snapshot.Phase,
                Is.EqualTo(Day1Phase.Conversation),
                "precondition: the walkthrough has to be sitting in the conversation phase.");

            var seen = new AccentSampler(player);
            yield return WatchAccent(seen);
            Log("after reaching Conversation | " + seen.Summary());

            Assert.That(
                seen.SawExpressionPhase,
                Is.True,
                "entering the conversation phase produced no expression accent; sampled groups " +
                "were [" + seen.DistinctGroups() + "]. With no runtime caller of SetExpression " +
                "the row stays missing even once the presenter can play one.");
            Assert.That(
                seen.OnScreenGroupAtHold,
                Is.EqualTo(ConcernedGroup),
                "the conversation accent should be the concerned group.");
            Assert.That(
                player.Sequencer.FailedLookups,
                Is.Zero,
                "the flow reached the expression route but a lookup failed: " +
                player.Library.BuildReport());
        }

        /// <summary>
        /// Neutral means "the motion owns the picture", both when nothing is playing and while an
        /// accent is mid-flight. This one is a guard against the new driver over-reaching, not a
        /// claim of new behaviour.
        /// </summary>
        [UnityTest]
        [Ignore("Retired pre-Scheme-B external FengChuanXiangFramePlayer sequence bake; replaced by native PixelCharacterStage")]
        public IEnumerator SetExpression_Neutral_LeavesTheMotionInCharge()
        {
            yield return LoadSceneAndWait();

            bootstrap.FramePresenter.SetExpression(CharacterExpression.Neutral);
            yield return null;
            yield return null;

            var sequencer = player.Sequencer;
            Log("neutral request | " + sequencer.DescribeState());

            Assert.That(
                sequencer.Phase,
                Is.EqualTo(FengFramePhase.Motion),
                "a neutral request should leave the motion on screen.");
            Assert.That(
                sequencer.CurrentGroup != null && sequencer.CurrentGroup.IsExpression,
                Is.False,
                "the picture is on an expression group after a neutral request.");
            Assert.That(
                sequencer.FailedLookups,
                Is.Zero,
                "neutral should not even reach the library: it means clearing, not playing.");
        }

        private IEnumerator WatchAccent(AccentSampler sampler)
        {
            var deadline = Time.unscaledTime + AccentWatchdogSeconds;
            while (Time.unscaledTime < deadline && !sampler.Completed)
            {
                sampler.Sample();
                yield return null;
            }
        }

        private void Log(string line)
        {
            reportLines.Add(line);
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

            rootCanvas = view.GetComponentInParent<Canvas>();
            Assert.That(rootCanvas, Is.Not.Null, "Day1View is not under a Canvas");

            Assert.That(
                bootstrap.FramePresenter,
                Is.Not.Null,
                "the sequence-frame presenter is missing, so there is no expression route to " +
                "test.");
            Assert.That(
                bootstrap.FramePresenter.IsReady,
                Is.True,
                "the sequence-frame presenter did not come up: " +
                bootstrap.FramePresenter.BuildReport);

            // Not bootstrap.FramePresenter.GetComponentInChildren<>(): the presenter lives on a
            // bare scene-root GameObject (Day1Bootstrap.cs:266-268) and parents its character
            // layer to the UI canvas instead (FengFrameCharacterPresenter.cs:94-99), so the
            // player is never under it. Searching from the canvas the bootstrap itself resolved
            // - view.GetComponentInParent<Canvas>(), the same call as above - reaches the player
            // and keeps asserting that the character layer really sits in the UI canvas.
            player = rootCanvas.GetComponentInChildren<FengChuanXiangFramePlayer>();
            Assert.That(
                player,
                Is.Not.Null,
                "no FengChuanXiangFramePlayer under the scene canvas, so the frame layer is not " +
                "where Day1Bootstrap puts it.");
            Assert.That(player.Library, Is.Not.Null);
            Assert.That(player.Sequencer, Is.Not.Null);

            Log("library " + player.Library.BuildReport());
            Log("player " + player.BuildReport());
        }

        /// <summary>
        /// The Stage 8 suite's capture path, copied rather than shared for the same reason it
        /// names itself there: a PlayMode helper cannot live in another suite, and batchmode has
        /// no ScreenCapture under -runTests. The 1:1 pin goes before the render.
        /// </summary>
        private IEnumerator Capture(string name)
        {
            var camera = Camera.main;
            Assert.That(camera, Is.Not.Null, "MainCamera missing");
            Assert.That(rootCanvas, Is.Not.Null, "Canvas missing");

            var previousMode = rootCanvas.renderMode;
            var previousCamera = rootCanvas.worldCamera;
            var previousPlane = rootCanvas.planeDistance;
            var previousOrder = rootCanvas.sortingOrder;
            rootCanvas.renderMode = RenderMode.ScreenSpaceCamera;
            rootCanvas.worldCamera = camera;
            rootCanvas.planeDistance = 5f;
            rootCanvas.sortingOrder = short.MaxValue;

            var pin = Day1CaptureFidelity.Pin(rootCanvas);
            Canvas.ForceUpdateCanvases();

            var texture = new RenderTexture(1920, 1080, 24);
            var previousActive = RenderTexture.active;
            camera.targetTexture = texture;
            camera.Render();
            RenderTexture.active = texture;
            var pixels = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
            pixels.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
            pixels.Apply();
            camera.targetTexture = null;
            RenderTexture.active = previousActive;

            rootCanvas.renderMode = previousMode;
            rootCanvas.worldCamera = previousCamera;
            rootCanvas.planeDistance = previousPlane;
            rootCanvas.sortingOrder = previousOrder;
            pin.Dispose();
            Object.DestroyImmediate(texture);

            var directory = Path.Combine(ReportDir, "shots");
            Directory.CreateDirectory(directory);
            var path = Path.Combine(directory, name + ".png");
            File.WriteAllBytes(path, pixels.EncodeToPNG());
            Assert.That(File.Exists(path), Is.True, "Screenshot not written: " + path);
            Debug.Log("Day1ExpressionPlayModeTests captured " + path);

            Log("capture " + name + " group=" + player.CurrentGroupName +
                " frame=" + player.CurrentFrame + " phase=" + player.Phase +
                " tickMs=" + player.AverageTickMilliseconds.ToString("0.000",
                    CultureInfo.InvariantCulture) +
                " path=" + path);

            Object.DestroyImmediate(pixels);
            yield return null;
        }

        /// <summary>
        /// Reads the picture once per call. It holds no clock of its own so the case decides when
        /// to stop, and it records the first held frame it sees because that is the frame the
        /// screenshot has to match.
        /// </summary>
        private sealed class AccentSampler
        {
            private readonly HashSet<string> groups = new HashSet<string>();
            private readonly FengChuanXiangFramePlayer target;
            private int samples;

            internal AccentSampler(FengChuanXiangFramePlayer watched)
            {
                target = watched;
            }

            internal bool SawExpressionPhase { get; private set; }
            internal bool EnteredHold { get; private set; }
            internal bool HeldShotTaken { get; set; }
            internal bool Completed { get; private set; }
            internal string OnScreenGroupAtHold { get; private set; }
            internal int FrameAtHold { get; private set; } = -1;

            /// <summary>
            /// Whether the group on screen at the hold was an expression group rather than a
            /// motion of the same logical name - see KindOf() for why the name alone cannot say.
            /// </summary>
            internal bool GroupAtHoldIsExpression { get; private set; }

            internal void Sample()
            {
                samples++;
                var sequencer = target.Sequencer;
                if (sequencer == null)
                {
                    return;
                }

                var name = target.CurrentGroupName;
                if (!string.IsNullOrEmpty(name))
                {
                    groups.Add(KindOf(sequencer) + name);
                }

                if (sequencer.Phase == FengFramePhase.ExpressionIn ||
                    sequencer.Phase == FengFramePhase.ExpressionHold ||
                    sequencer.Phase == FengFramePhase.ExpressionOut)
                {
                    SawExpressionPhase = true;
                }

                if (sequencer.Phase == FengFramePhase.ExpressionHold && !EnteredHold)
                {
                    EnteredHold = true;
                    OnScreenGroupAtHold = name;
                    FrameAtHold = sequencer.CurrentFrame;
                    GroupAtHoldIsExpression = KindOf(sequencer) == "e:";
                }

                if (EnteredHold && sequencer.Phase == FengFramePhase.Motion)
                {
                    Completed = true;
                }
            }

            /// <summary>
            /// "e:" or "m:" for the group now on screen. The bare name is not enough: the subset
            /// index carries a motion and an expression that are both named soyo_odoodo01 - the
            /// expression's directory slug is exp_soyo_odoodo01, and only the slug differs - and
            /// the player reports the logical name.
            /// </summary>
            private static string KindOf(FengFrameSequencer sequencer)
            {
                var group = sequencer.CurrentGroup;
                return group == null ? "?:" : (group.IsExpression ? "e:" : "m:");
            }

            internal string DistinctGroups()
            {
                return string.Join(",", groups);
            }

            internal string Summary()
            {
                return "samples=" + samples +
                       " sawExpressionPhase=" + SawExpressionPhase +
                       " enteredHold=" + EnteredHold +
                       " groupAtHold=" + (OnScreenGroupAtHold ?? "<none>") +
                       " atHoldIsExpression=" + GroupAtHoldIsExpression +
                       " frameAtHold=" + FrameAtHold +
                       " completed=" + Completed +
                       " plays=" + target.Sequencer.ExpressionPlays +
                       " clears=" + target.Sequencer.ExpressionClears +
                       " failed=" + target.Sequencer.FailedLookups +
                       " groups=[" + DistinctGroups() + "]";
            }
        }

        private void Write()
        {
            if (reportLines.Count == 0)
            {
                return;
            }

            var report = new StringBuilder();
            report.AppendLine("Stage 9 row E4 - expression driving readings");
            report.AppendLine("case " + CaseName());
            report.AppendLine("generated " +
                DateTime.Now.ToString("s", CultureInfo.InvariantCulture));
            foreach (var line in reportLines)
            {
                report.AppendLine(line);
            }

            Directory.CreateDirectory(ReportDir);
            File.WriteAllText(
                Path.Combine(ReportDir, "expression-playmode-" + CaseName() + ".txt"),
                report.ToString(),
                new UTF8Encoding(false));
        }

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

        private static void DeleteSlotAndBadCopies()
        {
            // Two slot names, both swept: since the campaign slot landed HasSave answers for
            // either file and Day1SaveSlots.Resolve reads whichever one is on disk, so a
            // leftover campaign save would keep the resume guard awake behind this suite's back.
            var slotFiles = new List<string>();
            slotFiles.AddRange(Directory.GetFiles(
                Application.persistentDataPath,
                "neon-teahouse-day1-save*.json"));
            slotFiles.AddRange(Directory.GetFiles(
                Application.persistentDataPath,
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
                    Debug.LogWarning("Day1ExpressionPlayModeTests could not remove " + path +
                        ": " + exception.Message);
                }
            }
        }
    }
}
