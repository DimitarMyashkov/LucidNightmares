using System;
using System.Collections.Generic;
using LucidNightmares.Duel;

namespace LucidNightmares.Game
{
    /// <summary>What a particular duel is: who plays what, under which rules.</summary>
    public class DuelConfig
    {
        public List<CardDefinition> PlayerDeck;
        public List<CardDefinition> EnemyDeck;
        public DuelistRules PlayerRules = new DuelistRules();
        public DuelistRules EnemyRules = new DuelistRules();
        public string OpponentName = "The fiend";
        /// <summary>Rule changes in force, shown above the board.</summary>
        public string RuleText = "";
        public bool Tutorial;
        /// <summary>Called by the button on the result screen. Null offers a rematch.</summary>
        public Action<bool> Continue;
    }
}
