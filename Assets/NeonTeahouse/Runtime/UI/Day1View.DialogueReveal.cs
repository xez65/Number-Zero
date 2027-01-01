using System;
using UnityEngine;

namespace NeonTeahouse.UI
{
    public sealed partial class Day1View
    {
        [SerializeField] private bool revealDialogue;
        [SerializeField, Range(1, 80)] private float dialogueCharactersPerSecond = 24;
        private bool instantDialogueReveal;
        private readonly DialogueRevealSession dialogueReveal = new DialogueRevealSession();
        private StableDialogueRevealText dialogueRevealMesh;
        private bool revealBound;
        private string revealingKey, revealingText;
        public event Action<DialogueRevealState> DialogueRevealChanged;
        public DialogueRevealState DialogueRevealState => dialogueReveal.State;
        internal bool IsDialogueRevealSettled => !revealDialogue || dialogueReveal.State.IsComplete;
        public bool DialoguePaused => ScreenTransitionBlocked || VisibleModal != null || CinematicInputBlocked || IsV2WorkshopOpen ||
            dialoguePanel == null || !dialoguePanel.activeInHierarchy || !isActiveAndEnabled;

        public void ConfigureTextSpeed(NeonTeahouse.UI.Production.TextSpeedPreset preset)
        {
            switch (preset)
            {
                case NeonTeahouse.UI.Production.TextSpeedPreset.Slow:
                    instantDialogueReveal = false;
                    dialogueCharactersPerSecond = 14f;
                    break;
                case NeonTeahouse.UI.Production.TextSpeedPreset.Fast:
                    instantDialogueReveal = false;
                    dialogueCharactersPerSecond = 48f;
                    break;
                case NeonTeahouse.UI.Production.TextSpeedPreset.Instant:
                    instantDialogueReveal = true;
                    if (revealDialogue) dialogueReveal.Complete();
                    break;
                default:
                    instantDialogueReveal = false;
                    dialogueCharactersPerSecond = 24f;
                    break;
            }
        }

        public void EnableDialogueReveal(bool enabled)
        {
            revealDialogue = enabled;
            if (!enabled)
            {
                dialogueReveal.Complete();
                if (dialogueRevealMesh != null) dialogueRevealMesh.enabled = false;
                return;
            }
            RefreshDialogueReveal();
        }

        private void RefreshDialogueReveal()
        {
            if (!revealDialogue || dialogueText == null) return;
            if (dialogueRevealMesh == null)
            {
                dialogueRevealMesh = dialogueText.GetComponent<StableDialogueRevealText>();
                if (dialogueRevealMesh == null)
                    dialogueRevealMesh = dialogueText.gameObject.AddComponent<StableDialogueRevealText>();
            }
            dialogueRevealMesh.enabled = true;
            if (!revealBound)
            {
                dialogueReveal.Changed += state =>
                {
                    if (dialogueRevealMesh != null) dialogueRevealMesh.SetVisibleSourceLength(state.VisibleUtf16Length);
                    DialogueRevealChanged?.Invoke(state);
                };
                revealBound = true;
            }
            var text = dialogueText.text ?? "";
            var key = CurrentDialogueLineKey;
            var changed = key != revealingKey || text != revealingText || dialogueReveal.State.WasCancelled;
            if (changed)
            {
                revealingKey = key;
                revealingText = text;
                dialogueRevealMesh.SetText(text, text);
                var speaker = CurrentDialogueLine?.speakerId;
                // Legacy lines may have only the public name; map canonical identities explicitly.
                if (string.IsNullOrEmpty(speaker)) speaker = RevealSpeakerId(CurrentDialogueLine?.speaker);
                dialogueReveal.Begin(key, speaker, text, dialogueCharactersPerSecond, !string.IsNullOrEmpty(speaker));
                // Choices, prompts and non-dialogue status must be immediately usable.
                if (CurrentDialogueLine == null || instantDialogueReveal) dialogueReveal.Complete();
            }
            else if (instantDialogueReveal && !dialogueReveal.State.IsComplete)
            {
                dialogueReveal.Complete();
            }
            dialogueReveal.SetPaused(DialoguePaused);
        }

        private void TickDialogueReveal()
        {
            if (!revealDialogue) return;
            RefreshDialogueReveal();
            dialogueReveal.Advance(Time.unscaledDeltaTime);
        }

        private bool CompleteRevealingDialogue()
        {
            if (!revealDialogue || dialogueReveal.State.IsComplete || dialogueReveal.State.WasCancelled) return false;
            dialogueReveal.Complete();
            return true;
        }

        private void OnDisable() { ResetScreenTransitions(); readingSession.Stop(); if (revealDialogue) dialogueReveal.Cancel(); }

        private static string RevealSpeakerId(string speaker)
        {
            switch (speaker)
            {
                case "椎名立希": case "立希": return "taki";
                case "千早爱音": case "爱音": return "anon";
                case "长崎素世": case "素世": return "suyo";
                case "乐奈": case "要乐奈": return "eri";
                case "高松灯": case "灯": return "tomori";
                case "丰川祥子": case "祥子": return "sakiko";
                default: return null;
            }
        }
    }
}
