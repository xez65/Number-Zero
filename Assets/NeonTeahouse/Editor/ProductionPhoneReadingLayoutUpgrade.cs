using System;
using NeonTeahouse.UI.Production;
using UnityEditor;
using UnityEngine;

namespace NeonTeahouse.Editor
{
    /// <summary>Upgrade only the known old reply-editor geometry; preserve any unrelated authored layout.</summary>
    public static class ProductionPhoneReadingLayoutUpgrade
    {
        private sealed class Change
        {
            public readonly string Id;
            public readonly Rect Before, After;
            public Change(string id, Rect before, Rect after) { Id = id; Before = before; After = after; }
        }
        [MenuItem("Neon Teahouse/Production UI/Upgrade Phone Reading Area")]
        public static void UpgradePrefab()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("请先退出播放模式。");
            var path = ProductionBackroomPagesBuilder.PhonePath;
            if (AssetDatabase.LoadAssetAtPath<FormalBackroomPage>(path) == null) throw new InvalidOperationException("正式手机 Prefab 尚未安装。");
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var page = root.GetComponent<FormalBackroomPage>();
                if (page == null || !page.Validate(out _)) throw new InvalidOperationException("正式手机引用不完整。");
                var changes = new[] {
                    new Change("composer", new Rect(310,116,298,184), new Rect(310,156,298,144)),
                    new Change("ForumReplyInput", new Rect(6,22,286,68), new Rect(6,22,286,48)),
                    new Change("ForumReplyCounter", new Rect(6,92,286,18), new Rect(210,76,82,18)),
                    new Change("ForumReplyStatus", new Rect(6,112,286,36), new Rect(6,76,198,34)),
                    new Change("ForumReplyCancel", new Rect(6,154,136,26), new Rect(6,116,136,24)),
                    new Change("ForumReplySend", new Rect(156,154,136,26), new Rect(156,116,136,24)) };
                foreach (var change in changes)
                {
                    var rect = page.Find(change.Id)?.rect;
                    if (rect == null || rect.anchorMin != new Vector2(0,1) || rect.anchorMax != new Vector2(0,1) ||
                        rect.pivot != new Vector2(0,1) || rect.localScale != Vector3.one)
                        throw new InvalidOperationException("保留手动编辑：布局槽的锚点或比例已改变，需人工核对：" + change.Id);
                    var value = new Rect(rect.anchoredPosition.x, -rect.anchoredPosition.y, rect.sizeDelta.x, rect.sizeDelta.y);
                    if (value != change.Before && value != change.After)
                        throw new InvalidOperationException("保留手动编辑：布局槽与已审查的前后版本都不一致：" + change.Id);
                }
                foreach (var change in changes)
                {
                    var rect = page.Find(change.Id).rect;
                    rect.anchoredPosition = new Vector2(change.After.x, -change.After.y); rect.sizeDelta = change.After.size;
                }
                FormalUtilityPage.Fill(page.phoneScrollbar.handleRect);
                PrefabUtility.SaveAsPrefabAsset(root, path, out var success);
                if (!success) throw new InvalidOperationException("手机阅读区域保存失败。");
                Debug.Log("手机布局已升级：列表220、帖子188、编辑72逻辑像素阅读高度；输入区48。未修改其他布局。");
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
    }
}
