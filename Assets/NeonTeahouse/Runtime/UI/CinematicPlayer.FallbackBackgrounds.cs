using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonTeahouse.UI
{
    public sealed partial class CinematicPlayer
    {
        // Only pages actually shown are loaded. Null results are cached too, so a missing
        // optional image cannot cause repeated Resources.Load calls on every Sync.
        private readonly Dictionary<string, Sprite> fallbackBackgroundCache =
            new Dictionary<string, Sprite>(StringComparer.Ordinal);

        private Sprite FallbackBackgroundForPage()
        {
            var ids = active?.fallbackBackgroundIds;
            var id = ids != null && fallbackIndex >= 0 && fallbackIndex < ids.Length ? ids[fallbackIndex] : null;
            var page = LoadFallbackBackground(id);
            // Always return the cue's original image on an absent/broken page, never the
            // previous page's image. Old catalogs without the field keep their old backdrop.
            return page != null ? page : resolvedIllustration != null ? resolvedIllustration :
                LoadFallbackBackground("bg-teahouse-current");
        }

        private Sprite LoadFallbackBackground(string id)
        {
            if (string.IsNullOrWhiteSpace(id)) return null;
            if (!fallbackBackgroundCache.TryGetValue(id, out var sprite))
            {
                sprite = Resources.Load<Sprite>("NarrativeBackgrounds/" + id);
                fallbackBackgroundCache.Add(id, sprite);
            }
            return sprite;
        }
    }
}
