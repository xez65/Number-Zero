using System;

namespace NeonTeahouse.Flow
{
    /// <summary>
    /// The record a graded brew leaves behind - the browser's
    /// <c>state.customRecipes[String(state.day)]</c>, written by createRecipeRecord
    /// (长安夜话demo/js/main_extended.js:982-993) at the same moment the day's grade is set
    /// (:910, :917), which is Day1Flow.Brew's counterpart.
    ///
    /// The field names are the web's own keys rather than a C#-idiomatic restatement of them,
    /// because a save opened by hand should read the same in both builds: <c>name</c>,
    /// <c>base</c>, <c>addon</c>, <c>temperature</c>, <c>steep</c>, <c>desc</c>, <c>effects</c>
    /// appear in that order at main_extended.js:984-992. <c>@base</c> follows the precedent of
    /// <c>IdealTea.@base</c> in the content layer (Runtime/Content/Day1Content.cs:97): the C#
    /// identifier is <c>base</c>, the JSON key is "base".
    ///
    /// <see cref="Day"/> is the one member with no sibling in the web object. The browser stores
    /// the day as the dictionary key and never inside the record; JsonUtility cannot serialize a
    /// Dictionary at all, so the key has to become a member here. It is what lets
    /// Day1Cabinet reproduce the <c>Day ${day} · ${recipe.name}</c> prefix (:1024) without
    /// inventing a parallel state field.
    /// </summary>
    [Serializable]
    public sealed class Day1RecipeRecord
    {
        public string name;

        public string @base;

        public string addon;

        public int temperature;

        public int steep;

        public string desc;

        // A plain array rather than a read-only wrapper: the card list hands these strings to the
        // view, and the deep copy Day1Snapshot.Clone makes is what keeps a shared array from
        // leaking between two snapshots - the same reason Clone copies facts.
        public string[] effects;

        public int day;

        public string Name => name;

        public string BaseId => @base;

        public string AddonId => addon;

        public int Temperature => temperature;

        public int SteepSeconds => steep;

        public string Description => desc;

        public string[] Effects => effects;

        public int Day => day;

        internal Day1RecipeRecord Clone()
        {
            return new Day1RecipeRecord
            {
                name = name,
                @base = @base,
                addon = addon,
                temperature = temperature,
                steep = steep,
                desc = desc,
                day = day,
                effects = effects == null
                    ? new string[0]
                    : (string[])effects.Clone()
            };
        }
    }
}
