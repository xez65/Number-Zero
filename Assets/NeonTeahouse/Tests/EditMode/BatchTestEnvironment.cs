using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace NeonTeahouse.Tests
{
    internal static class BatchTestEnvironment
    {
        [InitializeOnLoadMethod]
        private static void Prepare()
        {
            if (!Application.isBatchMode || !Environment.GetCommandLineArgs().Contains("-runTests")) return;
            // The Assistant package explicitly provides this hook for unrelated strict LogAssert
            // tests. Prevent its unused subprocess from starting; keep normal editor use intact.
            var relay = AppDomain.CurrentDomain.GetAssemblies()
                .Select(a => a.GetType("Unity.Relay.Editor.RelayService")).FirstOrDefault(t => t != null);
            relay?.GetMethod("SuppressAutoStart", BindingFlags.Public | BindingFlags.Static)?.Invoke(null, null);
        }
    }
}
