---
name: review-structure
description: Use when the user asks whether the structure of the code, folders, rules or docs of this repo makes sense, asks what to refactor or to unify, or says that things of one kind look or behave differently on different pages. Also before you add a shared part, a folder or a layer.
---

# Review the structure

The goal is that one decision is in one place, and that nothing is there without a use.

If the user already named what to change, do it by "Tests" and "Change it". If the user asked for an opinion, also do "Look" and "Report", and change nothing before the answer.

## Tests

- **Delete it in your mind.** If nothing gets worse, delete it. If the same work comes back in several callers, keep it. This is for classes, shaders, folders, options, and also for each line of a rule or a doc: what would an agent do wrong without it?
- **A shared part takes little and does much.** A page tells what is its own, such as an outline and a height. The part decides the rest, such as the light, the falloff and the perspective. If callers have to know its insides, or need a special case, its shape is wrong.
- **Two real uses before you share.** They must have to change together. Code that only looks alike stays apart.
- **Tidy is not a reason.** Name the bug, the inconsistency or the repeated edit that the change prevents.

## Look

1. Start at what the user named. If nothing was named, start at the files that change most: `git log -60 --name-only --format= -- src shaders | sort | uniq -c | sort -rn | head -15`.
2. Search for all places that do the same thing in their own way: constants, shader code, colors, workarounds, and pages that change the nodes inside a shared part.
3. For a review of the whole repo or of its rules, let a subagent of another model do it. Give it the paths and this skill, but not your opinion. Check its most important claims yourself before you repeat them.

## Report

Give three candidates or fewer, the best one first. For each: the files, what goes wrong today, the change in one sentence, what it costs or risks, and how sure you are. Leave out what will not be touched again soon. If the best answer is to change nothing, say so.

## Change it

- Move every caller in the same change, and delete the old way.
- Compare pictures from before and after. Everything that was not meant to change must look the same (`test-in-game` skill).
- If it touches a shader, or code that runs every frame, also measure before and after with the run `perf`. A shared part that is right for one large thing can be too expensive for many small ones.
- If you find something worth doing later, write it in `docs/PLAN.md`.

## Decided

Propose these again only if the reason is no longer true.

- One namespace: `Skin` would clash with `Godot.Skin`, and the test kit finds classes by their names.
- No folders in `shaders/`: each shader is loaded in one place, and a search for its name finds it.
