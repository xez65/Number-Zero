#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using NeonTeahouse.UI;
using TMPro;
using TMPEffects.Databases.CommandDatabase;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

namespace NeonTeahouse.ToolTrials.Editor
{
    public static class UguiToolTrialBuilder
    {
        public const string ScenePath="Assets/NeonTeahouse/ToolTrials/UguiToolTrial.unity";
        [MenuItem("Neon Teahouse/Tool Trials/Open Five Tool Trial")]
        public static void CreateScene()
        {
            AutoSliceTrialBuilder.Generate();
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var camera=new GameObject("TrialCamera",typeof(Camera)).GetComponent<Camera>();
            camera.tag="MainCamera";camera.transform.position=new Vector3(0,0,-10);
            camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.06f,.08f,.1f);
            var canvasObject=new GameObject("TrialCanvas",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
            var canvas=canvasObject.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;
            var scaler=canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution=new Vector2(1920,1080);
            scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
            new GameObject("EventSystem",typeof(EventSystem),typeof(StandaloneInputModule));
            var root=new GameObject("UguiToolTrial");canvasObject.transform.SetParent(root.transform,false);
            var trial=root.AddComponent<UguiToolTrial>();
            trial.pixelFont=AssetDatabase.LoadAssetAtPath<Font>("Assets/NeonTeahouse/Fonts/fusion-pixel-12px-mono-zh_hans.ttf");
            trial.artwork=AssetDatabase.LoadAssetAtPath<PageArtCatalog>("Assets/NeonTeahouse/PageArt/PageArtCatalog.asset");
            const string portraitPath="Assets/NeonTeahouse/ToolTrials/Generated/soyo-approved.png";
            var portraitImporter=AssetImporter.GetAtPath(portraitPath) as TextureImporter;
            portraitImporter.textureType=TextureImporterType.Sprite;portraitImporter.spriteImportMode=SpriteImportMode.Single;
            portraitImporter.alphaIsTransparency=true;portraitImporter.mipmapEnabled=false;portraitImporter.SaveAndReimport();
            trial.soyoPortrait=AssetDatabase.LoadAssetAtPath<Sprite>(portraitPath);
            trial.slicedButton=AssetDatabase.LoadAssetAtPath<Sprite>(AutoSliceTrialBuilder.ButtonSpritePath);
            trial.narrativeJson=AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/NeonTeahouse/Data/four-day-narrative.json");
            trial.forumJson=AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/NeonTeahouse/Data/street-forum.json");
            trial.commands=AssetDatabase.LoadAssetAtPath<TMPCommandDatabase>("Assets/TMPEffects/Resources/Databases/DefaultCommandDatabase.asset");
            trial.dialogueFont=Font(trial.pixelFont,trial.narrativeJson.text+trial.forumJson.text);
            if(trial.pixelFont==null||trial.artwork==null||trial.soyoPortrait==null||trial.slicedButton==null||trial.commands==null)
                throw new InvalidOperationException("Missing formal art, font, or TMPEffects resources.");
            EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene,ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("NEON_TOOL_TRIAL_SCENE_READY "+ScenePath);
        }

        private static TMP_FontAsset Font(Font source,string content)
        {
            const string path="Assets/NeonTeahouse/ToolTrials/Generated/TrialPixel.asset";
            var font=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
            if(font==null) {
                font=TMP_FontAsset.CreateFontAsset(source,12,1,GlyphRenderMode.RASTER_HINTED,2048,2048,AtlasPopulationMode.Dynamic);
                font.name="TrialPixel";font.isMultiAtlasTexturesEnabled=true;
                AssetDatabase.CreateAsset(font,path);AssetDatabase.AddObjectToAsset(font.material,font);
                foreach(var atlas in font.atlasTextures)AssetDatabase.AddObjectToAsset(atlas,font);
            }
            var characters=new string(content.Where(c=>!char.IsControl(c)).Distinct().ToArray());
            if(!font.TryAddCharacters(characters,out var missing))
                Debug.LogWarning("Trial font source lacks characters used only in JSON metadata: "+missing);
            foreach(var atlas in font.atlasTextures){atlas.filterMode=FilterMode.Point;EditorUtility.SetDirty(atlas);}
            EditorUtility.SetDirty(font);return font;
        }

        public static void Build()
        {
            CreateScene();
            var folder=Path.GetFullPath("Work/UGUIToolTrial20261026/player");
            Directory.CreateDirectory(folder);
            var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{
                scenes=new[]{ScenePath},locationPathName=Path.Combine(folder,"NeonTeahouse-ToolTrial.exe"),
                target=BuildTarget.StandaloneWindows64,options=BuildOptions.Development});
            File.WriteAllText("Work/UGUIToolTrial20261026/build-result.json",JsonUtility.ToJson(new BuildResult{
                result=report.summary.result.ToString(),warnings=(int)report.summary.totalWarnings,errors=(int)report.summary.totalErrors,
                bytes=report.summary.totalSize,unity=Application.unityVersion},true));
            if(report.summary.result!=UnityEditor.Build.Reporting.BuildResult.Succeeded)
                throw new InvalidOperationException("Tool trial build failed.");
        }
        [Serializable] private class BuildResult{public string result,unity;public int warnings,errors;public ulong bytes;}
    }
}
#endif

