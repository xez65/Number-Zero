using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace NeonTeahouse.Reconstruction
{
    public enum ReconstructionRegion
    {
        BedroomPhone,
        BedroomRoom,
        DialogueBox,
        OperationBar,
        BarCharacter,
        BarMixing,
        BarDialogue,
        BarMenu,
        RecipeBook
    }

    [Serializable]
    public sealed class ReconstructionRectSpec
    {
        public ReconstructionRegion region;
        public float x, y, width, height;

        public ReconstructionRectSpec() { }

        public ReconstructionRectSpec(ReconstructionRegion region, float x, float y, float width, float height)
        {
            this.region = region;
            this.x = x;
            this.y = y;
            this.width = width;
            this.height = height;
        }
    }

    [Serializable]
    public sealed class ReconstructionLayoutSpec
    {
        public float referenceWidth = 1920f;
        public float referenceHeight = 1080f;
        public List<ReconstructionRectSpec> regions = new List<ReconstructionRectSpec>();
    }

    public static class ReconstructionReferenceLayout
    {
        public const float Width = 1920f;
        public const float Height = 1080f;

        public static ReconstructionLayoutSpec CreateVideoLayout()
        {
            return new ReconstructionLayoutSpec
            {
                referenceWidth = Width,
                referenceHeight = Height,
                regions = new List<ReconstructionRectSpec>
                {
                    new ReconstructionRectSpec(ReconstructionRegion.BedroomPhone, 180, 90, 800, 960),
                    new ReconstructionRectSpec(ReconstructionRegion.BedroomRoom, 930, 90, 830, 575),
                    new ReconstructionRectSpec(ReconstructionRegion.DialogueBox, 930, 690, 830, 255),
                    new ReconstructionRectSpec(ReconstructionRegion.OperationBar, 930, 950, 830, 80),
                    new ReconstructionRectSpec(ReconstructionRegion.BarCharacter, 48, 80, 1007, 725),
                    new ReconstructionRectSpec(ReconstructionRegion.BarMixing, 1060, 80, 820, 740),
                    new ReconstructionRectSpec(ReconstructionRegion.BarDialogue, 48, 830, 1242, 195),
                    new ReconstructionRectSpec(ReconstructionRegion.BarMenu, 1290, 830, 590, 195),
                    new ReconstructionRectSpec(ReconstructionRegion.RecipeBook, 55, 80, 985, 715)
                }
            };
        }

        public static bool TryGet(ReconstructionLayoutSpec spec, ReconstructionRegion region, out ReconstructionRectSpec result)
        {
            if (spec != null && spec.regions != null)
            {
                for (var i = 0; i < spec.regions.Count; i++)
                {
                    if (spec.regions[i] != null && spec.regions[i].region == region)
                    {
                        result = spec.regions[i];
                        return true;
                    }
                }
            }
            result = null;
            return false;
        }
    }

    public static class ReconstructionLayoutApplier
    {
        public static RectTransform EnsureRegion(RectTransform root, ReconstructionRectSpec spec, bool addImage = true)
        {
            if (root == null || spec == null) return null;
            var existing = root.Find(spec.region.ToString()) as RectTransform;
            if (existing == null)
            {
                var child = new GameObject(spec.region.ToString(), typeof(RectTransform));
                child.transform.SetParent(root, false);
                existing = child.GetComponent<RectTransform>();
                if (addImage)
                {
                    var image = child.AddComponent<Image>();
                    image.color = new Color(1f, 1f, 1f, 0f);
                    image.raycastTarget = false;
                }
            }
            Apply(existing, spec);
            return existing;
        }

        public static void ApplyReferenceCanvas(CanvasScaler scaler, float width = ReconstructionReferenceLayout.Width, float height = ReconstructionReferenceLayout.Height)
        {
            if (scaler == null) return;
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(width, height);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
        }

        public static void Apply(RectTransform target, ReconstructionRectSpec spec, float scale = 1f)
        {
            if (target == null || spec == null) return;
            target.anchorMin = new Vector2(0f, 1f);
            target.anchorMax = new Vector2(0f, 1f);
            target.pivot = new Vector2(0f, 1f);
            target.anchoredPosition = new Vector2(spec.x * scale, -spec.y * scale);
            target.sizeDelta = new Vector2(spec.width * scale, spec.height * scale);
        }
    }
}
