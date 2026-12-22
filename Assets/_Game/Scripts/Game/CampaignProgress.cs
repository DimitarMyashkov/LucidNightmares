using System;
using System.Collections.Generic;
using System.Linq;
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
            // A campaign that opens with the tutorial starts asleep, with no day before it.
            if (campaign.acts[0].encounters[0].tutorial) data.stage = Stage.Night;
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
            foreach (var id in Data.tarot) Tarot.Find(id)?.Apply(rules, Data.upgradedTarot.Contains(id));
            return rules;
        }

        public DuelistRules OpponentRules()
        {
            var rules = new DuelistRules { StartingSanity = Encounter.opponentSanity };
            CircleRules.Apply(Act.circle, rules);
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

        /// <summary>The cards to choose from. Empty outside the tarot stage or once a card is chosen.</summary>
        public List<Tarot> OfferTarot(Random random)
        {
            if (Data.stage != Stage.Tarot || !string.IsNullOrEmpty(Data.drawnTarot)) return new List<Tarot>();
            if (Data.offeredTarot.Count == 0)
                Data.offeredTarot = Tarot.Offer(Data.tarot, random).Select(t => t.Id).ToList();
            return Data.offeredTarot.Select(Tarot.Find).ToList();
        }

        /// <returns>The chosen card, or null when it was not one of those offered.</returns>
        public Tarot ChooseTarot(string id)
        {
            if (Data.stage != Stage.Tarot || !Data.offeredTarot.Contains(id)) return null;

            Data.tarot.Add(id);
            Data.drawnTarot = id;
            Data.offeredTarot.Clear();
            return Tarot.Find(id);
        }

        /// <summary>Held cards that have not been upgraded yet.</summary>
        public List<Tarot> UpgradeableTarot() =>
            Data.tarot.Where(id => !Data.upgradedTarot.Contains(id)).Select(Tarot.Find).ToList();

        /// <summary>Upgrades a held card. This is the act's one pick, instead of a new card.</summary>
        /// <returns>The upgraded card, or null when it cannot be upgraded now.</returns>
        public Tarot UpgradeTarot(string id)
        {
            if (Data.stage != Stage.Tarot || !string.IsNullOrEmpty(Data.drawnTarot)) return null;
            if (!Data.tarot.Contains(id) || Data.upgradedTarot.Contains(id)) return null;

            Data.upgradedTarot.Add(id);
            Data.drawnTarot = id;
            Data.offeredTarot.Clear();
            return Tarot.Find(id);
        }

        public void FinishTarot()
        {
            if (Data.stage != Stage.Tarot) return;
            // Something has to be picked first, unless there is nothing left to take.
            if (string.IsNullOrEmpty(Data.drawnTarot) && Data.tarot.Count < Tarot.All.Count) return;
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
            Data.upgradedTarot.RemoveAll(id => !Data.tarot.Contains(id));
            Data.offeredTarot.RemoveAll(id => Tarot.Find(id) == null || Data.tarot.Contains(id));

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
