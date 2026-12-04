using System;
using System.IO;
using NeonTeahouse.UI.Production;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace NeonTeahouse.Editor
{
    /// <summary>Idempotent upgrader syncing VA-11 HALL-A alignment geometry and assets across prefabs and Day1VerticalSlice.unity.</summary>
    public static class ProductionVa11HallAUpgradeInstaller
    {
        private const string SteamPath = "Assets/NeonTeahouse/Resources/UI/Production/TeaArt/cup-steam.png";
        private const string ScenePath = "Assets/NeonTeahouse/Scenes/Day1VerticalSlice.unity";

        [MenuItem("Neon Teahouse/Production UI/Apply VA-11 HALL-A Layout & Polish Upgrades")]
        public static void ApplyAll()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Exit Play Mode before upgrading formal UI assets.");

            var theme = AssetDatabase.LoadAssetAtPath<GameUITheme>(ProductionServicePageBuilder.ThemePath);
            if (theme == null || theme.font == null)
                throw new InvalidOperationException("Missing GameUITheme at " + ProductionServicePageBuilder.ThemePath);

            var steamSprite = EnsureSteamSprite();

            EditPrefab(ProductionServicePageBuilder.PrefabPath, root => UpgradeServicePage(root.GetComponent<FormalServicePage>(), theme, steamSprite));
            EditPrefab(ProductionNarrativePageBuilder.PrefabPath, root => UpgradeNarrativePage(root.GetComponent<FormalNarrativePage>(), theme));
            EditPrefab(ProductionTeaGuidanceBuilder.Path, root => UpgradeTeaGuidance(root.GetComponent<TeaGuidancePanel>(), theme));
            EditPrefab(ProductionBackroomPagesBuilder.PhonePath, root => UpgradePhonePage(root.GetComponent<FormalBackroomPage>(), theme));
            EditPrefab(ProductionBackroomPagesBuilder.NightPath, root => UpgradeNightPage(root.GetComponent<FormalBackroomPage>()));
            EditPrefab(ProductionCinematicControlsBuilder.PrefabPath, root => UpgradeCinematicControls(root.GetComponent<FormalCinematicControls>(), theme));

            var previousScene = SceneManager.GetActiveScene().path;
            var scene = SceneManager.GetActiveScene();
            var opened = false;
            if (!scene.isLoaded || !string.Equals(scene.path, ScenePath, StringComparison.Ordinal))
            {
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
                opened = true;
            }

            foreach (var page in Object.FindObjectsByType<FormalServicePage>(FindObjectsInactive.Include))
                if (page.gameObject.scene == scene) UpgradeServicePage(page, theme, steamSprite);
            foreach (var page in Object.FindObjectsByType<FormalNarrativePage>(FindObjectsInactive.Include))
                if (page.gameObject.scene == scene) UpgradeNarrativePage(page, theme);
            foreach (var panel in Object.FindObjectsByType<TeaGuidancePanel>(FindObjectsInactive.Include))
                if (panel.gameObject.scene == scene) UpgradeTeaGuidance(panel, theme);
            foreach (var page in Object.FindObjectsByType<FormalBackroomPage>(FindObjectsInactive.Include))
            {
                if (page.gameObject.scene != scene) continue;
                if (page.kind == FormalBackroomPageKind.Phone) UpgradePhonePage(page, theme);
                else if (page.kind == FormalBackroomPageKind.NightTeahouse) UpgradeNightPage(page);
            }
            foreach (var controls in Object.FindObjectsByType<FormalCinematicControls>(FindObjectsInactive.Include))
                if (controls.gameObject.scene == scene) UpgradeCinematicControls(controls, theme);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            if (!opened && !string.IsNullOrEmpty(previousScene) && previousScene != ScenePath)
                EditorSceneManager.OpenScene(previousScene, OpenSceneMode.Single);

            Debug.Log("VA-11 HALL-A alignment upgrades applied to formal prefabs and Day1VerticalSlice.");
        }

        private static Sprite EnsureSteamSprite()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(SteamPath));
            var tex = new Texture2D(16, 16, TextureFormat.RGBA32, false);
            var clear = new Color32[16 * 16];
            tex.SetPixels32(clear);
            var wisp1 = new Color32(236, 245, 240, 210);
            var wisp2 = new Color32(190, 232, 228, 150);
            int[] xs = { 4, 5, 4, 3, 4, 5, 9, 10, 11, 10, 9, 10 };
            int[] ys = { 2, 4, 6, 8, 10, 12, 3, 5, 7, 9, 11, 13 };
            for (var i = 0; i < xs.Length; i++)
            {
                tex.SetPixel(xs[i], ys[i], i % 2 == 0 ? wisp1 : wisp2);
                tex.SetPixel(xs[i], ys[i] + 1, i % 2 == 0 ? wisp2 : wisp1);
            }
            tex.Apply();
            File.WriteAllBytes(SteamPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(SteamPath, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(SteamPath);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 16;
            importer.filterMode = FilterMode.Point;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(SteamPath);
        }

        private static void UpgradeServicePage(FormalServicePage page, GameUITheme theme, Sprite steamSprite)
        {
            if (page == null) return;
            var root = page.transform;

            // Replace slab counter with full stage frame + clean divider line
            var counterTop = root.Find("CounterTop") as RectTransform;
            if (counterTop != null)
            {
                Place(counterTop, 12, 28, 412, 224);
                var img = counterTop.GetComponent<Image>();
                if (img != null) { img.color = Color.clear; img.raycastTarget = false; Record(img); }
                var border = counterTop.GetComponentInChildren<FormalPixelBorder>(true);
                if (border == null)
                {
                    var node = new GameObject("Border", typeof(RectTransform), typeof(CanvasRenderer), typeof(FormalPixelBorder));
                    node.transform.SetParent(counterTop, false);
                    Fill((RectTransform)node.transform);
                    border = node.GetComponent<FormalPixelBorder>();
                }
                border.theme = theme; border.color = theme.border; border.raycastTarget = false;
                Record(counterTop); Record(border);
            }
            var counter = root.Find("Counter") as RectTransform;
            if (counter != null)
            {
                Place(counter, 12, 248, 412, 4);
                var img = counter.GetComponent<Image>();
                if (img != null) { img.color = theme.button; img.raycastTarget = false; Record(img); }
                Record(counter);
            }

            // Opaque scrims behind SaveStatus and Task
            foreach (var scrimName in new[] { "TaskScrim", "SaveStatusScrim" })
            {
                foreach (var img in page.GetComponentsInChildren<Image>(true))
                {
                    if (img.name != scrimName) continue;
                    img.color = theme.ink;
                    Record(img);
                }
            }

            // Choices panel prompt & inline clue button
            if (page.choicePromptScroll != null)
            {
                var promptRect = (RectTransform)page.choicePromptScroll.transform;
                Place(promptRect, 8, 4, 338, 28);
                Record(promptRect);
            }
            if (page.choicesPanel != null)
            {
                if (page.choiceInformation == null)
                {
                    var existingInfo = page.choicesPanel.transform.Find("ChoiceInformation");
                    page.choiceInformation = existingInfo != null
                        ? existingInfo.GetComponent<Button>()
                        : MakeButton("ChoiceInformation", page.choicesPanel.transform, theme, "线索", 352, 4, 52, 20);
                }
                else
                {
                    Place((RectTransform)page.choiceInformation.transform, 352, 4, 52, 20);
                }
                var optionsViewport = page.choicesPanel.transform.Find("OptionsViewport") as RectTransform;
                if (optionsViewport != null) { Place(optionsViewport, 8, 34, 396, 58); Record(optionsViewport); }
                Record(page.choiceInformation);
            }

            // Tea Workspace compact layout with addon icons & temperature ticks
            if (page.teaPanel != null)
            {
                var tea = (RectTransform)page.teaPanel.transform;
                Place(tea, 432, 48, 196, 300);
                Record(tea);

                Place(page.preparationTitle.rectTransform, 8, 6, 92, 20);
                Record(page.preparationTitle.rectTransform);
                var guideBtn = tea.Find("TeaGuidanceButton") as RectTransform;
                if (guideBtn != null) { Place(guideBtn, 108, 4, 80, 22); Record(guideBtn); }

                Place(page.preparationStatus.rectTransform, 8, 28, 180, 30); Record(page.preparationStatus.rectTransform);
                Place(page.preparationTemperature.rectTransform, 8, 60, 180, 16); Record(page.preparationTemperature.rectTransform);
                Place((RectTransform)page.temperatureSlider.transform, 8, 78, 180, 14); Record(page.temperatureSlider.transform);

                var ticks = tea.Find("TempTicks") as RectTransform;
                if (ticks == null)
                {
                    ticks = MakeRect("TempTicks", tea, 8, 92, 180, 16);
                    MakeTick("Tick70", ticks, theme, "70°", 0, 36, TextAnchor.UpperLeft, theme.secondary);
                    MakeTick("Tick80", ticks, theme, "80°", 72, 36, TextAnchor.UpperCenter, theme.gold);
                    MakeTick("Tick90", ticks, theme, "90°", 144, 36, TextAnchor.UpperRight, theme.neonCrimson);
                }
                else
                {
                    Place(ticks, 8, 92, 180, 16);
                    UpdateTick(ticks, "Tick70", 0, 36);
                    UpdateTick(ticks, "Tick80", 72, 36);
                    UpdateTick(ticks, "Tick90", 144, 36);
                }
                Record(ticks);

                var addonIds = new[] { "osmanthus", "honey", "mint", "aged-peel" };
                if (page.addonIcons == null || page.addonIcons.Length != 4) page.addonIcons = new Image[4];
                for (var i = 0; i < 4; i++)
                {
                    var leafRect = (RectTransform)page.leaves[i].transform;
                    Place(leafRect, 8 + i * 46, 108, 42, 40);
                    var leafLabel = page.leaves[i].GetComponentInChildren<Text>(true);
                    if (leafLabel != null) { Place(leafLabel.rectTransform, 3, 22, 36, 16); Record(leafLabel.rectTransform); }
                    if (page.leafIcons[i] != null) { Place(page.leafIcons[i].rectTransform, 13, 3, 16, 16); Record(page.leafIcons[i].rectTransform); }
                    Record(leafRect);

                    var addonRect = (RectTransform)page.addons[i].transform;
                    Place(addonRect, 8 + i * 46, 152, 42, 38);
                    var addonLabel = page.addons[i].GetComponentInChildren<Text>(true);
                    if (addonLabel != null) { Place(addonLabel.rectTransform, 3, 20, 36, 16); addonLabel.alignment = TextAnchor.MiddleCenter; Record(addonLabel.rectTransform); }
                    var iconTransform = addonRect.Find("AddonIcon") as RectTransform;
                    if (iconTransform == null)
                    {
                        iconTransform = MakeRect("AddonIcon", addonRect, 13, 3, 16, 16);
                        var iconImg = iconTransform.gameObject.AddComponent<Image>();
                        iconImg.preserveAspect = true; iconImg.raycastTarget = false;
                        page.addonIcons[i] = iconImg;
                    }
                    else
                    {
                        Place(iconTransform, 13, 3, 16, 16);
                        page.addonIcons[i] = iconTransform.GetComponent<Image>();
                    }
                    var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(ProductionTeaArtImporter.Destination + "/addon-" + addonIds[i] + ".png");
                    if (sprite != null && page.addonIcons[i] != null) page.addonIcons[i].sprite = sprite;
                    Record(page.addonIcons[i]); Record(addonRect);
                }

                Place(page.cup, 108, 192, 76, 60); Record(page.cup);
                var steamTransform = page.cup.Find("CupSteam") as RectTransform;
                if (steamTransform == null)
                {
                    steamTransform = MakeRect("CupSteam", page.cup, 30, -3, 16, 16);
                    var steamImg = steamTransform.gameObject.AddComponent<Image>();
                    steamImg.preserveAspect = true; steamImg.raycastTarget = false;
                    page.cupSteamArt = steamImg;
                    steamTransform.gameObject.SetActive(false);
                }
                else
                {
                    Place(steamTransform, 30, -3, 16, 16);
                    page.cupSteamArt = steamTransform.GetComponent<Image>();
                }
                if (steamSprite != null && page.cupSteamArt != null) page.cupSteamArt.sprite = steamSprite;
                Record(page.cupSteamArt);

                Place(page.preparationSelection.rectTransform, 8, 194, 96, 50); Record(page.preparationSelection.rectTransform);
                Place((RectTransform)page.infusionProgress.transform, 8, 254, 98, 6); Record(page.infusionProgress.transform);
                Place(page.infusionTime.rectTransform, 110, 248, 78, 16); Record(page.infusionTime.rectTransform);
                Place((RectTransform)page.preparationReset.transform, 8, 270, 56, 24); Record(page.preparationReset.transform);
                Place((RectTransform)page.preparationAction.transform, 100, 270, 88, 24); Record(page.preparationAction.transform);
            }

            page.ApplyTheme();
            Record(page);
        }

        private static void UpgradeNarrativePage(FormalNarrativePage page, GameUITheme theme)
        {
            if (page == null) return;
            var portraitSlot = page.Find("portrait");
            if (portraitSlot?.rect != null)
            {
                Place(portraitSlot.rect, 32, 12, 576, 224);
                Record(portraitSlot.rect);
            }
            var saveStatusBg = page.saveStatusBounds != null ? page.saveStatusBounds.GetComponent<Image>() : null;
            if (saveStatusBg != null) { saveStatusBg.color = theme.ink; Record(saveStatusBg); }
            Record(page);
        }

        private static void UpgradeTeaGuidance(TeaGuidancePanel panel, GameUITheme theme)
        {
            if (panel == null) return;
            var surface = panel.transform.Find("Surface") as RectTransform;
            if (surface != null)
            {
                Place(surface, 12, 36, 412, 312);
                var bg = surface.GetComponent<Image>();
                if (bg != null) { bg.color = theme.ink; Record(bg); }
                var sBorder = surface.Find("Border") as RectTransform;
                if (sBorder != null) { Fill(sBorder); Record(sBorder); }
                Record(surface);
            }
            if (panel.title != null) { Place(panel.title.rectTransform, 12, 10, 300, 22); Record(panel.title.rectTransform); }
            if (panel.closeSlot != null) { Place(panel.closeSlot, 320, 10, 80, 24); Record(panel.closeSlot); }
            if (panel.tabs != null)
            {
                for (var i = 0; i < panel.tabs.Length; i++)
                {
                    if (panel.tabs[i] == null) continue;
                    var tabRect = (RectTransform)panel.tabs[i].transform;
                    Place(tabRect, 12 + i * 130, 38, 126, 28);
                    var tabBorder = tabRect.Find("Border") as RectTransform;
                    if (tabBorder != null) { Fill(tabBorder); Record(tabBorder); }
                    var tabLabel = tabRect.Find("Label") as RectTransform;
                    if (tabLabel != null)
                    {
                        Fill(tabLabel);
                        tabLabel.offsetMin = new Vector2(4, 2);
                        tabLabel.offsetMax = new Vector2(-4, -2);
                        Record(tabLabel);
                    }
                    Record(tabRect);
                }
            }
            if (panel.scroll?.viewport != null)
            {
                Place(panel.scroll.viewport, 12, 72, 388, 198);
                var vpImg = panel.scroll.viewport.GetComponent<Image>();
                if (vpImg != null) { vpImg.color = theme.ink; Record(vpImg); }
                Record(panel.scroll.viewport);
            }
            if (panel.scroll?.content != null)
            {
                panel.scroll.content.sizeDelta = new Vector2(-14, 198);
                var layout = panel.scroll.content.GetComponent<VerticalLayoutGroup>();
                if (layout != null) { layout.padding = new RectOffset(4, 10, 4, 14); Record(layout); }
                Record(panel.scroll.content);
            }
            if (panel.body != null) { Place(panel.body.rectTransform, 0, 0, 370, 198); Record(panel.body.rectTransform); }
            if (panel.scrollbar != null) { Place((RectTransform)panel.scrollbar.transform, 394, 72, 6, 198); Record(panel.scrollbar.transform); }
            if (panel.scrollHint != null) { Place(panel.scrollHint.rectTransform, 12, 276, 376, 14); Record(panel.scrollHint.rectTransform); }
            Record(panel);
        }

        private static void UpgradePhonePage(FormalBackroomPage page, GameUITheme theme)
        {
            if (page == null || page.kind != FormalBackroomPageKind.Phone) return;
            var shell = page.transform.Find("PhoneShell") as RectTransform;
            if (shell != null)
            {
                Place(shell, 344, 12, 280, 336);
                var bg = shell.GetComponent<Image>();
                if (bg != null) { bg.color = theme.ink; Record(bg); }
                var border = shell.Find("Border") as RectTransform;
                if (border != null) { Place(border, 0, 0, 280, 336); Record(border); }
                Record(shell);
            }
            PlaceSlot(page, "phoneStatus", 356, 22, 256, 18);
            PlaceSlot(page, "phoneTitle", 356, 44, 256, 24);
            PlaceSlot(page, "phoneHomeHeading", 356, 86, 256, 22);
            PlaceSlot(page, "phoneMessages", 368, 122, 232, 36);
            PlaceSlot(page, "phoneForum", 368, 178, 232, 36);
            PlaceSlot(page, "phoneNotes", 368, 234, 232, 36);
            PlaceSlot(page, "phoneFeed", 356, 80, 256, 220);
            if (page.phoneScrollbar != null)
            {
                Place((RectTransform)page.phoneScrollbar.transform, 250, 0, 6, 220);
                Record(page.phoneScrollbar.transform);
            }
            PlaceSlot(page, "phoneBack", 356, 312, 80, 26);
            PlaceSlot(page, "phoneHome", 444, 312, 80, 26);
            PlaceSlot(page, "phoneClose", 532, 312, 80, 26);
            PlaceSlot(page, "replyBar", 356, 272, 256, 28);
            PlaceSlot(page, "ForumReplyBarStatus", 0, 2, 152, 24);
            PlaceSlot(page, "ForumCompose", 160, 0, 96, 28);
            PlaceSlot(page, "composer", 356, 156, 256, 144);
            PlaceSlot(page, "ForumComposerHeading", 6, 0, 244, 18);
            PlaceSlot(page, "ForumReplyInput", 6, 22, 244, 48);
            PlaceSlot(page, "ForumReplyCounter", 168, 76, 82, 18);
            PlaceSlot(page, "ForumReplyStatus", 6, 76, 156, 34);
            PlaceSlot(page, "ForumReplyCancel", 6, 116, 118, 24);
            PlaceSlot(page, "ForumReplySend", 132, 116, 118, 24);
            Record(page);
        }

        private static void UpgradeNightPage(FormalBackroomPage page)
        {
            if (page == null || page.kind != FormalBackroomPageKind.NightTeahouse) return;
            var bg = page.transform.Find("Background")?.GetComponent<Image>();
            if (bg != null) { bg.color = new Color(0.56f, 0.64f, 0.78f, 1f); Record(bg); }
            Record(page);
        }

        private static void UpgradeCinematicControls(FormalCinematicControls controls, GameUITheme theme)
        {
            if (controls == null) return;
            var header = controls.transform.Find("HeadingSurface") as RectTransform;
            if (header != null)
            {
                Place(header, 20, 10, 600, 30);
                var img = header.GetComponent<Image>();
                if (img != null) { img.color = theme.ink; Record(img); }
                Record(header);
            }
            var hSlot = controls.Find("heading");
            if (hSlot?.rect != null) { Place(hSlot.rect, 12, 4, 576, 22); Record(hSlot.rect); }
            var sSlot = controls.Find("status");
            if (sSlot?.rect != null)
            {
                Place(sSlot.rect, 20, 46, 400, 20);
                var statusSurface = sSlot.rect.Find("StatusSurface") as RectTransform;
                if (statusSurface != null) { Place(statusSurface, -8, -2, 416, 24); Record(statusSurface); }
                Record(sSlot.rect);
            }
            Record(controls);
        }

        private static void PlaceSlot(FormalBackroomPage page, string id, int x, int y, int w, int h)
        {
            var slot = page.Find(id);
            if (slot?.rect == null) return;
            Place(slot.rect, x, y, w, h);
            Record(slot.rect);
        }

        private static Button MakeButton(string name, Transform parent, GameUITheme theme, string caption, int x, int y, int w, int h)
        {
            var rect = MakeRect(name, parent, x, y, w, h);
            var bg = rect.gameObject.AddComponent<Image>(); bg.color = Color.white; bg.raycastTarget = true;
            var button = rect.gameObject.AddComponent<Button>(); button.targetGraphic = bg;
            var borderNode = MakeRect("Border", rect, 0, 0, 0, 0);
            Fill(borderNode);
            var border = borderNode.gameObject.AddComponent<FormalPixelBorder>();
            border.theme = theme; border.color = theme.border; border.raycastTarget = false;
            var labelRect = MakeRect("Label", rect, 0, 0, 0, 0);
            Fill(labelRect);
            labelRect.offsetMin = new Vector2(4, 2); labelRect.offsetMax = new Vector2(-4, -2);
            var text = labelRect.gameObject.AddComponent<Text>();
            text.font = theme.font; text.fontSize = theme.bodySize; text.text = caption; text.color = theme.body;
            text.alignment = TextAnchor.MiddleCenter; text.lineSpacing = theme.lineSpacing;
            text.supportRichText = false; text.resizeTextForBestFit = false; text.raycastTarget = false;
            return button;
        }

        private static void MakeTick(string name, Transform parent, GameUITheme theme, string textValue, int x, int w, TextAnchor alignment, Color color)
        {
            var rect = MakeRect(name, parent, x, 0, w, 16);
            var text = rect.gameObject.AddComponent<Text>();
            text.font = theme.font; text.fontSize = 12; text.text = textValue; text.color = color;
            text.alignment = alignment; text.supportRichText = false; text.resizeTextForBestFit = false; text.raycastTarget = false;
        }

        private static void UpdateTick(RectTransform ticks, string name, int x, int w)
        {
            var rect = ticks.Find(name) as RectTransform;
            if (rect == null) return;
            Place(rect, x, 0, w, 16);
            var text = rect.GetComponent<Text>();
            if (text != null) { text.fontSize = 12; Record(text); }
            Record(rect);
        }

        private static RectTransform MakeRect(string name, Transform parent, int x, int y, int w, int h)
        {
            var node = new GameObject(name, typeof(RectTransform));
            node.transform.SetParent(parent, false);
            var rect = (RectTransform)node.transform;
            Place(rect, x, y, w, h);
            return rect;
        }

        private static void Fill(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero; rect.offsetMax = Vector2.zero;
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
