using System;
using System.Collections.Generic;
using System.Linq;

namespace NeonTeahouse.Save
{
    public enum JournalDraftSaveOutcome { NotNeeded, Saved, Failed }

    /// <summary>Owns editable drafts without access to Flow, scores or narrative cursors.</summary>
    public sealed class JournalDraftSession
    {
        private sealed class Entry
        {
            public JournalDraftKey Key;
            public string Text, SavedText, InitialText, Error;
            public bool Saved, Dirty, AttemptedIdleSave;
            public float IdleSeconds;
        }
        private readonly IJournalDraftStore store;
        private readonly Func<string, bool> ensureCampaignRecoverable;
        private readonly Dictionary<string, Entry> entries = new Dictionary<string, Entry>(StringComparer.Ordinal);
        private Entry current;
        private bool autoSave = true;

        public JournalDraftSession(IJournalDraftStore store, Func<string, bool> ensureCampaignRecoverable = null)
        {
            this.store = store ?? throw new ArgumentNullException(nameof(store));
            this.ensureCampaignRecoverable = ensureCampaignRecoverable;
        }
        public JournalDraftKey Key => current?.Key;
        public string Text => current?.Text ?? string.Empty;
        public bool CurrentDirty => current != null && current.Dirty;
        public bool HasSavedCopy => current != null && current.Saved;
        public bool HasUnsavedChanges => entries.Values.Any(entry => entry.Dirty);
        public string LastError => current?.Error;
        public uint Revision { get; private set; }
        public bool AutoSave => autoSave;

        public void SetAutoSave(bool enabled)
        {
            if (enabled == autoSave) return;
            autoSave = enabled;
            foreach (var entry in entries.Values) { entry.IdleSeconds = 0; entry.AttemptedIdleSave = false; }
            Revision++;
        }

        public void Bind(JournalDraftKey key, string initialText = null)
        {
            if (key == null) throw new ArgumentNullException(nameof(key));
            if (current?.Key.CacheKey == key.CacheKey) return;
            FlushOnLeave(out _);
            if (!entries.TryGetValue(key.CacheKey, out current))
            {
                current = new Entry { Key = key, Text = initialText ?? string.Empty,
                    InitialText = initialText ?? string.Empty };
                if (store.TryLoad(key, out var record, out var error))
                {
                    current.Text = current.SavedText = record.text;
                    current.Saved = true;
                }
                else current.Error = error;
                entries.Add(key.CacheKey, current);
            }
            Revision++;
        }

        public void Edit(string text)
        {
            if (current == null) throw new InvalidOperationException("Bind a campaign and day before editing a journal.");
            text = text ?? string.Empty;
            if (current.Text == text) return;
            current.Text = text;
            current.Dirty = text != (current.Saved ? current.SavedText : current.InitialText);
            current.IdleSeconds = 0;
            current.AttemptedIdleSave = false;
            current.Error = null;
            Revision++;
        }

        /// <summary>Reads another day's note without switching the editor or writing progress.</summary>
        public string ReadText(JournalDraftKey key, string fallback, out string error)
        {
            if (key == null) throw new ArgumentNullException(nameof(key));
            error = null;
            if (entries.TryGetValue(key.CacheKey, out var entry)) return entry.Text;
            return store.TryLoad(key, out var record, out error) ? record.text : fallback ?? string.Empty;
        }

        public JournalDraftSaveOutcome Tick(float unscaledSeconds)
        {
            if (current == null || !autoSave || !current.Dirty || current.AttemptedIdleSave)
                return JournalDraftSaveOutcome.NotNeeded;
            if (float.IsNaN(unscaledSeconds) || float.IsInfinity(unscaledSeconds) || unscaledSeconds < 0)
                throw new ArgumentOutOfRangeException(nameof(unscaledSeconds));
            current.IdleSeconds += unscaledSeconds;
            if (current.IdleSeconds < 1f) return JournalDraftSaveOutcome.NotNeeded;
            current.AttemptedIdleSave = true;
            return Save(current, out _) ? JournalDraftSaveOutcome.Saved : JournalDraftSaveOutcome.Failed;
        }

        public bool TrySaveCurrent(out string error)
        {
            error = null;
            return current == null || Save(current, out error);
        }

        public bool TrySaveAll(out string error)
        {
            error = null;
            foreach (var entry in entries.Values.Where(entry => entry.Dirty))
                if (!Save(entry, out error)) return false;
            return true;
        }

        public bool FlushOnLeave(out string error)
        {
            error = null;
            return current == null || !autoSave || !current.Dirty || Save(current, out error);
        }

        public bool FlushOnNormalExit(out string error)
        {
            error = null;
            return !autoSave || TrySaveAll(out error);
        }

        private bool Save(Entry entry, out string error)
        {
            error = null;
            try
            {
                if (ensureCampaignRecoverable != null && !ensureCampaignRecoverable(entry.Key.CampaignId))
                    throw new InvalidOperationException("The current campaign could not be retained for draft recovery.");
                store.Save(entry.Key, entry.Text);
                entry.SavedText = entry.Text;
                entry.Saved = true;
                entry.Dirty = false;
                entry.Error = null;
                entry.IdleSeconds = 0;
                Revision++;
                return true;
            }
            catch (Exception failure)
            {
                entry.Error = error = failure.Message;
                // Do not replace the saved baseline or clear the unsaved input on failure.
                Revision++;
                return false;
            }
        }

        public void DiscardAllChanges()
        {
            foreach (var entry in entries.Values)
            {
                entry.Text = entry.Saved ? entry.SavedText : entry.InitialText;
                entry.Dirty = false;
                entry.Error = null;
                entry.IdleSeconds = 0;
                entry.AttemptedIdleSave = false;
            }
            Revision++;
        }
    }
}
