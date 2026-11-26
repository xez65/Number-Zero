#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NeonTeahouse.Content;
using NeonTeahouse.Flow;
using NeonTeahouse.Save;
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
    [Ignore("Retired pre-Scheme-B ImportedPageArt/legacy-teaPanel/warm-only-palette suite; replaced by FormalUtilityPagesPlayModeTests, FormalServiceIntegrationTests, FormalBackroomPagesPlayModeTests, FormalArchivePagesPlayModeTests, FormalFinalUiPlayModeTests, and FourDayVisualAcceptanceTests.")]
    public sealed class ImportedPageIntegrationTests
    {
        private Day1Bootstrap boot;
        private string evidence;
        private Day1View View => boot.View;
        private Day1Snapshot State => boot.Flow.Snapshot;

        [UnityTest, Timeout(600000)]
        public IEnumerator AllPagesUseRealCampaignControlsAndPersistTheFourDays()
        {
            Assert.That(SystemInfo.graphicsDeviceType, Is.Not.EqualTo(UnityEngine.Rendering.GraphicsDeviceType.Null));
            evidence = Environment.GetEnvironmentVariable("DAY1_EVIDENCE_DIR");
            Assert.That(Path.IsPathRooted(evidence ?? ""), Is.True);
            Directory.CreateDirectory(evidence);
            var saveDirectory = Day1SaveSlots.ResolveDirectory(Application.persistentDataPath, Environment.GetCommandLineArgs());
            Assert.That(Path.GetFullPath(saveDirectory).StartsWith(Path.GetFullPath(evidence), StringComparison.OrdinalIgnoreCase), Is.True);
            yield return SceneManager.LoadSceneAsync("Assets/NeonTeahouse/Scenes/Day1VerticalSlice.unity");
            yield return null;
            boot = Object.FindAnyObjectByType<Day1Bootstrap>();
            Assert.That(View.ImportedPageArt, Is.Not.Null);
            Assert.That(View.ImportedPageArt.entries.All(x => x.sprite != null), Is.True);
            yield return Shot("01-menu");
            Press(View.MenuSettingsButton);
            yield return null;
            View.VolumeSlider.value = .35f;
            View.AutoSaveToggle.isOn = false;
            Assert.That(boot.AmbienceSource.volume, Is.EqualTo(.35f).Within(.001));
            yield return null;
            Press(Find("PresenterMode:StaticOnly"));
            Assert.That(boot.AppliedPresenterMode, Is.EqualTo(PresenterMode.StaticOnly));
            yield return null;
            Press(Find("PresenterMode:CubismPrimary"));
            Assert.That(boot.AppliedPresenterMode, Is.EqualTo(PresenterMode.CubismPrimary));
            yield return Shot("02-settings");
            Press(View.SettingsCloseButton);
            yield return null;
            Press(View.MenuCabinetButton);
            yield return Shot("03-cabinet-empty");
            Press(View.CabinetBackButton);
            yield return null;
            Press(View.MenuStoryButton);
            yield return Shot("04-recap-initial");
            Press(View.StoryBackButton);
            yield return null;
            Press(View.NewGameButton);
            for (var day = 1; day <= 4; day++)
            {
                Assert.That(State.Day, Is.EqualTo(day));
                yield return Read();
                yield return Shot("day" + day + "-05-operating");
                Press(View.ObserveButton); yield return Read();
                Press(View.ConversationButton); yield return Read();
                Press(View.BrewButton); yield return Read();
                Assert.That(State.Phase, Is.EqualTo(Day1Phase.Brewing));
                yield return null;
                var ideal = boot.Content.teaProfile.ideal;
                Press(Find("Base:" + ideal.@base));
                Press(Find("Addon:" + ideal.addon));
                View.TeaTemperatureSlider.value = ideal.temperature[0];
                View.TeaSteepSlider.value = ideal.steep[0];
                Assert.That(State.Brewed, Is.False, "Selection must not serve tea.");
                yield return Shot("day" + day + "-06-brewing");
                Press(Find("BrewConfirm"));
                yield return Shot("day" + day + "-07-confirmation");
                Press(Find("CancelButton"));
                Assert.That(State.Brewed, Is.False, "Cancelling confirmation must preserve the unserved state.");
                yield return null;
                Press(Find("BrewConfirm"));
                yield return null;
                Press(Find("ConfirmButton"));
                Assert.That(State.Grade, Is.EqualTo("A"));
                yield return Shot("day" + day + "-08-feedback");
                Press(Find("DetailsButton"));
                yield return Shot("day" + day + "-09-feedback-details");
                Press(Find("ContinueButton")); yield return Read();
                Assert.That(State.Phase, Is.EqualTo(Day1Phase.DayComplete));
                Press(View.AdvanceButton); yield return Read();
                Assert.That(State.Phase, Is.EqualTo(Day1Phase.Backroom));
                Assert.That(View.BackroomHubVisible, Is.True);
                Assert.That(EventSystem.current.currentSelectedGameObject, Is.EqualTo(View.BackroomJournalButton.gameObject));
                Assert.That(View.BackroomNextButton.interactable, Is.False);
                yield return Shot("day" + day + "-10a-backroom");
                if (day == 1)
                {
                    Press(Find("phoneEntry")); yield return Shot("backroom-phone-home");
                    Assert.That(View.BackroomPhoneOpen, Is.True);
                    Press(Find("phoneMessages")); yield return Shot("backroom-phone-records");
                    Press(Find("PhoneRecord:0")); yield return Shot("backroom-phone-detail");
                    Press(Find("phoneBack")); yield return null;
                    Press(Find("phoneHome")); yield return null;
                    Press(Find("phoneNotes")); yield return Shot("backroom-phone-notes-empty");
                    Press(Find("phoneClose")); yield return null;
                    Assert.That(View.BackroomPhoneOpen, Is.False);
                    Press(Find("backlog")); yield return Shot("backroom-recap");
                    Assert.That(View.StoryBackButton.GetComponentInChildren<Text>().text, Is.EqualTo("返回后室"));
                    Press(View.StoryBackButton); yield return null;
                    Assert.That(View.BackroomHubVisible, Is.True);
                    Press(Find("settings")); yield return Shot("backroom-settings");
                    Press(View.SettingsCloseButton); yield return null;
                    Press(Find("back")); yield return Shot("backroom-return-teahouse");
                    Assert.That(EventSystem.current.currentSelectedGameObject, Is.EqualTo(Find("NightTeahouseReturn").gameObject));
                    Press(Find("NightTeahouseReturn")); yield return null;
                }
                yield return CheckStreetForum(day);
                Press(Find("cabinet")); yield return Shot("day" + day + "-10b-backroom-cabinet");
                Press(View.CabinetBackButton); yield return null;
                Assert.That(View.BackroomHubVisible, Is.True);
                Press(View.BackroomJournalButton); yield return null;
                Assert.That(View.BackroomPanel.activeInHierarchy, Is.True);
                View.JournalInput.text = new[] {
                    "素世认出了旧纸上的针脚。茶柜空着，杯子却像一直在等谁。今晚先把看见的事记下来。",
                    "乐奈带来的路线有些熟悉。我记得她走在身边的声音，还不能把所有片段接起来。",
                    "灯说起那些不容易面对的事。想起来会痛，忘掉也没有让一切消失。",
                    "祥子来过了。天快亮了，我要决定怎样带着这些记忆继续走。"
                }[day - 1];
                if (day == 1)
                {
                    var draft = View.JournalInput.text;
                    Press(Find("ReturnToBackroom")); yield return null;
                    Press(View.BackroomJournalButton); yield return null;
                    Assert.That(View.JournalInput.text, Is.EqualTo(draft), "Returning to the room must preserve the draft.");
                }
                yield return Shot("day" + day + "-10-journal");
                Press(View.BackroomCabinetButton);
                yield return Shot("day" + day + "-11-cabinet-unlocked");
                Press(View.CabinetBackButton);
                yield return null;
                Press(View.SaveJournalButton); yield return Read();
                Assert.That(State.JournalSaved, Is.True);
                yield return Shot("day" + day + "-12-journal-saved");
                Assert.That(View.BackroomHubVisible, Is.True);
                Press(View.BackroomNextButton);
            }
            yield return Read();
            Assert.That(State.epilogueCompleted, Is.True);
            Assert.That(State.endingChoice, Is.EqualTo(CampaignFinale.ResolveEnding(State)));
            Assert.That(State.Phase, Is.EqualTo(Day1Phase.CampaignComplete));
            yield return Shot("13-complete");
            Press(View.TopSaveButton);
            Assert.That(Directory.GetFiles(saveDirectory, "*.json").Length, Is.GreaterThan(0));
            Press(View.TopMenuButton);
            yield return null;
            Press(View.MenuStoryButton);
            yield return Shot("14-recap-read-only");
            Assert.That(View.NoticeVisible, Is.False, "Old save notifications must not cover the transcript.");
            Assert.That(View.StoryRowRoot.GetComponent<ScrollRect>().enabled, Is.True);
            var read = State.readNarrativeNodes.Count;
            Press(View.StoryBackButton);
            yield return null;
            Press(View.ContinueButton);
            Assert.That(State.Phase, Is.EqualTo(Day1Phase.CampaignComplete));
            Assert.That(State.readNarrativeNodes.Count, Is.EqualTo(read));
            File.WriteAllText(Path.Combine(evidence, "campaign-result.json"), "{\"days\":4,\"grade\":\"A\",\"readNodes\":" + read + ",\"complete\":true}");
        }

        private IEnumerator CheckStreetForum(int day)
        {
            if (day <= 2 && State.Settings.AutoSave)
            {
                Press(Find("settings")); yield return null;
                View.AutoSaveToggle.isOn = false; yield return null;
                Press(View.SettingsCloseButton); yield return null;
            }
            var baseline = State;
            var before = JsonUtility.ToJson(State);
            var source = StreetForumContent.Parse(View.ImportedPageArt.streetForum.text);
            var expected = source.VisibleThreads(day);
            Press(Find("phoneEntry")); yield return null;
            Press(Find("phoneHome")); yield return null;
            Press(Find("phoneForum")); yield return null;
            Assert.That(View.GetComponentsInChildren<Button>().Count(x => x.name.StartsWith("PhoneRecord:")), Is.EqualTo(day * 4));
            yield return Shot("forum-day" + day + "-list");
            var scroll = View.GetComponentsInChildren<ScrollRect>().Single(x => x.name == "PhoneRecordViewport");
            for (var i = 0; i < expected.Length; i++)
            {
                var thread = expected[i];
                var button = Find("PhoneRecord:" + i);
                var rect = button.GetComponent<RectTransform>();
                var range = scroll.content.rect.height - scroll.viewport.rect.height;
                scroll.StopMovement();
                scroll.verticalNormalizedPosition = range <= 0 ? 1 : 1 - Mathf.Clamp01((-rect.anchoredPosition.y - 80) / range);
                yield return null;
                var listPosition = scroll.verticalNormalizedPosition;
                Assert.That(button.GetComponentInChildren<Text>().preferredHeight, Is.LessThanOrEqualTo(button.GetComponentInChildren<Text>().rectTransform.rect.height));
                Press(button); yield return null;
                var texts = View.GetComponentsInChildren<Text>();
                Assert.That(texts.Single(x => x.name == "ForumThreadTitle").text, Is.EqualTo(thread.title));
                StringAssert.Contains(thread.source, texts.Single(x => x.name == "ForumThreadMeta").text);
                Assert.That(texts.Count(x => x.name.StartsWith("ForumReplyBody:")), Is.EqualTo(thread.replies.Length));
                var own = State.forumReplies.Where(x => x.threadId == thread.id && x.day <= day).ToArray();
                Assert.That(texts.Count(x => x.name.StartsWith("ForumPlayerReplyBody:")), Is.EqualTo(own.Length));
                foreach (var reply in own)
                {
                    var ownText = texts.Single(x => x.name == "ForumPlayerReplyBody:" + reply.id);
                    Assert.That(ownText.text, Is.EqualTo(reply.body));
                    Assert.That(ownText.supportRichText, Is.False);
                    var following = thread.replies.FirstOrDefault(x => x.day > reply.day);
                    if (following != null)
                        Assert.That(ownText.transform.GetSiblingIndex(), Is.LessThan(texts.Single(x => x.name == "ForumReplyBody:" + following.id).transform.GetSiblingIndex()));
                }
                foreach (var reply in thread.replies)
                    Assert.That(texts.Single(x => x.name == "ForumReplyBody:" + reply.id).text, Is.EqualTo(reply.body));
                foreach (var future in source.threads.SelectMany(x => x.replies).Where(x => x.day > day))
                    Assert.That(texts.Any(x => x.name == "ForumReplyBody:" + future.id), Is.False);
                Assert.That(scroll.verticalNormalizedPosition, Is.EqualTo(1).Within(.001));
                if (thread.day == day) yield return Shot("forum-day" + day + "-" + thread.id);
                scroll.OnScroll(new PointerEventData(EventSystem.current) { scrollDelta = new Vector2(0, -5) });
                yield return null;
                Assert.That(scroll.content.anchoredPosition.y, Is.GreaterThan(0), "Forum text must scroll.");
                scroll.verticalNormalizedPosition = 0; yield return null;
                if (i == 0 || thread.id == "gate-shift") yield return Shot("forum-day" + day + "-" + thread.id + "-replies");
                if (thread.id == "gate-shift" && day <= 2)
                {
                    yield return PostPlayerReply(day, i);
                    scroll = View.GetComponentsInChildren<ScrollRect>().Single(x => x.name == "PhoneRecordViewport");
                }
                Press(Find("phoneBack")); yield return null;
                if (day != 1 || thread.id != "gate-shift")
                    Assert.That(scroll.verticalNormalizedPosition, Is.EqualTo(listPosition).Within(.01), "Back must restore the list position.");
            }
            Press(Find("phoneHome")); yield return null;
            Press(Find("phoneMessages")); yield return null;
            Assert.That(Find("PhoneRecord:0"), Is.Not.Null);
            Press(Find("phoneHome")); yield return null;
            Press(Find("phoneNotes")); yield return null;
            Assert.That(View.GetComponentsInChildren<Text>(true).Any(x => x.name == "PhoneEmptyState" || x.name == "ForumEmptyState") ||
                View.GetComponentsInChildren<Button>(true).Any(x => x.name.StartsWith("PhoneRecord:")), Is.True);
            Press(Find("phoneClose")); yield return null;
            Assert.That(View.BackroomPhoneOpen, Is.False);
            var after = State;
            after.forumReplies = baseline.forumReplies;
            Assert.That(JsonUtility.ToJson(after), Is.EqualTo(before), "Reading and replying must preserve all story choices, tea results and journal fields.");
        }

        private IEnumerator PostPlayerReply(int day, int index)
        {
            Press(Find("ForumCompose")); yield return null;
            var input = View.GetComponentsInChildren<InputField>().Single(x => x.name == "ForumReplyInput");
            Assert.That(input.characterLimit, Is.EqualTo(300));
            Assert.That(Find("ForumReplySend").interactable, Is.False);
            input.text = "  \n  ";
            Assert.That(Find("ForumReplySend").interactable, Is.False);
            var body = "第" + day + "夜：愿你今晚能回家。\n茶舍的灯还亮着。";
            input.text = body;
            Assert.That(input.lineType, Is.EqualTo(InputField.LineType.MultiLineNewline));
            yield return Shot("reply-day" + day + "-draft");
            Press(Find("ForumReplyCancel")); yield return null;
            Press(Find("phoneBack")); yield return null;
            var scroll = View.GetComponentsInChildren<ScrollRect>().Single(x => x.name == "PhoneRecordViewport");
            var target = Find("PhoneRecord:" + index).GetComponent<RectTransform>();
            var range = scroll.content.rect.height - scroll.viewport.rect.height;
            scroll.verticalNormalizedPosition = 1 - Mathf.Clamp01((-target.anchoredPosition.y - 80) / range); yield return null;
            Press(Find("PhoneRecord:" + index)); yield return null;
            Press(Find("ForumCompose")); yield return null;
            input = View.GetComponentsInChildren<InputField>().Single(x => x.name == "ForumReplyInput");
            Assert.That(input.text, Is.EqualTo(body), "Draft must survive leaving the thread.");
            var count = State.forumReplies.Count;
            Press(Find("ForumReplySend")); yield return null;
            Assert.That(State.forumReplies.Count, Is.EqualTo(count + 1));
            Assert.That(State.Settings.AutoSave, Is.False, "Explicit send saves even while autosave is off.");
            var sent = State.forumReplies.Last();
            Assert.That(sent.body, Is.EqualTo(body));
            Assert.That(View.GetComponentsInChildren<Text>().Single(x => x.name == "ForumPlayerReplyBody:" + sent.id).text, Is.EqualTo(body));
            yield return Shot("reply-day" + day + "-sent");
            // Reopening the editor proves the sent draft was cleared; a duplicate is refused visibly.
            Press(Find("ForumCompose")); yield return null;
            input = View.GetComponentsInChildren<InputField>().Single(x => x.name == "ForumReplyInput");
            Assert.That(input.text, Is.Empty);
            input.text = body;
            Press(Find("ForumReplySend")); yield return null;
            Assert.That(State.forumReplies.Count, Is.EqualTo(count + 1));
            Assert.That(input.text, Is.EqualTo(body));
            StringAssert.Contains("重复", View.GetComponentsInChildren<Text>().Single(x => x.name == "ForumReplyStatus").text);
            yield return Shot("reply-day" + day + "-duplicate");
            input.text = "";
            Press(Find("ForumReplyCancel")); yield return null;
            if (day != 1) yield break;
            var stateBeforeReload = JsonUtility.ToJson(State);
            yield return SceneManager.LoadSceneAsync("Assets/NeonTeahouse/Scenes/Day1VerticalSlice.unity");
            yield return null;
            boot = Object.FindAnyObjectByType<Day1Bootstrap>();
            Press(View.ContinueButton); yield return null;
            Assert.That(JsonUtility.ToJson(State), Is.EqualTo(stateBeforeReload), "A real scene reboot must load the explicitly saved reply and the same story state.");
            Press(Find("phoneEntry")); yield return null;
            Press(Find("phoneForum")); yield return null;
            Press(Find("PhoneRecord:" + index)); yield return null;
            Assert.That(View.GetComponentsInChildren<Text>().Single(x => x.name == "ForumPlayerReplyBody:" + sent.id).text, Is.EqualTo(body));
            scroll = View.GetComponentsInChildren<ScrollRect>().Single(x => x.name == "PhoneRecordViewport");
            scroll.verticalNormalizedPosition = 0;
            yield return Shot("reply-day1-after-reboot");
        }

        private IEnumerator Read()
        {
            var safety = 0;
            while (State.Phase == Day1Phase.Narrative)
            {
                Assert.That(++safety, Is.LessThan(1500));
                yield return null;
                var node = NarrativeSequencePlayer.Current(boot.Content, State);
                if (node.kind == "choice") View.ChoiceButtons[0].onClick.Invoke();
                else if (boot.Cinematics != null && boot.Cinematics.IsBlocking)
                    Press(Find(boot.Cinematics.IsPlayingVideo ? "CinematicSkip" : "CinematicContinue"));
                else View.AdvanceButton.onClick.Invoke();
            }
            yield return null; // Activated controls receive their graphic depth on the next frame.
        }

        private Button Find(string name) => View.GetComponentsInChildren<Button>(true).Single(x => x.name == name);

        private static void Press(Button button)
        {
            Assert.That(button, Is.Not.Null);
            Assert.That(button.gameObject.activeInHierarchy && button.IsInteractable(), Is.True, button.name);
            Canvas.ForceUpdateCanvases();
            var center = button.GetComponent<RectTransform>().TransformPoint(button.GetComponent<RectTransform>().rect.center);
            var data = new PointerEventData(EventSystem.current) { position = RectTransformUtility.WorldToScreenPoint(null, center) };
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(data, hits);
            Assert.That(hits.Count, Is.GreaterThan(0), button.name + " receives no pointer raycast");
            Assert.That(hits[0].gameObject == button.gameObject || hits[0].gameObject.transform.IsChildOf(button.transform),
                Is.True, button.name + " is covered by " + hits[0].gameObject.name);
            button.onClick.Invoke();
        }

        private IEnumerator Shot(string name)
        {
            yield return null;
            View.ApplyImportedPageArt();
            AssertProductionCopy(name);
            var camera = Camera.main;
            var canvas = View.GetComponentInParent<Canvas>();
            var previousMode = canvas.renderMode;
            var previousCamera = canvas.worldCamera;
            var previousDistance = canvas.planeDistance;
            var previousTarget = camera.targetTexture;
            var previousActive = RenderTexture.active;
            var target = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32);
            var texture = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
            try
            {
                canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = camera; canvas.planeDistance = 5;
                using (Day1CaptureFidelity.Pin(canvas))
                {
                    camera.targetTexture = target; Canvas.ForceUpdateCanvases(); camera.Render();
                    RenderTexture.active = target;
                    texture.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0); texture.Apply();
                    File.WriteAllBytes(Path.Combine(evidence, name + ".png"), texture.EncodeToPNG());
                }
            }
            finally
            {
                camera.targetTexture = previousTarget; RenderTexture.active = previousActive;
                canvas.renderMode = previousMode; canvas.worldCamera = previousCamera; canvas.planeDistance = previousDistance;
                target.Release(); Object.Destroy(target); Object.Destroy(texture);
            }
        }

        private void AssertProductionCopy(string page)
        {
            var removed = new[] { "PlaceholderNotice", "TipActionLabel", "TipHiddenLabel", "TipStatusNote",
                "StatusText", "DialogueProgress", "AnchorBoundary", "FeedbackMemory",
                "MenuStoryCardHint", "MenuCabinetCardHint", "MenuSettingsCardHint", "AutoSaveHint", "TipsHint" };
            foreach (var node in View.GetComponentsInChildren<Transform>(true).Where(x => removed.Contains(x.name)))
                Assert.That(node.gameObject.activeInHierarchy, Is.False, page + ": removed label returned: " + node.name);
            var visible = View.GetComponentsInChildren<Text>().Where(x => x.enabled && x.color.a > 0 && !string.IsNullOrEmpty(x.text)).ToArray();
            foreach (var text in visible)
            {
                Assert.That(text.color.g > text.color.r + .02f && text.color.b > text.color.r + .02f,
                    Is.False, page + ": cyan/blue copy: " + text.name + " / " + text.text);
                foreach (var legacy in new[] { "Live2D 模型", "虚构边界：", "G8 未实现", "离线演示", "示例文案", "茶已经送到。继续听她的回应。" })
                    Assert.That(text.text, Does.Not.Contain(legacy), page + ": " + text.name);
            }
            File.WriteAllLines(Path.Combine(evidence, page + "-copy.txt"), visible.Select(x =>
                x.name + " | " + x.fontSize + " | " + ColorUtility.ToHtmlStringRGBA(x.color) + " | " + x.text.Replace("\n", " / ")));
        }

        [UnityTearDown] public IEnumerator Cleanup()
        {
            if (boot != null)
            {
                var scene = boot.gameObject.scene;
                SceneManager.SetActiveScene(SceneManager.CreateScene("ImportedPageCleanup"));
                yield return SceneManager.UnloadSceneAsync(scene);
            }
            boot = null;
        }
    }
}
#endif
