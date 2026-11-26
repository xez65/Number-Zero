using System;
using System.Collections.ObjectModel;

namespace NeonTeahouse.Content
{
    /// <summary>
    /// The web's state.choiceFlags (main_extended.js:139-141 writes it, :143-146 reads it for
    /// every conditional line). Seven names, taken from story.js verbatim: day1_preservation
    /// (:133,141), letter_status (:277,285), tomori_accountability (:426), tomori_consent_focus
    /// (:434), tomori_resolved (:474), sakiko_evidence_stance (:583,591), sakiko_stance
    /// (:600,606).
    ///
    /// Values are held as strings even where the web writes a boolean, because the read side
    /// (when.equals) has to compare against one representation. The content loader does the
    /// conversion - a JSON true becomes the word "true" - so no consumer has to know which of the
    /// two shapes a flag arrived in.
    ///
    /// tomori_resolved is written by Day 3 and read by nothing in this campaign (spec 2.2: only
    /// the epilogue and endings consume it, both out of scope), and it still has a home here
    /// because the user's ruling for the fourth night is to state that the ending is undecided -
    /// an absent field cannot be shown as "carried but unread".
    ///
    /// Day1Snapshot.preservationFlag (already written by Day1Flow.cs:249) covers the same ground
    /// as day1_preservation here. Which one derives from the other is task 6's decision and is not
    /// made in this build; until it is, the trap to avoid is code that writes one of the two and
    /// reads the other.
    /// </summary>
    [Serializable]
    public sealed class ChoiceFlagState
    {
        private static readonly string[] DeclaredNames =
        {
            "day1_preservation",
            "letter_status",
            "tomori_accountability",
            "tomori_consent_focus",
            "tomori_resolved",
            "sakiko_evidence_stance",
            "sakiko_stance"
        };

        public static readonly ReadOnlyCollection<string> Names = Array.AsReadOnly(DeclaredNames);

        public string day1_preservation;
        public string letter_status;
        public string tomori_accountability;
        public string tomori_consent_focus;
        public string tomori_resolved;
        public string sakiko_evidence_stance;
        public string sakiko_stance;

        public static bool IsKnownName(string name)
        {
            for (var index = 0; index < DeclaredNames.Length; index++)
            {
                if (string.Equals(DeclaredNames[index], name, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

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
                default: return null;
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

        /// <summary>
        /// The web's one rule, quoted: state.choiceFlags[entry.when.flag] === entry.when.equals
        /// (main_extended.js:145). A flag nobody has written yet reads as null and therefore never
        /// matches, which is how an unmade choice keeps its follow-up line off the screen instead
        /// of showing it as a default. Spec 5-4 registers this as a judgement to re-check against
        /// Day 2's content the moment it lands: if a row turns out to be "show me when unset",
        /// that is a divergence to stop and ask about, not to smooth over here.
        ///
        /// IsNullOrEmpty rather than a bare null test because this container is the save's
        /// JSON face too (task 6 appends it to Day1Snapshot), and JsonUtility does not promise a
        /// null string comes back as null. The other half of the reason is a promise rather than
        /// a present guarantee: task 2 of this stage is to make the loader reject an empty
        /// when.equals, and that check does not exist in this build yet. An empty value carries no
        /// other meaning here, so treating it as "not written" is the reading that survives either
        /// serialisation.
        /// </summary>
        public bool Matches(string name, string expected)
        {
            var actual = Get(name);
            return !string.IsNullOrEmpty(actual) &&
                string.Equals(actual, expected, StringComparison.Ordinal);
        }

        public void Apply(ChoiceFlags flags)
        {
            if (flags == null)
            {
                return;
            }

            for (var index = 0; index < DeclaredNames.Length; index++)
            {
                var value = flags.Get(DeclaredNames[index]);
                if (value != null)
                {
                    Set(DeclaredNames[index], value);
                }
            }
        }

        public ChoiceFlagState Clone()
        {
            return (ChoiceFlagState)MemberwiseClone();
        }
    }
}
