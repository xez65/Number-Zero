using System;
using NeonTeahouse.Save;
using UnityEngine;

namespace NeonTeahouse
{
    public sealed partial class Day1Bootstrap
    {
        private string recoverableJournalCampaignId;
        private bool journalQuitConfirmed;
        private Action reloadSessionOverride;

        private void ReloadSessionScene()
        {
            if (reloadSessionOverride != null) reloadSessionOverride();
            else UnityEngine.SceneManagement.SceneManager.LoadScene(gameObject.scene.name,
                UnityEngine.SceneManagement.LoadSceneMode.Single);
        }

        private void ConfigureJournalDrafts(string saveDirectory)
        {
            if (resumableSaveAvailable) recoverableJournalCampaignId = flow.Snapshot.CampaignId;
            var drafts = new JournalDraftSession(new JsonJournalDraftStore(saveDirectory), EnsureJournalCampaignRecoverable);
            view.BindJournalDraftSession(drafts);
            Application.wantsToQuit += OnJournalQuitRequested;
        }

        private bool EnsureJournalCampaignRecoverable(string campaignId)
        {
            if (string.Equals(campaignId, recoverableJournalCampaignId, StringComparison.Ordinal)) return true;
            if (flow == null || !string.Equals(campaignId, flow.Snapshot.CampaignId, StringComparison.Ordinal)) return false;
            // An explicit first draft save must leave a resumable campaign identity. Ordinary
            // draft writes thereafter never write or advance the story state.
            return TrySave();
        }

        private bool OnJournalQuitRequested()
        {
            if (journalQuitConfirmed || view == null) return true;
            return view.CanLeaveJournalNow(() =>
            {
                journalQuitConfirmed = true;
                Application.Quit();
            });
        }
    }
}
