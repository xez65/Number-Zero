using UnityEngine;
using UnityEngine.UI;

namespace NeonTeahouse.UI.Production
{
    /// <summary>
    /// Animated 16-bit pixel-art title controller for FormalMainMenuPage ("代号零  长安茶忆录").
    /// Drives gentle 60fps breathing motion, periodic cyberpunk chromatic micro-glitch on "代号零",
    /// and coordinates FormalTitleLogoFxGraphic while respecting GuiMotionPreferences.ReducedMotion.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class FormalTitleLogoMotion : MonoBehaviour
    {
        public const string RootName = "TitleArtRoot";
        public const string CodenameResource = "UI/Production/TitleArt/title-codename-zero";
        public const string ChanganResource = "UI/Production/TitleArt/title-changan-tea";

        private const float ReducedMotionStillTime = 0.85f;
        private static readonly Vector2 ZeroBasePos = new Vector2(8f, -8f);
        private static readonly Vector2 ChanganBasePos = new Vector2(8f, -58f);

        [SerializeField] private RectTransform artRoot;
        [SerializeField] private Image codenameImage;
        [SerializeField] private Image codenameGlitchImage;
        [SerializeField] private Image changanImage;
        [SerializeField] private FormalTitleLogoFxGraphic fxGraphic;
        [SerializeField] private Sprite codenameSprite;
        [SerializeField] private Sprite changanSprite;

        private float elapsedTime = 0.45f;
        private bool reducedDirty = true;

        public RectTransform ArtRoot => artRoot;
        public Image CodenameImage => codenameImage;
        public Image ChanganImage => changanImage;
        public Image SealImage => null;
        public FormalTitleLogoFxGraphic FxGraphic => fxGraphic;
        public float ElapsedTime => elapsedTime;
        public bool IsFrozen => GuiMotionPreferences.ReducedMotion;
        public int LastFxVertexCount => fxGraphic != null ? fxGraphic.LastVertexCount : 0;

        public bool HasLoadedSprites =>
            codenameImage != null && codenameImage.sprite != null &&
            changanImage != null && changanImage.sprite != null;

        public static FormalTitleLogoMotion Attach(
            FormalUtilityPage page,
            Sprite explicitZero = null,
            Sprite explicitChangan = null)
        {
            if (page == null || page.kind != FormalUtilityPageKind.MainMenu) return null;
            var motion = page.GetComponent<FormalTitleLogoMotion>();
            if (motion == null) motion = page.gameObject.AddComponent<FormalTitleLogoMotion>();
            if (explicitZero != null) motion.codenameSprite = explicitZero;
            if (explicitChangan != null) motion.changanSprite = explicitChangan;
            motion.EnsureHierarchy();
            return motion;
        }

        public void EnsureHierarchy()
        {
            var page = GetComponent<FormalUtilityPage>();
            if (page != null && page.kind != FormalUtilityPageKind.MainMenu) return;

            var existingRoot = transform.Find(RootName);
            if (existingRoot != null) artRoot = existingRoot as RectTransform;
            if (artRoot == null)
            {
                var node = new GameObject(RootName, typeof(RectTransform));
                node.transform.SetParent(transform, false);
                artRoot = (RectTransform)node.transform;
            }
            ConfigureTopLeft(artRoot, 50f, 78f, 296f, 146f);

            // Sit directly above Teahouse background & TitlePanel, behind tagline & MenuPanel
            var bg = transform.Find("Teahouse");
            var titlePanel = transform.Find("TitlePanel");
            var targetIndex = titlePanel != null ? titlePanel.GetSiblingIndex() + 1
                : bg != null ? bg.GetSiblingIndex() + 1 : 0;
            var maxIndex = Mathf.Max(0, transform.childCount - 1);
            artRoot.SetSiblingIndex(Mathf.Clamp(targetIndex, 0, maxIndex));

            if (codenameSprite == null) codenameSprite = Resources.Load<Sprite>(CodenameResource);
            if (changanSprite == null) changanSprite = Resources.Load<Sprite>(ChanganResource);

            // Safely hide any legacy VermilionSealArt child left in pre-v9 prefabs/scenes
            var legacySeal = artRoot.Find("VermilionSealArt");
            if (legacySeal != null)
            {
                var legacyImg = legacySeal.GetComponent<Image>();
                if (legacyImg != null)
                {
                    legacyImg.sprite = null;
                    legacyImg.enabled = false;
                }
                legacySeal.gameObject.SetActive(false);
            }

            // 1. Glitch ghost behind "代号零" (flashes crisp neon magenta briefly every 3.6s)
            codenameGlitchImage = EnsureSpriteChild(
                artRoot, "CodenameZeroGlitch", codenameSprite,
                ZeroBasePos.x, -ZeroBasePos.y, 123f, 45f, 0);
            codenameGlitchImage.color = new Color(0.95f, 0.24f, 0.46f, 0f);

            // 2. Main "代号零" cyberpunk pixel art
            codenameImage = EnsureSpriteChild(
                artRoot, "CodenameZeroArt", codenameSprite,
                ZeroBasePos.x, -ZeroBasePos.y, 123f, 45f, 1);
            codenameImage.color = Color.white;

            // 3. Main "长安茶忆录" Tang gilded pixel calligraphy
            changanImage = EnsureSpriteChild(
                artRoot, "ChanganTeaArt", changanSprite,
                ChanganBasePos.x, -ChanganBasePos.y, 217f, 47f, 2);
            changanImage.color = Color.white;

            // 4. Procedural pixel FX overlay (glints, rising tea-aroma embers, cyber motes, pixel hairline divider)
            var fxTr = artRoot.Find("TitleFxOverlay");
            GameObject fxGo;
            if (fxTr == null)
            {
                fxGo = new GameObject("TitleFxOverlay", typeof(RectTransform), typeof(CanvasRenderer), typeof(FormalTitleLogoFxGraphic));
                fxGo.transform.SetParent(artRoot, false);
            }
            else
            {
                fxGo = fxTr.gameObject;
                if (fxGo.GetComponent<CanvasRenderer>() == null) fxGo.AddComponent<CanvasRenderer>();
                if (fxGo.GetComponent<FormalTitleLogoFxGraphic>() == null) fxGo.AddComponent<FormalTitleLogoFxGraphic>();
            }
            var fxRect = (RectTransform)fxGo.transform;
            FormalUtilityPage.Fill(fxRect);
            fxRect.SetAsLastSibling();
            fxGraphic = fxGo.GetComponent<FormalTitleLogoFxGraphic>();
            fxGraphic.raycastTarget = false;
            fxGraphic.color = Color.white;

            ApplyFrame(GuiMotionPreferences.ReducedMotion ? ReducedMotionStillTime : elapsedTime, force: true);
        }

        private void Awake()
        {
            EnsureHierarchy();
        }

        private void OnEnable()
        {
            GuiMotionPreferences.Changed += OnMotionPreferenceChanged;
            EnsureHierarchy();
            reducedDirty = true;
            ApplyFrame(GuiMotionPreferences.ReducedMotion ? ReducedMotionStillTime : elapsedTime, force: true);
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
            ApplyFrame(GuiMotionPreferences.ReducedMotion ? ReducedMotionStillTime : elapsedTime, force: true);
        }

        private void Update()
        {
            if (!Application.isPlaying) return;
            if (artRoot == null || fxGraphic == null || codenameImage == null || changanImage == null)
                EnsureHierarchy();

            if (GuiMotionPreferences.ReducedMotion)
            {
                if (reducedDirty)
                {
                    ApplyFrame(ReducedMotionStillTime, force: true);
                    reducedDirty = false;
                }
                return;
            }

            reducedDirty = true;
            var dt = Mathf.Clamp(Time.unscaledDeltaTime, 0f, 0.1f);
            elapsedTime += dt;
            if (elapsedTime > 3600f) elapsedTime -= 3600f;
            ApplyFrame(elapsedTime, force: false);
        }

        public void SetSimulationTime(float seconds)
        {
            elapsedTime = Mathf.Max(0f, seconds);
            ApplyFrame(GuiMotionPreferences.ReducedMotion ? ReducedMotionStillTime : elapsedTime, force: true);
        }

        private void ApplyFrame(float time, bool force)
        {
            var reduced = GuiMotionPreferences.ReducedMotion;

            // Gentle 60fps floating breath (+-1.35 logical px smooth sine, freezes cleanly in ReducedMotion)
            var zeroBreathY = reduced ? 0f : Mathf.Sin(time * 1.45f) * 1.35f;
            var changanBreathY = reduced ? 0f : Mathf.Sin(time * 1.45f - 0.55f) * 1.25f;

            // Subtle cyberpunk RGB chromatic glitch flicker on "代号零" every 3.6s
            var glitchOffsetX = 0f;
            var glitchAlpha = 0f;
            if (!reduced)
            {
                var cyc = Mathf.Repeat(time, 3.6f);
                if (cyc > 2.85f && cyc < 3.04f)
                {
                    var gt = (cyc - 2.85f) / 0.19f;
                    glitchAlpha = Mathf.Sin(gt * Mathf.PI) * 0.68f;
                    glitchOffsetX = Mathf.Sin(time * 90f) >= 0f ? 2f : -2f;
                }
            }

            if (codenameImage != null)
                codenameImage.rectTransform.anchoredPosition = new Vector2(ZeroBasePos.x, ZeroBasePos.y + zeroBreathY);
            if (codenameGlitchImage != null)
            {
                codenameGlitchImage.rectTransform.anchoredPosition = new Vector2(ZeroBasePos.x + glitchOffsetX, ZeroBasePos.y + zeroBreathY - (glitchAlpha > 0.01f ? 0.5f : 0f));
                codenameGlitchImage.color = new Color(0.95f, 0.24f, 0.46f, glitchAlpha);
            }
            if (changanImage != null)
                changanImage.rectTransform.anchoredPosition = new Vector2(ChanganBasePos.x, ChanganBasePos.y + changanBreathY);
            if (fxGraphic != null)
                fxGraphic.SetPhase(time, reduced, force);
        }

        private static Image EnsureSpriteChild(
            Transform parent,
            string name,
            Sprite sprite,
            float x,
            float y,
            float fallbackWidth,
            float fallbackHeight,
            int siblingIndex)
        {
            var existing = parent.Find(name);
            GameObject go;
            if (existing == null)
            {
                go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                go.transform.SetParent(parent, false);
            }
            else
            {
                go = existing.gameObject;
                if (go.GetComponent<CanvasRenderer>() == null) go.AddComponent<CanvasRenderer>();
                if (go.GetComponent<Image>() == null) go.AddComponent<Image>();
            }
            var w = sprite != null ? sprite.rect.width : fallbackWidth;
            var h = sprite != null ? sprite.rect.height : fallbackHeight;
            var rect = (RectTransform)go.transform;
            ConfigureTopLeft(rect, x, y, w, h);
            rect.SetSiblingIndex(siblingIndex);

            var img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.overrideSprite = null;
            img.type = Image.Type.Simple;
            img.preserveAspect = false;
            img.raycastTarget = false;
            img.enabled = sprite != null;
            return img;
        }

        private static void ConfigureTopLeft(RectTransform rect, float x, float y, float w, float h)
        {
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(w, h);
            rect.localScale = Vector3.one;
            rect.localRotation = Quaternion.identity;
        }
    }
}
