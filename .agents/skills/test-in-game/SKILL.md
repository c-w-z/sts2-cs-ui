---
name: test-in-game
description: Use when a change to the code, shaders, art or fonts of this mod has to be checked, or when you need a screenshot, a frame time or a repro from the real game.
---

# Test in the game

The kit in `D:/GitHub/sts2-modding/kit` runs the real game code with its own saves, not those of the player. Run all commands there.

## Steps

1. Choose the runs that go through the changed code: [runs.md](runs.md). Do not run everything.
2. Run them:
   - One run: `bash run.sh <name> "<arguments>" 90`. It builds the mod first and prints PASS, FAIL and errors.
   - Several runs: `many((name, arguments), …)` from `helpers.py`, in Python. It builds once and runs them side by side.
   - The listed runs of some folders: `uv run regress.py <name> …`.
   - If the change can affect many pages: `uv run regress.py --shared`.
3. After a change to a shader or to `table_view.gdshaderinc`, also run `Depth` with `menu=1 part=shaders`. It compiles all of them.
4. Look at the screenshots in `runs/<name>/` yourself, because the checks only cover logic. Old ones stay there, so check that they are new.
5. For a new look, also check the states that it can have: long text, large numbers, empty, locked, a controller, 4:3 (`view=1680x1260`) and 21:9 (`view=2580x1080`).

Put `GAME=0.111.1` before any command to use the public version of the game instead of the installed beta. It has its own pictures, in `runs-0.111.1/<name>/`. After a change that both versions have, run both and compare the pictures. In a check, `#if GAME_111` is for what the public version lacks, and `GameFiles111.cs` adds members under the names of the beta.

For a check that does not exist yet: `bash new.sh <name> <path of the repo>`, and write it in `runs/<name>/Area.cs`. Helpers such as `Shot`, `Hover`, `Click` and `Check` are in `Harness.cs`.

## Read the result

- The game runs on a desktop of its own (`hidden.py`), so the user sees no window and can work on. Never start Godot without it.
- `many` and `regress.py` start every line with `OK` or `BAD`. The last line counts the `BAD` ones.
- With `run.sh`, only `DONE fails=0` without a `SHADER ERROR` is a success. If there is no `DONE`, look for the first error: a build failed, the time was too short, or the game crashed.
- The engine sometimes crashes while it closes, after `DONE`. The cause is unknown. All checks and pictures are finished by then.
- `NOTE stale build`: `NOBUILD=1` is set, and the code changed since the last build. Never `export` it.
- Do not start two runs of the same name yourself: their logs would mix. `many` lets them wait for each other.

## Measure

Use the run `perf`, one at a time, with and without `nomod`. Compare the GPU time after a change to a shader, and also the CPU time after a change to code. The time of the whole frame differs too much between runs. For plain frame rates set `REALTIME=1`, because runs are normally as fast as they can be.

## Read the game

- `uv run look.py NMapScreen:` shows fields and signatures, `NMapScreen:_Ready,Open` adds these bodies, and `screens/map/map_point.tscn` shows a scene.
- `uv run pck.py list "<regex>"` finds files of the game, and `uv run pck.py out <path> <file>` takes one out.
- `README.md` one folder up tells where the decompiled game, other mods and libraries are.
