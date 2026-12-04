using UnityEngine;

namespace NeonTeahouse.UI.Production
{
    /// <summary>The shared production palette and typography for the 640 x 360 interface.</summary>
    [CreateAssetMenu(menuName = "Neon Teahouse/Production UI/UI Theme")]
    public sealed class GameUITheme : ScriptableObject
    {
        public Font font;
        public Color ink = new Color32(19, 23, 36, 255);
        public Color body = new Color32(234, 224, 200, 255);
        public Color gold = new Color32(229, 174, 88, 255);
        public Color secondary = new Color32(109, 155, 162, 255);
        public Color panel = new Color32(13, 16, 25, 255);
        public Color button = new Color32(76, 58, 54, 255);
        public Color buttonIdle = new Color32(24, 33, 51, 255);
        public Color selected = new Color32(76, 58, 54, 255);
        public Color border = new Color32(57, 110, 120, 255);
        public Color neonCyan = new Color32(66, 212, 206, 255);
        public Color neonCrimson = new Color32(232, 82, 88, 255);
        public Color woodBronze = new Color32(140, 107, 75, 255);
        public Color panelTranslucent = new Color32(13, 16, 25, 252);
        public Color surfaceElevated = new Color32(20, 26, 41, 255);
        public int bodySize = 12;
        public float lineSpacing = 1.3f;

        /// <summary>Returns the idle button fill, falling back safely if an unedited theme asset lacks the field.</summary>
        public Color ButtonIdleColor => buttonIdle.a > 0.01f ? buttonIdle : new Color32(24, 33, 51, 255);

        /// <summary>Returns the elevated inner card color, falling back safely for unedited theme assets.</summary>
        public Color ElevatedSurfaceColor => surfaceElevated.a > 0.01f ? surfaceElevated : new Color32(20, 26, 41, 255);
    }
}
