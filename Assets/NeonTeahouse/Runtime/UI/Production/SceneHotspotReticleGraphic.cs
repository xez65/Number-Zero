using UnityEngine;
using UnityEngine.UI;

namespace NeonTeahouse.UI.Production
{
    /// <summary>
    /// Crisp 16-bit pixel corner viewfinder brackets and pulsing indicator diamond for
    /// interactive Front Hall scene hotspots.
    /// </summary>
    [DisallowMultipleComponent, RequireComponent(typeof(CanvasRenderer))]
    public sealed class SceneHotspotReticleGraphic : MaskableGraphic
    {
        private bool hovered;
        private bool discovered;
        private float pulse;

        private static readonly Color32 AmberFocus = new Color32(230, 168, 86, 255);
        private static readonly Color32 CyanIdle = new Color32(99, 199, 193, 210);
        private static readonly Color32 DiscoveredSage = new Color32(146, 182, 160, 160);

        public void SetVisual(bool isHovered, bool isDiscovered, float phase01)
        {
            hovered = isHovered;
            discovered = isDiscovered;
            pulse = phase01;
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
            var r = rectTransform.rect;
            if (r.width < 8f || r.height < 8f) return;

            var c = hovered ? AmberFocus : (discovered ? DiscoveredSage : CyanIdle);
            var alphaScale = hovered ? 1f : (discovered ? 0.55f : (0.50f + 0.45f * pulse));
            c.a = (byte)Mathf.RoundToInt(c.a * alphaScale);

            var arm = hovered ? 7f : 4f;
            var t = 1f;
            if (hovered)
            {
                // All four crisp corner brackets
                AddQuad(vh, r.xMin, r.yMax - t, r.xMin + arm, r.yMax, c);
                AddQuad(vh, r.xMin, r.yMax - arm, r.xMin + t, r.yMax, c);

                AddQuad(vh, r.xMax - arm, r.yMax - t, r.xMax, r.yMax, c);
                AddQuad(vh, r.xMax - t, r.yMax - arm, r.xMax, r.yMax, c);

                AddQuad(vh, r.xMin, r.yMin, r.xMin + arm, r.yMin + t, c);
                AddQuad(vh, r.xMin, r.yMin, r.xMin + t, r.yMin + arm, c);

                AddQuad(vh, r.xMax - arm, r.yMin, r.xMax, r.yMin + t, c);
                AddQuad(vh, r.xMax - t, r.yMin, r.xMax, r.yMin + arm, c);
            }

            // Center-top subtle pixel indicator pip
            var cx = Mathf.Round(r.center.x);
            var cy = Mathf.Round(r.yMax - 4f);
            var s = hovered ? 2f : 1f;
            AddQuad(vh, cx - s, cy - s, cx + s, cy + s, c);
            if (!discovered && !hovered)
            {
                var ring = c;
                ring.a = (byte)Mathf.RoundToInt(110f * pulse);
                AddQuad(vh, cx - 3f, cy - 1f, cx - 2f, cy + 1f, ring);
                AddQuad(vh, cx + 2f, cy - 1f, cx + 3f, cy + 1f, ring);
                AddQuad(vh, cx - 1f, cy - 3f, cx + 1f, cy - 2f, ring);
                AddQuad(vh, cx - 1f, cy + 2f, cx + 1f, cy + 3f, ring);
            }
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
