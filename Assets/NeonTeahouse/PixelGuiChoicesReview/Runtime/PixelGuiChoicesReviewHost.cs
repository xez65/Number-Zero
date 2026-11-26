using TMPro;
using UnityEngine;

namespace NeonTeahouse.PixelGui
{
    // Navigation.Awake starts on menu and deactivates choices before its Awake can run.
    [DefaultExecutionOrder(100)]
    public sealed class PixelGuiChoicesReviewHost : MonoBehaviour
    {
        public PixelGuiNextReviewController navigation;
        public PixelGuiChoicesReviewController choices;
        public TMP_Text receptionBody;

        void Awake()
        {
            choices.Initialize(navigation, receptionBody);
            navigation.ShowPage("choices");
        }
    }
}
