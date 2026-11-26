using System;
using System.Collections.Generic;

namespace NeonTeahouse.Content
{
    /// <summary>Player-visible identity boundaries; canonical voice and behavior IDs are untouched.</summary>
    public static class NarrativeIdentity
    {
        private static readonly HashSet<string> UnclearFirstMemory = new HashSet<string>(StringComparer.Ordinal)
        {
            "day1.post-tea.9a5b2ea94bcd.1",
            "day1.post-tea.b66d95d4ed19.2",
            "day1.post-tea.0fc066ce8bfa.1",
            "day1.post-tea.89b6eca2f41d.2",
            "day1.post-tea.90589b4598a8.1"
        };

        public static bool ObscuresFace(string nodeId, string characterId) =>
            characterId == "anon" && nodeId != null && UnclearFirstMemory.Contains(nodeId);

        public static string Speaker(string nodeId, string characterId, string authoredName)
        {
            if (ObscuresFace(nodeId, characterId)) return "记忆中的声音";
            return characterId == "taki" ? "椎名立希" : authoredName ?? string.Empty;
        }
    }
}
