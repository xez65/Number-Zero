using System;
using System.Collections.Generic;
using System.Linq;
using NeonTeahouse.Content;
using NeonTeahouse.Audio;
using NeonTeahouse.Flow;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.Video;

namespace NeonTeahouse.UI
{
    /// <summary>Media presentation reports boundary completion to Flow, which alone moves the story and owns rewards.</summary>
    public sealed partial class CinematicPlayer : MonoBehaviour
    {
        public event Action<string, bool> Started;
        public event Action<string, bool, bool> VideoFinished;
        public event Action<CinematicCue, bool> BoundaryFinished;
        public event Action<string> AdvanceRequested;
        public event Action RefreshRequested;
        public event Func<bool> SaveRequested;
        public bool IsBlocking => root != null && root.activeSelf;
        public bool IsPlayingVideo => playingVideo;
        public bool IsPlayingVoice => voiceAudio != null && voiceAudio.isPlaying;
        public AudioSource VoiceAudioSource => voiceAudio;
        public string ActiveVoiceSpeakerId { get; private set; }
        public string CurrentCueId => active?.id;
        public string LastPlaybackError { get; private set; }
        public float HeadingAlpha { get; private set; } = 1f;
        public float VideoControlsAlpha { get; private set; } = 1f;
        public bool VideoEnhancementActive => videoImage != null && videoEnhanceMaterial != null && videoImage.material == videoEnhanceMaterial;

        private const float InitialControlsHoldSeconds = 1.80f;
        private const float WakeControlsHoldSeconds = 2.00f;
        private const float ResumeControlsHoldSeconds = 1.00f;
        private const float ControlsFadeInSeconds = 0.15f;
        private const float ControlsFadeOutSeconds = 0.45f;

        private Day1View host;
        private CinematicCatalog catalog;
        private CinematicCue active;
        private GameObject root, dialogue;
        private Image illustration;
        private Image fadeCurtain;
        private float curtainAlpha;
        private bool curtainFading;
        private RawImage videoImage;
        private Material videoEnhanceMaterial;
        private AspectRatioFitter videoAspectFitter;
        private Production.FormalCinematicControls boundFormalControls;
        private CanvasGroup legacySaveGroup, legacyPauseGroup, legacySkipGroup;
        private readonly Vector3[] viewportCorners = new Vector3[4];
        private bool hasViewportLayout;
        private Vector2 lastViewportCenter;
        private Vector2 lastViewportSize;
        private bool lastViewportVideoMode;
        private float lastControlsScale;
        private Text speaker, body, heading, status;
        private CanvasGroup legacyHeadingGroup;
        private ScrollRect dialogueScroll;
        private Button next, skip, pause, saveButton;
        private VideoPlayer video;
        private AudioSource voiceAudio, movieAudio;
        private Canvas presentationCanvas;
        private Canvas presentationHostCanvas;
        private CanvasGroup presentationGroup;
        private GraphicRaycaster presentationRaycaster;
        private int presentationSortingLayer, presentationSortingOrder;
        private bool modalSuppressed, resumeVoiceAfterModal;
        private bool pendingCompletion, pendingSkipped, syncAfterSuppression;
        private string pendingError;
        private AudioDirector productionAudio;
        public void BindAudioDirector(AudioDirector director)
        {
            productionAudio = director;
            if (productionAudio != null) productionAudio.BindMediaSources(voiceAudio, movieAudio);
        }
        private RenderTexture videoTexture;
        private string currentNode, voiceNode, activeKey;
        private bool playingVideo, paused;
        private bool titleFadeRunning;
        private float titleFadeElapsed;
        private bool videoControlsTargetVisible = true;
        private float videoControlsHoldRemaining;
        private bool hasLastPointerPosition;
        private bool pointerInteractedDuringVideo;
        private Vector3 lastPointerPosition;
        private bool showingTransition;
        private bool boundaryFallback, boundaryInProgress;
        private int fallbackIndex;
        private Sprite resolvedIllustration;
        private readonly HashSet<string> dismissedTransitions = new HashSet<string>(StringComparer.Ordinal);
        private float elapsed;
        private readonly HashSet<string> failedVideos = new HashSet<string>(StringComparer.Ordinal);
        private GameObject previousFocus;

        public void Configure(Day1View view, CinematicCatalog media)
        {
            host = view; catalog = media;
            if (root == null) Build();
        }

        public void Sync(Day1Content content, Day1Snapshot state)
        {
            if (root == null || host == null) return;
            if (galleryPreviewActive) return;
            if (state == null || state.Phase != Day1Phase.Narrative)
            { Hide(); return; }
            if (host.CinematicSuppressed) { syncAfterSuppression = true; SetModalSuppressed(true); return; }
            if (SetModalSuppressed(false)) return;
            var node = NarrativeSequencePlayer.Current(content, state);
            var cue = catalog?.Find(content, state);
            if (node == null) { Hide(); return; }
            currentNode = node.id;
            resolvedIllustration = cue?.ResolveIllustration(state);
            if (activeKey != cue?.id)
            {
                ResetVisuals(); active = cue; activeKey = cue?.id;
                if (cue != null && cue.IsBoundary)
                {
                    boundaryInProgress = true;
                    Started?.Invoke(cue.id, true);
                    if (cue.video != null && !failedVideos.Contains(cue.id)) StartVideo(cue.video);
                    else StartBoundaryFallback();
                }
                else if (cue != null && (resolvedIllustration != null || cue.video != null))
                {
                    var shouldPlay = cue.video != null && !state.completedCinematics.Contains(cue.id) &&
                        !failedVideos.Contains(cue.id) && (node.id == cue.startNodeId || state.pendingCinematic == cue.id);
                    if ((resolvedIllustration != null || shouldPlay) &&
                        (!cue.transitionBeforeDialogue || !state.completedCinematics.Contains(cue.id)))
                        Started?.Invoke(cue.id, shouldPlay || cue.transitionBeforeDialogue);
                    if (shouldPlay) StartVideo(cue.video);
                }
            }
            if (active?.IsBoundary == true && boundaryInProgress)
            {
                RenderBoundary(); movieAudio.volume = productionAudio != null ? 1 : state.Settings.volume; return;
            }
            showingTransition = active != null && active.transitionBeforeDialogue && resolvedIllustration != null &&
                !dismissedTransitions.Contains(active.id) && !state.completedCinematics.Contains(active.id);
            if (active != null && ((resolvedIllustration != null && (!active.transitionBeforeDialogue || showingTransition)) || playingVideo))
            {
                if (!playingVideo)
                {
                    titleFadeRunning = false;
                    titleFadeElapsed = 0f;
                    ApplyControlsPresentationMode(false);
                    SetTitleAlpha(1f);
                    SetVideoControlsAlpha(1f, true);
                }
                SetVisible(true);
                var context = showingTransition ? active.presentationContext : node.context;
                heading.text = string.IsNullOrWhiteSpace(context) ? active.title : context + " / " + active.title;
                illustration.sprite = resolvedIllustration;
                illustration.enabled = resolvedIllustration != null && !playingVideo;
                dialogue.SetActive(!playingVideo && !showingTransition);
                next.gameObject.SetActive(!playingVideo);
                next.GetComponentInChildren<Text>().text = showingTransition ? "继续剧情 →" : "继续对白 →";
                skip.gameObject.SetActive(playingVideo);
                pause.gameObject.SetActive(playingVideo);
                speaker.text = NarrativePresentation.Speaker(node.speaker, node.speakerId, node.id);
                var displayText = NarrativePresentation.Body(node.speaker, node.text);
                if (body.text != displayText)
                {
                    body.rectTransform.anchoredPosition = Vector2.zero;
                    dialogueScroll.verticalNormalizedPosition = 1;
                }
                body.text = displayText;
            }
            else SetVisible(false);
            if (!playingVideo && !showingTransition) SyncVoice(node, state.Settings.volume);
            movieAudio.volume = productionAudio != null ? 1 : state.Settings.volume;
        }

        private void StartBoundaryFallback(bool preserveUserPause = false)
        {
            var userWasPaused = paused;
            boundaryFallback = true; playingVideo = false; paused = preserveUserPause && userWasPaused; fallbackIndex = 0; elapsed = 0;
            if (productionAudio != null) productionAudio.SetMoviePlayback(false);
            status.text = "";
            ReleaseTexture(); videoImage.gameObject.SetActive(false);
            titleFadeRunning = false; titleFadeElapsed = 0f;
            ApplyControlsPresentationMode(false);
            SetTitleAlpha(1f);
            SetVideoControlsAlpha(1f, true);
            SyncViewportFill(true);
            // RenderBoundary resolves only the visible fallback page; video behavior is unchanged.
        }

        private void RenderBoundary()
        {
            SetVisible(true);
            heading.text = active.title;
            var backdrop = boundaryFallback ? FallbackBackgroundForPage() : resolvedIllustration;
            illustration.sprite = backdrop;
            illustration.enabled = backdrop != null && !playingVideo;
            dialogue.SetActive(boundaryFallback);
            next.gameObject.SetActive(boundaryFallback);
            skip.gameObject.SetActive(true); pause.gameObject.SetActive(playingVideo || boundaryFallback);
            next.GetComponentInChildren<Text>().text = "继续 →";
            speaker.text = "";
            if (boundaryFallback)
            {
                var captions = active.fallbackCaptions;
                body.text = captions != null && captions.Length > 0 ? "（" + captions[fallbackIndex] + "）" : "（夜色渐褪，茶馆的灯还亮着。）";
                pause.interactable = true;
                pause.GetComponentInChildren<Text>().text = paused ? "继续播放" : "暂停";
            }
        }

        private void FinishBoundary(bool skipped)
        {
            if (!boundaryInProgress || active == null) return;
            var cue = active;
            boundaryInProgress = false; boundaryFallback = false; playingVideo = false; paused = false;
            if (productionAudio != null) productionAudio.SetMoviePlayback(false);
            video.Stop(); ReleaseTexture(); videoImage.gameObject.SetActive(false);
            titleFadeRunning = false; titleFadeElapsed = 0f;
            ApplyControlsPresentationMode(false);
            SetTitleAlpha(1f);
            SetVideoControlsAlpha(1f, true);
            SetVisible(false);
            BoundaryFinished?.Invoke(cue, skipped);
        }

        private void NextBoundaryCaption()
        {
            elapsed = 0;
            if (++fallbackIndex >= (active.fallbackCaptions?.Length ?? 0)) FinishBoundary(false);
            else RenderBoundary();
        }

        private void SyncVoice(NarrativeNode node, float volume)
        {
            voiceAudio.volume = productionAudio != null ? 1 : volume;
            if (voiceNode == node.id)
            {
                if (!voiceAudio.isPlaying) ActiveVoiceSpeakerId = null;
                return;
            }
            voiceAudio.Stop(); voiceNode = node.id; ActiveVoiceSpeakerId = null;
            var match = catalog?.voices.FirstOrDefault(x => x != null && x.nodeId == node.id && x.expectedText == node.text);
            if (match?.audio != null)
            {
                ActiveVoiceSpeakerId = match.speakerId;
                voiceAudio.clip = match.audio;
                voiceAudio.Play();
            }
        }

        private void SetVisible(bool visible)
        {
            if (root == null) return;
            if (visible && !root.activeSelf)
            {
                var system = EventSystem.current;
                previousFocus = system != null ? system.currentSelectedGameObject : null;
                root.SetActive(true);
                SyncViewportFill(true);
                StartFadeCurtainIn();
                (playingVideo ? skip : next).Select();
                if (host != null) host.CinematicInputBlocked = true;
            }
            else if (!visible && root.activeSelf)
            {
                root.SetActive(false);
                StopFadeCurtain();
                if (host != null) host.CinematicInputBlocked = false;
                if (Application.isPlaying && host != null) host.PlayCinematicExitFade();
                if (previousFocus != null && previousFocus.activeInHierarchy && !PresentationSuppressed && EventSystem.current != null)
                {
                    var selectable = previousFocus.GetComponent<Selectable>();
                    if (selectable != null && selectable.IsInteractable() && (host == null || host.CanRestoreFocusTarget(previousFocus.transform)))
                        EventSystem.current.SetSelectedGameObject(previousFocus);
                    else
                        host?.RestoreFocusAfterCinematic();
                }
                else
                {
                    host?.RestoreFocusAfterCinematic();
                }
                previousFocus = null;
            }
            else if (host != null)
            {
                host.CinematicInputBlocked = visible;
            }
        }

        private void StartFadeCurtainIn()
        {
            if (fadeCurtain == null) return;
            if (!Application.isPlaying)
            {
                StopFadeCurtain();
                return;
            }
            curtainAlpha = 1f;
            curtainFading = true;
            fadeCurtain.color = new Color(0f, 0f, 0f, curtainAlpha);
            fadeCurtain.gameObject.SetActive(true);
            fadeCurtain.transform.SetAsLastSibling();
        }

        private void StopFadeCurtain()
        {
            curtainAlpha = 0f;
            curtainFading = false;
            if (fadeCurtain != null)
            {
                fadeCurtain.color = Color.clear;
                fadeCurtain.gameObject.SetActive(false);
            }
        }

        private void StartVideo(VideoClip clip)
        {
            playingVideo = true; paused = false; elapsed = 0; LastPlaybackError = null;
            if (productionAudio != null) productionAudio.SetMoviePlayback(true, false, clip.audioTrackCount > 0);
            voiceAudio.Stop();
            videoTexture = new RenderTexture(1920, 1080, 0, RenderTextureFormat.ARGB32);
            videoTexture.Create(); video.targetTexture = videoTexture; videoImage.texture = videoTexture;
            if (videoAspectFitter != null && clip != null && clip.width > 0 && clip.height > 0)
                videoAspectFitter.aspectRatio = (float)clip.width / clip.height;
            videoImage.gameObject.SetActive(true);
            ApplyControlsPresentationMode(true);
            titleFadeRunning = true;
            titleFadeElapsed = 0f;
            SetTitleAlpha(0f);
            videoControlsTargetVisible = true;
            videoControlsHoldRemaining = InitialControlsHoldSeconds;
            hasLastPointerPosition = true;
            pointerInteractedDuringVideo = false;
            lastPointerPosition = Input.mousePosition;
            SetVideoControlsAlpha(1f, true);
            SyncViewportFill(true);
            video.clip = clip; video.Prepare();
            status.text = "正在载入…";
            pause.GetComponentInChildren<Text>().text = "暂停";
            pause.interactable = false;
        }

        private void Prepared(VideoPlayer sender)
        {
            if (!playingVideo || sender.clip != active?.video) return;
            elapsed = 0; pause.interactable = true;
            status.text = "";
            if (!paused && !PresentationSuppressed) sender.Play();
            UpdateMovieAudioState();
        }

        private void Finished(VideoPlayer sender) { if (playingVideo) FinishVideo(false, null); }
        private void Failed(VideoPlayer sender, string error) { if (playingVideo) FinishVideo(false, error); }

        public void FinishVideo(bool skipped, string error)
        {
            if (galleryPreviewActive)
            {
                if (error != null) LastPlaybackError = error;
                StopGalleryPreview();
                return;
            }
            if (!playingVideo && !boundaryInProgress) return;
            // Decode/end callbacks can arrive on the frame a modal opens. Preserve the first
            // outcome and deliver it once after that modal closes, without advancing hidden text.
            if (PresentationSuppressed)
            {
                if (!pendingCompletion) { pendingCompletion = true; pendingSkipped = skipped; pendingError = error; }
                return;
            }
            if (boundaryInProgress)
            {
                if (error != null)
                {
                    if (boundaryFallback) return;
                    LastPlaybackError = error; failedVideos.Add(active.id); video.Stop();
                    StartBoundaryFallback(true); RenderBoundary();
                }
                else FinishBoundary(skipped);
                return;
            }
            if (!playingVideo) return;
            var id = active.id;
            playingVideo = false; paused = false; video.Stop();
            if (productionAudio != null) productionAudio.SetMoviePlayback(false);
            ReleaseTexture(); videoImage.gameObject.SetActive(false);
            titleFadeRunning = false; titleFadeElapsed = 0f;
            ApplyControlsPresentationMode(false);
            SetTitleAlpha(1f);
            SetVideoControlsAlpha(1f, true);
            SyncViewportFill(true);
            skip.gameObject.SetActive(false); pause.gameObject.SetActive(false);
            dialogue.SetActive(true); next.gameObject.SetActive(true);
            illustration.enabled = resolvedIllustration != null;
            if (error != null)
            {
                LastPlaybackError = error; failedVideos.Add(id);
                status.text = "画面暂不可用，请继续阅读剧情。";
            }
            else status.text = "";
            VideoFinished?.Invoke(id, skipped, error != null);
            if (resolvedIllustration == null) SetVisible(false);
            else next.Select();
        }

        private void TogglePause()
        {
            if (PresentationSuppressed) return;
            if (boundaryFallback)
            {
                paused = !paused; RenderBoundary(); return;
            }
            if (!playingVideo || !video.isPrepared) return;
            paused = !paused;
            if (paused)
            {
                video.Pause();
                RevealVideoControls(immediate: true);
            }
            else
            {
                video.Play();
                videoControlsTargetVisible = true;
                videoControlsHoldRemaining = ResumeControlsHoldSeconds;
                hasLastPointerPosition = true;
                lastPointerPosition = Input.mousePosition;
            }
            UpdateMovieAudioState();
            pause.GetComponentInChildren<Text>().text = paused ? "继续播放" : "暂停";
        }

        public void RevealVideoControls(bool immediate = false)
        {
            if (!playingVideo)
            {
                SetVideoControlsAlpha(1f, true);
                return;
            }
            videoControlsTargetVisible = true;
            videoControlsHoldRemaining = WakeControlsHoldSeconds;
            hasLastPointerPosition = true;
            lastPointerPosition = Input.mousePosition;
            if (immediate)
                SetVideoControlsAlpha(1f, true);
        }

        private void SetVideoControlsAlpha(float alpha, bool interactive)
        {
            var clamped = Mathf.Clamp01(alpha);
            var allowInput = interactive && clamped > 0.01f;
            VideoControlsAlpha = clamped;
            if (boundFormalControls != null)
            {
                boundFormalControls.SetVideoControlsAlpha(clamped, allowInput);
            }
            else
            {
                ApplyLegacyButtonGroup(saveButton, ref legacySaveGroup, clamped, allowInput);
                ApplyLegacyButtonGroup(pause, ref legacyPauseGroup, clamped, allowInput);
                ApplyLegacyButtonGroup(skip, ref legacySkipGroup, clamped, allowInput);
            }
            if (!allowInput && EventSystem.current != null)
            {
                var selected = EventSystem.current.currentSelectedGameObject;
                if (selected != null && (
                    (saveButton != null && selected == saveButton.gameObject) ||
                    (pause != null && selected == pause.gameObject) ||
                    (skip != null && selected == skip.gameObject)))
                {
                    EventSystem.current.SetSelectedGameObject(null);
                }
            }
        }

        private static void ApplyLegacyButtonGroup(Button button, ref CanvasGroup group, float alpha, bool allowInput)
        {
            if (button == null) return;
            if (group == null)
            {
                group = button.GetComponent<CanvasGroup>();
                if (group == null) group = button.gameObject.AddComponent<CanvasGroup>();
            }
            group.alpha = alpha;
            group.interactable = allowInput;
            group.blocksRaycasts = allowInput;
        }

        private bool IsPointerOverVideoControls(Vector2 screenPosition)
        {
            Camera eventCamera = null;
            if (presentationCanvas != null && presentationCanvas.renderMode != RenderMode.ScreenSpaceOverlay)
                eventCamera = presentationCanvas.worldCamera;
            if (boundFormalControls != null)
                return boundFormalControls.IsPointerOverVideoControls(screenPosition, eventCamera);
            return IsScreenPointInButton(saveButton, screenPosition, eventCamera) ||
                IsScreenPointInButton(pause, screenPosition, eventCamera) ||
                IsScreenPointInButton(skip, screenPosition, eventCamera);
        }

        private static bool IsScreenPointInButton(Button button, Vector2 screenPosition, Camera eventCamera)
        {
            if (button == null || !button.gameObject.activeInHierarchy) return false;
            var rect = button.transform as RectTransform;
            return rect != null && RectTransformUtility.RectangleContainsScreenPoint(rect, screenPosition, eventCamera);
        }

        private void UpdateVideoControlsVisibility()
        {
            if (!playingVideo) return;
            var pointer = Input.mousePosition;
            var pointerMoved = hasLastPointerPosition && (pointer - lastPointerPosition).sqrMagnitude > 4f;
            lastPointerPosition = pointer;
            hasLastPointerPosition = true;

            var wakeKey = Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Tab) ||
                Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.RightArrow) ||
                Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.DownArrow) ||
                (VideoControlsAlpha <= 0.01f && Input.GetKeyDown(KeyCode.Return));
            var wakePointer = pointerMoved || Input.GetMouseButtonDown(0) || Input.GetMouseButtonDown(1) || Input.touchCount > 0;
            if (wakePointer || wakeKey)
            {
                if (wakePointer) pointerInteractedDuringVideo = true;
                videoControlsTargetVisible = true;
                videoControlsHoldRemaining = Production.MobileLayoutRuntime.IsMobileLayout ? 3.0f : WakeControlsHoldSeconds;
            }
            else if (pointerInteractedDuringVideo && VideoControlsAlpha > 0.05f && IsPointerOverVideoControls(pointer))
            {
                videoControlsTargetVisible = true;
                if (videoControlsHoldRemaining < 1.0f) videoControlsHoldRemaining = 1.0f;
            }

            var reduced = GuiMotionPreferences.ReducedMotion;
            if (paused)
            {
                videoControlsTargetVisible = true;
                var nextAlpha = Mathf.MoveTowards(VideoControlsAlpha, 1f, Time.unscaledDeltaTime / (reduced ? 0.05f : ControlsFadeInSeconds));
                SetVideoControlsAlpha(nextAlpha, true);
                return;
            }

            if (video == null || !video.isPrepared)
                return;

            if (videoControlsHoldRemaining > 0f)
            {
                videoControlsHoldRemaining = Mathf.Max(0f, videoControlsHoldRemaining - Time.unscaledDeltaTime);
                if (videoControlsHoldRemaining <= 0f)
                    videoControlsTargetVisible = false;
            }

            var target = videoControlsTargetVisible ? 1f : 0f;
            var fadeDuration = videoControlsTargetVisible
                ? (reduced ? 0.05f : ControlsFadeInSeconds)
                : (reduced ? 0.10f : ControlsFadeOutSeconds);
            var alpha = Mathf.MoveTowards(VideoControlsAlpha, target, Time.unscaledDeltaTime / fadeDuration);
            SetVideoControlsAlpha(alpha, alpha > 0.01f);
        }

        private bool CanHandleSpacePause()
        {
            return root != null && root.activeSelf && !PresentationSuppressed &&
                ((playingVideo && video != null && video.isPrepared) || boundaryFallback);
        }

        public bool TryTogglePauseByShortcut()
        {
            if (!CanHandleSpacePause()) return false;
            TogglePause();
            return true;
        }

        private void SetTitleAlpha(float alpha)
        {
            HeadingAlpha = Mathf.Clamp01(alpha);
            if (boundFormalControls != null)
            {
                boundFormalControls.SetHeadingAlpha(HeadingAlpha);
            }
            else if (heading != null)
            {
                if (legacyHeadingGroup == null)
                {
                    legacyHeadingGroup = heading.GetComponent<CanvasGroup>();
                    if (legacyHeadingGroup == null)
                        legacyHeadingGroup = heading.gameObject.AddComponent<CanvasGroup>();
                }
                legacyHeadingGroup.alpha = HeadingAlpha;
                legacyHeadingGroup.blocksRaycasts = false;
                legacyHeadingGroup.interactable = false;
            }
        }

        private void UpdateTitleFade()
        {
            var reduced = GuiMotionPreferences.ReducedMotion;
            var fadeIn = reduced ? 0.08f : 0.30f;
            const float hold = 1.50f;
            var fadeOut = reduced ? 0.10f : 0.45f;
            titleFadeElapsed += Time.unscaledDeltaTime;
            float alpha;
            if (titleFadeElapsed < fadeIn)
            {
                alpha = titleFadeElapsed / fadeIn;
            }
            else if (titleFadeElapsed < fadeIn + hold)
            {
                alpha = 1f;
            }
            else if (titleFadeElapsed < fadeIn + hold + fadeOut)
            {
                alpha = 1f - (titleFadeElapsed - fadeIn - hold) / fadeOut;
            }
            else
            {
                alpha = 0f;
                titleFadeRunning = false;
            }
            SetTitleAlpha(alpha);
        }

        private void ApplyControlsPresentationMode(bool isVideo)
        {
            if (boundFormalControls != null)
            {
                boundFormalControls.SetVideoPresentationMode(isVideo);
                return;
            }
            if (isVideo)
            {
                ApplyLegacyVideoButton(saveButton, new Vector2(0f, 0f), new Vector2(180f, 48f), 18);
                ApplyLegacyVideoButton(pause, new Vector2(0.5f, 0f), new Vector2(180f, 48f), 18);
                ApplyLegacyVideoButton(skip, new Vector2(1f, 0f), new Vector2(180f, 48f), 18);
            }
            else
            {
                RestoreLegacyButton(saveButton, 52f, 1010f);
                RestoreLegacyButton(skip, 980f, 1010f);
                RestoreLegacyButton(pause, 1240f, 1010f);
            }
        }

        private static void ApplyLegacyVideoButton(Button button, Vector2 anchorAndPivot, Vector2 size, int fontSize)
        {
            if (button == null) return;
            var rect = button.transform as RectTransform;
            if (rect != null)
            {
                rect.anchorMin = anchorAndPivot;
                rect.anchorMax = anchorAndPivot;
                rect.pivot = anchorAndPivot;
                rect.anchoredPosition = Vector2.zero;
                rect.sizeDelta = size;
            }
            var label = button.GetComponentInChildren<Text>(true);
            if (label != null)
            {
                label.fontSize = fontSize;
                label.SetAllDirty();
            }
        }

        private static void RestoreLegacyButton(Button button, float x, float y)
        {
            if (button == null) return;
            var rect = button.transform as RectTransform;
            if (rect != null)
                Box(rect, x, y, 240f, 52f);
            var label = button.GetComponentInChildren<Text>(true);
            if (label != null)
            {
                label.fontSize = 24;
                label.SetAllDirty();
            }
        }

        private bool PresentationSuppressed => !galleryPreviewActive && (modalSuppressed || host != null && host.CinematicSuppressed);

        // Returns true when a deferred terminal callback changed the story, so a caller must
        // stop using its pre-modal snapshot. User pause and modal pause are independent.
        private bool SetModalSuppressed(bool suppressed)
        {
            if (modalSuppressed == suppressed) return false;
            modalSuppressed = suppressed;
            SetPresentationLayer(suppressed);
            if (suppressed)
            {
                if (playingVideo && video != null && video.isPlaying) video.Pause();
                resumeVoiceAfterModal = voiceAudio != null && voiceAudio.isPlaying;
                if (resumeVoiceAfterModal) voiceAudio.Pause();
                UpdateMovieAudioState();
                return false;
            }
            if (pendingCompletion)
            {
                var skipped = pendingSkipped; var error = pendingError;
                pendingCompletion = pendingSkipped = false; pendingError = null;
                resumeVoiceAfterModal = false;
                syncAfterSuppression = false; // The terminal event renders the latest flow itself.
                FinishVideo(skipped, error);
                RestoreCinematicFocus();
                return true;
            }
            if (playingVideo && !paused && video != null && video.isPrepared) video.Play();
            if (playingVideo) RevealVideoControls(immediate: true);
            if (resumeVoiceAfterModal && voiceAudio != null) voiceAudio.UnPause();
            resumeVoiceAfterModal = false;
            UpdateMovieAudioState();
            RestoreCinematicFocus();
            if (syncAfterSuppression)
            {
                syncAfterSuppression = false;
                // Ask the owner to project its current flow, not a snapshot captured under a modal.
                // This also starts a first cue that was blocked by the menu's exit transition.
                RefreshRequested?.Invoke();
                return true;
            }
            return false;
        }

        private void RestoreCinematicFocus()
        {
            if (root != null && root.activeInHierarchy && EventSystem.current != null)
            {
                var target = paused ? pause : playingVideo ? skip : next;
                if (target != null && target.gameObject.activeInHierarchy && target.IsInteractable()) target.Select();
            }
        }

        private void SetPresentationLayer(bool suppressed)
        {
            // Keep this canvas independent. Toggling overrideSorting invalidates the native
            // depths of its Graphics; even ForceUpdateCanvases can leave them at -1 until a
            // later render, so the resumed controls disappear from GraphicRaycaster candidates.
            // A modal lowers only the sort order and disables input, preserving that identity.
            if (presentationRaycaster != null) presentationRaycaster.enabled = false;
            if (presentationCanvas != null)
            {
                var hostOrder = presentationHostCanvas != null ? presentationHostCanvas.sortingOrder : presentationSortingOrder - 1000;
                presentationCanvas.overrideSorting = true;
                presentationCanvas.sortingLayerID = presentationHostCanvas != null ? presentationHostCanvas.sortingLayerID : presentationSortingLayer;
                presentationCanvas.sortingOrder = suppressed ? hostOrder - 1 : hostOrder + 1000;
            }
            if (presentationGroup != null)
            {
                presentationGroup.interactable = !suppressed;
                presentationGroup.blocksRaycasts = !suppressed;
            }
            if (presentationRaycaster != null) presentationRaycaster.enabled = !suppressed;
            if (!suppressed && root != null && root.activeInHierarchy) Canvas.ForceUpdateCanvases();
        }

        private void UpdateMovieAudioState()
        {
            if (productionAudio == null) return;
            var hasSoundtrack = video != null && video.clip != null && video.clip.audioTrackCount > 0;
            productionAudio.SetMoviePlayback(playingVideo, paused || PresentationSuppressed, hasSoundtrack);
        }

        private void Update()
        {
            if (curtainFading && fadeCurtain != null)
            {
                var duration = GuiMotionPreferences.ReducedMotion ? 0.08f : 0.32f;
                curtainAlpha = Mathf.Max(0f, curtainAlpha - Time.unscaledDeltaTime / duration);
                fadeCurtain.color = new Color(0f, 0f, 0f, curtainAlpha);
                if (curtainAlpha <= 0f) StopFadeCurtain();
            }
            if (host == null) return;
            if (galleryPreviewActive)
            {
                if (Input.GetKeyDown(KeyCode.Escape))
                {
                    StopGalleryPreview();
                    return;
                }
                if (CanHandleSpacePause() && Input.GetKeyDown(KeyCode.Space))
                    TogglePause();
                if (!playingVideo) return;
                UpdateVideoControlsVisibility();
                if (paused) return;
                if (video != null && video.isPrepared && titleFadeRunning)
                    UpdateTitleFade();
                elapsed += Time.unscaledDeltaTime;
                if ((!video.isPrepared && elapsed > 12) || (video.isPrepared && elapsed > Math.Max(30, video.length + 15)))
                    StopGalleryPreview();
                return;
            }
            if (SetModalSuppressed(host.CinematicSuppressed) || modalSuppressed) return;
            if (CanHandleSpacePause() && Input.GetKeyDown(KeyCode.Space))
                TogglePause();
            if (boundaryFallback)
            {
                if (!paused)
                {
                    elapsed += Time.unscaledDeltaTime;
                    var textLength = active.fallbackCaptions?[fallbackIndex]?.Length ?? 20;
                    if (elapsed >= Mathf.Max(5, textLength * .16f)) NextBoundaryCaption();
                }
                return;
            }
            if (!playingVideo) return;
            UpdateVideoControlsVisibility();
            if (paused) return;
            if (video != null && video.isPrepared && titleFadeRunning)
                UpdateTitleFade();
            elapsed += Time.unscaledDeltaTime;
            if ((!video.isPrepared && elapsed > 12) || (video.isPrepared && elapsed > Math.Max(30, video.length + 15)))
                FinishVideo(false, "Video preparation or playback timed out.");
        }

        private void LateUpdate()
        {
            if (root != null && root.activeSelf) SyncViewportFill(false);
        }

        /// <summary>Expands the cutscene canvas to fill the entire root Canvas viewport so videos never appear boxed inside game background or integer margins.</summary>
        public void SyncViewportLayout()
        {
            SyncViewportFill(true);
        }

        private void SyncViewportFill(bool force)
        {
            if (host == null || presentationCanvas == null) return;
            if (presentationHostCanvas == null)
            {
                var gameCanvas = host.GetComponentInParent<Canvas>();
                presentationHostCanvas = gameCanvas != null ? gameCanvas.rootCanvas : null;
            }
            if (presentationHostCanvas == null) return;
            var hostRect = host.transform as RectTransform;
            var rootCanvasRect = presentationHostCanvas.transform as RectTransform;
            var canvasRect = presentationCanvas.transform as RectTransform;
            if (hostRect == null || rootCanvasRect == null || canvasRect == null) return;
            if (rootCanvasRect.rect.width <= 0.5f || rootCanvasRect.rect.height <= 0.5f) return;
            var lossy = hostRect.lossyScale;
            if (Mathf.Approximately(lossy.x, 0f) || Mathf.Approximately(lossy.y, 0f)) return;

            rootCanvasRect.GetWorldCorners(viewportCorners);
            var localMin = hostRect.InverseTransformPoint(viewportCorners[0]);
            var localMax = hostRect.InverseTransformPoint(viewportCorners[2]);
            var fullWidth = Mathf.Abs(localMax.x - localMin.x);
            var fullHeight = Mathf.Abs(localMax.y - localMin.y);
            if (fullWidth <= 1f || fullHeight <= 1f) return;

            var minX = Mathf.Min(localMin.x, localMax.x);
            var minY = Mathf.Min(localMin.y, localMax.y);
            var width = fullWidth;
            var height = fullHeight;
            var centerX = minX + fullWidth * 0.5f;
            var centerY = minY + fullHeight * 0.5f;

            if (Production.MobileLayoutRuntime.IsMobileLayout)
            {
                Production.MobileLayoutRuntime.GetEffectiveViewportSize(out var screenW, out var screenH);
                if (screenW > 0 && screenH > 0)
                {
                    if (playingVideo)
                    {
                        // Center full-height 16:9 video symmetrically across the viewport (no bottom black strip;
                        // on 20:9 phones, 240px symmetric margins already clear punch-hole cutouts cleanly, while
                        // FormalCinematicControls lifts touch buttons above the bottom gesture bar).
                        var fittedScale = Mathf.Min(fullWidth / 640f, fullHeight / 360f);
                        width = 640f * fittedScale;
                        height = 360f * fittedScale;
                        centerX = minX + fullWidth * 0.5f;
                        centerY = minY + fullHeight * 0.5f;
                    }
                    else
                    {
                        var safe = Production.MobileLayoutRuntime.GetEffectiveSafeArea(screenW, screenH);
                        var safeMinX = minX + (safe.xMin / screenW) * fullWidth;
                        var safeMaxX = minX + (safe.xMax / screenW) * fullWidth;
                        var safeMinY = minY + (safe.yMin / screenH) * fullHeight;
                        var safeMaxY = minY + (safe.yMax / screenH) * fullHeight;
                        var safeW = Mathf.Max(1f, safeMaxX - safeMinX);
                        var safeH = Mathf.Max(1f, safeMaxY - safeMinY);
                        var fittedScale = Mathf.Min(safeW / 640f, safeH / 360f);
                        width = 640f * fittedScale;
                        height = 360f * fittedScale;
                        var idealCenterX = minX + fullWidth * 0.5f;
                        var idealCenterY = minY + fullHeight * 0.5f;
                        centerX = Mathf.Clamp(idealCenterX, safeMinX + width * 0.5f, Mathf.Max(safeMinX + width * 0.5f, safeMaxX - width * 0.5f));
                        centerY = Mathf.Clamp(idealCenterY, safeMinY + height * 0.5f, Mathf.Max(safeMinY + height * 0.5f, safeMaxY - height * 0.5f));
                    }
                }
            }

            var center = new Vector2(centerX, centerY) - hostRect.rect.center;
            var controlsScale = playingVideo ? Mathf.Min(width / 640f, height / 360f) : 3f;

            if (!force && hasViewportLayout &&
                (center - lastViewportCenter).sqrMagnitude < 0.0025f &&
                Mathf.Abs(width - lastViewportSize.x) < 0.05f &&
                Mathf.Abs(height - lastViewportSize.y) < 0.05f &&
                playingVideo == lastViewportVideoMode &&
                Mathf.Abs(controlsScale - lastControlsScale) < 0.0005f)
                return;

            hasViewportLayout = true;
            lastViewportCenter = center;
            lastViewportSize = new Vector2(width, height);
            lastViewportVideoMode = playingVideo;
            lastControlsScale = controlsScale;

            canvasRect.anchorMin = new Vector2(0.5f, 0.5f);
            canvasRect.anchorMax = new Vector2(0.5f, 0.5f);
            canvasRect.pivot = new Vector2(0.5f, 0.5f);
            canvasRect.anchoredPosition = center;
            canvasRect.sizeDelta = new Vector2(width, height);

            if (boundFormalControls != null)
            {
                var controlsRect = boundFormalControls.transform as RectTransform;
                if (controlsRect != null)
                {
                    controlsRect.anchorMin = new Vector2(0.5f, 0.5f);
                    controlsRect.anchorMax = new Vector2(0.5f, 0.5f);
                    controlsRect.pivot = new Vector2(0.5f, 0.5f);
                    controlsRect.anchoredPosition = Vector2.zero;
                    controlsRect.sizeDelta = new Vector2(640f, 360f);
                    controlsRect.localScale = Vector3.one * controlsScale;
                }
            }

            if (root != null)
            {
                var rootRect = root.transform as RectTransform;
                if (rootRect != null)
                {
                    if (force) LayoutRebuilder.ForceRebuildLayoutImmediate(rootRect);
                    else LayoutRebuilder.MarkLayoutForRebuild(rootRect);
                }
            }
        }

        public void ResetSession()
        {
            Hide(); failedVideos.Clear(); dismissedTransitions.Clear(); activeKey = null; voiceNode = null; LastPlaybackError = null;
        }

        private void Hide()
        {
            if (galleryPreviewActive)
            {
                galleryPreviewActive = false;
                galleryPreviewClosed = null;
                RestoreGalleryPreviewButtons();
            }
            ResetVisuals(); active = null; activeKey = null; voiceNode = null; showingTransition = false; SetVisible(false);
        }

        private void ResetVisuals()
        {
            fallbackBackgroundCache.Clear();
            if (productionAudio != null) productionAudio.ResetMediaState();
            playingVideo = false; paused = false; boundaryFallback = false; boundaryInProgress = false;
            titleFadeRunning = false; titleFadeElapsed = 0f;
            videoControlsTargetVisible = true; videoControlsHoldRemaining = 0f; hasLastPointerPosition = false; pointerInteractedDuringVideo = false;
            pendingCompletion = pendingSkipped = modalSuppressed = resumeVoiceAfterModal = syncAfterSuppression = false;
            pendingError = null;
            SetPresentationLayer(false);
            if (video != null) video.Stop();
            if (voiceAudio != null) voiceAudio.Stop();
            ActiveVoiceSpeakerId = null;
            ReleaseTexture();
            if (videoImage != null) videoImage.gameObject.SetActive(false);
            if (status != null) status.text = "";
            ApplyControlsPresentationMode(false);
            SetTitleAlpha(1f);
            SetVideoControlsAlpha(1f, true);
        }

        private void ReleaseTexture()
        {
            if (video != null) video.targetTexture = null;
            if (videoImage != null) videoImage.texture = null;
            if (videoTexture != null) { videoTexture.Release(); Destroy(videoTexture); videoTexture = null; }
        }

        private void OnDisable() { Hide(); }

        private void OnDestroy()
        {
            ResetVisuals();
            if (videoEnhanceMaterial != null)
            {
                if (videoImage != null && videoImage.material == videoEnhanceMaterial)
                    videoImage.material = null;
                Destroy(videoEnhanceMaterial);
                videoEnhanceMaterial = null;
            }
            if (host != null) host.CinematicInputBlocked = false;
        }

        private void Build()
        {
            var canvas = new GameObject("CinematicCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas.transform.SetParent(host.transform, false);
            Stretch(canvas.GetComponent<RectTransform>());
            var c = canvas.GetComponent<Canvas>(); presentationCanvas = c;
            var gameCanvas = host.GetComponentInParent<Canvas>();
            var baseCanvas = gameCanvas != null ? gameCanvas.rootCanvas : null;
            presentationHostCanvas = baseCanvas;
            c.renderMode = RenderMode.ScreenSpaceOverlay; c.overrideSorting = true;
            c.sortingLayerID = baseCanvas != null ? baseCanvas.sortingLayerID : 0;
            c.sortingOrder = (baseCanvas != null ? baseCanvas.sortingOrder : 0) + 1000;
            presentationSortingLayer = c.sortingLayerID;
            presentationSortingOrder = c.sortingOrder;
            presentationRaycaster = canvas.GetComponent<GraphicRaycaster>();
            var scaler = canvas.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080); scaler.matchWidthOrHeight = .5f;
            var canvasGroup = canvas.AddComponent<CanvasGroup>(); presentationGroup = canvasGroup; canvasGroup.ignoreParentGroups = true;
            root = new GameObject("CinematicOverlay", typeof(RectTransform), typeof(Image)); root.transform.SetParent(canvas.transform, false);
            Stretch(root.GetComponent<RectTransform>()); root.GetComponent<Image>().color = Color.black;
            illustration = NewImage("CinematicIllustration", root.transform); illustration.preserveAspect = true; Stretch(illustration.rectTransform);
            videoImage = new GameObject("CinematicVideo", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            videoImage.transform.SetParent(root.transform, false); Stretch(videoImage.rectTransform); videoImage.raycastTarget = false;
            var casShader = Resources.Load<Shader>("UI/CinematicVideoCAS");
            if (casShader != null)
            {
                videoEnhanceMaterial = new Material(casShader);
                videoEnhanceMaterial.SetFloat("_Sharpness", 0.45f);
                videoImage.material = videoEnhanceMaterial;
            }
            var fit = videoImage.gameObject.AddComponent<AspectRatioFitter>(); fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent; fit.aspectRatio = 16f / 9f;
            videoAspectFitter = fit;
            var font = host.JournalInput.textComponent.font;
            heading = NewText("CinematicTitle", root.transform, font, 28); Box(heading.rectTransform, 52, 28, 1450, 50);
            status = NewText("CinematicStatus", root.transform, font, 22); Box(status.rectTransform, 52, 96, 1500, 50);
            dialogue = new GameObject("CinematicDialogue", typeof(RectTransform), typeof(Image)); dialogue.transform.SetParent(root.transform, false);
            Box(dialogue.GetComponent<RectTransform>(), 48, 774, 1824, 220); dialogue.GetComponent<Image>().color = new Color(.04f, .07f, .09f, .94f);
            speaker = NewText("CinematicSpeaker", dialogue.transform, font, 26); Box(speaker.rectTransform, 24, 12, 1700, 38);
            var viewport = new GameObject("CinematicTextViewport", typeof(RectTransform), typeof(Image), typeof(RectMask2D), typeof(ScrollRect));
            viewport.transform.SetParent(dialogue.transform, false); Box(viewport.GetComponent<RectTransform>(), 24, 58, 1776, 150);
            viewport.GetComponent<Image>().color = Color.clear;
            body = NewText("CinematicText", viewport.transform, font, 28); Box(body.rectTransform, 0, 0, 1750, 400);
            var contentSizer = body.gameObject.AddComponent<ContentSizeFitter>(); contentSizer.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var scroll = viewport.GetComponent<ScrollRect>(); dialogueScroll = scroll; scroll.viewport = viewport.GetComponent<RectTransform>(); scroll.content = body.rectTransform;
            scroll.horizontal = false; scroll.movementType = ScrollRect.MovementType.Clamped; scroll.scrollSensitivity = 35;
            next = NewButton("CinematicContinue", "继续对白 →", font, 1500, 1010, ContinuePresentation);
            skip = NewButton("CinematicSkip", "跳过动画", font, 980, 1010, () => FinishVideo(true, null));
            pause = NewButton("CinematicPause", "暂停", font, 1240, 1010, TogglePause);
            var save = NewButton("CinematicSave", "保存进度", font, 52, 1010, () => {
                status.text = SaveRequested?.Invoke() == true ? "进度已保存。" : "保存失败，请重试。";
            });
            saveButton = save;
            // A scene-authored template changes only the layout of these same controls.
            // No Resources fallback and no canvas replacement: older scenes keep their UI.
            var formalControls = host.GetComponentsInChildren<Production.FormalCinematicControls>(true).FirstOrDefault(x => !x.IsBound);
            if (formalControls != null)
            {
                formalControls.AdoptOriginal(root.transform, heading, status, dialogue, speaker, body, dialogueScroll, next, skip, pause, save);
                boundFormalControls = formalControls;
            }
            fadeCurtain = NewImage("CinematicFadeCurtain", canvas.transform);
            Stretch(fadeCurtain.rectTransform);
            fadeCurtain.color = Color.clear;
            fadeCurtain.raycastTarget = false;
            fadeCurtain.gameObject.SetActive(false);
            voiceAudio = gameObject.AddComponent<AudioSource>(); voiceAudio.playOnAwake = false; voiceAudio.spatialBlend = 0;
            movieAudio = gameObject.AddComponent<AudioSource>(); movieAudio.playOnAwake = false; movieAudio.spatialBlend = 0;
            video = gameObject.AddComponent<VideoPlayer>(); video.playOnAwake = false; video.waitForFirstFrame = true; video.isLooping = false;
            video.renderMode = VideoRenderMode.RenderTexture; video.audioOutputMode = VideoAudioOutputMode.AudioSource;
            video.controlledAudioTrackCount = 1; video.SetTargetAudioSource(0, movieAudio);
            video.prepareCompleted += Prepared; video.loopPointReached += Finished; video.errorReceived += Failed;
            if (productionAudio != null) productionAudio.BindMediaSources(voiceAudio, movieAudio);
            SyncViewportFill(true);
            root.SetActive(false);
        }

        private void ContinuePresentation()
        {
            if (galleryPreviewActive) { StopGalleryPreview(); return; }
            if (PresentationSuppressed) return;
            if (boundaryFallback) { NextBoundaryCaption(); return; }
            if (playingVideo) return;
            if (showingTransition)
            {
                dismissedTransitions.Add(active.id); showingTransition = false;
                VideoFinished?.Invoke(active.id, false, false);
                RefreshRequested?.Invoke();
                return;
            }
            AdvanceRequested?.Invoke(currentNode);
        }

        private Image NewImage(string name, Transform parent)
        {
            var image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(parent, false); image.raycastTarget = false; return image;
        }
        private Text NewText(string name, Transform parent, Font font, int size)
        {
            var text = new GameObject(name, typeof(RectTransform), typeof(Text)).GetComponent<Text>();
            text.transform.SetParent(parent, false); text.font = font; text.fontSize = size;
            text.color = new Color(.92f, .88f, .77f); text.alignment = TextAnchor.UpperLeft; text.supportRichText = false; text.raycastTarget = false;
            return text;
        }
        private Button NewButton(string name, string label, Font font, float x, float y, Action action)
        {
            var button = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button)).GetComponent<Button>();
            button.transform.SetParent(root.transform, false); Box(button.GetComponent<RectTransform>(), x, y, 240, 52);
            button.GetComponent<Image>().color = new Color(.13f, .22f, .24f);
            var text = NewText("Label", button.transform, font, 24); Stretch(text.rectTransform); text.alignment = TextAnchor.MiddleCenter; text.text = label;
            button.onClick.AddListener(() => {
                if (Input.GetKeyDown(KeyCode.Space) && CanHandleSpacePause()) return;
                if (!PresentationSuppressed && button.gameObject.activeInHierarchy && button.IsInteractable()) action();
            }); return button;
        }
        private static void Stretch(RectTransform rect) { rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = Vector2.zero; rect.offsetMax = Vector2.zero; }
        private static void Box(RectTransform rect, float x, float y, float w, float h) { rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1); rect.anchoredPosition = new Vector2(x, -y); rect.sizeDelta = new Vector2(w, h); }
    }
}
