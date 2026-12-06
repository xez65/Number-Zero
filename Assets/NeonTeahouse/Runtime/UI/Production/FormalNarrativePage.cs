using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace NeonTeahouse.UI.Production
{
    /// <summary>Permanent display adoption of the original non-service widgets. No restoration cache or narrative state.</summary>
    public sealed class FormalNarrativePage : MonoBehaviour
    {
        public const string ResourcePath="UI/Production/FormalNarrativePage";
        public GameUITheme theme;
        public FormalUtilitySlot[] slots=Array.Empty<FormalUtilitySlot>();
        public GameObject normalGroup,promptGroup,choiceGroup,confirmGroup;
        public FormalScrollableText normalReading,promptReading;
        public ScrollRect choiceScroll;
        public RectTransform toolbarBounds,saveStatusBounds;
        public int toolbarGap=6;
        private Text body,speaker,titleText,subtitleText,metaText;
        private Image nameplate;
        private Button advance;
        private GameObject originalHeader,originalDialogue,originalChoices;
        private RectTransform originalViewport;
        private Button[] choices;
        private Text[] choiceLabels;
        private bool bound,choicesVisible;
        private string choiceSignature;
        public ScrollRect ActiveReadingScroll=>choicesVisible?promptReading.scroll:normalReading.scroll;
        public Text OriginalBody=>body;
        public GameObject OriginalDialogue=>originalDialogue;

        public FormalUtilitySlot Find(string id)=>Array.Find(slots,x=>x!=null&&x.id==id);
        public bool Validate(out string error)
        {
            if(theme?.font==null||normalGroup==null||promptGroup==null||choiceGroup==null||confirmGroup==null||
                normalReading?.scroll?.content==null||promptReading?.scroll?.content==null||choiceScroll?.viewport==null||toolbarBounds==null||saveStatusBounds==null)
            {error="正式非营业对白页缺少主题、阅读区或布局引用。";return false;}
            var names=new System.Collections.Generic.HashSet<string>(StringComparer.Ordinal);
            foreach(var slot in slots)if(slot?.rect==null||!names.Add(slot.id)){error="非营业对白布局槽缺失或重名。";return false;}
            foreach(var id in new[]{"portrait","header","title","subtitle","meta","dialogueOwner","nameplate","speaker","advance","choiceAdvance","reading"})
                if(!names.Contains(id)){error="缺少非营业对白布局槽："+id;return false;}
            error=null;return true;
        }

        public void AdoptOriginal(RectTransform viewport,GameObject header,Text title,Text subtitle,Text meta,
            GameObject dialogue,Text originalBody,Text originalSpeaker,Image originalNameplate,Text progress,Button originalAdvance,
            GameObject choicePanel,Button[] originalButtons,Text[] originalLabels)
        {
            if(bound)return;
            if(!Validate(out var error))throw new InvalidOperationException(error);
            body=originalBody;speaker=originalSpeaker;nameplate=originalNameplate;advance=originalAdvance;
            titleText=title;subtitleText=subtitle;metaText=meta;originalHeader=header;originalViewport=viewport;
            originalDialogue=dialogue;originalChoices=choicePanel;choices=originalButtons;choiceLabels=originalLabels;
            Adopt("portrait",viewport);Adopt("header",header.transform);TransferTemplateChildren(Find("header").rect,header.transform);
            Adopt("title",title);StyleText(title,13);title.color=theme.gold;title.alignment=TextAnchor.MiddleLeft;
            Adopt("subtitle",subtitle);StyleText(subtitle,12);subtitle.color=theme.neonCyan;subtitle.alignment=TextAnchor.MiddleLeft;
            Adopt("meta",meta);StyleText(meta,12);meta.alignment=TextAnchor.MiddleRight;
            Plain(header,true);
            Adopt("dialogueOwner",dialogue.transform);TransferTemplateChildren(Find("dialogueOwner").rect,dialogue.transform);Plain(dialogue,false);
            var backdrop=dialogue.transform.Find("NarrativeBackdrop");if(backdrop!=null)backdrop.gameObject.SetActive(false);
            Adopt("nameplate",nameplate);TransferTemplateChildren(Find("nameplate").rect,nameplate.transform);Plain(nameplate.gameObject,true);
            Adopt("speaker",speaker);StyleText(speaker,12);speaker.color=theme.gold;speaker.alignment=TextAnchor.MiddleLeft;
            if(progress!=null)progress.gameObject.SetActive(false);
            StyleText(body,12);normalReading.text=promptReading.text=body;
            var placeholder=choiceScroll.content;if(placeholder!=null)placeholder.gameObject.SetActive(false);
            originalChoices.transform.SetParent(choiceScroll.viewport,false);
            var content=(RectTransform)originalChoices.transform;
            content.anchorMin=new Vector2(0,1);content.anchorMax=Vector2.one;content.pivot=new Vector2(0,1);
            content.anchoredPosition=Vector2.zero;content.sizeDelta=Vector2.zero;content.localScale=Vector3.one;
            choiceScroll.content=content;Plain(originalChoices,false);
            Plain(normalReading.scroll.gameObject,false);
            Plain(promptReading.scroll.gameObject,false);
            var normalVpImg=normalReading.scroll.viewport.GetComponent<Image>();if(normalVpImg!=null)normalVpImg.raycastTarget=true;
            var promptVpImg=promptReading.scroll.viewport.GetComponent<Image>();if(promptVpImg!=null)promptVpImg.raycastTarget=true;
            var choiceVpImg=choiceScroll.viewport.GetComponent<Image>();if(choiceVpImg!=null){choiceVpImg.color=Color.clear;choiceVpImg.raycastTarget=true;}
            if(choiceGroup!=null)
            {
                var cgImg=choiceGroup.GetComponent<Image>()??choiceGroup.AddComponent<Image>();
                cgImg.sprite=null;cgImg.overrideSprite=null;cgImg.color=theme.panelTranslucent;cgImg.raycastTarget=false;
                DirectBorder(choiceGroup.transform);
            }
            if(saveStatusBounds!=null)
            {
                var ssImg=saveStatusBounds.GetComponent<Image>()??saveStatusBounds.gameObject.AddComponent<Image>();
                ssImg.sprite=null;ssImg.overrideSprite=null;ssImg.color=theme.panelTranslucent;ssImg.raycastTarget=false;
                DirectBorder(saveStatusBounds);
            }
            var layout=originalChoices.GetComponent<VerticalLayoutGroup>();
            if(layout==null)layout=originalChoices.AddComponent<VerticalLayoutGroup>();
            layout.padding=new RectOffset(6,6,5,5);layout.spacing=5;layout.childControlWidth=layout.childControlHeight=true;
            layout.childForceExpandWidth=true;layout.childForceExpandHeight=false;
            var fitter=originalChoices.GetComponent<ContentSizeFitter>();
            if(fitter==null)fitter=originalChoices.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit=ContentSizeFitter.FitMode.Unconstrained;fitter.verticalFit=ContentSizeFitter.FitMode.PreferredSize;
            foreach(var button in choices)StyleButton(button);
            StyleButton(advance);
            foreach(var bar in dialogue.GetComponentsInChildren<DialogueReadingControlsBar>(true))PlaceReadingBar((RectTransform)bar.transform);
            bound=true;SwitchMode(false); // All objects are the originals captured by the one ServicePageBindings owner.
        }

        public void Present(bool hasChoices,bool legacyEndingChoice,string key)
        {
            if(!bound)return;
            EnsureLayoutIntegrity();
            if(hasChoices!=choicesVisible)SwitchMode(hasChoices);
            normalGroup.SetActive(!hasChoices);promptGroup.SetActive(hasChoices);choiceGroup.SetActive(hasChoices);
            confirmGroup.SetActive(hasChoices&&legacyEndingChoice);
            nameplate.gameObject.SetActive(!hasChoices&&!string.IsNullOrEmpty(speaker.text));
            (hasChoices?promptReading:normalReading).Refresh(key);
            if(!hasChoices)return;
            var signature=key+"|"+string.Join("|",choiceLabels.Select(x=>x.text));
            if(signature==choiceSignature)return;
            choiceSignature=signature;
            var width=Mathf.Max(1,Mathf.FloorToInt(choiceScroll.viewport.rect.width)-24);
            for(var i=0;i<choices.Length;i++)
            {
                var label=choiceLabels[i];
                var height=Mathf.Ceil(label.cachedTextGeneratorForLayout.GetPreferredHeight(label.text??"",label.GetGenerationSettings(new Vector2(width,0)))/label.pixelsPerUnit);
                var element=choices[i].GetComponent<LayoutElement>();
                if(element==null)element=choices[i].gameObject.AddComponent<LayoutElement>();
                element.minHeight=element.preferredHeight=Mathf.Max(28,height+8);
            }
            LayoutRebuilder.ForceRebuildLayoutImmediate(choiceScroll.content);choiceScroll.StopMovement();choiceScroll.verticalNormalizedPosition=1;
        }

        private void EnsureLayoutIntegrity()
        {
            if(originalViewport!=null)FormalUtilityPage.Fill(originalViewport);
            if(originalHeader!=null)FormalUtilityPage.Fill((RectTransform)originalHeader.transform);
            if(titleText!=null){FormalUtilityPage.Fill(titleText.rectTransform);titleText.fontSize=13;titleText.color=theme.gold;titleText.alignment=TextAnchor.MiddleLeft;}
            if(subtitleText!=null){FormalUtilityPage.Fill(subtitleText.rectTransform);subtitleText.fontSize=12;subtitleText.color=theme.neonCyan;subtitleText.alignment=TextAnchor.MiddleLeft;}
            if(metaText!=null){FormalUtilityPage.Fill(metaText.rectTransform);metaText.fontSize=12;metaText.color=theme.body;metaText.alignment=TextAnchor.MiddleRight;}
            if(originalDialogue!=null)FormalUtilityPage.Fill((RectTransform)originalDialogue.transform);
            if(nameplate!=null)FormalUtilityPage.Fill(nameplate.rectTransform);
            if(speaker!=null){FormalUtilityPage.Fill(speaker.rectTransform);speaker.fontSize=12;speaker.color=theme.gold;speaker.alignment=TextAnchor.MiddleLeft;}
            if(body!=null){FormalUtilityPage.Fill(body.rectTransform);body.fontSize=12;body.color=theme.body;}
            if(advance!=null)
            {
                FormalUtilityPage.Fill((RectTransform)advance.transform);
                var advLabel=advance.GetComponentInChildren<Text>(true);
                if(advLabel!=null){advLabel.fontSize=12;advLabel.alignment=TextAnchor.MiddleCenter;}
            }
        }

        private void SwitchMode(bool hasChoices)
        {
            choicesVisible=hasChoices;
            var scroll=hasChoices?promptReading.scroll:normalReading.scroll;
            body.transform.SetParent(scroll.content,false);FormalUtilityPage.Fill(body.rectTransform);
            advance.transform.SetParent(Find(hasChoices?"choiceAdvance":"advance").rect,false);FormalUtilityPage.Fill((RectTransform)advance.transform);
        }
        public void PlaceReadingBar(RectTransform rect)
        {
            rect.SetParent(Find("reading").rect,false);rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(0,0);
            rect.anchoredPosition=Vector2.zero;rect.localScale=Vector3.one;rect.localRotation=Quaternion.identity;
        }
        private void Adopt(string id,Component original)
        {original.transform.SetParent(Find(id).rect,false);FormalUtilityPage.Fill((RectTransform)original.transform);}
        private static void TransferTemplateChildren(RectTransform template,Transform original)
        {for(var i=template.childCount-1;i>=0;i--){var child=template.GetChild(i);if(child!=original)child.SetParent(original,false);}}
        private void StyleText(Text text,int size)
        {
            text.font=theme.font;text.fontSize=size;text.color=theme.body;text.fontStyle=FontStyle.Normal;text.lineSpacing=theme.lineSpacing;
            text.resizeTextForBestFit=false;text.supportRichText=false;text.raycastTarget=false;text.enabled=true;
            text.horizontalOverflow=HorizontalWrapMode.Wrap;text.verticalOverflow=VerticalWrapMode.Overflow;text.alignment=TextAnchor.UpperLeft;
        }
        private void StyleButton(Button button)
        {
            foreach(var motion in button.GetComponents<GuiButtonMotion>())motion.enabled=false;
            foreach(var focus in button.GetComponents<Day1FocusRing>())focus.enabled=false;
            foreach(var outline in button.GetComponentsInChildren<Outline>(true))outline.enabled=false;
            var old=button.transform.Find("GuiMotionBorder");if(old!=null)old.gameObject.SetActive(false);
            button.transition=Selectable.Transition.ColorTint;button.spriteState=default;
            var image=button.GetComponent<Image>();image.sprite=null;image.overrideSprite=null;image.color=Color.white;
            var isPrimary=button==advance;
            var colors=button.colors;
            colors.normalColor=isPrimary?theme.CinnabarColor:theme.ButtonIdleColor;
            colors.disabledColor=theme.panel;
            colors.highlightedColor=colors.selectedColor=colors.pressedColor=isPrimary?theme.CinnabarHoverColor:theme.button;
            colors.colorMultiplier=1;colors.fadeDuration=.1f;button.colors=colors;
            foreach(var icon in button.GetComponentsInChildren<Image>(true))if(icon!=image){icon.enabled=false;icon.raycastTarget=false;}
            var text=button.GetComponentInChildren<Text>(true);StyleText(text,12);
            FormalUtilityPage.Fill(text.rectTransform);text.rectTransform.offsetMin=new Vector2(6,4);text.rectTransform.offsetMax=new Vector2(-6,-4);
            text.alignment=isPrimary?TextAnchor.MiddleCenter:TextAnchor.MiddleLeft;
            if(isPrimary)text.color=theme.IvoryColor;
            var border=Border(button.transform);
            border.tier=isPrimary?FormalButtonTier.PrimaryCta:FormalButtonTier.Secondary;
        }
        private void Plain(GameObject root,bool opaque)
        {
            var image=root.GetComponent<Image>();if(image!=null){image.enabled=true;image.sprite=null;image.overrideSprite=null;image.color=opaque?theme.panelTranslucent:Color.clear;image.raycastTarget=false;}
            if(opaque)DirectBorder(root.transform);
        }
        private FormalPixelBorder Border(Transform root)
        {
            var border=root.GetComponentInChildren<FormalPixelBorder>(true);
            if(border==null){var node=new GameObject("FormalNarrativeBorder",typeof(RectTransform),typeof(CanvasRenderer),typeof(FormalPixelBorder));node.transform.SetParent(root,false);FormalUtilityPage.Fill((RectTransform)node.transform);border=node.GetComponent<FormalPixelBorder>();}
            border.theme=theme;border.color=theme.border;border.raycastTarget=false;
            return border;
        }
        private void DirectBorder(Transform root)
        {
            var existing=root.Find("FormalNarrativeBorder")??root.Find("Border");
            var border=existing!=null?existing.GetComponent<FormalPixelBorder>():null;
            if(border==null){var node=new GameObject("FormalNarrativeBorder",typeof(RectTransform),typeof(CanvasRenderer),typeof(FormalPixelBorder));node.transform.SetParent(root,false);FormalUtilityPage.Fill((RectTransform)node.transform);border=node.GetComponent<FormalPixelBorder>();}
            border.theme=theme;border.color=theme.border;border.raycastTarget=false;
        }
    }
}
