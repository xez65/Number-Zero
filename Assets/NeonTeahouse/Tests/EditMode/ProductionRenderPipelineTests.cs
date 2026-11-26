using NeonTeahouse.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace NeonTeahouse.Tests
{
    public sealed class ProductionRenderPipelineTests
    {
        [Test]
        public void ActiveQualityPipelineContainsAnActiveCubismPass()
        {
            var pipeline = QualitySettings.renderPipeline != null
                ? QualitySettings.renderPipeline : GraphicsSettings.defaultRenderPipeline;
            Assert.That(ProductionRenderPipelineGuard.HasActiveCubismPass(pipeline, out var error), Is.True, error);
        }

        [Test]
        public void WindowsDefaultQualityPipelineContainsAnActiveCubismPass()
        {
            var settings = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset")[0]);
            var matched = System.Text.RegularExpressions.Regex.Match(
                System.IO.File.ReadAllText("ProjectSettings/QualitySettings.asset"), @"(?m)^\s+Standalone:\s*(\d+)\s*$");
            Assert.That(matched.Success, Is.True, "The standalone default quality must be explicit.");
            var windowsIndex = int.Parse(matched.Groups[1].Value);
            var quality = settings.FindProperty("m_QualitySettings").GetArrayElementAtIndex(windowsIndex);
            var pipeline = quality.FindPropertyRelative("customRenderPipeline").objectReferenceValue as RenderPipelineAsset;
            if (pipeline == null) pipeline = GraphicsSettings.defaultRenderPipeline;
            Assert.That(ProductionRenderPipelineGuard.HasActiveCubismPass(pipeline, out var error), Is.True, error);
        }

        [Test]
        public void IndependentUiOnlyPipelineIsRejectedForTheFormalGame()
        {
            var pipeline = AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>(
                "Assets/NeonTeahouse/PixelGuiChoicesReview/Rendering/ChoicesPipeline.asset");
            Assert.That(ProductionRenderPipelineGuard.HasActiveCubismPass(pipeline, out var error), Is.False);
            Assert.That(error, Does.Contain("CubismRenderPassFeature"));
        }

        [Test]
        public void FormalPipelineUsesAnAlphaCapableLowDynamicRangeBuffer()
        {
            // Cubism copies the camera color format into its temporary textures. URP's
            // 32-bit HDR format can omit alpha on standalone cameras, making transparent
            // pixels opaque when its final composite covers the narrative background.
            var pipeline = AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>(
                "Assets/NeonTeahouse/Settings/URP-Asset.asset");
            Assert.That(pipeline, Is.Not.Null);
            Assert.That(new SerializedObject(pipeline).FindProperty("m_SupportsHDR").boolValue, Is.False,
                "The formal 2D pipeline must retain alpha through Cubism's offscreen composite.");
        }
    }
}
