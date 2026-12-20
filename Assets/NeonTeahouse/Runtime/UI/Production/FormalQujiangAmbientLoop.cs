using System;
using UnityEngine;

namespace NeonTeahouse.UI.Production
{
    /// <summary>
    /// Attaches a seamless 60fps ambient stage inside FormalNarrativePage (sibling index 0, strictly behind
    /// character portraits and dialogue panels) that activates automatically whenever NarrativeBackgroundPresenter
    /// displays one of the five Qujiang underground cooling-layer / fire / aftermath / evacuation / rain backgrounds.
    /// Zero Buttons, zero Texts, and raycastTarget=false.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class FormalQujiangAmbientLoop : MonoBehaviour
    {
        public const string StageName = "QujiangAmbientStage";
        public const string GraphicName = "QujiangAmbientFx";
        private const float ReducedMotionStillTime = 1.35f;

        [SerializeField] private RectTransform ambientStage;
        [SerializeField] private QujiangCoolingAmbientGraphic ambientGraphic;

        private string currentBackgroundId;
        private QujiangAmbientMode activeMode = QujiangAmbientMode.None;
        private float elapsedTime = 0.85f;
        private bool reducedDirty = true;

        public RectTransform AmbientStage => ambientStage;
        public QujiangCoolingAmbientGraphic AmbientGraphic => ambientGraphic;
        public QujiangAmbientMode ActiveMode => activeMode;
        public string CurrentBackgroundId => currentBackgroundId;
        public float ElapsedTime => elapsedTime;
        public bool IsFrozen => GuiMotionPreferences.ReducedMotion;
        public int LastVertexCount => ambientGraphic != null ? ambientGraphic.LastVertexCount : 0;

        public static FormalQujiangAmbientLoop AttachToNarrativePage(FormalNarrativePage page)
        {
            if (page == null) return null;
            var loop = page.GetComponent<FormalQujiangAmbientLoop>();
            if (loop == null) loop = page.gameObject.AddComponent<FormalQujiangAmbientLoop>();
            loop.EnsureStage();
            return loop;
        }

        public static QujiangAmbientMode ResolveMode(string backgroundId)
        {
            if (string.IsNullOrEmpty(backgroundId)) return QujiangAmbientMode.None;
            if (string.Equals(backgroundId, "bg-qujiang-cooling-fire", StringComparison.Ordinal))
                return QujiangAmbientMode.CoolingFire;
            if (string.Equals(backgroundId, "bg-qujiang-cooling-aftermath", StringComparison.Ordinal))
                return QujiangAmbientMode.CoolingAftermath;
            if (string.Equals(backgroundId, "bg-qujiang-cooling-corridor", StringComparison.Ordinal))
                return QujiangAmbientMode.CoolingCorridor;
            if (string.Equals(backgroundId, "bg-qujiang-evacuation-corridor", StringComparison.Ordinal) ||
                string.Equals(backgroundId, "bg-qujiang-rain-missing", StringComparison.Ordinal))
                return QujiangAmbientMode.EvacuationRain;
            return QujiangAmbientMode.None;
        }

        public void EnsureStage()
        {
            var existingStage = transform.Find(StageName);
            if (existingStage != null) ambientStage = existingStage as RectTransform;
            if (ambientStage == null)
            {
                var node = new GameObject(StageName, typeof(RectTransform));
                node.transform.SetParent(transform, false);
                ambientStage = (RectTransform)node.transform;
            }
            ConfigureTopLeftRect(ambientStage, 0f, 0f, 640f, 360f);
            if (ambientStage.GetSiblingIndex() != 0)
                ambientStage.SetSiblingIndex(0);

            var fxTransform = ambientStage.Find(GraphicName);
            GameObject fxGo;
            if (fxTransform == null)
            {
                fxGo = new GameObject(GraphicName, typeof(RectTransform), typeof(CanvasRenderer), typeof(QujiangCoolingAmbientGraphic));
                fxGo.transform.SetParent(ambientStage, false);
            }
            else
            {
                fxGo = fxTransform.gameObject;
                if (fxGo.GetComponent<CanvasRenderer>() == null) fxGo.AddComponent<CanvasRenderer>();
                if (fxGo.GetComponent<QujiangCoolingAmbientGraphic>() == null) fxGo.AddComponent<QujiangCoolingAmbientGraphic>();
            }
            ConfigureTopLeftRect((RectTransform)fxGo.transform, 0f, 0f, 640f, 360f);
            ambientGraphic = fxGo.GetComponent<QujiangCoolingAmbientGraphic>();
            ambientGraphic.raycastTarget = false;
            ambientGraphic.color = Color.white;

            PushState(GuiMotionPreferences.ReducedMotion ? ReducedMotionStillTime : elapsedTime, force: true);
        }

        public void SetBackgroundId(string backgroundId)
        {
            currentBackgroundId = backgroundId;
            var next = ResolveMode(backgroundId);
            var changed = next != activeMode;
            activeMode = next;
            if (ambientStage == null || ambientGraphic == null) EnsureStage();
            if (changed)
                PushState(GuiMotionPreferences.ReducedMotion ? ReducedMotionStillTime : elapsedTime, force: true);
        }

        public void SetSimulationTime(float seconds)
        {
            elapsedTime = Mathf.Max(0f, seconds);
            PushState(GuiMotionPreferences.ReducedMotion ? ReducedMotionStillTime : elapsedTime, force: true);
        }

        private void Awake()
        {
            EnsureStage();
        }

        private void OnEnable()
        {
            GuiMotionPreferences.Changed += OnMotionPreferenceChanged;
            EnsureStage();
            reducedDirty = true;
            PushState(GuiMotionPreferences.ReducedMotion ? ReducedMotionStillTime : elapsedTime, force: true);
        }

        private void OnDisable()
        {
            GuiMotionPreferences.Changed -= OnMotionPreferenceChanged;
        }

        private void OnDestroy()
        {
            GuiMotionPreferences.Changed -= OnMotionPreferenceChanged;
        }

        private void OnMotionPreferenceChanged()
        {
            reducedDirty = true;
            PushState(GuiMotionPreferences.ReducedMotion ? ReducedMotionStillTime : elapsedTime, force: true);
        }

        private void Update()
        {
            if (!Application.isPlaying) return;
            if (ambientStage == null || ambientGraphic == null) EnsureStage();
            if (activeMode == QujiangAmbientMode.None) return;

            if (GuiMotionPreferences.ReducedMotion)
            {
                if (reducedDirty)
                {
                    PushState(ReducedMotionStillTime, force: true);
                    reducedDirty = false;
                }
                return;
            }

            reducedDirty = true;
            var dt = Mathf.Clamp(Time.unscaledDeltaTime, 0f, 0.1f);
            elapsedTime += dt;
            if (elapsedTime > 3600f) elapsedTime -= 3600f;
            PushState(elapsedTime, force: false);
        }

        private void PushState(float time, bool force)
        {
            var active = activeMode != QujiangAmbientMode.None;
            if (ambientGraphic != null)
            {
                ambientGraphic.enabled = active;
                ambientGraphic.SetState(activeMode, time, GuiMotionPreferences.ReducedMotion, force);
            }
        }

        private static void ConfigureTopLeftRect(RectTransform rect, float x, float y, float width, float height)
        {
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(width, height);
            rect.localScale = Vector3.one;
            rect.localRotation = Quaternion.identity;
        }
    }
}
