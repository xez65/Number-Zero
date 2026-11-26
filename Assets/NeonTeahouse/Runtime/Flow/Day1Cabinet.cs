using System;
using System.Collections.Generic;
using System.Linq;
using NeonTeahouse.Content;
using NeonTeahouse.Tea;

namespace NeonTeahouse.Flow
{
    /// <summary>
    /// Which door the shelf was reached from. The web has two separate pages - <c>#cabinetPage</c>
    /// from the menu card (index.html:102, rendered by renderMenuCabinet at main_extended.js:376)
    /// and <c>#cabinetPanel</c> from the backroom hotspot (index.html:237, rendered by renderRecipes
    /// at :1023) - and this build has one panel whose page-dependent strings are swapped per entry,
    /// so the entry has to travel with the data instead of being implied by which page is visible.
    /// </summary>
    public enum Day1CabinetEntry
    {
        Menu,
        Backroom
    }

    /// <summary>
    /// Whether a card is the player's own cup or a recipe the shop already knows. The web does not
    /// store this; it follows from which of the two lists a card was rendered out of, and it is what
    /// the entry's count strings read (:379 and :1027 both take a <c>length</c> per list).
    /// </summary>
    public enum Day1RecipeCardKind
    {
        Custom,
        Ordinary
    }

    /// <summary>
    /// One shelf card, already in the form the view can lay out. Everything here is a value the web
    /// computes inside renderRecipeCard (main_extended.js:1003-1012); the view adds exactly one
    /// string of its own, the <c> · 今日搭配</c> suffix that :1011 appends from the <c>daily</c>
    /// parameter, because that is the only markup decision that depends on which page is drawing.
    /// </summary>
    public sealed class RecipeCardViewData
    {
        public string Title { get; set; }

        public string Description { get; set; }

        public string IngredientText { get; set; }

        public string BrewMeta { get; set; }

        public string[] Effects { get; set; }

        public string ImagePath { get; set; }

        public string ImageAlt { get; set; }

        public bool IsToday { get; set; }

        public Day1RecipeCardKind Kind { get; set; }
    }

    /// <summary>
    /// The tea cabinet's data side: which ordinary recipes are unlocked, and what the shelf lists.
    /// Pure over content + catalog + snapshot, so the web's ordering and fallback rules can be
    /// asserted without a canvas; Day1View only ever lays out what <see cref="Cards"/> returns.
    /// </summary>
    public static class Day1Cabinet
    {
        /// <summary>
        /// visibleOrdinaryRecipes (main_extended.js:1014-1021): the starter list, unioned with the
        /// unlocked recipe of every graded day, then used as a filter over <c>teaData.recipes</c> -
        /// which is the detail that keeps the shelf in tea.json's array order rather than unlock
        /// order, and the Set is what keeps a starter that is also a reward listed once.
        ///
        /// The one adaptation is the loop: the web walks <c>state.dayGrades</c> over four days, and
        /// this build has one day whose grade is <paramref name="snapshot"/>'s own, so the union has
        /// at most one extra id.
        /// </summary>
        public static IReadOnlyList<TeaRecipe> VisibleOrdinaryRecipes(
            Day1Content content,
            TeaCatalog catalog,
            Day1Snapshot snapshot)
        {
            if (content == null)
            {
                throw new ArgumentNullException(nameof(content));
            }

            if (catalog == null)
            {
                throw new ArgumentNullException(nameof(catalog));
            }

            var unlocked = new HashSet<string>(
                catalog.StarterRecipeIds ?? Enumerable.Empty<string>(),
                StringComparer.Ordinal);

            // :1018 asks for the day's unlockedRecipe whenever that day has a grade, including a
            // grade of C; brewing is what writes the grade, so this is the whole condition here.
            if (snapshot != null &&
                !string.IsNullOrEmpty(snapshot.Grade) &&
                !string.IsNullOrWhiteSpace(content.backroom?.unlockedRecipe))
            {
                unlocked.Add(content.backroom.unlockedRecipe);
            }

            return catalog.Recipes
                .Where(recipe => unlocked.Contains(recipe.Id))
                .ToArray();
        }

        /// <summary>
        /// The shelf, in the order both call sites draw it: the player's own cup first, then the
        /// unlocked recipes (main_extended.js:380 and :1026 both write
        /// <c>`${custom}${ordinary}`</c>).
        ///
        /// The web sorts the custom section by descending day (:378, :1025). This build has one day
        /// and therefore at most one custom card, so that sort is the identity and is not
        /// implemented - when Day 2-4 land, the record section becomes a list and this is the place
        /// the comparator goes.
        /// </summary>
        public static IReadOnlyList<RecipeCardViewData> Cards(
            Day1Content content,
            TeaCatalog catalog,
            Day1Snapshot snapshot,
            Day1CabinetEntry entry)
        {
            if (content == null)
            {
                throw new ArgumentNullException(nameof(content));
            }

            if (catalog == null)
            {
                throw new ArgumentNullException(nameof(catalog));
            }

            var cards = new List<RecipeCardViewData>();

            var record = snapshot?.TodayRecipe;
            if (record != null)
            {
                cards.Add(CustomCard(catalog, record, entry,
                    Day1Nights.Of(snapshot)));
            }

            foreach (var recipe in VisibleOrdinaryRecipes(content, catalog, snapshot))
            {
                cards.Add(OrdinaryCard(catalog, recipe));
            }

            return cards;
        }

        /// <summary>
        /// renderRecipeCard for a record the player brewed. The title carries the web's
        /// <c>Day ${day} · </c> prefix (:1024), which both doors write and only the backroom
        /// follows up with the daily marker (:1025 passes <c>Number(day) === state.day</c>, :378
        /// passes nothing, so on the menu page the same card reads without it).
        ///
        /// The night argument is that comparison's other half and it comes from the
        /// caller: Day1Flow's DayNumber constant retired in stage 12 task 7, so Cards
        /// hands in Day1Nights.Of(snapshot) and this method keeps no day of its own.
        /// </summary>
        private static RecipeCardViewData CustomCard(
            TeaCatalog catalog,
            Day1RecipeRecord record,
            Day1CabinetEntry entry,
            int night)
        {
            var baseEntry = ResolveEntry(catalog, record.BaseId);
            var addonEntry = ResolveEntry(catalog, record.AddonId);
            var title = "Day " + record.Day + " · " + record.Name;

            var card = new RecipeCardViewData
            {
                Title = title,
                Description = record.Description,
                IngredientText = IngredientText(record.BaseId, record.AddonId, baseEntry, addonEntry),
                BrewMeta = BrewMeta(record.Temperature, record.SteepSeconds),
                Effects = record.Effects == null
                    ? new string[0]
                    : (string[])record.Effects.Clone(),
                IsToday = entry == Day1CabinetEntry.Backroom && record.Day == night,
                Kind = Day1RecipeCardKind.Custom
            };

            // No own art: a record never carries an image, which is why the player's cup is drawn
            // with the same leaf picture the brewing panel's button uses.
            ApplyArt(card, null, null, baseEntry, addonEntry);
            return card;
        }

        /// <summary>
        /// renderRecipeCard for a recipe that comes out of tea.json. Its effect row is the
        /// hand-written array, quoted verbatim: nothing may "harmonise" it with the computed chips
        /// of the card above it, because the two disagreeing rows are themselves the content (§4-⑤
        /// of the Stage 7 design note).
        /// </summary>
        private static RecipeCardViewData OrdinaryCard(TeaCatalog catalog, TeaRecipe recipe)
        {
            var baseEntry = ResolveEntry(catalog, recipe.BaseId);
            var addonEntry = ResolveEntry(catalog, recipe.AddonId);

            var card = new RecipeCardViewData
            {
                Title = recipe.Name,
                Description = recipe.Description,
                IngredientText = IngredientText(recipe.BaseId, recipe.AddonId, baseEntry, addonEntry),
                BrewMeta = UnlockedMeta,
                Effects = recipe.Effects == null
                    ? new string[0]
                    : recipe.Effects.ToArray(),
                IsToday = false,
                Kind = Day1RecipeCardKind.Ordinary
            };

            ApplyArt(card, recipe.ImagePath, recipe.ImageAlt, baseEntry, addonEntry);
            return card;
        }

        /// <summary>
        /// :1008-1009: the picture is the recipe's own when the data gives it one, otherwise the
        /// base's icon and failing that the addon's; the alt is that art's own alt, or
        /// <c>${recipe.name}配方图</c> - and for a custom card <c>recipe.name</c> is already the
        /// "Day 1 · …" title, because :1025 spreads the record into a fresh object before calling
        /// the builder. The default is unreachable with the shipped data (every base, addon and
        /// recipe has an imageAlt) but an edited tea.json must degrade to a named picture, not a
        /// nameless one.
        /// </summary>
        private static void ApplyArt(
            RecipeCardViewData card,
            string ownImagePath,
            string ownImageAlt,
            TeaCatalogEntry baseEntry,
            TeaCatalogEntry addonEntry)
        {
            var hasOwnArt = !string.IsNullOrWhiteSpace(ownImagePath);
            var art = hasOwnArt ? null : (baseEntry ?? addonEntry);

            card.ImagePath = hasOwnArt ? ownImagePath : art?.ImagePath;

            var alt = hasOwnArt ? ownImageAlt : art?.ImageAlt;
            card.ImageAlt = string.IsNullOrWhiteSpace(alt) ? card.Title + "配方图" : alt;
        }

        /// <summary>
        /// :1007: both names are re-resolved from the stored ids, and an id the data no longer knows
        /// is printed raw rather than dropped, so an old save still reads as a pairing.
        /// </summary>
        private static string IngredientText(
            string baseId,
            string addonId,
            TeaCatalogEntry baseEntry,
            TeaCatalogEntry addonEntry)
        {
            return (baseEntry?.Name ?? baseId) + " + " + (addonEntry?.Name ?? addonId);
        }

        /// <summary>
        /// :1005-1006 resolve a base and an addon from their own lists, and a stored id is only ever
        /// in one of them; asking both is how an id the data no longer knows ends up as a null entry
        /// for the raw-id fallback above and the art fallback below, rather than as an exception.
        /// </summary>
        private static TeaCatalogEntry ResolveEntry(TeaCatalog catalog, string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return null;
            }

            if (catalog.TryGetBase(id, out var entry))
            {
                return entry;
            }

            return catalog.TryGetAddon(id, out entry) ? entry : null;
        }

        /// <summary>
        /// :1010: a card with no temperature prints this instead of an empty meta cell, which is
        /// what every tea.json recipe does. The check is the web's truthiness test, so a stored
        /// temperature of 0 reads as "unlocked recipe" here too.
        /// </summary>
        private const string UnlockedMeta = "已解锁";

        private static string BrewMeta(int temperature, int steepSeconds)
        {
            return temperature == 0
                ? UnlockedMeta
                : temperature + "℃ / " + steepSeconds + "s";
        }
    }
}
