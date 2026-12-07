using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

namespace BlockBuddies.Data
{
    /// <summary>
    /// Keeps a log on the device so problems can be investigated later, even without a cable.
    /// Every session writes a small file with device info; each error or exception is written with
    /// its stack trace plus the last lines logged before it. Only the last few sessions are kept.
    /// Nothing leaves the device.
    ///
    /// Native crashes (engine or graphics driver) kill the process before scripts can react; those
    /// only appear in "adb logcat -b crash". The breadcrumbs in the file still show what led up to them.
    /// </summary>
    public static class CrashLog
    {
        public const int ContextLines = 200;
        public const int MaxSessionsKept = 5;
        const int MaxDetailedErrors = 50;
        const int MaxMessageLength = 4000;

        public struct ErrorEntry
        {
            public DateTime Time;
            public LogType Type;
            public string Message;
            public string StackTrace;
            public int Count;
        }

        static readonly object Gate = new object();
        static readonly Queue<string> recent = new Queue<string>();
        static readonly List<ErrorEntry> errors = new List<ErrorEntry>();
        static string sessionFile;
        static bool started;
        static int detailedWritten;

        public static string LogDirectory => Path.Combine(Application.persistentDataPath, "logs");
        public static string CurrentSessionFile => sessionFile;

        /// <summary>Errors seen in this session (newest last), with repeats counted.</summary>
        public static List<ErrorEntry> SessionErrors
        {
            get { lock (Gate) return new List<ErrorEntry>(errors); }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        public static void Start()
        {
            if (started) return;
            started = true;
            try
            {
                Directory.CreateDirectory(LogDirectory);
                PruneOldSessions(MaxSessionsKept - 1);
                sessionFile = Path.Combine(LogDirectory, $"session-{DateTime.Now:yyyyMMdd-HHmmss}.txt");
                File.WriteAllText(sessionFile, Header());
            }
            catch (Exception e)
            {
                sessionFile = null;
                Debug.LogWarning($"CrashLog could not create its file: {e.Message}");
            }
            Application.logMessageReceivedThreaded += OnLog;
            Application.lowMemory += () => Debug.LogWarning("Low memory warning from the system");
        }

        static string Header()
        {
            var sb = new StringBuilder();
            sb.AppendLine("Block Buddies diagnostics log");
            sb.AppendLine($"Started:   {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            sb.AppendLine($"App:       {Application.productName} {Application.version} ({Application.identifier})");
            sb.AppendLine($"Unity:     {Application.unityVersion}");
            sb.AppendLine($"Device:    {SystemInfo.deviceModel}");
            sb.AppendLine($"OS:        {SystemInfo.operatingSystem}");
            sb.AppendLine($"CPU:       {SystemInfo.processorType} x{SystemInfo.processorCount}");
            sb.AppendLine($"Memory:    {SystemInfo.systemMemorySize} MB");
            sb.AppendLine($"Graphics:  {SystemInfo.graphicsDeviceName} ({SystemInfo.graphicsDeviceVersion})");
            sb.AppendLine($"Screen:    {Screen.width}x{Screen.height} @ {Screen.dpi:0} dpi");
            sb.AppendLine(new string('=', 60));
            return sb.ToString();
        }

        static void OnLog(string message, string stackTrace, LogType type)
        {
            if (message != null && message.Length > MaxMessageLength) message = message.Substring(0, MaxMessageLength) + "…";
            string time = DateTime.Now.ToString("HH:mm:ss.fff");
            bool isError = type == LogType.Error || type == LogType.Exception || type == LogType.Assert;

            lock (Gate)
            {
                recent.Enqueue($"{time} [{Short(type)}] {FirstLine(message)}");
                while (recent.Count > ContextLines) recent.Dequeue();

                if (!isError) return;

                // Repeated errors (e.g. one per frame) are counted, not written again.
                for (int i = 0; i < errors.Count; i++)
                {
                    if (errors[i].Message == message && errors[i].StackTrace == stackTrace)
                    {
                        var e = errors[i];
                        e.Count++;
                        errors[i] = e;
                        if (e.Count == 2 || e.Count % 100 == 0)
                            Append($"{time} (repeated x{e.Count}) {FirstLine(message)}\n");
                        return;
                    }
                }

                errors.Add(new ErrorEntry { Time = DateTime.Now, Type = type, Message = message, StackTrace = stackTrace, Count = 1 });
                if (detailedWritten >= MaxDetailedErrors)
                {
                    if (detailedWritten == MaxDetailedErrors)
                        Append($"{time} Too many different errors; only counting from now on.\n");
                    detailedWritten++;
                    return;
                }
                detailedWritten++;

                var sb = new StringBuilder();
                sb.AppendLine();
                sb.AppendLine($"##### {type.ToString().ToUpperInvariant()} at {time} #####");
                sb.AppendLine(message);
                sb.AppendLine(string.IsNullOrWhiteSpace(stackTrace) ? "(no stack trace)" : stackTrace.TrimEnd());
                sb.AppendLine($"--- last {recent.Count} log lines before this ---");
                foreach (var line in recent) sb.AppendLine(line);
                sb.AppendLine(new string('-', 60));
                Append(sb.ToString());
            }
        }

        static void Append(string text)
        {
            if (sessionFile == null) return;
            try { File.AppendAllText(sessionFile, text); }
            catch { /* never let logging break the game */ }
        }

        /// <summary>Adds a line to this session's file (for app milestones like "game over").</summary>
        public static void Note(string text)
        {
            lock (Gate) Append($"{DateTime.Now:HH:mm:ss.fff} {text}\n");
        }

        static string Short(LogType t) => t switch
        {
            LogType.Log => "I",
            LogType.Warning => "W",
            LogType.Error => "E",
            LogType.Assert => "A",
            LogType.Exception => "X",
            _ => "?",
        };

        static string FirstLine(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            int nl = s.IndexOf('\n');
            return nl < 0 ? s : s.Substring(0, nl);
        }

        /// <summary>Session log files, newest first.</summary>
        public static List<string> SessionFiles()
        {
            try
            {
                if (!Directory.Exists(LogDirectory)) return new List<string>();
                return Directory.GetFiles(LogDirectory, "session-*.txt").OrderByDescending(f => f).ToList();
            }
            catch { return new List<string>(); }
        }

        /// <summary>Reads a log file; very long files are cut to their end (the most recent part).</summary>
        public static string ReadFile(string path, int maxChars = 12000)
        {
            try
            {
                string text;
                lock (Gate) text = File.ReadAllText(path);
                if (text.Length <= maxChars) return text;
                int headerEnd = text.IndexOf("=====", StringComparison.Ordinal);
                string header = headerEnd > 0 ? text.Substring(0, text.IndexOf('\n', headerEnd) + 1) : "";
                return header + "… (start cut, showing the newest part) …\n" + text.Substring(text.Length - (maxChars - header.Length));
            }
            catch (Exception e)
            {
                return "Could not read log: " + e.Message;
            }
        }

        /// <summary>True if the file contains at least one error or exception.</summary>
        public static bool HasErrors(string path)
        {
            try
            {
                lock (Gate) return File.ReadAllText(path).Contains("##### ");
            }
            catch { return false; }
        }

        /// <summary>Deletes old sessions, keeping the current one.</summary>
        public static void ClearOldSessions()
        {
            lock (Gate)
            {
                foreach (var f in SessionFiles())
                    if (f != sessionFile)
                        try { File.Delete(f); } catch { }
                errors.Clear();
            }
        }

        static void PruneOldSessions(int keep)
        {
            var files = SessionFiles();
            for (int i = keep; i < files.Count; i++)
                try { File.Delete(files[i]); } catch { }
        }
    }
}
