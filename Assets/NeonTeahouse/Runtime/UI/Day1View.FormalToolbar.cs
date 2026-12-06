using System.Collections.Generic;
using NeonTeahouse.UI.Production;
using UnityEngine;

namespace NeonTeahouse.UI
{
    public sealed partial class Day1View
    {
        private readonly List<FormalToolbarButtonState> formalToolbarButtons = new List<FormalToolbarButtonState>();
        private FormalToolbarTextState formalSaveStatus;
        private bool formalToolbarActive;
        private RectTransform formalToolbarTarget;
        private bool formalToolbarNarrative;
        private Vector2 formalToolbarSize = new Vector2(-1, -1);
        private int formalToolbarSpacing = -1;

        private void SetFormalToolbarActive(bool active)
        {
            if (formalServicePage != null && formalServicePage.header != null)
            {
                var background = formalServicePage.header.GetComponent<UnityEngine.UI.Image>();
                if (background != null) background.raycastTarget = false;
            }
            // The existing snapshot remains the sole owner across both formal hosts.
            // Incoming narrative availability is computed before the service reference swap.
            var narrative = FormalNarrativeActive;
            var wanted = active || narrative;
            var bounds = narrative ? formalNarrativePage.toolbarBounds : formalServicePage != null ? formalServicePage.toolbarBounds : null;
            var statusBounds = narrative ? formalNarrativePage.saveStatusBounds : formalServicePage != null ? formalServicePage.saveStatusBounds : null;
            var theme = narrative ? formalNarrativePage.theme : formalServicePage != null ? formalServicePage.theme : null;
            if (wanted == formalToolbarActive && (!wanted || formalToolbarTarget == bounds)) return;
            if (wanted)
            {
                if (bounds == null || statusBounds == null || theme == null) return;
                if (!formalToolbarActive)
                {
                    foreach (var button in new[] { topMenuButton, topSaveButton, topResetButton, settingsButton })
                        if (button != null) formalToolbarButtons.Add(new FormalToolbarButtonState(button));
                    // Capture all sibling indices before moving the first object.
                    if (saveStateText != null) formalSaveStatus = new FormalToolbarTextState(saveStateText);
                }
                foreach (var saved in formalToolbarButtons) saved.Adopt(bounds, theme);
                if (saveStateText != null)
                {
                    saveStateText.transform.SetParent(statusBounds, false);
                    Stretch(saveStateText.rectTransform, 4, 2, 4, 2);
                    saveStateText.rectTransform.localScale = Vector3.one;
                    saveStateText.rectTransform.localRotation = Quaternion.identity;
                    SetFormalToolbarText(saveStateText, theme, TextAnchor.MiddleCenter);
                    saveStateText.color = theme.neonCyan;
                }
                formalToolbarActive = true; formalToolbarTarget = bounds; formalToolbarNarrative = narrative;
                formalToolbarSize = new Vector2(-1, -1);
                RefreshFormalToolbarLayout();
                return;
            }
            var restorations = new List<KeyValuePair<int, System.Action>>();
            foreach (var saved in formalToolbarButtons)
                restorations.Add(new KeyValuePair<int, System.Action>(saved.Rect.Sibling, saved.Restore));
            if (formalSaveStatus != null)
                restorations.Add(new KeyValuePair<int, System.Action>(formalSaveStatus.Sibling, formalSaveStatus.Restore));
            restorations.Sort((a, b) => a.Key.CompareTo(b.Key));
            foreach (var entry in restorations) entry.Value();
            formalToolbarButtons.Clear(); formalSaveStatus = null;
            formalToolbarActive = false; formalToolbarTarget = null; formalToolbarNarrative = false;
        }

        private void RefreshFormalToolbarLayout()
        {
            if (!formalToolbarActive)
            {
                if (FormalServiceActive || FormalNarrativeActive) SetFormalToolbarActive(FormalServiceActive);
                return;
            }
            if (formalToolbarTarget == null) return;
            var size = formalToolbarTarget.rect.size;
            var spacing = Mathf.Max(0, formalToolbarNarrative ? formalNarrativePage.toolbarGap : formalServicePage.toolbarGap);
            if (size == formalToolbarSize && spacing == formalToolbarSpacing) return;
            formalToolbarSize = size; formalToolbarSpacing = spacing;
            var count = formalToolbarButtons.Count;
            if (count == 0) return;
            var available = Mathf.Max(count, Mathf.FloorToInt(size.x) - spacing * (count - 1));
            var height = Mathf.Max(1, Mathf.FloorToInt(size.y));
            for (var i = 0; i < count; i++)
            {
                var left = Mathf.FloorToInt(i * available / (float)count);
                var right = Mathf.FloorToInt((i + 1) * available / (float)count);
                var rect = (RectTransform)formalToolbarButtons[i].Button.transform;
                SetTopLeft(rect, left + i * spacing, 0, right - left, height);
                rect.localScale = Vector3.one; rect.localRotation = Quaternion.identity;
            }
        }

        private static void SetFormalToolbarText(UnityEngine.UI.Text text, GameUITheme theme, TextAnchor anchor)
        {
            if (theme.font != null) text.font = theme.font;
            text.fontSize = theme.bodySize;
            text.color = theme.body; text.fontStyle = FontStyle.Normal; text.alignment = anchor;
            text.lineSpacing = theme.lineSpacing; text.resizeTextForBestFit = false;
            text.supportRichText = false; text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Wrap; text.verticalOverflow = VerticalWrapMode.Truncate;
        }

        private sealed class FormalToolbarRectState
        {
            private readonly RectTransform rect;
            private readonly Transform parent;
            private readonly Vector2 anchorMin, anchorMax, pivot, size;
            private readonly Vector3 position, scale;
            private readonly Quaternion rotation;
            public readonly int Sibling;
            public FormalToolbarRectState(RectTransform target)
            {
                rect = target; parent = target.parent; Sibling = target.GetSiblingIndex();
                anchorMin = target.anchorMin; anchorMax = target.anchorMax; pivot = target.pivot;
                size = target.sizeDelta; position = target.anchoredPosition3D; scale = target.localScale; rotation = target.localRotation;
            }
            public void Restore()
            {
                if (rect == null) return;
                rect.SetParent(parent, false); rect.SetSiblingIndex(Sibling);
                rect.anchorMin = anchorMin; rect.anchorMax = anchorMax; rect.pivot = pivot;
                rect.sizeDelta = size; rect.anchoredPosition3D = position; rect.localScale = scale; rect.localRotation = rotation;
            }
        }

        private sealed class FormalToolbarTextState
        {
            private readonly UnityEngine.UI.Text text;
            private readonly FormalToolbarRectState rect;
            private readonly Font font;
            private readonly int size, bestMin, bestMax;
            private readonly Color color;
            private readonly FontStyle style;
            private readonly TextAnchor alignment;
            private readonly float lineSpacing;
            private readonly bool bestFit, richText, raycast;
            private readonly HorizontalWrapMode horizontal;
            private readonly VerticalWrapMode vertical;
            public int Sibling => rect.Sibling;
            public FormalToolbarTextState(UnityEngine.UI.Text target)
            {
                text = target; rect = new FormalToolbarRectState(target.rectTransform); font = target.font;
                size = target.fontSize; bestMin = target.resizeTextMinSize; bestMax = target.resizeTextMaxSize;
                color = target.color; style = target.fontStyle; alignment = target.alignment; lineSpacing = target.lineSpacing;
                bestFit = target.resizeTextForBestFit; richText = target.supportRichText; raycast = target.raycastTarget;
                horizontal = target.horizontalOverflow; vertical = target.verticalOverflow;
            }
            public void Restore()
            {
                if (text == null) return;
                rect.Restore(); text.font = font; text.fontSize = size; text.color = color; text.fontStyle = style;
                text.alignment = alignment; text.lineSpacing = lineSpacing; text.resizeTextForBestFit = bestFit;
                text.resizeTextMinSize = bestMin; text.resizeTextMaxSize = bestMax;
                text.supportRichText = richText; text.raycastTarget = raycast;
                text.horizontalOverflow = horizontal; text.verticalOverflow = vertical;
                // Keep the current save-status text. Reverting layout must not revert a successful save.
            }
        }

        private sealed class FormalToolbarButtonState
        {
            public readonly UnityEngine.UI.Button Button;
            public readonly FormalToolbarRectState Rect;
            private readonly UnityEngine.UI.Image image;
            private readonly Sprite sprite, overrideSprite;
            private readonly UnityEngine.UI.Image.Type imageType;
            private readonly Color imageColor, rendererColor;
            private readonly UnityEngine.UI.ColorBlock colors;
            private readonly UnityEngine.UI.SpriteState spriteState;
            private readonly UnityEngine.UI.Selectable.Transition transition;
            private readonly FormalToolbarTextState labelState;
            private readonly UnityEngine.UI.Text label;
            private readonly GuiButtonMotion motion;
            private readonly Day1FocusRing focus;
            private readonly UnityEngine.UI.Outline outline;
            private readonly bool motionEnabled, focusEnabled, outlineEnabled;
            private FormalPixelBorder border;

            public FormalToolbarButtonState(UnityEngine.UI.Button button)
            {
                Button = button;
                motion = button.GetComponent<GuiButtonMotion>(); motionEnabled = motion != null && motion.enabled;
                if (motion != null) motion.enabled = false;
                focus = button.GetComponent<Day1FocusRing>(); focusEnabled = focus != null && focus.enabled;
                if (focus != null) focus.enabled = false;
                outline = button.GetComponent<UnityEngine.UI.Outline>(); outlineEnabled = outline != null && outline.enabled;
                if (outline != null) outline.enabled = false;
                Rect = new FormalToolbarRectState((RectTransform)button.transform);
                label = button.GetComponentInChildren<UnityEngine.UI.Text>(true);
                if (label != null) labelState = new FormalToolbarTextState(label);
                image = button.GetComponent<UnityEngine.UI.Image>();
                if (image != null) { sprite = image.sprite; overrideSprite = image.overrideSprite; imageType = image.type; imageColor = image.color; rendererColor = image.canvasRenderer.GetColor(); }
                colors = button.colors; spriteState = button.spriteState; transition = button.transition;
            }
            public void Adopt(RectTransform parent, GameUITheme theme)
            {
                Button.transform.SetParent(parent, false);
                if (image != null) { image.sprite = null; image.type = UnityEngine.UI.Image.Type.Simple; image.color = Color.white; }
                Button.transition = UnityEngine.UI.Selectable.Transition.ColorTint;
                if (image != null) image.overrideSprite = null;
                var tint = Button.colors;
                tint.normalColor = theme.UtilityIdleColor;
                tint.highlightedColor = tint.pressedColor = tint.selectedColor = theme.button;
                tint.disabledColor = theme.panel; tint.fadeDuration = .1f; tint.colorMultiplier = 1; Button.colors = tint;
                if (label != null)
                {
                    Stretch(label.rectTransform, 4, 4, 4, 4);
                    label.rectTransform.localScale = Vector3.one; label.rectTransform.localRotation = Quaternion.identity;
                    SetFormalToolbarText(label, theme, TextAnchor.MiddleCenter);
                }
                var existing = Button.transform.Find("FormalToolbarBorder");
                if (existing != null) border = existing.GetComponent<FormalPixelBorder>();
                if (border == null)
                {
                    var node = new GameObject("FormalToolbarBorder", typeof(RectTransform), typeof(CanvasRenderer));
                    node.transform.SetParent(Button.transform, false);
                    border = node.AddComponent<FormalPixelBorder>();
                    Stretch((RectTransform)node.transform, 0, 0, 0, 0);
                }
                border.theme = theme; border.tier = FormalButtonTier.UtilityChip; border.raycastTarget = false; border.gameObject.SetActive(true);
            }
            public void Restore()
            {
                if (Button == null) return;
                if (border != null) border.gameObject.SetActive(false);
                Rect.Restore();
                if (labelState != null) labelState.Restore();
                Button.transition = transition; Button.spriteState = spriteState; Button.colors = colors;
                if (image != null) { image.sprite = sprite; image.overrideSprite = overrideSprite; image.type = imageType; image.color = imageColor; image.canvasRenderer.SetColor(rendererColor); }
                if (focus != null) focus.enabled = focusEnabled;
                if (outline != null) outline.enabled = outlineEnabled;
                if (motion != null) motion.enabled = motionEnabled;
            }
        }
    }
}
