using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// One-click Android setup and builds: an APK for sideloading, an App Bundle (AAB) for Google Play.
/// Free forever, no ads, no tracking either way.
/// Menu: Block Buddies → Configure Android / Build APK / Build APK (Development) / Build App Bundle (Google Play).
/// Command line: Unity.exe -batchmode -quit -projectPath . -buildTarget Android -executeMethod AndroidBuild.BuildApk
///               (or AndroidBuild.BuildAppBundle)
///
/// Each build also writes a symbols zip next to its output, renamed to say which build it belongs to
/// (e.g. BlockBuddies-0.1.0-v1-apk.symbols.zip). Keep it together with that APK/AAB:
/// it turns native crash addresses from "adb logcat -b crash" into function names.
/// The AAB also carries the symbols inside it, so Play Console can name functions in its crash reports.
///
/// Signing: APKs use this PC's Unity debug key. The App Bundle is signed with the Play upload key (see UploadKey),
/// switched on only for that build and switched off again afterwards, so its path never stays in ProjectSettings.
/// </summary>
public static class AndroidBuild
{
    const string ProductName = "Block Buddies";
    // Permanent once published on Google Play (a new id is a different app). Chosen by the owner, Dec 2026.
    const string PackageId = "io.github.leoneces.blockbuddies";
    const string Version = "0.1.1";
    const int VersionCode = 2;
    // Pinned instead of "Auto" (newest installed SDK), so an SDK update can't change behavior untested.
    // Google Play needs 36+ for new apps and updates (since Aug 2026). Raise it when Play requires it.
    const int TargetSdk = 36;
    const string OutputPath = "Builds/BlockBuddies.apk";
    const string DevOutputPath = "Builds/BlockBuddies-dev.apk";
    const string AabOutputPath = "Builds/BlockBuddies.aab";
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
        PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)TargetSdk;

        PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.IL2CPP);
        // 64-bit (required by Play) plus 32-bit ARM, for older or low-end tablets running a 32-bit Android
        // (owner's request, Dec 2026: some family devices aren't ARM64). Play delivers only the matching
        // libraries to each device; the sideload APK carries both and is bigger.
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARMv7 | AndroidArchitecture.ARM64;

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

        // APK with the debug key by default; BuildAppBundle switches to AAB + upload key only for its own build.
        EditorUserBuildSettings.buildAppBundle = false;
        PlayerSettings.Android.useCustomKeystore = false;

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
    public static void BuildApk() => Build(OutputPath, BuildOptions.None, appBundle: false);

    /// <summary>
    /// Development build: extra checks, full script stack traces and a "Development Build" watermark.
    /// Slower; use it to chase a problem, not for the kids' everyday copy.
    /// </summary>
    [MenuItem("Block Buddies/Build APK (Development)")]
    public static void BuildApkDevelopment() => Build(DevOutputPath, BuildOptions.Development, appBundle: false);

    /// <summary>
    /// Release App Bundle for uploading to Google Play (Play no longer accepts APKs for new apps).
    /// It can't be installed directly; use the APK for sideloading. Every upload needs a higher VersionCode.
    /// </summary>
    [MenuItem("Block Buddies/Build App Bundle (Google Play)")]
    public static void BuildAppBundle() => Build(AabOutputPath, BuildOptions.None, appBundle: true);

    static void Build(string outputPath, BuildOptions buildOptions, bool appBundle)
    {
        string uploadPassword = null;
        if (appBundle)
        {
            // Ask and check first, so a missing key or wrong password fails in seconds.
            uploadPassword = UploadKey.GetPassword(out var keyError);
            if (uploadPassword == null)
            {
                Fail("Can't sign the App Bundle. " + keyError);
                return;
            }
        }

        Configure();
        Directory.CreateDirectory(Path.GetDirectoryName(outputPath));
        var kind = appBundle ? "App Bundle" : "APK";
        var symbols = UnityEditor.Android.UserBuildSettings.DebugSymbols.format;
        var started = DateTime.UtcNow.AddSeconds(-2);
        BuildReport report;
        try
        {
            EditorUserBuildSettings.buildAppBundle = appBundle;
            if (appBundle)
            {
                UnityEditor.Android.UserBuildSettings.DebugSymbols.format =
                    Unity.Android.Types.DebugSymbolFormat.Zip | Unity.Android.Types.DebugSymbolFormat.IncludeInBundle;
                PlayerSettings.Android.useCustomKeystore = true;
                PlayerSettings.Android.keystoreName = UploadKey.KeystorePath;
                PlayerSettings.Android.keyaliasName = UploadKey.Alias;
                PlayerSettings.Android.keystorePass = uploadPassword;
                PlayerSettings.Android.keyaliasPass = uploadPassword; // PKCS12: key and store share one password
            }

            report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = Scenes,
                locationPathName = outputPath,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = buildOptions,
            });
        }
        finally
        {
            // Leave the Editor in its normal APK state, whatever happened.
            EditorUserBuildSettings.buildAppBundle = false;
            UnityEditor.Android.UserBuildSettings.DebugSymbols.format = symbols;
            if (appBundle)
            {
                ClearUploadKeySettings();
            }
        }

        var summary = report.summary;
        if (summary.result == BuildResult.Succeeded)
        {
            var symbolsZip = RenameSymbols(outputPath, appBundle, started);
            Debug.Log($"[Block Buddies] {kind} built: {Path.GetFullPath(outputPath)} " +
                      $"({new FileInfo(outputPath).Length / (1024 * 1024)} MB). " +
                      $"Keep {Path.GetFileName(symbolsZip ?? "its .symbols.zip")} next to it for crash investigation.");
            if (!Application.isBatchMode) EditorUtility.RevealInFinder(outputPath);
        }
        else
        {
            Fail($"Build failed: {summary.result}, {summary.totalErrors} error(s). See the Console.");
        }
    }

    /// <summary>
    /// Switches signing back to the debug key and empties the keystore fields, then saves, in case the build
    /// saved ProjectSettings with the keystore path in it. The fields are cleared on the serialized asset:
    /// setting keystoreName = "" through the API stores "{inproject}: " instead of an empty value.
    /// </summary>
    static void ClearUploadKeySettings()
    {
        PlayerSettings.Android.useCustomKeystore = false;
        PlayerSettings.Android.keystorePass = "";
        PlayerSettings.Android.keyaliasPass = "";
        var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
        if (assets != null && assets.Length > 0)
        {
            var so = new SerializedObject(assets[0]);
            foreach (var path in new[] { "AndroidKeystoreName", "AndroidKeyaliasName" })
            {
                var prop = so.FindProperty(path);
                if (prop != null) prop.stringValue = "";
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }
        AssetDatabase.SaveAssets();
    }

    static void Fail(string message)
    {
        Debug.LogError("[Block Buddies] " + message);
        if (Application.isBatchMode) EditorApplication.Exit(1);
        else EditorUtility.DisplayDialog("Block Buddies build", message, "OK");
    }

    /// <summary>
    /// Unity names the symbols zip after the output file and version only, so the APK and the AAB of one
    /// version would overwrite each other's. Renames this build's zip to e.g. "BlockBuddies-0.1.0-v1-aab.symbols.zip".
    /// </summary>
    static string RenameSymbols(string outputPath, bool appBundle, DateTime sinceUtc)
    {
        var dir = Path.GetDirectoryName(Path.GetFullPath(outputPath));
        var target = Path.Combine(dir,
            $"{Path.GetFileNameWithoutExtension(outputPath)}-{Version}-v{VersionCode}-{(appBundle ? "aab" : "apk")}.symbols.zip");
        var fresh = new DirectoryInfo(dir).GetFiles("*.symbols.zip")
            .Where(f => f.LastWriteTimeUtc >= sinceUtc && !string.Equals(f.FullName, target, StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(f => f.LastWriteTimeUtc)
            .FirstOrDefault();
        if (fresh == null)
        {
            Debug.LogWarning("[Block Buddies] No new .symbols.zip found next to the build.");
            return null;
        }
        if (File.Exists(target)) File.Delete(target);
        fresh.MoveTo(target);
        return target;
    }
}
