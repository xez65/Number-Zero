using System;

namespace NeonTeahouse.Content
{
    /// <summary>Authored direction only; never grants progress or changes story facts.</summary>
    [Serializable] public sealed class CharacterBehaviorCue
    {
        public string targetId;
        public string tag;

        public static bool IsKnownTag(string value)
        {
            switch (value)
            {
                case "idle": case "listen": case "think": case "hesitate": case "tense":
                case "resolve": case "warm": case "sad": case "surprised": case "farewell":
                case "freeze": case "breath_catch": case "pain_restraint": case "embarrassed":
                case "wry_smile": case "tired_smile": case "hand_tremble": case "tears_fall":
                case "recover_tears": case "inhale_aroma": case "bitter_taste": case "look_back":
                case "guilt": case "cup_hold": case "cup_tremble": case "focus_lost": case "focus_return":
                    return true;
                default: return false;
            }
        }

        public static bool IsKnownCharacter(string value) => value == "taki" || value == "anon" ||
            value == "suyo" || value == "eri" || value == "tomori" || value == "sakiko";

        public static CharacterBehaviorCue Normalize(CharacterBehaviorCue cue)
        {
            // JsonUtility materializes an absent inline class as an object with empty fields.
            if (cue == null || string.IsNullOrEmpty(cue.targetId) && string.IsNullOrEmpty(cue.tag)) return null;
            cue.Validate();
            return cue;
        }

        public void Validate()
        {
            if (!IsKnownTag(tag) || !IsKnownCharacter(targetId))
                throw new ContentValidationException("Invalid character behavior: " + targetId + "/" + tag);
        }
    }
}
