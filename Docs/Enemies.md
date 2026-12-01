# Enemies: running balance list

One section per enemy with everything about it. Update an enemy's section whenever its values change, and add a line
to the change log at the bottom. The AI rules stay in `GameDesign.md` §4.

**Where the numbers live:** each `Assets/_Project/Prefabs/Enemy_*.prefab` (Inspector). HP and knockback resist are set
by the builders in `GreyboxSetup.cs` (*Build Enemies*), so **re-running a builder resets that enemy's prefab**.
Threat cost, spawn spot and max per room are in each enemy's script.

**Baseline:** the raccoon has 5 masks and slashes for 10. Every enemy hit does **1 mask** unless noted.

**Shared rules**
- **Tells:** yellow/white blink = parryable, red = not.
- **Through solids (Nov 30, trying it):** every enemy shot, bomb, glob, web and the Tongue Frog's tongue **passes
  through all solids** (platforms, ledges, walls inside the room) and only stops at the **room's outer walls** (where
  bombs burst and globs/webs leave their patches). Ranged enemies no longer need to see you once they're alerted
  (cover doesn't stop them; the Sniper Crow's aim line reaches the room wall). Switch: `EnemyProjectile.PassThroughSolids`.
  Parried shots (Mirror Shell) pass through solids too; Rubber Band bounces them off the room's outer walls.
- **Projectiles (Dec 2):** the parry **blocks any projectile** (pops it; Mirror Shell sends it back) except the Nest
  Mother's feathers and red orbs (`unblockable`). "Slashable" below means **with Arrow Cutter**: the base slash
  passes through shots.
- **Stagger / stun:** can't act, no contact damage, takes ×2 damage.
- **Knockback resist:** 0 = full push from your hits, 1 = immovable.
- **Pogo (Nov 28):** you can pogo off an enemy **once per airtime** (Springy Tail: twice); wasps count as enemies.
- **Slowed (Nov 28, Sap Claws):** half movement speed for 1.5 s, amber tint; enemies mid-jump keep their arc, attack
  windups aren't slowed.
- **Elites** (**Dec 2026: random elites off**, `Room.RandomElites`; challenge rooms still get one. Was: 5% per room, +2% per floor, never a Crawler): ×1.8 HP, +0.3 knockback resist
  (max 0.9), shinies ×2 + 2, golden aura.
- **Threat cost:** a room's budget is (the floor's enemies-per-room roll + 1 per extra cell) × 2 × pacing (0.75× → 1.25×
  along the path; challenge rooms 1.6×). Enemies are bought from it.
- **Hits to kill** lines: plain slashes at 0 / 1 / 2 / 3 / 4 / 5 Sharp Claws (10 / 13 / 15 / 18 / 20 / 23 damage).

**Canopy unlocks (Nov 29; Dec 2026: + Snail, Hedgehog):** floor 1 = Rat, Caterpillar, Crow, Termite, Puff · floor 2 = + Mantis, Beetle, Sniper Crow,
Bat Roost, Tongue Frog, Harvestman, **Shellback Snail** · floor 3 = + Spider, Brute, Nest, Flying Squirrel, **Burr Hedgehog**. (Termite and Puff moved to floor 1 on Nov 29, for now.) Rooms only use what the floor has unlocked. The **Pillbug Roller is Trunk-only** (moved out of the Canopy Nov 28).

**Trunk unlocks (Dec 2):** Trunk 1 = Termite, Beetle, Puff, Rat, **Amber Slug, Heartwood Borer**, Harvestman · Trunk 2 = + Mantis,
Spider, Pillbug, **Shellback Snail** · Trunk 3 = + Brute, Wasp Nest. Outcrops: Rat, Crow, Caterpillar, Spider, Mantis,
Sniper Crow, Flying Squirrel (these count as unlocked on every Trunk floor).

**AI v3 (Nov 30, see GameDesign §4):** enemies must see you first (or hear a shout, the fight, a later wave or the 8 s
wake-up), and never lose you once alerted. **Whole room (Nov 30):** the first one to notice you alerts every enemy in
the room (0.1–0.3 s later). **Sneak attack: off** (Nov 30; maybe back for stealth rooms). **Melee slots by weight** (Brute 2, others 1): 2 on floors 1–2, 3 on
3–4, 4 deeper; attack starts ≥ 0.35 s apart (0.2 deep); ranged attacks max 2 per second (4 deep). Walkers pick spots
(presets below) instead of chasing, keep a body width apart, and differ a little each (speed ±7%, range ±15%).

**Flyers (Nov 30):** Crow Bomber, Sniper Crow, Bat and Wasp **fly through jump-through planks** and path around solid
geometry (walls, ledges, leaf platforms) on a flyer grid (`AI/FlyGrid.cs`): straight when the way is clear, A* around it
otherwise, sliding along surfaces, and a nudge + new spot when stuck for 0.6 s. They only attack along a clear line: the
crow's drop, the bat's swoop and the wasp's dart need open air to you; the sniper crow only perches where it can fly to.

**Stair ramps (Nov 30):** walking enemies use them (pathing, standing, charges and rolls go up and down them).

**Mushroom pads bounce walking enemies too** (straight up, drifting toward you at 5), so one knocked into a mushroom
pit isn't stuck there. Thorns and sap still only affect you.

- **Jobs (Dec 2026):** every enemy has a job (a skill it tests or shuts off: must parry, anti-pogo, anti-ground/anti-melee,
  can't parry/must dodge, or support). It's on a **Job** line under each enemy's name.
- **Elites are sidelined (Dec 2026):** no random elites for now; the elite rules below are kept for later.

**Status:** ✅ fine so far · 🧪 needs testing · ⚠️ needs changes

## Canopy roster by job (Dec 2026, decided)
Direction (GameDesign "Direction (Dec 2026)"): 8–10 enemies per biome, each with a **job** that tests or shuts off one
skill; fights of 1–3 at a time. **Decided with the user (Dec 2026):** this is the **focus roster**: the Canopy's
hand-made rooms and encounter sets (build-order step 5) are designed around these 10. The other Canopy enemies **stay
in the floor pools** (nothing is removed); they just aren't what rooms are built around.

| Job | Canopy enemy | From floor | Notes |
|---|---|---|---|
| Support: intro, pogo teacher | **Caterpillar Crawler** | 1 | |
| Support: parry teacher | **Ronin Rat** | 1 | recolour it away from the raccoon (readability pass) |
| Support: air pressure | **Crow Bomber** | 1 | |
| Support: ranged area | **Spore Puff** | 1 | |
| **Can't parry / must dodge** | **Bark Beetle** | 2 | red charge, wall bait |
| **Anti-melee** | **Leaf Mantis** | 2 | guard punishes mashing; pogo breaks it |
| **Can't parry / must dodge** | **Tongue Frog** | 2 | unparryable grab |
| **Must parry** | **Shellback Snail** | 2 | moved in from the Trunk (Dec 2026): the shell only opens after a parried jab |
| **Anti-melee / anti-hug** + parry check | **Quill Brute** | 3 | |
| **Anti-pogo** | **Burr Hedgehog** | 3 | new (Dec 2026): bristles upward when you're above it |

**Also in the Canopy pools (not the focus):** Termite Soldier (1), Sniper Crow, Bat Roost, Harvestman (2), Weaver Spider,
Wasp Nest, Flying Squirrel (3). Room sets may still use them for variety. **Anti-ground** stays the Roots' and Trunk's
theme (Cave Cricket, Earthworm, Amber Slug).

**Contents:** Caterpillar Crawler · Crow Bomber · Spore Puff · Ronin Rat · Weaver Spider · Bark Beetle ·
Termite Soldier · Quill Brute · Leaf Mantis · Pillbug Roller · Wasp Nest (+ Wasp) · Sniper Crow · Bat Roost (+ Bat) ·
Tongue Frog · Flying Squirrel · Harvestman · **Burr Hedgehog (Dec 2026)** · **Roots (Nov 30): Rat King · Cave Cricket · Giant Earthworm** · **Trunk (Dec 2): Heartwood Borer · Amber Slug · Shellback Snail** ·
**Bosses: The Nest Mother · The Termite Queen · Old Brock**

---

## Caterpillar Crawler
**Canopy floor 1+; Trunk outcrops · Filler · 🧪 (wall crawling new Nov 29)**
**Job (Dec 2026):** support: intro enemy and **pogo teacher** (no skill test).

| HP | KB resist | Threat cost | Shinies | Spawns on | Movement |
|---|---|---|---|---|---|
| 20 | 0 | 1 | 1 | Platforms (≥ 3 wide) | **Crawls on any surface**: floors, walls, ceilings |

- **Behavior:** crawls at 1.6 and **follows the outline of the solid tiles**: floors, walls, ceilings, stairs, door
  blockers, around any edge (a crawlid loop). Kinematic while attached (physics can't shove it into the level); it
  turns in place at inner corners and swings around outer edges. It only moves along solid faces, so it stays inside
  any walled-in space, and it turns back at its room's edge as a safety net. A **hit knocks it loose**: it falls and
  grabs the floor where it lands (0.35 s later), then crawls toward you. On jump-through planks it only walks the top and turns at the ends.
  If it stops making progress for 1.5 s it lets go and drops.
- **Spawning (Nov 29):** grabs the nearest surface (floor, wall or ceiling, within about a tile) as it spawns, so
  a marker against a wall or under a ceiling spawns it latched there.
- **Ceiling drop (Nov 29):** on a ceiling with you below (within 1.1 to the side, up to 10 below, nothing in between,
  on screen) it stops and **blinks orange for 0.45 s**, then drops (gravity 6). Once it lands it crawls toward you as usual;
  no new drop for 3 s.
- **Attacks:** contact damage only.
- **Teaches:** pogo.
- **Hits to kill:** 2 · 2 · 2 · 2 · 1 · 1 · staggered 1 · never elite

## Crow Bomber
**Canopy floor 1+; Trunk outcrops · Ranged · ✅**
**Job (Dec 2026):** support: **air pressure** (bombs keep you moving; pogo the bombs).

| HP | KB resist | Threat cost | Shinies | Spawns on | Movement |
|---|---|---|---|---|---|
| 20 | 0.2 | 2 | 2 | Air (4 above a surface) | Flies at 5 |

- **Behavior:** hovers up to 4.5 above you, at a spot with a **clear drop** to you (Nov 30: tries heights 4.5 → 2 and up to
  2.25 to either side; only drops when nothing is in between). You under a platform: it waits beside it.
- **Acorn bomb:** red blink 0.45 s, drops a bomb every 1.8 s. It explodes on ground or contact (radius 1.3).
  Unparryable, but you can pogo off it, which pops it harmlessly.
- **Teaches:** dash.
- **Hits to kill:** 2 · 2 · 2 · 2 · 1 · 1 · staggered 1 · elite 36 HP: 4 hits

## Spore Puff
**Canopy floor 2+; Trunk inside · Ranged · ✅**
**Job (Dec 2026):** support: **ranged area control** (positioning).

| HP | KB resist | Threat cost | Shinies | Spawns on | Movement |
|---|---|---|---|---|---|
| 30 | 1 (immovable) | 2 | 3 | Platforms | Rooted |

- **Spores:** when it sees you (range 11), it swells (red, 0.6 s) and fires 3 slow, gently homing spores every 3 s
  (50° spread). Unparryable; one slash pops a spore.
- **Teaches:** area control and positioning.
- **Hits to kill:** 3 · 3 · 2 · 2 · 2 · 2 · staggered 2 · elite 54 HP: 6 hits

## Ronin Rat
**Canopy floor 1+; Trunk inside and outcrops · Melee · ✅**
**Job (Dec 2026):** **parry teacher** (fair, parryable duelist; a parry isn't required to beat it).

| HP | KB resist | Threat cost | Shinies | Spawns on | Movement |
|---|---|---|---|---|---|
| 40 | 0.15 | 2 | 3 | Anywhere (leans toward platforms) | Drops; jumps 4 up, 6 gaps |

- **Behavior:** patrols at 2, chases at 4.5 (detect range 9). **Duelist (Nov 30):** without a free melee slot it holds
  3.2–5 away on your level, on your side with fewer enemies, and feints (a quick step in, every 1.5–3 s). It closes in
  with a free slot or when you're open (slash/parry recovery, Focus, just landed: at ×1.25 speed), and never lines up
  behind another enemy on the same side. If you're on a ledge it can't reach, it waits at the best spot it can.
- **Slash:** at range 2.4: yellow tell 0.45 s → lunge at 11 for 0.2 s → recovers 0.4 s (Dec 2026: was 0.6). **Parryable** → 1.2 s stagger.
- **Attack cooldown (Dec 2026):** 0.9 s after a slash or thrust recovers before it may start another (it holds its
  spot and feints meanwhile; a backstep in that time doesn't thrust). About 2 s from one slash to the next.
  Needs a melee slot.
- **Backstep + thrust (Dec 2026, Ronin Rat only; `backsteps` off on its clones):** it hops back out of reach (9 back,
  5 up; cooldown 2 s; only with floor and no wall behind it), then, if you're on its level within 6.5 and a melee slot
  is free, dashes in with a **thrust**: yellow tell 0.4 s → lunge at 17 for 0.22 s (≈3.7 reach) → recovers 0.55 s.
  **Parryable** like the slash. When it hops:
  - **after you hit it** (50%; from chasing or recovering, never while staggered, so parry punishes are safe);
  - **when you walk into its reach** (30%, rolled once per approach), instead of slashing;
  - **after its own slash** (35%), at the end of the recovery.
- **Teaches:** reading telegraphs, dodge or parry.
- **Hits to kill:** 4 · 4 · 3 · 3 · 2 · 2 · staggered 2 · elite 72 HP: 8 hits
- **Balance note:** misses the 1st-upgrade breakpoint (13 × 3 = 39). **36 HP** would make 1 Sharp Claws drop it to 3 hits.

## Weaver Spider
**Canopy floor 3; Trunk inside and outcrops · Ranged · 🧪 new**
**Job (Dec 2026):** **dash test** (dash out of the web) + parry the pounce.

| HP | KB resist | Threat cost | Shinies | Spawns on | Movement |
|---|---|---|---|---|---|
| 45 | 0.25 | 3 | 4 | Anywhere (≥ 3.5 wide) | Drops; jumps 5 up, 7 gaps (most agile walker) |

- **Size:** as tall as the raccoon, twice as long (hitbox 2.6 × 1.3).
- **Behavior:** keeps 4–8 away, moves at 4 (detect range 11). **Nov 30:** picks high ground ~3 above you with a clear
  line for its webs (webs use the ranged budget).
- **Web shot:** red tell 0.4 s (abdomen up), every 2.4 s. Speed 8.5 with a slight drop; slashable.
  - Doesn't hurt. **Webs you for 1.6 s:** 50% run speed, 70% jump speed. **Dashing breaks free.**
  - A miss that lands on a floor leaves a **web patch:** 2.4 wide, 6 s, slows like sap, one slash clears it, max 4.
- **Pounce:** at 2.5–7.5 range and within 4 height.
  - Rising chance +12% per 0.4 s roll, 2.5 s cooldown. **Always pounces on a webbed player.**
  - Yellow tell 0.4 s (crouch), then leaps (apex 1.3 above, aims 0.2 s ahead of you, max speed 14).
  - **Parryable** → flipped on its back 1.6 s. A miss leaves it open 0.55 s. Mid-air hits don't stop it.
  - Needs a melee slot (web shots don't).
- **Teaches:** dashing out of trouble, parrying a fast leap, slashing projectiles.
- **Hits to kill:** 5 · 4 · 3 · 3 · 3 · 2 · staggered 3 · elite 81 HP: 9 hits
- **Balance question:** is the guaranteed pounce on a webbed player too punishing before you learn to dash out?

## Bark Beetle
**Canopy floor 2+; Trunk inside · Melee · ✅**
**Job (Dec 2026):** **can't parry / must dodge** (red charge; bait it into walls).

| HP | KB resist | Threat cost | Shinies | Spawns on | Movement |
|---|---|---|---|---|---|
| 50 | 0.7 | 3 | 4 | Floor (lane ≥ 8) | Drops; hops 2.5 up, 4.5 gaps |

- **Behavior:** patrols at 1.2. Charges when it sees you on its level (within 1.5 height, range 10). **Nov 30:** once
  alerted it lines up a charge lane on your level (4–8 away) instead of pacing.
- **Charge:** **red** tell 0.6 s (rears back) → charges at 13 for up to 1.4 s, knockback 14. **Unparryable**, can't be
  knocked back. Needs a melee slot.
- **Wall hit:** stunned 1.3 s. Otherwise it recovers 0.8 s.
- **Teaches:** baiting into walls, jumping or pogoing over threats.
- **Hits to kill:** 5 · 4 · 4 · 3 · 3 · 3 · staggered 3 · elite 90 HP: 9 hits

## Termite Soldier
**Canopy floor 3; Trunk inside · Ranged · ✅**
**Job (Dec 2026):** ranged pressure (level shots) + a parryable charge.

| HP | KB resist | Threat cost | Shinies | Spawns on | Movement |
|---|---|---|---|---|---|
| 60 | 0.6 | 3 | 5 | Anywhere | Drops; hops 2.5 up, 4.5 gaps (low cover and gaps) |

- **Behavior:** keeps 4–8 away, moves at 3 (detect range 11). **Nov 30:** picks a firing spot on your level with a clear
  shot, spaced from other enemies; bolts use the ranged budget.
- **Bolt:** red tell 0.3 s, every 1.1 s (Dec 2026: was 1.5). Level shots only (when you're within 2 of its height), speed 9, knockback 7.
  Unparryable; slashable.
- **Charge** (so it can't camp under a platform): at 2.5–12 range, within 1.4 height.
  - Rising chance +6% per 0.5 s roll, 2 s cooldown (Dec 2026: was 3).
  - Yellow tell 0.45 s (head down) → rams 9 units at 12. **Parryable** → 1.2 s stagger. Wall → 0.8 s stun.
  - Needs a melee slot.
- **Teaches:** using cover and height, closing the gap, parrying the charge.
- **Hits to kill:** 6 · 5 · 4 · 4 · 3 · 3 · staggered 3 · elite 108 HP: 11 hits

## Quill Brute
**Canopy floor 3; Trunk inside · Melee (tank) · 🧪 new**
**Job (Dec 2026):** **anti-melee** (anti-hug quills, also when you stand on its back) + parry its charge.

| HP | KB resist | Threat cost | Shinies | Spawns on | Movement |
|---|---|---|---|---|---|
| 160 | 0.9 | 5 (max 1 per room) | 7 | Floor (lane ≥ 7, with headroom) | Drops; heavy hop 2 up, 4 gaps (not over 3-tall stumps) |

- **Size:** twice the raccoon's height (hitbox 2.6 × 2.4, art about 3 tall).
- **Behavior:** plods at 1.8 (detect range 13), to the far end of a flat run on your level (Nov 30). A stampede takes
  **2 melee slots**. **Super armor** while scraping, charging or bristling.
- **Stampede:** at 3–14 range, within 1.8 height. Needs a melee slot.
  1. Yellow paw-scrape tell 0.75 s.
  2. Charges 13 units at 11, knockback 16.
  3. Skids 0.45 s past you, **turns and charges again** (0.35 s tell). 2 charges per rush.
  4. **Pants 1.4 s:** the punish window. 2.2 s before the next rush.
  - **Parryable** → 2 s stun. **Ramming a wall or a low ledge** → 1.6 s stun.
- **Bristle (anti-hug):** after 0.7 s within 2.6 units of it (or on its back): red tell 0.5 s → 7 quills in a fan over
  its back (speed 10, short arcs). Unparryable; slashable. 3 s cooldown. Waits while it's skidding, panting or stunned.
- **Teaches:** parrying a big attack, baiting into walls, not face-tanking.
- **Hits to kill:** 16 · 13 · 11 · 9 · 8 · 7 · staggered 8 · elite 288 HP: 29 hits
- **Balance question:** is 160 HP too much? It's meant to be cracked with parries and wall stuns.

## Leaf Mantis
**Canopy floor 2+; Trunk inside and outcrops · Melee (duelist) · 🧪 new**
**Job (Dec 2026):** **anti-melee** (its guard punishes mashing; pogo or patience is the answer).

| HP | KB resist | Threat cost | Shinies | Spawns on | Movement |
|---|---|---|---|---|---|
| 50 | 0.2 | 3 | 4 | Anywhere (≥ 2.5 wide) | Drops; jumps 3.5 up, 5.5 gaps |

- **Size:** as tall as the raccoon, thin (hitbox 0.9 × 1.5).
- **Hidden:** stands still like a leaf until you're within 5 (and in sight), then a 0.3 s notice beat.
- **Behavior:** stalks at 2.4. **Nov 30:** without a free slot it waits on a perch ~3 above you and drops in when it gets
  one (or you're open); hidden, it doesn't shout and alerts don't reveal it. Within 2.8 (and 1.5 height) it makes one choice every 0.35 s: **guard** (75% if you've
  been swinging nearby, 35% otherwise; 2 s cooldown) or **lunge** (needs a melee slot).
- **Guard:** steady **green** glow, 1.2 s.
  - A **slash** is blocked and it **counters** instantly (1 mask, knockback 13, reach 2.6, unparryable).
  - A **down-slash (pogo) on it** shatters the guard: 1.4 s stun, ×2 damage (you still bounce).
  - Item effects (Claw Wave, lightning, burn, smoke…) still hurt it while guarding.
  - Wait it out: it's left **open 0.8 s** (can't act).
- **Lunge:** yellow tell 0.32 s, then a **double slash** (0.12 s each, 0.14 s apart), lunging at 9. **Parryable** →
  1.2 s stagger, ×2 damage. Recovers 0.5 s.
- **Teaches:** reading an enemy instead of mashing; parry timing; pogo as an answer.
- **Hits to kill:** 5 · 4 · 4 · 3 · 3 · 3 · staggered 3 · elite 90 HP: 9 hits

## Pillbug Roller
**Trunk inside only (out of the Canopy Nov 28) · Melee · 🧪 new**
**Job (Dec 2026):** **anti-melee** from the front (armor); flank or pogo it.

| HP | KB resist | Threat cost | Shinies | Spawns on | Movement |
|---|---|---|---|---|---|
| 45 | 0.5 (none while rolling) | 2 | 3 | Anywhere (≥ 4 wide) | Drops; jumps 2.5 up, 4.5 gaps |

- **Size:** low and long (hitbox 1.4 × 0.8).
- **Armored front:** slashes from the side it faces **clang off** (no damage, you're pushed back 9). It turns to keep
  the armor toward you. Hit it **from behind** or **down-slash its back**. Item effects ignore the armor.
- **Roll:** sees you on its level (within 1.5 height, more than 2 away), takes a melee slot: **red** curl tell
  0.45 s, then rolls at 10, **bouncing off walls** (up to 3 bounces, 3 s max), rolling off ledges. Rolling it's
  armored all round, except **down-slashes: pogo off it** (and it takes the hit). Contact knockback 12.
- **Dizzy:** after a roll, 1.4 s: no armor, ×2 damage. Then a 1.5 s cooldown before the next roll.
- **Teaches:** positioning (get behind it), pogo, waiting for the punish window.
- **Hits to kill:** 5 · 4 · 3 · 3 · 3 · 2 · staggered 3 · elite 81 HP: 9 hits

## Wasp Nest (+ Wasp)
**Canopy floor 3; Trunk inside · Ranged (spawner) · 🧪 new**
**Job (Dec 2026):** support: crowd + priorities.

| | HP | KB resist | Threat cost | Shinies | Spawns on | Movement |
|---|---|---|---|---|---|---|
| **Nest** | 40 | 1 (hangs still) | 3 (max 1 per room) | 4 | Its room marker (snaps up to the ceiling above, ≤12), or a random air spot with a ceiling **≤3** above it, so it's always within slashing reach | None |
| **Wasp** | 8 | 0 | — (never in spawn lists) | 0 | Released by the nest | Flies at 4.5 |

- **Nest:** wakes when you're within 13. Every 3 s it **buzzes (red, 0.5 s)** and releases a wasp, up to **3 alive** (was 4, Nov 30).
  It paces darts: **one wasp darts at a time** (0.7 s apart). Killing it stops the swarm and makes the wasps
  **frenzied** (×1.4 flying and orbit speed, darts 15% faster, more often).
- **Wasp:** circles you loosely (radius about 3.5, above you). When in sight and within 7 and the nest allows it:
  **freezes (red, 0.4 s)**, then **darts** in a straight line at 13 for 0.45 s (unparryable; contact damage). Recovers
  0.5 s. Without a nest it darts every 1.6 s (0.8 s frenzied). One slash kills it; pogo off it for free height.
- **Room:** wasps join the fight, so the room clears only when every wasp is dead too. They cost no budget and drop no
  shinies (a nest can't be farmed).
- **Teaches:** priorities (nest or swarm first?); area-damage builds (Shockwave, Static Whiskers, Ember Claws, Smoke
  Trail, Claw Wave) shine here.
- **Hits to kill:** nest 4 · 4 · 3 · 3 · 2 · 2 · staggered 2 · elite 72 HP: 8 hits. Wasp: always 1.

---

## Sniper Crow
**Canopy floor 2+; Trunk outcrops · Ranged · 🧪 (new Nov 29)**
**Job (Dec 2026):** **must dodge** (step off a locked line).

| HP | KB resist | Threat cost | Shinies | Spawns on | Movement |
|---|---|---|---|---|---|
| 25 | 0.2 | 3 (max 1 per room) | 3 | Air | Flies at 6 to a perch |

- **Behavior:** flies to a perch (a surface top 5–13 from you, higher than you, that can see you) and lands.
- **Shot:** a thin **red aim line** from its beak follows you for **1.0 s** (turning at 65°/s, slower than you), then
  **locks** (stops, flashes white, a click) for **0.35 s** and fires a very fast bolt (32/s, **2 masks**) along it.
  After 2 shots, or if it loses sight of you, it moves to a new perch.
- **Counterplay:** hit it while it aims: the shot is cancelled and it leaves its perch. Cover: loses sight for 0.5 s
  and it gives up; it never fires into a wall. Mirror Shell sends the bolt back. Only one sniper aims at a time.
- **Teaches:** reading a locked shot, stepping off a line.

## Bat Roost (+ Bat)
**Canopy floor 2+; Trunk inside · Filler · 🧪 (new Nov 29)**
**Job (Dec 2026):** support: crowd.

| | HP | KB resist | Threat cost | Shinies | Spawns on |
|---|---|---|---|---|---|
| Roost | 15 | 1 | 3 (max 2 per room) | 0 | Under a ceiling (hangs) |
| Bat | 6 | 0 | — (made by the roost) | 1 | — |

- **Roost:** a sleeping cluster of 3 bats, harmless (no contact damage). Wakes when you're within 5.5 with a clear
  line (or when hit): squeak, eyes open, 0.35 s later it **bursts into 4 bats**.
- **Bat:** flutters erratically around and above you (5.5/s); every 1.6–3 s it squeaks, **pauses 0.25 s (red)** and
  **swoops** straight at you (11/s, contact damage). One slash kills; pogo off it.
- **Teaches:** crowd control (Tail Whip, Whirlwind Guard, Shockwave shine here).

## Tongue Frog
**Canopy floor 2+; Trunk inside · Ranged (grabber) · 🧪 (new Nov 29)**
**Job (Dec 2026):** **can't parry / must dodge** (an unparryable grab; stay out of line).

| HP | KB resist | Threat cost | Shinies | Spawns on | Movement |
|---|---|---|---|---|---|
| 40 | 0.4 | 3 | 3 | Any surface ≥ 2.5 wide (planks too) | Hops (3.5 across, 7 up) every 1.3 s to stay 3–6 away |

- **Lash:** when you're within 6.5 to the side and 2.2 up/down, its throat swells and **blinks red (0.6 s,
  unparryable)**, then the tongue shoots out in a straight line (26/s, up to 6.5). Caught: it **reels you in** and
  **bites (1 mask)**. Cooldown 1.8 s.
- **Counterplay:** step out of line, jump over it, or be invulnerable (Shadow Dash). While you're being reeled in,
  **hit the frog and it lets go**.
- **Idea, not built:** slashing the tongue mid-lash cuts it short.
- **Teaches:** reading reach, staying out of a line.

## Flying Squirrel
**Canopy floor 3+; Trunk outcrops · Melee · 🧪 (new Nov 29)**
**Job (Dec 2026):** **parry from above**.

| HP | KB resist | Threat cost | Shinies | Spawns on | Movement |
|---|---|---|---|---|---|
| 35 | 0.2 | 3 | 4 | Floor | Runs 5, climbs walls 6 |

- **Behavior:** runs to the nearest wall at least 2 tall, scampers up to about **4 above you**, clings 0.7–1.3 s
  watching you, then **flashes yellow (0.45 s, parryable)** and **glides down at you** in a straight swoop (13/s,
  always downward, 1 mask). Lands, shakes off for 0.7 s, and heads for a wall again. No wall nearby: it chases on foot.
- **Through walls (Dec 2026):** the glide ignores walls, floors and ramps until it has flown past where you were, then
  stops at the next surface (never leaves its room; if it ends inside a wall it backs out along its path). It no longer
  needs to see you to launch (alerted and within 14 is enough). The **whole glide blinks yellow** and is parryable, not
  just the wind-up.
- **Counterplay:** parry the swoop (1.2 s stun, ×2 damage); a hit knocks it off its wall.
- **Teaches:** parrying an attack from above.

## Heartwood Borer
**Trunk inside (from Trunk 1) · Melee · max 2 per room · 🧪 new (Dec 2)**
**Job (Dec 2026):** parry (spear lunges) + watch the floor.

| HP | KB resist | Threat cost | Shinies | Spawns on | Movement |
|---|---|---|---|---|---|
| 30 | 0.3 (none mid-lunge) | 2 | 3 | Floor (starts inside the wood) | Tunnels to you (7/s); walks 2.6 |

- **Size:** a grub with a spear mandible (hitbox 1.1 × 0.8).
- **Tunnel:** starts hidden under its spawn point; once it notices you it bores toward you, **unseen and untouchable**.
  A trail of dust shows where it is (only where it's in or next to the wood).
- **Pop out:** picks a floor about 3.2 from you (its own side first, then the other; needs room to stand, inside the
  room), shows a **red crack** for 0.6 s, then pops out with a hop. Popping out doesn't hurt.
- **Spear lunge:** in reach (3 across, 1.5 up/down), takes a melee slot: **yellow** tell 0.5 s, then lunges at 9 for
  0.18 s with a long thin spear (1.9 long). **Parryable.** 1 mask, knockback 11. Recovers 0.5 s between lunges.
- **Burrow:** after **2 lunges** (or 3.5 s without getting one off, or you get far away) it digs back in (0.45 s, you
  can hit it while it digs), then tunnels to a new spot near you.
- **Parry:** stunned 1.2 s, ×2 damage. A stagger only works while it's out.
- **Teaches:** watch the floor, parry timing.
- **Hits to kill:** 3 · 3 · 2 · 2 · 2 · 2 · staggered 2 · elite 54 HP: 6 hits

## Amber Slug
**Trunk inside (from Trunk 1) · Ranged · 🧪 new (Dec 2)**
**Job (Dec 2026):** **anti-ground** (sap puddles; fight it from above).

| HP | KB resist | Threat cost | Shinies | Spawns on | Movement |
|---|---|---|---|---|---|
| 60 | 0.6 | 2 | 4 | Floor (≥ 4 wide) | Crawls 1.2, stays on its floor |

- **Size:** long and low (hitbox 1.6 × 0.9).
- **Sap trail:** a sap patch (1.3 wide, lasts 4 s) every 0.9 it crawls. Sap slows your run and weakens your jump.
- **Crawl:** once it's seen you, crawls toward you but stops 3 away (it's a spitter).
- **Sap globs:** every 3.5 s (±15%; the first after 1.2–2.4 s) when it can see you within 12: **orange** rear-up tell
  0.55 s, then lobs **2 globs** in arcs, one at you and one 2.2 past you. A glob is 1 mask (knockback 7), can be
  slashed apart, and leaves a **sap puddle** 3 wide for 5 s where it lands.
- **Its back is a fine pogo target:** fight it from above.
- **Teaches:** stay off the floor, keep moving.
- **Hits to kill:** 6 · 5 · 4 · 4 · 3 · 3 · elite 108 HP: 11 hits

## Shellback Snail
**Canopy floor 2+ (Dec 2026, must parry); Trunk inside (from Trunk 2) · Melee · 🧪 new (Dec 2)**
**Job (Dec 2026):** **must parry** (the shell blocks; only a parried jab opens it). The clearest must-parry enemy so far.

| HP | KB resist | Threat cost | Shinies | Spawns on | Movement |
|---|---|---|---|---|---|
| 55 | 0.7 | 2 | 4 | Anywhere (≥ 4 wide) | Crawls 1.0, patrols its own surface |

- **Size:** a big shell on a foot (hitbox 1.4 × 1.0).
- **The shell:** slashes from **behind** or **above**, and every down-slash, **clank off** (no damage, you're pushed back
  7; a pogo just bounces). Pogoing the shell **always** bounces you, like an orb (it doesn't use up your enemy pogos),
  so shells are stepping stones. **Its face is the weak spot.** Item effects aren't blocked.
- **Turning:** turns around every 3–5 s (a 0.3 s tuck), and turns to face you 0.6 s after you get behind it (on its
  level, within 7).
- **Slime trail:** a patch (1.2 wide, 4 s) every 0.9 it crawls; slows you like sap.
- **Head jab:** you're in front within 2.5 (1.4 up/down), takes a melee slot: **yellow** tell 0.45 s, then a jab
  (0.15 s). **Parryable.** 1 mask, knockback 10. 0.8 s cooldown. It stops crawling when you're right in its face.
- **Parry:** stunned 1.5 s, **the shell stops blocking** and it takes ×2 from any side.
- **Teaches:** fight the face, parry to open it up.
- **Hits to kill (face):** 6 · 5 · 4 · 4 · 3 · 3 · staggered 3 · elite 99 HP: 10 hits

## Harvestman
**Canopy floor 2+; Trunk inside · Filler (pressure) · 🧪 (new Nov 30)** · `EnemyHarvestman`
**Job (Dec 2026):** support: pressure (keeps you moving; nowhere to park).

| HP | KB resist | Threat cost | Shinies | Spawns on | Movement |
|---|---|---|---|---|---|
| 20 | 0 | 1 | 1 | Air | Crawls at 2.3 **through every solid** (the room's outer walls hold it in) |

- **Behavior:** a long-legged spider on the back wall. Once alerted it just **follows you**, slowly and steadily, aiming
  at you with a small wobble. It crawls through platforms, ledges and walls, so there's no safe spot to park in.
- **Attack:** contact only (1 mask). Knocked back freely (drag on both axes).
- **Hits to kill:** 2 · 2 · 2 · 2 (10 · 12 · 14 · 16). Pogo off it.
- **Teaches:** keep moving; deal with it early or it piles on during other fights.

## Burr Hedgehog
**Canopy floor 3+ · Melee · 🧪 new (Dec 2026)** · `EnemyBurrHedgehog`
**Job (Dec 2026):** **anti-pogo** (bristles upward when you're above it; fight it on its level).

| HP | KB resist | Threat cost | Shinies | Spawns on | Movement |
|---|---|---|---|---|---|
| 30 | 0.2 | 2 | 3 | Anywhere (≥ 3 wide) | Walks 1.2 / chases 2.6; hops 2.5 up, 4 gaps |

- **Size:** small (hitbox 1.1 × 0.8), below the raccoon's knee-to-shoulder.
- **Bristle (anti-pogo):** you're above it (within 1.2 to either side of its body, 0.3–5 above its back): **red** tell
  0.25 s (spines half up), then the spines stand straight up for **1.0 s**: an unparryable hitbox 1.8 tall over its back
  (1 mask, knockback 12). While they're up, **down-slashes clank off** (you still bounce, into the spines). Then it
  **lies flat 0.5 s** (the punish window) and can bristle again 0.4 s later.
- **Headbutt:** on its level within 2.2: **yellow** tell 0.4 s, then a short dash (8 for 0.18 s), 1 mask, knockback 10.
  **Parryable** → stunned 1.2 s, ×2 damage. 1.2 s cooldown. Takes an attack slot.
- **Counterplay:** side slashes always land; bait the bristle from above, drop beside it and hit it while it's flat.
- **Teaches:** not every enemy is a pogo target.
- **Hits to kill:** 3 · 3 · 2 · 2 · 2 · 2 · staggered 2 · elite 54 HP: 6 hits

---

## Roots enemies (Nov 30)
**Roots unlocks:** Roots 1 = Cave Cricket, Giant Earthworm, Ronin Rat, Caterpillar, Bat Roost, Harvestman · Roots 2 =
+ Rat King, Weaver Spider, Termite, Pillbug · Roots 3 = + Quill Brute, Shellback Snail, Tongue Frog. 🧪 all new.

### Rat King
**Job (Dec 2026):** burst check (kill it in one go before it splits) + crowd.
| HP | KB resist | Threat cost | Shinies | Spawns on | Movement |
|---|---|---|---|---|---|
| 72 | 0.6 | 2 | 0 (its rats drop them) | Anywhere | A big Ronin Rat (1.6×): chases at 2.8, low hops |
- Three rats with knotted tails as one slow brute: the Ronin Rat's moves, slower (0.6 s parryable windup, lunge 7).
- **Splits at half health:** a burst, then **3 King Rats** (14 HP, 0.75×, fast: chase 6, 0.35 s windup, 2 shinies each)
  scatter out and surround you. Burst it down in one go, or have area damage ready.
- Placeholder art: the Ronin Rat's, scaled and tinted.

### Cave Cricket
**Job (Dec 2026):** **anti-ground** (landing stomp: be in the air) and a pogo target.
| HP | KB resist | Threat cost | Shinies | Spawns on | Movement |
|---|---|---|---|---|---|
| 36 | 0.3 | 2 | 3 | Floor | Leaps at you (arc peaks 4 above the higher end) |
- **Crouch (red blink 0.55 s):** a red shadow marks where it'll land (where you stood), then it leaps.
- **Stomp:** landing hits the floor out to **2.6** either side (1 mask, knockback 11, unparryable): be in the air or away.
- **Dazed 0.9 s (blue)** after landing, no contact damage: the opening. Mid-air it's a great pogo target. 1.1 s between leaps.

### Giant Earthworm
**Job (Dec 2026):** **anti-ground / must dodge** (breaches under you).
| HP | KB resist | Threat cost | Shinies | Spawns on | Movement |
|---|---|---|---|---|---|
| 50 | 1 | 3 | 4 | Floor (≥ 6 wide) | Under the floor; breaches 7 along in an arc 4.5 high |
- **Ripple (0.9 s):** dirt puffs where you're standing, then it **surges up there** and arcs 7 toward the roomier side
  (1.3 s), its **5 body segments** trailing behind, and dives back in. Underground 1.4 s, invulnerable.
- **Every part hurts on touch** (1 mask, unparryable). While it's out you can hit and pogo any segment; **the head takes
  ×2**.

---

## Boss 1: The Nest Mother
**Canopy boss floor (after floor 3) · Boss · 🧪 (new Nov 30)** · `EnemyNestMother`, built by *Build Boss 1 (Nest Mother)*

| HP | KB resist | Shinies | Arena | Reward |
|---|---|---|---|---|
| 400 (40 base slashes) | 1 (immovable) | 25 | `Mock_BossNest`, a plain 2×2 (no platforms yet) | Legendary totem (choose 1 of 2) + press-Up exit |

The egg-thief bird from the intro. She drops into the arena (name card, 1.6 s, invulnerable), then rotates three moves,
never the same one twice, walking to about 6.5 from you between them (0.6–0.9 s).
- **Feather Spray (orange blink 0.55 s):** hops back to about 11 from you, then **3 feather walls** 1.05 s apart, flying
  across the room at 11/s. Each wall hangs still and blinks for 0.45 s first. Walls alternate **low** (floor to just over
  your head: jump it) and **high** (from just above your head to 7.5 up: stay on the ground). Unparryable, can't be
  slashed. Then she **pants 1.1 s** (blue tint: an opening).
- **Pounce (red blink 0.7 s):** leaps at where you were (apex 6), with a growing shadow where she'll land. Landing
  **shockwave hits the floor out to 4.5 either side** (1 mask, knockback 13, unparryable): be in the air or far away.
  Then her **beak sticks in the floor 1.25 s**: no contact damage, the big opening.
- **Tracking Bombs (yellow blink 0.5 s, screech):** **3 yellow** slow homing orbs, 0.4 s apart, in both phases (Dec 1).
  **Parry one** (white rim) and it flies back at her for **3× your slash** and **staggers her 1.4 s** (×1.5 damage), and
  **the other orbs break** (any not fired yet are cancelled). Orbs last 6.5 s. In phase 1 she waits (up to 4 s) for her
  orbs to clear before the next move. *Red orbs* (can't be parried; pogo off or jump off them) are built but off for
  now: the prefab's *Red Orbs* (phase 1, phase 2) and *Orb Count* set the mix.
- **Dash Slash (Dec 1, white glint + yellow-white blink 0.38 s, parryable):** a glint at her eye (always the same look
  and sound), then she slashes across the screen at 30/s, through you and 8 past (1 mask, knockback 15). Short tell on
  purpose: it catches you the first time, then you learn the glint. She passes through your body while dashing (no
  shove, no contact damage), so only the slash hits. **Parry it: she reels 1.8 s** (×1.5 damage). Missed: she skids
  0.6 s (opening). Picked more when you're far (> 6).
- **Phase 2 (below 200 HP):** rages (1.3 s, invulnerable, red screech). Everything is 25% faster (tells, gaps, openings);
  **4 feather walls** with an **aimed 5-feather fan** as the third (step or dash into a gap); **two pounces** in a row
  (0.4 s tell for the second); **dashes back** after a dash (0.3 s glint); she doesn't wait for her orbs.
- **Contact:** 1 mask, knockback 12 (off while stuck, in the intro and raging).
- **Stagger:** her reflected orbs and a parried dash always stagger her. Item staggers are capped at 2 s with a 3 s cooldown.
- **Testing:** set RunManager's *Start Floor* to 3 (the boss floor) to jump straight to her.

## Boss 2: The Termite Queen
**Trunk boss floor (after Trunk 3) · Boss · 🧪 (new Nov 30)** · `EnemyTermiteQueen`, built by *Build Boss 2 (Termite Queen)*

| HP | KB resist | Shinies | Arena | Reward |
|---|---|---|---|---|
| 450 (45 base slashes; pogos ×2) | 1 (rooted) | 30 | `Mock_QueenChamber`, a plain 2×2 | Legendary totem (choose 1 of 2) + press-Up exit |

A huge rooted queen in the middle of the chamber (name card, 1.8 s, invulnerable). She never moves and rotates four
moves, never the same one twice, 1.1 s apart:
- **Call the Colony (orange blink 0.8 s, rings at both tunnels):** the dark tunnels low in each side wall send a column
  of **3 workers each** (0.55 s apart) crawling toward her. A worker that reaches her rejoins her (burrows in).
- **Brood Burst (yellow blink 0.7 s):** **4 workers** hatch beside her, alternating sides, and march out to the walls,
  where they burrow away.
- **Acid Spit (orange blink 0.55 s):** lobs **3 acid globs** spread over 5 units around you; each leaves a slowing
  puddle (sap globs, green).
- **Royal Pulse (red blink 0.85 s, a red disc shows its reach):** a shockwave all around her out to **4.5** (1 mask,
  knockback 14, unparryable, in the air too). Then she **rests 1.3 s** (blue: the opening). If you've stayed within 5
  of her for 1.5 s, she picks the pulse next.
- **Pogo her:** every **down-slash on her deals ×2.**
- **Phase 2 (below 225 HP):** rages (1.3 s, invulnerable). Everything 25% faster; columns of 4, broods of 6, 5 globs,
  workers march 15% faster, and the pulse comes **twice** (the second with a shorter tell).
- **Workers alive:** at most 8 (12 in phase 2); she skips the spawning moves when the room is full.
- **Contact:** 1 mask, knockback 12. **Stagger:** item staggers capped at 1.5 s.
- **Testing:** set RunManager's *Start Floor* to Floor_Boss2's index (7) to jump straight to her.

**Termite Worker** (her minion, never in spawn lists): 10 HP (one slash), 0.8 × 0.5, marches at 3.2 along the floor
to its spot and ignores you; contact damage 1 mask; pogo off it. No shinies, no budget. Scatters when the Queen dies.

## Boss 3: Old Brock, the badger sensei
**Roots boss floor (after Roots 3, the last floor) · Boss · 🧪 (new Dec 2)** · `EnemyOldBrock`, built by *Build Boss 3 (Old Brock)*

| HP | KB resist | Shinies | Arena | Reward |
|---|---|---|---|---|
| 500 (50 base slashes) | 1 (immovable) | 35 | `Mock_BrockDojo`, a plain 2×2 | Legendary totem (choose 1 of 2) + press-Up exit → victory |

A duel with the old master (the same badger as the hub's sensei): no minions, no hazards. He sits meditating in the
middle (name card, 2.6 s, invulnerable), rises, then rotates his moves (never the same one twice), stepping to about
4.5 from you between them (0.5–0.8 s).
- **Claw Combo (yellow blink, parryable):** walks in (up to 2.5 s; if you keep away he digs instead), then **2–3 swipes**
  (first tell 0.45 s, then 0.3 s; each a short lunge at 10, knockback 11). A parried swipe **clashes** (he's pushed
  back, the combo goes on); **parry the last swipe** and he staggers 1.4 s (×1.5 damage). **Feint:** 30% of last
  swipes stop blinking and hold the windup (steady yellow) 0.35 s longer, so an early parry misses. Recovers 0.75 s
  (blue: opening).
- **Counter Stance (steady green, arms crossed):** 1.5 s. Slash him and he blocks it and strikes back at once (1 mask,
  knockback 14, reach 3.4, unparryable). **Pogo his head** to break it: stagger 1.6 s (×1.5). Wait it out: open 0.9 s.
  Picked more when you've been swinging near him; never from farther than 6.
- **Dig and Burst (red blink):** dives 0.45 s, then underground (invisible, invulnerable) a dirt ripple follows you
  at 9 for 1.1 s, stops and turns **red** for 0.4 s, and he bursts up with an **uppercut** (1 mask, knockback 14,
  unparryable, rises 3.4). Lands **dazed 0.9 s** (opening).
- **Dirt in the Eyes (phase 2 only, orange blink 0.5 s):** flings **3 dirt clods** (lobbed, 11° apart). A hit does no
  damage but **blinds you for 3 s**: your view shrinks to a circle of radius 4.5 (`PlayerBlinded`). The parry blocks a
  clod. Ends when he dies.
- **Phase 2 (below 250 HP):** "gets serious" (1.3 s, invulnerable). Everything 25% faster; combos +1 swipe, feints
  50%; after a combo, 50% he dives straight into a dig; digs burst **twice** (ripple follows 0.9 s).
- **Contact:** 1 mask, knockback 12 (off while dazed, open, underground, in the intro and phase change).
- **Stagger:** last-swipe parries and pogo breaks always stagger him; item staggers capped at 2 s with a 3 s cooldown.
  No staggers underground.
- **Testing:** set RunManager's *Start Floor* to Floor_Boss3's index (the build log prints it).
- Art: placeholder pixel art `Tools/Art/Enemies/old_brock.py` (also makes the hub's meditating frames).

---

## Enemy ideas (not built)
- **Roots (picked Nov 30, built, see Roots enemies):** **Rat King** (three knotted rats as one slow brute; below half health it splits
  into 3 fast rats), **Cave Cricket** (huge leaps across the room with a shadow, landing stomp hits the floor either
  side; helpless landing, great pogo target), **Giant Earthworm** (surges out of the floor in an arc and dives back,
  a ripple shows where; pogo along its segments, the head takes ×2).
- **Roots (not picked, for later):** **Star-nosed Mole** (blind: hears dashes, landings and slashes, burrows to the last
  noise and bursts up with a claw swipe; stand still or walk to lose it; would suit stealth rooms) · **Glowworm Angler**
  (hangs from the ceiling lighting the dark, drops 2–3 sticky glowing threads that snag and reel you up; slash the
  thread to drop free, pogo off it).
- **Acorn Hoarder** (squirrel, peek-a-boo ranged): lives in a tree-hollow prop in a wall; pops out, lobs 2 acorns in
  arcs, ducks back in (invulnerable while hidden). Hit it in the short pop-out window.
- **Toad Shaman** (support): hangs back and puts a bark shield (blocks one hit, with a visible link line) on one
  nearby enemy at a time. Kill it first.
- **Tongue Frog:** slashing the tongue mid-lash cuts it short.

## Open balance questions
- Hits-to-kill pass: **waiting for go-ahead.**
- Ronin Rat 40 → 36 HP (breakpoint fix)?
- Quill Brute HP, Weaver Spider web → pounce combo (see their sections).
- Leaf Mantis counter: is an instant counter fair, or does it need a tiny delay? Is 75% guard-when-attacked too often?
- Wasp Nest: 3 wasps alive (Nov 30, was 4) with one dart at a time: right pressure?

## Testing notes
*(add notes here as you test: enemy, what felt off, idea)*

## Change log
- **Dec 2026:** Ronin Rat waits 0.9 s after each slash/thrust before attacking again (`EnemyMelee.attackCooldown`).
- **Dec 2026:** Flying Squirrel glides through walls; the whole glide blinks yellow (parryable).
- **Dec 2026:** **Canopy roster decided** (focus roster of 10; nothing removed from the pools). **Shellback Snail** joins
  the Canopy from floor 2 (must parry). **Burr Hedgehog** (new, anti-pogo) from floor 3. **Random elites off.**
- **Dec 2:** **new direction**: a Job line per enemy, the draft Canopy roster by job, elites sidelined.
- **Dec 2:** **Boss 3: Old Brock** (badger sensei duel: claw combo with feints, counter stance, dig + uppercut, blinding dirt in phase 2).
- **Nov 30:** **Roots enemies**: Rat King (+ King Rats), Cave Cricket, Giant Earthworm; Roots unlocks.
- **Nov 30:** **Harvestman** (wall spider, crawls through solids, follows you): Canopy 2+, Trunk inside.
- **Nov 30:** enemy projectiles and the frog's tongue pass through all solids (only the room's outer walls stop them); ranged enemies fire through cover once alerted.
- **Nov 30:** flyers path around platforms (flyer grid + A*), pass through planks, and only attack along clear lines.
- **Nov 30:** the first enemy to notice you alerts the **whole room**; the ×2 sneak attack is **off**.
- **Nov 30:** **Boss 2: the Termite Queen** + Termite Worker (section above).
- **Nov 30:** Wasp Nest: at most **3** wasps alive at once (was 4).
- **Dec 2:** Three Trunk enemies (sections above): **Heartwood Borer** (tunnels, pops out, parryable spear lunges),
  **Amber Slug** (sap trail, lobbed sap globs that leave puddles), **Shellback Snail** (shell blocks hits from behind
  and above, face is the weak spot, parryable jab opens the shell). Trunk enemies now unlock floor by floor too.
- **Dec 1:** Nest Mother **Dash Slash** (parryable, short glint, long stagger when parried; phase 2 dashes back).
- **Dec 1:** Nest Mother orbs: 3 yellow in both phases (red off for now); parrying one breaks the rest.
- **Nov 30:** **Boss 1, the Nest Mother** (new section above): Feather Spray, Pounce, Tracking Orbs (yellow = parry back,
  red = pogo/jump off), phase 2 at half health. Her own boss floor after floor 3, Legendary reward.
- **Nov 30:** **Enemy AI v3** (GameDesign §4): jumps planned against the room's colliders (0 bonks in the audit, was
  445/1135; the Rat no longer jumps into a stump forever), see-first awareness, sneak attack ×2, spot presets (Rat
  duelist, Termite gunner, Spider high ground, Mantis perch, Brute/Beetle/Pillbug charger), spacing, personality,
  weighted melee slots (**Quill Brute = 2 slots**), attack rhythm, ranged budget (Termite, Spider, Crow, Sniper, Puff,
  Frog).
- **Nov 29 (later):** new enemies **Sniper Crow**, **Bat Roost (+ Bat)**, **Tongue Frog** (floor 2+) and **Flying
  Squirrel** (floor 3+). Mock-up letters x / v / f / y. Ideas kept: Acorn Hoarder, Shellback Snail, Toad Shaman.
- **Nov 29 (later):** enemy body boxes get rounded corners (same size) so they don't snag where a plank meets a block;
  random spawns keep ~1 tile clear of ropes; walkers don't park on a rope top while tracking you below.
- **Nov 29 (later):** jumps over obstacles now clear them with the whole body (the arc used to peak just 0.8 over a
  stalk, so wide bodies caught the corner). **Leaf Mantis jump 3.5/5.5 → 4.5/6** (clears every reed in Mantis Reeds),
  **Termite Soldier 2.5 → 3.2 up** (was trapped between 3-tall reeds).
- **Nov 29 (later):** Termite Soldier and Spore Puff unlock on Canopy floor 1 (were floors 3 and 2).
- **Nov 29 (later):** Caterpillar crawling rewritten (outline-following, kinematic): handles stairs and door
  blockers, never escapes enclosed space. New ceiling drop (0.45 s blink tell, 3 s cooldown).
- **Nov 29:** Caterpillar Crawler crawls along walls and ceilings (knocked loose by hits).
- **Nov 28 (following):** walkers jump close to the player (≈4 up, ≈6 across): Rat 4/6 (was 3.2/4.5), Spider 5/7,
  Mantis 3.5/5.5 (was 2.5/3.5), Termite, Beetle and Pillbug 2.5/4.5 (were drop-only), Brute 2/4 (was drop-only; still
  can't hop 3-tall stumps). Jumps now arc over whatever is in the way instead of bumping into it.
- **Nov 28 (room pass):** Pillbug Roller is Trunk-only. Mushroom pads bounce walking enemies. Random Wasp Nests only
  spawn under a low ceiling (≤3 above the spot) so they can be slashed; rooms skip an enemy that doesn't fit instead
  of dropping the rest of the group.
- **Nov 28:** list created. Added the Quill Brute and the Weaver Spider (untested first values). Reorganized into one
  section per enemy. Added the Leaf Mantis, Pillbug Roller and Wasp Nest + Wasp (untested first values). Canopy enemies now unlock
  floor by floor (spiders on floor 3).
- **Nov 28:** enemy pogos limited to once per airtime; new slowed state (Sap Claws).
