using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonTeahouse.UI
{
    /// <summary>Reference-counted ownership; unloading one actor cannot invalidate another's clip.</summary>
    internal sealed class PixelCharacterTextureLease : IDisposable
    {
        private sealed class Entry { public Texture2D Texture; public int References; }
        private static readonly Dictionary<string, Entry> Entries = new Dictionary<string, Entry>(StringComparer.Ordinal);
        private string path;
        public Texture2D Texture { get; private set; }
        public static int LoadedCount => Entries.Count;

        public static PixelCharacterTextureLease Acquire(string resource)
        {
            if (string.IsNullOrEmpty(resource)) return null;
            if (!Entries.TryGetValue(resource, out var entry))
            {
                var loaded = Resources.Load<Texture2D>(resource);
                if (loaded == null) return null;
                entry = new Entry { Texture = loaded };
                Entries.Add(resource, entry);
            }
            entry.References++;
            return new PixelCharacterTextureLease { path = resource, Texture = entry.Texture };
        }

        public void Dispose()
        {
            if (path == null) return;
            if (Entries.TryGetValue(path, out var entry) && --entry.References == 0)
            {
                Entries.Remove(path);
                if (entry.Texture != null) Resources.UnloadAsset(entry.Texture);
            }
            path = null;
            Texture = null;
        }
    }
}
