using UnityEngine;
using UnityEngine.Rendering;

namespace NeonTeahouse.PixelGui
{
    /// <summary>The two-camera review pipeline exists only for this running review scene.</summary>
    [DefaultExecutionOrder(-10000)]
    public sealed class PixelGuiChoicesPipelineScope : MonoBehaviour
    {
        public RenderPipelineAsset pipeline;
        private RenderPipelineAsset previous;
        private bool applied;

        private void OnEnable()
        {
            if (!Application.isPlaying || pipeline == null || applied) return;
            previous = QualitySettings.renderPipeline;
            QualitySettings.renderPipeline = pipeline;
            applied = true;
        }

        private void OnDisable()
        {
            if (!applied) return;
            // Another scene or explicit user action may have taken ownership since then.
            if (QualitySettings.renderPipeline == pipeline) QualitySettings.renderPipeline = previous;
            applied = false;
        }
    }
}
