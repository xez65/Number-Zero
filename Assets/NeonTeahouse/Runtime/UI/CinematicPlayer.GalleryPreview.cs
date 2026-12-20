using System;
using NeonTeahouse.Content;
using NeonTeahouse.Flow;
using UnityEngine;
using UnityEngine.UI;

namespace NeonTeahouse.UI
{
    public sealed partial class CinematicPlayer
    {
        private bool galleryPreviewActive;
        private Action galleryPreviewClosed;
        private string savedSkipButtonLabel;

        public bool IsGalleryPreview => galleryPreviewActive;

        /// <summary>
        /// Plays a single unlocked CG or cutscene in strict read-only preview mode from the Gallery.
        /// Never fires gameplay Started/VideoFinished/BoundaryFinished/Advance/Save events or mutates saves.
        /// </summary>
        public bool StartGalleryPreview(CinematicCue cue, Day1Snapshot state, Action onClosed = null)
        {
            if (cue == null || host == null) return false;
            if (root == null) Build();

            var sprite = state != null ? cue.ResolveIllustration(state) : cue.illustration;
            if (cue.video == null && sprite == null) return false;

            ResetVisuals();
            galleryPreviewActive = true;
            galleryPreviewClosed = onClosed;
            active = cue;
            activeKey = "gallery:" + cue.id;
            resolvedIllustration = sprite;
            voiceNode = null;

            if (saveButton != null) saveButton.gameObject.SetActive(false);
            if (skip != null)
            {
                var skipLabel = skip.GetComponentInChildren<Text>(true);
                if (skipLabel != null)
                {
                    if (string.IsNullOrEmpty(savedSkipButtonLabel)) savedSkipButtonLabel = skipLabel.text;
                    skipLabel.text = "返回画廊";
                }
            }

            SetPresentationLayer(false);
            SetVisible(true);

            if (cue.video != null)
            {
                heading.text = string.IsNullOrWhiteSpace(cue.title) ? cue.id : cue.title;
                illustration.sprite = resolvedIllustration;
                illustration.enabled = false;
                dialogue.SetActive(false);
                next.gameObject.SetActive(false);
                skip.gameObject.SetActive(true);
                pause.gameObject.SetActive(true);
                StartVideo(cue.video);
                movieAudio.volume = productionAudio != null ? 1f : (state != null && state.Settings != null ? state.Settings.volume : 1f);
            }
            else
            {
                var context = string.IsNullOrWhiteSpace(cue.presentationContext) ? cue.title : cue.presentationContext + " / " + cue.title;
                heading.text = string.IsNullOrWhiteSpace(context) ? cue.id : context;
                illustration.sprite = resolvedIllustration;
                illustration.enabled = true;
                dialogue.SetActive(false);
                skip.gameObject.SetActive(false);
                pause.gameObject.SetActive(false);
                next.gameObject.SetActive(true);
                var nextLabel = next.GetComponentInChildren<Text>(true);
                if (nextLabel != null) nextLabel.text = "返回画廊";
                ApplyControlsPresentationMode(false);
                SetTitleAlpha(1f);
                SetVideoControlsAlpha(1f, true);
                next.Select();
            }

            return true;
        }

        public void StopGalleryPreview()
        {
            if (!galleryPreviewActive) return;
            var callback = galleryPreviewClosed;
            galleryPreviewActive = false;
            galleryPreviewClosed = null;

            RestoreGalleryPreviewButtons();
            ResetVisuals();
            active = null;
            activeKey = null;
            resolvedIllustration = null;
            SetVisible(false);

            callback?.Invoke();
        }

        private void RestoreGalleryPreviewButtons()
        {
            if (saveButton != null) saveButton.gameObject.SetActive(true);
            if (skip != null && !string.IsNullOrEmpty(savedSkipButtonLabel))
            {
                var skipLabel = skip.GetComponentInChildren<Text>(true);
                if (skipLabel != null) skipLabel.text = savedSkipButtonLabel;
            }
            savedSkipButtonLabel = null;
        }
    }
}
