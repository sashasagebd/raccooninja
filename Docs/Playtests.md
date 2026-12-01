# Playtests

One section per reviewed playtest: what happened, what it showed, and what it led to. Newest first.

**How recordings are reviewed (no Unity needed):** `ffmpeg` pulls frames into a scratch folder: an overview (1 frame
every 2 s as contact sheets), dense frame-steps (6–15 fps) around deaths, the boss and combat, and full-resolution UI
frames; the HUD (masks, Ki bar) is read pixel by pixel twice a second for exact health/Ki over time. Record the game
window only (or a 16:9 maximized Game view), mic off in OBS, no dev revives (or say so).

---

## Nov 30: full Canopy run (the user, editor, `Recordings/2026-11-30 19-54-22.mp4`, 7:22)
Hub → floors 1–3 → the Nest Mother → Legendary pick. Recorded in a small *Free Aspect* Game view (646×467).

### Numbers
- **Time:** floor 1 ≈ 2:00, floor 2 ≈ 2:10, floor 3 ≈ 1:50, boss ≈ 1:00: Canopy ≈ 7 min (on target for ~25 min runs).
- **Items:** 9 + a Legendary (Gambler's Dice, Magpie's Eye, Ki Burst, Thick Fur, Wall Runner's Wraps, Raccoon's Rummage,
  Bottle Shard, Long Claws, Lantern Moth; Moon Mirror vs Thousand Claws). ~3 per floor. 3 economy, 3 stat, 3 effect;
  Tail Whip (a behavior-changer) skipped twice. Playstyle looked the same on floor 3 as on floor 1.
- **Shinies:** 123 by the boss. **Heals:** 7, all in quiet moments.

### Deaths (5, each skipped with *Revive here (dev)*)
| # | Where | What happened |
|---|---|---|
| 1 | Floor 1, run 0:56 | **Thorn corridor with 3 pogo orbs**, no enemies. Touched an orb without pressing Jump, fell between orbs onto thorns, got knocked around in the pit; 3 masks there. |
| 2 | Floor 2, 2:29 | **Challenge room** (2×1 hall): Ronin Rats incl. an elite + a Termite. Ki bar **full** while masks went 3→0. |
| 3 | Floor 2, 3:03 | Same challenge room, a later Termite wave. Ki ≥ 66. |
| 4 | Floor 3, 5:22 | Waves of Caterpillars (walls/ceiling) + Crow + Termites; chip damage. |
| 5 | Nest Mother at ~5% HP | Her Dash Slash hit 3+ times; masks 5→1; revived and finished. Fight ≈ 55 s. |

### Bugs and readability
- **White box on every connecting slash:** `PlayerCombatVisuals.UpdateSlash` draws a solid white square over the hitbox
  for 0.07 s (`hitFlash`, not gated by `showHitboxOverlay`). Should be an impact spark at the contact point.
- **Enemy attacks show as pale rectangles:** `EnemyHitbox` shows its greybox `SpriteRenderer` while active.
- **Ronin Rat looks like the raccoon** (small grey biped with a dark eye mask); hard to find yourself in a crowd.
- **Jump-through planks and ropes** are 1–2 px pale lines on a light background.
- **Nest Mother is tinted almost all the time** (blue/red/pink phase 2/white), so her art and tells blur together.
- **Dev HUD over the play area:** seed, item list, control hints, mouse cursor; messages are white on light green.
- **Challenge room isn't marked in the world** (only orange on the minimap).
- **SFX:** 13 of 51 WAVs have a DC offset (clicks, lost headroom): air_jump, buy, card_pick, jump, pickup, pogo,
  projectile_pop, shiny, shoot, telegraph, telegraph_heavy, thorns, ui_move (`Tools/Sfx/synth.py`).
- **Recording audio:** a huge constant DC offset on the track: an OBS input (mic/aux), not the game.
- **Healing:** max Ki 99 vs heal 66 = only one stored heal; Ki sat at max for long stretches (e.g. 2:28–2:45 while masks
  went 3→0); 3 of 5 deaths with Ki ≥ 66.
- **Hazard corridors** (`FloorLayoutV3`, `CorridorKind.Hazard`) use orbs 50% of the time on every floor, floor 1 and the
  main path included; the first orbs a player meets are over thorns.

### What worked
- The Quill Brute fight (parry → blue stagger → punish) reads well.
- Cards are clean and readable; shops, rerolls and rummaging give plenty of decisions.
- Boss name card, health bar and the Legendary pick feel like a boss.
- Floor pacing (time per floor) is right.

### What it led to
The Dec 2026 direction (GameDesign "Direction (Dec 2026)"): hand-made rooms with set encounters on a fixed path,
enemies as skill tests, approachable start, Canopy first. Backlog from this review (build-order step 1, "quick fixes"):
1. ✅ Impact spark instead of the white hit box; hide greybox enemy attack rectangles on enemies with art.
2. ✅ Clean HUD for play (seed/items/hints to pause or dev; cursor hidden; readable messages); revives shown in the run summary.
3. ✅ SFX DC fix in `synth.py` (remove the mean, short fades), regenerate.
4. ✅ Pogo orbs: input buffer + "in range" glow; floor-1 hazard corridors use stepping stones. *(Still open: teach
   orbs over safe floor; that belongs to the hand-made Canopy rooms.)*
5. ✅ Challenge room marked at its door (orange banners + a one-time message).
6. Later steps: Ronin Rat recolour, thicker planks/ropes, boss tints only on tells, stronger slash (readability pass);
   healing rework (flagged).
