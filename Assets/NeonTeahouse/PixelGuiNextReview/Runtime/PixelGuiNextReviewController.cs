using System;
using System.Collections.Generic;
using System.Linq;
using NeonTeahouse.PixelGui;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NeonTeahouse.PixelGui
{
    public sealed class PixelGuiNextReviewController : MonoBehaviour
    {
        [Serializable] public sealed class MenuBinding
        {
            public PixelGuiReviewNode node;
            public string visibleWhen, disabledWhen, emptyText, originalText;
        }
        public GameObject[] pages;
        public string[] pageIds;
        public MenuBinding[] menuBindings;
        public PixelGuiNextMenuEffects effects;
        public GameObject tea, teaLabel, guestBody, reviewToolbar;
        public GameObject[] actorSlots;
        public TMP_Text status;
        public Button returnToMenu;
        public bool hasSave = true, teaReady, showActorGuides = true;
        public string CurrentPage { get; private set; } = "menu";
        public bool ConfirmationOpen { get; private set; }
        readonly Dictionary<string,string> supportOrigins = new Dictionary<string,string>();
        void Awake()
        {
            foreach (var node in GetComponentsInChildren<PixelGuiReviewNode>(true))
            {
                var b = node.GetComponent<Button>();
                if (b == null) continue;
                // Existing support Prefabs have metadata, not old controller wiring.
                b.onClick.AddListener(() => Activate(node));
            }
            ShowPage("menu"); SetTeaReady(teaReady); SetActorGuides(showActorGuides); RefreshMenu();
        }
        void Activate(PixelGuiReviewNode node)
        {
            if (ConfirmationOpen && node.nodeId != "menu.confirmCancel" && node.nodeId != "menu.confirmAccept") return;
            if (node.nodeId == "menu.continue" && !hasSave) return;
            if (node.nodeId == "menu.start") { ConfirmationOpen=true; RefreshMenu(); FocusMenu("menu.confirmCancel"); return; }
            if (node.nodeId == "menu.confirmCancel") { ConfirmationOpen=false; RefreshMenu(); FocusMenu("menu.start"); return; }
            if (node.nodeId == "menu.confirmAccept") { ConfirmationOpen=false; SetTeaReady(false); RefreshMenu(); ShowPage("dialogue"); return; }
            if (node.nodeId == "brewing.confirm") SetTeaReady(true);
            var target=node.previewTarget;
            if (CurrentPage == "menu" && (target == "settings" || target == "cabinet" || target == "backlog")) supportOrigins[target]="menu";
            else if (node.nodeId.EndsWith(".back",StringComparison.Ordinal) && supportOrigins.TryGetValue(CurrentPage,out var origin)) { supportOrigins.Remove(CurrentPage); RestoreBackLabels(); target=origin; }
            if (!string.IsNullOrEmpty(target)) ShowPage(target);
            else if (status) status.text="预览操作已响应；不会写入游戏数据。";
        }
        void FocusMenu(string id)
        {
            var node=menuBindings.Single(binding => binding.node.nodeId == id).node;
            if (UnityEngine.EventSystems.EventSystem.current) UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(node.gameObject);
        }
        public void ShowPage(string id)
        {
            if (ConfirmationOpen) return;
            var index=Array.IndexOf(pageIds,id);
            if (index < 0) throw new ArgumentException("Unknown preview page: " + id,nameof(id));
            CurrentPage=id;
            for (var i=0;i<pages.Length;i++) pages[i].SetActive(i == index);
            if (returnToMenu) returnToMenu.gameObject.SetActive(id != "menu");
            foreach (var pair in supportOrigins)
            {
                var back=GetComponentsInChildren<PixelGuiReviewNode>(true).FirstOrDefault(n => n.nodeId == pair.Key + ".back");
                if (back) { var text=back.GetComponentInChildren<TMP_Text>(true); if (text) text.text="返回主菜单"; }
            }
            RefreshMenu();
            var first=pages[index].GetComponentsInChildren<Button>(false).FirstOrDefault(button => button.IsInteractable());
            if (UnityEngine.EventSystems.EventSystem.current) UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(first ? first.gameObject : null);
        }
        public void SelectPage(string id) { if (ConfirmationOpen) return; supportOrigins.Clear(); RestoreBackLabels(); ShowPage(id); }
        void RestoreBackLabels()
        {
            foreach (var node in GetComponentsInChildren<PixelGuiReviewNode>(true).Where(n => n.nodeId.EndsWith(".back",StringComparison.Ordinal)))
            {
                var label=node.GetComponentInChildren<TMP_Text>(true);
                if (label && originalBackTexts.TryGetValue(node.nodeId,out var value)) label.text=value;
            }
        }
        readonly Dictionary<string,string> originalBackTexts = new Dictionary<string,string>();
        void Start()
        {
            foreach (var node in GetComponentsInChildren<PixelGuiReviewNode>(true).Where(n => n.nodeId.EndsWith(".back",StringComparison.Ordinal)))
            { var label=node.GetComponentInChildren<TMP_Text>(true); if (label) originalBackTexts[node.nodeId]=label.text; }
        }
        public void ReturnToMenu() { if (ConfirmationOpen) return; supportOrigins.Clear(); RestoreBackLabels(); ShowPage("menu"); }
        public void SetHasSave(bool value) { if (ConfirmationOpen) return; hasSave=value; RefreshMenu(); }
        public void ToggleHasSave() => SetHasSave(!hasSave);
        public void TogglePaused() { if (!ConfirmationOpen) effects.SetPaused(!effects.paused); }
        public void ToggleReducedMotion() { if (!ConfirmationOpen) effects.SetReducedMotion(!effects.reducedMotion); }
        public void ToggleTeaReady() { if (!ConfirmationOpen) SetTeaReady(!teaReady); }
        public void ToggleActorGuides() { if (!ConfirmationOpen) SetActorGuides(!showActorGuides); }
        public void SetTeaReady(bool value)
        {
            if (ConfirmationOpen) return;
            teaReady=value; if (tea) tea.SetActive(value); if (teaLabel) teaLabel.SetActive(value); if (guestBody) guestBody.SetActive(!value);
            if (status) status.text=value ? "预览：已调茶" : "预览：未调茶";
        }
        public void SetActorGuides(bool value)
        {
            if (ConfirmationOpen) return;
            showActorGuides=value;
            foreach (var slot in actorSlots) { var guide=slot.transform.Find("PlacementGuide"); if (guide) guide.gameObject.SetActive(value); }
        }
        public void RefreshMenu()
        {
            foreach (var entry in menuBindings)
            {
                var conditional=!string.IsNullOrEmpty(entry.visibleWhen);
                entry.node.gameObject.SetActive(!conditional || ConfirmationOpen);
                var button=entry.node.GetComponent<Button>();
                var disabled=(ConfirmationOpen && !conditional) || (entry.disabledWhen == "no-save" && !hasSave);
                if (button) button.interactable=!disabled;
                var label=entry.node.GetComponentInChildren<TMP_Text>(true);
                if (label)
                {
                    label.text=!hasSave && !string.IsNullOrEmpty(entry.emptyText) ? entry.emptyText : entry.originalText;
                    if (button) label.color=disabled ? new Color32(180,170,151,255) : new Color32(233,222,195,255);
                }
            }
            if (reviewToolbar)
            {
                foreach (var button in reviewToolbar.GetComponentsInChildren<Button>(true)) button.interactable=!ConfirmationOpen;
                reviewToolbar.transform.SetAsLastSibling();
            }
        }
    }
}
