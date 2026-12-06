# LANTERN VALE — REVISED MASTER DOCUMENT

> **The single canonical reference.** Supersedes `GAME_IDENTITY.md`,
> `LANTERN_TREE_AND_PLAYER.md`, `PILLARS.md`, and `LANTERN_VALE_MASTER_PROMPT.md`.
> Those files remain for background detail; **this document wins any conflict.**

**Version:** 2.5 — Ability system live: `SlotState`/`AbilitySlot` framework, `PlayerAbilities` (Strike 1/2 + Restore, hard-coded), the 8-slot ability bar UI, and the Bungisngis suppression zone. Build steps 4–7 complete. Doc reconciled to actual code state.
**Engine:** Unity 6.6 (6000.6.12f1) · C# · URP
**Status:** Single-player vertical slice in progress. 16 scripts compiling. Steps 0, 1, 4, 5, 6, 7, E1, 9b done. The game now has a playable combat loop.

---

# PART I — IDENTITY

## 1. What this game is

| Axis | Direction |
|---|---|
| **Genre** | Multiplayer Action RPG *(co-op added later, see §23)* |
| **Perspective** | Third-person |
| **Dimension** | Full 3D |
| **Art style** | Flat-shaded low-poly, procedural, no textures |
| **Combat** | Fast-paced real-time action |
| **Exploration** | Free-field, many biomes — one built at a time (§21) |
| **Setting** | Fantasy, Philippine (Visayan/Cebuano) folklore |
| **Main content** | Boss fights and team encounters |
| **Players** | 1 now, 4 later |

### The one-line pitch

> **You are a small light in a large dark, and the light is burning.**

### The mechanic no one else has

Bosses do not just deal damage. **They attack your character sheet.**
They lock your ability slots, steal your abilities and use them against you,
and rewrite the rules of the fight while you are standing inside it.

A boss that empties your health bar is a damage check.
A boss that **steals your dodge** and then winds up an attack you can only dodge
is a psychology check — and it is the moment players talk about afterwards.

### The rule that keeps it fair

> Every boss must be describable as a sentence about **removing something from the
> player**, not adding something to itself.

---

## 2. The pillars

Three, in priority order. When a decision is unclear, the higher pillar wins.

| # | Pillar | Means |
|---|---|---|
| **1** | **The lantern is the game** | No survival meters. One warm colour. The world shows the danger. |
| **2** | **Incomplete combustion** | Fire transforms, never erases. Nothing blazes. |
| **3** | **Bosses attack the kit** | Interference over damage. Psychology over numbers. |

### Pillar 1 — the lantern is the game

RealCraft (Minecraft survival addon) runs **four** survival bars: hunger, thirst,
temperature, stamina. We take its *principle* — realistic consequences, arcade-friendly
interaction — and **refuse its meter count.**

**Lanternvale runs no survival meters.** Consequences are real but never counted.
Night, weather, and noise change what you see and who sees you. The lantern shows
state; it never counts anything.

| RealCraft | Lanternvale |
|---|---|
| Hunger | Gone — abilities are cooldown-gated (§11) |
| Thirst | Gone |
| Temperature | Night and fog: what you can see |
| Stamina | Gone |
| Seasons | **Time of day** |
| Frostbite / heatstroke | **Visibility** — the fog and dark around you |

> **Rule: never add a survival meter.** Health is combat state, not survival, and it is shown on the lantern (§8). New pressure is shown by the world and the lantern, never by a number.

### Pillar 2 — incomplete combustion

**Burn Nor Blaze** (KURO GAMES, 不完全燃烧) is named *Incomplete Combustion*, and that
is exactly the fire rule this game needs:

| Complete combustion | **Incomplete** |
|---|---|
| Blaze — bright, fast, total | Smoulder — slow, low, lingering |
| Everything becomes heat | Leaves **charcoal, ash, soot, embers** |
| Nothing survives | The world is **marked** |

> **Lanternvale's fire is incomplete combustion.** Your lantern is a *contained* burn.
> Wildfire *smoulders* rather than erases. **Nothing blazes. Everything burns.**

The palette lock enforces this automatically: firelight is the only warm saturated
colour in the world, so a screen full of orange would destroy the meaning of warmth
in a single frame. **Fire is scarce, therefore fire means something.**

### Pillar 3 — bosses attack the kit

See Part III. This is the differentiator and it drives enemy design, UI, and netcode.

---

## 3. Tone and the RealCraft principle

Standing instruction: **realistic consequences and atmosphere, arcade-friendly interaction.**

| Realistic consequence | Arcade-friendly interaction |
|---|---|
| Night is genuinely dark and genuinely dangerous | One key per action, no menus in combat |
| Fire spreads and burns your shelter | Wind readable from smoke, not a UI arrow |
| Interference costs you a real ability | Telegraphed, timed, always recoverable |
| Death has weight | Retry is fast, no long walks |
| Ammo and food are finite | Refill at obvious, physical places |

Never simulate for realism's sake. Every simulation must produce a **decision.**

---

# PART II — THE WORLD

## 4. Day and night — both playable, and different games

> **Humans hunt by day. Monsters hunt by night.**

This costs nothing, because the roster already splits that way.

| Time | Light | What is out | The fight is |
|---|---|---|---|
| **Day** | Full sun, long shadows | **Human bosses**, wildlife, rivals | Fast, readable, skill-based. Interference is *deliberate*. |
| **Dusk** | Low, orange, short | **Grand tier** — dragons, golems, sirens, colossi | The setpiece. Starts in light, ends in dark. |
| **Night** | Moonlight only | **Monster tier** — folklore creatures | Fear and avoidance. Monsters move toward light and noise. Interference is *instinctive*. |

**The silhouette of an enemy tells you the time.** That is the cleanest readability
rule in the game and it must never blur.

### Day is not downtime

The trap is day becoming "safe gathering" that everyone sleeps through.

| Day activity | Why it matters |
|---|---|
| **Human boss encounters** | Only active in daylight. The adaptive tier. |
| **Exploring** | Landmarks, ruins, biome edges are only readable in sun |
| **Crafting and preparing** | Gear repairs, masks carved, campfires lit |
| **Pet bonding** | Wild creatures approachable by day, flee at night |
| **Scouting** | Finding where to be at night — firelight, defensible ground |

**Day is where you earn the right to survive the night.** That is a loop, not a wait.

### Night and weather — consequences, never counted

| Condition | What changes | Design meaning |
|---|---|---|
| **Day, clear** | Full sight range. The sun is the clock. | Day is for exploring and for Human bosses |
| **Dusk** | Fog starts to thicken. Shadows lengthen. | The warning before the dark |
| **Night** | Fog thickens per biome and sight range drops. Monsters move toward light and noise. | Fear and avoidance. Safe points matter. |
| **Rain, any time** | Fog thickens and sight range drops. Fire is dampened (§6). | Weather is the cost. Shelter has a cost. |

**Safe points** — campfires and shelters — are the only places monsters will not enter.
They refill nothing. They are where you rest and get your bearings. The map decides where
they are, so the route you take between them is the plan.

**Shade is atmosphere, not a cost.** Canopy shade is dark and close. It changes what you
see, not what you have. The Kapre's tree is not a place you can rest.

### Reading the time — no HUD clock

1. **Sun position** is the clock
2. **Shadow length** is the warning
3. **Fog and sight range** shrink as night falls
4. **Audio** shifts — birds and wind by day, silence and distant calls at night

If a player cannot tell the time from the world, the lighting is wrong.

---

## 5. The palette

**Firelight is the only warm saturated colour in the world.** The rule was written for
night; clarified so it stays honest:

> **The lock applies to NIGHT and DUSK. In full day, the sun is the warm source — but
> it is pale and desaturated.**

| Element | Night | Day |
|---|---|---|
| Ambient | `#0B1018` near-black blue | `#8A93A0` bleached grey-blue |
| Key light | Moon, cold, weak | Sun, warm but **washed out** (`#FFE8C4`) |
| Shadows | Deep, impenetrable | Long, hard-edged, high contrast |
| Fog | Close, heavy | Far, thin, hazy |
| Saturation | Near zero except fire | Low |

**Day is bleached and cold, not cheerful.** Sunlight is pale; lantern light is small and
furious. Dusk is the one moment both are in frame — the most beautiful 30 seconds of the
cycle, immediately before the monsters arrive.

### The measured night palette (honour exactly)

Dark body values with **one accent**. No hand-painted textures, no smooth gradients.
Every surface is flat-shaded with two colours maximum: a dark body value and an accent.

---

## 6. Fire doctrine

1. **Fire transforms.** Burnt log yields charcoal. Burnt grass regrows slowly.
   Nothing is erased.
2. **Fire is directional.** Wind decides speed and heading. Read it from smoke plumes
   and flags — never a UI arrow.
3. **Wet resists, dry runs.** Biome humidity changes fire behaviour, so biomes differ
   *mechanically* without a single new meter.
4. **Fire can be fought.** Rain dampens it; extinguishing is a player action.
5. **Fire is a tool.** You light fires deliberately — light, clearing, driving
   creatures off.
6. **Fire is a cost.** Everything you burn is something you no longer have.
7. **Fire stays small.** Complete combustion is banned by the palette lock.

### The three fires

| Fire | Does | Tension |
|---|---|---|
| **Your lantern** | The only warm colour in the night. Shows your state. | Interference shows on it (§13) |
| **Campfires** | Safe points. Monsters will not enter. Refill nothing. | A fixed point — you cannot carry safety |
| **Wildfire** | Transforms the land | Your best tool is the one that burns your shelter |

And the lie underneath all three: **Santelmo uses the fire palette as a decoy.** Once the
player learns "warm orange = safe," Santelmo is the moment that rule is weaponised.

### The wind system — cheapest realism available

- One global wind direction and strength, drifting slowly
- Smoke and flames **lean** with it
- Your lantern **flickers** in strong wind
- Fire spreads **downwind only**
- **Your light radius shifts downwind** — wind physically moves your light

### Biomes, differentiated by fire instead of temperature

Replaces RealCraft's temperature system at zero HUD cost:

| Biome | Fire behaviour | Survival read |
|---|---|---|
| **Wet / marsh** | Smoulders, will not spread, self-extinguishes | Safe to light. Bad for *light* — damp kills flame |
| **Mid / woodland** | Spreads normally | Manageable |
| **Dry / highland** | Runs fast, jumps gaps, wind-critical | Terrifying. Light nothing here |

You do not need a thermometer. You need to look at the ground.

---

# PART III — COMBAT

## 7. Interference — the core mechanic

Four families. Every boss owns **exactly one.**

### 7.1 Disable — take the tool, leave the player alive
Slot lock · family lock · full lock · silence

### 7.2 Steal — take the tool, use it against them
The nastiest and most distinctive family. The ability leaves the player's bar and appears
in the **boss's** rotation. Returns on boss death, on a timer, or on enough damage.

> **Rule: never steal the player's ONLY escape.** Steal their *best* escape, keep the backup.

### 7.3 Lock — restrict where and how they can act
Slot pin · cooldown anchor · input scramble · loadout jam

### 7.4 Corrupt — change what the ability does
Inversion · misdirection · cost shift · delayed echo

### 7.5 The four rules

1. **Fair, not arbitrary.** Every interference is **telegraphed** — a tell, a colour, a sound, a cast bar. No silent steals.
2. **Recoverable.** Every lock has a timer or break condition. Nothing permanent.
3. **Counterplay exists.** Disable → break line of sight or hit the anchor. Steal → kill the boss or damage it past a threshold. Lock → learn the pattern. Corrupt → stop using the slot until the mark expires.
4. **Never remove agency entirely.** **At least one slot always works. Always.**

### 7.6 Co-op pressure — decide this now

**Interference must target a player, never "the party."**

Even with one player, write `Interfere(PlayerFacing victim)` — not `Interfere()`.
Same code today, and a party-wide effect has no concept of *who* it hit, so it is
nearly impossible to retrofit. **This is the only co-op decision that costs you
something if deferred.**

### 7.7 Breaks — the player's interrupt

- A boss attack with a **break marker** in its tell can be broken. Breakable attacks are the heavy ones: charges, slams, and the Grand tier's big moves.
- A hit during the wind-up of a breakable attack **breaks** it. The attack is cancelled and the boss staggers. *(Stagger length is tunable.)*
- Attacks without the marker cannot be broken. Dodge them.
- A break costs the boss its window, never the player's slot.

---

## 8. The ability bar — a status display

Eight slots: **2 Strike · 2 Move · 1 Ward · 1 Restore · 1 Call.**
Small enough to read at a glance; big enough for interference to bite.

```csharp
enum SlotState { Ready, Disabled, Stolen, Locked, Corrupted }
```

Each slot holds `SlotState`, `float remaining`, `float total`, and (for Stolen) a
reference to the owning boss.

| State | Visual |
|---|---|
| Ready | Normal |
| On cooldown | Radial sweep |
| **Disabled** | Desaturated + padlock, timer underneath |
| **Stolen** | Empty outline + thread drawn toward the boss |
| **Locked** | Chained border, showing release condition |
| **Corrupted** | Pulsing **fire accent** — the only warm colour on the UI |

Because corruption uses the fire accent, it obeys the palette lock and reads instantly
against a cold interface.

### Slot rules

- **Strike 1 is the light chain.** Hit it in sequence for a three-hit chain.
- **Strike 2 is the special.** It opens after a three-hit chain and is not usable without one.
- **Charge and release** (Strike 2 or Ward): hold to charge, release to fire. Charge changes range and damage. A dodge cancels the charge. The cooldown starts on release.
- **Loadout, not a swap key.** Strike 2's special is chosen at a campfire from the aspects you have unlocked. There is no weapon-swap key, so input stays one key per action.
- **Ward is the parry.** It clashes only with breakable attacks (§7.7). A won clash opens a damage window.

**Health is shown on the lantern too.** It is combat state, not a survival meter (§2).

---

## 9. The boss roster — three tiers

**Tier determines telegraph length.** Monster: 0.6 s. Grand: 1.2 s. Human: a **named
cast bar.** And: **only humans adapt.**

### 9.1 Monster tier — interference by instinct

| Boss | Origin | Family | Signature |
|---|---|---|---|
| **Manananggal** | Visayan, self-severing | **Steal** | Tears a slot out, carries it in its severed torso. Kill the torso or ward the legs. |
| **Kapre** | Tagalog tree giant | **Disable** | Never attacks. It *silences*. Stand in its gaze and slots go quiet one by one. |
| **Tikbalang** | Tagalog horse-demon | **Lock** | Its charge locks movement slots mid-charge; commit to a sidestep you cannot cancel. |
| **Wakwak** | Visayan/Cebuano | **Corrupt** | Fire repels it — but near the fire it inverts one heal slot into damage. |
| **Santelmo** | Visayan will-o'-wisp | **Deceive** | Disguised as the fire you trust; interferes whenever you warm yourself. |
| **Berberoka** | Ilocano swamp giant | **Lock** | Drains the marsh to lock any slot used near it. |

### 9.2 Grand tier — the setpiece fights

Each teaches a **different shape** of interference: one steals, one locks, one corrupts,
one disables. That is the entire vocabulary, taught by the grand tier.

| Boss | Archetype | Family | Signature | The encounter |
|---|---|---|---|---|
| **Bakunawa** | Dragon | **Steal** | *Devour* — swallows a slot whole; it glows in the throat until you strike during the roar | A moon-eating serpent. Phases follow an eclipse; in the dark the stolen slot is your only light |
| **Bantayog** | Golem | **Lock** | *Petrify* — the slot turns to stone. Only breaking a stone knot releases it | Slow, enormous, and the knots are on its **back** — the fight is about getting behind it |
| **Sirena** | Siren | **Corrupt** | *Song* — inverts targeting. Your heal lands on **her** | Water arena; cover breaks the song but the cover is where the water rises |
| **Bungisngis** | Colossus | **Disable** | *Suppression* — every slot inert inside its footprint. Not a timer: a **place** | A one-eyed laughing giant. It steps, and the step is the mechanic. The laugh tells you where |

### 9.3 Human tier — interference by intent

Humans **study you**. This is the adaptive tier and the game's pacing pressure.

| Boss | Family | Signature |
|---|---|---|
| **The Collector** | **Steal** | Keeps stolen slots across phases, uses your own abilities against the team |
| **The Binder** | **Lock** | Locks a whole *family* — chosen by watching which you rely on |
| **The Warden** | **Disable** | Fixed rotation you can memorise and predict |
| **The Inquisitor** | **Corrupt** | Marks one player so their abilities damage their allies |

**The adaptive rule:**
> Use the same ability three times in a phase and the human boss locks it next phase.
> Announce it: **"THE COLLECTOR HAS LEARNED YOUR HEAL."**

Anti-spam dressed as characterisation — forces loadout variety without a patch note.

**Human bosses have pets too.** The Collector fields a stolen version of *your* pet.
Meeting your own companion on the enemy side is the strongest beat in the tier — build
it once, use it **once.**

### 9.4 Tier rules

1. **One signature per boss.** Two families is unreadable.
2. **Humans announce themselves;** monsters only have tells.
3. **Only humans adapt.** Monsters repeat; humans learn. Never blur this.
4. **Never two interference bosses at once** until each has been beaten separately.
5. **Every attack has a tell.** A scripted wind-up (locked parry, charge, slam) that reads at a glance. No attack without a tell.

### 9.5 Stories — told in the journal

Each boss and landmark has one unfinished story. It is told as short journal entries, not
dialogue. An entry unlocks when the player discovers the boss or landmark (the Discovery Log
menu). Two sentences per entry at most. No cutscenes.

---

## 10. Pets — a player system

**Every player can have a pet.** A companion you own, not a counter to a boss table.

### Getting one
Bond a wild creature · hatch an egg found in a biome · quest reward ·
**and a lost pet always returns to your next campfire.**

### One at a time
Extra pets live in a roster swapped at a fire. Deliberate: keeps the choice meaningful
and keeps four players readable in co-op.

### Niches, not roles

| Niche | Behaviour |
|---|---|
| **Guardian** | Stays close, body-blocks, takes a hit meant for you |
| **Hunter** | Ranged chip damage, harries, finishes runners |
| **Forager** | Finds resources while you explore |
| **Light-bearer** | Carries light, extends your safe radius |
| **Listener** | Warns you — calls out danger before you see it |

### Commands — one key, no menus
Tap: send to the point you look at. Double-tap: recall. Left alone: stays useful.

> **A pet must never be a chore.** If optimal play is babysitting, the design is wrong.

### Growth
Levels with you, one visible trait per tier. **Never out-damages a player.** A long-lived
pet visibly changes — colour deepens, grows slightly, crest or scar appears.
**Death is not permanent** — downed pets revive at the next fire.

### Roster

| Pet | Origin | Niche | Personality |
|---|---|---|---|
| **Bantay** | spirit hound | Guardian | Loyal, plants itself between you and danger |
| **Sigbin** | Visayan, walks backwards | Hunter | Skittish, at the edge of the light |
| **Sarimanok** | Maranao omen bird | Light-bearer | Proud, perches, glows |
| **Dwende** | mound spirit | Forager | Greedy, buries things then digs them up |
| **Tiyanak** | Tagalog | Listener | Unsettling; cries before danger arrives |

### Pets can be interfered with — secondary
Called away · turned · **stolen** (standing beside the boss). Because a pet is part of
your character. Use stolen **once**, at the end of the human tier, on the boss whose
identity is theft.

**But:** a pet chosen *only* to counter a boss is a failed pet design. Niches are
flavour and utility; interference resistance is a *situation.*

---

# PART IV — THE PLAYER

## 11. There are no classes — there is one lantern

A new player does not pick a class. **They are handed a lantern** that does nothing but
glow. Everything they become is what they put into it.

| Class system | Lanternvale |
|---|---|
| Pick a class at level 1 | You start with a cold lantern |
| Role is assigned | Role is **discovered** by how you spend |
| Respec is a punishment | Nothing to respec — keep feeding the tree |
| Role shown in a UI panel | **Role is visible on your lantern** |

### Abilities are cooldown-gated

Every ability has a cooldown and no other cost. Interference (§7) is the price of a fight:
a slot that is disabled, stolen, locked, or corrupted. Your lantern shows which slots are
ready. Nothing is spent but time.

| Slot | Cooldown (draft, tunable) | Why |
|---|---|---|
| Strike 1 (chain) | none. Chain window 1.0 s | Fast, no waiting between hits |
| Strike 2 (special) | 3–5 s | Short enough to use in most fights |
| Move (dodge, air dodge) | 4–6 s | Mobility stays available |
| Ward (parry) | 10–12 s | A decision, not a reflex |
| Restore | 15–20 s | Healing is rare |
| Call | 20–30 s | Rare and decisive |

Longer cooldowns come from Burn Nor Blaze's preview (IDEA-008). They apply to the big slots
here only. Our combat is faster, so Strikes and Moves stay short.

---

## 12. The tree — four aspects of one lantern

Every player sees the identical tree. They differ only in which aspects they feed.

| Aspect | Theme | Gives you | Role |
|---|---|---|---|
| **Flame** | The light that burns | Damage, burn over time, area denial | **Ember** |
| **Wick** | The thing that keeps it alive | Healing, cleansing, restoring others' light | **Keeper** |
| **Glass** | The shell that holds the flame | Barriers, shields, taunting with light | **Warden** |
| **Smoke** | What the light leaves behind | Dash, misdirection, invisibility in darkness | **Moth** |

Each aspect: 3 tiers × 2 choices. Holding both choices in one tier costs more than
picking one, so a player is always specialising, even slightly.

### Roles are thresholds, not selections

| Condition | Unlocks |
|---|---|
| 60%+ in one aspect | That aspect's base role |
| 40/40 split | A **hybrid** role |
| Even spread across 3+ | **Unbound** — no passive, but every aspect's first tier is cheaper |

**An even spread is a legitimate build, not a failure.**

### Base roles

| Role | Aspect | Fantasy | Lantern looks like |
|---|---|---|---|
| **Ember** | Flame | You are the fire | Open flame, no glass — a bare burning wick |
| **Keeper** | Wick | You keep everyone alive | Tall glass, thick reservoir, shielded flame |
| **Warden** | Glass | You are the wall | Heavy caged iron lantern, double-glazed |
| **Moth** | Smoke | You are never where the light is | Smothered, barely glowing, blackened glass |

### Hybrids

| Role | Split | What it is |
|---|---|---|
| **Beacon** | Flame + Glass | Rally point. Burns and protects. |
| **Wickburner** | Wick + Smoke | Drains others to mend others. Unsettling support. |
| **Lanternless** | Glass + Smoke | Fights by taking your light away. |

*Lanternless* is the folklore warning made playable: the one walking in the dark who does
not need a light.

### The divergence from the reference — protect this

**Burn Nor Blaze gives you three fixed roles: Assault, Aegis, Support.**
**Lanternvale has no classes.**

Ember *reads as* Assault, Warden *as* Aegis, Keeper *as* Support — but that is shorthand
for conversation, never a constraint. **The moment we hard-code a role, we have become a
worse Burn Nor Blaze.** The hybrid and Unbound roles exist to protect this.

---

## 13. Interference and the lantern are one language

The boss system attacks slots. The lantern gives that attack a **physical form:**

| Family | On the lantern |
|---|---|
| **Disable** | Flame gutters out. Glass intact. Dead, visible, dim. |
| **Steal** | The whole lantern is gone — a boss is wearing your light |
| **Lock** | The lantern will not open. Flame visible inside, capped. |
| **Corrupt** | Flame burns **wrong colour** — warm fire turned sick |

A player reads an interference state from across the arena, in the dark, **without
reading UI.** That is why the lantern is the design spine.

---

## 14. Movement and camera — how combat feels

Two states. The player never thinks about which one they are in — the camera tells them.

| | **Explore** | **Combat** |
|---|---|---|
| Character facing | Turns toward travel (`turnSpeed 720`) | **Always faces the target** |
| WASD | Move relative to camera | **Strafe** around the target |
| Speed | walk 5 / sprint 8 / slow 2 | **1.0× walk (5 m/s).** Still no sprint. |
| Mobility | — | Ground dodge, jump, and one air dodge per jump (Move slot) |
| Camera distance | 5 m | 6.5 m |
| Camera shoulder | 0.5 | 0.35 |
| Auto-align | off | **off, always** |

> **The camera must never rotate by itself during combat.** Auto-align fighting a
> lock-on is the single most common cause of "the camera feels drunk."

### 14.1 Lock-on

**Tap the lock key** → nearest enemy in front, inside 18 m, with line of sight.
**Tap again** → release. **Target dies** → auto-switch to the nearest other enemy,
or release if none.

| Rule | Value | Why |
|---|---|---|
| Lock radius | 18 m | Far enough to feel generous, close enough to matter |
| Snap angle | 70° cone from facing | You must roughly *point* at it |
| Retarget | nearest, after a 0.25 s grace | Stops flicker between two enemies |
| Break on distance | 22 m | 4 m of hysteresis, so walking backward does not spam-release |
| Break on line of sight | 1.5 s lost | Lets a boss briefly duck behind a pillar without dropping the lock |

### 14.2 Framing a giant boss — the real problem

Your bosses are Colossus, Golem and Dragon. A camera tuned for a 2 m player
**cannot frame a 25 m enemy.** Standard third-person fails here and it is where most
games with big bosses get uncomfortable.

Three rules, in order:

1. **Aim point rises.** Look at the boss's **centre of mass**, not its feet.
2. **Distance grows with target height:**
   `distance = clamp(targetHeight * 0.9 + 2f, 5f, 14f)`
   — a 25 m Colossus pulls you to 14 m, a 2 m human stays at 5 m.
3. **Distance is capped at 14 m, always.** Past that the player becomes a dot and you
   have stopped playing a character and started watching a cutscene.

**The low hero angle.** When the target is more than ~3× the player's height, bias the
camera **down** and look **up** at the boss. The player sits in the lower third of the
frame, the boss fills the upper two-thirds, and the skyline behind it is silhouetted.

That is both the cinematic shot *and* the readable one — and in a near-black world it
is the only shot that works, because a giant lit from below by one lantern is a shape,
not a model.

### 14.3 The dodge rule — the single biggest feel decision

> **The camera does not follow the dodge.**

The character dashes; the camera holds. The player moves *within* the frame.

If the camera tracks a dodge roll, the screen whips, the horizon tilts, and the player
loses the attacker's position — the exact moment they need it. Holding still means your
dodge is your movement *and* your camera is stable.

Consequence: after a dodge, the character may be off-centre. That is correct and good.
Only re-centre when the player is idle or the lock retargets.

### 14.4 Attacks never move the camera

No push-in, no FOV punch, no shake on your own swings.

Camera motion is reserved for exactly four things:
**player locomotion · lock-on retarget · boss frame adjustment · deliberate shake.**

If the camera reacts to every hit, the player has no fixed reference and combat becomes
disorienting instead of kinetic. Impact lives in **animation, hitstop and sound** — not
in the camera.

### 14.5 Hitstop

Freeze the **animation**, never the camera. 40–80 ms on a heavy hit, 0 on a light one.

If the camera freezes with the animation it reads as a lag spike. If the animation
freezes while the camera keeps rendering, it reads as *impact*.

### 14.6 Shake — five rules, all restrictive

1. **Only on damage taken** and boss impacts. Never on the player's own attacks.
2. **Directional** — along the incoming hit, not random.
3. **Max 0.15 m** displacement. More than that and it is a screen tear, not weight.
4. **Never during a dodge.** The dodge is the player's escape; shake would punish it.
5. **Decays over 0.2 s,** never oscillates.

### 14.7 The lantern must stay in frame

This is the constraint no reference game has, and it changes the camera's default.

Your lantern hangs **low at the player's side.** A camera pitched hard down and directly
behind will hide it behind the cloak — and the lantern *is* the ability bar.

So:

| Rule | Why |
|---|---|
| Default pitch **20° down**, not 35° | Steeper hides it |
| Shoulder offset **0.5**, lantern on the near side | Keeps it in the lower frame |
| **The lantern must be visible in the lower third of frame, OR its state mirrored in the UI** | Never both missing |
| In combat-lock, the ability bar **mirrors** lantern state | The UI covers for the tighter framing |

**Never let the player's only survival indicator be off-screen.** If a future camera
mode breaks this, it is a bug, not a stylistic choice.

### 14.8 Input

| Action | Buffer | Notes |
|---|---|---|
| Dodge | **0.2 s** | Generous — it is a defensive action, forgive the player |
| Attack | 0.15 s | Tight enough to feel deliberate |
| Jump | 0.15 s | Works in combat too, as part of the 3D fight |
| Lock-on | none | Instant, always available |
| Dodge direction | input-relative, or away from target | Holding a direction rolls that way; no direction rolls backward |

**Dodge has invulnerability frames** — ~0.25 s starting 0.05 s after the press. It is the
core defensive tool, so it must be reliable, and it should be the *only* thing in the
game that grants i-frames.

### 14.9 What to build first

Of all of this, only two pieces are needed to feel it: **lock-on with strafe**, and
**the dodge that does not move the camera.** Everything else is polish.

---

## 15. What the player looks like

### The capsule becomes the cloak

The capsule is canon. The question is not how to hide it — it is how to dress it so the
capsule reads as intentional. A hooded, wrapped, bell-shaped silhouette is already almost
a capsule.

```
        ╱▔▔▔╲        ← hood, peaked, forward-leaning
       │ ▁▁▁ │       ← shoulders: two hard box pauldrons
       │     │        ← capsule body, wrapped cloth
      ╱       ╲
     ╱         ╲      ← flared cloak hem, uneven, ragged
    └───────────┘
         ╲╱           ← lantern hangs BELOW the hand, low and forward
```

Three silhouette rules:
1. **The hood breaks the capsule's top curve.** Without it the shape is a pill.
2. **The hem flares wider than the body.** Grounds the character.
3. **The lantern hangs low and forward.** It leads the silhouette.

### Colour

| Part | Colour |
|---|---|
| Cloak | `#2A2E38` dark slate |
| Trim | `#3D4A52` weathered teal — the single cool accent |
| Hood shadow | `#14171C` — **the face is never visible** |
| Brown | `#4A3F33` dull leather |
| **Flame** | `#FFB347` → `#FF6A1F` — **the only saturated warm colour on the character** |
| Lantern metal | `#37322B` tarnished iron |

The character is almost monochrome. Their only colour is the light they carry.

### The lighting trick — free rim light

The player is lit by **their own lantern, from below.** The underside of the hood catches
warm light; the top of the shoulders stays cold from moonlight. **One point light parented
to the lantern** is the entire lighting setup. No custom shader.

### Scale

| Measure | Value |
|---|---|
| Total height | 2.0 m (matches `CharacterController`) |
| Body capsule | 0.4 m radius |
| Lantern | 0.22 m tall, hangs 0.75 m off ground |
| Shoulder width | 0.75 m — pauldrons push past the capsule diameter |
| **Box count** | **9** — inside the 4–10 parts rule |

### Gear progression is lantern progression

There are no armour sets. Your visible growth is the lantern: Flame grows past cracked
glass · Wick adds a taller reservoir · Glass adds an iron cage · Smoke blackens it.
**In co-op you identify teammates by the silhouette of their light.**

---

## 16. Customisation — Minecraft-style, without a texture

Minecraft customises by painting a texture. **Forbidden here.** So we customise the way
low-poly rewards:

> **Minecraft: you paint a flat surface. Lanternvale: you snap boxes onto a body.**

### Six slots

| Slot | Options |
|---|---|
| **Hood** | peaked · flat · wraparound · none |
| **Face** | shadow · wooden mask · bandage wrap · lantern-visor |
| **Pauldrons** | none · left · right · paired |
| **Cloak** | short · long ragged · three-tail · none |
| **Lantern** | iron hand · caged · belt-hung · staff |
| **Accent** | one colour, approved list only |

**~6,000 combinations from two dozen flat-shaded primitives.**

### The mask is the identity

The face is never visible — so customisation goes where a face would be. A face is the
hardest thing to model in flat shading; skip it and customise *instead of* it.

| Face option | Reads as |
|---|---|
| Hidden shadow | Anonymous, haunting |
| **Wooden mask** | Carved flat planes — folk-horror object |
| **Bandage wrap** | Not a person under there |
| **Lantern-visor** | Your own light, back at your face |

Two players in identical gear with different masks read as different people instantly.

### The constraint is the feature

- Every part is one of ~8 approved flat colours
- **Accent is the only place you choose colour**
- **The flame is never recolourable.** Always `#FFB347 → #FF6A1F`

> **Personal colour lives on cloth. It never lives on light.**

Because if players could recolour flames they would delete the most important visual
rule in the game, and the darkness would stop meaning anything.

### Earned, not chosen

Biome finds (reed cloak from the marsh, ash mask from Blackfen) · boss rewards (horned
pauldron from Tikbalang, torn hood from Manananggal) · crafted masks · one rare mask per
region, find-only.

**You see someone's mask and know which boss they killed.**

---

# PART V — BUILDING IT

## 17. Current state

**Working, compiling. 16 scripts (12 gameplay + 4 UI/editor support):**

| Script | Job |
|---|---|
| `InputCompat.cs` | Dual-backend input (old, new, or both) — zero config. Ability keys added. |
| `PlayerFacing.cs` | Movement, jump, crouch, `Face Camera Yaw` toggle |
| `ThirdPersonCamera.cs` | Orbit camera, stiffness dial, collision, lock-on framing, diagnostics |
| `PlayerCombat.cs` | Lock-on + dodge (the two pieces that define combat feel, §14.9) |
| `Lantern.cs` | Lantern on the player: point light + box mesh + **interference state display (§13)** |
| `Health.cs` | Shared health + **teams** |
| `AbilitySlot.cs` | **The slot framework: `SlotState`, `AbilityKind`, the per-slot timers (§8).** |
| `PlayerAbilities.cs` | **The 8 ability slots, cooldowns, the hard-coded abilities, and the interference API (§8, §11).** |
| `BiomeDefinition.cs` | One biome as data (§20.1) — fire, light, ground, roster fields |
| `ShadeZone.cs` | Canopy shade volume (§4, §20.2) |
| `KapreTree.cs` | Kapre's tree landmark, built from boxes (§20.2) |
| `WoodlandGround.cs` | Terrain heights, ground colours, fog from `BiomeDefinition` |
| `BungisngisZone.cs` | **The Bungisngis suppression zone — the first real boss mechanic (§9.2, step 7).** |
| `TrainingDummy.cs` | **Red cube enemy for testing combat (step 4).** |
| `DiscoveryLogMenu.cs` | Discovery log UI shell (§9.5) |
| `AbilityBarUI.cs` | **The 8-slot ability bar reading `SlotState` (§8, step 6).** |
| `Editor/WoodlandSceneSetup.cs` | `Lanternvale → Setup Woodland Scene` |

**Scene:** `Assets/Scenes/Lanternvale.unity` — the active build scene. Contains Player
(facing, combat, abilities, lantern, health), Main Camera (third-person), Terrain
(woodland), KapreTree, UI (discovery log + ability bar), TrainingDummy, BungisngisZone.

### What the earlier project got wrong, and this reset fixed

The old project reached **58 scripts and never compiled once.** Every layer that caused
friction — FishNet, sync, inventory, building, 10 biomes, 7 creatures — was added before
anything worked.

**The reset rule: add one layer at a time, and verify it in Play mode before the next.**
This is what steps 4–7 follow: ability → slot framework → bar UI → suppression zone,
each verified in Play before the next.

---

## 18. Build order

| Step | What | Status |
|---|---|---|
| **0** | Capsule moves, camera follows | ✅ **done** |
| **1** | A lantern on the player: point light + box mesh + interference state display (`Assets/Movement/Lantern.cs`) | ✅ **done** |
| **2** | Night and weather: fog density and rain per biome; monsters respond to light and noise | |
| **3** | Campfire as a safe point: monsters do not enter its radius | |

### Environment build order (decided)

Each step is verified in Play mode before the next one starts.

| Step | What | Status |
|---|---|---|
| **E1** | Terrain zones: forest and meadow, with the meadow's grass colour and gentler hills | ✅ **done** |
| **E2** | Flora: procedural fir, broadleaf, and snags, placed by the seeded editor tool (seed 4217), about 300–400 trees, forest only. Hand tweaks allowed. | |
| **E3** | Campfire and path: campfire prop with amber light at the forest edge, plus the path colour | |
| **E4** | Rocks and bushes. Kapre's tree moved into the clearing. | |
| **4** | One hard-coded ability on one key, with a cooldown (`PlayerAbilities`, Strike 1/2 + Restore) | ✅ **done** |
| **5** | `AbilitySlot` struct with `SlotState` (`AbilitySlot.cs`) | ✅ **done** |
| **6** | An 8-slot ability bar UI reading `SlotState` (`AbilityBarUI.cs`) | ✅ **done** |
| **7** | **Bungisngis suppression zone** — a trigger that sets `Disabled` inside it (`BungisngisZone.cs`) | ✅ **done** |
| **8** | Pet returns after downing; pet revive at fire | (pet system not started — `PetFollower` not yet built) |
| **9** | Two hood prefabs swapped by a key (customisation proof) | |
| **9b** | `BiomeDefinition` ScriptableObject + woodland values applied to the terrain generator | ✅ **done** |
| **10** | Real ability + boss data in ScriptableObjects | |
| **11** | FishNet, second player, interference targeting one client | **last** |

**Bungisngis is the cheapest real boss** — its interference is a *region*, not a timer or
a relationship. One trigger volume, roughly 20 lines. **Step 7 is the first time the
actual game concept runs.** With steps 4–7 done, the game now has a playable combat loop:
lock on, chain Strike 1, fire the Strike 2 special, heal with Restore, and walk into the
Bungisngis footprint to watch the ability bar go quiet.

---

## 19. Technical decisions already made

| Decision | Value | Why |
|---|---|---|
| Unity | **6.6 / 6000.6.12f1** | Last of the Unity 6 family; 6.3 LTS ends Dec 2027 |
| Render pipeline | URP | Flat-shaded, low-poly, fog-heavy |
| Input | `InputCompat` compile-time switch | Works on New, Old, or Both — the old project's dead end |
| Character motion | `CharacterController`, not Rigidbody | No tipping, precise slopes |
| Camera | Custom orbit + `SphereCastNonAlloc` | No Cinemachine dependency |
| Networking | **None yet** — FishNet later | See §23 |
| Textures | **Zero** | Procedural materials only |

### Unity 6.6 deprecations

`FindFirstObjectByType` → **`FindAnyObjectByType`**.
`FindObjectsByType<T>(FindObjectsSortMode)`: keep but prefer the inactive overload.
Deprecations produce `CS0618` **warnings**, which never block compilation.

---

## 20. Art lock — non-negotiable

1. **Flat-shaded low poly.** Boxes and cones. **4–10 boxes per character.** Procedural flora (§20.2c) uses faceted meshes with two colours per object.
2. **No hand-painted textures.** Procedural only. One solid colour per material.
3. **Silhouette before detail** — nameable as a black shape at 8% ambient light.
4. **Two colours maximum** per creature: a dark body value and one accent.
5. **No smooth organic meshes.**
6. **No god-rays** (URP limitation).

This is why the lantern, the mask, and the cloak all work: they are made of boxes.

---

## 21. Biomes — many exist, one is built

**Lanternvale is free-field exploration, so the world is many biomes.** The old
"three biomes" figure was a scope mistake: it described a *level*, not a world.

The correction is not to build twelve biomes. It is to make **biome a data thing**,
build **exactly one** properly, and let the second cost almost nothing.

### 20.1 The rule

> **One biome, built completely — but built as data, so biome #2 is a config file,
> not a rewrite.**

Everything that varies between biomes lives in **one struct**. Nothing that varies
is hard-coded.

```csharp
[CreateAssetMenu(menuName = "Lanternvale/Biome")]
public class BiomeDefinition : ScriptableObject
{
    public string displayName;

    [Header("Fire — the survival differentiator")]
    [Range(0f, 1f)] public float humidity;        // 1 = will not burn, 0 = runs fast
    public float spreadSpeed;
    public bool  selfExtinguishes;

    [Header("Light — how far you can see")]
    public float hazeDensity;                      // fog thickness
    public Color ambientTint;

    [Header("Ground")]
    public Color groundColor;
    public float terrainRoughness;

    [Header("What lives here")]
    public CreatureRoster[] creatures;
    public PetDefinition[]  wildPets;
    public BossDefinition[] bosses;
}
```

**Six fields carry the entire survival identity of a biome.** Add `BiomeDefinition`
assets; add no code.

### 20.2 The first biome — Woodland

The first build must be the one that teaches the most systems with the least content.
Woodland wins because it is the **neutral** biome: it burns normally, it is neither
safe nor lethal, and it is the only biome where you can learn the lantern *without*
the environment fighting you.

| Property | Value | Why |
|---|---|---|
| **Feel** | Dense, dark, sheltered | Sightlines short — you meet danger at close range |
| **Fire** | Spreads normally (humidity 0.5) | Teaches the fire doctrine without punishing |
| **Light** | Heavy canopy shade | **Dark and close** — short sightlines. Shade changes what you see, not what you have. |
| **Ground** | Dark soil, roots, moss (fine) | Flat-shaded, procedural |
| **Landmark** | The Kapre's tree — enormous, unmistakable | Free navigation and a built-in world-building beat |
| **Enemies** | Kapre (Disable), Tikbalang (Lock) | Two interference families, both readable |
| **Pets** | Sigbin (Hunter), Dwende (Forager) | One combat, one utility |
| **Resource** | Wood, resin, forage | The basic crafting loop |

**Why Kapre first:** it never attacks. It *silences*. That means a player can be
introduced to interference by a boss that is not also trying to kill them — the
gentlest possible teaching of the game's central mechanic.

### 20.2b Woodland map layout — decided

The map is **200 m × 200 m**. Woodland fills the west two-thirds, and a meadow fills the east
third. The meadow is the one place where sightlines are long. The forest keeps its short ones.

| Zone | Area | Feel | Ground | Trees |
|---|---|---|---|---|
| **Woodland** | West, x 0–133 m | Dense, dark, short sightlines | Dark soil and moss, roots. Roughness 4 m. | About every 6–8 m, with canopy shade |
| **Clearing** | Kapre's tree, about 30 m across | Open circle | Dark soil | None inside |
| **Meadow** | East, x 133–200 m | Open, long sightlines | Flat grass colour (new `meadowColour` on `BiomeDefinition`). Roughness about 1 m. | Only a few single trees, at the edge |
| **Forest edge** | Along x ≈ 133 m | Where the trees thin out | Mixed | The campfire sits here |

- **Path:** a worn strip from the spawn at the south edge (z 0–10 m), north to the meadow edge. It uses a flat earth colour.
- **Campfire:** on the path at the forest edge, with an amber light, matching the warm light in the art reference. It is a safe point (§4) and refills nothing.
- **Kapre's tree:** in the clearing. The setup tool places it at (20, 0, 20) by default, so move it by hand.
- **Trees:** placed by a seeded editor tool, with one fixed seed, so the map is the same each time. Hand placement is allowed after the tool runs.
- **Art reference:** `reference/woodland-open-fields-lowpoly.png`. It is an AI-generated mood reference, not a spec.

### 20.2c Woodland flora — decided

- **Species:** Fir (stacked cones, 3–4 tiers, 7–8 sides), Broadleaf (box trunk, low-poly canopy, flat-shaded), Snag (dead tree, bark only). Rocks and stumps are props.
- **Density:** about 300–400 trees, fewer than the first estimate of 500–600. Draft, tunable.
- **Colours:** two per object at most. Fir canopy dark teal-green. Broadleaf canopy olive. Bark `#4A3F33`, matching Kapre's tree. Rock cool grey.
- **Generator:** a seeded editor tool, with seed **4217**. Generated flora sits under `Environment/Trees/Generated`. The tool never deletes hand placements.
- **Separate from the Idyllic Fantasy Nature pack.** The pack is not part of the spec yet. Its prefabs can replace individual generated pieces later, as a separate review decision.
- **Files (proposed):** `Assets/World/Flora/LowPolyMesh.cs`, `Assets/World/Flora/TreeSpecies.cs`, `Assets/Editor/WoodlandFloraTool.cs`.

### 20.3 The biome map — all of it, as data

Named now so the shape of the world is fixed, built in this order later.

| # | Biome | Status | Fire | Identity |
|---|---|---|---|---|
| **1** | **Woodland** | **BUILDING** | Normal | Canopy shade, the Kapre's tree, close sightlines |
| 2 | **Marsh / Blackfen** | data only | Smoulders, self-extinguishes | Water, reeds, mist. Safe to light, bad for *light* — damp kills flame |
| 3 | **Highland / ruins** | data only | Runs fast, wind-critical | Exposure, wind, the human tier's territory |
| 4 | **Rice terraces** | data only | Dry season vs wet season | Verticality, water channels as firebreaks |
| 5 | **Limestone karst** | data only | None — bare rock | Caves, no fuel, no shade. Sight is everything |
| 6 | **Volcanic slope** | data only | Cannot burn — already burnt | Ash fields, ember light, no darkness to hide in |
| 7 | **Coast / mangrove** | data only | Will not catch | Tide, salt, open sky, best starlight and worst cover |
| 8 | **Abandoned town** | data only | Buildings burn | The human tier's home. Every wall is an interference arena |

**Only #1 is built. The other seven exist as rows in this table and nothing else.**

### 20.4 How biomes connect — free-field, not a corridor

Free-field exploration means the player picks a heading and goes. So:

- **No invisible walls, no loading seams.** One continuous world.
- Biomes **blend over a wide band** (50–100 m), not a hard line. You walk *out* of the
  woodland into the marsh over a minute, watching the ground change.
- **Landmarks bridge them.** A Kapre's tree is visible from two biomes away. Ruins sit
  on the boundary. Navigation is visual, never a map.
- **Adjacency is authored, terrain is procedural.** Biome placement is hand-placed
  regions on a coarse map; the terrain inside each is generated. This is how you get
  authored landmarks with generated ground.

### 20.5 What makes free-field exploration worth doing

Exploration needs a reward that is not a checkpoint. In this game it is **three things**:

| Reward | Why it pulls |
|---|---|
| **Light** | Every biome has different darkness. A new biome is a new relationship with the dark. |
| **Fire behaviour** | You must learn each biome's fire before you can use it. Knowledge *is* progression. |
| **Landmarks and masks** | Rare customisation is find-only. You explore to change how you look. |

**No collectible clutter.** No 100 feathers. The map rewards you with understanding and
identity, not with inventory fill.

### 20.6 Anti-scope rule

> **A biome is not "built" until its fire behaviour, its light behaviour, its ground
> colour, and its one landmark are all working.** A new ground colour with the same
> fog and the same rules is not a new biome — it is a recolour.

Build woodland until it is unmistakably woodland, then stop. Test whether walking from
woodland into marsh feels like arriving somewhere. If it does, biome #2 took a config
file. If it does not, the *first* biome was not finished.

---

# PART VI — SCOPE DISCIPLINE

## 22. What this game is NOT

Explicit refusals, so they are not reconsidered later:

| Refused | Why |
|---|---|
| Anime / stylised-realistic rendering | Art lock — flat-shaded low-poly |
| Aerial jetpack combat | The night sky belongs to the Wakwak, not the player |
| Gacha / character collection | Not a service game. One character, yours. |
| Screen-filling boss spectacle | In near-black, a giant boss is a *sound and a shape* |
| Three fixed classes | Roles emerge from the tree (§12) |
| Survival meters | None. Consequences are shown, never counted (§2) |
| Per-character passive meter | A second meter, and one nobody can read in the dark (§2, IDEA-011) |
| Complete-combustion fire | Incomplete combustion only (§2) |
| Inventory / building | Cut from this reset; revisit only after combat works |
| Week-by-week history in docs | Docs are specifications, not changelogs |

---

## 23. Co-op is a later layer

**Everything is built and tested single-player.** No networking until the fight is fun
alone. A co-op action RPG whose combat is boring alone is a boring co-op game with more
players in it.

### Keep these clean

| Where | Current assumption | Why it survives |
|---|---|---|
| `PetFollower.owner` | A `Transform` per pet | ✅ Per-pet owner means N players need zero changes |
| `TrainingDummy.AcquireTarget()` | Finds *the* `PlayerFacing` | Becomes "nearest player" — one function |
| `ThirdPersonCamera.Instance` | One camera singleton | Later each camera is local-only |

**Rule: no new global singletons, and never `FindAnyObjectByType<T>()` in a per-frame
loop.** Cache in `Awake()`. Every current script already does this — that is exactly what
survives the conversion.

### Do not build yet
FishNet · lobbies · party UI · boss scaling by player count · synchronised pet state.

**Do build now:** `Interfere(PlayerFacing victim)` — signature first, always.

---

## 24. Glossary

| Term | Meaning |
|---|---|
| **Ignitus** | *Burn Nor Blaze's* word for its characters — **not used in Lanternvale** |
| **Interference** | A boss attacking a player's ability system |
| **Slot state** | `Ready / Disabled / Stolen / Locked / Corrupted` |
| **Aspect** | One of four lantern tree branches |
| **Unbound** | A role-less build from spreading evenly |
| **Incomplete combustion** | The fire doctrine — transform, never erase |
| **BiomeDefinition** | The one struct that carries a biome's fire, light, ground and roster |
| **Safe point** | A campfire or shelter that monsters will not enter. Refills nothing. |
| **Break** | A hit that cancels a breakable boss attack (§7.7) |
| **Charge** | Hold a Strike 2 or Ward ability, release to fire (§8) |

---

*End of master document. Detail beyond this lives in `LANTERN_VALE_MASTER_PROMPT.md`
(world and creature background), `GAME_IDENTITY.md` (interference depth),
`LANTERN_TREE_AND_PLAYER.md` (tree and appearance), `PILLARS.md` (doctrine rationale).
Where they disagree with this document, **this document wins.***
