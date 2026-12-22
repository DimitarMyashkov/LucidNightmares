using System.IO;
using System.Linq;
using Ink.UnityIntegration;
using UnityEditor;

namespace LucidNightmares.EditorTools
{
    /// <summary>
    /// The game reads Dialogue/*.json, but the Ink plugin only compiles into the .ink asset itself.
    /// This writes the .json again whenever a story is saved.
    /// </summary>
    public class StoryExporter : AssetPostprocessor
    {
        private const string Folder = "Assets/_Game/Dialogue";

        private static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved,
            string[] movedFrom)
        {
            if (imported.Any(path => path.StartsWith(Folder) && path.EndsWith(".ink")))
                Export();
        }

        [MenuItem("Lucid Nightmares/Export Story")]
        public static void Export()
        {
            foreach (var file in Directory.GetFiles(Folder, "*.json"))
            {
                var json = file.Replace('\\', '/');
                var ink = AssetDatabase.LoadAssetAtPath<InkFile>(Path.ChangeExtension(json, ".ink"));
                // A story with mistakes in it keeps its last good export.
                if (ink == null || !ink.isCompiled || ink.hasErrors || File.ReadAllText(json) == ink.storyJson)
                    continue;
                File.WriteAllText(json, ink.storyJson);
                AssetDatabase.ImportAsset(json);
            }
        }
    }
}
