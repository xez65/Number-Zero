using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace NeonTeahouse.Editor
{
    /// <summary>
    /// Configures dual-platform release metadata (Windows x64 &amp; Android ARM64), app icons,
    /// Android-only ASTC texture compression overrides (keeping Standalone untouched),
    /// and headless Android APK / Windows build entry points for v1.2+.
    /// </summary>
    public static class ProductionMobileBuildTools
    {
        public const string ReleaseVersion = "1.3";
        public const int AndroidVersionCode = 3;
        public const string CompanyName = "NeonTeahouse";
        public const string ProductName = "代号零 长安茶忆录";
        public const string PackageIdentifier = "com.neonteahouse.codenamezero";
        public const string ScenePath = "Assets/NeonTeahouse/Scenes/Day1VerticalSlice.unity";

        public const string IconFullPath = "Assets/NeonTeahouse/Resources/UI/Production/AppIcon/app-icon-512.png";
        public const string IconAndroidBgPath = "Assets/NeonTeahouse/Resources/UI/Production/AppIcon/app-icon-android-bg.png";
        public const string IconAndroidFgPath = "Assets/NeonTeahouse/Resources/UI/Production/AppIcon/app-icon-android-fg.png";

        private static readonly string[] AndroidTextureOverrideRoots =
        {
            "Assets/NeonTeahouse/ProductionCharacters",
            "Assets/NeonTeahouse/Cinematics/ProductionCG20261117",
            "Assets/NeonTeahouse/Cinematics/ProductionVideos20261129/TransitionCards",
        };

        [MenuItem("Neon Teahouse/Release/Configure v1.3 Dual-Platform Settings And Icons")]
        public static void ConfigureReleaseSettingsAndIcons()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            var fullIcon = ConfigureIconTexture(IconFullPath);
            var androidBg = ConfigureIconTexture(IconAndroidBgPath);
            var androidFg = ConfigureIconTexture(IconAndroidFgPath);

            // Shared identity & version
            PlayerSettings.companyName = CompanyName;
            PlayerSettings.productName = ProductName;
            PlayerSettings.bundleVersion = ReleaseVersion;

            // Application identifiers
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone, PackageIdentifier);
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, PackageIdentifier);

            // Landscape orientation lock for mobile (PC ignores orientation settings)
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;

            // Android ARM64 IL2CPP configuration (required for Live2D libLive2DCubismCore.so arm64-v8a)
            PlayerSettings.Android.bundleVersionCode = AndroidVersionCode;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevel34;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.maxAspectRatio = 2.4f;
            PlayerSettings.Android.requestedVisibleInsets = AndroidWindowInsetsType.None;
            PlayerSettings.Android.renderOutsideSafeArea = true;
            PlayerSettings.Android.useCustomKeystore = false;
            PlayerSettings.Android.keystoreName = "";
            PlayerSettings.Android.keyaliasName = "";

            // Default + Standalone icons
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { fullIcon }, IconKind.Any);
            var standaloneSizes = PlayerSettings.GetIconSizes(NamedBuildTarget.Standalone, IconKind.Application);
            if (standaloneSizes != null && standaloneSizes.Length > 0)
            {
                var icons = new Texture2D[standaloneSizes.Length];
                for (var i = 0; i < icons.Length; i++) icons[i] = fullIcon;
                PlayerSettings.SetIcons(NamedBuildTarget.Standalone, icons, IconKind.Application);
            }

            // Android Legacy, Round & Adaptive icons (via reflection so asmdef needs no Android extension ref)
            ConfigureAndroidPlatformIcons(fullIcon, androidBg, androidFg);

            // Apply Android-only ASTC_6x6 compression on heavy character/CG textures (never modifying Standalone)
            var updatedTextures = ApplyAndroidTextureCompressionOverrides();
            var updatedPlugins = ConfigureLive2DAndroidPluginImporters();

            AssetDatabase.SaveAssets();
            Debug.Log("ProductionMobileBuildTools.ConfigureReleaseSettingsAndIcons completed: version=" +
                      ReleaseVersion + ", code=" + AndroidVersionCode + ", androidTextureOverrides=" + updatedTextures +
                      ", live2DPluginsFixed=" + updatedPlugins);
        }

        [MenuItem("Neon Teahouse/Release/Build Android ARM64 APK")]
        public static void BuildAndroidApk()
        {
            ConfigureReleaseSettingsAndIcons();
            ConfigureAndroidExternalToolsFromEnvironment();

            var folder = Path.GetFullPath(Environment.GetEnvironmentVariable("NEON_ANDROID_OUTPUT") ?? "deliverables/NeonTeahouse-Android-v1.3");
            Directory.CreateDirectory(folder);
            var apkName = Environment.GetEnvironmentVariable("NEON_ANDROID_APK_NAME");
            if (string.IsNullOrWhiteSpace(apkName))
                apkName = "NeonTeahouse-Android-arm64-v" + ReleaseVersion + ".apk";
            var apkPath = Path.Combine(folder, apkName);

            var keystorePath = Environment.GetEnvironmentVariable("NEON_ANDROID_KEYSTORE");
            var keystorePass = Environment.GetEnvironmentVariable("NEON_ANDROID_KEYSTORE_PASS");
            var keyAlias = Environment.GetEnvironmentVariable("NEON_ANDROID_KEYALIAS");
            var keyPass = Environment.GetEnvironmentVariable("NEON_ANDROID_KEYALIAS_PASS");

            var useCustomKeystore = !string.IsNullOrWhiteSpace(keystorePath) && File.Exists(keystorePath) &&
                                    !string.IsNullOrWhiteSpace(keystorePass) && !string.IsNullOrWhiteSpace(keyAlias) &&
                                    !string.IsNullOrWhiteSpace(keyPass);
            if (!useCustomKeystore)
                throw new InvalidOperationException("缺少 Android 签名密钥环境变量（NEON_ANDROID_KEYSTORE / PASS / KEYALIAS）。");

            var previousTarget = EditorUserBuildSettings.activeBuildTarget;
            var previousGroup = EditorUserBuildSettings.selectedBuildTargetGroup;
            try
            {
                PlayerSettings.Android.useCustomKeystore = true;
                PlayerSettings.Android.keystoreName = keystorePath;
                PlayerSettings.Android.keystorePass = keystorePass;
                PlayerSettings.Android.keyaliasName = keyAlias;
                PlayerSettings.Android.keyaliasPass = keyPass;
                EditorUserBuildSettings.buildAppBundle = false;

                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = new[] { ScenePath },
                    locationPathName = apkPath,
                    target = BuildTarget.Android,
                    options = BuildOptions.None,
                });

                var summary = report.summary;
                var fileBytes = File.Exists(apkPath) ? new FileInfo(apkPath).Length : 0L;
                var json = "{\"result\":\"" + summary.result + "\",\"warnings\":" + summary.totalWarnings +
                           ",\"errors\":" + summary.totalErrors + ",\"bytes\":" + fileBytes +
                           ",\"version\":\"" + ReleaseVersion + "\",\"versionCode\":" + AndroidVersionCode +
                           ",\"packageId\":\"" + PackageIdentifier + "\",\"architecture\":\"arm64-v8a\",\"apk\":\"" +
                           Path.GetFileName(apkPath) + "\"}";
                File.WriteAllText(Path.Combine(folder, "build-summary-android.json"), json);
                Debug.Log("BuildAndroidApk summary: " + json);

                if (summary.result != BuildResult.Succeeded || summary.totalErrors > 0)
                    throw new InvalidOperationException("Android APK build failed: " + summary.result + " (errors=" + summary.totalErrors + ")");
            }
            finally
            {
                // Never persist local keystore paths or credentials into ProjectSettings.asset
                PlayerSettings.Android.useCustomKeystore = false;
                PlayerSettings.Android.keystoreName = "";
                PlayerSettings.Android.keystorePass = "";
                PlayerSettings.Android.keyaliasName = "";
                PlayerSettings.Android.keyaliasPass = "";
                AssetDatabase.SaveAssets();
                if (previousTarget != BuildTarget.Android && previousGroup != BuildTargetGroup.Unknown)
                    EditorUserBuildSettings.SwitchActiveBuildTarget(previousGroup, previousTarget);
            }
        }

        private static Texture2D ConfigureIconTexture(string assetPath)
        {
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null)
                throw new InvalidOperationException("缺少应用图标贴图：" + assetPath);

            var changed = importer.textureType != TextureImporterType.Default ||
                          !importer.sRGBTexture ||
                          !importer.alphaIsTransparency ||
                          importer.mipmapEnabled ||
                          importer.npotScale != TextureImporterNPOTScale.None ||
                          importer.textureCompression != TextureImporterCompression.Uncompressed ||
                          importer.maxTextureSize != 512;
            if (changed)
            {
                importer.textureType = TextureImporterType.Default;
                importer.sRGBTexture = true;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.maxTextureSize = 512;
                importer.filterMode = FilterMode.Bilinear;
                importer.SaveAndReimport();
            }

            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
            if (tex == null) throw new InvalidOperationException("无法加载应用图标贴图：" + assetPath);
            return tex;
        }

        private static void ConfigureAndroidPlatformIcons(Texture2D fullIcon, Texture2D androidBg, Texture2D androidFg)
        {
            var kindType = FindLoadedType("UnityEditor.Android.AndroidPlatformIconKind");
            if (kindType == null)
            {
                Debug.LogWarning("AndroidPlatformIconKind unavailable; falling back to default Android icon slot.");
                var sizes = PlayerSettings.GetIconSizes(NamedBuildTarget.Android, IconKind.Application);
                if (sizes != null && sizes.Length > 0)
                {
                    var arr = new Texture2D[sizes.Length];
                    for (var i = 0; i < arr.Length; i++) arr[i] = fullIcon;
                    PlayerSettings.SetIcons(NamedBuildTarget.Android, arr, IconKind.Application);
                }
                return;
            }

            ApplyAndroidKindIcons(kindType, "Legacy", new[] { fullIcon });
            ApplyAndroidKindIcons(kindType, "Round", new[] { fullIcon });
            ApplyAndroidKindIcons(kindType, "Adaptive", new[] { androidBg, androidFg });
        }

        private static void ApplyAndroidKindIcons(Type kindType, string fieldName, Texture2D[] textures)
        {
            var prop = kindType.GetProperty(fieldName, BindingFlags.Public | BindingFlags.Static);
            var field = kindType.GetField(fieldName, BindingFlags.Public | BindingFlags.Static);
            var kindObj = prop != null ? prop.GetValue(null) : (field != null ? field.GetValue(null) : null);
            if (!(kindObj is PlatformIconKind kind)) return;

            var icons = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, kind);
            if (icons == null || icons.Length == 0) return;
            for (var i = 0; i < icons.Length; i++)
                icons[i].SetTextures(textures);
            PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android, kind, icons);
        }

        private static int ApplyAndroidTextureCompressionOverrides()
        {
            var updated = 0;
            AssetDatabase.StartAssetEditing();
            try
            {
                for (var r = 0; r < AndroidTextureOverrideRoots.Length; r++)
                {
                    var root = AndroidTextureOverrideRoots[r];
                    if (!Directory.Exists(root)) continue;
                    var guids = AssetDatabase.FindAssets("t:Texture2D", new[] { root });
                    for (var i = 0; i < guids.Length; i++)
                    {
                        var path = AssetDatabase.GUIDToAssetPath(guids[i]);
                        if (string.IsNullOrEmpty(path)) continue;
                        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                        if (importer == null) continue;

                        var android = importer.GetPlatformTextureSettings("Android");
                        var targetSize = path.Contains("/model.4096/") ? 2048 : 2048;
                        if (android.overridden && android.maxTextureSize == targetSize &&
                            android.format == TextureImporterFormat.ASTC_6x6 && android.compressionQuality == 50)
                            continue;

                        android.name = "Android";
                        android.overridden = true;
                        android.maxTextureSize = targetSize;
                        android.format = TextureImporterFormat.ASTC_6x6;
                        android.compressionQuality = 50;
                        importer.SetPlatformTextureSettings(android);
                        importer.SaveAndReimport();
                        updated++;
                    }
                }
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }
            return updated;
        }

        private static int ConfigureLive2DAndroidPluginImporters()
        {
            const string pluginsRoot = "Assets/Live2D/Cubism/Plugins";
            if (!Directory.Exists(pluginsRoot)) return 0;
            var updated = 0;
            var allFiles = Directory.GetFiles(pluginsRoot, "*", SearchOption.AllDirectories);
            for (var i = 0; i < allFiles.Length; i++)
            {
                var rel = allFiles[i].Replace('\\', '/');
                if (rel.EndsWith(".meta", StringComparison.OrdinalIgnoreCase) ||
                    rel.EndsWith(".cs", StringComparison.OrdinalIgnoreCase) ||
                    rel.EndsWith(".asmref", StringComparison.OrdinalIgnoreCase) ||
                    rel.EndsWith(".md", StringComparison.OrdinalIgnoreCase) ||
                    rel.EndsWith(".txt", StringComparison.OrdinalIgnoreCase))
                    continue;

                var importer = AssetImporter.GetAtPath(rel) as PluginImporter;
                if (importer == null) continue;

                var isAndroidArm64 = rel.Contains("/Android/arm64-v8a/");
                var isAndroidX8664 = rel.Contains("/Android/x86_64/");
                var isAndroidArmv7 = rel.Contains("/Android/armeabi-v7a/");

                if (isAndroidArm64 || isAndroidX8664 || isAndroidArmv7)
                {
                    var cpu = isAndroidArm64 ? "ARM64" : (isAndroidX8664 ? "x86_64" : "ARMv7");
                    importer.SetCompatibleWithAnyPlatform(false);
                    importer.SetCompatibleWithEditor(false);
                    importer.SetCompatibleWithPlatform(BuildTarget.StandaloneWindows64, false);
                    importer.SetCompatibleWithPlatform(BuildTarget.StandaloneWindows, false);
                    importer.SetCompatibleWithPlatform(BuildTarget.Android, true);
                    importer.SetPlatformData(BuildTarget.Android, "CPU", cpu);
                    importer.SaveAndReimport();
                    updated++;
                }
                else
                {
                    // Never allow iOS / HarmonyOS / Linux / macOS / Windows / Experimental binaries to collide on Android
                    if (importer.GetCompatibleWithAnyPlatform())
                    {
                        var keepEditor = importer.GetCompatibleWithEditor();
                        var keepWin64 = importer.GetCompatibleWithPlatform(BuildTarget.StandaloneWindows64);
                        var keepWin32 = importer.GetCompatibleWithPlatform(BuildTarget.StandaloneWindows);
                        importer.SetCompatibleWithAnyPlatform(false);
                        importer.SetCompatibleWithEditor(keepEditor);
                        importer.SetCompatibleWithPlatform(BuildTarget.StandaloneWindows64, keepWin64);
                        importer.SetCompatibleWithPlatform(BuildTarget.StandaloneWindows, keepWin32);
                    }
                    importer.SetCompatibleWithPlatform(BuildTarget.Android, false);
                    importer.SaveAndReimport();
                    updated++;
                }
            }
            return updated;
        }

        private static void ConfigureAndroidExternalToolsFromEnvironment()
        {
            var defaultRoot = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "UnityAndroidTools");
            var jdkPath = Environment.GetEnvironmentVariable("NEON_ANDROID_JDK") ?? Path.Combine(defaultRoot, "OpenJDK");
            var sdkPath = Environment.GetEnvironmentVariable("NEON_ANDROID_SDK") ?? Path.Combine(defaultRoot, "SDK");
            var ndkPath = Environment.GetEnvironmentVariable("NEON_ANDROID_NDK") ?? Path.Combine(defaultRoot, "NDK");

            var extType = FindLoadedType("UnityEditor.Android.AndroidExternalToolsSettings");
            if (extType == null)
                throw new InvalidOperationException("UnityEditor.Android.Extensions 未加载，请确认已安装 Android Build Support。");

            SetStaticProp(extType, "jdkRootPath", jdkPath);
            SetStaticProp(extType, "sdkRootPath", sdkPath);
            SetStaticProp(extType, "ndkRootPath", ndkPath);
            Debug.Log("Configured AndroidExternalToolsSettings: JDK=" + jdkPath + ", SDK=" + sdkPath + ", NDK=" + ndkPath);
        }

        private static Type FindLoadedType(string fullName)
        {
            var direct = Type.GetType(fullName);
            if (direct != null) return direct;
            var assemblies = AppDomain.CurrentDomain.GetAssemblies();
            for (var i = 0; i < assemblies.Length; i++)
            {
                var t = assemblies[i].GetType(fullName, false);
                if (t != null) return t;
            }
            return null;
        }

        private static void SetStaticProp(Type type, string propName, string value)
        {
            if (string.IsNullOrWhiteSpace(value) || !Directory.Exists(value))
                throw new DirectoryNotFoundException("Missing Android tool directory for " + propName + ": " + value);
            var prop = type.GetProperty(propName, BindingFlags.Public | BindingFlags.Static);
            if (prop != null && prop.CanWrite)
                prop.SetValue(null, value);
            else
                Debug.LogWarning("Could not write AndroidExternalToolsSettings." + propName);
        }
    }
}
