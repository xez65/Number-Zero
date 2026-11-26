using UnityEngine;
using UnityEngine.EventSystems;

namespace NeonTeahouse.ReleaseReadiness
{
    /// <summary>Consumes Enter-to-stop before the normal Submit path can also serve the cup.</summary>
    public sealed class TeaSampleInputModule : StandaloneInputModule
    {
        public ServiceComparisonSample owner;

        public override void Process()
        {
            // Check immediately before Submit, even when another component changed focus
            // after ServiceComparisonSample.Update ran earlier in this frame.
            owner?.EnsureReviewFocus();
#if ENABLE_LEGACY_INPUT_MANAGER
            if (owner != null && owner.IsSteeping &&
                (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)))
            {
                owner.TeaAction();
                return;
            }
#endif
            base.Process();
            owner?.EnsureReviewFocus();
        }
    }
}
