using System;
using System.Collections.Generic;
using Live2D.Cubism.Framework.Expression;
using Live2D.Cubism.Framework.MotionFade;
using UnityEngine;

namespace NeonTeahouse.UI
{
    [Serializable] public sealed class CharacterBehaviorBinding
    {
        public string tag;
        public string motionTag;
        public string expressionTag;
    }

    [Serializable]
    public sealed class CharacterMotionBinding
    {
        public string tag;
        public AnimationClip clip;
        public CubismFadeMotionData fade;
    }

    [Serializable]
    public sealed class CharacterExpressionBinding
    {
        public string tag;
        public CubismExpressionData expression;
    }

    [CreateAssetMenu(menuName = "Neon Teahouse/Character Model Profile")]
    public sealed class CharacterModelProfile : ScriptableObject
    {
        public string characterId;
        public string outfitId;
        [Tooltip("Optional Resources/PixelCharacters key for the authored dialogue bust. Empty keeps the original outfit catalog.")]
        public string pixelPortraitOutfit;
        public bool motionControlsExpression;
        public string speaker;
        public string customerId;
        public GameObject modelPrefab;
        public TextAsset model3Json;
        public CharacterMotionBinding[] motions = Array.Empty<CharacterMotionBinding>();
        public CharacterExpressionBinding[] expressions = Array.Empty<CharacterExpressionBinding>();
        public CharacterBehaviorBinding[] behaviors = Array.Empty<CharacterBehaviorBinding>();
        public string idleTag;
        public string listenTag;
        public string pressureTag;
        public string resolveTag;
        public string concernedTag;
        public string relievedTag;
        public CubismExpressionData neutralExpression;
        public float expressionHoldSeconds = 2f;
        public Sprite fallbackSprite;
        public Vector3 businessPosition;
        public Vector3 dialoguePosition;
        public Vector3 modelScale = Vector3.one;
        public float fallbackScaleRatio = 1f;
        public Vector3 fallbackOriginOffset;

        public bool TryGetBehavior(string tag, out CharacterBehaviorBinding binding)
        {
            binding = null;
            if (string.IsNullOrEmpty(tag) || behaviors == null) return false;
            foreach (var item in behaviors)
            {
                if (item == null || !string.Equals(item.tag, tag, StringComparison.Ordinal)) continue;
                if (binding != null) { binding = null; return false; }
                binding = item;
            }
            return binding != null;
        }

        public bool TryGetMotion(string tag, out CharacterMotionBinding binding)
        {
            binding = null;
            if (string.IsNullOrEmpty(tag) || motions == null) return false;
            foreach (var item in motions)
            {
                if (item == null || !string.Equals(item.tag, tag, StringComparison.Ordinal)) continue;
                if (binding != null) { binding = null; return false; }
                binding = item;
            }
            return binding != null;
        }

        public bool TryGetExpression(string tag, out CharacterExpressionBinding binding)
        {
            binding = null;
            if (string.IsNullOrEmpty(tag)) return false;
            // An explicit binding, including an explicit exp_ alias, takes precedence.
            if (FindExpression(tag, out binding, out var present)) return true;
            if (present) return false; // Duplicate explicit entries must not fall through.
            return tag.StartsWith("exp_", StringComparison.Ordinal) &&
                FindExpression(tag.Substring(4), out binding, out _);
        }

        private bool FindExpression(string tag, out CharacterExpressionBinding binding, out bool present)
        {
            binding = null;
            present = false;
            if (string.IsNullOrEmpty(tag) || expressions == null) return false;
            foreach (var item in expressions)
            {
                if (item == null || !string.Equals(item.tag, tag, StringComparison.Ordinal)) continue;
                if (present) { binding = null; return false; }
                present = true;
                binding = item;
            }
            return binding != null;
        }

        public IReadOnlyList<string> Validate()
        {
            var errors = new List<string>();
            if (string.IsNullOrWhiteSpace(characterId)) errors.Add("missing characterId");
            if (string.IsNullOrWhiteSpace(speaker)) errors.Add("missing speaker");
            if (modelPrefab == null) errors.Add("missing modelPrefab");
            var motionTags = new HashSet<string>(StringComparer.Ordinal);
            if (motions != null) foreach (var item in motions)
            {
                if (item == null) { errors.Add("null motion binding"); continue; }
                if (string.IsNullOrWhiteSpace(item.tag)) errors.Add("missing motion tag");
                else if (!motionTags.Add(item.tag)) errors.Add("duplicate motion tag: " + item.tag);
                if (item.clip == null) errors.Add("missing motion clip: " + item.tag);
                if (item.fade == null) errors.Add("missing motion fade: " + item.tag);
            }
            var expressionTags = new HashSet<string>(StringComparer.Ordinal);
            if (expressions != null) foreach (var item in expressions)
            {
                if (item == null) { errors.Add("null expression binding"); continue; }
                if (string.IsNullOrWhiteSpace(item.tag)) errors.Add("missing expression tag");
                else if (!expressionTags.Add(item.tag)) errors.Add("duplicate expression tag: " + item.tag);
                if (item.expression == null || item.expression.Parameters == null)
                    errors.Add("missing expression data/parameters: " + item.tag);
            }
            ValidateMotionDefault(idleTag, "idle", true, errors);
            var behaviorTags = new HashSet<string>(StringComparer.Ordinal);
            if (behaviors != null) foreach (var item in behaviors)
            {
                if (item == null) { errors.Add("null behavior binding"); continue; }
                if (!Content.CharacterBehaviorCue.IsKnownTag(item.tag) || !behaviorTags.Add(item.tag))
                    errors.Add("invalid or duplicate behavior tag: " + item.tag);
                ValidateMotionDefault(item.motionTag, "behavior " + item.tag, true, errors);
                ValidateExpressionDefault(item.expressionTag, "behavior " + item.tag, errors);
            }
            ValidateMotionDefault(listenTag, "listen", false, errors);
            ValidateMotionDefault(pressureTag, "pressure", false, errors);
            ValidateMotionDefault(resolveTag, "resolve", false, errors);
            ValidateExpressionDefault(concernedTag, "concerned", errors);
            ValidateExpressionDefault(relievedTag, "relieved", errors);
            if (neutralExpression != null &&
                (neutralExpression.Parameters == null || neutralExpression.Parameters.Length != 0))
                errors.Add("neutralExpression must have an empty Parameters array");
            if (float.IsNaN(expressionHoldSeconds) || float.IsInfinity(expressionHoldSeconds) || expressionHoldSeconds < 0)
                errors.Add("expressionHoldSeconds must be finite and nonnegative");
            return errors;
        }

        private void ValidateMotionDefault(string tag, string category, bool required, List<string> errors)
        {
            if (!required && string.IsNullOrEmpty(tag)) return;
            if (!TryGetMotion(tag, out var item) || item.clip == null || item.fade == null)
                errors.Add("invalid " + category + " motion mapping (requires clip and fade): " + tag);
        }

        private void ValidateExpressionDefault(string tag, string category, List<string> errors)
        {
            if (string.IsNullOrEmpty(tag)) return;
            if (!TryGetExpression(tag, out var item) || item.expression == null || item.expression.Parameters == null)
                errors.Add("invalid " + category + " expression mapping: " + tag);
        }
    }
}
