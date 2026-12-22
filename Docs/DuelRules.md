# Lucid Nightmares: Duel Rules (version 1)

Status: **approved on 2026-12-16**. Every number here is a default that circle rules and tarot cards can change.
Drafted with Claude (AI) on 2026-12-16; record changes made by the team below.

## 1. Goal

Each duelist starts with **20 Sanity**. You win when:
- your opponent's Sanity drops to 0, or
- your opponent has to draw from an empty deck.

If both duelists reach 0 at the same moment, the duel is a draw. The story counts a draw as a loss for the player.

## 2. Cards

Every card has a name, a type, art, flavour text and optional effects.

| Type | What it is | Key stats |
|---|---|---|
| **Creature** | Fights on the board | Level 1–7, Attack, Guard |
| **Spell** | One-time effect, cast from hand or set face down and cast later | – |
| **Lingering Spell** | Stays on the board, ongoing effect | – |
| **Trap** | Set face down, fires by itself when its condition happens | Trigger |

Rough stat guide: Level 1–3 → Attack 1–3; Level 4–5 → Attack 4–5; Level 6–7 → Attack 6–7.

## 3. Deck and board

- Deck: exactly **20 cards**, at most **2 copies** of the same card.
- Board, per duelist: **3 Creature zones**, **3 Spell/Trap zones**, a deck and a discard pile.
- Hand limit: **6** at the end of your turn; discard down to 6.
- The deck can be changed at the card desk by day, and at night before every duel after the first, including
  a retry of a lost night.

## 4. Starting a duel

1. Both decks are shuffled.
2. Each duelist draws **4 cards**.
3. The player goes first (circle rules may change this).
4. On the very first turn, the first duelist **does not draw** and **cannot attack**.

## 5. Turn structure

1. **Draw phase:** draw 1 card. Empty deck → you lose.
2. **Main phase 1:** in any order:
   - **Summon** one creature (only one per turn). It enters in Attack or Guard stance.
   - **Play spells** from hand, or ones you have set (any number).
   - **Set spells** face down in free Spell/Trap zones, to cast in any of your main phases from then on, the same
     turn included (any number).
   - **Set traps and Lingering Spells** in free Spell/Trap zones (any number).
   - **Change stance** of a creature (once per creature per turn; not the turn it was summoned). This does
     **not** use up your summon, and there is no limit on how many of your creatures change stance in a turn.

When you summon a creature, or set a trap, spell or Lingering Spell, **you choose which free zone** it goes to.
A Guard-stance creature is shown lying sideways.
3. **Battle phase:** each creature in Attack stance may attack once.
4. **Main phase 2:** after a battle, the same actions as in Main phase 1. You still get only **one summon
   per turn** across both, and a creature that attacked cannot change stance. A turn without a battle
   (such as the very first) has no second main phase.
5. **End phase:** discard down to 6 cards; "until end of turn" effects end.

## 6. Summoning and sacrifices

| Level | Sacrifices needed |
|---|---|
| 1–3 | 0 |
| 4–5 | 1 |
| 6–7 | 2 |

- Sacrificed creatures go to their owner's discard pile.
- You may sacrifice a creature to free a zone even when all 3 zones are full.

## 7. Battle

Creatures may attack on the turn they were summoned (except on turn 1).
The attacker picks a target:

- **No enemy creatures:** direct attack; the opponent loses Sanity equal to the attacker's Attack.
- **Enemy creature in Attack stance:** compare Attack values.
  - Higher wins; the loser is destroyed and its owner loses the difference.
  - Tie: both are destroyed, no Sanity is lost.
- **Enemy creature in Guard stance:** compare attacker's Attack with defender's Guard.
  - Attack higher: the defender is destroyed, no Sanity is lost.
  - Attack lower: nothing is destroyed; the attacker's owner loses the difference.
  - Tie: nothing happens.

Example: a 5-Attack creature attacks a 3-Attack creature in Attack stance. The defender is destroyed and its owner loses 2 Sanity.

## 8. Effects and traps

- Effects resolve **one at a time, immediately**. There are no chains or responses.
- If an effect causes another effect, the new one waits in a queue and resolves next (first in, first out).
- Traps only fire **during the opponent's turn**, so a trap set this turn is ready for their next turn.
- When an event happens, **only one trap fires**: the leftmost ready trap whose condition matches. It then goes to the discard pile.

Trap conditions (first set):
- When an enemy creature attacks
- When the enemy summons a creature
- When the enemy plays a spell

Effect building blocks (cards combine these):
- Deal Sanity damage / restore Sanity
- Draw cards / discard cards
- Change Attack or Guard (until end of turn, or permanently)
- Destroy a creature / return a creature to hand
- Change a creature's stance

Creature effect timings:
- When summoned
- When destroyed
- When it attacks / is attacked
- At the start of your turn

## 9. Rule changes (circles and tarot)

All numbers above live in one rules settings object, so a circle or a tarot card can change them.
Claude proposed these rules. Dimitar approved the circle rules and these tarot cards on 2026-12-21.
The Devil's decks are not approved yet.

### Circles (apply to both duelists)

| Where | Rule |
|---|---|
| Prologue and finale | No change |
| Limbo | Nobody can restore Sanity |
| Greed | Draw 2 cards each turn, hand limit 4 |

### Tarot (apply to the player, and add up)

After the Prologue, Limbo and Greed the player makes **one pick**: take one of **three** random new cards,
**or upgrade** a card already held. A card can be upgraded once. A card already held is never offered
again; the ones passed over can come back.

| Card | Meaning used | Boon | Curse |
|---|---|---|---|
| The Magician | Every trick takes effort | Start with 1 more card | Only 1 spell each turn |
| Strength | Courage that never backs down | A creature that destroys another in battle gets +1 Attack for good | Creatures in Attack stance must attack if they can |
| The Hermit | The hermit acts alone | Creatures +2 Guard | Only 1 of your creatures can attack each turn |
| Death | Every ending takes something with it | 1 sacrifice fewer | When your creature is destroyed, lose the top 3 cards of your deck |
| The Tower | The tower loses a floor | Traps work twice | Only 2 creature zones |
| The Sun | Overconfidence drops your guard | Start with 5 more Sanity | You cannot choose Guard stance |

An upgrade adds a rule that rewards building around the card; the boon and curse stay. Dimitar approved
these on 2026-12-22.

| Card | Playstyle | Upgrade |
|---|---|---|
| The Magician | Spells | The spell you cast each turn happens twice |
| Strength | Raising a champion | Your attacks break through Guard: the difference comes off your opponent's Sanity |
| The Hermit | One guardian | While you have only one creature, it has +3 Attack and +3 Guard |
| Death | Sacrifice | Each creature you lose, sacrificed or destroyed, costs your opponent 2 Sanity |
| The Tower | Traps | A trap that fires returns to your hand |
| The Sun | All-out attack | A creature that destroys another by attacking can attack again |

- A spell that turns creatures turns them only once when it happens twice.
- A creature loses what Strength gave it when it leaves the board.

- Lingering Spells count as spells. Setting a trap or a spell does not; casting the set spell does.
- Sacrificed creatures are not destroyed, so Death takes no card for them.
- Cards lost from the deck stop when it is empty; only drawing from an empty deck loses.
- With The Sun, a card effect can still force a creature into Guard, and you may turn it back.

### The Devil

The game counts the creatures, spells and traps you play over all duels. The Devil then uses one of
three decks built to answer whichever you lean on most.

### Soul cards

Beating Limbo's last soul, and Greed's collector (the second duel), wins their **soul** as a card. Greed's
comes a duel early so it has a duel left in which to fade, and the collector still gives the usual card too.
Dimitar approved the powers on 2026-12-22. The stats below are Claude's.

| Soul | Card | Whole | Fraying | Hollow |
|---|---|---|---|---|
| Limbo: protects your own | Lv4 4/4 | While it is on the board, your other creatures cannot be destroyed | When another of your creatures would be destroyed, the soul is destroyed instead | When it is destroyed, your strongest discarded creature returns to your hand |
| Greed: takes what is theirs | Lv4 4/3 | When summoned, take an enemy creature for the rest of the duel | When summoned, borrow an enemy creature until your turn ends | When summoned, your opponent throws away one card |

- A soul is an **extra card**: the deck is 20 cards plus the souls that come along. When you change the deck a
  soul can be left behind.
- Only **won** duels in which you summoned it count. A lost duel never fades a soul, but fading from duels
  already won that night stays when the night is played again.
- After the first such duel you **free** it (the card is gone) or **keep** it (it frays).
- A kept soul turns hollow after the next one, and is destroyed after the one after that. It can never be
  freed, and it is not won again.
- A creature saved from destruction keeps its place, but the battle's Sanity loss still happens.
- A taken creature needs a free zone, moves over in Attack stance and may attack at once. When it leaves
  the board it goes to its owner's discard pile or hand.
- The endings that depend on freeing and keeping souls are not built yet; the game only records which
  happened.

## 10. Notes for the code (duel engine)

- Plain C#, no `UnityEngine`, so it can be tested without opening scenes.
- Random numbers come from a **seed**, so tests and bugs can be repeated.
- The engine can list every **legal action** right now. The UI uses it to highlight cards; the AI picks from it.
- Every change produces an **event** (card drawn, creature summoned, attack declared, damage dealt...).
  The duel screen animates events; playstyle tracking for the Devil counts them.

## Clarifications added while coding (please check)

These were not spelled out in the approved rules, so Claude picked an answer while writing the engine.

- A sacrificed creature is not "destroyed": its when-destroyed effect does not run.
- With a full board, a Level 1-3 creature may replace one of yours.
- Summon traps fire after the creature's when-summoned effect. Spell traps fire after the spell. Attack traps fire before damage.
- Playing a Lingering Spell counts as playing a spell. Setting a trap does not.
- Setting a spell does not count as playing it and sets off no trap; casting it later does both.
- A face-down card of the opponent's does not say whether it is a spell or a trap.
- Lingering Spells are always placed face up.
- An attack is cancelled if the attacker or its target leaves the board, or the attacker is turned to Guard.
- A creature loses its stat changes when it leaves the board.
- Drawing from an empty deck loses even when a card effect causes the draw.

## Decisions

1. Life points are called **Sanity**.
2. Creatures **cannot** be set face down.
3. Drawing from an empty deck is an **instant loss**.
4. The player does **not** choose which trap fires; the leftmost ready one does.

## Measured difficulty (2026-12-17)

The AI played the player's side with the starter deck, without tarot cards, 200 games against each
opponent. People should do better than the AI. The second main phase changed only the Wanderers, from 70%
to 71%.

| Duel | AI player wins | Average turns |
|---|---|---|
| Prologue: a masked opponent (tutorial) | 96% | 14 |
| Limbo: a fiend | 43% | 11 |
| Limbo: a wanderer | 71% | 22 |
| Limbo: a lost soul | 30% | 14 |
| Greed: a hoarder | 50% | 11 |
| Greed: a collector | 22% | 12 |
| Greed: a greedy soul | 57% | 12 |
| Devil, against creatures | 62% | 18 |
| Devil, against spells | 81% | 14 |
| Devil, against traps | 61% | 12 |

The collector is the hardest duel, harder than the soul that follows it. Playtests with people will show
whether that is a problem.

### With a whole soul (2026-12-22)

The same test with one soul added to the starter deck. The AI plays the souls without any plan for them, so
this only shows that neither one decides a duel on its own.

| Duel | No soul | Limbo | Greed |
|---|---|---|---|
| Greed: a hoarder | 50% | 45% | 48% |
| Greed: a collector | 22% | 30% | 39% |
| Greed: a greedy soul | 57% | 57% | 60% |
| Devil, against creatures | 62% | 62% | 64% |
| Devil, against spells | 81% | 79% | 79% |
| Devil, against traps | 61% | 52% | 53% |

## Change log

- 2026-12-16: draft 1 written by Claude from the team's game concept.
- 2026-12-16: approved by Dimitar; the open questions were settled with the proposed defaults.
- 2026-12-16: section 9 filled in with proposed circle, tarot and Devil rules (Claude, awaiting approval).
- 2026-12-16: Dimitar asked for zones chosen by the player and stance changes separate from the summon.
- 2026-12-17: Dimitar asked for a second main phase after battle.
- 2026-12-22: Dimitar asked for spells that can be set. The difficulty table was measured again and moved by at
  most 3 points.
