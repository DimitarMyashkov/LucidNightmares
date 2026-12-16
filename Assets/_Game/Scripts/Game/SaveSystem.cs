using System;
using System.IO;
using UnityEngine;

namespace LucidNightmares.Game
{
    /// <summary>Reads and writes the single save file.</summary>
    public static class SaveSystem
    {
        /// <summary>Tests point this elsewhere so they never touch a real save.</summary>
        public static string PathOverride;

        public static string FilePath => PathOverride ?? Path.Combine(Application.persistentDataPath, "save.json");

        public static bool Exists => File.Exists(FilePath);

        public static void Save(SaveData data)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
                // Written to a second file first, so a crash cannot leave half a save.
                var temporary = FilePath + ".tmp";
                File.WriteAllText(temporary, JsonUtility.ToJson(data, true));
                File.Copy(temporary, FilePath, true);
                File.Delete(temporary);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"Could not save the game: {e.Message}");
            }
        }

        /// <returns>Null when there is no save or it cannot be read.</returns>
        public static SaveData Load()
        {
            if (!Exists) return null;
            try
            {
                var data = JsonUtility.FromJson<SaveData>(File.ReadAllText(FilePath));
                return data != null && data.version == SaveData.CurrentVersion ? data : null;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"The save file is damaged: {e.Message}");
                return null;
            }
        }

        public static void Delete()
        {
            if (Exists) File.Delete(FilePath);
        }
    }
}
