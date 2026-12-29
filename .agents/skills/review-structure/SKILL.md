---
name: review-structure
description: Use when the user calls it, usually because something looks wrong in one place while similar places are right.
disable-model-invocation: true
---

# Review the structure

The user saw something wrong in one place, while similar places are right. Often the reason is that each place makes it in its own way. Find out whether that is so. If it is, make one shared part, so that it cannot happen again.

## Find the reason

1. Find the code of the wrong place and of the similar places that are right. Take pictures of both (`test-in-game` skill).
2. Compare how they are made:
   - **Each has its own code or numbers for the same thing**: unify them, as below.
   - **They use the same shared part**: this is a normal bug. Fix it in the part or in the call, and add no structure.
   - **They differ for a real reason**, such as another height or size: keep the difference, but as a value that the place gives to the shared part.
3. Search for every other place that does the same thing in its own way: shaders, constants, colors, workarounds, and pages that change the nodes inside a shared part. Include places that look right today, because they are the next ones to differ.

## Unify

- Look for an existing part in `Common/`, `Table/` and `shaders/table_view.gdshaderinc` first, and extend it if it fits.
- A shared part takes little and does much. A page tells what is its own, such as an outline and a height. The part decides the rest, such as the light, the falloff and the perspective. If callers have to know its insides, or need a special case, its shape is wrong.
- Share only what has to change together. Code that only looks alike stays apart.
- Move every place in the same change, and delete the old way.

## Check

- Compare pictures from before and after of every place that you moved, not only of the one that the user named.
- If it touches a shader, or code that runs every frame, also measure before and after with the run `perf`. A shared part that is right for one large thing can be too expensive for many small ones.
- Tell the user the reason, which places now share the part, and which of them look different from before.

## If the user asks for a review and names no problem

Change nothing before the user chose.

- Start at the files that change most: `git log -60 --name-only --format= -- src shaders | sort | uniq -c | sort -rn | head -15`.
- Imagine that a class, a folder, or a line of a rule is deleted. If nothing gets worse, propose to delete it. If the same work comes back in several places, keep it.
- Give three candidates or fewer, the best one first: what goes wrong today, the change, and its cost or risk. Tidiness alone is not a reason. If it is best to change nothing, say so.
- For the whole repo, let a subagent of another model do the review. Give it the paths and this skill, but not your opinion. Check its most important claims yourself.

Propose these again only if the reason is no longer true:

- One namespace: `Skin` would clash with `Godot.Skin`, and the test kit finds classes by their names.
- No folders in `shaders/`: each shader is loaded in one place, and a search for its name finds it.
