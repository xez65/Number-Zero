using System.IO;
using NeonTeahouse.Content;
using NeonTeahouse.Flow;
using NeonTeahouse.UI;
using NUnit.Framework;
using UnityEngine;

namespace NeonTeahouse.Tests
{
    public sealed class TeaServingBehaviorTests
    {
        [TestCase(1)][TestCase(2)][TestCase(3)][TestCase(4)]
        public void PhysicalServeAndLegacyBrewReportTheSameActualGradeWithoutMutation(int day)
        {
            var content=Day1ContentLoader.Load(File.ReadAllText("Assets/NeonTeahouse/Data/day"+day+".json"),DayContentShape.ForDay(day));
            foreach(var grade in new[]{"A","B","C"})
            {
                var before=new Day1Snapshot{phase=Day1Phase.Brewing,day=day};
                var after=new Day1Snapshot{phase=Day1Phase.Feedback,day=day,brewed=true,grade=grade,memoryProgress=33,empathy=44,obsession=55};
                var beforeJson=JsonUtility.ToJson(before);var afterJson=JsonUtility.ToJson(after);
                var legacy=CharacterBehaviorFeedback.ForAcceptedCommand(Day1Command.Brew(default),before,after,content);
                var physical=CharacterBehaviorFeedback.ForAcceptedCommand(Day1Command.PrepareTea("serve"),before,after,content);
                Assert.That(physical,Is.Not.Null);physical.Validate();Assert.That(physical.targetId,Is.EqualTo(legacy.targetId));
                Assert.That(physical.targetId,Is.EqualTo(content.customer.id));Assert.That(physical.tag,Is.EqualTo(legacy.tag));
                Assert.That(physical.tag,Is.EqualTo(grade=="A"?"warm":grade=="B"?"think":"hesitate"));
                Assert.That(JsonUtility.ToJson(before),Is.EqualTo(beforeJson));Assert.That(JsonUtility.ToJson(after),Is.EqualTo(afterJson));
                Assert.That(CharacterBehaviorFeedback.ForAcceptedCommand(Day1Command.PrepareTea("serve"),after,after,content),Is.Null);
                foreach(var action in new[]{"base","pour","lid","steep","tick","stop","reset"})
                    Assert.That(CharacterBehaviorFeedback.ForAcceptedCommand(Day1Command.PrepareTea(action),before,after,content),Is.Null,action);
            }
        }
    }
}
