using System.Collections.Generic;
using NeonTeahouse.Content;
using NeonTeahouse.Flow;
using UnityEngine;
using UnityEngine.UI;

namespace NeonTeahouse.UI
{
    public sealed partial class Day1View
    {
        private GameObject observationCloseup;
        private Image observationObject;
        private Text observationTitle;
        private readonly Dictionary<string, Sprite> observationCrops = new Dictionary<string, Sprite>();
        private readonly Dictionary<string, Sprite> observationSprites = new Dictionary<string, Sprite>();
        public bool ObservationCloseupVisible => observationCloseup != null && observationCloseup.activeInHierarchy;
        public Image ObservationObject => observationObject;

        // Normalised top-left rectangles in delivered evidence sheets, not new story evidence.
        public static bool TryObservationObject(NarrativeNode node, out string title, out Rect crop)
        {
            title = null; crop = default;
            switch (node?.id)
            {
                case "day1.observation.c8e5642e98c0.1":
                case "day1.observation.e23da32a3f4c.1":
                case "day1.observation.47c9859f6d29.1":
                    title = "册页"; crop = new Rect(.01f, .005f, .60f, .37f); break;
                case "day1.observation.4cef9f7d42b5.1":
                case "day1.observation.0bd9fe9af7e9.1":
                    title = "修补边"; crop = new Rect(.015f, .42f, .365f, .55f); break;
                case "day2.observation.6f92554e43e2.1":
                case "day2.observation.371e80cf3875.1":
                    title = "旧箱"; crop = new Rect(.005f, .335f, .53f, .335f); break;
                case "day2.observation.a7aa732c6003.1":
                case "day2.observation.211ebf028c5d.1":
                    title = "信封"; crop = new Rect(.04f, .005f, .49f, .32f); break;
                case "day3.observation.f0f409dbb406.1":
                    title = "空茶盒"; crop = new Rect(.005f, .005f, .44f, .335f); break;
                case "day3.observation.07684b6eacb9.1":
                    title = "医疗签字页"; crop = new Rect(0, 0, 1, 1); break;
                case "day4.observation.55e08ff5cdd0.1":
                case "day4.observation.8966e6a8d44f.1":
                case "day4.observation.95a8d241c9c0.1":
                case "day4.observation.24cfbcd0d013.1":
                case "day4.observation.844250f40052.1":
                case "day4.observation.bcc7af44c870.1":
                case "day4.observation.ec8a004272f6.1":
                    title = "权限记录终端"; crop = new Rect(.005f, .34f, .46f, .29f); break;
            }
            return title != null;
        }

        public static string ObservationResource(string title)
        {
            switch (title)
            {
                case "册页": return "ObservationArt/day1-manuscripts";
                case "修补边": return "ObservationArt/day1-repair-edge";
                case "旧箱": return "ObservationArt/day2-old-case";
                case "信封": return "ObservationArt/day2-letters";
                case "空茶盒": return "ObservationArt/day3-empty-tea-box";
                case "医疗签字页": return "ObservationArt/day3-medical-consent";
                case "权限记录终端": return "ObservationArt/day4-permission-log";
                default: return null;
            }
        }

        private void RefreshObservationCloseup(Day1Snapshot state, Day1Content content)
        {
            var node = state.Phase == Day1Phase.Narrative ? NarrativeSequencePlayer.Current(content, state) : null;
            if (!TryObservationObject(node, out var title, out var crop))
            {
                if (observationCloseup != null) observationCloseup.SetActive(false);
                return;
            }
            var resource = ObservationResource(title);
            if (!observationSprites.TryGetValue(resource, out var sprite))
            {
                sprite = Resources.Load<Sprite>(resource);
                observationSprites.Add(resource, sprite);
            }
            if (sprite == null && (title == "医疗签字页" || evidenceArtImage?.sprite == null))
            {
                if (observationCloseup != null) observationCloseup.SetActive(false);
                return;
            }
            if (observationCloseup == null)
            {
                observationCloseup = CreatePanel("ObservationCloseup", transform, new Color(.045f, .04f, .065f, 1f));
                observationCloseup.GetComponent<Image>().raycastTarget = false;
                SetTopLeft(observationCloseup.GetComponent<RectTransform>(), 420, 282, 1080, 368);
                observationTitle = CreateText("ObservationTitle", observationCloseup.transform, LoadFont(), "", 26,
                    TextAnchor.UpperLeft, new Color(.91f, .87f, .76f), Color.clear);
                SetTopLeft(observationTitle.rectTransform, 24, 16, 1000, 40);
                observationTitle.raycastTarget = false;
                observationObject = CreateArtImage("ObservedObject", observationCloseup.transform);
                observationObject.rectTransform.anchorMin = observationObject.rectTransform.anchorMax = new Vector2(.5f, .5f);
                observationObject.rectTransform.pivot = new Vector2(.5f, .5f);
                observationObject.rectTransform.sizeDelta = new Vector2(1016, 278);
                observationObject.rectTransform.anchoredPosition = new Vector2(0, -21);
                observationObject.raycastTarget = false;
                observationObject.preserveAspect = true;
            }
            // Older custom scenes may still provide a sheet. Production uses complete,
            // separately authored pixel sprites so the previous sheet crop cannot cut them.
            if (sprite == null)
            {
                var sheet = evidenceArtImage.sprite;
                var key = sheet.GetEntityId() + ":" + title;
                if (!observationCrops.TryGetValue(key, out sprite))
                {
                    var r = sheet.rect;
                    var bounds = new Rect(r.x + crop.x * r.width, r.y + (1 - crop.y - crop.height) * r.height,
                        crop.width * r.width, crop.height * r.height);
                    sprite = Sprite.Create(sheet.texture, bounds, new Vector2(.5f, .5f), sheet.pixelsPerUnit, 0, SpriteMeshType.FullRect);
                    sprite.name = "closeup-" + title;
                    observationCrops.Add(key, sprite);
                }
            }
            observationTitle.text = "立希的视线 · " + title;
            observationObject.sprite = sprite;
            observationCloseup.SetActive(true);
            // World characters are behind the UI. Menus remain in front of this non-modal inset.
            observationCloseup.transform.SetSiblingIndex(dialoguePanel.transform.GetSiblingIndex());
        }

        private void OnDestroy()
        {
            ReleaseScreenTransitions();
            ReleaseGuiMotion();
            foreach (var sprite in observationCrops.Values) if (sprite != null) Destroy(sprite);
            observationCrops.Clear();
        }
    }
}

