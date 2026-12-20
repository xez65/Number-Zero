using System;
using System.Collections.Generic;
using NeonTeahouse.Flow;
using NeonTeahouse.Tea;
using PrimeTween;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace NeonTeahouse.UI.Production
{
    /// <summary>Vertex-only graphic offset so layout RectTransforms and hit rects remain untouched.</summary>
    [DisallowMultipleComponent]
    public sealed class FormalVertexNudge : BaseMeshEffect
    {
        private Vector2 primaryOffset;
        private Vector2 transientOffset;

        public bool IsIcon { get; set; }
        public Vector2 TotalOffset => GuiMotionPreferences.ReducedMotion ? Vector2.zero : primaryOffset + transientOffset;

        public void SetPrimaryOffset(float x, float y)
        {
            var next = new Vector2(x, y);
            if (primaryOffset == next) return;
            primaryOffset = next;
            if (graphic != null) graphic.SetVerticesDirty();
        }

        public void SetTransientOffset(float x, float y)
        {
            var next = new Vector2(x, y);
            if (transientOffset == next) return;
            transientOffset = next;
            if (graphic != null) graphic.SetVerticesDirty();
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            GuiMotionPreferences.Changed += OnPreferenceChanged;
        }

        protected override void OnDisable()
        {
            GuiMotionPreferences.Changed -= OnPreferenceChanged;
            primaryOffset = Vector2.zero;
            transientOffset = Vector2.zero;
            base.OnDisable();
        }

        private void OnPreferenceChanged()
        {
            if (GuiMotionPreferences.ReducedMotion)
            {
                primaryOffset = Vector2.zero;
                transientOffset = Vector2.zero;
            }
            if (graphic != null) graphic.SetVerticesDirty();
        }

        public override void ModifyMesh(VertexHelper vertices)
        {
            if (!IsActive() || GuiMotionPreferences.ReducedMotion) return;
            var offset = primaryOffset + transientOffset;
            if (Mathf.Approximately(offset.x, 0f) && Mathf.Approximately(offset.y, 0f)) return;
            var vertex = default(UIVertex);
            for (var i = 0; i < vertices.currentVertCount; i++)
            {
                vertices.PopulateUIVertex(ref vertex, i);
                vertex.position.x += offset.x;
                vertex.position.y += offset.y;
                vertices.SetUIVertex(vertex, i);
            }
        }
    }

    /// <summary>Tactile VA-11 HALL-A interactive control feel for 640x360 Formal UI Selectables.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Selectable))]
    public sealed class FormalButtonFeel : MonoBehaviour,
        IPointerEnterHandler, IPointerExitHandler,
        IPointerDownHandler, IPointerUpHandler,
        ISelectHandler, IDeselectHandler, ISubmitHandler
    {
        private Selectable selectable;
        private FormalPixelBorder pixelBorder;
        private FormalBackroomBorder backroomBorder;
        private readonly List<FormalVertexNudge> nudges = new List<FormalVertexNudge>();
        private Tween hoverTween, pressTween, flashTween;
        private float hover, press, flash;
        private bool hovered, selected, pressed, wasInteractable;
        private bool isSlider, isInput;

        public float HoverAmount => hover;
        public float PressAmount => press;
        public float PressFlash => flash;
        public float VisualOffsetY
        {
            get
            {
                if (GuiMotionPreferences.ReducedMotion || !CanRespond) return 0f;
                return -1.0f * press;
            }
        }
        public bool IsHovered => hovered;
        public bool IsSelected => selected;
        public bool IsPressed => pressed;
        public bool IsAnimating => hoverTween.isAlive || pressTween.isAlive || flashTween.isAlive;

        public static FormalButtonFeel Attach(Selectable target)
        {
            if (target == null) return null;
            var feel = target.GetComponent<FormalButtonFeel>();
            if (feel == null) feel = target.gameObject.AddComponent<FormalButtonFeel>();
            feel.RefreshTargets();
            return feel;
        }

        private void Awake() => RefreshTargets();

        public void RefreshTargets()
        {
            if (selectable == null) selectable = GetComponent<Selectable>();
            if (selectable == null) return;
            isSlider = selectable is Slider;
            isInput = selectable is InputField;

            pixelBorder = null;
            foreach (var candidate in GetComponentsInChildren<FormalPixelBorder>(true))
            {
                if (candidate.GetComponentInParent<Selectable>() == selectable)
                {
                    pixelBorder = candidate;
                    break;
                }
            }

            backroomBorder = null;
            foreach (var candidate in GetComponentsInChildren<FormalBackroomBorder>(true))
            {
                if (candidate.GetComponentInParent<Selectable>() == selectable)
                {
                    backroomBorder = candidate;
                    break;
                }
            }

            nudges.Clear();
            if (!isSlider && !isInput)
            {
                foreach (var graphic in GetComponentsInChildren<Graphic>(true))
                {
                    if (graphic.gameObject == gameObject) continue;
                    if (graphic is FormalPixelBorder || graphic is FormalBackroomBorder) continue;
                    if (graphic.GetComponentInParent<Selectable>() != selectable) continue;
                    if (graphic.name == "GuiMotionBorder") continue;
                    var nudge = GetOrAdd<FormalVertexNudge>(graphic.gameObject);
                    nudge.IsIcon = graphic.name.IndexOf("Icon", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                   graphic.name == "Ingredient";
                    nudges.Add(nudge);
                }
            }

            wasInteractable = CanRespond;
        }

        private static T GetOrAdd<T>(GameObject target) where T : Component
        {
            var component = target.GetComponent<T>();
            return component != null ? component : target.AddComponent<T>();
        }

        private bool CanRespond => enabled && selectable != null && selectable.IsActive() && selectable.IsInteractable();

        private void OnEnable()
        {
            RefreshTargets();
            GuiMotionPreferences.Changed += OnPreferenceChanged;
            hovered = false;
            pressed = false;
            selected = EventSystem.current != null && EventSystem.current.currentSelectedGameObject == gameObject;
            Retarget(true);
        }

        private void OnDisable()
        {
            GuiMotionPreferences.Changed -= OnPreferenceChanged;
            hovered = selected = pressed = false;
            StopTweens();
            hover = press = flash = 0f;
            ApplyVisuals();
        }

        private void OnDestroy()
        {
            GuiMotionPreferences.Changed -= OnPreferenceChanged;
            StopTweens();
        }

        private void Update()
        {
            if (selectable == null) return;
            var nowInteractable = CanRespond;
            var nowSelected = EventSystem.current != null && EventSystem.current.currentSelectedGameObject == gameObject;
            if (wasInteractable != nowInteractable)
            {
                wasInteractable = nowInteractable;
                if (!nowInteractable) { hovered = false; pressed = false; }
                selected = nowSelected;
                Retarget(true);
                return;
            }

            if (nowSelected != selected)
            {
                selected = nowSelected;
                Retarget();
            }
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            hovered = CanRespond;
            Retarget();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            hovered = false;
            pressed = false;
            Retarget();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (eventData != null && eventData.button != PointerEventData.InputButton.Left) return;
            if (!CanRespond) return;
            pressed = true;
            TriggerFlash();
            Retarget();
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData != null && eventData.button != PointerEventData.InputButton.Left) return;
            pressed = false;
            Retarget();
        }

        public void OnSelect(BaseEventData eventData)
        {
            selected = true;
            Retarget();
        }

        public void OnDeselect(BaseEventData eventData)
        {
            selected = false;
            Retarget();
        }

        public void OnSubmit(BaseEventData eventData)
        {
            if (!CanRespond) return;
            TriggerFlash();
        }

        public void TriggerFlash()
        {
            if (flashTween.isAlive) flashTween.Stop();
            if (GuiMotionPreferences.ReducedMotion || !Application.isPlaying || !isActiveAndEnabled)
            {
                flash = 0f;
                ApplyVisuals();
                return;
            }
            flash = 1f;
            ApplyVisuals();
            flashTween = Tween.Custom(this, 1f, 0f, 0.18f,
                (target, value) =>
                {
                    if (target == null) return;
                    target.flash = value;
                    target.ApplyVisuals();
                }, Ease.OutCubic, useUnscaledTime: true);
        }

        private void OnPreferenceChanged() => Retarget(true);

        private void StopTweens()
        {
            if (hoverTween.isAlive) hoverTween.Stop();
            if (pressTween.isAlive) pressTween.Stop();
            if (flashTween.isAlive) flashTween.Stop();
        }

        private void Retarget(bool instant = false)
        {
            if (hoverTween.isAlive) hoverTween.Stop();
            if (pressTween.isAlive) pressTween.Stop();

            var hoverTarget = CanRespond && (hovered || selected) ? 1f : 0f;
            var pressTarget = CanRespond && pressed && !GuiMotionPreferences.ReducedMotion ? 1f : 0f;

            if (instant || GuiMotionPreferences.ReducedMotion || !Application.isPlaying || !isActiveAndEnabled)
            {
                if (GuiMotionPreferences.ReducedMotion && flashTween.isAlive) flashTween.Stop();
                if (GuiMotionPreferences.ReducedMotion) flash = 0f;
                hover = hoverTarget;
                press = pressTarget;
                ApplyVisuals();
                return;
            }

            if (!Mathf.Approximately(hover, hoverTarget))
            {
                hoverTween = Tween.Custom(this, hover, hoverTarget, 0.11f,
                    (target, value) =>
                    {
                        if (target == null) return;
                        target.hover = value;
                        target.ApplyVisuals();
                    }, Ease.OutCubic, useUnscaledTime: true);
            }

            if (!Mathf.Approximately(press, pressTarget))
            {
                pressTween = Tween.Custom(this, press, pressTarget, 0.07f,
                    (target, value) =>
                    {
                        if (target == null) return;
                        target.press = value;
                        target.ApplyVisuals();
                    }, Ease.OutQuad, useUnscaledTime: true);
            }

            ApplyVisuals();
        }

        private void ApplyVisuals()
        {
            var active = CanRespond;
            var borderHover = active ? Mathf.Max(hover, selected ? 0.85f : 0f) : 0f;
            var borderPress = active && !GuiMotionPreferences.ReducedMotion ? press : 0f;
            var borderFlash = active && !GuiMotionPreferences.ReducedMotion ? flash : 0f;

            if (pixelBorder != null)
                pixelBorder.SetMotionState(borderHover, borderPress, borderFlash);
            if (backroomBorder != null)
                backroomBorder.SetMotionState(borderHover, borderPress, borderFlash);

            var reduced = GuiMotionPreferences.ReducedMotion || !active;
            var pressY = reduced ? 0f : -1.0f * press;
            for (var i = 0; i < nudges.Count; i++)
            {
                var nudge = nudges[i];
                if (nudge == null) continue;
                var iconLift = (!reduced && nudge.IsIcon) ? 0.75f * hover * (1f - press) : 0f;
                nudge.SetPrimaryOffset(0f, pressY + iconLift);
            }
        }
    }

    /// <summary>Sub-panel reveal fade + border sheen + non-blocking choice stagger.</summary>
    [DisallowMultipleComponent]
    public sealed class FormalPanelReveal : MonoBehaviour
    {
        private bool configured;
        private bool allowAlphaFade = true;
        private bool preserveNonInteractive;
        private CanvasGroup group;
        private float restingAlpha = 1f;
        private Tween fadeTween;
        private readonly List<Tween> staggerTweens = new List<Tween>();
        private readonly List<(CanvasGroup group, FormalVertexNudge nudge)> staggerTargets = new List<(CanvasGroup, FormalVertexNudge)>();
        private string lastChoiceSignature;

        public bool IsAnimating => fadeTween.isAlive || HasAliveStagger();

        public static FormalPanelReveal Attach(GameObject target, bool fadeAlpha = true, bool keepNonInteractive = false)
        {
            if (target == null) return null;
            if (fadeAlpha) GetOrAdd<CanvasGroup>(target);
            var reveal = target.GetComponent<FormalPanelReveal>();
            var added = reveal == null;
            if (added) reveal = target.AddComponent<FormalPanelReveal>();
            reveal.Configure(fadeAlpha, keepNonInteractive, added);
            return reveal;
        }

        public void Configure(bool fadeAlpha, bool keepNonInteractive, bool triggerIfActive = false)
        {
            configured = true;
            allowAlphaFade = fadeAlpha;
            preserveNonInteractive = keepNonInteractive;
            if (allowAlphaFade)
            {
                group = GetOrAdd<CanvasGroup>(gameObject);
                if (group.alpha >= 0.1f) restingAlpha = group.alpha;
                if (preserveNonInteractive)
                {
                    group.interactable = false;
                    group.blocksRaycasts = false;
                }
            }
            if (triggerIfActive && Application.isPlaying && isActiveAndEnabled)
                TriggerReveal();
        }

        private void Awake()
        {
            group = GetComponent<CanvasGroup>();
            if (group != null && group.alpha >= 0.1f) restingAlpha = group.alpha;
        }

        private void OnEnable()
        {
            GuiMotionPreferences.Changed += OnPreferenceChanged;
            if (configured && Application.isPlaying) TriggerReveal();
        }

        private void OnDisable()
        {
            GuiMotionPreferences.Changed -= OnPreferenceChanged;
            lastChoiceSignature = null;
            StopTweens();
            if (group != null && allowAlphaFade)
                group.alpha = restingAlpha;
        }

        private void OnDestroy()
        {
            GuiMotionPreferences.Changed -= OnPreferenceChanged;
            StopTweens();
        }

        public void TriggerReveal()
        {
            TriggerChildPanelSheens();
            if (!allowAlphaFade) return;
            group = GetOrAdd<CanvasGroup>(gameObject);
            if (preserveNonInteractive)
            {
                group.interactable = false;
                group.blocksRaycasts = false;
            }
            else
            {
                group.interactable = true;
                group.blocksRaycasts = true;
            }

            if (fadeTween.isAlive) fadeTween.Stop();
            if (GuiMotionPreferences.ReducedMotion || !Application.isPlaying || !isActiveAndEnabled)
            {
                group.alpha = restingAlpha;
                return;
            }

            var startAlpha = Mathf.Max(0.35f, restingAlpha * 0.35f);
            group.alpha = startAlpha;
            fadeTween = Tween.Custom(this, startAlpha, restingAlpha, 0.14f,
                (target, value) =>
                {
                    if (target == null || target.group == null) return;
                    target.group.alpha = value;
                }, Ease.OutCubic, useUnscaledTime: true);
        }

        public void PlayChoiceStagger(IReadOnlyList<Button> choices, string signature)
        {
            if (choices == null || signature == lastChoiceSignature) return;
            lastChoiceSignature = signature;
            StopStaggerTweens();

            var order = 0;
            for (var i = 0; i < choices.Count; i++)
            {
                var button = choices[i];
                if (button == null || !button.gameObject.activeSelf) continue;
                var choiceGroup = button.GetComponent<CanvasGroup>();
                var label = button.GetComponentInChildren<Text>(true);
                var nudge = label != null ? GetOrAdd<FormalVertexNudge>(label.gameObject) : null;

                if (GuiMotionPreferences.ReducedMotion || !Application.isPlaying || !isActiveAndEnabled)
                {
                    if (choiceGroup != null)
                    {
                        choiceGroup.alpha = 1f;
                        choiceGroup.interactable = true;
                        choiceGroup.blocksRaycasts = true;
                    }
                    if (nudge != null) nudge.SetTransientOffset(0f, 0f);
                    order++;
                    continue;
                }

                if (choiceGroup == null) choiceGroup = button.gameObject.AddComponent<CanvasGroup>();
                choiceGroup.interactable = true;
                choiceGroup.blocksRaycasts = true;
                choiceGroup.alpha = 0.35f;
                if (nudge != null) nudge.SetTransientOffset(2.5f, 0f);
                staggerTargets.Add((choiceGroup, nudge));

                var border = button.GetComponentInChildren<FormalPixelBorder>(true);
                var capturedGroup = choiceGroup;
                var capturedNudge = nudge;
                var delay = order * 0.035f;

                var tween = Tween.Custom(this, 0f, 1f, 0.11f,
                    (host, t) =>
                    {
                        if (host == null) return;
                        if (capturedGroup != null)
                        {
                            capturedGroup.alpha = Mathf.Lerp(0.35f, 1f, t);
                            capturedGroup.interactable = true;
                            capturedGroup.blocksRaycasts = true;
                        }
                        if (capturedNudge != null)
                            capturedNudge.SetTransientOffset(Mathf.Lerp(2.5f, 0f, t), 0f);
                    }, Ease.OutCubic, startDelay: delay, useUnscaledTime: true);
                if (border != null && delay <= 0.001f)
                    border.TriggerSheen();

                staggerTweens.Add(tween);
                order++;
            }
        }

        public void PlayCardStagger(Transform container, string signature, int maxAnimated = 8)
        {
            if (container == null || signature == lastChoiceSignature) return;
            lastChoiceSignature = signature;
            StopStaggerTweens();

            var order = 0;
            for (var i = 0; i < container.childCount; i++)
            {
                var child = container.GetChild(i);
                if (child == null || !child.gameObject.activeSelf) continue;
                var isCard = child.GetComponent<FormalArchiveEntry>() != null ||
                             child.name.StartsWith("PhoneRecord:", StringComparison.Ordinal);
                if (!isCard) continue;

                var cardGroup = child.GetComponent<CanvasGroup>();
                if (GuiMotionPreferences.ReducedMotion || !Application.isPlaying || !isActiveAndEnabled || order >= maxAnimated)
                {
                    if (cardGroup != null)
                    {
                        cardGroup.alpha = 1f;
                        cardGroup.interactable = true;
                        cardGroup.blocksRaycasts = true;
                    }
                    order++;
                    continue;
                }

                if (cardGroup == null) cardGroup = child.gameObject.AddComponent<CanvasGroup>();
                cardGroup.interactable = true;
                cardGroup.blocksRaycasts = true;
                cardGroup.alpha = 0.40f;
                staggerTargets.Add((cardGroup, null));

                var capturedGroup = cardGroup;
                var delay = order * 0.025f;
                var tween = Tween.Custom(this, 0.40f, 1f, 0.11f,
                    (host, a) =>
                    {
                        if (host == null || capturedGroup == null) return;
                        capturedGroup.alpha = a;
                        capturedGroup.interactable = true;
                        capturedGroup.blocksRaycasts = true;
                    }, Ease.OutCubic, startDelay: delay, useUnscaledTime: true);
                staggerTweens.Add(tween);
                order++;
            }
        }

        private static T GetOrAdd<T>(GameObject target) where T : Component
        {
            var component = target.GetComponent<T>();
            return component != null ? component : target.AddComponent<T>();
        }

        private void TriggerChildPanelSheens()
        {
            foreach (var border in GetComponentsInChildren<FormalPixelBorder>(true))
            {
                if (!border.gameObject.activeInHierarchy) continue;
                if (border.GetComponentInParent<Selectable>() == null)
                    border.TriggerSheen();
            }
            foreach (var border in GetComponentsInChildren<FormalBackroomBorder>(true))
            {
                if (!border.gameObject.activeInHierarchy) continue;
                if (border.GetComponentInParent<Selectable>() == null)
                    border.TriggerSheen();
            }
        }

        private void OnPreferenceChanged()
        {
            if (!GuiMotionPreferences.ReducedMotion) return;
            StopTweens();
            if (group != null && allowAlphaFade) group.alpha = restingAlpha;
        }

        private bool HasAliveStagger()
        {
            for (var i = 0; i < staggerTweens.Count; i++)
                if (staggerTweens[i].isAlive) return true;
            return false;
        }

        private void StopStaggerTweens()
        {
            for (var i = 0; i < staggerTweens.Count; i++)
                if (staggerTweens[i].isAlive) staggerTweens[i].Stop();
            staggerTweens.Clear();
            for (var i = 0; i < staggerTargets.Count; i++)
            {
                var target = staggerTargets[i];
                if (target.group != null) target.group.alpha = 1f;
                if (target.nudge != null) target.nudge.SetTransientOffset(0f, 0f);
            }
            staggerTargets.Clear();
        }

        private void StopTweens()
        {
            if (fadeTween.isAlive) fadeTween.Stop();
            StopStaggerTweens();
        }
    }

    /// <summary>Tactile brewing station feedback: temperature zone response, multi-wisp steam, cup settle, and serve pulse.</summary>
    [DisallowMultipleComponent]
    public sealed class FormalBrewingFeel : MonoBehaviour
    {
        private FormalServicePage page;
        private Text[] tempTicks = Array.Empty<Text>();
        private Image steamWispA, steamWispB;
        private FormalVertexNudge steamMainNudge, steamWispANudge, steamWispBNudge;
        private FormalVertexNudge cupNudge, leavesNudge, lidNudge, tempLabelNudge;
        private Tween cupBounceTween, lidSettleTween, tempPopTween;

        private string lastBaseId;
        private string lastAddonId;
        private int lastTemperature = -1;
        private TeaPreparationStage lastStage = (TeaPreparationStage)(-1);
        private bool lastBrewed;

        public void Bind(FormalServicePage servicePage)
        {
            if (servicePage == null) return;
            if (page == servicePage && steamWispA != null) return;
            page = servicePage;

            if (page.teaPanel != null)
            {
                var ticksRoot = page.teaPanel.transform.Find("TempTicks");
                if (ticksRoot != null)
                    tempTicks = ticksRoot.GetComponentsInChildren<Text>(true);
            }

            if (page.cupArt != null)
                cupNudge = GetOrAdd<FormalVertexNudge>(page.cupArt.gameObject);
            if (page.leavesInCup != null)
                leavesNudge = GetOrAdd<FormalVertexNudge>(page.leavesInCup.gameObject);
            if (page.lid != null)
                lidNudge = GetOrAdd<FormalVertexNudge>(page.lid.gameObject);
            if (page.preparationTemperature != null)
                tempLabelNudge = GetOrAdd<FormalVertexNudge>(page.preparationTemperature.gameObject);

            EnsureSteamWisps();
        }

        private void EnsureSteamWisps()
        {
            if (page == null || page.cup == null || page.cupSteamArt == null) return;
            steamMainNudge = GetOrAdd<FormalVertexNudge>(page.cupSteamArt.gameObject);
            if (steamWispA == null) steamWispA = CreateSteamEcho("CupSteamWispA", page.cupSteamArt);
            if (steamWispB == null) steamWispB = CreateSteamEcho("CupSteamWispB", page.cupSteamArt);
            steamWispANudge = GetOrAdd<FormalVertexNudge>(steamWispA.gameObject);
            steamWispBNudge = GetOrAdd<FormalVertexNudge>(steamWispB.gameObject);
        }

        private static T GetOrAdd<T>(GameObject target) where T : Component
        {
            var component = target.GetComponent<T>();
            return component != null ? component : target.AddComponent<T>();
        }

        private static Image CreateSteamEcho(string name, Image source)
        {
            var existing = source.transform.parent.Find(name);
            if (existing != null && existing.GetComponent<Image>() != null)
                return existing.GetComponent<Image>();

            var node = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(LayoutElement));
            node.transform.SetParent(source.transform.parent, false);
            node.GetComponent<LayoutElement>().ignoreLayout = true;
            var srcRect = source.rectTransform;
            var rect = (RectTransform)node.transform;
            rect.anchorMin = srcRect.anchorMin;
            rect.anchorMax = srcRect.anchorMax;
            rect.pivot = srcRect.pivot;
            rect.anchoredPosition = srcRect.anchoredPosition;
            rect.sizeDelta = srcRect.sizeDelta;
            rect.localScale = Vector3.one;

            var img = node.GetComponent<Image>();
            img.sprite = source.sprite;
            img.preserveAspect = true;
            img.raycastTarget = false;
            img.color = new Color(0.86f, 0.94f, 0.95f, 0f);
            node.SetActive(false);
            return img;
        }

        private void OnEnable() => GuiMotionPreferences.Changed += OnPreferenceChanged;

        private void OnDisable()
        {
            GuiMotionPreferences.Changed -= OnPreferenceChanged;
            StopTweens();
            ClearVisualOffsets();
            HideEchoWisps();
        }

        private void OnDestroy()
        {
            GuiMotionPreferences.Changed -= OnPreferenceChanged;
            StopTweens();
        }

        private void OnPreferenceChanged()
        {
            if (!GuiMotionPreferences.ReducedMotion) return;
            StopTweens();
            ClearVisualOffsets();
            HideEchoWisps();
        }

        public void SyncState(Day1Snapshot state, TeaPreparationData prep)
        {
            if (page == null || !page.gameObject.activeInHierarchy) return;
            var brewing = state != null && state.Phase == Day1Phase.Brewing;
            var baseId = prep?.baseId;
            var addonId = prep?.addonId ?? "osmanthus";
            var temp = prep?.temperature ?? 80;
            var stage = prep?.stage ?? TeaPreparationStage.Preparing;
            var brewed = state != null && state.Brewed;

            if (brewing)
            {
                if (!string.IsNullOrEmpty(baseId) && baseId != lastBaseId)
                {
                    PulseButton(page.leaves, BaseIndex(baseId));
                    TriggerCupBounce(-1.5f);
                }
                if (!string.IsNullOrEmpty(addonId) && addonId != lastAddonId && lastAddonId != null)
                {
                    PulseButton(page.addons, AddonIndex(addonId));
                }
                if (lastTemperature >= 0 && temp != lastTemperature)
                {
                    TriggerTempPop();
                    var sliderFeel = page.temperatureSlider != null ? page.temperatureSlider.GetComponent<FormalButtonFeel>() : null;
                    if (sliderFeel != null) sliderFeel.TriggerFlash();
                }
                if (stage != lastStage && lastStage != (TeaPreparationStage)(-1))
                {
                    if (stage == TeaPreparationStage.WaterAdded)
                    {
                        TriggerCupBounce(-1.2f);
                        PulseActionButton();
                    }
                    else if (stage == TeaPreparationStage.Lidded)
                    {
                        TriggerLidSettle();
                        PulseActionButton();
                    }
                    else if (stage == TeaPreparationStage.Steeping || stage == TeaPreparationStage.Ready)
                    {
                        PulseActionButton();
                    }
                }
            }

            if (brewed && !lastBrewed && page.feedbackPanel != null)
            {
                var reveal = page.feedbackPanel.GetComponent<FormalPanelReveal>();
                if (reveal != null) reveal.TriggerReveal();
            }

            lastBaseId = baseId;
            lastAddonId = addonId;
            lastTemperature = temp;
            lastStage = stage;
            lastBrewed = brewed;

            UpdateTemperatureFeedback(brewing, temp);
            UpdateSteamAndSteepingMotion(brewing, stage);
        }

        private void UpdateTemperatureFeedback(bool brewing, int temp)
        {
            if (page.theme == null || page.preparationTemperature == null) return;
            var editable = brewing && page.temperatureSlider != null && page.temperatureSlider.interactable;
            var coolColor = (Color)page.theme.neonCyan;
            var warmColor = (Color)page.theme.gold;
            var hotColor = (Color)new Color32(236, 122, 82, 255);
            Color zoneColor;
            if (!editable)
            {
                zoneColor = page.theme.secondary;
            }
            else if (temp <= 80)
            {
                var t = Mathf.Clamp01((temp - 70f) / 10f);
                zoneColor = Color.Lerp(coolColor, warmColor, t);
            }
            else
            {
                var t = Mathf.Clamp01((temp - 80f) / 10f);
                zoneColor = Color.Lerp(warmColor, hotColor, t);
            }

            if (brewing && page.temperatureSlider != null)
            {
                var target = page.temperatureSlider.targetGraphic;
                if (target != null) target.color = zoneColor;
                if (page.temperatureSlider.fillRect != null)
                {
                    var fill = page.temperatureSlider.fillRect.GetComponent<Image>();
                    if (fill != null) fill.color = zoneColor;
                }
                page.preparationTemperature.color = zoneColor;
            }

            for (var i = 0; i < tempTicks.Length; i++)
            {
                var tick = tempTicks[i];
                if (tick == null) continue;
                var active = false;
                Color activeColor = page.theme.secondary;
                if (tick.name == "Tick70") { active = temp <= 75; activeColor = coolColor; }
                else if (tick.name == "Tick80") { active = temp > 75 && temp < 85; activeColor = warmColor; }
                else if (tick.name == "Tick90") { active = temp >= 85; activeColor = hotColor; }
                tick.color = editable && active
                    ? activeColor
                    : new Color(page.theme.secondary.r, page.theme.secondary.g, page.theme.secondary.b, 0.72f);
            }
        }

        private void UpdateSteamAndSteepingMotion(bool brewing, TeaPreparationStage stage)
        {
            var showSteam = page.cupSteamArt != null && page.cupSteamArt.gameObject.activeInHierarchy;
            var reduced = GuiMotionPreferences.ReducedMotion;

            if (!showSteam || reduced)
            {
                if (steamMainNudge != null) steamMainNudge.SetPrimaryOffset(0f, 0f);
                HideEchoWisps();
            }
            else
            {
                EnsureSteamWisps();
                var speed = stage == TeaPreparationStage.Steeping ? 0.95f : 0.62f;
                var now = Time.unscaledTime * speed;
                ApplySteamWispPose(page.cupSteamArt, steamMainNudge, now, 0f, 1.0f);
                ApplySteamWispPose(steamWispA, steamWispANudge, now + 0.33f, -4f, 0.78f);
                ApplySteamWispPose(steamWispB, steamWispBNudge, now + 0.66f, 4f, 0.68f);
            }

            if (lidNudge != null && !lidSettleTween.isAlive)
            {
                var simmering = !reduced && brewing && stage == TeaPreparationStage.Steeping &&
                                page.lid != null && page.lid.gameObject.activeInHierarchy;
                var simmerY = simmering ? 0.35f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 7.5f)) : 0f;
                lidNudge.SetPrimaryOffset(0f, simmerY);
            }

            if (page.preparationAction != null)
            {
                var actionBorder = page.preparationAction.GetComponentInChildren<FormalPixelBorder>(true);
                if (actionBorder != null)
                    actionBorder.advancePrompt = !reduced && brewing && stage == TeaPreparationStage.Ready && page.preparationAction.IsInteractable();
            }

            if (page.infusionProgress != null)
            {
                var progBorder = page.infusionProgress.GetComponentInChildren<FormalPixelBorder>(true);
                if (progBorder != null)
                {
                    var pulsing = !reduced && brewing && stage == TeaPreparationStage.Steeping;
                    var amt = pulsing ? 0.45f + 0.55f * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 5.0f)) : 0f;
                    progBorder.SetMotionState(amt, 0f, 0f);
                }
            }
        }

        private void ApplySteamWispPose(Image wisp, FormalVertexNudge nudge, float phaseTime, float xOffset, float intensity)
        {
            if (wisp == null || nudge == null) return;
            if (!wisp.gameObject.activeSelf) wisp.gameObject.SetActive(true);
            wisp.sprite = page.cupSteamArt.sprite;
            var cycle = Mathf.Repeat(phaseTime, 1f);
            var riseY = cycle * 4.5f;
            var swayX = xOffset + Mathf.Sin(cycle * Mathf.PI * 2f) * 0.9f;
            nudge.SetPrimaryOffset(swayX, riseY);
            var alpha = Mathf.Sin(cycle * Mathf.PI) * 0.85f * intensity;
            wisp.color = new Color(0.86f, 0.94f, 0.95f, alpha);
        }

        private void HideEchoWisps()
        {
            if (steamWispA != null) steamWispA.gameObject.SetActive(false);
            if (steamWispB != null) steamWispB.gameObject.SetActive(false);
        }

        private void TriggerCupBounce(float startY)
        {
            if (GuiMotionPreferences.ReducedMotion || !Application.isPlaying) return;
            if (cupBounceTween.isAlive) cupBounceTween.Stop();
            cupBounceTween = Tween.Custom(this, startY, 0f, 0.20f,
                (host, y) =>
                {
                    if (host == null) return;
                    if (host.cupNudge != null) host.cupNudge.SetTransientOffset(0f, y);
                    if (host.leavesNudge != null) host.leavesNudge.SetTransientOffset(0f, y);
                }, Ease.OutBack, useUnscaledTime: true);
        }

        private void TriggerLidSettle()
        {
            if (GuiMotionPreferences.ReducedMotion || !Application.isPlaying) return;
            if (lidSettleTween.isAlive) lidSettleTween.Stop();
            lidSettleTween = Tween.Custom(this, 2.2f, 0f, 0.18f,
                (host, y) =>
                {
                    if (host == null || host.lidNudge == null) return;
                    host.lidNudge.SetTransientOffset(0f, y);
                }, Ease.OutBounce, useUnscaledTime: true);
        }

        private void TriggerTempPop()
        {
            if (GuiMotionPreferences.ReducedMotion || !Application.isPlaying || tempLabelNudge == null) return;
            if (tempPopTween.isAlive) tempPopTween.Stop();
            tempPopTween = Tween.Custom(this, 1.0f, 0f, 0.14f,
                (host, y) =>
                {
                    if (host == null || host.tempLabelNudge == null) return;
                    host.tempLabelNudge.SetTransientOffset(0f, y);
                }, Ease.OutCubic, useUnscaledTime: true);
        }

        private static void PulseButton(Button[] list, int index)
        {
            if (list == null || index < 0 || index >= list.Length || list[index] == null) return;
            var feel = list[index].GetComponent<FormalButtonFeel>();
            if (feel != null) feel.TriggerFlash();
        }

        private void PulseActionButton()
        {
            if (page.preparationAction == null) return;
            var feel = page.preparationAction.GetComponent<FormalButtonFeel>();
            if (feel != null) feel.TriggerFlash();
        }

        private static int BaseIndex(string id) => id switch
        {
            "white" => 0,
            "longjing" => 1,
            "oolong" => 2,
            "black" => 3,
            _ => -1
        };

        private static int AddonIndex(string id) => id switch
        {
            "osmanthus" => 0,
            "honey" => 1,
            "mint" => 2,
            "aged_peel" => 3,
            _ => -1
        };

        private void StopTweens()
        {
            if (cupBounceTween.isAlive) cupBounceTween.Stop();
            if (lidSettleTween.isAlive) lidSettleTween.Stop();
            if (tempPopTween.isAlive) tempPopTween.Stop();
        }

        private void ClearVisualOffsets()
        {
            if (steamMainNudge != null) steamMainNudge.SetPrimaryOffset(0f, 0f);
            if (steamWispANudge != null) steamWispANudge.SetPrimaryOffset(0f, 0f);
            if (steamWispBNudge != null) steamWispBNudge.SetPrimaryOffset(0f, 0f);
            if (cupNudge != null) cupNudge.SetTransientOffset(0f, 0f);
            if (leavesNudge != null) leavesNudge.SetTransientOffset(0f, 0f);
            if (lidNudge != null) { lidNudge.SetPrimaryOffset(0f, 0f); lidNudge.SetTransientOffset(0f, 0f); }
            if (tempLabelNudge != null) tempLabelNudge.SetTransientOffset(0f, 0f);
        }
    }

    /// <summary>Auto-wires and updates non-layout Formal UI motion across all 640x360 production pages.</summary>
    [DisallowMultipleComponent]
    public sealed class FormalMotionCoordinator : MonoBehaviour
    {
        private Day1View view;
        private readonly HashSet<Component> boundPages = new HashSet<Component>();
        private readonly Dictionary<Component, int> scannedSignatures = new Dictionary<Component, int>();
        private FormalCinematicControls cachedCinematic;
        private string lastDialogueKey;

        public static FormalMotionCoordinator Attach(Day1View owner)
        {
            if (owner == null) return null;
            var coordinator = owner.GetComponent<FormalMotionCoordinator>();
            if (coordinator == null) coordinator = owner.gameObject.AddComponent<FormalMotionCoordinator>();
            coordinator.view = owner;
            return coordinator;
        }

        public void SyncAll(Day1View owner, Day1Snapshot snapshot, TeaPreparationData prep,
            bool dialogueSettled, string dialogueLineKey, IReadOnlyList<Button> toolbarButtons)
        {
            if (owner == null) return;
            view = owner;

            SyncUtilityPages();
            SyncArchivePages();
            SyncBackroomPages();
            SyncFinalUiPages();
            SyncExtrasPages();
            SyncTeaGuidance();
            SyncServicePage(snapshot, prep, dialogueSettled, dialogueLineKey);
            SyncNarrativePage(dialogueSettled, dialogueLineKey);
            SyncCinematicControls();
            SyncToolbarButtons(toolbarButtons);
        }

        public void TriggerPhoneNavigationSheen()
        {
            if (view == null || view.FormalPhonePage == null) return;
            var shell = view.FormalPhonePage.transform.Find("PhoneShell");
            if (shell == null) return;
            var border = shell.GetComponentInChildren<FormalBackroomBorder>(true);
            if (border != null && border.gameObject.activeInHierarchy) border.TriggerSheen();
        }

        private void SyncUtilityPages()
        {
            foreach (var page in view.GetComponentsInChildren<FormalUtilityPage>(true))
            {
                if (page == null) continue;
                if (boundPages.Add(page))
                {
                    if (page.kind == FormalUtilityPageKind.MainMenu)
                    {
                        AttachPanelReveal(FindChild(page.transform, "MenuPanel"));
                        AttachPanelReveal(FindChild(page.transform, "TitlePanel"));
                    }
                    else
                    {
                        AttachPanelReveal(FindChild(page.transform, "SettingsSurface"));
                    }
                    AttachButtonsUnder(page.transform);
                }

                if (!page.gameObject.activeInHierarchy) continue;
                var sig = CountDescendants(page.transform);
                if (!scannedSignatures.TryGetValue(page, out var prev) || prev != sig)
                {
                    scannedSignatures[page] = sig;
                    AttachButtonsUnder(page.transform);
                }
            }
        }

        private void SyncArchivePages()
        {
            foreach (var page in view.GetComponentsInChildren<FormalArchivePage>(true))
            {
                if (page == null) continue;
                if (boundPages.Add(page))
                {
                    AttachPanelReveal(FindChild(page.transform, "PageSurface"));
                    AttachButtonsUnder(page.transform);
                }
                if (!page.gameObject.activeInHierarchy) continue;
                var sig = CountDescendants(page.transform);
                if (!scannedSignatures.TryGetValue(page, out var prev) || prev != sig)
                {
                    scannedSignatures[page] = sig;
                    AttachButtonsUnder(page.transform);
                    if (page.kind != FormalArchivePageKind.Journal && page.scroll != null && page.scroll.content != null)
                    {
                        var surfaceNode = FindChild(page.transform, "PageSurface");
                        var surfaceHost = surfaceNode != null ? surfaceNode : page.gameObject;
                        var surfaceReveal = surfaceHost.GetComponent<FormalPanelReveal>();
                        if (surfaceReveal != null) surfaceReveal.PlayCardStagger(page.scroll.content, sig.ToString());
                    }
                }
            }
        }

        private void SyncBackroomPages()
        {
            foreach (var page in view.GetComponentsInChildren<FormalBackroomPage>(true))
            {
                if (page == null) continue;
                if (boundPages.Add(page))
                {
                    if (page.kind == FormalBackroomPageKind.Phone)
                    {
                        AttachPanelReveal(FindChild(page.transform, "PhoneShell"));
                        var composerSlot = page.Find("composer");
                        if (composerSlot != null && composerSlot.rect != null) AttachPanelReveal(composerSlot.rect.gameObject);
                        var replyBarSlot = page.Find("replyBar");
                        if (replyBarSlot != null && replyBarSlot.rect != null) AttachPanelReveal(replyBarSlot.rect.gameObject);
                    }
                    else if (page.kind == FormalBackroomPageKind.Room)
                    {
                        AttachPanelReveal(FindChild(page.transform, "RoomHeader"));
                        AttachPanelReveal(FindChild(page.transform, "NightDesk"));
                    }
                    else
                        AttachPanelReveal(FindChild(page.transform, "QuietTeahouse"));
                    AttachButtonsUnder(page.transform);
                }

                if (!page.gameObject.activeInHierarchy) continue;
                var sig = CountDescendants(page.transform);
                Transform phoneContent = null;
                if (page.kind == FormalBackroomPageKind.Phone)
                {
                    var scroll = page.GetComponentInChildren<ScrollRect>(true);
                    phoneContent = scroll != null ? scroll.content : null;
                }
                if (!scannedSignatures.TryGetValue(page, out var prev) || prev != sig)
                {
                    scannedSignatures[page] = sig;
                    AttachButtonsUnder(page.transform);
                    if (page.kind == FormalBackroomPageKind.Phone && phoneContent != null)
                    {
                        var shell = FindChild(page.transform, "PhoneShell");
                        var shellReveal = shell != null ? shell.GetComponent<FormalPanelReveal>() : null;
                        if (shellReveal != null) shellReveal.PlayCardStagger(phoneContent, sig.ToString());
                    }
                }
            }
        }

        private void SyncFinalUiPages()
        {
            foreach (var page in view.GetComponentsInChildren<FormalFinalUiPage>(true))
            {
                if (page == null) continue;
                if (boundPages.Add(page))
                {
                    if (page.kind == FormalFinalUiKind.Notice)
                        FormalPanelReveal.Attach(page.gameObject, fadeAlpha: true, keepNonInteractive: true);
                    else
                    {
                        var surfaceNode = FindChild(page.transform, "Surface");
                        var surface = surfaceNode != null ? surfaceNode : page.gameObject;
                        FormalPanelReveal.Attach(surface, fadeAlpha: true, keepNonInteractive: false);
                    }
                    AttachButtonsUnder(page.transform);
                }
                if (!page.gameObject.activeInHierarchy) continue;
                var sig = CountDescendants(page.transform);
                if (!scannedSignatures.TryGetValue(page, out var prev) || prev != sig)
                {
                    scannedSignatures[page] = sig;
                    AttachButtonsUnder(page.transform);
                }
            }
        }

        private void SyncExtrasPages()
        {
            foreach (var page in view.GetComponentsInChildren<FormalGalleryPage>(true))
            {
                if (page == null) continue;
                if (boundPages.Add(page))
                    AttachButtonsUnder(page.transform);
                if (!page.gameObject.activeInHierarchy) continue;
                var sig = CountDescendants(page.transform);
                if (!scannedSignatures.TryGetValue(page, out var prev) || prev != sig)
                {
                    scannedSignatures[page] = sig;
                    AttachButtonsUnder(page.transform);
                }
            }
            foreach (var page in view.GetComponentsInChildren<FormalStaffRollPage>(true))
            {
                if (page == null) continue;
                if (boundPages.Add(page))
                    AttachButtonsUnder(page.transform);
                if (!page.gameObject.activeInHierarchy) continue;
                var sig = CountDescendants(page.transform);
                if (!scannedSignatures.TryGetValue(page, out var prev) || prev != sig)
                {
                    scannedSignatures[page] = sig;
                    AttachButtonsUnder(page.transform);
                }
            }
        }

        private void SyncTeaGuidance()
        {
            var guide = view.TeaGuidance;
            if (guide == null) return;
            if (boundPages.Add(guide))
            {
                AttachPanelReveal(FindChild(guide.transform, "Surface"));
                AttachButtonsUnder(guide.transform);
            }
            if (!guide.gameObject.activeInHierarchy) return;
            var sig = CountDescendants(guide.transform);
            if (!scannedSignatures.TryGetValue(guide, out var prev) || prev != sig)
            {
                scannedSignatures[guide] = sig;
                AttachButtonsUnder(guide.transform);
            }
        }

        private void SyncServicePage(Day1Snapshot snapshot, TeaPreparationData prep, bool dialogueSettled, string dialogueLineKey)
        {
            var page = view.FormalServicePage;
            if (page == null) return;
            if (boundPages.Add(page))
            {
                AttachPanelReveal(page.choicesPanel);
                AttachPanelReveal(page.observationPanel);
                AttachPanelReveal(page.feedbackPanel);
                AttachPanelReveal(page.dialoguePanel);
                AttachPanelReveal(page.actionPanel);
                // teaPanel owns page.teaControls CanvasGroup (reset every Render); use border sheen only.
                FormalPanelReveal.Attach(page.teaPanel, fadeAlpha: false);
                var brewingFeel = page.GetComponent<FormalBrewingFeel>();
                if (brewingFeel == null) brewingFeel = page.gameObject.AddComponent<FormalBrewingFeel>();
                brewingFeel.Bind(page);
                AttachButtonsUnder(page.transform);
            }

            if (!page.gameObject.activeInHierarchy) return;
            var sig = CountDescendants(page.transform);
            if (!scannedSignatures.TryGetValue(page, out var prev) || prev != sig)
            {
                scannedSignatures[page] = sig;
                AttachButtonsUnder(page.transform);
            }

            if (page.choicesPanel != null && page.choicesPanel.activeInHierarchy)
            {
                var reveal = page.choicesPanel.GetComponent<FormalPanelReveal>();
                if (reveal != null)
                {
                    var choiceSig = BuildChoiceSignature(page.choices, page.choiceLabels, dialogueLineKey);
                    reveal.PlayChoiceStagger(page.choices, choiceSig);
                }
            }

            if (page.advance != null)
            {
                var advBorder = page.advance.GetComponentInChildren<FormalPixelBorder>(true);
                if (advBorder != null)
                    advBorder.advancePrompt = page.advance.gameObject.activeInHierarchy && page.advance.IsInteractable() && dialogueSettled;
            }
            if (page.feedbackContinue != null)
            {
                var fbBorder = page.feedbackContinue.GetComponentInChildren<FormalPixelBorder>(true);
                if (fbBorder != null)
                    fbBorder.advancePrompt = page.feedbackContinue.gameObject.activeInHierarchy && page.feedbackContinue.IsInteractable();
            }

            if (page.dialoguePanel != null && page.dialoguePanel.activeInHierarchy &&
                !string.IsNullOrEmpty(dialogueLineKey) && dialogueLineKey != lastDialogueKey)
            {
                lastDialogueKey = dialogueLineKey;
                var nameplateBorder = page.nameplate != null ? page.nameplate.GetComponentInChildren<FormalPixelBorder>(true) : null;
                if (nameplateBorder != null && nameplateBorder.gameObject.activeInHierarchy)
                    nameplateBorder.TriggerSheen();
            }

            var feel = page.GetComponent<FormalBrewingFeel>();
            if (feel != null) feel.SyncState(snapshot, prep);
        }

        private void SyncNarrativePage(bool dialogueSettled, string dialogueLineKey)
        {
            var page = view.FormalNarrativePage;
            if (page == null) return;
            if (boundPages.Add(page))
            {
                AttachPanelReveal(page.normalGroup);
                AttachPanelReveal(page.promptGroup);
                AttachPanelReveal(page.choiceGroup);
                AttachPanelReveal(page.confirmGroup);
                AttachButtonsUnder(page.transform);
            }

            if (!page.gameObject.activeInHierarchy) return;
            var sig = CountDescendants(page.transform);
            if (!scannedSignatures.TryGetValue(page, out var prev) || prev != sig)
            {
                scannedSignatures[page] = sig;
                AttachButtonsUnder(page.transform);
            }

            if (page.choiceGroup != null && page.choiceGroup.activeInHierarchy)
            {
                var reveal = page.choiceGroup.GetComponent<FormalPanelReveal>();
                if (reveal != null)
                {
                    var choiceSig = BuildChoiceSignature(view.ChoiceButtons, null, dialogueLineKey);
                    reveal.PlayChoiceStagger(view.ChoiceButtons, choiceSig);
                }
            }

            if (view.AdvanceButton != null && view.AdvanceButton.transform.IsChildOf(page.transform))
            {
                var advBorder = view.AdvanceButton.GetComponentInChildren<FormalPixelBorder>(true);
                if (advBorder != null)
                    advBorder.advancePrompt = view.AdvanceButton.gameObject.activeInHierarchy && view.AdvanceButton.IsInteractable() && dialogueSettled;
            }
        }

        private void SyncCinematicControls()
        {
            var controls = view.GetComponentInChildren<FormalCinematicControls>(true);
            if (controls == null) return;
            if (controls != cachedCinematic)
            {
                cachedCinematic = controls;
                AttachPanelReveal(FindChild(controls.transform, "HeadingSurface"));
                var dialogueSlot = controls.Find("dialogue");
                if (dialogueSlot != null && dialogueSlot.rect != null)
                    AttachPanelReveal(dialogueSlot.rect.gameObject);
                AttachButtonsUnder(controls.transform);
            }
            if (!controls.gameObject.activeInHierarchy) return;
            var sig = (controls.IsBound ? 1000 : 0) + CountDescendants(controls.transform);
            if (!scannedSignatures.TryGetValue(controls, out var prev) || prev != sig)
            {
                scannedSignatures[controls] = sig;
                AttachButtonsUnder(controls.transform);
            }
        }

        private static GameObject FindChild(Transform parent, string name)
        {
            if (parent == null) return null;
            var child = parent.Find(name);
            return child != null ? child.gameObject : null;
        }

        private static void SyncToolbarButtons(IReadOnlyList<Button> toolbarButtons)
        {
            if (toolbarButtons == null) return;
            for (var i = 0; i < toolbarButtons.Count; i++)
            {
                var button = toolbarButtons[i];
                if (button == null) continue;
                var borderTransform = button.transform.Find("FormalToolbarBorder");
                var formalActive = borderTransform != null && borderTransform.gameObject.activeSelf;
                var feel = button.GetComponent<FormalButtonFeel>();
                if (formalActive)
                {
                    if (feel == null) feel = FormalButtonFeel.Attach(button);
                    else if (!feel.enabled) feel.enabled = true;
                }
                else if (feel != null && feel.enabled)
                {
                    feel.enabled = false;
                }
            }
        }

        private static void AttachPanelReveal(GameObject panel)
        {
            if (panel == null) return;
            FormalPanelReveal.Attach(panel, fadeAlpha: true, keepNonInteractive: false);
        }

        private static int CountDescendants(Transform root)
        {
            if (root == null) return 0;
            var direct = root.childCount;
            var total = direct;
            for (var i = 0; i < direct; i++)
                total += CountDescendants(root.GetChild(i));
            return total;
        }

        private static void AttachButtonsUnder(Transform root)
        {
            if (root == null) return;
            foreach (var selectable in root.GetComponentsInChildren<Selectable>(true))
            {
                if (selectable == null || selectable is Scrollbar) continue;
                foreach (var legacy in selectable.GetComponents<GuiButtonMotion>())
                    if (legacy != null) legacy.enabled = false;
                foreach (var ring in selectable.GetComponents<Day1FocusRing>())
                    if (ring != null) ring.enabled = false;
                var oldBorder = selectable.transform.Find("GuiMotionBorder");
                if (oldBorder != null) oldBorder.gameObject.SetActive(false);
                FormalButtonFeel.Attach(selectable);
            }
        }

        private static string BuildChoiceSignature(IReadOnlyList<Button> choices, IReadOnlyList<Text> labels, string key)
        {
            if (choices == null) return key ?? "";
            var builder = new System.Text.StringBuilder(key ?? "");
            for (var i = 0; i < choices.Count; i++)
            {
                var c = choices[i];
                if (c == null) continue;
                builder.Append('|').Append(c.gameObject.activeSelf ? '1' : '0');
                var label = labels != null && i < labels.Count ? labels[i] : c.GetComponentInChildren<Text>(true);
                if (label != null)
                    builder.Append(':').Append(label.text);
            }
            return builder.ToString();
        }
    }
}
