using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// One-click Android setup and APK build for sideloading (no Play Store, no ads).
/// Menu: Block Buddies → Configure Android / Build APK / Build APK (Development).
/// Command line: Unity.exe -batchmode -quit -projectPath . -buildTarget Android -executeMethod AndroidBuild.BuildApk
///
/// Each build also writes a *.symbols.zip next to the APK. Keep it together with that APK:
/// it turns native crash addresses from "adb logcat -b crash" into function names.
/// </summary>
public static class AndroidBuild
{
    const string ProductName = "Block Buddies";
    const string PackageId = "com.home.blockbuddies";
    const string Version = "0.1.0";
    const int VersionCode = 1;
    const string OutputPath = "Builds/BlockBuddies.apk";
    const string DevOutputPath = "Builds/BlockBuddies-dev.apk";
    static readonly string[] Scenes = { "Assets/Scenes/SampleScene.unity" };

    [MenuItem("Block Buddies/Configure Android Settings")]
    public static void Configure()
    {
        var android = NamedBuildTarget.Android;

        PlayerSettings.productName = ProductName;
        PlayerSettings.companyName = "Home";
        PlayerSettings.SetApplicationIdentifier(android, PackageId);
        PlayerSettings.bundleVersion = Version;
        PlayerSettings.Android.bundleVersionCode = VersionCode;

        // Android 14 (API 34) or newer.
        PlayerSettings.Android.minSdkVersion = (AndroidSdkVersions)34;
        PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;

        PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;

        // Rotate freely: tablet in landscape, phones in portrait.
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
        PlayerSettings.allowedAutorotateToPortrait = true;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown = true;
        PlayerSettings.allowedAutorotateToLandscapeLeft = true;
        PlayerSettings.allowedAutorotateToLandscapeRight = true;

        PlayerSettings.Android.renderOutsideSafeArea = true;
        PlayerSettings.SplashScreen.backgroundColor = new Color32(0x6C, 0x8C, 0xFF, 0xFF);

        // Privacy: no internet, no ads, no analytics, no data collection of any kind.
        PlayerSettings.Android.forceInternetPermission = false;
        PlayerSettings.enableCrashReportAPI = false;
        UnityEditor.EngineDiagnostics.EngineDiagnosticsSettings.enabled = false; // Unity "Insights" engine data
        DisableUnityServices();
        // Install to internal storage only (never an SD card other apps could read).
        PlayerSettings.Android.preferredInstallLocation = AndroidPreferredInstallLocation.ForceInternal;

        EditorUserBuildSettings.buildAppBundle = false;

        // Better crash information: stack traces with file and line numbers, plus a symbols.zip.
        PlayerSettings.SetIl2CppStacktraceInformation(android, Il2CppStacktraceInformation.MethodFileLineNumber);
        UnityEditor.Android.UserBuildSettings.DebugSymbols.level = Unity.Android.Types.DebugSymbolLevel.SymbolTable;
        UnityEditor.Android.UserBuildSettings.DebugSymbols.format = Unity.Android.Types.DebugSymbolFormat.Zip;

        IconGenerator.GenerateAndApply();
        AssetDatabase.SaveAssets();
        Debug.Log("[Block Buddies] Android settings configured.");
    }

    /// <summary>Turns off every Unity cloud service switch in ProjectSettings/UnityConnectSettings.asset.</summary>
    static void DisableUnityServices()
    {
        var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/UnityConnectSettings.asset");
        if (assets == null || assets.Length == 0) return;
        var so = new SerializedObject(assets[0]);
        foreach (var path in new[]
                 {
                     "m_Enabled", "InsightsSettings.m_Enabled", "InsightsSettings.m_EngineDiagnosticsEnabled",
                     "CrashReportingSettings.m_EnableCloudDiagnosticsReporting", "UnityPurchasingSettings.m_Enabled",
                     "UnityAnalyticsSettings.m_Enabled", "UnityAnalyticsSettings.m_InitializeOnStartup",
                     "UnityAdsSettings.m_Enabled", "UnityAdsSettings.m_InitializeOnStartup",
                     "PerformanceReportingSettings.m_Enabled",
                 })
        {
            var prop = so.FindProperty(path);
            if (prop != null) prop.boolValue = false;
        }
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    [MenuItem("Block Buddies/Build APK")]
    public static void BuildApk() => Build(OutputPath, BuildOptions.None);

    /// <summary>
    /// Development build: extra checks, full script stack traces and a "Development Build" watermark.
    /// Slower; use it to chase a problem, not for the kids' everyday copy.
    /// </summary>
    [MenuItem("Block Buddies/Build APK (Development)")]
    public static void BuildApkDevelopment() => Build(DevOutputPath, BuildOptions.Development);

    static void Build(string outputPath, BuildOptions buildOptions)
    {
        Configure();
        Directory.CreateDirectory(Path.GetDirectoryName(outputPath));
        var options = new BuildPlayerOptions
        {
            scenes = Scenes,
            locationPathName = outputPath,
            target = BuildTarget.Android,
            targetGroup = BuildTargetGroup.Android,
            options = buildOptions,
        };
        var report = BuildPipeline.BuildPlayer(options);
        var summary = report.summary;
        if (summary.result == BuildResult.Succeeded)
        {
            Debug.Log($"[Block Buddies] APK built: {Path.GetFullPath(outputPath)} ({summary.totalSize / (1024 * 1024)} MB). " +
                      "Keep the matching .symbols.zip next to it for crash investigation.");
            if (!Application.isBatchMode) EditorUtility.RevealInFinder(outputPath);
        }
        else
        {
            Debug.LogError($"[Block Buddies] Build failed: {summary.result}, {summary.totalErrors} error(s)");
            if (Application.isBatchMode) EditorApplication.Exit(1);
        }
    }
}
