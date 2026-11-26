using System;
using System.IO;
using System.Linq;
using NeonTeahouse.Content;
using NeonTeahouse.Editor;
using NeonTeahouse.Flow;
using NeonTeahouse.Save;
using NeonTeahouse.Tea;
using NeonTeahouse.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEditor;

namespace NeonTeahouse.Tests
{
    public sealed class FourDayNarrativeTests
    {
        private FourDayNarrativeContent narrative;
        private TeaCatalog catalog;

        [SetUp] public void SetUp()
        {
            narrative = FourDayNarrativeContent.Load(File.ReadAllText("Assets/NeonTeahouse/Data/four-day-narrative.json"));
            catalog = Day1Fixtures.CreateCatalog();
        }

        private Day1Content Content(int day)
        {
            var content = Day1ContentLoader.Load(File.ReadAllText("Assets/NeonTeahouse/Data/day" + day + ".json"), DayContentShape.ForDay(day));
            narrative.Attach(content, day);
            return content;
        }

        [Test]
        public void FeedbackUsesApprovedOpeningReactionForEachDayAndGrade()
        {
            for (var day = 1; day <= 4; day++)
            {
                var content = Content(day);
                var feedbacks = new[] { content.teaProfile.gradeFeedback.A, content.teaProfile.gradeFeedback.B, content.teaProfile.gradeFeedback.C };
                for (var index = 0; index < 3; index++)
                {
                    var grade = "ABC"[index].ToString();
                    Assert.That(feedbacks[index].text, Is.Not.Empty, "day " + day + " grade " + grade);
                    Assert.That(narrative.Find("day" + day + ".post-tea").nodes.Any(x =>
                        x.kind == "line" && x.text == feedbacks[index].text &&
                        (string.IsNullOrEmpty(x.grades) || x.grades.Contains(grade))), Is.True);
                    Assert.That(feedbacks[index].text, Does.Not.Contain("继续听她的回应"));
                }
            }
        }

        private static void Accept(Day1Flow flow, Day1Command command)
        {
            var result = flow.Dispatch(command);
            Assert.That(result.Accepted, Is.True, result.Message);
        }

        private static void Read(Day1Flow flow, Day1Content content, string[] preferred = null)
        {
            var limit = 1500;
            while (flow.Snapshot.Phase == Day1Phase.Narrative && limit-- > 0)
            {
                var node = NarrativeSequencePlayer.Current(content, flow.Snapshot);
                Assert.That(node, Is.Not.Null);
                var choice = node.options?.FirstOrDefault(x => preferred != null && preferred.Contains(x.id));
                Accept(flow, node.kind == "choice" ? Day1Command.ChooseNarrative(choice?.id ?? node.options[0].id) : Day1Command.AdvanceNarrative());
            }
            Assert.That(limit, Is.GreaterThan(0), "Narrative must terminate at an interaction boundary.");
        }

        private TeaSelection Tea(Day1Content content, string grade)
        {
            var ideal = content.teaProfile.ideal;
            if (grade == "A") return new TeaSelection(ideal.@base, ideal.addon, ideal.temperature[0], ideal.steep[0]);
            foreach (var b in new[] { "white", "black", "oolong", "longjing" })
            foreach (var a in new[] { "osmanthus", "honey", "aged_peel", "mint" })
            foreach (var temp in new[] { 70, 75, 80, 85, 90, 95 })
            foreach (var steep in new[] { 30, 45, 60, 75, 90 })
            {
                var selection = new TeaSelection(b, a, temp, steep);
                if (TeaEvaluator.Evaluate(catalog, content.teaProfile, selection).Grade == grade) return selection;
            }
            throw new Exception("No fixture tea for " + grade);
        }

        private Day1Flow FinishDay(Day1Flow flow, Day1Content content, string grade, string[] preferred = null)
        {
            Read(flow, content, preferred);
            Accept(flow, Day1Command.Observe()); Read(flow, content, preferred);
            Accept(flow, Day1Command.OpenConversation()); Read(flow, content, preferred);
            Accept(flow, Day1Command.OpenBrewing()); Read(flow, content, preferred);
            Accept(flow, Day1Command.Brew(Tea(content, grade)));
            Accept(flow, Day1Command.ContinueFeedback()); Read(flow, content, preferred);
            Assert.That(flow.Snapshot.Phase, Is.EqualTo(Day1Phase.DayComplete));
            Accept(flow, Day1Command.OpenBackroom()); Read(flow, content, preferred);
            Accept(flow, Day1Command.SaveJournal("本日记录")); Read(flow, content, preferred);
            Assert.That(flow.Snapshot.Phase, Is.EqualTo(Day1Phase.SliceComplete));
            return flow;
        }

        private Day1Flow FourDays(string thirdGrade, out Day1Content current)
        {
            current = Content(1); var flow = new Day1Flow(current, catalog);
            for (var day = 1; day <= 4; day++)
            {
                FinishDay(flow, current, day == 3 ? thirdGrade : "A");
                if (day == 4) break;
                Accept(flow, Day1Command.CommitDayAndAdvance());
                current = Content(day + 1);
                var state = flow.Snapshot;
                state.trust = current.customer.initial.trust;
                state.stress = current.customer.initial.stress;
                state.nostalgia = current.customer.initial.nostalgia;
                flow = new Day1Flow(current, catalog, state);
            }
            return flow;
        }

        [Test] public void ApprovedContentHasCompleteStagesAndNoProductionDirections()
        {
            Assert.That(narrative.sequences.Length, Is.EqualTo(46));
            Assert.That(narrative.sequences.Sum(x => x.nodes.Length), Is.GreaterThan(1000));
            Assert.That(narrative.sequences.SelectMany(x => x.nodes).Any(x => x.text.Contains("具体失败原因按既有条件")), Is.False);
            Assert.That(Content(2).customer.name, Is.EqualTo("乐奈"));
        }

        [TestCase("A")][TestCase("B")][TestCase("C")]
        public void TeaSelectsOnlyItsOwnMemoryAndDoesNotReplayRewards(string grade)
        {
            var content = Content(1); var flow = new Day1Flow(content, catalog);
            FinishDay(flow, content, grade);
            var memories = narrative.Find("day1.post-tea").nodes.Where(x => x.grades != null && x.grades.Length == 1 && x.grades != grade).Select(x => x.id);
            Assert.That(flow.Snapshot.readNarrativeNodes.Intersect(memories), Is.Empty);
            var before = flow.Snapshot;
            Assert.That(flow.Dispatch(Day1Command.Brew(Tea(content, "A"))).Accepted, Is.False);
            Assert.That(flow.Dispatch(Day1Command.ContinueFeedback()).Accepted, Is.False);
            Assert.That(flow.Snapshot.MemoryProgress, Is.EqualTo(before.MemoryProgress));
            Assert.That(flow.Snapshot.UnderstandingFor("suyo"), Is.EqualTo(before.UnderstandingFor("suyo")));
            var recap = Day1StoryRecap.Rows(content, flow.Snapshot)[0].Body;
            var forbidden = narrative.Find("day1.post-tea").nodes.First(x => x.grades == (grade == "A" ? "C" : "A"));
            Assert.That(recap.Contains(forbidden.text), Is.False);
        }

        [Test] public void TomoriArgumentPrecedesBrewingEvenOnLowGrade()
        {
            var current = Content(1); var flow = new Day1Flow(current, catalog);
            for (var day = 1; day < 3; day++)
            {
                FinishDay(flow, current, "A"); Accept(flow, Day1Command.CommitDayAndAdvance());
                current = Content(day + 1); flow = new Day1Flow(current, catalog, flow.Snapshot);
            }
            Read(flow,current); Accept(flow,Day1Command.Observe()); Read(flow,current);
            Accept(flow,Day1Command.OpenConversation()); Read(flow,current);
            Assert.That(flow.Snapshot.Brewed,Is.False);
            var argument = narrative.Find("day3.conversation").nodes.Where(x=>x.context != null && x.context.StartsWith("过去")).ToArray();
            Assert.That(argument.Length,Is.GreaterThan(10));
            Assert.That(argument.All(x=>flow.Snapshot.readNarrativeNodes.Contains(x.id)),Is.True);
            Assert.That(flow.Snapshot.readNarrativeNodes.Any(x=>x.StartsWith("day3.post-tea.")),Is.False);
        }

        [TestCase("keep-light","A","rescued")][TestCase("old-aroma","A","rescued")][TestCase("quiet-light","A","rescued")]
        [TestCase("keep-light","B","missing")][TestCase("old-aroma","B","missing")][TestCase("quiet-light","B","missing")]
        public void LegacyFinalChoiceSaveRetainsAllSixPreviouslyPromisedCombinations(string ending,string grade,string outcome)
        {
            var flow = FourDays(grade,out var current);
            Assert.That(flow.Snapshot.understanding,Is.GreaterThan(6));
            Assert.That(flow.Snapshot.UnderstandingFor("tomori"),Is.EqualTo(grade=="A"?6:4));
            var legacy = flow.Snapshot; legacy.finaleFlowVersion = 0; legacy.phase = Day1Phase.FinalChoice;
            flow = new Day1Flow(current, catalog, legacy);
            Accept(flow,Day1Command.ChooseEnding(ending));
            Assert.That(flow.Snapshot.narrativeCursor.sequenceId,Is.EqualTo("decision."+ending));
            Read(flow,current);
            Assert.That(flow.Snapshot.Phase,Is.EqualTo(Day1Phase.CampaignComplete));
            Assert.That(flow.Snapshot.tomoriOutcome,Is.EqualTo(outcome));
            Assert.That(flow.Snapshot.endingChoice,Is.EqualTo(ending));
            Assert.That(flow.Snapshot.readNarrativeNodes.Any(x=>x.StartsWith("ending."+ending+".")),Is.True);
            Assert.That(flow.Snapshot.readNarrativeNodes.Any(x=>x.StartsWith("epilogue."+(outcome=="rescued"?"missing":"rescued")+".")),Is.False);
            Assert.That(flow.Dispatch(Day1Command.BeginFinale()).Accepted,Is.False);
            Assert.That(new Day1Flow(current,catalog,flow.Snapshot).Snapshot.Phase,Is.EqualTo(Day1Phase.CampaignComplete));
        }

        [TestCase("low","quiet-light")]
        [TestCase("middle","keep-light")]
        [TestCase("high","old-aroma")]
        public void LegalFourDayRoutesReadEpilogueThenAutomaticallyReachTheirObsessionEnding(string route, string expected)
        {
            var preferences = route == "low" ? new[] { "ask_witnesses", "wait_under_lamp", "ask_for_consent",
                "triangulate_evidence", "try_to_forgive", "b" } : route == "high" ? new[] {
                "preserve_variants", "keep_without_signing", "separate_fact_inference", "harm_before_control", "not_yet_forgiven", "a" } : null;
            var content = Content(1); var flow = new Day1Flow(content, catalog);
            for (var day = 1; day <= 4; day++)
            {
                FinishDay(flow, content, route == "high" ? "C" : "A", preferences);
                if (day == 4) break;
                Accept(flow, Day1Command.CommitDayAndAdvance());
                content = Content(day + 1); flow = new Day1Flow(content, catalog, flow.Snapshot);
            }
            Assert.That(CampaignFinale.ResolveEnding(flow.Snapshot), Is.EqualTo(expected));
            Accept(flow, Day1Command.BeginFinale());
            Assert.That(flow.Snapshot.narrativeCursor.sequenceId, Is.EqualTo("epilogue.fire"));
            Assert.That(flow.Snapshot.endingChoice, Is.Null.Or.Empty);
            Assert.That(flow.Snapshot.CanRevealDisposition, Is.False);
            var expectedOutcome = flow.Snapshot.tomoriOutcome;
            var sawOutcome = false; var sawDecision = false; var limit = 2000;
            while (flow.Snapshot.Phase == Day1Phase.Narrative && limit-- > 0)
            {
                var before = flow.Snapshot;
                var sequence = before.narrativeCursor.sequenceId;
                if (sequence == "epilogue." + expectedOutcome) sawOutcome = true;
                if (sequence == "decision." + expected)
                {
                    Assert.That(sawOutcome, Is.True);
                    Assert.That(before.epilogueCompleted, Is.True);
                    Assert.That(before.endingChoice, Is.EqualTo(expected));
                    sawDecision = true;
                }
                flow = new Day1Flow(content, catalog, JsonUtility.FromJson<Day1Snapshot>(JsonUtility.ToJson(before)));
                Assert.That(flow.Dispatch(Day1Command.ChooseEnding(expected)).Accepted, Is.False);
                Accept(flow, Day1Command.AdvanceNarrative());
                Assert.That(flow.Snapshot.Phase, Is.Not.EqualTo(Day1Phase.FinalChoice));
            }
            Assert.That(limit, Is.GreaterThan(0));
            Assert.That(sawOutcome && sawDecision, Is.True);
            Assert.That(flow.Snapshot.Phase, Is.EqualTo(Day1Phase.CampaignComplete));
            Assert.That(flow.Snapshot.CanRevealDisposition, Is.True);
            Assert.That(flow.Snapshot.endingChoice, Is.EqualTo(expected));
        }

        [TestCase(true,"A","partner",97,85,13)]
        [TestCase(true,"C","sheltered",41,57,37)]
        [TestCase(false,"A","fox",97,48,56)]
        [TestCase(false,"C","ashes",41,20,80)]
        public void RealFourDayChoicesAndTeaCanReachEveryEpilogueWithoutInjectingStats(bool care, string grade,
            string expectedOutcome, int memory, int empathy, int obsession)
        {
            var preferred = care ? new[] { "ask_witnesses", "wait_under_lamp", "ask_for_consent", "triangulate_evidence",
                "try_to_forgive" } : new[] { "preserve_variants", "keep_without_signing", "separate_fact_inference",
                "triangulate_evidence", "not_yet_forgiven" };
            var content = Content(1); var flow = new Day1Flow(content, catalog);
            // Complete the actual production prologue boundary; its removed local choices award nothing.
            var media = AssetDatabase.LoadAssetAtPath<CinematicCatalog>(CinematicCatalogInstaller.CatalogPath);
            var prologue = media.cues.Single(x => x.id == "film-01");
            flow.RecordCinematicStart(prologue.id, true);
            Assert.That(flow.CompleteBoundaryCinematic(prologue, false), Is.True);
            for (var day = 1; day <= 4; day++)
            {
                FinishDay(flow, content, grade, preferred);
                if (day == 4) break;
                Accept(flow, Day1Command.CommitDayAndAdvance());
                content = Content(day + 1); flow = new Day1Flow(content, catalog, flow.Snapshot);
            }
            Assert.That(flow.Snapshot.Memory, Is.EqualTo(memory));
            Assert.That(flow.Snapshot.Empathy, Is.EqualTo(empathy));
            Assert.That(flow.Snapshot.Obsession, Is.EqualTo(obsession));
            Assert.That(CampaignFinale.Outcome(flow.Snapshot), Is.EqualTo(expectedOutcome));
            var expectedEnding = CampaignFinale.ResolveEnding(flow.Snapshot);
            Accept(flow, Day1Command.BeginFinale());
            Read(flow, content);
            Assert.That(flow.Snapshot.tomoriOutcome, Is.EqualTo(expectedOutcome));
            Assert.That(flow.Snapshot.endingChoice, Is.EqualTo(expectedEnding));
            Assert.That(flow.Snapshot.Phase, Is.EqualTo(Day1Phase.CampaignComplete));
        }

        [Test] public void DiskRoundTripKeepsExactParagraphAndDoesNotShareMutableState()
        {
            var content=Content(1);var flow=new Day1Flow(content,catalog);
            Accept(flow,Day1Command.AdvanceNarrative());
            var before=flow.Snapshot;
            var path=Path.Combine(Path.GetTempPath(),"neon-narrative-"+Guid.NewGuid()+".json");
            try
            {
                var store=new JsonDay1SaveStore(path,content.saveSchemaVersion);
                store.Save(before);
                Assert.That(store.TryLoad(out var loaded,out var error),Is.True,error);
                var restored=new Day1Flow(content,catalog,loaded);
                Assert.That(restored.Snapshot.narrativeCursor.nodeId,Is.EqualTo(before.narrativeCursor.nodeId));
                Accept(restored,Day1Command.AdvanceNarrative());
                Assert.That(flow.Snapshot.narrativeCursor.nodeId,Is.EqualTo(before.narrativeCursor.nodeId));
                Assert.That(Day1SavePolicy.ShouldPersist(before,restored.Snapshot),Is.False);
                for (var i=0;i<3;i++) Accept(restored,Day1Command.AdvanceNarrative());
                Assert.That(Day1SavePolicy.ShouldPersist(before,restored.Snapshot),Is.True);
                Assert.That(Day1SavePolicy.ShouldPersist(before,restored.Snapshot,new Day1Settings{autosave=false}),Is.False);
            }
            finally { if(File.Exists(path)) File.Delete(path); }
        }

        [Test] public void LegacyUnderstandingIsRecoveredFromEvidenceNotGlobalTotal()
        {
            var flow=FourDays("B",out var current); var state=flow.Snapshot;
            state.characterProgressVersion=0;state.characterUnderstanding.Clear();state.understanding=999;
            var migrated=new Day1Flow(current,catalog,state).Snapshot;
            Assert.That(migrated.UnderstandingFor("tomori"),Is.EqualTo(4));
            Assert.That(CampaignFinale.LegacyOutcome(migrated),Is.EqualTo("missing"));
        }

        [Test] public void InvalidCursorAndContentRevisionAreRejected()
        {
            var content=Content(1);var flow=new Day1Flow(content,catalog);var bad=flow.Snapshot;
            bad.narrativeCursor.nodeId="absent";
            Assert.Throws<ContentValidationException>(()=>new Day1Flow(content,catalog,bad));
            bad=flow.Snapshot;bad.narrativeRevision="unknown-future-content";
            Assert.Throws<ContentValidationException>(()=>new Day1Flow(content,catalog,bad));
        }

        [Test] public void TestSaveDirectoryIsExplicitAndNeverFallsBackOnMalformedArguments()
        {
            Assert.That(Day1SaveSlots.ResolveDirectory("player",new string[0]),Is.EqualTo("player"));
            var isolated=Path.Combine(Path.GetTempPath(),"neon-isolated-profile");
            Assert.That(Day1SaveSlots.ResolveDirectory("player",new[]{Day1SaveSlots.SaveDirectoryArgument,isolated}),Is.EqualTo(Path.GetFullPath(isolated)));
            Assert.Throws<ArgumentException>(()=>Day1SaveSlots.ResolveDirectory("player",new[]{Day1SaveSlots.SaveDirectoryArgument}));
            Assert.Throws<ArgumentException>(()=>Day1SaveSlots.ResolveDirectory("player",new[]{Day1SaveSlots.SaveDirectoryArgument,"relative"}));
        }

        private sealed class ContendedSaveStore : JsonDay1SaveStore
        {
            public int attempts;
            public bool failPermanently;
            public ContendedSaveStore(string path,int schema):base(path,schema){}
            protected override void ReplaceExistingFile(string temporary,string target)
            {
                attempts++;
                if (failPermanently || attempts<3) throw new IOException("Simulated transient file lock");
                base.ReplaceExistingFile(temporary,target);
            }
        }

        [Test] public void AtomicSaveRetriesTransientLocksAndPreservesOldDataOnPermanentFailure()
        {
            var content=Content(1);var first=new Day1Flow(content,catalog).Snapshot;
            var path=Path.Combine(Path.GetTempPath(),"neon-contention-"+Guid.NewGuid()+".json");
            try
            {
                var store=new ContendedSaveStore(path,content.saveSchemaVersion);
                store.Save(first);
                var changed=first.Clone();changed.journalText="已保存的新记录";
                store.Save(changed);
                Assert.That(store.attempts,Is.EqualTo(3));
                Assert.That(store.TryLoad(out var restored,out var error),Is.True,error);
                Assert.That(restored.JournalText,Is.EqualTo(changed.JournalText));
                var bytes=File.ReadAllBytes(path);
                store.failPermanently=true;
                Assert.Throws<IOException>(()=>store.Save(first));
                Assert.That(File.ReadAllBytes(path),Is.EqualTo(bytes));
                Assert.That(File.Exists(path+".tmp"),Is.False);
            }
            finally { if(File.Exists(path))File.Delete(path); }
        }

        [Test] public void NarrativeViewDispatchesAdvanceAndLegacyFinalChoiceRetainsItsThreeDirections()
        {
            var go=new GameObject("Narrative view test");
            try
            {
                var view=Day1View.Create(go.transform);view.CloseMenu();
                var content=Content(1);var flow=new Day1Flow(content,catalog);
                Day1Command sent=null;view.CommandRequested+=x=>sent=x;
                view.Render(flow.Snapshot,content);view.AdvanceButton.onClick.Invoke();
                Assert.That(sent?.Type,Is.EqualTo(Day1CommandType.AdvanceNarrative));
                var finale=FourDays("A",out var finalContent);
                var legacy = finale.Snapshot; legacy.finaleFlowVersion = 0; legacy.phase = Day1Phase.FinalChoice;
                finale = new Day1Flow(finalContent, catalog, legacy);
                view.Render(finale.Snapshot,finalContent);
                Assert.That(view.ChoiceButtons.Count(x=>x.gameObject.activeSelf),Is.EqualTo(3));
                sent=null;view.ChoiceButtons[2].onClick.Invoke();Assert.That(sent,Is.Null);
                view.AdvanceButton.onClick.Invoke();Assert.That(sent?.Type,Is.EqualTo(Day1CommandType.ChooseEnding));
                Assert.That(sent.ChoiceId,Is.EqualTo("quiet-light"));
                view.OpenStoryRecap(Day1StoryRecap.Rows(finalContent,finale.Snapshot));
                var scroll=view.StoryRowRoot.GetComponent<UnityEngine.UI.ScrollRect>();
                Assert.That(scroll,Is.Not.Null);
                Assert.That(scroll.content.rect.height,Is.GreaterThan(1000f));
            }
            finally { UnityEngine.Object.DestroyImmediate(go); }
        }
    }
}
