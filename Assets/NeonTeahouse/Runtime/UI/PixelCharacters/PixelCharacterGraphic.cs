using UnityEngine;
using UnityEngine.UI;

namespace NeonTeahouse.UI
{
    /// <summary>A point-sampled texture region within a fixed logical character canvas.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class PixelCharacterGraphic : MaskableGraphic
    {
        private Texture2D texture;
        private Rect source, destination;
        private Vector2 canvasSize = new Vector2(256, 224);
        public override Texture mainTexture => texture != null ? texture : Texture2D.whiteTexture;

        public void SetRegion(Texture2D value, Rect from, Rect to, Vector2 logicalSize)
        {
            if (texture == value && source == from && destination == to && canvasSize == logicalSize) return;
            var materialChanged = texture != value;
            texture = value;
            source = from;
            destination = to;
            canvasSize = logicalSize;
            if (materialChanged) SetMaterialDirty();
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper helper)
        {
            helper.Clear();
            if (texture == null || source.width <= 0 || source.height <= 0 || canvasSize.x <= 0 || canvasSize.y <= 0) return;
            var rect = rectTransform.rect;
            var x0 = rect.xMin + destination.xMin * rect.width / canvasSize.x;
            var x1 = rect.xMin + destination.xMax * rect.width / canvasSize.x;
            var y0 = rect.yMax - destination.yMax * rect.height / canvasSize.y;
            var y1 = rect.yMax - destination.yMin * rect.height / canvasSize.y;
            var u0 = source.xMin / texture.width;
            var u1 = source.xMax / texture.width;
            var v0 = 1 - source.yMax / texture.height;
            var v1 = 1 - source.yMin / texture.height;
            helper.AddVert(new Vector3(x0, y0), color, new Vector2(u0, v0));
            helper.AddVert(new Vector3(x0, y1), color, new Vector2(u0, v1));
            helper.AddVert(new Vector3(x1, y1), color, new Vector2(u1, v1));
            helper.AddVert(new Vector3(x1, y0), color, new Vector2(u1, v0));
            helper.AddTriangle(0, 1, 2);
            helper.AddTriangle(2, 3, 0);
        }
    }
}
