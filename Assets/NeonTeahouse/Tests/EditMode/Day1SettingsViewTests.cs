// Matrix row D8, the surface half: what the player sees and touches.
//
// The web demo keeps its switches on a settings page (index.html:116-123) and its
// write state in the topbar (#saveState, index.html:134), whose four readings are
// 未保存 / 已保存 / 自动保存关闭 / 保存失败 (main_extended.js:164-174). The shipped build
// does have a main menu (Day1View.MenuVisible, pinned by Day1MenuViewTests), and these three
// switches live in the settings overlay that opens over the game view.
//
// The tip texts are the three nodes the web's body.no-tips rule hides
// (index.html:71: .action-tip, .hidden-label, .status-note). They keep their place
// when tips go off because visibility:hidden does too - the assertions below check
// the rectangles, not only the visibility, because collapsing a row instead would be
// a visual change the web does not make.
using System;
using System.Collections.Generic;
using NeonTeahouse.Content;
using NeonTeahouse.Flow;
using NeonTeahouse.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace NeonTeahouse.Tests
{
    public sealed class Day1SettingsViewTests
    {
        private GameObject canvasObject;
        private Day1View view;
        private Day1Content content;

        [SetUp]
        public void SetUp()
        {
            content = Day1ContentLoader.Load(
                TestFiles.Read("Assets/NeonTeahouse/Data/day1.json"));
            canvasObject = new GameObject(
                "Canvas",
                typeof(Canvas),
                typeof(CanvasScaler),
                typeof(GraphicRaycaster));
            canvasObject.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            view = Day1View.Create(canvasObject.transform);
            view.CloseMenu();
            Canvas.ForceUpdateCanvases();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(canvasObject);
        }

        // ---------------------------------------------------------------- the panel

        [Test]
        public void SettingsPanel_StartsClosedAndIsOpenedByItsButton()
        {
            Assert.That(view.SettingsVisible, Is.False);

            view.SettingsButton.onClick.Invoke();
            Assert.That(view.SettingsVisible, Is.True);

            view.SettingsCloseButton.onClick.Invoke();
            Assert.That(view.SettingsVisible, Is.False, "the web page has a 返回 button; " +
                "this panel needs the same one-handed way out.");
        }

        [Test]
        public void Render_LeavesTheSettingsPanelWhereThePlayerLeftIt()
        {
            view.SettingsButton.onClick.Invoke();

            foreach (var snapshot in SampleSnapshots())
            {
                view.Render(snapshot, content);
                Assert.That(
                    view.SettingsVisible,
                    Is.True,
                    "Render() drives every other panel from the phase, so a player who " +
                    "opened the settings during a modal phase must not lose them; " +
                    "failed at " + snapshot.Phase + ".");
            }
        }

        [Test]
        public void SettingsPanel_SitsBelowTheNoticeInTheSiblingOrder()
        {
            view.SettingsButton.onClick.Invoke();
            Assert.That(view.SettingsVisible, Is.True);

            var settingsIndex = view.SettingsPanel.transform.GetSiblingIndex();
            var noticeIndex = view.NoticePanel.transform.GetSiblingIndex();
            Assert.That(settingsIndex, Is.LessThan(noticeIndex));
            foreach (Transform sibling in view.transform)
            {
                if (sibling.gameObject == view.SettingsPanel ||
                    sibling.gameObject == view.NoticePanel ||
                    !sibling.gameObject.activeInHierarchy)
                {
                    continue;
                }

                Assert.That(sibling.GetSiblingIndex(), Is.LessThan(settingsIndex),
                    sibling.name + " must remain below the open settings panel.");
            }
        }

        // ---------------------------------------------------------------- the controls

        [Test]
        public void AutoSaveSwitch_StartsOnAndRequestsOneWriteWithTheNewValue()
        {
            Assert.That(view.AutoSaveToggle.isOn, Is.True);
            Assert.That(view.TipsToggle.isOn, Is.True);

            var requests = new List<Day1Settings>();
            view.SettingsChanged += requests.Add;

            view.SettingsButton.onClick.Invoke();
            Assert.That(view.SettingsVisible, Is.True);
            view.AutoSaveToggle.isOn = false;

            Assert.That(requests, Has.Count.EqualTo(1));
            Assert.That(requests[0].AutoSave, Is.False);
            Assert.That(requests[0].Tips, Is.True, "the untouched switch keeps its value.");
        }

        /// <summary>
        /// The volume is the one control a player drags rather than clicks, and the write
        /// behind a settings change is forced past the autosave switch. So the label
        /// follows the handle live and the write waits for the panel to close: one entry
        /// per deliberate change, never one per tick.
        /// </summary>
        [Test]
        public void VolumeSlider_LabelsLiveAndWritesOnceWhenThePanelCloses()
        {
            Assert.That(view.VolumeSlider.minValue, Is.EqualTo(Day1Settings.MinimumVolume));
            Assert.That(view.VolumeSlider.maxValue, Is.EqualTo(Day1Settings.MaximumVolume));
            Assert.That(
                view.VolumeSlider.wholeNumbers,
                Is.False,
                "the gain needs the in-between values an integer slider cannot express.");

            var requests = new List<Day1Settings>();
            view.SettingsChanged += requests.Add;

            view.SettingsButton.onClick.Invoke();
            Assert.That(view.SettingsVisible, Is.True);
            view.VolumeSlider.value = 0.25f;
            view.VolumeSlider.value = 0.6f;
            Assert.That(requests, Is.Empty, "dragging must not write on every tick.");
            StringAssert.Contains("60", view.VolumeValueText.text);

            view.SettingsCloseButton.onClick.Invoke();
            Assert.That(requests, Has.Count.EqualTo(1));
            Assert.That(requests[0].VolumeForAudio, Is.EqualTo(0.6f).Within(0.0001f));
            Assert.That(requests[0].AutoSave, Is.True, "the untouched switches stay on.");

            view.SettingsButton.onClick.Invoke();
            view.SettingsCloseButton.onClick.Invoke();
            Assert.That(
                requests,
                Has.Count.EqualTo(1),
                "leaving the panel twice must not write twice; only a changed value counts.");
        }

        [Test]
        public void ApplySettings_SyncsTheControlsWithoutRequestingAWrite()
        {
            var requests = new List<Day1Settings>();
            view.SettingsChanged += requests.Add;

            view.ApplySettings(new Day1Settings
            {
                autosave = false,
                tips = false,
                volume = 0.2f
            });

            Assert.That(requests, Is.Empty, "restoring a saved value is not the player " +
                "changing one; echoing here would write on every boot.");
            Assert.That(view.AutoSaveToggle.isOn, Is.False);
            Assert.That(view.TipsToggle.isOn, Is.False);
            Assert.That(view.VolumeSlider.value, Is.EqualTo(0.2f).Within(0.0001f));
            Assert.That(view.TipsVisible, Is.False);

            var roundTripped = view.CurrentSettings;
            Assert.That(roundTripped.AutoSave, Is.False);
            Assert.That(roundTripped.Tips, Is.False);
            Assert.That(roundTripped.VolumeForAudio, Is.EqualTo(0.2f).Within(0.0001f));

            view.SettingsButton.onClick.Invoke();
            view.SettingsCloseButton.onClick.Invoke();
            Assert.That(
                requests,
                Is.Empty,
                "a restored block is already the live state: reopening the panel and leaving " +
                "it must not read as a change and force a write.");
        }

        /// <summary>
        /// The downgrade hole spec 3.8's settings channel would otherwise leave open: no control on
        /// this panel can set the presenter tier, so the getter has to echo the block ApplySettings
        /// was handed rather than rebuild one from the three widgets it owns. Without the echo, one
        /// volume drag writes FramePrimary over a save that booted in CubismPrimary.
        /// </summary>
        [Test]
        public void CurrentSettings_EchoesThePresenterModeNoControlOnThisPanelCanSet()
        {
            view.ApplySettings(new Day1Settings
            {
                autosave = true,
                tips = true,
                volume = 0.6f,
                presenterMode = PresenterMode.CubismPrimary
            });

            var roundTripped = view.CurrentSettings;
            Assert.That(
                roundTripped.PresenterMode,
                Is.EqualTo(PresenterMode.CubismPrimary),
                "the view holds no widget for the tier: it must carry the stored one through, not " +
                "default it back to FramePrimary.");

            // The widgets still do their own job, and a real change still commits through the same
            // getter, so the echo must not swallow the volume the player moved.
            view.SettingsButton.onClick.Invoke();
            view.VolumeSlider.value = 0.3f;
            view.SettingsCloseButton.onClick.Invoke();
            Assert.That(
                roundTripped.VolumeForAudio,
                Is.EqualTo(0.6f).Within(0.0001f),
                "precondition: the block read before the drag carried the applied volume.");
            Assert.That(
                view.CurrentSettings.VolumeForAudio,
                Is.EqualTo(0.3f).Within(0.0001f));
            Assert.That(
                view.CurrentSettings.PresenterMode,
                Is.EqualTo(PresenterMode.CubismPrimary),
                "and still after it: the two halves of the block travel together or not at all.");
        }

        // ---------------------------------------------------------------- the tips

        [Test]
        public void ProductionCopy_RemovesTheThreeLegacyTips()
        {
            Assert.That(view.TipActionLabel.text, Is.Empty);
            Assert.That(view.TipHiddenLabel.text, Is.Empty);
            Assert.That(
                view.TipStatusNote.text,
                Is.Empty);
        }

        [Test]
        public void TipsOff_HidesExactlyTheThreeLabelsAndKeepsTheirPlace()
        {
            var rectangles = new[]
            {
                (RectTransform)view.TipActionLabel.transform,
                (RectTransform)view.TipHiddenLabel.transform,
                (RectTransform)view.TipStatusNote.transform
            };
            var before = new List<string>();
            foreach (var rect in rectangles)
            {
                before.Add(rect.anchoredPosition + " " + rect.sizeDelta);
                Assert.That(rect.gameObject.activeSelf, Is.False);
            }

            view.ApplySettings(new Day1Settings { tips = false });

            for (var index = 0; index < rectangles.Length; index++)
            {
                Assert.That(
                    rectangles[index].gameObject.activeSelf,
                    Is.False,
                    "tip " + index + " must go invisible with body.no-tips.");
                Assert.That(
                    rectangles[index].anchoredPosition + " " + rectangles[index].sizeDelta,
                    Is.EqualTo(before[index]),
                    "visibility:hidden keeps the layout; collapsing these rows instead " +
                    "would move the rest of the screen.");
            }
            Assert.That(view.TipsVisible, Is.False);

            view.ApplySettings(new Day1Settings { tips = true });
            Assert.That(view.TipsVisible, Is.False, "Legacy settings must not restore removed production copy.");
        }

        [Test]
        public void TipsOff_StillHidesTheLabelsWhenThePanelIsReopened()
        {
            view.ApplySettings(new Day1Settings { tips = false });

            view.SettingsButton.onClick.Invoke();
            Assert.That(view.TipsVisible, Is.False, "opening the panel reads the settings " +
                "back into the controls (main_extended.js:386-389); it must not reset them.");
            view.SettingsCloseButton.onClick.Invoke();
            Assert.That(view.TipsVisible, Is.False);
        }

        // ---------------------------------------------------------------- the write state

        [Test]
        public void SaveStateLabels_MirrorTheWebTopbarStrings()
        {
            Assert.That(view.SaveStateText.text, Is.EqualTo("未保存"));
            Assert.That(
                Day1View.SaveStateLabel(Day1SaveState.Unsaved), Is.EqualTo("未保存"));
            Assert.That(
                Day1View.SaveStateLabel(Day1SaveState.Saved), Is.EqualTo("已保存"));
            Assert.That(
                Day1View.SaveStateLabel(Day1SaveState.AutoSaveOff), Is.EqualTo("自动保存关闭"));
            Assert.That(
                Day1View.SaveStateLabel(Day1SaveState.Failed), Is.EqualTo("保存失败"));

            view.SetSaveState(Day1SaveState.AutoSaveOff);
            Assert.That(view.SaveStateText.text, Is.EqualTo("自动保存关闭"));
            Assert.That(view.SaveState, Is.EqualTo(Day1SaveState.AutoSaveOff));
        }

        [Test]
        public void TheSettingsHudNodes_DoNotCrowdTheExistingColumns()
        {
            // statusText owns x 24..1024 of the top band and ContextPanel owns the right
            // column from y 250. The 2026-09-20 parity round traced two clipped labels to
            // nodes placed without measuring that geometry, so the two new HUD entries are
            // pinned to the band that was measured free: right edge of the top band,
            // left of the settings button.
            Assert.That(
                view.SaveStateText.rectTransform.anchoredPosition.x,
                Is.LessThanOrEqualTo(LeftEdge(view.SettingsButton.GetComponent<RectTransform>()) + 0.01f),
                "the save-state readout must end before the settings button starts.");
            Assert.That(
                LeftDistance(view.SaveStateText.rectTransform),
                Is.LessThan(896f),
                "896 = 1920 - 1024, the right edge of statusText, so staying inside that " +
                "distance keeps the readout clear of the stat line.");
            Assert.That(
                TopEdge(view.SettingsButton.GetComponent<RectTransform>()),
                Is.GreaterThanOrEqualTo(-64f),
                "the top band runs to y 64, where SceneHeaderPanel starts and ContextPanel " +
                "sits below it; a 44-high row may not reach into either.");
            Assert.That(
                CenterY(view.SaveStateText.rectTransform),
                Is.EqualTo(CenterY(view.SettingsButton.GetComponent<RectTransform>())).Within(0.5f),
                "they read as one topbar row.");
        }

        /// <summary>
        /// Both HUD nodes anchor to the top-right corner with pivot (1, 1), so
        /// anchoredPosition.x is the negative distance of the right edge from the canvas
        /// right edge, and adding the width gives the same reading for the left edge.
        /// </summary>
        private static float RightEdge(RectTransform rect)
        {
            return rect.anchoredPosition.x;
        }

        private static float LeftEdge(RectTransform rect)
        {
            return rect.anchoredPosition.x - rect.sizeDelta.x;
        }

        private static float LeftDistance(RectTransform rect)
        {
            return -(rect.anchoredPosition.x - rect.sizeDelta.x);
        }

        private static float TopEdge(RectTransform rect)
        {
            return rect.anchoredPosition.y - rect.sizeDelta.y;
        }

        private static float CenterY(RectTransform rect)
        {
            return rect.anchoredPosition.y - rect.sizeDelta.y / 2f;
        }

        private static List<Day1Snapshot> SampleSnapshots()
        {
            var ready = Day1Fixtures.CreateReadyFlow();
            var observed = Day1Fixtures.CreateReadyFlow();
            Assert.That(observed.Dispatch(Day1Command.Observe()).Accepted, Is.True);
            var feedback = Day1Fixtures.CreateFeedbackSnapshot();
            var complete = Day1Fixtures.CreateCompleteDay().Snapshot;

            return new List<Day1Snapshot>
            {
                Day1Fixtures.CreateFlow().Snapshot,
                ready.Snapshot,
                observed.Snapshot,
                feedback,
                complete
            };
        }
    }
}
