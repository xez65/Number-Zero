using System;
using System.Linq;
using NeonTeahouse.Content;
using NeonTeahouse.Flow;

namespace NeonTeahouse.UI
{
    public sealed partial class CharacterStagePresenter
    {
        /// <summary>Project one accepted operation. Tea presentation does not own grading, progression or saved animation time.</summary>
        public bool ReactToAcceptedCommand(Day1Command command,Day1Snapshot before,Day1Snapshot after,Day1Content dayContent)
        {
            var direction=CharacterBehaviorFeedback.ForAcceptedCommand(command,before,after,dayContent);
            if(nativePixelCharacters && CharacterBehaviorFeedback.IsTeaServiceTransition(command,before,after) &&
                TryPlayNativeTeaFeedback(direction))return true;
            return React(direction);
        }

        private bool TryPlayNativeTeaFeedback(CharacterBehaviorCue direction)
        {
            if(suspended||direction==null||snapshot?.Phase!=Day1Phase.Feedback||!snapshot.Brewed)return false;
            var slot=FindVisibleSlot(SceneCharacter(direction.targetId));
            if(slot!=null&&slot.StaticPortrait!=null)
            {
                slot.StaticPortrait.ApplyCue(null,direction.tag,Day1ExpressionCue.ForPhase(snapshot.Phase,snapshot.Grade));
                slot.IdleAccepted=true;
                var staticKey=NativeTeaFeedbackKey(slot)+"\nstatic";
                slot.MotionAccepted=staticKey;slot.ExpressionAccepted=staticKey;
                return true;
            }
            var action=CharacterBehaviorFeedback.NativeTeaAction(direction.targetId,snapshot.Grade);
            if(slot?.Pixel==null||!slot.Pixel.AnimationEnabled||string.IsNullOrEmpty(action)||!slot.Pixel.CanPlay(action))return false;
            var key=NativeTeaFeedbackKey(slot)+"\nlive";
            if(slot.MotionAccepted==key)return true;
            // Unlike short transient reactions, the authored cup actions may last over 2.5 s.
            // Existing slot state and PixelRecovery own their lifetime and overlay restoration.
            CancelReaction();
            if(!slot.Pixel.Play(action))return false;
            slot.Pixel.SetExpression(direction.tag);slot.Pixel.CloseMouth();
            slot.IdleAccepted=true;slot.MotionAccepted=key;slot.ExpressionAccepted=key;
            UpdateNativeTeaFeedbackPause();return true;
        }

        private bool TryRestoreNativeTeaFeedback(Slot slot)
        {
            if(snapshot?.Phase!=Day1Phase.Feedback||!snapshot.Brewed||slot?.Pixel==null||!slot.Shown||
                slot.Profile.characterId!=content?.customer?.id||!slot.Pixel.AnimationEnabled)return false;
            var action=CharacterBehaviorFeedback.NativeTeaAction(slot.Profile.characterId,snapshot.Grade);
            if(string.IsNullOrEmpty(action)||!slot.Pixel.CanPlay(action))return false;
            var stable=slot.Pixel.ProjectStableAction(null,action);
            if(string.IsNullOrEmpty(stable)||!slot.Pixel.RestoreStableAction(stable))return false;
            slot.Pixel.SetExpression(CharacterBehaviorFeedback.TeaGradeTag(snapshot.Grade));slot.Pixel.CloseMouth();
            slot.IdleAccepted=true;slot.MotionAccepted=NativeTeaFeedbackKey(slot)+"\nstable";slot.ExpressionAccepted=slot.MotionAccepted;
            return true;
        }

        private Slot CaptureNativeTeaFeedbackHandoff(Day1Snapshot next,Day1Content nextContent,string nodeId,string motion,string target)
        {
            if(!nativePixelCharacters||suspended||snapshot==null||phase!=Day1Phase.Feedback||next?.Phase!=Day1Phase.Narrative||
                nextContent!=content||next.Day!=snapshot.Day||next.CampaignId!=snapshot.CampaignId||next.Grade!=snapshot.Grade||!next.Brewed||
                next.narrativeCursor?.sequenceId!="day"+next.Day+".post-tea")return null;
            // Feedback projects precisely this first visible, unconditional grade paragraph.
            // A new scene, later paragraph or different authored action keeps its own performance.
            var first=nextContent.narrative?.Find(next.narrativeCursor.sequenceId)?.nodes.FirstOrDefault(n=>
                n.kind=="line"&&(string.IsNullOrEmpty(n.grades)||n.grades.Contains(next.Grade))&&
                string.IsNullOrEmpty(n.whenFlag)&&string.IsNullOrEmpty(n.whenChoice));
            if(first?.id!=nodeId||target!=content.customer?.id||motion!=CharacterBehaviorFeedback.NativeTeaAction(target,snapshot.Grade))return null;
            var slot=FindVisibleSlot(SceneCharacter(target));if(slot?.Pixel==null||!slot.Pixel.Ready)return null;
            var key=NativeTeaFeedbackKey(slot);
            return slot.MotionAccepted==key+"\nlive"||slot.MotionAccepted==key+"\nstable"?slot:null;
        }

        private static string NativeTeaTextKey(string node,string motion)=>"tea-feedback-to-text\n"+node+"\n"+motion;
        private bool IsNativeTeaTextHandoff(Slot slot,string motion,string requestKey=null)=>slot?.Pixel!=null&&
            slot.MotionAccepted==NativeTeaTextKey(requestKey??lineKey,motion);

        private void ApplyNativeTeaFeedbackHandoff(Slot slot,string node,string motion)
        {
            if(slot?.Pixel==null||!slot.Shown||!slot.Pixel.Ready)return;
            // Keep the current frame or completed successor. The existing recovery snapshot
            // already carries MotionAccepted, so overlays require no second restoration cache.
            slot.IdleAccepted=true;slot.MotionAccepted=NativeTeaTextKey(node,motion);slot.ExpressionAccepted=slot.MotionAccepted;
            slot.Pixel.SetExpression(CharacterBehaviorFeedback.TeaGradeTag(grade));slot.Pixel.CloseMouth();
        }

        private string NativeTeaFeedbackKey(Slot slot)=>"tea-feedback\n"+(snapshot.CampaignId??"<legacy>")+"\n"+snapshot.Day+"\n"+
            slot.Profile.characterId+"\n"+snapshot.SelectedBaseId+"\n"+snapshot.SelectedAddonId+"\n"+
            snapshot.Temperature+"\n"+snapshot.SteepSeconds+"\n"+snapshot.Grade;

        private void UpdateNativeTeaFeedbackPause()
        {
            if(!nativePixelCharacters||snapshot?.Phase!=Day1Phase.Feedback)return;
            // Feedback has no ordinary dialogue panel. Its absence is not a body-animation pause.
            var paused=view==null||!view.isActiveAndEnabled||view.CinematicSuppressed||view.CinematicInputBlocked;
            PauseNativeTeaSlot(protagonist,paused);PauseNativeTeaSlot(guest,paused);
        }
        private static void PauseNativeTeaSlot(Slot slot,bool paused)
        {if(slot?.Pixel==null||!slot.Shown)return;slot.Pixel.SetPaused(paused);if(slot.Pixel.MouthOpen)slot.Pixel.CloseMouth();}

        public void ApplyTeaPreparationMicroReaction(NeonTeahouse.UI.Production.TeaAromaZone zone, int temperature)
        {
            if (suspended || snapshot == null || snapshot.Phase != Day1Phase.Brewing) return;
            var slot = guest != null && guest.Shown ? guest : protagonist;
            if (slot == null) return;
            string tag = null;
            if (zone == NeonTeahouse.UI.Production.TeaAromaZone.Golden) tag = "tea-grade-a";
            else if (zone == NeonTeahouse.UI.Production.TeaAromaZone.OverSteeped) tag = "tea-grade-c";
            else if (zone == NeonTeahouse.UI.Production.TeaAromaZone.Early) tag = temperature >= 88 ? "tea-grade-b" : "neutral";
            if (string.IsNullOrEmpty(tag)) return;
            if (slot.StaticPortrait != null)
            {
                slot.StaticPortrait.ApplyCue(null, tag, Day1ExpressionCue.ForPhase(snapshot.Phase, snapshot.Grade));
            }
            else if (slot.Pixel != null && slot.Pixel.Ready)
            {
                slot.Pixel.SetExpression(tag);
            }
        }
    }
}
