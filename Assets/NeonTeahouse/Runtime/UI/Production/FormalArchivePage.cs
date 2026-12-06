using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonTeahouse.UI.Production
{
    public enum FormalArchivePageKind { Journal, Cabinet, Recap }

    /// <summary>Editable layout only. Original page roots, controls, and business listeners survive adoption.</summary>
    public sealed class FormalArchivePage : MonoBehaviour
    {
        public FormalArchivePageKind kind;
        public GameUITheme theme;
        public FormalUtilitySlot[] slots = Array.Empty<FormalUtilitySlot>();
        public UnityEngine.UI.ScrollRect scroll;
        public RectTransform notesContent;
        public FormalArchiveEntry entryTemplate;
        private readonly HashSet<Component> adopted = new HashSet<Component>();

        public FormalUtilitySlot Find(string id)
        {
            foreach (var slot in slots) if (slot != null && slot.id == id) return slot;
            return null;
        }

        public bool Validate(out string error)
        {
            if (theme == null || theme.font == null || scroll == null || scroll.viewport == null)
            { error = "手账、茶柜或回顾页缺少正式主题、字体或滚动区域。"; return false; }
            var names = new HashSet<string>(StringComparer.Ordinal);
            foreach (var slot in slots)
                if (slot == null || string.IsNullOrEmpty(slot.id) || slot.rect == null || !names.Add(slot.id))
                { error = "正式档案页面的布局槽不完整或重名。"; return false; }
            var required = kind == FormalArchivePageKind.Journal
                ? new[] { "title", "back", "save", "end", "gate", "cabinet", "status", "count" }
                : kind == FormalArchivePageKind.Cabinet ? new[] { "title", "back", "summary" } : new[] { "title", "back" };
            foreach (var id in required) if (!names.Contains(id)) { error = "缺少布局槽：" + id; return false; }
            if (kind == FormalArchivePageKind.Journal && notesContent == null)
            { error = "手账页缺少当夜提示滚动区域。"; return false; }
            if (kind != FormalArchivePageKind.Journal && (entryTemplate == null || !entryTemplate.Validate()))
            { error = "茶柜或回顾页缺少完整的列表条目预制体。"; return false; }
            error = null; return true;
        }

        public bool Adopt(string id, Component control)
        {
            if (control == null || adopted.Contains(control)) return false;
            var slot = Find(id);
            if (slot?.rect == null) throw new InvalidOperationException("Missing archive slot: " + id);
            control.transform.SetParent(slot.rect, false);
            FormalUtilityPage.Fill((RectTransform)control.transform);
            Style(control.gameObject, slot.fontSize, slot.alignment);
            var btn = control.GetComponent<UnityEngine.UI.Button>();
            if (btn != null && theme != null)
            {
                var bdr = btn.GetComponentInChildren<FormalPixelBorder>(true);
                if (id == "save" || id == "end" || id == "gate")
                {
                    if (id == "save")
                    {
                        var c = btn.colors;
                        c.normalColor = theme.CinnabarColor;
                        c.highlightedColor = c.selectedColor = c.pressedColor = theme.CinnabarHoverColor;
                        btn.colors = c;
                        if (bdr != null) bdr.tier = FormalButtonTier.PrimaryCta;
                    }
                }
                else if (id == "back")
                {
                    var c = btn.colors;
                    c.normalColor = theme.UtilityIdleColor;
                    btn.colors = c;
                    if (bdr != null) bdr.tier = FormalButtonTier.UtilityChip;
                }
            }
            control.gameObject.SetActive(true);
            adopted.Add(control); return true;
        }

        public bool AdoptNote(Component control)
        {
            if (control == null || adopted.Contains(control)) return false;
            control.transform.SetParent(notesContent, false);
            FormalUtilityPage.Fill((RectTransform)control.transform);
            Style(control.gameObject, 12, TextAnchor.UpperLeft);
            var graphic = control.GetComponent<UnityEngine.UI.Image>();
            if (graphic != null)
            {
                graphic.preserveAspect = true;
                var layout = control.GetComponent<UnityEngine.UI.LayoutElement>() ?? control.gameObject.AddComponent<UnityEngine.UI.LayoutElement>();
                layout.preferredHeight = 76; layout.flexibleHeight = 0;
            }
            adopted.Add(control); return true;
        }

        public void SetContent(RectTransform content)
        {
            content.SetParent(scroll.viewport, false);
            content.anchorMin = new Vector2(0, 1); content.anchorMax = Vector2.one; content.pivot = new Vector2(.5f, 1);
            content.anchoredPosition = Vector2.zero; content.sizeDelta = Vector2.zero;
            content.localScale = Vector3.one; content.localRotation = Quaternion.identity;
            var image = content.GetComponent<UnityEngine.UI.Image>(); if (image != null) { image.sprite = null; image.overrideSprite = null; image.color = Color.clear; image.raycastTarget = false; }
            scroll.content = content;
        }

        public void Style(GameObject control, int size, TextAnchor alignment)
        {
            var focus = control.GetComponent<Day1FocusRing>(); if (focus != null) focus.enabled = false;
            var outline = control.GetComponent<UnityEngine.UI.Outline>(); if (outline != null) outline.enabled = false;
            foreach (var text in control.GetComponentsInChildren<UnityEngine.UI.Text>(true))
            {
                text.font = theme.font; text.fontSize = size; text.fontStyle = FontStyle.Normal;
                text.color = theme.body; text.lineSpacing = theme.lineSpacing; text.supportRichText = false;
                text.resizeTextForBestFit = false; text.horizontalOverflow = HorizontalWrapMode.Wrap;
                text.verticalOverflow = VerticalWrapMode.Truncate; text.raycastTarget = false;
                text.alignment = text.transform == control.transform ? alignment : TextAnchor.MiddleCenter;
            }
            var button = control.GetComponent<UnityEngine.UI.Button>();
            if (button == null) return;
            button.transition = UnityEngine.UI.Selectable.Transition.ColorTint;
            var image = button.targetGraphic as UnityEngine.UI.Image;
            if (image != null) { image.sprite = null; image.overrideSprite = null; image.type = UnityEngine.UI.Image.Type.Simple; image.color = Color.white; }
            var colors = button.colors;
            colors.normalColor = theme.ButtonIdleColor; colors.disabledColor = theme.panel;
            colors.highlightedColor = colors.selectedColor = colors.pressedColor = theme.button;
            colors.colorMultiplier = 1; colors.fadeDuration = .1f; button.colors = colors;
            foreach (var motion in button.GetComponents<GuiButtonMotion>()) motion.enabled = false;
            var label = button.GetComponentInChildren<UnityEngine.UI.Text>(true);
            if (label != null) { FormalUtilityPage.Fill(label.rectTransform); label.rectTransform.offsetMin = new Vector2(4, 2); label.rectTransform.offsetMax = new Vector2(-4, -2); }
            var old = button.transform.Find("FormalArchiveBorder");
            var border = old != null ? old.GetComponent<FormalPixelBorder>() : null;
            if (border == null)
            {
                var node = new GameObject("FormalArchiveBorder", typeof(RectTransform), typeof(CanvasRenderer), typeof(FormalPixelBorder));
                node.transform.SetParent(button.transform, false); FormalUtilityPage.Fill((RectTransform)node.transform);
                border = node.GetComponent<FormalPixelBorder>();
            }
            border.theme = theme; border.raycastTarget = false;
        }
    }
}
