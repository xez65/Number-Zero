using System;
using System.Collections.Generic;
using System.IO;
using NeonTeahouse.UI;
using NeonTeahouse.UI.Production;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object=UnityEngine.Object;

namespace NeonTeahouse.Editor
{
    public static class ProductionCinematicControlsBuilder
    {
        public const string PrefabPath="Assets/NeonTeahouse/Resources/UI/Production/FormalCinematicControls.prefab";
        [MenuItem("Neon Teahouse/Production UI/Build Cinematic Controls")]
        public static void Build()
        {
            var existing=AssetDatabase.LoadAssetAtPath<FormalCinematicControls>(PrefabPath);
            if(existing!=null){if(!existing.Validate(out var reason))throw new InvalidOperationException(reason);return;}
            var theme=AssetDatabase.LoadAssetAtPath<GameUITheme>(ProductionServicePageBuilder.ThemePath);
            if(theme==null||theme.font==null)throw new InvalidOperationException("请先配置正式 GameUITheme。");
            var root=Rect("FormalCinematicControls",null,0,0,640,360);root.localScale=Vector3.one*3;
            try
            {
                var page=root.gameObject.AddComponent<FormalCinematicControls>();page.theme=theme;var slots=new List<FormalUtilitySlot>();
                var header=Rect("HeadingSurface",root,20,10,600,30);Surface(header,theme);
                slots.Add(Slot("heading",header,12,4,576,22));
                var status=Slot("status",root,20,46,400,20);slots.Add(status);
                var statusSurface=Rect("StatusSurface",status.rect,-8,-2,416,24);Surface(statusSurface,theme);
                var dialogue=Slot("dialogue",root,20,242,600,84);slots.Add(dialogue);
                slots.Add(Slot("speaker",dialogue.rect,12,6,576,18));slots.Add(Slot("reading",dialogue.rect,12,30,576,44));
                slots.Add(Slot("save",root,20,332,96,24));slots.Add(Slot("skip",root,302,332,92,24));
                slots.Add(Slot("pause",root,400,332,92,24));slots.Add(Slot("next",root,498,332,122,24));page.slots=slots.ToArray();
                if(!page.Validate(out var error))throw new InvalidOperationException(error);
                root.gameObject.SetActive(false);Directory.CreateDirectory(Path.GetDirectoryName(PrefabPath));
                PrefabUtility.SaveAsPrefabAsset(root.gameObject,PrefabPath);AssetDatabase.SaveAssets();
            }
            finally{Object.DestroyImmediate(root.gameObject);}
        }
        [MenuItem("Neon Teahouse/Production UI/Attach Cinematic Controls To Active Scene")]
        public static void AttachToActiveScene()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("请先退出播放模式。");
            var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();var views=new List<Day1View>();
            foreach(var root in scene.GetRootGameObjects())views.AddRange(root.GetComponentsInChildren<Day1View>(true));
            if(!scene.isLoaded||string.IsNullOrEmpty(scene.path)||views.Count!=1)throw new InvalidOperationException("请选择已保存且只有一个 Day1View 的场景。");
            var found=views[0].GetComponentsInChildren<FormalCinematicControls>(true);
            if(found.Length>1)throw new InvalidOperationException("正式过场界面重复安装。");
            Build();if(found.Length==0)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath),views[0].transform);
            if(views[0].NoticePanel!=null)views[0].NoticePanel.transform.SetAsLastSibling();
            EditorSceneManager.MarkSceneDirty(scene);
        }
        private static void Surface(RectTransform rect,GameUITheme theme)
        {
            var image=rect.gameObject.AddComponent<Image>();image.color=theme.ink;image.raycastTarget=false;
            var border=Rect("Border",rect,0,0,1,1);FormalUtilityPage.Fill(border);
            var frame=border.gameObject.AddComponent<FormalPixelBorder>();frame.theme=theme;frame.color=theme.border;frame.raycastTarget=false;
        }
        private static FormalUtilitySlot Slot(string id,Transform parent,int x,int y,int w,int h)
            =>new FormalUtilitySlot{id=id,rect=Rect(id,parent,x,y,w,h),fontSize=12,alignment=TextAnchor.UpperLeft};
        private static RectTransform Rect(string name,Transform parent,int x,int y,int w,int h)
        {
            var node=new GameObject(name,typeof(RectTransform));node.transform.SetParent(parent,false);var rect=(RectTransform)node.transform;
            rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(0,1);rect.anchoredPosition=new Vector2(x,-y);rect.sizeDelta=new Vector2(w,h);return rect;
        }
    }
}
