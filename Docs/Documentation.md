# Lucid Nightmares: documentation (draft)

Draft written with Claude (AI). Check it against the competition's required format before submitting;
that format has not been written down yet.

## The game
A 2D deckbuilding visual novel, rated PG, in English. The player is the world's best trading card
player. Beaten opponents strike a deal with the devil, and from then on every night is a card duel
that has to be won. Each act is a circle of Dante's Inferno with its own rule.

This version has: a prologue with a tutorial, Limbo, Greed, a final duel against the Devil, an ending
and credits.

## How to play
- **Day:** WASD or arrows to walk, `E` to use things, `Esc` for the menu. Change your deck at the card
  desk. Sleep to start the night.
- **Night:** click a card to select it, then use the buttons. Bring the opponent's Sanity to 0.
  Losing restarts the night.
- **Between acts:** draw a tarot card that helps and hurts you for the rest of the game.

The full duel rules are in `DuelRules.md`.

## Technology
| | |
|---|---|
| Engine | Unity 6000.6.4f1, Universal Render Pipeline (2D) |
| Language | C# |
| Interface | UI Toolkit |
| Input | Unity Input System |
| Dialogue | Ink by inkle (MIT licence) |

## How the code is organised
| Part | Folder | What it does |
|---|---|---|
| Duel rules | `Assets/_Game/Scripts/Duel` | Plain C# with no Unity code: rules, effects, opponent AI, tarot, circles |
| Game | `Assets/_Game/Scripts/Game` | Screens, rooms, dialogue, campaign, saving, audio |
| Editor tools | `Assets/_Game/Scripts/Editor` | Creates starting content and makes builds |
| Tests | `Assets/_Game/Tests` | Automated tests |

Points worth showing:
- The rules engine lists every legal action. The screen highlights exactly those, and the AI chooses
  from them, so neither can break a rule.
- The same random seed gives the same duel, which makes bugs repeatable.
- Cards, decks and the campaign are data that can be edited without code.
- The opponent AI sees only what a player would see.

## Testing
Automated tests cover the rules, both sides of every tarot card, saving, the campaign flow and the
screens, including one that plays the whole game from the menu to the credits. Difficulty is measured
by letting the AI play each duel 200 times. Tests with real people are still to be done
(`PlaytestChecklist.md`).

## Use of AI
AI (Claude, by Anthropic) wrote the code, the tests, this draft and the placeholder content, and
proposed rules and card designs. Every use is listed with its date in `AI_USAGE.md`. Story, music and
final art are made by the team.
