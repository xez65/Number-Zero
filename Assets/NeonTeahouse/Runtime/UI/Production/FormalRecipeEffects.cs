using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace NeonTeahouse.UI.Production
{
    /// <summary>Presentation only: hide numeric tea attribute tags while retaining unknown authored descriptions.</summary>
    public static class FormalRecipeEffects
    {
        private static readonly Regex Attribute = new Regex(
            @"^\s*(专注|冷静|温暖|平衡|记忆|安慰|甜味|能量|苦味)\s*[+＋\-−－]?\s*\d+(?:\.\d+)?\s*$",
            RegexOptions.CultureInvariant);

        public static string Describe(string[] values)
        {
            if (values == null) return "";
            var labels = new List<string>();
            foreach (var value in values)
            {
                if (string.IsNullOrWhiteSpace(value)) continue;
                var match = Attribute.Match(value);
                if (!match.Success) { labels.Add(value); continue; }
                var label = match.Groups[1].Value;
                labels.Add(label == "记忆" ? "旧香" : label == "能量" ? "醇厚" : label);
            }
            return string.Join(" · ", labels);
        }
    }
}
