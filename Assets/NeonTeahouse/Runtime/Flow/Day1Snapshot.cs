using System;
using System.Collections.Generic;
using NeonTeahouse.Content;

namespace NeonTeahouse.Flow
{
    [Serializable]
    public sealed class Day1Snapshot
    {
        public int schema = 1;
        public Day1Phase phase = Day1Phase.Intro;
        public int openingLineIndex;
        public int conversationLineIndex;
        public int departureLineIndex;
        public int trust = 18;
        public int stress = 82;
        public int nostalgia = 58;
        public int memoryProgress;
        public int understanding;
        public bool observed;
        public bool conversationResolved;
        public bool brewed;
        public bool journalSaved;
        public string conversationChoiceId;
        public string preservationFlag;
        public string grade;
        public string selectedBaseId;
        public string selectedAddonId;
        public int temperature;
        public int steepSeconds;
        public string journalText;
        public List<string> facts = new List<string>();

        // Ordered before todayRecipe and the campaign tail. JsonUtility writes the members in
        // field order, so a save the build before the settings block wrote is exactly today's
        // JSON with this member and everything after it cut off - which is how the replay in
        // Day1SettingsTests and the PlayMode round reproduces an old save without transcribing one.
        public Day1Settings settings = new Day1Settings();

        // Added after settings for the same reason, one level down: a replay cut starts here, so
        // it also drops the campaign members this batch put after todayRecipe - later builds'
        // bytes. Day1RecipeRecordTests replays a save that predates 今日搭配 that way. The field
        // stays null until a brew is graded, and JsonUtility cannot tell a null reference from an
        // empty object, so the restore path normalises the "{}" it writes back into absence.
        public Day1RecipeRecord todayRecipe;

        // The campaign tail, four members in this order and never reordered: JsonUtility writes
        // field order, so cutting the JSON at "campaignSchema" reproduces exactly the bytes the
        // pre-multi-day build wrote. That cut is how the tests here - and the PlayMode round -
        // replay an old save instead of transcribing one.
        //
        // campaignSchema is not `schema`. The content-declared save version stays at 2 because
        // Day1ContentLoaderTests pins it to STORY.saveSchemaVersion, so bumping it would redden a
        // parity case this batch must leave alone; the campaign file therefore carries its own
        // marker (spec 3.2's "战役档自己带一个新字段"), and 0 means "no night has been committed
        // from this file yet" - which is every Day-1-only save on disk today.
        public int campaignSchema;

        // The web's mutable state.day. Initialized to 1 rather than 0 so a save without the key
        // reads as the first night even before ValidateRestored runs.
        public int day = Day1Nights.FirstNight;

        // spec 3.1's 状态层. preservationFlag above stays as the alias D3/D6 read. Two doors write
        // this container now: Day1Flow.ValidateRestored backfills the day1_preservation key from
        // the alias when a save leaves that key unset, and Day1Flow.ChooseConversation - the change
        // the plan put at 2879 for this task, now landed - writes the choice's whole flag object
        // the moment the choice is accepted.
        public ChoiceFlagState flags = new ChoiceFlagState();

        public List<Day1CompletedNight> completedNights = new List<Day1CompletedNight>();

        public string postTeaChoiceId;
        public int identityRevealLineIndex;

        // Appended fields keep earlier JSON saves and enum values compatible.
        public int characterProgressVersion;
        public List<CharacterUnderstandingRecord> characterUnderstanding = new List<CharacterUnderstandingRecord>();
        public string narrativeRevision;
        public NarrativeCursor narrativeCursor;
        public List<NarrativeChoiceRecord> narrativeChoices = new List<NarrativeChoiceRecord>();
        public List<string> readNarrativeNodes = new List<string>();
        public string endingChoice;
        public string tomoriOutcome;
        public string[] finaleMissingRequirements;
        public List<PlayerForumReply> forumReplies = new List<PlayerForumReply>();
        public List<string> unlockedCinematics = new List<string>();
        public List<string> completedCinematics = new List<string>();
        public List<string> skippedCinematics = new List<string>();
        public string pendingCinematic;

        // Append-only: missing fields in older saves are migrated from recorded choices/grades.
        public int protagonistStatsVersion;
        public int empathy;
        public int obsession;
        // 0 preserves legacy choice-first flow; 2 preserves a started two-outcome epilogue; 3 uses four outcomes.
        public int finaleFlowVersion;
        public bool epilogueCompleted;
        // Append-only. A null record is an older, parameter-based brewing session.
        public NeonTeahouse.Tea.TeaPreparationData teaPreparation;

        // Journal flow is versioned independently of the content/save schema.
        public int journalFlowVersion;
        public string campaignId;
        public NightClosureState nightClosure;
        public string nightSummary;
        public bool playerStarted;

        // Append-only v2.0 interactive gameplay fields.
        public bool openingRitualCompleted;
        public List<string> discoveredHotspotClues = new List<string>();
        public List<int> decodedRadioDays = new List<int>();
        public List<int> solvedDeductionDays = new List<int>();
        public List<string> seenModuleIntros = new List<string>();

        public string CampaignId => campaignId;
        public bool NightClosed => Day1JournalState.IsClosed(this);
        public string NightSummary => nightSummary ?? string.Empty;
        public string JournalRecordText => string.IsNullOrWhiteSpace(journalText) ? NightSummary : journalText;

        public int Memory => Math.Max(0, Math.Min(100, memoryProgress));
        public int Empathy => empathy;
        public int Obsession => obsession;
        public bool CanRevealDisposition => phase == Day1Phase.CampaignComplete;

        public int UnderstandingFor(string characterId)
        {
            var record = characterUnderstanding?.Find(x => x != null && x.characterId == characterId);
            return record == null ? 0 : record.value;
        }

        public string PostTeaChoiceId => postTeaChoiceId;
        public int IdentityRevealLineIndex => identityRevealLineIndex;

        public int Schema => schema;

        public Day1Phase Phase => phase;

        public int OpeningLineIndex => openingLineIndex;

        public int ConversationLineIndex => conversationLineIndex;

        public int DepartureLineIndex => departureLineIndex;

        public int Trust => trust;

        public int Stress => stress;

        public int Nostalgia => nostalgia;

        public int MemoryProgress => memoryProgress;

        public int Understanding => understanding;

        public bool Observed => observed;

        public bool ConversationResolved => conversationResolved;

        public bool Brewed => brewed;

        public bool JournalSaved => journalSaved;

        public string ConversationChoiceId => conversationChoiceId;

        public string PreservationFlag => preservationFlag;

        public string Grade => grade;

        public string SelectedBaseId => selectedBaseId;

        public string SelectedAddonId => selectedAddonId;

        public int Temperature => temperature;

        public int SteepSeconds => steepSeconds;

        public string JournalText => journalText;

        public Day1Settings Settings => settings;

        public Day1RecipeRecord TodayRecipe => todayRecipe;

        public int CampaignSchema => campaignSchema;

        public int Day => Day1Nights.Of(this);

        public ChoiceFlagState Flags => flags;

        public IReadOnlyList<Day1CompletedNight> CompletedNights => completedNights;

        public Day1Snapshot Clone()
        {
            var copy = (Day1Snapshot)MemberwiseClone();
            copy.facts = facts == null ? new List<string>() : new List<string>(facts);
            copy.settings = settings == null ? new Day1Settings() : settings.Clone();
            copy.todayRecipe = todayRecipe?.Clone();
            copy.teaPreparation = teaPreparation?.Clone();
            copy.characterUnderstanding = characterUnderstanding == null ? new List<CharacterUnderstandingRecord>() :
                characterUnderstanding.ConvertAll(x => x?.Clone());
            copy.narrativeCursor = narrativeCursor?.Clone();
            copy.narrativeChoices = narrativeChoices == null ? new List<NarrativeChoiceRecord>() :
                narrativeChoices.ConvertAll(x => x?.Clone());
            copy.readNarrativeNodes = readNarrativeNodes == null ? new List<string>() : new List<string>(readNarrativeNodes);
            copy.finaleMissingRequirements = finaleMissingRequirements == null ? null : (string[])finaleMissingRequirements.Clone();
            copy.flags = flags == null ? new ChoiceFlagState() : flags.Clone();
            copy.forumReplies = forumReplies == null ? new List<PlayerForumReply>() : forumReplies.ConvertAll(x => x?.Clone());
            copy.unlockedCinematics = unlockedCinematics == null ? new List<string>() : new List<string>(unlockedCinematics);
            copy.completedCinematics = completedCinematics == null ? new List<string>() : new List<string>(completedCinematics);
            copy.skippedCinematics = skippedCinematics == null ? new List<string>() : new List<string>(skippedCinematics);
            copy.discoveredHotspotClues = discoveredHotspotClues == null ? new List<string>() : new List<string>(discoveredHotspotClues);
            copy.decodedRadioDays = decodedRadioDays == null ? new List<int>() : new List<int>(decodedRadioDays);
            copy.solvedDeductionDays = solvedDeductionDays == null ? new List<int>() : new List<int>(solvedDeductionDays);
            copy.seenModuleIntros = seenModuleIntros == null ? new List<string>() : new List<string>(seenModuleIntros);

            // Element-wise, not just a new list: Day1Cabinet and the recap hand these records
            // straight to the view, and a snapshot that shared its items with the flow's copy
            // would let a render write into the save.
            if (completedNights == null)
            {
                copy.completedNights = new List<Day1CompletedNight>();
            }
            else
            {
                copy.completedNights = new List<Day1CompletedNight>(completedNights.Count);
                for (var index = 0; index < completedNights.Count; index++)
                {
                    var night = completedNights[index];
                    copy.completedNights.Add(night == null ? null : night.Clone());
                }
            }
            return copy;
        }
    }
}
