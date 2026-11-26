using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using NeonTeahouse.Content;
using NeonTeahouse.Flow;
using NeonTeahouse.Tea;
using NeonTeahouse.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace NeonTeahouse.Tests
{
    public sealed class Day1ViewTests
    {
        private GameObject canvasObject;
        private Day1View view;
        private Day1Content content;
        private readonly List<Object> tempObjects = new List<Object>();

        [SetUp]
        public void SetUp()
        {
            content = Day1ContentLoader.Load(
                TestFiles.Read("Assets/NeonTeahouse/Data/day1.json"));
            canvasObject = new GameObject(
                "Canvas",
                typeof(Canvas),
                typeof(CanvasScaler),
                typeof(GraphicRaycaster));
            canvasObject.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            view = Day1View.Create(canvasObject.transform);
            view.CloseMenu();
            PinDesignResolutionLayout();
            Canvas.ForceUpdateCanvases();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(canvasObject);
            foreach (var tempObject in tempObjects)
            {
                if (tempObject != null)
                {
                    Object.DestroyImmediate(tempObject);
                }
            }

            tempObjects.Clear();
        }

        [Test]
        public void Intro_ShowsDialogueAndHidesOtherPanels()
        {
            var snapshot = Day1Fixtures.CreateFlow().Snapshot;

            view.Render(snapshot, content);

            Assert.That(view.DialoguePanel.activeSelf, Is.True);
            Assert.That(view.ChoicesPanel.activeSelf, Is.False);
            Assert.That(view.TeaPanel.activeSelf, Is.False);
            Assert.That(view.FeedbackPanel.activeSelf, Is.False);
            Assert.That(view.BackroomPanel.activeSelf, Is.False);
            Assert.That(view.ActionPanel.activeSelf, Is.False);
            Assert.That(view.StatusText.text, Is.Empty, "Internal progression values must not leak into play.");
            Assert.That(view.StatusText.gameObject.activeSelf, Is.False);
        }

        [Test]
        public void Intro_RendersCanonicalPrologueThenIntroLines()
        {
            var expectedSpeakers = new[]
            {
                "旁白", "旁白", "旁白", "椎名立希",
                "旁白", "旁白", "长崎素世", "椎名立希", "长崎素世"
            };
            var flow = Day1Fixtures.CreateFlow();

            for (var index = 0; index < 9; index++)
            {
                view.Render(flow.Snapshot, content);
                StringAssert.StartsWith(
                    expectedSpeakers[index] + "\n",
                    view.DialogueText.text,
                    "opening line " + index + " must render the canonical speaker.");
                Assert.That(
                    flow.Dispatch(Day1Command.AdvanceOpening()).Accepted,
                    Is.True);
            }

            Assert.That(flow.Snapshot.Phase, Is.EqualTo(Day1Phase.Ready));
        }

        [Test]
        public void Ready_EnablesObservationAndConversation_DisablesBrewUntilPrerequisites()
        {
            var ready = Day1Fixtures.CreateReadyFlow().Snapshot;

            view.Render(ready, content);

            Assert.That(view.ActionPanel.activeSelf, Is.True);
            Assert.That(view.ObserveButton.interactable, Is.True);
            Assert.That(view.ConversationButton.interactable, Is.True);
            Assert.That(view.BrewButton.interactable, Is.False);

            var complete = CreateReadyWithPrerequisites();

            view.Render(complete, content);

            Assert.That(view.ObserveButton.interactable, Is.False);
            Assert.That(view.ConversationButton.interactable, Is.False);
            Assert.That(view.BrewButton.interactable, Is.True);
        }

        [Test]
        public void ConversationChoices_AppearOnlyAfterAllPreviewLines()
        {
            var preview = Day1Fixtures.CreateReadyFlow();
            Assert.That(
                preview.Dispatch(Day1Command.OpenConversation()).Accepted,
                Is.True);

            view.Render(preview.Snapshot, content);
            Assert.That(view.ChoicesPanel.activeSelf, Is.False);

            Day1Fixtures.AdvanceConversationPreview(preview);

            view.Render(preview.Snapshot, content);
            Assert.That(view.ChoicesPanel.activeSelf, Is.True);
            Assert.That(view.ChoiceButtons[0].gameObject.activeSelf, Is.True);
            Assert.That(
                view.ChoiceButtons[0].GetComponentInChildren<Text>().text,
                Is.Not.Null.And.Not.Empty);
            Assert.That(view.ChoiceButtons[2].gameObject.activeSelf, Is.False);
        }

        [Test]
        public void Feedback_DisplaysGradeTeaTemperatureSteepAndMemory()
        {
            var snapshot = Day1Fixtures.CreateFeedbackSnapshot();

            view.Render(snapshot, content);

            Assert.That(view.FeedbackPanel.activeSelf, Is.True);
            StringAssert.Contains("A", view.FeedbackGradeText.text);
            StringAssert.Contains("白茶", view.FeedbackTeaText.text);
            StringAssert.Contains("桂花", view.FeedbackTeaText.text);
            StringAssert.Contains("80", view.FeedbackDetailText.text);
            StringAssert.Contains("45", view.FeedbackDetailText.text);
            Assert.That(view.FeedbackMemoryText.gameObject.activeSelf, Is.False);
        }

        [Test]
        public void Backroom_EmptyJournalStillReports_AndBecomesReadOnlyAfterSave()
        {
            var backroom = CreateBackroomSnapshot();

            view.Render(backroom, content);

            Assert.That(view.BackroomPanel.activeSelf, Is.True);
            Assert.That(view.SaveJournalButton.interactable, Is.True);
            Assert.That(view.JournalInput.interactable, Is.True);

            var requested = false;
            Day1Command captured = null;
            view.CommandRequested += command =>
            {
                requested = true;
                captured = command;
            };
            view.JournalInput.text = "   ";
            view.SaveJournalButton.onClick.Invoke();

            // The 保存手账 button stays interactable, so this is the player-visible
            // invalid operation: it has to travel to the flow, which rejects it and
            // hands the message to the notice toast. Swallowing it here was the old
            // "nothing happens" defect the parity matrix lists as A6.
            Assert.That(requested, Is.True);
            Assert.That(captured.Type, Is.EqualTo(Day1CommandType.SaveJournal));
            Assert.That(
                string.IsNullOrWhiteSpace(captured.JournalText),
                Is.True,
                "the raw blank input must reach the flow untouched enough to be rejected");

            view.Render(Day1Fixtures.CreateCompleteDay().Snapshot, content);

            Assert.That(view.JournalInput.interactable, Is.False);
            Assert.That(view.SaveJournalButton.interactable, Is.False);
        }

        [Test]
        public void SetPlaceholderVisible_NeverExposesModelDiagnostics()
        {
            view.SetPlaceholderVisible(true);
            Assert.That(view.PlaceholderNotice.activeSelf, Is.False);

            view.SetPlaceholderVisible(false);
            Assert.That(view.PlaceholderNotice.activeSelf, Is.False);
        }

        [Test]
        public void RepeatedRendering_DoesNotCreateAdditionalChildren()
        {
            var snapshot = Day1Fixtures.CreateFeedbackSnapshot();

            view.Render(snapshot, content);
            var afterFirstRender = view.transform.childCount;
            view.Render(snapshot, content);
            view.Render(snapshot, content);

            Assert.That(view.transform.childCount, Is.EqualTo(afterFirstRender),
                "the Reconstruction tea workspace is created once and reused on later renders");
        }

        [Test]
        public void AdvanceButton_DispatchesContextualCommand()
        {
            Day1Command captured = null;
            view.CommandRequested += command => captured = command;

            var flow = Day1Fixtures.CreateReadyFlow();
            Assert.That(
                flow.Dispatch(Day1Command.OpenConversation()).Accepted,
                Is.True);
            view.Render(flow.Snapshot, content);
            view.AdvanceButton.onClick.Invoke();

            Assert.That(captured, Is.Not.Null);
            Assert.That(captured.Type, Is.EqualTo(Day1CommandType.AdvanceConversation));
        }

        [Test]
        public void SceneHeader_ShowsTitleSubtitleLocationClockAndDescription()
        {
            view.Render(Day1Fixtures.CreateFlow().Snapshot, content);

            Assert.That(view.SceneHeaderPanel.activeSelf, Is.True);
            var infoPanel = view.transform.Find("InfoPanel");
            Assert.That(infoPanel, Is.Not.Null);
            Assert.That(infoPanel.gameObject.activeSelf, Is.False);
            Assert.That(view.ContextPanel.transform.IsChildOf(infoPanel), Is.True);
            Assert.That(view.ContextPanel.activeInHierarchy, Is.False);
            Assert.That(view.SceneDescriptionText.transform.IsChildOf(infoPanel), Is.True);
            Assert.That(
                view.SceneTitleText.text,
                Is.EqualTo("第一夜 · 慈恩寺的异稿"));
            Assert.That(
                view.SceneSubtitleText.text,
                Is.EqualTo("同一座塔，可以被诚实地记成不同的样子。"));
            Assert.That(
                view.SceneMetaText.text,
                Is.EqualTo(
                    "终南山茶馆 / 大慈恩寺—大雁塔离线保全区  ·  OPEN 19:40"));
            StringAssert.Contains(
                "长崎素世从大慈恩寺的离线维护路而来",
                view.SceneDescriptionText.text);
        }

        [Test]
        public void NarrativeContext_StaysInsideClosedInfoWhileGameplayPanelsAreOpen()
        {
            var brewing = Day1Fixtures.CreateReadyFlow();
            Assert.That(brewing.Dispatch(Day1Command.Observe()).Accepted, Is.True);
            Assert.That(
                brewing.Dispatch(Day1Command.ReturnToReady()).Accepted, Is.True);
            Assert.That(
                brewing.Dispatch(Day1Command.OpenConversation()).Accepted, Is.True);
            Day1Fixtures.AdvanceConversationPreview(brewing);
            Assert.That(
                brewing.Dispatch(Day1Command.Choose("preserve_variants")).Accepted,
                Is.True);
            Assert.That(
                brewing.Dispatch(Day1Command.OpenBrewing()).Accepted, Is.True);

            view.Render(brewing.Snapshot, content);

            Assert.That(view.TeaPanel.activeSelf, Is.True);
            Assert.That(view.SceneHeaderPanel.activeInHierarchy, Is.True);
            var infoPanel = view.transform.Find("InfoPanel");
            Assert.That(infoPanel, Is.Not.Null);
            Assert.That(infoPanel.gameObject.activeSelf, Is.False);
            Assert.That(view.ContextPanel.transform.IsChildOf(infoPanel), Is.True);
            Assert.That(view.ContextPanel.activeInHierarchy, Is.False);

            view.Render(CreateBackroomSnapshot(), content);

            Assert.That(view.BackroomPanel.activeSelf, Is.True);
            Assert.That(view.SceneHeaderPanel.activeInHierarchy, Is.True);
            Assert.That(infoPanel.gameObject.activeSelf, Is.False);
            Assert.That(view.ContextPanel.activeInHierarchy, Is.False);
        }

        [Test]
        public void MoodText_FollowsWebStageIndex()
        {
            view.Render(Day1Fixtures.CreateFlow().Snapshot, content);
            Assert.That(
                view.MoodText.text,
                Is.EqualTo("她把数份异稿压在掌下，手指却在无意识地模仿不同人的书写姿势。"));

            var observed = Day1Fixtures.CreateReadyFlow();
            Assert.That(observed.Dispatch(Day1Command.Observe()).Accepted, Is.True);
            view.Render(observed.Snapshot, content);
            Assert.That(
                view.MoodText.text,
                Is.EqualTo("她允许几份互不相同的记载并排留在桌上。"));

            view.Render(Day1Fixtures.CreateFeedbackSnapshot(), content);
            Assert.That(
                view.MoodText.text,
                Is.EqualTo("她离开时说，明天会带一件只像自己的东西来。"));
        }

        [Test]
        public void ClueStrip_FlipsFromAnchorLeadInToObservedJudgement()
        {
            view.Render(Day1Fixtures.CreateReadyFlow().Snapshot, content);
            Assert.That(
                view.ClueText.text,
                Is.EqualTo(
                    "大慈恩寺、大雁塔与天宝年间登塔唱和"));

            var observed = Day1Fixtures.CreateReadyFlow();
            Assert.That(observed.Dispatch(Day1Command.Observe()).Accepted, Is.True);

            view.Render(observed.Snapshot, content);
            Assert.That(
                view.ClueText.text,
                Is.EqualTo(
                    "✦ 异稿对同一次登塔写下不同云色、风向与次序；差异本身不是伪造证据。" +
                    " 判断：修复裂口不等于抹平笔迹。诚实见证者也可能留下不同记忆。"));
        }

        [Test]
        public void HistoricalAnchorCard_ShowsTitleFactsAndBoundary()
        {
            view.Render(Day1Fixtures.CreateFlow().Snapshot, content);

            Assert.That(view.AnchorFactTexts.Count, Is.EqualTo(3));
            Assert.That(
                view.AnchorTitleText.text,
                Is.EqualTo("大慈恩寺、大雁塔与天宝年间登塔唱和"));
            Assert.That(
                view.AnchorFactTexts[0].text,
                Is.EqualTo("· 大慈恩寺建于唐贞观二十二年（648），玄奘曾在此主持译经。"));
            Assert.That(
                view.AnchorFactTexts[1].text,
                Is.EqualTo("· 大雁塔始建于唐永徽三年（652）。"));
            Assert.That(
                view.AnchorFactTexts[2].text,
                Is.EqualTo("· 天宝年间，杜甫、高适、岑参等文人曾同登慈恩寺塔并留下唱和作品。"));
            Assert.That(view.AnchorBoundaryText.text, Is.Empty);

        }

        [Test]
        public void ConversationPrompt_TakesOverOncePreviewBeatsAreRead()
        {
            var flow = Day1Fixtures.CreateReadyFlow();
            Assert.That(
                flow.Dispatch(Day1Command.OpenConversation()).Accepted, Is.True);
            Day1Fixtures.AdvanceConversationPreview(flow);

            view.Render(flow.Snapshot, content);

            Assert.That(view.ChoicesPanel.activeSelf, Is.True);
            Assert.That(
                view.DialogueText.text,
                Is.EqualTo("当不同记载都可能出自诚实见证者，应保存哪一份？"));
        }

        [Test]
        public void ChoiceResponse_StaysVisibleAfterTheChoiceIsResolved()
        {
            view.Render(CreateReadyWithPrerequisites(), content);

            Assert.That(view.DialoguePanel.activeSelf, Is.True);
            Assert.That(
                view.DialogueText.text,
                Is.EqualTo("回应\n椎名立希：修复裂口，不等于把每个人的笔迹磨成同一种。"));
            Assert.That(
                view.DialogueProgressText.text, Is.Empty);
        }

        [Test]
        public void PreviewBeatProgress_CountsUpOneBasedBeats()
        {
            var flow = Day1Fixtures.CreateReadyFlow();
            Assert.That(
                flow.Dispatch(Day1Command.OpenConversation()).Accepted, Is.True);

            for (var index = 0; index < 3; index++)
            {
                view.Render(flow.Snapshot, content);
                Assert.That(
                    view.DialogueProgressText.text,
                    Is.EqualTo("0" + (index + 1) + " / 03"),
                    "preview beat " + index + " must show its one-based position");
                Assert.That(
                    GetButtonLabel(view.AdvanceButton),
                    Is.EqualTo(index == 2 ? "作出回应" : "继续听"),
                    "preview beat " + index + " must label the advance button like the web demo");
                Assert.That(
                    flow.Dispatch(Day1Command.AdvanceConversation()).Accepted,
                    Is.True);
            }

            view.Render(flow.Snapshot, content);
            Assert.That(view.DialogueProgressText.text, Is.Empty);
        }

        [Test]
        public void ButtonIcons_NeverOverlapTheirLabels()
        {
            var sprite = CreateTempSprite();
            var serialized = new SerializedObject(view);
            serialized.FindProperty("observeIcon").objectReferenceValue = sprite;
            serialized.FindProperty("talkIcon").objectReferenceValue = sprite;
            serialized.FindProperty("brewIcon").objectReferenceValue = sprite;
            AssignSpriteArray(serialized, "baseSprites", sprite, 4);
            AssignSpriteArray(serialized, "addonSprites", sprite, 4);
            serialized.ApplyModifiedPropertiesWithoutUndo();

            view.ApplyArt();

            var iconRects = canvasObject.GetComponentsInChildren<Image>(true)
                .Where(image => image.gameObject.name == "ArtIcon")
                .ToArray();
            Assert.That(iconRects.Length, Is.EqualTo(11),
                "three action icons plus four tea bases and four addons");

            foreach (var icon in iconRects)
            {
                var buttonRect = icon.transform.parent;
                var label = buttonRect.Find("Label");
                Assert.That(label, Is.Not.Null);
                Assert.That(
                    ((RectTransform)icon.transform).sizeDelta.x,
                    Is.EqualTo(Day1View.IconButtonSize).Within(0.001f));
                Assert.That(
                    ((RectTransform)label).offsetMin.x,
                    Is.GreaterThanOrEqualTo(
                        Day1View.IconButtonLeft + Day1View.IconButtonSize),
                    "label of " + buttonRect.name +
                    " must start after the icon so the first glyph cannot be covered");
            }
        }

        [Test]
        public void ChoicesPanel_NeverOverlapsTheSceneHeaderOrServicePanel()
        {
            var flow = Day1Fixtures.CreateReadyFlow();
            Assert.That(flow.Dispatch(Day1Command.OpenConversation()).Accepted, Is.True);
            Day1Fixtures.AdvanceConversationPreview(flow);
            view.Render(flow.Snapshot, content);

            Assert.That(view.ChoicesPanel.activeInHierarchy, Is.True);
            Assert.That(view.ContextPanel.activeInHierarchy, Is.False);
            var servicePanel = view.transform.Find("ServicePanel");
            Assert.That(servicePanel, Is.Not.Null);
            Assert.That(servicePanel.gameObject.activeInHierarchy, Is.True);
            var choices = WorldRect(view.ChoicesPanel.GetComponent<RectTransform>());
            var service = WorldRect((RectTransform)servicePanel);
            var header = WorldRect(view.SceneHeaderPanel.GetComponent<RectTransform>());
            var dialogue = WorldRect(view.DialoguePanel.GetComponent<RectTransform>());

            Assert.That(choices.width, Is.GreaterThan(0f));
            Assert.That(choices.height, Is.GreaterThan(0f));
            Assert.That(
                OverlapArea(choices, service),
                Is.EqualTo(0f),
                "choice bars ran under the service panel: " + choices + " vs " + service);
            Assert.That(
                OverlapArea(choices, header),
                Is.EqualTo(0f),
                "choice bars ran under the scene header band: " +
                choices + " vs " + header);
            Assert.That(
                OverlapArea(choices, dialogue),
                Is.EqualTo(0f),
                "choice bars covered the conversation prompt: " + choices + " vs " + dialogue);
        }

        [Test]
        public void EvidenceArt_StaysHiddenUntilThePlayerHasObserved()
        {
            var flow = Day1Fixtures.CreateReadyFlow();

            view.Render(flow.Snapshot, content);
            Assert.That(view.EvidenceArt, Is.Not.Null);
            Assert.That(view.EvidenceArtVisible, Is.False);

            WireNarrativeArt();

            view.Render(flow.Snapshot, content);
            Assert.That(view.EvidenceArtVisible, Is.False);
            var infoPanel = OpenInfoPanel();
            Assert.That(view.EvidenceArt.activeInHierarchy, Is.False);
            CloseInfoPanel();

            Assert.That(flow.Dispatch(Day1Command.Observe()).Accepted, Is.True);
            view.Render(flow.Snapshot, content);
            Assert.That(view.EvidenceArt.transform.IsChildOf(infoPanel), Is.True);
            Assert.That(view.EvidenceArt.activeInHierarchy, Is.False);
            OpenInfoPanel();
            Assert.That(view.EvidenceArtVisible, Is.True);
            CloseInfoPanel();
            Assert.That(view.EvidenceArt.activeInHierarchy, Is.False);

            Assert.That(flow.Dispatch(Day1Command.ReturnToReady()).Accepted, Is.True);
            view.Render(flow.Snapshot, content);
            OpenInfoPanel();
            Assert.That(view.EvidenceArtVisible, Is.True);
            CloseInfoPanel();

            Assert.That(flow.Dispatch(Day1Command.OpenConversation()).Accepted, Is.True);
            Day1Fixtures.AdvanceConversationPreview(flow);
            Assert.That(
                flow.Dispatch(Day1Command.Choose("preserve_variants")).Accepted,
                Is.True);
            Assert.That(flow.Dispatch(Day1Command.OpenBrewing()).Accepted, Is.True);
            view.Render(flow.Snapshot, content);
            Assert.That(view.EvidenceArtVisible, Is.False);
            Assert.That(view.EvidenceArt.activeInHierarchy, Is.False);

            view.Render(CreateBackroomSnapshot(), content);
            Assert.That(view.EvidenceArtVisible, Is.False);
            Assert.That(view.EvidenceArt.activeInHierarchy, Is.False);
        }

        [Test]
        public void EvidenceArt_StaysInsideInfoContentAndClearOfTextAndTheTopBar()
        {
            WireNarrativeArt();

            view.Render(CreateReadyWithPrerequisites(), content);
            var infoPanel = OpenInfoPanel();
            Assert.That(view.EvidenceArtVisible, Is.True);
            Assert.That(view.EvidenceArt.transform.IsChildOf(infoPanel), Is.True);

            var artRect = view.EvidenceArt.GetComponent<RectTransform>();
            var art = WorldRect(artRect);
            var context = WorldRect(view.ContextPanel.GetComponent<RectTransform>());
            var header = WorldRect(view.SceneHeaderPanel.GetComponent<RectTransform>());
            var settings = WorldRect(view.SettingsButton.GetComponent<RectTransform>());

            Assert.That(art.width, Is.GreaterThan(0f));
            Assert.That(artRect.rect.height,
                Is.EqualTo(Day1View.EvidenceArtBoxSize).Within(0.001f));
            Assert.That(art.xMax, Is.LessThanOrEqualTo(context.xMax + 0.001f));
            Assert.That(art.yMax, Is.LessThanOrEqualTo(context.yMax + 0.001f));
            foreach (var text in view.ContextPanel.GetComponentsInChildren<Text>())
            {
                var textRect = WorldRect(text.rectTransform);
                Assert.That(OverlapArea(art, textRect), Is.EqualTo(0f),
                    "the figure covered " + text.name + ": " + art + " vs " + textRect);
            }
            Assert.That(
                OverlapArea(art, header),
                Is.EqualTo(0f),
                "the figure ran under the scene header band: " + art + " vs " + header);
            Assert.That(
                OverlapArea(art, settings),
                Is.EqualTo(0f),
                "the figure ran under the 设置 button: " + art + " vs " + settings);
        }

        [Test]
        public void JournalArt_ShowsInsideTheBackroomPanelOnly()
        {
            WireNarrativeArt();

            view.Render(CreateReadyWithPrerequisites(), content);
            Assert.That(view.JournalArt, Is.Not.Null);
            Assert.That(view.JournalArtVisible, Is.False,
                "the journal page art belongs to the journal subpanel " +
                "(index.html:243), which is not on screen while the table is.");

            view.Render(CreateBackroomSnapshot(), content);
            Assert.That(view.JournalArtVisible, Is.True,
                "renderBackroom sets #journalDayArt on every visit (main_extended.js:1043).");
            Assert.That(
                view.JournalArt.transform.parent,
                Is.SameAs(view.BackroomPanel.transform),
                "the art is a child of the panel in the web markup, so it opens and " +
                "closes with it instead of being tracked separately.");

            var rect = view.JournalArt.GetComponent<RectTransform>();
            Assert.That(rect.sizeDelta.x, Is.EqualTo(224f).Within(0.001f));
            Assert.That(rect.sizeDelta.y, Is.EqualTo(140f).Within(0.001f));

            var art = WorldRect(rect);
            var input = WorldRect(view.JournalInput.GetComponent<RectTransform>());
            var save = WorldRect(view.SaveJournalButton.GetComponent<RectTransform>());
            Assert.That(
                OverlapArea(art, input),
                Is.EqualTo(0f),
                "the art covered the journal box the player has to write in: " +
                art + " vs " + input);
            Assert.That(
                OverlapArea(art, save),
                Is.EqualTo(0f),
                "the art covered 保存手账: " + art + " vs " + save);
        }

        [Test]
        public void NarrativeArt_DegradesToHiddenWhenTheAssetsAreNotWired()
        {
            view.Render(CreateBackroomSnapshot(), content);

            Assert.That(view.EvidenceArtVisible, Is.False);
            Assert.That(view.JournalArtVisible, Is.False,
                "a scene built before the art was wired must show an empty journal page, " +
                "not a frame with nothing in it.");
        }

        [Test]
        public void ReadyAnnouncer_ListsRemainingTasksWithoutSyntheticSpeakers()
        {
            var flow = Day1Fixtures.CreateReadyFlow();

            view.Render(flow.Snapshot, content);
            Assert.That(view.DialoguePanel.activeSelf, Is.True,
                "the ready announcer must be readable while the action buttons are open");
            Assert.That(
                view.DialogueText.text,
                Is.EqualTo("接下来：观察物证、完成交谈选择。观察和交谈可以按任意顺序完成。"));

            Assert.That(flow.Dispatch(Day1Command.Observe()).Accepted, Is.True);
            Assert.That(flow.Dispatch(Day1Command.ReturnToReady()).Accepted, Is.True);
            view.Render(flow.Snapshot, content);
            Assert.That(
                view.DialogueText.text,
                Is.EqualTo("接下来：完成交谈选择。观察和交谈可以按任意顺序完成。"));

            Assert.That(flow.Dispatch(Day1Command.OpenConversation()).Accepted, Is.True);
            Day1Fixtures.AdvanceConversationPreview(flow);
            Assert.That(
                flow.Dispatch(Day1Command.Choose("preserve_variants")).Accepted,
                Is.True);

            // The resolved response stays on screen until it is read away, so the
            // two remaining ready states are reproduced from a settled snapshot
            // with the choice id cleared.
            var settled = flow.Snapshot.Clone();
            settled.conversationChoiceId = null;
            view.Render(settled, content);
            Assert.That(
                view.DialogueText.text,
                Is.EqualTo("线索和边界已经确认。现在为长崎素世调一杯茶。"));

            var brewed = settled.Clone();
            brewed.brewed = true;
            view.Render(brewed, content);
            Assert.That(
                view.DialogueText.text,
                Is.EqualTo("她需要温暖与安静，但太强的旧香会让别人的人生盖过她。"));
        }

        [Test]
        public void ReadyDialoguePanel_NeverOverlapsTheActionOrSidePanels()
        {
            // Stage 2 keeps the dialogue panel visible during Ready, so it now sits
            // on screen at the same time as the action row. Stage 1 showed an
            // invisible overlap reads as "the buttons went dark", so guard the band.
            var flow = Day1Fixtures.CreateReadyFlow();
            view.Render(flow.Snapshot, content);

            Assert.That(view.DialoguePanel.activeSelf, Is.True);
            Assert.That(view.ActionPanel.activeSelf, Is.True);

            Assert.That(view.ContextPanel.activeInHierarchy, Is.False);
            var servicePanel = view.transform.Find("ServicePanel");
            Assert.That(servicePanel, Is.Not.Null);
            Assert.That(servicePanel.gameObject.activeInHierarchy, Is.True);
            var dialogue = WorldRect(view.DialoguePanel.GetComponent<RectTransform>());
            var actions = WorldRect(view.ActionPanel.GetComponent<RectTransform>());
            var service = WorldRect((RectTransform)servicePanel);
            var header = WorldRect(view.SceneHeaderPanel.GetComponent<RectTransform>());

            Assert.That(dialogue.width, Is.GreaterThan(0f));
            Assert.That(dialogue.height, Is.GreaterThan(0f));
            Assert.That(
                OverlapArea(dialogue, actions),
                Is.EqualTo(0f),
                "the ready announcer covered the action row: " + dialogue + " vs " + actions);
            Assert.That(
                OverlapArea(dialogue, service),
                Is.EqualTo(0f),
                "the ready announcer ran under the service panel: " +
                dialogue + " vs " + service);
            Assert.That(
                OverlapArea(dialogue, header),
                Is.EqualTo(0f),
                "the ready announcer ran under the scene header band: " +
                dialogue + " vs " + header);

            // The panel is a band, not a full-screen veil: it must leave the character
            // region readable, which is what the PlayMode frame-change assertion relies on.
            Assert.That(
                view.DialoguePanel.GetComponent<RectTransform>().rect.height,
                Is.LessThan(820f),
                "the ready dialogue band grew past its 720 unit design height: " + dialogue);

            // Keeping the band visible during Ready also exposed the advance button,
            // which cannot advance in that phase. The 02-ready-actions screenshot showed
            // a dead 继续 control hovering over the scene, so it must be hidden, not
            // merely disabled.
            Assert.That(
                view.AdvanceButton.gameObject.activeSelf,
                Is.False,
                "Ready has no advance command, so the button must not appear on screen");
            view.Render(Day1Fixtures.CreateFlow().Snapshot, content);
            Assert.That(
                view.AdvanceButton.gameObject.activeSelf,
                Is.True,
                "the intro line is advanced through this button");
        }

        [Test]
        public void BrewingPreview_ShowsSelectedPairTierNamesAndTeaHint()
        {
            view.Render(CreateBrewingSnapshot(), content);

            Assert.That(view.TeaPanel.activeSelf, Is.True);
            Assert.That(view.TeaPreviewNameText.text, Is.EqualTo("白茶 · 桂花"));
            Assert.That(
                view.TeaPreviewText.text,
                Is.EqualTo(
                    "平衡水温、正浸泡。" +
                    "她需要温暖与安静，但太强的旧香会让别人的人生盖过她。"),
                "the preview line must carry the tea.json tier names and hint");
        }

        [Test]
        public void Feedback_RendersGradeTitleAndSubstitutesTeaNames()
        {
            var snapshot = Day1Fixtures.CreateFeedbackSnapshot();
            Assert.That(snapshot.Grade, Is.EqualTo("A"));

            view.Render(snapshot, content);

            Assert.That(view.FeedbackTitleText.text, Is.EqualTo("异稿没有互相覆盖"));
            Assert.That(
                view.FeedbackBodyText.text,
                Does.StartWith("白茶托住桂花的轻香。"),
                "{{base}} and {{addon}} must reach the screen as display names");
            Assert.That(view.FeedbackBodyText.text, Does.Not.Contain("{{"));
            Assert.That(
                view.FeedbackBodyText.text,
                Is.EqualTo(content.teaProfile.gradeFeedback.A.text
                    .Replace("{{base}}", "白茶")
                    .Replace("{{addon}}", "桂花")));
        }

        [Test]
        public void Backroom_ShowsJournalPromptAsDescriptionAndPlaceholder()
        {
            view.Render(CreateBackroomSnapshot(), content);

            Assert.That(
                view.BackroomPromptText.text,
                Is.EqualTo("同一座塔，可以被几个人记成不同的样子。今天的我想留下什么？"));
            Assert.That(
                view.JournalPlaceholderText.text,
                Is.EqualTo(content.backroom.journalPrompt),
                "the empty journal must ask the day's question like the web demo");
        }

        [Test]
        public void TeaTierNames_MatchTheNamesTeaJsonDeclares()
        {
            var json = TestFiles.Read("Assets/NeonTeahouse/Data/tea.json");
            var temperatureSection = ReadJsonSection(json, "temperaturePoints");
            var steepSection = ReadJsonSection(json, "steepPoints");

            AssertTierName(temperatureSection, 70, Day1View.TemperatureName(70));
            AssertTierName(temperatureSection, 80, Day1View.TemperatureName(80));
            AssertTierName(temperatureSection, 90, Day1View.TemperatureName(90));
            AssertTierName(steepSection, 30, Day1View.SteepName(30));
            AssertTierName(steepSection, 60, Day1View.SteepName(60));
            AssertTierName(steepSection, 90, Day1View.SteepName(90));
        }

        [Test]
        public void TierNames_BlendBetweenTheAnchorPointsLikeTheWeb()
        {
            // main_extended.js:805 labels a value between two points
            // "${lower.name}·${upper.name}"; the 70/90 ends keep their single
            // name because interpolateProfile() short-circuits there (801-802).
            Assert.That(Day1View.TemperatureName(75), Is.EqualTo("温柔·平衡"));
            Assert.That(Day1View.TemperatureName(85), Is.EqualTo("平衡·浓烈"));
            Assert.That(Day1View.SteepName(45), Is.EqualTo("轻·正"));
            Assert.That(Day1View.SteepName(75), Is.EqualTo("正·深"));
            Assert.That(Day1View.TemperatureName(60), Is.EqualTo("温柔"));
            Assert.That(Day1View.SteepName(120), Is.EqualTo("深"));
        }

        [Test]
        public void ShowNotice_PresentsTheRejectionWithTheWebToastLifetime()
        {
            Assert.That(
                view.NoticeVisible,
                Is.False,
                "the notice must stay hidden until a command is rejected");

            var shownAt = Time.unscaledTime;
            view.ShowNotice("手账内容不能为空。");

            Assert.That(view.NoticeVisible, Is.True);
            Assert.That(view.NoticeText.text, Is.EqualTo("手账内容不能为空。"));
            Assert.That(
                view.NoticeDeadlineUnscaledTime - shownAt,
                Is.EqualTo(Day1View.NoticeDurationSeconds).Within(0.1f),
                "the web toast hides itself 2200 ms after showing (main_extended.js:127-132)");

            view.HideNotice();
            Assert.That(view.NoticeVisible, Is.False);
        }

        [Test]
        public void NoticePanel_KeepsClearOfTheActionRowAndDrawsOnTop()
        {
            view.Render(CreateReadyWithPrerequisites(), content);
            view.ShowNotice("手账内容不能为空。");
            Assert.That(view.NoticeVisible, Is.True);

            var notice = WorldRect(view.NoticePanel.GetComponent<RectTransform>());
            var actions = WorldRect(view.ActionPanel.GetComponent<RectTransform>());
            Assert.That(
                OverlapArea(notice, actions),
                Is.EqualTo(0f),
                "the toast must never cover the buttons the player is meant to press: " +
                notice + " vs " + actions);
            foreach (Transform sibling in view.transform)
            {
                if (sibling.gameObject == view.NoticePanel || !sibling.gameObject.activeInHierarchy)
                {
                    continue;
                }

                Assert.That(sibling.GetSiblingIndex(),
                    Is.LessThan(view.NoticePanel.transform.GetSiblingIndex()),
                    sibling.name + " must remain below the visible notice.");
            }
        }

        [Test]
        public void TemperatureStepper_WalksTheWebRangeAndClampsAtBothEnds()
        {
            view.Render(CreateBrewingSnapshot(), content);
            Assert.That(view.SelectedTemperature, Is.EqualTo(80));

            for (var index = 0; index < 40; index++)
            {
                view.TemperatureLowerButton.onClick.Invoke();
            }

            Assert.That(view.SelectedTemperature, Is.EqualTo(Day1View.MinimumTemperature));
            Assert.That(view.TemperatureValueText.text, Is.EqualTo("70°C"));

            // 70 -> 90 covers every whole degree the web slider can hold.
            var reached = new HashSet<int>();
            for (var index = 0; index < 21; index++)
            {
                reached.Add(view.SelectedTemperature);
                view.TemperatureRaiseButton.onClick.Invoke();
            }

            Assert.That(view.SelectedTemperature, Is.EqualTo(Day1View.MaximumTemperature),
                "raising past the top anchor must clamp, not wrap or run on");
            Assert.That(view.TemperatureValueText.text, Is.EqualTo("90°C"));
            for (var value = Day1View.MinimumTemperature; value <= Day1View.MaximumTemperature; value++)
            {
                Assert.That(reached, Contains.Item(value), "81°C must be selectable");
            }

            Assert.That(
                TickedPresetLabels("TemperatureRow").Count,
                Is.EqualTo(1),
                "the 90°C preset is lit again once the stepper lands on it");
        }

        [Test]
        public void SteepStepper_WalksTheWebRangeAndClampsAtBothEnds()
        {
            view.Render(CreateBrewingSnapshot(), content);
            Assert.That(view.SelectedSteepSeconds, Is.EqualTo(60));

            for (var index = 0; index < 60; index++)
            {
                view.SteepLowerButton.onClick.Invoke();
            }

            Assert.That(view.SelectedSteepSeconds, Is.EqualTo(Day1View.MinimumSteepSeconds));
            Assert.That(view.SteepValueText.text, Is.EqualTo("30秒"));

            for (var index = 0; index < 70; index++)
            {
                view.SteepRaiseButton.onClick.Invoke();
            }

            Assert.That(view.SelectedSteepSeconds, Is.EqualTo(Day1View.MaximumSteepSeconds));
            Assert.That(view.SteepValueText.text, Is.EqualTo("90秒"));
        }

        [Test]
        public void OffAnchorStepping_RewritesThePreviewAndDropsThePresetTicks()
        {
            view.Render(CreateBrewingSnapshot(), content);

            view.TemperatureRaiseButton.onClick.Invoke();
            view.SteepLowerButton.onClick.Invoke();

            Assert.That(view.SelectedTemperature, Is.EqualTo(81));
            Assert.That(view.SelectedSteepSeconds, Is.EqualTo(59));
            Assert.That(view.TemperatureValueText.text, Is.EqualTo("81°C"));
            Assert.That(view.SteepValueText.text, Is.EqualTo("59秒"));
            Assert.That(
                view.TeaPreviewText.text,
                Does.StartWith("平衡·浓烈水温、轻·正浸泡。"),
                "the preview line must name the interval the value sits in");
            Assert.That(
                TickedPresetLabels("TemperatureRow").Count,
                Is.EqualTo(0),
                "no preset carries a value the player did not choose");
            Assert.That(
                TickedPresetLabels("SteepRow").Count,
                Is.EqualTo(0));

            ClickPreset("TemperatureRow", "Temperature:80");
            Assert.That(view.SelectedTemperature, Is.EqualTo(80));
            Assert.That(
                TickedPresetLabels("TemperatureRow"),
                Is.EquivalentTo(new[] { "80°C ✓" }),
                "a preset click is still the one-tap shortcut back to an anchor");
        }

        private List<string> TickedPresetLabels(string rowName)
        {
            return RowLabels(view, rowName)
                .Where(label => label.EndsWith("✓", StringComparison.Ordinal))
                .ToList();
        }

        private static List<string> RowLabels(Day1View target, string rowName)
        {
            var row = target.TeaPanel.transform.Find(rowName);
            Assert.That(row, Is.Not.Null, rowName + " must stay under TeaPanel");
            var labels = new List<string>();
            for (var index = 0; index < row.childCount; index++)
            {
                var button = row.GetChild(index).GetComponent<Button>();
                if (button != null)
                {
                    labels.Add(GetButtonLabel(button));
                }
            }

            return labels;
        }

        private void ClickPreset(string rowName, string buttonName)
        {
            var row = view.TeaPanel.transform.Find(rowName);
            Assert.That(row, Is.Not.Null, rowName + " must stay under TeaPanel");
            var child = row.Find(buttonName);
            Assert.That(child, Is.Not.Null, buttonName + " must exist under " + rowName);
            var button = child.GetComponent<Button>();
            Assert.That(button, Is.Not.Null, buttonName + " must be a button");
            button.onClick.Invoke();
        }

        /// <summary>
        /// Returns the raw json text from the named array key up to the next
        /// top-level key, which is enough to keep the 90° and 90s tiers apart.
        /// </summary>
        private static string ReadJsonSection(string json, string key)
        {
            var start = json.IndexOf("\"" + key + "\"", StringComparison.Ordinal);
            Assert.That(start, Is.GreaterThanOrEqualTo(0), key + " must exist");
            var end = json.IndexOf("\n  \"", start, StringComparison.Ordinal);
            return end < 0 ? json.Substring(start) : json.Substring(start, end - start);
        }

        private static void AssertTierName(string section, int value, string rendered)
        {
            var match = Regex.Match(
                section,
                "\"value\"\\s*:\\s*" + value + "\\s*,\\s*\"name\"\\s*:\\s*\"([^\"]+)\"");
            Assert.That(match.Success, Is.True,
                "tea.json must declare a name for the " + value + " tier");
            Assert.That(
                rendered,
                Is.EqualTo(match.Groups[1].Value),
                "the view's tier label must not drift from tea.json");
        }

        private static Day1Snapshot CreateBrewingSnapshot()
        {
            var flow = CreatePrerequisiteFlow();
            Assert.That(flow.Dispatch(Day1Command.OpenBrewing()).Accepted, Is.True);
            Assert.That(flow.Snapshot.Phase, Is.EqualTo(Day1Phase.Brewing));
            return flow.Snapshot;
        }

        private static Day1Flow CreatePrerequisiteFlow()
        {
            var flow = Day1Fixtures.CreateReadyFlow();
            Assert.That(flow.Dispatch(Day1Command.Observe()).Accepted, Is.True);
            Assert.That(flow.Dispatch(Day1Command.ReturnToReady()).Accepted, Is.True);
            Assert.That(flow.Dispatch(Day1Command.OpenConversation()).Accepted, Is.True);
            Day1Fixtures.AdvanceConversationPreview(flow);
            Assert.That(
                flow.Dispatch(Day1Command.Choose("preserve_variants")).Accepted,
                Is.True);
            return flow;
        }

        private static Rect WorldRect(RectTransform rect)
        {
            Canvas.ForceUpdateCanvases();
            var corners = new Vector3[4];
            rect.GetWorldCorners(corners);
            return Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y);
        }

        private static float OverlapArea(Rect first, Rect second)
        {
            var width = Mathf.Min(first.xMax, second.xMax) - Mathf.Max(first.xMin, second.xMin);
            var height = Mathf.Min(first.yMax, second.yMax) - Mathf.Max(first.yMin, second.yMin);
            return width > 0f && height > 0f ? width * height : 0f;
        }

        private static string GetButtonLabel(Button button)
        {
            return button.GetComponentInChildren<Text>().text;
        }

        private static void AssignSpriteArray(
            SerializedObject serialized,
            string propertyName,
            Sprite sprite,
            int size)
        {
            var array = serialized.FindProperty(propertyName);
            array.arraySize = size;
            for (var index = 0; index < size; index++)
            {
                array.GetArrayElementAtIndex(index).objectReferenceValue = sprite;
            }
        }

        /// <summary>
        /// Wires the two narrative art slots (matrix rows B4 物证图 and B16 手账页图) with a
        /// throwaway sprite. The real assets are checked where they can be loaded from disk -
        /// Day1SceneContractTests holds the built-scene references - so this helper only has to
        /// stand in for "the artist's file arrived".
        /// </summary>
        private void WireNarrativeArt()
        {
            var sprite = CreateTempSprite();
            var serialized = new SerializedObject(view);
            serialized.FindProperty("evidenceSprite").objectReferenceValue = sprite;
            serialized.FindProperty("journalArtSprite").objectReferenceValue = sprite;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            view.ApplyArt();
        }

        private Transform OpenInfoPanel()
        {
            var infoPanel = view.transform.Find("InfoPanel");
            Assert.That(infoPanel, Is.Not.Null);
            var infoButton = view.transform.Find("ServicePanel/InfoButton");
            Assert.That(infoButton, Is.Not.Null);
            var button = infoButton.GetComponent<Button>();
            Assert.That(button, Is.Not.Null);
            view.OpenEvidenceInfo();
            Canvas.ForceUpdateCanvases();
            return infoPanel;
        }

        private void CloseInfoPanel()
        {
            var closeButton = view.transform.Find("InfoPanel/CloseButton");
            Assert.That(closeButton, Is.Not.Null);
            var button = closeButton.GetComponent<Button>();
            Assert.That(button, Is.Not.Null);
            view.CloseEvidenceInfo();
        }

        private void PinDesignResolutionLayout()
        {
            var rootObject = new GameObject("DesignSpace1920x1080", typeof(RectTransform));
            tempObjects.Add(rootObject);
            rootObject.transform.SetParent(canvasObject.transform, false);
            var rootRect = (RectTransform)rootObject.transform;
            rootRect.anchorMin = new Vector2(0.5f, 0.5f);
            rootRect.anchorMax = new Vector2(0.5f, 0.5f);
            rootRect.pivot = new Vector2(0.5f, 0.5f);
            rootRect.anchoredPosition = Vector2.zero;
            rootRect.sizeDelta = new Vector2(1920f, 1080f);
            view.transform.SetParent(rootObject.transform, false);
        }

        private Sprite CreateTempSprite()
        {
            var texture = new Texture2D(8, 8);
            var sprite = Sprite.Create(
                texture,
                new Rect(0f, 0f, 8f, 8f),
                new Vector2(0.5f, 0.5f),
                32f);
            tempObjects.Add(texture);
            tempObjects.Add(sprite);
            return sprite;
        }

        private static Day1Snapshot CreateReadyWithPrerequisites()
        {
            var flow = Day1Fixtures.CreateReadyFlow();
            Assert.That(flow.Dispatch(Day1Command.Observe()).Accepted, Is.True);
            Assert.That(flow.Dispatch(Day1Command.ReturnToReady()).Accepted, Is.True);
            Assert.That(flow.Dispatch(Day1Command.OpenConversation()).Accepted, Is.True);
            Day1Fixtures.AdvanceConversationPreview(flow);
            Assert.That(
                flow.Dispatch(Day1Command.Choose("preserve_variants")).Accepted,
                Is.True);
            Assert.That(flow.Snapshot.Phase, Is.EqualTo(Day1Phase.Ready));
            return flow.Snapshot;
        }

        private static Day1Snapshot CreateBackroomSnapshot()
        {
            var flow = Day1Fixtures.CreateReadyFlow();
            Assert.That(flow.Dispatch(Day1Command.Observe()).Accepted, Is.True);
            Assert.That(flow.Dispatch(Day1Command.ReturnToReady()).Accepted, Is.True);
            Assert.That(flow.Dispatch(Day1Command.OpenConversation()).Accepted, Is.True);
            Day1Fixtures.AdvanceConversationPreview(flow);
            Assert.That(
                flow.Dispatch(Day1Command.Choose("preserve_variants")).Accepted,
                Is.True);
            Assert.That(flow.Dispatch(Day1Command.OpenBrewing()).Accepted, Is.True);
            Assert.That(flow.Dispatch(Day1Command.Brew(
                new TeaSelection("white", "osmanthus", 80, 45))).Accepted, Is.True);
            Assert.That(flow.Dispatch(Day1Command.ContinueFeedback()).Accepted, Is.True);
            for (var index = 0; index < 2; index++)
            {
                Assert.That(
                    flow.Dispatch(Day1Command.AdvanceDeparture()).Accepted,
                    Is.True);
            }

            Assert.That(flow.Dispatch(Day1Command.OpenBackroom()).Accepted, Is.True);
            Assert.That(flow.Snapshot.Phase, Is.EqualTo(Day1Phase.Backroom));
            return flow.Snapshot;
        }
    }
}
