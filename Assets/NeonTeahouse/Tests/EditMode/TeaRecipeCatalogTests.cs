// Stage 7, matrix rows C5 (配方数据) and C6 (配方解锁) - the parsing half.
//
// The Web build reads five recipes out of data/tea.json and shows whichever ones
// data/story.js:8 plus the graded days have unlocked (main_extended.js:1014-1021). This build
// parsed four sections and threw the `recipes` array away with the rest of the file: TeaCatalog
// had no member for it, so nothing could ask what a recipe is.
//
// What these cases pin is the parse contract, not the panel. Two of them are deliberately
// stricter than the browser and say so in their names:
//
//   * `starterRecipes` must exist and every id in it must name a real recipe. The browser would
//     shrug at a typo (a Set membership test that never matches just hides the card), and that is
//     exactly the failure mode this file has guards against everywhere else: one mistyped letter
//     costs one recipe and nobody notices. See the design note's §4-②.
//   * a recipe's base and addon must be registered ids, because the card's ingredient line and
//     its fallback art are both looked up by id (main_extended.js:1005-1008).
using System;
using System.Collections.Generic;
using System.Linq;
using NeonTeahouse.Content;
using NeonTeahouse.Tea;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace NeonTeahouse.Tests
{
    public sealed class TeaRecipeCatalogTests
    {
        private const string CanonicalCatalogPath = "Assets/NeonTeahouse/Data/tea.json";

        /// <summary>
        /// The array order of data/tea.json:176-245, which is also the order the browser
        /// renders in: `teaData.recipes.filter(...)` keeps the source order
        /// (main_extended.js:1020), so unlocking never re-sorts the shelf.
        /// </summary>
        private static readonly string[] CanonicalRecipeOrder =
        {
            "osmanthus_oolong", "honey_black", "mint_longjing", "aged_white", "osmanthus_white"
        };

        [Test]
        public void Load_CanonicalFile_ParsesFiveRecipesInArrayOrder()
        {
            var catalog = LoadCanonical();

            Assert.That(catalog.Recipes, Has.Count.EqualTo(5));
            Assert.That(
                catalog.Recipes.Select(recipe => recipe.Id).ToArray(),
                Is.EqualTo(CanonicalRecipeOrder),
                "the shelf order is the data file's order, not the unlock order");
        }

        [Test]
        public void Load_CanonicalFile_EveryRecipeCarriesTheFieldsTheCardRenders()
        {
            var catalog = LoadCanonical();

            foreach (var recipe in catalog.Recipes)
            {
                Assert.That(recipe.Name, Is.Not.Null.And.Not.Empty, recipe.Id + ".name");
                Assert.That(recipe.BaseId, Is.Not.Null.And.Not.Empty, recipe.Id + ".base");
                Assert.That(recipe.AddonId, Is.Not.Null.And.Not.Empty, recipe.Id + ".addon");
                Assert.That(recipe.Description, Is.Not.Null.And.Not.Empty, recipe.Id + ".desc");
                Assert.That(recipe.ImagePath, Is.Not.Null.And.Not.Empty, recipe.Id + ".image");
                Assert.That(recipe.Effects, Is.Not.Null, recipe.Id + ".effects");

                // The card's ingredient line and its art fallback both resolve by id
                // (main_extended.js:1005-1008), so an id that names nothing would render as
                // the raw id instead of a tea name.
                Assert.That(
                    catalog.Bases.Any(entry => entry.Id == recipe.BaseId),
                    Is.True,
                    recipe.Id + " points at an unknown base " + recipe.BaseId);
                Assert.That(
                    catalog.Addons.Any(entry => entry.Id == recipe.AddonId),
                    Is.True,
                    recipe.Id + " points at an unknown addon " + recipe.AddonId);
            }
        }

        [Test]
        public void Load_CanonicalFile_KeepsTheHandWrittenEffectsAsStringsInOrder()
        {
            var catalog = LoadCanonical();

            // data/tea.json:185-189. These are written by hand and are NOT what the browser
            // computes for the same pair at the default sliders - the design note's §4-⑤ - so
            // they travel as opaque labels and nothing may recompute them.
            Assert.That(
                EffectTexts(catalog, "osmanthus_oolong"),
                Is.EqualTo(new[] { "温暖 +50", "平衡 +30", "记忆 +20" }));
            Assert.That(
                EffectTexts(catalog, "osmanthus_white"),
                Is.EqualTo(new[] { "记忆 +50", "温暖 +30", "冷静 +20" }));
            Assert.That(
                EffectTexts(catalog, "mint_longjing"),
                Is.EqualTo(new[] { "专注 +70", "冷静 +20" }));
        }

        /// <summary>
        /// The image paths are the asset names, verbatim: `assets/tea/recipe-osmanthus-oolong.png`
        /// and the file on disk are the same string, so the scene builder resolves recipe art by
        /// basename and never passes through the underscore-to-hyphen slug the tea icons need
        /// (Day1SceneBuilder.cs:214). Pinning the whole path is what makes that claim testable.
        /// </summary>
        [Test]
        public void Load_CanonicalFile_RecipeImagePathsAreTheAssetBasenamesVerbatim()
        {
            var catalog = LoadCanonical();

            Assert.That(
                catalog.Recipes.Select(recipe => recipe.ImagePath).ToArray(),
                Is.EqualTo(new[]
                {
                    "assets/tea/recipe-osmanthus-oolong.png",
                    "assets/tea/recipe-honey-black.png",
                    "assets/tea/recipe-mint-longjing.png",
                    "assets/tea/recipe-aged-white.png",
                    "assets/tea/recipe-osmanthus-white.png"
                }));
        }

        [Test]
        public void Load_CanonicalFile_ParsesBasesAndAddonsWithTheirDisplayNames()
        {
            var catalog = LoadCanonical();

            // The record card's title is `${base.name} · ${addon.name}` (main_extended.js:985)
            // and the ingredient line re-looks-up both names (:1007), so the cabinet cannot be
            // built without the names the parser used to ignore.
            Assert.That(NameOfBase(catalog, "white"), Is.EqualTo("白茶"));
            Assert.That(NameOfBase(catalog, "longjing"), Is.EqualTo("龙井"));
            Assert.That(NameOfBase(catalog, "oolong"), Is.EqualTo("乌龙"));
            Assert.That(NameOfBase(catalog, "black"), Is.EqualTo("红茶"));
            Assert.That(NameOfAddon(catalog, "osmanthus"), Is.EqualTo("桂花"));
            Assert.That(NameOfAddon(catalog, "aged_peel"), Is.EqualTo("陈皮"));
        }

        [Test]
        public void Load_CanonicalFile_StarterRecipesIsTheWebStoryListsEntry()
        {
            var catalog = LoadCanonical();

            // data/story.js:8 - `starterRecipes: ['mint_longjing']`. This build keeps it in
            // tea.json because tea.json is the only day-independent content file here; the
            // placement is a disclosed difference, the contents are not.
            Assert.That(
                catalog.StarterRecipeIds.ToArray(), Is.EqualTo(new[] { "mint_longjing" }));
        }

        // ------------------------------------------------------------------- rejections

        [Test]
        public void Load_RecipeSectionMissing_IsRejected()
        {
            var root = CanonicalJson();
            root.Remove("recipes");

            Assert.That(
                () => TeaCatalog.Load(ToString(root)),
                Throws.TypeOf<ContentValidationException>());
        }

        [TestCase(4)]
        [TestCase(6)]
        public void Load_RecipeCountIsNotFive_IsRejected(int recipeCount)
        {
            var root = CanonicalJson();
            var recipes = (JArray)root["recipes"];
            while (recipes.Count > recipeCount)
            {
                recipes.RemoveAt(recipes.Count - 1);
            }

            while (recipes.Count < recipeCount)
            {
                recipes.Add(CloneRecipeWithId(recipes[0], "extra_" + recipes.Count));
            }

            Assert.That(
                () => TeaCatalog.Load(ToString(root)),
                Throws.TypeOf<ContentValidationException>(),
                "five recipes is also five recipe sprites; a sixth would ship with no art");
        }

        [Test]
        public void Load_RecipeWithUnknownBase_IsRejected()
        {
            var root = CanonicalJson();
            root["recipes"][0]["base"] = "jasmine";

            Assert.That(
                () => TeaCatalog.Load(ToString(root)),
                Throws.TypeOf<ContentValidationException>()
                    .With.Message.Contains("jasmine"),
                "the ingredient line resolves the base by id, so an unknown id would print id text");
        }

        [Test]
        public void Load_RecipeWithUnknownAddon_IsRejected()
        {
            var root = CanonicalJson();
            root["recipes"][1]["addon"] = "salt";

            Assert.That(
                () => TeaCatalog.Load(ToString(root)),
                Throws.TypeOf<ContentValidationException>()
                    .With.Message.Contains("salt"));
        }

        [Test]
        public void Load_DuplicateRecipeId_IsRejected()
        {
            var root = CanonicalJson();
            root["recipes"][1]["id"] = root["recipes"][0]["id"];

            Assert.That(
                () => TeaCatalog.Load(ToString(root)),
                Throws.TypeOf<ContentValidationException>(),
                "the unlock set is keyed by id, so a duplicate would light up two cards at once");
        }

        [TestCase("id")]
        [TestCase("name")]
        [TestCase("desc")]
        [TestCase("image")]
        public void Load_RecipeWithMissingRequiredString_IsRejected(string field)
        {
            var root = CanonicalJson();

            // The browser's template puts `undefined` straight into the card's text for a key
            // like this; this build would rather not open the shelf at all.
            ((JObject)root["recipes"][2]).Remove(field);

            Assert.That(
                () => TeaCatalog.Load(ToString(root)),
                Throws.TypeOf<ContentValidationException>(),
                field + " is required by the card that renders it");
        }

        [TestCase("name")]
        [TestCase("desc")]
        [TestCase("image")]
        public void Load_RecipeWithBlankRequiredString_IsRejected(string field)
        {
            var root = CanonicalJson();
            root["recipes"][2][field] = "  ";

            Assert.That(
                () => TeaCatalog.Load(ToString(root)),
                Throws.TypeOf<ContentValidationException>(),
                field + " must not be blank");
        }

        [Test]
        public void Load_RecipeEffectsNotAStringArray_IsRejected()
        {
            var root = CanonicalJson();
            root["recipes"][3]["effects"] = new JArray
            {
                new JObject { ["label"] = "温暖" },
            };

            Assert.That(
                () => TeaCatalog.Load(ToString(root)),
                Throws.TypeOf<ContentValidationException>(),
                "an object in the effects list would render as [object Object] in the browser");
        }

        [Test]
        public void Load_RecipeWithoutEffects_IsRejected()
        {
            var root = CanonicalJson();
            ((JObject)root["recipes"][4]).Remove("effects");

            Assert.That(
                () => TeaCatalog.Load(ToString(root)),
                Throws.TypeOf<ContentValidationException>(),
                "the browser would render an empty chip row; this build requires the key so a " +
                "recipe cannot lose its effects by a stray delete");
        }

        [Test]
        public void Load_StarterRecipesKeyMissing_IsRejected()
        {
            var root = CanonicalJson();
            root.Remove("starterRecipes");

            Assert.That(
                () => TeaCatalog.Load(ToString(root)),
                Throws.TypeOf<ContentValidationException>(),
                "a silently empty starter list means a fresh game shows an empty shelf");
        }

        [Test]
        public void Load_StarterRecipeIdThatIsNotARecipe_IsRejected()
        {
            var root = CanonicalJson();
            root["starterRecipes"] = new JArray { "mint_longjin" };

            Assert.That(
                () => TeaCatalog.Load(ToString(root)),
                Throws.TypeOf<ContentValidationException>()
                    .With.Message.Contains("mint_longjin"),
                "one mistyped letter must not cost a recipe in silence");
        }

        [Test]
        public void Load_StarterRecipeIdsMustBeStrings()
        {
            var root = CanonicalJson();
            root["starterRecipes"] = new JArray { 0 };

            Assert.That(
                () => TeaCatalog.Load(ToString(root)),
                Throws.TypeOf<ContentValidationException>());
        }

        [Test]
        public void Load_DuplicateStarterRecipeId_IsRejected()
        {
            var root = CanonicalJson();
            root["starterRecipes"] = new JArray { "mint_longjing", "mint_longjing" };

            Assert.That(
                () => TeaCatalog.Load(ToString(root)),
                Throws.TypeOf<ContentValidationException>());
        }

        [Test]
        public void Load_EmptyStarterList_IsAccepted()
        {
            var root = CanonicalJson();
            root["starterRecipes"] = new JArray();

            var catalog = TeaCatalog.Load(ToString(root));

            Assert.That(catalog.StarterRecipeIds, Is.Empty,
                "starting with nothing is a content decision, not a parse error");
        }

        // --------------------------------------------------------------------- fixtures

        private static TeaCatalog LoadCanonical()
        {
            return TeaCatalog.Load(TestFiles.Read(CanonicalCatalogPath));
        }

        private static JObject CanonicalJson()
        {
            return JObject.Parse(TestFiles.Read(CanonicalCatalogPath));
        }

        private static string ToString(JToken token)
        {
            return token.ToString(Formatting.None);
        }

        private static string[] EffectTexts(TeaCatalog catalog, string recipeId)
        {
            return Recipe(catalog, recipeId).Effects.ToArray();
        }

        private static TeaRecipe Recipe(TeaCatalog catalog, string recipeId)
        {
            var match = catalog.Recipes
                .FirstOrDefault(recipe => recipe.Id == recipeId);
            Assert.That(match, Is.Not.Null, "no recipe " + recipeId + " in " + CanonicalCatalogPath);
            return match;
        }

        private static string NameOfBase(TeaCatalog catalog, string id)
        {
            return NameOf(catalog.Bases, id);
        }

        private static string NameOfAddon(TeaCatalog catalog, string id)
        {
            return NameOf(catalog.Addons, id);
        }

        private static string NameOf(
            IReadOnlyList<TeaCatalogEntry> entries,
            string id)
        {
            var match = entries.FirstOrDefault(entry => entry.Id == id);
            Assert.That(match, Is.Not.Null, "no entry " + id);
            return match.Name;
        }

        private static JObject CloneRecipeWithId(JToken source, string id)
        {
            var copy = (JObject)source.DeepClone();
            copy["id"] = id;
            return copy;
        }
    }
}
