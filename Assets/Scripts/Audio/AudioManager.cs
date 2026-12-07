using System.Collections.Generic;
using BlockBuddies.Data;
using UnityEngine;

namespace BlockBuddies.Audio
{
    /// <summary>Plays sound effects and music, honoring the Sound Effects / Music options.</summary>
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        AudioSource sfxSource;
        AudioSource musicSource;
        Dictionary<Sfx, AudioClip> clips;
        float targetPitch = 1f;

        void Awake()
        {
            Instance = this;
            sfxSource = gameObject.AddComponent<AudioSource>();
            sfxSource.playOnAwake = false;
            sfxSource.volume = 0.9f;

            musicSource = gameObject.AddComponent<AudioSource>();
            musicSource.playOnAwake = false;
            musicSource.loop = true;
            musicSource.volume = 0.32f;

            clips = SoundBank.Build();
            musicSource.clip = MusicComposer.Build();

            Settings.Changed += ApplySettings;
            ApplySettings();
        }

        void OnDestroy()
        {
            Settings.Changed -= ApplySettings;
            if (Instance == this) Instance = null;
        }

        void ApplySettings()
        {
            if (Settings.Music)
            {
                if (!musicSource.isPlaying) musicSource.Play();
            }
            else if (musicSource.isPlaying)
            {
                musicSource.Stop();
            }
        }

        void Update()
        {
            if (musicSource.pitch != targetPitch)
                musicSource.pitch = Mathf.MoveTowards(musicSource.pitch, targetPitch, Time.unscaledDeltaTime * 0.2f);
        }

        public void Play(Sfx sfx, float volume = 1f)
        {
            if (!Settings.SoundEffects) return;
            if (clips.TryGetValue(sfx, out var clip)) sfxSource.PlayOneShot(clip, volume);
        }

        /// <summary>Music speeds up a little as the level rises.</summary>
        public void SetLevelTempo(int level)
        {
            targetPitch = 1f + Mathf.Clamp(level - 1, 0, 10) * 0.02f;
        }

        public void SetMusicDucked(bool ducked)
        {
            musicSource.volume = ducked ? 0.14f : 0.32f;
        }
    }
}
