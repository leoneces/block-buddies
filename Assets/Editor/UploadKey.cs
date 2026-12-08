using System;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// The Google Play upload key that signs the App Bundle (Play App Signing re-signs it with Google's key).
///
/// The keystore lives OUTSIDE the project and must never be committed (.gitignore blocks *.jks / *.keystore):
/// %USERPROFILE%\keys\blockbuddies-upload.jks by default, or the path in the BB_KEYSTORE environment variable.
/// Its backup (file + password) is in the owner's password manager.
///
/// The password is never written to disk. It comes from the BB_KEYSTORE_PASS environment variable
/// (command-line builds) or a prompt (Editor), is checked with keytool before the long build starts,
/// and stays in memory until the next script reload.
/// </summary>
static class UploadKey
{
    public const string Alias = "upload";
    const string PathEnv = "BB_KEYSTORE";
    const string PassEnv = "BB_KEYSTORE_PASS";
    const string CheckEnv = "BB_KEYTOOL_CHECK";

    static string sessionPassword;

    public static string KeystorePath
    {
        get
        {
            var fromEnv = Environment.GetEnvironmentVariable(PathEnv);
            return !string.IsNullOrEmpty(fromEnv)
                ? fromEnv
                : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "keys", "blockbuddies-upload.jks");
        }
    }

    /// <summary>The checked password, or null (with the reason in <paramref name="error"/>).</summary>
    public static string GetPassword(out string error)
    {
        error = null;
        var path = KeystorePath;
        if (!File.Exists(path))
        {
            error = $"Upload keystore not found: {path}\nRestore it from the password manager, or set {PathEnv} to its path.";
            return null;
        }
        if (sessionPassword != null) return sessionPassword;

        var password = Environment.GetEnvironmentVariable(PassEnv);
        if (string.IsNullOrEmpty(password))
        {
            if (Application.isBatchMode)
            {
                error = $"Set the {PassEnv} environment variable to the upload keystore password.";
                return null;
            }
            password = PasswordPrompt.Ask(path);
            if (password == null)
            {
                error = "Cancelled: no upload key password entered.";
                return null;
            }
        }

        if (!Check(path, password, out error)) return null;
        sessionPassword = password;
        return password;
    }

    /// <summary>Opens the keystore with keytool (a second), so a wrong password fails now, not after a long build.</summary>
    static bool Check(string path, string password, out string error)
    {
        error = null;
        var jdk = UnityEditor.Android.AndroidExternalToolsSettings.jdkRootPath;
        if (string.IsNullOrEmpty(jdk))
            jdk = Path.Combine(BuildPipeline.GetPlaybackEngineDirectory(BuildTarget.Android, BuildOptions.None), "OpenJDK");
        var keytool = Path.Combine(jdk, "bin", Application.platform == RuntimePlatform.WindowsEditor ? "keytool.exe" : "keytool");
        if (!File.Exists(keytool))
        {
            Debug.LogWarning($"[Block Buddies] keytool not found at {keytool}; skipping the upload key password check.");
            return true;
        }

        var psi = new System.Diagnostics.ProcessStartInfo(keytool, $"-list -keystore \"{path}\" -alias {Alias} -storepass:env {CheckEnv}")
        {
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true,
        };
        // Handed over in the child's environment, never on its command line (other programs can read those).
        psi.Environment[CheckEnv] = password;
        using var process = System.Diagnostics.Process.Start(psi);
        var output = process.StandardOutput.ReadToEnd() + process.StandardError.ReadToEnd();
        process.WaitForExit();
        if (process.ExitCode == 0) return true;

        error = output.Contains("password was incorrect")
            ? "Wrong upload key password."
            : "keytool couldn't open the upload key:\n" + output.Trim();
        return false;
    }
}

/// <summary>Small modal window asking for the upload key password (masked; Enter builds, Esc cancels).</summary>
class PasswordPrompt : EditorWindow
{
    static string result;
    string password = "";
    string keystorePath;
    bool focused;

    public static string Ask(string path)
    {
        result = null;
        var window = CreateInstance<PasswordPrompt>();
        window.titleContent = new GUIContent("Google Play upload key");
        window.keystorePath = path;
        window.minSize = window.maxSize = new Vector2(460, 130);
        window.ShowModal(); // blocks until the window closes
        return result;
    }

    void OnGUI()
    {
        var e = Event.current;
        var submit = e.type == EventType.KeyDown && (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter);
        var cancel = e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape;

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Password of the upload keystore (kept in memory only):", EditorStyles.wordWrappedLabel);
        EditorGUILayout.LabelField(keystorePath, EditorStyles.miniLabel);
        GUI.SetNextControlName("password");
        password = EditorGUILayout.PasswordField(password);
        if (!focused)
        {
            EditorGUI.FocusTextInControl("password");
            focused = true;
        }

        GUILayout.FlexibleSpace();
        using (new EditorGUILayout.HorizontalScope())
        {
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("Cancel", GUILayout.Width(90)) || cancel)
            {
                Close();
                GUIUtility.ExitGUI();
            }
            if ((GUILayout.Button("Build", GUILayout.Width(90)) || submit) && password.Length > 0)
            {
                result = password;
                Close();
                GUIUtility.ExitGUI();
            }
        }
        EditorGUILayout.Space();
    }
}
