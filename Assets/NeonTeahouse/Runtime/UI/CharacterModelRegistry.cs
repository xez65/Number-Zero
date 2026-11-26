using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonTeahouse.UI
{
    [CreateAssetMenu(menuName = "Neon Teahouse/Character Model Registry")]
    public sealed class CharacterModelRegistry : ScriptableObject
    {
        public CharacterModelProfile[] characters = Array.Empty<CharacterModelProfile>();
        public CharacterModelProfile[] outfits = Array.Empty<CharacterModelProfile>();
        public TextAsset productionDirections;

        public CharacterModelProfile FindCharacter(string id, string outfitId)
        {
            var standard = FindCharacter(id);
            if (standard == null || string.IsNullOrEmpty(outfitId) || standard.outfitId == outfitId) return standard;
            CharacterModelProfile found = null;
            foreach (var item in outfits ?? Array.Empty<CharacterModelProfile>())
            {
                if (item == null || item.characterId != id || item.outfitId != outfitId) continue;
                if (found != null) return null;
                found = item;
            }
            return found ?? standard;
        }

        public CharacterModelProfile FindSpeaker(string speaker) => speaker == "乐奈" ? FindCustomer("eri") : Find(speaker, false);
        public CharacterModelProfile FindCustomer(string customerId) => Find(customerId, true);

        public CharacterModelProfile FindCharacter(string id)
        {
            CharacterModelProfile result = null;
            if (characters == null) return null;
            foreach (var item in characters)
            {
                if (item == null || item.characterId != id) continue;
                if (result != null) return null;
                result = item;
            }
            return result;
        }

        private CharacterModelProfile Find(string value, bool customer)
        {
            if (string.IsNullOrWhiteSpace(value) || characters == null) return null;
            CharacterModelProfile result = null;
            foreach (var item in characters)
            {
                if (item == null || !string.Equals(customer ? item.customerId : item.speaker,
                    value, StringComparison.Ordinal)) continue;
                if (result != null) return null;
                result = item;
            }
            return result;
        }

        public IReadOnlyList<string> Validate()
        {
            var errors = new List<string>();
            var ids = new HashSet<string>(StringComparer.Ordinal);
            var speakers = new HashSet<string>(StringComparer.Ordinal);
            var customers = new HashSet<string>(StringComparer.Ordinal);
            if (characters == null) return errors;
            foreach (var item in characters)
            {
                if (item == null) { errors.Add("null character profile"); continue; }
                foreach (var error in item.Validate()) errors.Add(item.characterId + ": " + error);
                CheckUnique(item.characterId, "characterId", ids, errors);
                CheckUnique(item.speaker, "speaker", speakers, errors);
                // Empty customer IDs are allowed for characters outside the customer roster.
                if (!string.IsNullOrWhiteSpace(item.customerId))
                    CheckUnique(item.customerId, "customerId", customers, errors);
            }
            var appearances = new HashSet<string>(StringComparer.Ordinal);
            foreach (var item in characters)
                if (item != null) appearances.Add(item.characterId + "/" + item.outfitId);
            foreach (var item in outfits ?? Array.Empty<CharacterModelProfile>())
            {
                if (item == null) { errors.Add("null outfit profile"); continue; }
                foreach (var error in item.Validate()) errors.Add(item.characterId + "/" + item.outfitId + ": " + error);
                var standard = FindCharacter(item.characterId);
                if (standard == null || standard.speaker != item.speaker || standard.customerId != item.customerId)
                    errors.Add("outfit has no matching character: " + item.characterId);
                if (string.IsNullOrEmpty(item.outfitId) || !appearances.Add(item.characterId + "/" + item.outfitId))
                    errors.Add("missing or duplicate outfit identity: " + item.characterId);
            }
            return errors;
        }

        private static void CheckUnique(string value, string category, HashSet<string> seen, List<string> errors)
        {
            if (!string.IsNullOrWhiteSpace(value) && !seen.Add(value))
                errors.Add("duplicate " + category + ": " + value);
        }
    }
}
