using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace NeonTeahouse.UI
{
    /// <summary>Keyboard/gamepad submit places the same ingredient that a valid drag would place.</summary>
    public sealed class TeaIngredientSubmit : MonoBehaviour, ISubmitHandler
    {
        private Func<bool> allowed;
        private Action place;
        public void Configure(Func<bool> canPlace, Action onPlace) { allowed = canPlace; place = onPlace; }
        public void OnSubmit(BaseEventData eventData)
        {
            if (!isActiveAndEnabled || TeaTextInputHasFocus() || allowed?.Invoke() != true) return;
            var selected = EventSystem.current?.currentSelectedGameObject;
            if (selected == null || (selected != gameObject && !selected.transform.IsChildOf(transform))) return;
            place?.Invoke();
        }
        public static bool TeaTextInputHasFocus()
        {
            var selected = EventSystem.current?.currentSelectedGameObject;
            if (selected == null) return false;
            if (selected.GetComponentInParent<UnityEngine.UI.InputField>() != null) return true;
            // TextMeshPro is optional and is not referenced by this runtime assembly.
            // Inspect its input component only when installed, without adding an assembly dependency.
            foreach (var component in selected.GetComponentsInParent<MonoBehaviour>(true))
            {
                if (component == null) continue;
                for (var type = component.GetType(); type != null; type = type.BaseType)
                    if (type.FullName == "TMPro.TMP_InputField") return true;
            }
            return false;
        }
    }
}
