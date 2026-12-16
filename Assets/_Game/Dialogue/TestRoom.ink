// Placeholder lines that only exist to test the system. They are not the story.
// How to write your own:
//   === knot_name ===          one conversation; put this name on the object in the scene
//   # speaker: Name            who is talking
//   # portrait: test           which picture to show
//   * [Answer]                 a choice
//   -> END                     ends the conversation

VAR met_character = false

=== bed ===
(Test) This is the bed.
(Test) A second line, to check that continuing works.
-> END

=== key ===
(Test) You picked up the key.
-> END

=== locked_door ===
(Test) The door is locked.
-> END

=== chest ===
(Test) This is in the second room.
-> END

=== character ===
# speaker: Test character
# portrait: test
{ met_character:
    (Test) We have already talked.
    -> END
}
~ met_character = true
(Test) Pick an answer.
+ [Answer A]
    (Test) You picked A.
+ [Answer B]
    (Test) You picked B.
- (Test) End of the test.
-> END
