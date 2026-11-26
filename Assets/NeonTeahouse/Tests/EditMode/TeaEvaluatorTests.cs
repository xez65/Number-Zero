using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using NeonTeahouse.Content;
using NeonTeahouse.Tea;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace NeonTeahouse.Tests
{
    public sealed class TeaEvaluatorTests
    {
        private const string CanonicalCatalogPath = "Assets/NeonTeahouse/Data/tea.json";
        private const string CanonicalDayOnePath = "Assets/NeonTeahouse/Data/day1.json";
        private const float Tolerance = 0.00001f;

        [TestCase("white", "osmanthus", 80, 45, "A")]
        [TestCase("white", "honey", 80, 60, "B")]
        [TestCase("longjing", "mint", 80, 60, "C")]
        public void Evaluate_CanonicalSelections_ReturnExpectedGrade(
            string baseId,
            string addonId,
            int temperature,
            int steepSeconds,
            string expectedGrade)
        {
            var evaluation = EvaluateCanonical(
                new TeaSelection(baseId, addonId, temperature, steepSeconds));

            Assert.That(evaluation.Grade, Is.EqualTo(expectedGrade));
        }

        [Test]
        public void Evaluate_FractionalCalm_RemainsUnroundedForGrading()
        {
            var evaluation = EvaluateCanonical(
                new TeaSelection("longjing", "honey", 81, 58));

            Assert.That(evaluation.Attributes.calm, Is.EqualTo(19.733333f).Within(Tolerance));
            Assert.That(Math.Round(evaluation.Attributes.calm), Is.EqualTo(20d));
            Assert.That(evaluation.Grade, Is.EqualTo("C"));
        }

        [Test]
        public void Interpolate_NonAnchorValues_ReproduceWebAttributeValues()
        {
            var catalog = LoadCanonicalCatalog();

            var temperature = catalog.InterpolateTemperature(85);
            var steep = catalog.InterpolateSteep(45);

            Assert.That(temperature.balance, Is.EqualTo(5f).Within(Tolerance));
            Assert.That(temperature.comfort, Is.EqualTo(0.5f).Within(Tolerance));
            Assert.That(temperature.bitter, Is.EqualTo(9f).Within(Tolerance));
            Assert.That(temperature.calm, Is.EqualTo(-4f).Within(Tolerance));
            Assert.That(steep.calm, Is.EqualTo(4f).Within(Tolerance));
            Assert.That(steep.comfort, Is.EqualTo(2f).Within(Tolerance));
            Assert.That(steep.balance, Is.EqualTo(5f).Within(Tolerance));
            Assert.That(steep.warm, Is.EqualTo(2.5f).Within(Tolerance));
        }

        [Test]
        public void Interpolate_OutsidePointRange_ClampsToEndpointAttributes()
        {
            var catalog = LoadCanonicalCatalog();

            var cold = catalog.InterpolateTemperature(12);
            var longSteep = catalog.InterpolateSteep(124);

            Assert.That(cold.calm, Is.EqualTo(12f).Within(Tolerance));
            Assert.That(cold.warm, Is.EqualTo(8f).Within(Tolerance));
            Assert.That(cold.balance, Is.Zero.Within(Tolerance));
            Assert.That(longSteep.memory, Is.EqualTo(12f).Within(Tolerance));
            Assert.That(longSteep.bitter, Is.EqualTo(10f).Within(Tolerance));
            Assert.That(longSteep.comfort, Is.EqualTo(-4f).Within(Tolerance));
        }

        [Test]
        public void Evaluate_IdealSelection_ReturnsABeforeInspectingRules()
        {
            var profile = CreateProfile(
                new[] { UnknownAttributeRule() },
                new[] { UnknownAttributeRule() });

            var evaluation = TeaEvaluator.Evaluate(
                LoadCanonicalCatalog(),
                profile,
                new TeaSelection("white", "osmanthus", 80, 45));

            Assert.That(evaluation.Grade, Is.EqualTo("A"));
        }

        [Test]
        public void Evaluate_MatchingCRule_WinsBeforeBRules()
        {
            var profile = CreateProfile(
                new[] { MatchAllRule() },
                new[] { UnknownAttributeRule() });

            var evaluation = TeaEvaluator.Evaluate(
                LoadCanonicalCatalog(),
                profile,
                new TeaSelection("longjing", "honey", 80, 60));

            Assert.That(evaluation.Grade, Is.EqualTo("C"));
        }

        [Test]
        public void Evaluate_FirstMatchingCRule_ReturnsWithoutInspectingLaterRules()
        {
            var profile = CreateProfile(
                new[] { MatchAllRule(), UnknownAttributeRule() },
                Array.Empty<TeaRule>());

            var evaluation = TeaEvaluator.Evaluate(
                LoadCanonicalCatalog(),
                profile,
                new TeaSelection("longjing", "honey", 80, 60));

            Assert.That(evaluation.Grade, Is.EqualTo("C"));
        }

        [Test]
        public void Evaluate_FirstMatchingBRule_ReturnsWithoutInspectingLaterRules()
        {
            var profile = CreateProfile(
                Array.Empty<TeaRule>(),
                new[] { MatchAllRule(), UnknownAttributeRule() });

            var evaluation = TeaEvaluator.Evaluate(
                LoadCanonicalCatalog(),
                profile,
                new TeaSelection("longjing", "honey", 80, 60));

            Assert.That(evaluation.Grade, Is.EqualTo("B"));
        }

        [Test]
        public void Evaluate_NoMatchingRule_DefaultsToC()
        {
            var nonMatchingRule = RuleForBaseAndAddon("black", "mint");
            var profile = CreateProfile(
                new[] { nonMatchingRule },
                new[] { nonMatchingRule });

            var evaluation = TeaEvaluator.Evaluate(
                LoadCanonicalCatalog(),
                profile,
                new TeaSelection("longjing", "honey", 80, 60));

            Assert.That(evaluation.Grade, Is.EqualTo("C"));
        }

        [Test]
        public void Evaluate_NullAndEmptyRuleArraysAndMinusOneLimits_ImposeNoCondition()
        {
            var unconditionalRule = new TeaRule
            {
                bases = null,
                addons = Array.Empty<string>(),
                minTemperature = -1,
                minSteep = -1,
                minAttributes = null,
                maxAttributes = Array.Empty<AttributeThreshold>()
            };
            var profile = CreateProfile(null, new[] { unconditionalRule });

            var evaluation = TeaEvaluator.Evaluate(
                LoadCanonicalCatalog(),
                profile,
                new TeaSelection("longjing", "honey", -40, -12));

            Assert.That(evaluation.Grade, Is.EqualTo("B"));
        }

        [Test]
        public void Evaluate_NonEmptyBaseAndAddonFilters_RequireMembership()
        {
            var profile = CreateProfile(
                new[] { RuleForBaseAndAddon("white", "honey") },
                new[] { MatchAllRule() });

            var evaluation = TeaEvaluator.Evaluate(
                LoadCanonicalCatalog(),
                profile,
                new TeaSelection("longjing", "honey", 80, 60));

            Assert.That(evaluation.Grade, Is.EqualTo("B"));
        }

        [Test]
        public void Evaluate_AttributeThresholds_AreInclusive()
        {
            var inclusiveRule = MatchAllRule();
            inclusiveRule.minAttributes = new[]
            {
                new AttributeThreshold { id = "calm", value = 20f }
            };
            inclusiveRule.maxAttributes = new[]
            {
                new AttributeThreshold { id = "focus", value = 30f }
            };
            var profile = CreateProfile(Array.Empty<TeaRule>(), new[] { inclusiveRule });

            var evaluation = TeaEvaluator.Evaluate(
                LoadCanonicalCatalog(),
                profile,
                new TeaSelection("longjing", "honey", 80, 60));

            Assert.That(evaluation.Grade, Is.EqualTo("B"));
        }

        [TestCase("unknown-base", "honey")]
        [TestCase("longjing", "unknown-addon")]
        public void Evaluate_UnknownIngredientId_ThrowsArgumentException(
            string baseId,
            string addonId)
        {
            Assert.Throws<ArgumentException>(() => TeaEvaluator.Evaluate(
                LoadCanonicalCatalog(),
                LoadCanonicalProfile(),
                new TeaSelection(baseId, addonId, 80, 60)));
        }

        [Test]
        public void Evaluate_UnknownThresholdIdLoadedByContentLoader_ThrowsAtEvaluationTime()
        {
            var root = JObject.Parse(TestFiles.Read(CanonicalDayOnePath));
            root.SelectToken("teaProfile.grading.cRules[2].minAttributes[0].id")
                .Replace("future_attribute");
            var content = Day1ContentLoader.Load(root.ToString(Formatting.None));

            Assert.Throws<ContentValidationException>(() => TeaEvaluator.Evaluate(
                LoadCanonicalCatalog(),
                content.teaProfile,
                new TeaSelection("longjing", "honey", 80, 60)));
        }

        [Test]
        public void Evaluate_NullCatalogOrProfile_ThrowsArgumentNullException()
        {
            var selection = new TeaSelection("white", "osmanthus", 80, 45);

            Assert.Throws<ArgumentNullException>(() =>
                TeaEvaluator.Evaluate(null, LoadCanonicalProfile(), selection));
            Assert.Throws<ArgumentNullException>(() =>
                TeaEvaluator.Evaluate(LoadCanonicalCatalog(), null, selection));
        }

        [Test]
        public void Load_CanonicalCatalog_ExposesCanonicalUniqueEntriesAndOrderedPoints()
        {
            var catalog = LoadCanonicalCatalog();

            Assert.That(catalog.Bases, Has.Count.EqualTo(4));
            Assert.That(catalog.Addons, Has.Count.EqualTo(4));
            Assert.That(
                catalog.Bases.Select(item => item.Id).Distinct(StringComparer.Ordinal).Count(),
                Is.EqualTo(4));
            Assert.That(
                catalog.Addons.Select(item => item.Id).Distinct(StringComparer.Ordinal).Count(),
                Is.EqualTo(4));
            Assert.That(
                catalog.TemperaturePoints.Select(point => point.Value),
                Is.EqualTo(new[] { 70, 80, 90 }));
            Assert.That(
                catalog.SteepPoints.Select(point => point.Value),
                Is.EqualTo(new[] { 30, 60, 90 }));
        }

        [Test]
        public void Load_SparseAttributeObject_PreservesFractionAndDefaultsMissingFieldsToZero()
        {
            var json = MutateCatalog(
                "bases[0].attributes",
                CatalogMutation.Replace,
                "{\"calm\":1.25}");

            var catalog = TeaCatalog.Load(json);
            var attributes = catalog.Bases.Single(item => item.Id == "longjing").Attributes;

            Assert.That(attributes.calm, Is.EqualTo(1.25f).Within(Tolerance));
            Assert.That(attributes.focus, Is.Zero.Within(Tolerance));
            Assert.That(attributes.balance, Is.Zero.Within(Tolerance));
        }

        [Test]
        public void Load_UnknownBaseAttributeKey_IdentifiesPathAndKey()
        {
            var root = JObject.Parse(TestFiles.Read(CanonicalCatalogPath));
            var focus = (JProperty)root.SelectToken("bases[0].attributes.focus").Parent;
            focus.Replace(new JProperty("foucs", focus.Value.DeepClone()));

            var exception = Assert.Throws<ContentValidationException>(() =>
                TeaCatalog.Load(root.ToString(Formatting.None)));

            Assert.That(exception.Message, Does.Contain("bases[0].attributes.foucs"));
        }

        [Test]
        public void Load_NonNumericPointAttribute_IdentifiesPathAndKey()
        {
            var json = MutateCatalog(
                "temperaturePoints[0].attributes.calm",
                CatalogMutation.Replace,
                "\"not-a-number\"");

            var exception = Assert.Throws<ContentValidationException>(() => TeaCatalog.Load(json));

            Assert.That(
                exception.Message,
                Does.Contain("temperaturePoints[0].attributes.calm"));
        }

        [Test]
        public void Load_DuplicateAddonAttributeKey_IdentifiesPathAndKey()
        {
            var json = TestFiles.Read(CanonicalCatalogPath);
            const string canonicalMember = "\"warm\": 30,";
            const string duplicateMember = "\"warm\": 30, \"warm\": 31,";
            var duplicateJson = json.Replace(canonicalMember, duplicateMember);
            Assert.That(duplicateJson, Is.Not.EqualTo(json), "Canonical duplicate insertion marker missing.");

            var exception = Assert.Throws<ContentValidationException>(() =>
                TeaCatalog.Load(duplicateJson));

            Assert.That(exception.Message, Does.Contain("addons[0].attributes.warm"));
        }

        [TestCase((string)null)]
        [TestCase("")]
        [TestCase(" \r\n\t")]
        [TestCase("{")]
        [TestCase("not-json")]
        [TestCase("[]")]
        public void Load_BlankOrInvalidCatalog_ThrowsContentValidationException(string json)
        {
            Assert.Throws<ContentValidationException>(() => TeaCatalog.Load(json));
        }

        [TestCaseSource(nameof(InvalidCatalogCases))]
        public void Load_MalformedDuplicateOrNullCatalogEntry_ThrowsContentValidationException(
            string path,
            CatalogMutation mutation,
            string replacementJson)
        {
            var json = MutateCatalog(path, mutation, replacementJson);

            Assert.Throws<ContentValidationException>(() => TeaCatalog.Load(json));
        }

        [Test]
        public void Evaluate_DoesNotMutateCatalogOrProfileInputs()
        {
            var catalog = LoadCanonicalCatalog();
            var profile = LoadCanonicalProfile();
            var catalogBefore = Snapshot(catalog);
            var profileBefore = JsonConvert.SerializeObject(profile);

            TeaEvaluator.Evaluate(
                catalog,
                profile,
                new TeaSelection("longjing", "honey", 81, 58));

            Assert.That(Snapshot(catalog), Is.EqualTo(catalogBefore));
            Assert.That(JsonConvert.SerializeObject(profile), Is.EqualTo(profileBefore));
        }

        private static IEnumerable<TestCaseData> InvalidCatalogCases()
        {
            yield return InvalidCatalogCase("Load_TooFewBases_Rejects", "bases[3]", CatalogMutation.Remove);
            yield return InvalidCatalogCase("Load_NullBases_Rejects", "bases", CatalogMutation.Replace, "null");
            yield return InvalidCatalogCase(
                "Load_BlankBaseId_Rejects",
                "bases[0].id",
                CatalogMutation.Replace,
                "\" \"");
            yield return InvalidCatalogCase(
                "Load_DuplicateBaseId_Rejects",
                "bases[1].id",
                CatalogMutation.Replace,
                "\"longjing\"");
            yield return InvalidCatalogCase(
                "Load_NullBaseEntry_Rejects",
                "bases[0]",
                CatalogMutation.Replace,
                "null");
            yield return InvalidCatalogCase(
                "Load_NullBaseAttributes_Rejects",
                "bases[0].attributes",
                CatalogMutation.Replace,
                "null");
            yield return InvalidCatalogCase("Load_TooFewAddons_Rejects", "addons[3]", CatalogMutation.Remove);
            yield return InvalidCatalogCase(
                "Load_DuplicateAddonId_Rejects",
                "addons[1].id",
                CatalogMutation.Replace,
                "\"osmanthus\"");
            yield return InvalidCatalogCase(
                "Load_NullAddonEntry_Rejects",
                "addons[0]",
                CatalogMutation.Replace,
                "null");
            yield return InvalidCatalogCase(
                "Load_UnexpectedTemperaturePoint_Rejects",
                "temperaturePoints[1].value",
                CatalogMutation.Replace,
                "81");
            yield return InvalidCatalogCase(
                "Load_NullTemperaturePoint_Rejects",
                "temperaturePoints[1]",
                CatalogMutation.Replace,
                "null");
            yield return InvalidCatalogCase(
                "Load_UnexpectedSteepPoint_Rejects",
                "steepPoints[2].value",
                CatalogMutation.Replace,
                "89");
            yield return InvalidCatalogCase(
                "Load_NullSteepPoint_Rejects",
                "steepPoints[0]",
                CatalogMutation.Replace,
                "null");
        }

        private static TestCaseData InvalidCatalogCase(
            string name,
            string path,
            CatalogMutation mutation,
            string replacementJson = null)
        {
            return new TestCaseData(path, mutation, replacementJson).SetName(name);
        }

        private static TeaEvaluation EvaluateCanonical(TeaSelection selection)
        {
            return TeaEvaluator.Evaluate(
                LoadCanonicalCatalog(),
                LoadCanonicalProfile(),
                selection);
        }

        private static TeaCatalog LoadCanonicalCatalog()
        {
            return TeaCatalog.Load(TestFiles.Read(CanonicalCatalogPath));
        }

        private static TeaProfileContent LoadCanonicalProfile()
        {
            return Day1ContentLoader.Load(TestFiles.Read(CanonicalDayOnePath)).teaProfile;
        }

        private static TeaProfileContent CreateProfile(TeaRule[] cRules, TeaRule[] bRules)
        {
            return new TeaProfileContent
            {
                ideal = new IdealTea
                {
                    @base = "white",
                    addon = "osmanthus",
                    temperature = new[] { 70, 82 },
                    steep = new[] { 30, 55 }
                },
                grading = new TeaGrading
                {
                    cRules = cRules,
                    bRules = bRules
                }
            };
        }

        private static TeaRule MatchAllRule()
        {
            return new TeaRule
            {
                bases = Array.Empty<string>(),
                addons = Array.Empty<string>(),
                minTemperature = -1,
                minSteep = -1,
                minAttributes = Array.Empty<AttributeThreshold>(),
                maxAttributes = Array.Empty<AttributeThreshold>()
            };
        }

        private static TeaRule RuleForBaseAndAddon(string baseId, string addonId)
        {
            var rule = MatchAllRule();
            rule.bases = new[] { baseId };
            rule.addons = new[] { addonId };
            return rule;
        }

        private static TeaRule UnknownAttributeRule()
        {
            var rule = MatchAllRule();
            rule.minAttributes = new[]
            {
                new AttributeThreshold { id = "future_attribute", value = -1000f }
            };
            return rule;
        }

        private static string MutateCatalog(
            string path,
            CatalogMutation mutation,
            string replacementJson = null)
        {
            var root = JObject.Parse(TestFiles.Read(CanonicalCatalogPath));
            var token = root.SelectToken(path);
            if (token == null)
            {
                throw new InvalidOperationException("Canonical catalog path was not found: " + path);
            }

            if (mutation == CatalogMutation.Remove)
            {
                var property = token.Parent as JProperty;
                if (property != null)
                {
                    property.Remove();
                }
                else
                {
                    token.Remove();
                }
            }
            else
            {
                token.Replace(JToken.Parse(replacementJson));
            }

            return root.ToString(Formatting.None);
        }

        private static string Snapshot(TeaCatalog catalog)
        {
            var sections = new[]
            {
                SnapshotEntries(catalog.Bases),
                SnapshotEntries(catalog.Addons),
                SnapshotPoints(catalog.TemperaturePoints),
                SnapshotPoints(catalog.SteepPoints)
            };
            return string.Join("|", sections);
        }

        private static string SnapshotEntries(IReadOnlyList<TeaCatalogEntry> entries)
        {
            return string.Join(
                ";",
                entries.Select(entry => entry.Id + ":" + Snapshot(entry.Attributes)));
        }

        private static string SnapshotPoints(IReadOnlyList<TeaAttributePoint> points)
        {
            return string.Join(
                ";",
                points.Select(point =>
                    point.Value.ToString(CultureInfo.InvariantCulture) + ":" +
                    Snapshot(point.Attributes)));
        }

        private static string Snapshot(TeaAttributes attributes)
        {
            var values = new[]
            {
                attributes.focus,
                attributes.calm,
                attributes.balance,
                attributes.warm,
                attributes.memory,
                attributes.energy,
                attributes.sweet,
                attributes.comfort,
                attributes.bitter
            };
            return string.Join(
                ",",
                values.Select(value => value.ToString("R", CultureInfo.InvariantCulture)));
        }

        public enum CatalogMutation
        {
            Remove,
            Replace
        }
    }
}
