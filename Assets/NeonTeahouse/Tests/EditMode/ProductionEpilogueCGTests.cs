using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using NeonTeahouse.Content;
using NeonTeahouse.Editor;
using NeonTeahouse.Flow;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace NeonTeahouse.Tests
{
    public sealed class ProductionEpilogueCGTests
    {
        [Serializable]private sealed class Manifest{public string[] preservedCueIds;public Item[] items;}
        [Serializable]private sealed class Item{public string id,assetPath,sha256,expectedText;public CinematicCue cue;}
        private CinematicCatalog media;private FourDayNarrativeContent story;private Manifest source;
        [SetUp]public void Setup()
        {
            media=AssetDatabase.LoadAssetAtPath<CinematicCatalog>(CinematicCatalogInstaller.CatalogPath);
            story=FourDayNarrativeContent.Load(File.ReadAllText("Assets/NeonTeahouse/Data/four-day-narrative.json"));
            source=JsonUtility.FromJson<Manifest>(File.ReadAllText(ProductionEpilogueCGInstaller.ManifestPath));
        }
        [TestCase("partner","cg-epilogue-partner-return","epilogue.partner.026")]
        [TestCase("sheltered","cg-epilogue-sheltered-carry","epilogue.sheltered.017")]
        [TestCase("fox","cg-epilogue-fox","epilogue.fox.013")]
        [TestCase("ashes","cg-epilogue-ashes","epilogue.ashes.015")]
        public void ReviewedPixelImageAppearsOnlyAtItsExactAuthoredNode(string outcome,string id,string nodeId)
        {
            Assert.That(media.Validate(story),Is.Empty);var cue=media.cues.Single(x=>x.id==id);var item=source.items.Single(x=>x.id==id);
            Assert.That(cue.startNodeId,Is.EqualTo(nodeId));Assert.That(cue.endNodeId,Is.EqualTo(nodeId));Assert.That(cue.outcome,Is.EqualTo(outcome));
            Assert.That(cue.transitionBeforeDialogue,Is.True);Assert.That(cue.IsBoundary,Is.False);Assert.That(cue.video,Is.Null);
            Assert.That(story.Find(cue.sequenceId).nodes.Single(x=>x.id==nodeId).text,Is.EqualTo(item.expectedText));
            Assert.That(AssetDatabase.GetAssetPath(cue.illustration),Is.EqualTo(item.assetPath));Assert.That(cue.illustration.rect.size,Is.EqualTo(new Vector2(1920,1080)));
            var importer=(TextureImporter)AssetImporter.GetAtPath(item.assetPath);
            Assert.That(importer.filterMode,Is.EqualTo(FilterMode.Bilinear));Assert.That(importer.textureCompression,Is.EqualTo(TextureImporterCompression.Uncompressed));
            Assert.That(importer.mipmapEnabled,Is.False);Assert.That(importer.npotScale,Is.EqualTo(TextureImporterNPOTScale.None));
            using(var hash=SHA256.Create())Assert.That(BitConverter.ToString(hash.ComputeHash(File.ReadAllBytes(item.assetPath))).Replace("-","").ToLowerInvariant(),Is.EqualTo(item.sha256));
            var content=Day1ContentLoader.Load(File.ReadAllText("Assets/NeonTeahouse/Data/day4.json"),DayContentShape.ForDay(4));story.Attach(content,4);
            var state=new Day1Snapshot{day=4,phase=Day1Phase.Narrative,tomoriOutcome=outcome,narrativeCursor=new NarrativeCursor{sequenceId=cue.sequenceId,nodeId=nodeId}};
            Assert.That(media.Find(content,state),Is.SameAs(cue));
            foreach(var node in story.Find(cue.sequenceId).nodes.Where(x=>x.id!=nodeId))
            {state.narrativeCursor.nodeId=node.id;Assert.That(cue.Matches(content,state),Is.False,node.id);}
            state.narrativeCursor.nodeId=nodeId;state.tomoriOutcome=outcome=="fox"?"ashes":"fox";Assert.That(cue.Matches(content,state),Is.False);
        }
        [Test]public void PriorCueOrderLegacyRescueAndFiveEntryBackgroundsStayIntact()
        {
            Assert.That(media.cues.Length,Is.EqualTo(38));Assert.That(media.voices.Length,Is.EqualTo(225));
            CollectionAssert.AreEqual(source.preservedCueIds,media.cues.Take(34).Select(x=>x.id).ToArray());
            var rescue=media.cues.Single(x=>x.id=="cg-05-rescued");
            Assert.That(rescue.sequenceId,Is.EqualTo("epilogue.rescued"));Assert.That(rescue.startNodeId,Is.EqualTo("epilogue.rescued.7568b0d30a28.1"));
            Assert.That(rescue.startNodeId,Is.EqualTo(rescue.endNodeId));Assert.That(rescue.transitionBeforeDialogue,Is.True);Assert.That(rescue.illustration.name,Is.EqualTo("cg-05-rescued"));
            foreach(var branch in new[]{"fire","partner","sheltered","fox","ashes"})
            {
                var entry=media.cues.Single(x=>x.id=="film-epilogue-"+branch);
                var expectedNode=branch=="partner"?"epilogue.partner.006":"epilogue."+branch+".001";
                var expectedBg=branch=="fire"?"bg-qujiang-rain-missing":branch=="partner"?"bg-qujiang-cooling-fire":"film-epilogue-"+branch;
                Assert.That(entry.startNodeId,Is.EqualTo(expectedNode));
                Assert.That(entry.illustration.name,Is.EqualTo(expectedBg));
            }
        }
    }
}
