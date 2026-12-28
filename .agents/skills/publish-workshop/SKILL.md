---
name: publish-workshop
description: Use when the user asks to upload this mod to the Steam Workshop, to update it there, or to prepare its cover, previews or description.
---

# Publish on the Workshop

The material is in `D:/GitHub/sts2-modding/workshop/CultistSimulatorUI/`. If the user only asked for a part of it, do only that step.

1. Commit everything. Then run `uv run regress.py --compat` in `kit/`. Its exit code must be 0 (`test-in-game` skill).
2. Fill `content/` with `dotnet build -c Release -t:Install -p:ModOutput=<path of content>`. It must have the DLL, `CsUi.json` and the licence of the font, and nothing else.
3. Compare `previews/` and `image.png` with the current look. Shoot what is out of date again with the run `Covers`, and put the pictures together with `kit/previews.py`. It writes them into `draft/`. Git does not keep the pictures, so replace the old ones only after the user agreed. Every picture must be smaller than 1 MB, and the cover must show the Sixth History logo. The mods page of the game shows the same cover: `previews.py` also makes `draft/cover.jpg`, which goes to `art/`.
4. Check `description.txt` against `README.md`, in both languages:
   - It says that the mod is unofficial.
   - It credits everything in `art/` and `fonts/`, and tells how it was adapted.
   - What it says about cards, other mods and known limits is still true.
5. Write the `changeNote` in `workshop.json`.
6. Show the user the pictures, the description, the change note and the `visibility`, and tell whether this makes a new item or updates one. Wait for a clear yes.
7. Upload with the [uploader of Mega Crit](https://github.com/megacrit/sts2-mod-uploader). It updates the item in `mod_id.txt`, and makes a new one if that file is missing. Commit that file.
8. Mega Crit reviews uploads before players can get them. Tell the user the state that the uploader shows.
