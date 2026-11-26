// Evidence-directory hygiene for the PlayMode suites, added in Stage 4 batch 3 and
// tightened in Stage 4 batch 4.
//
// Why: every batch re-runs the whole four-suite filter, and the suites name their
// artefacts after the state they were written in (00-...png, 01-boot-...json). With the
// folders hard-coded to a dated batch directory, a later batch's confirmation run
// rewrote the earlier batch's evidence in place - which is exactly what
// Day1VerticalSliceTests.cs:31-32 promised must not happen ("a rerun must not rewrite
// the evidence batch 1 was judged on"), and what batch 3 nevertheless did to
// tmp/day1-stage4b-bad-save-20260920 while collecting D8 screenshots.
//
// Batch 3's answer was the override variable, and it held for exactly as long as whoever
// launched the run remembered to set it. It did not: on 2026-09-21 a confirmation round
// of batch 4 was launched without DAY1_EVIDENCE_DIR, the suites fell back to their
// defaults, and batch 3's shots/ plus four of its saves/ samples were rewritten. The
// bytes were archived evidence and the rewrite is not reversible.
//
// So the fallback no longer points at any batch's folder. A run that does not choose a
// directory gets its own fresh one under tmp/day1-evidence-unrouted-<timestamp>, which is
// labelled as unstored rather than being allowed to overwrite something historical.
// defaultPath is kept at every call site for the opposite reason: it records which batch
// each artefact belongs to, and it is now documentation, never a write target.
using System;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace NeonTeahouse.Tests
{
    internal static class Day1EvidencePaths
    {
        /// <summary>
        /// Set this to a directory to redirect every PlayMode artefact of the run into
        /// it. Leaving it unset is a mistake, not a supported mode, so it no longer
        /// selects a batch folder - see the header.
        /// </summary>
        internal const string OverrideVariable = "DAY1_EVIDENCE_DIR";

        /// <summary>
        /// Prefix of the folders a run lands in when it did not choose one. One folder per
        /// process, stamped to the second so two such runs cannot overwrite each other
        /// either.
        /// </summary>
        private static string UnroutedRoot =>
            Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Temp", "day1-evidence-unrouted"));

        private static string unroutedRunDir;

        /// <summary>
        /// <paramref name="relative"/> is the sub-folder of the run's evidence root that
        /// matches <paramref name="defaultPath"/>, empty for the root itself.
        /// <paramref name="defaultPath"/> names the batch the artefact belongs to and is
        /// not returned by this method.
        /// </summary>
        internal static string Dir(string relative, string defaultPath)
        {
            var root = Environment.GetEnvironmentVariable(OverrideVariable);
            if (string.IsNullOrEmpty(root))
            {
                root = UnroutedRunDir();
            }

            return string.IsNullOrEmpty(relative) ? root : Path.Combine(root, relative);
        }

        private static string UnroutedRunDir()
        {
            if (unroutedRunDir != null)
            {
                return unroutedRunDir;
            }

            unroutedRunDir = UnroutedRoot + "-" +
                DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture);
            Debug.LogWarning("Day1EvidencePaths: " + OverrideVariable +
                " is not set, so this run's evidence goes to " + unroutedRunDir +
                " instead of any batch folder. Do not read that as a batch's archived" +
                " evidence - relaunch with " + OverrideVariable + " pointing at the" +
                " batch directory if the run is meant to be that batch's proof.");
            return unroutedRunDir;
        }
    }
}
