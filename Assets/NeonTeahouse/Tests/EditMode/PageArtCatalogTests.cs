using System.Linq;
using NeonTeahouse.Editor;
using NeonTeahouse.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace NeonTeahouse.Tests
{
    public sealed class PageArtCatalogTests
    {
        [Test]
        public void EveryShippedPageHasArtworkAndAllButtonStatesResolve()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<PageArtCatalog>(PageArtInstaller.CatalogPath);
            Assert.That(catalog, Is.Not.Null);
            foreach (var page in new[] { "operating", "brewing", "feedback", "journal", "cabinet", "backlog", "menu", "settings", "backroom" })
            {
                Assert.That(catalog.entries.Any(x => x.page == page), Is.True, page);
                foreach (var family in new[] { "primary", "secondary" })
                foreach (var state in new[] { "normal", "hover", "pressed", "selected", "disabled" })
                    Assert.That(catalog.Find(page, "button-" + family + "-" + state), Is.Not.Null, page + "/" + family + "/" + state);
            }
            Assert.That(catalog.entries.All(x => x.sprite != null), Is.True);
            Assert.That(catalog.backroomLayout, Is.Not.Null);
            Assert.That(catalog.streetForum, Is.Not.Null);
            Assert.That(NeonTeahouse.Content.StreetForumContent.Parse(catalog.streetForum.text).threads.Length, Is.EqualTo(16));
            StringAssert.Contains("backroom.roomWindow", catalog.backroomLayout.text);
            StringAssert.Contains("backroom.journal", catalog.backroomLayout.text);
            Assert.That(catalog.entries.Select(x => x.page + "/" + x.name).Distinct().Count(), Is.EqualTo(catalog.entries.Length));
        }

        [Test]
        public void ImportedTexturesUsePointFilteringAndNoMipmapOrLossyCompression()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<PageArtCatalog>(PageArtInstaller.CatalogPath);
            foreach (var sprite in catalog.entries.Select(x => x.sprite).Distinct())
            {
                var importer = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(sprite));
                Assert.That(importer.filterMode, Is.EqualTo(FilterMode.Point));
                Assert.That(importer.mipmapEnabled, Is.False);
                Assert.That(importer.textureCompression, Is.EqualTo(TextureImporterCompression.Uncompressed));
                Assert.That(importer.textureType, Is.EqualTo(TextureImporterType.Sprite));
            }
        }
    }
}
