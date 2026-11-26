using System;
using System.Reflection;
using UnityEngine;

namespace NeonTeahouse.UI
{
    /// <summary>
    /// 2D Animation 15.1 creates a GPU fallback on every scene load, even without SpriteSkin.
    /// Its normal cleanup belongs to a deformation manager that this game never needs.
    /// Release the package-owned fallback through its own method at application shutdown.
    /// </summary>
    public static class SpriteSkinShutdownCleanup
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Register()
        {
            Application.quitting -= ReleaseFallbackBuffer;
            Application.quitting += ReleaseFallbackBuffer;
        }

        public static void ReleaseFallbackBuffer()
        {
            var system = Type.GetType("UnityEngine.U2D.Animation.GpuDeformationSystem, Unity.2D.Animation.Runtime");
            if (system == null) return; // The optional package is not installed.
            var clear = system.GetMethod("ClearFallbackBuffer", BindingFlags.Static | BindingFlags.NonPublic);
            if (clear == null)
            {
                Debug.LogWarning("SpriteSkinShutdownCleanup: the installed 2D Animation package changed its fallback cleanup API.");
                return;
            }
            clear.Invoke(null, null);
        }
    }
}
