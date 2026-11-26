using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace NeonTeahouse.PixelGui
{
    [DefaultExecutionOrder(100)]
    public sealed class PixelGuiChoicesReviewController : MonoBehaviour
    {
        [Serializable] public sealed class Option { public string id, text, reason; public bool enabled; }
        [Serializable] public sealed class Sample { public string id, label, speaker, question; public Option[] options; }
        [Serializable] public sealed class SampleSet { public string defaultSample; public Sample[] samples; }
        [NonSerialized] public PixelGuiNextReviewController navigation;
        [NonSerialized] public TMP_Text receptionBody;
        public PixelGuiChoicesModelPlayer player;
        public ScrollRect options;
        public TMP_Text speaker, question;
        public TMP_FontAsset font;
        public TextAsset sampleData;
        public GameObject sampleToolbar;
        public Sprite normal, hover, pressed, selected, disabled;
        public Button[] responses = Array.Empty<Button>();
        public string CurrentSample { get; private set; } = "two";
        public string LastResponse { get; private set; } = "";
        SampleSet data;

        void Awake() { ApplySample("two"); }
        void OnEnable() { SyncNavigation(); }
        void OnDisable() { if (sampleToolbar) sampleToolbar.SetActive(false); }
        void Update() { SyncNavigation(); }

        // Scene references are supplied by the host; the page Prefab keeps only local references.
        public void Initialize(PixelGuiNextReviewController host, TMP_Text responseLabel)
        {
            navigation = host;
            receptionBody = responseLabel;
            var back = GetComponentsInChildren<PixelGuiReviewNode>(true).Single(node => node.nodeId == "choices.back").GetComponent<Button>();
            back.onClick.RemoveAllListeners();
            back.onClick.AddListener(() => navigation.ShowPage("dialogue"));
            SyncNavigation();
        }

        void SyncNavigation()
        {
            if (navigation)
                player.SetFrozen(navigation.effects.paused || navigation.effects.reducedMotion);
            if (sampleToolbar)
                sampleToolbar.SetActive(isActiveAndEnabled && navigation && navigation.CurrentPage == "choices" && navigation.reviewToolbar.activeInHierarchy);
        }
        public SampleSet Samples => data ?? (data = JsonConvert.DeserializeObject<SampleSet>(sampleData.text));

        public void ApplySample(string id)
        {
            var sample = Samples.samples.Single(s => s.id == id);
            CurrentSample = id;
            speaker.text = sample.speaker;
            question.text = sample.question;
            for (var i = options.content.childCount - 1; i >= 0; i--)
            {
                var child = options.content.GetChild(i);
                child.gameObject.SetActive(false);
                if (Application.isPlaying) Destroy(child.gameObject); else DestroyImmediate(child.gameObject);
            }
            var buttons = new List<Button>();
            var y = 4f;
            const float width = 808f;
            foreach (var option in sample.options)
            {
                var rect = Rect(options.content, "Response_" + option.id, 4, y, width, 116);
                var image = rect.gameObject.AddComponent<Image>();
                image.sprite = normal;
                image.type = Image.Type.Sliced;
                image.pixelsPerUnitMultiplier = 1f / 3f;
                var button = rect.gameObject.AddComponent<Button>();
                button.targetGraphic = image;
                button.transition = Selectable.Transition.SpriteSwap;
                button.spriteState = new SpriteState { highlightedSprite = hover, pressedSprite = pressed, selectedSprite = selected, disabledSprite = disabled };
                button.interactable = option.enabled;
                var label = Label(Rect(rect, "ResponseText", 34, 30, width - 68, 56), option.text, 30);
                label.color = option.enabled ? new Color32(233, 222, 195, 255) : new Color32(155, 153, 139, 255);
                label.lineSpacing = 15;
                var textHeight = label.GetPreferredValues(option.text, width - 68, Mathf.Infinity).y;
                label.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, textHeight);
                var height = Mathf.Max(116, 60 + textHeight);
                if (!string.IsNullOrEmpty(option.reason))
                {
                    var reason = Label(Rect(rect, "DisabledReason", 34, 40 + textHeight, width - 68, 40), option.reason, 24);
                    reason.color = new Color32(180, 170, 151, 255);
                    var reasonHeight = reason.GetPreferredValues(option.reason, width - 68, Mathf.Infinity).y;
                    reason.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, reasonHeight);
                    height = Mathf.Max(height, 70 + textHeight + reasonHeight);
                }
                rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
                var captured = option;
                button.onClick.AddListener(() => Respond(captured));
                buttons.Add(button);
                y += height + 18;
            }
            responses = buttons.ToArray();
            options.content.sizeDelta = new Vector2(828, Mathf.Max(336, y - 18 + 4));
            options.StopMovement();
            options.verticalNormalizedPosition = 1;
            Canvas.ForceUpdateCanvases();
            if (Application.isPlaying && navigation && navigation.CurrentPage == "choices" && EventSystem.current)
                EventSystem.current.SetSelectedGameObject(responses.First(b => b.IsInteractable()).gameObject);
        }

        void Respond(Option option)
        {
            if (!option.enabled || !navigation || !receptionBody || navigation.CurrentPage != "choices") return;
            LastResponse = option.text;
            receptionBody.text = "本次预览回应：\n" + option.text;
            navigation.guestBody.GetComponentInChildren<TMP_Text>(true).enabled = false;
            receptionBody.gameObject.SetActive(true);
            navigation.ShowPage("dialogue");
        }

        TMP_Text Label(RectTransform rect, string text, int size)
        {
            var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
            label.font = font;
            label.fontSize = size;
            label.text = text;
            label.richText = false;
            label.enableAutoSizing = false;
            label.textWrappingMode = TextWrappingModes.Normal;
            label.alignment = TextAlignmentOptions.TopLeft;
            label.overflowMode = TextOverflowModes.Overflow;
            label.raycastTarget = false;
            return label;
        }

        public static RectTransform Rect(Transform parent, string name, float x, float y, float width, float height)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(width, height);
            return rect;
        }
    }
}
