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
    public static class ProductionNarrativePageBuilder
    {
        public const string PrefabPath="Assets/NeonTeahouse/Resources/UI/Production/FormalNarrativePage.prefab";
        [MenuItem("Neon Teahouse/Production UI/Build Non-Service Narrative Page")]
        public static void Build()
        {
            var existing=AssetDatabase.LoadAssetAtPath<FormalNarrativePage>(PrefabPath);
            if(existing!=null){if(!existing.Validate(out var reason))throw new InvalidOperationException(reason);return;}
            var theme=AssetDatabase.LoadAssetAtPath<GameUITheme>(ProductionServicePageBuilder.ThemePath);
            if(theme==null || theme.font==null)throw new InvalidOperationException("请先配置正式 GameUITheme。");
            var root=Rect("FormalNarrativePage",null,0,0,640,360);root.localScale=Vector3.one*3;
            try
            {
                var page=root.gameObject.AddComponent<FormalNarrativePage>();page.theme=theme;
                var slots=new List<FormalUtilitySlot>();
                slots.Add(Slot("portrait",root,32,12,576,224));
                var header=Slot("header",root,20,8,368,52);slots.Add(header);
                slots.Add(Slot("title",header.rect,10,4,348,22));
                slots.Add(Slot("subtitle",header.rect,10,28,286,18));
                slots.Add(Slot("meta",header.rect,300,28,58,18));
                var owner=Slot("dialogueOwner",root,0,0,640,360);slots.Add(owner);
                page.normalGroup=Rect("NormalDialogue",owner.rect,20,222,600,116).gameObject;Surface(page.normalGroup,theme);
                page.normalReading=Reading("NormalReading",page.normalGroup.transform,12,14,576,58,theme);
                var name=Slot("nameplate",page.normalGroup.transform,12,-20,200,24);slots.Add(name);
                slots.Add(Slot("speaker",name.rect,8,3,184,18));
                slots.Add(Slot("advance",page.normalGroup.transform,492,80,96,24));
                slots.Add(Slot("reading",page.normalGroup.transform,12,80,310,24));
                page.promptGroup=Rect("ChoicePrompt",owner.rect,20,170,600,52).gameObject;Surface(page.promptGroup,theme);
                page.promptReading=Reading("PromptReading",page.promptGroup.transform,12,8,576,36,theme);
                page.choiceGroup=Rect("ChoiceOptions",owner.rect,20,228,600,98).gameObject;
                page.choiceScroll=Scroll("Choices",page.choiceGroup.transform,0,0,600,98,theme);
                page.confirmGroup=Rect("LegacyEndingConfirmation",owner.rect,512,330,108,24).gameObject;
                slots.Add(Slot("choiceAdvance",page.confirmGroup.transform,0,0,108,24));
                page.toolbarBounds=Rect("ToolbarBounds",root,396,12,224,24);
                page.saveStatusBounds=Rect("SaveStatusBounds",root,492,40,128,18);
                var statusScrim=page.saveStatusBounds.gameObject.AddComponent<Image>();
                var statusTint=theme.ink;statusTint.a=0.86f;statusScrim.color=statusTint;statusScrim.raycastTarget=false;
                page.slots=slots.ToArray();
                if(!page.Validate(out var error))throw new InvalidOperationException(error);
                root.gameObject.SetActive(false);Directory.CreateDirectory(Path.GetDirectoryName(PrefabPath));
                PrefabUtility.SaveAsPrefabAsset(root.gameObject,PrefabPath);AssetDatabase.SaveAssets();
            }
            finally{Object.DestroyImmediate(root.gameObject);}
        }
        [MenuItem("Neon Teahouse/Production UI/Attach Non-Service Narrative Page To Active Scene")]
        public static void AttachToActiveScene()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("请先退出播放模式。");
            var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();var views=new List<Day1View>();
            foreach(var root in scene.GetRootGameObjects())views.AddRange(root.GetComponentsInChildren<Day1View>(true));
            if(!scene.isLoaded || string.IsNullOrEmpty(scene.path) || views.Count!=1)throw new InvalidOperationException("请选择已保存且只有一个 Day1View 的场景。");
            var view=views[0];
            if(view.GetComponentInChildren<FormalServicePage>(true)==null)throw new InvalidOperationException("请先明确安装正式经营页，再安装非营业对白页。");
            var found=view.GetComponentsInChildren<FormalNarrativePage>(true);
            if(found.Length>1)throw new InvalidOperationException("正式非营业对白页重复安装。");
            Build();var page=found.Length==1?found[0]:((GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath),view.transform)).GetComponent<FormalNarrativePage>();
            var serialized=new SerializedObject(view);serialized.FindProperty("formalNarrativePage").objectReferenceValue=page;serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(scene);
        }
        private static FormalScrollableText Reading(string name,Transform parent,int x,int y,int w,int h,GameUITheme theme)
        {var scroll=Scroll(name,parent,x,y,w,h,theme);var reading=scroll.gameObject.AddComponent<FormalScrollableText>();reading.scroll=scroll;return reading;}
        private static ScrollRect Scroll(string name,Transform parent,int x,int y,int w,int h,GameUITheme theme)
        {
            var viewport=Rect(name,parent,x,y,w,h);var background=viewport.gameObject.AddComponent<Image>();background.color=theme.ink;
            viewport.gameObject.AddComponent<RectMask2D>();var scroll=viewport.gameObject.AddComponent<ScrollRect>();
            scroll.viewport=viewport;scroll.horizontal=false;scroll.vertical=true;scroll.movementType=ScrollRect.MovementType.Clamped;scroll.scrollSensitivity=24;
            scroll.content=Rect("Content",viewport,0,0,w,h);scroll.content.anchorMax=new Vector2(1,1);scroll.content.sizeDelta=new Vector2(0,h);
            return scroll;
        }
        private static void Surface(GameObject node,GameUITheme theme)
        {
            var image=node.AddComponent<Image>();image.color=theme.ink;image.raycastTarget=false;
            var frame=Rect("Border",node.transform,0,0,1,1);FormalUtilityPage.Fill(frame);
            var border=frame.gameObject.AddComponent<FormalPixelBorder>();border.theme=theme;border.color=theme.border;border.raycastTarget=false;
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
