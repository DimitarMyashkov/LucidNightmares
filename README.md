Lucid Nightmares: Devil's Hand
a deck-building rougelike visual novel video game 

A deckbuilding visual novel made in Unity 6000.6.4f1.

- Open `Assets/_Game/Scenes/MainMenu` and press Play.
- `Docs/AddingContent.md`: where story, art, music and cards go.
- `Docs/TeamWorkflow.md`: how we share work.
- `AGENTS.md`: rules for AI agents.

## The game
The world's best player of the card game Vigil beats everyone, until the losers make a deal with the devil. Every
night since is a card duel that has to be won.

- **Opening:** the first launch and every new game start on "Close your eyes". A key press drops you
  into the tutorial duel; winning or losing it wakes you up to the title, then a cutscene.
- **Acts:** Prologue (the opening), Limbo, Greed and a final duel against the Devil.
- **Day:** walk around, look at things, talk, and change your deck at the card desk.
- **Night:** card duels. Losing restarts the night. Before each further duel of the night, and before trying
  again, you can change your deck.
- **Between acts:** take one of three tarot cards, or upgrade one you already carry. Cards help and hurt
  you for the rest of the game.
- **Soul cards:** the souls of Limbo and Greed become cards with strong powers. After using one you free it
  or keep it; a kept soul weakens with each won duel that uses it and is destroyed in the end.
- **Saving:** automatic. The save file is checked for changes and the last good copy is kept.

## Controls
- **Day:** WASD or arrows to walk, `E` to use things, `Esc` for the menu.
- **Duel:** click a card, then use the buttons that appear above it. Spells can be cast at once or set for
  later. When asked, click a glowing zone to choose where the card goes.
  Click one of your creatures to change its stance or to attack with it.
  A turn runs Main phase 1, Battle, Main phase 2, with one summon across both main phases.

## Current state
Playable from the main menu to the credits, with placeholder story and art and no sound. The duels have
been playtested by the team; the rest has not.

Still to do: story, music and sound effects, final art, more playtesting, and what the competition
requires (see `Docs/CompetitionRules.md`).

## Tests
Window > General > Test Runner. EditMode covers the rules, cards and saving; PlayMode plays the whole
game and walks every day scene.

## More documentation
- `Docs/CompetitionRules.md`: deadlines and what must be handed in.
- `Docs/noit/`: the competition documentation, in Bulgarian. `python3 Docs/noit/build.py` makes the PDF
  (needs LibreOffice).
- `Docs/DuelRules.md`: duel, circle and tarot rules.
- `Docs/WritingDialogue.md`: how to write the story.
- `Docs/PlaytestChecklist.md`
- `AI_USAGE.md`: every use of AI.
- `Docs/third-party-resources.md`: what the project uses that the team did not make.

## Licence
Lucid Nightmares: Devil's Hand, copyright (C) 2026 the Lucid Nightmares team. The project is under the
GNU General Public License, version 3 (`LICENSE`). Third-party parts keep their own licences.

## Change log
- **2026-12-22:** The buttons above a card share one width and stand one above the other. Tests: 123 EditMode
  and 22 PlayMode passed.
- **2026-12-22:** Spells can be set face down and cast later, and the buttons for a card appear above it.
  Tests: 123 EditMode and 22 PlayMode passed.
- **2026-12-22:** The deck can be changed between the duels of a night and before retrying one. Tests: 120
  EditMode and 20 PlayMode passed.
- **2026-12-22:** Soul cards for Limbo and Greed: whole, fraying and hollow powers, free or keep, and a
  saved "what the win still owes" so quitting no longer skips the scene. Tests: 119 EditMode and 20
  PlayMode passed.
- **2026-12-22:** Corrected the rules text: fading from duels already won stays if the night is lost.
- **2026-12-22:** The deal with the devil is now revealed after Limbo's last soul (placeholder lines).
  Tests: 104 EditMode and 19 PlayMode passed.
- **2026-12-22:** The card game is called Vigil. Saved changes to `Story.ink` now reach the game.
  Tests: 104 EditMode and 19 PlayMode passed.
- **2026-12-22:** New opening: "Close your eyes", the tutorial as a dream, waking to the title, and the
  opening cutscene. Tests: 103 EditMode and 19 PlayMode passed.
- **2026-12-22:** Tarot upgrades now add a rule that suits the card's playstyle, Strength is new, and Linux
  uses Vulkan. Tests: 103 EditMode and 18 PlayMode passed.
- **2026-12-21:** After an act you can upgrade a tarot card instead of taking a new one. Tests: 94 EditMode
  and 18 PlayMode passed.
- **2026-12-21:** Drafted the competition documentation in Bulgarian (`Docs/noit/`), replacing the English
  draft. Names and personal details are still to be filled in.
- **2026-12-21:** You now choose a tarot card from three, five cards have new disadvantages, save files are
  protected and the first duel's hints explain more. Tests: 91 EditMode and 18 PlayMode passed.
- **2026-12-17:** Recorded the measured difficulty of every duel and the confirmed registration.
- **2026-12-17:** Added the GPL v3 licence and the list of third-party resources.
- **2026-12-17:** Added a summary of the competition rules; the main menu shows the full title.
- **2026-12-17:** Added a second main phase after battle.
- **2026-12-16:** Duel board: you choose the zone, all zones are the same size, Guard cards lie sideways
  and the direct attack button sits above the card.
- **2026-12-16:** Added `AGENTS.md` and expanded this README.
- **2026-12-16:** Built the whole campaign apart from story and audio: menu, saving, four acts, deck
  editor, tarot, the Devil, and a Linux build command.
- **2026-12-16:** Added rooms, interaction and Ink dialogue.
- **2026-12-16:** Added the duel rules engine, cards, AI opponent and duel screen.
