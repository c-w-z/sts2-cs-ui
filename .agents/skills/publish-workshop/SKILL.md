---
name: publish-workshop
description: Use when the user asks to upload this mod to the Steam Workshop, to update it there, or to prepare its cover, previews or description.
---

# Publish on the Workshop

## Version

`version` in `CsUi.json` changes only for an upload. Between uploads it ends in `-dev`. Compare with the last public version and use the highest level that applies. Raise it once per public upload, and set the lower numbers to 0.

- Major: `1.0.0` means that the planned content is complete and stable. The user decides when. After that, only a new direction for the whole design raises it.
- Minor: a new page or option, a clearly different look, or a higher `min_game_version`.
- Patch: only fixes, compatibility and small corrections of the look.

A test version for friends is the next public version with `-beta.1`, `-beta.2` and so on. The game sorts `0.9.0-beta.1` < `0.9.0-dev` < `0.9.0`.

Never upload a version twice, or one that is lower than an earlier upload. The two builds of one version, for the public game and for the beta, count as one. If a player has a local copy and the Workshop copy, the game loads the higher version, and the local copy if they are equal.

## Steps

Choose one workspace under `D:/GitHub/sts2-modding/workshop/`:

- `CultistSimulatorUI/` for the public item (`public`).
- `CultistSimulatorUI-Friends/` for tests (`friends_only`).

Use that workspace for every step, including the build and the status check. Never copy `mod_id.txt` or `uploaded_content.txt` between workspaces. If an existing item's ID is missing, stop. Only a confirmed first upload may create an item. If the user only asked for a part of the process, do only that part.

1. Set `version` by the rules above. Write what is new in `changelog/en.txt` and `changelog/zh.txt`, which the mods page of the game shows:
   - The newest public version comes first. A test version writes into the part of the public version that it leads to.
   - Collect it from the `feat` and `fix` commits between the tag of the last public version and `HEAD`. Write only what is different for players since that version.
   - Both files have the same content.
2. Commit everything. Then run `uv run regress.py --compat` in `kit/`, once as it is and once with `GAME=0.111.1`. Both exit codes must be 0 (`test-in-game` skill).
3. Check that Steam still has the versions of the game that the mod is built for: the branch `public` with 0.111 and `public-beta` with 0.115, in `https://api.steamcmd.net/v1/info/2868840` and in the news of the game. If not, stop and tell the user.
   Fill `content/` with `dotnet build -c Release -t:Install -p:ModOutput=<path of content>`. This is the build for the beta. For the public game, add `-p:Sts2Path=D:/GitHub/sts2-modding/game/0.111.1`. It must have the DLL, `CsUi.json` and the licence of the font, and nothing else.
4. Compare `previews/` and `image.png` with the current look. Shoot what is out of date again with the run `Covers`, and put the pictures together with `kit/previews.py`. It writes them into `draft/`. It draws the title and the logo of the cover on `CultistSimulatorUI/cover_art.png`. Git does not keep the pictures, so replace the old ones only after the user agreed. Every picture must be smaller than 1 MB, and the cover must show the Sixth History logo. The mods page of the game shows the same cover, but still: `previews.py` also makes `draft/cover.jpg`, which goes to `art/`.
   `image.png` of both items is an animated GIF in spite of its name, because the uploader only takes that name. It is a copy of `CultistSimulatorUI/draft/cover.gif`. The `draft/image.png` that `previews.py` writes is the still cover, so do not put it in its place.
5. Check `description.txt` against `README.md`, in both languages:
   - It says that the mod is unofficial.
   - It names and links the Sixth History Community Licence. It does not list the pictures and the font: `README.md` does.
   - `CultistSimulatorUI/discussions.txt` has the text of the pinned thread for bugs. Every item has a thread of its own, so the link to it is the only difference between the descriptions of the two items. A new item has no thread yet: open it after the upload, then add its link.
   - What it says about cards, other mods and known limits is still true.
6. Write the `changeNote` in `workshop.json`: the version, then the newest part of both files in `changelog/`, without the BBCode. For the friends item, write what changed for players since its last upload instead, in both languages.
7. Show the user the pictures, the description, the change note and the `visibility`, and tell whether this makes a new item or updates one. Wait for a clear yes. If the user wants another change note, change `changelog/` too, and go on from step 2.
8. Upload with the [uploader of Mega Crit](https://github.com/megacrit/sts2-mod-uploader). It updates the item in `mod_id.txt`, and makes a new one if that file is missing. Commit `mod_id.txt` and `uploaded_content.txt` in the selected workspace.
   - Upload twice into the same item, and fill `content/` again before each: first the public build with `"minBranch": "public", "maxBranch": "public"` in `workshop.json`, then the beta build with `"public-beta"` in both. Steam gives every player the newest upload that fits the branch. The uploader sometimes sets the branches wrong. So check them on the page of the item, under "Change Notes": both the earliest and the latest version of the game have to be `Latest Version` for the public build, and `public-beta` for the beta build. If not, the user corrects them there.
   - `k_EResultTimeout` does not mean that the upload failed. Never upload again before you compared the time of the last update and the size on the page of the item with the local files. After a timeout, the uploader does not write `uploaded_content.txt`. Write the hash of `content/` into it, as `ContentKey.cs` of the uploader computes it, or its `status` command shows the upload before.
   - Steam shows the previews in the order in which they were added. The uploader replaces a picture of the same name in its old place, and adds a new name at the end. So the pictures only have numbers as names, `01.jpg` to `10.jpg`. To change the order, change `PREVIEWS` in `kit/previews.py` and swap the numbers of the files.
   - The uploader writes one title and description. For the public item, keep the default bilingual. For the Steam web editor's Simplified Chinese translation, put the Chinese half of the title first, and leave the English lines out of the description. Its text is in `CultistSimulatorUI/draft/steam-schinese.txt`: the title, an empty line, then the description. Show both variants in step 7 and get approval before editing Steam. Check both language views after each text update.
9. Tag the commit that `content/` was built from with `v<version>`. Then set `version` to the next `-dev` and commit it: `0.9.1-dev` after `0.9.0`, `0.9.0-dev` after `0.9.0-beta.1`. Ask before you push the tag.
10. Mega Crit reviews uploads before players can get them. Tell the user the state that the uploader shows.
