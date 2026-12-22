# What is still a placeholder, and how to replace it

None of this needs code.

| What | Where | How |
|---|---|---|
| Story | `Assets/_Game/Dialogue/Story.ink` | See `WritingDialogue.md` |
| Music | `Assets/_Game/Resources/AudioLibrary` | Drag a clip into the slot named after the scene. `Duel` is the duel music, `DuelDevil` the last duel |
| Sound effects | Same asset, **Effects** | One slot each: click, draw, summon, attack and so on |
| Art | `Assets/_Game/Art/Placeholders/` | Save your picture over the file with the same name |
| Credits | `Assets/_Game/Data/Credits.txt` | Plain text |

## Art file names
- `card_<id>` card pictures, `card_tarot_<id>` tarot pictures, `card_back`
- `char_player`, `char_test_character` characters; `portrait_test_character`
- `tile_floor_<act>`, `tile_wall` room tiles
- `prop_bed`, `prop_desk`, `prop_door`, `prop_chest`, `prop_cutscene`

## Cards, decks and difficulty
- **Cards:** `Assets/_Game/Data/Cards`. Edit any number in the Inspector. A new card also goes into
  **Library** on the campaign.
- **Souls:** the **Souls** list on the campaign holds each soul's three cards (whole, fraying, hollow). The
  **Soul** field of a duel says which one winning it gives.
- **Decks:** `Assets/_Game/Data/Decks`. 20 cards, at most 2 of each.
- **Campaign:** `Assets/_Game/Resources/Campaign`. Acts, duels, opponent names and Sanity, reward cards.

## Rooms
The day scenes are `DayPrologue`, `DayLimbo`, `DayGreed` and `DayDevil` (a new game no longer visits
`DayPrologue`: it opens in the tutorial dream). Edit them freely. The
**Lucid Nightmares** menu only creates what is missing, except **Rebuild All Scenes**, which throws
away your edits.

## Making a build
**Lucid Nightmares > Build for Linux** (or **Windows**). The result is in `Builds/`. Windows needs the
"Windows Build Support" module, added in Unity Hub under Installs.

## Audio settings on import
For long music tracks set **Load Type** to **Streaming** in the clip's Inspector.
