using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonTeahouse.UI.Production
{
    public enum FormalUtilityPageKind { MainMenu, Settings }

    [Serializable]
    public sealed class FormalUtilitySlot
    {
        public string id;
        public RectTransform rect;
        public int fontSize = 12;
        public TextAnchor alignment = TextAnchor.MiddleLeft;
    }

    /// <summary>Authored presentation slots. Existing controls and their listeners remain owned by Day1View.</summary>
    public sealed class FormalUtilityPage : MonoBehaviour
    {
        public FormalUtilityPageKind kind;
        public GameUITheme theme;
        public FormalUtilitySlot[] slots = Array.Empty<FormalUtilitySlot>();
        public RectTransform audioArea;
        public RectTransform audioLayout;
        private readonly HashSet<Component> adopted = new HashSet<Component>();

        public FormalUtilitySlot Find(string id)
        {
            foreach (var slot in slots) if (slot != null && slot.id == id) return slot;
            return null;
        }

        public bool Validate(out string error)
        {
            if (theme == null || theme.font == null) { error = "菜单或设置缺少正式主题及字体。"; return false; }
            var names = new HashSet<string>(StringComparer.Ordinal);
            foreach (var slot in slots)
                if (slot == null || string.IsNullOrEmpty(slot.id) || slot.rect == null || !names.Add(slot.id))
                { error = "菜单或设置的布局槽不完整或重名。"; return false; }
            var required = kind == FormalUtilityPageKind.MainMenu
                ? new[] { "title", "tagline", "newGame", "continue", "saveHint", "story", "cabinet", "settings" }
                : new[] { "title", "close", "autoLabel", "autoToggle", "tipsLabel", "tipsToggle", "motionLabel", "motionToggle", "modeCaption", "modeFrame", "modeCubism", "modeStatic", "danger", "clear" };
            foreach (var id in required) if (!names.Contains(id)) { error = "缺少布局槽：" + id; return false; }
            if (kind == FormalUtilityPageKind.Settings && (audioArea == null || audioLayout == null))
            { error = "设置页缺少声音区布局。"; return false; }
            error = null; return true;
        }

        public bool Adopt(string id, Component control)
        {
            if (control == null || adopted.Contains(control)) return false;
            var slot = Find(id);
            if (slot?.rect == null) throw new InvalidOperationException("Missing formal page slot: " + id);
            var rect = control.transform as RectTransform;
            if (rect == null) throw new InvalidOperationException("Formal page controls must use RectTransform.");
            rect.SetParent(slot.rect, false); Fill(rect);
            Style(control.gameObject, slot.fontSize, slot.alignment);
            if (kind == FormalUtilityPageKind.MainMenu)
            {
                var logoMotion = GetComponent<FormalTitleLogoMotion>();
                if (logoMotion == null) logoMotion = FormalTitleLogoMotion.Attach(this);
                var txt = control.GetComponent<UnityEngine.UI.Text>();
                if (txt != null)
                {
                    if (id == "title")
                        txt.color = (logoMotion != null && logoMotion.HasLoadedSprites) ? new Color(1f, 1f, 1f, 0f) : theme.gold;
                    else if (id == "tagline")
                        txt.color = theme.body;
                    else if (id == "saveHint")
                        txt.color = theme.secondary;
                }
                var btn = control.GetComponent<UnityEngine.UI.Button>();
                if (btn != null)
                {
                    if (id == "newGame") ApplyPrimaryCtaStyle(btn);
                    else if (id == "quit") ApplyUtilityChipStyle(btn);
                }
            }
            if (kind == FormalUtilityPageKind.Settings)
            {
                var btn = control.GetComponent<UnityEngine.UI.Button>();
                if (btn != null && id == "close") ApplyUtilityChipStyle(btn);
            }
            if (id == "clear") ApplyDangerButtonStyle(control.GetComponent<UnityEngine.UI.Button>());
            control.gameObject.SetActive(true);
            adopted.Add(control);
            return true;
        }

        private void ApplyPrimaryCtaStyle(UnityEngine.UI.Button button)
        {
            if (button == null || theme == null) return;
            var colors = button.colors;
            colors.normalColor = theme.CinnabarColor;
            colors.highlightedColor = colors.selectedColor = colors.pressedColor = theme.CinnabarHoverColor;
            colors.disabledColor = theme.panel;
            button.colors = colors;
            var border = button.GetComponentInChildren<FormalPixelBorder>(true);
            if (border != null) border.tier = FormalButtonTier.PrimaryCta;
            var label = button.GetComponentInChildren<UnityEngine.UI.Text>(true);
            if (label != null) label.color = theme.IvoryColor;
        }

        private void ApplyUtilityChipStyle(UnityEngine.UI.Button button)
        {
            if (button == null || theme == null) return;
            var colors = button.colors;
            colors.normalColor = theme.UtilityIdleColor;
            colors.highlightedColor = colors.selectedColor = colors.pressedColor = theme.button;
            colors.disabledColor = theme.panel;
            button.colors = colors;
            var border = button.GetComponentInChildren<FormalPixelBorder>(true);
            if (border != null) border.tier = FormalButtonTier.UtilityChip;
        }

        private static void ApplyDangerButtonStyle(UnityEngine.UI.Button button)
        {
            if (button == null) return;
            var colors = button.colors;
            colors.normalColor = new Color32(72, 24, 28, 255);
            colors.highlightedColor = colors.selectedColor = colors.pressedColor = new Color32(118, 36, 40, 255);
            colors.disabledColor = new Color32(48, 22, 24, 255);
            button.colors = colors;
            var border = button.GetComponentInChildren<FormalPixelBorder>(true);
            if (border != null) border.isDanger = true;
        }

        public void ApplyAudioLayout(Component audioPanel)
        {
            if (audioPanel == null || adopted.Contains(audioPanel)) return;
            audioPanel.transform.SetParent(audioArea, false);
            Fill((RectTransform)audioPanel.transform);
            // Keep the audio controller's original direct children: OnDisable still flushes the
            // same service, existing public controls and tests still resolve the same objects.
            foreach (RectTransform template in audioLayout)
            {
                var child = audioPanel.transform.Find(template.name) as RectTransform;
                if (child == null) throw new InvalidOperationException("Missing device audio control: " + template.name);
                child.anchorMin = template.anchorMin; child.anchorMax = template.anchorMax; child.pivot = template.pivot;
                child.anchoredPosition = template.anchoredPosition; child.sizeDelta = template.sizeDelta;
                child.localScale = Vector3.one; child.localRotation = Quaternion.identity;
                Style(child.gameObject, 12, child.name.StartsWith("AudioValue", StringComparison.Ordinal)
                    ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft);
            }
            adopted.Add(audioPanel);
        }

        public void Style(GameObject control, int fontSize, TextAnchor alignment)
        {
            var oldFocus = control.GetComponent<Day1FocusRing>(); if (oldFocus != null) oldFocus.enabled = false;
            var oldOutline = control.GetComponent<UnityEngine.UI.Outline>(); if (oldOutline != null) oldOutline.enabled = false;
            foreach (var text in control.GetComponentsInChildren<UnityEngine.UI.Text>(true))
            {
                text.font = theme.font; text.fontSize = fontSize; text.color = theme.body;
                text.fontStyle = FontStyle.Normal; text.lineSpacing = theme.lineSpacing;
                text.resizeTextForBestFit = false; text.supportRichText = false;
                text.horizontalOverflow = HorizontalWrapMode.Wrap; text.verticalOverflow = VerticalWrapMode.Truncate;
                text.raycastTarget = false; text.enabled = true;
                text.alignment = text.transform == control.transform ? alignment : TextAnchor.MiddleCenter;
            }
            var button = control.GetComponent<UnityEngine.UI.Button>();
            if (button != null)
            {
                var image = button.targetGraphic as UnityEngine.UI.Image;
                if (image != null) { image.sprite = null; image.type = UnityEngine.UI.Image.Type.Simple; image.color = Color.white; }
                button.transition = UnityEngine.UI.Selectable.Transition.ColorTint;
                // SpriteSwap keeps its last highlighted/disabled sprite in overrideSprite.
                // Clear it after changing the transition so the new tint uses a plain surface.
                if (image != null) image.overrideSprite = null;
                var colors = button.colors;
                colors.normalColor = theme.ButtonIdleColor; colors.disabledColor = theme.panel;
                colors.highlightedColor = colors.selectedColor = colors.pressedColor = theme.button;
                colors.colorMultiplier = 1; colors.fadeDuration = .1f; button.colors = colors;
                var label = button.GetComponentInChildren<UnityEngine.UI.Text>(true);
                if (label != null) { Fill(label.rectTransform); label.rectTransform.offsetMin = new Vector2(4, 3); label.rectTransform.offsetMax = new Vector2(-4, -3); }
                foreach (var motion in button.GetComponents<GuiButtonMotion>()) motion.enabled = false;
                AddBorder(button.transform);
            }
            var toggle = control.GetComponent<UnityEngine.UI.Toggle>();
            if (toggle != null)
            {
                toggle.transition = UnityEngine.UI.Selectable.Transition.None;
                var background = toggle.targetGraphic as UnityEngine.UI.Image;
                if (background != null) { background.sprite = null; background.overrideSprite = null; background.color = theme.ink; }
                if (toggle.graphic != null)
                {
                    var mark = toggle.graphic as UnityEngine.UI.Image;
                    if (mark != null) { mark.sprite = null; mark.overrideSprite = null; }
                    toggle.graphic.color = theme.gold;
                    Fill(toggle.graphic.rectTransform);
                    toggle.graphic.rectTransform.offsetMin = new Vector2(6, 6); toggle.graphic.rectTransform.offsetMax = new Vector2(-6, -6);
                }
                AddBorder(toggle.transform);
            }
            var slider = control.GetComponent<UnityEngine.UI.Slider>();
            if (slider != null)
            {
                slider.transition = UnityEngine.UI.Selectable.Transition.None;
                foreach (var image in slider.GetComponentsInChildren<UnityEngine.UI.Image>(true))
                { image.sprite = null; image.overrideSprite = null; image.type = UnityEngine.UI.Image.Type.Simple; image.color = new Color32(54, 42, 36, 255); }
                if (slider.fillRect != null)
                {
                    var fillImage = slider.fillRect.GetComponent<UnityEngine.UI.Image>();
                    if (fillImage != null) fillImage.color = theme.gold;
                    if (slider.fillRect.parent is RectTransform fillArea && fillArea != slider.transform)
                        Fill(fillArea);
                    slider.fillRect.anchorMin = Vector2.zero;
                    slider.fillRect.anchorMax = new Vector2(slider.normalizedValue, 1f);
                    slider.fillRect.pivot = new Vector2(0.5f, 0.5f);
                    slider.fillRect.anchoredPosition = Vector2.zero;
                    slider.fillRect.offsetMin = Vector2.zero;
                    slider.fillRect.offsetMax = Vector2.zero;
                    slider.fillRect.sizeDelta = Vector2.zero;
                }
                if (slider.targetGraphic != null) slider.targetGraphic.color = theme.gold;
                if (slider.handleRect != null)
                {
                    if (slider.handleRect.parent is RectTransform area && area != slider.transform)
                    {
                        area.anchorMin = new Vector2(0, .5f); area.anchorMax = new Vector2(1, .5f);
                        area.pivot = new Vector2(.5f, .5f); area.anchoredPosition = Vector2.zero;
                        area.sizeDelta = new Vector2(-6, 14);
                    }
                    slider.handleRect.pivot = new Vector2(.5f, .5f);
                    slider.handleRect.sizeDelta = new Vector2(6, 0);
                }
                var track = slider.transform.Find("Track") as RectTransform;
                if (track != null)
                {
                    track.anchorMin = new Vector2(0, .5f); track.anchorMax = new Vector2(1, .5f);
                    track.pivot = new Vector2(.5f, .5f); track.anchoredPosition = Vector2.zero;
                    track.sizeDelta = new Vector2(0, 3);
                }
                AddBorder(slider.transform);
            }
        }

        private void AddBorder(Transform parent)
        {
            var existing = parent.Find("FormalUtilityBorder");
            var border = existing != null ? existing.GetComponent<FormalPixelBorder>() : null;
            if (border == null)
            {
                var child = new GameObject("FormalUtilityBorder", typeof(RectTransform), typeof(CanvasRenderer), typeof(FormalPixelBorder));
                child.transform.SetParent(parent, false); Fill((RectTransform)child.transform);
                border = child.GetComponent<FormalPixelBorder>();
            }
            border.theme = theme; border.raycastTarget = false;
        }

        public static void Fill(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.pivot = new Vector2(.5f, .5f);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            rect.localScale = Vector3.one; rect.localRotation = Quaternion.identity;
        }
    }
}
