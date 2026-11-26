using System;
using System.Linq;
using NeonTeahouse.Content;
using NeonTeahouse.Flow;
using NeonTeahouse.Tea;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEngine;

namespace NeonTeahouse.Tests
{
    /// <summary>
    /// 今日搭配: the record a graded brew leaves behind, and the unlock set the cabinet lists.
    ///
    /// Both sides of every expectation here are read off the web source and the regenerated truth
    /// table, not decided in this file:
    ///   - the record's shape and text: 长安夜话demo/js/main_extended.js:982-993 (createRecipeRecord),
    ///     written at the same moment state.dayGrades is set (:910 and :917), which is Day1Flow.Brew's
    ///     counterpart;
    ///   - the unlock set: main_extended.js:1014-1021 (visibleOrdinaryRecipes) = STORY.starterRecipes
    ///     union the unlockedRecipe of every graded day, then filtered out of teaData.recipes, which is
    ///     what keeps the list in array order rather than unlock order;
    ///   - the effects strings: the same chips as TeaEffectChipsTests, i.e. rows of
    ///     tmp/day1-stage7-tea-cabinet-20260922/web-effects-truth-fullspace-stage7.txt.
    /// </summary>
    public sealed class Day1RecipeRecordTests
    {
        private const string CatalogPath = "Assets/NeonTeahouse/Data/tea.json";

        private Day1Content content;
        private TeaCatalog catalog;

        [SetUp]
        public void LoadCanonicalContent()
        {
            content = Day1ContentLoader.Load(TestFiles.Read(Day1Fixtures.CanonicalContentPath));
            catalog = TeaCatalog.Load(TestFiles.Read(CatalogPath));
        }

        // ---------------------------------------------------------------- the record itself

        [Test]
        public void Brew_WritesTheTodayRecord_WithTheWebFieldValues()
        {
            var snapshot = Day1Fixtures.CreateFeedbackSnapshot();

            // The fixture brews white + osmanthus at 80C/45s (Day1Fixtures.CreateFeedbackSnapshot: Brew(new TeaSelection("white", "osmanthus", 80, 45))), so the name is
            // `${tea.base.name} · ${tea.addon.name}` (main_extended.js:985) and the description is the
            // template at :990 with backroom.recipeNote appended - which is day1.json's own text, not a
            // string this file gets to invent.
            Assert.That(snapshot.TodayRecipe, Is.Not.Null);
            Assert.That(snapshot.TodayRecipe.Name, Is.EqualTo("白茶 · 桂花"));
            Assert.That(snapshot.TodayRecipe.BaseId, Is.EqualTo("white"));
            Assert.That(snapshot.TodayRecipe.AddonId, Is.EqualTo("osmanthus"));
            Assert.That(snapshot.TodayRecipe.Temperature, Is.EqualTo(80));
            Assert.That(snapshot.TodayRecipe.SteepSeconds, Is.EqualTo(45));
            Assert.That(
                snapshot.TodayRecipe.Description,
                Is.EqualTo("第 1 日自行调配，80℃ 水温，浸泡 45 秒。" + content.backroom.recipeNote));
            Assert.That(
                snapshot.TodayRecipe.Description,
                Is.EqualTo(
                    "第 1 日自行调配，80℃ 水温，浸泡 45 秒。未来茶饮，并非唐代茶法复原。"),
                "the first half of that string is written by hand in the web source, so the note " +
                "being interpolated from content is checked against a literal as well");
        }

        [Test]
        public void Brew_RecordEffects_AreTheChipsOfTheSamePipelineThatGradesTheTea()
        {
            var snapshot = Day1Fixtures.CreateFeedbackSnapshot();

            Assert.That(
                snapshot.TodayRecipe.Effects.ToArray(),
                Is.EqualTo(new[]
                {
                    "记忆 +50", "冷静 +24", "温暖 +33", "平衡 +15", "安慰 +8",
                }),
                "probe row white|osmanthus|80|45, the fixture's own combination");
            Assert.That(
                snapshot.TodayRecipe.Effects.ToArray(),
                Is.EqualTo(TeaEffects
                    .Describe(catalog.Accumulate("white", "osmanthus", 80, 45))
                    .ToArray()));
        }

        [Test]
        public void Brew_RecordTracksACombinationTheFixtureDoesNotUse()
        {
            // Without this row the two literals above could have been pasted in. black + aged_peel is
            // not any recipe in tea.json, so the name and the chips both have to come out of the data.
            var flow = BrewedFlow("black", "aged_peel", 88, 37);
            var record = flow.Snapshot.TodayRecipe;

            Assert.That(record.Name, Is.EqualTo("红茶 · 陈皮"));
            Assert.That(record.BaseId, Is.EqualTo("black"));
            Assert.That(record.AddonId, Is.EqualTo("aged_peel"));
            Assert.That(record.Temperature, Is.EqualTo(88));
            Assert.That(record.SteepSeconds, Is.EqualTo(37));
            Assert.That(
                record.Description,
                Is.EqualTo("第 1 日自行调配，88℃ 水温，浸泡 37 秒。" + content.backroom.recipeNote));
            Assert.That(
                record.Effects.ToArray(),
                Is.EqualTo(TeaEffects
                    .Describe(catalog.Accumulate("black", "aged_peel", 88, 37))
                    .ToArray()));
            Assert.That(record.Effects.Length, Is.InRange(1, 6));
        }

        [Test]
        public void Snapshot_BeforeBrewing_HasNoRecord()
        {
            var flow = Day1Fixtures.CreateReadyFlow();

            Assert.That(flow.Snapshot.TodayRecipe, Is.Null);
        }

        [Test]
        public void Brew_ASecondTime_IsRejectedAndLeavesTheFirstRecordAlone()
        {
            var flow = Day1Fixtures.CreateReadyFlow();
            ReachBrewing(flow);
            Assert.That(
                flow.Dispatch(Day1Command.Brew(
                    new TeaSelection("white", "osmanthus", 80, 45))).Accepted,
                Is.True);
            var first = flow.Snapshot.TodayRecipe;

            var again = flow.Dispatch(Day1Command.Brew(
                new TeaSelection("oolong", "honey", 75, 50)));

            // main_extended.js:840-843 refuses a second brew with 今日的茶已经送出, so the one record
            // per day is the whole behaviour; nothing overwrites it.
            Assert.That(again.Accepted, Is.False);
            Assert.That(flow.Snapshot.TodayRecipe.Name, Is.EqualTo(first.Name));
            Assert.That(
                flow.Snapshot.TodayRecipe.Effects.ToArray(),
                Is.EqualTo(first.Effects.ToArray()));
        }

        [Test]
        public void Record_IsDeepCopiedWithTheSnapshot()
        {
            var flow = Day1Fixtures.CreateReadyFlow();
            ReachBrewing(flow);
            Assert.That(
                flow.Dispatch(Day1Command.Brew(
                    new TeaSelection("white", "osmanthus", 80, 45))).Accepted,
                Is.True);

            var first = flow.Snapshot;
            var second = flow.Snapshot;
            first.TodayRecipe.Effects[0] = "被改过的标签";

            Assert.That(
                second.TodayRecipe.Effects[0],
                Is.EqualTo("记忆 +50"),
                "Day1Snapshot.Clone already copies the facts list for the same reason; the effects " +
                "array is mutable reference data and must not be shared");
            Assert.That(
                flow.Snapshot.TodayRecipe.Effects[0],
                Is.EqualTo("记忆 +50"));
        }

        // ---------------------------------------------------------------- save and replay

        [Test]
        public void Record_SurvivesTheSaveRoundTrip()
        {
            var brewed = Day1Fixtures.CreateFeedbackSnapshot();

            var restored = Restore(JsonUtility.ToJson(brewed));

            Assert.That(restored.TodayRecipe, Is.Not.Null);
            Assert.That(restored.TodayRecipe.Name, Is.EqualTo(brewed.TodayRecipe.Name));
            Assert.That(restored.TodayRecipe.BaseId, Is.EqualTo(brewed.TodayRecipe.BaseId));
            Assert.That(restored.TodayRecipe.AddonId, Is.EqualTo(brewed.TodayRecipe.AddonId));
            Assert.That(
                restored.TodayRecipe.Temperature,
                Is.EqualTo(brewed.TodayRecipe.Temperature));
            Assert.That(
                restored.TodayRecipe.SteepSeconds,
                Is.EqualTo(brewed.TodayRecipe.SteepSeconds));
            Assert.That(
                restored.TodayRecipe.Description,
                Is.EqualTo(brewed.TodayRecipe.Description));
            Assert.That(
                restored.TodayRecipe.Effects.ToArray(),
                Is.EqualTo(brewed.TodayRecipe.Effects.ToArray()));
        }

        [Test]
        public void JsonUtility_CannotTellAMissingRecordFromAnEmptyOne()
        {
            // This is the mechanism the restore path has to defend against, pinned separately from
            // the behaviour so that if it ever stops being true the failure reads as "the premise of
            // the normalisation changed" instead of "a record appeared out of nowhere".
            //
            // The shape below is measured, not assumed. The first version of this case guessed that
            // a missing reference member serialises as "{}"; EditMode attempt r2 of this round
            // printed the real output - JsonUtility walks the field declarations and writes every
            // default, so an absent record arrives as {"name":"","base":"","addon":"","temperature":
            // 0,"steep":0,"desc":"","effects":[],"day":0}. The claim the normalisation rests on is
            // therefore pinned as an equality between the two snapshots the writer cannot tell apart,
            // which is stronger than the guessed substring.
            var snapshot = Day1Fixtures.CreateReadyFlow().Snapshot;
            var withoutRecord = JsonUtility.ToJson(snapshot);

            snapshot.todayRecipe = new Day1RecipeRecord();
            var withEmptyRecord = JsonUtility.ToJson(snapshot);

            Assert.That(
                withoutRecord,
                Does.Contain("\"todayRecipe\":{\"name\":\"\""),
                "a save with no record still carries a fully-defaulted block, not an absent key and " +
                "not \"{}\" - measured 2026-09-23");
            Assert.That(
                withEmptyRecord,
                Is.EqualTo(withoutRecord),
                "JsonUtility cannot tell a missing reference member from an empty one, so nothing " +
                "downstream may read the key's presence as the presence of a record");
            Assert.That(Restore(withoutRecord).TodayRecipe, Is.Null);
            Assert.That(Restore(withEmptyRecord).TodayRecipe, Is.Null);
        }

        [Test]
        public void Restore_TreatsAnEmptyRecordBlockAsNoRecord()
        {
            var json = JsonUtility.ToJson(Day1Fixtures.CreateFeedbackSnapshot());
            var start = json.IndexOf(",\"todayRecipe\"", StringComparison.Ordinal);
            Assert.That(start, Is.GreaterThan(0));
            var emptied = json.Substring(0, start) + ",\"todayRecipe\":{}}";

            Assert.That(Restore(emptied).TodayRecipe, Is.Null);
        }

        [Test]
        public void Restore_SavesFromThePreviousBuild_HaveNoRecordAndKeepEverythingElse()
        {
            var canonical = JsonUtility.ToJson(Day1Fixtures.CreateFeedbackSnapshot());
            var oldSave = WithoutRecord(canonical);

            var restored = Restore(oldSave);

            // No custom card is regenerated for a save that predates the record, because that is what
            // the web does with an old state.customRecipes: {} - visibleOrdinaryRecipes still lists the
            // starter and the unlocked recipe, and the cabinet simply has no custom card. Inventing one
            // here would make the Unity cabinet show a card the browser would not show.
            Assert.That(restored.TodayRecipe, Is.Null);
            Assert.That(restored.Grade, Is.EqualTo("A"));
            Assert.That(restored.Brewed, Is.True);
            Assert.That(restored.Phase, Is.EqualTo(Day1Phase.Feedback));
            Assert.That(restored.SelectedBaseId, Is.EqualTo("white"));
            Assert.That(restored.Settings, Is.Not.Null);
            Assert.That(
                Restore(oldSave).TodayRecipe,
                Is.Null,
                "and the replay is stable: reading the same bytes twice does not synthesise a record");
        }

        [Test]
        public void Record_IsWrittenAfterSettingsSoThePreviousBytesAreAValidPrefix()
        {
            var json = JsonUtility.ToJson(Day1Fixtures.CreateFeedbackSnapshot());

            // Day1Snapshot.cs explains why settings precedes todayRecipe; this asserts the new
            // member went after it, which is what makes WithoutRecord() above a byte-exact replay of
            // what the previous build wrote rather than an approximation.
            Assert.That(
                json.IndexOf(",\"settings\"", StringComparison.Ordinal),
                Is.LessThan(json.IndexOf(",\"todayRecipe\"", StringComparison.Ordinal)));
            Assert.That(
                json.IndexOf(",\"todayRecipe\"", StringComparison.Ordinal),
                Is.GreaterThan(0));
        }

        // ---------------------------------------------------------------- the unlock set

        [Test]
        public void VisibleOrdinaryRecipes_BeforeAnyGrade_IsJustTheStarterList()
        {
            var ids = VisibleIds(Day1Fixtures.CreateReadyFlow().Snapshot);

            Assert.That(ids, Is.EqualTo(new[] { "mint_longjing" }),
                "data/story.js:8 starterRecipes, and tea.json's own array order");
        }

        [Test]
        public void VisibleOrdinaryRecipes_AfterGradingDayOne_AddTheUnlockedRecipeInArrayOrder()
        {
            var ids = VisibleIds(Day1Fixtures.CreateFeedbackSnapshot());

            // osmanthus_white is fourth in the recipes array and mint_longjing third, so the list is
            // in array order, not unlock order (main_extended.js:1020 filters teaData.recipes).
            Assert.That(ids, Is.EqualTo(new[] { "mint_longjing", "osmanthus_white" }));
        }

        [Test]
        public void VisibleOrdinaryRecipes_ComesFromContentNotFromThisFile()
        {
            Assert.That(
                content.backroom.unlockedRecipe,
                Is.EqualTo("osmanthus_white"),
                "guard: if day1.json changes, the expectation below has to be re-read, not patched");

            var ids = VisibleIds(Day1Fixtures.CreateFeedbackSnapshot(), ContentWithUnlockedRecipe(
                "aged_white"));

            Assert.That(ids, Is.EqualTo(new[] { "mint_longjing", "aged_white" }));
        }

        [Test]
        public void VisibleOrdinaryRecipes_DoesNotListTheSameRecipeTwice()
        {
            var ids = VisibleIds(Day1Fixtures.CreateFeedbackSnapshot(), ContentWithUnlockedRecipe(
                "mint_longjing"));

            // The web builds a Set before filtering, so a starter that is also the day's reward shows
            // once (main_extended.js:1015-1020).
            Assert.That(ids, Is.EqualTo(new[] { "mint_longjing" }));
        }

        [Test]
        public void VisibleOrdinaryRecipes_ListsExactlyTheUnlockedRecipesByNameAndArt()
        {
            var recipes = Day1Cabinet.VisibleOrdinaryRecipes(
                content,
                catalog,
                Day1Fixtures.CreateFeedbackSnapshot());

            Assert.That(
                recipes.Select((recipe) => recipe.Name).ToArray(),
                Is.EqualTo(new[] { "薄荷龙井", "桂花白茶" }));
            Assert.That(
                recipes.Select((recipe) => recipe.ImagePath).ToArray(),
                Is.EqualTo(new[]
                {
                    "assets/tea/recipe-mint-longjing.png",
                    "assets/tea/recipe-osmanthus-white.png",
                }),
                "the cabinet resolves art by this path verbatim, so it is part of the contract");
        }

        // ---------------------------------------------------------------- helpers

        private static void ReachBrewing(Day1Flow flow)
        {
            Assert.That(flow.Dispatch(Day1Command.Observe()).Accepted, Is.True);
            Assert.That(flow.Dispatch(Day1Command.ReturnToReady()).Accepted, Is.True);
            Assert.That(flow.Dispatch(Day1Command.OpenConversation()).Accepted, Is.True);
            Day1Fixtures.AdvanceConversationPreview(flow);
            Assert.That(
                flow.Dispatch(Day1Command.Choose("preserve_variants")).Accepted,
                Is.True);
            Assert.That(flow.Dispatch(Day1Command.OpenBrewing()).Accepted, Is.True);
        }

        private Day1Flow BrewedFlow(string baseId, string addonId, int temperature, int steep)
        {
            var flow = Day1Fixtures.CreateReadyFlow();
            ReachBrewing(flow);
            Assert.That(
                flow.Dispatch(Day1Command.Brew(
                    new TeaSelection(baseId, addonId, temperature, steep))).Accepted,
                Is.True,
                baseId + " + " + addonId + " at " + temperature + "C/" + steep + "s should grade");
            Assert.That(flow.Snapshot.Phase, Is.EqualTo(Day1Phase.Feedback));
            return flow;
        }

        private Day1Snapshot Restore(string json)
        {
            return new Day1Flow(
                content,
                catalog,
                JsonUtility.FromJson<Day1Snapshot>(json)).Snapshot;
        }

        private string[] VisibleIds(Day1Snapshot snapshot, Day1Content overrideContent = null)
        {
            return Day1Cabinet
                .VisibleOrdinaryRecipes(overrideContent ?? content, catalog, snapshot)
                .Select((recipe) => recipe.Id)
                .ToArray();
        }

        private static Day1Content ContentWithUnlockedRecipe(string unlockedRecipe)
        {
            var root = JObject.Parse(TestFiles.Read(Day1Fixtures.CanonicalContentPath));
            root["backroom"]["unlockedRecipe"] = unlockedRecipe;
            return Day1ContentLoader.Load(root.ToString(Formatting.None));
        }

        private static string WithoutRecord(string json)
        {
            var start = json.IndexOf(",\"todayRecipe\"", StringComparison.Ordinal);
            Assert.That(
                start,
                Is.GreaterThan(0),
                "precondition: todayRecipe is the last serialized member, so cutting it off " +
                "reproduces exactly what the previous build wrote.");
            return json.Substring(0, start) + "}";
        }
    }
}
