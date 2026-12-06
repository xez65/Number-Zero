using UnityEngine;
using UnityEngine.UI;

namespace NeonTeahouse.UI.Production
{
    /// <summary>
    /// Seamless pixel-art looping ambient stage for the Formal Backroom Hub (640x360 logical grid):
    /// window-clipped Cyber-Chang'an shooting stars, multi-lane hovering high-tech cyber vehicles,
    /// skyline neon &amp; canal shimmer behind a pixel-exact Taki/bamboo-blind foreground occluder,
    /// plus rising sinuous hot-tea steam wisps from Taki's ceramic teacup and warm sconce breathing.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class FormalBackroomAmbientLoop : MonoBehaviour
    {
        public const string StageName = "BackroomAmbientStage";
        public const string WindowFxName = "WindowExteriorFx";
        public const string OccluderName = "WindowForegroundOccluder";
        public const string InteriorFxName = "RoomInteriorFx";
        public const string HubBackgroundResource = "UI/Production/teahouse-backroom-hub-night";
        public const string OccluderResource = "UI/Production/teahouse-backroom-hub-occluder";

        // Exact 640x360 top-left logical coordinates measured directly from comp_backroom_hub_night_640x360.png
        public const int WindowX = 450;
        public const int WindowY = 61;
        public const int WindowWidth = 148;
        public const int WindowHeight = 130;
        public const float TeacupRimX = 465f;
        public const float TeacupRimY = 183f;
        private const float ReducedMotionStillTime = 0.85f;

        [SerializeField] private RectTransform ambientStage;
        [SerializeField] private BackroomWindowAmbientGraphic windowGraphic;
        [SerializeField] private Image occluderImage;
        [SerializeField] private BackroomInteriorAmbientGraphic interiorGraphic;
        [SerializeField] private Sprite occluderSprite;

        private float elapsedTime = 0.65f;
        private bool reducedDirty = true;

        public RectTransform AmbientStage => ambientStage;
        public BackroomWindowAmbientGraphic WindowGraphic => windowGraphic;
        public Image OccluderImage => occluderImage;
        public BackroomInteriorAmbientGraphic InteriorGraphic => interiorGraphic;
        public float ElapsedTime => elapsedTime;
        public bool IsFrozen => GuiMotionPreferences.ReducedMotion;
        public int LastWindowVertexCount => windowGraphic != null ? windowGraphic.LastVertexCount : 0;
        public int LastInteriorVertexCount => interiorGraphic != null ? interiorGraphic.LastVertexCount : 0;

        public static FormalBackroomAmbientLoop Attach(FormalBackroomPage page, Sprite explicitOccluder = null)
        {
            if (page == null || page.kind != FormalBackroomPageKind.Room) return null;
            var loop = page.GetComponent<FormalBackroomAmbientLoop>();
            if (loop == null) loop = page.gameObject.AddComponent<FormalBackroomAmbientLoop>();
            if (explicitOccluder != null) loop.occluderSprite = explicitOccluder;
            loop.EnsureStage();
            return loop;
        }

        public void EnsureStage()
        {
            var page = GetComponent<FormalBackroomPage>();
            if (page != null && page.kind != FormalBackroomPageKind.Room) return;

            var existingStage = transform.Find(StageName);
            if (existingStage != null)
            {
                ambientStage = existingStage as RectTransform;
            }
            if (ambientStage == null)
            {
                var node = new GameObject(StageName, typeof(RectTransform));
                node.transform.SetParent(transform, false);
                ambientStage = (RectTransform)node.transform;
            }
            ConfigureTopLeftRect(ambientStage, 0f, 0f, 640f, 360f);

            // Position strictly right after Background so RoomHeader, NightDesk, and PhoneShell always render on top.
            var bg = transform.Find("Background");
            var desiredIndex = bg != null ? bg.GetSiblingIndex() + 1 : 0;
            if (ambientStage.GetSiblingIndex() != desiredIndex)
                ambientStage.SetSiblingIndex(desiredIndex);

            // 1. Window exterior dynamic layer (RectMask2D parent clipping child BackroomWindowAmbientGraphic to exact 148x130 window aperture)
            var winTransform = ambientStage.Find(WindowFxName);
            GameObject winGo;
            if (winTransform == null)
            {
                winGo = new GameObject(WindowFxName, typeof(RectTransform), typeof(RectMask2D));
                winGo.transform.SetParent(ambientStage, false);
            }
            else
            {
                winGo = winTransform.gameObject;
                if (winGo.GetComponent<RectMask2D>() == null) winGo.AddComponent<RectMask2D>();
            }
            ConfigureTopLeftRect((RectTransform)winGo.transform, WindowX, WindowY, WindowWidth, WindowHeight);
            winGo.transform.SetSiblingIndex(0);

            var winCanvasTransform = winGo.transform.Find("WindowExteriorCanvas");
            GameObject winCanvasGo;
            if (winCanvasTransform == null)
            {
                winCanvasGo = new GameObject("WindowExteriorCanvas", typeof(RectTransform), typeof(CanvasRenderer), typeof(BackroomWindowAmbientGraphic));
                winCanvasGo.transform.SetParent(winGo.transform, false);
            }
            else
            {
                winCanvasGo = winCanvasTransform.gameObject;
                if (winCanvasGo.GetComponent<CanvasRenderer>() == null) winCanvasGo.AddComponent<CanvasRenderer>();
                if (winCanvasGo.GetComponent<BackroomWindowAmbientGraphic>() == null) winCanvasGo.AddComponent<BackroomWindowAmbientGraphic>();
            }
            ConfigureTopLeftRect((RectTransform)winCanvasGo.transform, 0f, 0f, WindowWidth, WindowHeight);
            windowGraphic = winCanvasGo.GetComponent<BackroomWindowAmbientGraphic>();
            windowGraphic.raycastTarget = false;
            windowGraphic.color = Color.white;

            // 2. Pixel-exact foreground occluder (tilted bamboo blind, 3 hanging tassels, and Taki's profile/hair)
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
            ConfigureTopLeftRect((RectTransform)occGo.transform, WindowX, WindowY, WindowWidth, WindowHeight);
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

            // 3. Room interior ambient layer (rising hot-tea steam above Taki's teacup + subtle cozy warmth)
            var intTransform = ambientStage.Find(InteriorFxName);
            GameObject intGo;
            if (intTransform == null)
            {
                intGo = new GameObject(InteriorFxName, typeof(RectTransform), typeof(CanvasRenderer), typeof(BackroomInteriorAmbientGraphic));
                intGo.transform.SetParent(ambientStage, false);
            }
            else
            {
                intGo = intTransform.gameObject;
                if (intGo.GetComponent<CanvasRenderer>() == null) intGo.AddComponent<CanvasRenderer>();
                if (intGo.GetComponent<BackroomInteriorAmbientGraphic>() == null) intGo.AddComponent<BackroomInteriorAmbientGraphic>();
            }
            ConfigureTopLeftRect((RectTransform)intGo.transform, 0f, 0f, 640f, 360f);
            intGo.transform.SetSiblingIndex(2);
            interiorGraphic = intGo.GetComponent<BackroomInteriorAmbientGraphic>();
            interiorGraphic.raycastTarget = false;
            interiorGraphic.color = Color.white;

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
            if (ambientStage == null || windowGraphic == null || interiorGraphic == null)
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

        /// <summary>Deterministic time step helper for tests and scripted visual captures.</summary>
        public void SetSimulationTime(float seconds)
        {
            elapsedTime = Mathf.Max(0f, seconds);
            PushTime(GuiMotionPreferences.ReducedMotion ? ReducedMotionStillTime : elapsedTime, force: true);
        }

        private void PushTime(float time, bool force)
        {
            var reduced = GuiMotionPreferences.ReducedMotion;
            if (windowGraphic != null)
                windowGraphic.SetPhase(time, reduced, force);
            if (interiorGraphic != null)
                interiorGraphic.SetPhase(time, reduced, force);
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
