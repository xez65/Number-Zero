using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace NeonTeahouse.UI
{
    /// <summary>
    /// Displays static differential anime illustration portraits loaded from Resources/StaticPortraits/.
    /// Intentionally contains zero Update loop, zero breathing animation, zero blink/lip-flap loops,
    /// and zero Spine runtime dependencies.
    /// </summary>
    [DisallowMultipleComponent, RequireComponent(typeof(RectTransform))]
    public sealed class StaticPortraitActor : MonoBehaviour
    {
        private const string ResourceRoot = "StaticPortraits/";
        private const string DefaultVariant = "neutral";

        private static readonly Dictionary<string, TextureEntry> TextureCache = new Dictionary<string, TextureEntry>(StringComparer.Ordinal);

        private sealed class TextureEntry
        {
            public Texture2D Texture;
            public int RefCount;
        }

        private RawImage portraitImage;
        private string characterId;
        private string outfitKey;
        private string currentVariant;
        private string activeResourcePath;

        public string CharacterId => characterId;
        public string Outfit => outfitKey;
        public string CurrentVariant => currentVariant;
        public bool Ready => portraitImage != null && portraitImage.texture != null;

        public bool Bind(string charId, string staticOutfitKey)
        {
            if (string.IsNullOrEmpty(staticOutfitKey)) return false;
            if (Ready && string.Equals(characterId, charId, StringComparison.Ordinal) &&
                string.Equals(outfitKey, staticOutfitKey, StringComparison.Ordinal))
            {
                return true;
            }

            ReleaseTexture();
            characterId = charId;
            outfitKey = staticOutfitKey;
            currentVariant = null;
            EnsureImage();
            return SetVariant(DefaultVariant);
        }

        public bool SetVariant(string variant)
        {
            if (string.IsNullOrEmpty(outfitKey)) return false;
            EnsureImage();
            var normalized = string.IsNullOrEmpty(variant) ? DefaultVariant : variant;
            if (string.Equals(currentVariant, normalized, StringComparison.Ordinal) &&
                portraitImage != null && portraitImage.texture != null)
            {
                return true;
            }

            var targetPath = ResourceRoot + outfitKey + "/" + normalized;
            var texture = AcquireTexture(targetPath);
            if (texture == null && !string.Equals(normalized, DefaultVariant, StringComparison.Ordinal))
            {
                normalized = DefaultVariant;
                targetPath = ResourceRoot + outfitKey + "/" + normalized;
                texture = AcquireTexture(targetPath);
            }

            if (texture == null) return false;

            if (!string.IsNullOrEmpty(activeResourcePath) &&
                !string.Equals(activeResourcePath, targetPath, StringComparison.Ordinal))
            {
                ReleaseTexture();
            }
            else if (string.Equals(activeResourcePath, targetPath, StringComparison.Ordinal))
            {
                // Release duplicate increment from AcquireTexture above.
                DecrementRef(targetPath);
            }

            activeResourcePath = targetPath;
            currentVariant = normalized;
            portraitImage.texture = texture;
            portraitImage.color = Color.white;
            portraitImage.enabled = true;
            return true;
        }

        public bool ApplyCue(string motionTag, string expressionTag, CharacterExpression fallbackExpression)
        {
            var resolved = ResolveVariant(expressionTag);
            if (string.IsNullOrEmpty(resolved)) resolved = ResolveVariant(motionTag);
            if (string.IsNullOrEmpty(resolved))
            {
                if (fallbackExpression == CharacterExpression.Concerned) resolved = "sad";
                else if (fallbackExpression == CharacterExpression.Relieved) resolved = "smile";
                else resolved = DefaultVariant;
            }
            return SetVariant(resolved);
        }

        public void SetSpeaking(bool speaking)
        {
            // Static differential mode intentionally suppresses lip-flap and speaking motion.
        }

        public static string ResolveVariant(string rawTag)
        {
            if (string.IsNullOrEmpty(rawTag)) return null;
            var tag = rawTag.ToLowerInvariant();
            if (ContainsAny(tag, "angry", "tense", "pressure", "rage")) return "angry";
            if (ContainsAny(tag, "surprised", "surprise", "shock", "gasp", "odoodo")) return "surprised";
            if (ContainsAny(tag, "sad", "hurt", "cry", "tear", "concerned", "fatigued", "tea-grade-c", "tea-grade-b", "defocused")) return "sad";
            if (ContainsAny(tag, "determined", "kime", "resolve", "firm")) return "determined";
            if (ContainsAny(tag, "serious", "grave", "strict", "cold", "focus")) return "serious";
            if (ContainsAny(tag, "wry_smile", "wry", "tilt", "smirk")) return "tilt";
            if (ContainsAny(tag, "smile", "warm", "happy", "relieved", "tea-grade-s", "tea-grade-a")) return "smile";
            if (ContainsAny(tag, "thinking", "think", "hesitate", "listen", "ponder", "look_around")) return "thinking";
            if (ContainsAny(tag, "bye", "farewell", "nod", "depart")) return "bye";
            if (ContainsAny(tag, "neutral", "idle", "setup")) return DefaultVariant;
            return null;
        }

        private static bool ContainsAny(string text, params string[] tokens)
        {
            for (var i = 0; i < tokens.Length; i++)
            {
                if (text.IndexOf(tokens[i], StringComparison.Ordinal) >= 0) return true;
            }
            return false;
        }

        private void EnsureImage()
        {
            if (portraitImage != null) return;
            var child = transform.Find("StaticPortraitImage");
            GameObject imageObject;
            if (child != null)
            {
                imageObject = child.gameObject;
                portraitImage = imageObject.GetComponent<RawImage>();
                if (portraitImage == null) portraitImage = imageObject.AddComponent<RawImage>();
            }
            else
            {
                imageObject = new GameObject("StaticPortraitImage", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
                imageObject.transform.SetParent(transform, false);
                portraitImage = imageObject.GetComponent<RawImage>();
            }
            var rect = portraitImage.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            portraitImage.raycastTarget = false;
            portraitImage.color = Color.white;
        }

        private static Texture2D AcquireTexture(string resourcePath)
        {
            if (TextureCache.TryGetValue(resourcePath, out var existing) && existing.Texture != null)
            {
                existing.RefCount++;
                return existing.Texture;
            }
            var loaded = Resources.Load<Texture2D>(resourcePath);
            if (loaded == null) return null;
            TextureCache[resourcePath] = new TextureEntry { Texture = loaded, RefCount = 1 };
            return loaded;
        }

        private static void DecrementRef(string resourcePath)
        {
            if (string.IsNullOrEmpty(resourcePath)) return;
            if (!TextureCache.TryGetValue(resourcePath, out var entry)) return;
            entry.RefCount--;
            if (entry.RefCount <= 0)
            {
                TextureCache.Remove(resourcePath);
                if (entry.Texture != null) Resources.UnloadAsset(entry.Texture);
            }
        }

        private void ReleaseTexture()
        {
            if (portraitImage != null)
            {
                portraitImage.texture = null;
                portraitImage.enabled = false;
            }
            if (!string.IsNullOrEmpty(activeResourcePath))
            {
                var path = activeResourcePath;
                activeResourcePath = null;
                DecrementRef(path);
            }
            currentVariant = null;
        }

        private void OnEnable()
        {
            if (!string.IsNullOrEmpty(outfitKey) && (portraitImage == null || portraitImage.texture == null))
            {
                var target = string.IsNullOrEmpty(currentVariant) ? DefaultVariant : currentVariant;
                SetVariant(target);
            }
        }

        private void OnDestroy()
        {
            ReleaseTexture();
        }
    }
}
