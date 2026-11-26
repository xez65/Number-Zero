using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace NeonTeahouse.PixelGui
{
    public sealed class PixelGuiReviewController : MonoBehaviour
    {
        public GameObject[] pages;
        public string[] pageIds;
        public GameObject tea;
        public GameObject teaLabel;
        public GameObject guestBody;
        public GameObject[] actorSlots;
        public GameObject reviewToolbar;
        public TMP_Text status;
        public bool teaReady;
        public bool showActorGuides = true;
        public string CurrentPage { get; private set; } = "dialogue";

        private void Awake()
        {
            foreach (var node in GetComponentsInChildren<PixelGuiReviewNode>(true))
            {
                var button = node.GetComponent<Button>();
                if (button != null) button.onClick.AddListener(() => Activate(node));
            }
            ShowPage("dialogue");
            SetTeaReady(teaReady);
            SetActorGuides(showActorGuides);
        }

        private void Activate(PixelGuiReviewNode node)
        {
            if (node.nodeId == "brewing.confirm") SetTeaReady(true);
            if (!string.IsNullOrEmpty(node.previewTarget)) ShowPage(node.previewTarget);
            else if (status != null) status.text = "预览已响应 · 未连接游戏数据";
        }

        public void ShowPage(string id)
        {
            var index = Array.IndexOf(pageIds, id);
            if (index < 0) throw new ArgumentException("Unknown review page", nameof(id));
            CurrentPage = id;
            for (var i = 0; i < pages.Length; i++) pages[i].SetActive(i == index);
        }

        public void SetTeaReady(bool ready)
        {
            teaReady = ready;
            tea.SetActive(ready);
            teaLabel.SetActive(ready);
            guestBody.SetActive(!ready);
            if (status != null) status.text = ready ? "预览：已调茶" : "预览：未调茶";
        }

        public void ToggleTeaReady() => SetTeaReady(!teaReady);
        public void ToggleActorGuides() => SetActorGuides(!showActorGuides);

        public void SetActorGuides(bool visible)
        {
            showActorGuides = visible;
            foreach (var slot in actorSlots)
                slot.transform.Find("PlacementGuide").gameObject.SetActive(visible);
        }
    }
}
