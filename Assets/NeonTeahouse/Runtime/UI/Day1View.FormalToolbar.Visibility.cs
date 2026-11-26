using System.Collections.Generic;
using UnityEngine;

namespace NeonTeahouse.UI
{
    public sealed partial class Day1View
    {
        private readonly Dictionary<GameObject, bool> formalPageToolbarVisibility = new Dictionary<GameObject, bool>();

        private void RefreshFormalToolbarVisibility()
        {
            // Keep one owner for old-toolbar visibility across all installed full-page layouts.
            // An uninstalled scene does not enter this branch, and each original active state is restored.
            var hidden = HasFormalJournal && backroomPanel != null && backroomPanel.activeInHierarchy ||
                HasFormalCabinet && cabinetPanel != null && cabinetPanel.activeInHierarchy ||
                HasFormalRecap && storyPanel != null && storyPanel.activeInHierarchy || FormalBackroomOwnsNavigation || FormalSummaryOwnsNavigation;
            if (hidden)
            {
                foreach (var control in new Component[] { topMenuButton, topSaveButton, topResetButton, settingsButton, saveStateText })
                {
                    if (control == null) continue;
                    if (!formalPageToolbarVisibility.ContainsKey(control.gameObject)) formalPageToolbarVisibility.Add(control.gameObject, control.gameObject.activeSelf);
                    control.gameObject.SetActive(false);
                }
                return;
            }
            foreach (var entry in formalPageToolbarVisibility) if (entry.Key != null) entry.Key.SetActive(entry.Value);
            formalPageToolbarVisibility.Clear();
        }
    }
}
