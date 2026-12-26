---
name: publish-workshop
description: Use when the user asks to upload this mod to the Steam Workshop, to update it there, or to prepare its cover, previews or description.
---

# Publish on the Workshop

The material is in `D:/GitHub/sts2-cs-ui-work/workshop/CultistSimulatorUI/`.

1. Make sure that the working tree is clean, and that `uv run regress.py --compat` has no `BAD` run (`test-in-game` skill).
2. Build, and copy `CsUi.dll` and `CsUi.json` into `content/`.
3. Compare `previews/` and `image.png` with the current look. Shoot what is out of date again with the runs `Covers` and `Depth`. Every picture must be smaller than 1 MB, and the cover must show the Sixth History logo.
4. Check `description.txt` against `README.md`, in both languages:
   - It says that the mod is unofficial.
   - It lists every picture that `src/Common/LicensedArt.cs` loads, and how it was adapted.
   - What it says about cards, other mods and known limits is still true.
5. Write the `changeNote` in `workshop.json`.
6. Show the user the pictures, the description and the change note. Wait for a clear yes: other people see an upload at once.
7. Upload with `sts2-mod-uploader` of Mega Crit.
