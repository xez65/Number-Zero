#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using Live2D.Cubism.Core;
using Live2D.Cubism.Framework.Motion;
using Live2D.Cubism.Framework.MotionFade;
using NeonTeahouse.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace NeonTeahouse.Tests
{
    public sealed class CharacterMotionLifecycleTests
    {
        private const string ProfilePath = "Assets/NeonTeahouse/Characters/taki/CharacterModelProfile.asset";
        private const float MinimumMotionSeconds = 2f;
        private const float MaximumMotionSeconds = 12f;
        private const float TimeTolerance = 0.002f;
        private readonly List<GameObject> roots = new List<GameObject>();
        private readonly List<CharacterModelProfile> profiles = new List<CharacterModelProfile>();
        private readonly List<MotionObservation> observations = new List<MotionObservation>();
        private GameObject host;
        private GameObject root;
        private CharacterModelProfile profile;
        private CubismCharacterPresenter presenter;
        private CubismMotionController controller;
        private CharacterMotionBinding gesture;
        private CharacterMotionBinding idle;
        private MotionObservation observation;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            roots.Clear();
            profiles.Clear();
            observations.Clear();
            host = null;
            presenter = null;
            // Use the runner's clock unchanged; reject a paused or extreme-speed environment.
            Assert.That(Time.timeScale, Is.InRange(0.5f, 2f),
                "These natural-frame tests require timeScale between 0.5 and 2; they never change it.");
            var imported = AssetDatabase.LoadAssetAtPath<CharacterModelProfile>(ProfilePath);
            Assert.That(imported, Is.Not.Null, "The formal imported taki profile is required.");
            Assert.That(imported.characterId, Is.EqualTo("taki"));
            Assert.That(imported.modelPrefab, Is.Not.Null);
            profile = CloneProfile(imported);
            root = InstantiateRoot(profile);
            controller = root.GetComponentInChildren<CubismMotionController>(true);
            yield return WaitForModel(root);
            host = new GameObject("Owned motion lifecycle presenter");
            presenter = host.AddComponent<CubismCharacterPresenter>();
            presenter.Bind(profile, root);
            presenter.Show();
            Assert.That(presenter.IsReady, Is.True);
            Assert.That(profile.TryGetMotion(profile.idleTag, out idle), Is.True);
            Assert.That(presenter.CanServe(profile.idleTag), Is.True);
            Assert.That(controller.GetFadeStates()[0].GetPlayingMotions(), Is.Empty,
                "A cold owned prefab must not contain an unrelated playback.");
            gesture = SelectShortMappedGesture();
            // Bind subscribed the presenter first. Our end observer sees its public state
            // after the presenter handled the real SDK event, before next-frame recovery.
            observation = Observe(controller);
            Assert.That(presenter.MotionRequestVersion, Is.Zero);
            TestContext.Progress.WriteLine("Natural motion fixture: tag=" + gesture.tag +
                ", MotionLength=" + gesture.fade.MotionLength + " seconds, FadeOutTime=" +
                gesture.fade.FadeOutTime + " seconds, timeScale=" + Time.timeScale);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            foreach (var item in observations) item.Dispose();
            observations.Clear();
            if (host != null) Object.Destroy(host);
            yield return null; // Release the presenter binding before destroying SDK owners.
            foreach (var item in roots) if (item != null) Object.Destroy(item);
            foreach (var item in profiles) if (item != null) Object.Destroy(item);
            roots.Clear();
            profiles.Clear();
            yield return null;
        }

        [UnityTest]
        public IEnumerator NaturalNonIdleCompletionReturnsConfiguredIdleOnASubsequentFrame()
        {
            var request = Request(observation, gesture, false);
            yield return WaitForOwnCompletion(request, observation);
            var ended = observation.FindCompletion(request);
            AssertNaturalCompletion(request, ended);
            yield return WaitForConfiguredIdle(request, ended, observation);
        }

        [UnityTest]
        public IEnumerator QuickSameClipReplayRejectsOldCompletionUntilItsOwnNaturalEnd()
        {
            var first = Request(observation, gesture, false);
            // Same-frame replay cannot distinguish two StartTime values. Advance naturally,
            // but replay within the first quarter of the imported motion's actual duration.
            var replayDeadline = Time.realtimeSinceStartup + 3f;
            while (Time.time - first.Record.StartTime < 0.1f)
            {
                AssertAlive(first, observation);
                Assert.That(Time.realtimeSinceStartup, Is.LessThan(replayDeadline),
                    "Natural game time did not advance to the quick replay boundary.");
                yield return null;
            }
            Assert.That(Time.time - first.Record.StartTime,
                Is.LessThan(gesture.fade.MotionLength * 0.25f),
                "Frame timing must leave room to observe the old end separately from the new end.");
            var replay = Request(observation, gesture, false);
            Assert.That(replay.Record.InstanceId, Is.EqualTo(first.Record.InstanceId),
                "This must exercise the same SDK clip/event identifier, not two different motions.");
            Assert.That(replay.Record.Motion, Is.SameAs(first.Record.Motion));
            Assert.That(replay.Record.StartTime, Is.GreaterThan(first.Record.StartTime));
            Assert.That(replay.Record.EndTime, Is.GreaterThan(first.Record.EndTime));
            var interrupted = FindRecord(Snapshot(controller), first);
            Assert.That(interrupted.IsAnimationEndEventInvoked, Is.False);
            Assert.That(interrupted.EndTime, Is.LessThan(first.Record.EndTime),
                "Observe the SDK's actual shortened old record after replay, rather than predicting its fade end.");
            Assert.That(replay.Record.EndTime - interrupted.EndTime, Is.GreaterThan(0.75f),
                "The two real end times must be sufficiently separated to test stale completion.");

            var deadline = Deadline(first);
            while (observation.FindCompletion(first) == null)
            {
                observation.AssertNoCallbackFailure();
                AssertAlive(replay, observation);
                Assert.That(Time.realtimeSinceStartup, Is.LessThan(deadline),
                    "The interrupted old playback must emit a real SDK completion event.");
                yield return null;
            }
            var oldEnd = observation.FindCompletion(first);
            var oldRecord = FindRecord(oldEnd.Records, first);
            Assert.That(oldEnd.InstanceId, Is.EqualTo(first.Record.InstanceId.Value));
            Assert.That(oldRecord.EndTime, Is.EqualTo(interrupted.EndTime).Within(TimeTolerance));
            Assert.That(oldEnd.GameTime, Is.GreaterThan(oldRecord.EndTime));
            Assert.That(oldEnd.GameTime, Is.LessThan(replay.Record.EndTime),
                "A stalled frame that crosses both ends cannot prove rejection of the earlier completion.");
            Assert.That(FindRecord(oldEnd.Records, replay).IsAnimationEndEventInvoked, Is.False);
            Assert.That(oldEnd.Version, Is.EqualTo(replay.Version));
            Assert.That(oldEnd.Tag, Is.EqualTo(gesture.tag));
            Assert.That(oldEnd.BeginCount, Is.EqualTo(replay.BeginOrdinal));
            Assert.That(observation.FindCompletion(replay), Is.Null);

            // AssertAlive runs on every natural frame until the replay's own public end.
            // A recovery incorrectly queued by the old event therefore cannot pass silently.
            yield return WaitForOwnCompletion(replay, observation);
            var ownEnd = observation.FindCompletion(replay);
            AssertNaturalCompletion(replay, ownEnd);
            Assert.That(ownEnd.Frame, Is.GreaterThan(oldEnd.Frame));
            yield return WaitForConfiguredIdle(replay, ownEnd, observation);
        }

        [UnityTest]
        public IEnumerator HideAndShowWhileIdleRecoveryIsPendingPreservesTheNewRequest()
        {
            var first = Request(observation, gesture, false);
            var originalLayer = controller.GetFadeStates()[0];
            EndObservation boundary = null;
            MotionRequest replacement = null;
            observation.AfterEnd = ended =>
            {
                if (boundary != null || !ended.ContainsCompletion(first)) return;
                AssertNaturalCompletion(first, ended);
                boundary = ended;
                presenter.Hide();
                Assert.That(root.activeInHierarchy, Is.False);
                Assert.That(presenter.CurrentMotionTag, Is.Null);
                presenter.Show(); // Deliberately no intervening frame.
                Assert.That(root.activeInHierarchy, Is.True);
                Assert.That(controller.GetFadeStates()[0], Is.Not.SameAs(originalLayer),
                    "Hide/Show must exercise the SDK's newly initialized public layer.");
                replacement = Request(observation, gesture, false);
            };
            yield return WaitForBoundary(first, observation, () => replacement != null);
            observation.AfterEnd = null;
            Assert.That(boundary, Is.Not.Null);
            Assert.That(replacement.Record.StartTime, Is.EqualTo(boundary.GameTime).Within(TimeTolerance));
            Assert.That(replacement.Version, Is.EqualTo(first.Version + 1));
            yield return WaitForOwnCompletion(replacement, observation);
            var ownEnd = observation.FindCompletion(replacement);
            AssertNaturalCompletion(replacement, ownEnd);
            Assert.That(ownEnd.Frame, Is.GreaterThan(boundary.Frame));
            yield return WaitForConfiguredIdle(replacement, ownEnd, observation);
        }

        [UnityTest]
        public IEnumerator RebindWhileIdleRecoveryIsPendingCannotMutateTheNewModelOrRequest()
        {
            var nextProfile = CloneProfile(profile);
            var nextRoot = InstantiateRoot(nextProfile);
            var nextController = nextRoot.GetComponentInChildren<CubismMotionController>(true);
            yield return WaitForModel(nextRoot); // Initialize the other real model naturally before the boundary.
            Assert.That(nextRoot.GetComponentInChildren<CubismModel>(true),
                Is.Not.SameAs(root.GetComponentInChildren<CubismModel>(true)));
            var first = Request(observation, gesture, false);
            EndObservation boundary = null;
            MotionRequest replacement = null;
            MotionObservation nextObservation = null;
            observation.AfterEnd = ended =>
            {
                if (boundary != null || !ended.ContainsCompletion(first)) return;
                AssertNaturalCompletion(first, ended);
                boundary = ended;
                presenter.Bind(nextProfile, nextRoot);
                presenter.Show();
                nextObservation = Observe(nextController); // Again subscribe after the presenter's Bind.
                replacement = Request(nextObservation, gesture, false);
            };
            yield return WaitForBoundary(first, observation, () => replacement != null);
            observation.AfterEnd = null;
            Assert.That(boundary, Is.Not.Null);
            Assert.That(replacement.Record.StartTime, Is.EqualTo(boundary.GameTime).Within(TimeTolerance));
            Assert.That(replacement.Version, Is.EqualTo(first.Version + 1));
            Action assertBindings = () =>
            {
                Assert.That(presenter.Profile, Is.SameAs(nextProfile));
                Assert.That(nextRoot.activeInHierarchy, Is.True);
                Assert.That(nextController.GetFadeStates()[0], Is.Not.SameAs(controller.GetFadeStates()[0]));
                Assert.That(Snapshot(controller), Is.Empty,
                    "The outgoing model must remain stopped after its pending recovery was cancelled.");
                Assert.That(observation.Begins.Count, Is.EqualTo(first.BeginOrdinal),
                    "No old-binding recovery may start another motion on the outgoing model.");
            };
            assertBindings();
            yield return WaitForOwnCompletion(replacement, nextObservation, assertBindings);
            var ownEnd = nextObservation.FindCompletion(replacement);
            AssertNaturalCompletion(replacement, ownEnd);
            Assert.That(ownEnd.Frame, Is.GreaterThan(boundary.Frame));
            yield return WaitForConfiguredIdle(replacement, ownEnd, nextObservation, assertBindings);
        }

        private CharacterModelProfile CloneProfile(CharacterModelProfile source)
        {
            var owned = Object.Instantiate(source);
            owned.hideFlags = HideFlags.DontSave;
            profiles.Add(owned);
            return owned;
        }

        private GameObject InstantiateRoot(CharacterModelProfile owner)
        {
            var owned = Object.Instantiate(owner.modelPrefab);
            roots.Add(owned);
            owned.SetActive(true);
            var model = owned.GetComponentInChildren<CubismModel>(true);
            Assert.That(model, Is.Not.Null);
            Assert.That(model.Moc, Is.SameAs(owner.modelPrefab.GetComponentInChildren<CubismModel>(true).Moc),
                "Use the actual imported model, not a stub or replacement moc.");
            return owned;
        }

        private static IEnumerator WaitForModel(GameObject owned)
        {
            var model = owned.GetComponentInChildren<CubismModel>(true);
            var motion = owned.GetComponentInChildren<CubismMotionController>(true);
            Assert.That(motion, Is.Not.Null);
            var deadline = Time.realtimeSinceStartup + 3f;
            do
            {
                yield return null;
                var states = motion.GetFadeStates();
                if (model.IsRevived && motion.isActiveAndEnabled && states != null && states.Length > 0 &&
                    states[0] is CubismMotionLayer layer && layer.PlayableOutput.IsValid() &&
                    layer.GetPlayingMotions() != null) yield break;
            } while (Time.realtimeSinceStartup < deadline);
            Assert.Fail("The owned imported Cubism model and public playable layer did not initialize within 3 seconds.");
        }

        private CharacterMotionBinding SelectShortMappedGesture()
        {
            CharacterMotionBinding selected = null;
            foreach (var candidate in profile.motions)
            {
                if (candidate == null || candidate.tag == profile.idleTag ||
                    !presenter.CanServe(candidate.tag) || !presenter.CanPlayMotion(candidate.tag)) continue;
                var length = candidate.fade.MotionLength;
                var fadeOut = candidate.fade.FadeOutTime;
                if (!Finite(length) || !Finite(fadeOut) || length < MinimumMotionSeconds ||
                    length > MaximumMotionSeconds || fadeOut < 0f || fadeOut > length - 1f) continue;
                if (selected == null || length < selected.fade.MotionLength) selected = candidate;
            }
            Assert.That(selected, Is.Not.Null,
                "The formal profile needs a mapped non-idle motion lasting 2–12 seconds with a finite " +
                "nonnegative fade-out at least 1 second shorter than its length; no synthetic clip is substituted.");
            return selected;
        }

        private MotionObservation Observe(CubismMotionController owner)
        {
            var value = new MotionObservation(owner, presenter, host.AddComponent<MotionLifecycleBoundary>());
            observations.Add(value);
            return value;
        }

        private MotionRequest Request(MotionObservation trace, CharacterMotionBinding binding, bool loop)
        {
            Assert.That(presenter.CanServe(binding.tag), Is.True);
            var beforeVersion = presenter.MotionRequestVersion;
            var beforeBegin = trace.Begins.Count;
            var realtime = Time.realtimeSinceStartup;
            presenter.PlayTaggedMotion(binding.tag, loop);
            Assert.That(presenter.MotionRequestVersion, Is.EqualTo(beforeVersion + 1));
            Assert.That(presenter.CurrentMotionTag, Is.EqualTo(binding.tag));
            Assert.That(trace.Begins.Count, Is.EqualTo(beforeBegin + 1),
                "A request version alone does not prove a real public SDK start event.");
            var records = Snapshot(trace.Controller);
            Assert.That(records, Is.Not.Empty);
            var accepted = records[records.Length - 1];
            var begin = trace.Begins[beforeBegin];
            Assert.That(accepted.Motion, Is.SameAs(binding.fade));
            Assert.That(accepted.InstanceId.HasValue, Is.True);
            Assert.That(accepted.InstanceId, Is.EqualTo(ClipEventId(binding.clip)));
            Assert.That(begin.InstanceId, Is.EqualTo(accepted.InstanceId.Value));
            Assert.That(begin.Frame, Is.EqualTo(Time.frameCount));
            Assert.That(accepted.StartTime, Is.EqualTo(begin.GameTime).Within(TimeTolerance));
            Assert.That(accepted.FadeInStartTime, Is.EqualTo(begin.GameTime).Within(TimeTolerance));
            Assert.That(accepted.EndTime - accepted.StartTime,
                Is.EqualTo(binding.fade.MotionLength).Within(TimeTolerance));
            Assert.That(accepted.Speed, Is.EqualTo(1f));
            Assert.That(accepted.IsLooping, Is.EqualTo(loop));
            Assert.That(accepted.IsAnimationEndEventInvoked, Is.False);
            return new MotionRequest {
                Tag = binding.tag, Record = accepted, Version = presenter.MotionRequestVersion,
                BeginOrdinal = trace.Begins.Count, RealtimeStart = realtime
            };
        }

        private void AssertAlive(MotionRequest request, MotionObservation trace)
        {
            trace.AssertNoCallbackFailure();
            Assert.That(presenter.MotionRequestVersion, Is.EqualTo(request.Version),
                "Pending recovery must not accept idle before this request's own completion.");
            Assert.That(presenter.CurrentMotionTag, Is.EqualTo(request.Tag));
            Assert.That(trace.Begins.Count, Is.EqualTo(request.BeginOrdinal));
            var records = Snapshot(trace.Controller);
            Assert.That(records, Is.Not.Empty);
            var latest = records[records.Length - 1];
            Assert.That(SamePlayback(latest, request.Record), Is.True,
                "The latest real SDK playback must still belong to the new request.");
            Assert.That(latest.EndTime, Is.EqualTo(request.Record.EndTime).Within(TimeTolerance));
            Assert.That(latest.IsLooping, Is.False);
            Assert.That(latest.IsAnimationEndEventInvoked, Is.False);
        }

        private IEnumerator WaitForOwnCompletion(MotionRequest request, MotionObservation trace, Action invariant = null)
        {
            var deadline = Deadline(request);
            while (trace.FindCompletion(request) == null)
            {
                AssertAlive(request, trace);
                invariant?.Invoke();
                Assert.That(Time.realtimeSinceStartup, Is.LessThan(deadline),
                    "The accepted motion did not naturally complete within its MotionLength-derived deadline.");
                yield return null;
            }
            trace.AssertNoCallbackFailure();
            invariant?.Invoke();
        }

        private IEnumerator WaitForBoundary(MotionRequest request, MotionObservation trace, Func<bool> changed)
        {
            var deadline = Deadline(request);
            while (!changed())
            {
                trace.AssertNoCallbackFailure();
                var completed = trace.FindCompletion(request);
                if (completed == null) AssertAlive(request, trace);
                else
                {
                    AssertNaturalCompletion(request, completed);
                    Assert.That(presenter.MotionRequestVersion, Is.EqualTo(request.Version));
                    Assert.That(Time.frameCount, Is.EqualTo(completed.Frame),
                        "The lifecycle change must occur in the completion frame before idle recovery.");
                }
                Assert.That(Time.realtimeSinceStartup, Is.LessThan(deadline),
                    "The real completion callback did not reach the pending-recovery boundary.");
                yield return null;
            }
            trace.AssertNoCallbackFailure();
        }

        private static void AssertNaturalCompletion(MotionRequest request, EndObservation ended)
        {
            Assert.That(ended, Is.Not.Null, "Require an observed public end event for this specific accepted playback.");
            var record = FindRecord(ended.Records, request);
            Assert.That(ended.InstanceId, Is.EqualTo(request.Record.InstanceId.Value));
            Assert.That(record.IsAnimationEndEventInvoked, Is.True);
            Assert.That(record.IsLooping, Is.False);
            Assert.That(record.StartTime, Is.EqualTo(request.Record.StartTime));
            Assert.That(record.EndTime, Is.EqualTo(request.Record.EndTime).Within(TimeTolerance),
                "This request must complete at its original natural end, without interruption or synthetic completion.");
            Assert.That(ended.GameTime, Is.GreaterThan(record.EndTime));
            Assert.That(ended.Version, Is.EqualTo(request.Version),
                "Idle must not be accepted synchronously inside the natural SDK end callback.");
            Assert.That(ended.Tag, Is.EqualTo(request.Tag));
            Assert.That(ended.BeginCount, Is.EqualTo(request.BeginOrdinal));
        }

        private IEnumerator WaitForConfiguredIdle(MotionRequest request, EndObservation ended,
            MotionObservation trace, Action invariant = null)
        {
            var deadline = Time.realtimeSinceStartup + 3f;
            while (presenter.MotionRequestVersion == request.Version)
            {
                trace.AssertNoCallbackFailure();
                invariant?.Invoke();
                Assert.That(Time.realtimeSinceStartup, Is.LessThan(deadline),
                    "Configured idle did not recover within 3 seconds after natural completion.");
                yield return null;
            }
            Assert.That(presenter.MotionRequestVersion, Is.EqualTo(request.Version + 1));
            Assert.That(presenter.CurrentMotionTag, Is.EqualTo(presenter.Profile.idleTag));
            Assert.That(presenter.Profile.TryGetMotion(presenter.Profile.idleTag, out var configuredIdle), Is.True);
            Assert.That(configuredIdle.fade, Is.SameAs(idle.fade));
            Assert.That(trace.Begins.Count, Is.EqualTo(request.BeginOrdinal + 1));
            var begin = trace.Begins[request.BeginOrdinal];
            Assert.That(begin.Frame, Is.GreaterThan(ended.Frame),
                "Recovery must start on a subsequent frame, never in the SDK's end-event iteration.");
            var records = Snapshot(trace.Controller);
            Assert.That(records, Is.Not.Empty);
            var acceptedIdle = records[records.Length - 1];
            Assert.That(acceptedIdle.Motion, Is.SameAs(configuredIdle.fade));
            Assert.That(acceptedIdle.InstanceId, Is.EqualTo(ClipEventId(configuredIdle.clip)));
            Assert.That(begin.InstanceId, Is.EqualTo(acceptedIdle.InstanceId.Value));
            Assert.That(acceptedIdle.StartTime, Is.EqualTo(begin.GameTime).Within(TimeTolerance));
            Assert.That(acceptedIdle.IsLooping, Is.True);
            Assert.That(acceptedIdle.IsAnimationEndEventInvoked, Is.False);
            for (var frame = 0; frame < 4; frame++)
            {
                yield return null;
                trace.AssertNoCallbackFailure();
                invariant?.Invoke();
                Assert.That(presenter.MotionRequestVersion, Is.EqualTo(request.Version + 1));
                Assert.That(trace.Begins.Count, Is.EqualTo(request.BeginOrdinal + 1));
                Assert.That(presenter.CurrentMotionTag, Is.EqualTo(presenter.Profile.idleTag));
                var live = Snapshot(trace.Controller);
                Assert.That(live, Is.Not.Empty);
                Assert.That(SamePlayback(live[live.Length - 1], acceptedIdle), Is.True);
                Assert.That(live[live.Length - 1].IsLooping, Is.True);
                Assert.That(live[live.Length - 1].IsAnimationEndEventInvoked, Is.False);
            }
        }

        private static float Deadline(MotionRequest request)
        {
            // At the declared length/timeScale bounds, this is 5–30 real seconds.
            // A realtime bound also terminates if the runner subsequently pauses game time.
            return request.RealtimeStart + Mathf.Clamp(request.Record.Motion.MotionLength / Time.timeScale + 3f, 5f, 30f);
        }

        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);

        private static int ClipEventId(AnimationClip clip)
        {
            int? result = null;
            foreach (var entry in clip.events)
                if (entry.functionName == "InstanceId") result = entry.intParameter;
            Assert.That(result.HasValue, Is.True, "Require the imported clip's public SDK InstanceId event.");
            return result.Value;
        }

        private static CubismFadePlayingMotion[] Snapshot(CubismMotionController owner)
        {
            return owner.GetFadeStates()[0].GetPlayingMotions().ToArray();
        }

        private static bool SamePlayback(CubismFadePlayingMotion left, CubismFadePlayingMotion right)
        {
            // FadeInStartTime remains stable when replay shortens an old record's EndTime.
            // The key is observed public start data; it is not the presenter's private completion predicate.
            return left.Motion == right.Motion && left.InstanceId == right.InstanceId &&
                left.FadeInStartTime == right.FadeInStartTime;
        }

        private static CubismFadePlayingMotion FindRecord(CubismFadePlayingMotion[] values, MotionRequest request)
        {
            foreach (var value in values) if (SamePlayback(value, request.Record)) return value;
            Assert.Fail("The public motion snapshot does not contain the playback observed at request acceptance.");
            return default(CubismFadePlayingMotion);
        }

        private sealed class MotionRequest
        {
            public string Tag;
            public CubismFadePlayingMotion Record;
            public int Version;
            public int BeginOrdinal;
            public float RealtimeStart;
        }

        private sealed class BeginObservation
        {
            public int InstanceId;
            public int Frame;
            public float GameTime;
        }

        private sealed class EndObservation
        {
            public int InstanceId;
            public int Frame;
            public float GameTime;
            public int Version;
            public string Tag;
            public int BeginCount;
            public CubismFadePlayingMotion[] Records;

            public bool ContainsCompletion(MotionRequest request)
            {
                if (InstanceId != request.Record.InstanceId) return false;
                foreach (var record in Records)
                    if (SamePlayback(record, request.Record) && record.IsAnimationEndEventInvoked) return true;
                return false;
            }
        }

        private sealed class MotionObservation : IDisposable
        {
            public readonly CubismMotionController Controller;
            public readonly List<BeginObservation> Begins = new List<BeginObservation>();
            private readonly List<EndObservation> ends = new List<EndObservation>();
            private readonly CubismCharacterPresenter owner;
            private readonly MotionLifecycleBoundary boundary;
            private Exception callbackFailure;
            public Action<EndObservation> AfterEnd;

            public MotionObservation(CubismMotionController controller, CubismCharacterPresenter presenter,
                MotionLifecycleBoundary callbackBoundary)
            {
                Controller = controller;
                owner = presenter;
                boundary = callbackBoundary;
                Controller.AnimationBeginHandler += OnBegin;
                Controller.AnimationEndHandler += OnEnd;
            }

            private void OnBegin(int instanceId)
            {
                // SDK begin is emitted before it appends the new record and before the
                // presenter acknowledges acceptance. Correlate it after the public request returns.
                Begins.Add(new BeginObservation {
                    InstanceId = instanceId, Frame = Time.frameCount, GameTime = Time.time
                });
            }

            private void OnEnd(int instanceId)
            {
                try
                {
                    var ended = new EndObservation {
                        InstanceId = instanceId, Frame = Time.frameCount, GameTime = Time.time,
                        Version = owner.MotionRequestVersion, Tag = owner.CurrentMotionTag,
                        BeginCount = Begins.Count, Records = Snapshot(Controller)
                    };
                    ends.Add(ended);
                    if (AfterEnd != null)
                    {
                        // Finish SDK iteration before changing models, but stay ahead of next-frame recovery.
                        boundary.Pending = () =>
                        {
                            try
                            {
                                Assert.That(Time.frameCount, Is.EqualTo(ended.Frame));
                                AfterEnd?.Invoke(ended);
                            }
                            catch (Exception error) { callbackFailure = error; }
                        };
                    }
                }
                catch (Exception error)
                {
                    // Surface callback assertions from the test coroutine, not as unhandled Unity Update exceptions.
                    callbackFailure = error;
                }
            }

            public EndObservation FindCompletion(MotionRequest request)
            {
                foreach (var ended in ends) if (ended.ContainsCompletion(request)) return ended;
                return null;
            }

            public void AssertNoCallbackFailure()
            {
                Assert.That(callbackFailure, Is.Null,
                    "An assertion failed at the natural public SDK callback boundary: " + callbackFailure);
            }

            public void Dispose()
            {
                AfterEnd = null;
                if (boundary != null) boundary.Pending = null;
                if (Controller == null) return;
                Controller.AnimationBeginHandler -= OnBegin;
                Controller.AnimationEndHandler -= OnEnd;
            }
        }
    }

    [DefaultExecutionOrder(32000)]
    public sealed class MotionLifecycleBoundary : MonoBehaviour
    {
        public Action Pending;

        private void LateUpdate()
        {
            var action = Pending;
            Pending = null;
            action?.Invoke();
        }
    }
}
#endif
