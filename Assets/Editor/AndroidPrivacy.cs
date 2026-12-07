using System.IO;
using System.Text.RegularExpressions;
using UnityEditor.Android;
using UnityEngine;

/// <summary>
/// Privacy guarantees, applied after Unity generates the Android Gradle project:
///  1. No network permissions. They are removed from Unity's manifests, and the manifest merger is
///     told to drop them from any library too. Without INTERNET the app cannot send data anywhere.
///  2. Internal storage only (the default was preferExternal).
///  3. No backups. android:allowBackup="false" plus data-extraction rules that exclude everything,
///     so Android's Google cloud backup and device-to-device transfer never copy scores or the name.
/// </summary>
public class AndroidPrivacy : IPostGenerateGradleAndroidProject
{
    public int callbackOrder => 999;

    static readonly string[] Blocked =
    {
        "android.permission.INTERNET",
        "android.permission.ACCESS_NETWORK_STATE",
        "android.permission.ACCESS_WIFI_STATE",
        "com.google.android.gms.permission.AD_ID",
    };

    const string RulesName = "bb_no_backup";
    const string Rules =
        "<?xml version=\"1.0\" encoding=\"utf-8\"?>\n" +
        "<data-extraction-rules>\n" +
        "  <cloud-backup>\n" +
        "    <exclude domain=\"root\" path=\".\" />\n    <exclude domain=\"file\" path=\".\" />\n" +
        "    <exclude domain=\"database\" path=\".\" />\n    <exclude domain=\"sharedpref\" path=\".\" />\n" +
        "    <exclude domain=\"external\" path=\".\" />\n" +
        "  </cloud-backup>\n" +
        "  <device-transfer>\n" +
        "    <exclude domain=\"root\" path=\".\" />\n    <exclude domain=\"file\" path=\".\" />\n" +
        "    <exclude domain=\"database\" path=\".\" />\n    <exclude domain=\"sharedpref\" path=\".\" />\n" +
        "    <exclude domain=\"external\" path=\".\" />\n" +
        "  </device-transfer>\n" +
        "</data-extraction-rules>\n";

    public void OnPostGenerateGradleAndroidProject(string unityLibraryPath)
    {
        var root = Path.GetDirectoryName(unityLibraryPath);
        var launcher = Path.Combine(root, "launcher", "src", "main");

        foreach (var manifest in new[]
                 {
                     Path.Combine(unityLibraryPath, "src", "main", "AndroidManifest.xml"),
                     Path.Combine(launcher, "AndroidManifest.xml"),
                 })
        {
            if (!File.Exists(manifest)) continue;
            var xml = File.ReadAllText(manifest);
            foreach (var perm in Blocked)
                xml = Regex.Replace(xml, @"\s*<uses-permission[^>]*""" + Regex.Escape(perm) + @"""[^>]*/>", "");
            if (!xml.Contains("xmlns:tools="))
                xml = xml.Replace("<manifest ", "<manifest xmlns:tools=\"http://schemas.android.com/tools\" ");
            var removals = "";
            foreach (var perm in Blocked)
                removals += "\n  <uses-permission android:name=\"" + perm + "\" tools:node=\"remove\" />";
            int at = xml.IndexOf('>', xml.IndexOf("<manifest")) + 1;
            xml = xml.Insert(at, removals);
            File.WriteAllText(manifest, xml);
        }

        // Backups off: the launcher (app) manifest has the highest merge priority, so it wins.
        var appManifest = Path.Combine(launcher, "AndroidManifest.xml");
        if (File.Exists(appManifest))
        {
            Directory.CreateDirectory(Path.Combine(launcher, "res", "xml"));
            File.WriteAllText(Path.Combine(launcher, "res", "xml", RulesName + ".xml"), Rules);
            var xml = File.ReadAllText(appManifest);
            xml = Regex.Replace(xml, @"<application\b", "<application android:allowBackup=\"false\" " +
                "android:fullBackupContent=\"false\" android:dataExtractionRules=\"@xml/" + RulesName + "\" " +
                "tools:replace=\"android:allowBackup,android:fullBackupContent,android:dataExtractionRules\"", RegexOptions.None, System.TimeSpan.FromSeconds(1));
            // Internal storage only: never on an SD card that other apps could read.
            xml = Regex.Replace(xml, @"android:installLocation=""[^""]*""", "android:installLocation=\"internalOnly\"");
            File.WriteAllText(appManifest, xml);
        }

        Debug.Log("[Block Buddies] Privacy: network permissions removed, backups disabled.");
    }
}
