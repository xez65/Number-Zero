using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonTeahouse.UI
{
    /// <summary>
    /// Pairs two presenters: the primary owns the screen while it is ready, the fallback takes the
    /// picture over when it is not, and Hide() clears both. That half is the Stage 7 ladder and
    /// CharacterPresenterContractTests pins it line for line, so nothing below moves it.
    ///
    /// Spec 3.8 ruling 3 adds per-cue REFUSAL: this router asks CanServe for each tagged cue.
    /// The global TIER selection is decided before this router is built - Day1PresenterChain
    /// reads the stored PresenterMode through Day1Bootstrap.RebuildPresenterChain and hands this
    /// class its primary and fallback - so a router instance never re-reads the mode itself.
    /// A tag the primary has no asset
    /// for goes to the other side; a tag neither side has becomes one recorded line rather than
    /// a silent no-op. That is what makes
    /// "we are not baking this expression's frames" a reviewable routing result (the ledger's
    /// 路由可覆盖 column) instead of an unexplained missing animation, and it is why the two backends'
    /// tag tables are read by the coverage test in task 18 rather than guessed from here.
    /// </summary>
    public sealed class CharacterPresenterRouter :
        ICharacterPresenter,
        ITaggableCharacterPresenter
    {
        private readonly ICharacterPresenter primary;
        private readonly ICharacterPresenter fallback;
        private readonly List<string> cueDecisions = new List<string>();
        private readonly HashSet<string> cueKeys = new HashSet<string>();

        public CharacterPresenterRouter(
            ICharacterPresenter primary,
            ICharacterPresenter fallback)
        {
            this.primary = primary ?? throw new ArgumentNullException(nameof(primary));
            this.fallback = fallback ?? throw new ArgumentNullException(nameof(fallback));
        }

        public bool IsReady => primary.IsReady;

        /// <summary>
        /// One line per distinct cue decision since this router was built, in first-seen order:
        /// "redirect" when the cue moved to the other side, "gap" when neither side can play it.
        /// Stage 13 dumps this after a walkthrough to fill in the 路由可覆盖 rows of the ledger, and
        /// the tests read it instead of catching Debug.LogWarning because an EditMode row that
        /// depends on log timing is a row that flakes.
        /// </summary>
        public IReadOnlyList<string> CueDecisions => cueDecisions;

        public void Show()
        {
            if (primary.IsReady)
            {
                primary.Show();
                fallback.Hide();
            }
            else
            {
                fallback.Show();
                primary.Hide();
            }
        }

        public void Hide()
        {
            primary.Hide();
            fallback.Hide();
        }

        public void PlayIdle()
        {
            Active().PlayIdle();
        }

        public void PlayGesture(CharacterGesture gesture)
        {
            Active().PlayGesture(gesture);
        }

        public void SetExpression(CharacterExpression expression)
        {
            Active().SetExpression(expression);
        }

        public void SetSpeaking(bool speaking)
        {
            Active().SetSpeaking(speaking);
        }

        public void StopAndReset()
        {
            Active().StopAndReset();
        }

        /// <summary>
        /// Whether either tier of this chain can put <paramref name="tag">tag</paramref> on screen
        /// right now. Deliberately public rather than an explicit interface implementation: the
        /// Day 1 chain is a router whose fallback is another router, and the outer tier has to ask
        /// the inner one this question through the same interface.
        /// </summary>
        public bool CanServe(string tag)
        {
            if (string.IsNullOrEmpty(tag))
            {
                return false;
            }

            var primaryTaggable = primary as ITaggableCharacterPresenter;
            if (primary.IsReady && primaryTaggable != null && primaryTaggable.CanServe(tag))
            {
                return true;
            }

            var fallbackTaggable = fallback as ITaggableCharacterPresenter;
            return fallbackTaggable != null && fallbackTaggable.CanServe(tag);
        }

        public void PlayTaggedMotion(string tag, bool loop)
        {
            var target = CueTarget(tag, "motion");
            if (target != null)
            {
                target.PlayTaggedMotion(tag, loop);
            }
        }

        public void PlayTaggedExpression(string tag)
        {
            var target = CueTarget(tag, "expression");
            if (target != null)
            {
                target.PlayTaggedExpression(tag);
            }
        }

        private ICharacterPresenter Active()
        {
            return primary.IsReady ? primary : fallback;
        }

        /// <summary>
        /// The per-cue half of the two-level switch. Two shapes of "the primary does not take this":
        /// it is off screen (then the fallback is the picture the player sees, and the primary must
        /// not even be asked), or it is on screen without the asset (then the cue alone moves down
        /// the chain, while the plain cues stay where Show() put them). A primary that implements
        /// no tag surface at all is treated as the second case, because dropping the request there
        /// would lose a cue the other side can play.
        /// </summary>
        private ITaggableCharacterPresenter CueTarget(string tag, string cueKind)
        {
            if (string.IsNullOrEmpty(tag))
            {
                Record("gap", cueKind, tag, "the tag is empty");
                return null;
            }

            if (!primary.IsReady)
            {
                var unreadyChain = fallback as ITaggableCharacterPresenter;
                if (unreadyChain != null && unreadyChain.CanServe(tag))
                {
                    Record("redirect", cueKind, tag, "primary is not ready");
                    return unreadyChain;
                }

                Record(
                    "gap",
                    cueKind,
                    tag,
                    "primary is not ready and the fallback cannot serve it - neither side can " +
                    "serve it, so this is a content gap, not a routing choice");
                return null;
            }

            var primaryTaggable = primary as ITaggableCharacterPresenter;
            if (primaryTaggable != null && primaryTaggable.CanServe(tag))
            {
                return primaryTaggable;
            }

            var fallbackTaggable = fallback as ITaggableCharacterPresenter;
            if (fallbackTaggable != null && fallbackTaggable.CanServe(tag))
            {
                Record(
                    "redirect",
                    cueKind,
                    tag,
                    primaryTaggable == null
                        ? "primary delivers no tags at all"
                        : "primary cannot serve this tag");
                return fallbackTaggable;
            }

            Record(
                "gap",
                cueKind,
                tag,
                "neither side can serve it - this is a content gap, not a routing choice");
            return null;
        }

        private void Record(string kind, string cueKind, string tag, string reason)
        {
            var key = kind + ":" + cueKind + ":" + tag;
            if (!cueKeys.Add(key))
            {
                return;
            }

            var line = "CharacterPresenterRouter: " + kind + " " + cueKind + " cue \"" +
                (string.IsNullOrEmpty(tag) ? "<empty>" : tag) + "\" - " + reason + ".";
            cueDecisions.Add(line);

            // ASCII only: this line is new English text, which is also why it cannot disturb the
            // 585-codepoint glyph pin (Group C adds no Chinese literal anywhere).
            Debug.LogWarning(line);
        }
    }
}