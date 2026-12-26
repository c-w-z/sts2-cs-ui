---
name: test-in-game
description: Use when a change to code or shaders of this mod has to be checked, or when you need a screenshot, a frame time or a repro from the real game.
---

# Test in the game

The kit in `D:/GitHub/sts2-cs-ui-work/kit` runs the real game code with its own saves. It never touches the saves of the player.

## Steps

1. Choose the runs that go through the changed code: [runs.md](runs.md). Do not run everything.
2. Run them:
   - One run: `bash run.sh <name> "<arguments>" 90`. It builds the mod first and prints PASS, FAIL and errors.
   - Several runs: `many((name, arguments), …)` from `kit/helpers.py` in `eval`. It builds once and runs them side by side.
   - After a change to `Common/` or `Table/`, also `shared()`. It takes about 3 minutes.
   - Before an upload: `uv run regress.py --compat`. It takes about 35 minutes. Filter its output for `BAD`, and make sure that every run has a result.
3. After a change to a shader, also run `Depth` with `menu=1 part=shaders`. It compiles all of them.
4. Look at the screenshots in `kit/runs/<name>/` yourself. PASS only covers logic. They stay there from run to run, so check that they are new.
5. For a new look, also check long text, large numbers, empty and locked states, a controller, 4:3 (`view=1680x1260`) and 21:9 (`view=2580x1080`). Only the runs that list `view=` in [runs.md](runs.md) know it.

For a check that does not exist yet: `bash new.sh <name> <path of the repo>`, and write it in `kit/runs/<name>/Area.cs`. Helpers such as `Shot`, `Hover`, `Click` and `Check` are in `Harness.cs`.

## Read the result

- No `DONE` line: the time was too short, or the game crashed before the end.
- A crash after `DONE`: known, harmless, cause unknown. The kit stops the engine directly. `many` keeps the log as `crash_*.log`.
- `NOTE stale build`: `NOBUILD=1` is set, and the code changed since the last build. Never `export` it.
- The same name cannot run twice at once, because the logs would mix. `main` and `mainb`, `table` and `tableb`, `pad` and `padb` are the same code for this reason.
- At most two Godots run on this machine at once, and each takes about 2 GB. A run waits for a free slot. `GODOTS=3` allows more.

## Measure

Use the run `Perf`, one at a time, with and without `nomod`. Compare the GPU time: the time of the whole frame differs too much between runs. For plain frame rates set `REALTIME=1`, because runs are normally as fast as they can be.

## Read the game

In `kit/`:

- `uv run look.py NMapScreen:` shows fields and signatures, `NMapScreen:_Ready,Open` adds these bodies, and `screens/map/map_point.tscn` shows a scene.
- `uv run pck.py list "<regex>"` finds files of the game, and `uv run pck.py out <path> <file>` takes one out.

Next to `kit/`: `src/` is the decompiled game, `libs/` has the sources of BaseLib and RitsuLib, and `mods_src/` has other decompiled mods.
