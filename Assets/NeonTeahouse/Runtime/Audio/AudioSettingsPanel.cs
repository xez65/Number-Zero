using System;
using UnityEngine;
using UnityEngine.UI;

namespace NeonTeahouse.Audio
{
    /// <summary>Device controls; positions are authored once and can be adjusted by the formal page layout.</summary>
    public sealed class AudioSettingsPanel : MonoBehaviour
    {
        private AudioPreferencesService preferences;
        private readonly Slider[] sliders = new Slider[4];
        private readonly Text[] values = new Text[4];
        private Text muteLabel, backgroundLabel, saveLabel;
        private float idle;
        private bool waitingToPersist;
        private Action<string> notify;
        public RectTransform Rect => (RectTransform)transform;

        public static AudioSettingsPanel Create(Transform parent, Font font, AudioPreferencesService preferences, Action<string> notify)
        {
            var host = new GameObject("DeviceAudioSettings", typeof(RectTransform)); host.transform.SetParent(parent, false);
            var panel = host.AddComponent<AudioSettingsPanel>();
            Place(panel.Rect, 144, 300, 440, 520);
            panel.Build(font); panel.preferences = preferences; panel.notify = notify;
            preferences.Changed += panel.RefreshValues; panel.RefreshValues();
            return panel;
        }
        private static void Place(RectTransform target, float x, float y, float width, float height)
        {
            target.anchorMin = target.anchorMax = new Vector2(0, 1); target.pivot = new Vector2(0, 1);
            target.anchoredPosition = new Vector2(x, -y); target.sizeDelta = new Vector2(width, height);
        }
        private Text Label(string name, Font font, string value, float x, float y, float width, float height, int size = 24)
        {
            var obj = new GameObject(name, typeof(RectTransform), typeof(Text)); obj.transform.SetParent(transform, false);
            var text = obj.GetComponent<Text>(); text.font = font; text.fontSize = size; text.text = value;
            text.color = new Color(.90f, .84f, .71f, 1); text.alignment = TextAnchor.MiddleLeft; text.supportRichText = false;
            text.raycastTarget = false; Place(text.rectTransform, x, y, width, height); return text;
        }
        private Button MakeButton(string name, Font font, string title, float y, Action action, out Text label)
        {
            var obj = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button)); obj.transform.SetParent(transform, false);
            Place((RectTransform)obj.transform, 0, y, 440, 52); obj.GetComponent<Image>().color = new Color(.13f, .15f, .2f, 1);
            var button = obj.GetComponent<Button>(); button.targetGraphic = obj.GetComponent<Image>(); button.onClick.AddListener(() => action());
            var child = new GameObject("Label", typeof(RectTransform), typeof(Text)); child.transform.SetParent(obj.transform, false);
            var t = child.GetComponent<Text>(); t.font = font; t.fontSize = 24; t.text = title; t.alignment = TextAnchor.MiddleCenter;
            t.color = new Color(.90f, .84f, .71f, 1); t.raycastTarget = false; t.supportRichText = false;
            var rect = t.rectTransform; rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero;
            label = t; return button;
        }
        private void Build(Font font)
        {
            var names = new[] { "总音量", "音乐", "音效", "角色语音" };
            for (var index = 0; index < 4; index++)
            {
                var row = index; var y = index * 64;
                Label("AudioLabel" + index, font, names[index], 0, y, 138, 48);
                values[index] = Label("AudioValue" + index, font, "", 376, y, 64, 48, 20);
                var obj = new GameObject("AudioSlider" + index, typeof(RectTransform), typeof(Slider)); obj.transform.SetParent(transform, false);
                Place((RectTransform)obj.transform, 142, y + 8, 220, 36);
                var bar = new GameObject("Track", typeof(RectTransform), typeof(Image)); bar.transform.SetParent(obj.transform, false);
                var barRect = (RectTransform)bar.transform; barRect.anchorMin = new Vector2(0, .4f); barRect.anchorMax = new Vector2(1, .6f); barRect.offsetMin = barRect.offsetMax = Vector2.zero;
                bar.GetComponent<Image>().color = new Color(.33f, .25f, .23f, 1);
                var fill = new GameObject("Fill", typeof(RectTransform), typeof(Image)); fill.transform.SetParent(bar.transform, false);
                var fillRect = (RectTransform)fill.transform; fillRect.anchorMin = Vector2.zero; fillRect.anchorMax = Vector2.one; fillRect.offsetMin = fillRect.offsetMax = Vector2.zero;
                fill.GetComponent<Image>().color = new Color(.84f, .64f, .34f, 1);
                var handleArea = new GameObject("HandleArea", typeof(RectTransform)); handleArea.transform.SetParent(obj.transform, false);
                var areaRect = (RectTransform)handleArea.transform; areaRect.anchorMin = new Vector2(0, .5f); areaRect.anchorMax = new Vector2(1, .5f); areaRect.pivot = new Vector2(.5f, .5f); areaRect.anchoredPosition = Vector2.zero; areaRect.sizeDelta = new Vector2(-6, 16);
                var handle = new GameObject("Handle", typeof(RectTransform), typeof(Image)); handle.transform.SetParent(handleArea.transform, false);
                var hr = (RectTransform)handle.transform; hr.anchorMin = new Vector2(0, 0); hr.anchorMax = new Vector2(0, 1); hr.pivot = new Vector2(.5f, .5f); hr.sizeDelta = new Vector2(10, 0); handle.GetComponent<Image>().color = new Color(.84f, .64f, .34f, 1);
                var slider = obj.GetComponent<Slider>(); slider.fillRect = fillRect; slider.handleRect = hr; slider.targetGraphic = handle.GetComponent<Image>(); slider.direction = Slider.Direction.LeftToRight;
                slider.minValue = 0; slider.maxValue = 1; sliders[index] = slider;
                slider.onValueChanged.AddListener(value => Preview(row, value));
            }
            MakeButton("AudioMute", font, "静音", 264, () =>
            {
                var next = preferences.Current; next.muted = !next.muted; Preview(next);
            }, out muteLabel);
            MakeButton("AudioBackgroundMute", font, "切到后台时静音", 328, () =>
            {
                var next = preferences.Current; next.muteInBackground = !next.muteInBackground; Preview(next);
            }, out backgroundLabel);
            saveLabel = Label("AudioSaveState", font, "", 0, 392, 440, 56, 20);
        }
        private void Preview(int row, float value)
        {
            var next = preferences.Current;
            switch (row)
            {
                case 0: next.master = value; break;
                case 1: next.music = value; break;
                case 2: next.sfx = value; next.ambience = value; break;
                case 3: next.voice = value; break;
            }
            Preview(next);
        }
        private void Preview(AudioPreferences next)
        {
            if (!preferences.Preview(next, out var error)) { notify?.Invoke("音量没有更新：" + error); return; }
            idle = 0; waitingToPersist = true;
        }
        private void RefreshValues()
        {
            if (preferences == null || !preferences.Initialized) return;
            var current = preferences.Current;
            var channelValues = new[] { current.master, current.music, current.sfx, current.voice };
            for (var index = 0; index < 4; index++)
            {
                var value = channelValues[index];
                sliders[index].SetValueWithoutNotify(value);
                values[index].text = Mathf.RoundToInt(value * 100) + "%";
            }
            muteLabel.text = current.muted ? "恢复声音" : "静音";
            backgroundLabel.text = "切到后台时静音：" + (current.muteInBackground ? "开" : "关");
            saveLabel.text = !string.IsNullOrEmpty(preferences.LastError) ? "音量暂未保存，可重试。" : preferences.HasUnsavedChanges ? "正在自动保存…" : "音量已保存";
        }
        private void Update()
        {
            if (!waitingToPersist) return;
            idle += Time.unscaledDeltaTime;
            if (idle >= .5f) Flush();
        }
        public bool Flush()
        {
            waitingToPersist = false;
            if (preferences == null || !preferences.HasUnsavedChanges) return true;
            var saved = preferences.TryPersist(out _); RefreshValues();
            if (!saved) notify?.Invoke("音量暂未保存，本次播放仍使用刚才的设置。");
            return saved;
        }
        private void OnEnable() { RefreshValues(); }
        private void OnDisable() { Flush(); }
        private void OnDestroy() { if (preferences != null) preferences.Changed -= RefreshValues; }
    }
}
