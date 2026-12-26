---
name: design-page
description: Use before you design a new page, part or drawing of this mod, or change how an existing one looks.
---

# Design a page

The user rejected pages that were designed from memory as "generic dark plus gold". Look first, then draw.

1. Read `docs/STYLE.md`.
2. Look at the reference pictures in `D:/GitHub/sts2-cs-ui-work/ref/`. Begin with the overviews, then open the one to three pictures that fit best:
   - Cultist Simulator: `cs_all.png`, then `s1.jpg` to `s12.jpg`. Details: `aspects.png`, `tips.png`, `verbs.png`, `cardzoom_cs.png`.
   - BOOK OF HOURS: `boh_all.png`, then `boh1.jpg` to `boh12.jpg`.
   - Travelling at Night: `tan1.jpg` to `tan10.jpg`, only for the mood. Never use its art, characters or text.
3. Decide which concrete thing in these games the page becomes. Name it in the class comment.
4. Look at one or two finished pages that will be near it, in `D:/GitHub/sts2-cs-ui-work/kit/runs/`.
5. Build it from the shared parts. If a picture, icon or font is missing, use the `add-art` skill.
6. Compare your screenshots with the references. Cards must look right in all three styles of `CardStyle`.
7. If it brings a rule for more than one part, add the rule to `docs/STYLE.md`.
