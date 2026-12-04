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
            var value = title ?? string.Empty;
            foreach (var prefix in new[] { "共同演出 ", "营救版本 ", "失联版本 " })
                if (value.StartsWith(prefix)) { value = value.Substring(prefix.Length); break; }
            switch (value)
            {
                case "第一场 灯下没有人": return "序章 第一场 灯下没有人";
                case "第二场 多盛的一杯水": return "序章 第二场 多盛的一杯水";
                case "第三场 空柜与第一声敲门": return "序章 第三场 空柜与第一声敲门";
                case "第一场 她点的总是那种茶": return "第一日 第一场 她点的总是那种茶";
                default: return value;
            }
        }

        public static string Speaker(string speaker, string id, string nodeId = null) =>
            NeonTeahouse.Content.NarrativeIdentity.Speaker(nodeId, id, speaker);
    }
}
