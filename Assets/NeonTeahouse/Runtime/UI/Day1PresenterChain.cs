using System.Collections.Generic;
using System.Text;
using NeonTeahouse.Flow;

namespace NeonTeahouse.UI
{
    /// <summary>
    /// The global half of spec 3.8 ruling 3: which backend owns the character screen is one stored
    /// setting, and this class is the only place that turns it into the primary/fallback nesting
    /// <see cref="CharacterPresenterRouter"/> expects.
    ///
    /// It is a plain value object rather than a component, and it takes
    /// <see cref="ICharacterPresenter"/> slots, so the eight tier/slot combinations are testable
    /// without a scene and without a bake on disk - the presenters themselves are MonoBehaviours,
    /// and the frame one needs a Canvas plus a readable library before it reports ready.
    ///
    /// Two rules the router makes unavoidable:
    ///  - a missing slot is skipped, not an error. Day 1 has shipped on this behaviour since the
    ///    bake landed (Day1Bootstrap.BuildPresenterChain early-returned to the Cubism-first chain
    ///    when the sequence frames were not on disk), and a machine without the bake must keep the
    ///    ladder it has rather than throw.
    ///  - a chain with one live tier is that tier, unwrapped. <see cref="CharacterPresenterRouter"
    ///    .Show"/> shows the primary and hides the fallback (CharacterPresenterRouter.Show, not a
    ///    line number: that file's header comments move and the citation would rot), so
    ///    Router(x, x) - which is what StaticOnly would otherwise build - hides the only presenter
    ///    it has. This is why <see cref="Presenter"/> is typed as the interface and not as a
    ///    router: the caller hands it straight to the game and never needs to know whether a
    ///    wrapper exists.
    ///
    /// Under <see cref="PresenterMode.FramePrimary"/> - the default, and the only mode Day 1 can
    /// reach without editing a save - the result is the same nesting the bootstrap hardcoded before
    /// this class existed. Day1PresenterChainTests pins that equality as a string.
    /// </summary>
    public sealed class Day1PresenterChain
    {
        public PresenterMode Mode { get; private set; }

        /// <summary>
        /// The tier asked for, or the next one down if it was not supplied. This is what a caller
        /// reports ("primary is the bake", "primary is the sprite because nothing else was
        /// available"), which is why it survives an empty <see cref="Presenter"/>.
        /// </summary>
        public ICharacterPresenter Primary { get; private set; }

        /// <summary>
        /// What to hand to the game: a router, or the single tier standing on its own. Null only
        /// when no tier at all was supplied, which <see cref="BuildReport"/> then explains.
        /// </summary>
        public ICharacterPresenter Presenter { get; private set; }

        public string BuildReport { get; private set; }

        private Day1PresenterChain(
            PresenterMode mode,
            ICharacterPresenter primary,
            ICharacterPresenter presenter,
            string buildReport)
        {
            Mode = mode;
            Primary = primary;
            Presenter = presenter;
            BuildReport = buildReport;
        }

        /// <summary>
        /// Build the chain for <paramref name="mode"/> out of the three tiers this machine actually
        /// has. A null slot is absent: the mode decides the order, the nulls decide how far down it
        /// gets.
        /// </summary>
        public static Day1PresenterChain Build(
            PresenterMode mode,
            ICharacterPresenter frame,
            ICharacterPresenter cubism,
            ICharacterPresenter staticPresenter)
        {
            var tiers = OrderedTiers(mode, frame, cubism, staticPresenter);

            if (tiers.Count == 0)
            {
                return new Day1PresenterChain(
                    mode,
                    null,
                    null,
                    "no character presenter is available for mode " + mode +
                    ": every tier reported null.");
            }

            var presenter = tiers[tiers.Count - 1];
            for (var index = tiers.Count - 2; index >= 0; index--)
            {
                presenter = new CharacterPresenterRouter(tiers[index], presenter);
            }

            var report = new StringBuilder();
            report.Append("mode ").Append(mode).Append(", chain ");
            for (var index = 0; index < tiers.Count; index++)
            {
                report.Append(index == 0 ? "" : " -> ").Append(TierName(tiers[index]));
            }

            if (tiers.Count == 1)
            {
                report.Append(" (single tier, not wrapped: a router would hide it from itself)");
            }

            return new Day1PresenterChain(mode, tiers[0], presenter, report.ToString());
        }

        /// <summary>
        /// The mode's preference order, with the absent tiers removed. Everything else in this
        /// class follows from that one list, which is what makes the collapse rules testable in
        /// the open: FramePrimary and CubismPrimary differ only in the order, StaticOnly only in
        /// the length.
        /// </summary>
        private static List<ICharacterPresenter> OrderedTiers(
            PresenterMode mode,
            ICharacterPresenter frame,
            ICharacterPresenter cubism,
            ICharacterPresenter staticPresenter)
        {
            var tiers = new List<ICharacterPresenter>();
            switch (mode)
            {
                case PresenterMode.CubismPrimary:
                    Add(tiers, cubism);
                    Add(tiers, frame);
                    Add(tiers, staticPresenter);
                    break;
                case PresenterMode.StaticOnly:
                    Add(tiers, staticPresenter);
                    break;
                default:
                    Add(tiers, frame);
                    Add(tiers, cubism);
                    Add(tiers, staticPresenter);
                    break;
            }

            return tiers;
        }

        private static void Add(List<ICharacterPresenter> tiers, ICharacterPresenter tier)
        {
            if (tier != null)
            {
                tiers.Add(tier);
            }
        }

        /// <summary>
        /// Short human label for the log line. Names the concrete component rather than an enum, so
        /// the sentence reads the same in a log picked up after the fact.
        /// </summary>
        private static string TierName(ICharacterPresenter tier)
        {
            if (tier is FengFrameCharacterPresenter)
            {
                return "sequence frames";
            }

            if (tier is CubismCharacterPresenter)
            {
                return "real-time model";
            }

            if (tier is StaticCharacterPresenter)
            {
                return "static sprite";
            }

            return tier.GetType().Name;
        }
    }
}
