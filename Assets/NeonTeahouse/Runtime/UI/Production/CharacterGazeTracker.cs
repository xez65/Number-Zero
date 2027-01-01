using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace NeonTeahouse.UI.Production
{
    /// <summary>
    /// Smoothly tracks hovered/clicked hotspots or pointer position across CharacterViewport,
    /// applying subtle pixel-snapped eye gaze and micro head-tilt to BOTH Dynamic and Static portraits.
    /// Automatically relaxes back to neutral when idle or under ReducedMotion.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CharacterGazeTracker : MonoBehaviour
    {
        private RectTransform viewport;
        private Vector2 targetGaze = Vector2.zero;
        private Vector2 currentGaze = Vector2.zero;
        private float holdTimer;
        private bool externalTargetActive;

        public Vector2 CurrentGazeNormalized => currentGaze;

        public void BindViewport(RectTransform characterViewport)
        {
            viewport = characterViewport;
        }

        public void LookAtNormalized(Vector2 normalizedTarget, float holdSeconds = 2.4f)
        {
            targetGaze = new Vector2(Mathf.Clamp(normalizedTarget.x, -1f, 1f), Mathf.Clamp(normalizedTarget.y, -1f, 1f));
            holdTimer = Mathf.Max(0.2f, holdSeconds);
            externalTargetActive = true;
        }

        public void ResetGaze()
        {
            targetGaze = Vector2.zero;
            holdTimer = 0f;
            externalTargetActive = false;
        }

        private void Update()
        {
            var dt = Mathf.Clamp(Time.unscaledDeltaTime, 0f, 0.1f);
            if (GuiMotionPreferences.ReducedMotion)
            {
                currentGaze = Vector2.zero;
                ApplyToChildren(Vector2.zero);
                return;
            }

            if (externalTargetActive)
            {
                holdTimer -= dt;
                if (holdTimer <= 0f)
                {
                    externalTargetActive = false;
                    targetGaze = Vector2.zero;
                }
            }
            else if (viewport != null && viewport.gameObject.activeInHierarchy)
            {
                var pointer = (Vector2)Input.mousePosition;
                var canvas = viewport.GetComponentInParent<Canvas>();
                Camera cam = null;
                if (canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay)
                    cam = canvas.worldCamera;
                if (RectTransformUtility.ScreenPointToLocalPointInRectangle(viewport, pointer, cam, out var local))
                {
                    var halfW = Mathf.Max(1f, viewport.rect.width * 0.75f);
                    var halfH = Mathf.Max(1f, viewport.rect.height * 0.75f);
                    targetGaze = new Vector2(
                        Mathf.Clamp(local.x / halfW, -1f, 1f),
                        Mathf.Clamp((local.y - viewport.rect.center.y) / halfH, -1f, 1f));
                }
            }

            currentGaze = Vector2.Lerp(currentGaze, targetGaze, Mathf.Clamp01(dt * 8f));
            if (currentGaze.sqrMagnitude < 0.0004f && targetGaze.sqrMagnitude < 0.0004f)
                currentGaze = Vector2.zero;
            ApplyToChildren(currentGaze);
        }

        private void ApplyToChildren(Vector2 gaze)
        {
            if (viewport == null) return;
            for (var i = 0; i < viewport.childCount; i++)
            {
                var child = viewport.GetChild(i);
                if (!child.gameObject.activeSelf) continue;

                var pixelActor = child.GetComponent<PixelCharacterPortrait>();
                if (pixelActor != null)
                {
                    pixelActor.SetEyeGazeOffset(new Vector2(gaze.x * 1.5f, gaze.y * 1.0f));
                    child.localRotation = Quaternion.Euler(0f, 0f, -gaze.x * 1.2f);
                    continue;
                }

                var staticActor = child.GetComponent<StaticPortraitActor>();
                if (staticActor != null)
                {
                    var rt = child as RectTransform;
                    if (rt != null)
                        rt.anchoredPosition = new Vector2(Mathf.Round(gaze.x * 1.5f), Mathf.Round(gaze.y * 1.0f));
                    child.localRotation = Quaternion.Euler(0f, 0f, -gaze.x * 0.8f);
                }
            }
        }
    }
}
