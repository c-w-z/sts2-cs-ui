# AGENTS.md

A cosmetic mod for Slay the Spire 2 (Godot 4.5.1, C#, Harmony) that makes the whole game look like the table of a Cultist Simulator player. `README.md` tells what it changes and how to build it.

This file has only what always applies. Procedures are skills in `.agents/skills/`. What belongs to one piece of code is a comment there.

## Hard limits

- Change only how the game looks, never how it plays. Keep the vanilla nodes, clicks, controller focus, hotkeys, tips and multiplayer behavior.
- Use only pictures that the Sixth History Community Licence lists. The `add-art` skill tells how.
- `../sts2-cs-ui-work` holds the test kit, the decompiled game and the reference pictures. Never copy decompiled code into this repo. What we wrote there is in a Git repo of its own, which only allows our own files.
- Ask before a push or an upload. Local commits need no question.

## Code

| Folder in `src/` | What |
| --- | --- |
| `Common/` | Shared parts: paper, buttons, tiles, small cards, windows, colors |
| `Table/` | The view of the table, sliding, what lies on it, layers |
| `Cards/` | Card faces, the hand, playing, choosing and looking at cards |
| `Combat/` | Camera, bases, piles, energy, health |
| `Map/`, `Rooms/`, `Menus/`, `Records/` | The pages of the game. `Records/` has the compendium, timeline, endings and daily run |

- One file for each page or part, named after its main class. Everything is in the namespace `CsUi`. A class loads its own shader with `Skin.LoadShader("name")`.
- Look in `Common/` and `Table/` before you draw something new. The class comments tell what each part is for.
- Do not add classes that derive from Godot nodes. The project has no Godot source generators, so Godot would never call their methods.
- Allocate nothing in code that runs every frame, and do not set a shader parameter that did not change.
- Work out positions from the size of the screen. It is between 1680×1260 and 2580×1080.
- Other mods add cards, relics, characters, rows and buttons. Do not assume fixed lists, sizes of pictures, or that a picture exists. Reach the code of other mods by reflection, and do nothing if it is not there or looks different.

Traps that fail without a message:

- Several `[HarmonyPatch]` attributes that each name a method, on one patch method: only the last one counts. Use `TargetMethods`.
- The runtime may inline a very short vanilla method, and then its patch never runs. Patch the caller.
- `IsNodeReady()` is already true inside `_Ready`.
- A `Label` never gets smaller than its text. Clear the text before you make it smaller.
- `SetAnchorsPreset` leaves a new node at size 0. Use `SetAnchorsAndOffsetsPreset`.

## Where to write things down

Use the first one that fits:

1. The code shows it: nowhere.
2. It is about one piece of code and changes with it: a comment there, in English.
3. It is about how several parts look or fit together: `docs/STYLE.md`, in Simplified Chinese.
4. It is still open, not tested, or a known problem: `docs/PLAN.md`, in Simplified Chinese.
5. It is a procedure for certain tasks only: a skill, in English.
6. It applies to every task: this file.

Write each fact once, and only how things are now. Git has the history. Update `README.md` when players see a difference.

## Finish a change

1. Check it in the game with the `test-in-game` skill. For a change that only touches docs or comments, `dotnet build -c Release` is enough. It must have 0 warnings.
2. Commit. If you changed the kit or its checks, also commit in `../sts2-cs-ui-work`.
3. Make sure that `SlayTheSpire2.exe` does not run. Then install with `dotnet build -c Release -t:Install`, so that the user can try it. If the game runs, tell the user instead.
