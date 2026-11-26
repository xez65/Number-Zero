using System;
using Live2D.Cubism.Core;
using Live2D.Cubism.Framework;
using Live2D.Cubism.Framework.Physics;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace NeonTeahouse.PixelGui
{
    [DefaultExecutionOrder(-100)]
    public sealed class PixelGuiChoicesModelPlayer : MonoBehaviour
    {
        [Serializable]
        public sealed class Actor
        {
            public string key;
            public CubismModel model;
            public AnimationClip clip;
            public CubismParameterStore store;
            public CubismPhysicsController physics;
        }

        public Transform stage;
        public Camera modelCamera;
        public RawImage surface;
        public RenderTexture template;
        public Actor[] actors;
        public float Elapsed { get; private set; }
        public bool Frozen { get; private set; }
        public bool HasRenderedFrame { get; private set; }
        RenderTexture output;
        bool detached, sampled;

        void Awake()
        {
            stage.SetParent(null, false);
            stage.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            stage.localScale = Vector3.one;
            detached = true;
            modelCamera.transform.SetPositionAndRotation(new Vector3(0, 0, -10), Quaternion.identity);
            output = new RenderTexture(template);
            output.name = "ChoicesModelsRuntime";
            output.Create();
            modelCamera.targetTexture = output;
            surface.texture = output;
            foreach (var actor in actors)
            {
                actor.store.enabled = true;
                actor.store.Refresh();
            }
            ApplyPlayback();
        }

        void OnEnable()
        {
            RenderPipelineManager.endCameraRendering += OnCameraRendered;
            if (detached) ApplyPlayback();
        }
        void OnDisable()
        {
            RenderPipelineManager.endCameraRendering -= OnCameraRendered;
            if (detached && stage && modelCamera) ApplyPlayback();
        }

        public void SetFrozen(bool value)
        {
            if (Frozen == value) return;
            Frozen = value;
            if (detached) ApplyPlayback();
        }

        void OnCameraRendered(ScriptableRenderContext context, Camera camera)
        {
            if (camera != modelCamera || !sampled || HasRenderedFrame) return;
            HasRenderedFrame = true;
            ApplyPlayback();
        }

        void ApplyPlayback()
        {
            var visible = isActiveAndEnabled;
            stage.gameObject.SetActive(visible);
            var playing = visible && !Frozen;
            // A fresh target needs one sampled frame even when playback starts paused.
            modelCamera.enabled = visible && (!Frozen || !HasRenderedFrame);
            foreach (var actor in actors)
            {
                actor.store.enabled = playing;
                if (actor.physics) actor.physics.enabled = playing;
            }
        }

        void LateUpdate()
        {
            if (Frozen && sampled) return;
            if (!Frozen) Elapsed += Time.unscaledDeltaTime;
            foreach (var actor in actors)
            {
                actor.store.RestoreParameters();
                actor.clip.SampleAnimation(actor.model.gameObject, Mathf.Repeat(Elapsed, actor.clip.length));
            }
            sampled = true;
        }

        void OnDestroy()
        {
            RenderPipelineManager.endCameraRendering -= OnCameraRendered;
            if (output)
            {
                output.Release();
                Destroy(output);
            }
            if (detached && stage) Destroy(stage.gameObject);
        }
    }
}
