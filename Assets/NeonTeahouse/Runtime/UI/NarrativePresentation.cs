namespace NeonTeahouse.UI
{
    /// <summary>Display-only formatting. Authored text and voice matching remain unchanged.</summary>
    public static class NarrativePresentation
    {
        public static string Body(string speaker, string text)
        {
            var body = text ?? string.Empty;
            if (speaker != "旁白" || string.IsNullOrWhiteSpace(body)) return body;
            if ((body.StartsWith("（") && body.EndsWith("）")) ||
                (body.StartsWith("(") && body.EndsWith(")"))) return body;
            return "（" + body + "）";
        }

        public static string Title(string title)
        {
            foreach (var prefix in new[] { "共同演出 ", "营救版本 ", "失联版本 " })
                if (title != null && title.StartsWith(prefix)) return title.Substring(prefix.Length);
            return title ?? string.Empty;
        }

        public static string Speaker(string speaker, string id, string nodeId = null) =>
            NeonTeahouse.Content.NarrativeIdentity.Speaker(nodeId, id, speaker);
    }
}
