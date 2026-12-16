using System;
using System.Collections.Generic;
using LucidNightmares.Duel;

namespace LucidNightmares.Game
{
    /// <summary>The campaign's rules: what winning, losing and finishing an act change. No scenes here.</summary>
    public class CampaignProgress
    {
        public readonly Campaign Campaign;
        public readonly SaveData Data;

        public CampaignProgress(Campaign campaign, SaveData data)
        {
            Campaign = campaign;
            Data = data;
            Repair();
        }

        public static SaveData NewSave(Campaign campaign)
        {
            var data = new SaveData();
            foreach (var entry in campaign.starterDeck.entries)
            {
                SaveData.Change(data.collection, entry.card.id, entry.count);
                SaveData.Change(data.deck, entry.card.id, entry.count);
            }
            return data;
        }

        public Campaign.Act Act => Campaign.acts[Data.act];
        public Campaign.Encounter Encounter => Act.encounters[Data.encounter];

        public void BeginNight()
        {
            if (Data.stage != Stage.Day) return;
            Data.stage = Stage.Night;
            Data.encounter = 0;
        }

        public DeckAsset OpponentDeck =>
            Act.devil ? Campaign.DevilDeck(Data.playstyle.FavouriteType()) : Encounter.deck;

        public List<CardDefinition> PlayerDeck()
        {
            var cards = new List<CardDefinition>();
            foreach (var entry in Data.deck)
            {
                var definition = Campaign.Card(entry.id).ToDefinition();
                for (var i = 0; i < entry.count; i++) cards.Add(definition);
            }
            return cards;
        }

        public DuelistRules PlayerRules()
        {
            var rules = new DuelistRules();
            CircleRules.Apply(Act.circle, rules);
            foreach (var id in Data.tarot) Tarot.Find(id)?.Apply(rules);
            rules.KeepPlayable();
            return rules;
        }

        public DuelistRules OpponentRules()
        {
            var rules = new DuelistRules { StartingSanity = Encounter.opponentSanity };
            CircleRules.Apply(Act.circle, rules);
            rules.KeepPlayable();
            return rules;
        }

        /// <returns>The reward card, or null when there is none or the player already owns two.</returns>
        public CardAsset Win()
        {
            if (Data.stage != Stage.Night) return null;

            var reward = Encounter.reward;
            if (reward != null && SaveData.Count(Data.collection, reward.id) >= new DuelRules().MaxCopies) reward = null;
            if (reward != null) SaveData.Change(Data.collection, reward.id, 1);

            Data.encounter++;
            if (Data.encounter >= Act.encounters.Count)
            {
                if (Act.tarotAfter && Data.tarot.Count < Tarot.All.Count)
                {
                    Data.stage = Stage.Tarot;
                    Data.encounter = 0;
                }
                else NextAct();
            }
            return reward;
        }

        /// <summary>A lost duel starts the night again from its first duel.</summary>
        public void Lose()
        {
            if (Data.stage == Stage.Night) Data.encounter = 0;
        }

        public Tarot DrawTarot(Random random)
        {
            if (Data.stage != Stage.Tarot) return null;
            if (!string.IsNullOrEmpty(Data.drawnTarot)) return Tarot.Find(Data.drawnTarot);

            var drawn = Tarot.Draw(Data.tarot, random);
            if (drawn == null) return null;
            Data.tarot.Add(drawn.Id);
            Data.drawnTarot = drawn.Id;
            return drawn;
        }

        public void FinishTarot()
        {
            if (Data.stage != Stage.Tarot) return;
            Data.drawnTarot = "";
            NextAct();
        }

        private void NextAct()
        {
            Data.encounter = 0;
            if (Data.act + 1 >= Campaign.acts.Count)
            {
                Data.stage = Stage.Ending;
                return;
            }
            Data.act++;
            Data.stage = Stage.Day;
        }

        /// <summary>Keeps a save usable after the campaign or the cards have been edited.</summary>
        private void Repair()
        {
            Data.act = Math.Max(0, Math.Min(Data.act, Campaign.acts.Count - 1));
            if (Data.encounter < 0 || Data.encounter >= Act.encounters.Count) Data.encounter = 0;

            Data.collection.RemoveAll(c => Campaign.Card(c.id) == null);
            Data.deck.RemoveAll(c => Campaign.Card(c.id) == null);
            Data.tarot.RemoveAll(id => Tarot.Find(id) == null);

            if (DeckValidator.Validate(PlayerDeck(), new DuelRules()).Count == 0) return;
            var fresh = NewSave(Campaign);
            Data.deck = fresh.deck;
            foreach (var card in fresh.collection)
            {
                var missing = card.count - SaveData.Count(Data.collection, card.id);
                if (missing > 0) SaveData.Change(Data.collection, card.id, missing);
            }
        }
    }
}
