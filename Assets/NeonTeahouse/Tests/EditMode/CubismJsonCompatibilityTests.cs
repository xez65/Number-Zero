using Live2D.Cubism.Framework.Json;
using NUnit.Framework;

namespace NeonTeahouse.Tests
{
    public sealed class CubismJsonCompatibilityTests
    {
        [Test]
        public void PoseGroupsStillLoadThroughTheSdkParser()
        {
            var pose = CubismPose3Json.LoadFrom("{\"Type\":\"Live2D Pose\",\"FadeInTime\":0.7," +
                "\"Groups\":[[{\"Id\":\"PartArmA\",\"Link\":[\"PartHandA\"]},{\"Id\":\"PartArmB\",\"Link\":[]}]]}");
            Assert.That(pose.Groups.Length, Is.EqualTo(1));
            Assert.That(pose.Groups[0].Length, Is.EqualTo(2));
            Assert.That(pose.Groups[0][0].Id, Is.EqualTo("PartArmA"));
            Assert.That(pose.Groups[0][0].Link, Is.EqualTo(new[] { "PartHandA" }));
            Assert.That(pose.FadeInTime, Is.EqualTo(.7f).Within(.001f));
        }

        [Test]
        public void ModelMotionGroupsStillLoadThroughTheSdkParser()
        {
            const string source = "{\"Version\":3,\"FileReferences\":{\"Moc\":\"model.moc3\",\"Textures\":[]," +
                "\"Motions\":{\"Idle\":[{\"File\":\"idle.motion3.json\",\"FadeInTime\":0.5}]," +
                "\"Speak\":[{\"File\":\"speak.motion3.json\",\"Sound\":\"voice.wav\",\"FadeOutTime\":0.8}]}}}";
            var model = CubismModel3Json.LoadAtPath("verification.model3.json", (type, path) => source);
            var groups = model.FileReferences.Motions;
            Assert.That(groups.GroupNames, Is.EquivalentTo(new[] { "Idle", "Speak" }));
            var idle = System.Array.IndexOf(groups.GroupNames, "Idle");
            var speak = System.Array.IndexOf(groups.GroupNames, "Speak");
            Assert.That(groups.Motions[idle][0].File, Is.EqualTo("idle.motion3.json"));
            Assert.That(groups.Motions[idle][0].FadeInTime, Is.EqualTo(.5f));
            Assert.That(groups.Motions[speak][0].Sound, Is.EqualTo("voice.wav"));
            Assert.That(groups.Motions[speak][0].FadeOutTime, Is.EqualTo(.8f));
        }
    }
}
