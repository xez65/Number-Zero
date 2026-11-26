using System;
using NeonTeahouse.Content;
using NeonTeahouse.Flow;

namespace NeonTeahouse.Editor
{
    /// <summary>
    /// The folders whose textures get the Day-art import settings (spec 3.6). One prefix per night,
    /// expanded from DayArtPaths over the nights Day1Nights says the campaign can reach, so adding a
    /// fifth night is a change to the campaign's own constants rather than to this file.
    ///
    /// Why this is editor-side and the path rule is runtime-side: only an AssetPostprocessor needs
    /// the list of roots, and the runtime path mapper must not reference UnityEditor; this editor
    /// scope/postprocessor does reference UnityEditor. The two halves share DayArtPaths.NightRoot so
    /// the string can only be spelled one way.
    /// </summary>
    public static class DayArtImportScope
    {
        private static readonly string[] nightRoots = BuildNightRoots();

        /// <summary>
        /// Night order, trailing slash included, because a prefix without one would let Day1 match
        /// Day1x.
        /// </summary>
        public static string[] Roots
        {
            get
            {
                var copy = new string[nightRoots.Length];
                Array.Copy(nightRoots, copy, nightRoots.Length);
                return copy;
            }
        }

        public static bool IsDayArt(string assetPath)
        {
            if (string.IsNullOrEmpty(assetPath))
            {
                return false;
            }

            for (var index = 0; index < nightRoots.Length; index++)
            {
                if (assetPath.StartsWith(nightRoots[index], StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        private static string[] BuildNightRoots()
        {
            var count = Day1Nights.LastNight - Day1Nights.FirstNight + 1;
            var roots = new string[count];
            for (var index = 0; index < count; index++)
            {
                roots[index] = DayArtPaths.NightRoot(Day1Nights.FirstNight + index);
            }

            return roots;
        }
    }
}
