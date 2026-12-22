using NeonTeahouse.Audio;
using NeonTeahouse.Flow;
using NeonTeahouse.UI.Production;
using UnityEngine;
using UnityEngine.UI;

namespace NeonTeahouse.UI
{
    public sealed partial class Day1View
    {
        [SerializeField] private FormalUtilityPage formalMenuPage, formalSettingsPage;
        private bool formalMenuPrepared, formalSettingsPrepared;
        private AudioSettingsPanel formalDeviceAudio;
        private bool nativeCharacterOptions;
        public void ConfigureNativeCharacterOptions(bool native)
        {
            if (nativeCharacterOptions == native) return;
            nativeCharacterOptions = native;
            RefreshFormalUtilityPages();
        }
        private static readonly PresenterMode[] UtilityModes = { PresenterMode.FramePrimary, PresenterMode.CubismPrimary, PresenterMode.StaticOnly };
        private static readonly string[] UtilityModeSlots = { "modeFrame", "modeCubism", "modeStatic" };
        public FormalUtilityPage FormalMenuPage => formalMenuPage;
        public FormalUtilityPage FormalSettingsPage => formalSettingsPage;
        private bool HasFormalMenu => formalMenuPage != null;
        private bool HasFormalSettings => formalSettingsPage != null;

        private bool IsFormalUtilityTransform(Transform value) => value != null &&
            (formalMenuPage != null && value.IsChildOf(formalMenuPage.transform) ||
             formalSettingsPage != null && value.IsChildOf(formalSettingsPage.transform));

        // Presentation installation is explicit. Merely shipping the Resources prefab never
        // changes an older scene or a test fixture. No setting or save data is read or written here.
        public void RefreshFormalUtilityPages()
        {
            if (menuPanel == null || settingsPanel == null) return;
            if (formalMenuPage == null) formalMenuPage = menuPanel.GetComponentInChildren<FormalUtilityPage>(true);
            if (formalSettingsPage == null) formalSettingsPage = settingsPanel.GetComponentInChildren<FormalUtilityPage>(true);
            if (formalMenuPage != null && !formalMenuPrepared)
            {
                PrepareUtilityRoot(formalMenuPage, menuPanel);
                var hero = menuPanel.transform.Find("MenuHeroPanel");
                var title = hero?.Find("MenuTitle")?.GetComponent<Text>();
                var tagline = hero?.Find("MenuTagline")?.GetComponent<Text>();
                if (title != null) title.text = MenuTitle;
                if (tagline != null) tagline.text = MenuTagline;
                formalMenuPage.Adopt("title", title); formalMenuPage.Adopt("tagline", tagline);
                formalMenuPage.Adopt("newGame", newGameButton); formalMenuPage.Adopt("continue", menuContinueButton);
                formalMenuPage.Adopt("saveHint", menuSaveHintText); formalMenuPage.Adopt("story", menuStoryButton);
                formalMenuPage.Adopt("cabinet", menuCabinetButton); formalMenuPage.Adopt("settings", menuSettingsButton);
                EnsureMenuGalleryButton(formalMenuPage);
                if (formalMenuPage.Find("quit") != null) formalMenuPage.Adopt("quit", menuQuitButton);
                else if (menuQuitButton != null) menuQuitButton.gameObject.SetActive(false);
                formalMenuPrepared = true;
                HideLegacyUtilityChildren(menuPanel, formalMenuPage);
            }
            if (formalSettingsPage == null) return;
            if (!formalSettingsPrepared)
            {
                PrepareUtilityRoot(formalSettingsPage, settingsPanel);
                BindSetting("title", "SettingsTitle"); formalSettingsPage.Adopt("close", settingsCloseButton);
                BindSetting("autoLabel", "AutoSaveLabel"); formalSettingsPage.Adopt("autoToggle", autoSaveToggle);
                BindSetting("tipsLabel", "TipsLabel"); formalSettingsPage.Adopt("tipsToggle", tipsToggle);
                formalSettingsPage.Adopt("danger", dangerHeadingText); formalSettingsPage.Adopt("clear", clearSaveButton);
                formalSettingsPage.Adopt("legacyVolume", volumeSlider); formalSettingsPage.Adopt("legacyVolumeValue", volumeValueText);
                BindSetting("legacyVolumeLabel", "VolumeLabel");
                formalSettingsPrepared = true;
            }
            // These controls are added by the existing art/motion/audio owners after the view is built.
            EnsureDisplayPreferenceControls();
            BindSetting("motionLabel", "ReduceGuiMotionLabel");
            formalSettingsPage.Adopt("motionToggle", reducedMotionToggle);
            var hideDesktopWindowControls = MobileLayoutRuntime.IsMobileLayout;
            if (formalSettingsPage.Find("displayLabel") != null)
            {
                BindSetting("displayLabel", "DisplayModeLabel");
                formalSettingsPage.Find("displayLabel").rect.gameObject.SetActive(!hideDesktopWindowControls);
            }
            if (formalSettingsPage.Find("displayMode") != null)
            {
                formalSettingsPage.Adopt("displayMode", displayModeButton);
                formalSettingsPage.Find("displayMode").rect.gameObject.SetActive(!hideDesktopWindowControls);
            }
            if (formalSettingsPage.Find("displayModeBorderless") != null)
            {
                formalSettingsPage.Adopt("displayModeBorderless", displayModeBorderlessButton);
                formalSettingsPage.Find("displayModeBorderless").rect.gameObject.SetActive(!hideDesktopWindowControls);
            }
            if (formalSettingsPage.Find("displayModeWindowed") != null)
            {
                formalSettingsPage.Adopt("displayModeWindowed", displayModeWindowedButton);
                formalSettingsPage.Find("displayModeWindowed").rect.gameObject.SetActive(!hideDesktopWindowControls);
            }
            if (formalSettingsPage.Find("scaleLabel") != null)
            {
                BindSetting("scaleLabel", "ScaleModeLabel");
                formalSettingsPage.Find("scaleLabel").rect.gameObject.SetActive(!hideDesktopWindowControls);
            }
            if (formalSettingsPage.Find("scaleMode") != null)
            {
                formalSettingsPage.Adopt("scaleMode", scaleModeButton);
                formalSettingsPage.Find("scaleMode").rect.gameObject.SetActive(!hideDesktopWindowControls);
            }
            if (formalSettingsPage.Find("scaleModePixel") != null)
            {
                formalSettingsPage.Adopt("scaleModePixel", scaleModePixelButton);
                formalSettingsPage.Find("scaleModePixel").rect.gameObject.SetActive(!hideDesktopWindowControls);
            }
            ApplyDisplayPreferences(lastDisplayPreferences);
            if (formalSettingsPage.Find("speedLabel") != null)
            {
                BindSetting("speedLabel", "TextSpeedLabel");
                var speedLabelRect = formalSettingsPage.Find("speedLabel").rect;
                speedLabelRect.anchoredPosition = new Vector2(speedLabelRect.anchoredPosition.x, hideDesktopWindowControls ? -160f : -206f);
            }
            if (formalSettingsPage.Find("textSpeed") != null)
            {
                formalSettingsPage.Adopt("textSpeed", textSpeedButton);
                var textSpeedRect = formalSettingsPage.Find("textSpeed").rect;
                textSpeedRect.anchoredPosition = new Vector2(textSpeedRect.anchoredPosition.x, hideDesktopWindowControls ? -160f : -206f);
            }
            BindSetting("modeCaption", "ModeCaption");
            if (formalSettingsPage.Find("modeCaption") != null)
            {
                var modeCapRect = formalSettingsPage.Find("modeCaption").rect;
                modeCapRect.anchoredPosition = new Vector2(modeCapRect.anchoredPosition.x, hideDesktopWindowControls ? -194f : -232f);
            }
            BindSetting("modeFrame", "PresenterMode:FramePrimary");
            BindSetting("modeCubism", "PresenterMode:CubismPrimary");
            BindSetting("modeStatic", "PresenterMode:StaticOnly");
            var modeRowY = hideDesktopWindowControls ? -214f : -250f;
            foreach (var modeSlotId in UtilityModeSlots)
            {
                var mSlot = formalSettingsPage.Find(modeSlotId);
                if (mSlot != null && mSlot.rect != null)
                    mSlot.rect.anchoredPosition = new Vector2(mSlot.rect.anchoredPosition.x, modeRowY);
            }
            if (formalDeviceAudio == null)
            {
                formalDeviceAudio = settingsPanel.GetComponentInChildren<AudioSettingsPanel>(true);
                if (formalDeviceAudio != null)
                {
                    formalSettingsPage.ApplyAudioLayout(formalDeviceAudio);
                    formalSettingsPage.Find("legacyVolume").rect.gameObject.SetActive(false);
                    formalSettingsPage.Find("legacyVolumeValue").rect.gameObject.SetActive(false);
                    formalSettingsPage.Find("legacyVolumeLabel").rect.gameObject.SetActive(false);
                }
            }
            for (var i = 0; i < UtilityModes.Length; i++)
            {
                var slot = formalSettingsPage.Find(UtilityModeSlots[i]).rect;
                slot.gameObject.SetActive(!nativeCharacterOptions || UtilityModes[i] != PresenterMode.CubismPrimary);
                if (nativeCharacterOptions)
                {
                    if (UtilityModes[i] == PresenterMode.FramePrimary)
                    {
                        slot.anchoredPosition = new Vector2(336, slot.anchoredPosition.y);
                        slot.sizeDelta = new Vector2(134, slot.sizeDelta.y);
                    }
                    else if (UtilityModes[i] == PresenterMode.StaticOnly)
                    {
                        slot.anchoredPosition = new Vector2(478, slot.anchoredPosition.y);
                        slot.sizeDelta = new Vector2(134, slot.sizeDelta.y);
                    }
                }
                else
                {
                    var x = i == 0 ? 336 : i == 1 ? 430 : 524;
                    slot.anchoredPosition = new Vector2(x, slot.anchoredPosition.y);
                    slot.sizeDelta = new Vector2(88, slot.sizeDelta.y);
                }
                var button = slot.GetComponentInChildren<Button>(true);
                if (button != null)
                    SetButtonLabel(button, nativeCharacterOptions
                        ? UtilityModes[i] == PresenterMode.StaticOnly ? "静态" : "动态"
                        : UtilityModes[i] == PresenterMode.FramePrimary ? "动态立绘" : UtilityModes[i] == PresenterMode.CubismPrimary ? "实时立绘" : "静态立绘");
                var selectedMode = appliedSettings?.PresenterMode ?? PresenterMode.FramePrimary;
                if (nativeCharacterOptions && selectedMode == PresenterMode.CubismPrimary) selectedMode = PresenterMode.FramePrimary;
                SetOptionButtonSelected(button, selectedMode == UtilityModes[i]);
            }
            HideLegacyUtilityChildren(settingsPanel, formalSettingsPage);
        }

        private void BindSetting(string slot, string childName)
        {
            var child = settingsPanel.transform.Find(childName);
            if (child != null) formalSettingsPage.Adopt(slot, child);
        }

        private static void PrepareUtilityRoot(FormalUtilityPage page, GameObject modal)
        {
            if (!page.Validate(out var error)) throw new System.InvalidOperationException(error);
            var modalRect = (RectTransform)modal.transform;
            Stretch(modalRect, 0, 0, 0, 0);
            var background = modal.GetComponent<Image>();
            if (background != null) { background.sprite = null; background.type = Image.Type.Simple; background.color = page.theme.ink; }
            var rect = (RectTransform)page.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = Vector2.zero; rect.sizeDelta = new Vector2(640, 360); rect.localScale = Vector3.one * 3;
            page.gameObject.SetActive(true);
        }

        private static void HideLegacyUtilityChildren(GameObject root, FormalUtilityPage page)
        {
            for (var i = 0; i < root.transform.childCount; i++)
            {
                var child = root.transform.GetChild(i);
                if (child != page.transform) child.gameObject.SetActive(false);
            }
        }

        private bool SetFormalMenuContentVisible(bool visible)
        {
            if (!formalMenuPrepared || formalMenuPage == null) return false;
            formalMenuPage.gameObject.SetActive(visible);
            HideLegacyUtilityChildren(menuPanel, formalMenuPage);
            return true;
        }
    }
}
