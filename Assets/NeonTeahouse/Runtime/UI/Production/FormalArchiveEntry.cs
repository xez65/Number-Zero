using NeonTeahouse.Flow;
using UnityEngine;

namespace NeonTeahouse.UI.Production
{
    /// <summary>Variable-height presentation of already-filtered recipe or transcript data.</summary>
    public sealed class FormalArchiveEntry : MonoBehaviour
    {
        public UnityEngine.UI.Text title, body, ingredients, brewMeta, effects;
        public UnityEngine.UI.Image art;
        public bool Validate() => title != null && body != null && ingredients != null && brewMeta != null && effects != null;

        public void Present(RecipeCardViewData card, Sprite sprite)
        {
            gameObject.name = "RecipeCard";
            Set(title, card.Title + (card.IsToday ? Day1View.CabinetDailySuffix : ""));
            Set(body, card.Description); Set(ingredients, card.IngredientText); Set(brewMeta, card.BrewMeta);
            Set(effects, FormalRecipeEffects.Describe(card.Effects));
            if (art != null) { art.sprite = sprite; art.preserveAspect = true; art.gameObject.SetActive(sprite != null); }
        }

        public void Present(Day1StoryRow row)
        {
            gameObject.name = row.Transcript ? "TranscriptEntry" : "StoryEntry";
            Set(title, row.Title); Set(body, row.Body); Set(ingredients, row.Transcript ? "" : row.Clue);
            Set(brewMeta, row.Transcript ? "" : "第 " + row.Day + " 日"); Set(effects, "");
            if (art != null) art.gameObject.SetActive(false);
            // The data owner has already replaced unseen content with the locked copy.
            // Keep text contrast, and convey a locked row through its existing body text.
        }

        private static void Set(UnityEngine.UI.Text text, string value)
        { text.text = value ?? ""; text.gameObject.SetActive(!string.IsNullOrEmpty(value)); }
    }
}
