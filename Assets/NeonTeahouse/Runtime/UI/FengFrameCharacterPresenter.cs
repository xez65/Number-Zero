using System.Collections.Generic;
using FengChuanXiangFrames;
using UnityEngine;

namespace NeonTeahouse.UI
{
    /// <summary>
    /// Temporary stand-in for the real-time Live2D presenter: plays the
    /// offline-baked FengChuanXiang sequence frames through
    /// <see cref="FengChuanXiangFramePlayer"/> and exposes them as
    /// <see cref="ICharacterPresenter"/> cues. SetNight selects the cue family:
    /// Day 1 soyo, Day 2 anon (temporarily borrowed), Day 3 tomori, Day 4 sakiko.
    /// Later nights use thinking01 for Listen/Pressure/Concerned, idle01 for
    /// Idle/Resolve, and exp_*_smile01 for Relieved. These remain shared stand-in
    /// frames; family selection does not introduce a new guest model.
    ///
    /// Day 1 cue mapping, taken from the shipped scene wiring rather than invented
    /// (Day1VerticalSlice.unity serialises idleClip/listenClip/pressureClip/
    /// resolveClip as Assets/Live2D/Models/FengChuanXiang/Motions/soyo/
    /// {idle01,thinking01,odoodo01,bye01}.anim):
    ///   PlayIdle            -> soyo_idle01     (looped)
    ///   Listen              -> soyo_thinking01 (one shot, then back to idle)
    ///   Pressure            -> soyo_odoodo01   (one shot, then back to idle)
    ///   Resolve             -> soyo_bye01      (one shot, then back to idle)
    ///
    /// Known boundaries of the substitute, stated rather than hidden:
    ///  - SetExpression plays a baked expression as a short accent: ramp in over the current
    ///    picture, hold for <see cref="expressionHoldSeconds"/>, then replay the ramp backwards
    ///    and hand the screen back to the motion where it was paused. Day 1 asks for two of them
    ///    (see <see cref="Day1ExpressionCue"/>), originally the two groups in the worktree's
    ///    Day 1 bake subset (added 2026-09-24): the full library has 216 expression groups, and the
    ///    scene's own Cubism indices 216 defense_smile / 217 defense_surprise still have no baked
    ///    frames, so the two routes express the same enum out of different assets. Neutral means
    ///    "no expression layer" here exactly as it does in the Cubism route, whose
    ///    neutralExpressionIndex is -1: the bake's own default group, exp_soyo_default, was
    ///    measured on 2026-09-24 to be sixteen byte-identical PNGs over 0 driving parameters
    ///    (one sha256 across all sixteen, mean absolute difference 0.000000 and max channel
    ///    difference 0 over 250,611 opaque pixels), so asking for it could never be told apart
    ///    from asking for nothing. The same reading is why an accent is cheap to attach: that
    ///    frame is also byte-identical to frame 0000 of both groups below, so a ramp starts on
    ///    exactly the picture it is replacing.
    ///  - A baked frame is a complete image, so the accent pauses the motion underneath it for
    ///    its ~2.6 s. That trade-off is documented in FengFrameSequencer and is why an accent is
    ///    a face that arrives and leaves rather than a face that acts.
    ///  - SetSpeaking is a no-op: neither expression group in the Day 1 subset drives
    ///    PARAM_MOUTH_OPEN_Y, only PARAM_MOUTH_FORM_01, which is a shape curve that sits still for
    ///    the whole accent. There is no opening-and-closing curve to step per phoneme, so there is
    ///    nothing to lip-sync from.
    ///  - Hide() fades a CanvasGroup instead of deactivating the GameObject:
    ///    FengChuanXiangFramePlayer.OnDisable clears the decoded-frame cache, so
    ///    SetActive(false) would make every re-show a cold start.
    ///
    /// Defaults for placement were measured, not guessed: the on-screen moving
    /// region of the Cubism figure in the 08-slice-complete captures is
    /// 506x632 px centred at (960, 680) of 1920x1080, and the same region in the
    /// bake is 414x929 px centred at (531, 511.5) of 1024x1024, which fixes the
    /// square at 697 px and its centre offset at (-13, -140) canvas units.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class FengFrameCharacterPresenter :
        MonoBehaviour,
        ICharacterPresenter,
        ITaggableCharacterPresenter
    {
        [Header("Cue keys (bake slugs)")]
        [SerializeField] private string idleKey = "soyo_idle01";
        [SerializeField] private string listenKey = "soyo_thinking01";
        [SerializeField] private string pressureKey = "soyo_odoodo01";
        [SerializeField] private string resolveKey = "soyo_bye01";

        [Header("Expression accents (bake slugs)")]
        [SerializeField] private string concernedExpressionKey = "exp_soyo_odoodo01";
        [SerializeField] private string relievedExpressionKey = "exp_soyo_smile01";

        [Header("Placement")]
        [SerializeField] private int presentationSize = 697;
        [SerializeField] private Vector2 anchoredPosition = new Vector2(-13f, -140f);

        [Header("Playback")]
        [SerializeField, Range(0f, 2f)] private float cueFadeSeconds = 0.35f;

        /// <summary>
        /// How long the expression's held frame stays up before the ramp plays backwards. The
        /// ramp itself is 16 frames at 30 fps (0.533 s) each way, so the default reads as a face
        /// that arrives, is seen, and leaves inside the ~2.6 s a player takes to register a new
        /// phase - not as a mode the character stays in.
        /// </summary>
        [SerializeField, Range(0f, 10f)] private float expressionHoldSeconds = 1.5f;

        private FengChuanXiangFramePlayer player;
        private Canvas characterCanvas;
        private CanvasGroup visibilityGroup;
        private bool ready;
        private bool gesturePending;
        private bool accentActive;
        private string accentKey;
        private float accentExpiresAt;
        private string currentCue = "<none>";
        private string buildReport;
        private bool warnedExpressions;
        private bool warnedSpeaking;
        private IFengFrameTagIndex tagIndex;
        private readonly List<string> tagDecisions = new List<string>();
        private readonly HashSet<string> tagKeys = new HashSet<string>();
        private int night = 1;
        private string nightFamily;

        // Keep the serialized Day 1 wiring intact, including scene-specific overrides.
        private string NightIdleKey => nightFamily == null ? idleKey : nightFamily + "_idle01";
        private string NightListenKey => nightFamily == null ? listenKey : nightFamily + "_thinking01";
        private string NightPressureKey => nightFamily == null ? pressureKey : NightListenKey;
        private string NightResolveKey => nightFamily == null ? resolveKey : NightIdleKey;
        private string NightRelievedKey => nightFamily == null
            ? relievedExpressionKey : "exp_" + nightFamily + "_smile01";

        /// <summary>
        /// Selects baked cues for nights 1-4. Day 2 temporarily borrows the anon family;
        /// all families are offline frames of the shared stand-in, not new guest models.
        /// Safe before TryBuild. Call before refreshing gestures/expressions. Repeating the
        /// current night does not restart playback; changing night preserves visibility/cache.
        /// </summary>
        public void SetNight(int day)
        {
            if (day < 1 || day > 4)
                throw new System.ArgumentOutOfRangeException(nameof(day), day, "Expected night 1-4.");
            if (night == day)
                return;

            night = day;
            nightFamily = day == 2 ? "anon" : day == 3 ? "tomori" : day == 4 ? "sakiko" : null;
            gesturePending = false;
            accentActive = false;
            accentKey = null;
            accentExpiresAt = 0f;
            if (ready)
                PlayIdle();
        }

        // Disabling the layer from the outside has to drop this presenter out of
        // the router chain. Hide() never deactivates the GameObject (it fades a
        // CanvasGroup) so the decoded-frame cache stays warm through a normal
        // show/hide cycle.
        public bool IsReady => ready && gameObject.activeSelf;

        public string BuildReport => buildReport;

        public string CurrentCue => currentCue;

        /// <summary>
        /// The bake's tag table, wired by <see cref="TryBuild"/> from the library the frame player
        /// already loaded. Public and settable so task 14's rows can hand a presenter that never got
        /// a bake a fake answer, and so a future bake-set swap does not need a rebuild of the
        /// presenter.
        /// </summary>
        public IFengFrameTagIndex TagIndex
        {
            get { return tagIndex; }
            set { tagIndex = value; }
        }

        /// <summary>
        /// One line per distinct tag this presenter was asked for and could not play, in first-seen
        /// order - the frame half of the ledger CharacterPresenterRouter keeps for routing decisions.
        /// </summary>
        public IReadOnlyList<string> TagDecisions => tagDecisions;

        /// <summary>
        /// Build the character layer under <paramref name="hostCanvas"/> and bring
        /// the frame player up. Returns false, leaving ready==false, when the baked
        /// library is not readable on this machine, so the caller can fall back.
        /// </summary>
        public bool TryBuild(Canvas hostCanvas)
        {
            if (ready)
            {
                return true;
            }
            if (hostCanvas == null)
            {
                buildReport = "no host canvas supplied";
                Debug.LogWarning("FengFrameCharacterPresenter: " + buildReport);
                return false;
            }

            var layerObject = new GameObject("FrameCharacterLayer", typeof(RectTransform));
            layerObject.transform.SetParent(hostCanvas.transform, false);
            // First sibling: the world-space background and the model slot render
            // through the camera below the overlay canvas, and every UI panel is a
            // later sibling, so the character sits behind the panels.
            layerObject.transform.SetSiblingIndex(0);

            var rect = (RectTransform)layerObject.transform;
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = new Vector2(presentationSize, presentationSize);

            characterCanvas = layerObject.AddComponent<Canvas>();
            visibilityGroup = layerObject.AddComponent<CanvasGroup>();
            visibilityGroup.alpha = 0f;
            visibilityGroup.interactable = false;
            visibilityGroup.blocksRaycasts = false;

            // Created disabled: FengChuanXiangFramePlayer initializes from OnEnable
            // and needs AssignCanvas beforehand to avoid spawning its own
            // ScreenSpaceOverlay canvas, which would draw over the whole UI.
            var playerObject = new GameObject("FrameCharacterPlayer", typeof(RectTransform));
            playerObject.SetActive(false);
            playerObject.transform.SetParent(layerObject.transform, false);
            player = playerObject.AddComponent<FengChuanXiangFramePlayer>();
            player.AssignCanvas(characterCanvas);
            player.SetPresentationSize(presentationSize);
            playerObject.SetActive(true);
            // Idempotent when OnEnable ran; EditMode needs this explicit initialization.
            player.Initialize();

            ready = player != null && player.IsInitialized;
            buildReport = ready ? player.BuildReport() : player.InitializationError;
            if (!ready && string.IsNullOrEmpty(buildReport))
            {
                buildReport = "frame player did not initialize and supplied no InitializationError";
            }

            if (ready)
            {
                // The player's own library is the index: reading unity_index.json a second time
                // would give the tag answers a different snapshot than the frames being drawn.
                tagIndex = new FengFrameBakeTagIndex(player.Library);
                // Initialize starts the player's Day 1 default. Honor a night selected before
                // TryBuild while the canvas is still hidden, before it can show the wrong family.
                if (nightFamily != null)
                    PlayIdle();
                Debug.Log("FengFrameCharacterPresenter: ready - " + buildReport);
            }
            else
            {
                Debug.LogWarning("FengFrameCharacterPresenter: unavailable - " + buildReport);
            }

            return ready;
        }

        public void Show()
        {
            if (visibilityGroup != null)
            {
                visibilityGroup.alpha = 1f;
            }
        }

        public void Hide()
        {
            if (visibilityGroup != null)
            {
                visibilityGroup.alpha = 0f;
            }
        }

        public void PlayIdle()
        {
            if (!ready)
            {
                return;
            }

            gesturePending = false;
            accentActive = false;
            accentKey = null;
            currentCue = NightIdleKey;
            player.PlayMotion(NightIdleKey, true, cueFadeSeconds);
        }

        public void PlayGesture(CharacterGesture gesture)
        {
            if (!ready)
            {
                return;
            }

            string key;
            switch (gesture)
            {
                case CharacterGesture.Listen:
                    key = NightListenKey;
                    break;
                case CharacterGesture.Pressure:
                    key = NightPressureKey;
                    break;
                case CharacterGesture.Resolve:
                    key = NightResolveKey;
                    break;
                default:
                    key = NightIdleKey;
                    break;
            }

            accentActive = false;
            accentKey = null;
            currentCue = key;
            // Later Resolve reuses idle and must loop instead of freezing on its last frame.
            player.PlayMotion(key, nightFamily != null && key == NightIdleKey, cueFadeSeconds);

            // A one-shot baked sequence holds its last frame, which reads as a
            // frozen figure, so hand the screen back to the idle loop once it
            // runs out. Idle itself loops and never reaches the holding state.
            gesturePending = key != NightIdleKey;
        }

        /// <summary>
        /// Row E4. Plays the requested expression as an accent over whatever the body is doing and
        /// lets <see cref="LateUpdate"/> take it off again; Neutral takes the expression layer off
        /// immediately and leaves the motion in charge. The picture it puts on screen is a complete
        /// baked frame, so the motion under it pauses for the accent's length - stated in the class
        /// header, and the reason the accent is short.
        ///
        /// A gesture that starts mid-accent needs no cooperation from this method: PlayMotion
        /// cross-fades from whichever frame is drawn, which is the expression's, so the face fades
        /// off instead of hard-cutting, and the pending release then finds no expression group and
        /// does nothing (see <see cref="ReleaseAccent"/>).
        /// </summary>
        public void SetExpression(CharacterExpression expression)
        {
            if (!ready)
            {
                return;
            }

            if (expression == CharacterExpression.Neutral)
            {
                ReleaseAccent();
                return;
            }

            // Later subsets have a smile accent but no concerned expression. Use the
            // available thinking motion rather than requesting an invented expression slug.
            if (nightFamily != null && expression == CharacterExpression.Concerned)
            {
                accentActive = false;
                accentKey = null;
                PlayGesture(CharacterGesture.Listen);
                return;
            }

            string key = expression == CharacterExpression.Concerned
                ? concernedExpressionKey
                : NightRelievedKey;

            // The wording of this warning is quoted by Stage 9's rows and by 论文 7.31, so the
            // label keeps the exact shape it had before the accent body moved into a helper.
            TryPlayExpressionAccent(key, "SetExpression(" + expression + ")");
        }

        /// <summary>
        /// The accent itself: ramp over the current picture, hold, ramp back. Both the enum route
        /// (Day1ExpressionCue's phase table) and the tag route (a cue table row) land here, which is
        /// the point of task 14 - one accent, two ways of naming it.
        /// </summary>
        /// <param name="requestLabel">
        /// How the caller names the request, verbatim inside the warning line.
        /// </param>
        /// <returns>false when the bake has no such group; the caller does not have to know that
        /// beyond not claiming the accent is on screen.</returns>
        private bool TryPlayExpressionAccent(string key, string requestLabel)
        {
            // Same accent, still on screen: leave it running. Day1Bootstrap refreshes the cue on
            // every accepted command, and inside Conversation every preview click is an accepted
            // command, so without this the ramp would restart under the player's own clicks.
            if (accentActive && key == accentKey)
            {
                return true;
            }

            if (!player.PlayExpression(key, cueFadeSeconds))
            {
                if (!warnedExpressions)
                {
                    warnedExpressions = true;
                    Debug.LogWarning("FengFrameCharacterPresenter: " + requestLabel +
                        " found no baked group at key " + key + "; the frame library on this " +
                        "machine is missing the Day 1 expression subset. " +
                        player.Library.BuildReport());
                }

                return false;
            }

            accentActive = true;
            accentKey = key;

            // Time.time, not an unscaled clock: the hold is part of the performance, so a build
            // that slows the frame rate or a test that raises timeScale moves it with the rest of
            // the timing rather than against it.
            accentExpiresAt = Time.time + expressionHoldSeconds;
            return true;
        }

        public void SetSpeaking(bool speaking)
        {
            if (!ready || warnedSpeaking)
            {
                return;
            }

            warnedSpeaking = true;
            Debug.LogWarning("FengFrameCharacterPresenter: SetSpeaking(" + speaking +
                ") is a no-op. Measured 2026-09-24 over all 216 expression manifests: 7 drive " +
                "PARAM_MOUTH_OPEN_Y (rana_niya01, soyo_serious03, soyo_smile04, " +
                "tomori_kandou02, tomori_kandou03, tomori_sing01, tomori_sing02) and none of " +
                "them is in the Day 1 subset. The subset's two groups drive " +
                "PARAM_MOUTH_FORM_01 only - a mouth shape that holds still for the whole accent - " +
                "so there is no opening-and-closing curve to step, no viseme cycle and no " +
                "audio-to-mouth source. Row E5 stays missing rather than being faked from an " +
                "expression.");
        }

        /// <summary>
        /// Spec 3.8's frame half of the tag seam. Readiness is folded in here exactly as
        /// CharacterPresenterRouter expects from a leaf: an off-screen tier must not answer for a
        /// tag, because the router would otherwise route a cue to a presenter that cannot show it.
        /// </summary>
        public bool CanServe(string tag)
        {
            if (!IsReady || tagIndex == null || string.IsNullOrEmpty(tag))
            {
                return false;
            }

            return tagIndex.HasMotion(tag) || tagIndex.HasExpression(tag);
        }

        public void PlayTaggedMotion(string tag, bool loop)
        {
            if (!IsReady)
            {
                return;
            }

            if (tagIndex == null || !tagIndex.HasMotion(tag))
            {
                RecordGap("motion", tag);
                return;
            }

            accentActive = false;
            accentKey = null;
            currentCue = tag;
            player.PlayMotion(tag, loop, cueFadeSeconds);

            // The same hand-back rule PlayGesture uses: a one-shot baked sequence pins its last
            // frame, which reads as a frozen figure, so the accent timer is not enough here.
            gesturePending = !loop;
        }

        public void PlayTaggedExpression(string tag)
        {
            if (!IsReady)
            {
                return;
            }

            var slug = tagIndex == null ? null : tagIndex.ResolveExpressionSlug(tag);
            if (slug == null)
            {
                RecordGap("expression", tag);
                return;
            }

            TryPlayExpressionAccent(slug, "PlayTaggedExpression(\"" + tag + "\")");
        }

        private void RecordGap(string cueKind, string tag)
        {
            var key = cueKind + ":" + tag;
            if (!tagKeys.Add(key))
            {
                return;
            }

            var line = "FengFrameCharacterPresenter: gap " + cueKind + " cue \"" + tag +
                "\" has no baked group on this machine. " +
                (tagIndex == null ? "<no tag index>" : tagIndex.BuildReport);
            tagDecisions.Add(line);
            Debug.LogWarning(line);
        }

        public void StopAndReset()
        {
            if (!ready)
            {
                return;
            }

            gesturePending = false;
            accentActive = false;
            accentKey = null;
            currentCue = "<stopped>";
            player.Stop();
        }

        /// <summary>
        /// Takes the expression off, if one is on screen. Safe to call when nothing is playing:
        /// the guard is on the sequencer's actual state rather than on this component's flag, so a
        /// gesture that cut an accent short cannot leave the flag and the picture disagreeing.
        /// </summary>
        private void ReleaseAccent()
        {
            accentActive = false;
            accentKey = null;

            var sequencer = player == null ? null : player.Sequencer;
            if (sequencer != null && sequencer.CurrentGroup != null &&
                sequencer.CurrentGroup.IsExpression)
            {
                player.ClearExpression(cueFadeSeconds);
            }
        }

        private void LateUpdate()
        {
            if (!ready)
            {
                return;
            }

            var sequencer = player.Sequencer;
            if (sequencer == null)
            {
                return;
            }

            // The accent's whole release path: FengFrameSequencer pins the ramp's last frame and
            // waits there, so nothing but this timer ever takes the face back off.
            if (accentActive && Time.time >= accentExpiresAt)
            {
                ReleaseAccent();
            }

            // A one-shot baked sequence holds its last frame, which reads as a frozen figure, so
            // hand the screen back to the idle loop once it runs out. Gated on the phase as well
            // as on IsHolding, because a settling expression reports IsHolding too
            // (FengFrameSequencer.cs:204 reads it to stop advancing): without the gate this line
            // fired one frame after an accent appeared and PlayIdle wiped it off the screen.
            if (gesturePending && sequencer.Phase == FengFramePhase.Motion && sequencer.IsHolding)
            {
                gesturePending = false;
                PlayIdle();
            }
        }
    }
}
