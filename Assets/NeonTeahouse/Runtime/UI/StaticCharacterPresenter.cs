using UnityEngine;

namespace NeonTeahouse.UI
{
    public sealed class StaticCharacterPresenter : MonoBehaviour, ICharacterPresenter
    {
        [SerializeField] private SpriteRenderer spriteRenderer;

        public void Bind(SpriteRenderer renderer)
        {
            spriteRenderer = renderer;
        }

        public bool IsReady => spriteRenderer != null;

        public void Show()
        {
            if (spriteRenderer != null)
            {
                spriteRenderer.enabled = true;
            }
        }

        public void Hide()
        {
            if (spriteRenderer != null)
            {
                spriteRenderer.enabled = false;
            }
        }

        public void PlayIdle()
        {
        }

        public void PlayGesture(CharacterGesture gesture)
        {
        }

        public void SetExpression(CharacterExpression expression)
        {
        }

        public void SetSpeaking(bool speaking)
        {
        }

        public void StopAndReset()
        {
        }
    }
}