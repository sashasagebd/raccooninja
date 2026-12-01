# Tools (placeholder content generators)

Unity ignores this folder. These scripts made the placeholder art and sounds; tweak and re-run them, or replace their
output with hand-made assets (same file names) whenever you like.

Aseprite: `~/src/aseprite/build/bin/aseprite` (built from source). Run every script from a scratch folder, since they
write intermediate PNGs into the current directory.

## Sound effects: `Sfx/synth.py`
`python3 Tools/Sfx/synth.py Assets/_Project/Resources/Sfx` writes every effect as a WAV. Each entry in the `S` table is
one sound: a mix of voices (square/triangle/saw/sine/noise), with pitch slides and envelopes, plus a loudness factor.
The game plays them by file name (`Sfx.Play("slash")`), so a better `slash.wav` dropped in replaces the placeholder.
`write()` removes DC (narrow squares sit off-centre) and fades 4 ms in/out. `python3 Tools/Sfx/check_dc.py [folder]`
fails if any WAV has |DC| > 0.02 (clicks, lost headroom).

## Raccoon: `Art/Raccoon/`
- `base.py`: the original parts (head, body, scarf, legs, tail) and the idle.
- `anim.py`: poses every animation from those parts. Each `ANIMS` entry is (tag, frames with durations, loops?).
  Run `python3 anim.py`, which writes the layer PNGs, `manifest.json` and `anim_preview.png`. `python3 zoom.py run,attack`
  renders a big preview of chosen tags. `sprint` (ninja run) and the front-facing shield `parry` were added Dec 2026.
- `make_anim.lua` builds the .aseprite file:
  `aseprite -b --script-param dir=$PWD --script-param out=<project>/Assets/_Project/Art/Characters/Raccoon.aseprite --script make_anim.lua`

## Enemies: `Art/Enemies/`
- `enemies.py`: the idle sprites for all six enemies (`python3 enemies.py`).
- `enemy_anims.py`: extra poses (Ronin Rat windup/attack, Bark Beetle windup/charge, Crow Bomber drop) plus
  `anim_meta.json` for building them. `termite_charge.py` makes the Termite's charge.
- `big_enemies.py`: the Quill Brute (48×48) and Weaver Spider (48×32), drawn with shapes, with all their tags
  (brute: idle, windup, charge, bristle; spider: idle, windup, leap, shoot, stunned). It writes `big_meta.json`
  (w, h, frames, dur, tags, pal per enemy) and `big_preview.png`, then build each one with `make_enemy_tags.lua`.
- `duel_swarm_enemies.py`: the Leaf Mantis (idle, guard, windup, slash, stunned), Pillbug Roller (idle, curl, roll,
  dizzy), Wasp Nest (idle, buzz) and Wasp (idle, dart), all 32×32. Same flow: `ds_meta.json`, `ds_preview.png`.
  `make_enemy_tags.lua` plays every tag once except idle, charge and roll, which loop.
- `canopy_more_enemies.py` (Nov 29): Sniper Crow (idle, aim), Bat Roost (idle, wake), Bat (idle, swoop), Tongue Frog
  (idle, windup, lash, hop), Flying Squirrel (idle, run, climb, cling, windup, glide). Same flow: `cm_meta.json`,
  `cm_preview.png`. Aseprite is at `~/src/aseprite/build/bin/aseprite`.
- `nest_mother.py` (Nov 30): Boss 1, the Nest Mother (64×56: idle, crouch, air, spray, screech, stuck, dash). Same flow:
  `nm_meta.json`, `nm_preview.png`.
- `trunk_enemies.py` (Dec 2): the Trunk's Heartwood Borer (32×24: idle, windup, lunge, emerge, burrow, stunned), Amber
  Slug (40×28: idle, rear, spit) and Shellback Snail (36×28: idle, tuck, windup, jab, stunned). Same flow: `tr_meta.json`,
  `tr_preview.png`.
- `canopy_jobs.py` (Dec 2026): Dustwing Moth (28×22: idle, tell, dust, windup, swoop, stunned), Vine Viper (20×20:
  idle, tell, strike, stunned; strike/stunned are the head only, the game draws the neck) and Cicada Shrieker (24×20:
  idle, charge, shriek, stunned) and Acorn Weevil (24×16: idle, aim, shoot, stunned). Same flow: `cj_meta.json`,
  `cj_preview.png`.
- `Props/block_tiles.py` (Dec 2026, Pillow): live block tiles from the existing ones: Room_CrumbleBark, Room_FlipLeaf
  (16×8), Room_ConveyorLeft/Right, Room_ThornBud. `python3 block_tiles.py <project>/Assets/_Project/Art/Canopy/Tiles`.
- `duelists.py` (Dec 2026): Shrike Duelist, Woodpecker Sentinel, Assassin Bug, Stag Gladiator, Mole Cricket (sizes and
  tags at the top of the script). Same flow: `du_meta.json`, `du_preview.png`.
- `hedgehog.py` (Dec 2026): the Burr Hedgehog (28×30: idle, tell, bristle, flat, windup, butt, stunned). Same flow:
  `hh_meta.json`, `hh_preview.png`.
- `roots_enemies.py` (Nov 30, placeholder): Cave Cricket (28×20: idle, crouch, leap, dazed) and the Giant Earthworm's head
  (18×16: idle, breach; the game draws its segments). Same flow: `ro_meta.json`, `ro_preview.png`. The Rat King reuses
  the Ronin Rat art.
- `queen_harvestman.py` (Nov 30, placeholder): the Termite Queen (72×56: idle, screech, brood, spit, pulse, rest), her
  Termite Worker (16×12: idle, walk) and the Harvestman (40×24: idle, walk). Same flow: `qh_meta.json`, `qh_preview.png`.
  Aseprite CLI on this machine: `~/src/aseprite/build/bin/aseprite`.
- `old_brock.py` (Dec 2): Boss 3, Old Brock the badger sensei (56×48: idle, walk, windup, swipe, guard, counter, dig,
  uppercut, dazed, fling, sit). Same flow: `ob_meta.json`, `ob_preview.png`. Pass the hub folder
  (`python3 old_brock.py <project>/Assets/_Project/Art/Hub`) to also write the hub NPC's meditating frames
  `OldBrock_Hub_0-3.png` (*Raccooninja ▸ Apply Hub NPC Art* puts them on the NPC).
- `make_enemy_tags.lua` builds one enemy file from its PNGs. Parameters are dir, name, out, w, h, frames, dur (comma
  list), pal (comma list of hex colors) and tags (`idle:1-2,windup:3-3`).

Code plays enemy tags by name (`EnemyBase.PlayAnim`), so a missing tag just keeps the idle.

## Props: `Art/Props/totem.py`
`python3 Tools/Art/Props/totem.py Assets/_Project/Art/Resources/Props` writes the item totem, `ItemTotem.png` and
`ItemTotem_Spent.png` (dark eyes). It's loaded at runtime from Resources, so no prefab is needed.

**Ramp tiles: `Art/Props/ramp_tiles.py` (Dec 2026).** `python3 Tools/Art/Props/ramp_tiles.py Assets/_Project/Art/Canopy/Tiles`
writes the solid ramp tiles (`Room_LeafRampUp/Down`, `Room_BarkRampUp/Down`), cut from `Canopy_LeafWall` /
`Canopy_BarkPillar` along the diagonal with a 2-pixel rim, so they tile with the walls. Needs Pillow.

## Backgrounds: `Art/Backgrounds/canopy_background.py`
Generates the Canopy's six parallax layers (seamless tiles) straight into `Assets/_Project/Art/Canopy/Backgrounds/`,
plus `bg_preview.png` (delete it from Assets, or pass an output folder: `python3 canopy_background.py <out> <preview_dir>`).
No dependencies (pure Python). Then in Unity: *Raccooninja ▸ Build Canopy Background*.

**Trunk + Roots: `Art/Backgrounds/deep_backgrounds.py`** (Dec 2, placeholders): the same six layers for the Trunk (amber
hollow, wood wall, galleries, dust motes, glowing bracket fungus) and the Roots (indigo dark, root curtains, buried junk,
glowing spores and caps), reusing the Canopy script's drawing helpers. Writes straight into
`Assets/_Project/Art/Trunk/Backgrounds/` and `Art/Roots/Backgrounds/`; `python3 deep_backgrounds.py <preview_dir>` puts
`trunk_preview.png` / `roots_preview.png` there. Then in Unity: *Raccooninja ▸ Build Trunk + Roots Backgrounds*.

## Item icons: `Art/Items/item_icons.py`
Placeholder 16×16 icons, one per item (named by the item's id in `GreyboxSetup.CreateUpgrades()`), drawn as 12×12
grids in one palette. `python3 Tools/Art/Items/item_icons.py Assets/_Project/Art/Items [sheet.png]` writes them (and an
optional contact sheet); then *Raccooninja ▸ Build Upgrade Items* attaches them. Props (bath, totem, firefly
shopkeep) work the same way in `Art/Props/`.

## Feel captures: `Feel/analyze.py` (Dec 2)
In play mode (editor or development build) the game always keeps the last 10 s of per-frame player data and the last
2.5 s of small screenshots (`Scripts/Dev/FeelRecorder.cs`, adds itself, no setup). Press **F9** (or **\\**, or the pad's
Select/View button) right after something feels off; it saves `FeelCaptures/<date_time>/` in the project folder
(gitignored): `data.csv` (one row per frame: position, velocity, move state, inputs held/pressed, attack/parry/focus,
Ki, health, i-frames, hit-stop, camera shake, nearest enemy, events), `frames/` + `sheet.png` (screenshots, every 3rd one
on the sheet), `settings.json` (the controller's and combat's tuning values) and `summary.txt`.
`python3 Tools/Feel/analyze.py [capture folder]` (newest by default) prints frame spikes, hit-stops, every jump / walk-off
/ pogo (airtime, rise, how long Jump was held, coyote and buffered jumps), dashes, run start/stop times, input latency
and presses that did nothing, and the events, and writes `report.txt` + `plot.png` (how to read it: top of the script).

## Run logs: `RunLog/summary.py` (Dec 2026)
Every run in the editor or a development build writes `RunLogs/<date_time>_<seed>.jsonl` (project folder, gitignored;
`persistentDataPath/RunLogs` in builds) via `Scripts/Dev/RunLog.cs`, no setup. One JSON object per line: floors, rooms
entered, fights (encounter set) and clears, every hit taken (source, masks left, Ki), deaths, dev revives, heals and
Focus, parries, kills, card offers / picks / skips / rerolls, items gained, shinies, and masks + Ki once a second.
`python3 Tools/RunLog/summary.py [logs or folders]` (newest log by default; `--last N` for the N newest) prints per
floor and per room: time, damage and who dealt it, deaths, fight times, then healing (time hurt with Ki for a Focus),
kills and items. Several logs at once give totals (stranger playtests). `RunLog/fixture.jsonl` is a fake log to test it.

## Flyer pathing test: `Tests/FlyNav/`
`cd Tools/Tests/FlyNav && DOTNET_ROLL_FORWARD=Major dotnet run -c Release`. Builds the flyer grid (`AI/FlyGrid.cs`) of every
mock-up room from `Tools/Rooms/rooms*.json` for a crow-sized body and checks open air isn't split up, A* agrees with the
cost field, and every path leg is clear. Run `rooms.py` / `rooms2.py` first if layouts changed.

## Generation tests: `Tests/LayoutV3/`
Stress test for the V3 (corridor) generator, run outside Unity:
`cd Tools/Tests/LayoutV3 && DOTNET_ROLL_FORWARD=Major dotnet run -c Release`. It builds 10,000 floors per profile and checks
for overlaps, corridors meeting their exits, a main path that never goes up, two-way branches and required rooms.
It also writes `map0-2.txt`; `python3 draw.py` turns them into PNG pictures of example floors. The **Canopy fixed**
profile (Dec 2026) checks the fixed path: start → 3–5 fights → exit, treasure + challenge, no traversal or branch fights,
no fight in a room without a usable set, In/Out doors respected on every link (half its rooms get roles, flipping
allowed), and reports how many slots used finished rooms vs mock-ups.

**Reproduce one in-game floor:** `REPRO=<run seed>,<floor index from 0>,<rooms file> dotnet run -c Release` rebuilds
the exact layout a run made (same seed math as `RunManager`; the rooms file must list the FloorConfig's rooms in its
order, with weight, allowed-types mask and idea on each `T` line: `T <name> <w> <h> <weight> <mask> <idea>`). It
prints every room and corridor and writes `repro.txt` for drawing. Used Nov 28 to find a stuck spot from a screenshot.

**Real-room mode:** `ROOMS=<file> DOTNET_ROLL_FORWARD=Major dotnet run -c Release` runs 10,000 Canopy floors with the
project's own rooms instead of synthetic ones, and reports unsolvable floors, how often each room appears and which
rooms end floors. The file lists each room as `T <name> <width> <height>` followed by one `E <side> <start> <length>
<reachable> <needs>` line per door (side: 1 up, 2 down, 4 left, 8 right; start = the door's lowest tile for side doors, its
leftmost tile for top/bottom doors; needs = a gated door's `MoveNeed` flags, 0 = none).

**Export the real rooms:** `python3 Tools/Tests/LayoutV3/export_rooms.py Floor_1 > <scratch>/canopy.txt` (from the repo
root) writes that file from the floor asset's room list and the prefabs (size, weight, types, doors). Rooms that are
symmetric get an `M 0` line (not mirrored); every other room is also used flipped, as in the game (`MIRROR=0` turns
that off).

**Fixed-path runs (Dec 2026):** export each Canopy floor (`Floor_1`, `Floor_2`, `Floor_3`), then
`PATHRUNS=<f1>,<f2>,<f3> dotnet run -c Release` plays 3,000 runs the way the game builds them now (3/4/5 fights,
`PATHFIGHTS=` to change; finished rooms first; only rooms whose encounter sets can spawn on that floor fight; In/Out
doors). It prints how often each room is used per run, per floor and in which role (`*` = finished). The export
carries `F 1` (finished), `X 0` (can't fight on this floor) and each door's role as a 7th `E` field; rooms the floor
list points at that no longer exist are skipped.

**Whole runs:** `RUNS=<file> dotnet run -c Release` plays 3,000 runs (floors of 6/8/10 rooms; `ROOMCOUNTS=6,8,10` to
change, e.g. for a longer Canopy) and reports distinct rooms per run, repeats per run, the share of mirrored rooms and
how often each room shows up. `HISTORY=0` turns off the run-wide repeat avoidance for comparison. REPRO also replays
the earlier floors of the run first (they affect which rooms a floor avoids); it uses `ROOMCOUNTS` too.

## Enemy jump audit: `Tests/NavJumps/`
Builds every room's enemy nav graph the way the game does (colliders baked like *Bake Room*: solids, half-height leaf
platforms, one-way planks, mushrooms; doors sealed) and plans every jump each walking enemy may use with the game's own
planner (`AI/NavJump.cs`, `NavGraph.PlanFor`), then re-flies each planned arc with a separate box sim from slightly off
takeoff spots. Run after changing room layouts or enemy sizes/jump profiles:
`cd Tools/Tests/NavJumps && python3 export.py > rooms.txt && DOTNET_ROLL_FORWARD=Major dotnet run -c Release`
(add `-- <room> -v` to list a room's left-out jumps and surfaces, `-why` for what each arc hits).
- **bad** = a planned jump that wouldn't land: must be 0. **left out** = no clean arc for that body (a platform overhead, a
  post too tall): the enemy routes around it, which is fine unless it strands an enemy (check the room in Unity).
- `-- -down`: lists surfaces an enemy (the Ronin Rat) has no way down from (walk-off drops, plank drop-throughs,
  jumps): must be 0.
- Enemy body sizes and jump profiles are a table at the top of `Program.cs` (copy them from the prefabs when they change).

## Mock-up rooms: `Rooms/`
Enemy markers: `r.spawn(letter, x, y, chance=1.0, set='A', wave=1)` (encounter sets, see GameDesign §5);
The Dec 2026 enemies use digits (the letters ran out): `1` Shrike Duelist, `2` Woodpecker Sentinel, `3` Assassin Bug,
`4` Stag Gladiator, `5` Mole Cricket Drummer, `6` Toad Shaman, `7` Acorn Weevil. **Duel rooms (Dec 2026):** 15 1×1 rooms
(5 per area, end of `rooms2.py`), each with 2–3 enemy sets of 1–3 enemies.
`enemy_fit.py` prints each room's sets and the first floor each can appear on, and flags later-wave markers by a door.
The 25 mock-up room layouts (`rooms.py` = the first 4, `rooms2.py` = the other 21; 5 were deleted Nov 28) and an approximate reachability
checker (`reach.py`: run, jump 4 onto solid / 3 onto planks, gaps up to 6, drops, ropes, updrafts, mushrooms ≈4.5,
pogo orbs). Run from a scratch folder:
- `python3 <project>/Tools/Rooms/rooms.py` writes `rooms.json` (+ preview PNGs of the first 5);
- `python3 <project>/Tools/Rooms/rooms2.py` checks them all (doors reachable from the spawn and back, safe drop-ins,
  floor exits, markers on surfaces), prints enemy coverage and writes `rooms2.json`;
- Run from `Tools/Rooms/`: `rooms.py` first (writes `rooms.json`, and preview PNGs you can delete), then `rooms2.py`. The
  checker also flags **standing spots you can't reach** (enemies can be spawned on any surface, so a fight could
  need a double jump).
- **Shelved** rooms (`SHELVED` in `rooms2.py`) are still built and checked but marked *Shelved*, so they're left off
  every floor.
- `enemy_fit.py` checks each mock-up room's enemy types and markers against what those enemies need (surface
  width, headroom, charge lanes, stalks a walker can't cross, Wasp Nest in slashing reach). `--map` prints layouts.
- `hand_rooms.py` (from `Tools/Rooms/`) runs the same check on your **hand-painted** rooms, read straight from the
  prefabs (`--map` prints the grid): it reports surfaces you can't reach without a double jump. **Gated doors**
  (*with items* ticked on a door in the HandRoom inspector) must *not* be reachable with the base moves ("gate too easy"), you
  must be able to drop back down from them, and surfaces only reachable from them don't count as unreachable.
  Mock-ups can't have gated doors yet (`gen_cs.py` stops with an error): paint those rooms by hand.
- `python3 <project>/Tools/Rooms/gen_cs.py` writes the layouts into `Assets/_Project/Scripts/Editor/RoomMockups.cs`.
- **Room folders (Dec 2026):** `Rooms/<area>/Finished/Side` (side rooms, only tidier) and `Finished/Unused` (shelved, off
  every floor; checked too, listed last by `hand_rooms.py`). The folder sets *Shelved* for finished rooms on Play; the Room
  Pool window moves finished rooms into / out of Unused. Graduate a mock-up by moving it to Finished in Unity: the
  builder skips any mock-up whose name exists under Finished. *Room Tools ▸ Sort Room Folders* makes the folders, moves
  shelved finished rooms to Unused and side-only rooms to Side, and offers to delete mock-ups that are also finished.
Then in Unity: *Room Tools ▸ Build Mockup Rooms* (missing ones) or *Rebuild All Mockup Rooms*.

## Compile check: `compile_check.sh`
`Tools/compile_check.sh` compiles `Assets/_Project/Scripts` offline with Unity's bundled Roslyn and prints `OK` or the
errors. It needs `Tools/compile_refs.txt` (machine-specific `-r:` list of Unity's reference assemblies, gitignored).

