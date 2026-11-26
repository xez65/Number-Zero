using System;
using NeonTeahouse.Content;

namespace NeonTeahouse.Tea
{
    public readonly struct TeaSelection
    {
        public TeaSelection(string baseId, string addonId, int temperature, int steepSeconds)
        {
            BaseId = baseId;
            AddonId = addonId;
            Temperature = temperature;
            SteepSeconds = steepSeconds;
        }

        public string BaseId { get; }

        public string AddonId { get; }

        public int Temperature { get; }

        public int SteepSeconds { get; }
    }

    public sealed class TeaEvaluation
    {
        internal TeaEvaluation(string grade, TeaAttributes attributes, TeaRule matchedRule = null)
        {
            Grade = grade;
            Attributes = attributes;
            MatchedRule = matchedRule;
        }

        public string Grade { get; }

        public TeaAttributes Attributes { get; }

        /// <summary>The first existing rule that determined the grade; null for ideal or fallback.</summary>
        public TeaRule MatchedRule { get; }
    }

    public static class TeaEvaluator
    {
        public static TeaEvaluation Evaluate(
            TeaCatalog catalog,
            TeaProfileContent profile,
            TeaSelection selection)
        {
            if (catalog == null)
            {
                throw new ArgumentNullException(nameof(catalog));
            }

            if (profile == null)
            {
                throw new ArgumentNullException(nameof(profile));
            }

            // One pipeline, not two: the same call the 茶柜 card reads its chips from
            // (TeaCatalog.Accumulate), so the letter on the feedback panel and the numbers on the
            // shelf cannot drift apart. TeaEffectChipsTests'
            // Evaluate_And_Accumulate_AreTheSameWalk compares the two with no tolerance.
            var attributes = catalog.Accumulate(
                selection.BaseId,
                selection.AddonId,
                selection.Temperature,
                selection.SteepSeconds);

            if (IsIdeal(profile.ideal, selection))
            {
                return new TeaEvaluation("A", attributes);
            }

            var grading = profile.grading;
            if (grading != null && MatchesAny(grading.cRules, selection, attributes, out var cRule))
            {
                return new TeaEvaluation("C", attributes, cRule);
            }

            if (grading != null && MatchesAny(grading.bRules, selection, attributes, out var bRule))
            {
                return new TeaEvaluation("B", attributes, bRule);
            }

            return new TeaEvaluation("C", attributes);
        }

        private static bool IsIdeal(IdealTea ideal, TeaSelection selection)
        {
            if (ideal == null ||
                ideal.temperature == null ||
                ideal.temperature.Length != 2 ||
                ideal.steep == null ||
                ideal.steep.Length != 2)
            {
                throw new ContentValidationException(
                    "teaProfile.ideal must define temperature and steep ranges.");
            }

            return string.Equals(selection.BaseId, ideal.@base, StringComparison.Ordinal) &&
                   string.Equals(selection.AddonId, ideal.addon, StringComparison.Ordinal) &&
                   selection.Temperature >= ideal.temperature[0] &&
                   selection.Temperature <= ideal.temperature[1] &&
                   selection.SteepSeconds >= ideal.steep[0] &&
                   selection.SteepSeconds <= ideal.steep[1];
        }

        private static bool MatchesAny(
            TeaRule[] rules,
            TeaSelection selection,
            TeaAttributes attributes,
            out TeaRule matchedRule)
        {
            matchedRule = null;
            if (rules == null || rules.Length == 0)
            {
                return false;
            }

            for (var index = 0; index < rules.Length; index++)
            {
                if (Matches(rules[index], selection, attributes, index))
                {
                    matchedRule = rules[index];
                    return true;
                }
            }

            return false;
        }

        private static bool Matches(
            TeaRule rule,
            TeaSelection selection,
            TeaAttributes attributes,
            int index)
        {
            if (rule == null)
            {
                throw new ContentValidationException(
                    "Tea grading rule at index " + index + " must be an object.");
            }

            if (!ContainsOrUnrestricted(rule.bases, selection.BaseId) ||
                !ContainsOrUnrestricted(rule.addons, selection.AddonId))
            {
                return false;
            }

            if (rule.minTemperature != -1 && selection.Temperature < rule.minTemperature)
            {
                return false;
            }

            if (rule.minSteep != -1 && selection.SteepSeconds < rule.minSteep)
            {
                return false;
            }

            if (!MeetsMinimums(rule.minAttributes, attributes))
            {
                return false;
            }

            return MeetsMaximums(rule.maxAttributes, attributes);
        }

        private static bool ContainsOrUnrestricted(string[] ids, string selectedId)
        {
            if (ids == null || ids.Length == 0)
            {
                return true;
            }

            for (var index = 0; index < ids.Length; index++)
            {
                if (string.Equals(ids[index], selectedId, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool MeetsMinimums(
            AttributeThreshold[] thresholds,
            TeaAttributes attributes)
        {
            if (thresholds == null || thresholds.Length == 0)
            {
                return true;
            }

            for (var index = 0; index < thresholds.Length; index++)
            {
                var threshold = RequireThreshold(thresholds[index], index);
                var actual = attributes.Get(threshold.id);
                if (actual < threshold.value)
                {
                    return false;
                }
            }

            return true;
        }

        private static bool MeetsMaximums(
            AttributeThreshold[] thresholds,
            TeaAttributes attributes)
        {
            if (thresholds == null || thresholds.Length == 0)
            {
                return true;
            }

            for (var index = 0; index < thresholds.Length; index++)
            {
                var threshold = RequireThreshold(thresholds[index], index);
                var actual = attributes.Get(threshold.id);
                if (actual > threshold.value)
                {
                    return false;
                }
            }

            return true;
        }

        private static AttributeThreshold RequireThreshold(
            AttributeThreshold threshold,
            int index)
        {
            if (threshold == null)
            {
                throw new ContentValidationException(
                    "Tea grading attribute threshold at index " + index + " must be an object.");
            }

            return threshold;
        }
    }
}
