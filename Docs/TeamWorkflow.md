# Working together

## First time
1. Install Unity **6000.6.4f1** through Unity Hub.
2. Clone `https://github.com/DimitarMyashkov/LucidNightmares.git` and open the folder in Unity Hub.

## Every time
1. **Pull** before you start.
2. Commit small changes with a short message.
3. **Pull again**, then push.

## Rules that avoid conflicts
- `main` must always open and play. Bigger or risky code goes on its own branch first.
- Two people never edit the same scene or prefab at the same time. Say so in chat first.
- Always commit a file together with its `.meta` file.
- Art goes in `Assets/_Game/Art/`, music in `Assets/_Game/Audio/`.
- Git LFS is not used. Keep single files under 50 MB.

## For the artist
- Replace a placeholder by saving your picture over the file with the **same name** in
  `Assets/_Game/Art/Placeholders/`. Every card and character then uses it with no other changes.
- Proposed sizes (tell us if you want others): card art 128 x 128 px, characters 32 x 48 px,
  portraits 256 x 256 px, floor and wall tiles 32 x 32 px. The screen is designed for 1920 x 1080.
