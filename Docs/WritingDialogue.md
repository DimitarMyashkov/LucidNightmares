# Writing dialogue

The story is written in [Ink](https://github.com/inkle/ink/blob/master/Documentation/WritingWithInk.md),
a simple text format. Open `Assets/_Game/Dialogue/TestRoom.ink` for a working example. Its lines are
placeholders for testing only.

## The basics

    VAR helped_mum = false          // memory: declare these at the top of the file

    === kitchen_table ===           // one conversation (a "knot")
    # speaker: Mum                  // who is talking
    # portrait: test                // which portrait to show
    You're up early.
    + [I couldn't sleep.]           // a choice the player can click
        ~ helped_mum = true         // remember something
        Again?
    + [I'm fine.]
        If you say so.
    - Eat something, at least.      // both choices continue here
    -> END

## Putting it in the game
1. Write a knot in the `.ink` file and save. Unity updates the `.json` file next to it.
2. In the room scene, select an object, give it an **Examine** component and type the knot name.
3. The object needs a **Collider 2D** so the player can find it.
4. For a new portrait, select **Dialogue Box** in the scene and add an id and a picture under **Portraits**.

The game uses one `.ink` story, set on **Dialogue Box**. To split a long story into several files,
use Ink's `INCLUDE other_file.ink`.
