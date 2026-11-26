#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Linq;
using NeonTeahouse.Content;
using NeonTeahouse.Flow;
using NeonTeahouse.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace NeonTeahouse.Tests
{
    public sealed class NarrativeStageRegressionTests
    {
        private GameObject canvas, host;
        private Day1View view;
        private CharacterStagePresenter stage;
        private Day1Content content;
        private FourDayNarrativeContent narrative;
        private Day1Snapshot state;

        [UnitySetUp] public IEnumerator SetUp()
        {
            narrative = FourDayNarrativeContent.Load(File.ReadAllText("Assets/NeonTeahouse/Data/four-day-narrative.json"));
            canvas = new GameObject("Narrative staging regression canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            view = Day1View.Create(canvas.transform);
            view.CloseMenu();
            host = new GameObject("Narrative staging regression");
            stage = host.AddComponent<CharacterStagePresenter>();
            stage.Configure(AssetDatabase.LoadAssetAtPath<CharacterModelRegistry>("Assets/NeonTeahouse/Characters/CharacterModelRegistry.asset"));
            yield return null;
        }

        [UnityTearDown] public IEnumerator TearDown()
        {
            if (host != null) Object.Destroy(host);
            yield return null;
            if (canvas != null) Object.Destroy(canvas);
            yield return null;
        }

        private void Enter(int day, string sequence, string node, string grade = "A")
        {
            if (content == null || content.narrativeDay != day)
            {
                content = Day1ContentLoader.Load(File.ReadAllText("Assets/NeonTeahouse/Data/day" + day + ".json"), DayContentShape.ForDay(day));
                narrative.Attach(content, day);
            }
            state = new Day1Snapshot { day = day, phase = Day1Phase.Narrative, grade = grade,
                settings = new Day1Settings { presenterMode = PresenterMode.CubismPrimary },
                narrativeCursor = new NarrativeCursor { sequenceId = sequence, nodeId = node } };
            Render();
        }

        private void Render()
        {
            view.Render(state, content);
            stage.Refresh(state, content, view, null);
        }

        private IEnumerator WaitFor(params string[] identities)
        {
            var deadline = Time.realtimeSinceStartup + 8;
            do
            {
                Render();
                yield return null;
                if (stage.VisibleCharacterIds.OrderBy(x => x).SequenceEqual(identities.OrderBy(x => x))) yield break;
            } while (Time.realtimeSinceStartup < deadline);
            Assert.That(stage.VisibleCharacterIds, Is.EquivalentTo(identities));
        }

        [UnityTest] public IEnumerator CustomerStaysInstantiatedAcrossTeaActionNarration()
        {
            Enter(1, "day1.pre-brew", "day1.pre-brew.76d5eea721a4.1");
            yield return WaitFor("taki", "suyo");
            var customer = host.GetComponentsInChildren<CubismCharacterPresenter>().Single(x => x.Profile.characterId == "suyo");
            Enter(1, "day1.post-tea", "day1.post-tea.e54aca1bcd19.1");
            yield return WaitFor("taki", "suyo");
            Assert.That(host.GetComponentsInChildren<CubismCharacterPresenter>().Single(x => x.Profile.characterId == "suyo"), Is.SameAs(customer));
        }

        [UnityTest] public IEnumerator MemoryGradesUseTheirOwnVisibleCharacters()
        {
            Enter(2, "day2.post-tea", "day2.post-tea.7e94f23b71ab.1", "B");
            yield return WaitFor("taki", "anon");
            Enter(2, "day2.post-tea", "day2.post-tea.0d0de93819cc.1", "C");
            yield return WaitFor("taki");
            Assert.That(stage.VisibleCharacterIds, Does.Not.Contain("eri"));
            Assert.That(stage.VisibleCharacterIds, Does.Not.Contain("anon"));
        }

        [UnityTest] public IEnumerator ReturningFromTheArgumentRestoresThePresentGuest()
        {
            Enter(3, "day3.conversation", "day3.conversation.dcfb1f06b913.1");
            yield return WaitFor("taki", "anon");
            Enter(3, "day3.conversation", "day3.conversation.32e8ed0e365d.1");
            yield return WaitFor("taki", "tomori");
            Assert.That(NarrativeSequencePlayer.Current(content, state).context, Does.StartWith("当下"));
        }
    }
}
#endif
