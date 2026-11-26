using System;
using System.Collections.Generic;
using NeonTeahouse.Content;
using UnityEngine;

namespace NeonTeahouse.UI
{
    [Serializable] public sealed class NarrativeBackgroundEvent
    {
        public string exactPhrase, setBackground, enableOverlay, disableOverlay, transition;
        public int sourceUtf16EndExclusive;
    }
    [Serializable] public sealed class NarrativeBackgroundOutcome
    {
        public string outcome, backgroundId;
    }
    [Serializable] public sealed class NarrativeBackgroundNode
    {
        public string nodeId, sourceText, backgroundId;
        public bool initialEntryPermitted;
        public int[] crop;
        public NarrativeBackgroundEvent[] events;
        public NarrativeBackgroundOutcome[] outcomes;
    }
    [Serializable] public sealed class NarrativeBackgroundMap
    {
        public int schemaVersion;
        public string sourceSha256;
        public string[] backgroundIds;
        public NarrativeBackgroundNode[] nodes;
        private Dictionary<string, NarrativeBackgroundNode> byId;

        public static NarrativeBackgroundMap Parse(string json)
        {
            var map = JsonUtility.FromJson<NarrativeBackgroundMap>(json);
            if (map == null || map.schemaVersion != 1 || map.nodes == null || map.backgroundIds == null)
                throw new ArgumentException("Invalid narrative background map.");
            var ids = new HashSet<string>(map.backgroundIds, StringComparer.Ordinal);
            map.byId = new Dictionary<string, NarrativeBackgroundNode>(StringComparer.Ordinal);
            foreach (var node in map.nodes)
            {
                if (node == null || string.IsNullOrEmpty(node.nodeId) || node.sourceText == null ||
                    !ids.Contains(node.backgroundId) || map.byId.ContainsKey(node.nodeId))
                    throw new ArgumentException("Invalid or duplicate background node.");
                if (node.crop != null && node.crop.Length != 0 &&
                    (node.crop.Length != 4 || node.crop[0] < 0 || node.crop[1] < 0 || node.crop[2] <= 0 || node.crop[3] <= 0 ||
                    node.crop[0] + node.crop[2] > 640 || node.crop[1] + node.crop[3] > 360))
                    throw new ArgumentException("Invalid background crop: " + node.nodeId);
                var previous = -1;
                foreach (var e in node.events ?? Array.Empty<NarrativeBackgroundEvent>())
                {
                    var end = e.sourceUtf16EndExclusive;
                    if (end < previous || end < 1 || end > node.sourceText.Length || string.IsNullOrEmpty(e.exactPhrase) ||
                        !node.sourceText.Substring(0, end).EndsWith(e.exactPhrase, StringComparison.Ordinal) ||
                        (!string.IsNullOrEmpty(e.setBackground) && !ids.Contains(e.setBackground)) ||
                        (!string.IsNullOrEmpty(e.enableOverlay) && e.enableOverlay != "danfeng-entry-permitted") ||
                        (!string.IsNullOrEmpty(e.disableOverlay) && e.disableOverlay != "danfeng-entry-permitted"))
                        throw new ArgumentException("Invalid text event: " + node.nodeId);
                    previous = end;
                }
                foreach (var outcome in node.outcomes ?? Array.Empty<NarrativeBackgroundOutcome>())
                    if (outcome == null || string.IsNullOrEmpty(outcome.outcome) || !ids.Contains(outcome.backgroundId))
                        throw new ArgumentException("Invalid outcome background: " + node.nodeId);
                map.byId.Add(node.nodeId, node);
            }
            return map;
        }

        public bool TryFind(NarrativeNode node, out NarrativeBackgroundNode mapped)
        {
            mapped = null;
            // Exact text binding prevents stale reveal offsets after a later script revision.
            return node != null && node.id != null && byId.TryGetValue(node.id, out mapped) && mapped.sourceText == node.text;
        }
    }

    public readonly struct NarrativeBackgroundFrame
    {
        public readonly string BackgroundId, TransitionKind;
        public readonly bool EntryPermitted;
        public readonly Rect Crop;
        public bool HasCrop => Crop.width > 0 && Crop.height > 0;
        public NarrativeBackgroundFrame(string id, bool permitted = false, Rect crop = default, string transition = "direct")
        { BackgroundId = id; EntryPermitted = permitted && id == "bg-danfeng-outer-passage"; Crop = crop; TransitionKind = transition; }
    }

    /// <summary>Rejects callbacks from old lines/generations; stores no story or save state.</summary>
    public sealed class NarrativeBackgroundProjection
    {
        private readonly NarrativeBackgroundMap map;
        private NarrativeNode node;
        private string sequence, outcome;
        private long generation = -1;
        private long minimumGeneration;
        private int visible;
        public NarrativeBackgroundFrame Current { get; private set; }
        public string NodeId => node?.id;
        public NarrativeBackgroundProjection(NarrativeBackgroundMap map) { this.map = map; }

        public void ResetProgress()
        {
            generation = -1; minimumGeneration = 0; visible = 0;
            Current = NarrativeBackgroundSelection.Resolve(map, node, sequence, outcome, 0);
        }

        public void Begin(NarrativeNode next, string sequenceId, string nextOutcome)
        {
            if (node?.id != next?.id || node?.text != next?.text || sequence != sequenceId)
            { visible = 0; minimumGeneration = generation + 1; }
            node = next; sequence = sequenceId; outcome = nextOutcome;
            Current = NarrativeBackgroundSelection.Resolve(map, node, sequence, outcome, visible);
        }

        public bool Reveal(string lineId, long nextGeneration, int visibleSourceUtf16)
        {
            if (node == null || node.id != lineId || nextGeneration < minimumGeneration || nextGeneration < generation ||
                nextGeneration == generation && visibleSourceUtf16 < visible) return false;
            generation = nextGeneration;
            visible = Math.Max(0, Math.Min(node.text.Length, visibleSourceUtf16));
            Current = NarrativeBackgroundSelection.Resolve(map, node, sequence, outcome, visible);
            return true;
        }

        public void Complete()
        {
            if (node == null) return;
            visible = node.text.Length;
            Current = NarrativeBackgroundSelection.Resolve(map, node, sequence, outcome, visible);
        }
    }

    /// <summary>Pure presentation projection. Every call rebuilds from the node's own initial state.</summary>
    public static class NarrativeBackgroundSelection
    {
        public static NarrativeBackgroundFrame Resolve(NarrativeBackgroundMap map, NarrativeNode node,
            string sequenceId, string outcome, int visibleSourceUtf16)
        {
            if (map == null || !map.TryFind(node, out var data))
                return new NarrativeBackgroundFrame(ResolveContext(node?.context, sequenceId) ?? "bg-teahouse-current");
            var id = data.backgroundId;
            foreach (var candidate in data.outcomes ?? Array.Empty<NarrativeBackgroundOutcome>())
                if (candidate.outcome == outcome) { id = candidate.backgroundId; break; }
            var lit = data.initialEntryPermitted;
            var crop = data.crop != null && data.crop.Length == 4 ? new Rect(data.crop[0], data.crop[1], data.crop[2], data.crop[3]) : default;
            var transition = "direct";
            foreach (var e in data.events ?? Array.Empty<NarrativeBackgroundEvent>())
            {
                if (e.sourceUtf16EndExclusive > visibleSourceUtf16) break;
                if (!string.IsNullOrEmpty(e.setBackground)) { id = e.setBackground; crop = default; }
                if (!string.IsNullOrEmpty(e.enableOverlay)) lit = true;
                if (!string.IsNullOrEmpty(e.disableOverlay)) lit = false;
                transition = string.IsNullOrEmpty(e.transition) ? "direct" : e.transition;
            }
            return new NarrativeBackgroundFrame(id, lit, crop, transition);
        }

        public static int VisibleSourceLength(string raw, string displayed, int visibleDisplayedUtf16)
        {
            if (string.IsNullOrEmpty(raw) || displayed == null) return 0;
            // Supports both formal body-only text and legacy "speaker\n（body）" text.
            var start = displayed.IndexOf(raw, StringComparison.Ordinal);
            return start < 0 ? 0 : Math.Max(0, Math.Min(raw.Length, visibleDisplayedUtf16 - start));
        }

        public static string ResolveContext(string context, string sequenceId)
        {
            switch (context)
            {
                case "当下 · 黎明前 · 终南山旧路": return "bg-zhongnan-old-road";
                case "当下 · 入夜 · 茶馆门前": case "当下 · 夜 · 茶馆门前": return "bg-teahouse-entrance-night";
                case "当下 · 茶馆后室": case "同一夜 · 茶馆后室与维护出口": return "teahouse-backroom-night";
                case "过去 · 茶馆灶间": return "bg-teahouse-past-daily";
                case "过去 · 西市至城南旧路": return "bg-escort-narrow-eaves";
                case "过去 · 子午道旧支线": return "bg-rana-maintenance-route";
                case "过去 · 茶馆门前与灶间": return "bg-teahouse-past-after-dispute";
                case "过去 · 白灯下": return "bg-memory-clearing-limited-view";
                case "过去 · 丹凤门外层": return "bg-danfeng-outer-passage";
                case "过去 · 被捕后的分离处": return "bg-capture-separation-door";
                case "过去 · 裂隙设施": return "bg-rift-facility-edge";
                case "当下 · 深夜 · 曲江地下": case "同一夜 · 曲江地下与茶馆": return "bg-qujiang-cooling-corridor";
                case "当下 · 天亮以后 · 茶馆": return "bg-teahouse-dawn-shared";
                case "当下 · 茶馆灶间": case "当下 · 白天至傍晚 · 茶馆": case "当下 · 傍晚 · 前堂":
                case "当下 · 茶馆桌边": case "当下 · 灶间与桌边": case "当下 · 茶馆前堂":
                case "当下 · 第二日傍晚 · 前堂": case "当下 · 第三日傍晚 · 前堂": case "当下 · 第四日傍晚 · 前堂":
                case "当下 · 茶舍": return "bg-teahouse-current";
                default: return null;
            }
        }
    }
}
