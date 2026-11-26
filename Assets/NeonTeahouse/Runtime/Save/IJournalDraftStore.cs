using System;
using NeonTeahouse.Flow;

namespace NeonTeahouse.Save
{
    public sealed class JournalDraftKey
    {
        public JournalDraftKey(string slot, string campaignId, int day)
        {
            if (!Day1JournalState.IsCampaignId(slot)) throw new ArgumentException("Invalid logical save slot.", nameof(slot));
            if (!Day1JournalState.IsCampaignId(campaignId)) throw new ArgumentException("Invalid campaign identity.", nameof(campaignId));
            if (day < 1 || day > 4) throw new ArgumentOutOfRangeException(nameof(day));
            Slot = slot; CampaignId = campaignId; Day = day;
        }
        public string Slot { get; }
        public string CampaignId { get; }
        public int Day { get; }
        public string CacheKey => Slot + "/" + CampaignId + "/" + Day;
    }

    [Serializable]
    public sealed class JournalDraftRecord
    {
        public int version = 1;
        public string slot;
        public string campaignId;
        public int day;
        public string text;
    }

    public interface IJournalDraftStore
    {
        bool TryLoad(JournalDraftKey key, out JournalDraftRecord record, out string error);
        void Save(JournalDraftKey key, string text);
    }
}
