using System;
using UnityEngine;

namespace BlockBuddies.Data
{
    /// <summary>Player options, saved with PlayerPrefs.</summary>
    public static class Settings
    {
        const string SfxKey = "bb.sfx";
        const string MusicKey = "bb.music";
        const string NameKey = "bb.name";

        public static event Action Changed;

        public static bool SoundEffects
        {
            get => PlayerPrefs.GetInt(SfxKey, 1) == 1;
            set { PlayerPrefs.SetInt(SfxKey, value ? 1 : 0); PlayerPrefs.Save(); Changed?.Invoke(); }
        }

        public static bool Music
        {
            get => PlayerPrefs.GetInt(MusicKey, 1) == 1;
            set { PlayerPrefs.SetInt(MusicKey, value ? 1 : 0); PlayerPrefs.Save(); Changed?.Invoke(); }
        }

        public static string PlayerName
        {
            get => PlayerPrefs.GetString(NameKey, "");
            set { PlayerPrefs.SetString(NameKey, Clean(value)); PlayerPrefs.Save(); Changed?.Invoke(); }
        }

        /// <summary>Names are shown in rich-text labels: drop markup characters and cap the length.</summary>
        static string Clean(string name)
        {
            var s = (name ?? "").Replace("<", "").Replace(">", "").Trim();
            return s.Length > 14 ? s.Substring(0, 14).Trim() : s;
        }

        public static bool HasName => !string.IsNullOrWhiteSpace(PlayerName);

        /// <summary>The name for friendly messages, or a fallback.</summary>
        public static string DisplayName => HasName ? PlayerName : "Buddy";
    }
}
