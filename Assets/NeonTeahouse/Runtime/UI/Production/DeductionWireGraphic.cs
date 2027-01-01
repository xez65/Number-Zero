using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace NeonTeahouse.UI.Production
{
    /// <summary>
    /// Draws pixel-stepped quadratic Bezier glowing red/gold yarn threads between pinned
    /// evidence cards on the Backroom Deduction Pinboard.
    /// </summary>
    [DisallowMultipleComponent, RequireComponent(typeof(CanvasRenderer))]
    public sealed class DeductionWireGraphic : MaskableGraphic
    {
        public struct WireEdge
        {
            public Vector2 A;
            public Vector2 B;
            public bool Solved;
        }

        private readonly List<WireEdge> edges = new List<WireEdge>();
        private bool hasPreview;
        private Vector2 previewA, previewB;

        private static readonly Color32 RedYarn = new Color32(198, 68, 62, 240);
        private static readonly Color32 SolvedGold = new Color32(238, 186, 92, 255);
        private static readonly Color32 PinHead = new Color32(246, 224, 152, 255);

        public int EdgeCount => edges.Count;
        public int LastVertexCount { get; private set; }

        public void SetEdges(IReadOnlyList<WireEdge> list, bool showPreview = false, Vector2 pA = default, Vector2 pB = default)
        {
            edges.Clear();
            if (list != null)
                for (var i = 0; i < list.Count; i++) edges.Add(list[i]);
            hasPreview = showPreview;
            previewA = pA;
            previewB = pB;
            SetVerticesDirty();
        }

        protected override void Awake()
        {
            base.Awake();
            raycastTarget = false;
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            for (var i = 0; i < edges.Count; i++)
            {
                var e = edges[i];
                var col = e.Solved ? SolvedGold : RedYarn;
                DrawBezierYarn(vh, e.A, e.B, e.Solved ? 2.2f : 1.8f, col);
                DrawPin(vh, e.A);
                DrawPin(vh, e.B);
            }
            if (hasPreview)
            {
                DrawBezierYarn(vh, previewA, previewB, 1.5f, new Color32(230, 168, 86, 175));
                DrawPin(vh, previewA);
            }
            LastVertexCount = vh.currentVertCount;
        }

        private static void DrawBezierYarn(VertexHelper vh, Vector2 a, Vector2 b, float thickness, Color32 c)
        {
            var mid = (a + b) * 0.5f;
            mid.y += Mathf.Min(14f, Vector2.Distance(a, b) * 0.10f);
            const int steps = 18;
            var prev = a;
            for (var i = 1; i <= steps; i++)
            {
                var t = i / (float)steps;
                var inv = 1f - t;
                var pt = inv * inv * a + 2f * inv * t * mid + t * t * b;
                AddSegment(vh, prev, pt, thickness, c);
                prev = pt;
            }
        }

        private static void DrawPin(VertexHelper vh, Vector2 p)
        {
            AddQuad(vh, Mathf.Round(p.x - 2f), Mathf.Round(p.y - 2f), Mathf.Round(p.x + 2f), Mathf.Round(p.y + 2f), PinHead);
        }

        private static void AddSegment(VertexHelper vh, Vector2 a, Vector2 b, float thickness, Color32 c)
        {
            var dx = b.x - a.x;
            var dy = b.y - a.y;
            var len = Mathf.Sqrt(dx * dx + dy * dy);
            if (len < 0.01f) return;
            var nx = -dy / len * (thickness * 0.5f);
            var ny = dx / len * (thickness * 0.5f);
            var idx = vh.currentVertCount;
            vh.AddVert(new Vector3(a.x + nx, a.y + ny, 0f), c, Vector2.zero);
            vh.AddVert(new Vector3(a.x - nx, a.y - ny, 0f), c, Vector2.zero);
            vh.AddVert(new Vector3(b.x - nx, b.y - ny, 0f), c, Vector2.zero);
            vh.AddVert(new Vector3(b.x + nx, b.y + ny, 0f), c, Vector2.zero);
            vh.AddTriangle(idx, idx + 1, idx + 2);
            vh.AddTriangle(idx, idx + 2, idx + 3);
        }

        private static void AddQuad(VertexHelper vh, float x0, float y0, float x1, float y1, Color32 c)
        {
            var idx = vh.currentVertCount;
            vh.AddVert(new Vector3(x0, y0, 0f), c, Vector2.zero);
            vh.AddVert(new Vector3(x0, y1, 0f), c, Vector2.zero);
            vh.AddVert(new Vector3(x1, y1, 0f), c, Vector2.zero);
            vh.AddVert(new Vector3(x1, y0, 0f), c, Vector2.zero);
            vh.AddTriangle(idx, idx + 1, idx + 2);
            vh.AddTriangle(idx, idx + 2, idx + 3);
        }
    }
}
