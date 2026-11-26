using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Xml;
using NeonTeahouse.Content;
using UnityEngine;

namespace NeonTeahouse.Tea
{
    /// <summary>
    /// The nine tea attributes, carried in the order the data file wrote them.
    ///
    /// Two properties here exist because of what Stage 7 put on screen. The values are
    /// <c>double</c> because the cabinet card is the first place the accumulation becomes text:
    /// with single precision the displayed integer differs from the browser's on 64 of the
    /// 20,496 reachable combinations (see
    /// tmp/day1-stage7-tea-cabinet-20260922/web-effects-truth-fullspace-stage7.txt). And
    /// <see cref="KeyOrder"/> exists because the web's chips are <c>Object.entries</c> of a plain
    /// JS object, whose key order is the member order of the four sources as they are accumulated
    /// (main_extended.js:856-857) - walking the nine fields in declaration order instead changes
    /// the order on 20,308 of them, so the order has to travel with the values.
    /// </summary>
    public sealed class TeaAttributes
    {
        /// <summary>
        /// The nine attribute ids in the order TeaAttributes declares its fields. Only ever used
        /// to index values; the web's chip order never comes from it (that is the whole point of
        /// <see cref="KeyOrder"/>), and the probe counts the difference.
        /// </summary>
        internal static readonly string[] FieldIds =
        {
            "focus", "calm", "balance", "warm", "memory", "energy", "sweet", "comfort", "bitter"
        };

        public readonly double focus;
        public readonly double calm;
        public readonly double balance;
        public readonly double warm;
        public readonly double memory;
        public readonly double energy;
        public readonly double sweet;
        public readonly double comfort;
        public readonly double bitter;

        private readonly string[] keyOrder;

        internal TeaAttributes(
            double focus,
            double calm,
            double balance,
            double warm,
            double memory,
            double energy,
            double sweet,
            double comfort,
            double bitter,
            IEnumerable<string> keyOrder)
        {
            this.focus = focus;
            this.calm = calm;
            this.balance = balance;
            this.warm = warm;
            this.memory = memory;
            this.energy = energy;
            this.sweet = sweet;
            this.comfort = comfort;
            this.bitter = bitter;
            this.keyOrder = (keyOrder ?? Array.Empty<string>()).ToArray();
        }

        /// <summary>
        /// The attribute ids in accumulation order, which is the order the browser's chips come out
        /// in. Members the data file never wrote are absent, exactly as they are absent from the
        /// JS object, so a caller must never read the nine fields "for free" off this list.
        /// </summary>
        public IReadOnlyList<string> KeyOrder => keyOrder;

        public double Get(string id)
        {
            switch (id)
            {
                case "focus":
                    return focus;
                case "calm":
                    return calm;
                case "balance":
                    return balance;
                case "warm":
                    return warm;
                case "memory":
                    return memory;
                case "energy":
                    return energy;
                case "sweet":
                    return sweet;
                case "comfort":
                    return comfort;
                case "bitter":
                    return bitter;
                default:
                    throw new ContentValidationException(
                        "Unknown tea attribute id: " + (id ?? "<null>") + ".");
            }
        }

        /// <summary>
        /// The web's accumulation loop (main_extended.js:857): every key of the right-hand source
        /// joins the object at the end if it is new and adds onto what is already there otherwise.
        /// </summary>
        internal static TeaAttributes Add(TeaAttributes left, TeaAttributes right)
        {
            return Combine(left, right, (lower, upper) => lower + upper);
        }

        /// <summary>
        /// The web's interpolation loop (main.js:162 / main_extended.js:798-811): the key set is the
        /// union of the two bracketing points, lower's order first, and every key is lerped -
        /// including one only the lower point has, which is why this cannot shortcut to
        /// "carry the untouched fields over".
        /// </summary>
        internal static TeaAttributes Lerp(
            TeaAttributes lower,
            TeaAttributes upper,
            double ratio)
        {
            return Combine(lower, upper, (from, to) => from + ((to - from) * ratio));
        }

        internal TeaAttributes Copy()
        {
            return new TeaAttributes(
                focus,
                calm,
                balance,
                warm,
                memory,
                energy,
                sweet,
                comfort,
                bitter,
                keyOrder);
        }

        private static TeaAttributes Combine(
            TeaAttributes left,
            TeaAttributes right,
            Func<double, double, double> combine)
        {
            var keys = new List<string>(left.keyOrder);
            for (var index = 0; index < right.keyOrder.Length; index++)
            {
                if (!keys.Contains(right.keyOrder[index]))
                {
                    keys.Add(right.keyOrder[index]);
                }
            }

            var values = new double[FieldIds.Length];
            for (var index = 0; index < FieldIds.Length; index++)
            {
                values[index] = combine(
                    left.ValueAt(FieldIds[index]),
                    right.ValueAt(FieldIds[index]));
            }

            return FromValues(values, keys);
        }

        /// <summary>
        /// Reads a field by id without going through <see cref="Get"/>, so a key that is not in this
        /// object's own member list still reads as the 0 it holds rather than throwing.
        /// </summary>
        private double ValueAt(string id)
        {
            switch (id)
            {
                case "focus":
                    return focus;
                case "calm":
                    return calm;
                case "balance":
                    return balance;
                case "warm":
                    return warm;
                case "memory":
                    return memory;
                case "energy":
                    return energy;
                case "sweet":
                    return sweet;
                case "comfort":
                    return comfort;
                case "bitter":
                    return bitter;
                default:
                    return 0d;
            }
        }

        private static TeaAttributes FromValues(double[] values, IEnumerable<string> keyOrder)
        {
            var byId = new Dictionary<string, double>(StringComparer.Ordinal);
            for (var index = 0; index < FieldIds.Length; index++)
            {
                byId[FieldIds[index]] = values[index];
            }

            return new TeaAttributes(
                byId["focus"],
                byId["calm"],
                byId["balance"],
                byId["warm"],
                byId["memory"],
                byId["energy"],
                byId["sweet"],
                byId["comfort"],
                byId["bitter"],
                keyOrder);
        }
    }

    /// <summary>
    /// One tea base or one addon. The three display fields used to be dropped on the floor by the
    /// parser; the cabinet needs them because the record card's title is
    /// <c>${base.name} · ${addon.name}</c>, its ingredient line re-resolves both names by id, and a
    /// player's own brew has no picture of its own so it falls back to the base's icon and alt text
    /// (main_extended.js:985, :1005-1009).
    /// </summary>
    public sealed class TeaCatalogEntry
    {
        internal TeaCatalogEntry(
            string id,
            string name,
            string imagePath,
            string imageAlt,
            TeaAttributes attributes)
        {
            Id = id;
            Name = name;
            ImagePath = imagePath;
            ImageAlt = imageAlt;
            Attributes = attributes;
        }

        public string Id { get; }

        public string Name { get; }

        public string ImagePath { get; }

        public string ImageAlt { get; }

        public TeaAttributes Attributes { get; }
    }

    /// <summary>
    /// One entry of the tea.json <c>recipes</c> section - a preset the shelf lists, never something
    /// the player brewed. Its <see cref="Effects"/> is the data file's own hand-written list, which
    /// is deliberately not what the accumulation pipeline says about the same pair
    /// (design-stage7.md §4-⑤), so nothing may recompute it.
    /// </summary>
    public sealed class TeaRecipe
    {
        internal TeaRecipe(
            string id,
            string name,
            string baseId,
            string addonId,
            string description,
            string imagePath,
            string imageAlt,
            string[] effects)
        {
            Id = id;
            Name = name;
            BaseId = baseId;
            AddonId = addonId;
            Description = description;
            ImagePath = imagePath;
            ImageAlt = imageAlt;
            Effects = effects;
        }

        public string Id { get; }

        public string Name { get; }

        public string BaseId { get; }

        public string AddonId { get; }

        public string Description { get; }

        public string ImagePath { get; }

        public string ImageAlt { get; }

        public IReadOnlyList<string> Effects { get; }
    }

    public sealed class TeaAttributePoint
    {
        internal TeaAttributePoint(int value, TeaAttributes attributes)
        {
            Value = value;
            Attributes = attributes;
        }

        public int Value { get; }

        public TeaAttributes Attributes { get; }
    }

    public sealed class TeaCatalog
    {
        private const int RequiredEntryCount = 4;
        private const int RequiredRecipeCount = 5;

        private static readonly int[] RequiredTemperatureValues = { 70, 80, 90 };
        private static readonly int[] RequiredSteepValues = { 30, 60, 90 };

        private readonly ReadOnlyCollection<TeaCatalogEntry> bases;
        private readonly ReadOnlyCollection<TeaCatalogEntry> addons;
        private readonly ReadOnlyCollection<TeaAttributePoint> temperaturePoints;
        private readonly ReadOnlyCollection<TeaAttributePoint> steepPoints;
        private readonly ReadOnlyCollection<TeaRecipe> recipes;
        private readonly ReadOnlyCollection<string> starterRecipeIds;

        private TeaCatalog(
            TeaCatalogEntry[] bases,
            TeaCatalogEntry[] addons,
            TeaAttributePoint[] temperaturePoints,
            TeaAttributePoint[] steepPoints,
            TeaRecipe[] recipes,
            string[] starterRecipeIds)
        {
            this.bases = Array.AsReadOnly(bases);
            this.addons = Array.AsReadOnly(addons);
            this.temperaturePoints = Array.AsReadOnly(temperaturePoints);
            this.steepPoints = Array.AsReadOnly(steepPoints);
            this.recipes = Array.AsReadOnly(recipes);
            this.starterRecipeIds = Array.AsReadOnly(starterRecipeIds);
        }

        public IReadOnlyList<TeaCatalogEntry> Bases => bases;

        public IReadOnlyList<TeaCatalogEntry> Addons => addons;

        public IReadOnlyList<TeaAttributePoint> TemperaturePoints => temperaturePoints;

        public IReadOnlyList<TeaAttributePoint> SteepPoints => steepPoints;

        /// <summary>
        /// The preset recipes in tea.json's array order, which is the order the shelf lists them in:
        /// the web filters <c>teaData.recipes</c> rather than sorting the unlocked set
        /// (main_extended.js:1020), so unlocking never re-orders the panel.
        /// </summary>
        public IReadOnlyList<TeaRecipe> Recipes => recipes;

        /// <summary>
        /// The recipes a fresh game already lists. The web keeps this in data/story.js:8
        /// (<c>starterRecipes</c>); this build has no per-day story file, so it lives in tea.json
        /// next to the recipes it names. That placement is a disclosed difference, the contents are
        /// not, and <see cref="Load"/> requires the key so a typo cannot empty the shelf silently.
        /// </summary>
        public IReadOnlyList<string> StarterRecipeIds => starterRecipeIds;

        public static TeaCatalog Load(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                throw new ContentValidationException("Tea catalog JSON must not be blank.");
            }

            var jsonRoot = ReadJsonShape(json);
            var baseKeyOrders = ValidateAttributeObjectShapes(
                jsonRoot,
                "bases",
                RequiredEntryCount);
            var addonKeyOrders = ValidateAttributeObjectShapes(
                jsonRoot,
                "addons",
                RequiredEntryCount);
            var temperatureKeyOrders = ValidateAttributeObjectShapes(
                jsonRoot,
                "temperaturePoints",
                RequiredTemperatureValues.Length);
            var steepKeyOrders = ValidateAttributeObjectShapes(
                jsonRoot,
                "steepPoints",
                RequiredSteepValues.Length);
            var recipeShapes = ValidateRecipeShapes(jsonRoot);

            TeaCatalogDto content;
            try
            {
                content = JsonUtility.FromJson<TeaCatalogDto>(json);
            }
            catch (Exception exception)
            {
                throw new ContentValidationException("Tea catalog JSON is invalid.", exception);
            }

            if (content == null)
            {
                throw new ContentValidationException("Tea catalog JSON is invalid.");
            }

            var catalogBases = BuildEntries(
                content.bases,
                baseKeyOrders,
                "bases");
            var catalogAddons = BuildEntries(
                content.addons,
                addonKeyOrders,
                "addons");
            var catalogTemperaturePoints = BuildPoints(
                content.temperaturePoints,
                temperatureKeyOrders,
                RequiredTemperatureValues,
                "temperaturePoints");
            var catalogSteepPoints = BuildPoints(
                content.steepPoints,
                steepKeyOrders,
                RequiredSteepValues,
                "steepPoints");
            var catalogRecipes = BuildRecipes(
                content.recipes,
                recipeShapes,
                catalogBases,
                catalogAddons);
            var catalogStarters = BuildStarterRecipeIds(jsonRoot, catalogRecipes);

            return new TeaCatalog(
                catalogBases,
                catalogAddons,
                catalogTemperaturePoints,
                catalogSteepPoints,
                catalogRecipes,
                catalogStarters);
        }

        public TeaAttributes InterpolateTemperature(int temperature)
        {
            return Interpolate(temperaturePoints, temperature);
        }

        public TeaAttributes InterpolateSteep(int steepSeconds)
        {
            return Interpolate(steepPoints, steepSeconds);
        }

        /// <summary>
        /// The whole attribute pipeline in one call: base + addon + interpolated temperature +
        /// interpolated steep, accumulated in that order. <see cref="TeaEvaluator.Evaluate"/> calls
        /// this and nothing else reads the four sources directly, which is what makes the letter on
        /// the feedback panel and the chips on the cabinet card come from the same arithmetic -
        /// TeaEffectChipsTests' Evaluate_And_Accumulate_AreTheSameWalk pins it.
        /// </summary>
        public TeaAttributes Accumulate(
            string baseId,
            string addonId,
            int temperature,
            int steepSeconds)
        {
            if (!TryGetBase(baseId, out var selectedBase))
            {
                throw new ArgumentException(
                    "Unknown tea base id: " + (baseId ?? "<null>") + ".", nameof(baseId));
            }

            if (!TryGetAddon(addonId, out var selectedAddon))
            {
                throw new ArgumentException(
                    "Unknown tea addon id: " + (addonId ?? "<null>") + ".", nameof(addonId));
            }

            var attributes = TeaAttributes.Add(selectedBase.Attributes, selectedAddon.Attributes);
            attributes = TeaAttributes.Add(
                attributes,
                InterpolateTemperature(temperature));
            attributes = TeaAttributes.Add(
                attributes,
                InterpolateSteep(steepSeconds));
            return attributes;
        }

        internal bool TryGetBase(string id, out TeaCatalogEntry entry)
        {
            return TryGetEntry(bases, id, out entry);
        }

        internal bool TryGetAddon(string id, out TeaCatalogEntry entry)
        {
            return TryGetEntry(addons, id, out entry);
        }

        internal bool TryGetRecipe(string id, out TeaRecipe recipe)
        {
            for (var index = 0; index < recipes.Count; index++)
            {
                if (string.Equals(recipes[index].Id, id, StringComparison.Ordinal))
                {
                    recipe = recipes[index];
                    return true;
                }
            }

            recipe = null;
            return false;
        }

        private static TeaCatalogEntry[] BuildEntries(
            TeaCatalogEntryDto[] source,
            string[][] keyOrders,
            string fieldName)
        {
            if (source == null || source.Length != RequiredEntryCount)
            {
                throw new ContentValidationException(
                    fieldName + " must contain exactly four entries.");
            }

            var result = new TeaCatalogEntry[source.Length];
            var ids = new HashSet<string>(StringComparer.Ordinal);
            for (var index = 0; index < source.Length; index++)
            {
                var indexedField = fieldName + "[" + index + "]";
                var item = source[index];
                if (item == null)
                {
                    throw new ContentValidationException(indexedField + " must be an object.");
                }

                if (string.IsNullOrWhiteSpace(item.id))
                {
                    throw new ContentValidationException(indexedField + ".id must not be blank.");
                }

                if (!ids.Add(item.id))
                {
                    throw new ContentValidationException(
                        fieldName + " contains a duplicate id: " + item.id + ".");
                }

                result[index] = new TeaCatalogEntry(
                    item.id,
                    item.name,
                    item.image,
                    item.imageAlt,
                    BuildAttributes(
                        item.attributes,
                        keyOrders[index],
                        indexedField + ".attributes"));
            }

            return result;
        }

        private static TeaAttributePoint[] BuildPoints(
            TeaAttributePointDto[] source,
            string[][] keyOrders,
            int[] expectedValues,
            string fieldName)
        {
            if (source == null || source.Length != expectedValues.Length)
            {
                throw new ContentValidationException(
                    fieldName + " must contain exactly three entries.");
            }

            var result = new TeaAttributePoint[source.Length];
            for (var index = 0; index < source.Length; index++)
            {
                var indexedField = fieldName + "[" + index + "]";
                var point = source[index];
                if (point == null)
                {
                    throw new ContentValidationException(indexedField + " must be an object.");
                }

                if (point.value != expectedValues[index])
                {
                    throw new ContentValidationException(
                        fieldName + " must use the canonical ordered point values.");
                }

                result[index] = new TeaAttributePoint(
                    point.value,
                    BuildAttributes(
                        point.attributes,
                        keyOrders[index],
                        indexedField + ".attributes"));
            }

            return result;
        }

        private static XmlElement ReadJsonShape(string json)
        {
            XmlDocument document;
            try
            {
                var bytes = Encoding.UTF8.GetBytes(json);
                using (var reader = JsonReaderWriterFactory.CreateJsonReader(
                           bytes,
                           XmlDictionaryReaderQuotas.Max))
                {
                    document = new XmlDocument();
                    document.Load(reader);
                }
            }
            catch (Exception exception)
            {
                throw new ContentValidationException("Tea catalog JSON is invalid.", exception);
            }

            var root = document.DocumentElement;
            if (root == null ||
                !string.Equals(root.GetAttribute("type"), "object", StringComparison.Ordinal))
            {
                throw new ContentValidationException("Tea catalog JSON must describe an object.");
            }

            return root;
        }

        /// <summary>
        /// Validates one of the four attribute-bearing arrays and hands back the JSON member order
        /// of every entry's attributes object. The order is the point: it is what the browser's
        /// <c>Object.entries</c> iterates, and JsonUtility flattens a member's absence and a member
        /// it never saw in order, so only the shape reader can report it.
        /// </summary>
        private static string[][] ValidateAttributeObjectShapes(
            XmlElement root,
            string arrayName,
            int expectedCount)
        {
            var array = RequireJsonChild(root, arrayName, "array", arrayName);
            var entries = RequireJsonArrayElements(array, expectedCount, arrayName);
            var keyOrders = new string[entries.Length][];
            for (var index = 0; index < entries.Length; index++)
            {
                var fieldName = arrayName + "[" + index + "].attributes";
                var attributes = RequireJsonChild(
                    entries[index],
                    "attributes",
                    "object",
                    fieldName);
                keyOrders[index] = ValidateAttributeMembers(attributes, fieldName);
            }

            return keyOrders;
        }

        private static string[] ValidateAttributeMembers(
            XmlElement attributes,
            string fieldName)
        {
            var keys = new List<string>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (XmlNode child in attributes.ChildNodes)
            {
                var member = child as XmlElement;
                if (member == null)
                {
                    continue;
                }

                var memberName = member.LocalName;
                var memberPath = fieldName + "." + memberName;
                if (!IsKnownAttribute(memberName))
                {
                    throw new ContentValidationException(
                        memberPath + " is not a recognized tea attribute.");
                }

                if (!seen.Add(memberName))
                {
                    throw new ContentValidationException(
                        memberPath + " must not be duplicated.");
                }

                if (!string.Equals(
                        member.GetAttribute("type"),
                        "number",
                        StringComparison.Ordinal))
                {
                    throw new ContentValidationException(
                        memberPath + " must be a JSON number.");
                }

                keys.Add(memberName);
            }

            return keys.ToArray();
        }

        /// <summary>
        /// Shape-checks the <c>recipes</c> array before any value is read from it. Everything here
        /// is a rule the browser does not have - it would print <c>undefined</c> into the card - and
        /// the reason this build is stricter is the one the whole file already follows: a content
        /// typo that only changes one card's text is invisible, so it has to fail at load.
        /// </summary>
        private static XmlElement[] ValidateRecipeShapes(XmlElement root)
        {
            var array = RequireJsonChild(root, "recipes", "array", "recipes");
            var entries = RequireJsonArrayElements(array, RequiredRecipeCount, "recipes");
            for (var index = 0; index < entries.Length; index++)
            {
                var fieldName = "recipes[" + index + "]";
                RequireJsonString(entries[index], "id", fieldName);
                RequireJsonString(entries[index], "name", fieldName);
                RequireJsonString(entries[index], "base", fieldName);
                RequireJsonString(entries[index], "addon", fieldName);
                RequireJsonString(entries[index], "desc", fieldName);
                RequireJsonString(entries[index], "image", fieldName);

                var effects = RequireJsonChild(
                    entries[index],
                    "effects",
                    "array",
                    fieldName + ".effects");
                RequireJsonStringElements(effects, fieldName + ".effects");
            }

            return entries;
        }

        private static string[] BuildStarterRecipeIds(
            XmlElement root,
            TeaRecipe[] recipes)
        {
            var array = RequireJsonChild(root, "starterRecipes", "array", "starterRecipes");
            var ids = RequireJsonStringElements(array, "starterRecipes");
            var seen = new HashSet<string>(StringComparer.Ordinal);
            for (var index = 0; index < ids.Length; index++)
            {
                if (!seen.Add(ids[index]))
                {
                    throw new ContentValidationException(
                        "starterRecipes contains a duplicate id: " + ids[index] + ".");
                }

                var isKnown = recipes.Any(recipe =>
                    string.Equals(recipe.Id, ids[index], StringComparison.Ordinal));
                if (!isKnown)
                {
                    throw new ContentValidationException(
                        "starterRecipes names a recipe that does not exist: " + ids[index] + ".");
                }
            }

            return ids;
        }

        private static TeaRecipe[] BuildRecipes(
            TeaRecipeDto[] source,
            XmlElement[] shapes,
            TeaCatalogEntry[] bases,
            TeaCatalogEntry[] addons)
        {
            if (source == null || source.Length != RequiredRecipeCount)
            {
                throw new ContentValidationException(
                    "recipes must contain exactly " + RequiredRecipeCount + " entries.");
            }

            var result = new TeaRecipe[source.Length];
            var ids = new HashSet<string>(StringComparer.Ordinal);
            for (var index = 0; index < source.Length; index++)
            {
                var fieldName = "recipes[" + index + "]";
                var item = source[index];
                if (item == null)
                {
                    throw new ContentValidationException(fieldName + " must be an object.");
                }

                if (!ids.Add(item.id))
                {
                    throw new ContentValidationException(
                        "recipes contains a duplicate id: " + item.id + ".");
                }

                // The shape pass already required these to exist and be non-blank strings; this is
                // the same rule read off the values JsonUtility produced, kept so the two paths
                // cannot disagree about what a recipe is.
                RequireText(item.id, fieldName + ".id");
                RequireText(item.name, fieldName + ".name");
                RequireText(item.desc, fieldName + ".desc");
                RequireText(item.image, fieldName + ".image");
                RequireText(item.@base, fieldName + ".base");
                RequireText(item.addon, fieldName + ".addon");

                // The ingredient line and the art fallback both resolve the pair by id
                // (main_extended.js:1005-1008), so an id that names nothing would print itself.
                if (!bases.Any(entry =>
                        string.Equals(entry.Id, item.@base, StringComparison.Ordinal)))
                {
                    throw new ContentValidationException(
                        fieldName + ".base is not a known tea base: " + item.@base + ".");
                }

                if (!addons.Any(entry =>
                        string.Equals(entry.Id, item.addon, StringComparison.Ordinal)))
                {
                    throw new ContentValidationException(
                        fieldName + ".addon is not a known tea addon: " + item.addon + ".");
                }

                result[index] = new TeaRecipe(
                    item.id,
                    item.name,
                    item.@base,
                    item.addon,
                    item.desc,
                    item.image,
                    item.imageAlt,
                    item.effects ?? Array.Empty<string>());
            }

            return result;
        }

        private static void RequireText(string value, string fieldName)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new ContentValidationException(fieldName + " must not be blank.");
            }
        }

        private static XmlElement RequireJsonString(
            XmlElement parent,
            string childName,
            string fieldName)
        {
            var element = RequireJsonChild(
                parent,
                childName,
                "string",
                fieldName + "." + childName);
            if (string.IsNullOrWhiteSpace(element.InnerText))
            {
                throw new ContentValidationException(
                    fieldName + "." + childName + " must not be blank.");
            }

            return element;
        }

        private static string[] RequireJsonStringElements(
            XmlElement array,
            string fieldName)
        {
            var values = new List<string>();
            foreach (XmlNode child in array.ChildNodes)
            {
                var element = child as XmlElement;
                if (element == null)
                {
                    continue;
                }

                if (!string.Equals(
                        element.GetAttribute("type"),
                        "string",
                        StringComparison.Ordinal))
                {
                    throw new ContentValidationException(
                        fieldName + " entries must be JSON strings.");
                }

                values.Add(element.InnerText);
            }

            return values.ToArray();
        }

        private static bool IsKnownAttribute(string id)
        {
            switch (id)
            {
                case "focus":
                case "calm":
                case "balance":
                case "warm":
                case "memory":
                case "energy":
                case "sweet":
                case "comfort":
                case "bitter":
                    return true;
                default:
                    return false;
            }
        }

        private static XmlElement RequireJsonChild(
            XmlElement parent,
            string childName,
            string expectedType,
            string fieldName)
        {
            foreach (XmlNode child in parent.ChildNodes)
            {
                var element = child as XmlElement;
                if (element == null ||
                    !string.Equals(element.LocalName, childName, StringComparison.Ordinal))
                {
                    continue;
                }

                if (string.Equals(
                        element.GetAttribute("type"),
                        expectedType,
                        StringComparison.Ordinal))
                {
                    return element;
                }

                break;
            }

            throw new ContentValidationException(
                fieldName + " is required and must be a JSON " + expectedType + ".");
        }

        private static XmlElement[] RequireJsonArrayElements(
            XmlElement array,
            int expectedCount,
            string fieldName)
        {
            var elements = new List<XmlElement>();
            foreach (XmlNode child in array.ChildNodes)
            {
                var element = child as XmlElement;
                if (element == null)
                {
                    continue;
                }

                if (!string.Equals(
                        element.GetAttribute("type"),
                        "object",
                        StringComparison.Ordinal))
                {
                    throw new ContentValidationException(
                        fieldName + " entries must be JSON objects.");
                }

                elements.Add(element);
            }

            if (elements.Count != expectedCount)
            {
                throw new ContentValidationException(
                    fieldName + " must contain exactly " + expectedCount + " entries.");
            }

            return elements.ToArray();
        }

        private static TeaAttributes BuildAttributes(
            TeaAttributesDto source,
            string[] keyOrder,
            string fieldName)
        {
            if (source == null)
            {
                throw new ContentValidationException(fieldName + " must be an object.");
            }

            ValidateFinite(source.focus, fieldName + ".focus");
            ValidateFinite(source.calm, fieldName + ".calm");
            ValidateFinite(source.balance, fieldName + ".balance");
            ValidateFinite(source.warm, fieldName + ".warm");
            ValidateFinite(source.memory, fieldName + ".memory");
            ValidateFinite(source.energy, fieldName + ".energy");
            ValidateFinite(source.sweet, fieldName + ".sweet");
            ValidateFinite(source.comfort, fieldName + ".comfort");
            ValidateFinite(source.bitter, fieldName + ".bitter");

            return new TeaAttributes(
                source.focus,
                source.calm,
                source.balance,
                source.warm,
                source.memory,
                source.energy,
                source.sweet,
                source.comfort,
                source.bitter,
                keyOrder);
        }

        private static void ValidateFinite(double value, string fieldName)
        {
            if (double.IsNaN(value) || double.IsInfinity(value))
            {
                throw new ContentValidationException(fieldName + " must be finite.");
            }
        }

        private static TeaAttributes Interpolate(
            IReadOnlyList<TeaAttributePoint> points,
            int value)
        {
            if (value <= points[0].Value)
            {
                return points[0].Attributes.Copy();
            }

            var lastPoint = points[points.Count - 1];
            if (value >= lastPoint.Value)
            {
                return lastPoint.Attributes.Copy();
            }

            for (var upperIndex = 1; upperIndex < points.Count; upperIndex++)
            {
                var upper = points[upperIndex];
                if (value > upper.Value)
                {
                    continue;
                }

                var lower = points[upperIndex - 1];
                var ratio = (double)(value - lower.Value) / (upper.Value - lower.Value);
                return TeaAttributes.Lerp(lower.Attributes, upper.Attributes, ratio);
            }

            throw new InvalidOperationException("Tea catalog point interpolation failed.");
        }

        private static bool TryGetEntry(
            IReadOnlyList<TeaCatalogEntry> entries,
            string id,
            out TeaCatalogEntry entry)
        {
            for (var index = 0; index < entries.Count; index++)
            {
                var candidate = entries[index];
                if (string.Equals(candidate.Id, id, StringComparison.Ordinal))
                {
                    entry = candidate;
                    return true;
                }
            }

            entry = null;
            return false;
        }

        [Serializable]
        private sealed class TeaCatalogDto
        {
            public TeaCatalogEntryDto[] bases;
            public TeaCatalogEntryDto[] addons;
            public TeaAttributePointDto[] temperaturePoints;
            public TeaAttributePointDto[] steepPoints;
            public TeaRecipeDto[] recipes;
        }

        [Serializable]
        private sealed class TeaCatalogEntryDto
        {
            public string id;
            public string name;
            public string image;
            public string imageAlt;
            public TeaAttributesDto attributes;
        }

        [Serializable]
        private sealed class TeaAttributePointDto
        {
            public int value;
            public TeaAttributesDto attributes;
        }

        [Serializable]
        private sealed class TeaRecipeDto
        {
            public string id;
            public string name;
            // JsonUtility maps a leading '@' away, so this reads the JSON member "base" - the
            // same spelling IdealTea uses in Day1Content.cs.
            public string @base;
            public string addon;
            public string desc;
            public string image;
            public string imageAlt;
            public string[] effects;
        }

        /// <summary>
        /// The read side stays <c>float</c> on purpose: JsonUtility's handling of <c>double</c>
        /// members is not something this build verifies, and every attribute literal tea.json
        /// ships is an integer, which float represents exactly, so nothing is lost before the value
        /// is widened in <see cref="BuildAttributes"/>. The double requirement is on the model and
        /// the arithmetic, not on the parser's field type.
        /// </summary>
        [Serializable]
        private sealed class TeaAttributesDto
        {
            public float focus;
            public float calm;
            public float balance;
            public float warm;
            public float memory;
            public float energy;
            public float sweet;
            public float comfort;
            public float bitter;
        }
    }
}
