// Stage 8 helper (not part of any test): dump the real member surface of the engine and uGUI
// types Stage 8's assertions want to touch.
//
// Why this exists: the first probe round died on CS1061 for a member this file's author was
// certain existed (Canvas.targetTexture), and the compiler is the only oracle here - the engine
// DLLs cannot be inspected from outside Unity (ReflectionOnly loads returned no UnityEngine.Canvas
// type at all, measured 2026-09-23). Rather than spend one batchmode round per guess, this driver
// lists what is actually there once, in a single -executeMethod call that runs no tests and needs
// no play mode.
//
// It is also the record of what Stage 8 deliberately does NOT use: anything absent from this dump
// cannot appear in a red test.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace NeonTeahouse.Editor
{
    /// <summary>
    /// Writes a member listing for the types Stage 8 plans to assert against. ASCII-only output;
    /// run it with -executeMethod NeonTeahouse.Editor.Day1AccessibilityApiProbe.Run and point
    /// DAY1_API_PROBE_OUT at the file to write.
    /// </summary>
    public static class Day1AccessibilityApiProbe
    {
        private const string OutputVariable = "DAY1_API_PROBE_OUT";

        private static readonly Type[] ProbedTypes =
        {
            typeof(Canvas),
            typeof(CanvasScaler),
            typeof(RectTransform),
            typeof(Selectable),
            typeof(Button),
            typeof(EventSystem),
            typeof(BaseInputModule),
            typeof(StandaloneInputModule),
            typeof(PointerEventData),
            typeof(AxisEventData),
            typeof(GraphicRaycaster),
            typeof(Image),
            typeof(Text),
        };

        public static void Run()
        {
            var path = Environment.GetEnvironmentVariable(OutputVariable);
            if (string.IsNullOrEmpty(path))
            {
                Debug.LogError(OutputVariable + " is not set; refusing to guess where to write.");
                return;
            }

            var report = new StringBuilder();
            report.AppendLine("Unity " + Application.unityVersion +
                " api surface probe, " + DateTime.Now.ToString("s", CultureInfo.InvariantCulture));
            report.AppendLine("Screen " + Screen.width + "x" + Screen.height +
                ", displays " + Display.displays.Length +
                ", Display.main.system " + Display.main.systemWidth + "x" + Display.main.systemHeight +
                ", Display.main.rendering " + Display.main.renderingWidth + "x" + Display.main.renderingHeight);

            foreach (var type in ProbedTypes)
            {
                report.AppendLine();
                report.AppendLine("== " + type.FullName + " (assembly " +
                    ShortAssembly(type.Assembly) + ", base " +
                    (type.BaseType == null ? "-" : type.BaseType.Name) + ")");
                AppendMembers(report, "properties", type.GetProperties(
                    BindingFlags.Public | BindingFlags.NonPublic |
                    BindingFlags.Instance | BindingFlags.Static));
                AppendMembers(report, "methods", type.GetMethods(
                    BindingFlags.Public | BindingFlags.NonPublic |
                    BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly));
                AppendMembers(report, "fields", type.GetFields(
                    BindingFlags.Public | BindingFlags.NonPublic |
                    BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly));
            }

            foreach (var name in new[]
            {
                "UnityEngine.StandaloneRenderResize",
                "UnityEngine.RenderTexture",
                "UnityEngine.RectTransformUtility",
                "UnityEngine.UI.LayoutGroup",
                "UnityEngine.UI.HorizontalLayoutGroup",
                "UnityEngine.UI.VerticalLayoutGroup",
                "UnityEngine.UI.GridLayoutGroup",
                "UnityEngine.UI.ContentSizeFitter",
            })
            {
                var found = Type.GetType(name);
                if (found == null)
                {
                    found = AppDomain.CurrentDomain.GetAssemblies()
                        .Select(assembly => assembly.GetType(name))
                        .FirstOrDefault(type => type != null);
                }

                report.AppendLine();
                report.AppendLine("== lookup " + name + " -> " +
                    (found == null ? "NOT FOUND" : found.Assembly.GetName().Name));
                if (found == null)
                {
                    continue;
                }

                if (found.IsEnum)
                {
                    report.AppendLine("   enum: " + string.Join(", ",
                        Enum.GetNames(found)));
                    continue;
                }

                AppendMembers(report, "properties", found.GetProperties(
                    BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static));
                AppendMembers(report, "methods", found.GetMethods(
                    BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static |
                    BindingFlags.DeclaredOnly));
            }

            var directory = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            File.WriteAllText(path, report.ToString(), new UTF8Encoding(false));
            Debug.Log("Day1AccessibilityApiProbe wrote " + path +
                " (" + report.Length + " chars)");
        }

        private static void AppendMembers(StringBuilder report, string kind, IEnumerable<MemberInfo> members)
        {
            var names = members
                .Where(member => !member.Name.StartsWith("get_", StringComparison.Ordinal) &&
                                !member.Name.StartsWith("set_", StringComparison.Ordinal))
                .Select(Describe)
                .Distinct()
                .OrderBy(name => name, StringComparer.Ordinal)
                .ToList();
            report.AppendLine("   " + kind + " (" + names.Count + "): " + string.Join(" | ", names));
        }

        private static string Describe(MemberInfo member)
        {
            var method = member as MethodInfo;
            if (method == null)
            {
                return member.Name;
            }

            var parameters = method.GetParameters();
            if (parameters.Length == 0)
            {
                return member.Name + "()";
            }

            return member.Name + "(" + parameters.Length + ")";
        }

        private static string ShortAssembly(Assembly assembly)
        {
            return assembly.GetName().Name;
        }
    }
}
