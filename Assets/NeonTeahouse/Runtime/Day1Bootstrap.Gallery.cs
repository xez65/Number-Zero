using System;
using System.IO;
using NeonTeahouse.Content;
using NeonTeahouse.Save;
using UnityEngine;

namespace NeonTeahouse
{
    public sealed partial class Day1Bootstrap
    {
        private GalleryUnlockStore galleryUnlockStore;
        private bool galleryEventsBound;

        public GalleryUnlockStore GalleryStore => galleryUnlockStore;

        private void InitializeGalleryStore(string saveDirectory)
        {
            if (string.IsNullOrWhiteSpace(saveDirectory))
                saveDirectory = Day1SaveSlots.ResolveDirectory(Application.persistentDataPath, Environment.GetCommandLineArgs());
            Directory.CreateDirectory(saveDirectory);
            galleryUnlockStore = new GalleryUnlockStore(saveDirectory);
            if (flow != null)
                galleryUnlockStore.RecordFromSnapshot(flow.Snapshot);
            BindGalleryViewEvents();
        }

        private void BindGalleryViewEvents()
        {
            if (galleryEventsBound || view == null) return;
            view.GalleryOpenRequested += OnGalleryOpenRequested;
            view.GalleryPreviewRequested += OnGalleryPreviewRequested;
            galleryEventsBound = true;
        }

        private void UnbindGalleryViewEvents()
        {
            if (!galleryEventsBound || view == null) return;
            view.GalleryOpenRequested -= OnGalleryOpenRequested;
            view.GalleryPreviewRequested -= OnGalleryPreviewRequested;
            galleryEventsBound = false;
        }

        private void RecordGalleryUnlock(string cueId)
        {
            if (galleryUnlockStore == null)
                InitializeGalleryStore(null);
            galleryUnlockStore.RecordOne(cueId);
        }

        private void OnGalleryOpenRequested()
        {
            if (view == null) return;
            EnsureCinematicsReadyForGallery();
            if (galleryUnlockStore == null)
                InitializeGalleryStore(null);
            var snapshot = flow != null ? flow.Snapshot : null;
            var unlocked = galleryUnlockStore.MergeWith(snapshot);
            view.OpenFormalGallery(cinematicCatalog, unlocked, snapshot);
        }

        private void OnGalleryPreviewRequested(CinematicCue cue)
        {
            if (cue == null || view == null) return;
            EnsureCinematicsReadyForGallery();
            if (cinematicPlayer == null) return;
            if (galleryUnlockStore == null)
                InitializeGalleryStore(null);
            var snapshot = flow != null ? flow.Snapshot : null;
            var unlocked = galleryUnlockStore.MergeWith(snapshot);
            if (!unlocked.Contains(cue.id)) return;
            cinematicPlayer.StartGalleryPreview(cue, snapshot, () =>
            {
                if (view != null) view.RestoreGalleryFocus();
            });
        }

        private void EnsureCinematicsReadyForGallery()
        {
            if (cinematicCatalog != null && cinematicPlayer != null) return;
            var media = view != null && view.ImportedPageArt != null ? view.ImportedPageArt.cinematics : null;
            if (media != null && content != null)
                ConfigureCinematics(media);
        }
    }
}
