#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NeonTeahouse.Content;
using NeonTeahouse.Flow;
using NeonTeahouse.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace NeonTeahouse.Tests
{
    public sealed class DialogueTypographyReviewTests
    {
        private Day1Bootstrap boot;
        private CharacterStagePresenter stage;
        private string evidence;
        private bool baseline;
        private readonly List<Measurement> measurements = new List<Measurement>();
        [Serializable] private sealed class Measurement {
            public string file, nodeId, speaker, text, font; public int width, height, characters, fontSize, generatedLines, visibleCharacters;
            public float fontScale, lineSpacing, preferredHeight, availableHeight; public bool bestFit, allCharactersVisible;
        }
        [Serializable] private sealed class Report { public Measurement[] captures; public bool functionalChecks, baseline; }

        [UnityTest, Timeout(360000)]
        public IEnumerator RealDialogueLongTextChoicesAndTargetViewports()
        {
            evidence = Environment.GetEnvironmentVariable("DAY1_EVIDENCE_DIR");
            baseline = Environment.GetEnvironmentVariable("NEON_TYPOGRAPHY_BASELINE") == "1";
            Directory.CreateDirectory(evidence);
            yield return SceneManager.LoadSceneAsync("Assets/NeonTeahouse/Scenes/Day1VerticalSlice.unity"); yield return null;
            boot = Object.FindAnyObjectByType<Day1Bootstrap>();
            stage = Object.FindAnyObjectByType<CharacterStagePresenter>();
            boot.View.NewGameButton.onClick.Invoke(); yield return null;
            yield return Read();
            while (boot.View.ScreenTransitionBlocked) yield return null;
            boot.View.ObserveButton.onClick.Invoke(); yield return Read();
            while (boot.View.ScreenTransitionBlocked) yield return null;
            boot.View.ConversationButton.onClick.Invoke(); yield return null;
            while (boot.View.ScreenTransitionBlocked) yield return null;
            if (boot.View.ChoiceButtons.Any(x => x.gameObject.activeInHierarchy && x.IsInteractable()))
                boot.View.ChoiceButtons[0].onClick.Invoke();
            yield return null;
            var safety = 0;
            while (boot.Flow.Snapshot.narrativeCursor?.nodeId != "day1.conversation.abef2c4abfac.1") {
                Assert.That(++safety, Is.LessThan(300));
                if (!boot.View.ScreenTransitionBlocked)
                {
                    var activeChoice = boot.View.ChoiceButtons.FirstOrDefault(x => x.gameObject.activeInHierarchy && x.IsInteractable());
                    if (activeChoice != null) activeChoice.onClick.Invoke();
                    else Advance();
                }
                yield return null;
            }
            var targetNode = NarrativeSequencePlayer.Current(boot.Content, boot.Flow.Snapshot);
            var revealGuard = 0;
            while (targetNode != null && boot.View.DialogueText.text != NarrativePresentation.Body(targetNode.speaker, targetNode.text) && ++revealGuard < 40)
            {
                if (!boot.View.ScreenTransitionBlocked) Advance();
                yield return null;
            }
            while (boot.View.ScreenTransitionBlocked) yield return null;
            var original = boot.Flow.Snapshot;
            Assert.That(boot.View.CurrentDialogueLine.speaker, Is.EqualTo("长崎素世"));
            yield return Capture("dialogue-1920", 1920, 1080, original, boot.Content);
            if (baseline) { WriteReport(false); yield break; }

            var isFormalDialogue = boot.View.FormalServiceActive || boot.View.FormalNarrativeActive;
            Assert.That(boot.View.DialogueText.text, Is.EqualTo(boot.View.CurrentDialogueLine.text), "Speaker and body must be separate.");
            Assert.That(boot.View.DialogueText.fontSize, Is.EqualTo(isFormalDialogue ? 12 : 36));
            Assert.That(boot.View.AdvanceButton.IsInteractable(), Is.True);
            Assert.That(boot.View.ObserveButton.IsInteractable(), Is.False);
            Assert.That(boot.View.ConversationButton.IsInteractable(), Is.False);
            Assert.That(boot.View.BrewButton.IsInteractable(), Is.False);
            if (!isFormalDialogue)
            {
                Assert.That(boot.View.AdvanceButton.spriteState.highlightedSprite, Is.Not.Null);
                Assert.That(boot.View.AdvanceButton.spriteState.disabledSprite, Is.Not.Null);
            }

            yield return Capture("dialogue-1280",1280,720,original,boot.Content);
            yield return Capture("dialogue-1280x800",1280,800,original,boot.Content);
            EventSystem.current.SetSelectedGameObject(boot.View.AdvanceButton.gameObject);
            yield return Capture("dialogue-focus",1920,1080,original,boot.Content);
            var before = boot.Flow.Snapshot.narrativeCursor.nodeId;
            while (boot.View.ScreenTransitionBlocked) yield return null;
            Press(boot.View.TopMenuButton); yield return null;
            boot.View.AdvanceButton.onClick.Invoke();
            Assert.That(boot.Flow.Snapshot.narrativeCursor.nodeId, Is.EqualTo(before), "Menu must protect the underlying dialogue.");
            while (boot.View.ScreenTransitionBlocked) yield return null;
            boot.View.ContinueButton.onClick.Invoke(); yield return null;
            while (boot.View.ScreenTransitionBlocked) yield return null;
            var advanceGuard = 0;
            while (boot.Flow.Snapshot.narrativeCursor?.nodeId == before && ++advanceGuard < 10)
            {
                if (!boot.View.ScreenTransitionBlocked && boot.View.AdvanceButton.gameObject.activeInHierarchy && boot.View.AdvanceButton.IsInteractable())
                    Press(boot.View.AdvanceButton);
                yield return null;
            }
            Assert.That(boot.Flow.Snapshot.narrativeCursor.nodeId, Is.Not.EqualTo(before));

            var narrative = boot.Content.narrative;
            foreach (var item in new[] { new[]{"day3.opening","day3.opening.b4eb3f52ce5e.1","longest-speaker"},
                new[]{"day4.post-tea","day4.post-tea.7605480916af.1","longest-line"},
                new[]{"day1.conversation","day1.conversation.choice-3","choice"} })
            {
                var day = int.Parse(item[0].Substring(3,1));
                var content = Day1ContentLoader.Load(File.ReadAllText("Assets/NeonTeahouse/Data/day"+day+".json"),DayContentShape.ForDay(day));
                narrative.Attach(content,day);
                var state = new Day1Snapshot
                {
                    campaignId = original.campaignId,
                    day = day,
                    phase = Day1Phase.Narrative,
                    grade = "A",
                    narrativeCursor = new NarrativeCursor { sequenceId = item[0], nodeId = item[1] },
                    settings = new Day1Settings { presenterMode = PresenterMode.CubismPrimary }
                };
                boot.View.Render(state,content); stage.Refresh(state,content,boot.View,null,true);
                yield return new WaitForSeconds(.2f);
                yield return Capture(item[2]+"-1920",1920,1080,state,content);
                yield return Capture(item[2]+"-1280",1280,720,state,content);
                if (item[2]=="choice") {
                    Assert.That(boot.View.AdvanceButton.gameObject.activeInHierarchy, Is.False);
                    Assert.That(boot.View.ChoiceButtons.Count(x=>x.gameObject.activeInHierarchy&&x.IsInteractable()),Is.EqualTo(2));
                }
            }
            Assert.That(measurements.All(x=>x.allCharactersVisible),Is.True,"Full text must fit without automatic shrinking.");
            WriteReport(true);
        }

        private IEnumerator Read()
        {
            var count=0;
            while(boot.Flow.Snapshot.Phase==Day1Phase.Narrative) {
                Assert.That(++count,Is.LessThan(1500)); yield return null;
                if(boot.View.ScreenTransitionBlocked) continue;
                var n=NarrativeSequencePlayer.Current(boot.Content,boot.Flow.Snapshot);
                if(n.kind=="choice") boot.View.ChoiceButtons[0].onClick.Invoke(); else Advance();
            }
            while(boot.View.ScreenTransitionBlocked) yield return null;
            yield return null;
        }
        private void Advance() {
            if(boot.Cinematics != null && boot.Cinematics.IsBlocking) {
                var name=boot.Cinematics.IsPlayingVideo?"CinematicSkip":"CinematicContinue";
                boot.View.GetComponentsInChildren<Button>(true).Single(x=>x.name==name).onClick.Invoke();
            } else if(boot.View.AdvanceButton.gameObject.activeInHierarchy && boot.View.AdvanceButton.interactable)
                boot.View.AdvanceButton.onClick.Invoke();
        }
        private static void Press(Button button) {
            Canvas.ForceUpdateCanvases(); var rect=button.GetComponent<RectTransform>();
            var point=RectTransformUtility.WorldToScreenPoint(null,rect.TransformPoint(rect.rect.center));
            var hits=new List<RaycastResult>();
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current){position=point},hits);
            Assert.That(hits.Count,Is.GreaterThan(0),button.name);
            Assert.That(hits[0].gameObject==button.gameObject||hits[0].gameObject.transform.IsChildOf(button.transform),Is.True,button.name+" is covered");
            button.onClick.Invoke();
        }
        private IEnumerator Capture(string name,int width,int height,Day1Snapshot state,Day1Content content)
        {
            var camera=Camera.main; var canvas=boot.View.GetComponentInParent<Canvas>();
            var scaler=canvas.GetComponent<CanvasScaler>();var oldEnabled=scaler==null||scaler.enabled;var oldScale=canvas.scaleFactor;
            var pixelCanvas=canvas.GetComponent<NeonTeahouse.UI.Production.IntegerPixelCanvas>();
            var oldPixelEnabled=pixelCanvas!=null&&pixelCanvas.enabled;
            var oldMode=canvas.renderMode;var oldCamera=canvas.worldCamera;var oldDistance=canvas.planeDistance;
            var oldTarget=camera.targetTexture;var oldActive=RenderTexture.active;var oldAspect=camera.aspect;
            var target=new RenderTexture(width,height,24);var texture=new Texture2D(width,height,TextureFormat.RGB24,false);
            try {
                if(pixelCanvas!=null)pixelCanvas.enabled=false;
                camera.targetTexture=target;camera.aspect=(float)width/height;
                canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=5;
                if(scaler!=null)scaler.enabled=false;canvas.scaleFactor=Mathf.Min(width/1920f,height/1080f);
                foreach(var text in boot.View.GetComponentsInChildren<Text>(true))text.SetAllDirty();
                Canvas.ForceUpdateCanvases();stage.Refresh(state,content,boot.View,null);
                yield return null;yield return null;Canvas.ForceUpdateCanvases();camera.Render();
                RenderTexture.active=target;texture.ReadPixels(new Rect(0,0,width,height),0,0);texture.Apply();
                File.WriteAllBytes(Path.Combine(evidence,name+".png"),texture.EncodeToPNG());
                var node = NarrativeSequencePlayer.Current(content,state);
                var body = boot.View.FormalServiceActive && node?.kind == "choice" && boot.View.FormalServicePage?.choicePrompt != null
                    ? boot.View.FormalServicePage.choicePrompt
                    : boot.View.DialogueText;
                body.GetComponentInParent<NeonTeahouse.UI.Production.FormalScrollableText>()?.Refresh();
                Canvas.ForceUpdateCanvases();
                var generator = body.cachedTextGenerator;
                var scroll = body.GetComponentInParent<ScrollRect>();
                var available = scroll != null ? scroll.content.rect.height : body.rectTransform.rect.height;
                var fits = body.preferredHeight <= available + .5f;
                measurements.Add(new Measurement {file=name+".png",width=width,height=height,nodeId=state.narrativeCursor.nodeId,
                    speaker=NarrativeSequencePlayer.Current(content,state)?.speaker,text=body.text,font=body.font.name,
                    characters=body.text.Length,fontSize=body.fontSize,lineSpacing=body.lineSpacing,fontScale=canvas.scaleFactor,
                    generatedLines=generator.lineCount,visibleCharacters=generator.characterCountVisible,
                    preferredHeight=body.preferredHeight,availableHeight=available,bestFit=body.resizeTextForBestFit,
                    allCharactersVisible=fits});
            } finally {
                camera.targetTexture=oldTarget;camera.aspect=oldAspect;RenderTexture.active=oldActive;
                canvas.renderMode=oldMode;canvas.worldCamera=oldCamera;canvas.planeDistance=oldDistance;canvas.scaleFactor=oldScale;
                if(scaler!=null)scaler.enabled=oldEnabled;
                if(pixelCanvas!=null)pixelCanvas.enabled=oldPixelEnabled;
                foreach(var text in boot.View.GetComponentsInChildren<Text>(true))text.SetAllDirty();
                Canvas.ForceUpdateCanvases();target.Release();Object.Destroy(target);Object.Destroy(texture);
            }
        }
        private void WriteReport(bool functional) => File.WriteAllText(Path.Combine(evidence,"measurements.json"),JsonUtility.ToJson(new Report {captures=measurements.ToArray(),functionalChecks=functional,baseline=baseline},true));
        [UnityTearDown] public IEnumerator Cleanup() {
            if(boot!=null) {
                var scene=boot.gameObject.scene;SceneManager.SetActiveScene(SceneManager.CreateScene("TypographyCleanup"));yield return SceneManager.UnloadSceneAsync(scene);
            } boot=null;
        }
    }
}
#endif
