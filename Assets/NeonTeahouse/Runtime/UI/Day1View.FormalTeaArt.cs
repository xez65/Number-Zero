using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonTeahouse.UI
{
    public sealed partial class Day1View
    {
        private readonly Dictionary<string, Sprite> formalTeaLeafSprites = new Dictionary<string, Sprite>(StringComparer.Ordinal);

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
