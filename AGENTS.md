# AGENTS.md

A cosmetic mod for Slay the Spire 2 (Godot, C#, Harmony) that makes the whole game look like the table of a Cultist Simulator player. `README.md` tells what it changes and how to build it.

This file has only what always applies.

## Hard limits

- Change only how the game looks, never how it plays or what it saves. Clicks, controller focus, hotkeys, tips and multiplayer have to work as in the vanilla game. New gestures may only start actions that the game already has.
- Of the art of Weather Factory, use only what the Sixth History Community Licence allows. The `add-art` skill tells how.
- `../sts2-modding` is a Git repo of its own, with the test kit. It also holds the decompiled game and the reference pictures, which Git ignores there. Never copy decompiled code into this repo.
- Ask before a push or an upload.

## Code

- `Common/` has the shared parts. `Table/` has where things lie on the table of a run, and how they move and overlap. The other folders are pages of the game. `Records/` has everything outside a run that is not a menu, and also the tutorials and the special modes.
- Before you write a look, a formula or a workaround, search for it in `Common/`, `Table/` and `shaders/`. If a second place needs the same decision, move it into a shared part and let both use it. The `review-structure` skill has the tests for larger changes.
- The mod is built for two versions of the game: the beta (0.115) and the public one (0.111). Write the code for the beta. What the public version lacks is added under the same name in `Common/Game111.cs`, and `#if GAME_111` is only for what cannot be done there. Both have to compile.
- Name a file after its main class. Everything is in the namespace `CsUi`: the test kit finds classes by these names.
- Do not add classes that derive from Godot nodes. The project has no Godot source generators, so Godot would not call their overrides.
- Avoid allocations and repeated shader parameters in code that runs every frame.
- Work out positions from the size of the screen, which is 1680 to 2580 wide and 1080 to 1260 high.
- Other mods add cards, relics, characters, rows and buttons. Do not assume fixed lists, sizes of pictures, or that a picture exists. Reach the code of other mods by reflection, and do nothing if it is not there or looks different.
- Give every patch method one target. For several, use `TargetMethods`: stacked `[HarmonyPatch]` attributes overwrite each other without a message.
- If a patch never runs, the runtime may have inlined the vanilla method, because it is short. Patch its caller.

## Where to write things down

- What the code shows: nowhere.
- What is about one piece of code: a comment there, in English.
- How several parts look or fit together: `docs/STYLE.md`, in Simplified Chinese.
- What is open, not tested, or a known problem: `docs/PLAN.md`, in Simplified Chinese.
- A procedure for certain tasks: a skill in `.agents/skills/`, in English.
- What is new for players in each public version: `changelog/`, in English and Simplified Chinese. Only an upload changes it (`publish-workshop` skill).
- What applies to every task: this file.

Write each fact once, and only how things are now. Only `changelog/` keeps history. Update `README.md` when something that it says is no longer true, or when players get a new option or limit.

## Finish a change

1. If it changes what the mod does or draws, check it with the `test-in-game` skill, in both versions of the game.
2. Leave `version` in `CsUi.json` as it is. Only an upload changes it (`publish-workshop` skill).
3. Commit, also in `../sts2-modding` if you changed something there.
4. If the mod changed and `SlayTheSpire2.exe` does not run, install it with `dotnet build -c Release -t:Install`, so that the user can try it. If the game runs, tell the user instead.
