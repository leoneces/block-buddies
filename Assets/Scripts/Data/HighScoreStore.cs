using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace BlockBuddies.Data
{
    [Serializable]
    public class ScoreEntry
    {
        public int score;
        public int lines;
        public int level;
        public string date; // yyyy-MM-dd
    }

    /// <summary>Top 10 scores for this device, saved as JSON in the app's private storage.</summary>
    public class HighScoreStore
    {
        public const int MaxEntries = 10;

        [Serializable]
        class FileData { public List<ScoreEntry> entries = new List<ScoreEntry>(); }

        readonly string path;
        FileData data = new FileData();

        public IReadOnlyList<ScoreEntry> Entries => data.entries;
        public int Best => data.entries.Count > 0 ? data.entries[0].score : 0;

        public HighScoreStore(string filePath)
        {
            path = filePath;
            Load();
        }

        public static string DefaultPath => Path.Combine(Application.persistentDataPath, "scores.json");

        public void Load()
        {
            data = new FileData();
            try
            {
                if (File.Exists(path))
                {
                    var loaded = JsonUtility.FromJson<FileData>(File.ReadAllText(path));
                    if (loaded?.entries != null) data = loaded;
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning($"Could not read high scores: {e.Message}");
            }
            data.entries.Sort((a, b) => b.score.CompareTo(a.score));
            Trim();
        }

        /// <summary>Would this score get onto the list?</summary>
        public bool Qualifies(int score) =>
            score > 0 && (data.entries.Count < MaxEntries || score > data.entries[data.entries.Count - 1].score);

        /// <summary>Adds the score if it makes the top 10. Returns its 0-based rank, or -1.</summary>
        public int Submit(ScoreEntry entry)
        {
            if (!Qualifies(entry.score)) return -1;
            int rank = 0;
            // Ties go below existing entries: the earlier score keeps its place.
            while (rank < data.entries.Count && data.entries[rank].score >= entry.score) rank++;
            data.entries.Insert(rank, entry);
            Trim();
            Save();
            return rank < MaxEntries ? rank : -1;
        }

        public void ResetAll()
        {
            data.entries.Clear();
            Save();
        }

        void Trim()
        {
            if (data.entries.Count > MaxEntries)
                data.entries.RemoveRange(MaxEntries, data.entries.Count - MaxEntries);
        }

        void Save()
        {
            try
            {
                var dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                var tmp = path + ".tmp";
                File.WriteAllText(tmp, JsonUtility.ToJson(data, true));
                if (File.Exists(path)) File.Delete(path);
                File.Move(tmp, path);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"Could not save high scores: {e.Message}");
            }
        }
    }
}
