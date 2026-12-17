# Third-party resources

What Lucid Nightmares: Devil's Hand uses that the team did not make, and under which terms. Written with
Claude (AI) on 2026-12-17; check it again before submitting, and add a row for anything new.

The project itself is under the **GNU General Public License, version 3** (`LICENSE`). The resources below
keep their own licences.

## In the game

| Resource | Used for | Licence | From |
|---|---|---|---|
| ink and ink-unity-integration 2.0.0, by inkle Ltd. | Dialogue and story | MIT (below) | https://github.com/inkle/ink-unity-integration |
| Unity 6000.6.4f1 engine and runtime | Running the game | Unity Terms of Service (proprietary) | https://unity.com |
| Unity packages (Universal Render Pipeline, Input System, 2D packages and others in `Packages/manifest.json`) | Rendering, input | Unity Companion License or Unity package terms; see each package's `LICENSE.md` | Unity Package Manager |
| Unity's default UI Toolkit theme and font | Text and controls | Part of the Unity engine | Unity |

## Only for development

| Resource | Used for | Licence |
|---|---|---|
| Unity Test Framework with NUnit | Automated tests | Unity Companion License; NUnit is MIT |
| Files from Unity's 2D project template (`Assets/Welcome`, `Assets/Settings`) | Project setup | Unity's terms |

## Pictures, sound and text

- **Pictures:** every picture in the game today is a placeholder drawn by the project's own code
  (`Assets/_Game/Scripts/Editor/PlaceholderArt.cs`). Final art is to be made by the team's artist.
- **Music and sound effects:** none yet. The team makes them.
- **Story:** placeholder lines; the team writes it. The setting borrows the circles of Dante's *Inferno*
  and the names of tarot cards, both in the public domain.

## GPL and Unity

The game's own code is GPL v3, but it only runs on the Unity engine, which is proprietary. The GPL does not
normally allow combining with a proprietary library. The authors can distribute their own code as they like;
someone else who redistributes a build could run into this conflict. The usual remedy is an added
permission under section 7 of the GPL that allows linking with Unity. **The team has not decided whether to
add one**, and the competition rules ask for GPL v3 without saying anything about it.

## MIT License (ink)

Copyright (c) 2016 inkle Ltd.

Permission is hereby granted, free of charge, to any person obtaining a copy of this software and associated
documentation files (the "Software"), to deal in the Software without restriction, including without
limitation the rights to use, copy, modify, merge, publish, distribute, sublicense, and/or sell copies of
the Software, and to permit persons to whom the Software is furnished to do so, subject to the following
conditions:

The above copyright notice and this permission notice shall be included in all copies or substantial
portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR IMPLIED, INCLUDING BUT NOT
LIMITED TO THE WARRANTIES OF MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO
EVENT SHALL THE AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER LIABILITY, WHETHER
IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM, OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE
USE OR OTHER DEALINGS IN THE SOFTWARE.
