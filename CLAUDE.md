# Raccooninja

Unity 6 (6000.6.10f1) 2D pixel-art roguelike: a ninja raccoon descends a giant tree. **Current goal (Dec 2026): make
the Canopy (3 floors + Nest Mother) fun for a stranger**; Trunk/Roots frozen. Solo dev with limited art time: keep
scope and art solo-friendly.

## Start here
- **Direction (Dec 2026):** `Docs/GameDesign.md` "Direction (Dec 2026)" (right after the pillars) overrides older
  sections: fixed path of hand-made rooms with 2–3 encounter sets each, enemies as skill tests (job per enemy in
  `Docs/Enemies.md`), elites sidelined, abilities are items. Playtest reviews: `Docs/Playtests.md`.
- **Current state / what's next:** `Docs/GameDesign.md` §12 "Where we left off" (read that section, not the whole doc).
  Record design decisions in GameDesign.md where they belong, and add a status bullet to §12.
- **Balance lists:** `Docs/Items.md`, `Docs/Enemies.md`. Update them whenever an item or enemy value changes.
- **Tools:** `Tools/README.md` (art generators, room tools, test harness).

## Code map (`Assets/_Project/Scripts`)
- `Player/`: controller (movement, wall jump), combat (slash, parry, Ki/Focus), stats (`StatType`), effects host,
  active-item slot, input (`PlayerInputReader` builds actions in code).
- `Upgrades/Effects/`: item behaviors (`UpgradeEffect` ScriptableObjects; active items derive `ActiveItemEffect`).
  Item assets are built from the table in `Editor/GreyboxSetup.cs` `CreateUpgrades()`.
- `Enemies/`: `EnemyBase` + one class per enemy. Movement abilities: `AIProfiles` in GreyboxSetup (also set in the
  `Prefabs/Enemy_*.prefab` YAML `navProfile`). Navigation: `AI/NavGraph.cs`.
- `Dungeon/`: generation (V3 = rooms + corridors: `FloorLayoutV3.cs`, `FloorGenerator.cs`), `Room.cs` (spawning).
- `Editor/`: menu builders (Raccooninja ▸ …), `RoomTools.cs`, `RoomMockups.cs` (generated, don't hand-edit).

## Rooms
- **Direction (Dec 2026):** floors become a fixed path of slots filled by hand-made rooms built around their encounter
  sets (Silksong-sized fights, 1–3 enemies, waves); hallways stay plain for now. The generator below is what's built today.
- Rooms by area: `Prefabs/Rooms/<Canopy|Trunk|Roots>/Finished/` (the user's) and `/Mockups/` (generated). Mock-ups: layouts in `Tools/Rooms/rooms.py` + `rooms2.py`.
- Folders decide (Dec 2026): `Finished/Side/` = side rooms (start, treasure, shop, bath, secret, boss arenas; just tidier),
  `Finished/Unused/` = shelved (off every floor). Synced on Play (`FinishedRoomSync`); boss arenas always stay shelved.
  The user graduates a mock-up by moving it (in Unity) to Finished; *Build Mockup Rooms* skips names found under Finished.
- After changing layouts (run from `Tools/Rooms/`): `python3 rooms.py && python3 rooms2.py && python3 gen_cs.py`.
  Checks: `rooms2.py` (reachability), `enemy_fit.py` (enemies suit the room), `hand_rooms.py` (painted prefabs).
- Player reach the checker assumes: jump 3.8 (+0.9 mantle) → 4 rows onto solid, 3 onto planks, gaps ≤ 6; mushroom
  ≈4.5; pogo orb ≈2.2 (land ≤ 3 rows above it); updraft: land ≤ 2 rows above its top; rope: ≤ 3 above its top.
- Gated doors (HandRoom door row ▸ *with items*: needs a movement item or a clever pogo): reachable off, only ever
  lead to a secret room (no cracked wall). The checkers want them out of base reach. Hand rooms only.
- To rebuild a changed mock-up, the user runs *Room Tools ▸ Build Mockup Rooms* (only builds missing prefabs, so delete
  the changed one first, after backing it up).

## Verify (no Unity needed)
- Compile: `Tools/compile_check.sh` (prints OK or the errors).
- Feel: the user presses F9 in play mode → `FeelCaptures/<time>/` (per-frame data + screenshots); run
  `python3 Tools/Feel/analyze.py <folder>` and look at its `plot.png` / `sheet.png` before suggesting tuning changes.
- Generation: `cd Tools/Tests/LayoutV3 && DOTNET_ROLL_FORWARD=Major dotnet run -c Release` (ROOMS=/REPRO= modes:
  see Tools/README.md).

## Unity rules
- Never use `??` / `?.` on UnityEngine.Object (use explicit null checks).
- Serialized enums (`StatType`, `MoveState`, …): only append new values at the end.
- Editing prefab/asset YAML directly is fine; prefab references need the prefab's own root fileID.
- Anything needing the editor (building items, rooms, art) is a menu step the user runs: say exactly which one.

## Working with the user
- Commit only when asked; the user pushes. End commit messages with the Co-Authored-By trailer.
- Explain what changed and what to run in Unity; keep answers short.
