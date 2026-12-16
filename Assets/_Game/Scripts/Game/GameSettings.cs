using UnityEngine;

namespace LucidNightmares.Game
{
    /// <summary>Volumes and window mode, remembered on this computer.</summary>
    public static class GameSettings
    {
        public static float Master { get => Get("volume.master"); set => Set("volume.master", value); }
        public static float Music { get => Get("volume.music"); set => Set("volume.music", value); }
        public static float Effects { get => Get("volume.effects"); set => Set("volume.effects", value); }

        public static bool Fullscreen
        {
            get => PlayerPrefs.GetInt("fullscreen", Screen.fullScreen ? 1 : 0) == 1;
            set
            {
                PlayerPrefs.SetInt("fullscreen", value ? 1 : 0);
                Screen.fullScreen = value;
            }
        }

        private static float Get(string key) => PlayerPrefs.GetFloat(key, 0.8f);

        private static void Set(string key, float value) => PlayerPrefs.SetFloat(key, Mathf.Clamp01(value));
    }
}
