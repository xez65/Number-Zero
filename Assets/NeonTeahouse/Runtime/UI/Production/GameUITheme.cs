using UnityEngine;

namespace NeonTeahouse.UI.Production
{
    /// <summary>The shared production palette and typography for the 640 x 360 interface.</summary>
    [CreateAssetMenu(menuName = "Neon Teahouse/Production UI/UI Theme")]
    public sealed class GameUITheme : ScriptableObject
    {
        public Font font;
        public Color ink = new Color32(15, 13, 19, 255);
        public Color body = new Color32(242, 234, 224, 255);
        public Color gold = new Color32(230, 168, 86, 255);
        public Color secondary = new Color32(176, 166, 155, 255);
        public Color panel = new Color32(20, 18, 24, 255);
        public Color button = new Color32(47, 39, 44, 255);
        public Color buttonIdle = new Color32(31, 27, 34, 248);
        public Color selected = new Color32(54, 43, 44, 255);
        public Color border = new Color32(108, 82, 59, 255);
        public Color neonCyan = new Color32(99, 199, 193, 255);
        public Color neonCrimson = new Color32(232, 82, 88, 255);
        public Color woodBronze = new Color32(154, 119, 82, 255);
        public Color panelTranslucent = new Color32(20, 18, 24, 238);
        public Color surfaceElevated = new Color32(31, 27, 34, 255);
        public Color cinnabar = new Color32(168, 58, 53, 255);
        public Color cinnabarHover = new Color32(196, 72, 66, 255);
        public Color ivory = new Color32(247, 240, 226, 255);
        public Color utilityIdle = new Color32(20, 18, 24, 224);
        public int bodySize = 12;
        public float lineSpacing = 1.3f;

        /// <summary>Returns the idle secondary-tile button fill, falling back safely if an unedited theme asset lacks the field.</summary>
        public Color ButtonIdleColor => buttonIdle.a > 0.01f ? buttonIdle : (Color)new Color32(31, 27, 34, 248);

        /// <summary>Returns the elevated inner card color, falling back safely for unedited theme assets.</summary>
        public Color ElevatedSurfaceColor => surfaceElevated.a > 0.01f ? surfaceElevated : (Color)new Color32(31, 27, 34, 255);

        /// <summary>Returns the Cinnabar Seal fill for the sole primary CTA per view.</summary>
        public Color CinnabarColor => cinnabar.a > 0.01f ? cinnabar : (Color)new Color32(168, 58, 53, 255);

        /// <summary>Returns the hover/focus Cinnabar fill for primary CTAs.</summary>
        public Color CinnabarHoverColor => cinnabarHover.a > 0.01f ? cinnabarHover : (Color)new Color32(196, 72, 66, 255);

        /// <summary>Returns the Parchment Ivory text color paired with Cinnabar CTAs.</summary>
        public Color IvoryColor => ivory.a > 0.01f ? ivory : (Color)new Color32(247, 240, 226, 255);

        /// <summary>Returns the quiet translucent fill for low-emphasis utility chips.</summary>
        public Color UtilityIdleColor => utilityIdle.a > 0.01f ? utilityIdle : (Color)new Color32(20, 18, 24, 224);
    }
}
