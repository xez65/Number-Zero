using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace NeonTeahouse.UI
{
    public sealed partial class Day1View
    {
        // Also covers serialized text in scenes made before the production copy pass.
        // Keep the legacy settings/save fields readable without exposing their old UI.
        private readonly List<GameObject> productionRemovedLabels = new List<GameObject>();
        private bool productionCopyBound;
        private static readonly HashSet<string> RemovedProductionLabels = new HashSet<string>
        {
            "PlaceholderNotice", "TipActionLabel", "TipHiddenLabel", "TipStatusNote",
            "StatusText", "DialogueProgress", "AnchorBoundary", "FeedbackMemory",
            "MenuStoryCardHint", "MenuCabinetCardHint", "MenuSettingsCardHint",
            "CabinetLocation", "CabinetHint", "StoryLocation", "StoryHint",
            "BackroomCabinetHint", "AutoSaveHint", "TipsHint"
        };

        private void ApplyProductionCopy()
        {
            if (!productionCopyBound)
            {
                productionCopyBound = true;
                foreach (var node in GetComponentsInChildren<Transform>(true))
                {
                    if (!RemovedProductionLabels.Contains(node.name)) continue;
                    productionRemovedLabels.Add(node.gameObject);
                    var text = node.GetComponent<Text>();
                    if (text != null) text.text = string.Empty;
                }
                // Baked scenes retain these literals even when their C# defaults change.
                var title = menuPanel.transform.Find("MenuHeroPanel/MenuTitle")?.GetComponent<Text>();
                if (title != null) title.text = MenuTitle;
            }
            foreach (var label in productionRemovedLabels)
                if (label != null && label.activeSelf) label.SetActive(false);
        }
    }
}
