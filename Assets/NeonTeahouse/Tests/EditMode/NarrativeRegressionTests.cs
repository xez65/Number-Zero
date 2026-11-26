using System;
using System.IO;
using System.Linq;
using NeonTeahouse.Content;
using NeonTeahouse.Flow;
using NUnit.Framework;
using UnityEditor;
namespace NeonTeahouse.Tests {
public sealed class NarrativeRegressionTests {
// These regressions exercise the shipped content and flow, including saved paragraph identities.

private static NeonTeahouse.Content.Day1Content Content()
{
    var content = NeonTeahouse.Content.Day1ContentLoader.Load(
        System.IO.File.ReadAllText("Assets/NeonTeahouse/Data/day1.json"));
    NeonTeahouse.Content.FourDayNarrativeContent.Load(
        System.IO.File.ReadAllText("Assets/NeonTeahouse/Data/four-day-narrative.json")).Attach(content, 1);
    return content;
}

private static void Read(NeonTeahouse.Flow.Day1Flow flow,
    NeonTeahouse.Content.Day1Content content)
{
    for (var i = 0; i < 1500 && flow.Snapshot.Phase == NeonTeahouse.Flow.Day1Phase.Narrative; i++)
    {
        var node = NeonTeahouse.Flow.NarrativeSequencePlayer.Current(content, flow.Snapshot);
        var command = node.kind == "choice"
            ? NeonTeahouse.Flow.Day1Command.ChooseNarrative(node.options[0].id)
            : NeonTeahouse.Flow.Day1Command.AdvanceNarrative();
        NUnit.Framework.Assert.That(flow.Dispatch(command).Accepted, NUnit.Framework.Is.True);
    }
    NUnit.Framework.Assert.That(flow.Snapshot.Phase, NUnit.Framework.Is.Not.EqualTo(NeonTeahouse.Flow.Day1Phase.Narrative));
}

[NUnit.Framework.Test]
public void NarrativeConversationMustPreserveExistingTrustAndStressEffects()
{
    var content = Content();
    var flow = new NeonTeahouse.Flow.Day1Flow(content, Day1Fixtures.CreateCatalog());
    Read(flow, content);
    NUnit.Framework.Assert.That(flow.Dispatch(NeonTeahouse.Flow.Day1Command.Observe()).Accepted, NUnit.Framework.Is.True);
    Read(flow, content);
    NUnit.Framework.Assert.That(flow.Dispatch(NeonTeahouse.Flow.Day1Command.OpenConversation()).Accepted, NUnit.Framework.Is.True);
    var limit = 1500;
    while (limit-- > 0)
    {
        var node = NeonTeahouse.Flow.NarrativeSequencePlayer.Current(content, flow.Snapshot);
        if (node.kind == "choice")
        {
            var before = flow.Snapshot;
            NUnit.Framework.Assert.That(flow.Dispatch(NeonTeahouse.Flow.Day1Command.ChooseNarrative(node.options[0].id)).Accepted,
                NUnit.Framework.Is.True);
            {
                NUnit.Framework.Assert.That(flow.Snapshot.Trust, NUnit.Framework.Is.EqualTo(before.Trust + 8),
                    "The narrative route must preserve the existing trust gain.");
                NUnit.Framework.Assert.That(flow.Snapshot.Stress, NUnit.Framework.Is.EqualTo(before.Stress - 5),
                    "The narrative route must preserve the existing stress reduction.");
            }
            return;
        }
        NUnit.Framework.Assert.That(flow.Dispatch(NeonTeahouse.Flow.Day1Command.AdvanceNarrative()).Accepted, NUnit.Framework.Is.True);
    }
    NUnit.Framework.Assert.Fail("Did not reach conversation choice");
}

[NUnit.Framework.Test]
public void ReadHistoryMustRetainPastAndPresentContext()
{
    var content = Content();
    var memory = System.Linq.Enumerable.First(content.narrative.Find("day1.post-tea").nodes,
        node => node.context != null && node.context.StartsWith("过去"));
    var state = new NeonTeahouse.Flow.Day1Snapshot();
    state.readNarrativeNodes.Add(memory.id);
    var rows = NeonTeahouse.Flow.Day1StoryRecap.Rows(content, state);
    NUnit.Framework.Assert.That(rows[0].Body, NUnit.Framework.Does.Contain(memory.context),
        "Read history must retain the player-visible time and location.");
}

[Test] public void DefaultBuildEntryMustOpenTheFormalGame()
{
    Assert.That(EditorBuildSettings.scenes.First(x => x.enabled).path,
        Is.EqualTo("Assets/NeonTeahouse/Scenes/Day1VerticalSlice.unity"));
}
[Test] public void LowGradeSubtitleMustNotExposeTheUnrecoveredIdentityAndRelationship()
{
    var node = Content().narrative.Find("day1.post-tea").nodes
        .First(x => x.id == "day1.post-tea.c9a6d40e2dcd.1");
    Assert.That(node.context, Does.Not.Contain("立希与爱音已经相爱"));
}
[Test] public void DayTwoSensoryMemoryMustNotDisplayRanaFromAnotherGrade()
{
    var node = Content().narrative.Find("day2.post-tea").nodes
        .First(x => x.id == "day2.post-tea.0d0de93819cc.1");
    Assert.That(node.guestId, Is.Not.EqualTo("eri"));
}
[Test] public void DayThreeReturnToPresentMustRestoreTomoriAndTheTimeline()
{
    var node = Content().narrative.Find("day3.conversation").nodes
        .First(x => x.id == "day3.conversation.32e8ed0e365d.1");
    {
        Assert.That(node.context, Does.StartWith("当下"));
        Assert.That(node.guestId, Is.EqualTo("tomori"));
    }
}
[Test] public void TeaPreparationNarrationMustRetainTheSeatedGuest()
{
    var node = Content().narrative.Find("day1.pre-brew").nodes[0];
    Assert.That(node.guestId, Is.EqualTo("suyo"), node.text);
}

[Test] public void SceneRegistrationIsIdempotentAndEnablesTheGameBeforeOtherScenes()
{
    const string game = "Assets/NeonTeahouse/Scenes/Day1VerticalSlice.unity";
    var existing = new[] { new EditorBuildSettingsScene("Assets/Scenes/SampleScene.unity", true),
        new EditorBuildSettingsScene(game, false), new EditorBuildSettingsScene("Assets/Scenes/Other.unity", false),
        new EditorBuildSettingsScene(game, false) };
    var first = NeonTeahouse.Editor.Day1SceneBuilder.WithGameAsStartupScene(existing);
    var second = NeonTeahouse.Editor.Day1SceneBuilder.WithGameAsStartupScene(first);
    Assert.That(first[0].path, Is.EqualTo(game));
    Assert.That(first[0].enabled, Is.True);
    Assert.That(first.Count(x => x.path == game), Is.EqualTo(1));
    Assert.That(first[1].path, Is.EqualTo(existing[0].path));
    Assert.That(first[2].enabled, Is.False);
    Assert.That(second.Select(x => x.path + x.enabled), Is.EqualTo(first.Select(x => x.path + x.enabled)));
}
[Test] public void SavedConversationChoiceDoesNotRepeatItsStatEffects()
{
    var content = Content(); var catalog = Day1Fixtures.CreateCatalog();
    var flow = new Day1Flow(content, catalog);
    Read(flow, content);
    Assert.That(flow.Dispatch(Day1Command.Observe()).Accepted, Is.True); Read(flow, content);
    Assert.That(flow.Dispatch(Day1Command.OpenConversation()).Accepted, Is.True);
    var node = NarrativeSequencePlayer.Current(content, flow.Snapshot);
    Assert.That(node.kind, Is.EqualTo("choice"));
    Assert.That(flow.Dispatch(Day1Command.ChooseNarrative(node.options[0].id)).Accepted, Is.True);
    var saved = flow.Snapshot;
    var restored = new Day1Flow(content, catalog, saved);
    Assert.That(restored.Dispatch(Day1Command.ChooseNarrative(node.options[0].id)).Accepted, Is.False);
    Read(restored, content);
    Assert.That(restored.Dispatch(Day1Command.OpenConversation()).Accepted, Is.False);
    Assert.That(restored.Snapshot.Trust, Is.EqualTo(saved.Trust));
    Assert.That(restored.Snapshot.Stress, Is.EqualTo(saved.Stress));
    Assert.That(restored.Snapshot.UnderstandingFor("suyo"), Is.EqualTo(saved.UnderstandingFor("suyo")));
}
[Test] public void LocalOpeningChoicesDoNotAwardConversationEffects()
{
    var content = Content(); var flow = new Day1Flow(content, Day1Fixtures.CreateCatalog());
    var before = flow.Snapshot; Read(flow, content);
    Assert.That(flow.Snapshot.Trust, Is.EqualTo(before.Trust));
    Assert.That(flow.Snapshot.Stress, Is.EqualTo(before.Stress));
    Assert.That(flow.Snapshot.UnderstandingFor("suyo"), Is.EqualTo(0));
}
[Test] public void ReadHistoryKeepsBothSidesOfAFlashbackWithoutUnlockingUnreadText()
{
    var content = Content(); var sequence = content.narrative.Find("day3.conversation");
    var present = sequence.nodes.First(x => x.kind == "line");
    var past = sequence.nodes.First(x => x.kind == "line" && x.context.StartsWith("过去"));
    var returned = sequence.nodes.First(x => x.id == "day3.conversation.32e8ed0e365d.1");
    var state = new Day1Snapshot();
    state.readNarrativeNodes.AddRange(new[] { present.id, past.id, returned.id });
    var body = Day1StoryRecap.Rows(content, state)[2].Body;
    Assert.That(body.IndexOf(present.context, StringComparison.Ordinal), Is.LessThan(body.IndexOf(past.context, StringComparison.Ordinal)));
    Assert.That(body.IndexOf(past.context, StringComparison.Ordinal), Is.LessThan(body.LastIndexOf(returned.context, StringComparison.Ordinal)));
    var unread = sequence.nodes.First(x => x.kind == "line" && !state.readNarrativeNodes.Contains(x.id));
    Assert.That(body, Does.Not.Contain(unread.text));
}

}
}
