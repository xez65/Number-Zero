using NeonTeahouse.UI.Production;
using UnityEngine;

namespace NeonTeahouse.UI
{
    public sealed partial class Day1View
    {
        private static bool IsFormalCinematicTransform(Transform target)=>target!=null&&target.GetComponentInParent<FormalCinematicControls>(true)!=null;
    }
}
