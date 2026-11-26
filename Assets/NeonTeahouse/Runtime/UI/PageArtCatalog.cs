using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonTeahouse.UI
{
    [CreateAssetMenu(menuName = "Neon Teahouse/Page Art Catalog")]
    public sealed class PageArtCatalog : ScriptableObject
    {
        [Serializable] public sealed class Entry { public string page, name; public Sprite sprite; }
        public Entry[] entries = Array.Empty<Entry>();
        public TextAsset backroomLayout;
        public TextAsset streetForum;
        public NeonTeahouse.Content.CinematicCatalog cinematics;
        private Dictionary<string, Sprite> lookup;

        public Sprite Find(string page, string name)
        {
            if (lookup == null)
            {
                lookup = new Dictionary<string, Sprite>(StringComparer.Ordinal);
                foreach (var entry in entries)
                    lookup[entry.page + "/" + entry.name] = entry.sprite;
            }
            if (lookup.TryGetValue(page + "/" + name, out var value)) return value;
            return lookup.TryGetValue("operating/" + name, out value) ? value : null;
        }

        public void InvalidateLookup() => lookup = null;
        private void OnEnable() => InvalidateLookup();
    }
}
