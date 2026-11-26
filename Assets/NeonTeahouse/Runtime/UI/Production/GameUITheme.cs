using UnityEngine;

namespace NeonTeahouse.UI.Production
{
    /// <summary>The shared production palette and typography for the 640 x 360 interface.</summary>
    [CreateAssetMenu(menuName = "Neon Teahouse/Production UI/UI Theme")]
    public sealed class GameUITheme : ScriptableObject
    {
        public Font font;
        public Color ink = new Color32(23, 26, 36, 255);
        public Color body = new Color32(230, 215, 180, 255);
        public Color gold = new Color32(214, 162, 87, 255);
        public Color secondary = new Color32(94, 125, 130, 255);
        public Color panel = new Color32(23, 26, 36, 255);
        public Color button = new Color32(85, 65, 59, 255);
        public Color selected = new Color32(85, 65, 59, 255);
        public Color border = new Color32(94, 125, 130, 255);
        public int bodySize = 12;
        public float lineSpacing = 1.3f;
    }
}
