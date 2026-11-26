using UnityEngine;

namespace MacacaGames
{
    /// <summary>Preserves the packages' session-local int pool keys across Unity's EntityId API migration.</summary>
    public static class MacacaObjectIdentity
    {
        public static int InstanceId(UnityEngine.Object value)
        {
#if UNITY_6000_5_OR_NEWER
            return unchecked((int)EntityId.ToULong(value.GetEntityId()));
#else
            return value.GetInstanceID();
#endif
        }
    }
}
