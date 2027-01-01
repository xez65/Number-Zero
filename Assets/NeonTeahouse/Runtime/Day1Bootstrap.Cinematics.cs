using System;
using NeonTeahouse.Content;
using NeonTeahouse.Flow;
using NeonTeahouse.Save;
using NeonTeahouse.UI;
using UnityEngine;

namespace NeonTeahouse
{
    public sealed partial class Day1Bootstrap
    {
        private CinematicPlayer cinematicPlayer;
        private CinematicCatalog cinematicCatalog;
        private NeonTeahouse.UI.Production.VoiceLipSyncEnvelope voiceLipSync;
        private bool cinematicAdvanceInProgress, cinematicsInitialized;
        public CinematicPlayer Cinematics => cinematicPlayer;
        public NeonTeahouse.UI.Production.VoiceLipSyncEnvelope VoiceLipSync => voiceLipSync;

        public void ConfigureCinematics(CinematicCatalog media)
        {
            if (media == null) throw new ArgumentNullException(nameof(media));
            var playable = media.CreatePlayableCopy(content.narrative, out var errors);
            if (errors.Length > 0) Debug.LogWarning("Ignored invalid optional cinematic bindings: " + string.Join("; ", errors));
            if (cinematicPlayer == null)
            {
                cinematicPlayer = gameObject.AddComponent<CinematicPlayer>();
                cinematicPlayer.Started += (id, hasVideo) => {
                    flow.RecordCinematicStart(id, hasVideo);
                    RecordGalleryUnlock(id);
                    PersistCinematicCheckpoint();
                };
                cinematicPlayer.VideoFinished += (id, skipped, failed) => {
                    flow.RecordCinematicEnd(id, skipped, failed);
                    if (!failed) RecordGalleryUnlock(id);
                    PersistCinematicCheckpoint();
                    Render();
                };
                cinematicPlayer.BoundaryFinished += (cue, skipped) => {
                    if (!flow.CompleteBoundaryCinematic(cue, skipped)) return;
                    if (cue != null)
                    {
                        RecordGalleryUnlock(cue.id);
                        if (cue.boundaryMode == "replace" && cinematicCatalog != null)
                        {
                            var sequence = content.narrative?.Find(cue.sequenceId);
                            if (sequence != null)
                            {
                                var first = Array.FindIndex(sequence.nodes, x => x.id == cue.startNodeId);
                                var last = Array.FindIndex(sequence.nodes, x => x.id == cue.endNodeId);
                                if (first >= 0 && last >= first)
                                {
                                    foreach (var other in cinematicCatalog.cues)
                                    {
                                        if (other == null || !other.id.StartsWith("cg-", StringComparison.Ordinal)) continue;
                                        if (other.sequenceId != cue.sequenceId) continue;
                                        if (!string.IsNullOrEmpty(other.grade) && other.grade != cue.grade) continue;
                                        if (!string.IsNullOrEmpty(other.outcome) && other.outcome != cue.outcome) continue;
                                        var otherFirst = Array.FindIndex(sequence.nodes, x => x.id == other.startNodeId);
                                        var otherLast = Array.FindIndex(sequence.nodes, x => x.id == other.endNodeId);
                                        if (otherFirst >= first && otherLast <= last)
                                            RecordGalleryUnlock(other.id);
                                    }
                                }
                            }
                        }
                    }
                    // Completion and its destination are persisted together, so loading or
                    // skipping cannot replay a day commit or silently choose a prologue option.
                    PersistCinematicCheckpoint();
                    Render();
                    RefreshPresenterGesture(); RefreshPresenterExpression(force: true);
                };
                cinematicPlayer.AdvanceRequested += nodeId => {
                    if (cinematicPlayer.IsPlayingVideo || flow.Snapshot.narrativeCursor?.nodeId != nodeId) return;
                    cinematicAdvanceInProgress = true;
                    try { OnCommandRequested(Day1Command.AdvanceNarrative()); }
                    finally { cinematicAdvanceInProgress = false; }
                };
                cinematicPlayer.SaveRequested += () => TrySave();
                cinematicPlayer.RefreshRequested += Render;
            }
            cinematicPlayer.ResetSession();
            if (cinematicCatalog != null) Destroy(cinematicCatalog);
            cinematicCatalog = playable; cinematicsInitialized = true;
            cinematicPlayer.Configure(view, playable);
            if (voiceLipSync == null)
                voiceLipSync = gameObject.AddComponent<NeonTeahouse.UI.Production.VoiceLipSyncEnvelope>();
            voiceLipSync.Bind(cinematicPlayer.VoiceAudioSource, () => cinematicPlayer != null ? cinematicPlayer.ActiveVoiceSpeakerId : null);
            if (characterStage != null) characterStage.SetVoiceLipSync(voiceLipSync);
            view.ConfigureVoiceLipSync(voiceLipSync);
            view.ConfigureReadingMedia(playable, () => cinematicPlayer != null && cinematicPlayer.IsPlayingVoice);
            cinematicPlayer.BindAudioDirector(audioDirector);
            RefreshCinematicPresentation();
        }

        private void PersistCinematicCheckpoint()
        {
            if (Day1SavePolicy.ShouldAutoPersist(flow.Snapshot.Settings)) TrySave();
            else view.SetSaveState(Day1SaveState.AutoSaveOff);
        }

        private void RefreshCinematicPresentation()
        {
            if (!cinematicsInitialized)
            {
                cinematicsInitialized = true;
                var media = view.ImportedPageArt?.cinematics;
                if (media != null)
                {
                    ConfigureCinematics(media);
                }
            }
            if (cinematicCatalog != null) cinematicPlayer?.Sync(content, flow.Snapshot);
        }
    }
}
