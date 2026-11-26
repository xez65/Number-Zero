// Matrix row F2 (键盘焦点) - the visible half of focus, Stage 8.
//
// The red round measured why this file exists. All eleven buttons the Day 1 slice exposes carry
// uGUI's stock ColorBlock, whose selectedColor is the same colour as its highlightedColor
// (0.961,0.961,0.961,1 against a normal of white), and the three art buttons are on
// Selectable.Transition.SpriteSwap with no selectedSprite assigned at all (Day1View.BuildSpriteState, used by ApplyButtonSprite,
// builds their SpriteState from hover/pressed/disabled only). So on this build a focused control is
// indistinguishable from a hovered one, and for the art buttons from an untouched one - which is the
// opposite of what Day1KeyboardFocusPlayModeTests.AFocusedControlLooksDifferentFromAnUnfocusedOne
// has to be able to assert. playmode-redr2-2.xml carries that reading.
//
// A colour tint cannot answer it: eight buttons are ColorTint and three are SpriteSwap, and the two
// transitions are exclusive on one Selectable. So focus gets its own channel, drawn by the graphic
// rather than tinted through it, which is also what the demo does - art-skin.css:100-106 paints a
// 2 px gold outline with a 3 px offset on :focus-visible, independently of the button's own
// background.
//
// uGUI drives the channel by itself: EventSystem.SetSelectedGameObject executes selectHandler on the
// newly selected object and deselectHandler on the previous one (EventSystem.cs:159-171), so this
// component is told when it starts and stops being the focused control. No polling, no per-frame
// cost, and the ring cannot drift out of sync with the event system's record - there is only one
// source of both.
//
// The ring is uGUI's Outline (UnityEngine.UI.Outline, a Shadow with four offset copies at
// ±effectDistance), enabled only while focused. BaseMeshEffect.OnEnable/OnDisable mark the graphic's
// vertices dirty, so toggling `enabled` is what repaints it.
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace NeonTeahouse.UI
{
    /// <summary>
    /// Draws a gold frame around the control the event system currently holds, for as long as it
    /// holds it. Put it on any GameObject that carries a Graphic and a Selectable.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Graphic))]
    public sealed class Day1FocusRing : MonoBehaviour, ISelectHandler, IDeselectHandler
    {
        /// <summary>
        /// The demo's focus colour: --gold #DAA520 normalised, which is what
        /// art-skin.css:100-106 draws its :focus-visible outline in.
        /// </summary>
        public static readonly Color RingColor = new Color(0.855f, 0.647f, 0.125f, 0.95f);

        /// <summary>
        /// Two design pixels, matching the 2 px of the web's outline. Outline offsets a full copy of
        /// the graphic this far in each of the four diagonal directions, so the frame reads as 2 px
        /// of gold outside the control and 2 px of gold over its inner edge.
        /// </summary>
        public static readonly Vector2 RingDistance = new Vector2(2f, 2f);

        private Outline ring;

        /// <summary>
        /// Whether this control is showing its focus frame right now. The only public ruler for
        /// "focus is visible", alongside the event system's own record of which object is selected.
        /// </summary>
        public bool IsVisible => ring != null && ring.enabled;

        private void Awake()
        {
            ring = GetComponent<Outline>();
            if (ring == null)
            {
                ring = gameObject.AddComponent<Outline>();
            }

            ring.effectColor = RingColor;
            ring.effectDistance = RingDistance;

            // Start from the honest state. If this object happens to be the event system's current
            // selection when it is built, the selectHandler event has already been broadcast and will
            // not come again, so read the record rather than assuming nothing is focused.
            var system = EventSystem.current;
            ring.enabled = system != null && system.currentSelectedGameObject == gameObject;
        }

        public void OnSelect(BaseEventData eventData)
        {
            if (ring != null)
            {
                ring.enabled = true;
            }
        }

        public void OnDeselect(BaseEventData eventData)
        {
            if (ring != null)
            {
                ring.enabled = false;
            }
        }
    }
}
