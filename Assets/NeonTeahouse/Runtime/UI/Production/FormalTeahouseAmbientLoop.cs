using UnityEngine;
using UnityEngine.UI;

namespace NeonTeahouse.UI.Production
{
    /// <summary>
    /// Seamless 60fps+ ambient stage shared by FormalMainMenuPage and FormalServicePage (640x360 logical grid):
    /// 1) Exterior fine slanted rain and drifting pale blue-jade mist clipped to the upper 640x216 window/doorway band;
    /// 2) Pixel-exact interior architecture occluder (roof beams, columns, Tang lattice mullions, hanging lantern);
    /// 3) Interior cozy atmosphere: tea-stove lattice firebox flicker &amp; counter glow, sinuous rising kettle/gaiwan steam,
    ///    hanging paper lantern breathing, and gentle warm floating dust motes.
    /// Zero Buttons, zero Texts, and raycastTarget=false on all ambient graphics.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class FormalTeahouseAmbientLoop : MonoBehaviour
    {
        public const string StageName = "TeahouseAmbientStage";
        public const string RainMistClipName = "ExteriorRainMistClip";
        public const string RainMistCanvasName = "ExteriorRainMistCanvas";
        public const string OccluderName = "ExteriorRainOccluder";
        public const string CounterFxName = "InteriorCounterFx";
        public const string OccluderResource = "UI/Production/teahouse-front-rain-occluder";

        public const int ExteriorWidth = 640;
        public const int ExteriorHeight = 216;
        private const float ReducedMotionStillTime = 1.15f;

        [SerializeField] private RectTransform ambientStage;
        [SerializeField] private TeahouseRainMistGraphic rainMistGraphic;
        [SerializeField] private Image occluderImage;
        [SerializeField] private TeahouseCounterAmbientGraphic counterGraphic;
        [SerializeField] private Sprite occluderSprite;
        [SerializeField] private bool serviceMode;

        private float elapsedTime = 0.75f;
        private bool reducedDirty = true;

        public RectTransform AmbientStage => ambientStage;
        public TeahouseRainMistGraphic RainMistGraphic => rainMistGraphic;
        public Image OccluderImage => occluderImage;
        public TeahouseCounterAmbientGraphic CounterGraphic => counterGraphic;
        public float ElapsedTime => elapsedTime;
        public bool IsFrozen => GuiMotionPreferences.ReducedMotion;
        public int LastRainMistVertexCount => rainMistGraphic != null ? rainMistGraphic.LastVertexCount : 0;
        public int LastCounterVertexCount => counterGraphic != null ? counterGraphic.LastVertexCount : 0;

        public static FormalTeahouseAmbientLoop AttachToMainMenu(FormalUtilityPage page, Sprite explicitOccluder = null)
        {
            if (page == null || page.kind != FormalUtilityPageKind.MainMenu) return null;
            var loop = page.GetComponent<FormalTeahouseAmbientLoop>();
            if (loop == null) loop = page.gameObject.AddComponent<FormalTeahouseAmbientLoop>();
            loop.serviceMode = false;
            if (explicitOccluder != null) loop.occluderSprite = explicitOccluder;
            loop.EnsureStage();
            return loop;
        }

        public static FormalTeahouseAmbientLoop AttachToServicePage(FormalServicePage page, Sprite explicitOccluder = null)
        {
            if (page == null) return null;
            var loop = page.GetComponent<FormalTeahouseAmbientLoop>();
            if (loop == null) loop = page.gameObject.AddComponent<FormalTeahouseAmbientLoop>();
            loop.serviceMode = true;
            if (explicitOccluder != null) loop.occluderSprite = explicitOccluder;
            loop.EnsureStage();
            return loop;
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

            // On MainMenu: directly above Teahouse background, strictly behind TitleArtRoot & MenuPanel.
            // On FormalServicePage: sibling index 0, strictly behind CustomerPortrait & all Service/Tea panels.
            var bg = transform.Find("Teahouse");
            var desiredIndex = (!serviceMode && bg != null) ? bg.GetSiblingIndex() + 1 : 0;
            if (ambientStage.GetSiblingIndex() != desiredIndex)
                ambientStage.SetSiblingIndex(desiredIndex);

            // 1. Exterior rain & mist (clipped to 640x216 window/doorway band)
            var clipTransform = ambientStage.Find(RainMistClipName);
            GameObject clipGo;
            if (clipTransform == null)
            {
                clipGo = new GameObject(RainMistClipName, typeof(RectTransform), typeof(RectMask2D));
                clipGo.transform.SetParent(ambientStage, false);
            }
            else
            {
                clipGo = clipTransform.gameObject;
                if (clipGo.GetComponent<RectMask2D>() == null) clipGo.AddComponent<RectMask2D>();
            }
            ConfigureTopLeftRect((RectTransform)clipGo.transform, 0f, 0f, ExteriorWidth, ExteriorHeight);
            clipGo.transform.SetSiblingIndex(0);

            var rainCanvasTr = clipGo.transform.Find(RainMistCanvasName);
            GameObject rainCanvasGo;
            if (rainCanvasTr == null)
            {
                rainCanvasGo = new GameObject(RainMistCanvasName, typeof(RectTransform), typeof(CanvasRenderer), typeof(TeahouseRainMistGraphic));
                rainCanvasGo.transform.SetParent(clipGo.transform, false);
            }
            else
            {
                rainCanvasGo = rainCanvasTr.gameObject;
                if (rainCanvasGo.GetComponent<CanvasRenderer>() == null) rainCanvasGo.AddComponent<CanvasRenderer>();
                if (rainCanvasGo.GetComponent<TeahouseRainMistGraphic>() == null) rainCanvasGo.AddComponent<TeahouseRainMistGraphic>();
            }
            ConfigureTopLeftRect((RectTransform)rainCanvasGo.transform, 0f, 0f, ExteriorWidth, ExteriorHeight);
            rainMistGraphic = rainCanvasGo.GetComponent<TeahouseRainMistGraphic>();
            rainMistGraphic.raycastTarget = false;
            rainMistGraphic.color = Color.white;

            // 2. Pixel-exact interior wooden lattice/beam/lantern occluder so rain/mist fall outside the glass
            var occTransform = ambientStage.Find(OccluderName);
            GameObject occGo;
            if (occTransform == null)
            {
                occGo = new GameObject(OccluderName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                occGo.transform.SetParent(ambientStage, false);
            }
            else
            {
                occGo = occTransform.gameObject;
                if (occGo.GetComponent<CanvasRenderer>() == null) occGo.AddComponent<CanvasRenderer>();
                if (occGo.GetComponent<Image>() == null) occGo.AddComponent<Image>();
            }
            ConfigureTopLeftRect((RectTransform)occGo.transform, 0f, 0f, ExteriorWidth, ExteriorHeight);
            occGo.transform.SetSiblingIndex(1);
            occluderImage = occGo.GetComponent<Image>();
            occluderImage.raycastTarget = false;
            occluderImage.preserveAspect = false;
            occluderImage.color = Color.white;

            var sprite = occluderSprite;
            if (sprite == null) sprite = Resources.Load<Sprite>(OccluderResource);
            if (sprite != null)
            {
                occluderSprite = sprite;
                occluderImage.sprite = sprite;
                occluderImage.enabled = true;
            }
            else
            {
                occluderImage.enabled = false;
            }

            // 3. Interior counter effects (stove firebox flicker, kettle/gaiwan steam, lantern glow, warm dust motes)
            var counterTransform = ambientStage.Find(CounterFxName);
            GameObject counterGo;
            if (counterTransform == null)
            {
                counterGo = new GameObject(CounterFxName, typeof(RectTransform), typeof(CanvasRenderer), typeof(TeahouseCounterAmbientGraphic));
                counterGo.transform.SetParent(ambientStage, false);
            }
            else
            {
                counterGo = counterTransform.gameObject;
                if (counterGo.GetComponent<CanvasRenderer>() == null) counterGo.AddComponent<CanvasRenderer>();
                if (counterGo.GetComponent<TeahouseCounterAmbientGraphic>() == null) counterGo.AddComponent<TeahouseCounterAmbientGraphic>();
            }
            ConfigureTopLeftRect((RectTransform)counterGo.transform, 0f, 0f, 640f, 360f);
            counterGo.transform.SetSiblingIndex(2);
            counterGraphic = counterGo.GetComponent<TeahouseCounterAmbientGraphic>();
            counterGraphic.raycastTarget = false;
            counterGraphic.color = Color.white;

            PushTime(GuiMotionPreferences.ReducedMotion ? ReducedMotionStillTime : elapsedTime, force: true);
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
            PushTime(GuiMotionPreferences.ReducedMotion ? ReducedMotionStillTime : elapsedTime, force: true);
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
            PushTime(GuiMotionPreferences.ReducedMotion ? ReducedMotionStillTime : elapsedTime, force: true);
        }

        private void Update()
        {
            if (!Application.isPlaying) return;
            if (ambientStage == null || rainMistGraphic == null || counterGraphic == null)
                EnsureStage();

            if (GuiMotionPreferences.ReducedMotion)
            {
                if (reducedDirty)
                {
                    PushTime(ReducedMotionStillTime, force: true);
                    reducedDirty = false;
                }
                return;
            }

            reducedDirty = true;
            var dt = Mathf.Clamp(Time.unscaledDeltaTime, 0f, 0.1f);
            elapsedTime += dt;
            if (elapsedTime > 3600f) elapsedTime -= 3600f;
            PushTime(elapsedTime, force: false);
        }

        public void SetSimulationTime(float seconds)
        {
            elapsedTime = Mathf.Max(0f, seconds);
            PushTime(GuiMotionPreferences.ReducedMotion ? ReducedMotionStillTime : elapsedTime, force: true);
        }

        private void PushTime(float time, bool force)
        {
            var reduced = GuiMotionPreferences.ReducedMotion;
            if (rainMistGraphic != null)
                rainMistGraphic.SetPhase(time, reduced, force);
            if (counterGraphic != null)
                counterGraphic.SetPhase(time, reduced, force);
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
