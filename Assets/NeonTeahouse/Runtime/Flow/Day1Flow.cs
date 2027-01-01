using System;
using System.Collections.Generic;
using System.Linq;
using NeonTeahouse.Content;
using NeonTeahouse.Save;
using NeonTeahouse.Tea;

namespace NeonTeahouse.Flow
{
    public enum Day1Phase
    {
        Intro,
        Ready,
        Observation,
        Conversation,
        Brewing,
        Feedback,
        Departure,
        DayComplete,
        Backroom,
        SliceComplete,
        PostTeaChoice,
        IdentityReveal,
        Narrative = 12,
        FinalChoice = 13,
        CampaignComplete = 14
    }

    public sealed class Day1TransitionResult
    {
        private Day1TransitionResult(bool accepted, string message)
        {
            Accepted = accepted;
            Message = message;
        }

        public bool Accepted { get; }

        public string Message { get; }

        public static Day1TransitionResult Accept(string message)
        {
            return new Day1TransitionResult(true, message);
        }

        public static Day1TransitionResult Reject(string message)
        {
            return new Day1TransitionResult(
                false,
                string.IsNullOrWhiteSpace(message) ? "当前操作不被允许。" : message);
        }
    }

    public sealed partial class Day1Flow
    {
        private readonly Day1Content content;
        private readonly TeaCatalog catalog;
        private readonly Day1Snapshot snapshot;

        public void MarkPlayerStarted() => snapshot.playerStarted = true;

        public bool MarkOpeningRitualCompleted()
        {
            if (snapshot.openingRitualCompleted) return false;
            snapshot.openingRitualCompleted = true;
            PresentationRevision++;
            return true;
        }

        public bool RecordHotspotClue(string clueId)
        {
            if (string.IsNullOrWhiteSpace(clueId)) return false;
            if (snapshot.discoveredHotspotClues == null) snapshot.discoveredHotspotClues = new List<string>();
            if (snapshot.discoveredHotspotClues.Contains(clueId)) return false;
            snapshot.discoveredHotspotClues.Add(clueId);
            PresentationRevision++;
            return true;
        }

        public bool RecordRadioDecoded(int day)
        {
            if (day < Day1Nights.FirstNight || day > Day1Nights.LastNight) return false;
            if (snapshot.decodedRadioDays == null) snapshot.decodedRadioDays = new List<int>();
            if (snapshot.decodedRadioDays.Contains(day)) return false;
            snapshot.decodedRadioDays.Add(day);
            PresentationRevision++;
            return true;
        }

        public bool RecordDeductionSolved(int day)
        {
            if (day < Day1Nights.FirstNight || day > Day1Nights.LastNight) return false;
            if (snapshot.solvedDeductionDays == null) snapshot.solvedDeductionDays = new List<int>();
            if (snapshot.solvedDeductionDays.Contains(day)) return false;
            snapshot.solvedDeductionDays.Add(day);
            PresentationRevision++;
            return true;
        }

        public bool RecordModuleIntroSeen(string moduleId)
        {
            if (string.IsNullOrWhiteSpace(moduleId)) return false;
            if (snapshot.seenModuleIntros == null) snapshot.seenModuleIntros = new List<string>();
            if (snapshot.seenModuleIntros.Contains(moduleId)) return false;
            snapshot.seenModuleIntros.Add(moduleId);
            PresentationRevision++;
            return true;
        }

        public Day1Flow(Day1Content content, TeaCatalog catalog)
        {
            this.content = content ?? throw new ArgumentNullException(nameof(content));
            this.catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
            snapshot = new Day1Snapshot();
            Day1JournalState.Initialize(snapshot);
            ProtagonistDisposition.Initialize(snapshot);
            snapshot.finaleFlowVersion = CampaignFinale.CurrentFlowVersion;
            snapshot.schema = content.saveSchemaVersion;
            if (content.customer?.initial != null)
            {
                snapshot.trust = content.customer.initial.trust;
                snapshot.stress = content.customer.initial.stress;
                snapshot.nostalgia = content.customer.initial.nostalgia;
            }
            snapshot.characterProgressVersion = 1;
            if (content.narrative != null)
            {
                snapshot.narrativeRevision = content.narrative.revision;
                StartNarrative("opening", Day1Phase.Ready);
            }
        }

        public Day1Flow(
            Day1Content content,
            TeaCatalog catalog,
            Day1Snapshot restored)
        {
            this.content = content ?? throw new ArgumentNullException(nameof(content));
            this.catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
            snapshot = ValidateRestored(restored, content.saveSchemaVersion);
            if (content.narrative != null && snapshot.phase == Day1Phase.Intro && snapshot.openingLineIndex == 0)
                StartNarrative("opening", Day1Phase.Ready);
        }

        public Day1Snapshot Snapshot => snapshot.Clone();

        // Presentation consumers can retain an isolated snapshot until a discrete command
        // changes it. Tea's animation clock deliberately does not invalidate narrative data.
        public ulong PresentationRevision { get; private set; }

        /// <summary>
        /// The day's length, derived from the content every time. Both doors read through this
        /// derivation now: the phase guard below, and the view's line index - task 8 replaced
        /// Day1View.GetOpeningLine's own prologue-then-intro walk with a call to
        /// DayLineSequences.Opening, the same function this counts. That closes the drift the two
        /// computations used to allow each other: the number 9 that used to sit in this file and
        /// the walk in the view could disagree about a conditional beat, and only this door could
        /// see a flag.
        /// </summary>
        private int OpeningLength
        {
            get
            {
                return DayLineSequences.OpeningCount(
                    content,
                    snapshot.flags,
                    Day1Nights.Of(snapshot));
            }
        }

        /// <summary>
        /// The send-off's length, derived from the content every time, like the opening's.
        /// DayLineSequences.Departure takes no day where Opening takes one: the prologue belongs
        /// to the first night only, but every night's send-off is the same walk of the variants
        /// the flags let through plus the literal rows. The asymmetry is the content's shape, not
        /// this file's, and the web's send-off is day-free for the same reason.
        /// </summary>
        private int DepartureLength
        {
            get
            {
                return DayLineSequences.DepartureCount(content, snapshot.flags);
            }
        }

        public Day1TransitionResult Dispatch(Day1Command command)
        {
            var result = DispatchCore(command);
            if (result.Accepted && !(command.Type == Day1CommandType.PrepareTea && command.TeaAction == "tick"))
                PresentationRevision++;
            return result;
        }

        private Day1TransitionResult DispatchCore(Day1Command command)
        {
            if (command == null)
            {
                return Day1TransitionResult.Reject("命令不能为空。");
            }

            switch (command.Type)
            {
                case Day1CommandType.AdvanceOpening:
                    return AdvanceOpening();
                case Day1CommandType.Observe:
                    return Observe();
                case Day1CommandType.ReturnToReady:
                    return ReturnToReady();
                case Day1CommandType.OpenConversation:
                    return OpenConversation();
                case Day1CommandType.AdvanceConversation:
                    return AdvanceConversation();
                case Day1CommandType.ChooseConversation:
                    return ChooseConversation(command.ChoiceId);
                case Day1CommandType.OpenBrewing:
                    return OpenBrewing();
                case Day1CommandType.Brew:
                    return Brew(command.TeaSelection);
                case Day1CommandType.PrepareTea:
                    return PrepareTea(command);
                case Day1CommandType.ContinueFeedback:
                    return ContinueFeedback();
                case Day1CommandType.ChoosePostTea:
                    return ChoosePostTea(command.ChoiceId);
                case Day1CommandType.AdvanceIdentityReveal:
                    return AdvanceIdentityReveal();
                case Day1CommandType.AdvanceDeparture:
                    return AdvanceDeparture();
                case Day1CommandType.OpenBackroom:
                    return OpenBackroom();
                case Day1CommandType.SaveJournal:
                    return SaveJournal(command.JournalText);
                case Day1CommandType.EndNight:
                    return EndNight(command.JournalText);
                case Day1CommandType.CommitDayAndAdvance:
                    return CommitDayAndAdvance();
                case Day1CommandType.UpdateSettings:
                    return UpdateSettings(command.Settings);
                case Day1CommandType.AdvanceNarrative:
                    return AdvanceNarrative();
                case Day1CommandType.ChooseNarrative:
                    return ChooseNarrative(command.ChoiceId);
                case Day1CommandType.BeginFinale:
                    return BeginFinale();
                case Day1CommandType.ChooseEnding:
                    return ChooseEnding(command.ChoiceId);
                default:
                    return Day1TransitionResult.Reject("未知命令。");
            }
        }

        private Day1TransitionResult AdvanceOpening()
        {
            if (snapshot.phase != Day1Phase.Intro)
            {
                return Day1TransitionResult.Reject("开场只能在 Intro 阶段推进。");
            }

            if (snapshot.openingLineIndex >= OpeningLength)
            {
                return Day1TransitionResult.Reject("开场已经全部显示。");
            }

            snapshot.openingLineIndex++;
            if (snapshot.openingLineIndex >= OpeningLength)
            {
                snapshot.phase = Day1Phase.Ready;
            }

            return Day1TransitionResult.Accept("开场推进完成。");
        }

        private Day1TransitionResult Observe()
        {
            if (snapshot.phase != Day1Phase.Ready)
            {
                return Day1TransitionResult.Reject("只能在 Ready 阶段观察异稿。");
            }

            if (snapshot.observed)
            {
                return Day1TransitionResult.Reject("今天的观察已经完成。");
            }

            snapshot.observed = true;
            snapshot.phase = Day1Phase.Observation;
            ChangeStat(ref snapshot.stress, content.observation.stressDelta);
            ChangeStat(ref snapshot.nostalgia, content.observation.nostalgiaDelta);
            AddFacts(content.observation.facts);
            StartNarrative("observation", Day1Phase.Ready);
            return Day1TransitionResult.Accept("观察已记录。");
        }

        private Day1TransitionResult ReturnToReady()
        {
            if (snapshot.phase != Day1Phase.Observation)
            {
                return Day1TransitionResult.Reject("只能在 Observation 阶段返回。");
            }

            snapshot.phase = Day1Phase.Ready;
            return Day1TransitionResult.Accept("已回到 Ready。");
        }

        private Day1TransitionResult OpenConversation()
        {
            // Parity: the web prototype's talk() returns as its very first action while
            // state.conversationResolved is set (main_extended.js:728-732). Resolving a
            // choice drops the phase back to Ready, so the phase check below alone would
            // let the player re-open the conversation and reset the preview index.
            if (snapshot.conversationResolved)
            {
                return Day1TransitionResult.Reject("今天的回应已经作出。");
            }

            if (snapshot.phase != Day1Phase.Ready)
            {
                return Day1TransitionResult.Reject("只能在 Ready 阶段开始对话。");
            }

            snapshot.phase = Day1Phase.Conversation;
            snapshot.conversationLineIndex = 0;
            StartNarrative("conversation", Day1Phase.Ready);
            return Day1TransitionResult.Accept("对话已开始。");
        }

        private Day1TransitionResult AdvanceConversation()
        {
            if (snapshot.phase != Day1Phase.Conversation)
            {
                return Day1TransitionResult.Reject("现在还不能继续对话。");
            }

            if (snapshot.conversationResolved)
            {
                return Day1TransitionResult.Reject("对话已经选择完成。");
            }

            if (snapshot.conversationLineIndex >= content.conversation.previewLines.Length)
            {
                return Day1TransitionResult.Reject("对话已经进行到这里。");
            }

            snapshot.conversationLineIndex++;
            return Day1TransitionResult.Accept("继续对话。");
        }

        private Day1TransitionResult ChooseConversation(string choiceId)
        {
            if (snapshot.phase != Day1Phase.Conversation)
            {
                return Day1TransitionResult.Reject("只能在 Conversation 阶段选择。");
            }

            if (snapshot.conversationResolved)
            {
                return Day1TransitionResult.Reject("对话已经选择完成。");
            }

            if (snapshot.conversationLineIndex < content.conversation.previewLines.Length)
            {
            return Day1TransitionResult.Reject("请先听完这段对话。");
            }

            var choice = content.conversation.Choices.FirstOrDefault(
                item => string.Equals(item.id, choiceId, StringComparison.Ordinal));
            if (choice == null)
            {
                return Day1TransitionResult.Reject("未知对话选项。");
            }

            snapshot.conversationResolved = true;
            snapshot.phase = Day1Phase.Ready;
            snapshot.conversationChoiceId = choice.id;

            ApplyConversationChoiceEffects(choice);
            return Day1TransitionResult.Accept("对话选择已记录。");
        }

        private void ApplyConversationChoiceEffects(ConversationChoice choice)
        {
            // The compatibility alias points at the campaign container. Later-night choices write
            // their own flags without replacing day1_preservation, so reading it back after Apply
            // keeps the alias stable across every night.
            snapshot.flags.Apply(choice.flags);
            snapshot.preservationFlag = snapshot.flags.Get("day1_preservation");

            // Object.assign(state.choiceFlags, flags) (main_extended.js:140) is one call for all
            // seven names, which is why the whole flag object is applied here, at the moment the
            // choice is accepted, rather than waiting for the night commit: the next night's
            // opening reads the flag this night's choice set.
            ChangeStat(ref snapshot.trust, 8);
            ChangeStat(ref snapshot.stress, -5);
            snapshot.understanding = Math.Max(0, snapshot.understanding + choice.understandingGain);
            AddCharacterUnderstanding(choice.understandingGain);
            ProtagonistDisposition.ApplyChoice(snapshot, choice.id);
            AddFacts(choice.facts);
        }

        private Day1TransitionResult OpenBrewing()
        {
            if (snapshot.phase != Day1Phase.Ready)
            {
                return Day1TransitionResult.Reject("只能在 Ready 阶段开始调茶。");
            }

            if (!snapshot.observed || !snapshot.conversationResolved)
            {
                return Day1TransitionResult.Reject("请先完成观察和对话选择。");
            }

            if (snapshot.brewed)
            {
                return Day1TransitionResult.Reject("今天的茶已经调完。");
            }

            snapshot.phase = Day1Phase.Brewing;
            StartNarrative("pre-brew", Day1Phase.Brewing);
            return Day1TransitionResult.Accept("进入调茶。");
        }

        private Day1TransitionResult Brew(TeaSelection? selection)
        {
            if (snapshot.phase != Day1Phase.Brewing)
            {
                return Day1TransitionResult.Reject("只能在 Brewing 阶段调茶。");
            }

            if (!snapshot.observed)
            {
                return Day1TransitionResult.Reject("请先完成观察。");
            }

            if (!snapshot.conversationResolved)
            {
                return Day1TransitionResult.Reject("请先完成对话选择。");
            }

            if (snapshot.brewed)
            {
                return Day1TransitionResult.Reject("今天的茶已经调完。");
            }

            if (selection == null)
            {
                return Day1TransitionResult.Reject("缺少茶饮选择。");
            }

            TeaEvaluation evaluation;
            if (snapshot.teaPreparation != null && snapshot.teaPreparation.version != 0)
            {
                var preparation = TeaPreparationSession.Restore(catalog, snapshot.teaPreparation);
                if (preparation.Stage != TeaPreparationStage.Ready ||
                    preparation.BaseId != selection.Value.BaseId || preparation.AddonId != selection.Value.AddonId ||
                    preparation.Temperature != selection.Value.Temperature || preparation.SteepSeconds != selection.Value.SteepSeconds)
                    return Day1TransitionResult.Reject("请先完成投料、注水、盖盖子与浸泡，再奉茶。");
            }
            try
            {
                evaluation = TeaEvaluator.Evaluate(
                    catalog,
                    content.teaProfile,
                    selection.Value);
            }
            catch (ArgumentException exception)
            {
                return Day1TransitionResult.Reject("茶饮选择无效：" + exception.Message);
            }
            catch (ContentValidationException exception)
            {
                return Day1TransitionResult.Reject(exception.Message);
            }

            snapshot.brewed = true;
            snapshot.grade = evaluation.Grade;
            snapshot.selectedBaseId = selection.Value.BaseId;
            snapshot.selectedAddonId = selection.Value.AddonId;
            snapshot.temperature = selection.Value.Temperature;
            snapshot.steepSeconds = selection.Value.SteepSeconds;

            // The web leaves the custom-recipe record in the same breath as the grade
            // (main_extended.js:910 and :917 both call createRecipeRecord, :982-993), and the
            // "今天的茶已经调完" guard above is the counterpart of its refusal to brew twice
            // (:840-843), which is what keeps this one record per day.
            snapshot.todayRecipe = BuildTodayRecord(selection.Value, evaluation);
            if (snapshot.teaPreparation != null && snapshot.teaPreparation.version != 0)
            {
                var preparation = TeaPreparationSession.Restore(catalog, snapshot.teaPreparation);
                preparation.TryServe(out _);
                snapshot.teaPreparation = preparation.Capture();
            }

            ApplyFeedback(evaluation.Grade);
            snapshot.phase = Day1Phase.Feedback;
            return Day1TransitionResult.Accept("调茶评价已生成。");
        }

        /// <summary>
        /// The createRecipeRecord counterpart (长安夜话demo/js/main_extended.js:982-993). Every field
        /// is quoted from the web's own expression rather than paraphrased: the display name is
        /// <c>${tea.base.name} · ${tea.addon.name}</c>, base and addon are stored as ids, the
        /// description is the hand-written template with that day's backroom.recipeNote appended,
        /// and the effect row is the chips of the same attribute walk that produced the grade -
        /// which is why the card and the tasting result can never disagree about a number.
        /// </summary>
        private Day1RecipeRecord BuildTodayRecord(
            TeaSelection selection,
            TeaEvaluation evaluation)
        {
            // Evaluate() has already resolved both ids through TeaCatalog.Accumulate, which throws
            // for an unknown one, so neither lookup can fail on this path. The raw-id fallback
            // mirrors renderRecipeCard's (:1007) instead of trusting the reachability argument.
            var baseName = catalog.TryGetBase(selection.BaseId, out var baseEntry)
                ? baseEntry.Name
                : selection.BaseId;
            var addonName = catalog.TryGetAddon(selection.AddonId, out var addonEntry)
                ? addonEntry.Name
                : selection.AddonId;

            return new Day1RecipeRecord
            {
                name = baseName + " · " + addonName,
                @base = selection.BaseId,
                addon = selection.AddonId,
                temperature = selection.Temperature,
                steep = selection.SteepSeconds,
                desc = "第 " + snapshot.day + " 日自行调配，" + selection.Temperature +
                       "℃ 水温，浸泡 " + selection.SteepSeconds + " 秒。" +
                       content.backroom.recipeNote,
                effects = TeaEffects.Describe(evaluation.Attributes).ToArray(),
                day = snapshot.day
            };
        }

        private Day1TransitionResult ContinueFeedback()
        {
            if (snapshot.phase == Day1Phase.Feedback && content.narrative != null)
            {
                StartNarrative("post-tea", Day1Phase.Departure);
                return Day1TransitionResult.Accept("继续回应与回忆。");
            }
            if (snapshot.phase != Day1Phase.Feedback)
            {
                return Day1TransitionResult.Reject("只能在 Feedback 阶段继续。");
            }

            snapshot.phase = HasPostTeaChoices ? Day1Phase.PostTeaChoice : Day1Phase.Departure;
            snapshot.departureLineIndex = 0;
            return Day1TransitionResult.Accept(HasPostTeaChoices ? "进入茶后选择。" : "进入送客。");
        }

        private bool HasPostTeaChoices => content.conversation?.postTeaChoices?.Length > 0;

        private ConversationChoice FindPostTeaChoice(string id)
        {
            return string.IsNullOrEmpty(id) ? null : content.conversation?.postTeaChoices
                ?.FirstOrDefault(choice => choice != null && choice.id == id);
        }

        private Day1TransitionResult ChoosePostTea(string choiceId)
        {
            if (snapshot.phase != Day1Phase.PostTeaChoice || snapshot.Day != 4 ||
                !snapshot.brewed || !string.IsNullOrEmpty(snapshot.postTeaChoiceId) ||
                !string.IsNullOrEmpty(snapshot.flags.Get("sakiko_stance")))
            {
                return Day1TransitionResult.Reject("当前不能作出茶后选择。");
            }
            var choice = FindPostTeaChoice(choiceId);
            if (choice == null)
            {
                return Day1TransitionResult.Reject("未知茶后选项。");
            }
            snapshot.flags.Apply(choice.flags);
            snapshot.postTeaChoiceId = choice.id;
            ProtagonistDisposition.ApplyChoice(snapshot, choice.id);
            snapshot.identityRevealLineIndex = 0;
            snapshot.phase = Day1Phase.IdentityReveal;
            return Day1TransitionResult.Accept("茶后选择已记录。");
        }

        private Day1TransitionResult AdvanceIdentityReveal()
        {
            if (snapshot.phase != Day1Phase.IdentityReveal)
            {
                return Day1TransitionResult.Reject("只能在身份揭示阶段继续。");
            }
            var count = DayLineSequences.IdentityReveal(content, snapshot.flags, snapshot.postTeaChoiceId).Count;
            snapshot.identityRevealLineIndex++;
            if (snapshot.identityRevealLineIndex >= count)
            {
                snapshot.phase = Day1Phase.Departure;
                snapshot.departureLineIndex = 0;
            }
            return Day1TransitionResult.Accept("身份揭示推进。");
        }

        private Day1TransitionResult AdvanceDeparture()
        {
            if (snapshot.phase != Day1Phase.Departure)
            {
                return Day1TransitionResult.Reject("只能在 Departure 阶段推进送客。");
            }

            if (snapshot.departureLineIndex >= DepartureLength)
            {
                return Day1TransitionResult.Reject("送客台词已经全部显示。");
            }

            snapshot.departureLineIndex++;
            if (snapshot.departureLineIndex >= DepartureLength)
            {
                snapshot.phase = Day1Phase.DayComplete;
            }

            return Day1TransitionResult.Accept("送客推进。");
        }

        private Day1TransitionResult OpenBackroom()
        {
            if (snapshot.phase != Day1Phase.DayComplete)
            {
                return Day1TransitionResult.Reject("只能在 DayComplete 阶段进入后室。");
            }

            snapshot.phase = Day1Phase.Backroom;
            StartNarrative("before-journal", Day1Phase.Backroom);
            return Day1TransitionResult.Accept("进入后室。");
        }

        private Day1TransitionResult SaveJournal(string journalText)
        {
            if (snapshot.phase != Day1Phase.Backroom)
            {
                return Day1TransitionResult.Reject("只能在 Backroom 阶段保存手账。");
            }

            if (snapshot.journalSaved)
            {
                return Day1TransitionResult.Reject("手账已经保存，不能再修改。");
            }

            if (string.IsNullOrWhiteSpace(journalText))
            {
                return Day1TransitionResult.Reject("手账内容不能为空。");
            }

            var result = EndNight(journalText);
            return result.Accepted ? Day1TransitionResult.Accept("手账已保存。") : result;
        }

        /// <summary>
        /// state.day += 1 with resetDayInteraction on the far side (main_extended.js:1125-1145):
        /// the night's own run state goes back to the start, the character returns to the day's
        /// initial stats, and everything the campaign owes the next night stays.
        ///
        /// Three deviations, two of them for the sake of the acceptance gate. The web shows a
        /// between-days card and waits for startCurrentDay(); this build goes straight to the next
        /// night's Intro, because the transition scene is spec 3.2's other half. And the fourth
        /// night refuses instead of opening a fifth: its exit is the four-night review card
        /// (spec 3.4), and the review card is Stage 15's work.
        ///
        /// The content deviation closed with Stage 12's later-night leg. The record below still
        /// reads <c>content.title</c> and <c>content.backroom</c>, and that is the point: the caller
        /// builds this flow from the OUTGOING night's content, commits here, then takes only the
        /// incoming content's three initial stats onto the candidate's snapshot before constructing
        /// the incoming flow. So the completed night keeps the title and recipe of the day the
        /// player actually played, while <see cref="ResetNightInteraction"/> below lands on the
        /// guest who is about to arrive rather than on the one who just left. The gate event reaches
        /// this command through Day1Bootstrap, and only once the next night's content resolved.
        ///
        /// The reject wording is the flow's own default on purpose. Every other message here is a
        /// literal the matrix can quote; a new Chinese sentence in a branch no player can currently
        /// reach would move the 585-codepoint pin for a string nobody reads.
        /// </summary>
        private Day1TransitionResult CommitDayAndAdvance()
        {
            if (snapshot.phase != Day1Phase.SliceComplete || !snapshot.NightClosed)
            {
                return Day1TransitionResult.Reject(null);
            }

            if (Day1Nights.IsLastNight(snapshot))
            {
                return Day1TransitionResult.Reject(null);
            }

            snapshot.completedNights.Add(new Day1CompletedNight
            {
                day = Day1Nights.Of(snapshot),
                title = content.title,
                grade = snapshot.grade,
                journalText = snapshot.journalText,
                nightSummary = snapshot.nightSummary,
                unlockedRecipe = content.backroom?.unlockedRecipe,
                recipe = snapshot.todayRecipe?.Clone()
            });

            // The campaign marker, read off the slot class instead of written as a literal here:
            // Day1SaveSlots owns the number because it says which file on disk this snapshot
            // belongs to, and the store's copy leg tests that same number to decide whether the
            // campaign file gets written. A flow saying one thing and a store saying another is
            // the drift a shared marker cannot survive.
            snapshot.campaignSchema = Day1SaveSlots.CampaignSchemaVersion;
            snapshot.day = Day1Nights.Of(snapshot) + 1;
            ResetNightInteraction();
            // preservationFlag is the compatibility read-port D3/D6 use, not a second memory, so it
            // follows the container instead of being cleared with the rest of the day's state. The
            // plan's draft line reset it to null; Task 10's ruling drops that and re-points the
            // alias at the flag, which ResetNightInteraction deliberately leaves untouched.
            snapshot.preservationFlag = snapshot.flags.Get("day1_preservation");
            return Day1TransitionResult.Accept("下一夜已开始。");
        }

        /// <summary>
        /// resetDayInteraction (:400-421), member by member: the phase and the three line indices,
        /// the three one-shot flags, the grade, the day's tea selection, the journal draft and the
        /// conversation's choice id. The web's settings, facts, choiceFlags, customRecipes,
        /// understanding and memoryProgress are not touched, and neither are they here.
        ///
        /// The stats read from content.customer.initial rather than a constant because that is the
        /// web's line (`state.character = {...STORY.characters[content.customerId].initial}`) and
        /// it is the reason spec 3.2's four-initial table (suyo 18/82/58, eri 24/76/46, tomori
        /// 12/68/34, sakiko 8/88/72) can be self-checked on Day 1 alone.
        /// </summary>
        private void ResetNightInteraction()
        {
            snapshot.phase = Day1Phase.Intro;
            snapshot.openingLineIndex = 0;
            snapshot.conversationLineIndex = 0;
            snapshot.departureLineIndex = 0;
            snapshot.observed = false;
            snapshot.conversationResolved = false;
            snapshot.brewed = false;
            snapshot.journalSaved = false;
            snapshot.journalText = null;
            snapshot.nightSummary = null;
            snapshot.nightClosure = NightClosureState.Open;
            snapshot.grade = null;
            snapshot.selectedBaseId = null;
            snapshot.selectedAddonId = null;
            snapshot.temperature = 0;
            snapshot.steepSeconds = 0;
            snapshot.todayRecipe = null;
            snapshot.teaPreparation = null;
            snapshot.conversationChoiceId = null;
            snapshot.postTeaChoiceId = null;
            snapshot.identityRevealLineIndex = 0;

            if (content.customer?.initial != null)
            {
                snapshot.trust = content.customer.initial.trust;
                snapshot.stress = content.customer.initial.stress;
                snapshot.nostalgia = content.customer.initial.nostalgia;
            }
        }

        /// <summary>
        /// Settings are not part of the day's causality, so nothing here is gated by
        /// the phase - the web opens its settings page from any state, mid-dialogue
        /// included. The flow keeps its own copy and normalises the volume, which means
        /// a control that ever reported out of range cannot be written to disk and then
        /// refuse to load on the next boot.
        /// </summary>
        private Day1TransitionResult UpdateSettings(Day1Settings settings)
        {
            if (settings == null)
            {
                return Day1TransitionResult.Reject("缺少设置内容。");
            }

            snapshot.settings = settings.Clone();
            snapshot.settings.Normalise();
            return Day1TransitionResult.Accept("设置已更新。");
        }

        private void ApplyFeedback(string grade)
        {
            var feedback = GetFeedback(grade);
            switch (grade)
            {
                case "A":
                    ChangeStat(ref snapshot.trust, 18);
                    ChangeStat(ref snapshot.stress, -18);
                    break;
                case "B":
                    ChangeStat(ref snapshot.trust, 10);
                    ChangeStat(ref snapshot.stress, -9);
                    break;
                default:
                    ChangeStat(ref snapshot.trust, 4);
                    ChangeStat(ref snapshot.stress, -3);
                    break;
            }

            snapshot.memoryProgress = Math.Max(0, snapshot.memoryProgress + feedback.memoryGain);
            snapshot.understanding = Math.Max(
                0,
                snapshot.understanding + feedback.understandingGain);
            AddCharacterUnderstanding(feedback.understandingGain);
            ProtagonistDisposition.ApplyTeaFeedback(snapshot, grade);
            AddFacts(feedback.facts);
            snapshot.flags.Apply(feedback.flags);
        }

        private FeedbackContent GetFeedback(string grade)
        {
            var feedback = content.teaProfile.gradeFeedback;
            switch (grade)
            {
                case "A":
                    return feedback.A;
                case "B":
                    return feedback.B;
                default:
                    return feedback.C;
            }
        }

        private void ChangeStat(ref int value, int delta)
        {
            value = Math.Max(0, Math.Min(100, value + delta));
        }

        private void AddFacts(string[] facts)
        {
            if (facts == null)
            {
                return;
            }

            if (snapshot.facts == null)
            {
                snapshot.facts = new List<string>();
            }

            foreach (var fact in facts)
            {
                if (!string.IsNullOrWhiteSpace(fact) &&
                    !snapshot.facts.Contains(fact, StringComparer.Ordinal))
                {
                    snapshot.facts.Add(fact);
                }
            }
        }

        private Day1Snapshot ValidateRestored(
            Day1Snapshot restored,
            int expectedSaveSchema)
        {
            if (restored == null)
            {
                throw new ContentValidationException("Restored Day 1 snapshot must not be null.");
            }

            var copy = restored.Clone();
            if (copy.schema != expectedSaveSchema)
            {
                throw new ContentValidationException(
                    "Day 1 save schema must be " + expectedSaveSchema +
                    "; the restored snapshot carries " + copy.schema + ".");
            }

            if (!Enum.IsDefined(typeof(Day1Phase), copy.phase))
            {
                throw new ContentValidationException("Day 1 snapshot contains an invalid phase.");
            }

            if (copy.openingLineIndex < 0 ||
                copy.conversationLineIndex < 0 ||
                copy.departureLineIndex < 0 ||
                copy.trust < 0 || copy.trust > 100 ||
                copy.stress < 0 || copy.stress > 100 ||
                copy.nostalgia < 0 || copy.nostalgia > 100 ||
                copy.memoryProgress < 0 ||
                copy.understanding < 0)
            {
                throw new ContentValidationException(
                    "Day 1 snapshot contains out-of-range numeric state.");
            }

            copy.facts = copy.facts == null ? new List<string>() : new List<string>(copy.facts);
            copy.settings = copy.settings == null ? new Day1Settings() : copy.settings.Clone();
            copy.flags = copy.flags == null ? new ChoiceFlagState() : copy.flags.Clone();
            PlayerForumReply.Validate(copy.forumReplies, copy.Day);
            ValidateCinematics(copy);
            if (copy.completedNights == null)
            {
                copy.completedNights = new List<Day1CompletedNight>();
            }

            // The alias and the container are two doors onto one fact, and an old save only has
            // the first door. Backfill rather than reject: preservationFlag is what D3/D6 read and
            // it is what a pre-multi-day file wrote. When both doors already carry values this
            // branch does nothing, so the container wins and the alias is left as the file wrote
            // it. Day1FlowSequencesTests.Restore_WhenTheTwoDoorsDisagreeTheContainerWins pins
            // that choice now; spec 3.1 still states no rule for it, so that case and this
            // sentence are the record.
            if (string.IsNullOrEmpty(copy.preservationFlag))
            {
                copy.preservationFlag = null;
            }

            if (string.IsNullOrEmpty(copy.flags.Get("day1_preservation")) &&
                !string.IsNullOrEmpty(copy.preservationFlag))
            {
                copy.flags.Set("day1_preservation", copy.preservationFlag);
            }

            // A save remembers exactly the nights that ended before the night being played. The
            // recap consumes these records positionally, so accepting a short, null or reordered
            // list would defer corruption until the review screen. CommitDayAndAdvance writes one
            // record when it raises the night; hand-edited files are the only source of a mismatch.
            var expectedCompletedNightCount = Day1Nights.Of(copy) - Day1Nights.FirstNight;
            if (copy.completedNights.Count != expectedCompletedNightCount)
            {
                throw new ContentValidationException(
                    "Day 1 snapshot must contain exactly " + expectedCompletedNightCount +
                    " completed nights for the current night.");
            }

            for (var index = 0; index < copy.completedNights.Count; index++)
            {
                var completedNight = copy.completedNights[index];
                if (completedNight == null || completedNight.day != index + Day1Nights.FirstNight)
                {
                    throw new ContentValidationException(
                        "Day 1 snapshot completed nights must be non-null and ordered from Day 1.");
                }
            }

            // JsonUtility cannot tell a value it never saw from an empty object, so both a save that
            // predates the cabinet and a save with no brew yet arrive as an all-default record
            // (Day1Snapshot.cs declares the member last, so the older bytes simply stop short of
            // it). A record without a name is that case and nothing else - the name is the first
            // field createRecipeRecord writes - and it is read back as absence. Nothing is
            // synthesised to replace it, which is the same thing the web does with an empty
            // state.customRecipes: the shelf lists the unlocked recipes and has no custom card.
            if (copy.todayRecipe != null && string.IsNullOrWhiteSpace(copy.todayRecipe.name))
            {
                copy.todayRecipe = null;
            }

            if (copy.phase == Day1Phase.Feedback ||
                copy.phase == Day1Phase.PostTeaChoice ||
                copy.phase == Day1Phase.IdentityReveal ||
                copy.phase == Day1Phase.Departure ||
                copy.phase == Day1Phase.DayComplete ||
                copy.phase == Day1Phase.Backroom ||
                copy.phase == Day1Phase.SliceComplete)
            {
                if (!copy.observed ||
                    !copy.conversationResolved ||
                    !copy.brewed ||
                    string.IsNullOrEmpty(copy.grade))
                {
                    throw new ContentValidationException(
                        "A restored Feedback-or-later snapshot must be complete.");
                }
            }

            if (copy.journalFlowVersion == 0 && copy.phase == Day1Phase.SliceComplete &&
                (!copy.journalSaved || string.IsNullOrWhiteSpace(copy.journalText)))
            {
                throw new ContentValidationException(
                    "A restored SliceComplete snapshot must contain a saved journal.");
            }

            RecoverCharacterUnderstanding(copy);
            ProtagonistDisposition.RestoreOrMigrate(copy, content);
            CampaignFinale.MigrateFlowVersion(copy);
            // JsonUtility serializes a null custom object as an all-default object.
            // Only that empty cursor outside playback represents absence; meaningful
            // stale cursors still reach the strict narrative validation below.
            if (copy.phase != Day1Phase.Narrative && copy.narrativeCursor != null &&
                string.IsNullOrEmpty(copy.narrativeCursor.sequenceId) && string.IsNullOrEmpty(copy.narrativeCursor.nodeId) &&
                copy.narrativeCursor.returnPhase == Day1Phase.Intro)
                copy.narrativeCursor = null;
            NarrativeSequencePlayer.Validate(content, copy);
            Day1JournalState.RestoreOrMigrate(copy, restored, content);
            var choosing = copy.phase == Day1Phase.PostTeaChoice;
            var revealing = copy.phase == Day1Phase.IdentityReveal;
            var afterReveal = copy.phase == Day1Phase.Departure ||
                copy.phase == Day1Phase.DayComplete || copy.phase == Day1Phase.Backroom ||
                copy.phase == Day1Phase.SliceComplete;
            var hasChoice = !string.IsNullOrEmpty(copy.postTeaChoiceId);
            if (content.narrative == null && (choosing || revealing || hasChoice || copy.identityRevealLineIndex != 0 ||
                (HasPostTeaChoices && (afterReveal ||
                    !string.IsNullOrEmpty(copy.flags.Get("sakiko_stance"))))))
            {
                if (copy.Day != 4 || !HasPostTeaChoices || !copy.brewed ||
                    (!choosing && !revealing && !afterReveal))
                    throw new ContentValidationException("Invalid post-tea prerequisites.");

                if (choosing)
                {
                    if (hasChoice || copy.identityRevealLineIndex != 0 ||
                        !string.IsNullOrEmpty(copy.flags.Get("sakiko_stance")))
                        throw new ContentValidationException("Post-tea choice is already resolved.");
                }
                else
                {
                    var choice = FindPostTeaChoice(copy.postTeaChoiceId);
                    if (choice == null)
                        throw new ContentValidationException("Unknown restored post-tea choice.");
                    foreach (var name in ChoiceFlagState.Names)
                    {
                        var expected = choice.flags?.Get(name);
                        if (expected != null && !copy.flags.Matches(name, expected))
                            throw new ContentValidationException("Restored post-tea flags disagree with choice.");
                    }
                    var count = DayLineSequences.IdentityReveal(content, copy.flags, choice.id).Count;
                    if (copy.identityRevealLineIndex < 0 ||
                        (revealing ? copy.identityRevealLineIndex >= count : copy.identityRevealLineIndex != count))
                        throw new ContentValidationException("Invalid identity reveal cursor.");
                }
            }

            if (copy.phase == Day1Phase.Departure &&
                copy.departureLineIndex >= DayLineSequences.DepartureCount(content, copy.flags))
            {
                throw new ContentValidationException("Invalid departure cursor.");
            }

            ValidateTeaPreparation(copy);
            return copy;
        }
    }
}
