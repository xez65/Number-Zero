using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonTeahouse.UI
{
    public sealed partial class Day1View
    {
        private readonly Dictionary<string, Sprite> formalTeaLeafSprites = new Dictionary<string, Sprite>(StringComparer.Ordinal);
        private readonly Dictionary<string, Sprite> formalTeaAddonSprites = new Dictionary<string, Sprite>(StringComparer.Ordinal);
        private readonly Dictionary<string, Sprite> formalTeaCupSprites = new Dictionary<string, Sprite>(StringComparer.Ordinal);
        private Sprite formalEmptyCupSprite;

        private Sprite FormalTeaAddonSprite(string id, Sprite configured)
        {
            if (string.IsNullOrEmpty(id)) return configured;
            if (configured != null) { formalTeaAddonSprites[id] = configured; return configured; }
            if (!formalTeaAddonSprites.TryGetValue(id, out var sprite))
            {
                var key = "addon-" + id.Replace('_', '-');
                sprite = Resources.Load<Sprite>("UI/Production/TeaArt/" + key)
                    ?? pageArt?.Find("brewing", key)
                    ?? pageArt?.Find("operating", key);
                formalTeaAddonSprites[id] = sprite;
            }
            return sprite;
        }

        private Sprite FormalEmptyCupSprite(Sprite configured)
        {
            if (formalEmptyCupSprite == null)
                formalEmptyCupSprite = Resources.Load<Sprite>("UI/Production/TeaArt/cup-empty") ?? configured;
            return formalEmptyCupSprite;
        }

        private Sprite FormalBrewedCupSprite(string baseId, string addonId, Sprite fallback)
        {
            var key = FormalBrewedCupKey(baseId, addonId);
            if (!formalTeaCupSprites.TryGetValue(key, out var sprite))
            {
                sprite = Resources.Load<Sprite>("UI/Production/TeaArt/" + key);
                formalTeaCupSprites[key] = sprite;
            }
            return sprite != null ? sprite : fallback;
        }

        private static string FormalBrewedCupKey(string baseId, string addonId)
        {
            if (baseId == "white" && addonId == "aged_peel") return "recipe-aged-white";
            if (baseId == "white") return "recipe-osmanthus-white";
            if (baseId == "longjing") return "recipe-mint-longjing";
            if (baseId == "oolong") return "recipe-osmanthus-oolong";
            if (baseId == "black") return "recipe-honey-black";
            return "recipe-osmanthus-white";
        }

        // Formal page binding runs before FormalServiceActive is set. Its explicit page is the installation boundary.
        private Sprite FormalTeaLeafSprite(string id, Sprite configured)
        {
            if (IsNativeTeaLeaf(configured, id))
            { formalTeaLeafSprites[id] = configured; return configured; }
            if (!formalTeaLeafSprites.TryGetValue(id, out var sprite))
            {
                sprite = Resources.Load<Sprite>("UI/Production/TeaArt/base-" + id + "-small");
                if (!IsNativeTeaLeaf(sprite, id)) sprite = null;
                formalTeaLeafSprites[id] = sprite;
            }
            return sprite != null ? sprite : pageArt?.Find("operating", "base-" + id);
        }

        private Sprite TeaPreparationLeafSprite(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            var index = Array.IndexOf(BaseIds, id);
            if (FormalServiceActive && index >= 0)
                return FormalTeaLeafSprite(id, formalServicePage.leafIcons[index].sprite);
            return pageArt?.Find("operating", "base-" + id);
        }

        private static bool IsNativeTeaLeaf(Sprite sprite, string id)
        {
            if (sprite == null || sprite.texture == null || sprite.rect.width != 16 || sprite.rect.height != 16 ||
                sprite.texture.width != 16 || sprite.texture.height != 16) return false;
            var expected = "base-" + id + "-small";
            // Single Sprite imports may retain their earlier _0 display name; the texture identity remains stable.
            return sprite.texture.name == expected || sprite.name == expected || sprite.name == expected + "_0";
        }
    }
}
