// The whole story of the game goes here. Lines marked (Placeholder) are for you to replace.
// See Docs/WritingDialogue.md. Keep the knot names (the === lines): scenes and duels look for them.

VAR first_choice = ""

// ------------------------------------------------------------------ Prologue

=== prologue_morning ===
(Placeholder) Prologue: arriving at the tournament.
-> END

=== prologue_talk ===
# speaker: (Placeholder) Someone
# portrait: test
(Placeholder) A talk before the final. Pick an answer.
+ [(Placeholder) Answer A]
    ~ first_choice = "A"
+ [(Placeholder) Answer B]
    ~ first_choice = "B"
- (Placeholder) The game remembers that answer.
-> END

=== prologue_object ===
(Placeholder) Something to look at in the tournament hall.
-> END

=== prologue_sleep ===
(Placeholder) Sitting down for the final.
-> END

=== prologue_1_win ===
# image: placeholder
You are the best Vigil player there is.
For the fifth year in a row, you beat every player at the World's, new and veteran alike.
But after the final last week, you started to get these nightmares.
In them, you just feel that if you lose, something very bad will happen.
-> END

// ------------------------------------------------------------------ Act I: Limbo

=== limbo_morning ===
(Placeholder) Limbo: the first morning.
-> END

=== limbo_talk ===
# speaker: (Placeholder) Someone
# portrait: test
{ first_choice == "A": (Placeholder) Last time you chose answer A. }
{ first_choice == "B": (Placeholder) Last time you chose answer B. }
(Placeholder) Limbo: a talk during the day.
-> END

=== limbo_object ===
(Placeholder) Limbo: something to look at.
-> END

=== limbo_sleep ===
(Placeholder) Going to bed.
-> END

=== limbo_1_intro ===
(Placeholder) The first dream of Limbo.
-> END
=== limbo_1_win ===
(Placeholder) The first fiend is gone.
-> END
=== limbo_2_intro ===
(Placeholder) Deeper into the dream.
-> END
=== limbo_2_win ===
(Placeholder) The wanderer fades.
-> END
=== limbo_3_intro ===
(Placeholder) A lost soul appears.
-> END
=== limbo_3_win ===
# speaker: A lost soul
# portrait: test
(Placeholder) You beat me once before. Do you even remember?
(Placeholder) You kept winning, until the rest of us had enough. We made a deal with the devil.
(Placeholder) Our souls belong to him now.
(Placeholder) Don't think this is the end.
(Placeholder) There are more players ahead of you, and fiends too.
# speaker:
# portrait: none
(Placeholder) The soul turns into a card.
-> END

// ------------------------------------------------------------------ Act II: Greed

=== greed_morning ===
(Placeholder) Greed: morning.
-> END

=== greed_talk ===
# speaker: (Placeholder) Someone
# portrait: test
(Placeholder) Greed: a talk during the day.
-> END

=== greed_object ===
(Placeholder) Greed: something to look at.
-> END

=== greed_sleep ===
(Placeholder) Going to bed.
-> END

=== greed_1_intro ===
(Placeholder) The first dream of Greed.
-> END
=== greed_1_win ===
(Placeholder) The hoarder lets go.
-> END
=== greed_2_intro ===
(Placeholder) Deeper into the dream.
-> END
=== greed_2_win ===
(Placeholder) The collector is beaten.
(Placeholder) Their soul turns into a card.
-> END
=== greed_3_intro ===
(Placeholder) Another soul appears.
-> END
=== greed_3_win ===
(Placeholder) The soul is free.
-> END

// ------------------------------------------------------------------ Finale

=== devil_morning ===
(Placeholder) The last day.
-> END

=== devil_talk ===
# speaker: (Placeholder) Someone
# portrait: test
(Placeholder) The last talk before the end.
-> END

=== devil_object ===
(Placeholder) Something to look at.
-> END

=== devil_sleep ===
(Placeholder) The last night.
-> END

=== devil_1_intro ===
# speaker: (Placeholder) The Devil
(Placeholder) The Devil has studied how you play.
-> END

=== devil_1_win ===
# speaker: (Placeholder) The Devil
(Placeholder) The Devil is beaten.
-> END

=== ending ===
(Placeholder) The ending.
-> END
