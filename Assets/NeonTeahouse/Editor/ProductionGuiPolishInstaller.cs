using System;
using NeonTeahouse.UI;
using NeonTeahouse.UI.Production;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace NeonTeahouse.Editor
{
    /// <summary>Idempotent installer applying Cyber-Chang'an VA-11 HALL-A opacity, theme cohesion, and layout fixes across all Formal prefabs and Day1VerticalSlice.</summary>
    public static class ProductionGuiPolishInstaller
    {
        private const string ScenePath = "Assets/NeonTeahouse/Scenes/Day1VerticalSlice.unity";

        [MenuItem("Neon Teahouse/Production UI/Apply GUI Theme Opacity & Layout Polish")]
        public static void ApplyAll()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Exit Play Mode before applying GUI polish.");

            var theme = AssetDatabase.LoadAssetAtPath<GameUITheme>(ProductionServicePageBuilder.ThemePath);
            if (theme == null || theme.font == null)
                throw new InvalidOperationException("Missing GameUITheme at " + ProductionServicePageBuilder.ThemePath);

            SyncThemeAsset(theme);

            EditPrefab(ProductionUtilityPagesBuilder.MenuPath, root => UpgradeMainMenu(root.GetComponent<FormalUtilityPage>(), theme));
            EditPrefab(ProductionUtilityPagesBuilder.SettingsPath, root => UpgradeSettings(root.GetComponent<FormalUtilityPage>(), theme));
            EditPrefab(ProductionServicePageBuilder.PrefabPath, root => UpgradeServicePage(root.GetComponent<FormalServicePage>(), theme));
            EditPrefab(ProductionNarrativePageBuilder.PrefabPath, root => UpgradeNarrativePage(root.GetComponent<FormalNarrativePage>(), theme));
            EditPrefab(ProductionTeaGuidanceBuilder.Path, root => UpgradeTeaGuidance(root.GetComponent<TeaGuidancePanel>(), theme));
            EditPrefab(ProductionBackroomPagesBuilder.RoomPath, root => UpgradeBackroomHub(root.GetComponent<FormalBackroomPage>(), theme));
            EditPrefab(ProductionBackroomPagesBuilder.PhonePath, root => UpgradePhonePage(root.GetComponent<FormalBackroomPage>(), theme));
            EditPrefab(ProductionBackroomPagesBuilder.NightPath, root => UpgradeNightPage(root.GetComponent<FormalBackroomPage>(), theme));
            EditPrefab(ProductionArchivePagesBuilder.JournalPath, root => UpgradeJournalPage(root.GetComponent<FormalArchivePage>(), theme));
            EditPrefab(ProductionArchivePagesBuilder.CabinetPath, root => UpgradeArchiveListPage(root.GetComponent<FormalArchivePage>(), theme));
            EditPrefab(ProductionArchivePagesBuilder.RecapPath, root => UpgradeArchiveListPage(root.GetComponent<FormalArchivePage>(), theme));
            EditPrefab(ProductionArchivePagesBuilder.RecipePath, root => UpgradeArchiveEntry(root.GetComponent<FormalArchiveEntry>(), theme));
            EditPrefab(ProductionArchivePagesBuilder.TranscriptPath, root => UpgradeArchiveEntry(root.GetComponent<FormalArchiveEntry>(), theme));
            EditPrefab(ProductionCinematicControlsBuilder.PrefabPath, root => UpgradeCinematicControls(root.GetComponent<FormalCinematicControls>(), theme));
            EditPrefab(ProductionFinalUiBuilder.SummaryPath, root => UpgradeFinalUi(root.GetComponent<FormalFinalUiPage>(), theme));
            EditPrefab(ProductionFinalUiBuilder.DeparturePath, root => UpgradeFinalUi(root.GetComponent<FormalFinalUiPage>(), theme));
            EditPrefab(ProductionFinalUiBuilder.NoticePath, root => UpgradeFinalUi(root.GetComponent<FormalFinalUiPage>(), theme));
            EditPrefab(DialogueReadingControlsBuilder.PrefabPath, root => UpgradeReadingControls(root.GetComponent<DialogueReadingControlsBar>(), theme));

            AssetDatabase.SaveAssets();

            var previousScene = SceneManager.GetActiveScene().path;
            var scene = SceneManager.GetActiveScene();
            var opened = false;
            if (!scene.isLoaded || !string.Equals(scene.path, ScenePath, StringComparison.Ordinal))
            {
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
                opened = true;
            }

            foreach (var page in Object.FindObjectsByType<FormalUtilityPage>(FindObjectsInactive.Include))
            {
                if (page.gameObject.scene != scene) continue;
                if (page.kind == FormalUtilityPageKind.MainMenu) UpgradeMainMenu(page, theme);
                else UpgradeSettings(page, theme);
            }
            foreach (var page in Object.FindObjectsByType<FormalServicePage>(FindObjectsInactive.Include))
                if (page.gameObject.scene == scene) UpgradeServicePage(page, theme);
            foreach (var page in Object.FindObjectsByType<FormalNarrativePage>(FindObjectsInactive.Include))
                if (page.gameObject.scene == scene) UpgradeNarrativePage(page, theme);
            foreach (var panel in Object.FindObjectsByType<TeaGuidancePanel>(FindObjectsInactive.Include))
                if (panel.gameObject.scene == scene) UpgradeTeaGuidance(panel, theme);
            foreach (var page in Object.FindObjectsByType<FormalBackroomPage>(FindObjectsInactive.Include))
            {
                if (page.gameObject.scene != scene) continue;
                if (page.kind == FormalBackroomPageKind.Room) UpgradeBackroomHub(page, theme);
                else if (page.kind == FormalBackroomPageKind.Phone) UpgradePhonePage(page, theme);
                else if (page.kind == FormalBackroomPageKind.NightTeahouse) UpgradeNightPage(page, theme);
            }
            foreach (var page in Object.FindObjectsByType<FormalArchivePage>(FindObjectsInactive.Include))
            {
                if (page.gameObject.scene != scene) continue;
                if (page.kind == FormalArchivePageKind.Journal) UpgradeJournalPage(page, theme);
                else UpgradeArchiveListPage(page, theme);
            }
            foreach (var controls in Object.FindObjectsByType<FormalCinematicControls>(FindObjectsInactive.Include))
                if (controls.gameObject.scene == scene) UpgradeCinematicControls(controls, theme);
            foreach (var page in Object.FindObjectsByType<FormalFinalUiPage>(FindObjectsInactive.Include))
                if (page.gameObject.scene == scene) UpgradeFinalUi(page, theme);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            if (!opened && !string.IsNullOrEmpty(previousScene) && previousScene != ScenePath)
                EditorSceneManager.OpenScene(previousScene, OpenSceneMode.Single);

            Debug.Log("ProductionGuiPolishInstaller.ApplyAll completed across all Formal prefabs and Day1VerticalSlice.");
        }

        private static void SyncThemeAsset(GameUITheme theme)
        {
            theme.ink = new Color32(19, 23, 36, 255);
            theme.body = new Color32(234, 224, 200, 255);
            theme.gold = new Color32(229, 174, 88, 255);
            theme.secondary = new Color32(109, 155, 162, 255);
            theme.panel = new Color32(13, 16, 25, 255);
            theme.button = new Color32(76, 58, 54, 255);
            theme.buttonIdle = new Color32(24, 33, 51, 255);
            theme.selected = new Color32(76, 58, 54, 255);
            theme.border = new Color32(57, 110, 120, 255);
            theme.neonCyan = new Color32(66, 212, 206, 255);
            theme.neonCrimson = new Color32(232, 82, 88, 255);
            theme.woodBronze = new Color32(140, 107, 75, 255);
            theme.panelTranslucent = new Color32(13, 16, 25, 252);
            theme.surfaceElevated = new Color32(20, 26, 41, 255);
            EditorUtility.SetDirty(theme);
        }

        private static void UpgradeMainMenu(FormalUtilityPage page, GameUITheme theme)
        {
            if (page == null) return;
            SetImageColor(page.transform.Find("TitlePanel"), theme.panelTranslucent, false);
            SetImageColor(page.transform.Find("MenuPanel"), theme.panelTranslucent, false);
            Record(page);
        }

        private static void UpgradeSettings(FormalUtilityPage page, GameUITheme theme)
        {
            if (page == null) return;
            SetImageColor(page.transform.Find("SettingsSurface"), theme.panel, false);
            Record(page);
        }

        private static void UpgradeServicePage(FormalServicePage page, GameUITheme theme)
        {
            if (page == null) return;
            var root = page.transform;

            // Top row: ServiceHeading [12..330], SaveStatusBounds [334..424], ToolbarBounds [432..628]
            if (page.header != null)
            {
                var hRect = (RectTransform)page.header.transform;
                Place(hRect, 12, 5, 318, 21);
                SetImageColor(hRect, theme.panelTranslucent, false);
                Record(hRect);
            }
            if (page.title != null)
            {
                Place(page.title.rectTransform, 4, 0, 220, 21);
                Record(page.title.rectTransform);
            }
            if (page.subtitle != null)
            {
                Place(page.subtitle.rectTransform, 226, 1, 88, 19);
                page.subtitle.alignment = TextAnchor.MiddleRight;
                Record(page.subtitle.rectTransform);
                Record(page.subtitle);
            }
            if (page.saveStatusBounds != null)
            {
                Place(page.saveStatusBounds, 334, 5, 90, 21);
                Record(page.saveStatusBounds);
                var scrim = page.saveStatusBounds.Find("SaveStatusScrim") as RectTransform;
                if (scrim != null)
                {
                    Fill(scrim);
                    SetImageColor(scrim, theme.panelTranslucent, false);
                    EnsureDirectPixelBorder(scrim, theme);
                    Record(scrim);
                }
            }
            if (page.toolbarBounds != null)
            {
                Place(page.toolbarBounds, 432, 5, 196, 22);
                Record(page.toolbarBounds);
            }
            var taskScrim = root.Find("TaskScrim") as RectTransform;
            if (taskScrim != null)
            {
                Place(taskScrim, 432, 29, 196, 17);
                SetImageColor(taskScrim, theme.panelTranslucent, false);
                EnsureDirectPixelBorder(taskScrim, theme);
                Record(taskScrim);
            }
            if (page.task != null)
            {
                Place(page.task.rectTransform, 438, 30, 184, 15);
                page.task.alignment = TextAnchor.MiddleLeft;
                Record(page.task);
                Record(page.task.rectTransform);
            }

            // Stage frame, portrait (preserving 256x224 invariant), and separated counter bar
            var counterTop = root.Find("CounterTop") as RectTransform;
            if (counterTop != null)
            {
                Place(counterTop, 12, 28, 412, 214);
                SetImageColor(counterTop, Color.clear, false);
                EnsureDirectPixelBorder(counterTop, theme);
                Record(counterTop);
            }
            if (page.characterViewport != null)
            {
                Place(page.characterViewport, 84, 25, 256, 224);
                Record(page.characterViewport);
            }
            var counter = root.Find("Counter") as RectTransform;
            if (counter != null)
            {
                Place(counter, 12, 243, 412, 3);
                SetImageColor(counter, theme.woodBronze, false);
                Record(counter);
            }

            // Left dialogue / responses / feedback band (y=248..352, h=104)
            if (page.dialoguePanel != null)
            {
                var dRect = (RectTransform)page.dialoguePanel.transform;
                Place(dRect, 12, 248, 412, 104);
                Record(dRect);
                if (page.nameplate != null)
                {
                    Place(page.nameplate.rectTransform, 8, 5, 272, 17);
                    Record(page.nameplate.rectTransform);
                }
                if (page.dialogueScroll != null)
                {
                    var dr = (RectTransform)page.dialogueScroll.transform;
                    Place(dr, 8, 23, 396, 48);
                    SetImageColor(dr, Color.clear, true);
                    Record(dr);
                }
                if (page.body != null)
                {
                    var br = page.body.rectTransform;
                    br.anchorMin = new Vector2(0, 1);
                    br.anchorMax = Vector2.one;
                    br.pivot = new Vector2(0, 1);
                    br.anchoredPosition = Vector2.zero;
                    br.sizeDelta = new Vector2(-8, 48);
                    Record(br);
                }
                if (page.information != null) { Place((RectTransform)page.information.transform, 8, 75, 88, 24); Record(page.information.transform); }
                if (page.advance != null) { Place((RectTransform)page.advance.transform, 320, 75, 84, 24); Record(page.advance.transform); }
            }

            if (page.actionPanel != null)
            {
                Place((RectTransform)page.actionPanel.transform, 20, 323, 310, 24);
                Record(page.actionPanel.transform);
                if (page.observe != null) { PlaceAndInsetButton(page.observe, 0, 0, 84, 24, 4, 3); }
                if (page.converse != null) { PlaceAndInsetButton(page.converse, 90, 0, 84, 24, 4, 3); }
                if (page.brew != null) { PlaceAndInsetButton(page.brew, 180, 0, 116, 24, 4, 3); }
            }

            if (page.feedbackPanel != null)
            {
                var fRect = (RectTransform)page.feedbackPanel.transform;
                Place(fRect, 12, 248, 412, 104);
                Record(fRect);
                if (page.feedbackTitle != null) { Place(page.feedbackTitle.rectTransform, 8, 5, 396, 17); Record(page.feedbackTitle.rectTransform); }
                if (page.feedbackScroll != null)
                {
                    var fr = (RectTransform)page.feedbackScroll.transform;
                    Place(fr, 8, 23, 396, 48);
                    SetImageColor(fr, Color.clear, true);
                    Record(fr);
                }
                if (page.feedbackBody != null)
                {
                    var fb = page.feedbackBody.rectTransform;
                    fb.anchorMin = new Vector2(0, 1);
                    fb.anchorMax = Vector2.one;
                    fb.pivot = new Vector2(0, 1);
                    fb.anchoredPosition = Vector2.zero;
                    fb.sizeDelta = new Vector2(-8, 48);
                    Record(fb);
                }
                if (page.feedbackDetailsButton != null) { Place((RectTransform)page.feedbackDetailsButton.transform, 8, 75, 88, 24); Record(page.feedbackDetailsButton.transform); }
                if (page.feedbackContinue != null) { Place((RectTransform)page.feedbackContinue.transform, 300, 75, 104, 24); Record(page.feedbackContinue.transform); }
            }

            if (page.choicesPanel != null)
            {
                var cRect = (RectTransform)page.choicesPanel.transform;
                Place(cRect, 12, 248, 412, 104);
                Record(cRect);
                if (page.choicePromptScroll != null)
                {
                    var pr = (RectTransform)page.choicePromptScroll.transform;
                    Place(pr, 8, 5, 338, 32);
                    SetImageColor(pr, Color.clear, true);
                    Record(pr);
                }
                if (page.choiceInformation != null) { Place((RectTransform)page.choiceInformation.transform, 352, 5, 52, 22); Record(page.choiceInformation.transform); }
                var optVp = page.choicesPanel.transform.Find("OptionsViewport") as RectTransform;
                if (optVp != null)
                {
                    Place(optVp, 8, 39, 396, 60);
                    SetImageColor(optVp, Color.clear, true);
                    Record(optVp);
                }
            }

            if (page.observationPanel != null)
            {
                Place((RectTransform)page.observationPanel.transform, 432, 48, 196, 300);
                Record(page.observationPanel.transform);
            }

            // Right column TeaWorkspace (sizeDelta 196x300 invariant!) with 4px+ slider-to-tick clearance
            if (page.teaPanel != null)
            {
                var tea = (RectTransform)page.teaPanel.transform;
                Place(tea, 432, 48, 196, 300);
                Record(tea);
                if (page.preparationTitle != null) { Place(page.preparationTitle.rectTransform, 8, 5, 92, 20); Record(page.preparationTitle.rectTransform); }
                var guideBtn = tea.Find("TeaGuidanceButton") as RectTransform;
                if (guideBtn != null) { Place(guideBtn, 108, 4, 80, 22); Record(guideBtn); }
                if (page.preparationStatus != null) { Place(page.preparationStatus.rectTransform, 8, 27, 180, 28); Record(page.preparationStatus.rectTransform); }
                if (page.preparationTemperature != null) { Place(page.preparationTemperature.rectTransform, 8, 56, 180, 15); Record(page.preparationTemperature.rectTransform); }
                if (page.temperatureSlider != null)
                {
                    var sliderRect = (RectTransform)page.temperatureSlider.transform;
                    Place(sliderRect, 8, 73, 180, 12);
                    Record(sliderRect);
                    if (page.temperatureSlider.handleRect != null && page.temperatureSlider.handleRect.parent is RectTransform handleArea)
                    {
                        handleArea.anchorMin = new Vector2(0, 0.5f);
                        handleArea.anchorMax = new Vector2(1, 0.5f);
                        handleArea.pivot = new Vector2(0.5f, 0.5f);
                        handleArea.anchoredPosition = Vector2.zero;
                        handleArea.sizeDelta = new Vector2(-6, 10);
                        Record(handleArea);
                        page.temperatureSlider.handleRect.sizeDelta = new Vector2(6, 0);
                        Record(page.temperatureSlider.handleRect);
                    }
                }
                var ticks = tea.Find("TempTicks") as RectTransform;
                if (ticks != null) { Place(ticks, 8, 89, 180, 14); Record(ticks); }
                for (var i = 0; i < 4; i++)
                {
                    if (page.leaves[i] != null) { Place((RectTransform)page.leaves[i].transform, 8 + i * 46, 106, 42, 40); Record(page.leaves[i].transform); }
                    if (page.addons[i] != null) { Place((RectTransform)page.addons[i].transform, 8 + i * 46, 150, 42, 38); Record(page.addons[i].transform); }
                }
                if (page.cup != null) { Place(page.cup, 108, 191, 76, 60); Record(page.cup); }
                if (page.preparationSelection != null) { Place(page.preparationSelection.rectTransform, 8, 193, 96, 50); Record(page.preparationSelection.rectTransform); }
                if (page.infusionProgress != null) { Place((RectTransform)page.infusionProgress.transform, 8, 254, 98, 6); Record(page.infusionProgress.transform); }
                if (page.infusionTime != null) { Place(page.infusionTime.rectTransform, 110, 249, 78, 16); Record(page.infusionTime.rectTransform); }
                if (page.preparationReset != null) { Place((RectTransform)page.preparationReset.transform, 8, 270, 56, 24); Record(page.preparationReset.transform); }
                if (page.preparationAction != null) { Place((RectTransform)page.preparationAction.transform, 100, 270, 88, 24); Record(page.preparationAction.transform); }
            }

            page.ApplyTheme();
            Record(page);
        }

        private static void UpgradeNarrativePage(FormalNarrativePage page, GameUITheme theme)
        {
            if (page == null) return;
            var headerSlot = page.Find("header")?.rect;
            if (headerSlot != null)
            {
                Place(headerSlot, 20, 8, 368, 48);
                Record(headerSlot);
            }
            var titleSlot = page.Find("title")?.rect;
            if (titleSlot != null) { Place(titleSlot, 10, 3, 348, 22); Record(titleSlot); }
            var subSlot = page.Find("subtitle")?.rect;
            if (subSlot != null) { Place(subSlot, 10, 26, 286, 18); Record(subSlot); }
            var metaSlot = page.Find("meta")?.rect;
            if (metaSlot != null) { Place(metaSlot, 300, 26, 58, 18); Record(metaSlot); }

            if (page.normalGroup != null)
            {
                SetImageColor(page.normalGroup.transform, theme.panelTranslucent, false);
                EnsureDirectPixelBorder(page.normalGroup.transform, theme);
            }
            if (page.normalReading?.scroll != null)
            {
                SetImageColor(page.normalReading.scroll.transform, Color.clear, true);
                Record(page.normalReading.scroll.transform);
            }

            // Choice mode shifted lower (y=194..326) to clear Taki's torso & framed cleanly
            if (page.promptGroup != null)
            {
                var pRect = (RectTransform)page.promptGroup.transform;
                Place(pRect, 20, 194, 600, 44);
                SetImageColor(pRect, theme.panelTranslucent, false);
                EnsureDirectPixelBorder(pRect, theme);
                Record(pRect);
            }
            if (page.promptReading?.scroll != null)
            {
                var prRect = (RectTransform)page.promptReading.scroll.transform;
                Place(prRect, 12, 5, 576, 34);
                SetImageColor(prRect, Color.clear, true);
                Record(prRect);
            }
            if (page.choiceGroup != null)
            {
                var cgRect = (RectTransform)page.choiceGroup.transform;
                Place(cgRect, 20, 242, 600, 84);
                SetImageColor(cgRect, theme.panelTranslucent, false);
                EnsureDirectPixelBorder(cgRect, theme);
                Record(cgRect);
                var choicesVp = cgRect.Find("Choices") as RectTransform;
                if (choicesVp != null)
                {
                    Fill(choicesVp);
                    SetImageColor(choicesVp, Color.clear, true);
                    Record(choicesVp);
                }
            }
            if (page.saveStatusBounds != null)
            {
                SetImageColor(page.saveStatusBounds, theme.panelTranslucent, false);
                EnsureDirectPixelBorder(page.saveStatusBounds, theme);
                Record(page.saveStatusBounds);
            }
            Record(page);
        }

        private static void UpgradeTeaGuidance(TeaGuidancePanel panel, GameUITheme theme)
        {
            if (panel == null) return;
            var scrim = panel.transform.Find("Scrim") as RectTransform;
            if (scrim == null)
            {
                var node = new GameObject("Scrim", typeof(RectTransform), typeof(Image));
                node.transform.SetParent(panel.transform, false);
                scrim = (RectTransform)node.transform;
            }
            scrim.SetAsFirstSibling();
            Fill(scrim);
            SetImageColor(scrim, new Color(0.02f, 0.03f, 0.055f, 0.78f), false);
            Record(scrim);

            var surface = panel.transform.Find("Surface") as RectTransform;
            if (surface != null)
            {
                Place(surface, 12, 32, 412, 316);
                SetImageColor(surface, theme.panel, true);
                Record(surface);
            }
            if (panel.title != null) { Place(panel.title.rectTransform, 12, 10, 300, 22); Record(panel.title.rectTransform); }
            if (panel.closeSlot != null) { Place(panel.closeSlot, 320, 10, 80, 24); Record(panel.closeSlot); }
            if (panel.tabs != null)
            {
                for (var i = 0; i < panel.tabs.Length; i++)
                {
                    var tab = panel.tabs[i];
                    if (tab == null) continue;
                    Place((RectTransform)tab.transform, 12 + i * 130, 38, 126, 28);
                    // Preserve TeaGuidancePresentationPlayModeTests invariants: Image.color=white, normalColor=theme.ink
                    if (tab.targetGraphic is Image img)
                    {
                        img.sprite = null; img.overrideSprite = null; img.color = Color.white;
                        Record(img);
                    }
                    tab.transition = Selectable.Transition.ColorTint;
                    var colors = tab.colors;
                    colors.normalColor = colors.disabledColor = theme.ink;
                    colors.highlightedColor = colors.selectedColor = colors.pressedColor = theme.button;
                    colors.colorMultiplier = 1; colors.fadeDuration = .1f;
                    tab.colors = colors;
                    Record(tab);
                    Record(tab.transform);
                }
            }
            if (panel.scroll?.viewport != null)
            {
                // Height 206 aligns cleanly to 13 whole lines (113 + 12*15.67 = 301..311.7 vs 314) without slicing bottom glyphs
                Place(panel.scroll.viewport, 12, 72, 388, 206);
                SetImageColor(panel.scroll.viewport, Color.clear, true);
                Record(panel.scroll.viewport);
            }
            if (panel.scrollbar != null) { Place((RectTransform)panel.scrollbar.transform, 394, 72, 6, 206); Record(panel.scrollbar.transform); }
            if (panel.scrollHint != null) { Place(panel.scrollHint.rectTransform, 12, 284, 376, 14); Record(panel.scrollHint.rectTransform); }
            Record(panel);
        }

        private static void UpgradeBackroomHub(FormalBackroomPage page, GameUITheme theme)
        {
            if (page == null) return;
            SetImageColor(page.transform.Find("RoomHeader"), theme.panelTranslucent, true);
            SetImageColor(page.transform.Find("NightDesk"), theme.panelTranslucent, true);
            var mono = page.Find("monologue")?.rect;
            if (mono != null) SetImageColor(mono, Color.clear, true);
            Record(page);
        }

        private static void UpgradePhonePage(FormalBackroomPage page, GameUITheme theme)
        {
            if (page == null) return;
            SetImageColor(page.transform.Find("PhoneShell"), theme.panel, true);
            Record(page);
        }

        private static void UpgradeNightPage(FormalBackroomPage page, GameUITheme theme)
        {
            if (page == null) return;
            SetImageColor(page.transform.Find("QuietTeahouse"), theme.panelTranslucent, true);
            Record(page);
        }

        private static void UpgradeJournalPage(FormalArchivePage page, GameUITheme theme)
        {
            if (page == null) return;
            SetImageColor(page.transform.Find("PageSurface"), theme.panel, false);

            var notes = page.transform.Find("NightNotes") as RectTransform;
            if (notes != null)
            {
                Place(notes, 28, 58, 194, 228);
                EnsureDirectPixelBorder(notes, theme, ignoreLayout: true);
                var notesVp = notes.Find("Viewport") as RectTransform;
                if (notesVp != null)
                {
                    notesVp.anchorMin = Vector2.zero;
                    notesVp.anchorMax = Vector2.one;
                    notesVp.offsetMin = new Vector2(2, 2);
                    notesVp.offsetMax = new Vector2(-12, -2);
                    SetImageColor(notesVp, theme.ink, true);
                    Record(notesVp);
                }
                var notesBar = notes.Find("Scrollbar") as RectTransform;
                if (notesBar != null)
                {
                    notesBar.anchorMin = new Vector2(1, 0);
                    notesBar.anchorMax = Vector2.one;
                    notesBar.pivot = Vector2.one;
                    notesBar.anchoredPosition = new Vector2(-3, -3);
                    notesBar.sizeDelta = new Vector2(6, -6);
                    Record(notesBar);
                }
                if (page.notesContent != null)
                {
                    var layout = page.notesContent.GetComponent<VerticalLayoutGroup>();
                    if (layout != null) { layout.padding = new RectOffset(6, 6, 4, 12); Record(layout); }
                }
                Record(notes);
            }
            if (page.scroll != null)
            {
                var jw = (RectTransform)page.scroll.transform;
                Place(jw, 230, 58, 386, 228);
                SetImageColor(jw.Find("Viewport"), theme.ink, true);
                Record(jw);
            }
            PlaceArchiveSlot(page, "status", 28, 292, 456, 18);
            PlaceArchiveSlot(page, "count", 496, 292, 120, 18);
            PlaceArchiveSlot(page, "cabinet", 28, 314, 180, 24);
            PlaceArchiveSlot(page, "save", 224, 314, 180, 24);
            PlaceArchiveSlot(page, "end", 416, 314, 200, 24);
            PlaceArchiveSlot(page, "gate", 416, 314, 200, 24);
            Record(page);
        }

        private static void UpgradeArchiveListPage(FormalArchivePage page, GameUITheme theme)
        {
            if (page == null) return;
            SetImageColor(page.transform.Find("PageSurface"), theme.panel, false);
            if (page.scroll?.viewport != null)
                SetImageColor(page.scroll.viewport, Color.clear, true);
            Record(page);
        }

        private static void UpgradeArchiveEntry(FormalArchiveEntry entry, GameUITheme theme)
        {
            if (entry == null) return;
            SetImageColor(entry.transform, theme.ElevatedSurfaceColor, false);
            Record(entry);
        }

        private static void UpgradeCinematicControls(FormalCinematicControls controls, GameUITheme theme)
        {
            if (controls == null) return;
            SetImageColor(controls.transform.Find("HeadingSurface"), theme.panelTranslucent, false);
            var status = controls.Find("status")?.rect;
            if (status != null) SetImageColor(status.Find("StatusSurface"), theme.panelTranslucent, false);
            Record(controls);
        }

        private static void UpgradeFinalUi(FormalFinalUiPage page, GameUITheme theme)
        {
            if (page == null) return;
            var surfaceColor = page.kind == FormalFinalUiKind.Notice ? theme.panelTranslucent : theme.panel;
            SetImageColor(page.transform.Find("Surface"), surfaceColor, page.kind != FormalFinalUiKind.Notice);
            if (page.kind == FormalFinalUiKind.CampaignSummary)
            {
                foreach (var stat in new[] { "Memory", "Empathy", "Obsession" })
                    SetImageColor(page.transform.Find(stat)?.Find("Surface"), theme.ElevatedSurfaceColor, true);
                SetImageColor(page.transform.Find("OutcomeViewport"), Color.clear, true);
                foreach (var btn in new[] { page.menu, page.recap })
                    ApplyButtonColorBlock(btn, theme);
            }
            Record(page);
        }

        private static void UpgradeReadingControls(DialogueReadingControlsBar bar, GameUITheme theme)
        {
            if (bar == null) return;
            ApplyButtonColorBlock(bar.automatic, theme);
            ApplyButtonColorBlock(bar.readSkip, theme);
            Record(bar);
        }

        private static void ApplyButtonColorBlock(Button button, GameUITheme theme)
        {
            if (button == null || theme == null) return;
            if (button.targetGraphic is Image img) { img.sprite = null; img.overrideSprite = null; img.color = Color.white; Record(img); }
            button.transition = Selectable.Transition.ColorTint;
            var colors = button.colors;
            colors.normalColor = theme.ButtonIdleColor;
            colors.disabledColor = theme.panel;
            colors.highlightedColor = colors.selectedColor = colors.pressedColor = theme.button;
            colors.colorMultiplier = 1;
            colors.fadeDuration = .1f;
            button.colors = colors;
            Record(button);
        }

        private static void PlaceAndInsetButton(Button button, int x, int y, int w, int h, int padX, int padY)
        {
            var rect = (RectTransform)button.transform;
            Place(rect, x, y, w, h);
            Record(rect);
            var label = button.GetComponentInChildren<Text>(true);
            if (label != null)
            {
                Fill(label.rectTransform);
                label.rectTransform.offsetMin = new Vector2(padX, padY);
                label.rectTransform.offsetMax = new Vector2(-padX, -padY);
                Record(label.rectTransform);
            }
        }

        private static void PlaceArchiveSlot(FormalArchivePage page, string id, int x, int y, int w, int h)
        {
            var slot = page.Find(id);
            if (slot?.rect == null) return;
            Place(slot.rect, x, y, w, h);
            Record(slot.rect);
        }

        private static void EnsureDirectPixelBorder(Transform target, GameUITheme theme, bool ignoreLayout = false)
        {
            if (target == null || theme == null) return;
            var existing = target.Find("Border") ?? target.Find("FormalNarrativeBorder");
            var border = existing != null ? existing.GetComponent<FormalPixelBorder>() : null;
            if (border == null)
            {
                var node = new GameObject("Border", typeof(RectTransform), typeof(CanvasRenderer), typeof(FormalPixelBorder));
                node.transform.SetParent(target, false);
                Fill((RectTransform)node.transform);
                border = node.GetComponent<FormalPixelBorder>();
            }
            if (ignoreLayout && border.GetComponent<LayoutElement>() == null)
                border.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            border.theme = theme;
            border.color = theme.border;
            border.raycastTarget = false;
            Record(border);
        }

        private static void SetImageColor(Transform target, Color color, bool raycast)
        {
            if (target == null) return;
            var img = target.GetComponent<Image>() ?? target.gameObject.AddComponent<Image>();
            img.sprite = null;
            img.overrideSprite = null;
            img.type = Image.Type.Simple;
            img.color = color;
            img.raycastTarget = raycast;
            Record(img);
        }

        private static void Fill(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static void Place(RectTransform rect, int x, int y, int w, int h)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(w, h);
        }

        private static void Record(Object obj)
        {
            if (obj == null) return;
            EditorUtility.SetDirty(obj);
            if (PrefabUtility.IsPartOfPrefabInstance(obj))
                PrefabUtility.RecordPrefabInstancePropertyModifications(obj);
        }

        private static void EditPrefab(string path, Action<GameObject> edit)
        {
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                edit(root);
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }
    }
}
