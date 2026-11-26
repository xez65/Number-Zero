using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Live2D.Cubism.Framework.Json;
using Live2D.Cubism.Framework.MotionFade;
using UnityEditor;
using UnityEngine;

namespace NeonTeahouse.Editor
{
    /// <summary>
    /// Batch-mode driver that registers the four Day1 soyo gesture clips
    /// (idle01, thinking01, odoodo01, bye01) into FengChuanXiang.fadeMotionList.asset
    /// by creating soyo/&lt;name&gt;.fade.asset (CubismFadeMotionData) and
    /// appending the clip's InstanceId to the list's parallel arrays.
    /// Without these entries CubismMotionLayer.CreateFadePlayingMotion logs
    /// "Not found motion from CubismFadeMotionList" and hands back a null
    /// Motion, which later NREs in CubismFadeController.OnLateUpdate. It is
    /// run via -executeMethod NeonTeahouse.Editor.FengFadeMotionRegistrar.Run
    /// and is idempotent (already-registered instance ids are skipped).
    /// </summary>
    public static class FengFadeMotionRegistrar
    {
        private const string FadeListPath =
            "Assets/Live2D/Models/FengChuanXiang/FengChuanXiang.fadeMotionList.asset";

        private const string MotionsDir = "Assets/Live2D/Models/FengChuanXiang/Motions/soyo";

        private static readonly string[] ClipNames = { "idle01", "thinking01", "odoodo01", "bye01" };

        public static void Run()
        {
            var results = new Dictionary<string, object>();
            var passed = true;
            try
            {
                var fadeList = AssetDatabase.LoadAssetAtPath<CubismFadeMotionList>(FadeListPath);
                if (fadeList == null)
                {
                    throw new Exception("fade list not found: " + FadeListPath);
                }
                if (fadeList.MotionInstanceIds == null || fadeList.CubismFadeMotionObjects == null
                    || fadeList.MotionInstanceIds.Length != fadeList.CubismFadeMotionObjects.Length)
                {
                    throw new Exception("fade list parallel arrays are null or misaligned");
                }
                results["entriesBefore"] = fadeList.MotionInstanceIds.Length;

                foreach (var clipName in ClipNames)
                {
                    var animPath = MotionsDir + "/" + clipName + ".anim";
                    var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(animPath);
                    if (clip == null)
                    {
                        throw new Exception("anim not found: " + animPath);
                    }

                    var instanceId = int.MinValue;
                    var hasInstanceId = false;
                    foreach (var clipEvent in clip.events)
                    {
                        if (clipEvent.functionName != "InstanceId")
                        {
                            continue;
                        }
                        instanceId = clipEvent.intParameter;
                        hasInstanceId = true;
                        break;
                    }
                    if (!hasInstanceId)
                    {
                        throw new Exception("InstanceId event missing on clip: " + animPath);
                    }
                    results["clip_" + clipName + "_instanceId"] = instanceId;

                    if (Array.IndexOf(fadeList.MotionInstanceIds, instanceId) >= 0)
                    {
                        results["clip_" + clipName + "_action"] = "skipped (already registered)";
                        continue;
                    }

                    var motion3JsonPath = MotionsDir + "/" + clipName + ".motion3.json";
                    var motion3JsonFullPath = Path.Combine(
                        Application.dataPath,
                        motion3JsonPath.Substring("Assets/".Length));
                    var motion3Json = CubismMotion3Json.LoadFrom(File.ReadAllText(motion3JsonFullPath));
                    if (motion3Json == null)
                    {
                        throw new Exception("motion3 failed to load: " + motion3JsonPath);
                    }

                    var fadeMotion = CubismFadeMotionData.CreateInstance(
                        motion3Json, motion3JsonPath, clip.length, false, false, null);
                    var fadeAssetPath = motion3JsonPath.Replace(".motion3.json", ".fade.asset");
                    AssetDatabase.CreateAsset(fadeMotion, fadeAssetPath);
                    if (AssetDatabase.LoadAssetAtPath<CubismFadeMotionData>(fadeAssetPath) == null)
                    {
                        throw new Exception("fade asset was not created: " + fadeAssetPath);
                    }

                    var index = fadeList.MotionInstanceIds.Length;
                    Array.Resize(ref fadeList.MotionInstanceIds, index + 1);
                    fadeList.MotionInstanceIds[index] = instanceId;
                    Array.Resize(ref fadeList.CubismFadeMotionObjects, index + 1);
                    fadeList.CubismFadeMotionObjects[index] = fadeMotion;

                    EditorUtility.SetDirty(fadeMotion);
                    results["clip_" + clipName + "_action"] = "registered";
                    results["clip_" + clipName + "_registeredAt"] = index;
                    results["clip_" + clipName + "_fadeAsset"] = fadeAssetPath;
                }

                EditorUtility.SetDirty(fadeList);
                AssetDatabase.SaveAssets();
                results["entriesAfter"] = fadeList.MotionInstanceIds.Length;
            }
            catch (Exception exception)
            {
                passed = false;
                results["error"] = exception.ToString();
            }

            results["passed"] = passed;
            results["unity_version"] = Application.unityVersion;
            results["timestamp"] = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            var jsonPath = Path.Combine(Application.dataPath, "..", "tmp", "feng-fade-registrar.json");
            Directory.CreateDirectory(Path.GetDirectoryName(jsonPath));
            File.WriteAllText(jsonPath, ToJson(results));
            Debug.Log("FengFadeMotionRegistrar result: " + ToJson(results));
            EditorApplication.Exit(passed ? 0 : 1);
        }

        private static string ToJson(Dictionary<string, object> results)
        {
            var builder = new StringBuilder("{\n");
            var first = true;
            foreach (var pair in results)
            {
                if (!first)
                {
                    builder.Append(",\n");
                }
                first = false;
                builder.Append("  \"").Append(Escape(pair.Key)).Append("\": ");
                if (pair.Value is string text)
                {
                    builder.Append('"').Append(Escape(text)).Append('"');
                }
                else if (pair.Value is bool flag)
                {
                    builder.Append(flag ? "true" : "false");
                }
                else
                {
                    builder.Append(pair.Value);
                }
            }
            builder.Append("\n}");
            return builder.ToString();
        }

        private static string Escape(string text)
        {
            return text
                .Replace("\\", "\\\\")
                .Replace("\"", "\\\"")
                .Replace("\r\n", "\\n")
                .Replace("\n", "\\n")
                .Replace("\r", "\\n");
        }
    }
}
