using System.Linq;
using LucidNightmares.Duel;
using NUnit.Framework;

namespace LucidNightmares.Tests
{
    public class BattleTests
    {
        private static CardDefinition _defenderCard;
        private static CardDefinition _attackerCard;

        /// <summary>Puts a defender on the second side and an attacker on the first, on turn 3.</summary>
        private static (Duel.Duel duel, Creature attacker, Creature defender) Fight(int attack, int defenderAttack,
            int defenderGuard, Stance defenderStance)
        {
            _attackerCard = TestCards.Creature(attack, 1);
            _defenderCard = TestCards.Creature(defenderAttack, defenderGuard);
            var duel = TestCards.Duel(new[] { _attackerCard }, new[] { _defenderCard });

            duel.Pass();
            var defender = duel.Summon(_defenderCard, defenderStance);
            duel.Pass();
            var attacker = duel.Summon(_attackerCard);
            return (duel, attacker, defender);
        }

        private static bool Alive(Duel.Duel duel, Creature creature) => duel.FindCreature(creature.Id) != null;

        [TestCase(5, 3, true, false, 0, 2)]
        [TestCase(2, 5, false, true, 3, 0)]
        [TestCase(4, 4, false, false, 0, 0)]
        public void AgainstAttackStance(int attack, int defence, bool attackerLives, bool defenderLives,
            int attackerLoses, int defenderLoses)
        {
            var (duel, attacker, defender) = Fight(attack, defence, 1, Stance.Attack);

            duel.Attack(attacker, defender);

            Assert.AreEqual(attackerLives, Alive(duel, attacker));
            Assert.AreEqual(defenderLives, Alive(duel, defender));
            Assert.AreEqual(20 - attackerLoses, duel.Players[0].Sanity);
            Assert.AreEqual(20 - defenderLoses, duel.Players[1].Sanity);
        }

        [TestCase(5, 3, false, 0)]
        [TestCase(2, 5, true, 3)]
        [TestCase(4, 4, true, 0)]
        public void AgainstGuardStance(int attack, int guard, bool defenderLives, int attackerLoses)
        {
            var (duel, attacker, defender) = Fight(attack, 1, guard, Stance.Guard);

            duel.Attack(attacker, defender);

            Assert.IsTrue(Alive(duel, attacker));
            Assert.AreEqual(defenderLives, Alive(duel, defender));
            Assert.AreEqual(20 - attackerLoses, duel.Players[0].Sanity);
            Assert.AreEqual(20, duel.Players[1].Sanity);
        }

        [Test]
        public void DirectAttackOnlyWhenTheEnemyHasNoCreatures()
        {
            var (duel, attacker, _) = Fight(3, 1, 1, Stance.Guard);
            duel.Apply(DuelAction.EnterBattle());

            CollectionAssert.DoesNotContain(duel.LegalActions(), DuelAction.Attack(attacker.Id));
        }

        [Test]
        public void EachCreatureAttacksOnce()
        {
            var card = TestCards.Creature(3, 3);
            var duel = TestCards.Duel(new[] { card });
            duel.Pass();
            duel.Pass();
            var attacker = duel.Summon(card);

            duel.Attack(attacker);

            Assert.AreEqual(17, duel.Players[1].Sanity);
            Assert.IsFalse(duel.LegalActions().Any(a => a.Type == ActionType.Attack));
        }

        [Test]
        public void ReachingZeroSanityWins()
        {
            var card = TestCards.Creature(3, 3);
            var duel = TestCards.Duel(new[] { card }, secondRules: new DuelistRules { StartingSanity = 2 });
            duel.Pass();
            duel.Pass();

            duel.Attack(duel.Summon(card));

            Assert.AreEqual(DuelResult.FirstWins, duel.Result);
            Assert.AreEqual(DuelPhase.Finished, duel.Phase);
            Assert.IsEmpty(duel.LegalActions());
        }

        [Test]
        public void DrawingFromAnEmptyDeckLoses()
        {
            var duel = TestCards.Duel();

            for (var i = 0; i < 40 && !duel.IsOver; i++) duel.Pass();

            // The second duelist draws first, so their deck runs out first.
            Assert.AreEqual(DuelResult.FirstWins, duel.Result);
        }

        [Test]
        public void BothAtZeroAtOnceIsADraw()
        {
            var bang = TestCards.Spell("bang",
                new CardEffect(EffectTiming.OnPlay, EffectKind.Damage, EffectTarget.Opponent, 5),
                new CardEffect(EffectTiming.OnPlay, EffectKind.Damage, EffectTarget.You, 5));
            var weak = new DuelistRules { StartingSanity = 3 };
            var duel = TestCards.Duel(new[] { bang }, firstRules: weak,
                secondRules: new DuelistRules { StartingSanity = 3 });

            duel.Cast(bang);

            Assert.AreEqual(DuelResult.Draw, duel.Result);
        }
    }
}
