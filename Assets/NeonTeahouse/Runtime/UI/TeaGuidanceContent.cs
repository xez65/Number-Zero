using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using NeonTeahouse.Content;
using NeonTeahouse.Flow;
using NeonTeahouse.Tea;

namespace NeonTeahouse.UI
{
    public enum TeaGuidancePage { CurrentStep, Ingredients, TodayNotes }

    /// <summary>Read-only teaching copy and references. Does not unlock facts, infer endings or score a cup.</summary>
    public static class TeaGuidanceContent
    {
        public static string ShortStep(Day1Snapshot state)
        {
            if (state == null) return "";
            if (state.Brewed) return "茶已奉上。\n听听她对这一盏的回应。";
            if (state.Phase != Day1Phase.Brewing) return "完成观察和交谈后，\n再为她备一盏茶。";
            switch (state.teaPreparation?.stage ?? TeaPreparationStage.Preparing)
            {
                case TeaPreparationStage.Preparing:
                    return string.IsNullOrEmpty(state.teaPreparation?.baseId) ? "调水温，再放茶叶。\n注水前都能调整。" : "选辅料，再加水。\n注水后材料和水温锁定。";
                case TeaPreparationStage.WaterAdded: return "盖上茶盏。\n这一盏已注水，不能再改。";
                case TeaPreparationStage.Lidded: return "开始浸泡。\n随后由你决定何时出汤。";
                case TeaPreparationStage.Steeping: return "按回车或点「出汤」。\n越晚出汤，茶味越深。";
                case TeaPreparationStage.Ready: return "点击「奉茶」。\n顾客喝到后才评价这一盏。";
                default: return "茶已奉上。\n听听她对这一盏的回应。";
            }
        }

        public static string Build(TeaGuidancePage page, Day1Snapshot state, Day1Content content, TeaCatalog catalog)
        {
            if (state == null || content == null || catalog == null) return "手记正在整理。";
            if (page == TeaGuidancePage.Ingredients) return Ingredients(state, catalog);
            if (page == TeaGuidancePage.TodayNotes) return TodayNotes(state, content);
            var text = new StringBuilder(ShortStep(state));
            text.Append("\n\n【一杯茶的步骤】\n一、选水温与茶叶\n拖动水温滑条，再把茶叶拖进茶盏。\n也可用方向键选中茶叶，按回车或空格放入。\n\n二、选辅料\n茶台默认放桂花；注水前可以换料或清空。\n\n三、加水\n点「加水」后，材料和水温不能再改。\n\n四、盖盖与浸泡\n盖上盖子，再点「浸泡」。\n进度条把杯中的 30—90 秒加速呈现。\n按回车或点「出汤」，以当时的时长决定茶味。\n满条不会自动出汤，也不会自动奉茶。\n\n五、奉茶\n点击「奉茶」，顾客喝到后才评价。\n\n【暂时离开茶台】\n打开手记或其他面板，浸泡暂停；返回后继续。\n在文字框里输入时，回车不会出汤。");
            if (state.Brewed) text.Append("\n\n【这一盏的茶记】\n").Append(Feedback(state, content, catalog));
            return text.ToString();
        }

        private static string Ingredients(Day1Snapshot state, TeaCatalog catalog)
        {
            var text = new StringBuilder("【茶底】\n");
            foreach (var entry in catalog.Bases) text.Append(entry.Name).Append("：").Append(Taste(entry.Attributes)).Append('。').Append('\n');
            text.Append("\n【辅料】\n");
            foreach (var entry in catalog.Addons) text.Append(entry.Name).Append("：").Append(Taste(entry.Attributes)).Append('。').Append('\n');
            text.Append("\n【水温与时长】\n70°C偏温和，80°C偏平衡，90°C的苦味更明显。标记之间也能选择，茶味随参数逐渐变化。\n30秒偏轻，60秒较平衡，90秒的旧香与苦味更深。停止进度条的时机决定本杯浸泡时长。");
            if (state.Day == 3)
                text.Append("\n\n【比较两种搭配】\n同一份白茶加陈皮，会保留更明显的旧香；改加蜂蜜，会增加甜味与安慰感。水温和出汤时机仍会改变整杯的表现。先对照灯实际说过的话，再决定要给她哪一种。");
            return text.ToString();
        }

        private static string Taste(TeaAttributes attributes)
        {
            var labels = new List<string>();
            foreach (var id in attributes.KeyOrder)
                if (attributes.Get(id) > 0) labels.Add(AttributeName(id));
            return string.Join("、", labels);
        }

        public static string AttributeName(string id)
        {
            switch (id)
            {
                case "focus": return "提神"; case "calm": return "安静"; case "balance": return "平衡";
                case "warm": return "温暖"; case "memory": return "旧香"; case "energy": return "醇厚";
                case "sweet": return "甜味"; case "comfort": return "柔和"; case "bitter": return "苦味";
                default: return id;
            }
        }

        private static string TodayNotes(Day1Snapshot state, Day1Content content)
        {
            var text = new StringBuilder();
            var read = new HashSet<string>(state.readNarrativeNodes ?? new List<string>(), StringComparer.Ordinal);
            var sequences = content.narrative?.sequences;
            if (sequences == null) return "还没有可回看的当日正文。";
            var nodes = sequences.Where(sequence => sequence?.nodes != null).SelectMany(sequence => sequence.nodes)
                .Where(node => node != null && !string.IsNullOrEmpty(node.id)).GroupBy(node => node.id)
                .ToDictionary(group => group.Key, group => group.First(), StringComparer.Ordinal);
            if (state.Day == 1)
            {
                Quote(text, read, nodes, "她最初的口味", "day1.opening.c224a2858edb.1");
                Quote(text, read, nodes, "她重新确认的香气", "day1.pre-brew.76d5eea721a4.1", "day1.pre-brew.3a3bf3c80855.1");
                Quote(text, read, nodes, "三份册页", "day1.observation.47c9859f6d29.1");
                Quote(text, read, nodes, "修补边", "day1.observation.0bd9fe9af7e9.1");
            }
            else if (state.Day == 3)
            {
                Quote(text, read, nodes, "线索一 · 医疗签字页", "day3.observation.07684b6eacb9.1");
                Quote(text, read, nodes, "线索二 · 空茶盒", "day3.observation.f0f409dbb406.1");
                if (read.Contains("day3.observation.07684b6eacb9.1") && read.Contains("day3.observation.f0f409dbb406.1"))
                    text.Append("【对照】\n签字页留下决定与拒绝；空盒只说明盒里没有药粉和储存片。两件东西各自能说明的范围不同，不能据此补全缺失的十九天。\n\n");
                nodes.TryGetValue("day3.conversation.choice-5", out var choice);
                var recorded = choice == null ? null : state.narrativeChoices?.FirstOrDefault(item => item != null && item.nodeId == choice.id);
                if (choice?.options != null && (recorded != null || state.narrativeCursor?.nodeId == choice.id))
                {
                    text.Append("【交谈中的两个方向】\n");
                    foreach (var option in choice.options) text.Append(option.label).Append(recorded?.optionId == option.id ? "（这次的回应）" : "").Append('\n');
                    text.Append('\n');
                }
                Quote(text, read, nodes, "已经听见的回答", "day3.conversation.b44f0b42e18d.1", "day3.conversation.47973677e613.1",
                    "day3.conversation.129ea19b30d9.1", "day3.conversation.76daf2ae7c8b.1");
                Quote(text, read, nodes, "调茶前的话", "day3.pre-brew.458e5e57a434.1", "day3.pre-brew.ea4bf438f9d1.1");
            }
            else
            {
                var prefix = "day" + state.Day + ".observation";
                var seen = sequences.FirstOrDefault(sequence => sequence?.id == prefix)?.nodes?.Where(node => node != null && read.Contains(node.id));
                if (seen != null) foreach (var node in seen) text.Append(node.text).Append("\n\n");
            }
            if (text.Length == 0) return "还没记下今天的线索。再看看她带来的东西，听听她怎么说。";
            return text.Append("原话和物证记在这里，留待稍后对照。").ToString();
        }

        private static void Quote(StringBuilder output, HashSet<string> read, Dictionary<string, NarrativeNode> nodes, string title, params string[] ids)
        {
            var found = ids.Where(id => read.Contains(id) && nodes.ContainsKey(id)).Select(id => nodes[id]).ToArray();
            if (found.Length == 0) return;
            output.Append('【').Append(title).Append("】\n");
            foreach (var node in found) output.Append(node.speaker == "旁白" ? "" : node.speaker + "：").Append(node.text).Append('\n');
            output.Append('\n');
        }

        public static string Feedback(Day1Snapshot state, Day1Content content, TeaCatalog catalog)
        {
            if (!state.Brewed || string.IsNullOrEmpty(state.selectedBaseId) || string.IsNullOrEmpty(state.selectedAddonId)) return "奉茶后再记她的回应。";
            var selection = new TeaSelection(state.selectedBaseId, state.selectedAddonId, state.temperature, state.steepSeconds);
            var result = TeaEvaluator.Evaluate(catalog, content.teaProfile, selection);
            var baseName = catalog.Bases.First(x => x.Id == selection.BaseId).Name;
            var addonName = catalog.Addons.First(x => x.Id == selection.AddonId).Name;
            var text = new StringBuilder(baseName + "、" + addonName + "；" + selection.Temperature + "°C，浸泡" + selection.SteepSeconds + "秒。\n");
            if (result.Grade == "A") return text.Append("茶底与辅料相合，水温和出汤时机也回应了她这次的需要。").ToString();
            var rule = result.MatchedRule;
            if (rule == null) return text.Append("这次搭配没有贴合她此刻的需要。可以对照已读的原话，再看看这杯的材料与冲泡方式。").ToString();
            if (result.Grade == "C")
            {
                if (rule.minTemperature >= 0) text.Append("水温偏高，茶味显得过强。");
                else if (rule.minSteep >= 0) text.Append("浸泡偏久，茶味比她此刻需要的更深。");
                else if (rule.addons != null && rule.addons.Length > 0) text.Append(addonName).Append("带来的风味与她此刻的需要不合。");
                else if (rule.minAttributes != null && rule.minAttributes.Length > 0)
                    text.Append("这一盏的").Append(AttributeName(rule.minAttributes[0].id)).Append("过强，盖过了她此刻需要的部分。");
                else text.Append("这次搭配与她此刻的需要有距离。");
            }
            else text.Append("这杯回应了她的一部分需要；茶底、辅料、水温和出汤时机还没有一起贴合。");
            return text.ToString();
        }
    }
}
