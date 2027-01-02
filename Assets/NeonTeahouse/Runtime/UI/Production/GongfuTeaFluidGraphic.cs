using UnityEngine;
using UnityEngine.UI;

namespace NeonTeahouse.UI.Production
{
    /// <summary>
    /// Renders the real-time custom HLSL teacup fluid interior (driven by TeaCupFluid.shader)
    /// plus a crisp pixel-stepped parabolic pouring water stream and 70%-full golden target line.
    /// </summary>
    [DisallowMultipleComponent, RequireComponent(typeof(CanvasRenderer))]
    public sealed class GongfuTeaFluidGraphic : MaskableGraphic
    {
        private const string ShaderResource = "UI/TeaCupFluid";

        private Material fluidMaterial;
        private float fillLevel;
        private float brewProgress;
        private float waveAmp = 0.015f;
        private float wavePhase;
        private float goldenGlow;
        private bool showPourStream;
        private float pourTime;
        private Color waterColor = new Color(0.76f, 0.82f, 0.80f, 0.72f);
        private Color liquorColor = new Color(0.88f, 0.62f, 0.24f, 0.92f);

        public bool ShaderBound => fluidMaterial != null;
        public float FillLevel => fillLevel;
        public float BrewProgress => brewProgress;
        public float GoldenGlow => goldenGlow;
        public int LastVertexCount { get; private set; }

        /// <summary>
        /// Exact liquid surface height in normalized UV [0..1] matching TeaCupFluid.shader's riseY.
        /// </summary>
        public static float ComputeSurfaceUvY(float fill01)
        {
            var fillNorm = Mathf.Clamp01(fill01 / 0.72f);
            return Mathf.Lerp(0.155f, 0.80f, fillNorm);
        }

        public void EnsureMaterial()
        {
            if (fluidMaterial != null) return;
            var shader = Resources.Load<Shader>(ShaderResource);
            if (shader != null)
            {
                fluidMaterial = new Material(shader);
                material = fluidMaterial;
                PushShaderParams();
            }
        }

        public void SetFluidState(float fill01, float brew01, float waveAmplitude, float phase,
            Color baseLiquor, float goldGlow01, bool pouring, float pourPhase)
        {
            fillLevel = Mathf.Clamp01(fill01);
            brewProgress = Mathf.Clamp01(brew01);
            waveAmp = Mathf.Clamp(waveAmplitude, 0f, 0.10f);
            wavePhase = phase;
            liquorColor = baseLiquor;
            goldenGlow = Mathf.Clamp01(goldGlow01);
            showPourStream = pouring;
            pourTime = pourPhase;
            EnsureMaterial();
            PushShaderParams();
            SetVerticesDirty();
        }

        protected override void Awake()
        {
            base.Awake();
            raycastTarget = false;
            EnsureMaterial();
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            GuiMotionPreferences.Changed += OnMotionPreferencesChanged;
            PushShaderParams();
        }

        protected override void OnDisable()
        {
            GuiMotionPreferences.Changed -= OnMotionPreferencesChanged;
            base.OnDisable();
        }

        private void OnMotionPreferencesChanged()
        {
            PushShaderParams();
            SetVerticesDirty();
        }

        private void PushShaderParams()
        {
            if (fluidMaterial == null) return;
            fluidMaterial.SetFloat("_FillLevel", fillLevel);
            fluidMaterial.SetFloat("_WaveAmp", GuiMotionPreferences.ReducedMotion ? 0.004f : waveAmp);
            fluidMaterial.SetFloat("_WavePhase", GuiMotionPreferences.ReducedMotion ? 0.5f : wavePhase);
            fluidMaterial.SetFloat("_BrewProgress", brewProgress);
            fluidMaterial.SetColor("_WaterColor", waterColor);
            fluidMaterial.SetColor("_LiquorColor", liquorColor);
            fluidMaterial.SetFloat("_GoldenGlow", goldenGlow);
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var r = rectTransform.rect;
            if (r.width <= 1f || r.height <= 1f)
            {
                LastVertexCount = 0;
                return;
            }

            // Main quad sampled by TeaCupFluid.shader strictly across the elliptical cup mouth UV 0..1
            var idx = vh.currentVertCount;
            vh.AddVert(new Vector3(r.xMin, r.yMin, 0f), Color.white, new Vector2(0f, 0f));
            vh.AddVert(new Vector3(r.xMin, r.yMax, 0f), Color.white, new Vector2(0f, 1f));
            vh.AddVert(new Vector3(r.xMax, r.yMax, 0f), Color.white, new Vector2(1f, 1f));
            vh.AddVert(new Vector3(r.xMax, r.yMin, 0f), Color.white, new Vector2(1f, 0f));
            vh.AddTriangle(idx, idx + 1, idx + 2);
            vh.AddTriangle(idx, idx + 2, idx + 3);
            LastVertexCount = vh.currentVertCount;
        }

        public Color PourStreamColor => showPourStream
            ? Color.Lerp(waterColor, Color.white, 0.35f + 0.15f * Mathf.Sin(pourTime * 8f))
            : Color.clear;

        protected override void OnDestroy()
        {
            base.OnDestroy();
            if (fluidMaterial != null)
            {
                if (material == fluidMaterial) material = null;
                if (Application.isPlaying) Destroy(fluidMaterial);
                else DestroyImmediate(fluidMaterial);
                fluidMaterial = null;
            }
        }
    }
}
