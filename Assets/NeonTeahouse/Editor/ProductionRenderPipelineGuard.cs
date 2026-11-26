using System;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace NeonTeahouse.Editor
{
    /// <summary>Reject a formal Player whose camera cannot execute the Cubism pass.</summary>
    public sealed class ProductionRenderPipelineGuard : IProcessSceneWithReport
    {
        public int callbackOrder => 0;

        public void OnProcessScene(Scene scene, BuildReport report)
        {
            if (report == null || scene.path != "Assets/NeonTeahouse/Scenes/Day1VerticalSlice.unity") return;
            var pipeline = QualitySettings.renderPipeline != null
                ? QualitySettings.renderPipeline : GraphicsSettings.defaultRenderPipeline;
            if (!HasActiveCubismPass(pipeline, out var error))
                throw new BuildFailedException("Formal game renderer is invalid: " + error);
        }

        public static bool HasActiveCubismPass(RenderPipelineAsset pipeline, out string error)
        {
            error = null;
            if (pipeline == null) { error = "No render pipeline is assigned."; return false; }
            var serialized = new SerializedObject(pipeline);
            var renderers = serialized.FindProperty("m_RendererDataList");
            var index = serialized.FindProperty("m_DefaultRendererIndex");
            if (renderers == null || index == null || index.intValue < 0 || index.intValue >= renderers.arraySize)
            { error = pipeline.name + " has no valid default URP renderer."; return false; }
            var renderer = renderers.GetArrayElementAtIndex(index.intValue).objectReferenceValue;
            if (renderer == null) { error = pipeline.name + " has a missing default renderer."; return false; }
            var features = new SerializedObject(renderer).FindProperty("m_RendererFeatures");
            if (features != null)
                for (var i = 0; i < features.arraySize; i++)
                {
                    var feature = features.GetArrayElementAtIndex(i).objectReferenceValue;
                    if (feature == null || feature.GetType().Name != "CubismRenderPassFeature") continue;
                    var active = new SerializedObject(feature).FindProperty("m_Active");
                    if (active != null && active.boolValue) return true;
                }
            error = pipeline.name + " / " + renderer.name + " does not contain an active CubismRenderPassFeature.";
            return false;
        }
    }
}
