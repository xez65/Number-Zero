using System;
using System.Collections.Generic;
using System.IO;
using NeonTeahouse.Flow;
using NeonTeahouse.Save;
using NUnit.Framework;
using UnityEngine;

namespace NeonTeahouse.Tests
{
    internal sealed class MemoryJournalDraftStore : IJournalDraftStore
    {
        public readonly Dictionary<string, JournalDraftRecord> Records = new Dictionary<string, JournalDraftRecord>();
        public int Writes;
        public bool Fail;
        public bool TryLoad(JournalDraftKey key, out JournalDraftRecord record, out string error)
        {
            error = null;
            return Records.TryGetValue(key.CacheKey, out record);
        }
        public void Save(JournalDraftKey key, string text)
        {
            Writes++;
            if (Fail) throw new IOException("Injected draft write failure");
            Records[key.CacheKey] = new JournalDraftRecord { slot = key.Slot, campaignId = key.CampaignId,
                day = key.Day, text = text };
        }
    }

    public sealed class JournalDraftSessionTests
    {
        private static JournalDraftKey Key(string campaign = "campaign-a", int day = 1, string slot = "main") =>
            new JournalDraftKey(slot, campaign, day);

        [Test]
        public void UntouchedDraftDoesNotPretendItWasSaved()
        {
            var store = new MemoryJournalDraftStore(); var session = new JournalDraftSession(store);
            session.Bind(Key()); session.Tick(10);
            Assert.That(session.HasSavedCopy, Is.False);
            Assert.That(session.HasUnsavedChanges, Is.False);
            Assert.That(store.Writes, Is.Zero);
        }

        [Test]
        public void AutosaveWaitsForOneIdleSecondAndDoesNotAdvanceTheFlow()
        {
            var flow = Day1Fixtures.CreateBackroomFlow(); var before = JsonUtility.ToJson(flow.Snapshot);
            var store = new MemoryJournalDraftStore(); var session = new JournalDraftSession(store);
            session.Bind(new JournalDraftKey("main", flow.Snapshot.CampaignId, 1));
            session.Edit("一盏灯");
            Assert.That(session.Tick(.75f), Is.EqualTo(JournalDraftSaveOutcome.NotNeeded));
            session.Edit("一盏灯，两只杯。");
            Assert.That(session.Tick(.75f), Is.EqualTo(JournalDraftSaveOutcome.NotNeeded));
            Assert.That(session.Tick(.25f), Is.EqualTo(JournalDraftSaveOutcome.Saved));
            Assert.That(store.Writes, Is.EqualTo(1));
            Assert.That(session.Tick(10), Is.EqualTo(JournalDraftSaveOutcome.NotNeeded));
            Assert.That(JsonUtility.ToJson(flow.Snapshot), Is.EqualTo(before));
        }

        [Test]
        public void AutosaveOffKeepsDraftAcrossNavigationButOnlyExplicitSaveWrites()
        {
            var store = new MemoryJournalDraftStore(); var session = new JournalDraftSession(store);
            session.SetAutoSave(false); session.Bind(Key()); session.Edit("想再想一想。");
            session.Tick(100); Assert.That(session.FlushOnLeave(out _), Is.True);
            Assert.That(session.FlushOnNormalExit(out _), Is.True);
            session.Bind(Key(day: 2)); session.Edit("第二夜"); session.Bind(Key());
            Assert.That(session.Text, Is.EqualTo("想再想一想。"));
            Assert.That(store.Writes, Is.Zero);
            Assert.That(session.HasUnsavedChanges, Is.True);
            Assert.That(session.TrySaveAll(out var error), Is.True, error);
            Assert.That(store.Writes, Is.EqualTo(2));
            Assert.That(session.HasUnsavedChanges, Is.False);
            var restarted = new JournalDraftSession(store); restarted.Bind(Key());
            Assert.That(restarted.Text, Is.EqualTo("想再想一想。"));
            restarted.Bind(Key(day: 2)); Assert.That(restarted.Text, Is.EqualTo("第二夜"));
        }

        [Test]
        public void CampaignDayAndLogicalSlotNeverShareDraftText()
        {
            var store = new MemoryJournalDraftStore(); var session = new JournalDraftSession(store); session.SetAutoSave(false);
            var keys = new[] { Key(), Key(day: 2), Key("campaign-b"), Key(slot: "other") };
            for (var index = 0; index < keys.Length; index++)
            {
                session.Bind(keys[index]); Assert.That(session.Text, Is.Empty);
                session.Edit("记录 " + index); Assert.That(session.TrySaveCurrent(out _), Is.True);
            }
            var restored = new JournalDraftSession(store);
            for (var index = 0; index < keys.Length; index++)
            { restored.Bind(keys[index]); Assert.That(restored.Text, Is.EqualTo("记录 " + index)); }
        }

        [Test]
        public void SaveFailureRetainsDiskBaselineInputAndRetryWithoutPerFrameSpam()
        {
            var store = new MemoryJournalDraftStore(); var session = new JournalDraftSession(store);
            session.Bind(Key()); session.Edit("原稿"); Assert.That(session.TrySaveCurrent(out _), Is.True);
            store.Fail = true; session.Edit("还没写完的新稿");
            Assert.That(session.Tick(1), Is.EqualTo(JournalDraftSaveOutcome.Failed));
            var writes = store.Writes;
            Assert.That(session.Tick(20), Is.EqualTo(JournalDraftSaveOutcome.NotNeeded));
            Assert.That(store.Writes, Is.EqualTo(writes));
            Assert.That(session.Text, Is.EqualTo("还没写完的新稿"));
            Assert.That(session.CurrentDirty, Is.True);
            Assert.That(store.Records[Key().CacheKey].text, Is.EqualTo("原稿"));
            store.Fail = false; Assert.That(session.TrySaveCurrent(out _), Is.True);
            Assert.That(session.LastError, Is.Null); Assert.That(session.CurrentDirty, Is.False);
            Assert.That(store.Records[Key().CacheKey].text, Is.EqualTo("还没写完的新稿"));
        }

        [Test]
        public void ExplicitDiscardReturnsToSavedTextWithoutWriting()
        {
            var store = new MemoryJournalDraftStore(); var session = new JournalDraftSession(store);
            session.SetAutoSave(false); session.Bind(Key()); session.Edit("保留的文字");
            Assert.That(session.TrySaveCurrent(out _), Is.True); session.Edit("明确不要的修改");
            session.DiscardAllChanges();
            Assert.That(session.Text, Is.EqualTo("保留的文字"));
            Assert.That(session.HasUnsavedChanges, Is.False);
            Assert.That(store.Writes, Is.EqualTo(1));
        }

        [Test]
        public void AutosaveFlushesOnLeavingAndNormalExit()
        {
            var store = new MemoryJournalDraftStore(); var session = new JournalDraftSession(store);
            session.Bind(Key()); session.Edit("离开页面前的草稿");
            Assert.That(session.FlushOnLeave(out _), Is.True);
            Assert.That(store.Writes, Is.EqualTo(1));
            session.Bind(Key(day: 2)); session.Edit("退出前的草稿");
            Assert.That(session.FlushOnNormalExit(out _), Is.True);
            Assert.That(store.Writes, Is.EqualTo(2));
            Assert.That(session.HasUnsavedChanges, Is.False);
        }

        [Test]
        public void EnablingAutosaveStartsANewIdleInterval()
        {
            var store = new MemoryJournalDraftStore(); var session = new JournalDraftSession(store);
            session.SetAutoSave(false); session.Bind(Key()); session.Edit("还没有保存");
            session.Tick(60); session.SetAutoSave(true);
            Assert.That(session.Tick(.5f), Is.EqualTo(JournalDraftSaveOutcome.NotNeeded));
            Assert.That(session.Tick(.5f), Is.EqualTo(JournalDraftSaveOutcome.Saved));
            Assert.That(store.Writes, Is.EqualTo(1));
        }

        [Test]
        public void IdentityMustBeRecoverableBeforeClaimingSuccessfulDraftSave()
        {
            var recoverable = false; var store = new MemoryJournalDraftStore();
            var session = new JournalDraftSession(store, campaign => recoverable);
            session.Bind(Key()); session.Edit("新的游戏，新的笔记。");
            Assert.That(session.TrySaveCurrent(out _), Is.False);
            Assert.That(store.Writes, Is.Zero);
            Assert.That(session.CurrentDirty, Is.True);
            recoverable = true;
            Assert.That(session.TrySaveCurrent(out _), Is.True);
            Assert.That(store.Writes, Is.EqualTo(1));
        }
    }
}
