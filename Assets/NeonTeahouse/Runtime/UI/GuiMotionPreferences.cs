using System;
using UnityEngine;

namespace NeonTeahouse.UI
{
    /// <summary>Device accessibility preference; it is not a story flag or campaign reward.</summary>
    public static class GuiMotionPreferences
    {
        private const string PreferenceKey = "neon-teahouse.gui.reduce-motion";
        private static bool loaded, reduced;
        public static event Action Changed;
        public static bool ReducedMotion
        {
            get
            {
                if (!loaded) { reduced = PlayerPrefs.GetInt(PreferenceKey, 0) == 1; loaded = true; }
                return reduced;
            }
        }
        public static void SetReducedMotion(bool value, bool persist = true)
        {
            var changed = ReducedMotion != value;
            reduced = value; loaded = true;
            if (persist) { PlayerPrefs.SetInt(PreferenceKey, value ? 1 : 0); PlayerPrefs.Save(); }
            if (changed) Changed?.Invoke();
        }
    }
}
