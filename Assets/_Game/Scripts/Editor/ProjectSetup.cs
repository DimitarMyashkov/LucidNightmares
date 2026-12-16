using UnityEditor;

namespace LucidNightmares.EditorTools
{
    public static class ProjectSetup
    {
        /// <summary>Creates any missing cards, decks, campaign and scenes. Also used from the command line.</summary>
        [MenuItem("Lucid Nightmares/Create All Missing Content")]
        public static void Build()
        {
            PlaceholderCards.Build();
            CampaignBuilder.Build();
            SceneBuilder.Build();
        }
    }
}
