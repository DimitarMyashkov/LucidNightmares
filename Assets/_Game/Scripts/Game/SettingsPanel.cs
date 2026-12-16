using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace LucidNightmares.Game
{
    /// <summary>The settings shared by the main menu and the pause menu.</summary>
    public static class SettingsPanel
    {
        public static void Build(VisualElement parent, Action back)
        {
            UiKit.Text(parent, "Settings", "heading");
            Volume(parent, "Master volume", GameSettings.Master, v => GameSettings.Master = v);
            Volume(parent, "Music", GameSettings.Music, v => GameSettings.Music = v);
            Volume(parent, "Sound effects", GameSettings.Effects, v => GameSettings.Effects = v);

            var fullscreen = UiKit.Add(parent, new Toggle("Fullscreen") { value = GameSettings.Fullscreen }, "setting");
            fullscreen.RegisterValueChangedCallback(e => GameSettings.Fullscreen = e.newValue);

            UiKit.Button(parent, "Back", () =>
            {
                PlayerPrefs.Save();
                back();
            });
        }

        private static void Volume(VisualElement parent, string label, float value, Action<float> changed)
        {
            var slider = UiKit.Add(parent, new Slider(label, 0f, 1f) { value = value }, "setting");
            slider.RegisterValueChangedCallback(e => changed(e.newValue));
        }
    }
}
