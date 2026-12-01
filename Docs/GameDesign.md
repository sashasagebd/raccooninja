# Raccooninja — Design & Production Plan

A 2D action roguelike. You play a ninja raccoon fighting **down** through a procedurally
generated **giant tree**, from the canopy, through the hollow trunk, and into the roots. Combat should feel tight and readable like Hollow Knight (snappy jumps,
short nail-style slashes, pogo, knockback, hit-stop). The heart of the game is the
**roguelike upgrade system**: every run you assemble a different build from upgrades that
change how you fight. A **parry** is part of the toolkit, and builds can make it central,
but it isn't required.

---

## 1. Pillars (use these to settle scope arguments)

1. **Builds are the hero mechanic.** Upgrades should change *how you play*, not just
   your numbers. Two runs should feel different by floor 3. When choosing what to build
   next, upgrades and synergies come first.
2. **Tight, readable combat built on three tools: slash, parry, pogo** (plus dash and movement). Every
   hit, dash and parry has to feel good. Strong knockback and hit-stop make upgrades *feel* powerful.
   **Enemies are skill tests** (Dec 2026): each one tests or shuts off one of the tools, so a build that's
   missing a piece still finds fights hard. If a feature doesn't support builds or combat feel, cut it.
3. **Always going down.** Each floor is a fresh, one-way descent. There is no backtracking
   between floors. Short runs of about 20–30 min.
4. *(Sidelined, Dec 2026: see "Direction" below. Floors are now a fixed path of hand-made rooms shuffled per run;
   variety comes from room picks, encounter sets, items and difficulty levels, not a level generator.)*
   **Replayability through procedural dungeons.** Every run generates new floor layouts,
   room picks, enemy placements and upgrade offers, like other roguelikes. Hand-made
   content (room templates, enemies, bosses) is the building material, and the generator
   arranges it differently each run.
5. **Small but finished.** Aim for one polished biome before adding a second. **(Leads, Dec 2026: the Canopy first.)**

---

## Direction (Dec 2026): read this first
Decided with the user on Dec 2, after reviewing a recorded Canopy run (`Docs/Playtests.md`). Where an older section
disagrees, this wins; those sections carry a *Superseded* note pointing here.

**Milestone: make the Canopy fun for a stranger.** The Canopy's 3 floors + the Nest Mother, played by someone new, should
be fun and feel fair. **Approachable start:** floor 1 is beatable by a Hollow Knight-curious newcomer; difficulty ramps
on floors 2–3 and in optional rooms. **Trunk and Roots are frozen** until this is done (pillar 5). Pillar 4
(replayability through generation) is sidelined.

**Floors and rooms**
- **Fixed path, shuffled rooms.** A floor is a fixed sequence of **slots** (fights, side rooms, the exit; a boss floor
  for the boss). Each slot is filled by one of several hand-made rooms made for that kind of slot, so layouts repeat
  but the order and picks vary.
- **Linear main path with side rooms:** treasure, shop, challenge (marked at its door, so it's a choice), secret
  (cracked wall), rest/bath/event. *(May be reworked later, e.g. Hades-style "choose your door".)*
- **As built (Dec 2026, decided with the user in an interview):** V3 still places the rooms and hallways (so the map
  shape varies a little); only the **order** is fixed. Canopy floors: **start → 3 / 4 / 5 fights → exit**
  (`FloorConfig.pathFights`), plus a **treasure** and a **challenge** room every floor, the shop and the one bath per
  level as before, and the secret room by chance. No traversal room on the path, no extra branch fights. **Finished
  rooms** (`Rooms/<area>/Finished`) fill slots before mock-ups; a mock-up only fills a slot no finished room fits, and the
  console names those slots. A room can be a fight on a floor when **one of its encounter sets is usable there** (no
  floor field). No slot kinds: later fights just get a bigger budget (0.75× → 1.25×). The floor's **Spoils** totem rises
  in the **last fight before the exit**.
- **Solid ramps (Dec 2026):** paint tiles **Leaf Ramp** and **Bark Ramp** (up = rises right, down = rises left), same
  look as the leaf wall / bark pillar. They bake like the stair ramps (you and enemies walk them, the nav graph links
  their ends) but as a closed wedge: no jumping up through them, no dropping through. Fill under them with wall tiles.
- **In / Out doors (Dec 2026):** a hand room's door marker has a **Role**: **In** (the path enters here), **Out** (the
  path leaves here; in an exit room it's the floor hole, so it goes on the bottom) or Any. A room with an In door is
  always entered through it (side rooms too); with an Out door the path always leaves through it, and branches never
  take it. Rooms without roles work as before. The generator uses a room **flipped left↔right when that makes the doors
  fit** (a room whose only difference flipped is its In/Out doors still counts as asymmetric, so it can flip; *Allow
  Mirror* off keeps it unflipped). Bake checks: no Out on the top, no In on the bottom, no unreachable Out. **Safety
  net:** if no layout fits the doors, that floor is built ignoring roles and the console says so (harness: 0.9% of
  floors when half of all rooms get random In/Out doors; 0 unbuildable).
- **Connections:** short plain hallways between rooms for now. ⚑ *Rework:* hallways may become hand-made connector
  slots and the home for platforming and traps.
- **Rooms are built around their enemies** (Hollow Knight-style): set spawns, **2–3 hand-designed encounter sets per
  room** (the encounter-set system, §5). Adding extra, harder sets per room is a planned way to scale difficulty. Random
  enemy fill is retired.
- **Between fights:** mostly fights for now. Traps inside rooms and platforming (maybe in hallways) come later.
- **Run:** ~20–30 min, 3 biomes × (3 floors + boss) = 12 floors.

**Combat**
- **Built around slash, parry, pogo** (plus dash/movement).
- **Fights are Silksong-sized:** 1–3 enemies at a time, sometimes in waves.
- **Every enemy has a job: it tests, or shuts off, one skill.** Jobs to cover: **must parry** (only opens up after a
  parried attack), **anti-pogo** (attacks upward when you're above it), **anti-ground / anti-melee** (ground
  shockwaves, punishes hugging or mashing), **can't parry / must dodge** (red unblockables, grabs). A build missing a
  piece still finds some enemies hard; that's intended.
- **Roster: medium, 8–10 enemies per biome.** The current ~25 enemies are re-sorted by job; the ones that don't make a
  biome's roster are **kept for later reworking**, not deleted (Canopy roster, decided Dec 2026: `Docs/Enemies.md`). Trunk and
  especially Roots enemies **mix up their movesets**, since the player knows more by then.
- **Elites: sidelined** (no random elites for now).
- **Bosses:** the 3 biome bosses, plus **optional secret / branching bosses** later. Ideas kept for later: a mini-boss
  per floor, recurring rival duels.

**Difficulty and progression**
- **Difficulty levels per run**, unlocked by winning (Hades Heat / Slay the Spire Ascension style). **For now a level
  only raises enemy stats.** Planned for later levels: the rooms' harder encounter sets, extra enemy moves, player
  handicaps.
- **Movement abilities are items in the pool** (Cloud Step, Wall Runner's Wraps…). No separate ability system; per-run
  boss ability rewards are dropped.
- **Items stay Isaac-style:** many passives, one of each. The recorded run got **~3 items per floor** (9 + a Legendary
  over the Canopy), so **~30 per run**, which meets the 25–35 target (the older "about 12" estimate was wrong). A
  guaranteed "build seed" first pick: decide later.
- **Meta progression:** unlocking items into the pool, plus hub NPC services (the workbench direction). No permanent
  stat upgrades.

**Other**
- **Hazards:** damage + knockback for now. ⚑ *Rework:* traps and their place in rooms.
- **Pogo orbs stay on Jump** (Cuphead-style), but get forgiving: an input buffer, an "in range" glow, and a first
  encounter over safe floor.
- **Healing:** *Reworked Dec 2026 (auto-heal, below).* Evidence from the recorded run: 3 of 5 deaths with Ki ≥ 66 (two at a full bar); max Ki
  99 vs a 66 heal means only one heal can be stored; Ki sat full for long stretches; all 7 heals were in quiet moments.
  Options when we get there: bank 2–3 heals (Hollow Knight), a rally window (win a lost mask back by hitting), or both.
  **Decided Dec 2026 (interview, not built): auto-heal.** Ki bar 100; when it fills while you're missing a mask you heal
  **1 mask** at once and the bar empties. At full health the bar stays full, so the next mask you lose comes straight
  back (an "extra life"). **Focus heal is removed.** Ki gain halved (hit 11 → 5.5, parry 20 → 10). Ki items halved
  (Inner Ki +75% → +35%, Scavenger orb 15 → 8, Rummage orb 20 → 10, Cursed Mask 10 → 5 per kill). **Ki Burst and
  Counter Stance leave the pool for now** (kept, not deleted). **Built (Dec 2026):** `PlayerCombat.UpdateAutoHeal` (a 0.4 s
  delay after a hit so the lost mask reads), `GreyboxSetup.ShelvedItems`; run log event `ki_heal`.
- **Story:** hub dialogue for now; environmental storytelling maybe much later.
- **Art direction:** decide later; placeholders stay.

**⚑ Flagged for rework:** enemy shots passing through solids (kept for now, Dec 2026 enemy review), hallways (connector slots? platforming?), path shape (door choice?), traps and hazards,
art direction, a "build seed" first pick, per-floor mini-bosses and rival duels.

**Proposed build order** (to approve step by step): (1) quick fixes from the playtest (`Docs/Playtests.md`), (2) a run
log for tuning numbers, (3) the Canopy roster by job, (4) fixed path + slots, (5) Canopy rooms rebuilt around
encounters, (6) difficulty levels v1, (7) a readability pass, (8) a stranger playtest.
**Re-planned Dec 2026 (interview):** steps 1–4 are done. Next: commit → test run → auto-heal → rest of the enemy review →
rooms (step 5, alongside) → readability (7) → stranger playtest (8). Difficulty levels (6) move **after** the playtest.
New content is **not frozen**. See §12 "Plan to the stranger playtest".

---

## 2. Scope: what "done" looks like

| | MVP (vertical slice) | 1.0 target | Stretch / cut first |
|---|---|---|---|
| Biomes | 1 | 3 | 4+ |
| Levels per run | 1 level: 3 floors + boss | 3 levels, each ending in a boss | endless mode |
| Room templates | ~12 | ~40 (≈13 per biome) | multi-cell big rooms |
| Enemy types | 3 | 8–10 | elite variants |
| Bosses | 1 | 3 + final | — |
| Upgrades | 8 | 30–40 | synergies/sets |
| Meta progression | none | small unlock tree | cosmetic hats |
| NPCs / shop | none | 1 shop + 1 rest NPC | quests, lore |

**Explicitly out of scope:** wall jumping/climbing in the *base* kit (it can be an unlockable
movement ability, see §5), map screen, save
mid-run (add only if runs get long), online anything, story cutscenes.

Rough solo timeline (part-time, ~10–15 h/week):
- **Month 1:** movement + combat feel in a test room (greybox). *This is the most important month.*
- **Month 2:** floor generator, 3 enemies, room lock-in, upgrades, HUD. A full greybox run is playable.
- **Month 3:** art pass on player and biome 1, first boss, audio. **Vertical slice done.** Show it to people.
- **Months 4–8:** biomes 2–3, bosses, upgrades, meta progression, polish, Steam page.

---

## 3. Core loop

```
Run start (floor 1)
  └─ Floor: Start room → explore/fight rooms → find Exit hole → drop down (no going back)
       ├─ Combat rooms lock until cleared → drop "shinies" (currency) + Ki
       ├─ One combat room per floor also drops an upgrade when cleared
       ├─ Treasure room → pick an upgrade
       └─ Shop room (some floors) → spend shinies
  └─ Every 3rd floor: boss floor → boss → next biome
Death → back to hub, keep meta currency → buy permanent unlocks → new run
```

### World & theme: the Great Tree
The "tower" is a **colossal ancient tree**. Raccoons are natural climbers and can even
descend trees head-first, so a raccoon ninja working its way *down* a tree fits nicely.

| Level | Biome | Look & mood | Traversal flavor | Boss idea |
|---|---|---|---|---|
| 1 | **The Canopy** | **Leafy and green:** leaves, branches, nests, wind; dappled sunlight, greens and gold | Open air, leaf platforms, falling between branches | **Great Horned Owl**, a real raccoon predator: swooping dives |
| 2 | **The Hollow Trunk** | Inside: carved tunnels, sap, glowing fungus, insect colonies (amber and brown). **Still leafy:** branch outcrops break out of the bark into green, sunlit foliage, and leaves get rarer the deeper you go | Vertical shafts, bark walls (wall cling!), sap that slows you, stepping out onto branches | **Termite Queen** or a **Woodpecker** that drills through walls |
| 3 | **The Roots** | Underground, tangled roots, buried human junk, bioluminescence; blue and violet | Tight tunnels, root swings (grapple!), dark rooms lit by your lantern | **Badger**, a rival martial artist, or **the Rot** at the tree's heart |

- **Hub:** the raccoon's den in a high branch nest at the very top. Every run starts by
  dropping off the edge. See **The hub: the Crown Nest** below (decided Dec 2).
- **Opening idea (first run / intro):** the raccoon sneaks up to a giant bird's nest to
  steal its eggs. The bird catches it in the act, snatches it, and carries it high above
  the tree. The raccoon wriggles free (or gets dropped) and **falls into the canopy**, and the
  first run begins. This gives a reason to start at the top and work down, sets up a
  rival, and works as a no-dialogue cold open told through animation.
  - **Payoff:** the bird could be the **Level 1 boss** (the Great Horned Owl, or whichever
    bird fits), so the first boss fight is a rematch with the bird that started it all.
  - **How it fits the hub:** play the full intro once. Later runs start from the hub with
    a short drop-in, or with a skippable quick version of the snatch.
  - **Solo-friendly:** a short in-engine sequence (Timeline is installed) using the
    existing sprites and a few poses, with no cutscene art needed.
- **Raccoon hoarder flavor stays:** **shinies** are human junk that critters have dragged
  into the tree (bottle caps, rings, coins), which is why items like *Trash-Lid Armor* still fit.
- **It helps the art plan (§7):** each level is one strong palette. Light through leaves,
  glowing fungus and dark roots are all easy wins with URP 2D lights and silhouettes.
- **It helps the gated arenas (§5):** bark walls suit wall cling, branches suit grapple
  points, and canopy gaps suit double jump and air dash.
- **The code doesn't need renaming:** "Tower" stays as the internal name for the generator and scene.

### The hub: the Crown Nest (decided Dec 2; steps 1–5 built)
- **First launch:** the **bird-snatch cold open** plays (see Opening idea above), then you're in the hub. Every
  later launch starts in the hub. After a death or a win you return there.
- **Layout (one wide screen, about 1.5 screens, light camera pan):** a big bowl of twigs on the highest branch.
  The den sits in the middle and the **drop-off edge** at one end: walk off it to start a run (fall into floor 1).
  It has **6–8 fixed slots** for NPCs and stations. A locked slot shows a placeholder prop (an empty perch, a
  tarp-covered crate, an unlit lantern), so you can see there's more to unlock. Unlocks fill their slot (a little of
  the "camp that grows" idea, without before/after art for every structure). Built as a hand-painted room prefab.
- **Look:** warm golden-hour light (safer and warmer than the Canopy), fireflies, drifting leaves. A string of
  **paper lanterns** lights up one per unlock or boss kill. A **hoard pile** of junk grows with your total Trash
  Tokens. **Trophy shelf:** boss trophies (the Nest Mother's broken egg first). The parallax under the drop-off edge
  shows the tree going down into the dark.
- **NPCs** (idle loops of 2–4 frames plus speech bubbles, no walk cycles; interact like the shopkeep: walk up, press
  Up; dialogue lines picked by condition: first meeting, after a death, after a boss):
  - **Old Badger Sensei** (unlocked by your first death): a training dummy and combat tips, and he teaches **build
    fundamentals**: item tags, synergies, how to steer a build (ties into the loot table weighting, §6). Later he
    runs **ascension** levels.
  - **Tinker Squirrel** (rescued on the Trunk): runs the **workbench** (the meta unlock tree, paid in Trash Tokens).
  - **Firefly Shopkeep** (already exists in runs): a hub role to be decided (for example, adds items to the pool).
  - **Crow Fence:** starting kits (start a run with one Common). **Mole Archivist** (reach the Roots): bestiary and
    item log. **Owl chick** (beat the Nest Mother): a pet that follows you in the hub.
  - Rescues can happen in event rooms or corridor encounters (§5), which also gives the runs event rooms.
  - **On hold:** the Moth Fortune-teller (run modifiers, daily seeds).
- **Stations:** the **workbench** (Tinker Squirrel), the **mask rack** (cosmetics; **its cosmetics wait** until the
  raccoon's look is reworked), an **item shrine** (a wall of item icons, greyed out until found), a **hoard chest**
  (stats: runs, kills, best floor), and a **hammock** (settings).
- **Currency:** **shinies stay per run** (spent in shops, lost at the end of the run). **Trash Tokens** (from
  bosses) are the meta currency for now (§6).
- **Build order:** (1) the hub room and the drop-off edge ✅, (2) death or a win returns you to the hub ✅, (3) the cold
  open once (a saved "seen intro" flag) ✅, (4) the Badger Sensei and Tinker Squirrel slots with placeholder art ✅, (5) the
  workbench and Trash Tokens ✅ (the workbench only smiths a starting Common for now).
- **As built (steps 1–2):** *Raccooninja ▸ Build Hub (Crown Nest)* makes `Prefabs/Hub/Hub_CrownNest` (a 48×22 shelved
  HandRoom: repaint it and Bake like any room; the builder only overwrites it if you say so) and sets it on the
  RunManager (`hubPrefab`). The `Hub` is built high above the tree (y = 400) when the scene loads; the camera stays in its
  bounds; warm light. The drop-off hole is at the right end, against the wall: falling into it (`HubDrop`) tears the hub
  down and starts the run (the run timer starts there). 11 `HubSlot`s (feet positions, by id: BadgerSensei,
  TrainingDummy, HoardChest, MaskRack, Workbench, TinkerSquirrel, CrowFence, MoleArchivist, ItemShrine, Hammock,
  TrophyShelf) show a tarp-covered crate until something is unlocked there. **Menus:** the death and win screens offer
  *Back to the nest* (or *Try again*, which skips the nest, and *Same seed again*); pause in a run offers *Back to the
  nest (ends the run)* and *Restart run*. Dying in the nest reloads it. Testing: RunManager ▸ *Skip Hub*. No hub
  prefab set = the old flow (straight into a run).
- **As built (step 3, the cold open):** `SaveFile` (JSON at `persistentDataPath/save.json`: seenIntro, trashTokens,
  unlocks, met NPCs, runs/deaths/wins, how the last run ended). `ScreenFade` (black overlay; every scene load fades in,
  so does the drop to floor 1). `ColdOpen` plays when the save hasn't seen it: on a greybox branch 200 units above the
  hub, the raccoon tiptoes to the Nest Mother's nest (looks back once), grabs an egg, a shadow and a screech, she
  swoops and carries it off (fade); then over the Crown Nest it wriggles, swipes, she shrieks and lets go, and the real
  player falls into the nest. Puppets are copies of the raccoon's art and the Nest Mother prefab's `Art` (set on the
  RunManager by Build Hub: `coldOpenBird`), so no AI or physics runs; HUD hidden, pause blocked. Skippable (Space /
  Enter / Esc / pad A or Start) once seen, and always in the editor. Dev: RunManager ▸ *Always Play Cold Open*; the
  hub's pause menu has *Replay the cold open (dev)* and *Delete save file (dev)*; *Raccooninja ▸ Dev ▸ Delete Save
  File / Show Save File*.
- **As built (step 4, NPCs):** `HubNpcDef` assets (`Data/Resources/HubNpcs/Npc_<id>`, made by Build Hub only if
  missing, so edit their lines freely): name, placeholder look (shapes; drop in 2–4 `idleFrames` later), and talks
  (`FirstMeeting` once, then on the first talk after a run `AfterDeath` / `AfterBoss` / `AfterWin`, else `Tip`s in
  order). `HubNpc`: a stepped 2-frame breath, "!" until met, walk up + Up to talk, Up for each speech bubble, walking
  away ends it. The `Hub` fills each unlocked slot on load (`HubSlot.Fill` hides the crate). **Old Badger** (Badger
  Sensei) + his **training dummy** (infinite health, wobbles, damage numbers, dmg/s over 3 s; pogo and Ki work on it)
  move in after your **first death**. His tips: the all-round parry, Ki and Focus, pogo, the three schools (build
  tags), the totems' tag weighting and the wildcard last card, rarity by depth, one of each item. **Tinker** (Tinker
  Squirrel): until freed, one combat room per Trunk floor (not the totem room; its own rng, so floors roll the same)
  has a **cage**; clear the room, Up to open it, saved at once. Dev: hub pause ▸ *Unlock the hub NPCs (dev)*.
- **As built (step 5, tokens):** a boss bursts into **3 Trash Tokens** (`TrashTokenPickup`: they pop out, then fly to
  you). Saved the moment you get them (the same as banking at run end, but a crash can't lose them). The hub HUD shows
  the total; the run HUD and the run-end summary show this run's.
- **As built (step 5, the workbench, decided Dec 2: keep it to one thing for now):** at Tinker's slot `Workbench`
  (there once Tinker is freed). Up opens 3 random Commons (rolled once per visit) priced **3 Trash Tokens**; the one you
  smith waits in the save (`smithedItem`, one at a time) and is applied when the next run starts (also *Try again*),
  then it's gone. Later ideas (not decided): items locked out of the pool until bought, starting perks. Dev: hub
  pause ▸ *+10 Trash Tokens (dev)*.

---

## 4. Player kit

Tuning numbers live in the Inspector on `PlayerController` / `PlayerCombat`.

| Action | Default input (KB / pad) | Notes |
|---|---|---|
| Move | WASD / arrows / left stick | High accel/decel, which is what makes it feel snappy |
| Jump | Space, Z / A | Variable height (release = cut), coyote time, jump buffer |
| Attack | J, X, LMB / X | Side, up, or **down (air only → pogo)**. Hits recoil you slightly |
| Dash | Shift, C / RT | Short, fixed distance, 1 per airtime. I-frames are an *upgrade* |
| Wall jump (Dec 2026, trying it) | Jump while touching a wall in the air | **One per airtime** in the base kit (resets on landing or grabbing a rope); refreshes your air jump. Wall Runner's Wraps / Wall Cling Claws: unlimited, plus their slide/cling. `PlayerController.baseWallJumps` |
| Sprint (Dec 2) | hold Dash | Keep holding Dash after a dash on the ground: sprint at 12 (run 8.5). Jumps keep the speed while you hold the direction; turning skids, letting go or a wall jump ends it |
| Parry | K, V, RMB / RB | 0.20 s window. See below |
| Focus (heal) | F, Q / Y | Hold ~0.9 s, costs **66 Ki** (doubled Nov 29, was 33), heals 1 mask. Rooted while channeling |

### What makes it feel like Hollow Knight
- Gravity is stronger when falling than rising, with a hard max fall speed.
- Releasing jump early cuts upward velocity. That gives you precise short hops.
- Movement has almost no slide: you hit full speed within a few frames.
- Attacks are short and fast, with small knockback on both you and the enemy.
- **Hit-stop**: freeze the game for 0.03–0.12 s on hits, parries and taking damage. This is cheap to do and has the biggest impact.
- Damage taken gives you about 1 s of invulnerability, knockback, and a short loss of control.
- **Enemy bodies are solid (decided).** You can't walk through enemies. Touching an active
  enemy anywhere, **including landing on its head**, deals contact damage. You can only
  stand on (and jump off) **immobilized** enemies safely. To hit enemies from above, use the down-slash pogo. *(Changed from the
  Hollow Knight-style pass-through. Phantom Step, §6, is the item that lets you dash through enemies.)*
- Down-slashing an enemy or a spike **pogos** you up and refreshes air jumps. **Enemy pogos are limited (decided
  Nov 28): once per airtime**, reset when you touch the ground (the Uncommon **Springy Tail** adds one more). Orbs,
  spikes, bombs and everything else always bounce. **Momentum** (built on long pogo chains) was cut. **It doesn't refresh the dash**
  (decided Nov 28; same for mushroom pads and pogo orbs). Landing, ropes and Shadow Riposte still do.

### Movement feel (decided, tuned)
History: the first pass felt "slidy, like a web game". The fixes were snappier turning, calmer camera look-ahead,
squash and stretch, and a 100 Hz physics step. Then the jump was made **floatier**, and a short **stopping slide** was added.

| Setting (`PlayerController` on the Player prefab) | Value | Why |
|---|---|---|
| Max speed | 8.5 | |
| Ground accel / decel | 150 / **45** | Decel 45 = ~0.8-unit slide when you let go (requested) |
| Turn accel | 400 | Reversing is near-instant (no mushy turnarounds) |
| Air accel / decel | 120 / 160 | Air drift stops quickly when you let go |
| Jump height / time to apex | 3.8 / **0.46 s** | Floatier: ~0.86 s total airtime (was 0.63 s) |
| Fall gravity multiplier / max fall | **1.35 / 16** | Gentler falls |
| Apex hang | speed 2.5, gravity ×0.45 while jump is held | Celeste-style hang at the top |
| Coyote / jump buffer | 0.1 / 0.12 s | |
| Dash | speed 22, 0.16 s, cooldown 0.45; ends sharply unless you hold the direction | |
| Sprint | 12 (run 8.5); ground skid 90 when turning; own `sprint` animation (ninja run: lean, arms swept back) | Starts when a ground dash ends with Dash and the direction held, or on landing after an air dash still holding Dash. Ground: needs Dash + direction; air: just the direction. Ends on a wall jump, getting hurt, parrying, a wall slide/cling or a rope. No contact damage |
| Pogo velocity | 12.5 (~2.2 bounce height) | |
| Slash | base damage 10, cooldown 0.38, enemy knockback 16 | |
| Parry window | **0.20 s** | |

- **Camera (`RoomCamera`):** tight X follow (0.06), looser Y (0.18, 0.05 when falling fast), look-ahead 1.5 that eases
  in over 0.5 s based on *movement*, not facing (no whip when turning). Clamped to the current room.
- **Physics:** Project Settings ▸ Time ▸ **Fixed Timestep 0.01** (100 Hz) for lower input latency.
- **Squash & stretch (`PlayerFeel`):** stretch on jump/pogo/dash, squash on landing. Note: it distorts pixel art, so keep it subtle.

**Ropes (decided and built, Nov 28):** hold **Up** while touching a rope to grab it.
- **Climbing:** Up / Down climbs at 4.5 / 6.5 units per second. The `climb` animation only plays while moving.
- **Getting off:** jump off (Left/Right aims it, 85% of a normal jump), dash off, climb down past the bottom, or get
  hit. Grabbing again has a 0.25 s cooldown.
- **Rules:** no slashing on a rope, and you stop at the top. Grabbing a rope refreshes your air jumps and air dash,
  so ropes work as mid-air rest points.

**Spike traps (decided and built, Nov 28):** a paintable floor block (iron plate on wood, on the Solid layer). Step on
it and, after **1 s** of warning (tips peek out and rattle, with a click), spikes snap up. **They go up whether or not
you're still on it.** They stay up while you're on it and retract **1 s after you step off**. Raised spikes hurt like
thorns and can be pogoed off. Each horizontal run of trap tiles is one trap. `armDelay` / `retractDelay` are on each baked
`SpikeTrap`. Only the player triggers them for now.

**Ropes through plank floors (decided and built, Nov 28):** while you're on a rope, jump-through planks don't block you
either way: climbing down passes through them, so a rope hanging through a plank floor works like a trapdoor ladder.
Standing on a plank above a rope, **Down** grabs the rope and climbs down. When baking, rope painted above and below a
plank counts as **one continuous rope** (the plank's own cell doesn't need a rope tile).

**Air currents (built Nov 28):** paintable wind tiles (Wind Up / Down / Left / Right, on the Hazards layer). Each block
becomes an `AirCurrent` area with drifting streaks. **Up** cancels gravity and carries you up toward 9 units/s (a strong
lift; hold it to ride up a shaft). **Down** pushes you down toward 13 units/s. **Left / Right** add ±6 to your run speed
(you can still walk against it, just slower). Ropes and dashes ignore wind. Tuning: `windAcceleration` on the Player, and
`speed` on each baked current. Enemies and projectiles aren't affected yet.

**Jump-through platforms (decided and built, Nov 28):** planks you jump up through from below and land on. Press
**Down** while standing on one to drop through it (collision off for 0.3 s, no coyote jump back up). They're built
with `PlatformEffector2D`, and the validator doesn't count them as low ceilings.

**Mantle (decided and built, Nov 28):** when you *almost* make a jump, the raccoon pulls itself up. In the air,
holding toward a ledge whose top is above your feet by **≤ 0.9** (the player is 1.5 tall), with room to stand on it and
not rising faster than 2.5, you're lifted onto it over **0.1 s** and keep moving at 60% run speed. It never
triggers on enemies, on walls taller than the reach, or right after another mantle. Tuning lives on the Player
(Mantle section). Room design note: the "steps ≤ 3.4" rule stays as written; the mantle is forgiveness, not extra reach to design around.

### Parry (important, not central)
The parry is a strong optional tool. You can finish a run without it, and some builds
are built around it. The base version is deliberately solid but modest; upgrades make it shine.
- Press parry and you're in a **parry window** (**0.20 s**, about 12 frames at 60 fps; raised from
  0.18 s). An attack that would hit you in that window is negated. Keen Eyes adds +0.06 s for
  the first copy.
- **Whole body again (decided Dec 2; it was directional from Nov 29):** the parry covers every side (full ring), and
  you can turn during the window. Whirlwind Guard was cut.
- **Blocks projectiles (base kit, Dec 2):** a projectile that touches you during the window **pops**, with the full
  parry reward (Ki, hit-stop, invulnerability, on-parry items). **Mirror Shell** sends it back instead. Exceptions:
  shots marked **unblockable** (the Nest Mother's feathers and red orbs: dodge or pogo them); the Nest Mother's yellow
  orbs always fly back.
- **Slashing projectiles apart is an item now (Dec 2):** the base slash passes through shots; **Arrow Cutter**
  (Common) lets it cut "slashable" shots (bolts, spores, quills, webs, sap globs). Pogoing bombs and red orbs is
  still base kit.
- **On success:** big hit-stop, a spark, +Ki, and the attacker is **staggered** (stunned
  about 1.2 s and takes **2× damage**). **Immobilized enemies (staggered, or a training dummy)
  deal no contact damage**, so you can walk up and punish them. Your parry recovers instantly, so you can chain
  parries against multi-hit combos (Sekiro-style).
- **On whiff:** about 0.3 s of recovery where you can't attack or parry again. Spamming
  gets punished.
- **Unparryable attacks** flash red during windup (grabs, AoE slams, contact damage, spikes).
  You have to dash or jump them. This keeps the game from becoming "parry everything".
- Ki is gained from hits (+11) and parries (+20) and is spent on Focus heals.
  This ties healing to aggression, the way Soul does in Hollow Knight.
- Parry upgrades are one build archetype among several (see §6): wider window, parry
  fires a shuriken back, parry restores a mask, staggered enemies explode on death.

### Enemy design rules
Each enemy should have:
1. A **clear telegraph**: windup pose plus a color flash. White means parryable, red means not.
2. A consistent windup time per attack, so players can learn the rhythm.
3. At least one punish window. You can use it by dodging *or* parrying, so non-parry builds work too.
4. Room to show off builds: groups to knock around, enemies worth burning or chaining
   between, and bosses with enough HP that damage-over-time and on-hit effects matter.
5. **A job (Dec 2026):** it tests or shuts off one skill: must parry, anti-pogo, anti-ground/anti-melee, or can't
   parry/must dodge (see "Direction"). Its job is listed in `Docs/Enemies.md`.

**Fight size (Dec 2026):** Silksong-style, 1–3 enemies at a time, sometimes in waves. Pair enemies whose jobs
combine (a must-dodge charger with an anti-pogo one) rather than piling on numbers.

### Enemy AI v2 (built)
**Goal:** enemies can **drop off platforms and jump onto platforms** (at least some of them), so fights use the whole room
instead of each enemy being stuck on the platform it spawned on.

**Core: a per-room platform graph.** It's built once per room when the floor generates, from the room's colliders.
The validator already extracts these surfaces, so that code becomes shared.
- **Nodes:** walkable surfaces (the floor and each platform top).
- **Edges:** *walk* (same surface), *drop* (walk off an edge onto a lower surface within horizontal reach), *jump up*
  (within the enemy's jump height/distance), *jump across* (gaps). Edges into hazards, floor holes or doors are excluded.

**Movement profiles (per enemy):**
| Enemy | Drops | Jumps up | Notes |
|---|---|---|---|
| Ronin Rat | ✔ | ✔ 4 up, gaps 6 | Agile chaser, the showcase: follows you anywhere you can jump (Nov 28: was 3.2 / 4.5) |
| Termite Soldier | ✔ | ✔ 2.5 up, gaps 4.5 | Ranged "moving turret": hops low cover and gaps after you (Nov 28: was drop-only) |
| Bark Beetle | ✔ (optional: a charge can carry it off a ledge) | ✔ 2.5 up, gaps 4.5 | A lane/charge enemy that hops low obstacles (Nov 28: was drop-only) |
| Caterpillar Crawler | ✘ | ✘ | Crawls along floors, walls and ceilings (Nov 29); a hit knocks it loose (pogo practice) |
| Crow / Spore Puff | n/a | n/a | Flying / stationary, unchanged |
| Quill Brute | ✔ | ✔ 2 up, gaps 4 | A heavy hop: clears low posts, **not** the 3-tall stumps it slams into, so high ground stays safe from its charge (Nov 28: was drop-only) |
| Weaver Spider | ✔ | ✔ 5 up, gaps 7 | The most agile walker: out-jumps you |
| Leaf Mantis | ✔ | ✔ 3.5 up, gaps 5.5 | Stalks you up ledges (Nov 28: was 2.5 / 3.5) |
| Pillbug Roller | ✔ | ✔ 2.5 up, gaps 4.5 | Rolls off ledges while rolling (Nov 28: was drop-only) |
| Wasp Nest / Wasp | n/a | n/a | The nest hangs still; wasps fly |

**Chase logic:** same surface as the player → today's behavior. Different surface → A* over the graph, then follow it edge by edge.
**Jumping over things (Nov 28):** every jump edge records its **Climb**: the rise, or the top of anything standing in the
way (a stump or post between two floor pieces, a ledge corner) if that's higher. A profile can only use a jump it can
climb that high, a wall up to the ceiling is never jumpable, and the arc is raised to clear the obstacle (taking off
further back so the body doesn't clip it). Before, a level hop over a stump peaked only 1.5 above the floor, so enemies
hit it, stalled and gave up.
Jumps use a **calculated arc** (velocity solved from the enemy's real gravity to land on the target) and a
**~0.15 s crouch telegraph** so they're readable.

**Around movement:**
- **Perception and memory:** line of sight, and a last-seen position. When it loses you, it investigates that spot instead of forgetting.
- **Attack tokens:** at most **2 enemies run a melee attack** at once; others hold at mid range (fair, readable crowds).
  **Exempt (decided):** projectile attackers (Crow bombs, Spore Puff spores, Termite bolts) and **everything in boss rooms**.
  A melee move from an otherwise exempt enemy (the **Termite charge**) still takes a slot (`TryTakeMeleeToken`).
- **How often special moves happen (decided): rising chance** (pseudo-random distribution, as in Warcraft 3 and Dota 2).
  Each failed roll adds a fixed step to the chance, and success resets it. Same average as a flat chance, but no long
  droughts and almost no back-to-back repeats. Used first for the Termite charge. Alternatives considered for later:
  a condition-driven "frustration meter", and weighted picks with max-repeat and max-miss caps (Hollow Knight style).
- **Room leash:** never uses doors or holes and never leaves its room.
- **Stuck recovery:** no progress for ~1 s → re-path or fall back to patrol.
- **Depth scaling:** slightly shorter reaction delays deeper in the tree (not more HP).

**Status (built):**
- `NavGraph` (pure C#): surfaces (min width 1.2; anything within 1.2 above splits a surface), drop edges (within 3.5
  past an edge, first surface hit), jump-up edges (take off from a spot *not* under the target, with head clearance),
  jump-across edges, and cheapest-path search per `NavProfile`. Tested outside Unity: floor split by pillars, wall tops
  excluded, Ronin climbs and drops and hops pillars, Termite only drops, Crawler stays put, a full shaft staircase is
  climbable (9 jumps).
- `NavArea`: built per room (and per sandbox pen) from the Ground colliders **clipped to its bounds**, so enemies never
  path outside their room. Rebuilt when doors open or close. Select it in the Scene to see surfaces (green), drops (blue), jumps (yellow).
- `EnemyBase`: `NavigateTo` (walk, drop, crouch-telegraphed jumps on an arc solved from real gravity, landing detection,
  stuck recovery, fallback to "walk and stop at ledges"), perception (detect range + line of sight, last-seen memory),
  attack tokens, hold-distance. `AIDifficulty.Level` = floor index (reaction delays scale 1.0 → 0.6).
- **Ronin Rat:** notice beat → chase over platforms → attack only with a token, otherwise hold at mid range →
  investigate your last-seen spot and look around. Getting hit reveals you.
- **Beetle:** charges need a token; drops down toward you; optional *Charge Off Ledges*.
- Profiles are applied by *Raccooninja ▸ Apply Enemy AI Profiles* (also run by the enemy builders): Ronin jump 3.2 and
  gap 4.5; Termite and Beetle drop only; Crawler none.
- **Termite Soldier = `EnemyShooter`** (ranged): *Raccooninja ▸ Rebuild Termite as Shooter* converts the existing prefab,
  keeping its art, flash and body settings.
- **Dev sandbox:** ground pens have 3.5-tall walls (you can jump them, enemies can't), a low and a high platform, and
  their own NavArea. Panel toggle *Show enemy paths* (needs Gizmos on in the Game view).

### Enemy AI v3 (decided and built Nov 30): enemies that play to their strengths
**Why:** enemies got stuck repeating jumps into walls, every walker mindlessly chased, two of the same enemy stacked
into one and copied each other, and enemies lost track of you. Fights should stay hard with many enemies without
everyone swarming.
- **Jumps that always land:** a jump is planned by flying candidate arcs against the room's real colliders (one-way
  planks, mushrooms included), lowest first, keeping the first that comes down on the target surface; wide bodies take
  off further back or land further in (`AI/NavJump.cs`, `NavGraph.PlanFor`, cached per body size, warmed up during the
  spawn warning). Jumps with no clean arc for that body are left out of its routes. If a jump still comes down where it
  started twice in a row (knocked off course), that jump is skipped for 6 s. Offline audit: `Tools/Tests/NavJumps`
  (before: 445 of 1,135 Canopy jumps bonked; after: 0 bad, ~120 left out, mostly Spider/Brute bodies too big for them).
- **Awareness (decided Nov 30):** enemies **have to see you first**, but: a "!" shout alerts allies within 6 units or on
  the same platform after 0.3–0.5 s; hits and deaths are noise (same radius); waves 2+ spawn alerted; after **8 s** in a
  locked fight the still-unaware ones wake **one every 1.5 s, nearest first** (no door camping). Once alerted it **knows
  where you are for the rest of the fight** (never lost) but still needs line of sight to shoot or strike. A hidden
  Mantis doesn't shout and isn't revealed by alerts (its ambush stays).
- **Whole room alerts (Nov 30):** once **one** enemy notices you, **every enemy in the room** is alerted 0.1–0.3 s
  later (the "!" ripples across the room). The shout / noise / wake-up rules above now only matter for that first one.
- **Sneak attack: off (Nov 30).** The ×2 first slash on an unaware enemy is disabled (`EnemyBase.SneakAttacks`), not
  deleted.
- **Idea for later: stealth rooms.** A special room type where stealth and setup matter: alerts stay local (no
  room-wide alert), sneak attacks are back on, and the room rewards clearing it unseen (bonus loot, or the reward
  shrinks once you're spotted). Pairs with the alarm bellflower trap idea (§5 trap ideas) and quiet items (Smoke
  Trail, Phantom Step). Not decided.
- **Positions, not chasing:** each walker rates every reachable standing spot (distance band, height vs you, line of
  sight, travel cost, spacing from other enemies and where they're heading, your side with fewer enemies, no
  standing in hazards, no camping rope tops / the ledge right over you / the lip you'd climb onto) and goes to the best
  (`SpotPrefs` presets in `EnemyBaseTactics.cs`):

| Enemy | Preset | Spot it looks for |
|---|---|---|
| Ronin Rat | Duelist | 3.2–5 away on your level, your free side; feints (a quick step in and out). Closes in only with a free slot or when you're **open** (slash/parry recovery, Focus, just landed), never stacked behind another enemy on the same side |
| Termite | Gunner | Your level (±1), 4–8 away, clear shot |
| Weaver Spider | High ground | ~3 above you, 4–8 away, clear line for webs |
| Leaf Mantis | Perch | ~3 above you, 1.5–4.5 away (camping the ledge over you is its point); drops in with a free slot or when you're open |
| Quill Brute / Beetle / Pillbug | Charger | The far end of a flat run on your surface (Beetle and Pillbug once alerted) |
- **Spacing and personality:** ground enemies push apart to a body width (their bodies don't collide); each rolls
  ±7% speed, ±15% preferred distances, +0–0.12 s reaction and a flank tendency at spawn, so two Rats never move alike.
- **Fight director** (`AttackTokens`): melee slots **by weight** (Rat 1, Brute 2; budget 2 on floors 1–2, 3 on 3–4, 4
  deeper; one attacker can always go); any two attack starts **≥ 0.35 s apart** (→ 0.2 s deep); **ranged budget** 2
  shots/bombs/lashes per second (→ 4 deep), used by Termite, Spider webs, Crow bombs, Sniper aims, Spore Puff, Tongue
  Frog. Pincer pull grows with depth (`AIDifficulty.FlankScale`). Boss rooms exempt.
- **Dev:** the sandbox panel shows slots, shots/s, the gap and alerted count; *Show enemy paths* also draws each
  enemy's chosen spot (magenta) and a red line from slot holders.
- **Not done (ideas):** Flying Squirrel, Bats, Wasps, Crawler keep their own logic (no spots); cover-seeking for the
  Termite; group "combos" (a shot timed to a Rat's lunge).

### Enemy catalog
*Status: ✅ built (greybox) · 📝 designed, not built.* Every enemy follows the rules above.

| Enemy | Level / zone | Behavior | Teaches | Parry? | Status |
|---|---|---|---|---|---|
| **Ronin Rat** (maybe Ronin Squirrel) | Canopy; Trunk outcrops | Patrols, chases, telegraphs, then a lunging slash | Reading telegraphs, dodge or parry | Slash ✔ | ✅ `Enemy_RoninRat` |
| **Termite Soldier** | Trunk (inside) | **Moving turret (redesigned):** keeps 4–8 units away, fires a **level** bolt (straight ahead, no tracking) every **1.5 s** after a short red blink, only with line of sight and when you're within ~2 units of its height. **Drops down to follow but never jumps**, so high ground is safe from its feet but not its shots. Bolts can be slashed apart. **Charge (added so it can't camp under a platform):** while you're at its height and 2.5–12 away, it rolls every 0.5 s with a **rising chance** (+6% per miss, resets on a charge; about 2.5 s of eligible time on average, never more than 8.5 s), with a 3 s cooldown. It lowers its head (yellow blink, 0.45 s), then rams **9 units** at speed 12 and stops at ledges. **Parryable** (1.2 s stagger, ×2 damage). Ramming a wall stuns it for 0.8 s. Uses a melee slot. 60 HP, 60% knockback resist | Using cover and height; closing the gap; parrying the charge | Bolt ✘, Charge ✔ | ✅ `Enemy_TermiteSoldier` (`EnemyShooter`) |
| **Caterpillar Crawler** | Canopy; Trunk outcrops | Slow crawl along any surface (around ledges, up walls, across ceilings; knocked loose by hits), contact damage only. 20 HP, no knockback resist | Pogo | n/a | ✅ `Enemy_CaterpillarCrawler` |
| **Crow Bomber** | Canopy; Trunk outcrops | Flies, hovers ~4.5 above you (under ceilings), red blink, then drops an acorn bomb every ~1.8 s. Bombs explode on ground/contact (radius 1.3). 20 HP, knocked back in any direction | Dash | Bomb ✘ | ✅ `Enemy_CrowBomber` |
| **Bark Beetle** | Trunk (inside) | Sees you on its level → rears back (red blink) → straight charge at 13 speed that can't be knocked back. **Hitting a wall stuns it** (counts as staggered: ×2 damage, no contact damage). 50 HP, 70% knockback resist | Baiting into walls; jumping or pogoing over threats | Charge ✘ | ✅ `Enemy_BarkBeetle` |
| **Quill Brute** (porcupine) | Canopy; Trunk (inside) | **Tank, twice the raccoon's height** (hitbox 2.6×2.4, art ≈3 tall). Plods after you (1.8 speed). When you're at its height 3–14 away: **paw-scrape tell (yellow, 0.75 s)**, then a **stampede**: 13 units at speed 11. It **skids past you** (0.45 s, dust), **turns and charges again** (shorter 0.35 s tell), up to **2 charges per rush**, then stands **panting for 1.4 s** (the punish window, slow grey pulse). **Parry** a charge: 2 s stun, ×2 damage. **Ramming a wall** (or a low ledge at head height): 1.6 s stun, ×2 damage. **Bristle (anti-hug):** spend 0.7 s within 2.6 units of it or on its back and it **bristles** (red, 0.5 s) and fires **7 quills** in a fan over its back (unparryable, slashable, short arcs); 3 s cooldown, never during a charge, and it waits until a stun/pant ends. **Super armor** during scrape, charge and bristle. 160 HP, 0.9 knockback resist, threat cost **5**, **max 1 per room**, spawns on the floor (lane ≥ 7) | Parrying a big attack; baiting into walls; not face-tanking | Charge ✔, Quills ✘ | ✅ `Enemy_QuillBrute` (`EnemyQuillBrute`) |
| **Weaver Spider** | Canopy; Trunk (inside and outcrops) | **As tall as the raccoon, twice as long** (hitbox 2.6×1.3). Keeps 4–8 away and jumps between platforms freely. **Web shot** every 2.4 s (red tell, abdomen up, 0.4 s): an aimed glob that **doesn't hurt but webs you**: half run speed, 70% jump speed for 1.6 s. **Dash to tear free.** Webs can be slashed out of the air, and a miss that lands on a floor leaves a **web patch** (2.4 wide, 6 s, slows like sap, one slash clears it, max 4 at once). **Pounce:** when you're 2.5–7.5 away (and within 4 height): rising chance (+12% per 0.4 s roll, 2.5 s cooldown), **always when you're webbed** (web → pounce combo). Crouch tell (yellow, 0.4 s), then a leap on an arc to where you're heading; the bite is **parryable**: flips it onto its back (1.6 s stun, ×2 damage). A miss leaves it open for 0.55 s. Mid-air hits don't knock it out of a pounce. 45 HP, 0.25 knockback resist, threat cost 3, role Ranged | Dashing out of trouble; parrying a fast leap; slashing projectiles | Bite ✔, Web ✘ | ✅ `Enemy_WeaverSpider` (`EnemyWeaverSpider`) |
| **Leaf Mantis** | Canopy; Trunk (inside and outcrops) | **Patient duelist**, raccoon height. Hides as a leaf until you're within 5. Alternates **guard** (green glow, 1.2 s: your slashes are blocked and it **counters** instantly, unparryable; a **pogo on its head shatters the guard**: 1.4 s stun; item effects still hurt it; waiting it out leaves it open 0.8 s) and a **double-slash lunge** (yellow tell 0.32 s, **parryable** → 1.2 s stagger). Guards 75% of the time when you've been swinging nearby. 50 HP, 0.2 knockback resist, threat cost 3 | Reading instead of mashing; parry timing; pogo | Lunge ✔, Counter ✘ | ✅ `Enemy_LeafMantis` (`EnemyMantis`) |
| **Pillbug Roller** | Trunk (inside) only (out of the Canopy Nov 28) | **Armored front:** slashes from the side it faces clang off and push you back (down-slashes and item effects get through; it turns to keep the armor toward you). Sees you on its level → curls (red, 0.45 s) and **rolls** at 10, **bouncing off walls** (3 bounces) and off ledges, armored all round except to **pogos**. Then **dizzy** 1.4 s: no armor, ×2 damage. 45 HP, threat cost 2 | Getting behind; pogo; punish windows | Roll ✘ | ✅ `Enemy_PillbugRoller` (`EnemyPillbug`) |
| **Wasp Nest** (+ Wasps) | Canopy; Trunk (inside) | **Swarm spawner.** Hangs from a ceiling; every 3 s buzzes (red) and releases a **wasp** (max 4). Wasps (8 HP, one slash) circle you, **freeze (red, 0.4 s) and dart** in a straight line (unparryable); the nest lets **one dart at a time**. Kill the nest to stop the swarm (survivors turn **frenzied**). Wasps join the room's fight but cost no budget and drop no shinies. Nest 40 HP, threat cost 3, max 1 per room | Priorities; area-damage builds | Darts ✘ | ✅ `Enemy_WaspNest`, `Enemy_Wasp` (`EnemyWaspNest`, `EnemyWasp`) |
| **Spore Puff** | Trunk (inside) | Rooted (immovable). When it sees you: swells (red blink) and fires a fan of 3 slow, gently homing spores every 3 s. **Spores pop with one slash.** 30 HP | Area control and positioning | Spores ✘ | ✅ `Enemy_SporePuff` |
| **Heartwood Borer** (Dec 2) | Trunk (inside) | **Tunnels** unseen and untouchable toward you (a dust trail shows where), a **red crack** (0.6 s) on a floor about 3 from you, then **pops out** (harmless) and fights: **spear lunge** (yellow 0.5 s, reach ≈3, parryable → 1.2 s stun, ×2). After **2 lunges** it burrows again (hittable while it digs) and pops out somewhere else. 30 HP, threat cost 2, max 2 per room | Reading the floor; parry timing | Lunge ✔ | 🧪 `Enemy_HeartwoodBorer` (`EnemyHeartwoodBorer`) |
| **Amber Slug** (Dec 2) | Trunk (inside) | Crawls at 1.2 leaving a **sap trail** (slows you, 4 s). Every 3.5 s: **orange** rear-up, then lobs **2 sap globs** in arcs (one at you, one past you): 1 mask, slashable, each leaves a **sap puddle** 3 wide for 5 s. Pogo-friendly back. 60 HP, 0.6 knockback resist, threat cost 2 | Fighting from above; moving | Globs ✘ | 🧪 `Enemy_AmberSlug` (`EnemyAmberSlug`) |
| **Shellback Snail** (Dec 2) | Trunk (inside) | The **shell blocks slashes from behind and above** (clank, small push back); pogoing it always bounces you (a stepping stone) but does no damage. **The face is the weak spot.** Turns every 3–5 s and 0.6 s after you get behind it. Slime trail slows you. **Head jab** when you're in front within 2.5 (yellow 0.45 s, **parryable**: 1.5 s stun and the shell stops blocking, ×2 from any side). 55 HP, 0.7 knockback resist, threat cost 2 | Fighting the face; parrying to open it | Jab ✔ | 🧪 `Enemy_ShellbackSnail` (`EnemyShellbackSnail`) |

**Bosses**

| Boss | Level | Idea | Status |
|---|---|---|---|
| **The Nest Mother** (the egg-thief bird from the intro; decided Nov 30) | 1, Canopy | Feather Spray (jump/stay low through feather walls), Pounce (unparryable landing shockwave, beak stuck after), Tracking Bombs (3 yellow: parry one back at her and the rest break; red pogo orbs built but off), Dash Slash (short glint, parryable slash across the screen); phase 2 at half health. Details: Enemies.md | 🧪 built Nov 30 |
| **The Termite Queen** (decided Nov 30) | 2, Trunk | Rooted in the middle of a plain 2×2 arena. Call the Colony (columns from tunnels in both walls crawl to her), Brood Burst (workers hatch around her and march out to the walls), Acid Spit (slowing puddles), Royal Pulse (red: shockwave all around her, then she rests); pogo her for ×2; phase 2 at half health. Details: Enemies.md | 🧪 built Nov 30 |
| **Old Brock** (badger sensei) | 3, Roots | A duel with the old master: parryable combos with feints, a counter stance, dig bursts, blinding dirt | 🧪 built Dec 2 |

**Shared enemy rules (decided)**
- Bodies are solid and contact damage is on, from any side including the top, except while **immobilized** (staggered or AI off).
- Enemies pass through each other.
- Player hits knock enemies back. Knockback briefly overrides AI movement, but attack timers
  keep running (poise): hits push an enemy but don't cancel its attack.
- Heavier enemies use higher knockback resist (Crawler 0, Ronin Rat 0.15, Crow 0.2, Weaver Spider 0.25,
  Termite Soldier 0.6, Beetle 0.7, Quill Brute 0.9, Spore Puff 1 = immovable).
- **Big enemies (decided Nov 28):** sized against the raccoon (≈1.5 units tall). Ground spawns check **headroom** for
  the enemy's whole body, so a tall enemy never starts wedged under a low platform. `EnemyBase.MaxPerRoom` caps how
  many of one type a group can hold (Quill Brute: 1).
- **Slash-only defenses (Nov 28):** `DamageInfo.IsSlash` marks the player's direct slashes, so guards and armor
  (Leaf Mantis, Pillbug) can block slashes while **item effect damage always gets through** (a build interaction).
  A down-slash (pogo) on them is checked separately.
- **Spawned helpers (Nov 28):** enemies made mid-fight (a nest's wasps) join the room's fight through
  `Room.AddToFight`, so the room clears only when they're dead too.
- **Status effects (first one, Nov 28): Webbed.** Slows run and jump; dashing breaks it. Shown as a pale shimmer on
  the raccoon.
- **Projectiles (decided):** acorn bombs and spores are unparryable. **Acorn bombs:** you can pogo off them,
  which pops them harmlessly. **Spores:** one slash pops them. Explosions only hurt the player.
- **Staggered = immobilized** for every enemy: parried Ronin Rat/Termite, wall-stunned Beetle, and
  **any enemy hit by a stagger effect** (Wall Slam). Every enemy can be staggered: Crawler, Crow and Spore Puff use
  a generic stagger (stops acting, blue tint), and the Ronin Rat/Termite/Beetle use their own stagger states.
  Exploit Weakness and the ×2 stagger damage apply to all of them.

**Spawn pools (built). Canopy enemies unlock floor by floor (decided Nov 28):** each floor's list is what it allows.
A room's own enemy types only use the unlocked ones (if none are unlocked, the room uses the floor's list). Since
Nov 29 an encounter set with a locked enemy is skipped (see Encounter sets).
| Floors | Inside / main | Outside (outcrops) |
|---|---|---|
| Canopy 1 | Ronin Rat, Caterpillar Crawler, Crow Bomber, Termite Soldier, Spore Puff (Termite + Puff moved here Nov 29, for now; Pillbug Roller is Trunk only) | — |
| Canopy 2 | + Leaf Mantis, Bark Beetle | — |
| Canopy 3 | + Weaver Spider (the hardest so far), Quill Brute, Wasp Nest | — |
| Trunk 1 (floor 4, Dec 2) | Termite Soldier, Bark Beetle, Spore Puff, Ronin Rat, Amber Slug, Heartwood Borer | Ronin Rat, Crow Bomber, Caterpillar Crawler, Weaver Spider, Leaf Mantis, Sniper Crow, Flying Squirrel (all Trunk floors) |
| Trunk 2 (floor 5) | + Leaf Mantis, Weaver Spider, Pillbug Roller, Shellback Snail | |
| Trunk 3 (floor 6) | + Quill Brute, Wasp Nest | |


---

## 5. The tree & procedural generation
> *Superseded in part (Dec 2026):* floors become a **fixed path of slots filled by hand-made rooms** with set encounter
> sets (see "Direction"). The generator sections below describe what's built today and stay as reference.

### Structure
- **Planned run structure: 3 levels, separated by bosses.** Each level is a biome made of
  several procedurally generated floors and ends in a boss floor. Beating the boss
  unlocks the descent into the next level:
  ```
  Level 1 (floors 1..n) → Boss 1 → Level 2 (floors) → Boss 2 → Level 3 (floors) → Boss 3 / final
  ```
  The floor count per level is still open (3 is the current guess). This maps directly onto
  the existing data: a level is a run of `FloorConfig`s that share a biome's templates and
  enemies, and the last one has `isBossFloor` checked.
- A **run** is a list of **floors**. Each floor has its own `FloorConfig`: grid size,
  room count, template pool, enemy pool, and whether it's a boss floor.
- When the player drops through the floor's **Exit**, the current floor is destroyed and
  the next one is generated. Going back up is impossible because the old floor no longer exists.
- Every floor is generated from `runSeed + floorIndex`, so a seed reproduces a run
  (useful for bug reports and daily runs later).

### Floor layout algorithm (Spelunky-style, in `FloorLayoutGenerator`)
1. The floor is a grid of cells, for example 5 wide × 4 tall. Each cell is one room.
2. **Critical path:** start in a random top-row cell. Walk left/right randomly and
   occasionally step **down**. Stepping down from the bottom row makes that cell the **Exit room**.
   The path only ever goes sideways or down, so you never need to climb.
3. **Branches:** keep adding side rooms off existing rooms (left or right only) until the
   floor reaches its target room count. Branches are dead ends, which makes them good
   places for treasure and shops.
4. **Assign types:** first path room = Start, last = Exit, the deepest dead end = Treasure,
   another dead end = Shop on some floors, and everything else = Combat.
5. Connections are stored explicitly. Two rooms can sit next to each other without being connected.

### Generation v2: varied room sizes and door positions (decided; steps 1–3 built, Tilemap authoring next)
*Superseded (Dec 2026) by the fixed path of slots ("Direction"); kept for reference.*
**Why:** identical room sizes with doors always in the same spot feel samey. The target is Silksong /
Hollow Knight-style variety: rooms of different shapes, and a door can open onto a platform near the top of the next
room. The current system (one size, fixed door positions; see below) stays until v2 replaces it.

**Approach: a finer grid + door slots** (keeps generation reliable while allowing variety)
1. **Base cell ≈ 24×16 units** (down from 40×24). A room covers 1+ cells: 1×1 small rooms, 2×1 halls,
   1×2 / 1×3 shafts, 2×2 arenas. The camera clamps to each room's own rectangle (small rooms feel tight, big ones scroll).
2. **Door slots:** every cell edge has **3 slots**. Side edges: low / mid / high. Top and bottom edges: left / center / right.
   Templates list which slots have doors. A connection picks a slot **both** rooms have, so doors always line up.
3. **Reachability per template:** each template records which doors can reach which with the base moves.
   Arriving high and leaving low is fine (drop down); a high door is only used as an exit if the room lets you climb to it.
   Doors that need an ability (double jump, wall cling…) are **ability gates** (ties into "Ability-gated arenas").
4. **Three-step generation:** (a) place room footprints going down the tree; (b) choose connections (critical path +
   branches); (c) assign templates so every connection shares a slot and the critical path is reachable (backtracking).
5. **Kept from v1:** blockers on unused doors, combat lock-in, Trunk inside/outside zones (column ranges on the finer
   grid), shafts (now real tall rooms), room skins, room types, seeds.

**Authoring:** rooms move to **hand-painted Tilemap prefabs**: paint the room with the level tiles, place `DoorSlot`
markers, and set the size in cells. An editor validator flags misplaced doors and unreachable exits. Code-generated greybox
rooms are kept only as test filler.

**Status (built):**
- `FloorLayoutGeneratorV2` (pure C#): footprints, critical path (sideways/down only), dead-end branches (zone-aware),
  room types, shafts (tall path rooms you drop through), and template assignment with **slot matching** and
  **reachability** (path exits and both ends of branch links must be reachable). Retries until solvable.
  Tested on 10,000 floors: 0 failures, 0 unsolvable, rooms 1×1 to 2×2 and 1×3, ~22% of side links use the high slot.
- `RoomTemplate2`: size in cells, door list (cell, side, slot, reachable, blocker), spawn points. The Scene view
  draws the cell grid, every possible slot, and your doors (green = reachable, orange = entry only).
- `FloorGenerator` builds V1 or V2 per `FloorConfig.generation`; `Room` is generator-agnostic; the minimap draws
  multi-cell rooms. **Boss floors still use V1** for now.
- Placeholder rooms (*Raccooninja ▸ Build Generation V2 Content*): 15 Canopy (pixel-art skin), 10 Trunk, 4 outcrop
  rooms in 5 sizes. Each edge cell has 2 of 3 slots (any two rooms can always connect), and auto-built ledge +
  zigzag stairs make every raised side door reachable (steps ≤ 3.0 vs jump 3.8). Grids: Canopy 8×6 cells,
  Trunk 7×9 with trunk columns 2–4. *Use Generation V1* switches back.
- **Item pass (Dec 2):** 8 new items (Items.md): **Firecracker Pelt** (kills can explode, chaining), **Domino Tile**
  (overkill jumps), **Rubber Band** (waves and parried shots bounce), **Trophy Fangs** (+4% damage per enemy type
  killed), **Stampede Horns** (sprint into enemies to launch them), **Spirit Jar** (kills store homing wisps),
  **Taiko Drum** (combo: up to +50% damage and attack speed until hit), **Amber Coffin** (kills leave standable amber
  blocks that shatter into shards). Items can now show a counter under the Ki bar (`UpgradeEffect.HudText`).
  Placeholder icons in `item_icons.py`. Unity: *Raccooninja ▸ Build Upgrade Items*.
- **AI going down (Dec 2):** enemies got confused at ledges: past the end of a surface (still touching it) they
  thought they were nowhere, so they stopped half over the edge or turned back. Now a drop is a committed move
  (`NavMove.Dropping`): walk straight off, then steer onto the landing spot while falling; a drop that keeps failing
  is left out for a while, like jumps. New **drop-through-plank** edges (`NavEdgeKind.DropThrough`; the enemy stops
  over the landing and passes through the plank for a moment), so plank floors running wall to wall no longer strand
  enemies. Drops onto a ledge that sticks out only a little past the one above are kept now. In-game nav graphs now
  mark planks as one-way, as the jump audit always assumed. Audit: `Tools/Tests/NavJumps` with `-- -down` (0 stranded
  surfaces in 43 rooms; jump audit still 0 bad).
- **Base kit rework (Dec 2):** the parry covers the whole body again and **blocks projectiles** (pops them; Mirror
  Shell sends them back; the Nest Mother's feathers and red orbs are `unblockable`). Slashing shots apart moved to a
  new Common, **Arrow Cutter** (replaces the cut Whirlwind Guard). Unity: *Raccooninja ▸ Build Upgrade Items*.
- **Hub design (Dec 2; steps 1–2 built):** the Crown Nest lobby is decided (§3 "The hub"): the cold open on the first
  launch, then a one-screen nest with NPC and station slots, Badger Sensei (combat and build fundamentals), Tinker
  Squirrel (workbench), a mask rack (cosmetics wait for the raccoon rework). Shinies stay per run; Trash Tokens are
  the meta currency. The Moth Fortune-teller is on hold. **Built:** the greybox nest (*Raccooninja ▸ Build Hub (Crown
  Nest)*), walk off its edge to start a run, death/win → *Back to the nest*. **Steps 3–4 + tokens built (same day):**
  the cold open (first launch, saved), the Old Badger + dummy (after the first death), Tinker (freed from a cage on
  the Trunk), Trash Tokens from bosses, and Tinker's workbench (3 tokens: smith a Common to start the next run with).
  Playtest fixes: the cold open's raccoon was invisible (copied after the player was hidden); world-space labels
  (speech bubbles, prompts) turned white on mouse hover (IMGUI hover colour).
- **Next:** hand-painted Tilemap room workflow + validator (step 4).

### Generation v3: rooms joined by corridors, Gungeon-style (decided and built Nov 28)
*Superseded in part (Dec 2026): the random layout gives way to a fixed path of slots ("Direction"). Its corridors live on
as the short hallways between rooms (⚑ flagged for rework).*
**Why:** the user wants maps that **flow from room to room** (like Enter the Gungeon), with rooms of any layout or size,
instead of every room fitting a 24×16 grid. That also gives tall rooms (16×24, a 16×48 shaft) and one-off shapes for free.

**How it works:**
1. **Flow first.** Each floor builds an abstract graph of roles: the main path from start to exit, plus branches for
   treasure, shop, bath, secret and challenge. Pacing, reserved branches and one bath per level plug in here.
2. **Free exits.** Rooms declare exits anywhere along their edges, snapped to tiles (side exits 3 tall, top/bottom
   4 wide). Existing rooms convert their door slots to exits. In the room tools, you click on a wall to add an exit.
3. **Placement by growing.** For each flow link, pick a room for the role and an exit pair, then place the new room so
   a corridor can join them without overlapping anything. Retry or back up on failure.
4. **Corridors**, built around gravity:
   - **Tunnel:** horizontal, can include one step.
   - **Drop:** vertical fall, with a catch ledge if it's long.
   - **Climb:** an auto-placed rope.
   - **L-bend:** a tunnel plus a drop or climb.

   Rooms whose exits line up exactly just share the door.
5. **Everything else carries over:** room roles, pacing, encounters, spawn planner, totems, bath, secret walls, lock
   spikes, hand-made rooms. The minimap draws real room shapes plus corridors; the camera treats corridors as rooms.

**Decisions (Nov 28):**
- **Corridor length:** mostly short (2–10 tiles), with **occasional longer ones that hold a platforming hazard**.
- **Climbs:** OK, but only in **side branches**. The main path only goes sideways or down.
- **Corridor contents (for now, likely redesigned):** a chance of shinies or a lone weak enemy.
- **Corridors as special rooms:** the user may use corridors for **non-combat encounters** later (NPCs, events,
  puzzles), so corridors should be able to carry content like rooms do.
- **Old rooms stay** in the mix for now. **The user plans to hand-make one or two rooms of each size** as references to
  base generation on, and may eventually move to only hand-made rooms.
- **V2 stays as a fallback:** floors get a "V3" generation option until V3 has proven itself.

**Build steps:**
1. Free exits (keep V2 working; convert existing rooms).
2. The V3 generator as pure logic, tested with 10,000 floors (all connected, no overlaps, main path descending, every
   role placed).
3. Corridor building (tiles, collision, blockers, ropes, catch ledges, longer hazard corridors).
4. Hook-up (floor builder, minimap, camera, locking, dev tools).
5. Room tools: click-to-place exits, new size presets (16×24, 16×48).
6. Content pass with the user's reference rooms; tune corridor length and how compact maps are.

**As built (Nov 28):** steps 1–5 are done; step 6 is the user's next pass.
- **Generator** (`FloorLayoutGeneratorV3`, pure logic, 1-tile grid, y up):
  - **Main path:** grows from the start room. Each new room tries the previous room's free exits, with a random corridor
    shape for each pair.
  - **Corridor shapes:**
    - **Tunnel** (55%): 2–10 long, flat or one step up to 3.
    - **Shaft** (26%): a 4-wide vertical piece between two tunnel runs, for a 4–10 height change. Main path: down only
      (but **climbable back up**, Nov 28). Branches: either way. **Every shaft has a rope** (main-path ones too, since
      Nov 28, so every side-to-side corridor works both ways). **The rope runs up through a jump-through plank** level with the
      upper tunnel's floor, so at the top you climb onto the plank and walk off (fixed Nov 28: a rope ending in open
      air left players stuck at the bottom of treasure/branch shafts). Going down, Down drops through it or grabs
      the rope. The harness checks every side corridor both ways: each shaft's rope runs from the low floor to a
      plank at the high floor, tunnel steps are at most 3, hazard tunnels are flat.
    - **Hazard** (~14%): 16–24 long, 6 tall, a thorn floor crossed by stepping stones or pogo orbs. The thorns start
      **5 tiles in from each doorway** (decided Nov 28), so you don't run straight into them.
    - **Drop** (6%): straight down from a floor exit into a ceiling exit (main path only).
  - **Branches:** treasure, shop and bath first (required), then secret, challenge and filler fights (fillers can be 2
    deep). Side exits only, so you can always walk back.
  - **Spacing:** rooms keep a 1-tile gap. Corridors only touch their own two rooms, and the space under the exit
    room's floor hole is kept clear.
- **Tested:** 10,000 floors per biome profile, about 4–5 ms per floor. 0 failures, 0 unsolvable. Every check passes: no overlaps, corridors meet their exits, the main path never goes up, every side
  corridor (main path too) is two-way with ropes in shafts, and every required room is placed.
- **In Unity** (`FloorGenerator.BuildV3`):
  - **Corridors** are non-combat `Room`s (type `Corridor`) with tiled walls, a dark backdrop, ropes, thorns and orbs.
  - **Contents:** 30% shinies; 20% one weak enemy (the cheapest in the pool).
  - **Secret corridors:** hidden behind the outer room's cracked wall.
  - **Pacing:** works the same as V2.
  - **Minimap:** draws real shapes, scaled to fit, with corridors lighter and only visited places shown. **Once a room
    is clear, its doors show** (decided Nov 28) as small marks on its edges: bright yellow = leads somewhere you
    haven't been, dim = explored. Secret doors appear once their wall is broken.
- **Free-size rooms:** `RoomTemplate2.customSize` (tiles) and free doors (`Door.free` + `opening`). The V2 generator skips
  them (`IsGridRoom`). New V2 Room has **Tall pocket 16×24**, **Tall shaft 16×48** and **Custom size**, with door spots
  spaced along every wall (side doors every 5 tiles up, top/bottom every 7 across).
  *Later:* click anywhere on a wall to add a door spot.
  **Odd sizes (noted Nov 28):** the user may start making odd-width rooms (a true center tile for ropes, orbs, pillars).
  V3 handles any size. Open idea, **on hold:** make top/bottom doors 5 wide in odd-width rooms so they can be centered
  (4-wide doors land half a tile off-center there). Rule of thumb meanwhile: centered features are 2/4 wide in even
  rooms and 1/3/5 wide in odd ones.
- **Menus:** **Use Generation V3 (corridors)** switches every non-boss floor (and sets corridor art); **Use Generation
  V2 (grid)** switches back. Rebuilding V2 content keeps V3 floors on V3.

### Room design guide (v2, by size)
Guidelines for hand-made rooms (step 4) and for improving the placeholder builder. Numbers come from the current movement.

**Dec 2026:** every combat room is **designed around its encounter sets**: 2–3 hand-made sets of 1–3 enemies (plus
waves), where the layout gives each enemy's job room to work (a ledge for the anti-pogo enemy to guard, a lane for a
charger). Harder extra sets per room come later with difficulty levels.

**Movement metrics (design to these):**
| | Value | Design rule |
|---|---|---|
| Jump height | 3.8 | Vertical steps **≤ 3.4** (≤ 3.0 comfortable) |
| Flat jump distance | ~8 at full run | Gaps **≤ 5** comfortable, 6–7 = "skill jump", > 8 needs dash/double jump |
| Dash | ~3.5 (+ jump ≈ 10) | Dash-gaps are optional or ability-gate content only |
| Sprint jump | ≈ 11 flat (vs ≈ 8 running) | Rooms are still built and checked for running jumps, so nothing needs a sprint |
| Double jump (Cloud Step) | +2.8 height | Only for gated pockets, never the critical path |
| Player size | 0.8 × 1.5 | Headroom **≥ 2.5** above walkways, **≥ 5** where you jump |
| Camera view | 24 × 13.5 | A 1×1 room (24×16) almost fits on screen; anything bigger scrolls |

**Rules for every room:**
1. **Landing zones:** below each ceiling opening, keep a **drop lane** (the 4-unit slot plus 1 unit each side) clear
   down to a real landing: the floor, or a deliberate *catch ledge* ≥ 6 wide. No thin platforms that clip you mid-fall.
2. **Door approaches:** every raised side door has a ledge ≥ 4 wide under it and a climbable route (steps ≤ 3.4).
   Floor holes stay clear above (don't hide them under platforms).
3. **Safe entries:** no enemy spawns within 6 units of a connected door, and no hazards on landing zones or door ledges.
   The player should get a beat to read the room.
4. **One clear fighting space:** every combat room has at least one flat area ≥ 10 wide (usually the floor).
5. **Enemy fit:** ground melee and crawlers need ledges ≥ 6 wide. Beetles need a flat lane ≥ 12 and a wall to slam into.
   Crows need ≥ 6 headroom. Spore Puffs go on ledges overlooking where the player fights.
6. **Readability:** hazards and blockers always contrast with platforms. Red and bright yellow are reserved for telegraphs.
7. **Rewards** (treasure/shop) sit on solid floor near the entrance, never over a possible floor hole.

**By size**

| Size (units) | Name | Role | Layout | Enemies | Avoid |
|---|---|---|---|---|---|
| **1×1** (24×16) | *Pocket* | Connector, short skirmish, treasure nook. **The only size shops use (decided)** | Mostly flat floor, 0–2 platforms, open center. Fits on one screen, so keep it calm | 1–2 | Clutter; platforms under ceiling openings |
| **2×1** (48×16) | *Hall* | Running fights, horizontal flow | A "set piece" per half: a pit with thorns (pogo targets above it), a raised walkway, a pillar to slam beetles into. Mid-height platforms give vertical options | 2–4 (beetles shine here) | Featureless floors over ~20 units; tall stacks (only 16 high) |
| **1×2** (24×32) | *Short shaft* | Drop-through with a mid-fight | **Central drop lane clear.** One wide *catch ledge* about halfway, offset to one side, where the fight happens. Side ledges staggered left/right for climbing to raised doors | 2–3 (crows, a puff on a ledge, crawlers on ledges) | Platforms stacked in the lane; enemies right under the entry |
| **1×3** (24×48) | *Deep shaft* (Trunk signature) | The long fall | Lane clear top to bottom. Hazards (thorns, splinters) on the **side walls**, not the lane. Optional pogo targets *in* the lane for skilled bounces. 1–2 rest ledges off-lane. The fight is at the bottom (the room locks as you fall in, so the floor seals and you land in an arena) | 2–3, mostly flyers and wall-side | Solid platforms across the lane; long climbs as the critical path |
| **2×2** (48×32) | *Arena* | Main combat, mini-boss space | Three tiers (floor, mid, high). **At least one platform route all the way across** (decided), so fights spread off the floor and enemies can cross. Platforms ≥ 6 wide. Mostly symmetrical so it's easy to read. Doors at different heights land on tier ledges | 4–6, tiered | Mazes; tiny platforms; enemies spawning on top of entries |

**Level flavor per size:** Canopy halls are branch walkways with leaf gaps; Canopy arenas are leafy clearings with
nest platforms. Trunk shafts are bark tunnels with sap ledges and mushroom pads; Trunk arenas are carved heartwood
chambers. Outcrop halls are a long branch out into the open.

**Applied (built):**
1. **Placeholder builder** follows the guide per size: pockets (0–2 small platforms), halls (a thorn strip with pogo targets
   in one half, a walkway and pillar in the other), short shafts (a wide catch ledge plus an opposite ledge), deep shafts (rest
   ledges, pogo targets *in* the lane, thorns on side walls), arenas (a **bridge across the room**: an arch of ≥ 6-wide
   platforms at heights 4 → 7 → 9.5 → 7 → 4 with gaps ≤ 3, plus two high perches over its ends. Bridge pieces may cross
   drop lanes because they count as catch ledges. Above the bridge's middle is a **symmetric brick-stacked pyramid**:
   a platform over each inner gap (one jump above the higher neighbor), then one over each piece that has upper platforms
   on both sides (12.5 and 15.5 in a full-width arena). It's orderly, never a stack straight up, and the middle is never
   empty).
   **Wall stairs (decided): one zigzag per wall** through a ledge under every raised door on that wall. Consecutive steps
   always switch between the wall column and the inner column, so no step is stacked right above another and blocks the
   jump. Before this fix, two raised doors on one wall made two overlapping zigzags. **Shafts always
   have a centered ceiling opening**, so the drop lane never collides with the wall stairs. Other rooms pick ceiling slots
   away from stairs. Enemy spawns skip door safe zones and drop lanes. (The generator stays 100% solvable with these
   constraints in the 10,000-floor test.)
2. **Validator** (`RoomValidator`, *Raccooninja ▸ Validate V2 Rooms*, or right-click a `RoomTemplate2` ▸ *Validate Room*)
   reads the room's real colliders and checks: doors on edges with blockers, clear drop lanes (wide catch ledges allowed),
   uncovered floor holes, a ledge ≥ 3.5 under each raised door, **reachability from the floor** (rise ≤ 3.4,
   gaps ≤ 5), headroom ≥ 2.5, a ≥ 10-wide fighting space, and spawns ≥ 6 from side doors and out of drop lanes. It runs
   automatically after *Build Generation V2 Content*.
3. **Scene-view overlays** on `RoomTemplate2`: blue drop lanes and floor-hole zones, orange door safe-zone circles,
   plus the existing cell grid, slots and doors.

### Hand-made rooms: tools (built Nov 28)
- **Paint tiles** (palette "Raccooninja Rooms"):
  - **Solid layer:** Wall, Floor, Ceiling and Bark (full blocks), Platform (top half, thin), Mushroom (bounces you),
    **Pogo Orb** (not solid; one orb per tile. **Cuphead-style (Nov 28): in the air, touch it and press Jump to spring off it**, as high as a pogo; it refreshes your air jump (not your dash) and is used before your double jump. Down-slashing it still pogos you. Added so platforming doesn't demand the pogo, which is already strong against enemies; `PogoOrb`), **Rope** (a vertical run of rope tiles is
    one climbable rope), **Plank** (jump-through platform, top half of the cell).
  - **Ropes layer** (added Nov 28): ropes live on their own layer, drawn over Solid, so a rope can run through planks,
    floors or platforms. Every bake moves rope tiles from any other layer onto it. **Room Tools ▸ Bake All Hand Rooms**
    bakes every hand room in one go (handy after tool changes like this).
  - **LockSpikes layer:** spikes that pop up when the room locks for a fight and retract when it's cleared (paint
    anywhere, even in doorways). The door buttons ignore clicks while a paint tool is active.
  - **Hazards layer:** Thorns (bottom half, hurts), Sap (slows you).
  - **Decor layer:** anything, with no collision.

  Tiles are 1 unit; a 1×1 room is 24×16 tiles.
- **Door spots:** side doors are 3 tiles tall (slots at 1, 6 and 11 tiles up in each cell); top and bottom doors are
  4 tiles wide (slots 3, 10 and 17 tiles in). Baking opens the chosen ones and walls up the rest.
- **Baking** merges tiles into rectangles (rows first), because the physics, enemy AI and validator all work on boxes.
- Hand rooms get **weight 3** (the placeholders have 1), and **Build Generation V2 Content keeps them** in the floors.

### Mock-up rooms (built Nov 28)
Five rooms in the style of the user's hand rooms, as starting points to play, edit or copy. They live in
`Prefabs/Rooms/<area>/Mockups` (Nov 30; was RoomsV2/Mockups) and are ordinary hand rooms (open, repaint, re-bake). Built by *Raccooninja ▸ Room Tools ▸ Build
Mockup Rooms* from text layouts in `Editor/RoomMockups.cs`; it never overwrites an existing mock-up (delete one to rebuild
it). Bake All, the floor lists and Play This Room treat the Mockups folder like the Hand folder.

**Design philosophy (taken from Canopy_Hand_01–03):** thin walls and an open, readable middle; **one idea per room**;
built around **specific enemies** (room enemy types + spawn markers); ropes, planks, wind and traps only where they link
sections, help platforming, or change how you fight that enemy. Preset sizes only for now (custom sizes later).

| Room | Size | Biome | Enemies (types; markers) | The idea |
|---|---|---|---|---|
| **Mock_StampedeLane** | 2×1 hall | Canopy | Quill Brute, Crow, Crawler; brute always, crow 50%, crawler 50% | A long lane for the Brute's charge with a **bark stump in the middle** to bait it into (wall stun; you hop the stump). **Ropes up to plank perches** at each end to dodge a charge (stay too long above it and it bristles). A high center platform for a crawler and room for a crow |
| **Mock_WebShaft** | 1×2 shaft | Canopy | Weaver Spider, Crawler; spider always, 2nd spider 60%, crawler 50% | **Plank shelves strung on one central rope**, alternating sides, so the spiders leap between shelves while you climb. An **updraft** on the right lifts you through the first shelf. Webs push you to choose the rope or a dash |
| **Mock_RatDojo** | 1×1 pocket | Canopy | Ronin Rat; one always, a 2nd 50% | You **drop in from high side doors** into a sunken ring between two raised wood ledges. **Spike traps** in the ring's center punish standing still; a center perch the rats leap to |
| **Mock_TermiteDescent** | 1×3 deep shaft | Trunk inside | Termite, Spore Puff, Beetle; termites 100/70%, puff 50%, beetle 60% | **Zig-zag landings** you drop down; **bark cover** on each landing against the level bolts. Termites follow you down (they never climb). A **spike trap** at the last drop edge; **ropes lead back up**; a beetle lane on the bottom floor |
| **Mock_BorerBurrow** (Dec 2) | 1×1 | Trunk inside | Borer, Termite; A: 2 Borers · B: Borer + Termite | A hollow floor with two little mounds; **borers tunnel under it and pop out beside you**. Wood ledges get you off the floor while you read the cracks |
| **Mock_AmberSeep** (Dec 2) | 1×1 | Trunk inside | Slug, Puff; A: Slug · B: Slug + Puff | **Sap pools on both sides of the floor**; the slug crawls the dry middle. Low planks up to door ledges, high planks above (a puff sits there): fight it from above |
| **Mock_SnailCrossing** (Dec 2) | 1×1 | Trunk inside | Snail, Spider, Slug, Rat; A: 2 Snails · B: Snail + Spider · C (Trunk 1): Slug + Rat | A flat crossing with **bumps the snails turn at**; **drop off a ledge in front of a snail** to hit its face |
| **Mock_KnotholeLookout** (Dec 2) | 1×1 | Trunk outcrop | Crow, Mantis, Sniper, Rat; A: Crow + Mantis · B: Sniper + Rat | Leaf platforms outside a knothole, an **updraft to a high perch**; a mantis waits while a crow bombs. A floor hole leads down |
| **Mock_TermiteGallery** (Dec 2) | 1×1 | Trunk inside | Termite, Pillbug, Puff; A: 2 Termites · B: Pillbug + Termite | **Two tiers joined by stair ramps** (floor → raised floor → high gallery); termites snipe along each tier |
| **Mock_SapCanal** (Dec 2) | 2×1 | Trunk inside | Slug, Beetle, Termite; A: 2 Slugs · B: Slug + Beetle, then a Termite (wave 2) | A **long sap canal** with **wood islands** (the beetle rams them) and a **plank bridge** between them |
| **Mock_HeartwoodHall** (Dec 2) | 2×1 | Trunk inside | Borer, Brute, Rat; A: Borer + Brute (Trunk 3) · B: 2 Borers + Rat | **Ramps up to a walkway** around a big **center pillar**; borers pop out on either level, the brute rams the pillar |
| **Mock_ShellLedges** (Dec 2) | 1×2 shaft | Trunk inside | Snail, Puff, Borer; A: 2 Snails · B: Snail + Puff · C (Trunk 1): Borer + Puff | **Snails patrol staggered ledges**; pogo their shells on the way down (always bounces), land facing one to hit its face. Ropes back up |
| **Mock_BorerChimney** (Dec 2) | 1×2 shaft | Trunk inside | Borer, Spider; A: 2 Borers · B: Borer + Spider | **Thick bark walls** the borers bore through, **catch ledges** halfway down; they pop out wherever you land |
| **Mock_SapFalls** (Dec 2) | 1×3 deep shaft | Trunk inside | Slug, Snail, Termite, Borer; A: Slug + Snail + Termite · B: Slug + 2 Snails · C (Trunk 1): Slug + Termite + Borer | A long drop past **sappy rest ledges** and **thorny walls**, **pogo orbs in the lane**; the fight is at the bottom. Ropes back up beside the lane |

**Needs:** run *Build Enemies* first (the markers point at the Quill Brute and Weaver Spider prefabs).

**15 more Canopy rooms (built Nov 28, for the v1 Canopy prototype).** Same philosophy; together the mock-ups used
**every enemy about equally** (each type is featured in 4–5 rooms). Rooms list their own enemy types, so Trunk enemies
(Termite, Beetle, Spore Puff) now appear in Canopy rooms too.

| Room | Size | Enemies | The idea |
|---|---|---|---|
| **Mock_MantisGrove** | 1×1 | Mantis, Puff, Crawler | Leaf perches at three heights where mantises wait; drop onto their heads to break a guard |
| **Mock_BeetleRamp** | 2×1 | Beetle, Rat | Beetle steps: beetles charge down a stepped floor and drop off each step; dodge up onto the planks (was Pillbug Ramp) |
| **Mock_NestHollow** | 1×1 | Nest, Beetle | A nest under the central beam; jump-slash it from the side planks while a beetle patrols the floor |
| **Mock_SporeGallery** | 2×1 | Puff, Rat, Mantis | Puffs on high perches rain spores; advance from bark cover to cover, hop up to pop them |
| **Mock_BeetleBridge** | 2×1 | Beetle, Crow, Spider | A long plank bridge over thorns; beetles charge along it, so jump them or climb to the perches |
| **Mock_RatRooftops** | 2×1 | Rat, Spider, Termite | Broken wood rooftops with **mushroom-bounce gaps**; rats leap gap to gap, a termite snipes from a roof |
| **Mock_CrowCliffs** | 1×2 | Crow, Rat, Mantis | Drop down wide wood ledges under crow bombs; **log stubs** zig-zag back up |
| **Mock_TermiteBunker** | 1×1 | Termite, Rat | Termites on ledges either side, a sunken middle with cover and an **escape hole** (floor door); a rat duels you in the pit |
| **Mock_WaspChimney** | 1×3 | Nest, Spider, Puff | A tall climb: an **updraft carries you into a rope**, then a second updraft; a nest hangs under the middle ledge |
| **Mock_MantisReeds** | 2×1 | Mantis, Spider, Termite | Bark stalks of different heights to weave over; mantises hide between them, a spider leaps over the stalks |
| **Mock_BruteGauntlet** | 2×1 | Brute, Termite, Rat | The brute owns the floor lane while a termite snipes from a high shelf; climb the rope to silence it |
| **Mock_SniperRoost** (Nov 29) | 2×1 | Sniper Crow, Rat, Caterpillar, Termite | A crow on a high ledge at the far end; advance between bark cover, climb the rope to knock it off. Floor hole |
| **Mock_BatBelfry** (Nov 29) | 1×1 | Bat Roost, Crow, Rat, Caterpillar | Roosts in pockets of a low arched ceiling; fight the swarm on the open floor. Floor hole |
| **Mock_FrogPond** (Nov 29) | 2×1 | Tongue Frog, Puff, Rat, Termite, Caterpillar | A sap pool slows you on the floor; lily planks where frogs sit and lash across |
| **Mock_SquirrelHollow** (Nov 29) | 1×2 | Flying Squirrel, Bat Roost, Sniper Crow, Caterpillar, Crow, Rat | Tall walls the squirrels climb; one wide catch ledge where you fight their swoops |
| **Mock_GliderGap** (Nov 29) | 2×1 | Flying Squirrel, Sniper Crow, Rat, Termite, Crow, Caterpillar | Two bark towers split the hall (ropes up both sides); squirrels swoop across, a sniper watches. Floor hole |
| **Mock_FrogSteps** (Nov 29) | 1×1 | Tongue Frog, Termite, Rat, Puff, Caterpillar | A short stair to a raised door; frogs on the steps lash down at the open floor |
| **Mock_CrawlerCave** (Nov 29) | 1×1 | Caterpillar, Crow, Bat Roost, Rat, Wasp Nest | Low overhangs where caterpillars cling to walls and ceilings; pogo them as they drop |
| **Mock_TreetopTrail** (Nov 29) | 2×1 | Sniper Crow, Crow, Rat, Termite, Flying Squirrel, Caterpillar | A broken walkway over thorn pits (shallow enough to jump out of), pogo orbs over the gaps, a high branch |
| **Mock_HotSpring** | 1×1 | none (the bath room) | A quiet grotto: a 3-wide steaming basin framed by wood lips, benches by the doors, bark stalactites. **Bath-only**: every bath (Canopy floor 2 or 3) uses it |

**Checked before building:** an offline reachability check (run, jump up to 4 onto solid / 3 onto planks, gaps up to
6, drops, ropes (≈3 past the top), updrafts (you land at most 2 rows above the updraft's top: it carries you at 9 u/s,
≈1.1 past it + a 0.9 mantle; corrected Nov 28 from 5), mushrooms (a bounce reaches ≈4.5 tiles, 5 with a mantle), pogo
orbs (≈2.2 rise: at most 3 rows above the orb; corrected Nov 28)) confirms for every mock-up room that every door is reachable from the spawn
and back, drop-in doors land safely, and markers stand on surfaces. It caught and fixed: Rat Dojo's high doors (now a
wood step under each), Thorn Garden's drop-in doors (moved over the upper ledges, not the thorns), and Wasp Chimney's
first rope (now right above the updraft). The game's own validator still runs on bake.

**The Canopy runs on these rooms (decided and built Nov 28).** Canopy floors (1–3) now use only the 3 hand-made rooms
and the 19 Canopy mock-ups (V3). The 15 generated Canopy placeholders (`Canopy_1x1_0`…) and all 10 V1 rooms
(`Prefabs/Rooms`) were deleted, and the builders no longer make them (*Build Canopy Art* and *Use Generation V1* are
gone; *Build Canopy Content* and *Build Trunk Content* skip V1 rooms; *Build Generation V2 Content* only makes the
Trunk and Outcrop placeholders). **The Trunk keeps its `Trunk_*`/`Outcrop_*` placeholders** until it has hand-made rooms.
- **Floor exits:** 8 more mock-ups got a reachable floor hole (Mantis Grove, Spore Gallery, Termite Towers, Spider
  Lattice, Crow Cliffs, Mantis Reeds, Wasp Chimney, Spore Spring), so **11 Canopy rooms can be a floor's exit**
  (with Termite Bunker, Hand_02 and Hand_03). Each hole keeps 5 tiles clear above it.
- **Tested** with the V3 harness on the real rooms (10,000 floors): 0 unsolvable, every floor has an exit, treasure
  and shop; each of the 11 exit rooms ends about 9% of floors; small rooms appear most (they double as shop, bath and
  treasure).
- **Boss floors** would still fall back to V1, but none exist; Boss 1 gets its own arena (Phase 3).

**Menus:** *Build Mockup Rooms* makes any that are missing; *Rebuild All Mockup Rooms (overwrites edits)* deletes and
rebuilds them all. Enemy marker letters in
the layouts: q Brute, w Spider, r Rat, c Crawler, k Crow, e Termite, p Puff, b Beetle, m Mantis, u Pillbug, n Nest, x Sniper Crow, v Bat Roost, f Tongue Frog, y Flying Squirrel.

### Hand-made rooms: the beginner approach (agreed Nov 28)
1. **Order:** 4 pockets (1×1) → 3 halls (2×1) → 3 shafts (1×2, 1×3) → 2 arenas (2×2). That's about 12 Canopy rooms.
   Arenas are the hardest, so do them last.
2. **One idea per room, written first** as one sentence ("a thorn pit with two pogo targets"). That's also its
   `idea` tag.
3. **Sketch on graph paper** (1 square = 1 unit; a cell is 24×16). Use the movement numbers: steps ≤ 3, gaps ≤ 5,
   headroom ≥ 2.5, a ledge under every raised door, clear drop lanes under ceiling doors, the first ~6 units
   past a door calm.
4. **Greybox, play, fix:** paint about 10 minutes, play about 5, fix what felt bad. Run the validator every time.
   Art comes later: the tiles skin themselves.
5. **Then add variety** with `Variant_` / `Optional` layers (never on pieces needed to reach a door).
6. **Steal structure:** screenshot a room you like (Hollow Knight, Dead Cells), work out its one idea, and rebuild it
   as a greybox.
7. **Avoid:** clutter (most of a room should be air), low ceilings, flat featureless floors, perfect symmetry everywhere,
   platforms in drop lanes.

### Room templates (v1, current: how to author rooms cheaply)
- All rooms on a floor are the same size (default **40×24 units**). The camera scrolls inside a room.
- Every template has openings in **standard positions**:
  - Left/right: at floor level, 4 units tall
  - Down: a 4-unit hole in the center of the floor
  - Up: a 4-unit hole in the center of the ceiling (you drop in from here)
- Each opening has a **blocker** object. The generator enables a blocker when that side has
  no connection, and *all* blockers close while a combat room is locked.
  So **one template works for any combination of exits**, and you only design the interior.
- A template can mark sides as unsupported (for example, a room with a solid floor). The
  generator then only uses it where that side isn't needed.
- Templates include enemy spawn points. The room's `FloorConfig` decides how many enemies spawn.
- Make variety with ~4 sub-layouts per biome (open arena, vertical shaft, platform gauntlet,
  spike corridor), then mirror them horizontally for free variety.

### Enemy spawning (decided and built, Nov 28)
*Superseded in part (Dec 2026): rooms use their own encounter sets; random spawning stays only as a fallback until every
room has sets.*
Enemies spawn on the room's **real walkable surfaces** (the AI's NavGraph), not just the template's fixed points
(`SpawnPlanner`, used by `Room`). The fixed points are kept as a fallback.
- **Per-type preference** (`EnemyBase.PreferredSpawn`, `MinSpawnWidth`):
  - **Caterpillar Crawler:** platforms, ≥ 3 wide (fills out the space).
  - **Spore Puff:** platforms (overlooking the fight).
  - **Bark Beetle:** the floor, a lane ≥ 8.
  - **Crow Bomber:** in the air, 4 units above a surface.
  - **Quill Brute:** the floor, a lane ≥ 7, with headroom for its body.
  - **Weaver Spider:** anywhere, a surface ≥ 3.5. **Leaf Mantis:** anywhere. **Pillbug:** anywhere, ≥ 4.
  - **Wasp Nest:** an air spot with a ceiling within 12 above; it snaps up to hang from it.
  - **Ronin Rat and Termite:** anywhere, leaning toward platforms.

  If no spot fits, the preference relaxes (any ground spot, then anything free). Walkers are never placed mid-air.
- **Spread:** each enemy takes the free spot farthest from the ones already placed, with a bonus for a new height and
  some randomness. Enemies start at least 2.5 apart.
- **Fairness:** no spawns within 7 units of the player (who just walked in), within 5 of an open side door, under a
  ceiling opening (drop lane), or on thorns, sap or bounce pads.
- **Tested** (2,000 seeded arenas): caterpillars 100% on platforms, about 25% of all enemies on the floor, 0 rule breaks.

### Encounter sets (decided and built, Nov 29): hand-made fights, Gungeon-style
**Dec 2026: this is now the main way rooms get enemies** (2–3 sets per room, Silksong-sized fights). Elites are
sidelined, so the "Elites" line below is off for now.
Rooms have **set enemies** so they can be designed around them; the random threat budget below is now only the
fallback.
- **Sets:** each `EnemySpawnMarker` has a **Set** (A, B, C…) and a **Wave** (1–3). A fight picks **one set** at random
  among those whose enemies this floor has **all** unlocked (a set is one designed fight: never half a set, never a
  swapped-in enemy) and spawns exactly that. Nothing random is added on top.
- **Floors:** one room can carry a floor-1 set and a floor-3 set built around the same layout. The room inspector
  lists which floors each set can appear on; `enemy_fit.py` prints the same ("A: qkc floor 3+").
- **Waves:** wave 1 when the fight starts; the next wave (horn, "Another wave!") once the current one is **all
  dead** (Dec 2026; was "down to one enemy", Nov 29). The room stays locked until the
  last wave is down. A hand-placed spawn waits while you stand on it.
- **Elites:** same odds as before, rolled once per fight; a non-filler in wave 1 gets it (or a marker's Elite box).
- **Fallback:** a room with no markers, or no set for this floor, uses the random threat-budget fill (below).
- **Testing:** *Play This Room*: keys **1–5** force set A–E (even with locked enemies), **0** = pick like a run.
- **Ideas, not built (wait):** (3) extra enemies for endless/hard modes: markers flagged *Extra* that only spawn
  in those modes, bonus waves (hand-made or budget-filled), spawn zones (rects where random top-ups may appear), a
  FloorConfig budget top-up (0 by default). (4) difficulty without more enemies: per-floor/per-loop enemy stat
  multipliers (HP, damage, speed), Gungeon "jammed" style, on top of elites.

### Encounters: random fill (decided and built, Nov 28; the fallback since Nov 29)
*Retired (Dec 2026): rooms are built around their own encounter sets. Kept as reference and as a fallback.*
- **Threat budget** instead of a flat count. Costs (`EnemyBase.ThreatCost`): Caterpillar 1; Rat, Crow, Spore Puff 2;
  Pillbug 2; Termite, Beetle, Weaver Spider, Leaf Mantis, Wasp Nest 3 (nest max 1 per room); Quill Brute 5 (max 1 per
  room). Wasps cost nothing (only nests make them). Budget = (the floor's enemies-per-room roll + 1 per extra cell) × 2 × the room's pacing scale.
- **Mixed groups:** picks favor roles the group lacks (`EnemyRole`: Melee = Rat, Beetle; Ranged = Termite, Crow, Puff;
  Filler = Caterpillar) and repeats get rarer.
- **Waves:** rooms of 2×2 or more with 4+ enemies hold back ~40% as a second wave. It arrives (with a horn) when 1 or
  fewer of the first wave are left, placed away from the player and the survivors.
- **Spawn-in warning:** every enemy appears after **0.6 s** of swirling leaves (Canopy), bark dust (Trunk) or gold
  (elite). It can't act or be hurt until then.
- **Elites:** 5% chance per room (+2% per floor), always in challenge rooms; never a Caterpillar. +80% HP, +0.3 knockback
  resist, ×2+2 shinies, and a pulsing golden aura.

### Per-room enemies (decided and built, Nov 28)
- **Enemy types per room** (`RoomTemplate2.enemyTypes`): optional. If set, the room only spawns those types. The
  **amount still comes from the floor's scaling** (room size, depth, pacing budget). Empty = the floor's usual pool.
- **Spawn markers** (`EnemySpawnMarker`, "Add enemy spawn" on a hand room):
  - **Placement:** a hand-placed spot where the enemy's feet go.
  - **Settings:** a specific enemy, or "any" (from the room's pool, fitting the budget); a **chance** (1 = always,
    lower = occasionally); **counts toward budget** (on by default, so the room doesn't get extra enemies); an
    optional **elite**.
  - **When the fight starts (since Nov 29):** see Encounter sets above. Markers no longer mix into the random fill
    (*counts toward budget* is kept for the planned endless extras).

### Floor pacing and room roles (decided and built, Nov 28)
- **Main-path curve:** fight budgets ramp from **0.75×** after the start to **1.25×** at the exit. Branch fights stay 1×.
  - *Idea, removed Nov 28 (keep for later):* every 3rd path fight as a **0.5× breather**, so big fights aren't back to
    back for long. Taken out for now at the user's request; it was one line in `FloorGenerator` (`k % 3 == 2`).
- **Traversal room** (~50% of floors): one middle main-path room with no enemies. Shinies sit on the highest
  platforms (2 each, 4 for the top one). Uses combat templates.
- **Challenge room** (~50%): its own side branch (bigger rooms preferred). 1.6× budget plus a guaranteed elite; clearing
  it raises an item totem.
- **Secret room** (~45%): its own side branch, walled off by a **cracked wall** (lighter tint, crack lines, bits
  crumbling off). 3 slashes break it ("A hidden passage!"). Inside: 4 shinies, and half the time an item totem.
  It's off the minimap until found. Uses treasure templates.
- **Reserved branches:** shop, bath, secret and challenge each get their own dead end (`GenRoom.ReservedFor`), and
  nothing else attaches to it. Treasure takes the deepest spare dead end; if none is left, an off-path combat room,
  then a path room, then (rarely) the secret or challenge room.
- **Variety:** a floor avoids reusing a template (weight ×0.15) or repeating a room's **idea** tag (×0.4).
  **V3 (Nov 29):** a room already on this floor is picked at ×0.03, one used on an earlier floor of the run at ×0.1
  (`RunManager` keeps the run's list), so repeats only happen once the pool runs out. **Mirroring:** rooms that aren't
  left/right symmetric (tiles + doors; checked once per room at runtime) are also used flipped, sharing the room's
  weight (`FloorConfig.mirrorRooms`, per room `RoomTemplate2.allowMirror`). A room and its mirror count as the same
  room for repeats. Mirroring flips the room's children around its center (the root stays unflipped, so spawned
  enemies face correctly), mirrors the doors, and flips side winds.
- **Variant layers** (`Room.ApplyVariants`, for hand-made rooms too): children named `Variant_<Group>_<Option>` keep
  one option per group; `Optional_<Name>` children appear 50% of the time (`Optional70_<Name>` = 70%). The placeholder
  builder uses them for the Trunk floor feature (mushroom / sap / none), arena perches (70%) and the arena pyramid (75%).
- **Tested:** 10,000 layouts (shop and bath forced on every floor): 0 failures and 0 unsolvable layouts, every floor
  has a treasure room. Secret 44%, challenge 50%, traversal 42–51%.

### Room catalog
**Room types** (gameplay role, assigned by the generator)

| Type | Where it appears | What happens | Status |
|---|---|---|---|
| **Start** | First room on the main path, top row | Player spawns; no enemies | ✅ |
| **Combat** | Most rooms | Locks when you're fully inside, spawns enemies, unlocks when they're all dead | ✅ |
| **Shaft** | Trunk main-path rooms you fall into and out of (runs of up to 3) | Combat room built for fighting mid-descent; falls back to combat layouts | ✅ |
| **Treasure** | Deepest dead end (prefers outside/outcrop rooms) | An item totem: walk up, pick 1 of 3 cards | ✅ |
| **Reward combat** | One random combat room per floor | A normal fight; an item totem rises when it's cleared | ✅ |
| **Shop** | 1×1 dead end on shop floors (floors 2, 3, 5, 6) | The **firefly shopkeep** sells 3 loot-table items as priced cards (15 / 30 / 55) (later: rerolls) | ✅ |
| **Traversal** | One middle main-path room (~50% of floors) | No enemies; shinies on the highest platforms. A breather that rewards climbing | ✅ |
| **Challenge** | Its own side branch (~50% of floors) | 1.6× budget with a guaranteed elite; an item totem rises when cleared. Orange on the minimap until cleared | ✅ |
| **Secret** | Its own side branch (~45%), behind a cracked wall (3 slashes) | 4 shinies, 50% an item totem. Hidden from the minimap until found | ✅ |
| **Bath** | **Exactly one per level, on a random floor that is never the level's first** (Canopy: floor 2 or 3; Trunk: 5 or 6). A 1×1 dead end, like the shop. **Its own room (Nov 28): `Mock_HotSpring`**, a quiet grotto built for the bath (Bath-only, so every bath uses it) | A steaming hot spring. Stand in it and press **Up** to pay **10 shinies** and heal **half your missing masks, rounded up** (5 max with 2 left → heals 2). One soak per bath; it won't charge you at full health | ✅ |
| **Exit** | Last room on the main path, bottom row | Hole in the floor drops you to the next floor | ✅ |
| **Boss** | Boss floors: Start → Boss → Exit | Spawns the floor's boss | ✅ code, 📝 no boss yet |

**Zones (decided):** with trunk zones on, the middle grid columns are **inside** the trunk and
the outer columns are **outside** (leafy outcrops). The main path always stays inside. Each zone
has its own template and enemy pools.

**Room templates (layouts)**

| Template | Level / zone | Allowed types | Features | Status |
|---|---|---|---|---|
| Room_Arena | Canopy | all | Open floor, 3 platforms | ✅ greybox |
| Room_Tiers | Canopy | all | Stepped platforms up both sides | ✅ greybox |
| Room_Spikes | Canopy | combat | Spike strips (pogo practice) | ✅ greybox |
| Room_Pillars | Canopy | combat | Two pillars, high platform | ✅ greybox |
| Trunk_Heartwood | Trunk inside | all but shaft | Big carved arena, glowing fungus | ✅ greybox |
| Trunk_Shaft | Trunk inside | shaft, combat | Wall ledges, open center to fall through, mushroom pads | ✅ greybox |
| Trunk_SapPool | Trunk inside | combat | Sap floor; fight from platforms | ✅ greybox |
| Trunk_FungusGrotto | Trunk inside | combat, treasure, shop | Mushroom bounce pads, high platforms | ✅ greybox |
| Outcrop_Branch | Trunk outside | combat, treasure, shop | Thick branch floor, leaf platforms, sunbeams | ✅ greybox |
| Outcrop_Leafy | Trunk outside | combat, treasure, shop | Leaf canopy overhead, open | ✅ greybox |
| Termite Tunnels | Trunk inside | combat | Low ceilings, ambush spawns | 📝 |
| Bark Window | Trunk inside | combat | Holes in one wall showing leaves (transition) | 📝 |
| Knothole | Trunk outside | treasure | Small hidden nook | 📝 |
| Roots rooms | Level 3 | — | Tight tunnels, root swings, dark rooms | 📝 |

Note: Level 1's rooms are still blue-gray placeholders. They should be recolored leafy green to match
the Canopy art direction.

**Room mechanics**

| Mechanic | Component | Effect | Status |
|---|---|---|---|
| Spikes / thorns / splinters | `Hazard` | 1 damage, knockback, pogoable | ✅ |
| Sap | `SapSurface` | Run speed ×0.45 and jump speed ×0.75 while you're in it | ✅ |
| Mushroom cap | `BouncePad` | Landing on it launches you (like a pogo) and refreshes air jumps (not the dash, since Nov 28) | ✅ |
| Pogo target | `Pogoable` | Down-slash bounces off it | ✅ |
| Bark wall | — | Wall-clingable surface (ability gate) | 📝 needs wall cling |
| Stair ramp (Nov 30) | `OneWaySlope` | A jump-through 45° wooden ramp: walk up/down it (no sliding while standing), jump up through it, Down drops through. Tiles **StairUp** (rises right, mock-up letter `/`) and **StairDown** (rises left, `\`); a diagonal run bakes into one ramp. "Slope" layer. **Enemies use ramps too** (Nov 30): they follow the slope (no sliding), charges and Pillbug rolls carry up and down them, and the nav graph links the surfaces at a ramp's two ends | ✅ 🧪 |

**Trap and hazard ideas (Nov 30, not built: waiting for the go-ahead):**
1. **Crumbling branch:** sags and drops 0.6 s after you land on it, regrows after ~4 s (a tile with a timer).
2. **Alarm bellflower:** touch or hit it and every enemy in the room is alerted at once (would suit stealth rooms:
   route around it). Nearly free with AI v3's alerts.
3. **Acorn cannon:** a knot in the wall firing acorns on a timer; slashable, a parried acorn flies back and hurts
   enemies (reuses enemy projectiles).
4. **Falling pinecones:** drop from the ceiling when you pass under (shadow telegraph); pogo off them as they fall.
5. **Bendy twig:** a springboard that throws you diagonally or sideways (the mushroom only goes straight up).
6. **Gusting knothole:** a wind tile on a rhythm (2 s on, 2 s off) to time jumps across (reuses air currents).
7. **Web strands:** sticky threads across a gap: touching one holds you 0.4 s, one slash clears it (reuses web patches).
8. **Ant trail:** a conveyor of marching ants that carries you and enemies along (into thorns, toward a Brute).
9. **Resin drip:** a ceiling drip that leaves a short-lived sap puddle below, so the slow zones move around.
10. **Rotten log wall:** a breakable wall that only a knockback slam breaks (an enemy hit into it, a Brute charge):
    shortcuts or secrets opened mid-fight (Wall Slam already detects the impact).

### Level generation profiles
Each level uses the same generator with different settings and room pools, so it *plays*
differently, not just looks different.

#### Level 1: The Canopy (wide and leafy), which is what the generator does today
- **Shape:** wide, shallow grids (4×3 → 5×4). The critical path wanders sideways a lot
  (~60% sideways, up to 3 steps per row), so it feels like crossing between branches.
- **Rooms:** open arenas, leaf platforms, gaps between branches. Everything reachable with the base kit.
- **Look:** greens and gold, dappled sunlight (2D lights through leaf shapes), wind-blown leaves.

#### Level 2: The Hollow Trunk (tall and enclosed, but still leafy)
The big change is **direction**. The Canopy spreads sideways, and the Trunk drops
*down* a tall, narrow column. Leafiness comes from **branch outcrops**: side rooms that
poke out through the bark into sunlit foliage, so the player keeps stepping between dark
wood interiors and bright green exteriors.

**Grid zones.** The grid is 5 wide × 6 tall. The middle 3 columns are **inside the trunk**,
and the outer 2 columns are **outside** (the air beside the tree).
- The critical path stays **inside**. Branch rooms in the outer columns become **outcrops**
  (leafy exterior rooms); branch rooms inside become interior side chambers.
- Each column knows its zone, so the generator picks templates, enemies and lighting by zone.

```
              outside │        inside the trunk          │ outside
                c0    │    c1        c2        c3        │   c4
     row 0            │  [Start]───[Cmb]                 │
                      │              │                   │
     row 1            │            [Cmb]─────[Cmb]─────────[Treasure]  ← leafy outcrop
                      │              │                   │
     row 2  [Cmb]───────[Cmb]──────[Cmb]                 │
         ↑ outcrop    │              │                   │
     row 3            │           [Shaft]                │
     row 4            │           [Shaft]                │   ← stacked drop
     row 5            │           [Cmb]─────[Exit]       │
```

**Generator settings (vs. the Canopy)**

| Setting | Canopy | Trunk |
|---|---|---|
| Grid | 5×4 | 5×6, trunk = columns 1–3 |
| Down chance per step | ~40% | **~60%** |
| Max sideways steps per row | 3 | **1–2** |
| Branches | left/right anywhere | left/right; outer columns = outcrops |
| Rooms per floor | 8–10 | 9–12 (taller floors) |

**Vertical shafts.** Runs of 2–3 rooms stacked straight down are the Trunk's signature:
long falls, fights while descending, and pogo chains. Start by marking stacked critical-path
cells as **Shaft** rooms (a template type built for falling through, with ledges and
wall-cling bark). True multi-cell rooms (1×2 shafts) can come later.

**Room templates for the Trunk** (~13 for the level)

| Template | Zone | What it is |
|---|---|---|
| Heartwood Chamber | inside | Big open arena carved in the wood: the main combat room |
| Trunk Shaft | inside | Tall fall-through room with side ledges; fights mid-descent |
| Termite Tunnels | inside | Low ceilings, tight corridors, ambush spawns; no high jumps |
| Sap Pool | inside | Sticky sap slows you on the floor. Fight on platforms above it |
| Fungus Grotto | inside | Dark room lit by glowing mushrooms (bouncy caps = pogo pads) |
| Bark Window | inside | Interior room with holes in one wall showing leaves and light. A transition room |
| **Branch Outcrop** | outside | Leafy, sunlit room on a thick branch: wind, leaf platforms, open sky. Treasure and shop go here |
| **Knothole** | outside | Small hidden nook in a knot of the trunk, used for treasure or a secret |

**Leafiness fades with depth.** This is how "trunk, but still kind of leafy" plays out across the level:

| Floor | Outcrop share of branch rooms | Feel |
|---|---|---|
| 2-1 (just below the canopy) | ~50% | Leaves everywhere, light pouring in |
| 2-2 | ~30% | Mostly wood with green breaks |
| 2-3 | ~10% | Dark heartwood. Outcrops are rare and feel like a breath of fresh air |
| Boss floor | none | Sealed interior arena |

**Hazards & mechanics introduced here**
- **Sap:** slows ground movement and jumping while you stand in it. Encourages staying airborne.
- **Splinters:** wood spikes, the Trunk's version of the Canopy's thorns (pogoable).
- **Bark walls:** wall-clingable surfaces. They're the first **ability-gated** pockets (see
  "Ability-gated arenas" below), since Boss 1's reward will often be wall cling.
- **Mushroom caps:** bounce pads. They're a free pogo-style launch, giving players without
  movement upgrades some vertical options too.

**Enemies (by zone)**
- *Inside:* **Termite Soldier** (armored melee: high knockback resist, telegraphed bite);
  **Bark Beetle** (charges in a straight line, unparryable; its shell is pogoable);
  **Spore Puff** (stationary, releases slow-moving spore clouds).
- *Outside (outcrops):* Canopy enemies return (Crow Bomber, Ronin Squirrel), which keeps
  the leafy rooms feeling connected to Level 1.

**Lighting.** Interior rooms are dark with warm amber light and glowing fungus. Outcrops are
bright, green and dappled. That contrast between rooms is the level's visual hook and is
cheap to do with URP 2D lights.

**Code needed for this**
- `FloorConfig` additions: `downChance`, `maxSidewaysSteps`, `trunkColumns` (min/max),
  `exteriorTemplates`, `exteriorEnemyPrefabs`, `exteriorBranchChance`, and a light color.
- `RoomNode.Zone` (Inside/Outside), set by the column. `Room` picks templates, enemies and
  lighting by zone.
- A `Shaft` room type, assigned to vertical runs on the critical path.
- A `SapSurface` component (movement multiplier) and a `BouncePad` component.
- Everything else (templates, enemies, bosses) is content authored with the existing tools.

### Ability-gated arenas (later floors)
*Superseded in part (Dec 2026): movement abilities are **items in the pool**, not boss rewards. Gated pockets and doors
can still need them (secrets), but nothing on the main path does.*
Rooms get more complex as the run goes on. Later arenas add verticality, gaps, high ledges
and pockets that **only some movement abilities can reach**. This makes movement upgrades
exciting to find and rooms more interesting to replay.

**When they appear**
- **Level 1:** every room is fully reachable with the base kit (jump, dash, pogo). No gates.
  This level teaches the basics.
- **Level 2 and later:** gated arenas start appearing, but **only after the player has movement
  upgrades**. The generator only picks a gated template when the player owns the ability it needs.
- Complexity ramps up per level: Level 2 has simple gates (one high ledge, one gap), and Level 3
  combines abilities (double jump into wall cling, a pogo chain across spikes).

**Ground rules**
- **Never gate the critical path** with an ability the player might not have. The exit
  must always be reachable with the base kit plus any *guaranteed* abilities.
- Gated areas hold **optional rewards**: shiny caches, upgrade pickups, a healing shrine,
  a shortcut to the exit, or an entrance to a secret room.
- Gates should be **readable**: a ledge just too high, a gap just too wide, a cracked wall.
  Players should immediately think "I need X for that."

**Movement abilities** (rare upgrades and boss rewards)

| Ability | Reaches | Notes |
|---|---|---|
| Double jump (*Cloud Step*, exists) | high ledges, wide gaps | First and most common |
| Wall cling / wall jump | vertical shafts, tall walls | Ninja-y; strong candidate for the Boss 1 reward |
| Extra air dash | long horizontal gaps | Stacks with double jump for big crossings |
| Shadow dash (exists as i-frames) | dash *through* thin "shadow" barriers | Gives the Shadow archetype a traversal role |
| Grappling hook (ninja tool) | hook points on ceilings | 1.0, active-item slot |
| Bouncy pogo | pogo chains over spike pits | Fits the Pogo master archetype |

**Making sure players actually have abilities.** Upgrades are random, so each **boss
drops a choice of 2 movement abilities**. This guarantees one by Level 2 and two by Level 3.
Movement abilities can also show up as rare treasure picks. Because boss rewards are
guaranteed, Level 3's critical path *may* assume "at least 2 movement abilities", but
never a specific one.

**Gated doors (decided and built Nov 30):** the first version gates **doors**, not pockets.
- A hand-painted room's door can be ticked **with items** (reachable only with a movement item or a clever pogo).
  Data: `needs` (`MoveNeed`, the checkbox sets all of them; DoubleJump, WallClimb = Wall Runner's Wraps or Wall Cling
  Claws, AirDash, Glide, or **Skill** = a clever pogo off enemies / thorns / orbs that the checker can't prove; any one
  of the set). A gated door is not `reachable`, so the path and the required rooms never use it.
- **Only the secret room** goes behind a gated door, and it's **always** allowed, whether or not you own the ability
  (come back once you find it on the floor). Skill gates count as open for everyone.
- The secret prefers a free gated door (on a path room or a filler fight; it's placed last), else it falls back to
  the cracked wall. Behind a gate the doorway is open (the gate is the secret), and the room stays off the minimap
  until you enter it.
- Every Trunk secret uses the new **Secret Nook** (1×1, secret-only mock-up `Mock_TrunkSecretNook`).
- Checks: a gated door must *not* be reachable with the base moves ("gate too easy"), and you must be able to drop
  back down from it. Surfaces only reachable from it are fine. Mock-ups can't have gated doors yet.
- Still later: owning the ability changing which rooms get picked, `GatedArea` pockets (below), more than one gated
  secret per floor (one secret per floor at ~45% for now; raise a floor's `secretChance` to see more).

**How it's built (planned before Nov 30; pockets still later)**
- `RoomTemplate` gets `minLevel` and `requiredAbilities` fields. The generator filters
  templates by the current level and the abilities the player owns, alongside the existing
  room type and exit checks.
- Better: one template can serve both cases. Put gated pockets on a child object with a
  `GatedArea` component (required ability plus reward spawn). If the player has the ability,
  the pocket and its reward spawn. If not, the generator either disables the reward or
  swaps the pocket for plain filler geometry. One layout covers both, so there's less to author.
- Movement abilities become `PlayerStats` flags (like `ExtraAirJumps` and `DashInvulnerable`
  today), so the generator can query `stats.Has(ability)`.
- Optional "tease" rule: on a small share of rooms (~10%), show a gated pocket with only a
  minor reward even if the player lacks the ability. This advertises that mobility matters
  without costing them anything important.

### Later improvements (not now)
- Big rooms spanning 2×1 or 2×2 cells.
- Secret walls you can break to reach hidden rooms.
- "Challenge" rooms: clear without getting hit to earn a reward.

---

## 6. Upgrades & progression (the core of the game)

### Upgrade types
1. **Stat items** (built): `Upgrade` assets that modify `PlayerStats`: damage %, attack speed,
   knockback, max masks, air jumps, dash, parry window, Ki gain, move speed.
2. **Effect items** (next to build): they hook into combat events (dash, pogo, parry, hit)
   and *add behavior*, such as a damaging smoke trail or a counter-attack. Each effect also has
   a stat that grows when you stack it.
3. **Ninja tools** (1.0): one active item slot on a cooldown or Ki cost, for example
   smoke bomb, kunai fan, grappling hook or decoy log. Swappable when you find a new one.

### Stacking model: Risk of Rain-style (replaced Nov 28 by one-of-each items, below; kept for reference)
**Every item can stack.** An item's first copy gives its effect; each extra copy increases
that item's key stat. New *kinds* of behavior come from *other* items, not from stacking.
(Example: stacking Shadow Dash makes the dash longer; a damaging trail is a separate item,
Smoke Trail.)

- **The first copy is always the most valuable.** It either unlocks the effect, or it's the
  biggest relative jump in a stat.
- **Extra copies add a fixed amount** ("+X per stack"), summed additively like Sharp Claws.
  Because the increase is linear, each copy is worth relatively less than the last
  (1.0→1.25 is +25%, 1.25→1.5 is only +20%). Stacking still pays off when the item fits your build.
- For effect items, the extra-copy amount is usually **smaller than the first copy's**
  ("first copy X, +Y per extra copy, Y < X"), the way Risk of Rain lists items. Items marked
  *small scaling* start low on purpose.
- **Damage is percentage-based:** base slash damage is **10** (enemy HP scaled ×10, so the Ronin Rat
  has 40 HP). All effect damage is a **% of slash damage**, so damage items help every build.
- **Different sources multiply.** Same-stat bonuses add together, and then separate sources
  multiply on top (for example, the parry stagger's ×2 × Exploit Weakness × your damage %).
  Combining sources is how builds get strong without any one item breaking the game.
- **No hard stack caps.** Use soft limits only where something would break: a minimum attack
  cooldown, a maximum move speed, a maximum parry window. Damage-type chances, if added later,
  should stack hyperbolically so they never reach 100%.
- Damage rounds half up (12.5 → 13).

### Item list (active)
*Numbers are starting values for tuning. "Slash" = your current slash damage.*

**Stat items (built)**
| Item | First copy | Each extra copy | Build |
|---|---|---|---|
| Sharp Claws | +25% slash damage | +25% | Any |
| Quick Paws | +20% attack speed | +20% (cooldown floor ≈ 0.2 s) | Any |
| Heavy Paws | +50% knockback | +25% | Any |
| Trash-Lid Armor | +1 max mask | +1 | Any |
| Fleet Feet | +12% move speed | +12% (soft max ≈ +50%) | Shadow |
| Cloud Step | Double jump | +15% air-jump height ¹ | Pogo master |
| Shadow Dash | Dash i-frames | **+20% dash distance** ² | Shadow |
| Keen Eyes | +0.06 s parry window | +0.03 s (max ≈ 0.36 s) | Riposte |
| Inner Ki | +50% Ki gain | +50% | Riposte |

¹ An alternative is Risk of Rain's feather (+1 jump per copy), but extra jumps would skip
platforming and ability gates, so extra copies boost jump height instead.
² Built: extra copies lengthen the dash (same speed, longer duration).

All soft caps in this table are built (attack cooldown floor 0.2 s, move speed +50%, parry window 0.36 s).

**Effect items (built, greybox visuals)**
| Item | First copy | Each extra copy | Build |
|---|---|---|---|
| Smoke Trail | Dashing leaves smoke for 1 s that deals 30% slash per 0.25 s tick | +15% per tick | Shadow |
| Phantom Step | Dashing *through* an enemy hits it for 100% slash | +50% | Shadow |
| Shockwave | Pogo bounces release a burst (radius 2) for 50% slash | +25% damage, +0.5 radius | Pogo master |
| Momentum *(small scaling)* | Each consecutive pogo without landing deals +5% more damage (chain caps at 10 pogos) | +3% per pogo | Pogo master |
| Counter-Slash | A successful parry auto-strikes the attacker for 100% slash | +50% | Riposte |
| Exploit Weakness *(small scaling)* | Staggered enemies take +25% more (on top of the stagger's ×2) | +15% | Riposte |

That's 15 items across 3 builds plus general items, plus 2 bridge items (Wall Slam, Shadow Riposte), **17 total.
All are built** and available in the
dev sandbox and the Tower upgrade pool (menu: Raccooninja ▸ Build Upgrade Items).

### Effect rules (decided, as built)
- **Effect damage doesn't trigger on-hit effects.** For example, a Shockwave hit doesn't count as a slash hit.
  This prevents runaway chains. Effect kills still count as kills, and effect damage is boosted by
  damage multipliers (Exploit Weakness, the stagger's ×2).
- **Shadow Dash:** invulnerable for the whole dash **plus 0.15 s after it** (`shadowDashGrace`). The dash itself is only
  0.16 s and attack hitboxes outlast it, so without the grace you got hit right after dashing through an attack. The
  raccoon turns a translucent shadow purple while Shadow Dashing. All other i-frames (after a hit, a parry, the dash
  grace) make the sprite blink. Shadow Dash doesn't pass through enemy bodies; that's Phantom Step's job.
- **Smoke Trail:** clouds drop every 0.05 s while dashing. An enemy takes smoke damage at most once
  per tick, however many clouds overlap it. Smoke has no knockback and doesn't interrupt enemy AI.
- **Phantom Step:** collision is switched off only between you and the enemies in your dash path,
  only during the dash. Each enemy is hit once per dash. You ignore **contact damage** from the enemies
  you pass through (until 0.15 s after the dash), but their **attacks still hit**. You pass
  through bodies, not swords. Full invulnerability is Shadow Dash's job.
- **Shockwave:** triggers on slash pogos (not mushroom bounce pads). The burst is centered at your feet.
- **Momentum:** boosts **down-slashes only**. The chain grows on each slash pogo and resets when you land
  (including landing on an immobilized enemy).
- **Counter-Slash:** hits the attacker whose attack you parried. It lands after the stagger, so it gets ×2.
- **Exploit Weakness:** applies to all your damage (slashes and effects) against staggered enemies.

### Example numbers (base slash 10, no Sharp Claws)
| Stacks | Smoke / tick | Phantom Step | Shockwave dmg / radius | Momentum per pogo | Counter-Slash | Exploit |
|---|---|---|---|---|---|---|
| 1 | 3 | 10 | 5 / 2.0 | +5% | 10 | +25% |
| 2 | 5 | 15 | 8 / 2.5 | +8% | 15 | +40% |
| 3 | 6 | 20 | 10 / 3.0 | +11% | 20 | +55% |
| 4 | 8 | 25 | 13 / 3.5 | +14% | 25 | +70% |

Combos: Counter-Slash on a parried enemy = 20 (×2 stagger); with 1 Exploit Weakness = 26.
A 10-pogo Momentum chain makes down-slashes 15 (1 copy) or 21 (3 copies).

### Parked ideas (not in the current plan, keep for later)
- **Shuriken build:** *Shuriken Pouch* (chance on hit to throw a shuriken at the nearest enemy),
  *Shuriken Volley* (kills release shurikens). Needs a projectile system.
- **Trash Goblin build:** *Hoarder's Might* (+damage per shinies carried), *Sticky Fingers*
  (extra shiny drops), *Haggler* (shop discount).
- **Other effects:** *Sky Fighter* (+damage while airborne), *Second Wind* (a parry heals, on a cooldown),
  burn, chain lightning, explode on kill, refresh dash on kill, thorns, rage when hit, reflecting
  projectiles.

### Balance goal: upgrades you can *feel* (to do later)
Eventually, tune enemy HP and upgrade values around **hits-to-kill breakpoints**, so picking up
an upgrade visibly changes fights. For example, an enemy that took 4 hits goes down in 3
after one *Sharp Claws*.
- **Why:** a +25% bonus that doesn't change the hit count is invisible. Players feel "one
  fewer hit" far more than a bigger damage number.
- **How:** pick each enemy's HP so it sits just under a breakpoint for the upgrade counts a
  player is likely to have at that depth. Common enemies should hit a breakpoint with the
  1st or 2nd damage upgrade; tougher enemies and bosses at later counts.
- **Current example (not yet tuned):** the Ronin Rat has 40 HP. Base hits do 10 (4 hits), and
  with 1 Sharp Claws they do 13, so 3 hits = 39, **just short**, and it still takes 4. Setting
  its HP to **36** gives: 0 copies → 10 dmg, 4 hits · 1 → 13, **3 hits** · 2 → 15, 3 hits ·
  3 → 18, **2 hits** · 4 → 20, 2 hits. (Damage rounds half up: 12.5 → 13.)
- **Apply the same idea to other stats:** knockback that pushes an enemy off its platform,
  attack speed that fits one more slash into a punish window, a parry window that catches a
  fast enemy's attack reliably.
- **Tooling idea:** a small editor table or spreadsheet listing each enemy's HP against hits-to-kill
  at 0–5 damage upgrades, so breakpoints are easy to see while tuning.

### Synergies: emergent, Risk of Rain-style (decided)
**The best bonuses come from combining different items, not from stacking one item or completing
a set.** Synergy *emerges* from how items work. We don't write special bonuses for specific pairs.
The model example, which already works in the build: **Shadow Dash stacks make the dash longer →
Smoke Trail drops clouds the whole time you dash → a longer trail.** Neither item mentions the other.

**Design rules for every new item** (so combinations keep multiplying)
1. **Shared verbs.** Every item hooks into a small set of verbs: *dash, pogo, parry, slash hit,
   kill, stagger, airborne, Ki, take damage*. The more items touch the same verb, the more they combine.
2. **Enablers and payoffs.** Each item is mainly an **enabler** (makes a verb happen more, longer,
   bigger) or a **payoff** (does something when the verb happens). Enabler × payoff is where
   multiplication comes from: longer dash × smoke per dash-second, more pogos × per-pogo damage.
3. **Scale off the player, not constants.** Effects read your current stats: % of slash damage,
   dash *duration*, chain length, knockback. Then every stat item quietly boosts every effect
   (Sharp Claws raises smoke, shockwave and counter damage).
4. **Bridges between builds.** Some items turn one verb into another (parry → dash, knockback →
   stagger, pogo → stagger). These are what let mixed builds beat pure ones, the "combining different
   items" feeling. Every new batch of items should include a few bridges.
5. **Different sources multiply.** Same-stat bonuses add (§ stacking); separate sources multiply
   (stagger ×2 × Exploit Weakness × Sharp Claws %). Mixing sources should beat piling one.
6. **Guardrails.** Effect damage doesn't trigger on-hit effects. Converters (X triggers Y) get short
   internal cooldowns. That keeps loops from going infinite without making them weak.
7. **Make it visible.** The pick screen shows the stack count and the *next* value ("Shadow Dash
   x2 → x3: dash +20% → +40%"). The dev panel's live status lines show effects as they grow.

**Combinations that already work (built)**
| Combo | What happens | Why |
|---|---|---|
| Shadow Dash ×N + Smoke Trail | Longer smoke trail | Dash lasts longer, smoke drops per dash-second |
| Shadow Dash ×N + Phantom Step | Pass through and hit more enemies per dash | Longer dash covers more ground |
| Shadow Dash (i-frames) + Phantom Step | Dash through enemies *and* their attacks | Phantom ignores bodies, Shadow ignores everything |
| Sharp Claws + any effect | All effect damage goes up | Effects are % of slash damage |
| Counter-Slash + Exploit Weakness | Counter hits for 26 instead of 10 | Lands on a staggered enemy: ×2 × 1.25 |
| Exploit Weakness + Smoke Trail / Shockwave | Effects hit staggered enemies harder | Exploit multiplies all your damage |
| Cloud Step + Momentum | Longer pogo chains | Extra air jumps keep you off the ground (landing resets the chain) |
| Quick Paws + Momentum / Shockwave | More pogos per airtime | Faster down-slashes |
| Beetle wall-stun + Exploit / stagger | Big punish window | A wall stun counts as a stagger |

**Known gaps to fill with new items**
- **Ki** only pays off through healing. It needs Ki payoffs, so Inner Ki combines with more than survival.
- **Parry** feeds nothing outside the Riposte build. It needs bridges from parry to dash and parry to pogo.
- **Knockback** (Heavy Paws) has no payoff. It needs a bridge from knockback to stagger.
- **Getting hit** has no hooks at all.

**Bridge items (approved and built)**
| Item | Role | Effect | Combines with |
|---|---|---|---|
| **Wall Slam** | Bridge (knockback → stagger) | Enemies your hits knock into a wall (at ≥ 4 speed) are staggered 0.6 s (+0.2 s per stack): ×2 damage, no contact damage | Heavy Paws (more slams; the Beetle's 70% resist barely slams without it), Exploit Weakness, Counter-Slash |
| **Shadow Riposte** | Bridge (parry → dash) | A successful parry instantly refreshes your dash; the next dash within 1 s is 50% longer (+25% per stack) | Smoke Trail, Phantom Step, Shadow Dash (multiplies with its distance bonus) |

**More proposals, on hold (wait for the user's go-ahead)**
| Item | Role | Idea | Combines with |
|---|---|---|---|
| **Rebound** | Bridge (pogo → stagger) | Pogoing off an enemy staggers it for 0.3 s (+0.1 s per stack) | Exploit Weakness, Counter-Slash, Momentum |
| **Lingering Smoke** | Enabler (Shadow) | Smoke clouds last +50% and are 25% bigger per stack | Smoke Trail, anything that dashes more |
| **Swift Shadow** | Enabler (dash) | −15% dash cooldown per stack | Every dash payoff |
| **Hang Time** | Enabler (airborne) | After a pogo, fall 30% slower for 0.5 s | Momentum, Shockwave, Cloud Step |
| **Ki Blade** | Payoff (Ki) | While Ki is full, slashes deal +25% (+15% per stack) | Inner Ki, Counter-Slash (parries give Ki) |
| **Ki Burst** | Payoff (Ki → AoE) | A finished Focus heal releases a shockwave (scales like Shockwave) | Inner Ki, Shockwave |
| **Smoke Screen** | Payoff (take damage) | Getting hit drops a big smoke cloud and grants 0.5 s of extra i-frames | Smoke Trail, Lingering Smoke |
| **Opportunist** | Enabler (Ki) | Hitting a staggered enemy grants +Ki | Exploit Weakness, Wall Slam, Ki Blade |

**Duo items (rare, later).** Hades-style "you own A and B" items as the occasional legendary spice,
never the main source of synergy. Examples: *Ghost Smoke* (Phantom Step + Smoke Trail: enemies you
phase through leave smoke behind), *Quake Step* (Shockwave + Exploit Weakness: shockwaves briefly stagger).

**Tags** (`Shadow`, `Pogo`, `Riposte`) stay, but only for **loot weighting and UI grouping**.
*(Replaces the earlier idea of flat "own 2–3 of a tag → bonus" set bonuses: those feel arbitrary
next to emergent synergy.)* Builds currently in the game:
- **Shadow** (dash): Shadow Dash, Smoke Trail, Phantom Step, Fleet Feet
- **Pogo master** (aerial): Shockwave, Momentum, Cloud Step
- **Riposte** (parry): Counter-Slash, Exploit Weakness, Keen Eyes, Inner Ki
- *(Parked: Shuriken, Trash Goblin, see above.)*

### Rarity philosophy (decided)
**Items with multiplicative effects belong at higher rarity**, like Risk of Rain. There, the
*Ukulele* (chance on hit to chain lightning) is uncommon and the *57 Leaf Clover* (luck: every
chance-based item rolls better) is legendary. An item is "multiplicative" when **its value grows with
the rest of your build**:
- **Proc amplifiers:** make every chance-based item trigger more (luck).
- **Chainers / spreaders:** turn one hit into several, so every on-hit item gets more chances.
- **Global boosters:** raise *all* your effect items at once (extra stacks, retriggers).
- **Guardrail breakers:** let effects trigger other effects (deliberately bending the "effect damage
  doesn't proc" rule, with a depth limit).

Rules:
- Multiplicative items are **never Common**. Mild or narrow ones can be Uncommon, and build-wide ones are Legendary.
- Not every high-rarity item has to be multiplicative. A Legendary can also just be a big, build-defining effect.
- **Common = additive stat enablers** (reliable, stack well, never amazing alone).

| Tier | Color | What lives here | Shows up |
|---|---|---|---|
| **Common** | white | Additive stats and simple enablers | Room clears, treasure, shops |
| **Uncommon** | green | Effects, bridges, chance-based procs, conditional multipliers | Treasure, shops, more often deeper |
| **Legendary** | red | Build-wide multipliers (luck, global stacks, proc chains) and build-definers | Bosses, rare treasure rolls |

**Current items by rarity (27, built)**
- **Common (10):** Sharp Claws, Quick Paws, Heavy Paws, Trash-Lid Armor, Whetstone, Thick Fur, Fleet Feet, Acorn Cap,
  Keen Eyes, Inner Ki
- **Uncommon (16):** Shadow Dash, Smoke Trail, Phantom Step, Cloud Step, Shockwave, Momentum, Counter-Slash,
  Exploit Weakness (a *conditional* multiplier, like Risk of Rain's Crowbar, so not Legendary), Scavenger, Thorn Mantle,
  Wall Slam, Shadow Riposte, Static Whiskers, Ember Claws, **Claw Wave**, **Temple Bell**

**Added Nov 28 (user request):**
| Item | Rarity | Build | First copy | Each extra copy |
|---|---|---|---|---|
| **Claw Wave** | Uncommon | General | Every slash flings a crescent wave in the slash direction (6 units, passes through enemies, stops at walls): 20% slash per enemy | +10% |
| **Temple Bell** | Uncommon | Riposte | A successful parry rings out: 120% slash to every enemy within 3 units (the parried attacker is staggered, so it takes ×2) | +40%, +0.5 radius |
New hook: `UpgradeEffect.OnSlash(direction)` (every slash, hit or miss).
- **Legendary (3):** Lucky Bottle Cap, Ringtail Talisman, Ripple Charm

**Item list approved (Nov 28)**, with one flag: **Lucky Bottle Cap and Ringtail Talisman need rework and may be
removed.** Don't build new items or synergies that depend on them. Open concerns to revisit: Lucky Bottle Cap only
matters with the 3 chance items, and the Talisman is a blunt "+1 to everything" (it also boosts the other Legendaries).

### Next 10 items (built Nov 28; the user reviews the list next)
Built on the design rules above. It introduces a **proc system** (chance-based triggers), which the
first Legendaries need in order to multiply anything.

| # | Item | Rarity | Build | First copy | Each extra copy | Multiplies? / combines with |
|---|---|---|---|---|---|---|
| 1 | **Whetstone** | Common | General | Effect damage +15% | +15% | Every effect item (smoke, shockwave, counter, chains, burn) |
| 2 | **Thick Fur** | Common | General | +0.3 s invulnerability after taking damage | +0.3 s | Thorn Mantle, Smoke Screen-style hit payoffs |
| 3 | **Acorn Cap** | Common | Pogo | Pogo bounce height +12% | +12% | Momentum and Shockwave (more airtime = longer chains), Cloud Step |
| 4 | **Static Whiskers** | Uncommon | General | **20% chance** on slash hit: lightning chains to 2 nearby enemies (within 4 units) for 40% slash | +1 target | *Chainer* (the Ukulele analog). More hits = more chances for other items; Lucky Bottle Cap, Exploit Weakness |
| 5 | **Ember Claws** | Uncommon | General | **15% chance** on slash hit to ignite: 4 burn ticks × 15% slash over 2 s | +2 ticks | Burn stacks with Exploit Weakness on staggered enemies; Lucky Bottle Cap; Whetstone |
| 6 | **Scavenger** | Uncommon | Riposte (Ki) | Kills have a **30% chance** to drop a Ki orb (+15 Ki) | +10% chance | Fills the "Ki has no payoff" gap with more heals; feeds future Ki payoffs; Lucky Bottle Cap |
| 7 | **Thorn Mantle** | Uncommon | Riposte | When you take damage: burst for 150% slash (radius 2.5) and stagger enemies hit for 0.4 s | +50% damage, +0.2 s stagger | Bridge (getting hit → stagger). Exploit Weakness, Counter-Slash, Thick Fur |
| 8 | **Lucky Bottle Cap** | **Legendary** | General | Every chance-based item **rolls one extra time** and keeps the best | +1 extra roll | *Proc amplifier* (the 57 Leaf Clover analog): Static Whiskers, Ember Claws, Scavenger and every future chance item |
| 9 | **Ringtail Talisman** | **Legendary** | General | **+1 stack to every effect item you own** (the raccoon's ringed tail) | +1 more | *Global booster*: a bigger smoke trail, wider shockwaves, longer Wall Slam, more chain targets, all at once |
| 10 | **Ripple Charm** | **Legendary** | General | **Effect damage can trigger on-hit items**, with proc coefficient 0.5 (half chance) | +0.25 coefficient (max 1.0) | *Guardrail breaker*: smoke ticks can chain lightning and ignite; shockwaves can chain. Depth limit: ripple-triggered hits can't ripple again |

Spread: 3 Common, 4 Uncommon, 3 Legendary. With these the game has 27 items across 3 tiers.

**Systems this plan needs** (build in this order)
1. **Rarity field** on `Upgrade` (Common / Uncommon / Legendary), with tier colors in the dev panel and (later) the pick screen.
2. **Proc system** in `EffectContext`: `Roll(chance, procCoefficient)` applies **luck** (Lucky Bottle Cap's
   extra rolls). On-hit triggers carry a **proc coefficient**: slash = 1.0, effect damage = 0 (or
   Ripple Charm's value). A small "proc depth" guard stops infinite chains.
3. **New stats:** `EffectDamage`, `HurtInvulnerability`, `PogoHeight`. **New hooks:** player took damage,
   effect hit landed (for Ripple).
4. **Status effects on enemies:** a simple `Burn` component (ticks, refreshes on re-ignite).
5. **Chain lightning:** pick nearest un-hit enemies, draw a quick line (placeholder `LineRenderer`).
6. **Ki orbs:** a pickup that flies to the player.
7. **Ringtail Talisman:** `PlayerEffects` adds bonus stacks when it counts effect stacks (stat items are unaffected).
8. Items 1–3, then 4–7, then 8–10, with a dev-sandbox pass after each group.

The earlier proposals (Rebound, Lingering Smoke, Swift Shadow, Hang Time, Ki Blade, Ki Burst, Smoke Screen,
Opportunist) stay **on hold** and separate from this plan.

**As built (Nov 28):**
- **Proc system:** `EffectContext.Roll(chance, coefficient)` rolls 1 + `ExtraRolls` times (Lucky Bottle Cap).
  `OnProcHit(ProcHit)` fires on every slash hit (coefficient 1, depth 0). With Ripple Charm, effect damage at depth 0
  raises a depth-1 proc hit at the charm's coefficient. Damage caused at depth 1 can't ripple again.
- **New stats:** `EffectDamage` (Whetstone multiplies all `DealDamage`), `HurtInvulnerability` (Thick Fur adds to
  `Health.BonusInvulnerability`), `PogoHeight` (Acorn Cap scales pogo velocity by √(1+bonus)).
- **New hooks:** `OnProcHit`, `OnPlayerDamaged`, `BoostsOtherEffects` (Ringtail adds its stacks to every other
  effect item in `PlayerEffects.Rebuild`, including the other Legendaries), and `Describe(stacks)` (card text).
- **New pieces:** a `Burn` component (re-igniting refreshes it, with the depth rule above), `Zap` (lightning lines),
  `KiOrb` (pops up, then homes in; uses `AddKi`, so Inner Ki boosts it).

### The loop: enough items to combine (decided direction)
*Measured Dec 2026: the recorded Canopy run got ~3 items per floor (9 + a Legendary), so ~30 per run: the "about 12"
estimate below was wrong; the 25–35 target is met.*
Combinations need volume. Aim for **~25–35 items per full run** (Risk of Rain-like density),
not 6–8 (Hades-like).
- **Per floor:** treasure room (pick 1 of 3) + **one reward combat room** (decided; replaces the earlier "~30% chance
  on every combat clear" idea) + shop (3 items) on shop floors. Bosses give a Legendary item plus the movement-ability choice.
- **Current state (built, Nov 28):** each floor has **1 treasure room** (an item totem, pick 1 of 3, in a dead end) and
  **1 random reward combat room** (a totem rises when it's cleared; `Room.GivesRewardOnClear`). Floors 2, 3, 5 and 6 also
  have a **shop** (3 loot-table items priced by rarity: 15 / 30 / 55). **Shops are always 1×1 rooms:** shop floors
  reserve a 1×1 dead end, and the shop is placed before the treasure room. Shinies only come from kills (Crawler 1,
  Crow 2, Rat 3, Puff 3, Beetle 4, Termite 5). That's about 12 free items over 6 floors plus what you can afford, still
  short of the 25–35 target.
- **Bath (decided Nov 28):** one per level, on a random floor except the level's first (option "exactly one per level"
  from the frequency discussion, chosen over a flat 1/3 chance per floor, which leaves about 30% of levels with none).
  The floors are picked once per run from the seed (`RunManager.PickBathFloors`). **Since Nov 28 the bath has its own
  room, `Mock_HotSpring`** (1×1, allowed types = Bath only): a room made for exactly one role is always picked for it
  and never used for anything else (`TemplateV3.DedicatedTo`); the spring sits on its reward marker. Without such a
  room, baths reuse shop-capable 1×1 templates
  (`RoomType.Bath` is allowed wherever Shop is), and shop/bath floors reserve one 1×1 dead end each.
- **Terms:** a **floor** is one whole generated map (Start → Exit hole). A **level** is a biome of 3 floors (floors
  1–3 Canopy, 4–6 Trunk), ending in a boss.
- **Rarity:** Common / Uncommon / Legendary (see "Rarity philosophy"). Deeper floors raise the odds of the higher tiers.
  Duo items, when added, are Legendary.
- **Offer weighting:** items sharing a tag with what you own get more weight (they're more likely to
  combine), but **every 1-of-3 includes one wildcard** from outside your tags, so mixed builds and bridges show up.
- **The pick screen shows** stack count, next-stack value, and a hint when an item touches the same
  verb as something you own ("works with: Smoke Trail").

### Code (built)
- `Upgrade` has **first-copy modifiers**, **extra-copy modifiers** (empty = repeat the first),
  **build tags** (`Shadow`, `Pogo`, `Riposte`) and an optional **`UpgradeEffect`**.
  `PlayerStats.Apply/Remove` adds or undoes exactly what each copy granted.
- `UpgradeEffect` (ScriptableObject) has hooks for dash start/tick/end, pogo, landing, parry,
  slash hit, kill and damage multiplier. Each hook gets the **stack count**; the math is
  `Stacking.Value(first, perExtra, stacks) = first + perExtra × (stacks − 1)`.
- `PlayerEffects` (auto-added to the player) counts stacks and forwards events. `EffectContext`
  holds per-effect runtime state and the damage helpers (`DealDamage`, `DamageCircle`, enemy queries).
- New stats: `DashDistance`, `AirJumpHeight`. New events: `DashStarted/Ended`, `Landed`, `Pogoed`.
- `PlayerStats.TagCount(tag)` is ready for synergy bonuses.

### Isaac-style items: one of each per run (decided and built Nov 28)
Replaces Risk of Rain-style stacking (the user wants to try The Binding of Isaac's model).
- **One of each item per run.** Owned items are never offered again (totems, cards, shops). For now an item leaves the
  pool **only once taken** (skipped items can come back). **Planned change once there are more items:** leave the pool
  **once shown**, as in Isaac.
- **Where items come from (a mix):** the **treasure room** holds **one item** (take it or leave it, "Leave it");
  the floor's **reward fight** offers 1 of 2; the **challenge room** 1 of 3 at rarity odds 2 floors deeper; a **secret
  room** (half the time) 1 of 2 at the same better odds; **shops** sell 3 (an item you've since picked up can't be
  bought); **bosses** (planned) 1 of 3, Legendary-leaning. A totem's offer is kept if you come back, but anything
  you've taken since is swapped out.
- **Stat items are stronger** single copies (e.g. Sharp Claws +35%), and three new Commons let stats still grow:
  **Bottle Shard** (+20% damage), **Coffee Bean** (+15% attack speed, +8% move speed), **Ripe Persimmon** (+1 mask,
  +0.2 s hurt invulnerability).
- **Legendaries:** **Lucky Bottle Cap** and **Ringtail Talisman** were **cut**. New build-defining Legendaries:
  **Thousand Claws** (every 4th slash hit: a ring of 8 claw waves, 40% each) and **Moon Mirror** (a parry hits every
  enemy on screen for 150% and staggers them 0.8 s). Ripple Charm stays.
- **35 items** now (14 Common, 17 Uncommon, 4 Legendary; added Nov 28: **Long Claws** +25% reach, **Sap Claws** slows
  slashed enemies, **Bamboo Spear** turns side attacks into a charge-up thrust, Momentum cut, Springy Tail added);
  aim for about 40 by the playtest. New systems: enemy **slow** (`EnemyBase.Slow`), attack **reach** stat, spear mode. Effect items keep their
  first-copy values until the balance pass. Full list: `Docs/Items.md`.
- *(The proc system's ExtraRolls and the BoostsOtherEffects hook have no users now; kept in case a future item
  needs them.)*

### Item rewards: totems, cards, loot table (decided and built, Nov 28; see the Isaac-style changes above)
- **Item totems:** treasure rooms hold a carved raccoon totem (glowing eyes, ringed body). Reward combat rooms raise one
  out of the floor when cleared. **Walk up to it and the cards pop up.** Pick one and the totem goes dark. Skip, and
  you can step away and come back to the same offer, which is rolled the first time you reach the totem.
- **Cards (Slay the Spire-style, `CardPicker`):** three cards slide up one after another. Each card shows:
  - a rarity-colored frame, the name, and an emblem
  - rarity and build
  - the description
  - for items you own, "Owned ×N → ×N+1" with **Now / Next** values
  - **"Works with:"** your owned items that combine with it (the synergy lists, both directions, then shared build tags)

  Controls: keyboard, gamepad or mouse, plus Skip. The game is frozen while the cards are up.
- **Loot table (`LootTable`):**
  - **Rarity odds by floor:** Common 75% → 35%, Legendary 1% → 8.5% (floors 1 → 6), Uncommon the rest.
  - **Weighting:** a shared build tag ×2.5, a listed synergy with something owned ×1.5.
  - **Wildcard:** the 3rd card comes from outside your tags (once you own tagged items).
  - **No repeats:** an offer never repeats an item. An empty rolled tier falls back to a lower tier, then a higher one.
- **Shops** use the same roll (no wildcard). **Prices by rarity:** Common 15, Uncommon 30, Legendary 55 shinies.
- **Dev sandbox:** "Card pick (floor 1 / floor 6 odds)" buttons; the item list shows each item's rarity.

### Other progression
- **Currency:** shinies drop from enemies and are spent in shops.
- **Shinies are per run** (decided Dec 2): spent in shops, lost when the run ends.
- **Meta (1.0):** "Trash Tokens" from bosses (the meta currency for now, decided Dec 2; spent at the hub workbench) unlock new upgrades in the pool, starting
  perks, and new weapon styles (for example, kusarigama with longer range and slower speed).

---

## 7. Art direction: distinct but solo-friendly

Hand-drawn Hollow Knight-style animation takes a team. Pick a style where **silhouette
and lighting do the work** instead of sprite detail:

*Dec 2026: art direction is **undecided** ("decide later"); the placeholders are shaded colour pixel art. The
recommendation below is one option, not the plan.*

**Recommended: "Ink & Lantern" silhouettes**
- Characters are mostly **near-black silhouettes** with **one accent color**. The raccoon
  has a glowing mask stripe and eyes plus a red scarf. Enemies get their own accent.
  Silhouettes are much easier to draw and animate than shaded sprites, and they read
  well in fast combat.
- Environments are **3–4 flat value layers** (foreground black, mid, background, fog)
  with parallax. Mood comes from URP **2D lights** (already in this project): lanterns,
  rim light, glowing ninja tools.
- The scarf and tail can be **procedural** (a line renderer or spring chain), which gives
  a lot of motion for free.
- Low pixel count: player ≈ 32×32 px at 16 PPU. Fewer pixels means fewer frames to draw
  and a more forgiving style.
- **Juice beats frames:** smear frames on slashes, squash/stretch on jump and land,
  particles, screen shake, and hit-stop. A 3-frame attack with a good smear looks better
  than a 10-frame attack without one.

Alternative if you'd rather draw large than animate frame by frame: draw parts in
Krita/Aseprite and rig them with **Unity 2D Animation** bones (installed). That's cutout
animation like Don't Starve or Hollow Knight's own rigs.

Tools: **Aseprite** (the importer package is already installed: save .aseprite files
straight into Assets), a palette from Lospec (~16 colors), and **Tilemap + Rule Tiles**
(installed) for room geometry.

### Pixel art pipeline (decided, built)
- **Style:** pixel art (characters at minimum). **16 pixels per unit**, game resolution **480×270**
  (30 × 16.9 world units; integer-scales to 1080p ×4, 1440p is non-integer, so test at 1080p). **Changed Nov 28** from
  384×216 (24 × 13.5 units) so the player sees more. One-cell-wide rooms (24 units) are now narrower than the view, so
  the camera centers on them and a strip of background shows at each side. The raccoon is ~24 px tall on a **48×48 canvas** (room for attack smears).
  Everything uses the same pixel size: never scale sprites non-uniformly.
- **Tool:** Aseprite (built from source, personal use). Palettes from Lospec. The starter raccoon uses an 11-color gray, black and red palette.
- **Files:** save `.aseprite` directly under `Assets/_Project/Art/`. They auto-import (via `PixelArtImportSettings`) as an
  Animated Sprite: 16 PPU, point filter, no compression, layers merged, **pivot = bottom-center of the canvas (the feet)**.
- **Animations:** each Aseprite **tag** becomes an animation with the same name. `PlayerAnimator` plays them by name from
  the player's state, with fallbacks for missing ones. Tag names: `idle, run, jump, fall, land, dash, attack,
  attack_up, attack_down, parry, parry_success, hurt, focus, death`.
- **Camera:** URP Pixel Perfect Camera (16 PPU, 480×270) in the Tower and Dev Sandbox scenes, **Crop Frame = Stretch
  Fill**: it always renders exactly 480×270 and stretches to the window, so the zoom is identical at any window size.
  (With Crop Frame = None, it only scales by whole numbers and shows *extra* area in odd window sizes, e.g. a ~1000 px
  wide Game view looked zoomed out.)
- **Starter art:** `Art/Characters/Raccoon.aseprite` is a generated starting point (layers: Outline, Tail, Legs, Body,
  Head, Scarf; tag `idle`, 4 frames) meant to be redrawn and expanded, not final art.
- **Enemy animations:** more tags are played by name from code (`EnemyBase.PlayAnim("tag")`, no-op if the tag is missing;
  speed 0 holds the first frame as a telegraph pose). The Termite has `charge` (head lowered, running legs).
- **Enemy art:** `Art/Enemies/<Name>.aseprite` (32×32 canvas, layers Outline + Main, a looping `idle` tag), matched to
  `Prefabs/Enemy_<Name>.prefab` by name via *Raccooninja ▸ Setup Enemy Art*. All six enemies have generated placeholder
  sprites. Enemies show hits, telegraphs and staggers by **tinting** the sprite (red = unparryable windup,
  yellow = parryable, blue = staggered; the Ronin Rat/Termite keep the warning color during the live attack too). Art uses
  the **`Raccooninja/Sprite Flash`** shader (`Art/Shaders/SpriteFlash.shader` + `SpriteFlash.mat`), which blends the
  sprite toward a solid color, so flashes read on dark sprites. It's driven by `SpriteRenderer.color`
  (rgb = flash color, alpha = 1 − amount). The shader is unlit, so enemies aren't tinted by 2D lights yet.
- **Enemy art is drawn 1.25× bigger than the hitbox** (`EnemyArtScale` in the setup menu); colliders and attack
  hitboxes are unchanged. The non-integer scale makes slightly uneven pixels. Final art should be *drawn* at the
  bigger size (scale 1).
- **Level art (room skins):** rooms keep their box layouts and colliders, but a *skin* swaps the flat boxes for
  **tiled pixel sprites** (`SpriteDrawMode.Tiled`, 16×16 tiles at native size) plus generated decor.
  **Canopy skin (built, rudimentary):** `Art/Canopy/Tiles/`: leaf-mass walls and ceiling, mossy branch floor, leaf
  platforms (0.5-tall platforms), bark pillar (taller blocks), bramble-and-berry doors (blockers, deliberately distinct),
  thorn strips (hazards), dark-green foliage background. `Art/Canopy/Decor/`: hanging vines, sunbeams (drawn in front),
  and a bird's nest with two eggs (a nod to the opening). Palette: leaf greens, bark browns, gold light flecks.
  (*Build Canopy Art*, which applied it to the V1 rooms, was removed with those rooms on Nov 28.)
  The Trunk keeps flat placeholder colors until it gets its own skin.
- **Layered, overlapping backgrounds (Terraria / Silksong style)** (Canopy version **built Nov 28**, see "Canopy
  background (built)" below). Several parallax layers at different depths, overlapping each other, plus occasional
  foreground layers in front of gameplay, so the tree feels deep and alive instead of a flat backdrop. Approach:
  - **Layers (back → front):** sky/glow → far silhouettes (distant branches, other trees) → mid foliage →
    near background (just behind gameplay) → **gameplay** → **foreground** silhouettes (leaves, branches, vines
    passing in front of the camera). Add fog or haze bands and light shafts between layers.
  - **Depth through color (atmospheric perspective):** farther layers are lighter, hazier and lower-contrast, closer
    layers darker and more saturated. Foreground is near-black silhouette, matching the "Ink & Lantern" direction.
    Gameplay surfaces keep the strongest contrast so they always read.
  - **Parallax:** each layer moves at a fraction of the camera's movement (e.g. far 0.1, mid 0.3, near 0.6,
    foreground 1.2–1.4). Layers tile horizontally and are snapped to the pixel grid so they don't shimmer.
  - **Per floor, not per room:** backgrounds span the whole floor and follow the camera, so they flow continuously across
    room boundaries. Rooms keep their own near-background details (vines, nests, sunbeams).
  - **Per biome / level:** Canopy = sunlit greens and gold with sky gaps. Trunk = warm amber wood and glowing fungus, with
    outcrops showing the Canopy layers outside. Roots = dark blue and violet bioluminescence. Layers could also
    crossfade between inside and outside zones.
  - **Readability rules:** foreground elements stay sparse and never cover the player or enemies for long (fade them
    when the player is behind). Backgrounds never use the colors reserved for hazards or telegraphs (red, bright yellow).
  - **Code sketch:** a `ParallaxLayer` component (sprite, parallax factor x/y, tiling, sorting order, tint) and a
    `BiomeBackground` ScriptableObject listing the layers, referenced from `FloorConfig`. The floor builder spawns it under
    the camera. 2D lights can light layers separately (e.g. sunbeams only on mid layers).
- **Canopy background (built Nov 28, first pass, not yet seen in Unity):**
  - **Code:** `BiomeBackground` (ScriptableObject: clear color, layer list, *Hide Room Backdrops*) referenced from
    `FloorConfig.background`; `ParallaxBackground` (one per scene, built by `RunManager` each floor; same biome = no
    rebuild, so the layers flow on between floors). Each layer is a Tiled sprite a bit bigger than the view, moved by
    camera × parallax wrapped to one tile (endless, no gaps) and snapped to the 16 PPU grid. Layer options: parallax x/y,
    fit-to-view (sky), tile x/y, drift (units/s), offset, sorting order, tint, alpha pulse.
  - With a background set, each room's flat `Background` fill and the corridors' dark backdrop are **hidden** so the
    layers show through (rooms keep their walls, decor and tiles).
  - **Layers** (`Art/Canopy/Backgrounds/CanopyBG_*.png`, generated by `Tools/Art/Backgrounds/canopy_background.py`,
    all seamless tiles): **Sky** (fixed, warm light above → teal below, dithered bands), **Far** ×0.1 (hazy pale clumps,
    distant trunks of other trees), **Mid** ×0.3 (foliage on diagonal limbs), **Shafts** ×0.45 (translucent sunbeams,
    slow drift + pulse), **Near** ×0.6 (teal-grey limbs and hanging vines), **Front** ×1.3 (sparse near-black leaf
    clumps and vines, 90% opacity, drawn over gameplay). Sorting: −100…−70 behind (room fills were −20), front 100.
  - **Readability choices:** background limbs are **diagonal, never horizontal**, so they can't be mistaken for
    platforms; **no hanging vines in the foreground** (dark vertical lines read as ropes), and the rope tile got a dark
    outline and brighter colors so climbable ropes pop on the light layers (corridor ropes are no longer tinted); the near layer is teal-grey and lighter than the green walls; the whole background is lighter and hazier
    than gameplay, so dark walls, the raccoon and enemies read as silhouettes against it. No red or bright yellow.
  - **To apply:** *Raccooninja ▸ Build Canopy Background* (makes `Data/Backgrounds/Background_Canopy.asset`, sets it on
    Floor_1–3). *Build Canopy Content* also sets it. Clearing a floor's *Background* field goes back to the flat look.
  - **Trunk and Roots sets (Dec 2, placeholders):** `Tools/Art/Backgrounds/deep_backgrounds.py`, same six layers.
    Trunk: amber light falling down the hollow, a wood-grain far wall with knots, bore holes and a crack of light,
    sinewy strands with termite galleries and dried sap runs, dust motes drifting up, dark fibres with pale glowing
    bracket fungus, splinters in front. Roots: indigo to black, hazy root curtains with faint glowing specks, tangled
    roots around buried junk (bottle, tin can, gear, teacup), cyan and violet spores, thick dark roots with glowing
    caps, root tips in front. *Raccooninja ▸ Build Trunk + Roots Backgrounds* sets them on Floor_4–6_Trunk + Floor_Boss2
    and Floor_7–9_Roots + Floor_Boss3 (*Wire Full Run* and *Build Roots Floors* keep them now).
  - **Not done yet:** fading foreground pieces when they cover the player; per-room light (dappled 2D lights); the
    Trunk outcrops still show the hollow (no Canopy-outside view); hand-drawn replacements for the generated layers; checking the 2D global light doesn't darken them.
- **Watch out:** `PlayerFeel` squash and stretch scales the sprite, which distorts pixels. Keep it subtle,
  or replace it with drawn squash frames.

Animation budget for the player, MVP (frame counts):
idle 4 · run 6 · jump 2 · fall 2 · land 2 · attack side/up/down 3 each · dash 3 ·
parry 3 + success flash · hurt 2 · focus 4 loop · death 6. **About 45 frames total.**

---

## 8. Code architecture (what's in `Assets/_Project/Scripts`)

```
Core/       Health, DamageInfo, Team, HitStop, CameraShake, Pogoable, Hazard, SapSurface, BouncePad
Player/     PlayerInputReader, PlayerController, PlayerCombat, PlayerStats, PlayerEffects,
            PlayerFeel, PlayerCombatVisuals
Enemies/    EnemyBase (shared: solid body, contact damage, knockback, dummy mode, death),
            EnemyMelee, EnemyCrawler, EnemyCrow, EnemyBeetle, EnemySporePuff,
            EnemyProjectile (bombs/spores), EnemyHitbox, EnemySpawner
Dungeon/    FloorLayoutGenerator (pure C#), FloorGenerator, FloorConfig, Room,
            RoomTemplate, FloorExit
Run/        RunManager (seed, floor index, next floor), Upgrade (+ Stacking), UpgradePickup
Upgrades/   UpgradeEffect, EffectContext, Effects/ (SmokeTrail, PhantomStep, Shockwave,
            Momentum, CounterSlash, ExploitWeakness)
UI/         DebugHUD (temporary IMGUI health/Ki/floor readout)
CameraRig/  RoomCamera (follows player, clamps to current room)
Dev/        DevSandbox (item panel, god mode, dummy toggle, slow-mo)
Editor/     GreyboxSetup: menu items that build greybox content (Level 1, Trunk/Level 2, dev sandbox)
```

Conventions:
- **Layers:** Ground, Player, Enemy, EnemyAttack. Player and Enemy bodies **collide** (solid
  enemies; the ground check counts enemies, so you can stand on them). Enemies pass through each other.
- **Teams** decide who can hurt whom, so enemy hitboxes ignore other enemies.
- Content is data-driven: floors, upgrades and enemy pools are ScriptableObjects or prefabs, so
  you can add content without touching code.

---

## 9. Milestone checklist

**M1: Feel (greybox)**
- [x] Movement: accel, variable jump, coyote, buffer, dash
- [x] Attack in 3 directions, pogo, recoil, hit-stop
- [x] Parry window, stagger, Ki, focus heal
- [ ] Tune values in a test room until it feels great (play Hollow Knight side by side)
- [x] Placeholder SFX: 34 synthesized sounds (`Tools/Sfx/synth.py` → `Resources/Sfx`), played via `Sfx.Play(name)`

**M2: Run loop (greybox)**
- [x] Floor generator + room templates + blockers + combat lock-in
- [x] Exit → next floor, seeded
- [x] Upgrade pickups, basic HUD
- [x] **Effect-upgrade system (`UpgradeEffect` hooks)**, Risk of Rain stacking, build tags
- [x] 15 items across 3 builds (Shadow, Pogo master, Riposte) + general
- [x] Bridge items: Wall Slam, Shadow Riposte (+ generic stagger for every enemy)
- [x] Loot table (rarity odds by floor, tag/synergy weighting, wildcard) + Slay the Spire-style **card pick** + item totems
- [x] **Generation v2** (§5): varied room sizes, door slots, reachability, placeholder rooms
- [x] Apply the room design guide (§5) to the placeholder builder; validator checks + Scene-view overlays
- [x] **Enemy AI v2** (§4): platform graph, drop/jump movement, pathing chase, perception, attack tokens, leash
- [ ] Generation v2 step 4: Tilemap room authoring + validator
- [x] **Next 10 items** (§6): rarity field, proc system (luck, proc coefficients, ripple depth), Whetstone, Thick Fur,
  Acorn Cap, Static Whiskers, Ember Claws, Scavenger, Thorn Mantle, Lucky Bottle Cap, Ringtail Talisman, Ripple Charm
- [ ] *(on hold)* More items from the proposal list: Rebound, Lingering Smoke, Swift Shadow, Hang Time, Ki Blade, Ki Burst, Smoke Screen, Opportunist
- [ ] Balance pass: tune enemy HP to hits-to-kill breakpoints so each upgrade is noticeable (§6)
- [x] Death / victory screen with run summary (floor, time, kills, shinies, build, seed; retry, same seed) + pause menu
- [x] 4 more enemy types (Caterpillar Crawler, Crow Bomber, Bark Beetle, Spore Puff)
- [ ] Author ~12 room templates with Tilemaps

**Dec 2026 direction: Canopy fun for a stranger** (see "Direction"; the M3/M4 lists below are the older plan)
- [x] Design doc updated with the new direction (Dec 2)
- [x] Quick fixes from the Nov 30 playtest (`Docs/Playtests.md`)
- [ ] Run log (rooms, times, damage sources, deaths, items offered/picked) for tuning numbers
- [ ] Canopy roster by job: 8–10 enemies, missing skill tests designed, Ronin Rat recoloured
- [ ] Fixed path + slots; short plain hallways; elites off; Canopy converted
- [ ] Canopy rooms rebuilt around encounter sets (2–3 each); floor 1 approachable
- [ ] Difficulty levels v1 (enemy stats, unlocked by winning)
- [ ] Readability pass (planks/ropes, boss tints only on tells, slash impact)
- [ ] Stranger playtest of the Canopy (recorded, run log on)

**M3: Vertical slice**
- [~] Player art + animation: placeholder raccoon with all 14 tags (idle, run, jump, fall, land, dash, 3 slashes, parry,
  parry_success, hurt, focus, death), generated by `Tools/Art/Raccoon`. Hand-drawn art can replace it tag by tag
- [x] Canopy tileset (rudimentary: leaf walls, branch floors, leaf platforms, brambles, thorns, decor)
- [x] Layered parallax backgrounds + foreground silhouettes (Terraria/Silksong style, see §7): Canopy first pass Nov 28
- [ ] Dappled lighting; foreground fade behind the player (Trunk/Roots background sets: placeholders built Dec 2)
- [~] Boss 1: the Nest Mother, built Nov 30 (placeholder art, plain arena), needs playtesting
- [~] Trunk (Dec 2): 3 new enemies, 10 mock rooms, the full run (Canopy, Nest Mother, Trunk 1–3, victory); no Trunk boss yet
- [ ] Main menu, pause, settings (rebind controls)
- [ ] Playtest with 5 people and watch where they die and what they ignore

**M4: Movement abilities & gated arenas** *(superseded Dec 2026: abilities are items in the pool; no boss ability reward)*
- [ ] Wall cling/jump and extra air dash as upgrades (double jump already exists)
- [ ] `minLevel` / `requiredAbilities` on templates + `GatedArea` pockets
- [ ] Boss reward: choose 1 of 2 movement abilities
- [ ] Level 2–3 arena templates built around those abilities

**M5+: Content & polish** → biomes 2–3, shop, meta progression, Steam page, trailer.

---

## 10. Open questions for you
- **Decided Dec 2026** (see "Direction"): run length 12 floors (3 per biome + bosses), ~20–30 min; movement abilities
  are items; difficulty levels unlocked by winning; meta = item unlocks + hub services.
- **Flagged for rework (Dec 2026):** hallways, path shape, traps/hazards, healing, art direction, a "build seed"
  first pick, per-floor mini-bosses and rival duels.
- Single weapon, or a few weapon styles as meta unlocks?
- ~~Run length: is 9 floors right, or would 6 shorter floors fit better?~~ 12 floors (Dec 2026).
- ~~Hub with NPCs, or straight menu → run for 1.0?~~ Hub with NPCs (decided Dec 2, §3 "The hub").
- Platform target: PC only, or Steam Deck/controller-first? (The Steam Deck matters for UI scale.)
- ~~Which movement abilities make the cut, and which one should Boss 1 guarantee?~~ Abilities are items in the pool (Dec 2026).

---

## 11. Project setup & workflow (for future sessions)

**Setup:** Unity **6000.6.10f1**, 2D URP, Input System. Git repo `github.com/sashasagebd/raccooninja` (branch `main`;
`.gitignore` excludes Library/Temp/Logs/UserSettings/IDE files; `.gitattributes` marks art as binary). Aseprite is built
from source at `~/src/aseprite/build/bin/aseprite` (personal use).

**Menu items (Raccooninja ▸ …) and what they touch:**
| Menu | Does | Overwrites |
|---|---|---|
| Build Canopy Content (was Build Greybox Content) | Everything from scratch: layers, Player, enemies, items, Canopy floors (V3, using the hand-made + mock-up rooms), Tower scene, then re-applies art/AI | **Player + enemy prefabs and the Tower scene** (Inspector tweaks are lost). Rarely needed now |
| Build Trunk (Level 2) Content | Trunk rooms (v1), Termite, Floors 4–6, adds them to the run | Those assets |
| Build Enemies | Crawler, Crow, Beetle, Spore Puff prefabs and floor spawn pools | Those prefabs |
| Build Upgrade Items | All item assets + Tower upgrade pool | Item assets |
| Build Dev Sandbox Scene | DevSandbox scene: a pen per `Enemy_*` prefab (flyers get roofed pens), nav platforms | DevSandbox scene |
| Build Canopy Art | Canopy v1 room templates with the pixel tiles | Those room prefabs |
| Build Generation V2 Content | Switches all floors to V2 with the hand-made + mock-up rooms (the generated Trunk/outcrop greybox rooms were retired Nov 30), runs the validator | Floor settings |
| Use Generation V1 | Switches floors back to V1 | Floor settings |
| Validate V2 Rooms | Checks every V2 room against the room design guide | Nothing (reports) |
| Setup Pixel Art Pipeline | PlayerAnimator + raccoon art on the Player, Pixel Perfect Camera (480×270, Stretch Fill) in both scenes | Uses safe prefab editing |
| Setup Enemy Art | Puts `Art/Enemies/<Name>.aseprite` into `Enemy_<Name>` (1.25× scale, flash material) | Safe prefab editing |
| Apply Enemy AI Profiles | Movement abilities per enemy | Safe prefab editing |
| Rebuild Termite as Shooter | Converts the Termite to `EnemyShooter`, sets 1.5 s level shots | Safe prefab editing |
| Use Generation V3 (corridors) / Use Generation V2 (grid) | Switch every non-boss floor between the corridor generator and the grid one (V3 also sets corridor art) | Floor settings |
| Room Tools ▸ New V2 Room… | A hand-made room prefab in `Prefabs/Rooms/<area>/Finished`: size, biome, idea; frame painted, door spots marked; opens it with the Tile Palette | Nothing (refuses existing names) |
| Room Tools ▸ Bake & Validate | Tiles → box colliders, chosen doors → openings + blockers, fallback spawn points; runs the validator; adds the room to its biome's floors | That room's `Baked` child and door list |
| Room Tools ▸ Play This Room | Bakes, then runs just that room in `Scenes/RoomTest.unity` (R = new fight, dying restarts) | RoomTest scene settings |
| Room Tools ▸ Room Pool (Dec 2026) | A window listing every hand/mock-up room per area with an in-pool switch (= not *Shelved*), All off / All on / Finished only, and a warning when no room left can be a start, exit, shop, … | The rooms' *Shelved* flag and the floors' room lists |
| Room Tools ▸ Create Tiles & Palette | The paint tiles (`Art/Canopy/RoomTiles`) and the "Raccooninja Rooms" palette | Those tiles |

**Rules of thumb:**
- Click into Unity and **wait for compiling to finish** before running a menu (otherwise the old version runs).
- **Close a prefab in prefab mode** before a menu edits it. Unity can re-save the open copy over file changes
  (this happened twice with the Player prefab).
- Value changes to prefabs go through menus that use `PrefabUtility.LoadPrefabContents`, or are made by hand in the Inspector,
  never by editing prefab files directly.
- "Scene has been modified" prompts are usually the Pixel Perfect Camera recalculating. **Save** is safe.
- **Rooms only exist in Play mode** (generated per floor). To inspect a room, open its prefab.

**Dev tools:** **F1** or **`** (backquote, for laptops where F1 is a media key) = infinite health in any scene (hits still land). The minimap (top right) is always on. The **Dev Sandbox** panel (Tab) has items +/−,
god mode, infinite Ki, slash hitbox overlay, enemy AI toggle, respawn, time scale, enemy path drawing,
build/effect status. RunManager **Start Floor** jumps to a floor (3 = first Trunk floor).

**Testing approach:** C# compiles are checked outside Unity against the editor's DLLs. Pure logic (layout generators,
NavGraph, stacking math) is fuzz-tested with small .NET harnesses before going into Unity.


**Placeholder content generators (`Tools/`, see `Tools/README.md`):** `Tools/Sfx/synth.py` (all sounds),
`Tools/Art/Raccoon` (raccoon parts + every animation), `Tools/Art/Enemies` (enemy idles + attack poses). They write
straight into the project. Hand-made files with the same names replace them.

**Controls added:** Esc / P / gamepad Start pauses (Resume, Restart run, Sound volume, Quit). Dying shows the run summary
(Try again / Same seed again / Quit). `HitStop.SetPaused` freezes the game without hit-stops undoing it.

## 12. Where we left off (status, Nov 28 2026)

**Roadmap (agreed Nov 28):** finish the Canopy as a vertical slice before more Trunk work (pillar 5).
1. **Phase 1, feel (done, Nov 28):** placeholder sound, raccoon animations, enemy telegraph poses, death and pause screens.
2. **Phase 2, builds:** rarity + loot table + card pick + totems (**built Nov 28**), the next 10 items (**built Nov 28**,
   approved, with Lucky Bottle Cap and Ringtail Talisman flagged for rework or removal), a hits-to-kill balance pass
   (**waiting** for the go-ahead).
3. **Phase 3, Boss 1:** a v2 boss arena, the boss (egg-thief bird or Great Horned Owl, still to pick), a Legendary reward.
   **Built Nov 30: the Nest Mother** (see the status bullet below).
4. **Phase 4, Canopy polish:** hand-painted Tilemap rooms (generation v2 step 4), parallax backgrounds, lit sprites, a
   playtest with about 5 people.
5. **Phase 5:** movement abilities and gated arenas, Trunk art and boss, parked builds, meta progression.

**Room generation plan (agreed Nov 28):**
1. Encounters (built).
2. Variant layers and idea tags (built).
3. Floor pacing plus traversal, challenge and secret rooms (built).
4. Tilemap room tools (**built Nov 28**: New V2 Room, paint tiles + palette, clickable door markers, Bake & Validate,
   Play This Room), plus lock spikes, pogo orbs, ropes, jump-through planks and the mantle.
   **Next: Generation v3** (rooms joined by corridors, Gungeon-style; see §5). The user is hand-making one or two
   reference rooms per size.
5. Readability: landmarks, exit cues, minimap reveal (the minimap already shows only visited rooms).
6. Biome mechanics (Canopy: wind, swaying branches, bounce leaves; Trunk: sap, mushrooms, breakable bark floors).

**Status update (Nov 28, evening):**
- **Built since the roadmap:** Generation v3 (corridors, Gungeon-style; switch with Use Generation V3/V2), tall and
  custom-size rooms, minimap doors after clearing, trap corridors with a 5-tile safe zone, the paint tiles Wood, Log
  End, Spike Trap and Wind (×4), a Ropes layer (ropes overlap planks), ropes through planks (climb up onto a plank,
  Down to grab), per-room enemy types and spawn markers, door checkboxes and a Show guides toggle in the room
  inspector, and Bake All Hand Rooms.
- **User's rooms:** Canopy_Hand_01–03 (hand-made, V3 floors).
- **Committed:** `4f1cafb` (enemies, 20 mock-up rooms, Canopy on hand-made rooms). **Uncommitted** since then: everything
  in "Since commit 4f1cafb" below (ask before committing; the user pushes).
- **Known Unity issue:** two editor freezes while using Tile Palette dropdowns (Linux/Wayland). Switch layers by
  clicking Grid ▸ <layer> in the Hierarchy instead. If Unity freezes, press Esc, or the process can be stopped (rooms
  auto-save in prefab mode).
- **New enemies (built Nov 28, after compaction):** the **Quill Brute** (porcupine tank, 2× raccoon height: double-charge
  stampede, parryable, quill bristle against hugging) and the **Weaver Spider** (raccoon height, 2× long: web shot that
  slows you, dash breaks it, web patches; parryable pounce, guaranteed on a webbed player). See the Enemy catalog (§4).
  **To try them in Unity:** run *Raccooninja ▸ Build Enemies* (makes both prefabs, applies their art and AI profiles,
  and adds them to the floor spawn lists), then rebuild the Dev Sandbox for a pen each. Tuning is not playtested yet.
- **Mock-up rooms (Nov 28):** five rooms in `Prefabs/RoomsV2/Mockups` (see §5, Mock-up rooms). Pacing: the
  every-3rd-fight breather was removed (kept as an idea).
- **Canopy wired to hand-made + mock-up rooms only (Nov 28):** V1 rooms and Canopy placeholders deleted; 11 Canopy
  rooms can be the exit. **To apply in Unity:** *Room Tools ▸ Rebuild All Mockup Rooms* (adds the new floor exits).
- **20 mock-up rooms (Nov 28):** 15 more Canopy rooms for the v1 Canopy prototype, every enemy featured about
  equally (see Mock-up rooms in §5).
- **More enemies (Nov 28):** Leaf Mantis, Pillbug Roller, Wasp Nest + Wasp (see the Enemy catalog). Run *Build Enemies*
  to make them.
- **Balance lists (Nov 28):** `Docs/Items.md` and `Docs/Enemies.md` hold every item's and enemy's current numbers,
  hits-to-kill tables, testing notes and a change log. Keep them updated whenever values change.
- **Offered, not decided:** a bake note for solid-looking blocks painted on Decor; 5-wide centered doors for
  odd-width rooms (on hold). **Later (Nov 29):** paintable Variant/Optional tile layers in hand rooms (bake each into
  its own collider group so `ApplyVariants` toggles it; checker tests every combination). Bake ignores them today.
  **Room count advice (Nov 29):** ~20 Canopy combat rooms + run-wide no-repeat to stop repeats within a run; 30–36 to
  vary runs; per-floor pools (~8 each + ~10 shared) and room mirroring for a longer Canopy.

**Since commit 4f1cafb (Nov 28, late night; uncommitted, not yet played in Unity unless noted):**
- **Enemies unlock floor by floor** on the Canopy (floor 1 Rat, Caterpillar, Crow, Pillbug; 2 + Mantis, Puff, Beetle;
  3 + Spider, Brute, Nest, Termite). Rooms only use unlocked types; locked spawn markers spawn an unlocked enemy. The
  floor files were edited directly (no Unity step).
- **Isaac-style items:** one of each per run (leaves the pool once taken; "once shown" later), treasure = one item,
  spoils 1 of 2, challenge 1 of 3 (+2 floors rarity), secret 1 of 2 (+2), shops skip owned items. Stat items
  strengthened; new Bottle Shard, Coffee Bean, Ripe Persimmon. Lucky Bottle Cap and Ringtail Talisman **cut**; new
  Legendaries **Thousand Claws** and **Moon Mirror**.
- **Pogo changes:** pogo orbs are **Cuphead-style** (in the air, touch one and press Jump to spring off; refreshes the
  air jump, not the dash; down-slash still works). **Pogos, mushroom pads and orbs no longer refresh the dash.**
  **Enemy pogos: once per airtime** (orbs, spikes, bombs etc. unlimited). New Uncommon **Springy Tail** (+1 enemy
  pogo). **Momentum cut** (relied on pogo chains).
- **New items:** **Long Claws** (Common, +25% reach), **Sap Claws** (Uncommon, slashed enemies at half speed 1.5 s;
  new `EnemyBase.Slow`), **Bamboo Spear** (Legendary: side attacks become a long thrust; hold to charge up to 250%
  damage + lunge). **35 items** (14 Common, 17 Uncommon, 4 Legendary).
- **Fixes:** Spore Spring redesigned (mushrooms bounce ≈4.5 tiles, not 8; the room checker now knows); stuck at the
  bottom of corridor shafts (the climb-back rope ended in mid-air: shafts with a rope now have a jump-through plank at
  the top that the rope runs through; harness checks it); Termite showed the Ronin Rat's art (Setup Enemy Art now
  detects art from another enemy's file).
- **Tools:** V3 harness **REPRO mode** rebuilds an in-game floor from its run seed (used to find the stuck shaft);
  room layouts + reachability checker saved in `Tools/Rooms/`.
- **To apply in Unity (user):** *Build Upgrade Items* (new/cut items), *Room Tools ▸ Build Mockup Rooms* (rebuilds the
  deleted old Spore Spring), *Setup Enemy Art* (Termite art) if not done yet.
- **Layered parallax background (Canopy, first pass):** 6 generated layers (sky, far, mid, sunbeams, near, front)
  via `BiomeBackground` + `ParallaxBackground`; rooms' flat fills hidden on floors that have one. **To apply:**
  *Raccooninja ▸ Build Canopy Background*. Details in §7.
- **Dev: "Revive here (dev)"** on the death screen (editor and development builds only): full health where you
  died, same floor, items and shinies, 2.5 s invulnerable. `RunManager.ReviveHere`.
- **Wider view (Nov 28):** game resolution 384×216 → **480×270** (25% more visible each way) in the Tower, Dev
  Sandbox and RoomTest scenes and in *Setup Pixel Art Pipeline*; the sky layer redrawn at 480×270.
- **Fix: Nest Hollow** could lock you in: a walker spawned on top of the central beam (8 tiles up, nothing leads
  there) needed a double jump. Added a rope up the beam's left side. The room checker now also flags any standing
  spot you can't reach (enemies can be spawned on any surface); all 20 mock-ups pass. **To apply:** *Room Tools ▸
  Rebuild All Mockup Rooms* (or rebuild just Nest Hollow).
- **Fix: Canopy Hand 01** had the same lock-in: the high center platform (row 10) was only reachable by dropping in
  from above; its two orbs sit right under it, so springing off them hits the underside. Added two pogo orbs beside
  it at (8,8) and (15,8), reached from the side platforms. **To apply:** *Room Tools ▸ Bake All Hand Rooms*.
  New `Tools/Rooms/hand_rooms.py` checks hand-painted prefabs the same way (all 3 pass).
- **Checker fix:** pogo orbs only lift you ≈2.2 tiles (12.5 u/s against the jump's gravity), not 4+; reach.py now
  allows landing at most 3 rows above an orb. All rooms still pass.
- **Enemy pass over all 20 mock-ups (Nov 28):** new `Tools/Rooms/enemy_fit.py` checks each room's enemies against what
  they need (surface width, headroom, a lane for chargers, stalks a walker can't cross, nest in slashing reach). Changes:
  **Pillbug Roller is Trunk-only** (out of Canopy pools and rooms: Pillbug Ramp → **Beetle Ramp**, Brute Pit + Puff,
  Crow Cliffs + Rat, Termite Bunker + Rat, Spore Spring + Crow); **Mantis Reeds**: Brute → Spider (the stalks chopped the
  floor into 4-wide pockets the brute couldn't leave or charge in); **Spider Lattice**: nest moved under a branch (it
  hung ~10 tiles above the highest surface); **Rat Rooftops**: Nest → Termite (no low ceiling to hang from). Code:
  mushroom pads bounce walking enemies (no more stuck-in-a-pit); random nests only spawn under a ceiling ≤3 above the
  spot; an enemy that doesn't fit is skipped instead of ending placement. Canopy floor 1 is now Rat, Caterpillar, Crow.
  **To apply:** the 9 changed rooms' prefabs were deleted (backup in the session scratchpad); run *Room Tools ▸ Build
  Mockup Rooms* to rebuild just those (they re-register on their floors).
- **Reachability pass (Nov 28):** the room checker's updraft model was far too generous (it let you land 5 rows above
  an updraft; really ≈2), and it now also checks that you can get back from a ceiling-door landing. Every surface in
  all 20 mock-ups and 3 hand rooms is reachable (so every enemy spawn spot is). Fix: **Wasp Chimney**'s upper updraft
  now reaches level with the top shelf (its puff marker, the top shelf and the upper-left door were unreachable).
  **Corridors:** every main-path shaft now gets the climb-back rope + plank too, so every side-to-side corridor works
  both ways; the harness checks it (0 failures in 10,000 floors per biome, 0 unsolvable with the real rooms).
  **To apply:** *Room Tools ▸ Build Mockup Rooms* (rebuilds the deleted Wasp Chimney).
- **Removed rooms (Nov 28):** the four 2×2 arenas (Thorn Garden, Termite Towers, Spider Lattice, Brute Pit) and the
  tall mushroom room (Spore Spring) were shelved, then **deleted** (prefabs and layouts). The **Shelved** checkbox on
  hand-made rooms stays: a shelved room is kept in the project but left off every floor (`SHELVED` in
  `Tools/Rooms/rooms2.py` for mock-ups). Now **15 mock-ups** (14 Canopy + Termite Descent for the Trunk); Canopy floors
  use 17 rooms (3 hand + 14 mock-ups), 8 of which can be a floor's exit. Enemy coverage: Rat 7, Spider 5, Termite 5,
  Puff/Beetle/Mantis 4, Crow/Caterpillar 3, Brute/Nest 2.
- **Enemies follow you better (Nov 28):** jumps now clear whatever's in the way (stumps, posts between floor pieces)
  and walkers jump close to what you can: Rat 4 up / 6 across, Spider 5/7, Mantis 3.5/5.5, Termite/Beetle/Pillbug
  2.5/4.5, Brute 2/4 (still can't hop the 3-tall stumps). Set in the prefabs and the AI profile table (no Unity step).
- **Bath room (Nov 28):** new 1×1 **Hot Spring** mock-up, the bath's own room (the bath was already on Canopy floor 2
  or 3, once per run; it used to borrow a random small room). Rooms can now be made for exactly one role
  (*Types* = Bath only): they're always picked for that role and never used for others. **To apply:** *Room Tools ▸
  Build Mockup Rooms*.
- **8 new items + active items (Nov 29):** Raccoon's Rummage, Lantern Moth, Ki Burst, Wall Runner's Wraps, Tail Whip,
  Smoke Bomb Pouch, Nine Tails, Cursed Mask (details in `Docs/Items.md`; 43 items). **Active items are in:** a new **item
  button (E / B / gamepad LB)**, one item slot (picking up another swaps and drops the old one), recharged by winning
  fights (`Room.AnyCleared`), slot shown bottom left (`PlayerActiveItem`, `ActiveItemEffect`). New hooks: effects get
  `OnUpdate`; enemies can be blinded (`EnemyBase.Blind`); secret walls can glow (`BreakableWall.Reveal`); new player
  animation tags (all optional, with fallbacks): `wall_slide`, `wall_jump`, `tail_whip`, `ki_burst`, `throw`.
  Thunder Acorn and Trash Panda Pact are planned (Items.md). **To apply:** *Raccooninja ▸ Build Upgrade Items*.
- **Nov 29:** Caterpillars crawl along walls and ceilings (crawlid-style; hits knock them loose). **Focus heal costs
  66 Ki** (was 33): a full bar (99) is one heal with change, so healing is a bigger decision (and Ki Burst competes for
  the same bar).
- **Caterpillar rework (Nov 29, later):** crawling now follows the tile outline (kinematic while attached), fixing
  stairs and getting stuck at door spots; on a ceiling above you it blinks and drops on you, then crawls on as usual
  (see `Docs/Enemies.md`). No Unity step (code only).
- **Run-wide no-repeat + room mirroring (Nov 29):** see §5 Variety. Harness (3,000 runs, 19 Canopy rooms, floors
  6/8/10): 18.4 distinct rooms per run (was 15.3 with floor-only avoidance), 4.8 repeats per run (a run has ~23 rooms,
  so about 4–5 are unavoidable until there are more rooms), 39% of rooms mirrored; 0 unsolvable floors. Symmetric (not
  mirrored): Mantis Grove, Rat Dojo, Stampede Lane, Beetle Bridge. No Unity step; mirrored rooms show "mirrored" in
  their Hierarchy name.
- **Heel Drop (Nov 29):** new Uncommon pogo item (see `Docs/Items.md`); new stat `FinalPogoDamage` (appended).
  **To apply:** *Raccooninja ▸ Build Upgrade Items*.
- **Fixes (Nov 29):** enemies snagged where a jump-through plank butts onto a solid block (sharp box corners on the
  seam): enemy body boxes now get rounded corners at runtime (same outer size). Random spawns keep ~1 tile clear of
  ropes (a Spore Puff sat where a rope comes up through a plank); `enemy_fit.py` flags markers on ropes (Termite
  Descent has one). Walking enemies won't park on a rope top (where a rope comes up through a plank) while tracking
  you below: they stop ~1 tile beside it (`EnemyBase.AvoidRopeTop`, in `WalkToward`; ranged enemies holding distance
  step off too). No Unity step.
- **8 new mock-up rooms (Nov 29):** Sniper Roost, Bat Belfry, Frog Pond, Squirrel Hollow, Glider Gap, Frog Steps,
  Crawler Cave, Treetop Trail (see §5 Mock-up rooms), built around the 4 new enemies with **encounter sets**: every
  one has a floor-1 set A (Rat, Caterpillar, Crow, Termite, Puff; before this only Rat Dojo and Termite Bunker did),
  a floor-2 set with the new enemies, and some a floor-3 set C (squirrels; Crawler Cave's C has a Wasp Nest). Most
  sets have 2 waves. All pass reachability and enemy fit; harness: 0 unsolvable in 10,000 floors with them, repeats per
  run 4.8 → 3.0. **To apply:** *Room Tools ▸ Build Mockup Rooms* (builds only the missing ones: these 8 + the Treasure
  Nook). **Pillbug / Wasp Nest:** the Pillbug has been Trunk-only since Nov 28 (never in Canopy runs); nests are floor 3
  only and, with encounter sets, only in rooms whose set has one (Nest Hollow, Wasp Chimney, now Crawler Cave C).
- **Fix: 1-tile exit hole (Nov 29):** Canopy Hand 03 had overlapping door spots top and bottom (a free door at x 9
  and an old grid slot at x 10, both on), so the closed one's blocker covered 3 of the hole's 4 tiles. The generator
  now trims a closed blocker back to the part outside any open door (`FloorGenerator.TrimOverlappingBlockers`); *Bake &
  Validate* and `hand_rooms.py` warn about overlapping doors. **User:** turn off `Door_Down_0_2_s1` and
  `Door_Up_0_0_s1` in Canopy Hand 03 and bake it.
- **4 new enemies (Nov 29):** **Sniper Crow** (perches, red aim line follows you, locks with a white flash, then a
  fast bolt), **Bat Roost** (sleeping cluster under a ceiling, bursts into 4 erratic swooping bats), **Tongue Frog**
  (red-throat tell, tongue grab reels you in for a bite; hit it to make it let go), **Flying Squirrel** (climbs walls,
  yellow tell, parryable glide-swoop). Floor 2+: crow, roost, frog; floor 3+: squirrel. Art from
  `Tools/Art/Enemies/canopy_more_enemies.py` (built to .aseprite). New `Room.LeaveFight` (an enemy turning into
  others). Details in `Docs/Enemies.md`. **To apply:** *Raccooninja ▸ Build Enemies* (prefabs, art, floor lists), then
  rebuild the Dev Sandbox for their pens.
- **14 new items (Nov 29):** Grappling Tail, Glider Leaf, Wall Cling Claws, Momentum Sandals (+1 air dash), Meteor
  Dive, Bouncy Bones, Acorn Stash, Mirror Shell (replaces Bramble Fan: parried shots fly back for 200%), Counter Stance,
  Duelist's Ribbon, Firefly Jar, Magpie's Eye, Gambler's Dice (passive reroll), Scout's Map; 59 items. New stats appended
  (ExtraAirDashes … FloorRerolls); active items can recharge on a timer (`ActiveItemEffect.cooldownSeconds`). Future
  ideas (Berserker Paint, Glass Claws, Hermit's Shell, Tamer's Whistle, Hornet Lure) in Items.md "Planned". Details in
  `Docs/Items.md`. **To apply:** *Raccooninja ▸ Build Upgrade Items*.
- **No free jumps off enemies (Nov 29):** an enemy only counts as ground while it can't hurt you (staggered,
  immobilized, a dummy: `EnemyBase.HurtsOnContact`). Landing on a dangerous one is contact damage as usual; bounce
  off it with a pogo (down-slash) instead. No Unity step.
- **Placeholder item icons (Nov 29):** every item has a 16×16 pixel icon (`Tools/Art/Items/item_icons.py` →
  `Art/Items/<item id>.png`, one shared palette). *Build Upgrade Items* puts them on the items (`Upgrade.icon`); item
  cards show the icon on a medallion (instead of the initial), dropped pickups and the active-item slot show it too.
  New items: add a drawing to `ICONS` in the script and rerun it. **To apply:** *Raccooninja ▸ Build Upgrade Items*.
- **Firefly shopkeep (Nov 29):** shops have a keeper: a big firefly (`Shopkeep`, art `Tools/Art/Props/shopkeep.py` →
  `Resources/Props/Shopkeep.png` + `Shopkeep_Glow.png`) hovering where the items used to lie. Walk up and press Up:
  its wares open as **item cards with prices** (`CardPicker` got prices: a tag per card, your shinies under the
  heading, a card you can't afford shakes); click or confirm to buy, Leave to close. Each purchase streams your
  shinies into its lantern, which **glows brighter** (sprite + halo + a point Light2D) for the rest of the floor.
  No Unity step (the PNGs import as sprites automatically).
- **Caterpillar spawns latch on (Nov 29):** a caterpillar grabs the nearest surface the moment it spawns, so a marker
  placed against a wall or under a ceiling spawns it clinging there (not falling). The mock-up checkers accept
  caterpillar markers next to any solid tile.
- **Enemy jumps (Nov 29):** the launch now raises the arc until the whole body clears whatever is in the way
  (`NavEdge.ObstacleY/X0/X1`, `EnemyBase.Launch`); Mantis jump 4.5 up / 6 across, Termite 3.2 up (prefabs + AI
  profile table + `enemy_fit.py`). Termites can still be trapped by Mantis Reeds' 4-tall stalks if they drop between
  them. No Unity step.
- **Treasure Nook (Nov 29):** new 1×1 mock-up, **Treasure only** (like the Hot Spring for baths), so every floor's
  treasure room uses it and combat rooms are no longer used up as treasure rooms. The item sits on a raised wood
  platform; doors at floor level and one step up on both sides (more ways to attach). Harness: 0 unsolvable floors in
  10,000, the Nook is the treasure room on 100% of floors. Secret rooms may still use it (they use treasure-type rooms),
  but rarely (it's already on the floor). **To apply:** *Room Tools ▸ Build Mockup Rooms* (builds only the new one and
  adds it to the Canopy floors).
- **Directional parry + 2 items (Nov 29):** the parry only covers the way you face (see §4 Parry). New Uncommons
  **Whirlwind Guard** (all-around parry) and **Bramble Fan** (parry projectiles). New stats `ParryAllAround`,
  `ParryProjectiles` (appended). **To apply:** *Raccooninja ▸ Build Upgrade Items*.
- **Termite Soldier + Spore Puff on floor 1 (Nov 29, for now):** floor files edited, *Build Enemies* table matches.
- **Encounter sets + waves (Nov 29):** rooms spawn one hand-made set (A/B/C) wave by wave (next wave at one enemy
  left); random fill only as a fallback (see §5 Encounter sets). All current markers are set A, so on floor 1 only
  Rat Dojo has a usable set (everything else falls back to random until it gets a floor-1 set). Mock-up markers with
  a 50–60% chance still roll it. No Unity step (code; `RoomMockups.cs` regenerated with set/wave support).
- **Enemy AI v3 (Nov 30):** see §4 "Enemy AI v3": jumps planned against real colliders (fixes the Rat jumping into
  a stump forever), see-first awareness with shouts/noise/wake-up timer, never lost once alerted, sneak attack ×2
  (testing), spot picking per enemy (duelist Rat with feints and punish windows, Termite firing spots, Spider high
  ground, Mantis perches, chargers' lanes), spacing + personality, weighted melee slots, attack rhythm and a ranged
  budget. Jump audit: `Tools/Tests/NavJumps`. No Unity step (code only); try it in the Dev Sandbox with *Show enemy
  paths* on.
- **Slash recoil 7 → 5.5 (Nov 30):** the push back when a side slash connects is a bit gentler (`PlayerCombat.sideRecoil`,
  script default and Player prefab). No Unity step.
- **Stair ramps (Nov 30):** new tiles StairUp / StairDown (see §5 Room mechanics), new "Slope" layer (index 10), art from
  `Tools/Art/Props/room_tiles.py`. **To use:** *Raccooninja ▸ Room Tools ▸ Create Tiles && Palette* (adds them to the
  palette), paint diagonally, Bake. Mock-up letters `/` and `\` (the checker treats them like planks).
- **Exit portal (Nov 30):** once every room on a floor is discovered (the exit too; secrets and corridors don't count),
  the last room discovered opens a portal pair to the exit room (unless it is the exit); a fight room opens it once
  cleared. Stand in it and press Up; works both ways (`FloorPortal`). No Unity step.
- **Item pass (Nov 30):** cut Acorn Cap and Shadow Riposte; Tail Whip no longer bounces off walls/platforms; Fleet Feet
  +20% move speed; Bottle Shard +5% move speed; 8 Uncommons moved to Common for a better spread (24 / 24 / 9, see
  Items.md). **To apply:** *Raccooninja ▸ Build Upgrade Items*.
- **Shaft chance per floor (Nov 30):** `FloorConfig.shaftChance` (was hard-coded 25%), next to `longCorridorChance`
  (hazard tunnels 15%); the rest are tunnels. All floors still 0.25, so nothing changes until it's lowered. Harness
  (real Canopy rooms): 25% → 1.8 shafts/floor, 15% → 1.1, 10% → 0.76, all solvable.
- **Doors after a fight (Nov 30):** a won fight no longer opens the doors at once: they (and lock spikes) shake and puff
  dust for **1 s** with a low rumble, then open, so you don't drop through a floor door the instant the last enemy dies.
  Rooms that raise a reward totem (the floor's reward fight, challenge rooms) let it rise first (0.5 s), so the doors open
  a second after it's up. Reward spots (totems, shopkeep, bath) that sit over an open door (floor hole, under a ceiling
  door, in a side doorway) slide sideways along the floor to the nearest clear spot. No Unity step.
- **Free pogo orbs (Nov 30):** hand-room Inspector button *Add free pogo orb*: an orb object (same behavior and art as
  the tile) you can place anywhere, e.g. the exact middle of an even-width room. Lives under "Props", so baking keeps
  it; `hand_rooms.py` counts it as the orb tile it overlaps.
- **Enemies on ramps (Nov 30):** enemies collide with ramps and follow their slope (`EnemyBase.FollowSlope`); ramps
  count as ground for standing and ledge checks but not as walls or sight blockers, so charges (Beetle, Brute, Termite)
  and the Pillbug roll go up and down them without stopping or bonking. Nav: a ramp whose two ends meet surfaces is a
  walk edge both ways (`NavGraph` ramp edges, built by `NavArea` from Slope colliders). Not modelled: the jump planner
  ignores ramps (a jump that lands on one isn't counted as failed); spots are never picked on a ramp. No Unity step
  (ramps baked earlier get enemy collision at runtime).
- **Boss 1: the Nest Mother (Nov 30):** a big bird (the intro's egg thief) on her own boss floor after floor 3
  (`Floor_Boss1`: the floor is just the `Mock_BossNest` arena, a plain shelved 2×2; `FloorConfig.bossArena`,
  `FloorGenerator.BuildBossArena`). Moves: Feather Spray (blinking low/high feather walls: jump or stay low; phase 2 adds
  an aimed fan), Pounce (red tell, landing shadow, unparryable floor shockwave, beak stuck = opening), Tracking Orbs
  (yellow: parry it back for 3× slash + stagger; red: pogo or jump off it). **Dec 1:** orbs are 3 yellow in both phases
  (red off for now), and parrying one breaks the others. **Dec 1: Dash Slash** (a short, always-identical glint, then a
  parryable slash across the screen; parried = 1.8 s stagger; she passes through your body). Phase 2 at half health. 400 HP, health bar and
  name card (`EnemyNestMother`). Win: a Legendary-only totem (choose 1 of 2; `minRarity` on `ItemTotem`/`LootTable`)
  and a press-Up exit (`FloorExit.SpawnDescent`) → victory. Projectiles gained `parryable`, `reflectScale`, `jumpOff`,
  `delay` and `length`. Baths skip boss floors. Placeholder art `Tools/Art/Enemies/nest_mother.py`; sounds
  `boss_screech`, `boss_slam`. Unity: *Room Tools ▸ Build Mockup Rooms*, then *Raccooninja ▸ Build Boss 1 (Nest
  Mother)*. Not yet: the movement-ability reward (M4), arena structure, real art.
- **Drag-and-drop spawn markers (Dec 1):** in an open hand room, dropping an `Enemy_*` prefab into the Scene view or
  Hierarchy turns it into an `EnemySpawnMarker` for that enemy (feet snapped to the tile line; flyers keep the spot), in
  the set shown by "Show in Scene" (A for all), wave 1 (`Editor/EnemyDropToMarker.cs`).
- **Trunk pass (Dec 2):** three new Trunk enemies (§4, Enemies.md): the **Heartwood Borer** (tunnels, red crack, pops
  out, 2 parryable spear lunges, burrows again), the **Amber Slug** (sap trail, lobbed sap globs that leave puddles;
  sap patches are `GooPatch`) and the **Shellback Snail** (shell blocks slashes from behind and above, the face is the
  weak spot, a parried jab opens the shell). **10 Trunk mock rooms** (§5 table; 8 built around the new enemies; the first
  mock rooms with stair ramps). Trunk enemies now **unlock floor by floor** (§4 table). **Full run:** Canopy 1–3, the
  Nest Mother, Trunk 1–3 (V3, dark amber backdrop, shops on Trunk 2 and 3), then victory; no Trunk boss yet. The old
  greybox Trunk_*/Outcrop_* rooms stay as filler at weight 0.35. Art: placeholder sprites (`trunk_enemies.py`).
  Unity: *Raccooninja ▸ Build Enemies*, then *Room Tools ▸ Build Mockup Rooms*, then *Raccooninja ▸ Wire Full Run
  (Canopy, Boss, Trunk)*.
- **Sprint (Dec 2):** hold Dash after a dash to sprint at 12 (run 8.5); sprint jumps keep the speed while you hold the
  direction, turning skids, wall jumps don't carry it, no contact damage. Dust at your feet, faster run animation (§3).
- **Lock Spikes (Dec 2):** no longer all pop up when a fight starts (they kept popping up under you). Spikes within 2.5
  of an open door (or exit) rise when the room seals and drop when it clears, and wait until you've stepped off them;
  every other Lock Spike is there from the start (`Room.SplitLockSpikes`, `LockedOnly.AlwaysShown`).
- **Unity steps still to run (Nov 30, in order):** Room Tools ▸ Reorganize Room Folders → Raccooninja ▸ Build Enemies →
  Room Tools ▸ Build Mockup Rooms → Build Boss 2 (Termite Queen) → Build Roots Floors. Then playtest: flyers, shots
  through solids, whole-room alerts, the Queen, Harvestman, Roots enemies/rooms. Untested in Unity so far.
- **The Roots (Nov 30, step 1):** 3 Roots enemies (Rat King, Cave Cricket, Giant Earthworm; Enemies.md), a **Roots**
  room biome (blue-violet tint for now), `FloorConfig.isRoots`, *Build Roots Floors* (Floor_7–9_Roots after the Termite
  Queen), and **12 Roots mock-up rooms** (6 with floor exits, Root Cache treasure, Secret Burrow; built around the new
  enemies). No Roots boss yet (the run ends after Roots 3). Not picked yet: Star-nosed Mole, Glowworm Angler.
- **Shots through solids (Nov 30, trying it):** enemy projectiles and the frog's tongue pass through everything but
  the room's outer walls, and alerted ranged enemies fire through cover (Enemies.md ▸ Shared rules). Stops ranged cheese.
- **Flyer AI (Nov 30):** flying enemies pass through planks, path around solids (FlyGrid + A*), pick attack spots
  with a clear line, and get unstuck (Enemies.md ▸ Flyers; test: `Tools/Tests/FlyNav`). Whole-room alerts; sneak attack off.
- **Boss 2: the Termite Queen (Nov 30):** built (§4 boss table, Enemies.md), plus her Termite Worker minion, the
  `Mock_QueenChamber` arena (plain 2×2) and Floor_Boss2 after Floor_6_Trunk (*Build Boss 2 (Termite Queen)*). Box art
  for now. Armoured guards from the brainstorm left out for v1.
- **Trunk rooms + folders (Nov 30):** 10 more Trunk mock-ups (Rot Hollow, Knot Drop, Resin Shaft and Pillbug Bowl
  have floor exits; Treasure Hollow is the Trunk treasure room; outcrops Moss Shelf, Woodpecker Holes, Bracket Steps,
  Squirrel Drey) replace the generated `Trunk_*`/`Outcrop_*` greybox rooms (retired). Rooms now live in
  `Prefabs/Rooms/<Canopy|Trunk|Roots>/Finished` (yours) and `/Mockups` (*Room Tools ▸ Reorganize Room Folders*).
  **Next:** the Roots in steps (tiles + floors, rooms for a full run, 3 placeholder enemies).
- **Gated doors (Nov 30):** a hand room's door can need an ability or a clever pogo (§5 "Ability-gated arenas" ▸
  Gated doors). Only the secret room goes behind one (open doorway, no cracked wall), via the new 1×1 **Secret Nook**.
  Validator, `hand_rooms.py` and the layout tests know about them.
- **Boss 3: Old Brock (Dec 2):** the Roots boss, a duel with the badger sensei (picked over the Rot and the Great Mole).
  Claw Combo (2–3 parryable swipes; parry the last one to stagger him; the last swipe can be a feint that holds the
  windup), Counter Stance (slashing him gets you countered; pogo his head to break it), Dig and Burst (a ripple follows
  you, turns red, uppercut; he lands dazed), and in phase 2 Dirt in the Eyes (thrown clods that blind you for 3 s:
  `PlayerBlinded`, new `ProjectileSettings.blindSeconds`). 500 HP, `EnemyOldBrock`, arena `Mock_BrockDojo` (plain 2×2),
  `Floor_Boss3` after Roots 3, so the run now ends with him. Placeholder pixel art `Tools/Art/Enemies/old_brock.py`
  (`OldBrock.aseprite`); it also draws the **hub sensei** meditating on a cushion (`Art/Hub/OldBrock_Hub_0-3.png`, set
  by *Apply Hub NPC Art* / *Build Hub* / *Build Boss 3*); the hub NPC is now named Old Brock. Unity: *Room Tools ▸
  Build Mockup Rooms* → *Raccooninja ▸ Build Boss 3 (Old Brock)* (also *Wire Full Run* knows Floor_Boss3).
- **Trunk + Roots backgrounds (Dec 2):** placeholder parallax sets like the Canopy's (§7 Layered backgrounds,
  `deep_backgrounds.py`). Unity: *Raccooninja ▸ Build Trunk + Roots Backgrounds*.
- **Feel recorder (Dec 2):** a dev tool for tuning feel with Claude. Press **F9** (or \\, or pad Select) right after
  something feels off: the last 10 s of per-frame player data and 2.5 s of screenshots go to `FeelCaptures/<time>/`;
  `Tools/Feel/analyze.py` turns it into a report and a plot (Tools/README). Tell Claude the folder and what felt wrong.
  Editor and development builds only.
- **New direction (Dec 2, after the Nov 30 playtest):** fixed path of hand-made rooms with 2–3 encounter sets each,
  enemies as skill tests (8–10 per biome), Silksong-sized fights, elites sidelined, difficulty levels (stats only for
  now), abilities as items, healing/traps/hallways/art flagged for rework. Milestone: the Canopy fun for a stranger;
  Trunk/Roots frozen. See "Direction (Dec 2026)" near the top, the playtest review in `Docs/Playtests.md` and the draft
  Canopy roster in `Docs/Enemies.md`.
- **Quick fixes from the Nov 30 playtest (Dec 2026, build-order step 1):** a slash that connects shows an impact
  spark at the contact point (unscaled, plays through hit-stop); the white hitbox flash is overlay-only. Enemy attack
  hitboxes no longer show their greybox rectangle on enemies with art. Play HUD is clean: seed, item list and control
  hints are behind **F2** (editor/dev builds) and in the pause menu; messages have a dark outline; the cursor only shows
  in menus and card picks; the run summary counts dev revives. SFX: `synth.py` removes DC (20 Hz high-pass + mean) and
  fades 4 ms in/out; `Tools/Sfx/check_dc.py` checks it (0 of 51 over 0.02). Pogo orbs are forgiving: they glow while in
  reach, Jump counts for 0.08 s after leaving reach, and a double jump pressed ≤ 0.12 s before reaching an orb becomes
  the bounce (refunded); with no double jump the normal jump buffer already fires on contact. Hazard corridors use
  `FloorConfig.hazardOrbChance` (default 0.5, **0 on Floor 1**: stepping stones; the layout coin flip is kept, so seeds
  don't change). Challenge rooms get orange banners at their doors and a one-time "Challenge: a harder fight for a
  better reward" message on approach. No Unity menu step needed.
- **Run log (Dec 2026, build-order step 2; built, waiting for a played run).** Numbers for tuning the Canopy
  (healing, enemy damage, room times, item picks) without reviewing video. `Dev/RunLog.cs` writes one JSON-lines file
  per run to `RunLogs/` (editor/dev builds; gitignored): floors, rooms entered, fights (encounter set) and clears, hits
  taken (source, masks left, Ki), deaths, dev revives, heals/Focus, parries, kills, card offers/picks/skips, items,
  shinies, and masks + Ki every second. It only listens (events plus one-line calls in RunManager, CardPicker,
  PlayerStats.Apply, Room.BeginFight); enemy shots now carry their shooter's name (`EnemyProjectile.FiredBy`, log only).
  `Tools/RunLog/summary.py` reads one or several logs (Tools/README). **Next:** the user plays one Canopy run, then we
  read the summary together.
- **Canopy roster by job (Dec 2026, build-order step 3; built, needs Unity steps + a test).** Decided with the user: a
  **focus roster of 10** that the Canopy rooms and encounter sets are designed around (table in `Docs/Enemies.md`);
  every other Canopy enemy **stays in the floor pools** (nothing removed). The two missing jobs: **must parry** = the
  **Shellback Snail** (moved in from the Trunk, floor 2+); **anti-pogo** = a new **Burr Hedgehog** (floor 3+;
  `EnemyBurrHedgehog`, art `Tools/Art/Enemies/hedgehog.py`, room letter `o`). **Random elites are off**
  (`Room.RandomElites`; challenge rooms keep theirs; the roll is kept so seeds don't change). Unity: *Raccooninja ▸ Build
  Burr Hedgehog* (only that prefab, plus pools/art/AI profiles), then *Build Dev Sandbox Scene* for its pen.
  **Next:** step 4 (fixed path + slots), and the run-log playtest whenever there's a run to read.
- **Fixed path + slots (Dec 2026, build-order step 4; built, needs a play-through).** Decisions in "Direction (Dec
  2026)" ▸ Floors and rooms ▸ *As built*. Code: `LayoutSettingsV3.PathFights` (fixed flow + finished-first tiers in
  `FloorLayoutGeneratorV3`), `FloorGenerator.MarkFixedPathRooms` / `WarnFallbacks`, Spoils on the last path fight,
  `RoomTemplate2.finished` kept in step with the folder on every Play (`Editor/FinishedRoomSync.cs`, also *Room Tools ▸
  Mark Finished Rooms*). Floor_1–3 have `pathFights` 3/4/5; Trunk/Roots keep the old random flow (0). The generation
  harness has a "Canopy fixed" profile. **In/Out doors** (same day, see *As built*): `DoorMarker.role` → baked into
  `RoomTemplate2.Door.role` → `ExitV3.Role`; the harness gives half its rooms roles and checks every link.
  **Next:** the user builds fight rooms (the console warning lists the slots still
  filled by mock-ups); then step 5/6.
- **Ronin Rat backstep + thrust (Dec 2026):** to make the floor-1 parry teacher a duel, not a trade: it sometimes hops
  back (after you hit it, when you walk into its reach, after its own slash) and comes back with a long parryable
  thrust. Numbers in `Docs/Enemies.md`. `EnemyMelee.backsteps`, on for the Ronin Rat only. No Unity step (prefab
  edited); untested in play.
- **No slashing through walls (Dec 2026):** a slash (and its pogo) only hits a target with a clear line from your body
  to it: walls, floors and solid ramps block; planks and stair ramps (drop-through) don't. Any of 3 points on the target
  counts (nearest you, nearest the slash, its middle), so enemies on ledge corners or half in a wall still get hit.
  `PlayerCombat.BehindSolid`. Item AoEs (Ki Burst etc.) are unchanged. No Unity step; untested in play.
- **Fight lock fix (Dec 2026):** rooms only locked once you jumped or climbed: the "fully inside" check wanted the
  body's center 2 tiles above the room's bottom edge, but standing on the floor it's 1.75. Bottom margin is now 1.25
  (`Room.FloorMargin`); sides and top stay 2. Doors now shut about a step past the doorway.
- **Falling between floors (Dec 2026):** no more teleport. V3 floors hang a 30-tile entry chute (`LayoutV3.Entry`,
  `FloorLayoutGeneratorV3.EntryChuteLength`) over the start room's ceiling door; you drop through the exit hole, a
  0.3 s blink hides the swap, and you arrive at the top of the new chute still falling (`PlayerController.TeleportFalling`).
  Start Clearing got a ceiling door (its middle perch catches you above the floor hole). Start rooms without a ceiling
  door (Trunk/Roots for now) and boss floors keep the old spawn.
- **Shop Nook (Dec 2026):** the shop is its own 1×1 room (`Mock_ShopNook`, Shop-only), so it no longer uses up a fight
  room. Lantern-lit: a new **Lantern** decor tile (`Room_Lantern`, paint it on Decor; `*` in the mock-up layouts) from
  `Tools/Art/Props/room_tiles.py`.
- **Unity step for both + Start Clearing:** delete `Rooms/Canopy/Mockups/Mock_StartClearing.prefab`, then *Room Tools ▸
  Build Mockup Rooms* (builds it with the ceiling door, plus the new Shop Nook).
- **Waves + spawn warning (Dec 2026):** the next wave comes once the current one is all dead (was: down to one
  enemy), for set waves and the fallback fill. Enemies take 1.2 s to appear (`Room.SpawnTelegraph`, was 0.6), so the
  leaf/bark swirl gives you time to read where they'll be. No Unity step; untested in play.
- **Start room + no hallway traps (Dec 2026):** the Canopy start is its own 1×1 room, **Start Clearing**
  (`Mock_StartClearing`, Start-only, no enemies; doors left, right and a floor hole). A start-only room always wins the
  start slot, so no fight room is spent as the start (Trunk/Roots have none yet and keep the old pick). Hallways have
  no traps: thorn corridors (`CorridorKind.Hazard`) are no longer generated, and `longCorridorChance` /
  `hazardOrbChance` are gone from `FloorConfig`. **Unity step:** *Room Tools ▸ Build Mockup Rooms*.
  - Older: playtest these and the boss, then the plan below (balance pass next; "Canopy-only prototype?" still open).
- **Three new job enemies (Dec 2026; built, needs Unity steps + a test).** Brainstormed with the user and built:
  **Vine Viper** (floor 1+, spacing / anti-air: hangs from a ceiling, strikes, stays stretched after a whiff),
  **Dustwing Moth** (floor 2+, must pogo: only down-slashes hurt it; pairs with the Burr Hedgehog), **Cicada Shrieker**
  (floor 3+, anti-stalling support: charged shriek ring; later the same day: 35 HP and hits don't stop it). Details in
  `Docs/Enemies.md`; art `Tools/Art/Enemies/canopy_jobs.py`; mock-up letters `l` / `d` / `a`. They're in the floor
  pools but **not in the focus roster**: the user decides whether they replace anyone (Spore Puff is the weakest job).
  No room or encounter set uses them yet. **Unity:** *Raccooninja ▸ Build Canopy Job Enemies*, then *Build Dev Sandbox
  Scene* for their pens.
- **Room Pool switch (Dec 2026):** asked for by the user, to empty the pool and bring rooms back one at a time.
  *Raccooninja ▸ Room Tools ▸ Room Pool* (`Editor/RoomPoolWindow.cs`) flips each room's existing *Shelved* flag and
  updates the floors at once; `FloorGenerator.InPool` now also skips shelved rooms at generation time, so shelving in
  prefab mode works without a re-bake. Rebuilding a mock-up resets its flag to `rooms2.py`'s `SHELVED`.
- **Live blocks (Dec 2026; built, needs Unity steps + a test).** Brainstormed from Silksong/Hollow Knight; the user picked
  four, now paintable tiles: **Crumbling Bark** (stand on it: shakes 0.5 s, falls away, grows back 3 s later),
  **Flip-Leaf** (half-height leaf; a slash or pogo flips it edge-on for 2 s, then it shakes and flips back; a side slash
  while standing on it doesn't), **Sap Conveyor** left/right (solid sap floor, carries you and walking enemies at 3.5),
  **Thorn Bud** (hurts to touch, always pogoable, withers after 3 pogos, regrows after 4 s; Jump doesn't bounce off it).
  Code: `Dungeon/HandRooms/{LiveBlock,CrumbleBlock,FlipLeaf,Conveyor,ThornBud}.cs`, `ISlashable` (slashes reach level
  objects), bake in `RoomTools.BakeLiveBlocks`; art `Tools/Art/Props/block_tiles.py`. The changing blocks get their own
  art copy at bake and clear their painted tiles at runtime. **Unity:** *Room Tools ▸ Create Tiles & Palette* (adds the
  5 tiles to the palette), paint, *Bake & Validate*. Other ideas from the list, kept for later: seed-pod switch + vine
  gate, bell knot, weighted branch, swing ring, spring bark, spitting flower, spore vent, hollow knot.
- **Tile palettes by category (Dec 2026):** *Create Tiles & Palette* also builds "Rooms 1 - Solid", "2 - Platforms",
  "3 - Hazards", "4 - Movement", "5 - Decor" (pick one from the Tile Palette window's palette dropdown); the full
  "Raccooninja Rooms" palette stays. Categories: `RoomTools.PaletteCategories`.
- **Acorn Weevil (Dec 2026; built, needs Unity steps + a test):** asked for by the user, a slow turret that shoots
  from any direction: crawls any surface like the Caterpillar (`EnemyAcornWeevil : EnemyCrawler`), stops and spits an
  aimed seed every 2.2 s. Floor 2+, in the pools; art in `canopy_jobs.py`. Built by *Build Canopy Job Enemies*.
- **Enemy review (Dec 2026, interview; built):** the user went through how every enemy tracks and fights
  you. Anti-air moves for the level-only walkers (Termite mortar lob, Beetle horn toss, Frog tongue at any angle),
  Weevil/Caterpillar/Snail move toward you, Crow swoops after bombing, Sniper locks slower; shots through solids kept
  but flagged; focus roster is guidance now (Puff out; Viper, Moth, Cicada in). Full list: `Docs/Enemies.md` ▸ Enemy
  review. **Built:** Termite mortar, Crow dive; then (plan step 4) Beetle horn toss, Frog any-angle lash, Caterpillar /
  Weevil / Snail creep toward you, Sniper slower lock. All untested in play.
- **Toad Shaman (Dec 2026; built, needs Unity steps + a test):** from the comparison with other games (no enemy helped
  the others): a floor 2+ support that bark-shields the ally nearest you (blocks one hit; kill the toad first). Built by
  *Build Canopy Job Enemies*; art in `canopy_jobs.py`. Other gaps found (kept for later): distinct warning sounds per
  attack, death effects, a second route for single-answer enemies (Mantis, Snail, Moth), harder variants for difficulty
  levels, a fake-platform ambusher, enemies that push you into hazards.
- **Duelists (Dec 2026; built, needs Unity steps + a test):** five Silksong-minded enemies, each a fight on its own:
  Shrike Duelist (Canopy 3), Woodpecker Sentinel (Canopy 2; its drill smashes the new live blocks), Assassin Bug
  (Canopy 3, Trunk 2), Stag Gladiator (Trunk 2; throws you toward thorns), Mole Cricket Drummer (Roots 2; attacks on a
  drum beat). Details: `Docs/Enemies.md` ▸ Duelists. **Unity:** *Raccooninja ▸ Build Duelist Enemies*, then *Build Dev
  Sandbox Scene*. Shared helper: `EnemyBase.NewAttackHitbox`.
- **Half-size rooms (Dec 2026):** *New V2 Room* has "½ Narrow pocket (12×16)" and "½ Low pocket (24×8)" presets (free-size,
  so V3 floors only); custom rooms can now be 8 tiles high (a side door is 3.5).
- **Base-kit wall jump (Dec 2026, the user is trying it):** one wall jump per airtime without an item
  (`PlayerController.baseWallJumps` = 1, Inspector; 0 = the old item-only behaviour). Resets on landing or grabbing a rope;
  it refreshes your air jump like the item's. Wall Runner's Wraps / Wall Cling Claws make it unlimited (plus slide,
  dash refresh, cling). **Not updated yet:** the room checkers' reach (`Tools/Rooms/reach.py`) still assumes no wall jump,
  so gated doors ("needs a movement item") may now be reachable with one wall jump; and the Wraps are worth less.
- **Plan to the stranger playtest (Dec 2026, interview; this is the current plan):**
  1. ✅ **Commit** the uncommitted batch (compile check first), as a checkpoint.
  2. **Recorded test run** of everything marked untested (live blocks, duelists, Toad, Weevil, job enemies, Ronin
     backstep, no slashing through walls, fight lock, floor fall, waves, wall jump); fix what breaks.
  3. ✅ **Auto-heal** (Direction ▸ Healing ▸ *Decided Dec 2026*): halved Ki gain and Ki items, Focus heal removed, Ki Burst
     and Counter Stance out of the pool. Update `Docs/Items.md`.
  4. ✅ **Rest of the enemy review:** Beetle horn toss, Frog tongue at any angle, Weevil/Caterpillar/Snail move toward
     you, Sniper Crow slower lock.
  5. **Rooms (step 5), alongside, done by the user:** build finished rooms and test what each one uses, until no
     mock-up fills a Canopy fight slot. New enemies and blocks can still come in (no content freeze).
  6. **Readability pass (step 7):** Ronin Rat recolour, thicker planks/ropes, boss tints only on tells.
  7. **A standalone build** to send, then the **stranger playtest (step 8)**. Ready = no mock-ups in fight slots +
     readability done + a build.
  8. After the playtest: difficulty levels (step 6).
  - **Still deciding:** the base wall jump (decide after the test run; if kept, teach `reach.py` one wall jump and
    re-check the gated doors).

**Plan to the v1 Canopy prototype (proposed Nov 28, late; waiting for the user's review).**
Goal: **a complete, shareable Canopy run**: 3 floors → Boss 1 → a "Canopy cleared" end screen, good enough for the
~5-person playtest. Trunk work waits (pillar 5).

1. **Commit + playtest pass on the new content (first).** Commit the big uncommitted batch. Then play several runs
   and fill the Testing notes in `Docs/Enemies.md`: new enemies (Brute, Spider, Mantis, Pillbug, Nest), all 20
   rooms (Play This Room for each), floor exits. Fix what breaks before adding anything.
2. **Enemy progression across the Canopy (decide, then build).** Today every Canopy floor can roll every enemy,
   and room enemy types can pull in Trunk enemies. Proposal: introduce enemies over the 3 floors, and rooms only
   use the types the current floor allows (a room whose types are all locked falls back to the floor's pool):
   - **Floor 1:** Ronin Rat, Caterpillar, Crow, Pillbug (learn melee, pogo, dodging).
   - **Floor 2:** + Weaver Spider, Leaf Mantis, Spore Puff.
   - **Floor 3:** + Quill Brute, Wasp Nest, Termite, Beetle; elites more likely.
3. **Balance pass (Phase 2, item 3, waiting until now).** Hits-to-kill breakpoints for every enemy (e.g. Ronin Rat
   40 → 36), damage per floor, item rates over a 3-floor run (about how many items by the boss?), and single-copy
   values for effect items (they were tuned assuming stacking).
4. **Boss 1 (Phase 3).** Pick the boss (Great Horned Owl or the egg-thief bird). Build a **boss floor on V3**
   (a short path into a hand-made arena; boss floors still fall back to V1 today), the boss (3–4 attacks, telegraphs,
   a parryable combo + an unparryable move, 2 phases), a health bar and a **Legendary reward**, then the run end
   screen ("Canopy cleared": time, items, kills, seed).
5. **Readability and onboarding.** Floor 1's first rooms teach the basics (jump, pogo, parry) instead of the
   on-screen control text; exit cues (the floor hole clearly marked); enemy-specific sounds for the new enemies
   (web, quills, wasp buzz, mantis guard clang; they reuse old sounds now).
6. **Canopy polish (Phase 4).** Parallax background layers, decor variety in rooms, replacing the most-seen
   placeholder art (raccoon is done; the new enemies are rough), lit sprites if time allows.
7. **Playtest with ~5 people.** A short feedback form (fun moments, confusing moments, deaths, items picked, run
   time); fix the top issues.
8. **Cleanup (any time, small):** remove the dead V1 room code in `GreyboxSetup`, maybe rename it, keep the room
   checker in `Tools/` so new layouts are checked before building.

**Decided Nov 28:** (a) **enemies unlock floor by floor** (built; the user moved **Weaver Spiders to floor 3**, the
hardest so far, and Bark Beetle moved up to floor 2 to keep the floors even): floor 1 Rat, Caterpillar, Crow, Pillbug;
floor 2 + Mantis, Puff, Beetle; floor 3 + Spider, Brute, Nest, Termite.
**Isaac-style items (decided and built Nov 28, see §6):** one of each item per run (leaves the pool once taken, for
now; "once shown" later), treasure rooms hold one item, choices elsewhere, stronger stat items, 3 new Commons, Lucky
Bottle Cap and Ringtail Talisman cut for Thousand Claws and Moon Mirror. **To apply in Unity:** *Raccooninja ▸ Build
Upgrade Items*.
**Still open:** (b) Boss 1: Owl or egg-thief bird? (c) Is the prototype run **Canopy only** (3 floors + boss), with
the Trunk hidden until later? (d) ~~Lucky Bottle Cap / Ringtail~~ (cut).

**Open decisions (older):** run length beyond the prototype (currently 2 levels × 3 floors).

**Next / queued:** see the prototype plan above. *(Done Nov 28: hand-made room tools, Generation v3, 20 mock-up rooms,
the next 10 items, the loot table, cards and totems.)*

**On hold (wait for the user's go-ahead):**
- Hits-to-kill balance pass (Phase 2, item 3).
- Item proposals: Rebound, Lingering Smoke, Swift Shadow, Hang Time, Ki Blade, Ki Burst, Smoke Screen, Opportunist.
- Parked builds: Shuriken, Trash Goblin.

**Known gaps / ideas offered but not done:**
- Boss floors still use V1 generation; no bosses exist yet.
- Trunk has no pixel-art skin yet (flat colors); layered parallax backgrounds exist for the Canopy only (§7).
- The flash shader is unlit (enemies ignore 2D light tint).
- Enemies can land on the player and recover; a "pick a landing spot away from the player" option was offered.
- Animations are generated placeholders: the raccoon has the full set. Enemies have telegraph poses (Rat windup/attack,
  Beetle windup/charge, Crow drop, Termite charge); Crawler and Spore Puff are idle only (the Puff swells by scale).
- **Raccoon art (Dec 1 2026):** new `sprint` tag (ninja run: leaning, arms swept back, scarf streaming) and the `parry` pose
  now faces the screen behind a round wooden shield (try-out; `parry_success` still turns sideways for the riposte).
- **Duel rooms (Dec 2026):** 15 new 1×1 mock-ups, 5 per area, each built around 1–2 job enemies with sets of 1–3
  (set A = the area's first floor, B/C harder). Canopy: Duel Branch (rats / Shrike / 2 Assassin Bugs), Viper Eaves,
  Moth Glade (moth vs hedgehog), Woodpecker Well, Shield Court (Toad Shaman shielding a beetle or brute). Trunk:
  Gladiator Pit (Stag + thorns), Assassin Gallery, Resin Ring (exit), Borer Heart, Knot Arena. Roots: Drum Hollow (Mole
  Cricket), Cricket Pit (exit), Worm Ridge, King's Cellar, Root Snare (exit). Mock-up digits `1`–`7` = the Dec 2026
  enemies (Tools/README).
