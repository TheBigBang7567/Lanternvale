# LANTERN VALE — IDEAS LOG

A running list of ideas for Lanternvale. This is a reference, not the spec.

- **An idea is not a design.** Nothing here changes the game until it is accepted into
  `Docs/LANTERN_VALE.md`, which is the single canonical reference.
- **Keep every idea.** Rejected ideas stay in the log with the reason, so they are not
  reconsidered by accident.
- **One entry per idea.** Add new entries at the bottom, with the next number.

## Status key

| Status | Meaning |
|---|---|
| **Idea** | Logged, not yet looked at |
| **Needs decision** | Conflicts with the doc, or needs a choice from the owner |
| **Accepted** | Moved into `LANTERN_VALE.md`. Note the section. |
| **Parked** | Good, but not for now. Note when to revisit. |
| **Rejected** | Not doing it. Note why. |

## Entry template

```
### IDEA-000 — Short title
- **Date:** YYYY-MM-DD
- **Status:** Idea
- **Touches:** combat / lantern / world / night / biome / boss / pet / UI / other
- **Idea:** one or two sentences, in the owner's words where possible.
- **Decision:** what was done, and any adjustment for gameplay.
- **Where:** doc section (§) it landed in.
```

---

## Ideas

Source for IDEA-001 to IDEA-012: the Burn Nor Blaze preview coverage (Kuro Games, Dec 2026).
These are early-build observations, not confirmed design. The game has no release date.

Decisions below were made by the design owner's instruction: implement the ideas, and adjust
where they conflict or would hurt gameplay. Build order (§18) is unchanged. Code starts only
after each step is verified in Unity.

### IDEA-001 — Readable boss telegraphs as scripted animations
- **Date:** 2026-12-05
- **Status:** Accepted
- **Touches:** boss
- **Idea:** Bosses use clear scripted wind-ups (locked parries, charges, slams) that read at a glance.
- **Decision:** Accepted as a rule: every attack has a tell, with no exceptions.
- **Where:** §9.4 rule 5.

### IDEA-002 — Interrupt a boss attack
- **Date:** 2026-12-05
- **Status:** Accepted (adjusted)
- **Touches:** combat, boss
- **Idea:** A player action cancels a boss's telegraphed attack.
- **Decision:** Only breakable attacks can be interrupted, marked in their tell. A hit during the wind-up breaks it and the boss staggers. Interrupting every attack would make bosses trivial.
- **Where:** §7.7 Breaks.

### IDEA-003 — Charge-and-release ability
- **Date:** 2026-12-05
- **Status:** Accepted (adjusted)
- **Touches:** combat, ability bar
- **Idea:** Hold an ability key to charge it, release to fire.
- **Decision:** Charge belongs to Strike 2 or Ward, so the slot count stays at eight. A dodge cancels the charge. The cooldown starts on release.
- **Where:** §8 Slot rules.

### IDEA-004 — Basic attack chain that opens a special
- **Date:** 2026-12-05
- **Status:** Accepted (adjusted)
- **Touches:** combat
- **Idea:** Chaining normal attacks opens a special attack, rather than mashing skill keys.
- **Decision:** Strike 1 is the chain, and Strike 2 is the special that opens after a three-hit chain. This keeps the two Strike slots from §8 without a new input.
- **Where:** §8 Slot rules.

### IDEA-005 — Vertical and air mobility in combat
- **Date:** 2026-12-05
- **Status:** Accepted (adjusted)
- **Touches:** combat, movement
- **Idea:** A jump or air dodge in combat for 3D fights.
- **Decision:** Jump works in combat. One air dodge per jump, on a Move slot. No air attacks in the first pass, to protect readability. Combat speed rises from 0.7× to 1.0× walk, because "fast-paced" and 0.7× conflict. Sprint stays out of combat.
- **Where:** §14 table and §14.8 Input.

### IDEA-006 — Weapon or stance swap on a key
- **Date:** 2026-12-05
- **Status:** Accepted (adjusted)
- **Touches:** combat, ability bar
- **Idea:** One key switches the character's weapon or stance.
- **Decision:** No swap key. It would break the eight fixed slots and the one-key-per-action rule. Instead, Strike 2's special is chosen at a campfire from unlocked aspects.
- **Where:** §8 Slot rules.

### IDEA-007 — Parry or shield clash
- **Date:** 2026-12-05
- **Status:** Accepted (adjusted)
- **Touches:** combat, boss
- **Idea:** A shield or parry ability that clashes with a heavy boss attack.
- **Decision:** The Ward slot. It clashes only with breakable attacks (IDEA-002). A won clash shows as a light pulse on the lantern, not a new colour, so it stays readable at night.
- **Where:** §8 Slot rules.

### IDEA-008 — Ability cooldowns in the 10 to 20 second range
- **Date:** 2026-12-05
- **Status:** Accepted (adjusted)
- **Touches:** combat, tuning
- **Idea:** Longer cooldowns make each ability a decision. Burn Nor Blaze reports at least 10 seconds.
- **Decision:** Tiered by slot. Strikes are short (3–5 s) and Moves are 4–6 s, because our combat is faster. Ward, Restore, and Call get the long cooldowns. All values are draft and tunable in Play mode.
- **Where:** §11 cooldown table.

### IDEA-009 — Personal story for each landmark or boss
- **Date:** 2026-12-05
- **Status:** Accepted (adjusted)
- **Touches:** world, boss, story
- **Idea:** Each boss or landmark has its own unfinished story, shown through the world, not dialogue.
- **Decision:** Told as short journal entries that unlock on discovery, using the Discovery Log menu. No cutscenes, and no dialogue system in the first pass.
- **Where:** §9.5 Stories.

### IDEA-010 — Co-op roles and team combos
- **Date:** 2026-12-05
- **Status:** Parked
- **Touches:** co-op
- **Idea:** Four players with roles (Assault, Aegis, Support), grabs, interrupts, and team combos.
- **Decision:** Parked. Belongs to §23 (co-op is a later layer). Write-once interference targeting (§7.6) stays in place for it.
- **Where:** §23 (unchanged).

### IDEA-011 — Per-character passive meter
- **Date:** 2026-12-05
- **Status:** Rejected
- **Touches:** combat, UI
- **Idea:** Each character has their own passive meter that is never swappable.
- **Decision:** Rejected. It is a second meter, and a combat meter nobody can read in the dark. Ward and Strike cooldowns already give the player pacing.
- **Where:** §22 refusals.

### IDEA-012 — Role names as classes
- **Date:** 2026-12-05
- **Status:** Rejected
- **Touches:** design
- **Idea:** Name the three combat roles (Assault, Aegis, Support) as the player's job in a fight.
- **Decision:** Rejected. It conflicts with "no classes". Roles already come from the Tree (§12).
- **Where:** §22 refusals (already covered by "Three fixed classes").

### Not taken from Burn Nor Blaze
- **Continuous high-detail effects:** conflicts with the flat-shaded art lock (§20). Fire stays the only warm, saturated accent.
- **Named mech characters:** conflicts with the no-texture, 4–10 box rule (§20). Our characters are built from boxes.
