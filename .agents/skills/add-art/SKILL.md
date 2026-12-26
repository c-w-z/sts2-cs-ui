---
name: add-art
description: Use when you add or replace a picture, an icon or a font of this mod, or when an update of the game changed the pictures of cards.
---

# Add art

Paths without a folder of this repo are in `D:/GitHub/sts2-cs-ui-work/`.

## A picture or an icon

1. Try to draw it in a shader first. Most of this mod is drawn that way and needs no licence.
2. Find it in `licensed/gallery.txt`, the full list of what the Sixth History Community Licence allows. `licensed/set/` is incomplete, so a picture that is missing there can still be in the list; get it from the website then. If it is not in the list, do not use it.
3. Never use a small icon as it is. Trace it into a distance field without its black frame and strokes: copy `glyphs/trace_secret.py`.
4. Put the result into `art/`, as small as its place allows, and load it in `src/Common/LicensedArt.cs`.
5. Name the new picture in the licence part of `workshop/CultistSimulatorUI/description.txt`, in both languages. If it was adapted in a new way, also in `README.md`.

The Sixth History logo and the notice on the main menu must stay.

## A font

Text of the game is drawn from distance fields, which break on points that nearly coincide. Clean the font first: `uv run --with fonttools,skia-pathops kit/clean_font.py <in.ttf> <out.ttf>`. Put it into `fonts/` with its licence, and name it in `README.md` and `description.txt`.

## New card pictures after an update of the game

`art/card_colors.txt` has the main color of every card picture. Write it again with `kit/ColorsArea.cs`: use it as the `Area.cs` of a run, and copy the `colors.txt` that it makes.
