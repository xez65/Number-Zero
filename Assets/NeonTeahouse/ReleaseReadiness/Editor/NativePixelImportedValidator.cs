using System;
using System.Collections.Generic;
using System.IO;
using NeonTeahouse.UI;
using UnityEditor;
using UnityEngine;

namespace NeonTeahouse.ReleaseReadiness.Editor
{
    /// <summary>Checks the actual imported texture dimensions and parsed runtime rectangles.</summary>
    public static class NativePixelImportedValidator
    {
        [Serializable] private sealed class Result
        {
            public string utc;
            public int outfits, clips, frames, expressionMappings;
            public string[] failures;
        }

        public static string Validate()
        {
            if (EditorApplication.isPlaying || PixelCharacterPortrait.LoadedTextureCount != 0)
                throw new InvalidOperationException("Run imported asset validation only with owned character playback stopped.");
            var result = new Result { utc = DateTime.UtcNow.ToString("o") };
            var failures = new List<string>();
            var root = "Assets/NeonTeahouse/PixelCharacters/Resources/PixelCharacters";
            foreach (var catalogPath in Directory.GetFiles(root, "catalog.json", SearchOption.AllDirectories))
            {
                var catalog = JsonUtility.FromJson<PixelCharacterCatalog>(File.ReadAllText(catalogPath));
                result.outfits++;
                result.expressionMappings += catalog.expressions.Length;
                foreach (var reference in catalog.clips)
                {
                    TextAsset text = null;
                    Texture2D body = null, overlay = null;
                    try
                    {
                        text = Resources.Load<TextAsset>(reference.resource);
                        if (text == null) { failures.Add(reference.resource + ": missing clip"); continue; }
                        var clip = JsonUtility.FromJson<PixelCharacterClip>(text.text);
                        body = Resources.Load<Texture2D>(clip.bodyTexture);
                        overlay = Resources.Load<Texture2D>(clip.overlayTexture);
                        result.clips++;
                        result.frames += clip.frames.Length;
                        if (!PixelCharacterPortrait.RegionsFit(clip, body, overlay))
                            failures.Add(reference.resource + ": rectangle outside actual imported texture");
                        if (body == null || overlay == null || body.filterMode != FilterMode.Point || overlay.filterMode != FilterMode.Point)
                            failures.Add(reference.resource + ": missing texture or incorrect pixel sampling");
                        if (reference.view != "back")
                            foreach (var mapping in catalog.expressions)
                                if (clip.frames[0].FindFace(mapping.state) == null)
                                    failures.Add(reference.resource + ": expression missing " + mapping.tag);
                    }
                    finally
                    {
                        if (text != null) Resources.UnloadAsset(text);
                        if (body != null) Resources.UnloadAsset(body);
                        if (overlay != null) Resources.UnloadAsset(overlay);
                    }
                }
            }
            result.failures = failures.ToArray();
            var report = JsonUtility.ToJson(result, true);
            File.WriteAllText("Work/PixelCharacters20261113/native-imported-validation-20261114.json", report);
            return report;
        }
    }
}
