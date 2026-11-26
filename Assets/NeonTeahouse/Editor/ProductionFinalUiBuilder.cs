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
    public static class ProductionFinalUiBuilder
    {
        public const string SummaryPath="Assets/NeonTeahouse/Resources/UI/Production/FormalCampaignSummary.prefab";
        public const string DeparturePath="Assets/NeonTeahouse/Resources/UI/Production/FormalJournalDeparture.prefab";
        public const string NoticePath="Assets/NeonTeahouse/Resources/UI/Production/FormalNotice.prefab";

        [MenuItem("Neon Teahouse/Production UI/Build Summary Confirmation And Notice")]
        public static void Build()
        {
            BuildOne(FormalFinalUiKind.CampaignSummary,SummaryPath,640,360);
            BuildOne(FormalFinalUiKind.JournalDeparture,DeparturePath,400,184);
            BuildOne(FormalFinalUiKind.Notice,NoticePath,400,48);
        }
        private static void BuildOne(FormalFinalUiKind kind,string path,int width,int height)
        {
            var existing=AssetDatabase.LoadAssetAtPath<FormalFinalUiPage>(path);
            if(existing!=null){if(!existing.Validate(out var error))throw new InvalidOperationException(error);return;}
            var theme=AssetDatabase.LoadAssetAtPath<GameUITheme>(ProductionServicePageBuilder.ThemePath);
            if(theme?.font==null)throw new InvalidOperationException("请先配置正式 GameUITheme。");
            var root=Rect(Path.GetFileNameWithoutExtension(path),null,0,0,width,height);root.localScale=Vector3.one*3;
            try
            {
                var page=root.gameObject.AddComponent<FormalFinalUiPage>();page.kind=kind;page.theme=theme;
                Surface(root,theme);
                if(kind==FormalFinalUiKind.CampaignSummary)Summary(page);
                else if(kind==FormalFinalUiKind.JournalDeparture)Departure(page);
                else page.slots=new[]{Slot("message",root,12,8,376,32)};
                if(!page.Validate(out var error))throw new InvalidOperationException(error);
                root.gameObject.SetActive(false);
                Directory.CreateDirectory(Path.GetDirectoryName(path));PrefabUtility.SaveAsPrefabAsset(root.gameObject,path);
            }
            finally{Object.DestroyImmediate(root.gameObject);}
            AssetDatabase.SaveAssets();
        }

        [MenuItem("Neon Teahouse/Production UI/Attach Summary Confirmation And Notice To Active Scene")]
        public static void AttachToActiveScene()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("请先退出播放模式。");
            var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            var views=new List<Day1View>();foreach(var root in scene.GetRootGameObjects())views.AddRange(root.GetComponentsInChildren<Day1View>(true));
            if(!scene.isLoaded || string.IsNullOrEmpty(scene.path) || views.Count!=1)throw new InvalidOperationException("请选中已保存且只有一个 Day1View 的场景。");
            var view=views[0];if(view.DialoguePanel==null || view.NoticePanel==null)throw new InvalidOperationException("当前场景缺少原对白或提示根对象。");
            Build();
            Install(view,SummaryPath,FormalFinalUiKind.CampaignSummary,view.transform,"formalSummary");
            Install(view,DeparturePath,FormalFinalUiKind.JournalDeparture,view.transform,"formalJournalDeparture");
            Install(view,NoticePath,FormalFinalUiKind.Notice,view.NoticePanel.transform,"formalNotice");
            view.NoticePanel.transform.SetAsLastSibling();
            EditorSceneManager.MarkSceneDirty(scene);
        }
        private static void Install(Day1View view,string path,FormalFinalUiKind kind,Transform parent,string field)
        {
            FormalFinalUiPage found=null;
            foreach(var page in view.GetComponentsInChildren<FormalFinalUiPage>(true))if(page.kind==kind)
            {if(found!=null)throw new InvalidOperationException("正式页面重复安装："+kind);found=page;}
            if(found==null)found=((GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path),parent)).GetComponent<FormalFinalUiPage>();
            var serialized=new SerializedObject(view);serialized.FindProperty(field).objectReferenceValue=found;serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Summary(FormalFinalUiPage page)
        {
            page.heading=Text("SummaryHeading",page.transform,page.theme,"四日之后",28,20,584,28,16);
            page.ending=Text("Ending",page.transform,page.theme,"",28,62,584,28,16);
            var viewport=Rect("OutcomeViewport",page.transform,28,102,584,84);
            viewport.gameObject.AddComponent<Image>().color=page.theme.ink;viewport.gameObject.AddComponent<RectMask2D>();
            page.reading=viewport.gameObject.AddComponent<ScrollRect>();page.reading.viewport=viewport;page.reading.horizontal=false;
            page.reading.movementType=ScrollRect.MovementType.Clamped;page.reading.scrollSensitivity=24;
            page.outcome=Text("Outcome",viewport,page.theme,"",0,0,584,84,12);
            page.outcome.gameObject.AddComponent<ContentSizeFitter>().verticalFit=ContentSizeFitter.FitMode.PreferredSize;
            page.reading.content=page.outcome.rectTransform;
            page.memory=Statistic(page,"Memory","回忆度",28);
            page.empathy=Statistic(page,"Empathy","共情度",224);
            page.obsession=Statistic(page,"Obsession","执念值",420);
            page.menu=Button("SummaryMenu",page.transform,page.theme,"回到主菜单",28,310,180,28);
            page.recap=Button("SummaryRecap",page.transform,page.theme,"剧情回顾",432,310,180,28);
        }
        private static Text Statistic(FormalFinalUiPage page,string name,string label,int x)
        {
            var rect=Rect(name,page.transform,x,210,176,72);Surface(rect,page.theme);
            Text("Label",rect,page.theme,label,12,10,152,20,12);
            return Text("Value",rect,page.theme,"",12,36,152,24,16);
        }
        private static void Departure(FormalFinalUiPage page)
        {
            page.heading=Text("Heading",page.transform,page.theme,"手账尚未保存",16,16,368,24,16);
            page.slots=new[]{Slot("message",page.transform,16,52,368,62),
                Slot("save",page.transform,16,136,116,28),Slot("discard",page.transform,142,136,116,28),Slot("stay",page.transform,268,136,116,28)};
        }
        private static FormalUtilitySlot Slot(string id,Transform parent,int x,int y,int w,int h)
            =>new FormalUtilitySlot{id=id,rect=Rect(id,parent,x,y,w,h),fontSize=12,alignment=TextAnchor.UpperLeft};
        private static Text Text(string name,Transform parent,GameUITheme theme,string value,int x,int y,int w,int h,int size)
        {
            var text=Rect(name,parent,x,y,w,h).gameObject.AddComponent<Text>();
            text.font=theme.font;text.fontSize=size;text.text=value;text.color=theme.body;text.lineSpacing=theme.lineSpacing;
            text.resizeTextForBestFit=false;text.supportRichText=false;text.raycastTarget=false;
            text.horizontalOverflow=HorizontalWrapMode.Wrap;text.verticalOverflow=VerticalWrapMode.Overflow;return text;
        }
        private static Button Button(string name,Transform parent,GameUITheme theme,string label,int x,int y,int w,int h)
        {
            var rect=Rect(name,parent,x,y,w,h);var image=rect.gameObject.AddComponent<Image>();image.color=Color.white;
            var button=rect.gameObject.AddComponent<Button>();button.targetGraphic=image;
            var colors=button.colors;colors.normalColor=colors.disabledColor=theme.ink;
            colors.selectedColor=colors.highlightedColor=colors.pressedColor=theme.button;colors.fadeDuration=.1f;button.colors=colors;
            var text=Text("Label",rect,theme,label,6,3,w-12,h-6,12);text.alignment=TextAnchor.MiddleCenter;
            Border(rect,theme);return button;
        }
        private static void Surface(RectTransform root,GameUITheme theme)
        {
            var frame=Rect("Surface",root,0,0,(int)root.sizeDelta.x,(int)root.sizeDelta.y);
            FormalUtilityPage.Fill(frame);frame.gameObject.AddComponent<Image>().color=theme.ink;
            Border(frame,theme);
        }
        private static void Border(RectTransform root,GameUITheme theme)
        {
            var rect=Rect("Border",root,0,0,1,1);FormalUtilityPage.Fill(rect);
            var border=rect.gameObject.AddComponent<FormalPixelBorder>();border.theme=theme;border.color=theme.border;border.raycastTarget=false;
        }
        private static RectTransform Rect(string name,Transform parent,int x,int y,int w,int h)
        {
            var node=new GameObject(name,typeof(RectTransform));node.transform.SetParent(parent,false);
            var rect=(RectTransform)node.transform;rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(0,1);
            rect.anchoredPosition=new Vector2(x,-y);rect.sizeDelta=new Vector2(w,h);return rect;
        }
    }
}
