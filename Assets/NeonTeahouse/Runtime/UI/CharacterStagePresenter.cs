using System;
using System.Collections;
using System.Collections.Generic;
using Live2D.Cubism.Framework.Motion;
using Live2D.Cubism.Framework.MotionFade;
using NeonTeahouse.Content;
using NeonTeahouse.Flow;
using UnityEngine;

namespace NeonTeahouse.UI
{
    public sealed partial class CharacterStagePresenter : MonoBehaviour
    {
        private enum Page { Hidden, Business, Dialogue, Backroom }

        private sealed class Slot
        {
            public CharacterModelProfile Profile;
            public GameObject Owner;
            public GameObject Model;
            public SpriteRenderer Sprite;
            public CubismCharacterPresenter Cubism;
            public PixelCharacterPortrait Pixel;
            public StaticPortraitActor StaticPortrait;
            public Day1Snapshot PersistentSnapshot;
            public string PersistentLineKey, PixelFocusCommand, PixelTearCommand;
            public string PixelRecoveryScene;
            public CubismMotionController MotionController;
            public ICubismFadeState[] FadeStates;
            public Day1PresenterChain Chain;
            public bool Shown;
            public bool Ready;
            public int WarmupFrame = -1;
            public bool IdleAccepted;
            public string MotionAccepted;
            public string ExpressionAccepted;
            public Coroutine PendingExpression;
            public readonly List<Renderer> Renderers = new List<Renderer>();
        }

        private CharacterModelRegistry registry;
        private Slot protagonist;
        private Slot guest;
        private CharacterModelProfile selectedGuest;
        private readonly List<string> visibleIds = new List<string>();
        private readonly HashSet<string> warnings = new HashSet<string>(StringComparer.Ordinal);
        private readonly Vector3[] viewportCorners = new Vector3[4];
        private Day1Snapshot snapshot;
        private Day1Content content;
        private Day1View view;
        private DayCueEntry cue;
        private DialogueLine line;
        private string lineKey;
        private string gestureTag;
        private string expressionTag;
        private string grade;
        private Day1Phase phase;
        private PresenterMode mode;
        private Page page;
        private int night;
        private bool suspended = true;
        private Slot speakerSlot;
        public ulong PresentationLifecycleRevision { get; private set; }

        public IReadOnlyList<string> VisibleCharacterIds
        {
            get { UpdateVisibleIds(); return visibleIds.AsReadOnly(); }
        }

        public void Configure(CharacterModelRegistry value)
        {
            PresentationLifecycleRevision++;
            Suspend();
            Release(ref protagonist);
            Release(ref guest);
            selectedGuest = null;
            content = null;
            registry = value;
        }

        public void Refresh(Day1Snapshot state, Day1Content dayContent, Day1View dayView,
            DayCueEntry entry, bool force = false)
        {
            if (state == null || dayContent == null || dayView == null || !isActiveAndEnabled)
            { Suspend(); return; }

            var nextPage = ResolvePage(state, dayView);
            if (nextPage == Page.Hidden) { SuspendForView(dayView); return; }
            var nextMode = state.settings == null ? PresenterMode.FramePrimary : state.settings.presenterMode;
            var nextNight = Day1Nights.Of(state);
            var pageChanged = nextNight != night || nextPage != page || content != dayContent;
            var modeChanged = nextMode != mode;
            // A native same-line refresh must not replay a contact after menu resume.
            var reset = suspended || pageChanged || modeChanged || force && !nativePixelCharacters;
            var nextLine = dayView.CurrentDialogueLine;
            var nextKey = dayView.CurrentDialogueLineKey;
            var production = ProductionDirection(nextKey);
            var nextOutfit = production?.takiOutfit ?? "casual";
            if (nextOutfit != currentOutfit) reset = true;
            currentOutfit = nextOutfit;
            var direction = state.Phase == Day1Phase.Narrative
                ? NarrativeSequencePlayer.Current(dayContent, state)?.behavior : null;
            if (production?.behavior != null && !string.IsNullOrEmpty(production.behavior.tag)) direction = production.behavior;
            var directedCue = ResolveBehavior(direction, nextKey);
            if (directedCue != null) entry = directedCue;
            var nextBehaviorTarget = direction?.targetId;
            if (nativePixelCharacters && !string.IsNullOrEmpty(production?.nativeGestureTag) &&
                SceneCharacter(production.nativeTargetId) != null)
            {
                entry = new DayCueEntry { lineKey = nextKey, gestureTag = production.nativeGestureTag,
                    expressionTag = entry?.lineKey == nextKey ? entry.expressionTag : null };
                nextBehaviorTarget = production.nativeTargetId;
            }
            var nextCue = entry != null && nextKey != null &&
                string.Equals(entry.lineKey, nextKey, StringComparison.Ordinal) ? entry : null;
            var rowChanged = (nextLine == null) != (line == null) ||
                nextLine?.speaker != line?.speaker || nextLine?.text != line?.text || nextKey != lineKey ||
                nextCue?.gestureTag != gestureTag || nextCue?.expressionTag != expressionTag ||
                nextBehaviorTarget != behaviorTargetId ||
                state.Phase != phase || state.Grade != grade;

            var nativeTeaHandoff = CaptureNativeTeaFeedbackHandoff(state, dayContent, nextKey, nextCue?.gestureTag, nextBehaviorTarget);
            if (reset || rowChanged) CancelReaction();
            if (reset) ResetAll();
            else if (rowChanged) ResetPlayback(speakerSlot);
            snapshot = state;
            content = dayContent;
            view = dayView;
            AttachPixelDialogue(dayView);
            cue = nextCue;
            line = nextLine;
            lineKey = nextKey;
            gestureTag = nextCue?.gestureTag;
            expressionTag = nextCue?.expressionTag;
            behaviorTargetId = nextBehaviorTarget;
            phase = state.Phase;
            grade = state.Grade;
            mode = nextMode;
            page = nextPage;
            night = nextNight;
            suspended = false;

            var primary = SceneCharacter("taki");
            var customer = registry == null ? null : registry.FindCustomer(dayContent.customer?.id);
            var hasCustomer = !string.IsNullOrWhiteSpace(dayContent.customer?.id);
            if (hasCustomer && customer == null && page != Page.Backroom)
                Warn(dayContent.customer.id, "customer", dayContent.customer.id, "customer is not registered");
            if (pageChanged) selectedGuest = customer;
            var speakingProfile = string.IsNullOrEmpty(behaviorTargetId) ? ResolveSpeaker() :
                SceneCharacter(behaviorTargetId);
            if (state.Phase == Day1Phase.Narrative)
                selectedGuest = SceneCharacter(dayView.CurrentNarrativeGuestId);
            if (page == Page.Dialogue && speakingProfile != null && speakingProfile != primary)
                selectedGuest = speakingProfile;

            EnsureSlot(ref protagonist, primary,
                (!nativePixelCharacters || !dayView.ServiceWorkspaceVisible || !hasCustomer) &&
                (page == Page.Dialogue || page == Page.Backroom || (page == Page.Business && !hasCustomer)), modeChanged);
            EnsureSlot(ref guest, page == Page.Dialogue ? selectedGuest : customer,
                page == Page.Dialogue || (page == Page.Business && customer != null), modeChanged);
            var previousSpeaker = speakerSlot;
            speakerSlot = FindVisibleSlot(speakingProfile);
            if (previousSpeaker != speakerSlot && previousSpeaker != null &&
                (previousSpeaker == protagonist || previousSpeaker == guest))
                ResetPlayback(previousSpeaker);
            RecoverPixelPresentation();
            ApplyNativeTeaFeedbackHandoff(nativeTeaHandoff, nextKey, nextCue?.gestureTag);
            // During play the stage owns its one per-frame tick. Discrete Refresh calls
            // update inputs without ticking a second time from Bootstrap.Update.
            if (!Application.isPlaying) Tick();
            if (nativePixelCharacters) ApplyPixelSpeech(dayView.DialogueRevealState);
        }

        public void Suspend()
        {
            ClearPixelRecovery();
            SuspendCore();
        }

        private void SuspendCore()
        {
            CancelReaction();
            ResetAll();
            Hide(protagonist);
            Hide(guest);
            suspended = true;
            speakerSlot = null;
            line = null;
            lineKey = null;
            snapshot = null;
            AttachPixelDialogue(null);
            view = null;
            cue = null;
            behaviorTargetId = null;
            visibleIds.Clear();
        }

        private static Page ResolvePage(Day1Snapshot state, Day1View currentView)
        {
            if (currentView.MenuVisible || currentView.StoryVisible ||
                (currentView.CabinetVisible && !Active(currentView.BackroomPanel))) return Page.Hidden;
            if (!Active(currentView.DialoguePanel) && !Active(currentView.ActionPanel) &&
                !Active(currentView.TeaPanel) && !Active(currentView.FeedbackPanel) &&
                !Active(currentView.BackroomPanel)) return Page.Hidden;
            switch (state.Phase)
            {
                case Day1Phase.Intro:
                case Day1Phase.Conversation:
                case Day1Phase.PostTeaChoice:
                case Day1Phase.IdentityReveal:
                case Day1Phase.Departure: return Page.Dialogue;
                case Day1Phase.Narrative: return Page.Dialogue;
                case Day1Phase.Backroom: return Page.Backroom;
                case Day1Phase.Ready:
                case Day1Phase.Observation:
                case Day1Phase.Brewing:
                case Day1Phase.Feedback: return Page.Business;
                default: return Page.Hidden;
            }
        }

        private static bool Active(GameObject value) => value != null && value.activeInHierarchy;

        private CharacterModelProfile ResolveSpeaker()
        {
            if (!string.IsNullOrEmpty(line?.id))
                return string.IsNullOrEmpty(line.speakerId) ? null : SceneCharacter(line.speakerId);
            if (line == null || string.IsNullOrEmpty(line.speaker) ||
                line.speaker == "旁白" || line.speaker == "回应") return null;
            var result = registry == null ? null : SceneProfile(registry.FindSpeaker(line.speaker));
            if (result == null) Warn(line.speaker, "speaker", lineKey, "speaker is not registered");
            return result;
        }

        private Slot FindVisibleSlot(CharacterModelProfile profile)
        {
            if (profile == null) return null;
            if (protagonist != null && protagonist.Shown && protagonist.Profile == profile) return protagonist;
            if (guest != null && guest.Shown && guest.Profile == profile) return guest;
            return null;
        }

        private void EnsureSlot(ref Slot slot, CharacterModelProfile profile, bool show, bool rebuild)
        {
            if (profile != null && NarrativeIdentity.ObscuresFace(lineKey, profile.characterId)) show = false;
            if (slot != null && (slot.Profile != profile || rebuild)) Release(ref slot);
            if (!show || profile == null) { Hide(slot); return; }
            if (slot == null)
            {
                slot = new Slot { Profile = profile, Owner = new GameObject("Character " + profile.characterId) };
                slot.Owner.transform.SetParent(transform, false);
                if (nativePixelCharacters)
                {
                    if (mode == PresenterMode.StaticOnly && CreateStaticPortraitSlot(slot))
                    {
                        slot.Shown = true;
                        return;
                    }
                    if (CreatePixelSlot(slot))
                    {
                        slot.Shown = true;
                        return;
                    }
                }
                StaticCharacterPresenter fallback = null;
                if (profile.fallbackSprite != null)
                {
                    var spriteObject = new GameObject("Same identity fallback");
                    spriteObject.transform.SetParent(slot.Owner.transform, false);
                    slot.Sprite = spriteObject.AddComponent<SpriteRenderer>();
                    slot.Sprite.sprite = profile.fallbackSprite;
                    slot.Sprite.enabled = false;
                    fallback = spriteObject.AddComponent<StaticCharacterPresenter>();
                    fallback.Bind(slot.Sprite);
                }
                if (mode != PresenterMode.StaticOnly && profile.modelPrefab != null)
                {
                    slot.Model = Instantiate(profile.modelPrefab, slot.Owner.transform, false);
                    slot.Model.transform.localPosition = Vector3.zero;
                    slot.Model.transform.localScale = Vector3.one;
                    slot.Cubism = slot.Owner.AddComponent<CubismCharacterPresenter>();
                    slot.Cubism.Bind(profile, slot.Model);
                    slot.MotionController = slot.Model.GetComponentInChildren<CubismMotionController>(true);
                    slot.Cubism.Show();
                }
                slot.Chain = Day1PresenterChain.Build(mode, null, slot.Cubism, fallback);
            }
            if (!slot.Shown)
            {
                slot.Shown = true;
                if (slot.StaticPortrait != null)
                {
                    slot.StaticPortrait.gameObject.SetActive(true);
                    slot.Ready = slot.StaticPortrait.Ready;
                    return;
                }
                if (slot.Pixel != null)
                {
                    slot.Pixel.gameObject.SetActive(true);
                    slot.Ready = slot.Pixel.Ready;
                    return;
                }
                slot.Ready = slot.Cubism != null && slot.Cubism.IsReady;
                if (slot.Cubism != null && !slot.Ready && Application.isPlaying)
                {
                    // Let the owned model reach Start before selecting its fallback.
                    slot.Cubism.Show();
                    slot.WarmupFrame = Time.frameCount;
                }
                else SelectVisibility(slot);
            }
            if (slot.Pixel == null && slot.StaticPortrait == null && slot.Chain.Presenter == null)
                Warn(profile.characterId, "model", lineKey, "no model or same-identity fallback is available");
        }

        private void LateUpdate()
        {
            if (suspended) return;
            if (view == null || snapshot == null || ResolvePage(snapshot, view) == Page.Hidden)
            { SuspendForView(view); return; }
            Tick();
        }

        private void Tick()
        {
            if (suspended) return;
            UpdateNativeTeaFeedbackPause();
            UpdateVoiceLipSyncMouth();
            RefreshLayout();
            RefreshReadiness(protagonist);
            RefreshReadiness(guest);
            ApplyPersistentFocus(protagonist);
            ApplyPersistentFocus(guest);
            TickReaction();
            KeepIdle(protagonist);
            KeepIdle(guest);
            if (speakerSlot != null && speakerSlot != reactionSlot && Application.isPlaying && ModelVisible(speakerSlot))
            {
                if (speakerSlot.Cubism != null) speakerSlot.Cubism.LineKey = lineKey;
                ApplyMotion(speakerSlot);
                ApplyExpression(speakerSlot);
            }
            UpdateVisibleIds();
        }

        private void RefreshLayout()
        {
            if (!TryGetViewportMapping(out var camera, out var center, out var scale)) camera = null;
            ApplyLayout(protagonist, camera, center, scale);
            ApplyLayout(guest, camera, center, scale);
        }

        private bool TryGetViewportMapping(out Camera camera, out Vector2 center, out float scale)
        {
            camera = null;
            center = new Vector2(0.5f, 0.5f);
            scale = 1f;
            var viewport = view == null ? null : view.CharacterViewport;
            var canvas = viewport == null ? null : viewport.GetComponentInParent<Canvas>();
            if (canvas == null) return false;
            canvas = canvas.rootCanvas;
            if (canvas.renderMode == RenderMode.WorldSpace || canvas.gameObject.scene != gameObject.scene)
                return false;

            var overlay = canvas.renderMode == RenderMode.ScreenSpaceOverlay;
            camera = overlay ? Camera.main : canvas.worldCamera;
            // Never borrow an arbitrary camera from another scene or display.
            if (camera == null || camera.gameObject.scene != gameObject.scene ||
                camera.cameraType != CameraType.Game || !camera.gameObject.activeInHierarchy ||
                camera.targetDisplay != canvas.targetDisplay ||
                (overlay && camera.targetTexture != null)) return false;
            var cameraRect = camera.pixelRect;
            if (cameraRect.width <= 0f || cameraRect.height <= 0f) return false;

            viewport.GetWorldCorners(viewportCorners);
            var minimum = new Vector2(float.PositiveInfinity, float.PositiveInfinity);
            var maximum = new Vector2(float.NegativeInfinity, float.NegativeInfinity);
            for (var i = 0; i < viewportCorners.Length; i++)
            {
                var screen = RectTransformUtility.WorldToScreenPoint(overlay ? null : camera, viewportCorners[i]);
                minimum = Vector2.Min(minimum, screen);
                maximum = Vector2.Max(maximum, screen);
            }
            var size = maximum - minimum;
            if (size.x <= 0f || size.y <= 0f) return false;
            var screenCenter = (minimum + maximum) * 0.5f;
            center = new Vector2((screenCenter.x - cameraRect.x) / cameraRect.width,
                (screenCenter.y - cameraRect.y) / cameraRect.height);
            scale = Mathf.Min(size.x / cameraRect.width, size.y / cameraRect.height);
            return true;
        }

        private void ApplyLayout(Slot slot, Camera camera, Vector2 center, float scale)
        {
            if (slot == null || !slot.Shown) return;
            if (slot.StaticPortrait != null) { LayoutStaticPortraitSlot(slot); return; }
            if (slot.Pixel != null) { LayoutPixelSlot(slot); return; }
            var profile = slot.Profile;
            var position = page == Page.Dialogue ? profile.dialoguePosition : profile.businessPosition;
            var modelScale = profile.modelScale;
            if (camera != null)
            {
                // Fit the original full-camera composition uniformly around the reserved center.
                var projected = camera.WorldToViewportPoint(position);
                projected.x = center.x + (projected.x - 0.5f) * scale;
                projected.y = center.y + (projected.y - 0.5f) * scale;
                var mapped = camera.ViewportToWorldPoint(projected);
                position = new Vector3(mapped.x, mapped.y, position.z);
                modelScale = new Vector3(modelScale.x * scale, modelScale.y * scale, modelScale.z);
            }
            // Cubism's custom render pass reads the model root's local transform, not Owner.
            if (slot.Model != null)
            {
                slot.Model.transform.localPosition = position;
                slot.Model.transform.localScale = modelScale;
            }
            if (slot.Sprite != null)
            {
                slot.Sprite.transform.localPosition = position + Vector3.Scale(profile.fallbackOriginOffset, modelScale);
                slot.Sprite.transform.localScale = modelScale * (profile.fallbackScaleRatio > 0 ? profile.fallbackScaleRatio : 1f);
            }
        }

        private void RefreshReadiness(Slot slot)
        {
            if (slot == null || !slot.Shown || slot.Cubism == null) return;
            var ready = slot.Cubism.IsReady;
            var states = ready ? slot.MotionController?.GetFadeStates() : null;
            var layersChanged = states?.Length != slot.FadeStates?.Length;
            if (!layersChanged && states != null)
            {
                // OnEnable reuses the SDK array but replaces its layer objects.
                for (var i = 0; i < states.Length; i++)
                    if (!ReferenceEquals(states[i], slot.FadeStates[i])) { layersChanged = true; break; }
            }
            if (slot.WarmupFrame >= 0)
            {
                if (Time.frameCount <= slot.WarmupFrame) return;
                slot.WarmupFrame = -1;
            }
            else if (ready == slot.Ready && !layersChanged) return;
            ResetPlayback(slot);
            slot.Ready = ready;
            slot.FadeStates = states == null ? null : (ICubismFadeState[])states.Clone();
            SelectVisibility(slot);
        }

        private void SelectVisibility(Slot slot)
        {
            if (slot.Cubism != null && !slot.Cubism.IsReady && slot.Sprite == null)
            {
                slot.Cubism.Hide();
                Warn(slot.Profile.characterId, "model", lineKey,
                    "model is unavailable and no same-identity fallback exists");
                return;
            }
            slot.Chain.Presenter?.Show();
        }

        private void KeepIdle(Slot slot)
        {
            if (!Application.isPlaying || slot == null || !ModelVisible(slot) || slot.IdleAccepted ||
                slot == speakerSlot || slot == reactionSlot) return;
            if (slot.StaticPortrait != null)
            {
                slot.StaticPortrait.ApplyCue(DefaultMotion(slot.Profile), null, Day1ExpressionCue.ForPhase(phase, grade));
                slot.IdleAccepted = true;
                return;
            }
            if (slot.Pixel != null) { slot.IdleAccepted = slot.Pixel.PlayDefault(slot.Profile.idleTag); return; }
            var before = slot.Cubism.MotionRequestVersion;
            slot.Cubism.PlayIdle();
            slot.IdleAccepted = slot.Cubism.MotionRequestVersion > before;
        }

        private void ApplyMotion(Slot slot, string requestedTag = null, string requestKey = null)
        {
            var tag = requestedTag ?? gestureTag;
            if (slot.StaticPortrait != null)
            {
                var staticMotion = string.IsNullOrEmpty(tag) ? DefaultMotion(slot.Profile) : tag;
                var staticRequest = (requestKey ?? lineKey ?? "<unkeyed>") + "\n" + staticMotion;
                if (slot.MotionAccepted != staticRequest &&
                    slot.StaticPortrait.ApplyCue(staticMotion, expressionTag, Day1ExpressionCue.ForPhase(phase, grade)))
                {
                    slot.MotionAccepted = staticRequest;
                }
                return;
            }
            if (slot.Pixel != null)
            {
                var defaultRequest = string.IsNullOrEmpty(tag);
                if (string.IsNullOrEmpty(tag)) tag = DefaultMotion(slot.Profile);
                if (!slot.Pixel.CanPlay(tag)) tag = slot.Profile.idleTag;
                if (IsNativeTeaTextHandoff(slot, tag, requestKey)) return;
                var pixelRequest = (requestKey ?? lineKey ?? "<unkeyed>") + "\n" + tag;
                if (slot.MotionAccepted != pixelRequest &&
                    (defaultRequest ? slot.Pixel.PlayDefault(tag) : slot.Pixel.Play(tag))) slot.MotionAccepted = pixelRequest;
                return;
            }
            if (string.IsNullOrEmpty(tag)) tag = DefaultMotion(slot.Profile);
            else if (!slot.Cubism.CanPlayMotion(tag))
            {
                Warn(slot.Profile.characterId, "motion", tag, "missing motion mapping; using phase default");
                tag = DefaultMotion(slot.Profile);
            }
            if (!slot.Cubism.CanPlayMotion(tag)) tag = slot.Profile.idleTag;
            var request = (requestKey ?? lineKey ?? "<unkeyed>") + "\n" + tag;
            if (slot.MotionAccepted == request) return;
            var before = slot.Cubism.MotionRequestVersion;
            slot.Cubism.PlayTaggedMotion(tag, string.Equals(tag, slot.Profile.idleTag, StringComparison.Ordinal));
            if (slot.Cubism.MotionRequestVersion > before) slot.MotionAccepted = request;
        }

        private string DefaultMotion(CharacterModelProfile profile)
        {
            switch (phase)
            {
                case Day1Phase.Conversation: return profile.listenTag;
                case Day1Phase.Brewing:
                case Day1Phase.Feedback: return profile.pressureTag;
                case Day1Phase.Departure:
                case Day1Phase.Backroom: return profile.resolveTag;
                default: return profile.idleTag;
            }
        }

        private void ApplyExpression(Slot slot, string requestedTag = null, string requestKey = null, bool reaction = false)
        {
            if (slot.StaticPortrait != null)
            {
                var staticExpr = reaction ? requestedTag : requestedTag ?? expressionTag;
                var staticFallback = reaction ? CharacterExpression.Neutral : Day1ExpressionCue.ForPhase(phase, grade);
                var staticExprRequest = (requestKey ?? lineKey ?? "<unkeyed>") + "\n" + (staticExpr ?? "<default>");
                if (slot.ExpressionAccepted == staticExprRequest) return;
                if (slot.StaticPortrait.ApplyCue(gestureTag, staticExpr, staticFallback))
                    slot.ExpressionAccepted = staticExprRequest;
                return;
            }
            if (slot.Pixel != null)
            {
                if (!reaction && IsNativeTeaTextHandoff(slot, gestureTag))
                {
                    var teaTag = CharacterBehaviorFeedback.TeaGradeTag(grade);
                    if (slot.Pixel.CurrentExpressionTag != teaTag) slot.Pixel.SetExpression(teaTag);
                    return;
                }
                var pixelTag = reaction ? requestedTag : requestedTag ?? expressionTag;
                if (slot.Profile.motionControlsExpression && string.IsNullOrEmpty(pixelTag))
                { slot.Pixel.SetExpression(null); return; }
                if (string.IsNullOrEmpty(pixelTag))
                {
                    var pixelFallback = reaction ? CharacterExpression.Neutral : Day1ExpressionCue.ForPhase(phase, grade);
                    pixelTag = pixelFallback == CharacterExpression.Concerned ? slot.Profile.concernedTag :
                        pixelFallback == CharacterExpression.Relieved ? slot.Profile.relievedTag : "neutral";
                }
                var pixelRequest = (requestKey ?? lineKey ?? "<unkeyed>") + "\n" + pixelTag;
                if (slot.ExpressionAccepted == pixelRequest) return;
                if (slot.Pixel.SetExpression(pixelTag)) slot.ExpressionAccepted = pixelRequest;
                else Warn(slot.Profile.characterId, "expression", pixelTag, "native expression overlay is unavailable");
                return;
            }
            if (slot.Profile.motionControlsExpression && string.IsNullOrEmpty(requestedTag ?? expressionTag)) return;
            if (slot.PendingExpression != null) return;
            var fallback = reaction ? CharacterExpression.Neutral : Day1ExpressionCue.ForPhase(phase, grade);
            var tag = reaction ? requestedTag : expressionTag;
            if (!string.IsNullOrEmpty(tag) && !slot.Cubism.CanPlayExpression(tag))
            {
                Warn(slot.Profile.characterId, "expression", tag, "missing expression mapping; using phase default");
                tag = null;
            }
            if (string.IsNullOrEmpty(tag))
            {
                tag = fallback == CharacterExpression.Concerned ? slot.Profile.concernedTag :
                    fallback == CharacterExpression.Relieved ? slot.Profile.relievedTag : null;
                if (fallback != CharacterExpression.Neutral && !slot.Cubism.CanPlayExpression(tag))
                {
                    Warn(slot.Profile.characterId, "expression", tag, "phase expression unavailable; restoring neutral");
                    fallback = CharacterExpression.Neutral;
                    tag = null;
                }
            }
            var request = (requestKey ?? lineKey ?? "<unkeyed>") + "\n" + (tag ?? "<neutral>");
            if (slot.ExpressionAccepted == request) return;
            var before = slot.Cubism.ExpressionRequestVersion;
            if (string.IsNullOrEmpty(tag)) slot.Cubism.SetExpression(fallback);
            else slot.Cubism.PlayTaggedExpression(tag);
            slot.PendingExpression = StartCoroutine(ConfirmExpression(slot, request, before));
        }

        private IEnumerator ConfirmExpression(Slot slot, string request, int before)
        {
            for (var i = 0; i < 5; i++) yield return null;
            slot.PendingExpression = null;
            if (!suspended && slot.Shown && slot.Cubism != null &&
                slot.Cubism.ExpressionRequestVersion > before) slot.ExpressionAccepted = request;
        }

        private void ResetPlayback(Slot slot)
        {
            if (slot == null) return;
            if (slot.PendingExpression != null) StopCoroutine(slot.PendingExpression);
            slot.PendingExpression = null;
            slot.Cubism?.StopAndReset();
            slot.Pixel?.CloseMouth();
            slot.Pixel?.SetExpression(null);
            if (slot.StaticPortrait != null) slot.StaticPortrait.SetVariant("neutral");
            slot.IdleAccepted = false;
            slot.MotionAccepted = null;
            slot.ExpressionAccepted = null;
        }

        private void ResetAll()
        {
            ResetPlayback(protagonist);
            ResetPlayback(guest);
        }

        private void Hide(Slot slot)
        {
            if (slot == null || !slot.Shown) return;
            slot.PixelRecoveryScene = null;
            ResetPlayback(slot);
            slot.Chain?.Presenter?.Hide();
            if (slot.StaticPortrait != null) slot.StaticPortrait.gameObject.SetActive(false);
            if (slot.Pixel != null) slot.Pixel.gameObject.SetActive(false);
            slot.Shown = false;
        }

        private static bool ModelVisible(Slot slot)
        {
            if (slot.StaticPortrait != null) return slot.Shown && slot.StaticPortrait.Ready && Active(slot.StaticPortrait.gameObject);
            if (slot.Pixel != null) return slot.Shown && slot.Pixel.Ready && Active(slot.Pixel.gameObject);
            return slot.Shown && slot.Cubism != null && slot.Cubism.IsReady && Active(slot.Model) &&
                slot.Cubism.CanServe(slot.Profile.idleTag);
        }

        private void UpdateVisibleIds()
        {
            visibleIds.Clear();
            AddVisible(protagonist);
            AddVisible(guest);
        }

        private void AddVisible(Slot slot)
        {
            if (slot == null || !slot.Shown || !Active(slot.Owner)) return;
            var spriteVisible = slot.Sprite != null && slot.Sprite.sprite != null &&
                slot.Sprite.enabled && Active(slot.Sprite.gameObject);
            var modelVisible = false;
            if (slot.StaticPortrait != null) modelVisible = ModelVisible(slot);
            else if (slot.Pixel != null) modelVisible = ModelVisible(slot);
            else if (ModelVisible(slot))
            {
                // Reuse the buffer: newly revived Cubism renderers are observed without
                // allocating a fresh array on every visibility query.
                slot.Model.GetComponentsInChildren(false, slot.Renderers);
                foreach (var renderer in slot.Renderers)
                    if (renderer != null && renderer.enabled && Active(renderer.gameObject)) { modelVisible = true; break; }
            }
            if ((spriteVisible || modelVisible) && !visibleIds.Contains(slot.Profile.characterId))
                visibleIds.Add(slot.Profile.characterId);
        }

        private void Release(ref Slot slot)
        {
            if (slot == null) return;
            Hide(slot);
            ResetPlayback(slot);
            if (speakerSlot == slot) speakerSlot = null;
            if (slot.StaticPortrait != null)
            {
                slot.StaticPortrait.gameObject.SetActive(false);
                if (Application.isPlaying) Destroy(slot.StaticPortrait.gameObject);
                else DestroyImmediate(slot.StaticPortrait.gameObject);
            }
            if (slot.Pixel != null)
            {
                slot.Pixel.gameObject.SetActive(false);
                if (Application.isPlaying) Destroy(slot.Pixel.gameObject);
                else DestroyImmediate(slot.Pixel.gameObject);
            }
            if (slot.Owner != null)
            {
                slot.Owner.SetActive(false);
                if (Application.isPlaying) Destroy(slot.Owner);
                else DestroyImmediate(slot.Owner);
            }
            slot = null;
        }

        private void Warn(string identity, string category, string resource, string reason)
        {
            var key = identity + "\n" + category + "\n" + lineKey + "\n" + resource;
            if (warnings.Add(key)) Debug.LogWarning("CharacterStagePresenter identity=" + identity +
                " category=" + category + " LineKey=" + lineKey + " resource=" + resource + ": " + reason, this);
        }

        private void OnEnable() { PresentationLifecycleRevision++; }
        private void OnDisable() { PresentationLifecycleRevision++; Suspend(); }
        private void OnDestroy()
        {
            Suspend();
            Release(ref protagonist);
            Release(ref guest);
        }
    }
}
