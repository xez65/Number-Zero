using System;
using System.Collections.Generic;

namespace NeonTeahouse.Content
{
    [Serializable]
    public class DialogueLine
    {
        public string id;
        public string speakerId;
        public string speaker;
        public string text;
    }

    [Serializable]
    public class CharacterStats
    {
        public int trust;
        public int stress;
        public int nostalgia;
    }

    [Serializable]
    public class CharacterContent
    {
        public string id;
        public string name;
        public string role;
        public string portrait;
        public string portraitAlt;
        public CharacterStats initial;
        public string[] moods;

        public string Id => id;
    }

    [Serializable]
    public class DayArtContent
    {
        public string background;
        public string backgroundAlt;
        public string evidence;
        public string evidenceAlt;
        public string journal;
        public string journalAlt;
        public string transition;
        public string transitionAlt;
    }

    [Serializable]
    public class HistoricalAnchorContent
    {
        public string title;
        public string[] facts;
        public string boundary;
    }

    [Serializable]
    public class ObservationContent
    {
        public string clue;
        public string text;
        public string interpretation;
        public string[] facts;
        public int stressDelta;
        public int nostalgiaDelta;
    }

    [Serializable]
    public class ConversationChoice
    {
        public string id;
        public string label;
        public string response;
        public int understandingGain;
        public string[] facts;
        public ChoiceFlags flags;
    }

    /// <summary>
    /// The flag block a choice carries (story.js:133 flags: { day1_preservation: 'variants' }).
    /// All seven web flags are declared here so a Day 3 choice that writes tomori_accountability
    /// needs no code change; day1.json uses one of them and JsonUtility leaves the other six null,
    /// exactly as the web's Object.assign leaves them absent.
    ///
    /// Typed as string throughout, including the three boolean-valued ones: the content loader
    /// normalises a JSON true into the word "true" (Day1ContentLoader.NormaliseChoiceFlags) because
    /// JsonUtility reads a boolean token into a string field as null, and the read side has to
    /// compare the two shapes the same way. That normalisation reaches only the six flags with no
    /// type gate of their own: day1_preservation is required to be a JSON string by
    /// ValidateRequiredString before NormaliseChoiceFlags is called, so the boolean branch is
    /// unreachable for it.
    /// </summary>
    [Serializable]
    public class ChoiceFlags
    {
        public string day1_preservation;
        public string letter_status;
        public string tomori_accountability;
        public string tomori_consent_focus;
        public string tomori_resolved;
        public string sakiko_evidence_stance;
        public string sakiko_stance;

        public string Get(string name)
        {
            switch (name)
            {
                case "day1_preservation": return day1_preservation;
                case "letter_status": return letter_status;
                case "tomori_accountability": return tomori_accountability;
                case "tomori_consent_focus": return tomori_consent_focus;
                case "tomori_resolved": return tomori_resolved;
                case "sakiko_evidence_stance": return sakiko_evidence_stance;
                case "sakiko_stance": return sakiko_stance;
                default:
                    throw new ArgumentException("Unknown choice flag: " + name);
            }
        }

        public void Set(string name, string value)
        {
            switch (name)
            {
                case "day1_preservation": day1_preservation = value; break;
                case "letter_status": letter_status = value; break;
                case "tomori_accountability": tomori_accountability = value; break;
                case "tomori_consent_focus": tomori_consent_focus = value; break;
                case "tomori_resolved": tomori_resolved = value; break;
                case "sakiko_evidence_stance": sakiko_evidence_stance = value; break;
                case "sakiko_stance": sakiko_stance = value; break;
                default:
                    throw new ArgumentException(
                        "Unknown choice flag: " + name,
                        nameof(name));
            }
        }
    }

    [Serializable]
    public class ConversationContent
    {
        public string prompt;
        public DialogueLine[] previewLines;
        public ConversationChoice[] choices;
        public string postTeaPrompt;
        public ConversationChoice[] postTeaChoices;

        public IReadOnlyList<ConversationChoice> Choices => choices;
    }

    [Serializable]
    public class IdealTea
    {
        public string @base;
        public string addon;
        public int[] temperature;
        public int[] steep;
    }

    [Serializable]
    public class FeedbackContent
    {
        public string title;
        public string text;
        public string quote;
        public int memoryGain;
        public int understandingGain;
        public string[] facts;
        public ChoiceFlags flags;
    }

    [Serializable]
    public class FeedbackSet
    {
        public FeedbackContent A;
        public FeedbackContent B;
        public FeedbackContent C;
    }

    [Serializable]
    public class AttributeThreshold
    {
        public string id;
        public float value;
    }

    [Serializable]
    public class TeaRule
    {
        public string[] bases;
        public string[] addons;
        public int minTemperature;
        public int minSteep;
        public AttributeThreshold[] minAttributes;
        public AttributeThreshold[] maxAttributes;
    }

    [Serializable]
    public class TeaGrading
    {
        public TeaRule[] cRules;
        public TeaRule[] bRules;
    }

    [Serializable]
    public class TeaAttributeContent
    {
        public float focus;
        public float calm;
        public float balance;
        public float warm;
        public float memory;
        public float energy;
        public float sweet;
        public float comfort;
        public float bitter;
    }

    [Serializable]
    public class TeaProfileContent
    {
        public string preferredRecipe;
        public IdealTea ideal;
        public TeaAttributeContent targetAttributes;
        public TeaGrading grading;
        public string hint;
        public FeedbackSet gradeFeedback;
        public ConditionalDialogueLine[] feedbackVariants;
    }

    [Serializable]
    public class BackroomContent
    {
        public string journalPrompt;
        public string recapTitle;
        public string recap;
        public string clue;
        public string unlockedRecipe;
        public string recipeNote;
    }

    /// <summary>
    /// A line the web only shows under one flag value. story.js writes it as
    /// { speaker, text, when: { flag, equals } } (:236-241, :440-445, :612-617) and equals arrives
    /// in two shapes - a string ('variants') or a boolean (true) - so the loader flattens the nested
    /// object into this pair of fields and normalises the boolean into the word "true". Two fields
    /// rather than a nested class because that is the whole grammar: 32 conditions across four days,
    /// one flag name and one expected value each.
    ///
    /// A row with no when block is unconditional, which is what the web's matchesCondition returns
    /// true for (main_extended.js:144).
    /// </summary>
    [Serializable]
    public class ConditionalDialogueLine
    {
        public string speaker;
        public string text;
        public string whenFlag;
        public string whenEquals;
    }

    /// <summary>
    /// story.js:335-346 and :687-689. Unlike a beat row, a departure variant owns a list of lines
    /// and the web flat-maps them, so this type carries lines rather than one speaker/text pair -
    /// and the selector drops whole variants, never single lines inside one.
    /// </summary>
    [Serializable]
    public class DepartureVariant
    {
        public string whenFlag;
        public string whenEquals;
        public DialogueLine[] lines;
    }

    /// <summary>
    /// The card between two nights (spec 3.1: web 渲染位 = 进入次日前的过场卡). next is the label of
    /// the button that commits the night and the only Chinese the gate row will ever show: Day1View
    /// reads it from the content instead of typing a second copy, which is one of the two reasons
    /// this batch leaves the 585-codepoint glyph pin alone. day1.json carries no gate at all, so the
    /// row is not built on Day 1 (plan 0, "机制在位但隐藏").
    /// </summary>
    [Serializable]
    public class GateContent
    {
        public string title;
        public string description;
        public string next;
    }

    [Serializable]
    public class Day1Content
    {
        [NonSerialized] public FourDayNarrativeContent narrative;
        [NonSerialized] public int narrativeDay;
        public int schemaVersion;
        public int storyVersion;
        public int saveSchemaVersion;
        public DialogueLine[] prologue;
        public CharacterContent customer;
        public string title;
        public string subtitle;
        public string location;
        public string clock;
        public string description;
        public DayArtContent art;
        public HistoricalAnchorContent historicalAnchor;
        public DialogueLine[] introLines;
        public string clue;
        public ObservationContent observation;
        public ConversationContent conversation;
        public TeaProfileContent teaProfile;
        public DialogueLine[] departureLines;
        public BackroomContent backroom;

        // The five multi-day blocks, appended after backroom and all of them optional: JsonUtility
        // leaves an absent key null, and Day1ContentLoader only checks the ones that are present.
        // That is what lets one loader carry day1.json (no block) and day3.json (three of them)
        // without a per-day fork - spec 3.1's "参数化不是改名" applied to content.
        public ConditionalDialogueLine[] supportingBeatLines;
        public DepartureVariant[] departureVariants;
        public ConditionalDialogueLine[] postConversationLines;
        public DialogueLine[] identityRevealLines;
        public GateContent gate;

        public IReadOnlyList<DialogueLine> Prologue => prologue;
        public IReadOnlyList<DialogueLine> IntroLines => introLines;
        public ConversationContent Conversation => conversation;
        public CharacterContent Customer => customer;
    }
}
