---
name: add-art
description: Use when you add or replace a picture, an icon or a font of this mod, or when an update of the game changed the pictures of cards.
---

# Add art

Paths without a folder of this repo are in `D:/GitHub/sts2-cs-ui-work/`.

## A picture or an icon

1. Try to draw something of your own in a shader first. Most of this mod is made that way.
2. Find it in `licensed/gallery.txt`, the full list of what the Sixth History Community Licence allows. `licensed/set/` is incomplete, so a picture that is missing there can still be in the list; get it from the website then. If it is not in the list, do not use it.
3. Never use a small icon as it is. Trace it into a distance field without its black frame and strokes: copy `glyphs/trace_secret.py`, set the name of the picture and the threshold in it, and run it in `glyphs/`.
4. Put the result into `art/`, as small as its place allows, and load it with `LicensedArt`.
5. Name the new picture in the licence part of `workshop/CultistSimulatorUI/description.txt`, in both languages. If it was adapted in a new way, also in `README.md`.

The Sixth History logo and the notice on the main menu must stay. The logo may only be resized and recolored.

## A font

Clean the font first, for the reason in `Lettering`: `uv run --with fonttools,skia-pathops kit/clean_font.py <in.ttf> <out.ttf>`. Its licence must allow that. Put both into `fonts/`, load the font in `src/Common/Lettering.cs`, add the licence to the target `Install` in `CsUi.csproj`, and name the font in `README.md` and `description.txt`.

## New card pictures after an update of the game

`art/card_colors.txt` has the main color of every card picture. Write it again with `kit/ColorsArea.cs`: make a new run, use it as its `Area.cs`, and copy the `colors.txt` that it makes if all its checks pass.
