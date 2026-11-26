using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NeonTeahouse.Content;
using NeonTeahouse.UI;
using PrimeTween;
using TMPro;
using TMPEffects.Components;
using TMPEffects.CharacterData;
using TMPEffects.Databases.CommandDatabase;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace NeonTeahouse.ToolTrials
{
    // A runnable, isolated integration scene. Authored narrative and saves remain owned by the game.
    public sealed class UguiToolTrial : MonoBehaviour
    {
        public Font pixelFont;
        public TMP_FontAsset dialogueFont;
        public PageArtCatalog artwork;
        public Sprite soyoPortrait, slicedButton;
        public TextAsset narrativeJson, forumJson;
        public TMPCommandDatabase commands;
        private Canvas canvas;
        private TextMeshProUGUI body, forumBody;
        private TMPWriter writer;
        private Text speaker, progress, pageHint;
        private Image portrait;
        private Button next, dialogueTab, forumTab;
        private MacacaTrialPresenter pages;
        private ForumLoopTrial forum;
        private readonly List<NarrativeNode> samples = new List<NarrativeNode>();
        private int sampleIndex;
        private int shownCount;
        private Tween buttonTween;
        private readonly List<string> checks = new List<string>();
        private readonly List<CaptureRecord> captures = new List<CaptureRecord>();
        public TMPWriter Writer => writer;
        public MacacaTrialPresenter Pages => pages;
        public ForumLoopTrial Forum => forum;
        public int SampleIndex => sampleIndex;
        public string CurrentText => samples[sampleIndex].text;
        public TMP_Text Body => body;

        private static readonly Color Ink = new Color32(233,222,195,255);
        private static readonly Color Gold = new Color32(212,180,119,255);
        private static readonly Color Muted = new Color32(149,171,160,255);
        [Serializable] private class CaptureRecord { public string file; public int width,height,textCharacters,visibleCharacters,lines; public bool overflow; }
        [Serializable] private class ReviewReport {
            public string date,unityVersion,error; public bool passed;
            public string[] checks; public CaptureRecord[] captures;
            public int loopTotal,loopCreated,loopRealized,loopReused,macacaTransitions,macacaRecoveries;
        }

        private void Start()
        {
            try { Build(); }
            catch(Exception ex) {
                Debug.LogException(ex);
                if(Environment.GetCommandLineArgs().Any(a=>a=="--neon-tool-review"||a=="--neon-tool-record")) {
                    var output=Environment.GetEnvironmentVariable("NEON_TOOL_EVIDENCE") ?? Path.Combine(Application.dataPath,"../Work/UGUIToolTrial20261026/player-review");
                    Directory.CreateDirectory(output);
                    File.WriteAllText(Path.Combine(output,"review-results.json"),JsonUtility.ToJson(new ReviewReport{date=DateTimeOffset.Now.ToString("o"),unityVersion=Application.unityVersion,passed=false,error=ex.ToString()},true));
                    Application.Quit(1);
                }
                return;
            }
            if (Environment.GetCommandLineArgs().Contains("--neon-tool-review")) StartCoroutine(ReviewGuard());
            else if (Environment.GetCommandLineArgs().Contains("--neon-tool-record")) StartCoroutine(RecordDemo());
        }

        private void Build()
        {
            var story = FourDayNarrativeContent.Load(narrativeJson.text);
            foreach (var id in new[]{"day1.conversation.abef2c4abfac.1","day3.opening.b4eb3f52ce5e.1","day4.post-tea.7605480916af.1"})
                samples.Add(story.sequences.SelectMany(s=>s.nodes).Single(n=>n.id==id));
            canvas=GetComponentInChildren<Canvas>();
            var root=(RectTransform)canvas.transform;
            Image("Backdrop",root,artwork.Find("brewing","scene-tearoom"),0,0,1920,1080,false);
            var shade=Image("BackdropShade",root,null,0,0,1920,1080,false);
            shade.color=new Color(.035f,.045f,.065f,.50f);
            Label("TrialCategory",root,"霓虹茶舍 / 界面工具试用",24,Gold,100,44,900,40);
            Label("TrialTitle",root,"灯下，继续说下去",60,Ink,100,104,1350,90);
            pageHint=Label("TrialDescription",root,"第一日 · 长崎素世 / 茶馆内厅",24,Muted,100,202,1600,44);
            dialogueTab=Button("DialogueTab",root,"茶舍对白",1430,48,180,62,()=>pages.ShowDialogue());
            forumTab=Button("ForumTab",root,"街巷论坛",1630,48,180,62,()=>pages.ShowForum());

            var dialogue=Rect("DialogueTrialPage",root,0,0,1920,1080);
            var forumPage=Rect("ForumTrialPage",root,0,0,1920,1080);
            var actorWindow=Rect("CharacterViewport",dialogue,1000,245,760,425);
            actorWindow.gameObject.AddComponent<RectMask2D>();
            portrait=Image("SoyoPortrait",actorWindow,soyoPortrait,30,0,650,975,true);
            var panel=Image("DialoguePanel",dialogue,artwork.Find("operating","panel-dialogue"),100,670,1700,260,false);
            panel.type=UnityEngine.UI.Image.Type.Sliced;
            var name=Image("Nameplate",dialogue,artwork.Find("operating","panel-name"),135,623,350,78,false);
            name.type=UnityEngine.UI.Image.Type.Sliced;
            speaker=Label("Speaker",dialogue,"长崎素世",30,Gold,160,642,300,44);
            body=Tmp("TMPDialogueBody",dialogue,36,160,722,1550,150);
            body.lineSpacing=10.8f;
            body.richText=true;
            body.gameObject.SetActive(false);
            writer=body.gameObject.AddComponent<TMPWriter>();
            writer.WriteOnStart=false; writer.WriteOnNewText=false; writer.UseScaledTime=false;
            writer.DefaultDelays.SetDelay(.045f);
            writer.DefaultDelays.SetPunctuationDelay(4, TMPWriter.DelayType.Percentage);
            body.gameObject.SetActive(true);
            writer.SetDatabase(commands);
            progress=Label("ReadProgress",dialogue,"",24,Muted,1400,680,320,40);
            progress.alignment=TextAnchor.MiddleRight;
            next=Button("CompleteOrNext",dialogue,"显示全文",1470,946,330,88,Advance);
            Button("ReplayWriter",dialogue,"重新阅读",100,946,300,88,()=>ShowSample(sampleIndex));
            Button("LongestText",dialogue,"最长对白",430,946,300,88,()=>ShowSample(2));
            var disabled=Button("DisabledBrew",dialogue,"泡茶",760,946,300,88,()=>{});
            disabled.interactable=false;
            Label("TrialFooter",dialogue,"点击先补全当前句，再次点击切换示例 · 空格同样可用",24,Muted,100,1040,1650,34);

            var listHost=Rect("ForumListHost",forumPage,100,270,680,600);
            var content=StreetForumContent.Parse(forumJson.text);
            forum=ForumLoopTrial.Create(listHost,pixelFont,content,slicedButton,4);
            var detail=Image("ForumDetailPanel",forumPage,artwork.Find("operating","panel-dialogue"),820,270,990,600,false);
            detail.type=UnityEngine.UI.Image.Type.Sliced;
            var detailTitle=Label("ForumDetailTitle",forumPage,"从街巷里，听见长安",32,Gold,860,300,900,92);
            var detailViewport=Rect("ForumDetailViewport",forumPage,860,420,900,415);
            detailViewport.gameObject.AddComponent<RectMask2D>();
            var hit=detailViewport.gameObject.AddComponent<Image>();hit.color=Color.clear;
            var detailContent=Rect("ForumDetailContent",detailViewport,0,0,900,1000);
            forumBody=Tmp("ForumDetailBody",detailContent,27,0,0,900,1000);
            forumBody.lineSpacing=8;forumBody.richText=false;forumBody.overflowMode=TextOverflowModes.Overflow;
            var scroll=detailViewport.gameObject.AddComponent<ScrollRect>();
            scroll.viewport=detailViewport;scroll.content=detailContent;scroll.horizontal=false;
            scroll.movementType=ScrollRect.MovementType.Clamped;
            forum.ThreadSelected+=thread=>{
                detailTitle.text=thread.title;
                forumBody.text=thread.author+" · 第"+thread.day+"日 "+thread.time+"\n\n"+thread.body+
                    "\n\n"+string.Join("\n\n",thread.replies.Select(r=>r.author+" · 第"+r.day+"日\n"+r.body));
                forumBody.ForceMeshUpdate();
                var height=Mathf.Max(415,forumBody.preferredHeight+24);
                detailContent.sizeDelta=new Vector2(900,height);
                forumBody.rectTransform.sizeDelta=new Vector2(900,height);
                scroll.StopMovement();scroll.verticalNormalizedPosition=1;
            };
            Label("StretchCompare",forumPage,"同一张正式按钮素材 / 宽尺寸处理对照",24,Gold,100,900,1600,38);
            var simple=Image("OriginalSimpleStretch",forumPage,artwork.Find("operating","button-primary-normal"),100,950,800,82,false);
            simple.type=UnityEngine.UI.Image.Type.Simple;
            Label("SimpleLabel",forumPage,"原图直接拉伸",26,Ink,160,972,650,42).alignment=TextAnchor.MiddleCenter;
            var nine=Image("Auto9SlicedStretch",forumPage,slicedButton,1010,950,800,82,false);
            nine.type=UnityEngine.UI.Image.Type.Sliced;
            Label("NineLabel",forumPage,"自动九宫格 · 保留边角",26,Ink,1060,972,700,42).alignment=TextAnchor.MiddleCenter;

            pages=gameObject.AddComponent<MacacaTrialPresenter>();
            pages.PageReady+=index=>{
                pageHint.text=index==0 ? "第一日 · 长崎素世 / 茶馆内厅" : "第四夜 · 街巷论坛 / 已开放帖子与讨论";
                if(index==0) ShowSample(sampleIndex); else { if(writer.isActiveAndEnabled) writer.StopWriter(); forum.ShowThread(0); }
            };
            pages.Configure(dialogue.gameObject,forumPage.gameObject);
        }

        public void ShowSample(int index)
        {
            sampleIndex=Mathf.Clamp(index,0,samples.Count-1);
            var node=samples[sampleIndex];
            speaker.text=node.speaker;
            // Only the first sample belongs to this actual portrait; other samples measure real text.
            portrait.enabled=sampleIndex==0;
            pageHint.text=sampleIndex==0 ? "第一日 · 长崎素世 / 茶馆内厅" :
                sampleIndex==1 ? "第三日 · 高松灯 / 长中文对白试读" : "第四日 · 旁白 / 最长文本试读";
            writer.StopWriter();
            writer.SetText(node.text);
            writer.ResetWriter();writer.StartWriter();
        }

        public void Advance()
        {
            if (pages==null || pages.IsSwitching || pages.CurrentPageIndex!=0) return;
            buttonTween.Stop();
            next.transform.localScale=Vector3.one*.965f;
            buttonTween=Tween.Scale(next.transform,1f,.16f,Ease.OutCubic,useUnscaledTime:true);
            if(writer.IsWriting) writer.SkipWriter();
            else ShowSample((sampleIndex+1)%samples.Count);
        }

        private void Update()
        {
            if(pages!=null && Input.GetKeyDown(KeyCode.Escape) && pages.CurrentPageIndex==1) pages.ShowDialogue();
            if(writer==null || !writer.isActiveAndEnabled || !body.gameObject.activeInHierarchy)return;
            if(Input.GetKeyDown(KeyCode.Space)) Advance();
            shownCount=0;
            for(var i=0;i<Mathf.Min(CurrentText.Length,writer.VisibilityStates.Count);i++)
                if(writer.VisibilityStates[i]==VisibilityState.Shown) shownCount++;
            var caption=writer.IsWriting ? "显示全文" : "下一句 →";
            var label=next.GetComponentInChildren<Text>();
            if(label.text!=caption)label.text=caption;
            var value=(sampleIndex+1)+" / "+samples.Count+" · "+shownCount+" / "+CurrentText.Length;
            if(progress.text!=value)progress.text=value;
        }

        private void OnDisable() { buttonTween.Stop(); if(writer!=null && writer.isActiveAndEnabled)writer.StopWriter(); }

        private static RectTransform Rect(string name,Transform parent,float x,float y,float w,float h)
        {
            var r=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();
            r.SetParent(parent,false);r.anchorMin=r.anchorMax=r.pivot=new Vector2(0,1);
            r.anchoredPosition=new Vector2(x,-y);r.sizeDelta=new Vector2(w,h);return r;
        }
        private Image Image(string name,Transform parent,Sprite sprite,float x,float y,float w,float h,bool preserve)
        {
            var image=Rect(name,parent,x,y,w,h).gameObject.AddComponent<Image>();
            image.sprite=sprite;image.preserveAspect=preserve;image.raycastTarget=false;return image;
        }
        private Text Label(string name,Transform parent,string value,int size,Color color,float x,float y,float w,float h)
        {
            var t=Rect(name,parent,x,y,w,h).gameObject.AddComponent<Text>();
            t.font=pixelFont;t.fontSize=size;t.color=color;t.text=value;t.raycastTarget=false;
            t.alignment=TextAnchor.UpperLeft;t.resizeTextForBestFit=false;return t;
        }
        private TextMeshProUGUI Tmp(string name,Transform parent,int size,float x,float y,float w,float h)
        {
            var t=Rect(name,parent,x,y,w,h).gameObject.AddComponent<TextMeshProUGUI>();
            t.font=dialogueFont;t.fontSize=size;t.color=Ink;t.raycastTarget=false;t.enableAutoSizing=false;
            t.textWrappingMode=TextWrappingModes.Normal;t.overflowMode=TextOverflowModes.Truncate;
            return t;
        }
        private Button Button(string name,Transform parent,string text,float x,float y,float w,float h,UnityEngine.Events.UnityAction action)
        {
            var image=Image(name,parent,artwork.Find("operating","button-primary-normal"),x,y,w,h,false);
            image.type=UnityEngine.UI.Image.Type.Sliced;image.raycastTarget=true;
            var b=image.gameObject.AddComponent<Button>();b.targetGraphic=image;b.transition=Selectable.Transition.SpriteSwap;
            b.spriteState=new SpriteState{
                highlightedSprite=artwork.Find("operating","button-primary-hover"),
                pressedSprite=artwork.Find("operating","button-primary-pressed"),
                selectedSprite=artwork.Find("operating","button-primary-selected"),
                disabledSprite=artwork.Find("operating","button-primary-disabled")};
            Label("Label",image.transform,text,26,Ink,12,12,w-24,h-24).alignment=TextAnchor.MiddleCenter;
            b.onClick.AddListener(action);
            return b;
        }

        private void Require(bool value,string text)
        {
            if(!value)throw new InvalidOperationException(text);
            checks.Add(text);
        }

        private void Press(Button button)
        {
            Canvas.ForceUpdateCanvases();
            var rect=button.GetComponent<RectTransform>();
            var point=RectTransformUtility.WorldToScreenPoint(null,rect.TransformPoint(rect.rect.center));
            var hits=new List<RaycastResult>();
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current){position=point},hits);
            Require(hits.Count>0 && (hits[0].gameObject==button.gameObject || hits[0].gameObject.transform.IsChildOf(button.transform)),
                "Button is reachable through EventSystem: "+button.name);
            button.onClick.Invoke();
        }

        private IEnumerator ReviewGuard()
        {
            var steps=new Stack<IEnumerator>();steps.Push(AutomatedReview());
            var deadline=Time.realtimeSinceStartup+100;
            while(steps.Count>0) {
                object yielded=null;Exception failure=null;
                try {
                    if(Time.realtimeSinceStartup>deadline)throw new TimeoutException("Tool trial review exceeded 100 seconds.");
                    if(steps.Peek().MoveNext())yielded=steps.Peek().Current;else steps.Pop();
                } catch(Exception ex) { failure=ex; }
                if(failure!=null) {
                    var output=Environment.GetEnvironmentVariable("NEON_TOOL_EVIDENCE") ?? Path.Combine(Application.dataPath,"../Work/UGUIToolTrial20261026/player-review");
                    Directory.CreateDirectory(output);
                    File.WriteAllText(Path.Combine(output,"review-results.json"),JsonUtility.ToJson(new ReviewReport{
                        date=DateTimeOffset.Now.ToString("o"),unityVersion=Application.unityVersion,passed=false,error=failure.ToString(),
                        checks=checks.ToArray(),captures=captures.ToArray()},true));
                    Debug.LogException(failure);Application.Quit(1);yield break;
                }
                if(yielded is IEnumerator nested)steps.Push(nested);else yield return yielded;
            }
        }
        private IEnumerator SettlePages()
        {
            var until=Time.realtimeSinceStartup+5;
            while(pages.IsSwitching && Time.realtimeSinceStartup<until)yield return null;
            Require(!pages.IsSwitching,"Macaca transition finished");
            yield return null;
        }

        private IEnumerator AutomatedReview()
        {
            var output=Environment.GetEnvironmentVariable("NEON_TOOL_EVIDENCE") ??
                Path.Combine(Application.dataPath,"../Work/UGUIToolTrial20261026/player-review");
            Directory.CreateDirectory(output);
            // Exceptions are surfaced in the log by Unity and no successful report is written.
            yield return SettlePages();
            ShowSample(0);yield return new WaitForSecondsRealtime(.65f);
            Require(writer.IsWriting && shownCount>0 && shownCount<CurrentText.Length,"TMPWriter reveals partial real Chinese text");
            yield return Capture(output,"01-dialogue-writing",1920,1080);
            Press(next);
            Require(buttonTween.isAlive && next.transform.localScale.x<1f,"PrimeTween starts button feedback");
            yield return null;
            Require(!writer.IsWriting && writer.VisibilityStates.Take(CurrentText.Length).All(v=>v==VisibilityState.Shown) && sampleIndex==0,
                "First click completes current line without advancing (writing="+writer.IsWriting+", shown="+shownCount+", length="+CurrentText.Length+", glyphs="+writer.CharData.Count+")");
            yield return new WaitForSecondsRealtime(.2f);
            Require(Mathf.Abs(next.transform.localScale.x-1)<.001f,"PrimeTween restores button scale");
            yield return Capture(output,"02-dialogue-complete",1920,1080);
            Press(next);yield return null;
            Require(sampleIndex==1,"Second click advances the sample");
            writer.SkipWriter();yield return null;
            ShowSample(2);yield return null;writer.SkipWriter();yield return null;
            Require(CurrentText.Length==91,"Longest authored sample has 91 characters");
            yield return Capture(output,"03-longest-dialogue",1920,1080);
            yield return Capture(output,"04-longest-1280x720",1280,720);
            yield return Capture(output,"05-longest-1280x800",1280,800);
            Press(forumTab);yield return SettlePages();yield return new WaitForSecondsRealtime(.2f);
            Require(pages.CurrentPageIndex==1 && pages.RecoveredTransitions==0,"Macaca opens forum with real library transition");
            Require(forum.TotalCount==16,"Loop list uses the 16 real authored threads");
            var first=string.Join("|",forum.RealizedIds);
            Require(forum.RealizedCellCount<forum.TotalCount,"LoopScrollRect realizes fewer cells than total records");
            yield return Capture(output,"06-forum-top-and-nine-slice",1920,1080);
            forum.ScrollToEnd();yield return new WaitForSecondsRealtime(.35f);
            Require(string.Join("|",forum.RealizedIds)!=first,"Scrolling to end changes realized record IDs");
            yield return Capture(output,"07-forum-bottom",1920,1080);
            var heldIndex=forum.FirstVisibleIndex;
            Press(dialogueTab);yield return SettlePages();
            Press(forumTab);yield return SettlePages();yield return null;yield return null;
            Require(forum.FirstVisibleIndex==heldIndex,"Forum preserves list position across page switches");
            forum.ScrollToStart();yield return new WaitForSecondsRealtime(.2f);
            Require(forum.ReuseCount>0,"LoopScrollRect reuses actual cells");
            pages.ShowDialogue();pages.ShowForum();pages.ShowDialogue();
            yield return SettlePages();
            Require(pages.CurrentPageIndex==0 && pages.RecoveredTransitions==0,"Rapid page requests settle on the last requested page");
            Require(pages.BeforeShowCount>=3 && pages.BeforeLeaveCount>=2,"Macaca lifecycle callbacks were received");
            var report=new ReviewReport{date=DateTimeOffset.Now.ToString("o"),unityVersion=Application.unityVersion,
                passed=true,checks=checks.ToArray(),captures=captures.ToArray(),loopTotal=forum.TotalCount,
                loopCreated=forum.CreatedCellCount,loopRealized=forum.RealizedCellCount,loopReused=forum.ReuseCount,
                macacaTransitions=pages.CompletedTransitions,macacaRecoveries=pages.RecoveredTransitions};
            File.WriteAllText(Path.Combine(output,"review-results.json"),JsonUtility.ToJson(report,true));
            Debug.Log("NEON_TOOL_REVIEW_PASSED "+checks.Count+" checks; "+captures.Count+" captures.");
            Application.Quit(0);
        }

        private IEnumerator Capture(string output,string name,int width,int height)
        {
            Screen.SetResolution(width,height,FullScreenMode.Windowed);
            yield return null;yield return null;yield return new WaitForEndOfFrame();
            var image=ScreenCapture.CaptureScreenshotAsTexture();
            Require(image.width==width && image.height==height,"Actual screenshot resolution matches "+width+"x"+height);
            File.WriteAllBytes(Path.Combine(output,name+".png"),image.EncodeToPNG());
            body.ForceMeshUpdate();
            var record=new CaptureRecord{file=name+".png",width=image.width,height=image.height,
                textCharacters=CurrentText.Length,visibleCharacters=shownCount,
                lines=body.textInfo.lineCount,overflow=body.isTextOverflowing};
            captures.Add(record);Destroy(image);
            if(pages.CurrentPageIndex==0 && !writer.IsWriting) {
                Require(!record.overflow,"Full real text fits "+width+"x"+height+" without shrinking");
                Require(!body.enableAutoSizing,"TMP font size remains fixed");
            }
        }

        private IEnumerator RecordDemo()
        {
            var output=Environment.GetEnvironmentVariable("NEON_TOOL_EVIDENCE") ?? Path.Combine(Application.dataPath,"../Work/UGUIToolTrial20261026/demo-frames");
            Directory.CreateDirectory(output);
            yield return SettlePages();ShowSample(0);
            var start=Time.realtimeSinceStartup;var frame=0;var phase=0;
            while(frame<180) {
                var elapsed=Time.realtimeSinceStartup-start;
                if(elapsed>=3.4f && phase==0){Advance();phase=1;}
                if(elapsed>=4.5f && phase==1){pages.ShowForum();phase=2;}
                if(elapsed>=6.1f && phase==2){forum.ScrollToEnd();phase=3;}
                if(elapsed>=7.4f && phase==3){pages.ShowDialogue();phase=4;}
                yield return new WaitForEndOfFrame();
                var full=ScreenCapture.CaptureScreenshotAsTexture();
                // Encode screenshot pixels directly; a RenderTexture blit in Linear color space
                // would add a second gamma conversion and wash out the actual game colors.
                File.WriteAllBytes(Path.Combine(output,frame.ToString("D4")+".jpg"),full.EncodeToJPG(88));Destroy(full);
                frame++;
                var target=start+frame/20f;
                while(Time.realtimeSinceStartup<target)yield return null;
            }
            File.WriteAllText(Path.Combine(output,"recording.json"),"{\"frames\":180,\"fps\":20,\"width\":1920,\"height\":1080,\"source\":\"actual Unity player ScreenCapture, direct pixel encoding\"}");
            Application.Quit(0);
        }
    }
}

