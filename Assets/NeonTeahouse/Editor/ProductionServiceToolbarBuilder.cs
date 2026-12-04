using NeonTeahouse.UI.Production;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace NeonTeahouse.Editor
{
    /// <summary>Adds editable toolbar slots without rebuilding the page or its reading-controls prefab.</summary>
    public static class ProductionServiceToolbarBuilder
    {
        [MenuItem("Neon Teahouse/Production UI/Upgrade Formal Toolbar Prefab")]
        public static void UpgradePrefab()
        {
            var root = PrefabUtility.LoadPrefabContents(ProductionServicePageBuilder.PrefabPath);
            try
            {
                var page = root.GetComponent<FormalServicePage>();
                if (page == null) throw new System.InvalidOperationException("FormalServicePage component is missing.");
                if (InstallOnPage(page)) PrefabUtility.SaveAsPrefabAsset(root, ProductionServicePageBuilder.PrefabPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        [MenuItem("Neon Teahouse/Production UI/Upgrade Toolbar In Active Scene")]
        public static void UpgradeLoadedScenePages()
        {
            var scene = SceneManager.GetActiveScene();
            foreach (var page in Object.FindObjectsByType<FormalServicePage>(FindObjectsInactive.Include))
            {
                if (page.gameObject.scene != scene || !InstallOnPage(page)) continue;
                PrefabUtility.RecordPrefabInstancePropertyModifications(page);
                EditorSceneManager.MarkSceneDirty(scene);
            }
        }

        public static bool InstallOnPage(FormalServicePage page)
        {
            if (page == null) throw new System.ArgumentNullException(nameof(page));
            var heading = page.header.GetComponent<UnityEngine.UI.Image>();
            var changed = heading != null && heading.raycastTarget;
            if (heading != null) heading.raycastTarget = false;
            if (page.toolbarBounds == null) { page.toolbarBounds = MakeRect("ToolbarBounds", page.transform, 432, 6, 196, 24); changed = true; }
            if (page.saveStatusBounds == null) { page.saveStatusBounds = MakeRect("SaveStatusBounds", page.transform, 244, 28, 180, 16); changed = true; }
            page.toolbarGap = 4;
            Place((RectTransform)page.header.transform, 12, 6, 412, 20);
            if (heading != null) heading.color = page.theme.ink;
            Place(page.title.rectTransform, 0, 0, 314, 20);
            Place(page.subtitle.rectTransform, 318, 0, 94, 20);
            page.subtitle.alignment = TextAnchor.MiddleRight;
            var oldPlate = page.header.transform.Find("LocationPlate");
            if (oldPlate != null && oldPlate.gameObject.activeSelf)
            {
                oldPlate.gameObject.SetActive(false);
                changed = true;
            }
            EnsureScrim(page.saveStatusBounds, "SaveStatusScrim", page.theme.ink, new Vector2(-4, -1), new Vector2(2, 1), ref changed);
            var taskScrim = page.transform.Find("TaskScrim") as RectTransform;
            if (taskScrim == null)
            {
                taskScrim = MakeRect("TaskScrim", page.transform, 430, 29, 200, 18);
                var img = taskScrim.gameObject.AddComponent<UnityEngine.UI.Image>();
                var c = page.theme.ink; c.a = 0.88f; img.color = c; img.raycastTarget = false;
                changed = true;
            }
            else
            {
                Place(taskScrim, 430, 29, 200, 18);
                var img = taskScrim.GetComponent<UnityEngine.UI.Image>();
                if (img != null) { var c = page.theme.ink; c.a = 0.88f; img.color = c; img.raycastTarget = false; }
            }
            var taskSibling = page.task.transform.GetSiblingIndex();
            if (taskScrim.GetSiblingIndex() > taskSibling) taskScrim.SetSiblingIndex(taskSibling);
            Place(page.task.rectTransform, 432, 30, 196, 16);
            MoveDefaultTeaBounds(page.teaPanel);
            MoveDefaultTeaBounds(page.observationPanel);
            EditorUtility.SetDirty(page);
            return changed;
        }

        private static void EnsureScrim(RectTransform parent, string name, Color ink, Vector2 minOffset, Vector2 maxOffset, ref bool changed)
        {
            if (parent == null) return;
            var node = parent.Find(name) as RectTransform;
            if (node == null)
            {
                node = MakeRect(name, parent, 0, 0, 1, 1);
                node.SetAsFirstSibling();
                node.gameObject.AddComponent<UnityEngine.UI.Image>();
                changed = true;
            }
            node.anchorMin = Vector2.zero; node.anchorMax = Vector2.one;
            node.offsetMin = minOffset; node.offsetMax = maxOffset;
            var image = node.GetComponent<UnityEngine.UI.Image>();
            var tint = ink; tint.a = 0.88f;
            image.color = tint; image.raycastTarget = false;
        }

        private static void MoveDefaultTeaBounds(GameObject panel)
        {
            if (panel == null) return;
            var rect = (RectTransform)panel.transform;
            // Preserve manual geometry. Only migrate the previous, known default rectangle.
            if (rect.anchoredPosition != new Vector2(432, -44) || rect.sizeDelta != new Vector2(196, 304)) return;
            rect.anchoredPosition = new Vector2(432, -48);
            rect.sizeDelta = new Vector2(196, 300);
        }

        private static RectTransform MakeRect(string name, Transform parent, int x, int y, int width, int height)
        {
            var node = new GameObject(name, typeof(RectTransform)); node.transform.SetParent(parent, false);
            var rect = (RectTransform)node.transform; Place(rect, x, y, width, height); return rect;
        }
        private static void Place(RectTransform rect, int x, int y, int width, int height)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0, 1); rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(x, -y); rect.sizeDelta = new Vector2(width, height);
        }
    }
}
