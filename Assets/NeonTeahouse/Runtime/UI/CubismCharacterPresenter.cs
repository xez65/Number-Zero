using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Live2D.Cubism.Core;
using Live2D.Cubism.Framework;
using Live2D.Cubism.Framework.Expression;
using Live2D.Cubism.Framework.Motion;
using Live2D.Cubism.Framework.MotionFade;
using UnityEngine;
using UnityEngine.Playables;

namespace NeonTeahouse.UI
{
    public sealed class CubismCharacterPresenter : MonoBehaviour, ICharacterPresenter,
        ITaggableCharacterPresenter
    {
        [SerializeField] private GameObject modelRoot;
        [SerializeField] private CubismMotionController motionController;
        [SerializeField] private CubismExpressionController expressionController;
        [SerializeField] private AnimationClip idleClip;
        [SerializeField] private AnimationClip listenClip;
        [SerializeField] private AnimationClip pressureClip;
        [SerializeField] private AnimationClip resolveClip;
        [SerializeField] private int neutralExpressionIndex;
        [SerializeField] private int concernedExpressionIndex;
        [SerializeField] private int relievedExpressionIndex;
        // Read declarations independently of the serialized playback mappings.
        [SerializeField] private TextAsset model3Json;
        private CubismTagTable tags;
        private bool tagsAttempted;
        private string tagError;

        private readonly HashSet<string> warnedOnce = new HashSet<string>();
        private CubismFadeController fadeController;
        private CubismModel model;
        private CubismUpdateController updateController;
        private CubismParameterStore parameterStore;
        private Animator animator;
        private CubismExpressionList originalExpressionList;
        private int originalExpressionIndex;
        private CubismExpressionList runtimeExpressionList;
        private CubismExpressionData ownedNeutral;
        private readonly Dictionary<string, int> expressionIndices = new Dictionary<string, int>(StringComparer.Ordinal);
        private readonly Dictionary<string, int> requestedExpressionIndices = new Dictionary<string, int>(StringComparer.Ordinal);
        private Coroutine idleRecovery;
        private Coroutine expressionRecovery;
        private int motionGeneration;
        private int expressionGeneration;
        private int expectedMotionId;
        private bool hasExpectedMotion;
        private CubismFadePlayingMotion expectedMotion;
        private bool expectedLoop;
        private bool subscribed;
        private CharacterPersistentParameters persistentParameters;

        private sealed class MotionMapping
        {
            public AnimationClip Clip;
            public CubismFadeMotionData Fade;
            public string[] ParameterIds;
            public AnimationCurve[] ParameterCurves;
            public float[] FadeInTimes;
            public float[] FadeOutTimes;
            public float Length;
            public int EventId;
            public bool Valid;
            public bool RejectedBySdk;

            public bool Matches(CharacterMotionBinding binding)
            {
                var fade = binding.fade;
                return Clip == binding.clip && Fade == fade &&
                    ReferenceEquals(ParameterIds, fade.ParameterIds) &&
                    ReferenceEquals(ParameterCurves, fade.ParameterCurves) &&
                    ReferenceEquals(FadeInTimes, fade.ParameterFadeInTimes) &&
                    ReferenceEquals(FadeOutTimes, fade.ParameterFadeOutTimes) && Length.Equals(fade.MotionLength);
            }
        }

        private readonly Dictionary<CharacterMotionBinding, MotionMapping> motionMappings =
            new Dictionary<CharacterMotionBinding, MotionMapping>();
        private CharacterModelProfile mappingProfile;
        private CharacterMotionBinding[] mappingBindings;
        private CubismMotionController mappingController;
        private CubismFadeController mappingFadeController;
        private CubismFadeMotionList mappingList;
        private int[] mappingIds;
        private CubismFadeMotionData[] mappingFades;
        private CubismMoc mappingMoc;
        private CubismCanvasInformation mappingCanvas;
        // The SDK reuses its state array on re-enable, replacing its individual layers.
        private ICubismFadeState[] mappingLayers = Array.Empty<ICubismFadeState>();
        private CubismFadeMotionList[] layerSourceLists = Array.Empty<CubismFadeMotionList>();
        // This SDK exposes no public source-list getter. Read the actual immutable layer
        // field only when a layer appears, never infer it from the current public list.
        private static readonly FieldInfo MotionLayerSourceList = typeof(CubismMotionLayer).GetField(
            "_cubismFadeMotionList", BindingFlags.Instance | BindingFlags.NonPublic);
        private bool mappingContextKnown;

        public CharacterModelProfile Profile { get; private set; }
        public string LineKey { get; set; }
        public string CurrentMotionTag { get; private set; }
        public int MotionRequestVersion { get; private set; }
        public int ExpressionRequestVersion { get; private set; }
        public int MotionEventReadCount { get; private set; }
        public int MotionMappingValidationCount { get; private set; }

        /// <summary>
        /// Call after editing clip events, fade curve data, or list elements in place.
        /// Replacing profile/binding resources, list arrays, native models or SDK layers is
        /// detected automatically. Replacing the fade list also requires restarting the SDK
        /// motion controller and refreshing its fade controller so its layers use that list.
        /// </summary>
        public void RefreshMotionMappings()
        {
            motionMappings.Clear();
        }

        public void Bind(CharacterModelProfile profile, GameObject root)
        {
            StopAndReset();
            ReleaseBinding();
            Profile = profile;
            modelRoot = root;
            tags = null;
            tagsAttempted = false;
            tagError = null;
            warnedOnce.Clear();
            motionController = root == null ? null : root.GetComponentInChildren<CubismMotionController>(true);
            expressionController = root == null ? null : root.GetComponentInChildren<CubismExpressionController>(true);
            model = root == null ? null : root.GetComponentInChildren<CubismModel>(true);
            var owner = motionController == null ? null : motionController.gameObject;
            fadeController = owner == null ? null : owner.GetComponent<CubismFadeController>();
            animator = owner == null ? null : owner.GetComponent<Animator>();
            updateController = owner == null ? null : owner.GetComponent<CubismUpdateController>();
            parameterStore = owner == null ? null : owner.GetComponent<CubismParameterStore>();
            if (profile == null) return;
            if (profile.motionControlsExpression && model != null)
            {
                persistentParameters = model.GetComponent<CharacterPersistentParameters>() ?? model.gameObject.AddComponent<CharacterPersistentParameters>();
                persistentParameters.Configure(model);
                updateController?.Refresh();
            }
            BuildExpressionList();
            Subscribe();
            RefreshMotionMappings();
            UpdateMotionMappingContext();
        }

        public bool CanPlayMotion(string tag)
        {
            return Profile != null && Profile.TryGetMotion(tag, out var binding) &&
                IsMotionMapped(binding, out _);
        }

        public void SetPersistentFocus(bool? focused, string transitionKey = null)
        {
            var duration = 0f;
            if (!string.IsNullOrEmpty(transitionKey) && Profile != null &&
                Profile.TryGetMotion(focused == true ? "Script_focus_return" : "Script_focus_lost", out var binding))
                duration = binding.clip.length;
            persistentParameters?.SetFocus(focused, transitionKey, duration);
        }

        public bool CanPlayExpression(string tag)
        {
            if (Profile == null || !Profile.TryGetExpression(tag, out var binding) ||
                binding.expression == null || binding.expression.Parameters == null ||
                !expressionIndices.TryGetValue(binding.tag, out var index) || expressionController == null ||
                runtimeExpressionList == null || expressionController.ExpressionsList != runtimeExpressionList)
                return false;
            var values = runtimeExpressionList.CubismExpressionObjects;
            return values != null && index + 1 < values.Length &&
                values[index] == binding.expression && values[index + 1] == binding.expression;
        }

        private bool IsMotionMapped(CharacterMotionBinding binding, out int eventId)
        {
            eventId = 0;
            if (binding == null || binding.clip == null || binding.fade == null ||
                motionController == null || fadeController == null) return false;
            UpdateMotionMappingContext();
            if (!motionMappings.TryGetValue(binding, out var mapping) || !mapping.Matches(binding))
            {
                mapping = ValidateMotionMapping(binding);
                motionMappings[binding] = mapping;
            }
            eventId = mapping.EventId;
            return mapping.Valid && !mapping.RejectedBySdk;
        }

        private void UpdateMotionMappingContext()
        {
            var list = fadeController == null ? null : fadeController.CubismFadeMotionList;
            var ids = list == null ? null : list.MotionInstanceIds;
            var fades = list == null ? null : list.CubismFadeMotionObjects;
            var states = motionController == null ? null : motionController.GetFadeStates();
            var count = states == null ? 0 : states.Length;
            var layersChanged = mappingController != motionController || mappingLayers.Length != count;
            if (!layersChanged)
                for (var index = 0; index < count; index++)
                    if (!ReferenceEquals(mappingLayers[index], states[index])) { layersChanged = true; break; }
            var moc = model == null ? null : model.Moc;
            // CanvasInformation is recreated on native revival. Avoid invoking its lazy
            // revival getter until the model has actually revived through its own lifecycle.
            var canvas = model != null && model.IsRevived ? model.CanvasInformation : null;
            if (!mappingContextKnown || mappingProfile != Profile ||
                !ReferenceEquals(mappingBindings, Profile == null ? null : Profile.motions) ||
                mappingController != motionController || mappingFadeController != fadeController ||
                mappingList != list || !ReferenceEquals(mappingIds, ids) || !ReferenceEquals(mappingFades, fades) ||
                mappingMoc != moc || !ReferenceEquals(mappingCanvas, canvas) || layersChanged)
            {
                RefreshMotionMappings();
                if (!mappingContextKnown || layersChanged)
                {
                    if (mappingLayers.Length != count)
                    {
                        mappingLayers = new ICubismFadeState[count];
                        layerSourceLists = new CubismFadeMotionList[count];
                    }
                    for (var index = 0; index < count; index++)
                    {
                        mappingLayers[index] = states[index];
                        layerSourceLists[index] = states[index] is CubismMotionLayer layer && MotionLayerSourceList != null
                            ? MotionLayerSourceList.GetValue(layer) as CubismFadeMotionList : null;
                    }
                    if (MotionLayerSourceList == null)
                        WarnProfile("lifecycle", "<layer-list>",
                            "SDK layer source list cannot be inspected; playback disabled");
                }
                mappingProfile = Profile;
                mappingBindings = Profile == null ? null : Profile.motions;
                mappingController = motionController;
                mappingFadeController = fadeController;
                mappingList = list;
                mappingIds = ids;
                mappingFades = fades;
                mappingMoc = moc;
                mappingCanvas = canvas;
                mappingContextKnown = true;
            }
        }

        private bool MotionLayersUseCurrentList()
        {
            UpdateMotionMappingContext();
            if (mappingList == null || layerSourceLists.Length == 0) return false;
            foreach (var source in layerSourceLists)
                if (source == null || source != mappingList) return false;
            return true;
        }

        private MotionMapping ValidateMotionMapping(CharacterMotionBinding binding)
        {
            MotionMappingValidationCount++;
            var mapping = new MotionMapping {
                Clip = binding.clip, Fade = binding.fade,
                ParameterIds = binding.fade.ParameterIds, ParameterCurves = binding.fade.ParameterCurves,
                FadeInTimes = binding.fade.ParameterFadeInTimes, FadeOutTimes = binding.fade.ParameterFadeOutTimes,
                Length = binding.fade.MotionLength
            };
            var foundEvent = false;
            // This API copies a managed array. Read it only at a resource/lifecycle boundary,
            // including when a previous validation failed. Do not catch OutOfMemoryException.
            MotionEventReadCount++;
            foreach (var entry in binding.clip.events)
            {
                if (entry.functionName != "InstanceId") continue;
                mapping.EventId = entry.intParameter; // The SDK uses the last InstanceId event.
                foundEvent = true;
            }
            var list = mappingList;
            if (!foundEvent || list == null || list.MotionInstanceIds == null || list.CubismFadeMotionObjects == null ||
                list.MotionInstanceIds.Length != list.CubismFadeMotionObjects.Length) return mapping;
            var found = false;
            for (var i = 0; i < list.MotionInstanceIds.Length; i++)
            {
                if (list.MotionInstanceIds[i] != mapping.EventId) continue;
                if (found || list.CubismFadeMotionObjects[i] != binding.fade) return mapping;
                found = true;
            }
            mapping.Valid = found && ValidFadeData(binding.fade);
            return mapping;
        }

        private static bool ValidFadeData(CubismFadeMotionData fade)
        {
            if (fade == null || float.IsNaN(fade.MotionLength) || float.IsInfinity(fade.MotionLength) ||
                fade.MotionLength <= 0 || fade.ParameterIds == null || fade.ParameterCurves == null ||
                fade.ParameterFadeInTimes == null || fade.ParameterFadeOutTimes == null) return false;
            var count = fade.ParameterIds.Length;
            if (fade.ParameterCurves.Length != count || fade.ParameterFadeInTimes.Length != count ||
                fade.ParameterFadeOutTimes.Length != count) return false;
            foreach (var curve in fade.ParameterCurves) if (curve == null) return false;
            return true;
        }

        private bool Configured()
        {
            return modelRoot != null && model != null && model.Moc != null && motionController != null &&
                expressionController != null && fadeController != null && updateController != null &&
                parameterStore != null && animator != null && animator.runtimeAnimatorController == null &&
                motionController.enabled && expressionController.enabled && fadeController.enabled && model.enabled &&
                updateController.enabled && parameterStore.enabled && animator.enabled &&
                model.gameObject == motionController.gameObject && expressionController.gameObject == model.gameObject;
        }

        private bool PlaybackActive()
        {
            return Configured() && modelRoot.activeInHierarchy && model.isActiveAndEnabled && model.IsRevived &&
                motionController.isActiveAndEnabled && expressionController.isActiveAndEnabled &&
                MotionLayersUseCurrentList() && LiveFadeStates();
        }

        private bool LiveFadeStates()
        {
            if (motionController == null || !motionController.isActiveAndEnabled) return false;
            var states = motionController.GetFadeStates();
            if (states == null || states.Length == 0) return false;
            foreach (var state in states)
            {
                // A public valid playable proves initialization, unlike enabled alone.
                if (!(state is CubismMotionLayer layer) || !layer.PlayableOutput.IsValid() ||
                    state.GetPlayingMotions() == null) return false;
            }
            return true;
        }

        private void PlayProfileMotion(string tag, bool loop)
        {
            if (!PlaybackActive() || !isActiveAndEnabled)
            { WarnProfile("motion", tag, "playback not initialized and active"); return; }
            if (!CanPlayMotion(tag))
            {
                WarnProfile("motion", tag, "mapping unavailable; restoring configured idle when available");
                CancelIdleRecovery();
                motionGeneration++;
                hasExpectedMotion = false;
                // Only a valid, different idle mapping can be used as a fallback.
                if (!string.Equals(tag, Profile.idleTag, StringComparison.Ordinal) && CanPlayMotion(Profile.idleTag))
                    PlayProfileMotion(Profile.idleTag, true);
                return;
            }
            Profile.TryGetMotion(tag, out var binding);
            IsMotionMapped(binding, out var id);
            Subscribe();
            var records = motionController.GetFadeStates()[0].GetPlayingMotions();
            var previousCount = records.Count;
            motionController.PlayAnimation(binding.clip, 0, CubismMotionPriority.PriorityForce, loop);
            var after = motionController.GetFadeStates()[0].GetPlayingMotions();
            if (after.Count != previousCount + 1 || after[after.Count - 1].Motion != binding.fade ||
                after[after.Count - 1].InstanceId != id || after[after.Count - 1].IsAnimationEndEventInvoked)
            {
                // Keep failed requests failed until a resource/lifecycle refresh, rather than
                // allocating new SDK clip state on every stage Tick for the same broken mapping.
                if (motionMappings.TryGetValue(binding, out var mapping)) mapping.RejectedBySdk = true;
                CancelIdleRecovery();
                motionGeneration++;
                hasExpectedMotion = false;
                CurrentMotionTag = null;
                motionController.StopAllAnimation();
                WarnProfile("motion", tag, "SDK did not accept the requested playback; mapping disabled until refresh");
                return;
            }
            CancelIdleRecovery();
            motionGeneration++;
            MotionRequestVersion++;
            CurrentMotionTag = binding.tag;
            expectedMotionId = id;
            expectedMotion = after[after.Count - 1];
            hasExpectedMotion = true;
            expectedLoop = loop;
        }

        private void OnAnimationEnd(int eventId)
        {
            if (Profile == null || expectedLoop || !hasExpectedMotion || eventId != expectedMotionId ||
                !PlaybackActive() || !isActiveAndEnabled) return;
            var records = motionController.GetFadeStates()[0].GetPlayingMotions();
            if (records.Count == 0) return;
            var latest = records[records.Count - 1];
            // Indices move when fading records are removed. Verify the latest record's identity
            // and its own completion flag to reject an old same-clip end callback.
            if (latest.Motion != expectedMotion.Motion || latest.InstanceId != expectedMotionId ||
                latest.StartTime != expectedMotion.StartTime || latest.EndTime != expectedMotion.EndTime ||
                !latest.IsAnimationEndEventInvoked) return;
            CancelIdleRecovery();
            idleRecovery = StartCoroutine(RecoverIdle(motionGeneration));
        }

        private IEnumerator RecoverIdle(int generation)
        {
            yield return null; // Do not mutate the SDK's iterated list from its end callback.
            idleRecovery = null;
            if (generation == motionGeneration && Profile != null && PlaybackActive() && isActiveAndEnabled)
                PlayIdle();
        }

        private void PlayProfileExpression(string tag)
        {
            if (!PlaybackActive() || !isActiveAndEnabled)
            { WarnProfile("expression", tag, "playback not initialized and active"); return; }
            CancelExpressionRecovery();
            var generation = ++expressionGeneration;
            if (!CanPlayExpression(tag))
            {
                WarnProfile("expression", tag, "mapping unavailable; restoring neutral");
                SelectNeutral();
                return;
            }
            Profile.TryGetExpression(tag, out var binding);
            var first = expressionIndices[binding.tag];
            var next = requestedExpressionIndices.TryGetValue(binding.tag, out var previous) && previous == first
                ? first + 1 : first;
            SelectNeutral();
            expressionRecovery = StartCoroutine(PlayAndRecoverExpression(
                generation, binding.tag, next, Profile.expressionHoldSeconds));
        }

        private IEnumerator PlayAndRecoverExpression(int generation, string tag, int index, float seconds)
        {
            // Two yields allow a complete natural LateUpdate even when requested after LateUpdate.
            // OnEnable does not reset the SDK's last index, including across Hide and a same-root Bind.
            yield return null;
            yield return null;
            if (generation != expressionGeneration || !PlaybackActive() || !isActiveAndEnabled || !CanPlayExpression(tag))
            { expressionRecovery = null; yield break; }
            expressionController.CurrentExpressionIndex = index;
            requestedExpressionIndices[tag] = index; // Retain alternation across Hide, independent of neutral selection.
            yield return null;
            yield return null;
            if (generation != expressionGeneration || !PlaybackActive() || !isActiveAndEnabled ||
                !CanPlayExpression(tag) || expressionController.CurrentExpressionIndex != index)
            { expressionRecovery = null; yield break; }
            // A queued index alone is not accepted playback. Allow the SDK to apply it first.
            ExpressionRequestVersion++;
            if (!float.IsNaN(seconds) && !float.IsInfinity(seconds) && seconds > 0)
                yield return new WaitForSeconds(seconds);
            expressionRecovery = null;
            if (generation == expressionGeneration && isActiveAndEnabled) SelectNeutral();
        }

        private IEnumerator ConfirmNeutral(int generation)
        {
            yield return null;
            yield return null;
            expressionRecovery = null;
            if (generation == expressionGeneration && PlaybackActive() && isActiveAndEnabled &&
                expressionController.ExpressionsList == runtimeExpressionList && expressionController.CurrentExpressionIndex == 0)
                ExpressionRequestVersion++;
        }

        private void BuildExpressionList()
        {
            if (expressionController == null) return;
            originalExpressionList = expressionController.ExpressionsList;
            originalExpressionIndex = expressionController.CurrentExpressionIndex;
            runtimeExpressionList = ScriptableObject.CreateInstance<CubismExpressionList>();
            runtimeExpressionList.hideFlags = HideFlags.DontSave;
            var neutral = Profile.neutralExpression;
            if (neutral == null || neutral.Parameters == null || neutral.Parameters.Length != 0)
            {
                ownedNeutral = ScriptableObject.CreateInstance<CubismExpressionData>();
                ownedNeutral.hideFlags = HideFlags.DontSave;
                ownedNeutral.Type = "Live2D Expression";
                ownedNeutral.Parameters = Array.Empty<CubismExpressionData.SerializableExpressionParameter>();
                neutral = ownedNeutral;
            }
            var values = new List<CubismExpressionData> { neutral };
            if (Profile.expressions != null) foreach (var item in Profile.expressions)
            {
                if (item == null || !Profile.TryGetExpression(item.tag, out var unique) || unique != item ||
                    item.expression == null || item.expression.Parameters == null) continue;
                expressionIndices.Add(item.tag, values.Count);
                values.Add(item.expression);
                values.Add(item.expression);
            }
            runtimeExpressionList.CubismExpressionObjects = values.ToArray();
            expressionController.ExpressionsList = runtimeExpressionList;
            expressionController.CurrentExpressionIndex = 0;
        }

        private bool SelectNeutral()
        {
            if (expressionController == null || runtimeExpressionList == null ||
                expressionController.ExpressionsList != runtimeExpressionList) return false;
            expressionController.CurrentExpressionIndex = 0;
            return true;
        }

        private void Subscribe()
        {
            if (subscribed || motionController == null || Profile == null) return;
            motionController.AnimationEndHandler += OnAnimationEnd;
            subscribed = true;
        }

        private void CancelIdleRecovery()
        {
            if (idleRecovery != null) StopCoroutine(idleRecovery);
            idleRecovery = null;
        }

        private void CancelExpressionRecovery()
        {
            if (expressionRecovery != null) StopCoroutine(expressionRecovery);
            expressionRecovery = null;
        }

        private void ReleaseBinding()
        {
            if (subscribed && motionController != null) motionController.AnimationEndHandler -= OnAnimationEnd;
            subscribed = false;
            if (runtimeExpressionList != null && expressionController != null &&
                expressionController.ExpressionsList == runtimeExpressionList)
            {
                expressionController.ExpressionsList = originalExpressionList;
                expressionController.CurrentExpressionIndex = originalExpressionIndex;
            }
            DestroyOwned(runtimeExpressionList);
            DestroyOwned(ownedNeutral);
            runtimeExpressionList = null;
            ownedNeutral = null;
            originalExpressionList = null;
            expressionIndices.Clear();
            requestedExpressionIndices.Clear();
            RefreshMotionMappings();
            mappingContextKnown = false;
            mappingLayers = Array.Empty<ICubismFadeState>();
            mappingProfile = null;
            mappingBindings = null;
            mappingController = null;
            mappingFadeController = null;
            mappingList = null;
            mappingIds = null;
            mappingFades = null;
            mappingMoc = null;
            mappingCanvas = null;
            layerSourceLists = Array.Empty<CubismFadeMotionList>();
        }

        private static void DestroyOwned(UnityEngine.Object value)
        {
            if (value == null) return;
            if (Application.isPlaying) Destroy(value);
            else DestroyImmediate(value);
        }

        private void OnEnable() { RefreshMotionMappings(); Subscribe(); }
        private void OnDisable()
        {
            StopAndReset();
            if (subscribed && motionController != null) motionController.AnimationEndHandler -= OnAnimationEnd;
            subscribed = false;
        }
        private void OnDestroy()
        {
            StopAndReset();
            ReleaseBinding();
        }

        private void WarnProfile(string category, string tag, string detail)
        {
            var id = Profile == null ? "<legacy>" : Profile.characterId;
            var key = category + ":" + id + ":" + tag;
            if (warnedOnce.Add(key))
                Debug.LogWarning("CubismCharacterPresenter category=" + category + " profile=" + id +
                    " tag=" + tag + " LineKey=" + LineKey + ": " + detail, this);
        }

        public CubismTagTable Tags
        {
            get
            {
                if (!tagsAttempted)
                {
                    // Cache failures as well as successful declaration reads.
                    tagsAttempted = true;
                    var json = Profile == null ? model3Json : Profile.model3Json;
                    if (json == null)
                    {
                        tagError = "no model3.json is wired on this presenter.";
                    }
                    else
                    {
                        CubismTagTable.TryBuild(json.text, out tags, out tagError);
                    }
                }

                return tags;
            }
        }

        public string TagSupportReport
        {
            get
            {
                var table = Tags;
                if (Profile != null)
                {
                    var motionCount = 0;
                    var expressionCount = 0;
                    if (Profile.motions != null) foreach (var item in Profile.motions)
                        if (item != null && CanPlayMotion(item.tag)) motionCount++;
                    if (Profile.expressions != null) foreach (var item in Profile.expressions)
                        if (item != null && CanPlayExpression(item.tag)) expressionCount++;
                    return (table == null ? "Cubism tags unavailable: " + tagError :
                        "Cubism tags declared: " + table.MotionTagCount + " motions, " +
                        table.ExpressionTagCount + " expressions") +
                        "; playable through this presenter: " + motionCount + " motions, " + expressionCount + " expressions.";
                }
                return table == null
                    ? "Cubism tags unavailable: " + tagError
                    : "Cubism tags declared: " + table.MotionTagCount + " motions, " +
                        table.ExpressionTagCount + " expressions; " +
                        "playable through this presenter: 0 " +
                        "(only the clips Day1SceneBuilder serialized are reachable).";
            }
        }

        public bool CanServe(string tag) => IsReady && isActiveAndEnabled && PlaybackActive() &&
            (CanPlayMotion(tag) || CanPlayExpression(tag));

        public void PlayTaggedMotion(string tag, bool loop)
        {
            if (Profile != null) PlayProfileMotion(tag, loop);
            else WarnUnsupportedTag("motion", tag);
        }

        public void PlayTaggedExpression(string tag)
        {
            if (Profile != null) PlayProfileExpression(tag);
            else WarnUnsupportedTag("expression", tag);
        }

        private void WarnUnsupportedTag(string kind, string tag)
        {
            var table = Tags;
            var declared = table != null && (kind == "motion"
                ? table.HasMotion(tag)
                : table.HasExpression(tag));
            var state = declared ? "declared" : "unknown";
            var key = "tag:" + kind + ":" + tag + ":" + state;
            WarnOnce(key, TagSupportReport);
        }

        public bool IsReady => Profile != null
            ? Configured() && CanPlayMotion(Profile.idleTag) && MotionLayersUseCurrentList() && runtimeExpressionList != null &&
                expressionController.ExpressionsList == runtimeExpressionList
            : modelRoot != null &&
            motionController != null &&
            expressionController != null &&
            motionController.enabled &&
            expressionController.enabled &&
            idleClip != null &&
            expressionController.ExpressionsList != null &&
            expressionController.ExpressionsList.CubismExpressionObjects != null &&
            expressionController.ExpressionsList.CubismExpressionObjects.Length > 0;

        public void Show()
        {
            if (modelRoot == null) return;
            modelRoot.SetActive(true);
            if (Profile == null || !Configured()) return;
            Subscribe();
            fadeController.Refresh();
            updateController.Refresh();
            RefreshMotionMappings();
        }

        public void Hide()
        {
            StopAndReset();
            if (modelRoot != null) modelRoot.SetActive(false);
        }

        public void PlayIdle()
        {
            if (Profile != null) PlayTaggedMotion(Profile.idleTag, true);
            else PlayClip(idleClip, true, "idle");
        }

        public void PlayGesture(CharacterGesture gesture)
        {
            if (Profile != null)
            {
                switch (gesture)
                {
                    case CharacterGesture.Listen: PlayTaggedMotion(Profile.listenTag, false); break;
                    case CharacterGesture.Pressure: PlayTaggedMotion(Profile.pressureTag, false); break;
                    case CharacterGesture.Resolve: PlayTaggedMotion(Profile.resolveTag, false); break;
                    default: PlayIdle(); break;
                }
                return;
            }
            AnimationClip clip;
            switch (gesture)
            {
                case CharacterGesture.Listen:
                    clip = listenClip;
                    break;
                case CharacterGesture.Pressure:
                    clip = pressureClip;
                    break;
                case CharacterGesture.Resolve:
                    clip = resolveClip;
                    break;
                default:
                    clip = idleClip;
                    break;
            }

            PlayClip(clip, false, gesture.ToString());
        }

        public void SetExpression(CharacterExpression expression)
        {
            if (Profile != null)
            {
                switch (expression)
                {
                    case CharacterExpression.Concerned: PlayTaggedExpression(Profile.concernedTag); break;
                    case CharacterExpression.Relieved: PlayTaggedExpression(Profile.relievedTag); break;
                    default:
                        CancelExpressionRecovery();
                        expressionGeneration++;
                        if (PlaybackActive() && isActiveAndEnabled && SelectNeutral())
                            expressionRecovery = StartCoroutine(ConfirmNeutral(expressionGeneration));
                        break;
                }
                return;
            }
            if (expressionController == null)
            {
                WarnOnce("expression-controller");
                return;
            }

            if (expressionController.ExpressionsList == null ||
                expressionController.ExpressionsList.CubismExpressionObjects == null)
            {
                WarnOnce("expression-list");
                return;
            }

            int index;
            switch (expression)
            {
                case CharacterExpression.Concerned:
                    index = concernedExpressionIndex;
                    break;
                case CharacterExpression.Relieved:
                    index = relievedExpressionIndex;
                    break;
                default:
                    index = neutralExpressionIndex;
                    break;
            }

            if (index < 0 ||
                index >= expressionController.ExpressionsList.CubismExpressionObjects.Length)
            {
                WarnOnce("expression-index:" + expression);
                return;
            }

            expressionController.CurrentExpressionIndex = index;
        }

        public void SetSpeaking(bool speaking)
        {
            // No voice-driven lip synchronization is implemented here.
        }

        public void StopAndReset()
        {
            CancelIdleRecovery();
            CancelExpressionRecovery();
            motionGeneration++;
            expressionGeneration++;
            hasExpectedMotion = false;
            CurrentMotionTag = null;
            if (LiveFadeStates()) motionController.StopAllAnimation();
            if (Profile != null) SelectNeutral();
            else if (expressionController != null && expressionController.ExpressionsList != null &&
                expressionController.ExpressionsList.CubismExpressionObjects != null && neutralExpressionIndex >= 0 &&
                neutralExpressionIndex < expressionController.ExpressionsList.CubismExpressionObjects.Length)
                expressionController.CurrentExpressionIndex = neutralExpressionIndex;
        }

        private void PlayClip(AnimationClip clip, bool loop, string semanticId)
        {
            if (clip == null || motionController == null)
            {
                WarnOnce(semanticId);
                return;
            }

            motionController.PlayAnimation(
                clip,
                0,
                CubismMotionPriority.PriorityForce,
                loop);
        }

        private void WarnOnce(string semanticId, string detail = null)
        {
            if (warnedOnce.Add(semanticId))
            {
                Debug.LogWarning(
                    "CubismCharacterPresenter missing mapping: " + semanticId +
                    (detail == null ? string.Empty : ": " + detail));
            }
        }
    }
}
