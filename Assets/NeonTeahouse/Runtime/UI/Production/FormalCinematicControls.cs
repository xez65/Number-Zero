using System;
using UnityEngine;
using UnityEngine.UI;

namespace NeonTeahouse.UI.Production
{
    /// <summary>Native layout of one existing CinematicPlayer's controls. It owns no playback state or event.</summary>
    public sealed class FormalCinematicControls : MonoBehaviour
    {
        public const string ResourcePath="UI/Production/FormalCinematicControls";
        public GameUITheme theme;
        public FormalUtilitySlot[] slots=Array.Empty<FormalUtilitySlot>();
        private Text boundStatus;
        private Button boundSave,boundSkip,boundPause,boundNext;
        private SlotLayout originalSave,originalSkip,originalPause;
        private CanvasGroup headingSurfaceGroup;
        private CanvasGroup saveSlotGroup,pauseSlotGroup,skipSlotGroup;
        private RectTransform saveSlotRect,pauseSlotRect,skipSlotRect;
        public bool IsBound{get;private set;}
        public FormalUtilitySlot Find(string id)=>Array.Find(slots,x=>x!=null&&x.id==id);
        public bool Validate(out string error)
        {
            if(theme==null||theme.font==null){error="正式过场界面缺少字体主题。";return false;}
            var names=new System.Collections.Generic.HashSet<string>(StringComparer.Ordinal);
            foreach(var slot in slots)if(slot==null||slot.rect==null||!names.Add(slot.id)){error="正式过场布局槽缺失或重名。";return false;}
            foreach(var id in new[]{"heading","status","dialogue","speaker","reading","next","skip","pause","save"})
                if(!names.Contains(id)){error="缺少正式过场布局槽："+id;return false;}
            error=null;return true;
        }
        public void AdoptOriginal(Transform overlay,Text heading,Text status,GameObject dialogue,Text speaker,Text body,
            ScrollRect reading,Button next,Button skip,Button pause,Button save)
        {
            if(IsBound)return;
            if(!Validate(out var error))throw new InvalidOperationException(error);
            transform.SetParent(overlay,false);var root=(RectTransform)transform;
            root.anchorMin=root.anchorMax=root.pivot=new Vector2(0,1);root.anchoredPosition=Vector2.zero;
            root.sizeDelta=new Vector2(640,360);root.localScale=Vector3.one*3;root.localRotation=Quaternion.identity;
            Adopt("heading",heading);Style(heading,13);heading.alignment=TextAnchor.MiddleLeft;heading.color=theme.gold;Adopt("status",status);Style(status,12);boundStatus=status;
            Adopt("dialogue",dialogue.transform);
            var owner=Find("dialogue").rect;
            for(var i=owner.childCount-1;i>=0;i--){var child=owner.GetChild(i);if(child!=dialogue.transform)child.SetParent(dialogue.transform,false);}
            Plain(dialogue,true);Adopt("speaker",speaker);Style(speaker,12);speaker.color=theme.gold;
            Adopt("reading",reading.transform);reading.scrollSensitivity=24;
            var viewport=reading.GetComponent<Image>();if(viewport!=null){viewport.color=Color.clear;viewport.overrideSprite=null;viewport.sprite=null;}
            Style(body,12);var rect=body.rectTransform;rect.anchorMin=new Vector2(0,1);rect.anchorMax=Vector2.one;
            rect.pivot=new Vector2(0,1);rect.anchoredPosition=Vector2.zero;rect.sizeDelta=new Vector2(0,0);rect.localScale=Vector3.one;
            boundSave=save;boundSkip=skip;boundPause=pause;boundNext=next;
            originalSave=CaptureSlot(Find("save"));
            originalSkip=CaptureSlot(Find("skip"));
            originalPause=CaptureSlot(Find("pause"));
            var headingSurface=transform.Find("HeadingSurface");
            if(headingSurface!=null)
            {
                headingSurfaceGroup=headingSurface.GetComponent<CanvasGroup>();
                if(headingSurfaceGroup==null)headingSurfaceGroup=headingSurface.gameObject.AddComponent<CanvasGroup>();
                headingSurfaceGroup.blocksRaycasts=false;
                headingSurfaceGroup.interactable=false;
            }
            foreach(var item in new[]{new Binding("next",next),new Binding("skip",skip),new Binding("pause",pause),new Binding("save",save)})
            {Adopt(item.id,item.button);StyleButton(item.button);}
            saveSlotRect=Find("save")?.rect;
            pauseSlotRect=Find("pause")?.rect;
            skipSlotRect=Find("skip")?.rect;
            saveSlotGroup=EnsureCanvasGroup(saveSlotRect);
            pauseSlotGroup=EnsureCanvasGroup(pauseSlotRect);
            skipSlotGroup=EnsureCanvasGroup(skipSlotRect);
            IsBound=true;gameObject.SetActive(true);RefreshStatus();
        }
        public void SetHeadingAlpha(float alpha)
        {
            if(headingSurfaceGroup!=null)
            {
                headingSurfaceGroup.alpha=Mathf.Clamp01(alpha);
                headingSurfaceGroup.blocksRaycasts=false;
                headingSurfaceGroup.interactable=false;
            }
        }
        public void SetVideoControlsAlpha(float alpha,bool interactive)
        {
            var clamped=Mathf.Clamp01(alpha);
            var allowInput=interactive && clamped>0.01f;
            ApplyGroup(saveSlotGroup,clamped,allowInput);
            ApplyGroup(pauseSlotGroup,clamped,allowInput);
            ApplyGroup(skipSlotGroup,clamped,allowInput);
        }
        public bool IsPointerOverVideoControls(Vector2 screenPosition,Camera eventCamera)
        {
            return ContainsPoint(saveSlotRect,screenPosition,eventCamera) ||
                ContainsPoint(pauseSlotRect,screenPosition,eventCamera) ||
                ContainsPoint(skipSlotRect,screenPosition,eventCamera);
        }
        private static CanvasGroup EnsureCanvasGroup(RectTransform rect)
        {
            if(rect==null)return null;
            var group=rect.GetComponent<CanvasGroup>();
            if(group==null)group=rect.gameObject.AddComponent<CanvasGroup>();
            return group;
        }
        private static void ApplyGroup(CanvasGroup group,float alpha,bool allowInput)
        {
            if(group==null)return;
            group.alpha=alpha;
            group.interactable=allowInput;
            group.blocksRaycasts=allowInput;
        }
        private static bool ContainsPoint(RectTransform rect,Vector2 screenPosition,Camera eventCamera)
        {
            return rect!=null && rect.gameObject.activeInHierarchy &&
                RectTransformUtility.RectangleContainsScreenPoint(rect,screenPosition,eventCamera);
        }
        public void SetVideoPresentationMode(bool isVideo)
        {
            if(!IsBound)return;
            var saveSlot=Find("save");
            var pauseSlot=Find("pause");
            var skipSlot=Find("skip");
            if(isVideo)
            {
                if(MobileLayoutRuntime.IsMobileLayout)
                {
                    // Finger-sized controls lifted above mobile bottom gesture bar & side camera cutouts.
                    SetSlotTopLeft(saveSlot,new Vector2(10f,-324f),new Vector2(96f,28f));
                    SetSlotTopLeft(pauseSlot,new Vector2(272f,-324f),new Vector2(96f,28f));
                    SetSlotTopLeft(skipSlot,new Vector2(534f,-324f),new Vector2(96f,28f));
                    ApplyButtonPresentation(boundSave,11,new Vector2(4f,2f),new Vector2(-4f,-2f));
                    ApplyButtonPresentation(boundPause,11,new Vector2(4f,2f),new Vector2(-4f,-2f));
                    ApplyButtonPresentation(boundSkip,11,new Vector2(4f,2f),new Vector2(-4f,-2f));
                }
                else
                {
                    SetSlotTopLeft(saveSlot,new Vector2(0f,-344f),new Vector2(60f,16f));
                    SetSlotTopLeft(pauseSlot,new Vector2(290f,-344f),new Vector2(60f,16f));
                    SetSlotTopLeft(skipSlot,new Vector2(580f,-344f),new Vector2(60f,16f));
                    ApplyButtonPresentation(boundSave,8,new Vector2(3f,1f),new Vector2(-3f,-1f));
                    ApplyButtonPresentation(boundPause,8,new Vector2(3f,1f),new Vector2(-3f,-1f));
                    ApplyButtonPresentation(boundSkip,8,new Vector2(3f,1f),new Vector2(-3f,-1f));
                }
            }
            else
            {
                RestoreSlot(saveSlot,originalSave);
                RestoreSlot(pauseSlot,originalPause);
                RestoreSlot(skipSlot,originalSkip);
                ApplyButtonPresentation(boundSave,12,new Vector2(4f,3f),new Vector2(-4f,-3f));
                ApplyButtonPresentation(boundPause,12,new Vector2(4f,3f),new Vector2(-4f,-3f));
                ApplyButtonPresentation(boundSkip,12,new Vector2(4f,3f),new Vector2(-4f,-3f));
                RefreshButtonBorders(boundNext);
                SetHeadingAlpha(1f);
                SetVideoControlsAlpha(1f,true);
            }
        }
        private static SlotLayout CaptureSlot(FormalUtilitySlot slot)
        {return slot!=null&&slot.rect!=null?new SlotLayout(slot.rect):default;}
        private static void SetSlotTopLeft(FormalUtilitySlot slot,Vector2 anchoredPosition,Vector2 sizeDelta)
        {
            if(slot==null||slot.rect==null)return;
            var slotRect=slot.rect;
            slotRect.anchorMin=new Vector2(0f,1f);
            slotRect.anchorMax=new Vector2(0f,1f);
            slotRect.pivot=new Vector2(0f,1f);
            slotRect.anchoredPosition=anchoredPosition;
            slotRect.sizeDelta=sizeDelta;
        }
        private static void RestoreSlot(FormalUtilitySlot slot,SlotLayout layout)
        {
            if(slot==null||slot.rect==null)return;
            layout.Apply(slot.rect);
        }
        private static void ApplyButtonPresentation(Button button,int fontSize,Vector2 offsetMin,Vector2 offsetMax)
        {
            if(button==null)return;
            var label=button.GetComponentInChildren<Text>(true);
            if(label!=null)
            {
                label.fontSize=fontSize;
                label.rectTransform.offsetMin=offsetMin;
                label.rectTransform.offsetMax=offsetMax;
                label.alignment=TextAnchor.MiddleCenter;
                label.SetAllDirty();
            }
            RefreshButtonBorders(button);
        }
        private static void RefreshButtonBorders(Button button)
        {
            if(button==null)return;
            var borders=button.GetComponentsInChildren<FormalPixelBorder>(true);
            for(var i=0;i<borders.Length;i++)
                if(borders[i]!=null)borders[i].SetVerticesDirty();
        }
        private void LateUpdate(){if(IsBound)RefreshStatus();}
        private void RefreshStatus()=>Find("status").rect.gameObject.SetActive(boundStatus!=null&&!string.IsNullOrEmpty(boundStatus.text));
        private void Adopt(string id,Component original)
        {original.transform.SetParent(Find(id).rect,false);FormalUtilityPage.Fill((RectTransform)original.transform);}
        private void Style(Text text,int size)
        {
            text.font=theme.font;text.fontSize=size;text.fontStyle=FontStyle.Normal;text.color=theme.body;text.lineSpacing=theme.lineSpacing;
            text.alignment=TextAnchor.UpperLeft;text.resizeTextForBestFit=false;text.supportRichText=false;text.raycastTarget=false;
            text.horizontalOverflow=HorizontalWrapMode.Wrap;text.verticalOverflow=VerticalWrapMode.Overflow;
        }
        private void StyleButton(Button button)
        {
            foreach(var motion in button.GetComponents<GuiButtonMotion>())motion.enabled=false;
            foreach(var focus in button.GetComponents<Day1FocusRing>())focus.enabled=false;
            foreach(var outline in button.GetComponentsInChildren<Outline>(true))outline.enabled=false;
            var old=button.transform.Find("GuiMotionBorder");if(old!=null)old.gameObject.SetActive(false);
            button.transition=Selectable.Transition.ColorTint;button.spriteState=default;
            var image=button.GetComponent<Image>();image.sprite=null;image.overrideSprite=null;image.color=Color.white;
            var colors=button.colors;colors.normalColor=theme.ButtonIdleColor;colors.disabledColor=theme.panel;colors.selectedColor=colors.pressedColor=colors.highlightedColor=theme.button;
            colors.colorMultiplier=1;colors.fadeDuration=.1f;button.colors=colors;
            var label=button.GetComponentInChildren<Text>(true);Style(label,12);FormalUtilityPage.Fill(label.rectTransform);
            label.rectTransform.offsetMin=new Vector2(4,3);label.rectTransform.offsetMax=new Vector2(-4,-3);label.alignment=TextAnchor.MiddleCenter;Border(button.transform);
        }
        private void Plain(GameObject node,bool opaque)
        {
            var image=node.GetComponent<Image>();if(image!=null){image.sprite=null;image.overrideSprite=null;image.color=opaque?theme.panelTranslucent:Color.clear;image.raycastTarget=false;}
            if(opaque)Border(node.transform);
        }
        private void Border(Transform owner)
        {
            var node=new GameObject("FormalCinematicBorder",typeof(RectTransform),typeof(CanvasRenderer),typeof(FormalPixelBorder));node.transform.SetParent(owner,false);
            FormalUtilityPage.Fill((RectTransform)node.transform);var border=node.GetComponent<FormalPixelBorder>();border.theme=theme;border.color=theme.border;border.raycastTarget=false;
        }
        private readonly struct Binding
        {public readonly string id;public readonly Button button;public Binding(string key,Button control){id=key;button=control;}}
        private readonly struct SlotLayout
        {
            public readonly Vector2 anchorMin,anchorMax,pivot,anchoredPosition,sizeDelta;
            public SlotLayout(RectTransform rect)
            {anchorMin=rect.anchorMin;anchorMax=rect.anchorMax;pivot=rect.pivot;anchoredPosition=rect.anchoredPosition;sizeDelta=rect.sizeDelta;}
            public void Apply(RectTransform rect)
            {rect.anchorMin=anchorMin;rect.anchorMax=anchorMax;rect.pivot=pivot;rect.anchoredPosition=anchoredPosition;rect.sizeDelta=sizeDelta;}
        }
    }
}
