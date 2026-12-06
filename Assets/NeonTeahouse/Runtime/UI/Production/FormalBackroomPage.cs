using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace NeonTeahouse.UI.Production
{
    public enum FormalBackroomPageKind { Room, Phone, NightTeahouse }

    /// <summary>Editable display slots. The original view retains every action and state owner.</summary>
    public sealed class FormalBackroomPage : MonoBehaviour
    {
        public FormalBackroomPageKind kind;
        public GameUITheme theme;
        public FormalUtilitySlot[] slots = Array.Empty<FormalUtilitySlot>();
        public ScrollRect monologueScroll;
        public Scrollbar phoneScrollbar;
        private readonly HashSet<Component> adopted = new HashSet<Component>();
        public FormalUtilitySlot Find(string id) => Array.Find(slots, item => item != null && item.id == id);

        public bool Validate(out string reason)
        {
            if (theme?.font == null) { reason = "后室页面缺少正式主题或字体。"; return false; }
            var names = new HashSet<string>(StringComparer.Ordinal);
            foreach (var slot in slots)
                if (slot == null || string.IsNullOrEmpty(slot.id) || slot.rect == null || !names.Add(slot.id))
                { reason = "后室布局槽不完整或重名。"; return false; }
            var required = kind == FormalBackroomPageKind.Room
                ? new[] { "heading", "chapter", "monologueSpeaker", "monologue", "journal", "cabinet", "backlog", "settings", "back", "phoneEntry", "next", "menu", "save", "restart" }
                : kind == FormalBackroomPageKind.Phone
                    ? new[] { "phoneStatus", "phoneTitle", "phoneHomeHeading", "phoneMessages", "phoneForum", "phoneNotes", "phoneFeed", "phoneBack", "phoneHome", "phoneClose", "replyBar", "composer" }
                    : new[] { "note", "return" };
            foreach (var id in required) if (!names.Contains(id)) { reason = "后室缺少布局槽：" + id; return false; }
            if (kind == FormalBackroomPageKind.Room && monologueScroll == null)
            { reason = "后室缺少夜间文字滚动区域。"; return false; }
            if (kind == FormalBackroomPageKind.Phone && phoneScrollbar == null)
            { reason = "手机缺少滚动条。"; return false; }
            reason = null; return true;
        }

        public bool Adopt(string id, Component original, bool style = true)
        {
            if (original == null || adopted.Contains(original)) return false;
            var slot = Find(id) ?? throw new InvalidOperationException("Missing backroom slot " + id);
            original.transform.SetParent(slot.rect, false);
            FormalUtilityPage.Fill((RectTransform)original.transform);
            if (style) Style(original.gameObject, slot.fontSize, slot.alignment);
            ApplySlotSemantics(id, original.gameObject);
            adopted.Add(original);
            if (id == "monologue") monologueScroll.content = (RectTransform)original.transform;
            return true;
        }

        private void ApplySlotSemantics(string id, GameObject control)
        {
            if (control == null || theme == null) return;
            var text = control.GetComponent<Text>();
            if (text != null)
            {
                if (id == "heading" || id == "phoneTitle")
                {
                    text.color = theme.gold;
                    text.fontSize = 13;
                    text.alignment = TextAnchor.MiddleLeft;
                }
                else if (id == "monologueSpeaker")
                {
                    text.color = theme.gold;
                    text.alignment = TextAnchor.MiddleLeft;
                }
                else if (id == "chapter" || id == "phoneStatus")
                {
                    text.color = theme.neonCyan;
                    text.alignment = TextAnchor.MiddleLeft;
                }
            }
            var button = control.GetComponent<Button>();
            if (button == null) return;
            var border = button.GetComponentInChildren<FormalBackroomBorder>(true);
            if (id == "next" || id == "ForumReplySend")
            {
                var colors = button.colors;
                colors.normalColor = theme.CinnabarColor;
                colors.highlightedColor = colors.selectedColor = colors.pressedColor = theme.CinnabarHoverColor;
                colors.disabledColor = theme.panel;
                button.colors = colors;
                if (border != null) border.tier = FormalButtonTier.PrimaryCta;
                var label = button.GetComponentInChildren<Text>(true);
                if (label != null) label.color = theme.IvoryColor;
            }
            else if (id == "save" || id == "restart" || id == "menu" || id == "phoneBack" || id == "phoneHome" || id == "phoneClose" || id == "ForumReplyCancel")
            {
                var colors = button.colors;
                colors.normalColor = theme.UtilityIdleColor;
                colors.highlightedColor = colors.selectedColor = colors.pressedColor = theme.button;
                colors.disabledColor = theme.panel;
                button.colors = colors;
                if (border != null) border.tier = FormalButtonTier.UtilityChip;
            }
        }

        public void RefreshMonologue(Text text)
        {
            if (monologueScroll == null || text == null) return;
            var rect = text.rectTransform;
            rect.anchorMin = new Vector2(0, 1); rect.anchorMax = Vector2.one; rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = Vector2.zero; rect.sizeDelta = new Vector2(0, Mathf.Ceil(text.preferredHeight));
        }

        public void Style(GameObject control, int size = 12, TextAnchor alignment = TextAnchor.UpperLeft)
        {
            foreach (var text in control.GetComponentsInChildren<Text>(true)) StyleText(text, size, alignment);
            var button = control.GetComponent<Button>();
            if (button != null)
            {
                PlainImage(button.targetGraphic as Image, Color.white);
                button.transition = Selectable.Transition.ColorTint;
                var colors = button.colors;
                colors.normalColor = theme.ButtonIdleColor; colors.disabledColor = theme.panel;
                colors.highlightedColor = colors.selectedColor = colors.pressedColor = theme.button;
                colors.colorMultiplier = 1; colors.fadeDuration = .1f; button.colors = colors;
                var image = button.targetGraphic as Image; if (image != null) image.overrideSprite = null;
                var label = button.GetComponentInChildren<Text>(true);
                if (label != null) { Inset(label.rectTransform, 6, 3); label.alignment = TextAnchor.MiddleCenter; }
                foreach (var motion in button.GetComponents<GuiButtonMotion>()) motion.enabled = false;
                foreach (var focus in button.GetComponents<Day1FocusRing>()) focus.enabled = false;
                foreach (var outline in button.GetComponents<Outline>()) outline.enabled = false;
                // Imported button artwork and icons are replaced by one theme border.
                foreach (var icon in button.GetComponentsInChildren<Image>(true))
                    if (icon != image) { icon.enabled = false; icon.raycastTarget = false; }
                AddBorder(button.transform);
            }
            var input = control.GetComponent<InputField>();
            if (input != null)
            {
                PlainImage(input.targetGraphic as Image, theme.ink); input.transition = Selectable.Transition.None;
                input.lineType = InputField.LineType.MultiLineNewline;
                if (input.GetComponent<RectMask2D>() == null) input.gameObject.AddComponent<RectMask2D>();
                input.caretColor = theme.body; input.customCaretColor = true; input.selectionColor = theme.secondary;
                Inset(input.textComponent.rectTransform, 6, 4); input.textComponent.alignment = TextAnchor.UpperLeft;
                if (input.placeholder != null)
                {
                    Inset(input.placeholder.rectTransform, 6, 4); input.placeholder.color = Color.Lerp(theme.secondary, theme.body, 0.35f);
                    var placeholder = input.placeholder as Text; if (placeholder != null) placeholder.fontStyle = FontStyle.Normal;
                }
                AddBorder(input.transform);
            }
        }

        public void EnsureBorder(Transform target) => AddBorder(target);

        private void AddBorder(Transform target)
        {
            var borderNode = target.Find("FormalBackroomBorder");
            if (borderNode == null)
            {
                var node = new GameObject("FormalBackroomBorder", typeof(RectTransform), typeof(FormalBackroomBorder));
                node.transform.SetParent(target, false); FormalUtilityPage.Fill((RectTransform)node.transform);
                borderNode = node.transform;
            }
            var border = borderNode.GetComponent<FormalBackroomBorder>();
            border.theme = theme; border.phone = kind == FormalBackroomPageKind.Phone;
        }

        public void StyleText(Text text, int size, TextAnchor alignment)
        {
            text.font = theme.font; text.fontSize = size; text.fontStyle = FontStyle.Normal; text.color = theme.body;
            text.lineSpacing = theme.lineSpacing; text.resizeTextForBestFit = false; text.supportRichText = false;
            text.horizontalOverflow = HorizontalWrapMode.Wrap; text.verticalOverflow = VerticalWrapMode.Overflow;
            text.alignment = alignment; text.raycastTarget = false;
            text.enabled = true;
        }
        public static void PlainImage(Image image, Color color)
        {
            if (image == null) return;
            image.sprite = null; image.overrideSprite = null; image.type = Image.Type.Simple; image.color = color;
        }
        public static void Inset(RectTransform rect, int horizontal, int vertical)
        {
            FormalUtilityPage.Fill(rect); rect.offsetMin = new Vector2(horizontal, vertical); rect.offsetMax = new Vector2(-horizontal, -vertical);
        }
    }

}
