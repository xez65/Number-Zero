using System;
using UnityEngine;
using UnityEngine.UI;

namespace NeonTeahouse.UI
{
    /// <summary>
    /// Keeps the complete plain-text mesh and layout; only unrevealed glyph alpha changes.
    /// A prefix TextGenerator supplies the actual native glyph count, including its Unicode
    /// and newline behavior. Place this before optional Shadow/Outline effects.
    /// </summary>
    [RequireComponent(typeof(UnityEngine.UI.Text))]
    public sealed class StableDialogueRevealText : BaseMeshEffect
    {
        private UnityEngine.UI.Text target;
        private readonly TextGenerator prefixGenerator = new TextGenerator();
        private string source = "", layout = "";
        private int[] offsets = new int[1];
        private int visibleSourceLength;
        private int measuredLength = -1, measuredVertexCount;
        private Vector2 measuredSize;
        private float measuredScale;
        private Font measuredFont;
        private int measuredFontSize;

        private UnityEngine.UI.Text Target => target != null ? target : target = GetComponent<UnityEngine.UI.Text>();

        public void SetText(string authorText, string fullyLaidOutText)
        {
            authorText = authorText ?? "";
            fullyLaidOutText = fullyLaidOutText ?? "";
            if (source == authorText && layout == fullyLaidOutText && Target.text == layout) return;
            var map = new int[authorText.Length + 1];
            var sourceIndex = 0;
            var layoutIndex = 0;
            while (layoutIndex < fullyLaidOutText.Length)
            {
                if (sourceIndex < authorText.Length && fullyLaidOutText[layoutIndex] == authorText[sourceIndex])
                { sourceIndex++; layoutIndex++; map[sourceIndex] = layoutIndex; }
                else if (fullyLaidOutText[layoutIndex] == '\n') layoutIndex++;
                else throw new ArgumentException("Layout may only insert newlines; it cannot replace authoring characters.");
            }
            if (sourceIndex != authorText.Length) throw new ArgumentException("Layout lost authoring characters.");
            map[authorText.Length] = fullyLaidOutText.Length;
            source = authorText;
            layout = fullyLaidOutText;
            offsets = map;
            visibleSourceLength = Math.Min(visibleSourceLength, source.Length);
            Target.supportRichText = false;
            Target.text = layout;
            measuredLength = -1;
            Target.SetVerticesDirty();
        }

        public int LayoutOffsetForSourceLength(int utf16Length)
        {
            if (utf16Length < 0 || utf16Length > source.Length) throw new ArgumentOutOfRangeException(nameof(utf16Length));
            return offsets[utf16Length];
        }

        public void SetVisibleSourceLength(int utf16Length)
        {
            if (utf16Length < 0 || utf16Length > source.Length) throw new ArgumentOutOfRangeException(nameof(utf16Length));
            if (visibleSourceLength == utf16Length) return;
            visibleSourceLength = utf16Length;
            measuredLength = -1;
            Target.SetVerticesDirty();
        }

        public override void ModifyMesh(VertexHelper helper)
        {
            if (!IsActive() || Target.font == null || visibleSourceLength >= source.Length) return;
            var vertexCount = VisibleVertexCount();
            var vertex = new UIVertex();
            for (var i = vertexCount; i < helper.currentVertCount; i++)
            {
                helper.PopulateUIVertex(ref vertex, i);
                vertex.color.a = 0;
                helper.SetUIVertex(vertex, i);
            }
        }

        private int VisibleVertexCount()
        {
            var length = offsets[visibleSourceLength];
            if (length == 0) return 0;
            var size = Target.rectTransform.rect.size;
            var scale = Target.canvas == null ? 1f : Target.canvas.scaleFactor;
            if (measuredLength == length && measuredSize == size && measuredScale == scale &&
                measuredFont == Target.font && measuredFontSize == Target.fontSize) return measuredVertexCount;
            var settings = Target.GetGenerationSettings(size);
            settings.verticalOverflow = VerticalWrapMode.Overflow;
            prefixGenerator.Populate(layout.Substring(0, length), settings);
            // This project's Unity 6 uGUI Text uses the complete verts list (the older
            // trailing-dummy-quad subtraction no longer applies).
            measuredVertexCount = prefixGenerator.vertexCount;
            measuredLength = length; measuredSize = size; measuredScale = scale;
            measuredFont = Target.font; measuredFontSize = Target.fontSize;
            return measuredVertexCount;
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            Font.textureRebuilt += FontRebuilt;
        }

        protected override void OnDisable()
        {
            Font.textureRebuilt -= FontRebuilt;
            base.OnDisable();
        }

        private void FontRebuilt(Font font) { if (font == Target.font) measuredLength = -1; }
        protected override void OnDestroy() { ((IDisposable)prefixGenerator).Dispose(); base.OnDestroy(); }
    }
}
