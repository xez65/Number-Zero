using System;
using System.Threading.Tasks;
using MCPForUnity.Editor.Services;
using MCPForUnity.Editor.Services.Transport;
using UnityEditor;
using UnityEngine;

namespace NeonTeahouse.Editor
{
    /// <summary>
    /// Reliable local HTTP server + bridge startup for MCP-for-Unity.
    /// The package's own auto-start can silently skip on fresh installs,
    /// so this mirror runs after every domain load and connects the bridge.
    /// </summary>
    [InitializeOnLoad]
    public static class McpHttpServerAutoStart
    {
        private const string UseHttpTransportPref = "MCPForUnity.UseHttpTransport";
        private const string AutoStartPref = "MCPForUnity.AutoStartOnLoad";
        private static int attempts;
        private static bool started;

        static McpHttpServerAutoStart()
        {
            Debug.Log("[McpAutoStart] static ctor running");
            EditorApplication.update += OnUpdate;
        }

        private static void OnUpdate()
        {
            if (started)
            {
                return;
            }

            started = true;
            EditorApplication.update -= OnUpdate;
            TryStart();
        }

        private static async void TryStart()
        {
            try
            {
                Debug.Log("[McpAutoStart] TryStart: useHttp=" +
                    EditorPrefs.GetBool(UseHttpTransportPref, true) +
                    " auto=" + EditorPrefs.GetBool(AutoStartPref, false));
                if (!EditorPrefs.GetBool(UseHttpTransportPref, true) ||
                    !EditorPrefs.GetBool(AutoStartPref, false))
                {
                    return;
                }

                if (MCPServiceLocator.TransportManager.IsRunning(TransportMode.Http))
                {
                    return;
                }

                if (MCPServiceLocator.Server.IsLocalHttpServerReachable())
                {
                    await ConnectAsync();
                    return;
                }

                if (!MCPServiceLocator.Server.StartLocalHttpServer(quiet: true))
                {
                    Debug.LogWarning("[McpAutoStart] StartLocalHttpServer returned false");
                    Retry();
                    return;
                }

                Debug.Log("[McpAutoStart] StartLocalHttpServer OK; waiting for reachability");
                await WaitAndConnectAsync();
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[McpAutoStart] " + ex.Message);
                Retry();
            }
        }

        private static void Retry()
        {
            if (++attempts < 10)
            {
                started = false;
                EditorApplication.update += OnUpdate;
            }
        }

        private static async Task WaitAndConnectAsync()
        {
            var deadline = DateTime.UtcNow.AddMinutes(3);
            while (DateTime.UtcNow < deadline)
            {
                try
                {
                    // TransportManager.IsRunning only says the client-side
                    // transport object exists, not that the bridge accepted a
                    // session, so it must not short-circuit the connect below.
                    if (MCPServiceLocator.Server.IsLocalHttpServerReachable())
                    {
                        await ConnectAsync();
                        return;
                    }
                }
                catch
                {
                    // services not ready yet; keep polling
                }

                await Task.Delay(500);
            }

            Debug.LogWarning("[McpAutoStart] server did not become reachable in time");
        }

        private static async Task ConnectAsync()
        {
            bool ok = await MCPServiceLocator.TransportManager.StartAsync(TransportMode.Http);
            Debug.Log("[McpAutoStart] HTTP bridge connected=" + ok);
        }
    }
}
