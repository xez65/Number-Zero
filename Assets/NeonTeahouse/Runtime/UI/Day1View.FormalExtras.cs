using System;
using System.Collections.Generic;
using NeonTeahouse.Content;
using NeonTeahouse.Flow;
using NeonTeahouse.UI.Production;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace NeonTeahouse.UI
{
    public sealed partial class Day1View
    {
        [SerializeField] private FormalStaffRollPage formalStaffRollPage;
        [SerializeField] private FormalGalleryPage formalGalleryPage;

        private Button menuGalleryButton;
        private bool formalStaffRollBound;
        private bool formalGalleryBound;
        private bool galleryOpenedFromSummary;

        public event Action GalleryOpenRequested;
        public event Action<CinematicCue> GalleryPreviewRequested;

        public FormalStaffRollPage FormalStaffRollPage => formalStaffRollPage;
        public FormalGalleryPage FormalGalleryPage => formalGalleryPage;
        public Button MenuGalleryButton => menuGalleryButton;
        public bool StaffRollVisible => formalStaffRollPage != null && formalStaffRollPage.gameObject.activeInHierarchy;
        public bool GalleryVisible => formalGalleryPage != null && formalGalleryPage.gameObject.activeInHierarchy;

        private bool IsFormalExtrasTransform(Transform target) => target != null &&
            ((formalStaffRollPage != null && target.IsChildOf(formalStaffRollPage.transform)) ||
             (formalGalleryPage != null && target.IsChildOf(formalGalleryPage.transform)));

        public void RefreshFormalExtrasPages()
        {
            if (formalStaffRollPage == null)
                formalStaffRollPage = GetComponentInChildren<FormalStaffRollPage>(true);
            if (formalGalleryPage == null)
                formalGalleryPage = GetComponentInChildren<FormalGalleryPage>(true);

            if (formalStaffRollPage != null && !formalStaffRollBound)
            {
                if (!formalStaffRollPage.Validate(out var err))
                    throw new InvalidOperationException(err);
                PositionExtrasRoot((RectTransform)formalStaffRollPage.transform);
                formalStaffRollPage.CloseRequested += CloseFormalStaffRoll;
                formalStaffRollPage.gameObject.SetActive(false);
                formalStaffRollBound = true;
            }

            if (formalGalleryPage != null && !formalGalleryBound)
            {
                if (!formalGalleryPage.Validate(out var err))
                    throw new InvalidOperationException(err);
                PositionExtrasRoot((RectTransform)formalGalleryPage.transform);
                formalGalleryPage.CloseRequested += CloseFormalGallery;
                formalGalleryPage.PreviewRequested += cue => GalleryPreviewRequested?.Invoke(cue);
                formalGalleryPage.gameObject.SetActive(false);
                formalGalleryBound = true;
            }
        }

        private void EnsureMenuGalleryButton(FormalUtilityPage menuPage)
        {
            if (menuPage == null) return;
            var slot = menuPage.Find("gallery");
            if (slot == null || slot.rect == null) return;

            if (menuGalleryButton == null)
            {
                menuGalleryButton = CreateButton("MenuGalleryButton", menuPanel.transform, LoadFont(), "画廊鉴赏", 12);
                menuGalleryButton.onClick.AddListener(() => RunControl(menuGalleryButton, () => GalleryOpenRequested?.Invoke()));
            }
            menuPage.Adopt("gallery", menuGalleryButton);
        }

        public void OpenFormalStaffRoll(Day1Snapshot state = null)
        {
            RefreshFormalExtrasPages();
            if (formalStaffRollPage == null) return;
            if (GalleryVisible) CloseFormalGallery();

            var source = state ?? backroomSnapshot;
            var ending = source != null ? source.endingChoice : "";
            var outcome = source != null ? source.tomoriOutcome : "";
            formalStaffRollPage.Open(ending, outcome);
            OpenExtrasOverlay(formalStaffRollPage.gameObject, formalStaffRollPage.backButton);
        }

        public void CloseFormalStaffRoll()
        {
            if (formalStaffRollPage == null || !formalStaffRollPage.gameObject.activeSelf) return;
            formalStaffRollPage.Close();
            if (activeModal == formalStaffRollPage.gameObject) activeModal = null;
            RefreshModalInteraction();
            ApplyStoryFocus();
        }

        public void OpenFormalGallery(CinematicCatalog catalog, ISet<string> unlockedIds, Day1Snapshot snapshot = null)
        {
            RefreshFormalExtrasPages();
            if (formalGalleryPage == null) return;
            if (StaffRollVisible) CloseFormalStaffRoll();

            galleryOpenedFromSummary = !MenuVisible && FormalSummaryVisible;
            var backLabel = galleryOpenedFromSummary ? "返回汇总" : "返回主菜单";
            formalGalleryPage.Open(catalog, unlockedIds, snapshot ?? backroomSnapshot, backLabel);
            OpenExtrasOverlay(formalGalleryPage.gameObject, formalGalleryPage.backButton);
        }

        public void CloseFormalGallery()
        {
            if (formalGalleryPage == null || !formalGalleryPage.gameObject.activeSelf) return;
            formalGalleryPage.Close();
            if (activeModal == formalGalleryPage.gameObject) activeModal = null;
            RefreshModalInteraction();
            if (MenuVisible && menuGalleryButton != null && menuGalleryButton.gameObject.activeInHierarchy)
            {
                if (EventSystem.current != null)
                    EventSystem.current.SetSelectedGameObject(menuGalleryButton.gameObject);
            }
            else
            {
                ApplyStoryFocus();
            }
        }

        public void RestoreGalleryFocus()
        {
            if (!GalleryVisible || formalGalleryPage == null || EventSystem.current == null) return;
            if (formalGalleryPage.backButton != null && formalGalleryPage.backButton.gameObject.activeInHierarchy)
                EventSystem.current.SetSelectedGameObject(formalGalleryPage.backButton.gameObject);
        }

        private void OpenExtrasOverlay(GameObject overlay, Selectable defaultFocus)
        {
            activeModal = overlay;
            if (modalBlocker != null)
            {
                modalBlocker.SetActive(true);
                modalBlocker.transform.SetAsLastSibling();
            }
            overlay.transform.SetAsLastSibling();
            if (noticePanel != null) noticePanel.transform.SetAsLastSibling();
            if (transitionInputShield != null) transitionInputShield.transform.SetAsLastSibling();
            RefreshModalInteraction();
            if (defaultFocus != null && EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(defaultFocus.gameObject);
        }

        private static void PositionExtrasRoot(RectTransform rect)
        {
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(640f, 360f);
            rect.localScale = Vector3.one * 3f;
            rect.localRotation = Quaternion.identity;
        }
    }
}
