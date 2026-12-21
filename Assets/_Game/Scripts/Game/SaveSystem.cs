using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

namespace LucidNightmares.Game
{
    /// <summary>
    /// Reads and writes the save file. The first line of the file signs the rest (HMAC-SHA256), so a
    /// damaged or edited save is noticed, and the previous good save is kept as a backup.
    /// The key ships with the game, so this stops accidents and casual editing, not a determined cheater.
    /// </summary>
    public static class SaveSystem
    {
        private const string Header = "lucid-save 1 ";
        private static readonly byte[] Key = Encoding.UTF8.GetBytes("LucidNightmares.DevilsHand.Save.v1");

        /// <summary>Tests point this elsewhere so they never touch a real save.</summary>
        public static string PathOverride;

        public static string FilePath => PathOverride ?? Path.Combine(Application.persistentDataPath, "save.json");

        public static string BackupPath => FilePath + ".bak";

        /// <summary>What was wrong at the last load, in words for the player. Null when nothing was.</summary>
        public static string Problem { get; private set; }

        public static bool Exists => File.Exists(FilePath) || File.Exists(BackupPath);

        public static void Save(SaveData data)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
                var body = JsonUtility.ToJson(data, true);
                // Written to a second file first, so a crash cannot leave half a save.
                var temporary = FilePath + ".tmp";
                File.WriteAllText(temporary, Header + Sign(body) + "\n" + body);

                if (!File.Exists(FilePath))
                {
                    File.Move(temporary, FilePath);
                    return;
                }
                // A damaged save must not replace the good backup.
                if (Read(FilePath) != null) File.Copy(FilePath, BackupPath, true);
                File.Replace(temporary, FilePath, null);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"Could not save the game: {e.Message}");
            }
        }

        /// <returns>The save, or the backup if the save is unusable, or null if neither can be read.</returns>
        public static SaveData Load()
        {
            Problem = null;
            if (!Exists) return null;

            var data = Read(FilePath);
            if (data != null) return data;

            data = Read(BackupPath);
            Problem = data != null
                ? "The save file was damaged or changed. The last good copy was restored."
                : "The save file was damaged or changed and cannot be loaded.";
            Debug.LogWarning(Problem);
            return data;
        }

        public static void Delete()
        {
            if (File.Exists(FilePath)) File.Delete(FilePath);
            if (File.Exists(BackupPath)) File.Delete(BackupPath);
        }

        /// <returns>Null when the file is missing, unsigned, changed or from another version.</returns>
        private static SaveData Read(string path)
        {
            try
            {
                if (!File.Exists(path)) return null;
                var text = File.ReadAllText(path);
                var end = text.IndexOf('\n');
                if (end < 0 || !text.StartsWith(Header, StringComparison.Ordinal)) return null;

                var signature = text.Substring(Header.Length, end - Header.Length).Trim();
                var body = text.Substring(end + 1);
                if (signature != Sign(body)) return null;

                var data = JsonUtility.FromJson<SaveData>(body);
                return data != null && data.version == SaveData.CurrentVersion ? data : null;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"Could not read {Path.GetFileName(path)}: {e.Message}");
                return null;
            }
        }

        private static string Sign(string body)
        {
            using (var hmac = new HMACSHA256(Key))
                return BitConverter.ToString(hmac.ComputeHash(Encoding.UTF8.GetBytes(body))).Replace("-", "");
        }
    }
}
