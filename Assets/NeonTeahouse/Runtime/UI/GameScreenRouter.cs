using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonTeahouse.UI
{
    /// <summary>Presentation visibility only. Story, saves and navigation destinations remain with Day1View.</summary>
    public sealed class GameScreenRouter : MonoBehaviour
    {
        private readonly Dictionary<GameObject, GuiPanelMotion> panels = new Dictionary<GameObject, GuiPanelMotion>();
        public bool IsAnimating
        {
            get { foreach (var pair in panels) if (pair.Key != null && pair.Key.activeInHierarchy && pair.Value.IsAnimating) return true; return false; }
        }
        public static bool IsRequestedVisible(GameObject panel)
        {
            if (panel == null) return false;
            var motion = panel.GetComponent<GuiPanelMotion>();
            return motion != null && motion.Managed ? motion.RequestedVisible : panel.activeSelf;
        }
        public void SetVisible(GameObject panel, bool visible, float duration, Action whenHidden = null)
        {
            if (panel == null) return;
            if (!panels.TryGetValue(panel, out var motion) || motion == null)
            {
                motion = GuiPanelMotion.Attach(panel);
                motion.Manage(); panels[panel] = motion;
            }
            motion.SetVisible(visible, duration, whenHidden);
        }
        public void FinishImmediately()
        {
            foreach (var pair in panels) if (pair.Key != null) pair.Value.FinishImmediately();
        }
        private void OnDisable() => FinishImmediately();
    }
}
