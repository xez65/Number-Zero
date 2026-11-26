using System;
using NeonTeahouse.Content;
using NeonTeahouse.Tea;

namespace NeonTeahouse.Flow
{
    public sealed partial class Day1Flow
    {
        private static readonly Day1TransitionResult TeaClockAdvanced = Day1TransitionResult.Accept("备茶进度已更新。");

        public bool TryGetTeaPreparationProgress(out float elapsed, out float duration)
        {
            var data = snapshot.teaPreparation;
            elapsed = data?.elapsedSeconds ?? 0;
            duration = data?.animationSeconds ?? 0;
            return snapshot.phase == Day1Phase.Brewing && data?.stage == TeaPreparationStage.Steeping;
        }

        private Day1TransitionResult PrepareTea(Day1Command command)
        {
            if (snapshot.phase != Day1Phase.Brewing || !snapshot.observed ||
                !snapshot.conversationResolved || snapshot.brewed)
                return Day1TransitionResult.Reject("完成观察和交谈后才能制作本日的茶。");
            if (command.TeaAction == "tick")
                return TeaPreparationSession.AdvanceClock(snapshot.teaPreparation, command.TeaValue)
                    ? TeaClockAdvanced : Day1TransitionResult.Reject("当前步骤不能推进浸泡。");
            var session = snapshot.teaPreparation == null || snapshot.teaPreparation.version == 0
                ? new TeaPreparationSession(catalog) : TeaPreparationSession.Restore(catalog, snapshot.teaPreparation);
            bool accepted;
            switch (command.TeaAction)
            {
                case "base": accepted = session.PlaceBase(command.ChoiceId); break;
                case "addon": accepted = session.SelectAddon(command.ChoiceId); break;
                case "temperature":
                    accepted = !float.IsNaN(command.TeaValue) && !float.IsInfinity(command.TeaValue) &&
                        command.TeaValue == (int)command.TeaValue && session.SetTemperature((int)command.TeaValue); break;
                case "reset": accepted = session.Reset(); break;
                case "pour": accepted = session.PourWater(); break;
                case "lid": accepted = session.CloseLid(); break;
                case "steep": accepted = session.BeginSteeping(); break;
                case "stop": accepted = session.StopSteeping(); break;
                case "serve":
                    if (session.Stage != TeaPreparationStage.Ready)
                        return Day1TransitionResult.Reject("按回车出汤后再奉茶。");
                    return Brew(new TeaSelection(session.BaseId, session.AddonId, session.Temperature, session.SteepSeconds));
                default: return Day1TransitionResult.Reject("未知的备茶操作。");
            }
            if (!accepted) return Day1TransitionResult.Reject("当前步骤不能执行这项操作。加水后，本杯茶叶和水温已锁定。");
            snapshot.teaPreparation = session.Capture();
            return Day1TransitionResult.Accept("备茶进度已更新。");
        }

        private void ValidateTeaPreparation(Day1Snapshot restored)
        {
            if (restored.teaPreparation == null) return;
            if (restored.teaPreparation.version == 0)
            {
                // Older saves have no preparation field; JsonUtility may materialise that
                // missing nested field as an empty DTO. Preserve strict rejection of a
                // non-empty version-zero record so malformed state is not silently discarded.
                if (!restored.teaPreparation.IsEmpty)
                    throw new ContentValidationException("Unknown tea preparation version.");
                restored.teaPreparation = null;
                return;
            }
            TeaPreparationSession session;
            try { session = TeaPreparationSession.Restore(catalog, restored.teaPreparation); }
            catch (ArgumentException error) { throw new ContentValidationException("Invalid tea preparation: " + error.Message); }
            if (!restored.observed || !restored.conversationResolved ||
                (session.Stage == TeaPreparationStage.Served) != restored.brewed ||
                (!restored.brewed && restored.phase != Day1Phase.Brewing))
                throw new ContentValidationException("Tea preparation disagrees with campaign progress.");
            if (restored.brewed && (restored.selectedBaseId != session.BaseId || restored.selectedAddonId != session.AddonId ||
                restored.temperature != session.Temperature || restored.steepSeconds != session.SteepSeconds))
                throw new ContentValidationException("Served tea disagrees with saved preparation.");
        }
    }
}
