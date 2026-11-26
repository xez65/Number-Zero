using UnityEngine;

namespace NeonTeahouse.UI.Production
{
    /// <summary>Scrolls the existing multiline InputField without replacing draft listeners or submitted text.</summary>
    public sealed class JournalScrollViewport : MonoBehaviour
    {
        private UnityEngine.UI.InputField input;
        private UnityEngine.UI.ScrollRect scroll;
        private string measuredText;
        private float measuredWidth = -1;
        private int previousCaret = -1;
        private bool dirty;
        private readonly TextGenerator caretGenerator = new TextGenerator();

        public void Bind(UnityEngine.UI.InputField source, UnityEngine.UI.ScrollRect owner, GameUITheme theme)
        {
            if (input == source && scroll == owner) return;
            if (input != null) input.onValueChanged.RemoveListener(OnTextChanged);
            input = source; scroll = owner;
            input.onValueChanged.AddListener(OnTextChanged);
            input.lineType = UnityEngine.UI.InputField.LineType.MultiLineNewline;
            input.transition = UnityEngine.UI.Selectable.Transition.None;
            var image = input.GetComponent<UnityEngine.UI.Image>();
            if (image != null) { image.sprite = null; image.overrideSprite = null; image.color = theme.ink; image.raycastTarget = true; }
            ConfigureText(input.textComponent, theme, theme.body);
            ConfigureText(input.placeholder as UnityEngine.UI.Text, theme, theme.body * new Color(1, 1, 1, .65f));
            input.customCaretColor = true; input.caretColor = theme.gold; input.selectionColor = new Color(.84f, .64f, .34f, .35f);
            dirty = true; Refresh();
        }

        private static void ConfigureText(UnityEngine.UI.Text text, GameUITheme theme, Color color)
        {
            if (text == null) return;
            text.font = theme.font; text.fontSize = 12; text.fontStyle = FontStyle.Normal; text.color = color;
            text.lineSpacing = theme.lineSpacing; text.alignment = TextAnchor.UpperLeft;
            text.supportRichText = false; text.resizeTextForBestFit = false;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Wrap; text.verticalOverflow = VerticalWrapMode.Truncate;
            FormalUtilityPage.Fill(text.rectTransform); text.rectTransform.offsetMin = new Vector2(8, 8); text.rectTransform.offsetMax = new Vector2(-8, -8);
        }

        private void OnTextChanged(string _) { dirty = true; Refresh(); }
        private void LateUpdate() => Refresh();
        private void OnDestroy() { if (input != null) input.onValueChanged.RemoveListener(OnTextChanged); ((System.IDisposable)caretGenerator).Dispose(); }

        public void Refresh()
        {
            if (input == null || scroll == null || scroll.viewport == null) return;
            var rect = (RectTransform)input.transform;
            var width = scroll.viewport.rect.width;
            if (width < 24) return;
            if (dirty || measuredText != input.text || !Mathf.Approximately(measuredWidth, width))
            {
                var settings = input.textComponent.GetGenerationSettings(new Vector2(width - 16, 0));
                var height = input.textComponent.cachedTextGeneratorForLayout.GetPreferredHeight(input.text + "\n", settings) / input.textComponent.pixelsPerUnit;
                rect.sizeDelta = new Vector2(0, Mathf.Max(scroll.viewport.rect.height, Mathf.Ceil(height) + 24));
                measuredText = input.text; measuredWidth = width; dirty = false;
                if (input.isFocused) previousCaret = -1;
            }
            if (input.isFocused && previousCaret != input.caretPosition)
            { previousCaret = input.caretPosition; RevealCaret(); }
        }

        private void RevealCaret()
        {
            var text = input.textComponent;
            var settings = text.GetGenerationSettings(text.rectTransform.rect.size);
            settings.verticalOverflow = VerticalWrapMode.Overflow; settings.generateOutOfBounds = true;
            caretGenerator.Populate(input.text + " ", settings);
            var lines = caretGenerator.lines;
            if (lines.Count == 0) return;
            var line = 0;
            for (var i = 1; i < lines.Count && lines[i].startCharIdx <= input.caretPosition; i++) line = i;
            var top = 8 + (lines[0].topY - lines[line].topY) / text.pixelsPerUnit;
            var bottom = top + Mathf.Max(16, lines[line].height / text.pixelsPerUnit);
            var content = scroll.content; var visible = scroll.viewport.rect.height;
            var offset = content.anchoredPosition.y;
            if (top < offset + 4) offset = Mathf.Max(0, top - 4);
            else if (bottom > offset + visible - 4) offset = bottom - visible + 4;
            content.anchoredPosition = new Vector2(0, Mathf.Clamp(offset, 0, Mathf.Max(0, content.rect.height - visible)));
            scroll.StopMovement();
        }
    }
}
