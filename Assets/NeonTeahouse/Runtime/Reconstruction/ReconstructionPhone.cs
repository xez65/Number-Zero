using System;
using System.Collections.Generic;

namespace NeonTeahouse.Reconstruction
{
    public enum ReconstructionPhoneApp
    {
        Home,
        Messages,
        Notes,
        RecipeBook,
        Music
    }

    [Serializable]
    public sealed class ReconstructionPhoneEntry
    {
        public string id;
        public string title;
        public string body;
        public int day;
    }

    public sealed class ReconstructionPhoneState
    {
        private readonly List<ReconstructionPhoneEntry> entries = new List<ReconstructionPhoneEntry>();
        public bool IsOpen { get; private set; }
        public ReconstructionPhoneApp App { get; private set; } = ReconstructionPhoneApp.Home;
        public int SelectedIndex { get; private set; } = -1;
        public IReadOnlyList<ReconstructionPhoneEntry> Entries => entries;

        public event Action Changed;

        public void Open()
        {
            IsOpen = true;
            App = ReconstructionPhoneApp.Home;
            SelectedIndex = -1;
            Changed?.Invoke();
        }

        public void Close()
        {
            IsOpen = false;
            SelectedIndex = -1;
            Changed?.Invoke();
        }

        public void SetEntries(IEnumerable<ReconstructionPhoneEntry> values)
        {
            entries.Clear();
            if (values != null) entries.AddRange(values);
            SelectedIndex = -1;
            Changed?.Invoke();
        }

        public void OpenApp(ReconstructionPhoneApp app)
        {
            if (!IsOpen) return;
            App = app;
            SelectedIndex = -1;
            Changed?.Invoke();
        }

        public bool Select(int index)
        {
            if (!IsOpen || index < 0 || index >= entries.Count) return false;
            SelectedIndex = index;
            Changed?.Invoke();
            return true;
        }

        public void Back()
        {
            if (SelectedIndex >= 0) SelectedIndex = -1;
            else App = ReconstructionPhoneApp.Home;
            Changed?.Invoke();
        }
    }
}
