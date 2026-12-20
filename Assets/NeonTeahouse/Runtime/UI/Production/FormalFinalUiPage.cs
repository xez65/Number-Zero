using System;
using System.Collections.Generic;
using NeonTeahouse.Flow;
using UnityEngine;
using UnityEngine.UI;

namespace NeonTeahouse.UI.Production
{
    public enum FormalFinalUiKind { CampaignSummary, JournalDeparture, Notice }

    /// <summary>Explicitly installed presentation only. All decisions and save operations remain in the original owners.</summary>
    public sealed class FormalFinalUiPage : MonoBehaviour
    {
        public FormalFinalUiKind kind;
        public GameUITheme theme;
        public FormalUtilitySlot[] slots = Array.Empty<FormalUtilitySlot>();
        public Text heading, ending, outcome, memory, empathy, obsession;
        public Button menu, recap, gallery, credits;
        public ScrollRect reading;
        public Vector2 noticeOffset = new Vector2(0,24);
        private readonly HashSet<Component> adopted = new HashSet<Component>();

        public FormalUtilitySlot Find(string id) => Array.Find(slots, value => value != null && value.id == id);
        public bool Validate(out string error)
        {
            if (theme?.font == null) { error="正式页面缺少主题或字体。"; return false; }
            if (kind == FormalFinalUiKind.CampaignSummary)
            {
                if (heading==null || ending==null || outcome==null || memory==null || empathy==null || obsession==null || menu==null || recap==null || reading?.content==null)
                { error="完成汇总缺少显示或导航引用。"; return false; }
            }
            else
            {
                var names=new HashSet<string>(StringComparer.Ordinal);
                foreach(var slot in slots)
                    if (slot?.rect==null || string.IsNullOrEmpty(slot.id) || !names.Add(slot.id))
                    { error="正式提示布局槽不完整或重名。"; return false; }
                var required=kind==FormalFinalUiKind.Notice ? new[]{"message"} : new[]{"message","save","discard","stay"};
                foreach(var id in required) if(!names.Contains(id)) { error="缺少正式提示布局槽："+id;return false; }
            }
            error=null;return true;
        }

        public void Adopt(string id, Component original)
        {
            if(original==null || adopted.Contains(original)) return;
            var slot=Find(id) ?? throw new InvalidOperationException("Missing final UI slot "+id);
            original.transform.SetParent(slot.rect,false); FormalUtilityPage.Fill((RectTransform)original.transform);
            Style(original.gameObject,slot.fontSize,slot.alignment); adopted.Add(original);
        }

        public bool PresentSummary(Day1Snapshot state,string endingText,string outcomeText)
        {
            if(kind!=FormalFinalUiKind.CampaignSummary) return false;
            if(state==null || !state.CanRevealDisposition)
            {
                ending.text=outcome.text=memory.text=empathy.text=obsession.text="";
                gameObject.SetActive(false);return false;
            }
            var changed=ending.text!=endingText || outcome.text!=outcomeText || memory.text!=state.Memory+" / 100" ||
                empathy.text!=state.Empathy+" / 100" || obsession.text!=state.Obsession+" / 100";
            heading.text="四日之后"; heading.fontSize=13; heading.alignment=TextAnchor.MiddleLeft;
            if(theme!=null)heading.color=theme.gold;
            ending.text=endingText; ending.fontSize=13; ending.alignment=TextAnchor.MiddleLeft; outcome.text=outcomeText;
            memory.text=state.Memory+" / 100"; empathy.text=state.Empathy+" / 100"; obsession.text=state.Obsession+" / 100";
            LayoutRebuilder.ForceRebuildLayoutImmediate(reading.content); if(changed)reading.verticalNormalizedPosition=1;
            return true;
        }

        public float FitNotice(Text message)
        {
            var slot=Find("message").rect;
            var height=Mathf.Max(16,Mathf.Ceil(message.preferredHeight));
            slot.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,height);
            var outer=Mathf.Ceil(height+16);
            ((RectTransform)transform).SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,outer);
            return outer;
        }

        public void Style(GameObject control,int size=12,TextAnchor alignment=TextAnchor.UpperLeft)
        {
            foreach(var text in control.GetComponentsInChildren<Text>(true))
            {
                text.font=theme.font;text.fontSize=size;text.color=theme.body;text.fontStyle=FontStyle.Normal;
                text.lineSpacing=theme.lineSpacing;text.resizeTextForBestFit=false;text.supportRichText=false;
                text.raycastTarget=false;text.horizontalOverflow=HorizontalWrapMode.Wrap;text.verticalOverflow=VerticalWrapMode.Overflow;
                text.alignment=alignment;text.enabled=true;
            }
            var button=control.GetComponent<Button>();if(button==null)return;
            foreach(var focus in button.GetComponents<Day1FocusRing>())focus.enabled=false;
            foreach(var motion in button.GetComponents<GuiButtonMotion>())motion.enabled=false;
            foreach(var outline in button.GetComponentsInChildren<Outline>(true))outline.enabled=false;
            var old=button.transform.Find("GuiMotionBorder");if(old!=null)old.gameObject.SetActive(false);
            button.transition=Selectable.Transition.ColorTint;button.spriteState=default;
            var image=button.GetComponent<Image>();if(image!=null){image.sprite=null;image.overrideSprite=null;image.color=Color.white;}
            var colors=button.colors;colors.normalColor=theme.ButtonIdleColor;colors.disabledColor=theme.panel;
            colors.highlightedColor=colors.selectedColor=colors.pressedColor=theme.button;colors.fadeDuration=.1f;colors.colorMultiplier=1;button.colors=colors;
            var label=button.GetComponentInChildren<Text>(true);
            if(label!=null){FormalFinalUiPage.Inset(label.rectTransform,6,3);label.alignment=TextAnchor.MiddleCenter;}
            var border=button.GetComponentInChildren<FormalPixelBorder>(true);
            if(border==null)
            {
                var node=new GameObject("FormalFinalBorder",typeof(RectTransform),typeof(CanvasRenderer),typeof(FormalPixelBorder));
                node.transform.SetParent(button.transform,false);FormalUtilityPage.Fill((RectTransform)node.transform);border=node.GetComponent<FormalPixelBorder>();
            }
            border.theme=theme;border.color=theme.border;border.raycastTarget=false;
        }
        public static void Inset(RectTransform rect,int x,int y)
        {FormalUtilityPage.Fill(rect);rect.offsetMin=new Vector2(x,y);rect.offsetMax=new Vector2(-x,-y);}
    }
}
