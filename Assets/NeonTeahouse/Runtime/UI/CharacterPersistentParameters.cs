using Live2D.Cubism.Core;
using Live2D.Cubism.Framework;
using UnityEngine;

namespace NeonTeahouse.UI
{
    // Runs after expression/physics and before rendering. This is appearance state,
    // reconstructed from read story directions rather than written into story saves.
    public sealed class CharacterPersistentParameters : MonoBehaviour, ICubismUpdatable
    {
        public int ExecutionOrder => 900;
        public bool NeedsUpdateOnEditing => false;
        public bool HasUpdateController { get; set; }
        private CubismParameter highlight;
        private bool? focused;
        private string transitionKey;
        private float holdAfter;

        public void Configure(CubismModel model)
        {
            foreach (var parameter in model.Parameters)
                if (parameter.Id == "ParamEyeHighlight") highlight = parameter;
        }

        public void SetFocus(bool? value, string key, float duration)
        {
            if (value == focused && key == transitionKey) return;
            focused = value;
            transitionKey = key;
            holdAfter = string.IsNullOrEmpty(key) ? 0 : Time.time + duration;
        }

        public void OnLateUpdate()
        {
            if (!enabled || !focused.HasValue || highlight == null || Time.time < holdAfter) return;
            highlight.Value = focused.Value ? 1 : 0;
        }
    }
}
