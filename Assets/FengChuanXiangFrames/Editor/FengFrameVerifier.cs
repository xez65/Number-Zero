using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace FengChuanXiangFrames.Editor
{
    /// <summary>
    /// Batch verification entry point for the offline-baked frame route.
    ///
    /// It answers three questions that a paper claim needs: does every group in
    /// unity_index.json actually have the frames it promises on disk, can Unity
    /// really decode those PNGs into RGBA textures with usable alpha, and does the
    /// playback state machine advance / ramp / release expressions as documented.
    ///
    /// Batch usage (from the project root). -nographics must stay off: the checks
    /// decode real textures, which needs a graphics device.
    ///   Unity.exe -batchmode -quit -projectPath . -logFile x.log
    ///     -executeMethod FengChuanXiangFrames.Editor.FengFrameVerifier.RunAll
    /// Exit code 0 means every check passed.
    ///
    /// The same checks can be run inside an open editor from
    /// "Feng Chuan Xiang/Verify Frame Library"; that variant writes the identical
    /// evidence file and pops a dialog instead of calling EditorApplication.Exit.
    /// </summary>
    public static class FengFrameVerifier
    {
        private const int ExpectedMotionGroups = 397;
        private const int ExpectedExpressionGroups = 216;
        private const int ExpectedCanvasSide = 1024;
        private const int ExpectedFps = 30;
        private const int MinInkPixels = 5000;

        private static bool _interactive;

        [MenuItem("Feng Chuan Xiang/Verify Frame Library")]
        public static void RunFromMenu()
        {
            _interactive = true;
            RunCore();
        }

        public static void RunAll()
        {
            _interactive = false;
            RunCore();
        }

        private static void RunCore()
        {
            var report = new StringBuilder();
            int passed = 0;
            int failed = 0;
            string directory = PrepareEvidenceDirectory(out string evidencePath);

            FengFrameLibrary library;
            string error;
            if (!FengFrameLibrary.TryLoad(out library, out error))
            {
                Fail("library load", error);
                Exit(1, report, evidencePath);
                return;
            }

            report.AppendLine("index=\"" + library.IndexPath + "\"");
            report.AppendLine("libraryRoot=\"" + library.LibraryRoot + "\"");
            report.AppendLine("projectRoot=\"" + library.ProjectRoot + "\"");
            report.AppendLine("indexLoadMs=" + library.IndexLoadMilliseconds.ToString("0.0"));
            report.AppendLine(library.BuildReport());

            Check(report, "motion group count",
                library.MotionCount == ExpectedMotionGroups,
                library.MotionCount + " vs " + ExpectedMotionGroups, ref passed, ref failed);
            Check(report, "expression group count",
                library.ExpressionCount == ExpectedExpressionGroups,
                library.ExpressionCount + " vs " + ExpectedExpressionGroups,
                ref passed, ref failed);

            Check(report, "lookup keys unique per kind",
                CountUniqueKeys(library) == library.Groups.Count,
                CountUniqueKeys(library) + " keys for " + library.Groups.Count + " groups",
                ref passed, ref failed);

            VerifyFrameRate(report, library, ref passed, ref failed);
            VerifyCrossKindCollisions(report, library, ref passed, ref failed);
            VerifyDirectoriesAndFrameCounts(report, library, ref passed, ref failed);
            VerifyDecoding(report, library, ref passed, ref failed);
            VerifyNameVersusSlug(report, library, ref passed, ref failed);
            FengFrameLogicSelfCheck.Run(report, ref passed, ref failed);

            report.AppendLine("RESULT passed=" + passed + " failed=" + failed);
            Debug.Log("FENG_FRAME_VERIFY_RESULT passed=" + passed + " failed=" + failed);
            Exit(failed == 0 ? 0 : 1, report, evidencePath);
        }

        private static void VerifyFrameRate(
            StringBuilder report, FengFrameLibrary library, ref int passed, ref int failed)
        {
            int offRate = 0;
            var problems = new List<string>();

            foreach (FengFrameGroup group in library.Groups)
            {
                if (group.Fps != ExpectedFps)
                {
                    offRate++;
                    if (problems.Count < 5)
                    {
                        problems.Add(group.Key + " fps=" + group.Fps);
                    }
                }
            }

            Check(report, "every group is addressed at " + ExpectedFps + " fps",
                offRate == 0,
                offRate + " of " + library.Groups.Count + " groups; " + Join(problems),
                ref passed, ref failed);
        }

        /// <summary>
        /// 204 of the baked names appear as both a motion and an expression, so a
        /// bare name cannot address a group. This check pins that fact down instead
        /// of letting the kind-qualified key silently degrade.
        /// </summary>
        private static void VerifyCrossKindCollisions(
            StringBuilder report, FengFrameLibrary library, ref int passed, ref int failed)
        {
            var motionNames = new HashSet<string>(StringComparer.Ordinal);
            var expressionNames = new HashSet<string>(StringComparer.Ordinal);

            foreach (FengFrameGroup group in library.Groups)
            {
                if (group.IsExpression)
                {
                    expressionNames.Add(group.Name);
                }
                else
                {
                    motionNames.Add(group.Name);
                }
            }

            var shared = new List<string>();
            foreach (string name in motionNames)
            {
                if (expressionNames.Contains(name))
                {
                    shared.Add(name);
                }
            }

            shared.Sort(StringComparer.Ordinal);

            int resolvedPairs = 0;
            int ambiguous = 0;
            var problems = new List<string>();

            foreach (string name in shared)
            {
                FengFrameGroup asMotion = library.FindGroup(FengFrameKind.Motion, name);
                FengFrameGroup asExpression = library.FindGroup(FengFrameKind.Expression, name);
                if (asMotion == null || asExpression == null ||
                    asMotion.IsExpression || !asExpression.IsExpression ||
                    asMotion.Key == asExpression.Key)
                {
                    ambiguous++;
                    if (problems.Count < 5)
                    {
                        problems.Add("ambiguous " + name);
                    }

                    continue;
                }

                resolvedPairs++;
            }

            Check(report, "shared motion/expression names resolve one group per kind",
                ambiguous == 0 && resolvedPairs > 0,
                resolvedPairs + " of " + shared.Count + " colliding names resolved cleanly; "
                + Join(problems), ref passed, ref failed);
        }

        private static void VerifyDirectoriesAndFrameCounts(
            StringBuilder report, FengFrameLibrary library, ref int passed, ref int failed)
        {
            var watch = new System.Diagnostics.Stopwatch();
            watch.Start();

            int missingDirectories = 0;
            int wrongFrameCounts = 0;
            long totalPngs = 0;
            var firstProblems = new List<string>();

            foreach (FengFrameGroup group in library.Groups)
            {
                if (!Directory.Exists(group.AbsoluteDir))
                {
                    missingDirectories++;
                    if (firstProblems.Count < 5)
                    {
                        firstProblems.Add("missing dir " + group.AbsoluteDir);
                    }

                    continue;
                }

                string[] files = Directory.GetFiles(group.AbsoluteDir, "*.png");
                totalPngs += files.Length;
                if (files.Length != group.FrameCount)
                {
                    wrongFrameCounts++;
                    if (firstProblems.Count < 5)
                    {
                        firstProblems.Add(group.Name + " has " + files.Length +
                                          " png, index says " + group.FrameCount);
                    }
                }
            }

            watch.Stop();

            Check(report, "every group directory exists",
                missingDirectories == 0,
                missingDirectories + " missing; " + Join(firstProblems),
                ref passed, ref failed);
            Check(report, "png count matches index for every group",
                wrongFrameCounts == 0,
                wrongFrameCounts + " mismatched groups over " + totalPngs +
                " png; " + Join(firstProblems),
                ref passed, ref failed);
            report.AppendLine("directoryScanMs=" + watch.ElapsedMilliseconds +
                              " totalPngs=" + totalPngs);
        }

        private static void VerifyDecoding(
            StringBuilder report, FengFrameLibrary library, ref int passed, ref int failed)
        {
            int sampled = 0;
            int undecodable = 0;
            int wrongSize = 0;
            int noTransparency = 0;
            int emptyInk = 0;
            long minInk = long.MaxValue;
            long maxInk = 0;
            double slowestDecode = 0.0;
            var problems = new List<string>();

            // The library owns every texture GetFrame hands back; its LRU window
            // releases them when the cache trims, so a sampler must never destroy
            // them directly (that would leave a dead entry inside the cache).
            foreach (FengFrameGroup group in PickSamples(library))
            {
                int[] frames = { 0, (group.FrameCount - 1) / 2, group.FrameCount - 1 };
                foreach (int frame in frames)
                {
                    if (frame < 0)
                    {
                        continue;
                    }

                    var before = new System.Diagnostics.Stopwatch();
                    before.Start();
                    Texture2D texture = library.GetFrame(group, frame);
                    before.Stop();
                    sampled++;
                    slowestDecode = Math.Max(slowestDecode, before.Elapsed.TotalMilliseconds);

                    if (texture == null)
                    {
                        undecodable++;
                        problems.Add("undecodable " + group.Name + "#" + frame);
                        continue;
                    }

                    if (texture.width != ExpectedCanvasSide || texture.height != ExpectedCanvasSide)
                    {
                        wrongSize++;
                        problems.Add("size " + texture.width + "x" + texture.height +
                                     " on " + group.Name + "#" + frame);
                        continue;
                    }

                    Color32[] pixels = texture.GetPixels32();
                    long ink = 0;
                    byte maxAlpha = 0;
                    for (int i = 0; i < pixels.Length; i += 4)
                    {
                        byte alpha = pixels[i].a;
                        if (alpha > maxAlpha)
                        {
                            maxAlpha = alpha;
                        }

                        if (alpha > 10)
                        {
                            ink++;
                        }
                    }

                    ink *= 4;
                    minInk = Math.Min(minInk, ink);
                    maxInk = Math.Max(maxInk, ink);

                    if (maxAlpha == 255 && pixels[0].a == 255 &&
                        pixels[pixels.Length - 1].a == 255)
                    {
                        noTransparency++;
                        problems.Add("no transparent corner on " + group.Name + "#" + frame);
                    }

                    if (ink < MinInkPixels)
                    {
                        emptyInk++;
                        problems.Add("ink " + ink + " on " + group.Name + "#" + frame);
                    }
                }
            }

            Check(report, "sampled frames decode",
                undecodable == 0, undecodable + " of " + sampled + "; " + Join(problems),
                ref passed, ref failed);
            Check(report, "sampled frames are " + ExpectedCanvasSide + "x" + ExpectedCanvasSide,
                wrongSize == 0, wrongSize + " of " + sampled + "; " + Join(problems),
                ref passed, ref failed);
            Check(report, "sampled frames keep transparency",
                noTransparency == 0, noTransparency + " of " + sampled + "; " + Join(problems),
                ref passed, ref failed);
            Check(report, "sampled frames are not blank",
                emptyInk == 0, emptyInk + " of " + sampled + "; " + Join(problems),
                ref passed, ref failed);
            report.AppendLine("decodeSampled=" + sampled +
                              " inkRange=" + (minInk == long.MaxValue ? 0 : minInk) + ".." + maxInk +
                              " slowestDecodeMs=" + slowestDecode.ToString("0.00") +
                              " avgDecodeMs=" + library.AverageDecodeMilliseconds.ToString("0.00"));

            // Hand the sampled window back before the playback self-check runs, so
            // the sampling pass does not keep a dozen 1024x1024 textures resident.
            library.ClearCache();
        }

        private static void VerifyNameVersusSlug(
            StringBuilder report, FengFrameLibrary library, ref int passed, ref int failed)
        {
            int checkedGroups = 0;
            int unresolved = 0;
            var problems = new List<string>();

            foreach (FengFrameGroup group in library.Groups)
            {
                if (group.Name == group.Slug)
                {
                    continue;
                }

                FengFrameGroup byName;
                FengFrameGroup bySlug;
                bool okName = library.TryGetGroup(group.Kind, group.Name, out byName);
                bool okSlug = library.TryGetGroup(group.Kind, group.Slug, out bySlug);
                checkedGroups++;
                if (!okName || !okSlug || !ReferenceEquals(byName, bySlug))
                {
                    unresolved++;
                    problems.Add(group.Kind + ":" + group.Name + "/" + group.Slug);
                }
            }

            Check(report, "name-differs-from-slug groups resolve consistently",
                unresolved == 0,
                unresolved + " of " + checkedGroups + " alias pairs; " + Join(problems),
                ref passed, ref failed);
        }

        private static IEnumerable<FengFrameGroup> PickSamples(FengFrameLibrary library)
        {
            var picked = new List<FengFrameGroup>();
            int stride = Math.Max(1, library.Groups.Count / 24);
            for (int i = 0; i < library.Groups.Count; i += stride)
            {
                picked.Add(library.Groups[i]);
            }

            picked.Add(library.Groups[library.Groups.Count - 1]);

            foreach (FengFrameGroup group in library.Groups)
            {
                if (group.IsExpression && group.Data.rampFrames > 0)
                {
                    picked.Add(group);
                    break;
                }
            }

            return picked;
        }

        private static int CountUniqueKeys(FengFrameLibrary library)
        {
            var keys = new HashSet<string>(StringComparer.Ordinal);
            foreach (FengFrameGroup group in library.Groups)
            {
                keys.Add(group.Key);
            }

            return keys.Count;
        }

        private static string PrepareEvidenceDirectory(out string path)
        {
            string root = Path.Combine(
                FengFrameLibrary.ResolveProjectRoot(), "tmp",
                "feng-frame-verify-" + DateTime.Now.ToString("yyyyMMdd-HHmm"));
            Directory.CreateDirectory(root);
            path = root;
            return root;
        }

        private static void Check(
            StringBuilder report,
            string label,
            bool condition,
            string detail,
            ref int passed,
            ref int failed)
        {
            if (condition)
            {
                passed++;
            }
            else
            {
                failed++;
            }

            report.AppendLine((condition ? "PASS " : "FAIL ") + label + " :: " + detail);
            if (!condition)
            {
                Debug.LogWarning("FENG_FRAME_VERIFY FAIL " + label + " :: " + detail);
            }
        }

        private static void Fail(string label, string detail)
        {
            Debug.LogError("FENG_FRAME_VERIFY FAIL " + label + " :: " + detail);
        }

        private static string Join(List<string> items)
        {
            if (items == null || items.Count == 0)
            {
                return "none";
            }

            return string.Join(" | ", items.ToArray());
        }

        private static void Exit(int code, StringBuilder report, string evidencePath)
        {
            string reportPath = null;
            try
            {
                if (!string.IsNullOrEmpty(evidencePath))
                {
                    reportPath = Path.Combine(evidencePath, "verification.txt");
                    File.WriteAllText(
                        reportPath,
                        report.ToString(),
                        new UTF8Encoding(false));
                    Debug.Log("FENG_FRAME_VERIFY_REPORT " + reportPath);
                }
            }
            catch (Exception exception)
            {
                Debug.LogError("FENG_FRAME_VERIFY report write failed: " + exception.Message);
            }

            Debug.Log("FENG_FRAME_VERIFY_EXIT " + code);

            if (_interactive)
            {
                string summary = (code == 0 ? "ALL CHECKS PASSED" : "FAILED (exit " + code + ")")
                                 + "\n\n" + LastResultLine(report)
                                 + "\n\nEvidence:\n" + (reportPath ?? "not written");
                EditorUtility.DisplayDialog(
                    "FengChuanXiang frame library verification", summary, "OK");
                return;
            }

            EditorApplication.Exit(code);
        }

        private static string LastResultLine(StringBuilder report)
        {
            string text = report.ToString();
            int index = text.LastIndexOf("RESULT", StringComparison.Ordinal);
            if (index < 0)
            {
                return "no RESULT line";
            }

            int end = text.IndexOf('\n', index);
            return text.Substring(index, (end < 0 ? text.Length : end) - index).Trim();
        }
    }
}
