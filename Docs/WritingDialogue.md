# Writing dialogue

The story is written in [Ink](https://github.com/inkle/ink/blob/master/Documentation/WritingWithInk.md),
a simple text format. **The game's story file is `Assets/_Game/Dialogue/Story.ink`.** Lines marked
`(Placeholder)` are for you to replace; keep the `=== names ===`, because scenes and duels look for them.
(`TestRoom.ink` belongs to the automated tests; leave it alone.)

The game reads `Story.json`, which Unity rewrites when it imports your saved `Story.ink` (switch to the
Unity window). Commit both files. If the `.ink` has a mistake, the Console says where and the game keeps
the last working version.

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

## When each knot plays

| Knot | When |
|---|---|
| `prologue_morning`, `limbo_morning`, ... | Once, on arriving in that act's day |
| `..._talk` | Talking to the character |
| `..._object` | Looking at the object |
| `..._sleep` | Using the bed (or your seat at the final); the duels start when it ends |
| `limbo_1_intro`, `limbo_1_win`, ... | Before a duel and after winning it |
| `prologue_1_win` | The opening cutscene, after waking from the tutorial, won or lost |
| `limbo_3_win` | After Limbo's last soul: the deal with the devil is revealed |
| `ending` | After the Devil, before the credits |

A knot with nothing in it is skipped.

## Remembering choices
Declare a `VAR` at the top, set it with `~`, and test it later with `{ name == "value": text }`.
Variables are saved with the game.

## Cutscenes
`# image: name` shows a full-screen picture until `# image: none` or the end of the conversation.
Add the picture under **Images** on the **Dialogue Box** of the scene that shows it.

## Adding something new to a room
1. Write a knot in `Story.ink` and save.
2. In the room scene, give an object an **Examine** component, type the knot name, and add a **Collider 2D**.
3. For a new portrait, add an id and a picture under **Portraits** on **Dialogue Box**.

To split a long story into several files, use Ink's `INCLUDE other_file.ink`.
