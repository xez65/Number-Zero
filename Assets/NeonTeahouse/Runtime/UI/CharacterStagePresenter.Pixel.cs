using UnityEngine;

namespace NeonTeahouse.UI
{
    public sealed partial class CharacterStagePresenter
    {
        [SerializeField] private bool nativePixelCharacters;
        private Day1View pixelDialogueView;
        private NeonTeahouse.UI.Production.VoiceLipSyncEnvelope voiceLipSync;
        private bool wasVoiceLipSyncActive;
        public bool NativePixelCharacters => nativePixelCharacters;

        public void SetVoiceLipSync(NeonTeahouse.UI.Production.VoiceLipSyncEnvelope envelope)
        {
            voiceLipSync = envelope;
        }

        private void UpdateVoiceLipSyncMouth()
        {
            if (!nativePixelCharacters || snapshot != null && snapshot.Phase == NeonTeahouse.Flow.Day1Phase.Feedback)
                return;
            if (voiceLipSync != null && voiceLipSync.IsVoiceActive)
            {
                wasVoiceLipSyncActive = true;
                ApplyVoiceMouth(protagonist, voiceLipSync.ActiveSpeakerId, voiceLipSync.MouthState);
                ApplyVoiceMouth(guest, voiceLipSync.ActiveSpeakerId, voiceLipSync.MouthState);
            }
            else if (wasVoiceLipSyncActive)
            {
                wasVoiceLipSyncActive = false;
                if (pixelDialogueView != null)
                {
                    ApplyPixelSpeech(protagonist, pixelDialogueView.DialogueRevealState);
                    ApplyPixelSpeech(guest, pixelDialogueView.DialogueRevealState);
                }
            }
        }

        private static void ApplyVoiceMouth(Slot slot, string speakerId, int mouthState)
        {
            if (slot == null || slot.Pixel == null) return;
            slot.Pixel.SetMouth(slot.Shown && slot.Profile.characterId == speakerId ? mouthState : 0);
        }

        public void EnableNativePixelCharacters(bool enabled)
        {
            if (nativePixelCharacters == enabled) return;
            Suspend();
            Release(ref protagonist);
            Release(ref guest);
            nativePixelCharacters = enabled;
            PresentationLifecycleRevision++;
        }

        private void AttachPixelDialogue(Day1View target)
        {
            if (target != null) target.ConfigureNativeCharacterOptions(nativePixelCharacters);
            if (pixelDialogueView == target) return;
            if (pixelDialogueView != null) pixelDialogueView.DialogueRevealChanged -= ApplyPixelSpeech;
            pixelDialogueView = target;
            if (target == null) return;
            target.EnableDialogueReveal(nativePixelCharacters);
            if (nativePixelCharacters) target.DialogueRevealChanged += ApplyPixelSpeech;
        }

        private void ApplyPixelSpeech(DialogueRevealState state)
        {
            if (snapshot?.Phase == NeonTeahouse.Flow.Day1Phase.Feedback) { UpdateNativeTeaFeedbackPause(); return; }
            ApplyPixelSpeech(protagonist, state);
            ApplyPixelSpeech(guest, state);
        }

        private static void ApplyPixelSpeech(Slot slot, DialogueRevealState state)
        {
            if (slot?.Pixel == null) return;
            slot.Pixel.SetPaused(state.IsPaused);
            slot.Pixel.SetMouth(slot.Shown && state.SpeakerId == slot.Profile.characterId && state.MouthOpen ? 2 : 0);
        }

        private static string PixelOutfit(CharacterModelProfile profile)
        {
            if (!string.IsNullOrWhiteSpace(profile.pixelPortraitOutfit)) return profile.pixelPortraitOutfit;
            var id = profile.characterId == "suyo" ? "soyo" : profile.characterId == "eri" ? "rana" : profile.characterId;
            return id + "-" + (string.IsNullOrEmpty(profile.outfitId) ? "casual" : profile.outfitId);
        }

        private static string StaticOutfit(CharacterModelProfile profile)
        {
            if (profile == null) return null;
            var id = profile.characterId == "suyo" ? "soyo" : profile.characterId == "eri" ? "rana" : profile.characterId;
            if (id == "taki" && profile.outfitId == "armor") return "taki-armor";
            return id + "-casual";
        }

        private bool CreateStaticPortraitSlot(Slot slot)
        {
            if (view == null || view.CharacterViewport == null) return false;
            var root = new GameObject("Static portrait " + slot.Profile.characterId, typeof(RectTransform));
            root.transform.SetParent(view.CharacterViewport, false);
            var actor = root.AddComponent<StaticPortraitActor>();
            if (!actor.Bind(slot.Profile.characterId, StaticOutfit(slot.Profile)))
            {
                if (Application.isPlaying) Destroy(root); else DestroyImmediate(root);
                return false;
            }
            slot.StaticPortrait = actor;
            slot.Ready = true;
            return true;
        }

        private void LayoutStaticPortraitSlot(Slot slot)
        {
            if (slot == null || slot.StaticPortrait == null || !slot.Shown) return;
            var rect = (RectTransform)slot.StaticPortrait.transform;
            var viewport = view.CharacterViewport;
            if (rect.parent != viewport) rect.SetParent(viewport, false);
            var two = protagonist != null && protagonist.Shown && guest != null && guest.Shown;
            var fraction = two ? .5f : 1f;
            var width = viewport.rect.width * fraction;
            var canvas = viewport.GetComponentInParent<Canvas>();
            var camera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
            var origin = RectTransformUtility.WorldToScreenPoint(camera, viewport.TransformPoint(Vector3.zero));
            var unit = RectTransformUtility.WorldToScreenPoint(camera, viewport.TransformPoint(Vector3.right));
            var pixelsPerUnit = Mathf.Max(.001f, Vector2.Distance(origin, unit));
            var fit = Mathf.Min(width / 256f, viewport.rect.height / 224f);
            var isMobile = NeonTeahouse.UI.Production.MobileLayoutRuntime.IsMobileLayout;
            var scale = isMobile
                ? fit
                : Mathf.Max(1f, Mathf.Floor(fit * pixelsPerUnit + .001f)) / pixelsPerUnit;
            rect.anchorMin = rect.anchorMax = new Vector2(two ? (slot == protagonist ? .25f : .75f) : .5f, 0f);
            rect.pivot = new Vector2(.5f, 0f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(256f, 224f) * scale;
            if (!isMobile)
            {
                var screenPosition = RectTransformUtility.WorldToScreenPoint(camera, rect.position);
                screenPosition = new Vector2(Mathf.Round(screenPosition.x), Mathf.Round(screenPosition.y));
                if (RectTransformUtility.ScreenPointToWorldPointInRectangle(viewport, screenPosition, camera, out var position))
                    rect.position = position;
            }
        }

        private bool CreatePixelSlot(Slot slot)
        {
            if (view?.CharacterViewport == null) return false;
            var root = new GameObject("Pixel portrait " + slot.Profile.characterId, typeof(RectTransform));
            root.transform.SetParent(view.CharacterViewport, false);
            var actor = root.AddComponent<PixelCharacterPortrait>();
            if (!actor.Bind(PixelOutfit(slot.Profile)) ||
                !string.Equals(actor.CharacterId, slot.Profile.characterId, System.StringComparison.Ordinal))
            {
                if (Application.isPlaying) Destroy(root); else DestroyImmediate(root);
                return false;
            }
            // Keep ownership under the stage while the graphic follows the reserved viewport.
            slot.Pixel = actor;
            actor.SetAnimationEnabled(mode != NeonTeahouse.Flow.PresenterMode.StaticOnly);
            slot.Ready = true;
            return true;
        }

        private void LayoutPixelSlot(Slot slot)
        {
            if (slot?.Pixel == null || !slot.Shown) return;
            var rect = (RectTransform)slot.Pixel.transform;
            var viewport = view.CharacterViewport;
            if (rect.parent != viewport) rect.SetParent(viewport, false);
            var two = protagonist?.Shown == true && guest?.Shown == true;
            // A service scene has one customer; two-person memories keep an explicit two-shot.
            var fraction = two ? .5f : 1f;
            var width = viewport.rect.width * fraction;
            var canvas = viewport.GetComponentInParent<Canvas>();
            var camera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
            var origin = RectTransformUtility.WorldToScreenPoint(camera, viewport.TransformPoint(Vector3.zero));
            var unit = RectTransformUtility.WorldToScreenPoint(camera, viewport.TransformPoint(Vector3.right));
            var pixelsPerUnit = Mathf.Max(.001f, Vector2.Distance(origin, unit));
            var fit = Mathf.Min(width / 256f, viewport.rect.height / 224f);
            var isMobile = NeonTeahouse.UI.Production.MobileLayoutRuntime.IsMobileLayout;
            var scale = isMobile
                ? fit
                : Mathf.Max(1f, Mathf.Floor(fit * pixelsPerUnit + .001f)) / pixelsPerUnit;
            rect.anchorMin = rect.anchorMax = new Vector2(two ? (slot == protagonist ? .25f : .75f) : .5f, 0f);
            rect.pivot = new Vector2(.5f, 0f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(256f, 224f) * scale;
            if (!isMobile)
            {
                var screenPosition = RectTransformUtility.WorldToScreenPoint(camera, rect.position);
                screenPosition = new Vector2(Mathf.Round(screenPosition.x), Mathf.Round(screenPosition.y));
                if (RectTransformUtility.ScreenPointToWorldPointInRectangle(viewport, screenPosition, camera, out var position))
                    rect.position = position;
            }
        }
    }
}
