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
            Adopt("heading",heading);Style(heading,16);Adopt("status",status);Style(status,12);boundStatus=status;
            Adopt("dialogue",dialogue.transform);
            var owner=Find("dialogue").rect;
            for(var i=owner.childCount-1;i>=0;i--){var child=owner.GetChild(i);if(child!=dialogue.transform)child.SetParent(dialogue.transform,false);}
            Plain(dialogue,true);Adopt("speaker",speaker);Style(speaker,12);speaker.color=theme.gold;
            Adopt("reading",reading.transform);reading.scrollSensitivity=24;
            var viewport=reading.GetComponent<Image>();if(viewport!=null){viewport.color=Color.clear;viewport.overrideSprite=null;viewport.sprite=null;}
            Style(body,12);var rect=body.rectTransform;rect.anchorMin=new Vector2(0,1);rect.anchorMax=Vector2.one;
            rect.pivot=new Vector2(0,1);rect.anchoredPosition=Vector2.zero;rect.sizeDelta=new Vector2(0,0);rect.localScale=Vector3.one;
            foreach(var item in new[]{new Binding("next",next),new Binding("skip",skip),new Binding("pause",pause),new Binding("save",save)})
            {Adopt(item.id,item.button);StyleButton(item.button);}
            IsBound=true;gameObject.SetActive(true);RefreshStatus();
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
    }
}
